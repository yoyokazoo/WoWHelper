using InputManager;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsGameAutomationTools.Slack;
using WoWHelper.Code;
using WoWHelper.Code.Config;
using WoWHelper.Code.Gameplay;
using WoWHelper.Code.WorldState;
using static WoWHelper.Code.WowPlayerStates;

namespace WoWHelper
{
    public partial class WowPlayer
    {
        public long FarmStartTime { get; private set; }
        public long LastFindTargetMarkerTime { get; private set; }
        public Point LastFindTargetMarkerPoint { get; private set; }
        public long LastLineOfSightBailoutTime { get; private set; }
        public long LastJumpTime { get; private set; }
        public long DynamiteTime { get; private set; }
        public long HealthPotionTime { get; private set; }
        public long HealingTrinketTime { get; private set; }
        public long NextUpdateTime { get; private set; }
        public bool FullBagsAlertSent { get; private set; }
        public int EngageAttempts { get; private set; }
        public int? MostRecentTargetMarkerX { get; private set; }
        public int? MostRecentTargetMarkerY { get; private set; }
        public long LastStandingInFireTime { get; private set; }

        public WowWorldState PreviousWorldState { get; private set; }
        public WowWorldState WorldState { get; private set; }

        // Everything class-specific (rotation, keybinds, class pixel-row state) -- null
        // until the player's class is detected. See WowClassHandler.cs.
        public WowClassHandler ClassHandler { get; private set; }

        public PlayerMetaState CurrentPlayerMetaState { get; private set; }

        // Every PlayerGoal's implementation (Code/Gameplay/Goals/), built once in the
        // constructor. Each goal owns its own state enum and per-goal data; only
        // SetPlayerGoalTask changes which one is current.
        private readonly Dictionary<PlayerGoal, IWowGoal> Goals;
        public PlayerGoal CurrentPlayerGoal { get; private set; }
        public IWowGoal CurrentGoal => Goals[CurrentPlayerGoal];

        // Stuck detection/recovery, ticked from the walk helpers -- see WowStuckDetector.cs.
        public WowStuckDetector StuckDetector { get; }

        // The route the walk helpers (PickNextWaypoint, FaceWaypointTask, WalkToWaypointTask)
        // follow. Set via SetCurrentRoute (WowRouteNavigator.Start for the route to somewhere,
        // the farming route itself once we're there).
        public WowRoute CurrentRoute {  get; private set; }
        public int CurrentWaypointIndex { get; private set; }
        public Vector2 CurrentWaypoint => CurrentRoute.Waypoints[CurrentWaypointIndex]; 
        public int WaypointTraversalDirection { get; private set; }

        public bool IsOnMerchantRun { get; private set; }
        public int CurrentMerchantWaypointIndex { get; private set; }
        public long MerchantRunStartTime { get; private set; }

        // Zone crossing timeout -- see CrossZoneTask (WowMovementTasks.cs)
        public long ZoneCrossingStartTime { get; private set; }
        public long LastZoneCrossingTickTime { get; private set; }

        public bool LogoutTriggered { get; private set; }
        public string LogoutReason { get; private set; }
        public Bitmap LogoutBitmap { get; private set; }

        public WowFarmingConfiguration FarmingLocationConfiguration { get; private set; }
        public WowCombatConfiguration CombatConfiguration { get; private set; }
        public WowScreenConfiguration ScreenConfiguration { get; private set; }

        public WowPlayer() : this(WowScreenConfigs.GetForPrimaryScreen()) { }
        public WowPlayer(WowScreenConfiguration screenConfiguration)
        {
            CurrentPlayerMetaState = PlayerMetaState.WAITING_TO_FOCUS_ON_WINDOW;

            Goals = new Dictionary<PlayerGoal, IWowGoal>
            {
                { PlayerGoal.NONE, new WowIdleGoal(this) },
                { PlayerGoal.FIGHT, new WowFightGoal(this) },
                { PlayerGoal.FIND_ENEMY_TARGET, new WowFindEnemyTargetGoal(this) },
                { PlayerGoal.LOG_OUT, new WowLogoutGoal(this) },
                { PlayerGoal.REPAIR, new WowInteractWithNPCGoal(this, NPCRoles.Repair, worldState => !worldState.GearNeedsRepair) },
                { PlayerGoal.SELL, new WowInteractWithNPCGoal(this, NPCRoles.Sell, worldState => !worldState.BagsAreFull) },
                { PlayerGoal.TRAIN, new WowInteractWithNPCGoal(this, NPCRoles.Train, worldState => worldState.AllSkillsKnownForThisLevel) },
                { PlayerGoal.TRAVEL, new WowUnimplementedGoal(this, PlayerGoal.TRAVEL) },
                { PlayerGoal.SET_HEARTH, new WowUnimplementedGoal(this, PlayerGoal.SET_HEARTH) },
                { PlayerGoal.RECOVER_FROM_BATTLE, new WowBattleRecoveryGoal(this) },
            };
            CurrentPlayerGoal = PlayerGoal.NONE;

            StuckDetector = new WowStuckDetector(this);

            CurrentWaypointIndex = -1;
            WaypointTraversalDirection = 1;

            IsOnMerchantRun = false;
            CurrentMerchantWaypointIndex = 0;

            FarmingLocationConfiguration = null;
            CombatConfiguration = WowCombatConfiguration.Unknown;
            ScreenConfiguration = screenConfiguration;

            PreviousWorldState = new WowWorldState(screenConfiguration);
            WorldState = new WowWorldState(screenConfiguration);
            ClassHandler = null;

            NextUpdateTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        }

