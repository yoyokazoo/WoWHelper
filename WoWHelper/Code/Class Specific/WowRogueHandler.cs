using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using WoWHelper.Code;
using WoWHelper.Code.WorldState;

namespace WoWHelper
{
    // Stub -- no rotation or engage yet.
    public class WowRogueHandler : WowClassHandler<WowRogueClassState>
    {
        

        public override bool ResourceIsMana => false;

        #region Input

        private static class Input
        {
            // "2 SS" macro (ROGUE_MACROS, RogueFunctions.lua)
            public const Keys SINISTER_STRIKE = Keys.D2;
            public const Keys SHIFT_THROW = Keys.D2;

            // "3 Exe" macro
            public const Keys EVISCERATE = Keys.D3;
            public const Keys SHIFT_SLICE_AND_DICE = Keys.D3;

            // "7 SHIT" macro -- no modifier conditions, so shift+7 casts it too
            public const Keys SHIFT_EMERGENCY = Keys.D7;
        }

        #endregion

        #region Constants

        private const int SINISTER_STRIKE_COST = 45;
        private const int EVISCERATE_COST = 45;

        // Only cast if target HP is <= this per combo point
        private static readonly int[] EVISCERATE_HP_THRESHOLDS = new[] { -1, -1, 30, 50, 70, 100};

        #endregion

        #region State

        public WowRogueHandler(WowPlayer player) : base(player) { }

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

            // Same pattern as warrior, keep the cost checks separate from the ShouldCast checks
            // so we wait for energy rather than falling through to the cheapest option
            if (ShouldCastEviscerate())
            {
                if (WorldState.ResourcePercent >= EVISCERATE_COST)
                {
                    await WowInput.PressKey(Input.EVISCERATE);
                }
            }
            else if (ShouldCastSinisterStrike())
            {
                if (WorldState.ResourcePercent >= SINISTER_STRIKE_COST)
                {
                    await WowInput.PressKey(Input.SINISTER_STRIKE);
                }
            }
        }

        private bool ShouldCastSinisterStrike()
        {
            return true;
        }

        private bool ShouldCastEviscerate()
        {
            return WorldState.TargetHpPercent <= EVISCERATE_HP_THRESHOLDS[ClassState.ComboPoints];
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

            await Player.TurnToFaceTargetMarkerTask();
            await WowInput.PressKeyWithShift(Input.SHIFT_THROW);

            return CanEngageTarget();
        }

        public override bool CanEngageTarget()
        {
            var location = Player.FarmingLocationConfiguration;
            if (location == null)
            {
                return false;
            }

            switch (location.EngageMethod)
            {
                case EngagementMethod.Charge: return ClassState.CanThrowAtTarget;
                case EngagementMethod.Pull: return ClassState.CanThrowAtTarget;
                default:
                    throw new System.NotImplementedException(
                    $"{nameof(WowWarriorHandler)}.{nameof(CanEngageTarget)}: EngageMethod \"{location.EngageMethod}\" (from location " +
                    $"\"{Player.CurrentRoute?.Name}\") isn't supported for Warrior -- only Charge/Pull " +
                    $"are. This route's EngageMethod likely wasn't set up for this class.");
            }
        }

        // Evasion/Elune's Light
        protected override async Task EmergencyActionTask()
        {
            await Player.WaitForGlobalCooldownTask();
            await WowInput.PressKeyWithShift(Input.SHIFT_EMERGENCY);
        }

        #endregion
    }
}
