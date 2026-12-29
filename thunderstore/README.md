# ChestQuota

Splits each stage's chests evenly between players in multiplayer.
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

## What counts towards the quota

| Object | Rule |
|---|---|
| Small, large, legendary, category and adaptive chests | Count |
| Item multishops | Each group counts as one chest |
| Void Cradles | One per player, counted separately |
| Equipment barrels and equipment multishops | Free |
| Cloaked chests, Mimics and paid fans (Rallypoint Delta) | Free, and not included in the total |
| Shrines, printers, drones, lunar pods | Free |
| Chests created by items (e.g. Rusted Key) | Free |

If a player dies or disconnects, their unused chests become available to everyone.
Special cases (drones, Captain's hacking beacon, joining mid-stage...) are covered on
[GitHub](https://github.com/elsorgo/ChestQuota#how-it-works).

## Installation

Install it with a mod manager (r2modman or Gale), which also installs the dependencies, and start the game modded.
Only the host needs to do this.

## Configuration

Edit `com.ror2mod.chestquota.cfg` from your mod manager's config editor. It appears after the first launch.

| Key | Default | Description |
|---|---|---|
| `Enabled` | `true` | Turns the mod on |
| `TargetPlayer` | empty | Name of the only player to limit; empty = everyone |
| `IncludeMultishops` | `true` | Item multishops count towards the quota |
| `ShowChatMessages` | `true` | Privately tells each player how many chests they can still open |
| `BalanceNextStage` | `true` | One more chest on the next stage for players who missed out on an extra |
| `ShowHud` | `true` | Shows remaining chests in the objectives panel (host only) |

In-game text is in Italian if the host's game is in Italian, otherwise in English.

## Bugs and feedback

Open an issue on [GitHub](https://github.com/elsorgo/ChestQuota/issues) and attach `BepInEx/LogOutput.log`.
