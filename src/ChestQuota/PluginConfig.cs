using BepInEx.Configuration;

namespace ChestQuota
{
    internal sealed class PluginConfig
    {
        private readonly ConfigEntry<bool> _enabled;
        private readonly ConfigEntry<string> _targetPlayer;
        private readonly ConfigEntry<bool> _includeMultishops;
        private readonly ConfigEntry<bool> _showChatMessages;
        private readonly ConfigEntry<bool> _balanceNextStage;
        private readonly ConfigEntry<bool> _showHud;

        public PluginConfig(ConfigFile file)
        {
            const string section = "General";
            _enabled = file.Bind(section, "Enabled", true, "Turns the mod on.");
            _targetPlayer = file.Bind(section, "TargetPlayer", "", "Name of the only player to limit. Empty = everyone.");
            _includeMultishops = file.Bind(section, "IncludeMultishops", true,
                "Item multishops count towards the quota (from the next stage). Equipment multishops never do.");
            _showChatMessages = file.Bind(section, "ShowChatMessages", true, 
                "Privately tells each player in chat how many chests they can still open. Works for unmodded players too.");
            _balanceNextStage = file.Bind(section, "BalanceNextStage", true,
                "Players who miss out on an extra chest get one more on the next stage.");
            _showHud = file.Bind(section, "ShowHud", true,
                "Shows the remaining chests in the objectives panel (host's screen only).");
        }

        public bool Enabled => _enabled.Value;

        public string TargetPlayer => _targetPlayer.Value.Trim();

        public bool IncludeMultishops => _includeMultishops.Value;

        public bool ShowChatMessages => _showChatMessages.Value;

        public bool BalanceNextStage => _balanceNextStage.Value;

        public bool ShowHud => _showHud.Value;
    }
}
