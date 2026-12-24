------------------------------------------------------------
-- Rogue-specific game-state checks, and Rogue's Class pixel-row field
-- lists (ROGUE_CLASS_BOOL_ONE/TWO_FIELDS), decoded on the C# side by
-- WowRogueClassState in the same order. Stub -- only CanThrowAtTarget and combo points so far.
------------------------------------------------------------

-- Class trainer spells -- same shape as WARRIOR_TRAINER_SPELLS
-- (WarriorFunctions.lua). Levels 1-60, generated from a /yyspells dump of a
-- WoW Forever (client 1.60.1) Rogue trainer -- every row the trainer lists,
-- with its real level, cost, and spell ID. Forever adds Poised, Shank, Death
-- Mark and Mutilate as trainer spells. To refresh it, re-run /yyspells at a
-- trainer and regenerate from the dump rather than editing by hand. Rank
-- labels are inferred from row order.
--
-- Absent (not trainer rows): starting spells (Sinister Strike/Eviscerate
-- rank 1) and quest-granted poisons (Instant Poison rank 1).
ROGUE_TRAINER_SPELLS = {
    { level = 1,  name = "Stealth",                spellId = 1784,    cost = 10 },
    { level = 4,  name = "Backstab",               spellId = 53,      cost = 100 },
    { level = 4,  name = "Pick Pocket",            spellId = 921,     cost = 100 },
    { level = 6,  name = "Gouge",                  spellId = 1776,    cost = 100 },
    { level = 6,  name = "Sinister Strike (R2)",   spellId = 1757,    cost = 100 },
    { level = 8,  name = "Evasion",                spellId = 5277,    cost = 200 },
    { level = 8,  name = "Eviscerate (R2)",        spellId = 6760,    cost = 200 },
    { level = 10, name = "Dual Wield",             spellId = 674,     cost = 300 },
    { level = 10, name = "Sap",                    spellId = 6770,    cost = 300 },
    { level = 10, name = "Slice and Dice",         spellId = 5171,    cost = 300 },
    { level = 10, name = "Sprint",                 spellId = 2983,    cost = 300 },
    { level = 12, name = "Backstab (R2)",          spellId = 2589,    cost = 900 },
    { level = 12, name = "Kick",                   spellId = 1766,    cost = 900 },
    { level = 12, name = "Parry",                  spellId = 3127,    cost = 900 },
    { level = 14, name = "Expose Armor",           spellId = 8647,    cost = 1100 },
    { level = 14, name = "Garrote",                spellId = 703,     cost = 1100 },
    { level = 14, name = "Sinister Strike (R3)",   spellId = 1758,    cost = 1100 },
    { level = 16, name = "Eviscerate (R3)",        spellId = 6761,    cost = 1500 },
    { level = 16, name = "Feint",                  spellId = 1966,    cost = 1500 },
    { level = 16, name = "Pick Lock",              spellId = 1804,    cost = 1500 },
    { level = 18, name = "Ambush",                 spellId = 8676,    cost = 1600 },
    { level = 18, name = "Gouge (R2)",             spellId = 1777,    cost = 1600 },
    { level = 18, name = "Poised",                 spellId = 1328825, cost = 2200 },
    { level = 20, name = "Backstab (R3)",          spellId = 2590,    cost = 4300 },
    { level = 20, name = "Crippling Poison",       spellId = 3420,    cost = 4300 },
    { level = 20, name = "Rupture",                spellId = 1943,    cost = 4300 },
    { level = 20, name = "Stealth (R2)",           spellId = 1785,    cost = 4300 },
    { level = 22, name = "Distract",               spellId = 1725,    cost = 4500 },
    { level = 22, name = "Garrote (R2)",           spellId = 8631,    cost = 4500 },
    { level = 22, name = "Sinister Strike (R4)",   spellId = 1759,    cost = 4500 },
    { level = 22, name = "Vanish",                 spellId = 1856,    cost = 4500 },
    { level = 24, name = "Detect Traps",           spellId = 2836,    cost = 6000 },
    { level = 24, name = "Eviscerate (R4)",        spellId = 6762,    cost = 6000 },
    { level = 24, name = "Mind-numbing Poison",    spellId = 5763,    cost = 6000 },
    { level = 24, name = "Shank",                  spellId = 1329283, cost = 6000 },
    { level = 26, name = "Ambush (R2)",            spellId = 8724,    cost = 7000 },
    { level = 26, name = "Cheap Shot",             spellId = 1833,    cost = 7000 },
    { level = 26, name = "Expose Armor (R2)",      spellId = 8649,    cost = 7000 },
    { level = 26, name = "Kick (R2)",              spellId = 1767,    cost = 7000 },
    { level = 28, name = "Backstab (R4)",          spellId = 2591,    cost = 8000 },
    { level = 28, name = "Feint (R2)",             spellId = 6768,    cost = 8000 },
    { level = 28, name = "Instant Poison II",      spellId = 8687,    cost = 8000 },
    { level = 28, name = "Rupture (R2)",           spellId = 8639,    cost = 8000 },
    { level = 28, name = "Sap (R2)",               spellId = 2070,    cost = 8000 },
    { level = 30, name = "Deadly Poison",          spellId = 2835,    cost = 9000 },
    { level = 30, name = "Disarm Trap",            spellId = 1842,    cost = 9000 },
    { level = 30, name = "Garrote (R3)",           spellId = 8632,    cost = 9000 },
    { level = 30, name = "Kidney Shot",            spellId = 408,     cost = 9000 },
    { level = 30, name = "Sinister Strike (R5)",   spellId = 1760,    cost = 9000 },
    { level = 32, name = "Eviscerate (R5)",        spellId = 8623,    cost = 13000 },
    { level = 32, name = "Gouge (R3)",             spellId = 8629,    cost = 13000 },
    { level = 32, name = "Wound Poison",           spellId = 13220,   cost = 13000 },
    { level = 34, name = "Ambush (R3)",            spellId = 8725,    cost = 14000 },
    { level = 34, name = "Blind",                  spellId = 2094,    cost = 14000 },
    { level = 34, name = "Blinding Powder",        spellId = 6510,    cost = 14000 },
    { level = 34, name = "Sprint (R2)",            spellId = 8696,    cost = 14000 },
    { level = 36, name = "Backstab (R5)",          spellId = 8721,    cost = 15000 },
    { level = 36, name = "Expose Armor (R3)",      spellId = 8650,    cost = 15000 },
    { level = 36, name = "Instant Poison III",     spellId = 8691,    cost = 15000 },
    { level = 36, name = "Rupture (R3)",           spellId = 8640,    cost = 15000 },
    { level = 38, name = "Deadly Poison II",       spellId = 2837,    cost = 16000 },
    { level = 38, name = "Garrote (R4)",           spellId = 8633,    cost = 16000 },
    { level = 38, name = "Mind-numbing Poison II", spellId = 8694,    cost = 16000 },
    { level = 38, name = "Sinister Strike (R6)",   spellId = 8621,    cost = 16000 },
    { level = 40, name = "Eviscerate (R6)",        spellId = 8624,    cost = 19000 },
    { level = 40, name = "Feint (R3)",             spellId = 8637,    cost = 19000 },
    { level = 40, name = "Safe Fall",              spellId = 1860,    cost = 19000 },
    { level = 40, name = "Stealth (R3)",           spellId = 1786,    cost = 19000 },
    { level = 40, name = "Wound Poison II",        spellId = 13228,   cost = 19000 },
    { level = 42, name = "Ambush (R4)",            spellId = 11267,   cost = 22000 },
    { level = 42, name = "Kick (R3)",              spellId = 1768,    cost = 22000 },
    { level = 42, name = "Slice and Dice (R2)",    spellId = 6774,    cost = 22000 },
    { level = 42, name = "Vanish (R2)",            spellId = 1857,    cost = 22000 },
    { level = 44, name = "Backstab (R6)",          spellId = 11279,   cost = 23000 },
    { level = 44, name = "Instant Poison IV",      spellId = 11341,   cost = 23000 },
    { level = 44, name = "Rupture (R4)",           spellId = 11273,   cost = 23000 },
    { level = 44, name = "Shank (R2)",             spellId = 1329549, cost = 23000 },
    { level = 46, name = "Deadly Poison III",      spellId = 11357,   cost = 25000 },
    { level = 46, name = "Expose Armor (R4)",      spellId = 11197,   cost = 25000 },
    { level = 46, name = "Garrote (R5)",           spellId = 11289,   cost = 25000 },
    { level = 46, name = "Gouge (R4)",             spellId = 11285,   cost = 25000 },
    { level = 46, name = "Sinister Strike (R7)",   spellId = 11293,   cost = 25000 },
    { level = 48, name = "Death Mark",             spellId = 1325756, cost = 43000 },
    { level = 48, name = "Eviscerate (R7)",        spellId = 11299,   cost = 43000 },
    { level = 48, name = "Sap (R3)",               spellId = 11297,   cost = 43000 },
    { level = 48, name = "Wound Poison III",       spellId = 13229,   cost = 43000 },
    { level = 50, name = "Ambush (R5)",            spellId = 11268,   cost = 44000 },
    { level = 50, name = "Crippling Poison II",    spellId = 3421,    cost = 44000 },
    { level = 50, name = "Kidney Shot (R2)",       spellId = 8643,    cost = 44000 },
    { level = 50, name = "Mutilate",               spellId = 1241582, cost = 44000 },
    { level = 52, name = "Backstab (R7)",          spellId = 11280,   cost = 45000 },
    { level = 52, name = "Feint (R4)",             spellId = 11303,   cost = 45000 },
    { level = 52, name = "Instant Poison V",       spellId = 11342,   cost = 45000 },
    { level = 52, name = "Mind-numbing Poison III",spellId = 11400,   cost = 45000 },
    { level = 52, name = "Rupture (R5)",           spellId = 11274,   cost = 45000 },
    { level = 54, name = "Deadly Poison IV",       spellId = 11358,   cost = 46000 },
    { level = 54, name = "Garrote (R6)",           spellId = 11290,   cost = 46000 },
    { level = 54, name = "Sinister Strike (R8)",   spellId = 11294,   cost = 46000 },
    { level = 56, name = "Death Mark (R2)",        spellId = 1325757, cost = 48000 },
    { level = 56, name = "Eviscerate (R8)",        spellId = 11300,   cost = 48000 },
    { level = 56, name = "Expose Armor (R5)",      spellId = 11198,   cost = 48000 },
    { level = 56, name = "Wound Poison IV",        spellId = 13230,   cost = 48000 },
    { level = 58, name = "Ambush (R6)",            spellId = 11269,   cost = 50000 },
    { level = 58, name = "Kick (R4)",              spellId = 1769,    cost = 50000 },
    { level = 58, name = "Sprint (R3)",            spellId = 11305,   cost = 50000 },
    { level = 60, name = "Backstab (R8)",          spellId = 11281,   cost = 51000 },
    { level = 60, name = "Death Mark (R3)",        spellId = 1325758, cost = 51000 },
    { level = 60, name = "Gouge (R5)",             spellId = 11286,   cost = 51000 },
    { level = 60, name = "Instant Poison VI",      spellId = 11343,   cost = 51000 },
    { level = 60, name = "Mutilate (R2)",          spellId = 1241584, cost = 51000 },
    { level = 60, name = "Rupture (R6)",           spellId = 11275,   cost = 51000 },
    { level = 60, name = "Stealth (R4)",           spellId = 1787,    cost = 51000 },
}

