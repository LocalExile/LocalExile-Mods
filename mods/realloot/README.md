# Real Loot (beta test before a pull request)

> **This is a test, and it needs testers.** It is meant to become a pull request to LocalExile itself: a loot system
> closer to the retail game's. Before that it needs people to play with it and say what is off. Please open an issue
> (or comment on this mod's pull request) with what you saw, where, and the output of `/loot why` or `/loot stats`.
> `/loot off` switches back to the server's own loot at any time, so the two can be compared in the same map.

> **Works with:** LocalExile 0.7.0-beta and 0.7.1-beta. Mods that change drops (Exciting Items and the like) still get to change what this mod rolls.  
> **Replaces:** mods that reweight the server's own roll (lootweights, currencyloot, itemquantity, itemrarity) have no effect on what this mod rolls; use its settings instead.  
> **Chests and strongboxes** are rolled by this mod only on a LocalExile that has the `GameEvents.ChestDrops` event; otherwise they keep the server's loot.

## What is sourced and what is a guess

| Part | Basis | Confidence |
|---|---|---|
| Monster quantity and rarity bonuses (magic 7x items, rare 15x, unique 29.5x; rarity 3x and 11x) | the 3.29.3d client's `Mods` table | high |
| Magic monsters 50% less, rare and unique 80% less currency and gems per item | GGG's 3.30 patch notes, describing the rule they removed | high |
| Kinds of item (weapons 33%, body armours 13% ... currency and scrolls 21%) | the game's `DropPool` table as archived around 3.19, with 3.28's shift toward currency | medium |
| Your quantity `(1 + 4.5q)^0.25`, your rarity `(1 + 3r)^(1/3)` | a 2,500-kill player test and the wiki's figures | medium |
| Currency weights | a 2013-14 weight table, checked against 19,995 Emperor's Luck sets | medium |
| Divination cards by area | the community's Divcord and stacked-deck sheets | medium |
| Base rarity chances (0.04% unique, 1.2% rare, 8% magic) | worked back from one old test; not published | low: tune by feel |
| Map tiers from kills (the area's tier, +1 from magic and rare monsters, up to +2 from bosses; no Nightmare Map inside one) | the wiki | medium |
| Extra map chances inside maps, the share of lower tiers, unique and Originator map chances | not published | guesses |
| Stack sizes, party bonus, rare monsters' reward modifiers | not published | guesses |

Rolls a killed monster's ordinary loot the way the real game does, in place of the server's own roll.

For each kill:

1. **How many items.** 16% for a normal monster, times the monster's quantity (magic 7x, rare 15x, unique 29.5x), your
   quantity (with diminishing returns), the map's quantity and other mods' quantity.
2. **Rarity first.** Unique, then rare, then magic, otherwise normal. Base 0.04% / 1.2% / 8%, multiplied by the
   monster's rarity (magic 3x, rare and unique 11x, bosses far more), yours and the area's.
3. **What kind of item**, from the game's drop pool: weapons 33%, body armours 13%, helmets 6.6%, shields 5.9%,
   boots 5.2%, gloves 4.4%, rings / belts / quivers 1.5% each, amulets 0.7%, scrolls 10.8%, currency 8.8%, quality
   currency 1.8%, flasks 2.8%, gems 0.9%, jewels 0.25%, Heist bases 0.8% all together.
4. **The item.** Gear: a base picked by level, sockets, links and modifiers as the server already rolls them. A unique
   roll picks among every unique the level allows. Currency: the game's weight table (Alteration 8,000, Chaos 2,400,
   Exalted 1,200, Divine 50, Mirror 0.05).

## The two rule sets (setting "rules")

- **3.29 (default).** On magic monsters an item is 50% less likely to be currency, a scroll or a gem; on rare and
  unique monsters 80% less. They drop so many more items that they still give 3 to 6 times a normal monster's currency.
- **3.30 (experimental).** The rarity roll decides which currency may drop: scrolls only on a normal roll, common orbs
  on a magic roll, valuable orbs on a rare roll. No cuts; rare monsters drop a little more. Item tiers are not included,
  and 3.30's own pool weights are not published, so expect to tune it.

## Also rolled by this mod

- **Divination cards.** Each card the area drops adds its own weight to the pool (the stacked-deck sheet's 3.29 weights
  on the pool's own scale; `cards.json`). Which cards an area drops comes from the Divcord location sheet and the
  server's card table. An area with only rare cards gives very few; one with a common card gives many.
- **Chests and strongboxes.** The server decides how many items a container holds and what is special in it (maps,
  gold, scarabs, a box's own extras); its ordinary items are rolled again here. Strongboxes of a kind (Arcanist's and
  the like) keep their contents, with their orbs picked by this mod's weights. Your quantity and rarity do not count
  for containers. Corrupted strongboxes are left alone.
- **Party.** Each further party member adds 50% quantity, beside the monster's own.
- **Stacks.** Common orbs and scrolls wait and drop as one pile (2 from monster level 45, 3 from 68, 4 from 78): the
  same number of orbs over time, fewer piles.
- **Rare monsters' reward modifiers.** 8% of rare monsters turn all their ordinary drops into currency, cards, maps,
  scarabs, gems, jewels, rings, amulets or utility flasks, or drop everything one rarity higher, twice, or with quality.
- **Maps** (settings group "maps"). The server still decides when its own maps drop (its chance, Atlas and Voidstone
  bonuses). In maps this mod adds more: each kill has a chance of a map of the area's tier (0.5% normal, 1.5% magic,
  5% rare, 50% unique monsters and map bosses), about four more maps a map. Every map drop is then rolled, as in the real game: mostly the area's own tier, sometimes lower
  ("lower": weights for 0, 1, 2, 3, 4 tiers lower), one tier higher from magic (10%) and rare (20%) monsters, and
  from unique monsters one (35%) or two (10%) tiers higher. 1.5% become a unique map of that tier or lower. Tier 16
  maps dropped in tier 16 areas are Originator influenced 10% of the time, and "nightmareChance" (0 by default, so
  only Voidstones make them) turns some into Nightmare (tier 17) maps. A Nightmare Map never drops inside a tier 17
  map (it becomes tier 16), as in the game.
- **Heist's experimented bases** (Micro-Distillery Belt and the like) drop only in Heist, as in the retail game: outside
  it one becomes an ordinary base of its class, keeping its modifiers (setting "heistBasesOutsideHeist", 0 by default).

## Left to the server

Boss drop tables and first-kill bonuses, league rewards, when the server's own maps drop (their chance, Atlas and
Voidstone bonuses), gold, and scarabs in maps.

