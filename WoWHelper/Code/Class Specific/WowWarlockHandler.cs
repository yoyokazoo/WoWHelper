using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using WoWHelper.Code;
using WoWHelper.Code.WorldState;

namespace WoWHelper
{
    // TODO: Very old and needs love before actually being used
    public class WowWarlockHandler : WowClassHandler<WowWarlockClassState>
    {
        #region Input

        private static class Input
        {
            public const Keys SHADOW_BOLT = Keys.D2;
            public const Keys SHIFT_2 = Keys.D2;

            public const Keys CORRUPTION = Keys.D3;
            public const Keys SHIFT_IMMOLATE = Keys.D3;

            public const Keys SUMMON_PET = Keys.D4;
            public const Keys SHIFT_DEMON_ARMOR = Keys.D4;
        }

        #endregion

        #region Constants

        private const int DOT_TARGET_HP_THRESHOLD = 25;
        // was having issues where it would recast the dot immediately before seeing the debuff on the mob
        // probably just needs a bug fix instead of this
        //private const int DOT_RECAST_SUPPRESS_MILLIS = 4000;

        private const int IMMOLATE_DURATION_MILLIS = 15 * 1000;
        private const int CORRUPTION_DURATION_MILLIS = 15 * 1000;

        private const int DEMON_ARMOR_DURATION_MILLIS = 30 * 60 * 1000;  // 30 minutes (Demon Skin and Demon Armor alike)

        #endregion

        #region State

        private long DemonArmorPressTime;
        private long ImmolateCastTime;
        private long CorruptionCastTime;

        public WowWarlockHandler(WowPlayer player) : base(player) { }

        #endregion

        #region Tasks

        public override async Task<bool> PostBattleRecoveryTask()
        {
            if (ClassState.ShouldSummonPet)
            {
                await Player.WaitForGlobalCooldownTask();
                await WowInput.PressKey(Input.SUMMON_PET);
            }

            return true;
        }

        public override async Task<bool> MaintainBuffsForEngageTask()
        {
            if (ShouldCastDemonArmor())
            {
                await WowInput.PressKeyWithShift(Input.SHIFT_DEMON_ARMOR);
                DemonArmorPressTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            }

            return true;
        }

        public override async Task<bool> ExecuteEngageTask()
        {
            if (await Player.AbandonUnreachableEngageTarget())
            {
                return false;
            }

            if (!WorldState.IsCurrentlyCasting && !WorldState.IsInCombat)
            {
                await Player.TurnToFaceTargetMarkerTask();

                Console.WriteLine("About to cast shadowbolt in ExecuteEngageTask");
                await CastShadowbolt();

                await WowInput.PressKey(Input.SHADOW_BOLT);
                await Task.Delay(500); // IsCurrentlyCasting can take a little bit to update, give it a buffer
                await Player.UpdateWorldStateAsync();
            }

            return CanEngageTarget();
        }

