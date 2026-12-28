using System;
using System.Collections.Generic;
using System.Numerics;

namespace WoWHelper.Code.WorldState
{
    public static class WowWalkingRoutes
    {
        #region Durotar

        public static readonly WowRoute BOARS_AND_SCORPS_TO_MERCHANT_ROUTE = new WowRoute
        {
            Name = "BOARS_AND_SCORPS_TO_MERCHANT_ROUTE",
            Zone = WowZone.Durotar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(44.19f, 66.23f),
                new Vector2(44.31f, 67.14f),
                new Vector2(43.81f, 67.96f),
                new Vector2(42.58f, 67.34f),
            },
        };

        public static readonly WowRoute BOARS_AND_SCORPS_TO_WARRIOR_TRAINER_ROUTE = new WowRoute
        {
            Name = "BOARS_AND_SCORPS_TO_WARRIOR_TRAINER_ROUTE",
            Zone = WowZone.Durotar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(44.19f, 66.23f),
                new Vector2(44.33f, 67.07f),
                new Vector2(43.44f, 68.62f),
                new Vector2(42.89f, 69.44f)
            },
        };

        public static readonly WowRoute BOARS_AND_SCORPS_TO_IMPS = new WowRoute
        {
            Name = "BOARS_AND_SCORPS_TO_IMPS",
            Zone = WowZone.Durotar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(44.29f, 62.22f),
                new Vector2(44.32f, 60.94f),
                new Vector2(44.36f, 58.71f),
            },
        };

        public static readonly WowRoute BOARS_AND_SCORPS_TO_SCORPS = new WowRoute
        {
            Name = "BOARS_AND_SCORPS_TO_SCORPS",
            Zone = WowZone.Durotar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(40.71f, 66.17f),
                new Vector2(40.60f, 65.42f),
                new Vector2(40.85f, 64.59f),
                new Vector2(41.03f, 64.58f),
            },
        };

        public static readonly WowRoute VALLEY_OF_TRIALS_TO_RAZOR_HILL_LOOP = new WowRoute
        {
            Name = "VALLEY_OF_TRIALS_TO_RAZOR_HILL_LOOP",
            Zone = WowZone.Durotar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(43.81f, 67.96f),
                new Vector2(43.80f, 68.36f),
                new Vector2(46.51f, 68.22f),
                new Vector2(47.74f, 67.38f),
                new Vector2(48.59f, 68.03f),
                new Vector2(48.69f, 69.18f),
                new Vector2(49.16f, 69.30f),
                new Vector2(49.44f, 68.22f),
                new Vector2(50.10f, 68.49f),
                new Vector2(51.82f, 68.13f),
                new Vector2(51.82f, 66.99f),
            }
        };

        public static readonly WowRoute RAZOR_HILL_LOOP_TO_RAZOR_HILL = new WowRoute
        {
            Name = "RAZOR_HILL_LOOP_TO_RAZOR_HILL",
            Zone = WowZone.Durotar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(53.74f, 47.89f),
                new Vector2(52.98f, 47.02f),
                new Vector2(52.61f, 45.56f),
                new Vector2(52.47f, 44.34f),
                new Vector2(52.74f, 42.58f),
                new Vector2(52.55f, 42.21f),
            }
        };

        public static readonly WowRoute RAZOR_HILL_TO_MERCHANT = new WowRoute
        {
            Name = "RAZOR_HILL_TO_MERCHANT",
            Zone = WowZone.Durotar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(52.55f, 42.21f),
                new Vector2(52.98f, 41.03f),
            }
        };

        public static readonly WowRoute RAZOR_HILL_TO_WARRIOR_TRAINER = new WowRoute
        {
            Name = "RAZOR_HILL_TO_WARRIOR_TRAINER",
            Zone = WowZone.Durotar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(52.74f, 42.58f),
                new Vector2(53.71f, 42.52f),
                new Vector2(53.84f, 42.96f),
                new Vector2(53.96f, 42.97f),
                new Vector2(54.07f, 42.44f),
                new Vector2(54.19f, 42.47f),
            },
            DistanceTolerance = 0.04f
        };

        public static readonly WowRoute RAZOR_HILL_TO_ORG_ENTRANCE = new WowRoute
        {
            Name = "RAZOR_HILL_TO_ORG_ENTRANCE",
            Zone = WowZone.Durotar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(52.55f, 42.21f),
                new Vector2(52.35f, 39.17f),
                new Vector2(52.41f, 33.23f),
                new Vector2(50.33f, 29.81f),
                new Vector2(48.61f, 28.66f),
                new Vector2(47.61f, 23.55f),
                new Vector2(46.72f, 22.40f),
                new Vector2(46.37f, 19.16f),
                new Vector2(46.19f, 17.12f),
                new Vector2(45.55f, 12.36f),
            }
        };

        public static readonly WowRoute ORG_ENTRANCE_TO_DUROTAR_SKULL_ROCK_COAST = new WowRoute
        {
            Name = "ORG_ENTRANCE_TO_DUROTAR_SKULL_ROCK_COAST",
            Zone = WowZone.Durotar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(46.37f, 19.16f),
                new Vector2(47.75f, 18.52f),
                new Vector2(49.77f, 18.06f),
                new Vector2(50.92f, 16.38f),
                new Vector2(52.62f, 17.13f),
                new Vector2(52.93f, 17.36f),
            }
        };

        // Need to implement cross-zone pathing to work with Org
        /*
        public static readonly WowRoute ORG_ENTRANCE_TO_SKINNING_TRAINER = new WowRoute
        {
            Name = "ORG_ENTRANCE_TO_SKINNING_TRAINER",
            Zone = WowZone.Durotar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(45.55f, 12.36f),
                new Vector2(48.73f, 
            }
        };
        */

        #endregion

        #region Orgrimmar

        public static readonly WowRoute ORGRIMMAR_ENTRANCE_ROUTE = new WowRoute
        {
            Name = "ORGRIMMAR_ENTRANCE_ROUTE",
            Zone = WowZone.Orgrimmar,
            Faction = WowFaction.HORDE,

            Waypoints = new List<Vector2>
            {
                new Vector2(49.02f, 94.24f),
                new Vector2(48.71f, 90.27f),
                new Vector2(52.91f, 89.44f),
                new Vector2(52.22f, 81.56f),
                new Vector2(52.58f, 74.95f),
                new Vector2(50.52f, 71.63f),
            }
        };

        #endregion

        #region Teldrassil

        public static readonly WowRoute TELDRASSIL_ANIMALS_TO_MERCHANT_ROUTE = new WowRoute
        {
            Name = "TELDRASSIL_ANIMALS_TO_MERCHANT_ROUTE",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(62.37f, 38.78f),
                new Vector2(61.87f, 40.18f),
                new Vector2(62.03f, 42.28f),
                new Vector2(61.25f, 42.43f),
                new Vector2(60.11f, 42.64f),
                new Vector2(59.80f, 42.02f),
                new Vector2(59.31f, 41.09f),
            },
        };

        public static readonly WowRoute TELDRASSIL_MERCHANT_TO_TRAINER_ROUTE = new WowRoute
        {
            Name = "TELDRASSIL_MERCHANT_TO_WARRIOR_TRAINER_ROUTE",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(59.80f, 42.02f),
                new Vector2(59.48f, 41.05f),
                new Vector2(59.16f, 40.27f),
                new Vector2(59.21f, 39.64f),
                new Vector2(59.27f, 39.10f),
            },
        };

        public static readonly WowRoute TELDRASSIL_TRAINER_TO_WARRIOR_TRAINER_ROUTE = new WowRoute
        {
            Name = "TELDRASSIL_TRAINER_TO_WARRIOR_TRAINER_ROUTE",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(59.27f, 39.10f),
                new Vector2(59.64f, 38.44f),
            },
        };

        public static readonly WowRoute TELDRASSIL_TRAINER_TO_ROGUE_TRAINER_ROUTE = new WowRoute
        {
            Name = "TELDRASSIL_TRAINER_TO_ROGUE_TRAINER_ROUTE",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(59.27f, 39.10f),
                new Vector2(59.64f, 38.66f),
            },
        };

        // TODO: this route can't be joined or started mid-way, only at its first/last waypoint. If this ever becomes a problem,
        // add an EndpointsOnly flag to WowRoute that exposes just those two waypoints as EntryPoints, and have the
        // nearest-route/nearest-waypoint/intersection logic in WowPathfinding and PickStartingWaypoint use them.
        public static readonly WowRoute TELDRASSIL_BASE_OF_STAIRS_TO_DRUID_TRAINER = new WowRoute
        {
            Name = "TELDRASSIL_BASE_OF_STAIRS_TO_DRUID_TRAINER",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(57.43f, 41.96f),
                new Vector2(57.54f, 41.65f),
                new Vector2(57.77f, 41.10f),
                new Vector2(57.98f, 40.63f),
                new Vector2(58.06f, 40.25f),
                new Vector2(58.08f, 39.81f),
                new Vector2(58.11f, 39.38f),
                new Vector2(58.25f, 38.98f),
                new Vector2(58.47f, 38.72f),
                new Vector2(58.77f, 38.60f),
                new Vector2(58.80f, 38.88f),
                new Vector2(58.59f, 38.97f),
                new Vector2(58.36f, 39.37f),
                new Vector2(58.24f, 39.86f),
                new Vector2(58.31f, 40.60f),
                new Vector2(58.49f, 40.78f),
                new Vector2(58.61f, 40.48f),
                new Vector2(58.62f, 40.28f),
            },
        };

        public static readonly WowRoute TELDRASSIL_MERCHANTS_TO_BASE_OF_STAIRS = new WowRoute
        {
            Name = "TELDRASSIL_MERCHANTS_TO_BASE_OF_STAIRS",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(60.11f, 42.64f),
                new Vector2(59.79f, 43.17f),
                new Vector2(58.64f, 42.98f),
                new Vector2(57.43f, 41.96f),
            },
        };

        public static readonly WowRoute TELDRASSIL_LEVEL_1_TO_4_ROUTE = new WowRoute
        {
            Name = "TELDRASSIL_LEVEL_1_TO_4_ROUTE",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(61.73f, 35.95f),
                new Vector2(61.98f, 35.37f),
                new Vector2(60.71f, 34.76f),
                new Vector2(60.23f, 34.38f),
                new Vector2(59.27f, 33.39f),
                new Vector2(58.04f, 32.94f),
            },
        };

        public static readonly WowRoute TELDRASSIL_LEVEL_4_TO_7_ROUTE = new WowRoute
        {
            Name = "TELDRASSIL_LEVEL_4_TO_7_ROUTE",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(60.11f, 42.64f),
                new Vector2(60.68f, 43.75f),
                new Vector2(61.37f, 44.98f),
                new Vector2(61.22f, 46.40f),
                new Vector2(61.14f, 47.13f),
                new Vector2(61.26f, 48.05f),
                new Vector2(61.43f, 49.88f),
                new Vector2(61.50f, 50.74f),
                new Vector2(63.13f, 52.32f),
            },
        };

        public static readonly WowRoute TELDRASSIL_LEVEL_7_TO_DOLANAAR = new WowRoute
        {
            Name = "TELDRASSIL_LEVEL_7_TO_DOLANAAR",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(64.46f, 55.66f),
                new Vector2(63.36f, 53.79f),
                new Vector2(62.12f, 55.31f),
                new Vector2(61.16f, 56.40f),
                new Vector2(59.74f, 57.34f),
                new Vector2(58.35f, 57.54f),
                new Vector2(57.32f, 57.64f),
                new Vector2(56.32f, 57.80f),
                new Vector2(55.85f, 58.32f),
            },
        };

        public static readonly WowRoute DOLANAAR_TO_WARRIOR_TRAINER = new WowRoute
        {
            Name = "DOLANAAR_TO_WARRIOR_TRAINER",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(55.85f, 58.32f),
                new Vector2(55.95f, 58.78f),
                new Vector2(56.22f, 59.20f),
            },
        };

        public static readonly WowRoute DOLANAAR_TO_ROGUE_TRAINER = new WowRoute
        {
            Name = "DOLANAAR_TO_ROGUE_TRAINER",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(55.85f, 58.32f),
                new Vector2(55.95f, 58.78f),
                new Vector2(56.38f, 60.14f),
            },
        };

        public static readonly WowRoute DOLANAAR_TO_DRUID_TRAINER = new WowRoute
        {
            Name = "DOLANAAR_TO_DRUID_TRAINER",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(55.85f, 58.32f),
                new Vector2(56.39f, 58.35f),
                new Vector2(56.99f, 58.81f),
                new Vector2(57.24f, 60.10f),
                new Vector2(56.80f, 61.22f),
                new Vector2(55.94f, 61.57f),
            },
        };

        public static readonly WowRoute DOLANAAR_TO_MERCHANT = new WowRoute
        {
            Name = "DOLANAAR_TO_MERCHANT",
            Zone = WowZone.Teldrassil,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(55.85f, 58.32f),
                new Vector2(55.95f, 58.78f),
                new Vector2(55.89f, 59.21f),
            },
        };

        #endregion

        #region Dun Morogh

        public static readonly WowRoute DUN_MOROGH_LEVEL_1_TO_MERCHANT = new WowRoute
        {
            Name = "DUN_MOROGH_LEVEL_1_TO_MERCHANT",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(28.92f, 72.71f),
                new Vector2(28.81f, 69.99f),
                new Vector2(28.79f, 69.22f),
                new Vector2(28.80f, 68.61f),
                new Vector2(28.61f, 68.61f),
                new Vector2(28.60f, 68.04f),
                new Vector2(28.66f, 67.74f),
            },
        };

        public static readonly WowRoute DUN_MOROGH_MERCHANT_TO_ANVILMAR = new WowRoute
        {
            Name = "DUN_MOROGH_MERCHANT_TO_ANVILMAR",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(29.98f, 71.52f),
                new Vector2(29.70f, 71.58f),
                new Vector2(29.11f, 71.30f),
                new Vector2(28.91f, 70.71f),
                new Vector2(28.81f, 69.99f),
                new Vector2(28.79f, 69.24f),
                new Vector2(28.79f, 68.62f),
                new Vector2(28.97f, 68.61f),
                new Vector2(28.98f, 67.90f),
            },
        };

        public static readonly WowRoute DUN_MOROGH_ANVILMAR_TO_HUNTER_TRAINER = new WowRoute
        {
            Name = "DUN_MOROGH_ANVILMAR_TO_HUNTER_TRAINER",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(28.98f, 67.90f),
                new Vector2(29.18f, 67.45f),
            },
        };

        public static readonly WowRoute DUN_MOROGH_ANVILMAR_TO_PALADIN_TRAINER = new WowRoute
        {
            Name = "DUN_MOROGH_ANVILMAR_TO_PALADIN_TRAINER",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(28.98f, 67.90f),
                new Vector2(28.98f, 68.24f),
                new Vector2(28.83f, 68.33f),
            },
        };

        public static readonly WowRoute DUN_MOROGH_ANVILMAR_TO_SHAMAN_TRAINER = new WowRoute
        {
            Name = "DUN_MOROGH_ANVILMAR_TO_SHAMAN_TRAINER",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(28.98f, 67.90f),
                new Vector2(29.13f, 67.40f),
                new Vector2(28.79f, 67.05f),
                new Vector2(28.79f, 66.72f),
                new Vector2(29.06f, 66.72f),
                new Vector2(29.08f, 66.25f),
                new Vector2(28.90f, 66.24f),
                new Vector2(28.79f, 66.19f),
            },
        };

        public static readonly WowRoute DUN_MOROGH_LEVEL_1_TO_LEVEL_4 = new WowRoute
        {
            Name = "DUN_MOROGH_LEVEL_1_TO_LEVEL_4",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(27.07f, 76.01f),
                new Vector2(26.55f, 77.74f),
            },
        };

        public static readonly WowRoute DUN_MOROGH_COLDRIDGE_TO_KHARANOS = new WowRoute
        {
            Name = "DUN_MOROGH_COLDRIDGE_TO_KHARANOS",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            MinimumLevel = 6,

            Waypoints = new List<Vector2>
            {
                new Vector2(29.98f, 71.52f),
                new Vector2(30.26f, 72.54f),
                new Vector2(31.06f, 72.34f),
                new Vector2(32.06f, 72.75f),
                new Vector2(32.97f, 72.50f),
                new Vector2(33.66f, 71.68f),
                new Vector2(34.02f, 71.75f),
                new Vector2(34.39f, 70.78f),
                new Vector2(33.98f, 70.35f),
                new Vector2(33.89f, 69.82f),
                new Vector2(34.22f, 69.30f),
                new Vector2(34.76f, 69.48f),
                new Vector2(35.38f, 69.34f),
                new Vector2(34.94f, 68.26f),
                new Vector2(35.22f, 67.99f),
                new Vector2(35.65f, 67.86f),
                new Vector2(35.50f, 67.32f),
                new Vector2(35.80f, 66.66f),
                new Vector2(35.58f, 65.45f),
                new Vector2(35.31f, 64.11f),
                new Vector2(35.36f, 62.27f),
                new Vector2(35.70f, 61.86f),
                new Vector2(36.23f, 61.88f),
                new Vector2(37.07f, 62.26f),
                new Vector2(38.27f, 62.82f),
                new Vector2(39.41f, 63.72f),
                new Vector2(40.86f, 64.47f),
                new Vector2(42.21f, 65.07f),
                new Vector2(43.80f, 64.53f),
                new Vector2(44.95f, 63.51f),
                new Vector2(45.98f, 62.07f),
                new Vector2(46.33f, 61.48f),
                new Vector2(46.42f, 60.48f),
                new Vector2(46.97f, 59.65f),
                new Vector2(47.06f, 57.56f),
                new Vector2(46.85f, 56.03f),
                new Vector2(46.54f, 54.91f),
            },
        };

        public static readonly WowRoute KHARANOS_TO_CLASS_BUILDING = new WowRoute
        {
            Name = "KHARANOS_TO_CLASS_BUILDING",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(46.54f, 54.91f),
                new Vector2(46.46f, 53.02f),
                new Vector2(46.44f, 52.61f),
                new Vector2(46.97f, 52.49f),
                new Vector2(46.96f, 51.92f),
                new Vector2(47.26f, 51.95f),
                new Vector2(47.49f, 51.96f),
            },
        };

        public static readonly WowRoute KHARANOS_TO_MERCHANT = new WowRoute
        {
            Name = "KHARANOS_TO_MERCHANT",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(46.44f, 52.61f),
                new Vector2(46.37f, 51.72f),
                new Vector2(45.94f, 51.83f),
                new Vector2(45.65f, 51.85f),
                new Vector2(45.58f, 52.08f),
                new Vector2(45.29f, 52.19f),
            },
        };

        public static readonly WowRoute KHARANOS_TO_HUNTER_TRAINER = new WowRoute
        {
            Name = "KHARANOS_TO_HUNTER_TRAINER",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(46.44f, 52.61f),
                new Vector2(45.92f, 52.51f),
                new Vector2(45.81f, 53.04f),
            },
        };

        public static readonly WowRoute KHARANOS_CLASS_BUILDING_TO_SHAMAN_TRAINER = new WowRoute
        {
            Name = "KHARANOS_CLASS_BUILDING_TO_SHAMAN_TRAINER",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(47.49f, 51.96f),
                new Vector2(47.59f, 51.95f),
            },
        };

        public static readonly WowRoute KHARANOS_CLASS_BUILDING_TO_PALADIN_TRAINER = new WowRoute
        {
            Name = "KHARANOS_CLASS_BUILDING_TO_PALADIN_TRAINER",
            Zone = WowZone.DunMorogh,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(47.49f, 51.96f),
                new Vector2(47.60f, 52.07f),
            },
        };

        #endregion

        #region Elwynn Forest

        public static readonly WowRoute ELWYNN_FOREST_STARTING_TO_LEVEL_1_ANIMALS = new WowRoute
        {
            Name = "ELWYNN_FOREST_STARTING_TO_LEVEL_1_ANIMALS",
            Zone = WowZone.ElwynnForest,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(47.86f, 42.28f),
                new Vector2(45.90f, 43.24f),
            },
        };

        public static readonly WowRoute ELWYNN_FOREST_STARTING_TO_REPAIR = new WowRoute
        {
            Name = "ELWYNN_FOREST_STARTING_TO_REPAIR",
            Zone = WowZone.ElwynnForest,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(47.86f, 42.28f),
                new Vector2(47.69f, 41.42f),
            },
        };

        public static readonly WowRoute ELWYNN_FOREST_STARTING_TO_PRIEST_TRAINER = new WowRoute
        {
            Name = "ELWYNN_FOREST_STARTING_TO_PRIEST_TRAINER",
            Zone = WowZone.ElwynnForest,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(47.86f, 42.28f),
                new Vector2(48.80f, 41.67f),
                new Vector2(48.92f, 41.15f),
                new Vector2(49.19f, 40.97f),
                new Vector2(49.35f, 40.40f),
                new Vector2(49.67f, 40.54f),
                new Vector2(49.83f, 39.93f),
                new Vector2(49.81f, 39.49f),
            },
        };

        public static readonly WowRoute ELWYNN_FOREST_STARTING_TO_WARLOCK_TRAINER = new WowRoute
        {
            Name = "ELWYNN_FOREST_STARTING_TO_WARLOCK_TRAINER",
            Zone = WowZone.ElwynnForest,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(47.86f, 42.28f),
                new Vector2(48.00f, 42.74f),
                new Vector2(49.42f, 43.82f),
                new Vector2(49.56f, 43.29f),
                new Vector2(49.87f, 42.65f),
            },
        };

        public static readonly WowRoute ELWYNN_FOREST_STARTING_TO_GOLDSHIRE = new WowRoute
        {
            Name = "ELWYNN_FOREST_STARTING_TO_GOLDSHIRE",
            Zone = WowZone.ElwynnForest,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(47.86f, 42.28f),
                new Vector2(47.62f, 42.57f),
                new Vector2(47.43f, 44.66f),
                new Vector2(46.66f, 45.97f),
                new Vector2(47.19f, 47.29f),
                new Vector2(46.82f, 48.07f),
                new Vector2(45.55f, 47.85f),
                new Vector2(45.44f, 48.98f),
                new Vector2(46.13f, 50.10f),
                new Vector2(47.55f, 53.22f),
                new Vector2(47.27f, 55.67f),
                new Vector2(46.10f, 58.25f),
                new Vector2(45.55f, 60.90f),
                new Vector2(42.95f, 64.42f),
                new Vector2(42.44f, 65.58f),
            },
        };

        public static readonly WowRoute GOLDSHIRE_TO_PRIEST_TRAINER = new WowRoute
        {
            Name = "GOLDSHIRE_TO_PRIEST_TRAINER",
            Zone = WowZone.ElwynnForest,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(42.44f, 65.58f),
                new Vector2(42.81f, 65.63f),
                new Vector2(43.20f, 65.69f),
                new Vector2(43.18f, 66.07f),
                new Vector2(43.53f, 66.00f),
                new Vector2(43.50f, 66.38f),
                new Vector2(43.85f, 66.46f),
                new Vector2(43.87f, 66.21f),
                new Vector2(43.58f, 66.15f),
                new Vector2(43.40f, 65.71f),
                new Vector2(43.28f, 65.72f),
            },
        };

        public static readonly WowRoute GOLDSHIRE_TO_WARLOCK_TRAINER = new WowRoute
        {
            Name = "GOLDSHIRE_TO_WARLOCK_TRAINER",
            Zone = WowZone.ElwynnForest,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,
            WalkingMethod = WowRoute.WaypointWalkingMethod.PRECISE,

            Waypoints = new List<Vector2>
            {
                new Vector2(42.44f, 65.58f),
                new Vector2(42.77f, 65.61f),
                new Vector2(43.20f, 65.69f),
                new Vector2(43.17f, 66.09f),
                new Vector2(43.32f, 66.02f),
                new Vector2(43.55f, 66.03f),
                new Vector2(43.75f, 66.05f),
                new Vector2(44.07f, 66.07f),
                new Vector2(44.10f, 65.67f),
                new Vector2(44.57f, 65.76f),
                new Vector2(44.39f, 66.24f),
            },
        };

        #endregion

        #region Zephras Isle

        public static readonly WowRoute ZEPHRAS_ISLE_STARTING_TO_MAGE_TRAINER = new WowRoute
        {
            Name = "ZEPHRAS_ISLE_STARTING_TO_MAGE_TRAINER",
            Zone = WowZone.ZephrasIsle,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(42.53f, 23.52f),
                new Vector2(42.12f, 23.49f),
                new Vector2(41.83f, 23.49f),
                new Vector2(41.70f, 23.66f),
                new Vector2(41.54f, 23.68f),
            },
        };

        public static readonly WowRoute ZEPHRAS_ISLE_STARTING_TO_MERCHANT = new WowRoute
        {
            Name = "ZEPHRAS_ISLE_STARTING_TO_MERCHANT",
            Zone = WowZone.ZephrasIsle,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(42.53f, 23.52f),
                new Vector2(42.97f, 23.35f),
                new Vector2(43.31f, 23.65f),
                new Vector2(43.43f, 23.50f),
            },
        };

        public static readonly WowRoute ZEPHRAS_ISLE_STARTING_TO_LEVEL_1_FARMING = new WowRoute
        {
            Name = "ZEPHRAS_ISLE_STARTING_TO_LEVEL_1_FARMING",
            Zone = WowZone.ZephrasIsle,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(42.53f, 23.52f),
                new Vector2(43.49f, 22.10f),
                new Vector2(43.87f, 21.62f),
            },
        };

        public static readonly WowRoute ZEPHRAS_ISLE_STARTING_TO_SHENDAR_VILLAGE = new WowRoute
        {
            Name = "ZEPHRAS_ISLE_STARTING_TO_SHENDAR_VILLAGE",
            Zone = WowZone.ZephrasIsle,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(42.53f, 23.52f),
                new Vector2(42.66f, 24.04f),
                new Vector2(42.98f, 24.63f),
                new Vector2(42.87f, 26.16f),
                new Vector2(42.35f, 27.45f),
                new Vector2(40.45f, 28.95f),
                new Vector2(39.04f, 29.88f),
                new Vector2(38.26f, 30.95f),
                new Vector2(37.99f, 32.67f),
                new Vector2(38.48f, 33.76f),
                new Vector2(39.37f, 34.28f),
                new Vector2(40.78f, 35.11f),
                new Vector2(41.51f, 36.08f),
                new Vector2(41.68f, 37.33f),
                new Vector2(41.12f, 39.30f),
                new Vector2(40.76f, 40.72f),
                new Vector2(40.65f, 42.22f),
                new Vector2(41.00f, 43.48f),
                new Vector2(41.77f, 44.27f),
                new Vector2(42.75f, 44.70f),
                new Vector2(43.31f, 44.85f),
                new Vector2(43.59f, 44.47f),
            },
        };

        public static readonly WowRoute SHENDAR_VILLAGE_TO_MAGE_TRAINER = new WowRoute
        {
            Name = "SHENDAR_VILLAGE_TO_MAGE_TRAINER",
            Zone = WowZone.ZephrasIsle,
            Faction = WowFaction.ALLIANCE,
            TraversalMethod = WowRoute.WaypointTraversalMethod.LINEAR,

            Waypoints = new List<Vector2>
            {
                new Vector2(43.59f, 44.47f),
                new Vector2(44.00f, 44.58f),
                new Vector2(44.26f, 45.15f),
                new Vector2(44.78f, 45.28f),
                new Vector2(44.99f, 45.49f),
                new Vector2(45.10f, 45.87f),
            },
        };

        #endregion

        // Every route above, via reflection.
        private static readonly Lazy<IReadOnlyList<WowRoute>> ALL_WALKING_ROUTES_LAZY = StaticConfigCollector.LazyCollect<WowRoute>(typeof(WowWalkingRoutes));
        public static IReadOnlyList<WowRoute> ALL_WALKING_ROUTES => ALL_WALKING_ROUTES_LAZY.Value;
    }
}
