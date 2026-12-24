using System;
using System.Numerics;
using System.Threading.Tasks;
using WoWHelper.Code;

namespace WoWHelper
{
    // Stuck detection/recovery while walking: jump -> wiggle left -> wiggle right -> give up,
    // one step per WowPathfinding.STATIONARY_MILLIS_* threshold. A state machine but not a
    // goal: it's a monitor that runs alongside walking, ticked from every walk helper
    // (WowPlayer.WalkToWaypointTask, WalkToTargetMarkerTask, CrossZoneTask,
    // WalkIntoMeleeRangeTask), so it only ever runs while we're actually trying to walk,
    // and standing still anywhere else never counts as stuck. One instance,
    // WowPlayer.StuckDetector.
    public class WowStuckDetector : WowStateMachine<WowStuckDetector.StuckRecoveryState>
    {
        public enum StuckRecoveryState
        {
            NOT_STUCK,
            JUMPED,
            WIGGLED_LEFT,
            WIGGLED_RIGHT,
            GAVE_UP
        }

        // If ExecuteTask goes longer than this without being called, we weren't in a walking
        // state in between (combat, NPC interaction, goal change, looting...), so the next
        // call starts a fresh stuck episode instead of measuring against a stale anchor.
        // This stands in for an Exit hook: nothing has to tell the detector we stopped
        // walking. Comfortably longer than a normal tick, including a blocking
        // AvoidObstacle wiggle. Also reused by WowPlayer.CrossZoneTask's timeout clock.
        public const int STUCK_CHECK_STALE_MILLIS = 1500;

        // "Stationary" means we haven't moved this far from the anchor point, not merely
        // "position didn't change tick-to-tick" -- small jitter from a jump or wiggle would
        // otherwise reset the clock before the escalation ever got far enough to reach its
        // next step.
        private const float MEANINGFUL_LOCATION_CHANGE_AMOUNT = 0.15f;

        private Vector2 anchor;
        private long anchorTime;
        private long lastCheckTime = 0; // guarantees the first ExecuteTask call starts a fresh episode

        // Whether the last ExecuteTask took a recovery action. If so, the caller should end
        // its tick there, since our position/walking state changed out from under it.
        public bool TookRecoveryAction { get; private set; }

        public WowStuckDetector(WowPlayer player) : base(player, StuckRecoveryState.NOT_STUCK) { }

        // Re-anchors stuck detection at our current position with a fresh clock, and
        // re-arms the full jump -> wiggle -> wiggle -> give-up escalation.
        private void Reset()
        {
            anchor = Player.WorldState.PlayerLocation;
            anchorTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            ResetTo(StuckRecoveryState.NOT_STUCK);
        }

        // One tick of stuck detection/recovery. Escalates one step at a time as the
        // stationary time crosses each threshold. Giving up just sets LogoutTriggered --
        // UpdatePlayerGoalTask switches to PlayerGoal.LOG_OUT on the next tick. Check
        // TookRecoveryAction afterward.
        public override async Task ExecuteTask()
        {
            TookRecoveryAction = false;
            long now = DateTimeOffset.Now.ToUnixTimeMilliseconds();

            if (now - lastCheckTime > STUCK_CHECK_STALE_MILLIS ||
                Vector2.Distance(Player.WorldState.PlayerLocation, anchor) >= MEANINGFUL_LOCATION_CHANGE_AMOUNT)
            {
                Reset();
            }
            lastCheckTime = now;

            long stationaryMillis = now - anchorTime;
            switch (State)
            {
                case StuckRecoveryState.NOT_STUCK when stationaryMillis >= WowPathfinding.STATIONARY_MILLIS_BEFORE_JUMP:
                    Console.WriteLine($"Stuck at {anchor} for {stationaryMillis}ms, jumping");
                    await Player.AvoidObstacleByJumping();
                    TransitionTo(StuckRecoveryState.JUMPED);
                    break;
                case StuckRecoveryState.JUMPED when stationaryMillis >= WowPathfinding.STATIONARY_MILLIS_BEFORE_WIGGLE:
                    Console.WriteLine($"Stuck at {anchor} for {stationaryMillis}ms, wiggling left");
                    await Player.AvoidObstacle(left: true);
                    TransitionTo(StuckRecoveryState.WIGGLED_LEFT);
                    break;
                case StuckRecoveryState.WIGGLED_LEFT when stationaryMillis >= WowPathfinding.STATIONARY_MILLIS_BEFORE_SECOND_WIGGLE:
                    Console.WriteLine($"Stuck at {anchor} for {stationaryMillis}ms, wiggling right");
                    await Player.AvoidObstacle(left: false);
                    TransitionTo(StuckRecoveryState.WIGGLED_RIGHT);
                    break;
                case StuckRecoveryState.WIGGLED_RIGHT when stationaryMillis >= WowPathfinding.STATIONARY_MILLIS_BEFORE_ALERT:
                    Console.WriteLine($"Stuck at {anchor} for {stationaryMillis}ms, giving up");
                    await Player.EndWalkForwardTask();
                    Player.SetLogoutVariablesAndSlack("Stuck for a long time, couldn't wiggle out");
                    TransitionTo(StuckRecoveryState.GAVE_UP);
                    break;
                default:
                    return;
            }

            // The recovery action itself may have taken seconds (AvoidObstacle blocks ~4s), so
            // don't let that count against the staleness check on the next call.
            lastCheckTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            TookRecoveryAction = true;
        }
    }
}
