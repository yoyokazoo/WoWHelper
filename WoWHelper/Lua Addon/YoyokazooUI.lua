local xpTracker = {}
xpTracker.startXP = 0
xpTracker.currentXP = 0
xpTracker.totalGained = 0
xpTracker.startLevel = 0
xpTracker.startTime   = 0

local UNSEEN_WINDOW_SECONDS = 60
local lastWhisperTime = nil

-- Same "sticky flag via timestamp" pattern as HasUnseenWhisper() below --
-- an EVADE combat-log miss is a single instantaneous event, but this only
-- gets polled once per tick, so latch it true for a few seconds after
-- the fact instead of requiring the poll to land on the exact same frame the
-- event fired.
local EVADE_WINDOW_SECONDS = 3
local lastEvadeTime = nil

-- Combat-stalemate detection: we're in combat, but nobody is actually hitting
-- anybody. The motivating case was getting aggroed by a mob that couldn't
-- path to the player (player in water, mob stuck on the shore) -- combat never
-- drops, the mob never swings, the bot never lands a hit, and the whole thing
-- sat there for 5+ minutes. Tracked as "time of the last combat-log damage/
-- miss event involving the player (or their pet)", re-stamped on entering
-- combat so the clock starts fresh for every fight rather than carrying a
-- stale timestamp over from the previous one. IsCombatStalemate() below is
-- true once that's older than COMBAT_STALEMATE_SECONDS while still in combat;
-- the C# side logs out on it (WowManagementTasks.EveryWorldStateUpdateTasks).
-- EVADE misses deliberately do NOT count as activity -- they're exactly what
-- a stuck mob produces when we swing at it, so counting them would mask the
-- very case this exists for.
-- Max camera zoom-out, applied on every PLAYER_ENTERING_WORLD (see that handler),
-- so it's the same on every machine/client without typing the /console command.
-- Screen-space measurements in WowScreenConfigs.cs (loot heatmap region,
-- target-marker distances) depend on how far out the camera sits. Global (not
-- local) because ApplyInitialSettings() (WoWFunctions.lua) sets it too.
CAMERA_MAX_ZOOM_FACTOR = "2.6"

local COMBAT_STALEMATE_SECONDS = 30
local lastCombatActivityTime = nil
-- Set true to print every combat-log event that counts as activity, for
-- checking in-game which subevents actually fire during a stalemate.
local COMBAT_STALEMATE_DEBUG = false
local combatStalemateAnnounced = false

-- "Has the player taken damage since this fight started" -- see
-- HasTakenDamageThisCombat() below. Driven by UNIT_COMBAT ("player", action
-- "WOUND"), the event behind the player frame's floating damage text, rather
-- than COMBAT_LOG_EVENT_UNFILTERED, which Midnight-rules clients forbid (see
-- COMBAT_LOG_AVAILABLE). Stored as timestamps instead of a plain bool because
-- the order of the first hit's UNIT_COMBAT and PLAYER_REGEN_DISABLED isn't
-- guaranteed: a mob that hits first can land its WOUND a moment *before*
-- combat officially starts, and resetting a bool on PLAYER_REGEN_DISABLED
-- would wipe it. A hit counts for the current fight if it landed no earlier
-- than DAMAGE_BEFORE_COMBAT_GRACE_SECONDS before combat started.
local DAMAGE_BEFORE_COMBAT_GRACE_SECONDS = 1.0
local lastDamageTakenTime = nil
local combatStartTime = nil
-- Set true to print every UNIT_COMBAT event on the player (action, flag text,
-- amount, and whether each arg is secret), for checking in-game what this
-- client actually sends -- notably whether the action arg is readable on
-- Midnight-rules clients.
local DAMAGE_TAKEN_DEBUG = false
-- Prints every damage event on the player (UNIT_COMBAT with school mask +
-- combat state, and on Era every combat-log *_DAMAGE to the player).
local FIRE_DAMAGE_DEBUG = false

-- IsStandingInFire(): an out-of-combat Fire-school (schoolMask 4) WOUND on the
-- player. Campfire ticks come in pairs ~0.4s apart, ~3.2s between pairs
-- (Forever, confirmed live), so the window bridges the gap between pairs.
local FIRE_SCHOOL_MASK = 4
local STANDING_IN_FIRE_WINDOW_SECONDS = 1.0
local lastOutOfCombatFireDamageTime = nil

-- HasRecentSpellResist(): one of our spells was fully resisted within the last
-- SPELL_RESIST_WINDOW_SECONDS. Where the combat log is allowed, it's a
-- SPELL_MISSED "RESIST" from the player. Midnight-rules clients forbid the
-- combat log, so there it's a UNIT_COMBAT "RESIST" on the current target (see
-- spellResistFrame below). UNIT_COMBAT doesn't say who cast the spell, so a
-- resist of our pet's or another player's spell on our target counts too.
local SPELL_RESIST_WINDOW_SECONDS = 0.5
local lastSpellResistTime = nil
-- Set true to print every UNIT_COMBAT on the target (Midnight-rules clients) or
-- every spell miss of ours (combat log), for checking what a resist sends.
local SPELL_RESIST_DEBUG = false

-- HasRecentSpellCast(): one of the player's own casts succeeded within the last
-- SPELL_CAST_WINDOW_SECONDS (UNIT_SPELLCAST_SUCCEEDED). Fires when a cast bar
-- completes, for instants, and when a channel starts -- not for interrupted or
-- failed casts. For a projectile spell that's when it leaves our hands, so a
-- resist comes later, when it lands.
local SPELL_CAST_WINDOW_SECONDS = 0.5
local lastSpellCastTime = nil

-- PLAYER_ENTERING_WORLD fires on every loading screen, not just the initial login --
-- zoning, taxis, death+release, and hearthing all re-fire it. InitializeIndicators()/
-- InitializePixelRow() build a fresh set of frames/textures every time they're called
-- with no cleanup of the old set, so without a guard each re-fire stacks a whole new
-- copy of the debug frame's text directly on top of the previous one. Neither function
-- needs to re-run after it's succeeded once -- both already poll live values (and, for
-- the pixel row, re-calibrate screen scale) every tick via their own OnUpdate handlers,
-- so nothing about them goes stale across a zone change.
--
-- Tracked as two SEPARATE flags (not one shared uiInitialized) so each one only counts
-- as done once it actually succeeds -- see the pcall wrapping below.
local indicatorsInitialized = false
local pixelRowInitialized = false

-- YoyokazooUIDB is a SavedVariablesPerCharacter table (see YoyokazooUI.toc).
-- The .toc also sets "## LoadSavedVariablesFirst 1", which guarantees this
-- global is already populated from disk (if it exists) before this file
-- executes -- so it's safe to default-initialize it directly here at load
-- time instead of waiting for ADDON_LOADED.
YoyokazooUIDB = YoyokazooUIDB or {}
if YoyokazooUIDB.debugFrameEnabled == nil then
    YoyokazooUIDB.debugFrameEnabled = true -- default on, matches the old always-on behavior
end

-- Run-specific settings, toggled live via the /yyconfig menu below instead of being
-- hardcoded in the C# side's WowManagementConfiguration. Defaults here match what
-- WowManagementConfigs.FULL_BABYSIT (the only profile the old CURRENT_CONFIG ever used)
-- used to hardcode, before these moved here. Both WowManagementConfiguration and
-- CURRENT_CONFIG have since been removed from the C# side entirely.
--
-- Stored in YoyokazooUIDB, i.e. SavedVariablesPerCharacter (see YoyokazooUI.toc) -- a
-- plain local file under this WoW install's WTF folder, written to disk on logout/reload,
-- never transmitted anywhere. Per-character on purpose: each character can run a
-- different farming setup, so these intentionally don't carry over to other characters on
-- the same account/computer.
if YoyokazooUIDB.logoutOnLowDynamite == nil then
    YoyokazooUIDB.logoutOnLowDynamite = false
end
if YoyokazooUIDB.logoutOnFullBags == nil then
    YoyokazooUIDB.logoutOnFullBags = false
end

-- Auto-sell to an open merchant (see the MERCHANT_SHOW handling below) --
-- "off"/"allowlist"/"blocklist", see AUTO_SELL_MODE_CHOICES (WoWFunctions.lua).
-- Defaults to "off". The C# side only sees whether it's on at all
-- (IsAutoSellEnabled(), WowWorldState.AutoSellIsOn), not the mode. Replaced the old autoSellJunk boolean
-- (its "on" behavior is now "allowlist"); the stale field is dropped rather
-- than migrated, so everyone starts from the new "off" default.
YoyokazooUIDB.autoSellJunk = nil
if YoyokazooUIDB.autoSellMode == nil then
    YoyokazooUIDB.autoSellMode = "off"
end

-- Auto-repair equipment at an open merchant, once the auto-sell pass (if any)
-- is done -- see the MERCHANT_SHOW handling below. Defaults ON: repairing
-- durability has no unwanted side effect the way an unwanted auto-logout
-- would. Independent of autoSellMode -- it runs whatever that's set to, since a merchant
-- with nothing sellable in our bags might still be the one we need repairs
-- from. Read by the C# side as WowWorldState.AutoRepairIsOn.
if YoyokazooUIDB.autoRepairEnabled == nil then
    YoyokazooUIDB.autoRepairEnabled = true
end

-- Auto-equip armor upgrades from bags (greens/whites/grays only -- see
-- EquipBestUpgradeIfBetter below). Defaults ON. Lua-only, like auto-sell --
-- the bot doesn't need to know it happened.
if YoyokazooUIDB.autoEquipUpgrades == nil then
    YoyokazooUIDB.autoEquipUpgrades = true
