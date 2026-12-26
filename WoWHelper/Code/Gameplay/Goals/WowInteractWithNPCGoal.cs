using System;
using System.Threading.Tasks;
using WoWHelper.Code;
using WoWHelper.Code.WorldState;

namespace WoWHelper
{
    // PlayerGoal.SELL/TRAIN/REPAIR: walk to the nearest reachable NPC with the right role,
    // right-click it, and let the addon's MERCHANT_SHOW/GOSSIP_SHOW/TRAINER_SHOW handlers do
    // the actual selling/training/repairing. One class, three instances (see WowPlayer's
    // goal table), differing only in which NPC role they need and which WorldState flag
    // says they're done.
    public class WowInteractWithNPCGoal : WowGoal<WowInteractWithNPCGoal.InteractWithNPCState>
    {
        public enum InteractWithNPCState
        {
            PICK_NPC_TO_INTERACT_WITH,
            BUILD_ROUTE_TO_NPC,
            NAVIGATE_ROUTE_TO_NPC,
            VERIFY_INTERACT_SETTINGS,
            INTERACT_WITH_NPC,
            DONE_INTERACTING_WITH_NPC
        }

        private readonly NPCRoles requiredRoles;
        private readonly Func<WowWorldState, bool> isGoalSatisfied;
        private readonly WowRouteNavigator navigator;

        private WowNPCConfiguration npcTarget;

        // When we started waiting in DONE_INTERACTING_WITH_NPC, and whether this is already the
        // second attempt.
        private long doneInteractingTime;
        private bool hasRetried;

        // isGoalSatisfied: the WorldState flag the addon flips once the interaction worked
        // (e.g. bags no longer full). Those flags are interval-cached on the Lua side and can
        // lag by up to a minute, so DONE_INTERACTING_WITH_NPC waits for it.
        public WowInteractWithNPCGoal(WowPlayer player, NPCRoles requiredRoles, Func<WowWorldState, bool> isGoalSatisfied) : base(player)
        {
            this.requiredRoles = requiredRoles;
            this.isGoalSatisfied = isGoalSatisfied;
            navigator = new WowRouteNavigator(player);
        }

        // Starting over on every entry (rather than resuming) is deliberate: it also restarts
        // a trip interrupted by combat, since the fight may have moved us off the old route.
        protected override InteractWithNPCState InitialState => InteractWithNPCState.PICK_NPC_TO_INTERACT_WITH;

        protected override Task OnEnterTask()
        {
            hasRetried = false;
            return Task.CompletedTask;
        }

        public override bool IsComplete => State == InteractWithNPCState.DONE_INTERACTING_WITH_NPC && isGoalSatisfied(Player.WorldState);

        public override async Task ExecuteTask()
        {
            Console.WriteLine($"{GetType().Name} ({requiredRoles}), State = {State}");
            switch (State)
            {
                case InteractWithNPCState.PICK_NPC_TO_INTERACT_WITH:
                    npcTarget = Player.PickNPCToInteractWith(requiredRoles);
                    Console.WriteLine($"Picked NPC to target: {npcTarget}");
                    TransitionTo(InteractWithNPCState.BUILD_ROUTE_TO_NPC);
                    break;
                case InteractWithNPCState.BUILD_ROUTE_TO_NPC:
                    navigator.Start(WowPathfinding.GetRouteToTarget(Player, npcTarget.Route));
                    TransitionTo(InteractWithNPCState.NAVIGATE_ROUTE_TO_NPC);
                    break;
                case InteractWithNPCState.NAVIGATE_ROUTE_TO_NPC:
                    await navigator.ExecuteTask();
                    if (navigator.HasArrived)
                    {
                        TransitionTo(InteractWithNPCState.VERIFY_INTERACT_SETTINGS);
                    }
                    else if (navigator.HasCrossedZone)
                    {
                        TransitionTo(InteractWithNPCState.BUILD_ROUTE_TO_NPC);
                    }
                    break;
                case InteractWithNPCState.VERIFY_INTERACT_SETTINGS:
                    VerifyInteractSettings();
                    TransitionTo(InteractWithNPCState.DONE_INTERACTING_WITH_NPC);
                    break;
                case InteractWithNPCState.INTERACT_WITH_NPC:
                    await Player.InteractWithNPCTask();
                    doneInteractingTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                    TransitionTo(InteractWithNPCState.DONE_INTERACTING_WITH_NPC);
                    break;
                case InteractWithNPCState.DONE_INTERACTING_WITH_NPC:
                    // Wait here until the addon's flag updates (IsComplete), or we give up.
                    HandleInteractionTimeout();
                    break;
            }
        }

        private void VerifyInteractSettings()
        {
            bool interactionIsValid = false;

            switch(Player.CurrentPlayerGoal)
            {
                case WowPlayerStates.PlayerGoal.SELL:
                    interactionIsValid = Player.WorldState.AutoSellIsOn;
                    break;
                case WowPlayerStates.PlayerGoal.REPAIR:
                    interactionIsValid = Player.WorldState.AutoRepairIsOn;
                    break;
                case WowPlayerStates.PlayerGoal.TRAIN:
                    interactionIsValid = Player.WorldState.AutoTrainIsOn;
                    break;
                default:
                    break;
            }

            if (!interactionIsValid)
            {
                Player.SetLogoutVariablesAndSlack(
                    $"Got to NPC for PlayerGoal {Player.CurrentPlayerGoal}, but settings prevent interacting with the NPC.  Fix the settings then restart.");
            }
        }

        // First timeout: start the whole goal over. Second: log out.
        private void HandleInteractionTimeout()
        {
            // LogoutTriggered: already gave up, so don't Slack again every tick until LOG_OUT is picked.
            if (Player.LogoutTriggered ||
                isGoalSatisfied(Player.WorldState) ||
                GeneralHelpers.CurrentTimeInsideDuration(doneInteractingTime, WowConstants.NPC_INTERACT_RESULT_TIMEOUT_MILLIS))
            {
                return;
            }

            if (!hasRetried)
            {
                Console.WriteLine($"{requiredRoles} at {npcTarget.Route} didn't work within {WowConstants.NPC_INTERACT_RESULT_TIMEOUT_MILLIS / 1000}s, trying again");
                hasRetried = true;
                TransitionTo(InitialState);
                return;
            }

            Player.SetLogoutVariablesAndSlack(
                $"{requiredRoles} goal failed twice at {npcTarget.Route} (waited {WowConstants.NPC_INTERACT_RESULT_TIMEOUT_MILLIS / 1000}s each time), " +
                $"logging out. In {Player.WorldState.CurrentZone} at {Player.WorldState.PlayerLocation}");
        }
    }
}
