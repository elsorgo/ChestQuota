using System;
using System.Collections.Generic;
using RoR2;
using UnityEngine;

namespace ChestQuota
{
    /// <summary>Una cassa, oppure un intero gruppo multishop: vale una sola apertura.</summary>
    internal sealed class ChestUnit
    {
        public ChestUnit(string name) => Name = name;

        public string Name { get; }

        /// <summary>Aperta o distrutta: non conta più.</summary>
        public bool Consumed { get; set; }
    }

    /// <summary>
    /// Casse contate nel livello. Quelle create dopo l'inizio non vi entrano, quindi restano libere.
    /// </summary>
    internal sealed class ChestRegistry
    {
        private const string EquipmentBarrelToken = "EQUIPMENTBARREL_NAME";
        private const string CloakedChestToken = "CHEST1_STEALTHED_NAME";
        private const string FanToken = "FAN_NAME";

        private readonly Dictionary<PurchaseInteraction, ChestUnit> _unitByInteraction =
            new Dictionary<PurchaseInteraction, ChestUnit>();

        // La chiave è la cassa oppure l'intero multishop, non i singoli terminali.
        private readonly Dictionary<GameObject, ChestUnit> _unitByObject = new Dictionary<GameObject, ChestUnit>();

        public List<ChestUnit> Units { get; } = new List<ChestUnit>();

        public static ChestRegistry Scan(bool includeMultishops)
        {
            var registry = new ChestRegistry();
            var shops = new Dictionary<MultiShopController, ChestUnit>();

            foreach (PurchaseInteraction interaction in InstanceTracker.GetInstancesList<PurchaseInteraction>())
            {
                if (IsChest(interaction))
                {
                    registry._unitByInteraction[interaction] = registry.AddUnit(interaction.gameObject);
                }
                else if (includeMultishops && TryGetMultishop(interaction, out MultiShopController shop))
                {
                    if (!shops.TryGetValue(shop, out ChestUnit unit))
                    {
                        unit = registry.AddUnit(shop.gameObject);
                        shops.Add(shop, unit);
                    }

                    registry._unitByInteraction[interaction] = unit;
                }
            }

            return registry;
        }

        public bool TryGetUnit(PurchaseInteraction interaction, out ChestUnit unit) =>
            _unitByInteraction.TryGetValue(interaction, out unit);

        public bool TryGetUnit(GameObject chestOrShop, out ChestUnit unit) =>
            _unitByObject.TryGetValue(chestOrShop, out unit);

        // Il costo in oro esclude capsule lunari, culle del vuoto e casse da oggetti (Rusted Key...).
        // CostType va letto a inizio livello: le casse adattive lo azzerano dopo il pagamento.
        private static bool IsChest(PurchaseInteraction interaction) =>
            interaction.costType == CostTypeIndex.Money
            && interaction.displayNameToken != EquipmentBarrelToken
            && interaction.displayNameToken != FanToken // ventilatori a pagamento: hanno ChestBehavior ma nessun bottino
            && !IsCloaked(interaction)
            && !IsCurse(interaction)
            && !IsMimic(interaction)
            && (interaction.GetComponent<ChestBehavior>() || interaction.GetComponent<RouletteChestController>());

        // Un Mimic ha nome, costo e componenti di una cassa piccola, ma è un mostro: ha un CharacterBody.
        // Quelli iniziali nascono prima della scansione, quindi vanno esclusi qui.
        private static bool IsMimic(PurchaseInteraction interaction) => interaction.GetComponent<CharacterBody>();

        // Oggetti Maleficio e sacrari delle maledizioni: sempre liberi.
        // Il nome può mancare negli oggetti aggiunti da altre mod.
        private static bool IsCurse(PurchaseInteraction interaction) =>
            interaction.displayNameToken != null
            && (interaction.displayNameToken.StartsWith("HOLLOW", StringComparison.Ordinal)
                || interaction.displayNameToken.StartsWith("SHRINE_CURSE", StringComparison.Ordinal));

        // La cassa occultata è libera e non compare nei conti, per non rivelarne la presenza.
        // Il nome dell'oggetto è lo stesso criterio usato dal gioco (CompulsionQuestCloakedChest).
        private static bool IsCloaked(PurchaseInteraction interaction) =>
            interaction.displayNameToken == CloakedChestToken
            || interaction.name.IndexOf("Stealthed", StringComparison.OrdinalIgnoreCase) >= 0;

        // Il costo si legge dal controller: a questo punto i terminali non l'hanno ancora ricevuto.
        // Stampanti e simili non hanno un controller; la consegna gratuita non costa oro.
        // I multishop di equipaggiamento (oggetti attivi) sono liberi, come i barili di equipaggiamento.
        private static bool TryGetMultishop(PurchaseInteraction interaction, out MultiShopController shop)
        {
            var terminal = interaction.GetComponent<ShopTerminalBehavior>();
            shop = terminal ? terminal.serverMultiShopController : null!;
            return shop && shop.costType == CostTypeIndex.Money && !shop.isTripleDroneVendor && !IsEquipment(shop);
        }

        private static bool IsEquipment(MultiShopController shop) =>
            shop.doEquipmentInstead
            || shop.name.IndexOf("Equipment", StringComparison.OrdinalIgnoreCase) >= 0;

        private ChestUnit AddUnit(GameObject source)
        {
            var unit = new ChestUnit(source.name);
            Units.Add(unit);
            _unitByObject[source] = unit;
            return unit;
        }
    }
}