end

-- Auto-train every affordable skill when a class trainer's window opens (see
-- the TRAINER_SHOW handling below). Defaults ON. Read by the C# side as
-- WowWorldState.AutoTrainIsOn.
if YoyokazooUIDB.autoTrainSkills == nil then
    YoyokazooUIDB.autoTrainSkills = true
end

-- Auto-spend free talent points per the class's talent build (see
-- LearnNextTalentIfAny below). Defaults OFF. Lua-only.
if YoyokazooUIDB.autoPickTalents == nil then
    YoyokazooUIDB.autoPickTalents = false
end

-- Which dynamite-tier item AreWeLowOnDynamite() (WoWFunctions.lua) checks the bag
-- count of -- selectable via the /yyconfig "Dynamite item" selector below instead
-- of being hardcoded. Defaults to Dense Dynamite (18641), what it used to be
-- hardcoded to. See DYNAMITE_ITEM_CHOICES (WoWFunctions.lua) for the full list.
if YoyokazooUIDB.dynamiteItemId == nil then
    YoyokazooUIDB.dynamiteItemId = 18641
end

-- Which healing-potion-tier item AreWeLowOnHealthPotions() (WoWFunctions.lua) checks
-- the bag count of -- selectable via the /yyconfig "Healing potion" selector below
-- instead of being auto-picked from player level. Defaults to Major Healing Potion
-- (13446). See HEALING_POTION_ITEM_CHOICES (WoWFunctions.lua) for the full list.
if YoyokazooUIDB.healingPotionItemId == nil then
    YoyokazooUIDB.healingPotionItemId = 13446
end

-- Which world buff HasDesiredWorldBuff() (WoWFunctions.lua) checks for -- selectable via the
-- /yyconfig "Desired world buff" selector below instead of being hardcoded. Defaults to Ony's
-- Rallying Cry. See WORLD_BUFF_CHOICES (WoWFunctions.lua) for the full list. Drawn into
-- MultiBoolTwo's box 11 (G3, MULTI_BOOL_TWO_FIELDS), decoded on the C# side into
-- WowWorldState.HasDesiredWorldBuff, consumed by WaitForWorldBuffThenLogoffTask
-- (WowManagementTasks.cs).
if YoyokazooUIDB.desiredWorldBuffId == nil then
    YoyokazooUIDB.desiredWorldBuffId = "ony"
end

-- Drawn into MultiBoolTwo's boxes 9/10 (G1/G2, MULTI_BOOL_TWO_FIELDS in WoWFunctions.lua),
-- decoded on the C# side into WowWorldState.LogoutOnLowDynamiteEnabled/
-- LogoutOnFullBagsEnabled.
function IsLogoutOnLowDynamiteEnabled()
    return YoyokazooUIDB.logoutOnLowDynamite
end

function IsLogoutOnFullBagsEnabled()
    return YoyokazooUIDB.logoutOnFullBags
end

function GetAutoSellMode()
    return YoyokazooUIDB.autoSellMode
end

function IsAutoSellEnabled()
    return GetAutoSellMode() ~= "off"
end

function IsAutoRepairEnabled()
    return YoyokazooUIDB.autoRepairEnabled
end

function IsAutoEquipUpgradesEnabled()
    return YoyokazooUIDB.autoEquipUpgrades
end

function IsAutoTrainSkillsEnabled()
    return YoyokazooUIDB.autoTrainSkills
end

function IsAutoPickTalentsEnabled()
    return YoyokazooUIDB.autoPickTalents
end

-- Read by AreWeLowOnDynamite() (WoWFunctions.lua). Not piped to the C# side at
-- all -- unlike the two booleans above, this only ever needs to be known on the
-- Lua side, where the actual bag-count check happens.
--
-- Defensively re-defaults and repairs the saved variable if it's ever
-- missing/invalid, rather than just nil-checking at init time -- seen once in
-- testing returning nil despite the default-init above having already run
-- earlier in this same file's load, cause not yet confirmed. GetItemCount
-- (the only caller, via AreWeLowOnDynamite) throws a hard Lua error on a
-- non-number/string itemInfo, so this guards that directly instead of
-- crashing InitializeIndicators()/InitializePixelRow() on the very first
-- PLAYER_ENTERING_WORLD. The print only fires on the invalid path, so if this
-- turns out to be a recurring issue rather than a one-off, it'll show up
-- again instead of going silent.
function GetDesiredWorldBuffId()
    return YoyokazooUIDB.desiredWorldBuffId
end

function GetDynamiteItemId()
    local itemId = YoyokazooUIDB.dynamiteItemId
    if type(itemId) ~= "number" then
        print("YoyokazooUI: dynamiteItemId was invalid (" .. tostring(itemId) .. "), resetting to default (Dense Dynamite, 18641).")
        itemId = 18641
        YoyokazooUIDB.dynamiteItemId = itemId
    end
    return itemId
end

-- Read by AreWeLowOnHealthPotions() (WoWFunctions.lua). Not piped to the C# side at
-- all -- same as GetDynamiteItemId() above, only the Lua side needs it, where the
-- actual bag-count check happens. Same defensive re-default/repair as
-- GetDynamiteItemId() too, for the same reason.
function GetHealingPotionItemId()
    local itemId = YoyokazooUIDB.healingPotionItemId
    if type(itemId) ~= "number" then
        print("YoyokazooUI: healingPotionItemId was invalid (" .. tostring(itemId) .. "), resetting to default (Major Healing Potion, 13446).")
        itemId = 13446
        YoyokazooUIDB.healingPotionItemId = itemId
    end
    return itemId
end

-- The /yydebug frame's black box. Sized to fit exactly InitializeIndicators()'s
-- three rows (UIFunctions.lua): rows start 10px down, 24px apart, 20px tall,
-- plus 10px bottom padding; values at x = 10, labels at x = 70.
local frame = CreateFrame("Frame", "YoyokazooUIFrame", UIParent, "BackdropTemplate")
-- Size and position
frame:SetSize(130, 88)
frame:SetPoint("TOPLEFT", UIParent, "TOPLEFT", 25, -100)
-- Give it a solid black background
frame:SetBackdrop({
    bgFile = "Interface\\ChatFrame\\ChatFrameBackground",
    edgeFile = nil,
    tile = false,
    tileSize = 0,
    edgeSize = 0,
    insets = { left = 0, right = 0, top = 0, bottom = 0 }
})
frame:SetBackdropColor(0, 0, 0, 1)  -- RGBA, 0.8 alpha for slight transparency

-- Shows/hides the whole debug frame per the saved /yydebug toggle. Hiding it
-- is not just cosmetic -- OnUpdate scripts don't fire on a hidden frame, so
-- this also stops InitializeIndicators()'s own OnUpdate loop (UIFunctions.lua)
-- from polling and allocating while debug is off. Declared before OnEvent/
-- the slash command below so both can call it as an upvalue.
local function ApplyDebugFrameVisibility()
    if YoyokazooUIDB.debugFrameEnabled then
        frame:Show()
    else
        frame:Hide()
    end
end

-- Temporary diagnostic for the WoW Forever port: prints which function
-- triggered the "YoyokazooUI has been blocked from an action" popup.
-- ADDON_ACTION_BLOCKED/ADDON_ACTION_FORBIDDEN pass (addonName, functionName).
-- Registered before any of our other RegisterEvent calls so it also catches
-- a block caused by one of those. Prints a stack trace too, though it may only
-- show Blizzard's own code depending on where the event is dispatched from.
-- Each registration is pcall'd in case an event name doesn't exist on a client.
local BLOCKED_ACTION_DEBUG = true
if BLOCKED_ACTION_DEBUG then
    local blockedFrame = CreateFrame("Frame")
    for _, e in ipairs({ "ADDON_ACTION_BLOCKED", "ADDON_ACTION_FORBIDDEN", "MACRO_ACTION_BLOCKED", "MACRO_ACTION_FORBIDDEN" }) do
        pcall(blockedFrame.RegisterEvent, blockedFrame, e)
    end
    blockedFrame:SetScript("OnEvent", function(_, event, addonName, functionName)
        print(string.format("|cffff0000[blocked]|r %s: addon=%s function=%s inCombat=%s",
            event, tostring(addonName), tostring(functionName), tostring(InCombatLockdown())))
        print(debugstack(2, 8, 0))
    end)
end

-- Red error toasts ("You are facing the wrong way!", etc.), read from
-- UI_ERROR_MESSAGE instead of the C# side pixel-matching the on-screen text,
-- which kept breaking across resolutions and the Forever client's font change.
-- The event passes (messageType, message); message is compared against the
-- client's own global string for each error, so wording/locale doesn't matter.
-- Each error is latched for UI_ERROR_FLAG_WINDOW_SECONDS after it fires, since
-- the event fires once but the bot polls the pixel row on its own cadence.
-- Keys are the WowWorldState bool names each one decodes into (MultiBoolTwo,
-- see the HasRecent*Error entries in MULTI_BOOL_TWO_FIELDS, WoWFunctions.lua).
-- Every global below was confirmed live via a UI_ERROR_MESSAGE debug dump.
local UI_ERROR_FLAG_WINDOW_SECONDS = 0.5
local UI_ERROR_FLAG_GLOBALS = {
    FacingWrongWay         = "ERR_BADATTACKFACING",
    TargetNeedsToBeInFront = "SPELL_FAILED_UNIT_NOT_INFRONT",
    InvalidTarget          = "ERR_GENERIC_NO_TARGET",
    OutOfRange             = "ERR_OUT_OF_RANGE",
    NotInLineOfSight       = "SPELL_FAILED_LINE_OF_SIGHT",
    NoPathAvailable        = "SPELL_FAILED_NOPATH",
}
local lastUiErrorTime = {}
-- Set true to print every UI_ERROR_MESSAGE and which flag (if any) it set.
local UI_ERROR_MESSAGE_DEBUG = false

