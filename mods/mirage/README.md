# Mirage

The Mirage league of Path of Exile 3.28 (Faridun), with the encounter flow of 3.30, as content for every league and
Standard. Later, the Mirage clusters of the 3.30 Atlas passive tree, once LocalExile-ClientExtender lets mods add Atlas
nodes.

**Status:** first playable version. Needs LocalExile with the instance copy, loading screen and instance hold
hand-overs (`PendingTransfer.CopyOf`, `PendingTransfer.LoadingScreen` and `PendingTransfer.HoldsPrevious`).

## The encounter

- **A captive djinn in maps.** Each map rolls a captive djinn at the game's chance (3.30's own table: 5% in the
  Atlas's maps, 8% in older and tierless maps, 3% in Ruthless, none in unique maps; maps only, not the campaign, not
  maps with "no extra content"). She is held by two Rotheld Wardens with a pack of Faridun soldiers around them.
- **Varashta and her Wishes.** Kill the wardens and Varashta, the Winter Sekhema, emerges next to the captive. Her
  dialogue opens the client's own wish window with three wishes. The choice belongs to the map: one wish per map by
  default. With more wishes (the `wish_rounds` setting, or a map stat below) a new window of other wishes opens after
  each choice, and the Mirage has every wish chosen.
- **The Mirage of the map.** After the wish a Djinn portal opens below the captive. It leads to a Mirage of the same
  map: the same layout, the mirage look and loading screen, the minimap revealed, the map's modifiers plus the wish.
  You arrive where the captive stood in the map. The party shares one Mirage per map.
- **The Mirage's border.** As in 3.30, only part of the map is the Mirage: a golden border closes off the rest, around
  the walkable terrain nearest the arrival up to about a third of the map's walkable cells (not a fixed radius, so
  narrow layouts do not swallow the whole map). The chain, anomalies and wishes are placed inside that region; league
  encounters inside it are copied, those outside stay behind the border. The Mirage holds no way into another area
  (Vaal side areas, trials and other doors refuse); the way back, towns, hideouts and resurrecting still work.
- **Empowered Mirage maps.** The Astral-touched map boss duplicated in a Mirage has a chance (2% by default per map it
  drops) to drop a map with the 3.28 enchantment "Area contains an Empowered Mirage which covers the entire Map". Such a
  map always holds the captive djinn, and its Mirage has no border: the whole map is the Mirage, with the chain and the
  anomalies anywhere in it. Only those Mirage map bosses can drop it (not campaign or ordinary map monsters, chests or
  an already-Empowered Mirage). Unique maps and maps with an implicit or an enchantment of their own (guardian, Vaal
  Temple, blighted and the like) do not get it.
- **The Astral Chain.** The Mirage holds an Astral Chain held by beams from three anchors, each guarded by an Astral
  Warden. Each warden's death lets its beam go; kill the three and the chain shatters ("MIRAGE COMPLETE"); a Bronze,
  Silver or Golden Djinn's Cache of random items appears where it stood. Back in the map, Varashta tells you the chain
  is broken ("The Astral Chain is broken.") when you come to her.
- **Zarokh's anomalies.** Each Mirage holds 14 of Zarokh's anomalies. One wakes when you come near: it bursts into a
  pack of Zarokh's monsters (Zarokh speaks at the first) and may leave a Bronze, Silver or Golden Djinn's Cache
  (currency, jewellery, weapons, armour or miscellaneous items).
- **The shockwave.** Your first step in a Mirage sends out a shockwave that stuns the monsters near you and pushes
  them back.
- **Afarud.** Each Mirage holds four packs of Afarud soldiers (Shieldbearers and Bladedancers). Afarud monsters can drop
  the Afarud uniques (Khatal's Weeping, Saresh's Darkness, The Bane of Hope, The Desecrated Chalice). Zarokh's monsters
  and the Astral Wardens can drop the Restored Maraketh uniques (Khatal's Geyser, Solerai's Radiance, The Flame of Hope,
  The Sacred Chalice) in a Mirage. The chances are estimates.
- **Ridan, Afarud Commander.** At area level 81 and above (tier 14 maps), Ridan and his guard roam 5% of the maps with a
  captive djinn: half the time the map itself, half the time its Mirage. The Wish for Rust also brings him to the broken
  chain. He always drops The Black Barya and has a chance (an estimate: 50%) to drop Fleshrender or, in a Mirage only,
  Skysunder. Both drop from no other monster.
