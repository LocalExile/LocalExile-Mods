# Necropolis League

The 3.24 Necropolis league, played as its own league: the Lantern of Arimor before each area, Haunted and Devoted monster
packs, Allflame Embers, Unresolved Anguish corpses, and The Necropolis itself, the league's hub area with Undertaker
Arimor, the 88 graves, the full Morgue and the Necropolis Locker, where buried corpses are crafted into items.

> [!IMPORTANT]
> The mod brings its own league, **Necropolis**, and runs only there (`"leagues": "listed"`). Leagues are read when the
> servers start: after installing, enabling or disabling the mod, **restart the servers**, then create a character in
> the Necropolis league. Its client half (LECE) draws the Lantern, the graveyard and the Morgue; restart the client after
> installing it.

## Features

### The Lantern of Arimor

- **Before each area:** walking through a door into a campaign zone or opening an Atlas map at the Map Device shows the
  Lantern with the area's monster packs and their modifiers. Waypoint travel goes straight in with the default Lantern.
  Each door into a covered area carries a Lantern medallion that previews it.
- **Retail modifiers:** 144 Haunted and 95 Devoted modifiers from the game's own Lantern data (NecropolisPackMods), with
  their tiers (Servant to Imperator, Devoted I to III) and retail wording. Modifiers can be moved between packs.
  Haunted modifiers give their pack's monsters the modifier's stats; Adrenaline and Acceleration Shrine give their buff
  and its visual. Devoted modifiers add currency drops, convert dropped equipment into currency, and turn drops into
  Divination Cards, Scarabs or Maps.
- **Devoted chance** rises with the Unresolved Anguish you collect.
- **Map implicits:** in maps a pack can get 50% more or less pack size, or a modifier one tier higher or lower.
- **Covered areas:** the campaign's zones (acts 1 to 10) and the Atlas maps, not unique maps, the Labyrinth, the
  Menagerie, the Mine or other league areas. Every ordinary pack of a map carries a Haunted modifier.

### Allflame Embers

- 79 Allflame Embers drop from Haunted pack monsters, more often for higher modifier tiers, rare and unique monsters.
  The chase Embers (the 3.24.0b additions and the Flaring ones) are a tenth as common.
- An Ember placed on a Lantern pack replaces it with the Ember's pack: its monsters, pack leaders, bosses and rewards
  (Breach splinters, Abyss jewels, Delve Sulphite, influenced, fractured or socketed items, Divination Cards, Scarabs,
  currency and more). Embers come from the main inventory and the Necropolis Locker.

### Unresolved Anguish and corpses

- Haunted pack monsters can spawn with **Unresolved Anguish** (the retail grey particles), more often for higher tiers.
- When one dies its corpse stays on the ground, labelled with its crafting modifier: **Collect** sends it to your Morgue
  (64 corpses), **Itemise** puts it in a **Filled Coffin**. A Filled Coffin shows its monster and level, and used in The
  Necropolis returns the corpse to the Morgue.
- Corpses carry the retail crafting modifiers (all but the vendor sell-price one, which needs vendor support), among them the twenty "Haunted by" members of the five Eternal
  families.

### The Necropolis and grave crafting

- **The Necropolis** (World panel pin, `/necropolis`, or Undertaker Arimor's "Visit the Necropolis"): the retail hub
  with Undertaker Arimor, the 88 graves, the Necropolis Locker and the Morgue.
- **Grave crafting:** bury corpses in the graves, open the Tome on one, pick the item type and, if you like, the base, and
  Arimor exorcises the corpses connected to it by row and column (his ritual plays, then the items drop). Every retail
  corpse effect applies: more / scarcer modifier tags, Modifier Tier Rating, prefix / suffix weighting, explicit count,
  item level, quality, value rerolls, socket and link rerolls, base defence and implicit rerolls, attribute and base
  rules, special bases (Breach Ring, Stygian Vise, Talismans, Ritual, Ward and experimented bases …), Haunted (exclusive)
  item modifiers, influence, corruption, fracture (several at once past 100%), split, mirrored and extra items, row,
  column and adjacency effects, corpses kept or randomised when buried, and the five family uniques from four members
  of one family.
- **Morgue:** Arimor's "View Necropolis Morgue" lists your corpses: bury, itemise or cremate them.

## Chat commands

- `/necropolis` — travel to The Necropolis.
- `/lantern` — open the Lantern of Arimor in the current area.
- `/morgue` — list the corpses in your Morgue.
- `/graveyard` — show the buried corpses and the craft they make.
- `/bury <corpse> <grave>` and `/exorcise [item type]` — bury and craft from chat.
- `/necro_give [count]` and `/necro_sim <corpse|list|all> [item type] [count]` — developer commands (sample corpses and
  an Ember; grave-craft statistics), only with the `devCommands` setting on.

## Settings

| Setting | Default | What it does |
|---|---|---|
| `corpseDropChance` | 0.3% | Chance for a Haunted monster to have Unresolved Anguish, raised by its tier (Servant +0% … Magistrate +300%). |
| `allflameDropChance` | 0.35% | Chance for a Haunted monster to drop an Allflame Ember (rare ×2, unique ×4), raised by its tier. |
| `devotedModChance` | 18% | Chance for a Lantern pack to roll a Devoted modifier instead of a Haunted one. |
| `maxMorgueCorpses` | 64 | Corpses the Morgue holds (retail 64). |
| `meatsackMoreLifePct` | 500 | More life for the Meatsacks of the Embers of Meatsacks and of Flesh. |
| `devCommands` | off | Enables `/necro_give` and `/necro_sim`. |

Saves (Morgue, graves, Lantern state) are kept per character under `data/mods/necropolis-league/`.

## Compatibility

- LocalExile 0.9.1-beta, clients 3.29.3c and 3.29.3d. The client half needs LECE (SDK 1.6 or later); without it the
  server half still runs and the commands work from chat.
- The league lists the Delve module for the Ember of Sulphite.
- **Do not run it together with the `necropolis` mod (Necropolis Craft & Coffins).** That mod brings Necropolis grave
  crafting to every league through its own Morgue window; this one is the Necropolis league, with the Necropolis area,
  the retail Morgue and the whole league mechanic. Both handle Undertaker Arimor, the Necropolis Locker and Filled
  Coffins, so with both on in the Necropolis league its coffin drops and auto-collect take this league's coffins. When
  both are on, this mod says so in chat once per login: turn `necropolis` off while playing the Necropolis league.
