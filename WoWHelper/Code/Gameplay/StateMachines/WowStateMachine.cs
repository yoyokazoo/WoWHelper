using System;
using System.Threading.Tasks;

namespace WoWHelper
{
    // Class to represent a state machine.  Handles auto-logging state transitions.
    // Doesn't advance itself forward, requires an external goal to drive it
    public abstract class WowStateMachine<TState> where TState : struct, Enum
    {
        protected WowPlayer Player { get; }
        public TState State { get; private set; }

        protected WowStateMachine(WowPlayer player, TState initialState)
        {
            Player = player;
            State = initialState;
        }

        // One tick of the machine. Anything the owner needs to know afterward (arrived?
        // took over this tick?) is a property it checks after the call, not a return value.
        public abstract Task ExecuteTask();

        // Transition between states with logging
        protected void TransitionTo(TState next)
        {
            if (!State.Equals(next))
            {
                Console.WriteLine($"{GetType().Name}: {State} -> {next}");
            }
            State = next;
        }

        // Initialize state without logging
        protected void ResetTo(TState state)
        {
            State = state;
        }
    }
}
