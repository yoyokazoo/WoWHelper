using System.Collections.Generic;
using System.Numerics;

namespace WoWHelper.Code.WorldState
{
    public class WowRoute
    {
        public const float DEFAULT_DISTANCE_TOLERANCE = 0.1f;

        public enum WaypointTraversalMethod
        {
            CIRCULAR, // go from start -> end, then restart at start
            LINEAR // go from start -> end -> start
        }

        public enum WaypointWalkingMethod
        {
            SMOOTH, // keep walking through each waypoint, turning on the move where possible
            PRECISE // stop at each waypoint, and turn in place before walking to the next
        }

        public string Name { get; set; }
        public WowZone Zone { get; set; }
        public int MinimumLevel { get; set; }
        public WowFaction Faction { get; set; }
        public WaypointTraversalMethod TraversalMethod { get; set; }
        public WaypointWalkingMethod WalkingMethod { get; set; }
        public float DistanceTolerance { get; set; }

        public List<Vector2> Waypoints { get; set; }

        public WowZoneCrossing ZoneCrossingAtEnd { get; set; }

        // Only set on dynamic routes (WowPathfinding.GetRouteToTarget), which can be stitched
        // together from both SMOOTH and PRECISE routes: the waypoints that came from PRECISE ones.
        public HashSet<Vector2> PreciseWaypoints { get; set; }

        public WowRoute()
        {
            TraversalMethod = WaypointTraversalMethod.LINEAR;
            WalkingMethod = WaypointWalkingMethod.SMOOTH;
            DistanceTolerance = DEFAULT_DISTANCE_TOLERANCE;
            Zone = WowZone.Unknown;
            Faction = WowFaction.EITHER;
        }

        public bool ShouldStopAtWaypoint(Vector2 waypoint)
        {
            return WalkingMethod == WaypointWalkingMethod.PRECISE ||
                (PreciseWaypoints != null && PreciseWaypoints.Contains(waypoint));
        }

        public override string ToString()
        {
            return $"WowRoute ({(string.IsNullOrEmpty(Name) ? "NO NAME" : Name)})";
        }
    }
}