        public async Task UpdateWorldStateAsync()
        {
            var now = DateTimeOffset.Now.ToUnixTimeMilliseconds();

            var timeToWait = NextUpdateTime - now;
            int timeToWaitClamped = (int)Math.Max(0, timeToWait);
            await Task.Delay(timeToWaitClamped);
            UpdateWorldState();
        }

        public void UpdateWorldState()
        {
            PreviousWorldState.Bmp?.Dispose();
            PreviousWorldState = WorldState;
            WorldState = WowWorldState.GetWoWWorldState(ScreenConfiguration);
            UpdateClassState();

            NextUpdateTime = DateTimeOffset.Now.ToUnixTimeMilliseconds() + WowConstants.TIME_BETWEEN_WORLDSTATE_UPDATES;
        }

        private void UpdateClassState()
        {
            if (ClassHandler == null && WorldState.IsBotInAValidState && WorldState.PlayerClass.HasValue)
            {
                CombatConfiguration = WorldState.PlayerClass.Value;
                ClassHandler = WowClassHandler.Create(CombatConfiguration, this);
                Console.WriteLine($"Auto-detected combat config {CombatConfiguration}");
            }

            ClassHandler?.UpdateFromBitmap(WorldState.Bmp);
        }

        // For Testing only, otherwise use UpdateWorldState
        public void UpdateWorldStateFromBitmap(Bitmap bmp)
        {
            WorldState.UpdateFromBitmap(bmp);
            ClassHandler?.UpdateFromBitmap(bmp);
        }

        private static void ReleaseInputsAndExit()
        {
            Console.WriteLine("ESC detected! Performing cleanup then quitting");
            WowInput.ReleaseAllInputs();
            Environment.Exit(0);
        }

        private static void EnableEscToQuit()
        {
            KeyPoller.EscPressed += ReleaseInputsAndExit;
            KeyPoller.Start();
        }

        public void KickOffCoreLoop()
        {
            EnableEscToQuit();

            _ = CoreLoopTask().ContinueWith(t =>
            {
                Console.WriteLine($"CoreLoopTask crashed: {t.Exception}");
                SlackHelper.SendMessageToChannel($"WoWHelper crashed: {t.Exception?.GetBaseException().Message}");
            }, TaskContinuationOptions.OnlyOnFaulted);
        }

        public void KickOffRouteRecording()
        {
            Vector2? startingPoint = null;
            startingPoint = new Vector2(47.86f, 42.28f);
            var (boarsAndScorpsWaypoint, impsWaypoint, distance) = WowPathfinding.GetClosestWaypointsBetweenRoutes(
                WowFarmingRoutes.ELWYNN_FOREST_LEVEL_1_ANIMALS_ROUTE, WowWalkingRoutes.ELWYNN_FOREST_STARTING_TO_REPAIR, startingPoint);
            Console.WriteLine($"Closest waypoints: first {boarsAndScorpsWaypoint}, second {impsWaypoint}, distance {distance}");

            EnableEscToQuit();

            _ = FocusOnWindowTask().ContinueWith(a =>
                UpdateWorldStateAsync().ContinueWith(b =>
                RecordRouteTask().ContinueWith(t =>
                {
                    Console.WriteLine($"AdHocTestTask crashed: {t.Exception}");
                    SlackHelper.SendMessageToChannel($"WoWHelper crashed: {t.Exception?.GetBaseException().Message}");
                }, TaskContinuationOptions.OnlyOnFaulted)));
        }

