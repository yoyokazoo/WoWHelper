using System.Threading.Tasks;

namespace WoWHelper
{
    // PlayerGoal.FIGHT: one tick of the class's combat rotation. Picked whenever
    // WorldState.IsInCombat, above every other goal.
    public class WowFightGoal : WowSingleStateGoal
    {
        public WowFightGoal(WowPlayer player) : base(player) { }

        protected override Task OnEnterTask()
        {
            Player.ClassHandler?.OnEnterFight();
            return Task.CompletedTask;
        }

        public override Task ExecuteTask() => Player.PlayerSingleCombatTask();
    }
}
