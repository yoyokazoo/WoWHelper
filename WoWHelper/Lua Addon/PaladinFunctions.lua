------------------------------------------------------------
-- Paladin-specific game-state checks, and Paladin's Class pixel-row field
-- lists (PALADIN_CLASS_BOOL_ONE/TWO_FIELDS), decoded on the C# side by
-- WowPaladinClassState in the same order.
------------------------------------------------------------

-- Same shape as ShouldCastRockbiterWeapon (ShamanFunctions.lua): known,
-- usable, and not already up. Uses the remembered buff read so an aura turned
-- on before a fight still counts as up through combat, where Midnight-rules
-- clients block aura reads. One turned on mid-combat isn't seen until combat
-- ends.
-- Devotion Aura Rank 1, 465
function ShouldCastDevotionAura()
    return Compat_IsSpellKnown(465) and IsSpellUsable(465)
        and not HasBuffNamedOrRemembered("Devotion Aura")
end

-- Known, enough mana, off cooldown, and the target is in range. IsSpellUsable covers the mana check, and
-- should also read false with no seal active, since Judgement needs one.
-- Judgement, 20271
function CanCastJudgement()
    return Compat_IsSpellKnown(20271) and SpellIsCooledDown(20271) and IsSpellUsable(20271)
        and SpellIsInRange("Judgement")
end

