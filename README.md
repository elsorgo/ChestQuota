# ChestQuota

Mod per **Risk of Rain 2** che in multiplayer divide le casse di ogni livello in parti uguali tra i giocatori.
Va installata **solo sull'host**: gli altri giocano senza mod.

> *English: a host-only Risk of Rain 2 mod that splits each stage's chests evenly between players.
> In-game text is in Italian if the host's game is in Italian, otherwise in English.*

## Come funziona

A inizio livello la mod conta le casse e ne garantisce a ognuno la stessa quantità. Con 10 casse in 3 giocatori:

- ognuno ha **3 casse garantite**, che nessun altro può aprire;
- quella che avanza è un **extra**: va a chi arriva prima, al massimo una a testa;
- chi resta senza extra ha **una cassa in più nel livello successivo**.

Chi ha finito la sua parte non può aprire altre casse, e il tentativo non gli costa oro.
Con un solo giocatore la mod non fa nulla.

L'host vede le casse rimaste nel pannello degli obiettivi, con gli extra tra parentesi (`3 rimanenti (+1)`).
Gli altri ricevono un messaggio privato in chat a inizio livello e a ogni loro apertura.

### Cosa conta nella quota

| Oggetto | Regola |
|---|---|
| Casse piccole, grandi, leggendarie, di categoria, adattive | Contano |
| Multishop di oggetti | Ogni gruppo conta come una cassa |
| Culle del Vuoto | Una a testa, contate a parte |
| Barili e multishop di equipaggiamento | Liberi |
| Cassa occultata | Libera, e non compare nel totale |
| Sacrari, stampanti, droni, capsule lunari | Liberi |
| Casse create da oggetti (es. Rusted Key) | Libere |

<details>
<summary>Casi particolari</summary>

- **Culle del Vuoto:** se sono meno dei giocatori sono libere. Se avanzano, nessuno ne apre un'altra finché
  tutti i presenti non hanno avuto la loro. Il loro numero non viene mai mostrato.
- **Multishop che resta aperto** (Executive Card): gli acquisti successivi sono liberi.
- **Droni:** se un drone apre una cassa, consuma la quota del proprietario.
- **Morte o disconnessione:** le aperture non usate diventano libere per tutti. Se il giocatore torna, il limite
  riprende. Chi è disconnesso a fine livello perde la cassa in più che gli spettava nel successivo.
- **Chi entra per la prima volta a livello iniziato** può prendere solo gli extra, fino al livello successivo.
- **Lingua dei messaggi:** è quella dell'host per tutti, perché il gioco non comunica all'host quella degli altri.

</details>

## Installazione

Serve solo all'host. Per ora non c'è una versione già compilata: la DLL va [compilata dai sorgenti](#compilare).

1. Con un mod manager (r2modman o Gale) crea un profilo e installa **BepInExPack** e **HookGenPatcher**.
   Quest'ultimo genera `MMHOOK_RoR2.dll`, senza cui la mod non si carica.
2. Copia `ChestQuota.dll` in `BepInEx/plugins/ChestQuota/` del profilo.
3. Avvia il gioco in modalità moddata dal mod manager.

## Configurazione

Il file `BepInEx/config/com.ror2mod.chestquota.cfg` viene creato al primo avvio.

| Chiave | Default | Descrizione |
|---|---|---|
| `Enabled` | `true` | Attiva la mod |
| `TargetPlayer` | vuoto | Nome dell'unico giocatore da limitare; vuoto = tutti |
| `IncludeMultishops` | `true` | I multishop di oggetti contano nella quota |
| `ShowChatMessages` | `true` | Scrive in privato a ogni giocatore quante casse può ancora aprire |
| `BalanceNextStage` | `true` | Una cassa in più nel livello successivo a chi è rimasto senza extra |
| `ShowHud` | `true` | Casse rimaste nel pannello degli obiettivi (solo host) |

Se qualcosa non torna, guarda `BepInEx/LogOutput.log`: a inizio livello elenca casse contate, giocatori e quote.

## Sviluppo

### Compilare

Servono il .NET SDK 10 (`winget install Microsoft.DotNet.SDK.10`) e il gioco installato, perché si compila
contro le sue DLL.

```
dotnet build -c Release
dotnet test
```

La DLL esce in `src/ChestQuota/bin/Release/netstandard2.1/`. In VS Code basta `Ctrl+Shift+B`.

Se il gioco non è nel percorso Steam predefinito, o per copiare la DLL nel profilo a ogni build, crea
`Local.props` nella radice (ignorato da git):

```xml
<Project>
  <PropertyGroup>
    <PluginsDir>C:\percorso\del\profilo\BepInEx\plugins</PluginsDir>
    <!-- Solo se il gioco non è nel percorso Steam predefinito: -->
    <!-- <GameDir>D:\SteamLibrary\steamapps\common\Risk of Rain 2</GameDir> -->
  </PropertyGroup>
</Project>
```

### Struttura

| File | Ruolo |
|---|---|
| `src/ChestQuota/ChestQuotaPlugin.cs` | Avvio, eventi e hook del gioco |
| `src/ChestQuota/QuotaService.cs` | Decide chi bloccare, conta le aperture, scrive in chat |
| `src/ChestQuota/ChestRegistry.cs` | Riconosce le casse e i gruppi multishop |
| `src/ChestQuota/QuotaLedger.cs` | Calcoli della quota, senza dipendenze dal gioco |
| `src/ChestQuota/QuotaHud.cs` | Righe nel pannello degli obiettivi dell'host |
| `src/ChestQuota/VoidCradles.cs` | Riconosce le Culle del Vuoto e ne applica la regola |
| `src/ChestQuota/EvenShare.cs` | Calcolo "una a testa", senza dipendenze dal gioco |
| `src/ChestQuota/Texts.cs` | Testi in italiano e inglese |
| `src/ChestQuota/PluginConfig.cs` | Opzioni |
| `tests/ChestQuota.Tests` | Test di `QuotaLedger` ed `EvenShare` |

Specifica completa e lista delle prove in gioco: [docs/chest-quota-mod.md](docs/chest-quota-mod.md).

## Licenza

[MIT](LICENSE). Mod non ufficiale, non affiliata agli autori o all'editore di Risk of Rain 2.
