using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using WoWHelper.Code;
using WoWHelper.Code.WorldState;

namespace WoWHelper
{
    public class WowPaladinHandler : WowClassHandler<WowPaladinClassState>
    {
        #region Input

        private static class Input
        {
            // "2 Seal" macro (PALADIN_MACROS, PaladinFunctions.lua)
            public const Keys SEAL = Keys.D2;
            public const Keys SHIFT_JUDGEMENT = Keys.D2;

            // "3 Buff" macro
            public const Keys BLESSING_OF_MIGHT = Keys.D3;
            public const Keys SHIFT_DEVOTION_AURA = Keys.D3;
        }

        #endregion

        #region Constants

        public const int SEAL_DURATION_MILLIS = 30 * 1000;

        #endregion

        #region State

        private long SealPressTime = 0;

        public WowPaladinHandler(WowPlayer player) : base(player) { }

        #endregion

        #region Tasks

        public override async Task SingleCombatTask()
        {
            // First do our "Make sure we're not standing around doing nothing" checks
            if (await Player.MeleeMakeSureWeAreAttackingEnemyTask())
            {
                return;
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

            if (ShouldCastSeal())
            {
                // TODO: How to cost these.  All bools that tell if we have enough mana?
                await CastSealTask();
            }
            else if (ShouldCastJudgement())
            {
                await Player.WaitForGlobalCooldownTask();
                await WowInput.PressKeyWithShift(Input.SHIFT_JUDGEMENT);
            }
        }

        private async Task CastSealTask()
        {
            await Player.WaitForGlobalCooldownTask();
            await WowInput.PressKey(Input.SEAL);
            SealPressTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        }

        private bool ShouldCastSeal()
        {
            return !GeneralHelpers.CurrentTimeInsideDuration(SealPressTime, SEAL_DURATION_MILLIS);
        }

        private bool ShouldCastJudgement()
        {
            return ClassState.CanCastJudgement;
        }

        public override async Task<bool> PostBattleRecoveryTask()
        {
            await Task.Delay(0);
            return true;
        }

        public override async Task<bool> ExecuteEngageTask()
        {
            if (await Player.AbandonUnreachableEngageTarget())
            {
                return false;
            }

            var location = Player.FarmingLocationConfiguration;

            if (!ClassState.KnowsJudgement)
            {
                await WowInput.PressKey(WowInput.START_ATTACK);
                if (!await Player.WalkIntoMeleeRangeTask(giveUpCondition: () => !WorldState.IsTargetAttackable))
                {
                    return false;
                }
            }
            else if(ClassState.CanCastJudgement)
            {
                await CastSealTask();
                await Player.WaitForGlobalCooldownTask();
                await WowInput.PressKeyWithShift(Input.SHIFT_JUDGEMENT);
            }

            return CanEngageTarget();
        }

        public override bool CanEngageTarget()
        {
            var location = Player.FarmingLocationConfiguration;
            if (location == null)
            {
                return false;
            }

            bool canEngage;
            if (ClassState.KnowsJudgement)
            {
                canEngage = ClassState.CanCastJudgement;
            }else
            {
                canEngage = WorldState.IsTargetAttackable;
            }

            switch (location.EngageMethod)
            {
                case EngagementMethod.Charge: return canEngage;
                case EngagementMethod.Pull: return canEngage;
                default:
                    throw new System.NotImplementedException(
                    $"{nameof(WowWarriorHandler)}.{nameof(CanEngageTarget)}: EngageMethod \"{location.EngageMethod}\" (from location " +
                    $"\"{Player.CurrentRoute?.Name}\") isn't supported for Warrior -- only Charge/Pull " +
                    $"are. This route's EngageMethod likely wasn't set up for this class.");
            }
        }

        // TBD
        protected override async Task EmergencyActionTask()
        {
            await Task.Delay(0);
        }

        public override async Task<bool> PreBattleBuffingTask()
        {
            if (ClassState.ShouldCastDevotionAura)
            {
                await Player.WaitForGlobalCooldownTask();
                await WowInput.PressKeyWithShift(Input.SHIFT_DEVOTION_AURA);
            }

            // TODO: We might need to add /cancelaura to the macro so a friendly player
            // who gives us a more powerful different blessing can't mess us up?
            if (!ClassState.HasBlessingOfMight)
            {
                await Player.WaitForGlobalCooldownTask();
                await WowInput.PressKey(Input.BLESSING_OF_MIGHT);
            }

            return true;
        }

        #endregion
    }
}
