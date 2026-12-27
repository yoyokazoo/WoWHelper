using System.Threading.Tasks;

namespace WoWHelper
{
    public partial class WowPlayer
    {
        // Thin forwarders into ClassHandler (see WowClassHandler.cs), the one object
        // holding everything class-specific. ClassHandler is built once the player's class
        // is detected (see UpdateClassState); calling any of these before then means
        // CombatConfiguration is still Unknown, which throws rather than guessing.
        private WowClassHandler RequireClassHandler(string callerName)
        {
            if (ClassHandler == null)
            {
                throw new System.NotImplementedException(
                    $"{callerName}: no class handler for CombatConfiguration \"{CombatConfiguration}\" (class not detected yet?).");
            }

            return ClassHandler;
        }

        public Task<bool> StartBattleReadyTask() =>
            RequireClassHandler(nameof(StartBattleReadyTask)).StartBattleReadyRecoverTask();

        public Task<bool> PostBattleRecoveryTask() =>
            RequireClassHandler(nameof(PostBattleRecoveryTask)).PostBattleRecoveryTask();

        public bool PlayerIsBattleReady() =>
            RequireClassHandler(nameof(PlayerIsBattleReady)).IsBattleReady();

        // Called every tick of WowFindEnemyTargetGoal. Skips the tick rather than waiting when
        // we can't cast: waiting would stall a walk in progress, and a buff we just pressed
        // still reads as missing for a moment, so waiting out the GCD would cast it twice.
        public async Task<bool> MaintainBuffsForEngageTask()
        {
            var handler = RequireClassHandler(nameof(MaintainBuffsForEngageTask));
            if (!WorldState.GCDCooledDown || WorldState.IsCurrentlyCasting)
            {
                return false;
            }

            return await handler.MaintainBuffsForEngageTask();
        }

        public async Task<bool> StartEngageTask()
        {
            EngageAttempts = 1;
            await EndWalkForwardTask();
            await TurnToFaceTargetMarkerTask();
            return true;
        }

        public Task<bool> ExecuteEngageTask()
        {
            var handler = RequireClassHandler(nameof(ExecuteEngageTask));
            EngageAttempts++;
            return handler.ExecuteEngageTask();
        }

        public Task PlayerSingleCombatTask() =>
            RequireClassHandler(nameof(PlayerSingleCombatTask)).SingleCombatTask();

        // For class-agnostic callers, like WowMovementTasks.cs's PathfindingLoopTask,
        // which runs identically for every class.
        public bool CanEngageTarget() =>
            RequireClassHandler(nameof(CanEngageTarget)).CanEngageTarget();
    }
}
