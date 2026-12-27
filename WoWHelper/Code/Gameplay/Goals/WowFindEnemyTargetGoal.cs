using System;
using System.Numerics;
using System.Threading.Tasks;
using WoWHelper.Code;
using WoWHelper.Code.WorldState;

namespace WoWHelper
{
    // PlayerGoal.FIND_ENEMY_TARGET: pick a farming location, walk there (WowRouteNavigator),
    // then lap its route cycling targets until something engageable turns up, and engage it.
    // The fallback goal: picked whenever nothing higher-priority applies.
    public class WowFindEnemyTargetGoal : WowGoal<WowFindEnemyTargetGoal.FindEnemyTargetState>
    {
        public enum FindEnemyTargetState
        {
            PICK_FARMING_LOCATION_CONFIG,
            BUILD_ROUTE_TO_FARMING_LOCATION,
            NAVIGATE_TO_FARMING_LOCATION,
            PICK_NEXT_WAYPOINT,
            FACE_WAYPOINT,
            WALK_TO_WAYPOINT,
            WALK_TO_TARGETED_ENEMY,
            START_ENGAGE_TARGETED_ENEMY,
            EXECUTE_ENGAGE_TARGETED_ENEMY
        }

        // How often we check whether the target marker is on screen while walking the
        // farming route. Each scan is a full-screen capture, and usually there's no target
        // at all, so it's deliberately slow.
        private const int PATHFINDING_TARGET_MARKER_SCAN_INTERVAL_MILLIS = 1000;

        private readonly WowRouteNavigator navigator;

        private long lastFindTargetTime;
        private int findTargetCount;

        public WowFindEnemyTargetGoal(WowPlayer player) : base(player)
        {
            navigator = new WowRouteNavigator(player);
        }

        protected override FindEnemyTargetState InitialState => FindEnemyTargetState.PICK_FARMING_LOCATION_CONFIG;

        protected override Task OnEnterTask()
        {
            // So we don't jump the instant we start walking.
            Player.ResetJumpTimer();
            return Task.CompletedTask;
        }

        public override async Task ExecuteTask()
        {
            await Player.MaintainBuffsForEngageTask();
            UpdateStateFromTarget();
            Console.WriteLine($"{GetType().Name}, State = {State}, Walking? {Player.WalkingForward}");

            switch (State)
            {
                case FindEnemyTargetState.PICK_FARMING_LOCATION_CONFIG:
                    await Player.PickFarmingLocationConfig();
                    TransitionTo(FindEnemyTargetState.BUILD_ROUTE_TO_FARMING_LOCATION);
                    break;
                case FindEnemyTargetState.BUILD_ROUTE_TO_FARMING_LOCATION:
                    navigator.Start(WowPathfinding.GetRouteToTarget(Player, Player.FarmingLocationConfiguration.Route));
                    TransitionTo(FindEnemyTargetState.NAVIGATE_TO_FARMING_LOCATION);
                    break;
                case FindEnemyTargetState.NAVIGATE_TO_FARMING_LOCATION:
                    await navigator.ExecuteTask();
                    if (navigator.HasArrived)
                    {
                        // Switch from the route that got us here to the farming route itself.
                        // -1 = not started, so PickNextWaypoint starts at the closest waypoint.
                        Player.SetCurrentRoute(Player.FarmingLocationConfiguration.Route, -1);
                        TransitionTo(FindEnemyTargetState.PICK_NEXT_WAYPOINT);
                    }
                    else if (navigator.HasCrossedZone)
                    {
                        TransitionTo(FindEnemyTargetState.BUILD_ROUTE_TO_FARMING_LOCATION);
                    }
                    break;
                case FindEnemyTargetState.PICK_NEXT_WAYPOINT:
                    Player.PickNextWaypoint();
                    TransitionTo(FindEnemyTargetState.FACE_WAYPOINT);
                    Console.WriteLine($"Picked next waypoint: {Player.CurrentWaypoint}");
                    break;
                case FindEnemyTargetState.FACE_WAYPOINT:
                    await Player.FaceWaypointTask();
                    TransitionTo(FindEnemyTargetState.WALK_TO_WAYPOINT);
                    break;
                case FindEnemyTargetState.WALK_TO_WAYPOINT:
                    await TargetEnemyTask();

                    WowRoute route = Player.CurrentRoute;
                    Vector2 waypoint = Player.CurrentWaypoint;
                    float targetDistance = Vector2.Distance(Player.WorldState.PlayerLocation, waypoint);
                    bool arrived = targetDistance <= route.DistanceTolerance;
                    if (arrived && route.ShouldStopAtWaypoint(waypoint))
                    {
                        await Player.EndWalkForwardTask();
                    }
                    else
                    {
                        await Player.WalkToWaypointTask();
                    }

                    if (arrived)
                    {
                        Console.WriteLine($"Arrived at {waypoint}, distance away {targetDistance}, picking next waypoint");
                        TransitionTo(FindEnemyTargetState.PICK_NEXT_WAYPOINT);
                    }
                    break;
                case FindEnemyTargetState.WALK_TO_TARGETED_ENEMY:
                    var canStillSeeTargetMarker = await Player.WalkToTargetMarkerTask();
                    if (!canStillSeeTargetMarker || !Player.WorldState.IsTargetAttackable)
                    {
                        TransitionTo(FindEnemyTargetState.FACE_WAYPOINT);
                    }

                    // Probably want some way of getting out of this state, but is this the right one?  CanEngageTarget
                    // will skip out of this already
                    if (Player.TargetMarkerIsWithinMeleeRangeFromCenter())
                    {
                        await Player.StartAttackTask();
                        //TransitionTo(FindEnemyTargetState.START_ENGAGE_TARGETED_ENEMY);
                    }
                    break;
                case FindEnemyTargetState.START_ENGAGE_TARGETED_ENEMY:
                    // TODO: actually implement this
                    //await Player.EndWalkForwardTask();
                    //await Player.StartAttackTask();
                    //await Player.FaceTargetMarkerTask(refreshTargetMarker: true);
                    await Player.StartEngageTask();
                    TransitionTo(FindEnemyTargetState.EXECUTE_ENGAGE_TARGETED_ENEMY);
                    break;
                case FindEnemyTargetState.EXECUTE_ENGAGE_TARGETED_ENEMY:
                    // TODO: actually implement this
                    //await Player.EndWalkForwardTask();
                    //await Player.StartAttackTask();
                    //await Player.FaceTargetMarkerTask(refreshTargetMarker: true);
                    if (!await Player.ExecuteEngageTask())
                    {
                        TransitionTo(FindEnemyTargetState.FACE_WAYPOINT);
                    }
                    break;
            }
        }

