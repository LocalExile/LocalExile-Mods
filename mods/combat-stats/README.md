# Combat Stats (`combat-stats`)

Combat statistics for testing damage: a precise DPS tracker, a hit inspector, damage over time, a Path of Building
comparison and fixed-length tests. The server computes every number and keeps one encounter per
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

`/combat` is an alias of `/dps`.

- `/dps`: one-line summary of the current encounter, or the last one.
- `/dps test 30` or `/dps test 60`: arm a fixed-length test. It starts at your next hit dealt and ends exactly 30 or 60
  seconds later. The test encounter is then frozen (its duration is the fixed length, shown as `test` in the snapshot)
  and the result (DPS, hits, crit rate, total, max hit) is printed in chat.
- `/dps reset`: forget the current and last encounter.
- `/dps export`: write the current (or last) encounter as indented JSON and print the file path. Files go to
  `data/mods/combat-stats/exports/` in the LocalExile folder, so a mod update keeps them.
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
- **Combat Stats tab** in the Overlay mod's Mod-Tab hub (group MODS), with a tab bar:
  - **Dealt** (the tab shown now):
    - Buttons: Reset and Export (same as `/dps reset` and `/dps export`), Test 30 s and Test 60 s (same as
      `/dps test 30|60`), and a Current / Last encounter selector.
  - Header: DPS, 5 s DPS, total damage, life + ES removed, duration, hits, crit rate, max hit, kills.
  - A damage-per-second line plot over the encounter (last 300 s).
  - A stacked bar of the damage type shares.
  - Sortable tables (click a column header): Sources (always open), then collapsible By damage type, By kind, By origin
    and By target. Columns: Name, Damage, DPS, % share, Hits, Crit %, Avg hit, Max hit.
  - **Hit inspector**: click a source name in the Sources table. It shows normal and crit hits apart (count, average,
    min, max), hits per second while the source was hitting (hits divided by the seconds that had a hit of that source),
    and a histogram of hit sizes with one bar per doubling (1, 2, 4 ... 32k and up). Detail is sent for the top 8 sources.
  - **Path of Building comparison** (under the inspector): type PoB's average hit, cast or attack rate, crit chance (%)
    and total DPS for the source. Each is shown with the measured value and the difference in %: green within 2%,
    yellow within 10%, red beyond. Measured: average hit = hit sum over hit count; rate = hits per second while active;
    crit chance = crits over hits; DPS = the source's DPS. The numbers are saved per source name in the client settings.
  - **Damage over time**: a table per ailment (ignite, bleed, poison, or the damage type) with damage, DPS and ticks.
- **Taken** tab: summary (taken per second, total, hits, avoidance split into evaded, dodged and blocked, suppressed
  % of landed hits, absorbed, damage over time), one stacked bar per damage type (prevented = incoming minus taken,
  absorbed on the total row, taken) and the attackers table. The meter shows a `Taken <x>/s` line when damage is taken, and `Taken <x>/s · Healed <y>/s` (Healed is
  life + ES recovered per second) when either is nonzero.
- **Recovery** tab: summary per pool (life, mana, energy shield): recovered per second, total and wasted %. Per pool, a
  stacked bar of the sources (regeneration, leech, recoup, on hit, on kill, on block, flask, ES recharge, skill, other)
  with a legend, and a table: amount, per second, share, wasted and wasted %. Wasted is the part of a recovery clamped
  off at the maximum. The sustain graph plots life + ES recovered per second against damage taken per second.
- Without the Overlay mod the DPS tab is not shown; the meter still works.

## Snapshot

The server sends a snapshot over the `combat-stats` channel every 500 ms while an encounter is active, and once when it
ends. The JSON has `active`, `idleSeconds`, `rollingSeconds`, `current` and `last` (encounter objects with `damage`,
`lost`, `dps`, `lostDps`, `rollingDps`, `duration`, `hits`, `crits`, `critRate`, `avgHit`, `avgCrit`, `maxHit`,
`dotTicks`, `dotDamage`, `kills`, `timelineStart` (encounter second of the first value), `timeline` (damage per second,
last 300 values), `test` (N for a test encounter, else 0), `ailments` (`key`, `damage`, `lost`, `dps`, `ticks`) and
`groups`). `inspect` holds the hit inspector for the top 8 sources with direct hits: `key`, `normal` and `crit` (each
`count`, `sum`, `min`, `max`, `avg`), `activeSeconds`, `hitsPerSecond` and `histogram` (16 counts, bucket i = hits from
2^i to 2^(i+1) - 1, the last bucket takes the rest). Each group is a list of rows with `key`, `damage`, `lost`, `dps`, `hits`, `crits`,
`maxHit`, `kills`; `source` rows also have `mainType`.
`taken` holds the damage taken: `hits`, `evaded`, `dodged`, `blocked`, `suppressed` (counts), `damage` (life and ES
lost to landed hits), `dps`, `maxHit`, `incoming` and `taken` (per type sums before and after mitigation), `absorbed`
(taken minus damage), `blockedDamage`, `suppressedDamage`, `dot`, `dotTicks`, `types` (`key`, `incoming`, `taken`,
`mitigated` = incoming minus taken, `dot`, for the five damage types) and `attackers` (`key`, `damage`, `dps`, `hits`,
`maxHit`; top 14 and an "Other" row).
`recovery` holds the recovery inside the encounter: `pools` (one per `life`, `mana`, `energyShield`: `amount`, `wasted`,
`events`, and `sources` with `key`, `amount`, `wasted`, `events` for the sources that recovered something), `timeline`
(recovered per second per pool, the same window as `timeline`) and `takenTimeline` (damage taken per second, the same
window). Recovery only counts inside a running encounter: regeneration while idle does not start or extend one.

The client sends `CombatCommand` (`reset`, `export`, `test30` or `test60`) and the server sends `CombatMeterCommand`
(`toggle`, `show`, `hide`).

## Settings (`settings.json`)

- `idleSeconds` (integer, 1 to 60, default 4): seconds without damage that end an encounter.
- `includeReflected` (default false): count reflected hits.

The meter's show and lock state is a client setting (saved in the LECE user settings), not a server setting.

## Versions

Version 2.3.3: `/dps export` writes to `data/mods/combat-stats/exports/` instead of the mod's own folder.
Version 2.2.0: adds the Recovery tab (per pool sources, wasted share, sustain graph) and the meter's `Healed` figure.
Version 2.1.0: adds the Taken tab and the meter's `Taken` line. Attacker skills are not listed yet: the server events do
not carry the monster attack's skill name.
LocalExile 0.9.1-beta. Version 2.0.0: renamed from DPS Tracker (`dps-tracker`). Adds fixed-length tests
(`/dps test`), the hit inspector, damage over time per ailment, the Path of Building comparison and the Dealt, Taken
and Recovery tab bar. Version 1.1.0 added the meter window, the fuller DPS tab, the `source` breakdown with main type
and the timeline.
