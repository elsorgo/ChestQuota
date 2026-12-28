using System;
using System.Collections;
using BepInEx;
using RoR2;
using UnityEngine;
using UnityEngine.Networking;

namespace ChestQuota
{
    [BepInPlugin(Guid, "ChestQuota", "0.1.0")]
    public sealed class ChestQuotaPlugin : BaseUnityPlugin
    {
        public const string Guid = "com.ror2mod.chestquota";

        // Lascia ai client il tempo di finire il caricamento prima del messaggio.
        private const float AnnounceDelaySeconds = 5f;

        private QuotaService _quota = null!;
        private Coroutine? _announcement;

        private void Awake()
        {
            _quota = new QuotaService(new PluginConfig(Config), Logger);

            QuotaHud.Register(_quota);

            SceneDirector.onPrePopulateSceneServer += _ => EndStage();
            SceneDirector.onPostPopulateSceneServer += _ => BeginStage();
            Run.onRunDestroyGlobal += _ => EndRun();
            PurchaseInteraction.onPurchaseGlobalServer += (context, _) =>
                _quota.RecordPurchase(context.purchaseInteraction, context.activatorMaster);

            On.RoR2.Interactor.PerformInteraction += OnPerformInteraction;
            On.RoR2.PurchaseInteraction.OnInteractionBegin += OnInteractionBegin;
            On.RoR2.SpecialObjectAttributes.DestroyInteractable += OnDestroyInteractable;
        }

        private void BeginStage()
        {
            if (!NetworkServer.active)
            {
                return;
            }

            // Un errore qui interromperebbe la preparazione del livello e le altre mod sullo stesso evento.
            try
            {
                _quota.BeginStage();
            }
            catch (Exception exception)
            {
                _quota.Deactivate();
                Logger.LogError($"Conteggio delle casse fallito, nessun limite in questo livello: {exception}");
                return;
            }

            _announcement = StartCoroutine(AnnounceLater());
        }

        private void EndStage()
        {
            if (_announcement != null)
            {
                StopCoroutine(_announcement);
                _announcement = null;
            }

            _quota.EndStage();
        }

        private void EndRun()
        {
            EndStage();
            _quota.ForgetCredits();
        }

        private IEnumerator AnnounceLater()
        {
            yield return new WaitForSeconds(AnnounceDelaySeconds);
            _quota.AnnounceQuota();
        }

        // Il blocco avviene qui, e non solo in OnInteractionBegin, perché dopo quel metodo il gioco attiva comunque
        // gli effetti "a ogni interazione" (es. fuochi d'artificio): un giocatore bloccato li otterrebbe gratis.
        private void OnPerformInteraction(On.RoR2.Interactor.orig_PerformInteraction orig, Interactor self,
            GameObject interactableObject)
        {
            if (NetworkServer.active && interactableObject
                && interactableObject.TryGetComponent(out PurchaseInteraction interaction)
                && interaction.GetInteractability(self) == Interactability.Available
                && _quota.TryBlock(interaction, self))
            {
                // Suono di "fondi insufficienti", previsto dal gioco anche per i client senza mod.
                self.CallRpcInteractionResult(false);
                return;
            }

            orig(self, interactableObject);
        }

        private void OnDestroyInteractable(On.RoR2.SpecialObjectAttributes.orig_DestroyInteractable orig,
            SpecialObjectAttributes self)
        {
            if (NetworkServer.active)
            {
                _quota.RecordDestroyed(self.gameObject);
            }

            orig(self);
        }

        // Rete di sicurezza per chi chiama direttamente OnInteractionBegin (es. altre mod).
        private void OnInteractionBegin(On.RoR2.PurchaseInteraction.orig_OnInteractionBegin orig,
            PurchaseInteraction self, Interactor activator)
        {
            if (NetworkServer.active && _quota.TryBlock(self, activator))
            {
                return;
            }

            orig(self, activator);
        }
    }
}
