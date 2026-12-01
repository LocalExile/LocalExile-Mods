# we — Watcher's Eye and Sublime Vision, built from the mods you name

A LocalExile **script mod**. Drop this folder into `Mods\Binaries\` and the Gateway
compiles `we.cs` on load; there is nothing to build and no .NET SDK involved.

The game's own item crafter cannot make these: it drops a unique's art and its chosen
mods, so the jewel comes out a plain Prismatic Jewel with random aura mods. This mod builds
the item directly, the way the unique catalogue does — the base, the unique art, the unique
name, the three implicits, then the aura mods you asked for at the top of their ranges.

## Commands

| command | does |
|---|---|
| `/we <mod>[=v] <mod>[=v] [mod[=v]]` | a Watcher's Eye with 2–3 aura mods. Item level 86, unique icon and name. Every affix rolls to the top of its range; add `=12` to one to pick the value (a mod with several stats takes `=60,90`). The three implicits are always +(4-6)% maximum energy shield, +(4-6)% maximum life and +(4-6)% maximum mana. |
| `/we list` | the 87 aura mod ids it accepts |
| `/sv <aura>[=v]` | a Sublime Vision for that aura (`/sv Zealotry` becomes `SublimeVisionZealotry`). Item level 84. Max rolled unless you give the increased effect: `/sv Zealotry=32`. |
| `/sv list` | the 17 auras it accepts |

The item always lands in the first free 12×5 cell of your inventory, and the chat line that
follows spells out every mod id and rolled value, so a typo is visible immediately.

Typical use:

```
/we GraceIncreasedMovementSpeed HatredColdPenetration ZealotryCastSpeed
/we GraceIncreasedMovementSpeed=12 HatredColdPenetration=25
/we HatredAddedColdDamage=60,90 ZealotryCastSpeed
/sv Zealotry
/sv Zealotry=32
```

Answers look like this (real log lines):

```
Watcher's Eye: IncreasedEnergyShieldPercentUnique__2_ implicit: 136 6; MaximumLifeUnique__9 implicit: 126 6;
MaximumManaUnique__4 implicit: 130 6; GraceIncreasedMovementSpeed explicit: 7291 15; HatredColdPenetration explicit: 7302 15
Sublime Vision: SublimeVisionZealotry explicit: 16426 1, 16449 1, 15277 40
```

## The panel

`local-gm-web`'s panel carries two cards that call these commands (`/we` and `/sv`), with a
dropdown per aura that filters the mod list. Without this mod the cards still render but the
commands do nothing. This mod has no dependency on that repo — `/we` and `/sv` work fine typed
by hand in chat.

## Compatibility

Tested against LocalExile `0.7.1-beta` (client 3.29.3c / 3.29.3d). `we.cs` references only
`GameServer.Modding`, `GameServer.Core` and `GameServer.Gateway` types that the script-mod
loader exposes: `IMod`, `Program`, `GameEvents.Command`, `ItemCatalog`, `PlayerInventories`,
`UniqueJewelVisuals`.

Originally authored by `jienile297-lang` (`local-gm-web`) and curated in `mingyue8621/LocalExile-Mods`.
