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
            _enabled = file.Bind(section, "Enabled", true, "Attiva la mod.");
            _targetPlayer = file.Bind(section, "TargetPlayer", "", "Nome del giocatore da limitare. Vuoto = tutti.");
            _includeMultishops = file.Bind(section, "IncludeMultishops", true,
                "I multishop di oggetti contano nella quota (dal livello successivo). Quelli di equipaggiamento mai.");
            _showChatMessages = file.Bind(section, "ShowChatMessages", true, 
                "Scrive in chat a ogni giocatore, in privato, quante casse può ancora aprire. Funziona anche senza mod.");
            _balanceNextStage = file.Bind(section, "BalanceNextStage", true,
                "Chi resta senza una cassa extra ne ha una in più nel livello successivo.");
            _showHud = file.Bind(section, "ShowHud", true,
                "Mostra le casse rimaste nel pannello degli obiettivi (solo sullo schermo dell'host).");
        }

        public bool Enabled => _enabled.Value;

        public string TargetPlayer => _targetPlayer.Value.Trim();

        public bool IncludeMultishops => _includeMultishops.Value;

        public bool ShowChatMessages => _showChatMessages.Value;

        public bool BalanceNextStage => _balanceNextStage.Value;

        public bool ShowHud => _showHud.Value;
    }
}