- **Djinn coins.** In a Mirage, the monsters of Zarokh's anomalies can drop the coin of each chosen wish's djinn: a Coin
  of Power (Ruzhan), of Knowledge (Navira) or of Skill (Kelari). A coin corrupts a level 20 skill gem and imbues it with
  a random Strength, Intelligence or Dexterity support that can support it (not the hybrid supports such as Flamewood or
  Prismatic Burst). Any monster of a Mirage can drop a Coin of Restoration, which turns an Afarud unique into its
  Restored Maraketh form; a Beyond demon there can drop a Coin of Desecration, which turns a Restored Maraketh unique
  into its Afarud form, corrupted, with a corrupted implicit added. Both keep the item's sockets, links, quality and
  quality type, item level, enchantments, influences, split state, Memory Strands, Intangibility, identified state, skin
  transfer, note and content data, and roll the rest anew; a foil's style is not kept. A Foulborn item stays Foulborn,
  with up to as many Foulborn modifiers of the new unique (fewer when it has fewer). Corrupted and Vestigial targets are
  refused. The game published no drop rates: the settings' defaults are estimates. LocalExile applies the imbued support
  to the gem and to the other skills linked to it, as in 3.28.
- **The Mirage's league encounters.** The Mirage carries 3.30's Faridun area stats. With the LocalExile change that
  acts on them (LocalExile#2440), LocalExile applies them: two packs of Afarud guard each strongbox ("Guarded by 2
  packs of Afarud Monsters" on a magic or rare one), a strongbox may be an Opalescent Strongbox (jewels), a shrine may
  be an Afarud Shrine, and the map's boss is Astral-touched: it casts a ring nova and slowing astral mines. Without that
  LocalExile change those plays as in an ordinary map. The other league changes from that same LocalExile change are:
  - Essence: an essence monster may also hold an Essence of Desolation.
  - Abyss: no Abyssal Depths.
  - Beyond: a demon portal may bring one more demon.
  - Ritual: a favour may be an Astral Lich, Conjuror of Rot or Adherent of Zarokh corpse.
  - Tormented spirits: a spirit may be the Tormented Deserter.
  - Blight: one lane is the Afarud lane, with its own chest (oils and a Cord Belt).
  - Delirium: the mirror stands by the Mirage's entrance, and the fog has more spawners of Astral monsters.
  - Breach: Vruun is Astral-touched.
  - Harvest: the Sacred Grove is rerolled (other crops and monsters than the map's).
  - Legion (the Afarud faction), the Rogue Exiles of the Afarud, Expedition, Ultimatum and the rest of
    3.30's Mirage modifiers already act in LocalExile.
- **The way back** is a portal labelled with the map's name, where the Djinn portal stands in the map. The HUD's
  "Return to Mirage Portal" skill (F7) takes you back to the entrance from anywhere in the Mirage. The server binds it to
  the first free skill-bar slot from slot 3 onward; if slots 3–12 are all bound to other skills, the HUD button cannot
  be added, and the way back portal still works. Portal scrolls do not open in a Mirage. The map stays open while its
  Mirage does, however long you stay in the Mirage.
- **Again.** The Djinn portal stays open. A Mirage whose instance closed is made again; once its chain was broken, it
  has the map's monsters but no chain, anomalies or caches.

### Wishes

| Wish | Effect in the Mirage |
|---|---|
| Foes | Rare monsters have 2 additional modifiers |
| Troves | Contains a unique strongbox (and one strongbox more, so a map that rolled none has it) |
| Wealth | 100% more currency drop chance |
| Foreknowledge | 100% more divination card drop chance |
| Scarabs | 80% more scarab drop chance |
| Hordes | 20% increased pack size |
| Gold | 80% increased gold found |
| Meddling | 12 more of Zarokh's anomalies |
| Knowledge | 50% increased experience gain |
| Souls | Players consume the souls of nearby monsters |
| Jewels | A Bronze, Silver or Golden Jewel Cache where the chain stood, once it breaks (instead of its Djinn's Cache) |
| Fishes | A Fishing Rod in a cache at the broken chain |
| Rebirth | Monsters have a 20% chance to rise again once where they died |
| Glittering | Skill and support gems drop with random quality (1–20%) |
| Horizons | 100% more map drop chance |
| Treasures | 80% increased item rarity |
| Titans | 1 or 3 additional packs of Atlas bosses (two in each); two cards, the second one rarer |
| Craftsmanship | A body armour with five linked sockets in a cache at the broken chain |
| Risk | 12 additional packs of the Atlas's hardest monsters (at least magic) |
| Prosperity | A fountain of wealth: click it for gold, and the volatiles it wakes |
| Uncertainty | The effects of 10 random scarabs |
| Hindrance | Monsters are chilled and hindered |
| Pursuit | Monsters have a 4% chance to release an Opulent Volatile on death: it flees, and turns into gold when you touch it |
| Oases | Patches of Oasis ground that regenerate 10% of life and mana per second |
| Rust | Ridan and his guard come to the broken chain (area level 81 and above); Ridan drops a Black Barya |
| Providence | The Nameless Seer comes to the broken chain and gives one unique from a selection of 8-13 ("Choose Gift") |
| Reflection | The Reflecting Mist comes to the broken chain: it reflects a rare ring or amulet, and you keep one of the pair |
| Godhood | Echoing and Divine shrine buffs while in the Mirage |
| Power | Your kills explode for 10% of the monster's life as a random element |
| Momentum | Onslaught and Adrenaline while in the Mirage |
| Elements | Blessing of the Storm while in the Mirage |
| Wisps | Wildwood wisps (as the scarab) |
| Croaks | 5 additional packs of toads |
| Glyphs | Scrolls of Wisdom and Portal drop as other currency |
| Trinkets | Rings, amulets and belts drop as jewels |
| Terror | A pinnacle boss (Shaper, Elder, Venarius, Sirus or the Incarnation of Dread) comes to the broken chain (area level 81 and above); it has a 10% chance (an estimate) to drop a unique of its own |
| Eminence | A unique jewel in a cache at the broken chain |
| Avarice, Betrayal, Phantoms | Allflame packs (gold, betrayal, cleansed) |
| Fortune, Skittering, Augury | A cache of currency, of scarabs, of Stacked Decks at the broken chain |
| Distant Horizons, Strange Horizons | A cache of maps, of a unique map at the broken chain |
| Flame, Tides, Sands | A Coin of Power, of Knowledge, of Skill in a cache at the broken chain |

Each wish belongs to a djinn (Kelari, Navira or Ruzhan), whose sigil adds to the Mirage: Kelari's gives Zarokh's
monsters 500% increased gold, Navira's makes them at least magic, Ruzhan's doubles the anomalies. Every Mirage also has
3.30's fixed Mirage modifiers.

The numbers are the wishes' 3.28 values where known (some are estimates: Wisps, Croaks, the Allflame packs, how often
Titans has 3 packs, Uncertainty, the Seer's offer count of 8-13 observed in retail clips, and the Empowered Mirage map
chance). The Ruthless and hard-mode wishes and the campaign ones are not offered, except Craftsmanship, the only
campaign card that belongs to a djinn. A Mirage with the Wish for Reflection loads the Lake of Kalandra's ruleset
beside its own, as the Mist's window lives in it. The wish caches come in an inner ring around the broken chain.
Wishes that act through the map's modifiers (Wealth, Foreknowledge, Scarabs, Gold, Treasures, and the modifier-based
wishes such as Foes, Hordes, Knowledge, Souls, Power and Troves) need a map opened in the Map Device (a map entered by a
dev teleport has no map run); Horizons is also applied by the mod itself and works there too.

## Not yet

- The Mirage clusters of the Atlas passive tree (needs Atlas node support in LocalExile-ClientExtender).
- Some of 3.30's league changes in a Mirage: the Ritual favour multiplier for altars left outside, Delirium's hybrid
  cluster jewels, Ultimatum's Dextral and Sinistral Catalysts, and the Sentinels and Beyond evocators by the entrance.
  League encounters outside the border stay where the map put them, closed off.
- The Ruthless and hard-mode wishes and the other campaign wishes.
- Ridan's own fight (his skills are the 3.29 client's). The Astral-touched boss's spells are LocalExile's estimate of
  3.30's (their radius, timing and damage).