-- Same shape as ShouldCastDevotionAura above: known, enough mana, and not already
-- up (one cast mid-combat isn't seen until combat ends). Usability is checked by
-- name so the mana cost is that of the highest known rank, which the macro casts.
-- Blessing of Might Rank 1, 19740
function ShouldCastBlessingOfMight()
    return Compat_IsSpellKnown(19740) and IsSpellUsable("Blessing of Might")
        and not HasBuffNamedOrRemembered("Blessing of Might")
end

-- Trained at all, regardless of cooldown/mana/seal (see CanCastJudgement above
-- for "ready right now"). Judgement only has one rank.
function KnowsJudgement()
    return Compat_IsSpellKnown(20271)
end

PALADIN_CLASS_BOOL_ONE_FIELDS = {
    "ShouldCastDevotionAura",  -- 1 (R1)
    "CanCastJudgement",        -- 2 (R2)
    "ShouldCastBlessingOfMight", -- 3 (R3)
    "KnowsJudgement",          -- 4 (R4)
}

PALADIN_CLASS_BOOL_TWO_FIELDS = {}

PALADIN_MACROS = {
    { name = "2 Seal", lines = {
        "#showtooltip [nomod] Seal of Righteousness; Judgement",
        "/cast [nomod] Seal of Righteousness",
        "/cast [mod:shift] Judgement",
    } },
    { name = "3 Buff", lines = {
        "#showtooltip [nomod] Blessing of Might; Devotion Aura",
        "/cast [nomod] Blessing of Might",
        "/cast [mod:shift] Devotion Aura",
    } },
}

-- Class trainer spells -- same shape as WARRIOR_TRAINER_SPELLS
-- (WarriorFunctions.lua). Levels 1-60, generated from a /yyspells dump of a
-- WoW Forever (client 1.60.1) Paladin trainer. Forever adds Holy Strike, Seal
-- of Fury and Light's Vigil, trainer-teaches Consecration, Blessing of Kings,
-- Concentration Aura and Holy Shock, and drops Blessing of Light/Salvation.
-- Rank labels are inferred from row order; Holy Light/Seal of Righteousness
-- rank 1 are starting spells.
--
-- Seal of Command and Holy Shield's first trainer rows are Classic rank 2
-- IDs (rank 1 is the talent), and Redemption rank 1 is a quest reward, so
-- their rows are gated with requiresSpellId on their first row's ID ("knows
-- any rank of it"). Whether the Forever trainer actually withholds them
-- without rank 1 isn't verified live.
PALADIN_TRAINER_SPELLS = {
    { level = 1,  name = "Devotion Aura",                   spellId = 465,      cost = 10 },
    { level = 4,  name = "Blessing of Might",               spellId = 19740,    cost = 100 },
    { level = 4,  name = "Judgement",                       spellId = 20271,    cost = 100 },
    { level = 6,  name = "Divine Protection",               spellId = 498,      cost = 100 },
    { level = 6,  name = "Holy Light (R2)",                 spellId = 639,      cost = 100 },
    { level = 6,  name = "Holy Strike",                     spellId = 679,      cost = 100 },
    { level = 6,  name = "Seal of the Crusader",            spellId = 21082,    cost = 100 },
    { level = 8,  name = "Hammer of Justice",               spellId = 853,      cost = 100 },
    { level = 8,  name = "Parry",                           spellId = 3127,     cost = 100 },
    { level = 8,  name = "Purify",                          spellId = 1152,     cost = 100 },
    { level = 10, name = "Blessing of Protection",          spellId = 1022,     cost = 300 },
    { level = 10, name = "Devotion Aura (R2)",              spellId = 10290,    cost = 300 },
    { level = 10, name = "Lay on Hands",                    spellId = 633,      cost = 300 },
    { level = 10, name = "Righteous Fury",                  spellId = 25780,    cost = 300 },
    { level = 10, name = "Seal of Fury",                    spellId = 1311649,  cost = 300 },
    { level = 10, name = "Seal of Righteousness (R2)",      spellId = 20287,    cost = 300 },
    { level = 12, name = "Blessing of Might (R2)",          spellId = 19834,    cost = 800 },
    { level = 12, name = "Holy Strike (R2)",                spellId = 678,      cost = 800 },
    { level = 12, name = "Seal of the Crusader (R2)",       spellId = 20162,    cost = 800 },
    { level = 14, name = "Blessing of Wisdom",              spellId = 19742,    cost = 1400 },
    { level = 14, name = "Holy Light (R3)",                 spellId = 647,      cost = 1400 },
    { level = 16, name = "Retribution Aura",                spellId = 7294,     cost = 1500 },
    { level = 18, name = "Blessing of Freedom",             spellId = 1044,     cost = 1600 },
    { level = 18, name = "Divine Protection (R2)",          spellId = 5573,     cost = 1600 },
    { level = 18, name = "Seal of Fury (R2)",               spellId = 1311656,  cost = 1600 },
    { level = 18, name = "Seal of Righteousness (R3)",      spellId = 20288,    cost = 1600 },
    { level = 20, name = "Blessing of Kings",               spellId = 20217,    cost = 3100 },
    { level = 20, name = "Consecration",                    spellId = 26573,    cost = 3100 },
    { level = 20, name = "Devotion Aura (R3)",              spellId = 643,      cost = 3100 },
    { level = 20, name = "Exorcism",                        spellId = 879,      cost = 3100 },
    { level = 20, name = "Flash of Light",                  spellId = 19750,    cost = 3100 },
    { level = 20, name = "Holy Strike (R3)",                spellId = 1866,     cost = 3100 },
    { level = 22, name = "Blessing of Might (R3)",          spellId = 19835,    cost = 3400 },
    { level = 22, name = "Concentration Aura",              spellId = 19746,    cost = 3400 },
    { level = 22, name = "Holy Light (R4)",                 spellId = 1026,     cost = 3400 },
    { level = 22, name = "Seal of Justice",                 spellId = 20164,    cost = 3400 },
    { level = 22, name = "Seal of the Crusader (R3)",       spellId = 20305,    cost = 3400 },
    { level = 24, name = "Blessing of Protection (R2)",     spellId = 5599,     cost = 4800 },
    { level = 24, name = "Blessing of Wisdom (R2)",         spellId = 19850,    cost = 4800 },
    { level = 24, name = "Hammer of Justice (R2)",          spellId = 5588,     cost = 4800 },
    { level = 24, name = "Redemption (R2)",                 spellId = 10322,    cost = 4800, requiresSpellId = 10322 },
    { level = 24, name = "Turn Undead",                     spellId = 2878,     cost = 4800 },
    { level = 26, name = "Flash of Light (R2)",             spellId = 19939,    cost = 6100 },
    { level = 26, name = "Retribution Aura (R2)",           spellId = 10298,    cost = 6100 },
    { level = 26, name = "Seal of Fury (R3)",               spellId = 20163,    cost = 6100 },
    { level = 26, name = "Seal of Righteousness (R4)",      spellId = 20289,    cost = 6100 },
    { level = 28, name = "Exorcism (R2)",                   spellId = 5614,     cost = 8000 },
    { level = 28, name = "Holy Strike (R4)",                spellId = 680,      cost = 8000 },
    { level = 28, name = "Shadow Resistance Aura",          spellId = 19876,    cost = 8000 },
    { level = 30, name = "Consecration (R2)",               spellId = 20116,    cost = 9000 },
    { level = 30, name = "Devotion Aura (R4)",              spellId = 10291,    cost = 9000 },
    { level = 30, name = "Divine Intervention",             spellId = 19752,    cost = 9000 },
    { level = 30, name = "Holy Light (R5)",                 spellId = 1042,     cost = 9000 },
    { level = 30, name = "Lay on Hands (R2)",               spellId = 2800,     cost = 9000 },
    { level = 30, name = "Seal of Command (R2)",            spellId = 20915,    cost = 9000, requiresSpellId = 20915 },
    { level = 30, name = "Seal of Light",                   spellId = 20165,    cost = 9000 },
    { level = 32, name = "Blessing of Might (R4)",          spellId = 19836,    cost = 10000 },
    { level = 32, name = "Frost Resistance Aura",           spellId = 19888,    cost = 10000 },
    { level = 32, name = "Seal of the Crusader (R4)",       spellId = 20306,    cost = 10000 },
    { level = 34, name = "Blessing of Wisdom (R3)",         spellId = 19852,    cost = 11000 },
    { level = 34, name = "Divine Shield",                   spellId = 642,      cost = 11000 },
    { level = 34, name = "Flash of Light (R3)",             spellId = 19940,    cost = 11000 },
    { level = 34, name = "Seal of Fury (R4)",               spellId = 20419,    cost = 11000 },
    { level = 34, name = "Seal of Righteousness (R5)",      spellId = 20290,    cost = 11000 },
    { level = 36, name = "Exorcism (R3)",                   spellId = 5615,     cost = 12000 },
    { level = 36, name = "Fire Resistance Aura",            spellId = 19891,    cost = 12000 },
    { level = 36, name = "Holy Strike (R5)",                spellId = 2495,     cost = 12000 },
    { level = 36, name = "Redemption (R3)",                 spellId = 10324,    cost = 12000, requiresSpellId = 10322 },
    { level = 36, name = "Retribution Aura (R3)",           spellId = 10299,    cost = 12000 },
    { level = 38, name = "Blessing of Protection (R3)",     spellId = 10278,    cost = 13000 },
    { level = 38, name = "Holy Light (R6)",                 spellId = 3472,     cost = 13000 },
    { level = 38, name = "Seal of Wisdom",                  spellId = 20166,    cost = 13000 },
    { level = 38, name = "Turn Undead (R2)",                spellId = 5627,     cost = 13000 },
    { level = 40, name = "Consecration (R3)",               spellId = 20922,    cost = 15000 },
    { level = 40, name = "Devotion Aura (R5)",              spellId = 1032,     cost = 15000 },
    { level = 40, name = "Hammer of Justice (R3)",          spellId = 5589,     cost = 15000 },
    { level = 40, name = "Holy Shield (R2)",                spellId = 20927,    cost = 15000, requiresSpellId = 20927 },
    { level = 40, name = "Holy Shock",                      spellId = 20473,    cost = 15000 },
    { level = 40, name = "Plate Mail",                      spellId = 750,      cost = 15000 },
    { level = 40, name = "Seal of Command (R3)",            spellId = 20918,    cost = 15000, requiresSpellId = 20915 },
    { level = 40, name = "Seal of Light (R2)",              spellId = 20347,    cost = 15000 },
    { level = 40, name = "Shadow Resistance Aura (R2)",     spellId = 19895,    cost = 15000 },
    { level = 42, name = "Blessing of Might (R5)",          spellId = 19837,    cost = 16000 },
    { level = 42, name = "Cleanse",                         spellId = 4987,     cost = 16000 },
    { level = 42, name = "Flash of Light (R4)",             spellId = 19941,    cost = 16000 },
    { level = 42, name = "Seal of Fury (R5)",               spellId = 20421,    cost = 16000 },
    { level = 42, name = "Seal of Righteousness (R6)",      spellId = 20291,    cost = 16000 },
    { level = 42, name = "Seal of the Crusader (R5)",       spellId = 20307,    cost = 16000 },
    { level = 44, name = "Blessing of Wisdom (R4)",         spellId = 19853,    cost = 17000 },
    { level = 44, name = "Exorcism (R4)",                   spellId = 10312,    cost = 17000 },
    { level = 44, name = "Frost Resistance Aura (R2)",      spellId = 19897,    cost = 17000 },
    { level = 44, name = "Hammer of Wrath",                 spellId = 24275,    cost = 17000 },
    { level = 44, name = "Holy Strike (R6)",                spellId = 5569,     cost = 17000 },
    { level = 46, name = "Blessing of Sacrifice",           spellId = 6940,     cost = 21000 },
    { level = 46, name = "Holy Light (R7)",                 spellId = 10328,    cost = 21000 },
    { level = 46, name = "Retribution Aura (R4)",           spellId = 10300,    cost = 21000 },
    { level = 48, name = "Fire Resistance Aura (R2)",       spellId = 19899,    cost = 22000 },
    { level = 48, name = "Holy Shock (R2)",                 spellId = 20929,    cost = 22000 },
    { level = 48, name = "Redemption (R4)",                 spellId = 20772,    cost = 21000, requiresSpellId = 10322 },
    { level = 48, name = "Seal of Wisdom (R2)",             spellId = 20356,    cost = 22000 },
    { level = 50, name = "Consecration (R4)",               spellId = 20923,    cost = 23000 },
    { level = 50, name = "Devotion Aura (R6)",              spellId = 10292,    cost = 23000 },
    { level = 50, name = "Divine Shield (R2)",              spellId = 1020,     cost = 23000 },
    { level = 50, name = "Flash of Light (R5)",             spellId = 19942,    cost = 23000 },
    { level = 50, name = "Holy Shield (R3)",                spellId = 20928,    cost = 23000, requiresSpellId = 20927 },
    { level = 50, name = "Holy Wrath",                      spellId = 2812,     cost = 23000 },
    { level = 50, name = "Lay on Hands (R3)",               spellId = 10310,    cost = 23000 },
    { level = 50, name = "Light's Vigil",                   spellId = 1311590,  cost = 23000 },
    { level = 50, name = "Seal of Command (R4)",            spellId = 20919,    cost = 23000, requiresSpellId = 20915 },
    { level = 50, name = "Seal of Fury (R6)",               spellId = 20422,    cost = 23000 },
    { level = 50, name = "Seal of Light (R3)",              spellId = 20348,    cost = 23000 },
    { level = 50, name = "Seal of Righteousness (R7)",      spellId = 20292,    cost = 23000 },
    { level = 52, name = "Blessing of Might (R6)",          spellId = 19838,    cost = 24000 },
    { level = 52, name = "Exorcism (R5)",                   spellId = 10313,    cost = 24000 },
    { level = 52, name = "Greater Blessing of Might",       spellId = 25782,    cost = 24000 },
    { level = 52, name = "Hammer of Wrath (R2)",            spellId = 24274,    cost = 24000 },
    { level = 52, name = "Holy Strike (R7)",                spellId = 10332,    cost = 24000 },
    { level = 52, name = "Seal of the Crusader (R6)",       spellId = 20308,    cost = 24000 },
    { level = 52, name = "Shadow Resistance Aura (R3)",     spellId = 19896,    cost = 24000 },
    { level = 52, name = "Turn Undead (R3)",                spellId = 10326,    cost = 24000 },
    { level = 54, name = "Blessing of Sacrifice (R2)",      spellId = 20729,    cost = 25000 },
    { level = 54, name = "Blessing of Wisdom (R5)",         spellId = 19854,    cost = 25000 },
    { level = 54, name = "Greater Blessing of Wisdom",      spellId = 25894,    cost = 25000 },
    { level = 54, name = "Hammer of Justice (R4)",          spellId = 10308,    cost = 25000 },
    { level = 54, name = "Holy Light (R8)",                 spellId = 10329,    cost = 25000 },
    { level = 56, name = "Frost Resistance Aura (R3)",      spellId = 19898,    cost = 26000 },
    { level = 56, name = "Holy Shock (R3)",                 spellId = 20930,    cost = 26000 },
    { level = 56, name = "Retribution Aura (R5)",           spellId = 10301,    cost = 26000 },
    { level = 58, name = "Flash of Light (R6)",             spellId = 19943,    cost = 27000 },
    { level = 58, name = "Seal of Fury (R7)",               spellId = 20423,    cost = 27000 },
    { level = 58, name = "Seal of Righteousness (R8)",      spellId = 20293,    cost = 27000 },
    { level = 58, name = "Seal of Wisdom (R3)",             spellId = 20357,    cost = 27000 },
    { level = 60, name = "Consecration (R5)",               spellId = 20924,    cost = 29000 },
    { level = 60, name = "Devotion Aura (R7)",              spellId = 10293,    cost = 29000 },
    { level = 60, name = "Exorcism (R6)",                   spellId = 10314,    cost = 29000 },
    { level = 60, name = "Fire Resistance Aura (R3)",       spellId = 19900,    cost = 29000 },
    { level = 60, name = "Greater Blessing of Kings",       spellId = 25898,    cost = 29000 },
    { level = 60, name = "Greater Blessing of Might (R2)",  spellId = 25916,    cost = 29000 },
    { level = 60, name = "Greater Blessing of Wisdom (R2)", spellId = 25918,    cost = 29000 },
    { level = 60, name = "Hammer of Wrath (R3)",            spellId = 24239,    cost = 29000 },
    { level = 60, name = "Holy Shield (R4)",                spellId = 1239570,  cost = 29000, requiresSpellId = 20927 },
    { level = 60, name = "Holy Strike (R8)",                spellId = 10333,    cost = 29000 },
    { level = 60, name = "Holy Wrath (R2)",                 spellId = 10318,    cost = 29000 },
    { level = 60, name = "Light's Vigil (R2)",              spellId = 1311595,  cost = 29000 },
    { level = 60, name = "Redemption (R5)",                 spellId = 20773,    cost = 29000, requiresSpellId = 10322 },
    { level = 60, name = "Seal of Command (R5)",            spellId = 20920,    cost = 29000, requiresSpellId = 20915 },
    { level = 60, name = "Seal of Light (R4)",              spellId = 20349,    cost = 29000 },
}
