using System;
using System.Numerics;
using System.Threading.Tasks;
using WoWHelper.Code;
using WoWHelper.Code.WorldState;

namespace WoWHelper
{
    // State machine to walk WowPlayer.CurrentRoute from the start endpoint to the end
    // CurrentWaypoint/Index stay on the Player
    public class WowRouteNavigator : WowStateMachine<WowRouteNavigator.NavigateToEndOfCurrentRouteState>
    {
        public enum NavigateToEndOfCurrentRouteState
        {
            PICK_NEXT_WAYPOINT,
            FACE_WAYPOINT,
            WALK_TO_WAYPOINT,
            CROSSING_ZONE,
            CROSSED_ZONE,
            ARRIVED_AT_END_OF_ROUTE
        }

        public bool HasArrived => State == NavigateToEndOfCurrentRouteState.ARRIVED_AT_END_OF_ROUTE;
        public bool HasCrossedZone => State == NavigateToEndOfCurrentRouteState.CROSSED_ZONE;

        public WowRouteNavigator(WowPlayer player) : base(player, NavigateToEndOfCurrentRouteState.ARRIVED_AT_END_OF_ROUTE) { }

        public void Start(WowRoute route)
        {
            Player.SetCurrentRoute(route, 0);
            ResetTo(NavigateToEndOfCurrentRouteState.FACE_WAYPOINT);
        }

        public override async Task ExecuteTask()
        {
            Console.WriteLine($"WowRouteNavigator.ExecuteTask, State = {State}");

            WowRoute route = Player.CurrentRoute;

            // Checked every tick, not just while CROSSING_ZONE, since the border can come before
            // FromPoint. Past it, this route's coordinates mean nothing, so stop following it.
            WowZoneCrossing zoneCrossing = route.ZoneCrossingAtEnd;
            if (zoneCrossing != null && Player.WorldState.CurrentZone == zoneCrossing.ToZone)
            {
                Console.WriteLine($"Crossed into {zoneCrossing.ToZone}");
                await Player.EndWalkForwardTask();
                TransitionTo(NavigateToEndOfCurrentRouteState.CROSSED_ZONE);
                return;
            }

            switch (State)
            {
                case NavigateToEndOfCurrentRouteState.PICK_NEXT_WAYPOINT:
                    Player.PickNextWaypoint();
                    TransitionTo(NavigateToEndOfCurrentRouteState.FACE_WAYPOINT);
                    Console.WriteLine($"Picked next waypoint: {Player.CurrentWaypoint}");
                    break;
                case NavigateToEndOfCurrentRouteState.FACE_WAYPOINT:
                    await Player.FaceWaypointTask();
                    TransitionTo(NavigateToEndOfCurrentRouteState.WALK_TO_WAYPOINT);
                    break;
                case NavigateToEndOfCurrentRouteState.WALK_TO_WAYPOINT:
                    Vector2 waypoint = Player.CurrentWaypoint;
                    float targetDistance = Vector2.Distance(Player.WorldState.PlayerLocation, waypoint);
                    bool isFinalWaypointInRoute = Player.CurrentWaypointIndex == route.Waypoints.Count - 1;
                    float distanceTolerance = isFinalWaypointInRoute && zoneCrossing == null ? WowConstants.NPC_FINAL_WAYPOINT_TOLERANCE : route.DistanceTolerance;
                    bool arrived = targetDistance <= distanceTolerance;
                    if (!arrived)
                    {
                        await Player.WalkToWaypointTask();
                        break;
                    }

                    bool stopAtWaypoint = route.ShouldStopAtWaypoint(waypoint);
                    if (stopAtWaypoint)
                    {
                        await Player.EndWalkForwardTask();
                    }

                    if (isFinalWaypointInRoute && zoneCrossing != null)
                    {
                        Console.WriteLine($"Arrived at {waypoint}, starting {zoneCrossing}");
                        if (stopAtWaypoint)
                        {
                            // CrossZoneTask turns while walking, so line up before it starts.
                            await Player.FaceZoneCrossingTask(zoneCrossing);
                        }
                        TransitionTo(NavigateToEndOfCurrentRouteState.CROSSING_ZONE);
                    }
                    else if (isFinalWaypointInRoute)
                    {
                        Console.WriteLine($"Arrived at {waypoint}, last waypoint in route");
                        TransitionTo(NavigateToEndOfCurrentRouteState.ARRIVED_AT_END_OF_ROUTE);
                        await Player.EndWalkForwardTask();
                    }
                    else
                    {
                        Console.WriteLine($"Arrived at {waypoint}, distance away {targetDistance}, picking next waypoint");
                        TransitionTo(NavigateToEndOfCurrentRouteState.PICK_NEXT_WAYPOINT);
                    }
                    break;
                case NavigateToEndOfCurrentRouteState.CROSSING_ZONE:
                    await Player.CrossZoneTask(zoneCrossing);
                    break;
                case NavigateToEndOfCurrentRouteState.CROSSED_ZONE:
                case NavigateToEndOfCurrentRouteState.ARRIVED_AT_END_OF_ROUTE:
                    break;
            }
        }
    }
}
