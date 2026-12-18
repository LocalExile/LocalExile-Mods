# Combat Stats (`combat-stats`)

A precise damage-per-second tracker for testing damage. The server computes every number and keeps one encounter per
player; the LECE client shows it in a movable DPS meter and an Overlay tab. Built for LocalExile 0.9.1-beta.

## What it tracks

- **Encounter**: starts at the first damage and ends after `idleSeconds` with no damage. The last finished encounter is
  kept for display. Monster hits (`MonsterHitDealt`) and damage over time (`MonsterDamageOverTime`) both count.
- **Totals**: duration (first to last event, at least 1 s), total damage, total life + energy shield lost (kept apart),
  DPS for both, a rolling 5 s damage DPS, and damage per second for each of the last 300 seconds (for the plot).
- **Hits vs DoT**: hit count, crits, crit rate, average hit, average crit, max hit, DoT ticks and DoT damage, kills.
- **Breakdown** by grouping name: `source` (the skill, with the kind when it is not a plain hit, e.g. `Fireball (ignite)`),
  `kind` (Hit, DoT), `type` (Physical, Fire, Cold, Lightning, Chaos, Untyped; DoT by its type), `origin` (Self,
  Minion/Totem, DoT) and `target` (monster name and id). Each group row has damage, life + ES lost, DPS, hits, crits,
  max hit and kills. Each source also has its `mainType`: the damage type that adds up to the most damage, used for
  the bar colour.
- Reflected hits are ignored unless `includeReflected` is on.

## Chat commands

- `/dps`: one-line summary of the current encounter, or the last one.
- `/dps reset`: forget the current and last encounter.
- `/dps export`: write the current (or last) encounter as indented JSON and print the file path. Files go to
  `Mods/Binaries/combat-stats/exports/`. That folder is inside the mod's own folder, so a mod update replaces it; copy
  exports out if you want to keep them.
- `/dps window [toggle|on|off]`: show, hide or toggle the DPS meter on the client (needs LECE). Default is `toggle`.

Chat commands work without LECE, except `window`.

## Client (LECE)

- **DPS meter** (a window titled "DPS Meter"): big DPS, 5 s DPS, encounter time, and the top 6 sources as bars. Each bar
  is coloured by the source's main damage type and shows name, DPS and % share.
  - Default place: right edge of the screen at about 60% height. Drag it by its title bar and resize it by its corner.
    ImGui remembers the position and size, so they survive restarts.
  - **Movable while the overlay is open (Insert).** Dragging while the overlay is hidden depends on the overlay host
    and was not verified; if it does not move, open the overlay (Insert) and move it there.
  - **Lock / Unlock** (toggle button at the bottom of the meter): when locked the meter cannot be moved or resized.
    It still takes mouse input, so the button stays usable. The state is saved in the client's user settings.
  - **Collapse**: use the window's own arrow in the title bar. The title shows the live DPS (e.g. "DPS 12.4k") while
    collapsed. The collapsed state is saved in the client's user settings.
  - Show or hide: `/dps window`, or the "Show DPS meter" checkbox in the DPS tab.
- **DPS tab** in the Overlay mod's Mod-Tab hub (group MODS):
  - Buttons: Reset and Export (same as `/dps reset` and `/dps export`), and a Current / Last encounter selector.
  - Header: DPS, 5 s DPS, total damage, life + ES removed, duration, hits, crit rate, max hit, kills.
  - A damage-per-second line plot over the encounter (last 300 s).
  - A stacked bar of the damage type shares.
  - Sortable tables (click a column header): Sources (always open), then collapsible By damage type, By kind, By origin
    and By target. Columns: Name, Damage, DPS, % share, Hits, Crit %, Avg hit, Max hit.
- Without the Overlay mod the DPS tab is not shown; the meter still works.

## Snapshot

The server sends a snapshot over the `combat-stats` channel every 500 ms while an encounter is active, and once when it
ends. The JSON has `active`, `idleSeconds`, `rollingSeconds`, `current` and `last` (encounter objects with `damage`,
`lost`, `dps`, `lostDps`, `rollingDps`, `duration`, `hits`, `crits`, `critRate`, `avgHit`, `avgCrit`, `maxHit`,
`dotTicks`, `dotDamage`, `kills`, `timelineStart` (encounter second of the first value), `timeline` (damage per second,
last 300 values) and `groups`). Each group is a list of rows with `key`, `damage`, `lost`, `dps`, `hits`, `crits`,
`maxHit`, `kills`; `source` rows also have `mainType`.

The client sends `DpsCommand` (`reset` or `export`) and the server sends `DpsMeterCommand` (`toggle`, `show`, `hide`).

## Settings (`settings.json`)

- `idleSeconds` (integer, 1 to 60, default 4): seconds without damage that end an encounter.
- `includeReflected` (default false): count reflected hits.

The meter's show and lock state is a client setting (saved in the LECE user settings), not a server setting.

## Versions

LocalExile 0.9.1-beta. Version 1.1.0 (meter window, fuller DPS tab, `source` breakdown with main type, timeline).
