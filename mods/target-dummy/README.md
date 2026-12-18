# Target Dummy

A target dummy for consistent damage testing. `/dummy` spawns the game's Target Dummy (`Metadata/Monsters/Dummy/Dummy`)
a few cells in front of you, with fixed defences from a profile. It does not move or attack, and by default it cannot die.

## Chat commands

| Command | What it does |
|---|---|
| `/dummy [profile] [immortal\|mortal]` | Spawns a dummy. Default: profile `plain`, immortal. |
| `/dummy list` | Prints every profile with its level, rarity, defences and life. |
| `/dummy info` | Prints your latest dummy: its applied defences, what the damage events reported, the life it actually lost, and the unreported damage. |
| `/dummy clear` | Takes your dummies out of play. Their bodies stay until the game clears them. |

## Profiles (settings)

Profiles are the `profiles` setting in `settings.json`. Each one has:

- `level`, `rarity` (normal, magic, rare or unique)
- `life`: fixed maximum life; `0` keeps the game's life for the level
- `fireResistance`, `coldResistance`, `lightningResistance`, `chaosResistance` (%), `armour`, `evasion`
- `damageTakenPct`: final damage taken, `+` increased, `-` reduced
- `copyFrom`: a `MonsterVarieties` id. When set, the resistances, armour, evasion and (when `life` is 0) life are taken from
  that monster's game data at the profile's level, instead of the typed values. Rarity and the rest stay as typed.

Shipped profiles:

- `plain`: level 1, all defences 0.
- `mapboss`: level 83, unique. Its defences are the dummy's own (`copyFrom` the dummy), with the unique rarity's mods on top.
- `shaper`, `elder`, `maven`, `exarch`: level 83, normal rarity, copying The Shaper, The Elder, The Maven and The Searing
  Exarch (`TheShaperBoss`, `TheElder/TheElder`, `MavenBoss/TheMaven`, `AtlasInvaders/CleansingMonsters/CleansingBoss`).
  Their mechanics and mods are not copied, only the numbers.

## Precision check

Each dummy tracks, from `GameEvents.MonsterHitDealt` and `MonsterDamageOverTime`:

- the sum of reported `Damage` and of reported `LifeLost + ShieldLost`;
- the life it actually lost, from sampling its life at every hit and tick (drops add to the loss, rises count as heals).
  The immortal restore is counted separately as restored life, not as a heal.

`Unreported damage` is the actual life lost minus the reported `LifeLost + ShieldLost`. Life that drops between two
samples with no event in between is only seen at the next event.

## Notes

- The dummy is held in place with the script-held state (as the bestiary net does) and is not aggroed. Hits do not
  release it.
- Immortal restores life to full whenever it falls below 50%. A single hit that takes it from 50% or more straight to 0
  still kills it, because the game marks it dead before the hit event fires.