-- Throw (2764): Rogues pull with a thrown weapon instead of a bow/gun. The
-- thrown weapon used here has unlimited ammo, so there's no ammo check --
-- same shape as Warrior's CanShootTarget() (WarriorFunctions.lua): eligible
-- target, in Throw range, and off cooldown.
function CanThrowAtTarget()
    if not ShouldWeAttackTarget() then
        return false
    end

    return SpellIsInRangeAndCooledDown(2764)
end

-- Combo points on the current target (0-5; 0 with no target). Classic Era
-- keeps combo points per target and still has GetComboPoints(unit, target);
-- newer clients removed it in favor of UnitPower's ComboPoints power type
-- (4), so fall back to that. Returns 0 (with a one-time print) if the value
-- comes back secret -- we couldn't do the math to encode it -- so a secret
-- read shows up in chat instead of silently reading as 0 forever.
COMBO_POINTS_DEBUG = false
local comboPointsSecretReported = false
local lastDebugComboPoints = nil

function GetTargetComboPoints()
    if not UnitExists("target") then
        return 0
    end

    local points
    if GetComboPoints then
        points = GetComboPoints("player", "target")
    else
        local comboPowerType = (Enum and Enum.PowerType and Enum.PowerType.ComboPoints) or 4
        points = UnitPower("player", comboPowerType)
    end

    if IsAnySecretValue(points) then
        if not comboPointsSecretReported then
            comboPointsSecretReported = true
            print("|cffff4040YoyokazooUI: combo points came back secret; reading as 0.|r")
        end
        return 0
    end

    points = tonumber(points) or 0
    if COMBO_POINTS_DEBUG and points ~= lastDebugComboPoints then
        lastDebugComboPoints = points
        print(string.format("YoyokazooUI combo points: %d (via %s)", points,
            GetComboPoints and "GetComboPoints" or "UnitPower"))
    end
    return math.max(0, math.min(7, points))
