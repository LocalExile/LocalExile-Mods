# Target Dummy

A target dummy for consistent damage testing. `/dummy` spawns the game's Target Dummy (`Metadata/Monsters/Dummy/Dummy`)
a few cells in front of you, with fixed defences from a profile. It does not move or attack, and by default it cannot die.

## Chat commands

| Command | What it does |
|---|---|
| `/dummy [profile] [immortal\|mortal] [count]` | Spawns a dummy, or a pack of `count` (1 to 20) in rings 4 cells apart, for area, chain and pierce tests. Default: profile `plain`, immortal, one. |
| `/dummy list` | Prints every profile with its level, rarity, defences and life. |
| `/dummy info [verbose]` | Prints your latest dummy: its defences, and the hits, damage-over-time ticks and life it took. `verbose` adds the precision check below. |
| `/dummy reset` | Zeroes the counters of your dummies, for a new measurement. |
| `/dummy clear` | Removes your dummies, and any target dummy left standing in your area by an earlier session. |

A player has at most `maxDummies` (setting, default 20) dummies at once.

## Profiles (settings)

Profiles are the `profiles` setting in `settings.json`. Each one has:

- `level`, `rarity` (normal, magic, rare or unique)
- `life`: fixed maximum life; `0` keeps the game's life for the level
- `fireResistance`, `coldResistance`, `lightningResistance`, `chaosResistance` (%), `armour`, `evasion`
- `damageTakenPct`: final damage taken, `+` increased, `-` reduced
- `copyFrom`: a `MonsterVarieties` id. When set, the resistances, armour, evasion and (when `life` is 0) life are taken from
  that monster's game data at the profile's level, instead of the typed values. Rarity and the rest stay as typed.

Shipped profiles: `plain` (level 1, no defences) and Path of Building's three boss enemies, so a measured DPS compares
with Path of Building's for the same enemy (its Configuration tab, "Is the enemy a Boss?"):

| Profile | Path of Building | Level | Elemental / chaos resistance | Armour | Evasion | Other |
|---|---|---|---|---|---|---|
| `boss` | Standard Boss | 83 | 40% / 25% | 38296 | 7860 | |
| `pinnacle` | Guardian/Pinnacle Boss | 84 | 50% / 30% | 61989 | 10143 | |
| `uber` | Uber Pinnacle Boss | 85 | 50% / 30% | 55739 | 9778 | 70% less damage taken |

All three are unique rarity. Path of Building's larger boss ailment threshold is not applied.

## Precision check

Each dummy tracks, from `GameEvents.MonsterHitDealt` and `MonsterDamageOverTime`:

- the sum of reported `Damage` and of reported `LifeLost + ShieldLost`;
- the life it actually lost, from sampling its life at every hit and tick (drops add to the loss, rises count as heals).
  The immortal restore is counted separately as restored life, not as a heal.

`Unreported damage` is the actual life lost minus the reported `LifeLost + ShieldLost`. Life that drops between two
samples with no event in between is only seen at the next event.

## Notes

- Your dummies are removed when you leave the area or the game, and all dummies when the mod is reloaded or
  disabled.
- The dummy is held in place with the script-held state (as the bestiary net does) and is not aggroed. Hits do not
  release it.
- Immortal: the dummy cannot die (no hit, damage over time or cull takes it below 1 life), and its life is restored to
  full whenever it falls below 50%. Needs a LocalExile with `SpawnedMonster.CannotDie` and `Game.DespawnMonster`.