        public void KickOffAdHocTest()
        {
            EnableEscToQuit();

            _ = AdHocTestTask().ContinueWith(t =>
            {
                Console.WriteLine($"AdHocTestTask crashed: {t.Exception}");
                SlackHelper.SendMessageToChannel($"WoWHelper crashed: {t.Exception?.GetBaseException().Message}");
            }, TaskContinuationOptions.OnlyOnFaulted);
        }

        public async Task<bool> AdHocTestTask()
        {
            await FocusOnWindowTask();
            await UpdateWorldStateAsync();
            //return await RecordRouteTask();
            //await Task.Delay(4000);
            //await MouseTurnRateSweepTask(startPixels: 1, stepPixels: 1);
            //var asdf = WowPathfinding.GetWaypointsToTarget(this);
            //var asdf = WowPathfinding.GetRoutesToTarget(this, WowNPCConfigs.VALLEY_OF_TRIALS_MERCHANT.Route);
            //Console.WriteLine(String.Join(",", asdf));
            //Vector2? startingPoint = null;
            //startingPoint = new Vector2(43.80f, 68.36f);
            //var (boarsAndScorpsWaypoint, impsWaypoint, distance) = WowPathfinding.GetClosestWaypointsBetweenRoutes(
            //    WowWalkingRoutes.BOARS_AND_SCORPS_TO_MERCHANT_ROUTE, WowFarmingRoutes.LEVEL_6_DUROTAR_BOAR_RAZOR_HILL_LOOP_ROUTE, startingPoint);
            //Console.WriteLine($"Closest waypoints: boars and scorps {boarsAndScorpsWaypoint}, imps {impsWaypoint}, distance {distance}");

            //await FocusOnWindowTask();
            //await AdHocRunToRouteTask(WowNPCConfigs.TELDRASSIL_DRUID_TRAINER.Route);
            await AdHocRunToRouteTask(WowNPCConfigs.ELWYNN_FOREST_WARLOCK_TRAINER);

            await Task.Delay(0);
            return true;
        }

        public async Task<bool> AdHocRunToRouteTask(WowNPCConfiguration npcConfig)
        {
            return await AdHocRunToRouteTask(npcConfig.Route);
        }

        public async Task<bool> AdHocRunToRouteTask(WowRoute targetRoute)
        {
            await UpdateWorldStateAsync();
            var navigator = new WowRouteNavigator(this);
            navigator.Start(WowPathfinding.GetRouteToTarget(this, targetRoute));

            while (!navigator.HasArrived && !LogoutTriggered)
            {
                await UpdateWorldStateAsync();
                await navigator.ExecuteTask();

                if (navigator.HasCrossedZone)
                {
                    navigator.Start(WowPathfinding.GetRouteToTarget(this, targetRoute));
                }
            }

            await EndWalkForwardTask();
            Console.WriteLine($"AdHocRunToRouteTask finished, state = {navigator.State}, LogoutTriggered = {LogoutTriggered}, reason = {LogoutReason}");
            return navigator.HasArrived;
        }

        public async Task<bool> CoreLoopTask()
        {
            while (CurrentPlayerMetaState != PlayerMetaState.EXITING)
            {
                await UpdateWorldStateAsync();
                await EveryWorldStateUpdateTasks();
                await UpdatePlayerGoalTask();

                switch (CurrentPlayerMetaState)
                {
                    case PlayerMetaState.WAITING_TO_FOCUS_ON_WINDOW:
                        Console.WriteLine("Focusing on window");
                        CurrentPlayerMetaState = await GeneralHelpers.ChangeStateBasedOnTaskResult(FocusOnWindowTask(),
                            PlayerMetaState.EXECUTING_GOAL,
                            PlayerMetaState.WAITING_TO_FOCUS_ON_WINDOW);
                        break;
                    case PlayerMetaState.EXECUTING_GOAL:
                        Console.WriteLine($"EXECUTING_GOAL, current goal: {CurrentPlayerGoal}");
                        await ExecuteGoalTask();
                        // Right now once we're on the goal execution part, we stay in here forever.
                        break;
                    case PlayerMetaState.EXITING:
                        Console.WriteLine("Surprised we haven't exited yet...");
                        break;
                }
            }

            Environment.Exit(0);
                return true;
        }

