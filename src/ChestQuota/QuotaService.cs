using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using RoR2;
using RoR2.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace ChestQuota
{
    /// <summary>Applica la quota al livello in corso. Va usato solo sul server.</summary>
    internal sealed class QuotaService
    {
        private const float BlockMessageCooldownSeconds = 4f;

        private readonly PluginConfig _config;
        private readonly ManualLogSource _log;
        private readonly Dictionary<PlayerCharacterMasterController, float> _lastBlockMessage =
            new Dictionary<PlayerCharacterMasterController, float>();

        // Chi è in credito di una cassa per il prossimo livello con casse.
        private List<PlayerCharacterMasterController> _credit = new List<PlayerCharacterMasterController>();

        private ChestRegistry? _chests;
        private VoidCradles? _cradles;
        private QuotaLedger<PlayerCharacterMasterController>? _ledger;

        public QuotaService(PluginConfig config, ManualLogSource log)
        {
            _config = config;
            _log = log;
        }

        public void ForgetCredits() => _credit.Clear();

        public void EndStage()
        {
            // I livelli senza casse (es. il bazar) non toccano i crediti in sospeso.
            if (_ledger != null && _ledger.ChestCount > 0)
            {
                // Con un solo giocatore limitato non c'è nulla da pareggiare. Chi è disconnesso perde il credito.
                bool balance = _config.Enabled && _config.BalanceNextStage && _config.TargetPlayer.Length == 0;
                _credit = balance
                    ? _ledger.GetNextCredit().Where(player => player && player.isConnected).ToList()
                    : new List<PlayerCharacterMasterController>();
            }

            Deactivate();
        }

        /// <summary>Nessun limite fino al prossimo livello. I crediti restano.</summary>
        public void Deactivate()
        {
            _chests = null;
            _cradles = null;
            _ledger = null;
            _lastBlockMessage.Clear();
        }

        public void BeginStage()
        {
            EndStage();
            _chests = ChestRegistry.Scan(_config.IncludeMultishops);
            List<PlayerCharacterMasterController> roster =
                PlayerCharacterMasterController.instances.Where(player => player.isConnected).ToList();
            _ledger = new QuotaLedger<PlayerCharacterMasterController>(_chests.Units.Count, roster, _credit);
            _cradles = new VoidCradles(roster);

            _log.LogInfo($"Casse contate: {_ledger.ChestCount}, giocatori: {_ledger.PlayerCount}, " +
                         $"limite attivo: {_config.Enabled && _ledger.IsActive}");
            foreach (PlayerCharacterMasterController player in roster)
            {
                _log.LogInfo($"  {player.GetDisplayName()}: {_ledger.GetShare(player)} garantite" +
                             (_credit.Contains(player) ? " (compreso 1 credito)" : ""));
            }

            foreach (IGrouping<string, ChestUnit> group in _chests.Units.GroupBy(unit => unit.Name))
            {
                _log.LogInfo($"  {group.Count()} x {group.Key}");
            }
        }

        public bool IsHudVisible => _config.Enabled && _config.ShowHud && _ledger != null && _ledger.IsActive;

        /// <summary>Giocatori connessi soggetti al limite.</summary>
        public IEnumerable<PlayerCharacterMasterController> LimitedPlayers =>
            PlayerCharacterMasterController.instances.Where(player => player.isConnected && IsLimited(player));

        public string DescribeStage() => Texts.HudChestsLeft(_ledger?.ChestsLeft ?? 0);

        public string DescribePlayer(PlayerCharacterMasterController player) =>
            Texts.HudPlayer(Util.EscapeRichTextForTextMeshPro(player.GetDisplayName()),
                _ledger?.GetShareLeft(player) ?? 0, _ledger?.GetFree(player, IsAbsent) ?? 0);

        public void AnnounceQuota()
        {
            if (!_config.Enabled || !_config.ShowChatMessages || _ledger == null || !_ledger.IsActive)
            {
                return;
            }

            if (!LimitedPlayers.Any())
            {
                _log.LogWarning($"TargetPlayer '{_config.TargetPlayer}' non è in partita: nessuno viene limitato.");
            }

            foreach (PlayerCharacterMasterController player in LimitedPlayers)
            {
                TellRemaining(player);
            }
        }

        /// <summary>Vero se l'interazione va fermata. In quel caso avvisa anche il giocatore.</summary>
        public bool TryBlock(PurchaseInteraction interaction, Interactor activator)
        {
            if (!_config.Enabled || _ledger == null || _chests == null || _cradles == null || !activator)
            {
                return false;
            }

            bool isCradle = VoidCradles.IsCradle(interaction);
            if (!isCradle && (!_chests.TryGetUnit(interaction, out ChestUnit unit)
                              || unit.Consumed)) // es. seconda pressione su una cassa adattiva, già pagata
            {
                return false;
            }

            var body = activator.GetComponent<CharacterBody>();
            PlayerCharacterMasterController? player = FindPlayer(body ? body.master : null);
            if (player == null || !IsLimited(player))
            {
                return false;
            }

            bool canOpen = isCradle
                ? _cradles.CanOpen(interaction, player, IsAbsent)
                : _ledger.CanOpen(player, IsAbsent);
            if (canOpen)
            {
                return false;
            }

            NotifyBlocked(player, interaction.name, isCradle ? Texts.ChatCradleBlocked() : Texts.ChatRemaining(0, 0));
            return true;
        }

        /// <summary>Da chiamare solo ad acquisto riuscito.</summary>
        public void RecordPurchase(PurchaseInteraction interaction, CharacterMaster? buyer)
        {
            if (interaction && VoidCradles.IsCradle(interaction))
            {
                RecordCradle(interaction, FindPlayer(buyer));
                return;
            }

            if (_ledger == null || _chests == null
                || !_chests.TryGetUnit(interaction, out ChestUnit unit) || unit.Consumed)
            {
                return;
            }

            unit.Consumed = true;
            PlayerCharacterMasterController? player = FindPlayer(buyer);
            _ledger.RecordOpen(player);
            if (player != null)
            {
                _log.LogDebug($"{player.GetDisplayName()} ha aperto {unit.Name}: " +
                              $"{_ledger.GetOpened(player)} aperte, {_ledger.GetShare(player)} garantite");
                if (_config.Enabled && IsLimited(player) && _config.ShowChatMessages && _ledger.IsActive)
                {
                    TellRemaining(player);
                }
            }
        }

        /// <summary>Da chiamare quando il gioco distrugge un oggetto, es. una cassa rotta nella borsa di Drifter.</summary>
        public void RecordDestroyed(GameObject chestOrShop)
        {
            if (_ledger == null || _chests == null
                || !_chests.TryGetUnit(chestOrShop, out ChestUnit unit) || unit.Consumed)
            {
                return;
            }

            unit.Consumed = true;
            _ledger.RecordLoss();
            _log.LogInfo($"{unit.Name} distrutta senza essere aperta: casse nel livello {_ledger.ChestCount}, " +
                         $"rimaste {_ledger.ChestsLeft}");
        }

        // Nel log vanno chi apre e chi è assente, che bastano a capire una decisione, ma mai quante culle ci sono.
        private void RecordCradle(PurchaseInteraction cradle, PlayerCharacterMasterController? player)
        {
            if (_cradles == null)
            {
                return;
            }

            _cradles.RecordOpen(cradle, player);
            if (player != null)
            {
                string absent = string.Join(", ", PlayerCharacterMasterController.instances
                    .Where(IsAbsent).Select(other => other.GetDisplayName()));
                _log.LogDebug($"{player.GetDisplayName()} ha aperto una Culla del Vuoto: {_cradles.GetOpened(player)} " +
                              $"in questo livello. Assenti: {(absent.Length == 0 ? "nessuno" : absent)}");
            }
        }

        // Un drone che apre una cassa consuma la quota del proprietario.
        private static PlayerCharacterMasterController? FindPlayer(CharacterMaster? master)
        {
            if (!master)
            {
                return null;
            }

            if (master!.playerCharacterMasterController)
            {
                return master.playerCharacterMasterController;
            }

            CharacterMaster? owner = master.minionOwnership ? master.minionOwnership.ownerMaster : null;
            return owner && owner!.playerCharacterMasterController ? owner.playerCharacterMasterController : null;
        }

        private static bool IsAbsent(PlayerCharacterMasterController player) =>
            !player || !player.isConnected || player.master.IsDeadAndOutOfLivesServer();

        private bool IsLimited(PlayerCharacterMasterController player)
        {
            string target = _config.TargetPlayer;
            return target.Length == 0
                   || string.Equals(player.GetDisplayName().Trim(), target, StringComparison.OrdinalIgnoreCase);
        }

        private void NotifyBlocked(PlayerCharacterMasterController player, string chestName, string text)
        {
            float now = Time.unscaledTime;
            if (_lastBlockMessage.TryGetValue(player, out float last) && now - last < BlockMessageCooldownSeconds)
            {
                return;
            }

            _lastBlockMessage[player] = now;
            _log.LogDebug($"{player.GetDisplayName()} bloccato su {chestName}");
            if (_config.ShowChatMessages)
            {
                SendPrivateChat(player, text);
            }
        }

        // L'host ha già tutto nel pannello degli obiettivi, se è attivo.
        private void TellRemaining(PlayerCharacterMasterController player)
        {
            bool seesHud = _config.ShowHud && player.networkUser && player.networkUser.localUser != null;
            if (!seesHud && _ledger != null)
            {
                SendPrivateChat(player,
                    Texts.ChatRemaining(_ledger.GetShareLeft(player), _ledger.GetFree(player, IsAbsent)));
            }
        }

        // Come Chat.SendBroadcastChat, ma verso una sola connessione.
        // È un messaggio standard del gioco: lo leggono anche i client senza mod.
        private static void SendPrivateChat(PlayerCharacterMasterController player, string text)
        {
            NetworkConnection? connection = player.networkUser ? player.networkUser.connectionToClient : null;
            if (connection == null)
            {
                return;
            }

            var message = new Chat.SimpleChatMessage { baseToken = $"<color=#e5c962>{text}</color>" };
            var writer = new NetworkWriter();
            writer.StartMessage(UmsgType.BroadcastChat);
            writer.Write(message.GetTypeIndex());
            writer.Write(message);
            writer.FinishMessage();
            connection.SendWriter(writer, QosChannelIndex.chat.intVal);
        }
    }
}
