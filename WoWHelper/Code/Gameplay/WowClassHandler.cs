using System.Drawing;
using System.Threading.Tasks;
using WoWHelper.Code;
using WoWHelper.Code.Gameplay;
using WoWHelper.Shared;

namespace WoWHelper
{
    public abstract class WowClassHandler
    {
        protected WowPlayer Player { get; }
        protected WowWorldState WorldState => Player.WorldState;

        protected WowClassHandler(WowPlayer player)
        {
            Player = player;
        }

        public abstract Task<bool> ExecuteEngageTask();
        public abstract Task SingleCombatTask();
        public abstract bool CanEngageTarget();
        public abstract void UpdateFromBitmap(Bitmap bmp);

        // Once per fight, so EmergencyTask() acts (and Slack-alerts) only the first
        // time a fight goes bad, not every combat tick after (e.g. while dead at 0 HP).
        private bool EmergencyActionTaken;

        // Called when the player enters PlayerGoal.FIGHT, for per-fight state resets.
        // Not virtual: if a class ever needs its own per-fight reset, add a protected
        // virtual hook called from here, so a subclass can't skip the base reset.
        public void OnEnterFight()
        {
            EmergencyActionTaken = false;
        }

        // Call from SingleCombatTask(). Once per fight, on too many attackers or HP at
        // EMERGENCY_HP_THRESHOLD: Slack-alerts, triggers logout, runs
        // EmergencyActionTask(). True if it fired this tick.
        protected async Task<bool> EmergencyTask()
        {
            if (EmergencyActionTaken)
            {
                return false;
            }

            bool tooManyAttackers = WorldState.AttackerCount >= WowConstants.TOO_MANY_ATTACKERS_THRESHOLD;
            bool emergencyHpThreshold = WorldState.PlayerHpPercent <= WowConstants.EMERGENCY_HP_THRESHOLD;
            if (!tooManyAttackers && !emergencyHpThreshold)
            {
                return false;
            }

            EmergencyActionTaken = true;
            string warningMessage = tooManyAttackers ? "TOO MANY ATTACKERS HELP" : $"Emergency HP Threshold hit ({WorldState.PlayerHpPercent})";
            Player.SetLogoutVariablesAndSlack($"Got into an emergency situation ({warningMessage}), logging off for safety");

            // Full-screen (no crop) screenshot for debugging what went wrong. Fire-and-forget:
            // the capture runs synchronously before the method's first await, so it shows this
            // exact moment, and only the upload continues in the background.
            _ = SlackFileUploadWorkaround.UploadScreenshotToChannelAsync(title: $"Emergency: {warningMessage}");

            await EmergencyActionTask();
            return true;
        }

        // The class's "big cooldown" for EmergencyTask(). Default: dynamite, then a
        // target dummy to pull aggro off us. Warrior overrides with Retaliation.
        protected virtual async Task EmergencyActionTask()
        {
            await Player.WaitForGlobalCooldownTask();
            await Player.ThrowDynamiteTask(forceThrow: true);

            await Player.WaitForGlobalCooldownTask();
            await Player.ThrowTargetDummyTask();
        }

        public virtual bool ResourceIsMana => true;

        public virtual async Task<bool> StartBattleReadyRecoverTask()
        {
            if (WorldState.PlayerHpPercent < WowConstants.EAT_FOOD_HP_THRESHOLD)
            {
                await WowInput.PressKey(WowInput.EAT_FOOD);
                await Task.Delay(200);
            }

            if (ResourceIsMana && WorldState.ResourcePercent < WowConstants.DRINK_WATER_MP_THRESHOLD)
            {
                await WowInput.PressKeyWithShift(WowInput.SHIFT_DRINK_WATER);
                await Task.Delay(200);
            }

            await WowInput.PressKeyWithControl(WowInput.EAT_FOOD);

            return true;
        }

        // Immediate post battle actions like curing poison, using surplus rage, etc.
        public virtual async Task<bool> PostBattleRecoveryTask()
        {
            await Task.Delay(0);
            return true;
        }

        // Casts at most one missing pre-pull buff. Called every tick while looking for or
        // engaging an enemy, possibly mid-walk, so don't block (e.g. on the GCD) in here:
        // WowPlayer.MaintainBuffsForEngageTask only calls this when we're free to cast.
        public virtual async Task<bool> MaintainBuffsForEngageTask()
        {
            await Task.Delay(0);
            return true;
        }

        public virtual bool IsBattleReady()
        {
            bool hpRecovered = WorldState.PlayerHpPercent >= WowConstants.STOP_RESTING_HP_THRESHOLD;
            bool mpRecovered = !ResourceIsMana || WorldState.ResourcePercent >= WowConstants.STOP_RESTING_MP_THRESHOLD;
            bool potionIsCooledDown = !GeneralHelpers.CurrentTimeInsideDuration(Player.HealthPotionTime, WowConstants.POTION_COOLDOWN_MILLIS);
            bool battleReady = hpRecovered && mpRecovered && potionIsCooledDown;
            return battleReady;
        }

        public static WowClassHandler Create(WowCombatConfiguration combatConfiguration, WowPlayer player)
        {
            switch (combatConfiguration)
            {
                case WowCombatConfiguration.Warrior: return new WowWarriorHandler(player);
                case WowCombatConfiguration.Shaman: return new WowShamanHandler(player);
                case WowCombatConfiguration.Warlock: return new WowWarlockHandler(player);
                case WowCombatConfiguration.Paladin: return new WowPaladinHandler(player);
                case WowCombatConfiguration.Hunter: return new WowHunterHandler(player);
                case WowCombatConfiguration.Rogue: return new WowRogueHandler(player);
                case WowCombatConfiguration.Priest: return new WowPriestHandler(player);
                case WowCombatConfiguration.Mage: return new WowMageHandler(player);
                case WowCombatConfiguration.Druid: return new WowDruidHandler(player);
                default: throw new System.NotImplementedException(
                    $"{nameof(WowClassHandler)}.{nameof(Create)}: no handler implemented for CombatConfiguration \"{combatConfiguration}\" -- " +
                    $"this should only be called with a resolved (non-Unknown) CombatConfiguration.");
            }
        }
    }

    // Typed half of the base: holds this class's own WowClassState subtype, built once
    // and updated in place every tick off the same bitmap as WorldState.
    public abstract class WowClassHandler<TState> : WowClassHandler where TState : WowClassState, new()
    {
        protected TState ClassState { get; } = new TState();

        protected WowClassHandler(WowPlayer player) : base(player) { }

        public override void UpdateFromBitmap(Bitmap bmp)
        {
            ClassState.UpdateFromBitmap(bmp);
        }
    }
}
