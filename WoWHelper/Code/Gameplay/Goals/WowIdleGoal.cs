using System.Threading.Tasks;

namespace WoWHelper
{
    // PlayerGoal.NONE: nothing to do. The bot sits here at startup, while the addon isn't
    // rendering a real pixel row (UpdatePlayerGoalTask bails before picking anything), and
    // for the one tick between a goal completing and UpdatePlayerGoalTask picking the next.
    public class WowIdleGoal : WowSingleStateGoal
    {
        public WowIdleGoal(WowPlayer player) : base(player) { }

        public override Task ExecuteTask() => Task.CompletedTask;
    }
}
