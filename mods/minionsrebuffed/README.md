# Minions Rebuffed

> **Compatibility:** LocalExile `0.7.2-beta`+ (uses `GameEvents.GemLevelStats`, `CorpseRaisable`, `SpellRepeatCount`, and `OwnedKillCountsAsYours`)

Reverts major historic Path of Exile Spectre and Minion nerfs, lets minion kills count as your own kills for on-kill effects, and lets you raise **any monster corpse in the game** (including unique monsters and bosses) as a Spectre.

---

## Features

- **Raise Any Corpse as a Spectre:** Removes un-raisable corpse restrictions, with separate toggles for unique monsters and map/Atlas/pinnacle bosses.
- **Pre-3.19 Spectre Levels:** Gem level 20 raises level 76 Spectres (instead of 70), level 25 raises level 83 (instead of 78), plus configurable bonus levels up to 100.
- **Pre-3.19 Minion Damage & Life:** Restores the ~20% damage and life lost in 3.19 (`+25% more` default, excluding AG/AW/BAMA which weren't nerfed).
- **Pre-3.15 Minion Damage Support:** Restores 25–49% more damage scaling and removes the `25% less Maximum Life` penalty on Minion Damage / Awakened Minion Damage Support.
- **Minion Kills Count as Yours:** Kills by your Minions, Totems, Traps, or Mines trigger your on-kill effects, charges on kill, and recovery on kill.

---

## Commands (`/spectre`)

| Command | Description |
| --- | --- |
| `/spectre` | Raise the nearest corpse as a Spectre (ignores Spell Echo by default so it raises exactly one corpse) |
| `/spectre <name>` | Raise the nearest corpse whose name matches `<name>` as a Spectre |

---

## Settings

Every toggle and multiplier is individually configurable in Waypoint's Mods panel (`data/mods/minionsrebuffed.json`): `enabled`, `spectres.oldLevel`, `spectres.extraLevels`, `spectres.maxLevel`, `spectres.moreDamage`, `spectres.moreLife`, `spectres.anyCorpse`, `spectres.uniques`, `spectres.bosses`, `spectres.commandIgnoresSpellEcho`, `minions.oldScaling`, `minions.moreDamage`, `minions.moreLife`, `supports.oldMinionDamage`, `supports.noLifePenalty`, and `kills.minionKillsAreYours`.