## Commands

- `/loot on` | `off`: switch between this and the server's own loot (until the server restarts).
- `/loot sim <kills> [normal|magic|rare|unique] [level]`: rolls that many kills without dropping anything and shows the
  totals by rarity, kind and currency. Uses your gear's bonuses and the area you are in.
- `/loot stats` | `reset`: what has really dropped for you.
- `/loot why`: the numbers behind your last kill.

## Settings

Everything above: the drop chance, the three rarity chances, the formulas for your quantity and rarity, the monster
bonuses, the 3.29 cuts, the 3.30 values, every pool weight, every currency weight, the weapon kinds, which bases
count as Heist bases or never drop, cards, containers, the party bonus, stacks and the reward modifiers. Changes apply at once.

## Where the numbers come from

The drop pool is the game's own table from about 3.19 with the 3.28 patch note applied. The currency table is the
2013-14 weight table, confirmed by a 20,000-set Emperor's Luck sample, with later patch notes applied as estimates.
Monster bonuses are read from the 3.29.3d game data. The base rarity chances and the Exalted Orb weight are educated
guesses: tune them with `/loot sim`.

The stack sizes, the party bonus and the reward modifiers' chances are not published by the game: starting values.

Not included: 3.30 item tiers; reward modifiers for full links, maximum sockets, corruption and fractures.
