using System.Collections.Generic;
using RoR2;
using RoR2.UI;
using UnityEngine;

namespace ChestQuota
{
    /// <summary>
    /// Mostra le casse rimaste nel pannello degli obiettivi. È locale: lo vede solo chi ha la mod, cioè l'host.
    /// </summary>
    internal static class QuotaHud
    {
        private const float RefreshSeconds = 0.25f;

        private static QuotaService? _quota;

        public static void Register(QuotaService quota)
        {
            _quota = quota;
            ObjectivePanelController.collectObjectiveSources += CollectSources;
        }

        private static void CollectSources(CharacterMaster viewer,
            List<ObjectivePanelController.ObjectiveSourceDescriptor> output)
        {
            if (_quota == null || !_quota.IsHudVisible || !Run.instance)
            {
                return;
            }

            output.Add(new ObjectivePanelController.ObjectiveSourceDescriptor
            {
                source = Run.instance,
                master = viewer,
                objectiveType = typeof(StageTracker)
            });
            foreach (PlayerCharacterMasterController player in _quota.LimitedPlayers)
            {
                output.Add(new ObjectivePanelController.ObjectiveSourceDescriptor
                {
                    source = player,
                    master = viewer,
                    objectiveType = typeof(PlayerTracker)
                });
            }
        }

        // Il pannello interroga le righe a ogni frame: il testo si ricalcola solo ogni tanto.
        // A fine livello la riga resta visibile per l'animazione di uscita e conserva l'ultimo testo.
        private abstract class QuotaTracker : ObjectivePanelController.ObjectiveTracker
        {
            private float _nextRefresh;

            protected abstract string Describe(QuotaService quota);

            protected override bool IsDirty() => cachedString == null || Time.unscaledTime >= _nextRefresh;

            protected override string GenerateString()
            {
                _nextRefresh = Time.unscaledTime + RefreshSeconds;
                return _quota != null && _quota.IsHudVisible && sourceDescriptor.source
                    ? Describe(_quota)
                    : cachedString ?? "";
            }
        }

        private sealed class StageTracker : QuotaTracker
        {
            protected override string Describe(QuotaService quota) => quota.DescribeStage();
        }

        private sealed class PlayerTracker : QuotaTracker
        {
            protected override string Describe(QuotaService quota) =>
                quota.DescribePlayer((PlayerCharacterMasterController)sourceDescriptor.source);
        }
    }
}
