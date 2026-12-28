# ChestQuota

A **Risk of Rain 2** mod that splits each stage's chests evenly between players in multiplayer.
**Only the host** needs to install it: everyone else can play unmodded.

## How it works

At the start of each stage the mod counts the chests and guarantees every player the same number.
With 10 chests and 3 players:

- each player has **3 guaranteed chests** that nobody else can take;
- the one left over is an **extra**: first come, first served, at most one per player;
- players who miss out on an extra get **one more chest on the next stage**.

Once you have used up your share you can't open any more chests, and trying to doesn't cost you any gold.
In single player the mod does nothing.

The host sees the remaining chests in the objectives panel, with extras in brackets (`3 left (+1)`).
Other players get a private chat message at the start of the stage and each time they open a chest.

### What counts towards the quota

| Object | Rule |
|---|---|
| Small, large, legendary, category and adaptive chests | Count |
| Item multishops | Each group counts as one chest |
| Void Cradles | One per player, counted separately |
| Equipment barrels and equipment multishops | Free |
| Cloaked chests | Free, and not included in the total |
| Shrines, printers, drones, lunar pods | Free |
| Chests created by items (e.g. Rusted Key) | Free |
| Mimics | Free, and not included in the total |

<details>
<summary>Special cases</summary>

- **Void Cradles:** if there are fewer cradles than players, they are free for all. If there are more, nobody can
  open a second one until everyone present has had theirs. The number of cradles is never shown.
- **Multishops that stay open** (Executive Card): further purchases are free.
- **Drones:** a chest opened by a drone counts towards its owner's quota.
- **Captain's hacking beacon:** a hacked chest counts towards the Captain's quota. If the Captain has none left, the
  chest stays closed but its price stays at zero, so anyone who still has chests to open can take it for free.
- **Chests destroyed without being opened** (e.g. broken in Drifter's bag): they are removed from the total, the shares
  are recalculated, and nobody is charged for them.
- **Death or disconnection:** that player's unused chests become available to everyone. If they come back, the limit
  applies again. Anyone disconnected at the end of a stage loses the extra chest they were owed on the next one.
- **Joining for the first time mid-stage:** you can only take extras until the next stage.
- **Message language:** Italian if the host's game is in Italian, otherwise English. It is the same for everyone,
  because the game doesn't tell the host which language other players use.

</details>

## Installation

Only the host needs to do this. There is no prebuilt download yet, so you have to
[build the DLL from source](#building).

1. In a mod manager (r2modman or Gale), create a profile and install **BepInExPack** and **HookGenPatcher**.
   The latter generates `MMHOOK_RoR2.dll`, which the mod needs in order to load.
2. Copy `ChestQuota.dll` to `BepInEx/plugins/ChestQuota/` in that profile.
3. Start the game modded from the mod manager.

## Configuration

`BepInEx/config/com.ror2mod.chestquota.cfg` is created the first time you run the game with the mod.
The comments inside the file are in Italian; this table covers every option.

| Key | Default | Description |
|---|---|---|
| `Enabled` | `true` | Turns the mod on |
| `TargetPlayer` | empty | Name of the only player to limit; empty = everyone |
| `IncludeMultishops` | `true` | Item multishops count towards the quota |
| `ShowChatMessages` | `true` | Privately tells each player how many chests they can still open |
| `BalanceNextStage` | `true` | One more chest on the next stage for players who missed out on an extra |
| `ShowHud` | `true` | Shows remaining chests in the objectives panel (host only) |

If something looks wrong, check `BepInEx/LogOutput.log`: at the start of each stage it lists the chests counted,
the players and their quotas (in Italian).

## Development

Code comments and the specification are in Italian. Issues and pull requests in English are welcome.

### Building

You need the .NET SDK 10 (`winget install Microsoft.DotNet.SDK.10`) and the game installed, because the mod is
compiled against the game's own DLLs.

```
dotnet build -c Release
dotnet test
```

The DLL is written to `src/ChestQuota/bin/Release/netstandard2.1/`. In VS Code, just press `Ctrl+Shift+B`.

If the game isn't in the default Steam location, or you want the DLL copied to your profile on every build, create
`Local.props` in the root folder (ignored by git):

```xml
<Project>
  <PropertyGroup>
    <PluginsDir>C:\path\to\profile\BepInEx\plugins</PluginsDir>
    <!-- Only if the game is not in the default Steam location: -->
    <!-- <GameDir>D:\SteamLibrary\steamapps\common\Risk of Rain 2</GameDir> -->
  </PropertyGroup>
</Project>
```

### Structure

| File | Role |
|---|---|
| `src/ChestQuota/ChestQuotaPlugin.cs` | Startup, game events and hooks |
| `src/ChestQuota/QuotaService.cs` | Decides who to block, counts openings, writes to chat |
| `src/ChestQuota/ChestRegistry.cs` | Identifies chests and multishop groups |
| `src/ChestQuota/QuotaLedger.cs` | Quota calculations, no game dependencies |
| `src/ChestQuota/QuotaHud.cs` | Lines in the host's objectives panel |
| `src/ChestQuota/VoidCradles.cs` | Identifies Void Cradles and applies their rule |
| `src/ChestQuota/EvenShare.cs` | "One each" calculation, no game dependencies |
| `src/ChestQuota/Texts.cs` | Italian and English text |
| `src/ChestQuota/PluginConfig.cs` | Options |
| `tests/ChestQuota.Tests` | Tests for `QuotaLedger` and `EvenShare` |

Full specification and in-game test checklist (in Italian): [docs/chest-quota-mod.md](docs/chest-quota-mod.md).

## License

[MIT](LICENSE). Unofficial mod, not affiliated with the developers or publisher of Risk of Rain 2.