- The wish window has three places, so more than three cards are not offered.

## Chat commands

None.

## Settings

| Setting | Default | Effect | Map stat that adds to it |
|---|---|---|---|
| `mirage_chance` | -1 (the game's: 5% / 8% / 3% Ruthless) | Chance for a map to hold a captive djinn; 0 to 100 sets it for every map | `map_mirage_chance_+%` (increased) |
| `wish_rounds` | 1 | Wishes Varashta grants, one window each (5 at most) | `map_mirage_additional_wishes` |
| `wish_choices` | 3 | Cards in each wish window (3 at most) | `map_mirage_additional_wish_choices` |
| `wish_effect` | 0% | Increased effect of the wishes' percentages | `map_mirage_wish_effect_+%` |
| `zarokh_anomalies` | 14 | Zarokh's anomalies in each Mirage (Meddling adds 12) | `map_mirage_astral_anomalies_+%` (increased, 40 at most) |
| `anomaly_rarity` | normal | Least rarity of the anomalies' monsters (normal, magic, rare) | `map_mirage_astral_anomaly_monsters_are_at_least_magic`, `..._at_least_rare` |
| `cache_chance` | 50% | Chance for each anomaly to leave a Djinn's Cache | `map_mirage_djinn_cache_chance_+%` (increased) |
| `chain_caches` | 1 | Djinn's Caches for breaking the Astral Chain (5 at most) | `map_mirage_additional_chain_caches` |
| `afarud_packs` | 4 | Packs of Afarud soldiers in each Mirage (12 at most) | — |
| `ridan_chance` | 5% | Chance for Ridan and his guard to roam a map with a captive djinn, or its Mirage (area level 81 and above) | — |
| `wish_offer` | (empty) | Testing: the wishes each window offers, by name (the first ones not chosen yet) | — |
| `empowered_chance` | 2% | Chance for each map dropped by an Astral-touched Mirage map boss to be an Empowered Mirage map | — (the map then has `map_is_overrun_by_faridun`, which makes `mirage_chance` 100%) |
| `coin_chance` | 500 per 100,000 kills | Chance for an anomaly's monster to drop the coin of each chosen wish's djinn | — |
| `restoration_chance` | 25 per 100,000 kills | Chance for a Mirage's monster to drop a Coin of Restoration | — |
| `desecration_chance` | 200 per 100,000 kills | Chance for a Beyond demon in a Mirage to drop a Coin of Desecration (25 times that for a Beyond boss) | — |

The map stats are read from the map's own stats, so an Atlas passive tree, a map modifier or another mod that puts them
on a map changes the Mirage there with nothing to change in this mod. `map_mirage_chance_+%` is 3.30's Atlas stat; the
others are this mod's names. The 3.29 client has none of them: they are server-only stats until a client table adds
them.

## Works with

LocalExile 0.10.0-beta (needs `GemSources.ImbuedSupports` and linked imbued-support resolution from LocalExile#2546,
in addition to the instance copy/hold hand-overs and Faridun area stats from LocalExile#2440). Path of Exile 3.29.3c and
3.29.3d. The 3.29 client already has Faridun's objects, monsters, chests and wish window. Ordinary Mirage encounters
work without the optional client component.

**The Black Barya.** Enable Mirage's LECE client component in Waypoint and restart the game. In Standard, the
Atlas node for The Black Barya should appear next to Iceberg once that part of the Atlas is visible. Select the
node and place one Black Barya in its single slot. The data patch removes entry 1 from the `FaridunBoss` node's
`QuestStates` list. It leaves the Atlas connections, exploration progress and map device recipe unchanged.

**Empowered Mirage maps and the optional client plugin.** The 3.29 client's map-device validator refuses a map with the
`MapEnchantmentFaridunOverrun` enchantment unless the current area's league category is Mirage (58). Every league's own
category is kept (Allflame plays its areas in 59, which its Deepwater world-panel pin needs), so opening an Empowered
Mirage map in another league needs the optional **LECE 1.8+ client half** (`mirage.Client.dll`, built from `Client/`).
The plugin hooks the enchantment check only during map device validation. It
leaves tooltips and the normal map checks unchanged. The Mirage covers the whole map when it opens.
