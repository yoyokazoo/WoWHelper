using System.Threading.Tasks;

namespace WoWHelper
{
    // PlayerGoal.LOG_OUT: press the logout macro once, then wait. Picked once LogoutTriggered
    // is set (and we're out of combat). Seeing the logout land is EveryWorldStateUpdateTasks'
    // job, not this goal's -- it checks IsWaitingForLogout to tell an intended logout from a
    // disconnect.
    public class WowLogoutGoal : WowGoal<WowLogoutGoal.LogoutState>
    {
        public enum LogoutState
        {
            STARTING_LOGOUT,
            WAITING_FOR_LOGOUT,
        }

        public WowLogoutGoal(WowPlayer player) : base(player) { }

        protected override LogoutState InitialState => LogoutState.STARTING_LOGOUT;

        public bool IsWaitingForLogout => State == LogoutState.WAITING_FOR_LOGOUT;

        public override async Task ExecuteTask()
        {
            switch (State)
            {
                case LogoutState.STARTING_LOGOUT:
                    await Player.StartLogoutTask();
                    TransitionTo(LogoutState.WAITING_FOR_LOGOUT);
                    break;
                case LogoutState.WAITING_FOR_LOGOUT:
                    // Nothing to do here but wait. EveryWorldStateUpdateTasks will see that
                    // we've logged out before we'd get back in here.
                    break;
            }
        }
    }
}