end

-- GetTargetComboPoints() as a 3-bit unsigned number across three consecutive
-- bool boxes, low bit first (C#: PixelRowBits.UInt(2, 3)).
local function TargetComboPointsBit(bitIndex)
    return math.floor(GetTargetComboPoints() / 2^bitIndex) % 2 == 1
end
function TargetComboPointsBit0() return TargetComboPointsBit(0) end
function TargetComboPointsBit1() return TargetComboPointsBit(1) end
function TargetComboPointsBit2() return TargetComboPointsBit(2) end

ROGUE_CLASS_BOOL_ONE_FIELDS = {
    "CanThrowAtTarget",                 --  1 (R1)
    "TargetComboPointsBit0",            --  2 (R2) combo points, bit 0
    "TargetComboPointsBit1",            --  3 (R3) combo points, bit 1
    "TargetComboPointsBit2",            --  4 (R4) combo points, bit 2
}

ROGUE_CLASS_BOOL_TWO_FIELDS = {}

ROGUE_MACROS = {
    { name = "2 SS", lines = {
        "#showtooltip [nomod] Sinister Strike; Throw",
        "/cast [nomod] Sinister Strike",
        "/cast [mod:shift] Throw",
    } },
    { name = "3 Exe", lines = {
        "#showtooltip [nomod] Eviscerate; Slice and Dice",
        "/cast [nomod] Eviscerate",
        "/cast [mod:shift] Slice and Dice",
    } },
    { name = "7 SHIT", lines = {
        "#showtooltip Evasion",
        "/cast Evasion",
        "/cast Elune's Light",
    } },
}
