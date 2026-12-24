using System;
using System.Threading.Tasks;

namespace WoWHelper
{
    // One of the bot's top-level intents, keyed by PlayerGoal in WowPlayer's goal table.
    // At most one is active. WowPlayer.SetPlayerGoalTask (the only place the goal changes)
    // runs the old goal's ExitTask, then the new goal's EnterTask; WowPlayer.ExecuteGoalTask
    // ticks the active one, and switches to PlayerGoal.NONE once it reports IsComplete.
    //
    // An interface rather than a base class only because goals already inherit from
    // WowStateMachine<TState>, and the goal table needs one type across every TState.
    public interface IWowGoal
    {
        Task EnterTask();
        Task ExitTask();
        Task ExecuteTask();

        // True once the goal has done its job. The goal never switches itself to NONE --
        // ExecuteGoalTask does, right after the tick that made this true, so the switch
        // always goes through SetPlayerGoalTask (and so always runs ExitTask).
        bool IsComplete { get; }
    }

    public abstract class WowGoal<TState> : WowStateMachine<TState>, IWowGoal where TState : struct, Enum
    {
        // The state is reset to InitialState on every EnterTask, so the one set here
        // never matters.
        protected WowGoal(WowPlayer player) : base(player, default(TState)) { }

        protected abstract TState InitialState { get; }

        // Not virtual, so a subclass can't skip the state reset: per-goal setup goes in
        // OnEnterTask instead.
        public async Task EnterTask()
        {
            ResetTo(InitialState);
            await OnEnterTask();
        }

        protected virtual Task OnEnterTask() => Task.CompletedTask;

        // Every goal so far leaves cleanup to this: whatever it was doing, don't leave
        // movement keys held down into the next goal.
        public virtual async Task ExitTask()
        {
            await Player.KeyUpMovementKeys();
        }

        // ExecuteTask is inherited, still abstract, from WowStateMachine<TState>, and
        // implements IWowGoal.ExecuteTask.

        public virtual bool IsComplete => false;
    }

    // A goal with nothing to step through (NONE, FIGHT, the unimplemented stubs). Still a
    // WowGoal<TState>, with a single placeholder state, so every goal shares one lifecycle.
    public abstract class WowSingleStateGoal : WowGoal<WowSingleStateGoal.SingleState>
    {
        public enum SingleState
        {
            RUNNING
        }

        protected WowSingleStateGoal(WowPlayer player) : base(player) { }

        protected override SingleState InitialState => SingleState.RUNNING;
    }
}