local function HasRecentUiError(flag)
    local t = lastUiErrorTime[flag]
    return t ~= nil and (GetTime() - t) <= UI_ERROR_FLAG_WINDOW_SECONDS
end

function HasRecentFacingWrongWayError() return HasRecentUiError("FacingWrongWay") end
function HasRecentNotInFrontError() return HasRecentUiError("TargetNeedsToBeInFront") end
function HasRecentInvalidTargetError() return HasRecentUiError("InvalidTarget") end
function HasRecentOutOfRangeError() return HasRecentUiError("OutOfRange") end
function HasRecentLineOfSightError() return HasRecentUiError("NotInLineOfSight") end
function HasRecentNoPathError() return HasRecentUiError("NoPathAvailable") end

-- Own frame, registration and handler pcall'd, so a problem here can't break
-- the rest of this file's event handling.
local uiErrorFrame = CreateFrame("Frame")
local uiErrorRegistered, uiErrorRegisterErr = pcall(uiErrorFrame.RegisterEvent, uiErrorFrame, "UI_ERROR_MESSAGE")
if not uiErrorRegistered then
    print("YoyokazooUI: could not register UI_ERROR_MESSAGE -- red error toast flags will never fire: " .. tostring(uiErrorRegisterErr))
end
uiErrorFrame:SetScript("OnEvent", function(_, _, messageType, message)
    local ok, err = pcall(function()
        if type(message) ~= "string" or (issecretvalue and issecretvalue(message)) then
            return
        end
        local matched = nil
        for flag, globalName in pairs(UI_ERROR_FLAG_GLOBALS) do
            if _G[globalName] == message then
                lastUiErrorTime[flag] = GetTime()
                matched = flag
            end
        end
        if UI_ERROR_MESSAGE_DEBUG then
            print(string.format("|cffff8800[uierror]|r type=%s message=%q -> %s",
                tostring(messageType), message, matched or "no flag"))
        end
    end)
    if not ok then
        print("YoyokazooUI: UI_ERROR_MESSAGE handler error: " .. tostring(err))
    end
end)

frame:RegisterEvent("CHAT_MSG_WHISPER")
frame:RegisterEvent("PLAYER_ENTERING_WORLD")
frame:RegisterEvent("PLAYER_XP_UPDATE")
frame:RegisterEvent("PLAYER_LEVEL_UP")
-- Midnight-rules clients (WoW Forever) forbid addons from registering the
-- combat log: it isn't a Lua error (pcall won't catch it), it raises the
-- "has been blocked from an action" popup instead. issecretvalue only exists
-- on those clients, so it's used as the "Midnight rules" check. Without it,
-- HasRecentTargetEvade() never fires and IsCombatStalemate() is disabled
-- (see COMBAT_LOG_AVAILABLE there).
COMBAT_LOG_AVAILABLE = (issecretvalue == nil)
if COMBAT_LOG_AVAILABLE then
    frame:RegisterEvent("COMBAT_LOG_EVENT_UNFILTERED")
end
frame:RegisterEvent("LOOT_BIND_CONFIRM")
frame:RegisterEvent("PLAYER_REGEN_DISABLED")
-- pcall'd like CHARACTER_POINTS_CHANGED below: an error here would abort the
-- rest of this file's load. Player-only, so other units' events never arrive.
if not pcall(frame.RegisterUnitEvent, frame, "UNIT_COMBAT", "player") then
    print("YoyokazooUI: UNIT_COMBAT not available -- HasTakenDamageThisCombat will always read false.")
end
-- Player-only, so the pet's casts don't count. Only the event's timing is used,
-- never its args, so secret values don't matter.
if not pcall(frame.RegisterUnitEvent, frame, "UNIT_SPELLCAST_SUCCEEDED", "player") then
    print("YoyokazooUI: UNIT_SPELLCAST_SUCCEEDED not available -- HasRecentSpellCast will always read false.")
end
-- Spell resists without the combat log -- see SPELL_RESIST_WINDOW_SECONDS above.
-- Its own frame, because a second RegisterUnitEvent for the same event on
-- `frame` would replace its "player" registration. Everything's pcall'd: the
-- args may be secret values, and comparing a secret throws.
if not COMBAT_LOG_AVAILABLE then
    local spellResistFrame = CreateFrame("Frame")
    if not pcall(spellResistFrame.RegisterUnitEvent, spellResistFrame, "UNIT_COMBAT", "target") then
        print("YoyokazooUI: UNIT_COMBAT not available -- HasRecentSpellResist will always read false.")
    end
    spellResistFrame:SetScript("OnEvent", function(_, _, unitTarget, action, flagText, amount, schoolMask)
        local ok, err = pcall(function()
            if SPELL_RESIST_DEBUG then
                local function describe(v)
                    if issecretvalue and issecretvalue(v) then return "<secret>" end
                    return tostring(v)
                end
                print(string.format("YoyokazooUI target UNIT_COMBAT: t=%.2f unit=%s action=%s flag=%s amount=%s school=%s",
                    GetTime(), describe(unitTarget), describe(action), describe(flagText), describe(amount), describe(schoolMask)))
            end
            if action == "RESIST" then
                lastSpellResistTime = GetTime()
            end
        end)
        if not ok and SPELL_RESIST_DEBUG then
            print("YoyokazooUI: target UNIT_COMBAT handler error: " .. tostring(err))
        end
    end)
end
frame:RegisterEvent("MERCHANT_SHOW")
frame:RegisterEvent("MERCHANT_CLOSED")
frame:RegisterEvent("BAG_UPDATE_DELAYED")
frame:RegisterEvent("PLAYER_REGEN_ENABLED")
frame:RegisterEvent("EQUIP_BIND_CONFIRM")
frame:RegisterEvent("GOSSIP_SHOW")
frame:RegisterEvent("TRAINER_SHOW")
frame:RegisterEvent("TRAINER_CLOSED")
-- pcall'd: an unknown event throws and would abort the rest of this file's
-- load (see the note below), and this one isn't confirmed on this client yet.
if not pcall(frame.RegisterEvent, frame, "CHARACTER_POINTS_CHANGED") then
    print("YoyokazooUI: CHARACTER_POINTS_CHANGED not available -- auto-pick talents only runs on level-up/login/leaving combat.")
end
-- No AUTOEQUIP_BIND_CONFIRM: that event doesn't exist on this client
-- (RegisterEvent throws "unknown event" -- confirmed live), and an error here
-- aborts the rest of this file's load.

-- Auto-equip upgrades: equips the single best armor upgrade in our bags
-- (FindBestEquipmentUpgrade(), WoWFunctions.lua -- greens/whites/grays only,
-- scored by per-class stat weights). Returns true if it equipped something.
-- One item per call; the equip itself fires BAG_UPDATE_DELAYED, which
-- re-runs this, so several upgrades land one after another.
--
-- Skipped while in combat (the client refuses armor swaps mid-fight anyway --
-- PLAYER_REGEN_ENABLED re-runs it once combat drops), while dead, and while a
-- merchant is open: the auto-sell queue is a list of bag/slot positions built
-- at MERCHANT_SHOW time, and equipping drops the previously-equipped item
-- into exactly the bag slot the upgrade came from -- so equipping mid-sell
-- could have the sell chain sell the item we just took off.
--
-- Equipping a bind-on-equip item pops a Yes/No confirm; the
-- EQUIP_BIND_CONFIRM handling below auto-accepts it, but only within
-- AUTO_EQUIP_BIND_CONFIRM_WINDOW_SECONDS of an equip this function started,
-- so the player equipping something by hand still gets the normal prompt.
local AUTO_EQUIP_BIND_CONFIRM_WINDOW_SECONDS = 2
local lastAutoEquipTime = nil

function EquipBestUpgradeIfBetter()
    if not IsAutoEquipUpgradesEnabled() then
        return false
    end

    if InCombatLockdown() or UnitAffectingCombat("player") or UnitIsDeadOrGhost("player") then
        return false
    end

    if MerchantFrame and MerchantFrame:IsShown() then
        return false
    end

    -- Bags first (FindBagToEquip(), WoWFunctions.lua): picked up into an
    -- empty bag slot, or swapped in over a smaller equipped bag.
    local bagToEquip = FindBagToEquip()
    if bagToEquip then
        print("YoyokazooUI: equipping bag " .. bagToEquip.itemLink .. " (" .. bagToEquip.numSlots .. " slots)" ..
            (bagToEquip.replacing and (" in place of " .. bagToEquip.replacing) or " into an empty bag slot"))
        lastAutoEquipTime = GetTime()
        ClearCursor()
        C_Container.PickupContainerItem(bagToEquip.bag, bagToEquip.slot)
        PutItemInBag(bagToEquip.inventorySlot)
        -- If the client refused the swap, don't leave the bag stuck on the cursor.
        if CursorHasItem() then
            AutoEquipDebugPrint("bag swap refused, clearing cursor")
            ClearCursor()
        end
        return true
    end

    local upgrade = FindBestEquipmentUpgrade()
    if not upgrade then
        return false
    end

    print("YoyokazooUI: equipping upgrade " .. upgrade.itemLink .. " (score +" .. upgrade.gain .. ")")
    lastAutoEquipTime = GetTime()
    Compat_EquipItemByName(upgrade.itemLink, upgrade.inventorySlot)
    return true
