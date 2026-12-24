namespace WoWHelper.Code
{
    public static class WowPlayerStates
    {
        // Outside of the game state, AKA getting focus etc.
        public enum PlayerMetaState
        {
            WAITING_TO_FOCUS_ON_WINDOW,
            EXECUTING_GOAL,
            EXITING
        }

        // Which goal the player is currently trying to execute
        public enum PlayerGoal
        {
            NONE,
            FIGHT,
            FIND_ENEMY_TARGET,
            LOG_OUT,
            REPAIR,
            SELL,
            TRAIN,
            TRAVEL,
            SET_HEARTH,
            RECOVER_FROM_BATTLE
        }
    }
}
