using System;
using System.Collections.Generic;
using RoR2;

namespace ChestQuota
{
    /// <summary>
    /// Culle del vuoto del livello. Quelle nei semi del vuoto nascono dopo SceneDirector.onPostPopulateSceneServer,
    /// quindi si contano quando serve e non a inizio livello. Il numero non va mostrato, nemmeno nel log.
    /// </summary>
    internal sealed class VoidCradles
    {
        private readonly HashSet<PurchaseInteraction> _seen = new HashSet<PurchaseInteraction>();
        private readonly HashSet<PurchaseInteraction> _opened = new HashSet<PurchaseInteraction>();
        private readonly EvenShare<PlayerCharacterMasterController> _share;

        public VoidCradles(IEnumerable<PlayerCharacterMasterController> roster) =>
            _share = new EvenShare<PlayerCharacterMasterController>(roster);

        public static bool IsCradle(PurchaseInteraction interaction) =>
            interaction.displayNameToken == "VOID_CHEST_NAME"
            || interaction.name.StartsWith("VoidChest", StringComparison.OrdinalIgnoreCase);

        public bool CanOpen(PurchaseInteraction cradle, PlayerCharacterMasterController player,
            Func<PlayerCharacterMasterController, bool> isAbsent)
        {
            if (_opened.Contains(cradle))
            {
                return true;
            }

            foreach (PurchaseInteraction interaction in InstanceTracker.GetInstancesList<PurchaseInteraction>())
            {
                if (IsCradle(interaction))
                {
                    _seen.Add(interaction);
                }
            }

            return _share.CanOpen(player, _seen.Count, isAbsent);
        }

        public int GetOpened(PlayerCharacterMasterController player) => _share.GetOpened(player);

        public void RecordOpen(PurchaseInteraction cradle, PlayerCharacterMasterController? player)
        {
            _seen.Add(cradle);
            if (_opened.Add(cradle) && player != null)
            {
                _share.RecordOpen(player);
            }
        }
    }
}
