# ChestQuota

Mod per Risk of Rain 2. In multiplayer divide le casse di ogni livello in parti uguali tra i giocatori.
Va installata **solo sull'host**.

Specifica completa: [docs/chest-quota-mod.md](docs/chest-quota-mod.md).

## Requisiti
- VS Code con l'estensione C# (consigliata all'apertura della cartella). Visual Studio non serve.
- .NET SDK 10: `winget install Microsoft.DotNet.SDK.10`
- Il gioco installato: si compila contro le sue DLL.

## Compilare e testare
```
dotnet build -c Release
dotnet test
```
In VS Code: `Ctrl+Shift+B` per compilare. La DLL esce in `src/ChestQuota/bin/Release/netstandard2.1/`.

## Installare
1. Con un mod manager (r2modman o Gale) crea un profilo e installa **BepInExPack** e **HookGenPatcher**.
   Quest'ultimo genera `MMHOOK_RoR2.dll`, senza cui la mod non si carica.
2. Copia `ChestQuota.dll` in `BepInEx/plugins/ChestQuota/` del profilo.
3. Avvia il gioco in modalità moddata dal mod manager.

Per copiare la DLL a ogni build, crea `Local.props` nella radice (ignorato da git):
```xml
<Project>
  <PropertyGroup>
    <PluginsDir>C:\percorso\del\profilo\BepInEx\plugins</PluginsDir>
    <!-- Solo se il gioco non è nel percorso Steam predefinito: -->
    <!-- <GameDir>D:\SteamLibrary\steamapps\common\Risk of Rain 2</GameDir> -->
  </PropertyGroup>
</Project>
```

Configurazione: `BepInEx/config/com.ror2mod.chestquota.cfg`, creato al primo avvio.
Log: `BepInEx/LogOutput.log`; a inizio livello elenca le casse contate, i giocatori e la quota.

## Struttura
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

## Dettagli di comportamento
- L'host vede le casse rimaste, totali e per giocatore, nel pannello degli obiettivi (`ShowHud`).
- Gli altri ricevono in chat un messaggio privato con le sole casse che possono ancora aprire
  (`ShowChatMessages`), a inizio livello e a ogni loro apertura. Non serve che abbiano la mod.
- I testi sono in italiano se il gioco dell'host è in italiano, altrimenti in inglese. Vale per tutti:
  il gioco non comunica all'host la lingua degli altri.
- Ognuno ha una parte garantita (10 casse in 3: 3 a testa). Gli avanzi vanno a chi arriva prima, al massimo
  uno a testa: nel pannello sono il numero tra parentesi, es. `3 rimanenti (+1)`.
- Bilanciamento (`BalanceNextStage`): chi resta senza extra ne ha una in più nel livello successivo, e così via
  finché i conti non tornano. Chi è disconnesso a fine livello perde il credito.
- Una cassa o un gruppo multishop conta una volta sola. Se un multishop resta aperto (Executive Card),
  gli acquisti successivi sono liberi.
- Se un drone apre una cassa, consuma la quota del proprietario.
- Culle del Vuoto: una a testa, contate a parte. Se sono meno dei giocatori sono libere. Se avanzano, nessuno
  ne apre un'altra finché tutti i presenti non hanno avuto la loro. Il loro numero non viene mai mostrato.
- Sacrari (Compulsione, Concetti e tutti gli altri) e Reliquiari dei Concetti sono sempre liberi.
- La cassa occultata non conta: è libera e non compare nel totale. Liberi anche i multishop di equipaggiamento.
- Chi entra per la prima volta a livello iniziato può prendere solo gli avanzi, fino al livello successivo.
