# DPS Tracker (`dps-tracker`)

A precise damage-per-second tracker for testing damage. The server computes every number and keeps one encounter per
player; the LECE client shows it. Built for LocalExile 0.9.1-beta.

## What it tracks

- **Encounter**: starts at the first damage and ends after `idleSeconds` with no damage. The last finished encounter is
  kept for display. Monster hits (`MonsterHitDealt`) and damage over time (`MonsterDamageOverTime`) both count.
- **Totals**: duration (first to last event, at least 1 s), total damage, total life + energy shield lost (kept apart),
  DPS for both, and a rolling 5 s damage DPS.
- **Hits vs DoT**: hit count, crits, crit rate, average hit, average crit, max hit, DoT ticks and DoT damage, kills.
- **Breakdown** by grouping name: `kind` (Hit, DoT), `type` (Physical, Fire, Cold, Lightning, Chaos, Untyped; DoT by its
  type), `origin` (Self, Minion/Totem, DoT) and `target` (monster name and id). Each group row has damage, life + ES lost,
  DPS, hits, crits, max hit and kills. Groups are dictionaries keyed by name, so another grouping (such as `source`)
  is one more entry.
- Reflected hits are ignored unless `includeReflected` is on.

## Chat commands

- `/dps`: one-line summary of the current encounter, or the last one.
- `/dps reset`: forget the current and last encounter.
- `/dps export`: write the current (or last) encounter as indented JSON and print the file path. Files go to
  `Mods/Binaries/dps-tracker/exports/`. That folder is inside the mod's own folder, so a mod update replaces it; copy
  exports out if you want to keep them.

Chat commands work without LECE.

## Client (LECE)

- **DPS tab** in the Overlay mod's Mod-Tab hub (group MODS): totals, then one table per breakdown group.
- **HUD line**, always visible: `DPS 12.4k (5s 13.1k)`. Turn it off with `showHud`.
- Without the Overlay mod the tab is not shown; nothing else changes.

## Snapshot

The server sends a snapshot over the `dps-tracker` channel every 500 ms while an encounter is active, and once when it
ends. The JSON has `active`, `idleSeconds`, `rollingSeconds`, `showHud`, `current` and `last` (encounter objects with
`damage`, `lost`, `dps`, `lostDps`, `rollingDps`, `hits`, `crits`, `critRate`, `avgHit`, `avgCrit`, `maxHit`, `dotTicks`,
`dotDamage`, `kills`, and `groups`).

## Settings (`settings.json`)

- `idleSeconds` (integer, 1 to 60, default 4): seconds without damage that end an encounter.
- `includeReflected` (default false): count reflected hits.
- `showHud` (default true): show the HUD line on the client.

## Versions

LocalExile 0.9.1-beta. Version 1.0.0.
