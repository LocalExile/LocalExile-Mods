# GM Commands Plus

Extra development chat commands beside [GM Commands](../gm-commands/README.md). It is a mod of its own, so updating GM
Commands never touches it. It works in every league and lists `Game`, `Atlas` (for `/quest_all`) and `Portals` (for `/portal`) in `depends`: it
reloads whenever one of them does.

| Command | What it does |
|---|---|
| `/quest_all [kill\|alira\|oak\|kraityn] [campaign]` | Completes every story and side quest of Acts 1-10 and the epilogue, the league NPCs' and the endgame's quests, completes the Atlas and hands out the Voidstones, and activates every waypoint. Saved. |
| `/item_all [tab] [count]` | Fills the personal stash's special tabs (or only the one named) with every item the server can create. Missing tabs are added first. |
| `/item_all map [unique\|corrupt\|rare\|normal] [quality] [count] [clear]` | The Map tab alone: by default every page full of each base's best corrupted map and of each unique map; or only one of those parts, rare or plain maps. |
| `/kingsmarch_all [amount]` | Raises every Kingsmarch resource (ore to mine, mined ore, smelted bars, crops, Thaumaturgic Dust) to `amount` (default 1,000,000). Saved. |
| `/imbue <support \| none \| list [text]>` | Imbues a support into the skill gem on the cursor, or takes it out; `list` names the supports that can be imbued. |
| `/portal` | Opens a town portal where you stand, as a Portal Scroll does, without needing or spending a scroll. |
| `/item_fill <item> [count] [plain]` | A new Quad tab full of one item (a map base's best corrupted maps, full stacks, or copies). The tab removes itself once emptied. |
| `/discard [all] [confirm]` | Deletes every item in the main inventory (`all`: the expanded inventory too), keeping Portal Scrolls, Scrolls of Wisdom and quest items. |
| `/stash_remove <tab name \| #number \| list> [confirm]` | Removes a personal stash tab with everything in it. Two tabs of one name are listed, never guessed between. |

## /quest_all

Sets the quest flags each quest's "Quest Complete" state needs (the client's `QuestStates`, Order 0), plus the area gates
those flags stand for, as GM Commands' `/quest_preset` does for one act. Everything that follows from the flags follows on
its own: the passive, refund and ascendancy points of the quest books, the bandit's reward, Kitava's resistance penalties.

- **Bandits.** `kill` (default) kills all three lords for Eramir's reward; `alira`, `oak` or `kraityn` helps that lord. Only
  the chosen allegiance's flags are set, even where another quest's completion names a lord's reward. Flags of another
  choice left by an earlier run (`alira`, then `kill`) are cleared first.
- **The endgame:** `EndGameAvailable` too (Kitava's last heart, on no quest's completion row), without which the client
  refuses to open an Atlas map.
- **League and endgame quests:** then the league NPCs' quests (Strange Growths, which unlocks anointing; Einhar's, Niko's,
  Alva's, Kingsmarch's and the rest, which open their league areas), the hideout's and the endgame's (the Atlas, the Maven,
  the Elder, the Searing Exarch, the Eater of Worlds). Most of them complete with league quest flags, which the account
  keeps for every character of the league. `campaign` leaves all of these out.
- **World panel league pins** (also left out by `campaign`): the flags each league location's pin on the World panel
  shows with (SpecialMapPins): the Mine Encampment, the Forbidden Sanctum, the Rogue Harbour, the Monastery of the
  Keepers, Deepwater and the others besides the Menagerie and Kingsmarch. A pin of another league's category may still
  stay hidden in this league.