end

-- BAG_UPDATE_DELAYED can fire several times in quick succession (looting a
-- corpse, a sell chain, the equip itself), so coalesce them into one scan
-- AUTO_EQUIP_DEBOUNCE_SECONDS after the last one rather than rescanning the
-- bags on every event.
local AUTO_EQUIP_DEBOUNCE_SECONDS = 0.5
local autoEquipScanPending = false

local function ScheduleAutoEquipScan()
    if autoEquipScanPending then
        return
    end

    autoEquipScanPending = true
    C_Timer.After(AUTO_EQUIP_DEBOUNCE_SECONDS, function()
        autoEquipScanPending = false
        EquipBestUpgradeIfBetter()
    end)
end

-- Auto-sell-junk (see the MERCHANT_SHOW/MERCHANT_CLOSED handling below):
-- sells one queued slot every AUTO_SELL_TICK_SECONDS rather than looping
-- through the whole queue in one go -- firing a burst of sells in a single
-- frame is known to silently drop some of them. autoSellGeneration is bumped
-- on every MERCHANT_SHOW and MERCHANT_CLOSED; each scheduled tick captures
-- the generation it was queued under and bails if that's gone stale (the
-- merchant closed, or a newer MERCHANT_SHOW superseded it) instead of
-- calling UseContainerItem on a closed merchant, which would use/equip the
-- item instead of selling it.
local AUTO_SELL_TICK_SECONDS = 0.2
local autoSellGeneration = 0

-- MERCHANT_SHOW fires before Blizzard's own handler has necessarily called
-- MerchantFrame:Show() -- confirmed live: the very first tick (index 1),
-- called synchronously out of the MERCHANT_SHOW handler below, consistently
-- saw MerchantFrame exists=true, shown=false, which killed the whole chain
-- before it ever got to sell anything. Rather than assume any fixed number of
-- frames is enough for Blizzard's handler to catch up (RunNextFrame's single-
-- frame defer, used for LOOT_BIND_CONFIRM above, isn't a good match here --
-- that was papering over a different kind of race), retry on a short timer,
-- capped so a merchant window that genuinely never shows (window closed
-- before it opened, some other addon interfering, etc.) doesn't retry
-- forever.
local MERCHANT_NOT_SHOWN_RETRY_SECONDS = 0.1
local MERCHANT_NOT_SHOWN_MAX_RETRIES = 25 -- 25 * 0.1s = 2.5s max wait

-- Runs once the auto-sell pass for this merchant visit is done -- called from
-- SellNextAutoSellQueueItem's index > #queue branch below, which is reached
-- whether the queue actually had items in it, was empty to begin with, or
-- auto-sell was off entirely (an empty queue in all three cases). Routing all
-- three through the same queue-exhausted branch means repair waits for
-- MerchantFrame to actually be shown the same way selling does, rather than
-- introducing a second, separately-timed path that risks hitting the same
-- MERCHANT_SHOW-fires-before-MerchantFrame:Show() race on an unverified
-- code path. Checks the stale-generation guard itself too, the same as
-- SellNextAutoSellQueueItem, since a merchant visit that closed mid-chain
-- should not repair on a window that's no longer open.
--
-- GetRepairAllCost()'s exact Classic-Era return shape isn't verified against
-- this client build from reading source alone (same caveat as every other
-- WoW Lua API call in this addon -- see the top of CLAUDE.md); AUTO_SELL_DEBUG
-- prints the raw cost/affordability decision so a live run confirms it rather
-- than guessing.
local function FinishAutoSellVisit(soldCount, generation)
    if generation ~= autoSellGeneration then
        AutoSellDebugPrint("finish bailed: stale generation (queued under " ..
            generation .. ", now " .. autoSellGeneration .. ")")
        return
    end

    local repaired = false
    if IsAutoRepairEnabled() and CanMerchantRepair and CanMerchantRepair() then
        local cost = GetRepairAllCost()
        if cost and cost > 0 then
            if cost <= GetMoney() then
                RepairAllItems()
                repaired = true
                AutoSellDebugPrint("repaired all items for " .. cost .. " copper")
            else
                AutoSellDebugPrint("skipped repair: cost " .. cost .. " exceeds current money " .. GetMoney())
            end
        else
            AutoSellDebugPrint("repair check: nothing needs repair (cost " .. tostring(cost) .. ")")
        end
    else
        AutoSellDebugPrint("repair check: " .. (IsAutoRepairEnabled() and
            "merchant can't repair" or "auto-repair is OFF in /yyconfig"))
    end

    if soldCount > 0 or repaired then
        AutoSellDebugPrint("closing merchant (sold " .. soldCount .. ", repaired=" .. tostring(repaired) .. ")")
        CloseMerchant()
    else
        AutoSellDebugPrint("nothing sold or repaired -- leaving merchant window alone")
    end
end