        // Transitions that can fire from any route-walking state, checked at the top of every
        // tick before the switch: an engageable target, or one we should walk towards.
        private void UpdateStateFromTarget()
        {
            // TODO: These first 4 levels where Warrior doesn't have charge are really funky, try and figure out a cleaner way to handle it all... or not

            if (Player.FarmingLocationConfiguration == null)
            {
                return;
            }

            // TODO: invert the logic here so we opt in instead of opt out?
            // Not yet done initial setup like picking a waypoint? Wait until we've done that
            if (State == FindEnemyTargetState.PICK_FARMING_LOCATION_CONFIG ||
                State == FindEnemyTargetState.PICK_NEXT_WAYPOINT ||
                State == FindEnemyTargetState.BUILD_ROUTE_TO_FARMING_LOCATION ||
                State == FindEnemyTargetState.NAVIGATE_TO_FARMING_LOCATION)
            {
                return;
            }

            // Already engaging a target? Stay the course
            if (State == FindEnemyTargetState.START_ENGAGE_TARGETED_ENEMY ||
                State == FindEnemyTargetState.EXECUTE_ENGAGE_TARGETED_ENEMY)
            {
                return;
            }

            if (GeneralHelpers.CurrentTimeInsideDuration(Player.LastLineOfSightBailoutTime, WowConstants.LINE_OF_SIGHT_RETARGET_SUPPRESS_MILLIS))
            {
                return;
            }

            if (Player.CanEngageTarget())
            {
                TransitionTo(FindEnemyTargetState.START_ENGAGE_TARGETED_ENEMY);
                return;
            }

            if (Player.FarmingLocationConfiguration.ChaseOutOfRangeTargets &&
                !GeneralHelpers.CurrentTimeInsideDuration(Player.LastFindTargetMarkerTime, PATHFINDING_TARGET_MARKER_SCAN_INTERVAL_MILLIS) &&
                Player.TryFindTargetMarkerOnScreen())
            {
                TransitionTo(FindEnemyTargetState.WALK_TO_TARGETED_ENEMY);
                return;
            }
        }

        // Presses the route's target-finding key (Tab, the "0 Targ" macro, or alternating),
        // at most once every TIME_BETWEEN_FIND_TARGET_MILLIS.
        private async Task TargetEnemyTask()
        {
            if (GeneralHelpers.CurrentTimeInsideDuration(lastFindTargetTime, WowConstants.TIME_BETWEEN_FIND_TARGET_MILLIS))
            {
                return;
            }

            lastFindTargetTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            findTargetCount++;

            switch (Player.FarmingLocationConfiguration.TargetFindMethod)
            {
                case TargetFindMethod.TAB:
                    await WowInput.PressKey(WowInput.TAB_TARGET);
                    break;
                case TargetFindMethod.MACRO:
                    await WowInput.PressKey(WowInput.FIND_TARGET_MACRO);
                    break;
                case TargetFindMethod.ALTERNATE:
                    await WowInput.PressKey(findTargetCount % 2 == 0 ? WowInput.TAB_TARGET : WowInput.FIND_TARGET_MACRO);
                    break;
            }
        }
    }
}
