# DPS Meter

A WoW-style damage meter for LocalExile, by **Friitche**.

A small window in the HUD counts, live, the damage you deal by skill, the damage you take by type and the life you
recover by source, for the current fight (**Actual**) or for every fight since the last reset (**Total**).

## Features

- **Damage done:** one line per skill, its bar in the colour of its gem, with its damage and its DPS. Damage over time
  (Ignite, Bleeding, Poison, grounds, auras, thorns, ...) has lines of its own. Click a skill for its sheet: damage and
  DPS, average hit, biggest hit, critical hits, hits, casts, then its Physical / Elemental / Chaos share.
- **Damage taken:** the total, and by type (Physical, Fire, Cold, Lightning, Chaos), with the part your defences
  mitigated shown darker after each bar, as in a death recap.
- **Healing:** Regeneration, Leech, Instant leech, Life on hit, Life on kill, Life flask, Recoup, with their share,
  count and average.
- **Actual / Total:** two buttons under the title. A fight ends after 3 seconds without damage dealt or taken; the next
  one starts again from zero in Actual. Total keeps everything until **Reset**.
- **The window:** drag its title to move it, its bottom-right corner to resize it. Left click opens a line, right click
  goes back. Where it is, its size, its view and its options are kept between games.
- **Options** (the **Opt** button): row height, text size, header height, and for the buttons their height, their text
  size and their text.
- **Off means off:** the X closes the window and the server removes the meter's combat hooks, so nothing is counted or
  computed until `/dps` opens it again.

## Chat commands

| Command | Description |
|---|---|
| `/dps` | Opens the meter and starts counting (in chat without the LECE client) |
| `/dps reset` | Clears this fight and the total |
| `/dps off` | Turns the meter off |

## Requirements

- **LocalExile:** needs `Game.PlayerDamageDealtEvent`, `Game.PlayerHealedEvent` and `Game.PlayerSkillInfo`, added in
  [LocalExile/LocalExile#1883](https://github.com/LocalExile/LocalExile/pull/1883). Until that change is in a release, the
  meter works on a LocalExile checkout that has it.
- **LECE (optional):** client SDK `>= 1.2.3 < 2.0.0` on 3.29.3c / 3.29.3d for the window. Without it, `/dps` prints the
  current fight in chat.

The client keeps its window settings in `%LOCALAPPDATA%\LocalExile\dpsmeter.txt`.