        public override async Task SingleCombatTask()
        {
            Console.WriteLine("Kicking off core combat loop");

            // TODO: Implement Wanding
            bool startedWanding = false;

            await Player.UpdateWorldStateAsync();

            await Player.EveryWorldStateUpdateTasks();

            // Log spellcasts/resists
            if (WorldState.SpellRecentlyCast)
            {
                Console.WriteLine($"asdf Just finished casting spell!  Check which spell was cast most recently.");
            }

            if (WorldState.SpellRecentlyResisted)
            {
                Console.WriteLine($"asdf Spell was just resisted!  Check which spell was cast most recently.");
            }

            /*
            if (!startedWanding)
            {
                await Player.StartAttackTask();
            }
            */

            // First do our "Make sure we're not standing around doing nothing" checks
            /*
            if (await Player.MeleeMakeSureWeAreAttackingEnemyTask())
            {
                return;
            }
            */
            if (await Player.SpellcasterMakeSureWeAreAttackingEnemyTask())
            {
                Console.WriteLine($"Player.SpellcasterMakeSureWeAreAttackingEnemyTask() returned true, which means we're in combat but something's wrong.  Look into this!  We modified this from the melee version so we may need to handle it differently.  Typically this means don't clear the target and just keep trying to face it until it gets back in range, unless we have 2 targets in which case clear the target.  Which it may already do?");
            }

            // Next, check if we need to pop any big cooldowns
            if (await EmergencyTask())
            {
                return;
            }

            if (await Player.ThrowDynamiteTask())
            {
                return;
            }

            if (await Player.UseHealingPotionTask())
            {
                return;
            }

            // TODO: Mana handling like we do rage?
            // TODO: Move these casts into tasks so we don't forget to set cast times
            // TODO: We can't read these debuffs any more.  Just go off of time left?  Maybe need some resist handling for such a DOT heavy class?
            if (ShouldCastDemonArmor())
            {
                await Player.WaitForGlobalCooldownTask();
                await WowInput.PressKeyWithShift(Input.SHIFT_DEMON_ARMOR);
                DemonArmorPressTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            }
            else if (ShouldCastImmolate())
            {
                await CastImmolate();
            }
            else if (ShouldCastCorruption())
            {
                await CastCorruption();
            }
            else if (ShouldCastShadowbolt())
            {
                await CastShadowbolt();
            }
            else
            {
                await Player.StartAttackTask();
            }

            /*
            if (!WorldState.HasTakenDamageThisCombat || WorldState.AttackerCount == 1)
            {
                await WowInput.PressKey(Input.SHADOW_BOLT);
                return;
            }
            */
        }

        public override bool CanEngageTarget()
        {
            return ClassState.CanSpellcastPullTarget;
        }

        private async Task CastShadowbolt()
        {
            await Player.WaitForGlobalCooldownTask();
            await WowInput.PressKey(Input.SHADOW_BOLT);
            Console.WriteLine("Just cast Shadow Bolt!!");
        }

        private async Task CastImmolate()
        {
            await Player.WaitForGlobalCooldownTask();
            await WowInput.PressKeyWithShift(Input.SHIFT_IMMOLATE);
            ImmolateCastTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            Console.WriteLine("Just cast Immolate!!");
        }

        private async Task CastCorruption()
        {
            await Player.WaitForGlobalCooldownTask();
            await WowInput.PressKey(Input.CORRUPTION);
            CorruptionCastTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            Console.WriteLine("Just cast Corruption!!");
        }

        private bool ShouldCastShadowbolt()
        {
            return ClassState.ShouldCastShadowbolt;
        }

        // Same as WowWarriorHandler.ShouldCastBattleShout: on Midnight-rules clients the
        // addon can't read auras in combat, so in combat ShouldCastDemonArmor only knows
        // about a buff from before the pull (the addon remembers its expiration). A cast
        // mid-fight is invisible to it, so trust our own press time instead. Out of combat
        // the read is real, so the press time is ignored (a press that didn't land gets
        // retried after the fight).
        private bool ShouldCastDemonArmor()
        {
            bool recentlyPressedInCombat = WorldState.IsInCombat &&
                GeneralHelpers.CurrentTimeInsideDuration(DemonArmorPressTime, DEMON_ARMOR_DURATION_MILLIS);
            return ClassState.ShouldCastDemonArmor && !recentlyPressedInCombat;
        }

        private bool ShouldConsiderCastingDot()
        {
            return WorldState.TargetHpPercent > DOT_TARGET_HP_THRESHOLD
                //|| WorldState.AttackerCount > 1
                //|| WorldState.PlayerHpPercent <= WowConstants.HEALING_POTION_HP_THRESHOLD // Why was this here?
                ;
        }

        private bool ShouldCastImmolate()
        {
            if (!ShouldConsiderCastingDot())
            {
                return false;
            }

            if (GeneralHelpers.CurrentTimeInsideDuration(ImmolateCastTime, IMMOLATE_DURATION_MILLIS))
            {
                return false;
            }

            return ClassState.ShouldCastImmolate;
        }

        private bool ShouldCastCorruption()
        {
            if (!ShouldConsiderCastingDot())
            {
                return false;
            }

            if (GeneralHelpers.CurrentTimeInsideDuration(CorruptionCastTime, CORRUPTION_DURATION_MILLIS))
            {
                return false;
            }

            return ClassState.ShouldCastCorruption;
        }

        #endregion
    }
}
