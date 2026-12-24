using System;
using System.Threading.Tasks;
using WindowsGameAutomationTools.Slack;
using static WoWHelper.Code.WowPlayerStates;

namespace WoWHelper
{
    // Placeholder for a PlayerGoal that exists but has no implementation yet (TRAVEL,
    // SET_HEARTH). Nothing picks these today; if something does, Slack-alert and quit
    // rather than silently doing nothing.
    public class WowUnimplementedGoal : WowSingleStateGoal
    {
        private readonly PlayerGoal goal;

        public WowUnimplementedGoal(WowPlayer player, PlayerGoal goal) : base(player)
        {
            this.goal = goal;
        }

        public override async Task ExecuteTask()
        {
            string errorMessage = $"ExecuteGoalTask not yet implemented for {goal}";
            Console.WriteLine(errorMessage);
            SlackHelper.SendMessageToChannel(errorMessage);
            await Task.Delay(500);
            Environment.Exit(0);
        }
    }
}
