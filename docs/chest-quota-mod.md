# ChestQuota: mod per Risk of Rain 2

## Obiettivo
In multiplayer, ogni giocatore ha una parte garantita di casse per livello:

`parte = floor((casse nel livello - crediti) / numero di giocatori) + eventuale credito`

Le casse che avanzano (extra) vanno a chi arriva prima, al massimo una a testa.

In alternativa la quota si applica a un solo giocatore scelto nella configurazione.

## Vincoli
- **La mod è installata solo sull'host.** Gli altri giocano senza.
- Niente nuovi artefatti, prefab, oggetti o messaggi di rete personalizzati.
- Niente `NetworkCompatibility(EveryoneMustHaveMod)`.
- Tutta la logica gira sul server (`NetworkServer.active`).
- BepInEx e hook `On.` (MMHOOK_RoR2.dll), `netstandard2.1`.

## Prima di scrivere codice
Il gioco riceve aggiornamenti che cambiano l'API. Controlla firme e nomi nelle DLL installate
(`Risk of Rain 2_Data/Managed/RoR2.dll`), non fidarti di questo documento o dei tutorial vecchi.
Da verificare in particolare:
- che il pagamento avvenga dentro `PurchaseInteraction.OnInteractionBegin`, così bloccando
  prima di `orig` il giocatore non spende nulla;
- come distinguere casse, casse adattive e terminali multishop;
- che `SceneDirector.onPostPopulateSceneServer` scatti quando le casse esistono già.

## Comportamento
1. A inizio livello azzera i contatori.
2. A livello popolato conta le casse e calcola la quota.
   - Contano: casse piccole, grandi, leggendarie, di categoria, adattive.
   - Ogni gruppo multishop conta 1.
   - Non contano: stampanti, scrapper, santuari e maledizioni, droni, capsule lunari,
     barili e multishop di equipaggiamento, cassa occultata (libera e assente dal totale), casse create da oggetti (es. Rusted Key),
     Mimic (per il gioco sono casse piccole, ma hanno un `CharacterBody`), ventilatori a pagamento di Rallypoint Delta.
   - Culle del vuoto: regola a parte, una a testa. Se sono meno dei giocatori sono libere. Se avanzano, nessuno
     ne apre un'altra finché tutti i presenti non hanno avuto la loro.
     Il loro numero non va mai mostrato.
3. In `OnInteractionBegin`, se l'oggetto è una cassa contata:
   - se il giocatore è limitato e ha finito la quota, non chiamare `orig`
     e manda un messaggio in chat (al massimo uno ogni pochi secondi);
   - altrimenti chiama `orig` e aumenta il contatore solo se l'apertura è riuscita.
4. Gli oggetti non contati funzionano normalmente.
5. Una cassa distrutta senza essere aperta (es. nella borsa di Drifter) esce dal totale e le parti si ricalcolano.
   Non si addebita a nessuno.
6. Hacking del Capitano: la cassa vale per la sua quota. Se l'ha finita, la cassa resta chiusa ma a costo zero,
   quindi gratis per chi ha ancora casse da aprire.

## Scelte iniziali (modificabili)
- Quota non usata: non passa al livello successivo, tranne il bilanciamento qui sotto.
- Chi resta senza extra è in credito di una cassa nel livello successivo, e così via finché i conti non tornano.
  Il credito è al massimo di una cassa; chi è disconnesso a fine livello lo perde.
- Testi in italiano o inglese, secondo la lingua del gioco dell'host.
- Numero di giocatori: fissato a inizio livello.
- Se un giocatore muore o si disconnette, le sue aperture non usate diventano libere per tutti.
  Se torna, il limite riprende.
- Con un solo giocatore la mod non fa nulla.

## Configurazione
| Chiave | Default | Descrizione |
|---|---|---|
| `Enabled` | `true` | Attiva la mod |
| `TargetPlayer` | vuoto | Nome del giocatore da limitare; vuoto = tutti |
| `IncludeMultishops` | `true` | I multishop contano nella quota |
| `ShowChatMessages` | `true` | Scrive in privato a ogni giocatore quante casse può ancora aprire |
| `BalanceNextStage` | `true` | Una cassa in più nel livello successivo a chi è rimasto senza quella extra |
| `ShowHud` | `true` | Casse rimaste nel pannello degli obiettivi (solo host) |

## Riferimento
[ArtifactOfParallel](https://github.com/kaitorque/ArtifactOfParallel) (licenza MIT, Copyright (c) 2026 Kaitorque).
Utile da leggere: `LootAssigner.cs` (ricerca degli oggetti nel livello) e `InteractionHooks.cs`.
Quella mod richiede l'installazione su tutti i client, quindi non copiarne la parte di rete o
di occultamento. Se copi del codice, includi il copyright e il testo della licenza MIT.

## Test
- [x] Compila senza errori contro le DLL attuali.
- [ ] Log a inizio livello: casse contate, giocatori, quota.
- [ ] Con due giocatori, di cui uno senza mod: il blocco funziona e non scala soldi.
- [ ] Apertura fallita (soldi insufficienti) non consuma quota.
- [ ] Multishop: una scelta consuma 1.
- [ ] Il contatore si azzera al cambio livello.
- [ ] Pannello degli obiettivi corretto; ognuno riceve in chat solo il proprio numero.
- [ ] La cassa occultata si apre a quota finita e non compare nel totale.
- [ ] Culle del vuoto, anche nei semi del vuoto: una a testa in due; libere se sono meno dei giocatori.
- [ ] Casse dispari: chi resta senza l'extra ne ha una in più nel livello dopo.
- [ ] Mimic presente a inizio livello: non è nel totale e aprirlo non consuma quota.
- [ ] Rallypoint Delta: i ventilatori non sono nel totale, non consumano quota e si attivano a quota finita.
- [ ] Drifter rompe una cassa o un multishop nella borsa: il totale cala di 1.
- [ ] Capitano a quota finita: la cassa hackerata resta chiusa e gratis per gli altri.
- [ ] Morte, disconnessione e rientro.