local function SellNextAutoSellQueueItem(queue, index, generation, notShownRetries)
    notShownRetries = notShownRetries or 0

    if generation ~= autoSellGeneration then
        AutoSellDebugPrint("tick " .. index .. " bailed: stale generation (queued under " ..
            generation .. ", now " .. autoSellGeneration .. ")")
        return
    end

    if not (MerchantFrame and MerchantFrame:IsShown()) then
        if notShownRetries >= MERCHANT_NOT_SHOWN_MAX_RETRIES then
            AutoSellDebugPrint("tick " .. index .. " giving up: MerchantFrame never shown after " ..
                notShownRetries .. " retries")
            return
        end

        AutoSellDebugPrint("tick " .. index .. " not shown yet (exists=" ..
            tostring(MerchantFrame ~= nil) .. ", shown=" ..
            tostring(MerchantFrame and MerchantFrame:IsShown()) .. ") -- retry " ..
            (notShownRetries + 1) .. "/" .. MERCHANT_NOT_SHOWN_MAX_RETRIES)
        C_Timer.After(MERCHANT_NOT_SHOWN_RETRY_SECONDS, function()
            SellNextAutoSellQueueItem(queue, index, generation, notShownRetries + 1)
        end)
        return
    end

    if index > #queue then
        -- Everything queued at MERCHANT_SHOW time is sold (or there was
        -- nothing to sell) -- move on to the repair check before deciding
        -- whether to close.
        AutoSellDebugPrint("queue exhausted (" .. #queue .. " sold) -- checking repair")
        FinishAutoSellVisit(#queue, generation)
        return
    end

    local entry = queue[index]
    AutoSellDebugPrint("selling " .. index .. "/" .. #queue .. ": bag " .. entry.bag ..
        " slot " .. entry.slot)
    C_Container.UseContainerItem(entry.bag, entry.slot)

    C_Timer.After(AUTO_SELL_TICK_SECONDS, function()
        SellNextAutoSellQueueItem(queue, index + 1, generation)
    end)
end

-- Auto-train (see the TRAINER_SHOW/TRAINER_CLOSED handling below): buys one
-- skill every AUTO_TRAIN_TICK_SECONDS, re-scanning the trainer list each
-- tick (FindNextAffordableTrainerService, WoWFunctions.lua) since a purchase
-- shifts the rows. Same generation-counter guard as auto-sell, so a chain
-- from a trainer window that's since closed never fires a stale buy.
-- The first scan waits one tick too, rather than running synchronously in
-- TRAINER_SHOW, in case the service list isn't populated yet on that frame
-- (same kind of race MERCHANT_SHOW had); an empty list retries a few times.
local AUTO_TRAIN_TICK_SECONDS = 0.3
local AUTO_TRAIN_EMPTY_LIST_MAX_RETRIES = 5
local autoTrainGeneration = 0

-- GetCoinText is a Classic global that modern clients (Forever) don't have --
-- calling it there threw and silently killed the auto-train chain right
-- before the first BuyTrainerService. Plain "1g 2s 3c" instead.
local function FormatCopper(copper)
    copper = tonumber(copper) or 0
    local gold = math.floor(copper / 10000)
    local silver = math.floor((copper % 10000) / 100)
    local text = (copper % 100) .. "c"
    if silver > 0 or gold > 0 then text = silver .. "s " .. text end
    if gold > 0 then text = gold .. "g " .. text end
    return text
end

local TrainNextAffordableSkill

-- Each tick runs through pcall: these run from C_Timer callbacks, and with
-- the scriptErrors CVar off (the default) an error there vanishes without a
-- trace, leaving auto-train silently stopped.
local function RunAutoTrainTick(generation, boughtCount, emptyRetries)
    local ok, err = pcall(TrainNextAffordableSkill, generation, boughtCount, emptyRetries)
    if not ok then
        print("YoyokazooUI: auto-train failed: " .. tostring(err))
    end
end

TrainNextAffordableSkill = function(generation, boughtCount, emptyRetries)
    if generation ~= autoTrainGeneration then
        AutoTrainDebugPrint("tick bailed: stale generation (trainer closed)")
        return
    end

    if InCombatLockdown() then
        AutoTrainDebugPrint("stopping: in combat")
        return
    end

    if (GetNumTrainerServices() or 0) == 0 and emptyRetries < AUTO_TRAIN_EMPTY_LIST_MAX_RETRIES then
        AutoTrainDebugPrint("service list empty -- retry " .. (emptyRetries + 1) .. "/" .. AUTO_TRAIN_EMPTY_LIST_MAX_RETRIES)
        C_Timer.After(AUTO_TRAIN_TICK_SECONDS, function()
            RunAutoTrainTick(generation, boughtCount, emptyRetries + 1)
        end)
        return
    end

    local index, name, rank, cost = FindNextAffordableTrainerService()
    if not index then
        print("YoyokazooUI: auto-train done (" .. boughtCount .. " skill(s) learned).")
        return
    end

    print("YoyokazooUI: training " .. tostring(name) .. " " .. tostring(rank or "") ..
        " (" .. FormatCopper(cost) .. ")")
    BuyTrainerService(index)

    C_Timer.After(AUTO_TRAIN_TICK_SECONDS, function()
        RunAutoTrainTick(generation, boughtCount + 1, emptyRetries)
    end)
end

-- Auto-pick talents: learns one talent point per call, picked by
-- FindNextTalentToLearn() (WoWFunctions.lua). Like auto-equip, it's not a
-- timer chain: learning a talent fires CHARACTER_POINTS_CHANGED, which
-- schedules the next point. If LearnTalent fails (e.g. a tier requirement
-- isn't met), no event fires and it stops instead of retrying forever.
-- Debounced, since level-up fires PLAYER_LEVEL_UP and
-- CHARACTER_POINTS_CHANGED together.
local AUTO_TALENT_DEBOUNCE_SECONDS = 0.5
local autoTalentPending = false

function LearnNextTalentIfAny()
    if not IsAutoPickTalentsEnabled() then
        return false
    end

    if InCombatLockdown() or UnitAffectingCombat("player") then
        AutoTalentDebugPrint("skipped: in combat")
        return false
    end

    local tab, index, name, currentRank, targetRank = FindNextTalentToLearn()
    if not tab then
        return false
    end

    print("YoyokazooUI: learning talent " .. name .. " (rank " .. (currentRank + 1) .. ", target " .. targetRank .. ")")
    LearnTalent(tab, index)
    return true
end

local function ScheduleAutoTalentPick()
    if autoTalentPending then
        return
    end

    autoTalentPending = true
    C_Timer.After(AUTO_TALENT_DEBOUNCE_SECONDS, function()
        autoTalentPending = false
        LearnNextTalentIfAny()
    end)
end

frame:SetScript("OnEvent", function(self, event, ...)
    if event == "CHAT_MSG_WHISPER" then
        lastWhisperTime = GetTime()
    end

    if event == "CHARACTER_POINTS_CHANGED" or event == "PLAYER_LEVEL_UP"
        or event == "PLAYER_ENTERING_WORLD" or event == "PLAYER_REGEN_ENABLED" then
        ScheduleAutoTalentPick()
    end

    if event == "LOOT_BIND_CONFIRM" then
        -- Looting an item that's about to bind to the player (or, if
        -- already bound, still tradeable to the group) doesn't loot it
        -- immediately -- Blizzard's default UI intercepts this event and
        -- throws up a Yes/No StaticPopup ("LOOT_BIND") asking the player to
        -- confirm, which blocks the loot until something clicks it. There's
        -- no CVar to suppress that dialog, and we always want "Yes" here, so
        -- auto-confirm every time instead.
        --
        -- ConfirmLootSlot(lootSlot) is exactly what StaticPopupDialogs
        -- ["LOOT_BIND"].OnAccept does -- we just call it directly rather
        -- than finding and clicking the dialog. (Reference: KyrosKrane
        -- Sylvanblade's "Annoying Pop-up Remover" addon, module_loot.lua,
        -- which hides the StaticPopup and invokes its OnAccept; same net
        -- effect, fewer moving parts since we don't need its
        -- show/hide-state bookkeeping -- this always says yes.)
        local lootSlot = ...
        if lootSlot then
            -- Our frame registers for this event after Blizzard's default UI
            -- does (addons load after the built-in UI), so by the time we see
            -- it the popup has typically already been shown. Hide it too, or
            -- it lingers on screen as a stray dialog even though the loot
            -- itself already completed.
            StaticPopup_Hide("LOOT_BIND")

            -- Must be deferred to the next frame -- calling ConfirmLootSlot
            -- synchronously, still inside this same LOOT_BIND_CONFIRM
            -- dispatch, silently did not confirm the loot (confirmed by
            -- testing in-game). Matches what the reference addon
            -- (AnnoyingPopupRemover's module_loot.lua) actually does via
            -- RunNextFrame rather than calling it inline.
            RunNextFrame(function() ConfirmLootSlot(lootSlot) end)
        end
    end

    if event == "BAG_UPDATE_DELAYED" or event == "PLAYER_REGEN_ENABLED" then
        ScheduleAutoEquipScan()
    end

    if event == "EQUIP_BIND_CONFIRM" then
        -- Same idea as LOOT_BIND_CONFIRM above: Blizzard's UI shows a Yes/No
        -- StaticPopup ("EQUIP_BIND") and holds the equip
        -- until it's accepted; that popup's OnAccept is EquipPendingItem(slot).
        -- Only auto-accepted for an equip EquipBestUpgradeIfBetter() just
        -- started. The exact event args on this client build aren't verified
        -- -- AUTO_EQUIP_DEBUG prints them.
        local slot = ...
        AutoEquipDebugPrint(event .. " slot=" .. tostring(slot) .. ", lastAutoEquipTime=" ..
            tostring(lastAutoEquipTime) .. ", now=" .. GetTime())
        if slot and lastAutoEquipTime and (GetTime() - lastAutoEquipTime) <= AUTO_EQUIP_BIND_CONFIRM_WINDOW_SECONDS then
            lastAutoEquipTime = nil
            StaticPopup_Hide("EQUIP_BIND")
            -- Deferred a frame for the same reason ConfirmLootSlot is above.
            RunNextFrame(function() EquipPendingItem(slot) end)
        end
    end

    if event == "GOSSIP_SHOW" then
        -- Class trainers open a gossip menu first; pick its training
        -- option (FindTrainerGossipOption,
        -- WoWFunctions.lua) so the trainer window opens on its own. Hold
        -- Shift while right-clicking the NPC to skip this and get the menu
        -- as normal (e.g. to unlearn talents). Also skipped while auto-train
        -- is off in /yyconfig, so the trainer's quests stay reachable.
        if IsAutoTrainSkillsEnabled() and not IsShiftKeyDown() then
            local option, index = FindTrainerGossipOption()
            if option then
                -- Deferred a frame like ConfirmLootSlot/EquipPendingItem above.
                RunNextFrame(function()
                    if option.gossipOptionID then
                        C_GossipInfo.SelectOption(option.gossipOptionID)
                    elseif C_GossipInfo.SelectOptionByIndex then
                        C_GossipInfo.SelectOptionByIndex(option.orderIndex or index)
                    end
                end)
            end
        end
    end

    if event == "TRAINER_SHOW" then
        autoTrainGeneration = autoTrainGeneration + 1
        local generation = autoTrainGeneration

        -- Shift skips it, same as the gossip auto-pick above.
        if not IsAutoTrainSkillsEnabled() then
            AutoTrainDebugPrint("TRAINER_SHOW: auto-train is OFF in /yyconfig")
        elseif IsShiftKeyDown() then
            AutoTrainDebugPrint("TRAINER_SHOW: Shift held -- skipping")
        elseif not IsClassTrainerOpen() then
            AutoTrainDebugPrint("TRAINER_SHOW: profession trainer -- skipping")
        else
            AutoTrainDebugPrint("TRAINER_SHOW (generation " .. generation .. ")")
            C_Timer.After(AUTO_TRAIN_TICK_SECONDS, function()
                RunAutoTrainTick(generation, 0, 0)
            end)
        end
    end

    if event == "TRAINER_CLOSED" then
        autoTrainGeneration = autoTrainGeneration + 1
    end

    if event == "MERCHANT_SHOW" then
        -- New generation whether or not auto-sell/auto-repair are even
        -- enabled, so a stray tick from an earlier merchant visit can never
        -- bleed into this one.
        autoSellGeneration = autoSellGeneration + 1
        local generation = autoSellGeneration

        -- An empty queue (auto-sell off, or nothing to sell) still runs the
        -- chain below -- it's what gets the repair check (FinishAutoSellVisit,
        -- reached via SellNextAutoSellQueueItem's index > #queue branch) the
        -- same MerchantFrame-shown wait selling gets, instead of a second,
        -- unverified timing path.
        local queue = {}
        if IsAutoSellEnabled() then
            queue = FindAutoSellQueue()
        end

        AutoSellDebugPrint("MERCHANT_SHOW (generation " .. generation ..
            "), autoSellMode=" .. tostring(GetAutoSellMode()) ..
            ", autoRepair=" .. tostring(IsAutoRepairEnabled()) ..
            ", queued=" .. #queue ..
            ", MerchantFrame shown=" .. tostring(MerchantFrame and MerchantFrame:IsShown()))

        -- Auto-sell off and auto-repair off means there's nothing this feature would ever do
        -- at this merchant -- skip the MerchantFrame-shown wait/retry loop
        -- entirely rather than polling for up to MERCHANT_NOT_SHOWN_MAX_RETRIES
        -- ticks for no reason every time a merchant window opens.
        if IsAutoSellEnabled() or IsAutoRepairEnabled() then
            SellNextAutoSellQueueItem(queue, 1, generation)
        else
            AutoSellDebugPrint("auto-sell and auto-repair are both OFF -- doing nothing")
        end
    end

    if event == "MERCHANT_CLOSED" then
        -- Invalidate any in-flight sell chain -- see the comment above
        -- SellNextAutoSellQueueItem.
        autoSellGeneration = autoSellGeneration + 1
        AutoSellDebugPrint("MERCHANT_CLOSED (generation now " .. autoSellGeneration ..
            ") -- any in-flight sell chain is now stale")

        -- Auto-equip is skipped while a merchant is open (see
        -- EquipBestUpgradeIfBetter), so catch up on anything it missed.
        ScheduleAutoEquipScan()
    end

    -- Entering combat counts as combat activity: starts the stalemate clock
    -- fresh for this fight (see COMBAT_STALEMATE_SECONDS above).
    if event == "PLAYER_REGEN_DISABLED" then
        lastCombatActivityTime = GetTime()
        combatStalemateAnnounced = false
        -- Starts a new fight for HasTakenDamageThisCombat().
        combatStartTime = GetTime()
    end

    if event == "UNIT_SPELLCAST_SUCCEEDED" then
        lastSpellCastTime = GetTime()
    end

    -- Player took a hit -- see DAMAGE_BEFORE_COMBAT_GRACE_SECONDS above.
    -- pcall'd because on Midnight-rules clients the args may be secret values,
    -- and comparing a secret throws.
    if event == "UNIT_COMBAT" then
        local unitTarget, action, flagText, amount, schoolMask = ...
        local ok, err = pcall(function()
            if DAMAGE_TAKEN_DEBUG or FIRE_DAMAGE_DEBUG then
                local function describe(v)
                    if issecretvalue and issecretvalue(v) then return "<secret>" end
                    return tostring(v)
                end
                print(string.format("YoyokazooUI UNIT_COMBAT: t=%.2f unit=%s action=%s flag=%s amount=%s school=%s inCombat=%s",
                    GetTime(), describe(unitTarget), describe(action), describe(flagText), describe(amount),
                    describe(schoolMask), tostring(UnitAffectingCombat("player"))))
            end
            if unitTarget == "player" and action == "WOUND" then
                lastDamageTakenTime = GetTime()
                if not UnitAffectingCombat("player") and schoolMask == FIRE_SCHOOL_MASK then
                    lastOutOfCombatFireDamageTime = GetTime()
                end
            end
        end)
        if not ok and DAMAGE_TAKEN_DEBUG then
            print("YoyokazooUI: UNIT_COMBAT handler error: " .. tostring(err))
        end
    end

    if event == "COMBAT_LOG_EVENT_UNFILTERED" then
        local _, subevent, _, sourceGUID, _, _, _, destGUID, _, _, _, missType = CombatLogGetCurrentEventInfo()

        -- SWING_MISSED's missType is the 12th return value (grabbed directly above).
        -- SPELL_MISSED/RANGE_MISSED/SPELL_PERIODIC_MISSED have spellId/spellName/
        -- spellSchool ahead of it in the documented combat-log arg layout, so their
        -- missType lands 3 slots later (index 15) -- re-fetch for those instead of
        -- trusting the SWING_MISSED-shaped unpack above.
        if subevent == "SPELL_MISSED" or subevent == "RANGE_MISSED" or subevent == "SPELL_PERIODIC_MISSED" then
            missType = select(15, CombatLogGetCurrentEventInfo())
        end

        if FIRE_DAMAGE_DEBUG and subevent:find("_DAMAGE$") and destGUID == UnitGUID("player") then
            local info = { CombatLogGetCurrentEventInfo() }
            local parts = {}
            for i = 12, #info do
                parts[#parts + 1] = i .. "=" .. tostring(info[i])
            end
            print(string.format("YoyokazooUI CLEU: t=%.2f %s src=%s inCombat=%s %s",
                GetTime(), tostring(subevent), tostring(info[5]),
                tostring(UnitAffectingCombat("player")), table.concat(parts, " ")))
        end

        if missType == "EVADE" and sourceGUID == UnitGUID("player") then
            lastEvadeTime = GetTime()
        end

        if subevent == "SPELL_MISSED" and sourceGUID == UnitGUID("player") then
            if SPELL_RESIST_DEBUG then
                print(string.format("YoyokazooUI spell miss: t=%.2f missType=%s", GetTime(), tostring(missType)))
            end
            if missType == "RESIST" then
                lastSpellResistTime = GetTime()
            end
        end

        -- Any damage or (non-EVADE) miss to or from the player/pet means the
        -- fight is actually happening -- see COMBAT_STALEMATE_SECONDS above.
        -- Suffix match rather than an explicit list so SWING_/RANGE_/SPELL_/
        -- SPELL_PERIODIC_/DAMAGE_SHIELD etc. are all covered.
        local isDamageOrMiss = subevent:find("_DAMAGE$") or subevent:find("_MISSED$")
        if isDamageOrMiss and missType ~= "EVADE" then
            local playerGUID = UnitGUID("player")
            local petGUID = UnitGUID("pet")
            local involvesUs = sourceGUID == playerGUID or destGUID == playerGUID
                or (petGUID and (sourceGUID == petGUID or destGUID == petGUID))
            if involvesUs then
                lastCombatActivityTime = GetTime()
                if COMBAT_STALEMATE_DEBUG then
                    print("YoyokazooUI combat activity: " .. tostring(subevent) .. " " .. tostring(missType))
                end
            end
        end
    end

    if event == "PLAYER_ENTERING_WORLD" then
        -- If we're already mid-combat when the addon loads (e.g. /reload while
        -- stuck), PLAYER_REGEN_DISABLED already fired before we were listening --
        -- start the stalemate clock from here instead so it can still trip.
        if UnitAffectingCombat("player") and not lastCombatActivityTime then
            lastCombatActivityTime = GetTime()
        end
        -- Same for HasTakenDamageThisCombat(): any hit before the reload is
        -- unknown, so it reads false until the next one lands.
        if UnitAffectingCombat("player") and not combatStartTime then
            combatStartTime = GetTime()
        end

        -- Same as typing /console cameraDistanceMaxZoomFactor 2.6. pcall'd so a
        -- client that rejects it can't abort the rest of this handler.
        local zoomOk, zoomErr = pcall(SetCVar, "cameraDistanceMaxZoomFactor", CAMERA_MAX_ZOOM_FACTOR)
        if not zoomOk then
            print("YoyokazooUI: couldn't set cameraDistanceMaxZoomFactor: " .. tostring(zoomErr))
        end

        xpTracker.startLevel = UnitLevel("player")
        xpTracker.startXP    = UnitXP("player")
        xpTracker.currentXP  = xpTracker.startXP
        xpTracker.totalGained = 0
        xpTracker.startTime   = GetTime()

        -- Alert if enemy nameplates are on, since they're needed to count attackers
        local nameplateShowEnemies = AreEnemyNameplatesTurnedOn()
        if not nameplateShowEnemies then
            UIErrorsFrame:AddMessage("Enemy nameplates are off! Turn them on!", 1, 0, 0, nil, 15)
        end

        -- Alert if the target-finding macro is missing -- /yytarget rewrites its
        -- body per route but never creates it (see SetTargetMacroMobs())
        if IsTargetMacroMissing() then
            local message = "No \"" .. TARGET_MACRO_NAME .. "\" macro! Create one!"
            UIErrorsFrame:AddMessage(message, 1, 0, 0, nil, 15)
            print("|cffff0000YoyokazooUI: " .. message .. "|r")
        end

        -- Alert if WoW's own Key Bindings menu already claims a modifier+key combo one
        -- of our macros relies on to pick its alternate [mod:...] cast -- Ctrl+4
        -- (WowInput.WARRIOR_CTRL_SWEEPING_STRIKES, Warrior-only, Sweeping Strikes) and
        -- every Shift+<key> (WowInput.cs's SHIFT_* consts -- 1/8/9/0/-/= shared across
        -- every class via the "Common" region, 2-7 used by whichever class is
        -- currently playing, so checked unconditionally rather than gated by class --
        -- an unrelated binding sitting on e.g. Shift+6 would still break a Shaman/
        -- Warlock macro if that class is played later without a relog). Free
        -- (unbound) is the correct/working state for all of these, which is the
        -- opposite of the nameplate check above -- so unlike that one, this only
        -- alerts (red, toast + chat) on the bad case (bound to something) -- silent
        -- otherwise, since PLAYER_ENTERING_WORLD fires on every zone change/loading
        -- screen and a print on the good case every single time would just be chat
        -- spam. FindBoundKeysMessage (WoWFunctions.lua) does the actual lookup,
        -- shared across both checks below -- see its own comment for why any of this
        -- matters (WoW's own binding intercepts the keypress before the macro ever
        -- sees it, so whatever's gated on that modifier silently never fires --
        -- confirmed live as the actual failure mode for Ctrl+4).
        local function AlertKeyBindingCollision(message)
            -- Also printed to chat, not just the UIErrorsFrame toast -- the toast is
            -- gone in a few seconds and easy to miss/misread, chat stays scrollable.
            UIErrorsFrame:AddMessage(message, 1, 0, 0, nil, 15)
            print("|cffff0000YoyokazooUI:|r " .. message)
        end

        local NUMBER_ROW_KEYS = {
            { display = "1", lookup = "1" },
            { display = "2", lookup = "2" },
            { display = "3", lookup = "3" },
            { display = "4", lookup = "4" },
            { display = "5", lookup = "5" },
            { display = "6", lookup = "6" },
            { display = "7", lookup = "7" },
            { display = "8", lookup = "8" },
            { display = "9", lookup = "9" },
            { display = "0", lookup = "0" },
            { display = "-", lookup = "-" },
            { display = "=", lookup = "=" },
        }

        local _, classFile = UnitClass("player")
        if classFile == "WARRIOR" then
            local ctrl4Message = FindBoundKeysMessage("CTRL", "Ctrl", { { display = "4", lookup = "4" } })
            if ctrl4Message ~= "" then
                AlertKeyBindingCollision(ctrl4Message .. " -- Sweeping Strikes won't cast!")
            end
        end

        local shiftMessage = FindBoundKeysMessage("SHIFT", "Shift", NUMBER_ROW_KEYS)
        if shiftMessage ~= "" then
            AlertKeyBindingCollision("Shift keys bound, macros won't work: " .. shiftMessage)
        end


        print("XP session started. Level:", xpTracker.startLevel, "XP:", xpTracker.startXP)

        -- InitializeIndicators() (human-only debug overlay) and InitializePixelRow()
        -- (the ONLY thing the C# bot actually reads) used to run back-to-back with no
        -- error isolation between them -- an uncaught Lua error building the debug
        -- frame would unwind straight out of this whole block, meaning
        -- InitializePixelRow() never even got called, silently freezing every decoded
        -- bot flag (combat state, HP%, casting, zone, all of it) for the rest of the
        -- session. Confirmed happening in testing (a bug in one of MultiBoolOne's
        -- inputs, read by InitializeIndicators()'s debug swatch, blocked
        -- InitializePixelRow() from ever running). pcall-isolating each one, with its
        -- own success flag, means a bug in the debug-only frame can never again take
        -- down the real one, and either one that fails keeps retrying on the next
        -- PLAYER_ENTERING_WORLD (zone change, death+release, hearth, /reload) instead
        -- of being stuck for the rest of the session.
        if not indicatorsInitialized then
            local ok, err = pcall(InitializeIndicators)
            if ok then
                indicatorsInitialized = true
            else
                print("YoyokazooUI: InitializeIndicators() failed, debug frame not built (will retry next PLAYER_ENTERING_WORLD): " .. tostring(err))
            end
        end

        if not pixelRowInitialized then
            local ok, err = pcall(InitializePixelRow)
            if ok then
                pixelRowInitialized = true
            else
                print("YoyokazooUI: InitializePixelRow() failed -- the bot's pixel row was NOT built (will retry next PLAYER_ENTERING_WORLD): " .. tostring(err))
            end
        end

        ApplyDebugFrameVisibility()
    end

    if event == "PLAYER_XP_UPDATE" then
        local newXP = UnitXP("player")
        local diff = newXP - xpTracker.currentXP

        -- Normal XP gain
        if diff > 0 then
            xpTracker.totalGained = xpTracker.totalGained + diff
            print("Gained:", diff, "XP | Session total:", xpTracker.totalGained)
            PrintXpPerHour("XP gain.", xpTracker.startTime, xpTracker.totalGained)
        end

        xpTracker.currentXP = newXP
    end

    if event == "PLAYER_LEVEL_UP" then
        local level = ...

        print("Level up! Now level", level)
        print("Total session XP so far:", xpTracker.totalGained)

        -- Reset xp/hour, since it'll change level to level
        xpTracker.startXP    = UnitXP("player")
        xpTracker.currentXP  = xpTracker.startXP
        xpTracker.totalGained = 0
        xpTracker.startTime   = GetTime()
    end
end)

function HasUnseenWhisper()
    if not lastWhisperTime then
        return false
    end

    return (GetTime() - lastWhisperTime) <= UNSEEN_WINDOW_SECONDS
end

-- True for EVADE_WINDOW_SECONDS after the player's own attack last drew an
-- EVADE miss against the current target -- i.e. the target is (or very
-- recently was) stuck evading, e.g. leashed on the other side of terrain it
-- can't path across. See COMBAT_LOG_EVENT_UNFILTERED handling above.
function HasRecentTargetEvade()
    if not lastEvadeTime then
        return false
    end

    return (GetTime() - lastEvadeTime) <= EVADE_WINDOW_SECONDS
end

-- True once we've been in combat for COMBAT_STALEMATE_SECONDS with no damage/
-- miss combat-log event involving us in that time -- i.e. aggroed by something
-- that can't reach us (or that we can't reach). Goes false again the moment
-- combat drops or a real hit lands. See the COMBAT_STALEMATE_SECONDS comment
-- at the top of this file, and PLAYER_REGEN_DISABLED/COMBAT_LOG_EVENT_UNFILTERED
-- handling above.
function IsCombatStalemate()
    -- Without the combat log nothing ever refreshes lastCombatActivityTime
    -- after combat starts, so every fight would read as a stalemate after
    -- 30s (and the bot would log out mid-fight). Disabled instead.
    if not COMBAT_LOG_AVAILABLE then
        return false
    end

    if not UnitAffectingCombat("player") or not lastCombatActivityTime then
        return false
    end

    local secondsSinceActivity = GetTime() - lastCombatActivityTime
    local isStalemate = secondsSinceActivity > COMBAT_STALEMATE_SECONDS

    -- One-shot chat line the first time it flips, so it's visible in-game
    -- (and in the chat log) why the bot logged out.
    if isStalemate and not combatStalemateAnnounced then
        combatStalemateAnnounced = true
        print(string.format("YoyokazooUI: combat stalemate -- in combat but no damage/miss events for %.0fs", secondsSinceActivity))
    end

    return isStalemate
end

-- Sticky per-fight flag: false when combat starts (PLAYER_REGEN_DISABLED),
-- true from the first UNIT_COMBAT "WOUND" on the player, and it stays true
-- (even after combat drops) until the next fight starts. False before the
-- first fight of the session. See DAMAGE_BEFORE_COMBAT_GRACE_SECONDS above.
function HasTakenDamageThisCombat()
    if not combatStartTime or not lastDamageTakenTime then
        return false
    end
    return lastDamageTakenTime >= combatStartTime - DAMAGE_BEFORE_COMBAT_GRACE_SECONDS
end

function IsStandingInFire()
    return lastOutOfCombatFireDamageTime ~= nil
        and GetTime() - lastOutOfCombatFireDamageTime <= STANDING_IN_FIRE_WINDOW_SECONDS
end

-- True for SPELL_RESIST_WINDOW_SECONDS after a spell was resisted (see that
-- constant above). Another resist inside the window restarts it.
function HasRecentSpellResist()
    return lastSpellResistTime ~= nil
        and GetTime() - lastSpellResistTime <= SPELL_RESIST_WINDOW_SECONDS
end

-- True for SPELL_CAST_WINDOW_SECONDS after one of our casts succeeds (see that
-- constant above).
function HasRecentSpellCast()
    return lastSpellCastTime ~= nil
        and GetTime() - lastSpellCastTime <= SPELL_CAST_WINDOW_SECONDS
end

-- /yydebug toggles the debug frame (InitializeIndicators()'s YoyokazooUIFrame,
-- not the pixel row -- that one always runs). The choice is
-- saved into YoyokazooUIDB.debugFrameEnabled, so it persists across logout/
-- reload instead of resetting to on every session.
SLASH_YYDEBUG1 = "/yydebug"
SlashCmdList["YYDEBUG"] = function()
    YoyokazooUIDB.debugFrameEnabled = not YoyokazooUIDB.debugFrameEnabled
    ApplyDebugFrameVisibility()
    print("YoyokazooUI: debug frame " .. (YoyokazooUIDB.debugFrameEnabled and "ON" or "OFF") .. " (saved).")
end

-- /yysell is a debug command for the auto-sell/auto-repair path (see
-- AUTO_SELL_DEBUG in WoWFunctions.lua): it runs the same FindAutoSellQueue()
-- bag scan the MERCHANT_SHOW handler runs, printing what it saw in every
-- occupied slot and what it would sell -- but never sells anything, and never
-- repairs anything. Usable anywhere, with no merchant open, so "does the scan
-- find my junk?" can be answered separately from "does the selling work?".
-- It also reports the pieces around the scan that can independently be
-- wrong: both /yyconfig toggles, whether this addon's frame is actually
-- registered for MERCHANT_SHOW, whether the MerchantFrame is up right now,
-- and (if a merchant is open) whether it can repair and what that would
-- currently cost. "/yysell allowlist" or "/yysell blocklist" previews that
-- mode instead of the current /yyconfig one.
-- /yycd            -> toggle watching the class's GCD probe spell (GetGCDProbeSpell())
-- /yycd <spellId>  -> toggle watching that spell's cooldown
-- /yycd off        -> stop watching everything
-- Debug-only: see the cooldown watcher in WoWFunctions.lua.
SLASH_YYCD1 = "/yycd"
SlashCmdList["YYCD"] = function(msg)
    local arg = strtrim(msg or ""):lower()
    if arg == "off" then
        StopCooldownWatch()
        return
    end

    local spellId = (arg == "") and GetGCDProbeSpell() or tonumber(arg)
    if not spellId then
        print("YoyokazooUI: usage: /yycd [spellId | off]")
        return
    end
    ToggleCooldownWatchSpell(spellId)
end

SLASH_YYSELL1 = "/yysell"
SlashCmdList["YYSELL"] = function(msg)
    local mode = GetAutoSellMode()
    local requested = strtrim(msg or ""):lower()
    for _, choice in ipairs(AUTO_SELL_MODE_CHOICES) do
        if choice.id == requested then
            mode = requested
        end
    end

    print("YoyokazooUI: auto-sell dry run (mode " .. mode .. ") --")
    print("  autoSellMode (/yyconfig) = " .. tostring(GetAutoSellMode()))
    print("  autoRepairEnabled (/yyconfig) = " .. tostring(IsAutoRepairEnabled()))
    print("  registered for MERCHANT_SHOW = " .. tostring(frame:IsEventRegistered("MERCHANT_SHOW")))
    print("  MerchantFrame shown = " .. tostring(MerchantFrame and MerchantFrame:IsShown()))
    if CanMerchantRepair and CanMerchantRepair() then
        print("  CanMerchantRepair = true, GetRepairAllCost = " .. tostring(GetRepairAllCost()))
    else
        print("  CanMerchantRepair = false (or no merchant open)")
    end

    -- Force the per-slot dumps on for this one scan even if AUTO_SELL_DEBUG is
    -- off -- printing them is the entire point of asking for it by hand.
    local wasDebug = AUTO_SELL_DEBUG
    AUTO_SELL_DEBUG = true
    local queue = FindAutoSellQueue(mode)
    AUTO_SELL_DEBUG = wasDebug

    print("  would sell " .. #queue .. " slot(s) (nothing was sold)")
    if mode == "off" then
        print("  (try /yysell allowlist or /yysell blocklist to preview a mode)")
    end
end

-- /yyequip is a debug dry run of auto-equip, same idea as /yysell above: runs
-- FindBestEquipmentUpgrade() with AUTO_EQUIP_DEBUG forced on, printing every
-- bag item's stats/score/skip reason and the upgrade it would pick -- but
-- never equips anything.
-- /yyspells: debug-only spell data dump for rebuilding a class's trainer
-- table (see DumpSpellData() in WoWFunctions.lua). Run it with a class
-- trainer window open to include the trainer's rows, then /reload so the
-- dump is written to the SavedVariables file on disk.
SLASH_YYSPELLS1 = "/yyspells"
SlashCmdList["YYSPELLS"] = function()
    local count = DumpSpellData()
    print("YoyokazooUI: spell dump collected (" .. count .. " lines) into YoyokazooUIDB.spellDump -- /reload to write it to disk.")
end

SLASH_YYEQUIP1 = "/yyequip"
SlashCmdList["YYEQUIP"] = function()
    print("YoyokazooUI: auto-equip dry run --")
    print("  autoEquipUpgrades (/yyconfig) = " .. tostring(IsAutoEquipUpgradesEnabled()))
    local hasWeights, classFile = HasAutoEquipStatWeights()
    if not hasWeights then
        print("  WARNING: no AUTO_EQUIP_STAT_WEIGHTS entry for class " .. tostring(classFile) ..
            " -- every item scores 0, so gear is never upgraded (bags still are)")
    end

    local wasDebug = AUTO_EQUIP_DEBUG
    AUTO_EQUIP_DEBUG = true
    local bagToEquip = FindBagToEquip()
    local upgrade = FindBestEquipmentUpgrade()
    AUTO_EQUIP_DEBUG = wasDebug

    if bagToEquip then
        print("  would equip bag " .. bagToEquip.itemLink .. " (" .. bagToEquip.numSlots .. " slots) into inventory slot " ..
            bagToEquip.inventorySlot .. (bagToEquip.replacing and (" replacing " .. bagToEquip.replacing) or " (empty)") ..
            " (nothing was equipped)")
    else
        print("  no bag to equip")
    end

    if upgrade then
        print("  would equip " .. upgrade.itemLink .. " into inventory slot " .. upgrade.inventorySlot ..
            " (score +" .. upgrade.gain .. ") (nothing was equipped)")
    else
        print("  no upgrade found")
    end
end

-- /yytarget Mottled,Scorpid rewrites the "0 Targ" target-finding macro's
-- /target lines (SetTargetMacroMobs(), WoWFunctions.lua). Typed by the bot
-- itself once it has picked a farming route (WowFarmingConfiguration.TargetMacroMobNames).
SLASH_YYTRAIN1 = "/yytrain"
SlashCmdList["YYTRAIN"] = function()
    PrintTrainerSpellDebug()
end

-- /yybuff [buff name]: debug-only. Probes every buff-lookup API for one buff
-- (default Battle Shout, all ranks) and prints what each returned -- see
-- DebugBuffRead() in WoWFunctions.lua. Run it in and out of combat to compare.
SLASH_YYBUFF1 = "/yybuff"
SlashCmdList["YYBUFF"] = function(msg)
    DebugBuffRead(msg and strtrim(msg) or nil)
end

SLASH_YYTARGET1 = "/yytarget"
SlashCmdList["YYTARGET"] = function(msg)
    local ok, reason = SetTargetMacroMobs(msg)
    if ok then
        print("YoyokazooUI: " .. TARGET_MACRO_NAME .. " macro now targets: " .. msg)
    else
        print("YoyokazooUI: couldn't update " .. TARGET_MACRO_NAME .. " macro: " .. reason)
    end
end

-- /yyconfig toggles the run-specific settings menu (CreateSettingsMenu(), UIFunctions.lua)
-- -- "log out on low dynamite"/"log out on full bags"/"auto-sell mode"/"auto-repair"/
-- "auto-equip upgrades"/"auto-train skills"/"dynamite item"/"healing potion"/"desired world buff", plus the one-shot "Create Macros"/"Apply Initial
-- Settings" buttons, for now; more can be added to the
-- options list below as they come up. Built once, lazily, on first use rather than
-- unconditionally at load time like the debug frame above, since there's no reason to pay
-- for it on a run that never opens the menu.
local settingsMenu = nil

SLASH_YYCONFIG1 = "/yyconfig"
SlashCmdList["YYCONFIG"] = function()
    if not settingsMenu then
        settingsMenu = CreateSettingsMenu({
            {
                label = "Log out on low dynamite",
                get = IsLogoutOnLowDynamiteEnabled,
                set = function(value)
                    YoyokazooUIDB.logoutOnLowDynamite = value
                    print("YoyokazooUI: Log out on low dynamite " .. (value and "ON" or "OFF") .. " (saved).")
                end,
            },
            {
                label = "Log out on full bags",
                get = IsLogoutOnFullBagsEnabled,
                set = function(value)
                    YoyokazooUIDB.logoutOnFullBags = value
                    print("YoyokazooUI: Log out on full bags " .. (value and "ON" or "OFF") .. " (saved).")
                end,
            },
            {
                label = "Auto-sell",
                type = "selector",
                choices = AUTO_SELL_MODE_CHOICES,
                get = GetAutoSellMode,
                set = function(id)
                    YoyokazooUIDB.autoSellMode = id

                    local chosenLabel = tostring(id)
                    for _, choice in ipairs(AUTO_SELL_MODE_CHOICES) do
                        if choice.id == id then
                            chosenLabel = choice.label
                            break
                        end
                    end
                    print("YoyokazooUI: Auto-sell set to " .. chosenLabel .. " (saved).")
                end,
            },
            {
                label = "Auto-repair",
                get = IsAutoRepairEnabled,
                set = function(value)
                    YoyokazooUIDB.autoRepairEnabled = value
                    print("YoyokazooUI: Auto-repair " .. (value and "ON" or "OFF") .. " (saved).")
                end,
            },
            {
                label = "Auto-equip upgrades",
                get = IsAutoEquipUpgradesEnabled,
                set = function(value)
                    YoyokazooUIDB.autoEquipUpgrades = value
                    print("YoyokazooUI: Auto-equip upgrades " .. (value and "ON" or "OFF") .. " (saved).")
                end,
            },
            {
                label = "Auto-train skills",
                get = IsAutoTrainSkillsEnabled,
                set = function(value)
                    YoyokazooUIDB.autoTrainSkills = value
                    print("YoyokazooUI: Auto-train skills " .. (value and "ON" or "OFF") .. " (saved).")
                end,
            },
            {
                label = "Auto-pick talents",
                get = IsAutoPickTalentsEnabled,
                set = function(value)
                    YoyokazooUIDB.autoPickTalents = value
                    print("YoyokazooUI: Auto-pick talents " .. (value and "ON" or "OFF") .. " (saved).")
                    if value then
                        ScheduleAutoTalentPick()
                    end
                end,
            },
            {
                label = "Dynamite item",
                type = "selector",
                choices = DYNAMITE_ITEM_CHOICES,
                get = GetDynamiteItemId,
                set = function(id)
                    YoyokazooUIDB.dynamiteItemId = id

                    local chosenLabel = tostring(id)
                    for _, choice in ipairs(DYNAMITE_ITEM_CHOICES) do
                        if choice.id == id then
                            chosenLabel = choice.label
                            break
                        end
                    end
                    print("YoyokazooUI: Dynamite item set to " .. chosenLabel .. " (saved).")
                end,
            },
            {
                label = "Healing potion",
                type = "selector",
                choices = HEALING_POTION_ITEM_CHOICES,
                get = GetHealingPotionItemId,
                set = function(id)
                    YoyokazooUIDB.healingPotionItemId = id

                    local chosenLabel = tostring(id)
                    for _, choice in ipairs(HEALING_POTION_ITEM_CHOICES) do
                        if choice.id == id then
                            chosenLabel = choice.label
                            break
                        end
                    end
                    print("YoyokazooUI: Healing potion set to " .. chosenLabel .. " (saved).")
                end,
            },
            {
                label = "Desired world buff",
                type = "selector",
                choices = WORLD_BUFF_CHOICES,
                get = GetDesiredWorldBuffId,
                set = function(id)
                    YoyokazooUIDB.desiredWorldBuffId = id

                    local chosenLabel = tostring(id)
                    for _, choice in ipairs(WORLD_BUFF_CHOICES) do
                        if choice.id == id then
                            chosenLabel = choice.label
                            break
                        end
                    end
                    print("YoyokazooUI: Desired world buff set to " .. chosenLabel .. " (saved).")
                end,
            },
            {
                label = "Create Macros",
                type = "button",
                onClick = CreateOrUpdateMacros,
            },
            {
                label = "Apply Initial Settings",
                type = "button",
                onClick = ApplyInitialSettings,
            },
        })
    end

    if settingsMenu:IsShown() then
        settingsMenu:Hide()
    else
        settingsMenu:Show()
    end
end