- **Hideout NPCs** (also left out by `campaign`): every NPC the server places in a hideout is invited (the league
  stash's "Invite to Hideout" list) and given its league flag: Niko, Kirac, Lilly, Einhar, Faustus, Eagon, Alva, Jun,
  Tujen, Gwennen, Rog, Dannig, Sister Cassia, Tane, the Necropolis keeper, the Kingsmarch mayor and Ailith (Helena is
  always there). Re-enter the hideout to see them. NPCs the server does not place in a hideout yet do not come.
- **The Atlas** (also left out by `campaign`): every map completed with its bonus, through the Atlas module's own
  `/atlas_complete all`, which also gives their Atlas passive points. The Voidstones neither socketed nor held anywhere
  (any inventory, equipped or the stash) go into the inventory: open the Atlas and click each one to socket it (the Atlas module sets their flags, as for a dropped one).
- **Map device** (also left out by `campaign`): the Atlas, the map device and Kirac unlocked, and the 5th and 6th slots, the last two scarab slots below the map,
  which stay red until their league flags are saved for the account. Re-enter the hideout (or relog) to see them unlocked.
- **Left out:** the Trials of Ascendancy (use GM Commands' `/trials on`), the Labyrinth, the masters' missions and the
  Heist contracts.
- Waypoints already active stay; every waypoint area is added and every World panel pin is visited.
- Re-enter the area or relog to see NPCs and the quest log catch up.

## /kingsmarch_all

Raises each of the 21 resources of the character's Kingsmarch (the account's village in its league) to `amount` (default
1,000,000, at most 100,000,000): ore to mine and mined ore of the five ores, the five smelted bars, the five crops and
Thaumaturgic Dust. A resource already higher keeps its amount; the treasury gold is not touched. Saved, and the village
panel updates at once.

## /item_all

`tab` is one of `currency`, `fragment`, `essence`, `divination`, `delve`, `blight`, `delirium`, `ultimatum`, `flask`, `gem`,
`unique`, `map`, `breach` (also `div`, `frag`, `gems`, `maps`, …); without it every tab is filled. The same fillers as GM Commands'
`/item_tab`:

- Currency, Fragment, Essence, Divination, Delve, Blight, Delirium and Ultimatum: without `count`, each item type's slot in
  the first tab of that type is filled as far as it holds. With `count` (at most 100000), that many **more** of each item
  type: what its slot cannot hold goes into the same slot of the next tab of that type, and when there is none the command
  adds one right after the last, named with a number ("Currency 2", "Currency 3", …). At most 5 new tabs per type a run;
  what is left over is reported. New tabs show their items after a relog. `/item_all currency 20000`.
- Blight: besides its slots, the map row (60 cells) full of tier-16 maps, Blight-ravaged and Blighted in turn, as the
  Blight module makes them; a map of a lower tier there is replaced.
- Ultimatum: besides its slots, the trial grid (12 x 5) full of Inscribed Ultimatums, the Ultimatum module's rewards at
  area level 83.
- Breach: every one of the tab's 24 Wombgift pages (six of each kind) full of its Wombgift, as the Breach module makes
  them, at item level 84 (with `count`, until the tab holds that many of each). Without a Breach tab the command says
  so: add one with GM Commands' `/stash_add breach` and restart first. Relog to see the pages.
- Delirium: besides its slots, the map row (60 cells) full of delirious tier-16 maps: the best corrupted maps (below) with
  five Delirium Orbs of different rewards applied, as the Delirium module applies them (100% delirious).
- Essence: besides its slots, the four spare cells under the essences each a full stack (5,000) of Essence of Hysteria,
  Insanity, Horror and Delirium.
- Fragment: besides its slots, the Eldritch page (72 cells) half Incandescent Invitations (the Searing Exarch) and half
  Screaming Invitations (the Eater of Worlds); any other item there is replaced.
- The Delirium map row, the Eldritch page and the Beyond Scarab of Corruption slot need LocalExile 0.9.0-beta, whose
  StashRules has them (0.8.0-beta knew neither the row nor the page, and gave the Haemophilia and Corruption scarabs,
  which the client's layout names crosswise, one slot).
- Flask: one of each flask and tincture base and unique flask, then the tab (the client's 250 x 4 grid) full: more copies
  of the flasks there, spread evenly.
- Gem: one of each gem variant, transfigured and Vaal included. A Gem tab is the client's 250 x 2 grid (500 gems) and
  there are over a thousand variants, so the rest go into further Gem tabs ("Gem 2", "Gem 3", at most 4 Gem tabs) that
  the command adds right after the last Gem tab. A gem already in any Gem tab is not added again. Then all four Gem tabs
  are filled: more copies of the variants, spread evenly over the tabs (about two of each). New Gem tabs show their gems
  after a relog.
- Unique: one of each unique in the collection tab. The Sanctum relics (Curio of …, The Original Scripture, …) are
  listed as unavailable: the server cannot create them. A Unique tab added by the command loads its pages only after
  LocalExile restarts: restart, then run `/item_all` again.
- Map: each unique map's own page full of it (`count` of each with a count), then each map base the Map tab has pages
  for (the 16 tier bases, Nightmare, Vaal Temple, Valdo and Shaper Guardian maps) at its best, corrupted (see below), on
  the base's own six pages (the page the game puts a map dropped on the tab into). Without `count` every page of every
  base is filled; with it, until the tab holds `count` maps of each base (`/item_all map 3`). The four conquerors' maps
  (Baran, Veritania, Al-Hezmin, Drox) and the four elder guardians' (Enslaver, Eradicator, Constrictor, Purifier) fill
  their own pages the same way: a tier-16 map with the guardian's implicit, as the server drops them. Relog to see them.

### /item_all map unique, corrupt, rare and normal

- `unique`: only the unique maps: the catalogue's (with their own mods; The Beachhead on each of its three bases) and the
  named maps it does not list. The Map tab has pages for 23 of them; the others (the Replicas, The Beachhead, Infused
  Beachhead, The Tower of Ordeals, The Perandus Manor, Untainted Paradise) go into the first normal, premium or quad tab
  with room, one of each (`count` with a count), unless it is in such a tab already.
- `corrupt`: only the best maps, as a plain `/item_all` makes them: every page full, or until the tab holds `count` of
  each base. Each is rare, identified, item level 84 and corrupted, with four prefixes and four suffixes and the
  corruption implicit that adds the most (in practice 20% more effect of all the affixes). The game never gives eight
  affixes and a corruption implicit together, nor eight on a Nightmare or Valdo Map: these are development maps, not
  drops. The maps of a base are up to 12 different sets of affixes in turn, the best and others within about 8% of its
  score (below), so the pages do not show one map over and over.
- The affixes are the set that gives the most together, or one close to it. A map's loot grows with quantity times pack size (more
  monsters, each dropping more), so the set is scored as a product, the sum of each kind's weight times ln(1 + its
  total): quantity and pack size 1, the tier-17 currency, scarab and map chances ½, rarity 0.3, more magic or rare packs
  0.2, experience 0.1. That spreads the affixes over the kinds instead of stacking one (a tier-17 set comes to about
  146% quantity, 82% pack size, 167% rarity, 144% more currency, 136% more scarabs and 96% more maps). Each affix is at
  the top of its range; no two share a mod family.
- `rare`: the same with six affixes, not corrupted.
- `normal`: plain normal maps of each base and the unique maps, as before 1.7.0.
- A tier-16 map and the Nightmare Map also get the Originator's implicit ("Area is Influenced by the Originator's
  Memories"), which opens the tier-17 affixes to the tier-16 map.
- `clear` (any mode, also plain `/item_all map clear`): empties every page of the Map tab first, then fills. The maps that
  were there are deleted for good; the unique maps in other tabs stay. `/item_all map corrupt clear`.
- Quality: 20%, of the kind named: `quantity` (default), `rarity`, `pack`, `currency`, `scarab` or `div`.
  `/item_all map corrupt rarity 5`.
- The mods are chosen for reward, not safety: reflect, no regeneration and the like are taken when they give the most.
  Valdo Maps get ordinary map affixes; their Reliquary reward is not modelled by the server.

A missing tab is added with its plain name (at most 40 visible tabs, or `Game_STASH_TAB_CAP`); re-enter the area or relog
to see it.

A Hardcore character whose death is being recorded is refused by `/quest_all` and `/item_all`.

## /imbue

Imbuing came with the Mirage league (3.28) and left the game with it; an imbued gem keeps its support. This command gives
it back for development: hold a skill gem (not a support) on the cursor and name the support, e.g. `/imbue Lifetap` or
`/imbue power charge on critical`. The exact name comes first (with or without "Support"), then the one name that contains
the text. `/imbue none` takes the support out; `/imbue list charge` names the imbuable supports that contain "charge".

- Only the supports the client lists in `IndexableSupportGems` can be imbued (172 in 3.29.3): many supports cannot.
- The gem shows its imbued support at once. It supports the gem's skill as if linked, at level 1, wherever the gem is
  socketed.
- Needs a LocalExile that saves the imbued support with the gem (the `support_gem_index` item column) and applies it when
  it builds the skill; without that the imbue shows but is lost at the next save and does nothing.

## /portal

Opens a town portal where you stand without a Portal Scroll, through the server's own portal request, so a scroll's rules
hold: from a map it leads to the hideout, anywhere else to the area's town, and it replaces the portal you had. In a town, a
hideout or an area where portals can't be opened (Sanctum, Heist, the Labyrinth, a map with no portals) it says so and
nothing opens. Chat only: it is not bound to the Portal key.

## /item_fill

Adds a Quad tab named after the item (24 x 24 cells) and fills it: `/item_fill Nightmare Map`, `/item_fill Chaos Orb`,
`/item_fill Map (Tier 16) 100`. The name is looked up as an exact name or metadata id, then as part of an item's name
(`/item_fill Mirror` is the Mirror of Kalandra; the reply names a few other items that also match), then as part of an id.

- A map base fills with its best corrupted maps, as `/item_all map` makes them, cycling through up to 12 affix sets.
  `plain` gives identified unrolled maps instead.
- A stackable fills with full stacks; anything else with copies of the plain base item.
- `count` caps how many items (or stacks) go in.
- **The tab is temporary.** Once you take the last item out (by hand, Ctrl + click, or anything else), the tab is removed
  and the stash's tab list refreshes. Checked after every client action and on entering an area.
- The stash keeps at most 40 visible tabs (`Game_STASH_TAB_CAP`), as GM Commands and `/item_all` do; the tab and its
  items are saved together. The new tab shows in the tab list at once (re-enter the area or relog if it does not).

## /stash_remove

Removes a personal stash tab and everything in it: `/stash_remove Fractured Fossil`, `/stash_remove #12`.

- **It asks first.** Without `confirm` it only says which tab would go and how many items would be deleted, and gives the
  exact command to remove it: `/stash_remove #12 confirm`. Deleted items are gone.
- The tab is named by its name (exact, case ignored; else part of a name) or by its `#number`. `/stash_remove list`
  shows every tab with its number, type and item count. The number is the command's own, not the tab's place in the panel.
- **Two tabs with the same name** (two `/item_fill` tabs, say) are never guessed between: the command lists both with
  their numbers and removes nothing. Name the one you mean by its number.
- A Map or Unique tab's pages go with it. A folder is removed with nothing deleted: its tabs move out of it.
- Your only tab stays. Other tabs keep their places. If the tab list has not changed, re-enter the area or relog.

## /discard

`/discard` counts what it would delete; `/discard confirm` deletes it. Every item in the main inventory goes, except
Portal Scrolls, Scrolls of Wisdom and quest items (as LocalExile's vendors tell them: Labyrinth Trinkets, Cursed Ducats
and contracts stay too, and so does anything the item catalog does not know). `/discard all confirm` empties the expanded inventory (the Wildwood
backpack) too. Deleted items are gone for good.

## Versions

Needs LocalExile 0.9.0-beta: `/item_all` uses the stash rules of LocalExile/LocalExile#2435 (the Eldritch page and the
Delirium map row), and `/imbue` the `support_gem_index` item column. It does not work on 0.8.0-beta.