        public async Task UpdatePlayerGoalTask()
        {
            if (!WorldState.IsBotInAValidState)
            {
                return;
            }

            if (WorldState.IsInCombat)
            {
                await SetPlayerGoalTask(PlayerGoal.FIGHT);
                return;
            }

            if (LogoutTriggered)
            {
                await SetPlayerGoalTask(PlayerGoal.LOG_OUT);
                return;
            }

            if (!BattleRecoveryIsFinished())
            {
                await SetPlayerGoalTask(PlayerGoal.RECOVER_FROM_BATTLE);
                return;
            }

            if (!WorldState.AllSkillsKnownForThisLevel && WorldState.CanAffordToTrainAllSkills)
            {
                await SetPlayerGoalTask(PlayerGoal.TRAIN);
                return;
            }

            if (WorldState.BagsAreFull)
            {
                await SetPlayerGoalTask(PlayerGoal.SELL);
                return;
            }

            // if (needs to travel to a new location)
            // {
            // await SetPlayerGoalTask(PlayerGoal.TRAVEL);
            // return;
            // }

            if (WorldState.GearNeedsRepair)
            {
                await SetPlayerGoalTask(PlayerGoal.REPAIR);
                return;
            }

            // if (WorldState.HearthInWrongLocation)
            // {
            // await SetPlayerGoalTask(PlayerGoal.SET_HEARTH);
            // return;
            // }

            await SetPlayerGoalTask(PlayerGoal.FIND_ENEMY_TARGET);
        }

        // The only place CurrentPlayerGoal should change. Re-selecting the current goal (every tick) is a no-op;
        // an actual change runs the old goal's ExitTask cleanup, then the new goal's EnterTask setup.
        public async Task SetPlayerGoalTask(PlayerGoal newGoal)
        {
            if (newGoal == CurrentPlayerGoal)
            {
                return;
            }

            Console.WriteLine($"Goal change: {CurrentPlayerGoal} -> {newGoal}");
            await CurrentGoal.ExitTask();
            CurrentPlayerGoal = newGoal;
            await CurrentGoal.EnterTask();
        }

        // One tick of the current goal. A goal that reports IsComplete is switched to NONE right
        // away, through SetPlayerGoalTask so its ExitTask runs; UpdatePlayerGoalTask picks the
        // next goal on the following tick.
        public async Task ExecuteGoalTask()
        {
            await CurrentGoal.ExecuteTask();

            if (CurrentGoal.IsComplete)
            {
                await SetPlayerGoalTask(PlayerGoal.NONE);
            }
        }

        // Right now we exit battle recovery without skinning or looting if we took no damage.  Might be worth waiting till we get to the end?
        public bool BattleRecoveryIsFinished()
        {
            return PlayerIsBattleReady() && CurrentPlayerGoal != PlayerGoal.RECOVER_FROM_BATTLE;
        }

        public bool PlayerIsWithinSafeWalkingDistanceOfCurrentFarmingConfig()
        {
            if (FarmingLocationConfiguration == null)
            {
                return false;
            }

            float closestWaypointDistance = WowPathfinding.GetDistanceToClosestWaypoint(WorldState.PlayerLocation, CurrentRoute.Waypoints);
            return closestWaypointDistance <= WowConstants.MAX_DISTANCE_FROM_ROUTE_WAYPOINT;
        }

        public bool TryGetTargetMarkerDistanceFromCenter(out double distanceFromCenter)
        {
            if (LastFindTargetMarkerPoint == null)
            {
                distanceFromCenter = 0;
                return false;
            }

            double xComp = LastFindTargetMarkerPoint.X - (ScreenConfiguration.Resolution.Width / 2);
            double yComp = LastFindTargetMarkerPoint.Y - (ScreenConfiguration.Resolution.Height / 2);
            distanceFromCenter = Math.Sqrt((xComp * xComp) + (yComp * yComp));
            Console.WriteLine($"xComp {xComp}, yComp {yComp}, distanceFromCenter {distanceFromCenter}");
            return true;
        }

        public bool TargetMarkerIsWithinMeleeRangeFromCenter()
        {
            if(TryGetTargetMarkerDistanceFromCenter(out double distanceFromCenter))
            {
                return distanceFromCenter <= ScreenConfiguration.MeleeRangeTargetMarkerDistance;
            }

            return false;
        }

        public bool TryFindTargetMarkerOnScreen()
        {
            LastFindTargetMarkerTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            var targetMarker = WowScreenCapture.FindTargetMarkerOnScreen(ScreenConfiguration);
            if (targetMarker == null)
            {
                return false;
            }

            LastFindTargetMarkerPoint = targetMarker.Value;
            return true;
        }
    }
}
