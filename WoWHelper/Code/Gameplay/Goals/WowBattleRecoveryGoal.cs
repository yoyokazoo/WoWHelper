using System;
using System.Drawing;
using System.Threading.Tasks;
using WoWHelper.Code;

namespace WoWHelper
{
    // PlayerGoal.RECOVER_FROM_BATTLE: after a fight, loot and skin (twice each -- the second
    // pass clicks wherever the loot heatmap points), rest back up to battle-ready, then
    // pre-buff. Picked while !BattleRecoveryIsFinished().
    public class WowBattleRecoveryGoal : WowGoal<WowBattleRecoveryGoal.BattleRecoveryState>
    {
        public enum BattleRecoveryState
        {
            POST_BATTLE_RECOVERY,
            LOOT_ATTEMPT_ONE,
            LOOT_ATTEMPT_TWO,
            SKIN_ATTEMPT_ONE,
            SKIN_ATTEMPT_TWO,
            STARTING_RECOVERY,
            WAITING_FOR_RECOVERY,
            POST_BATTLE_DOUBLE_CHECK,
            PRE_BATTLE_BUFFING,
            FULLY_RECOVERED
        }

        private long enteredTime;

        // Where the loot/skin attempts right-click: screen center for attempt one, the loot
        // heatmap's pick for attempt two.
        private Point lootPoint;

        public WowBattleRecoveryGoal(WowPlayer player) : base(player) { }

        protected override BattleRecoveryState InitialState => BattleRecoveryState.POST_BATTLE_RECOVERY;

        public override bool IsComplete => State == BattleRecoveryState.FULLY_RECOVERED;

        protected override Task OnEnterTask()
        {
            enteredTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            return Task.CompletedTask;
        }

        public override async Task ExecuteTask()
        {
            switch (State)
            {
                case BattleRecoveryState.POST_BATTLE_RECOVERY:
                    await Player.PostBattleRecoveryTask();
                    TransitionTo(BattleRecoveryState.LOOT_ATTEMPT_ONE);
                    break;
                case BattleRecoveryState.LOOT_ATTEMPT_ONE:
                    long timeElapsedSinceEntered = DateTimeOffset.Now.ToUnixTimeMilliseconds() - enteredTime;
                    long timeToWaitBeforeLooting = WowConstants.POST_BATTLE_LOOT_DELAY_MILLIS - timeElapsedSinceEntered;
                    await Player.WaitUnlessInCombatTask(timeToWaitBeforeLooting);
                    lootPoint = new Point(Player.ScreenConfiguration.LootDefaultX, Player.ScreenConfiguration.LootDefaultY);
                    await Player.LootTask(lootPoint);
                    TransitionTo(BattleRecoveryState.SKIN_ATTEMPT_ONE);
                    break;
                case BattleRecoveryState.SKIN_ATTEMPT_ONE:
                    await Player.SkinTask(lootPoint);
                    TransitionTo(BattleRecoveryState.LOOT_ATTEMPT_TWO);
                    break;
                case BattleRecoveryState.LOOT_ATTEMPT_TWO:
                    lootPoint = await WowScreenCapture.CreateHeatmapForLooting(Player.ScreenConfiguration);
                    await Player.LootTask(lootPoint);
                    TransitionTo(BattleRecoveryState.SKIN_ATTEMPT_TWO);
                    break;
                case BattleRecoveryState.SKIN_ATTEMPT_TWO:
                    await Player.SkinTask(lootPoint);
                    TransitionTo(BattleRecoveryState.STARTING_RECOVERY);
                    break;
                case BattleRecoveryState.STARTING_RECOVERY:
                    await Player.StartBattleReadyTask();
                    TransitionTo(BattleRecoveryState.WAITING_FOR_RECOVERY);
                    break;
                case BattleRecoveryState.WAITING_FOR_RECOVERY:
                    if (Player.PlayerIsBattleReady())
                    {
                        await Player.ScootForwardsTask();
                        TransitionTo(BattleRecoveryState.POST_BATTLE_DOUBLE_CHECK);
                    }
                    break;
                case BattleRecoveryState.POST_BATTLE_DOUBLE_CHECK:
                    await Player.PostBattleRecoveryTask();
                    TransitionTo(BattleRecoveryState.PRE_BATTLE_BUFFING);
                    break;
                case BattleRecoveryState.PRE_BATTLE_BUFFING:
                    await Player.PreBattleBuffingTask();
                    TransitionTo(BattleRecoveryState.FULLY_RECOVERED);
                    break;
                case BattleRecoveryState.FULLY_RECOVERED:
                    // IsComplete is true here, so ExecuteGoalTask switches to NONE right after
                    // the tick that got us here; nothing left to do.
                    break;
            }
        }
    }
}
