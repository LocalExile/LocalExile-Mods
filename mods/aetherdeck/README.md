# Aether Deck

Deckbuilding over maps. Monsters in maps drop Arcane Cards into your collection; you build a tight active deck,
draw a hand of 5, and play up to 3 cards into the next map within an Aether budget. Played cards resolve, in the
order slotted, when the map opens — reshaping its item quantity, rarity, pack size, monsters and risks. Played
cards go to the discard pile; once the deck runs out across several maps it reshuffles, so the same three cards
cannot be forced every map without deck thinning. Exhaust cards are destroyed when played.

This is v1: server-only and chat-driven (`/deck`). There is no physical card item, Deck Box stash tab, LECE panel,
drafting NPC or in-map shrine draft yet (see *Not in v1* below). The collection and deck are virtual, kept per
character in the save, so they survive restarts and mod updates (never in the mod folder).

Off by default: enable it in Waypoint's Mods section or with `/mod_enable aetherdeck` in game. The deck you play
with is the **map opener's** deck — in a party, treat card effects as the opener's investment in the run.

## How a map plays

1. `/deck draw` — draw a hand of 5 from your active deck (draw + discard reshuffle when the pile runs out).
2. `/deck play <card>` — stage up to 3 hand cards for the next map. Costs are checked against your Aether budget
   (3 by default); Glass Cannon and Void Bargain *generate* Aether, so slotting them first funds bigger plays.
3. Open the map. Cards resolve left to right as slot 1 → 2 → 3:
   - **Glass Cannon** doubles the *next* card's effect.
   - **Echoing Mirror** triggers the previous card a second time.
   - **Three of a suit** triggers that suit's Resonance bonus.
4. Played cards move to the discard pile (Exhaust cards are destroyed permanently). Unplayed hand cards stay in
   hand for the next map.

Starter deck: 15 cards, and your collection starts with 2 copies of every common card. Cards also drop from
monsters in maps — normal 0.5%, magic 2%, rare 5%, unique 25% by default (scaled by the `cardDropChance`
setting), weighted across the common cards, with the mythic Filigree Fortune a rare find.

## Suits

| Suit | Identity |
|---|---|
| Crimson | Combat & escalation: dangerous monsters, big quantity/pack size |
| Azure | Environment: extra packs and map pressure |
| Verdant | Economy: currency conversion, map-drop and quantity/rarity bonuses |
| Obsidian | Curses & greed: generates Aether, amplifies neighbours, curses you back |

## Cards

| Card | Suit | Cost | Effect |
|---|---|---|---|
| Blood Frenzy | Crimson | 1 | Monsters +30% attack/cast speed; +40% item rarity |
| Overwhelming Horde | Crimson | 2 | +25% pack size, +20% quantity; monsters +15% damage |
| Apex Hunt | Crimson | 1 | 1 additional rare pack; +15% quantity |
| Tectonic Shift | Azure | 2 | 2 additional rare packs, +10% pack size; monsters +10% damage, boss +20% life |
| Shifting Sands | Azure | 1 | +30% pack size; 2 additional magic packs |
| Storm Calling | Azure | 1 | Monsters +20% cast speed; +20% rarity; 1 additional magic pack |
| Alchemist's Transmutation | Verdant | 1 | Rare/unique monsters convert all drops into basic currency stacks; +10% quantity |
| Midas Touch | Verdant | 2 | +30% quantity, +20% rarity |
| Cartographer's Fortune | Verdant | 1 | Map drops twice as likely; +5% pack size |
| Glass Cannon | Obsidian | 0, generates +1 Aether | -15% maximum resistances; next card 100% increased effect |
| Echoing Mirror | Obsidian | 1 | Trigger the previous card a second time |
| Void Bargain | Obsidian | 0, generates +2 Aether | Monsters +25% damage; +40% quantity |
| Filigree Fortune | Verdant (Mythic, Exhaust) | 3 | Destroyed after the map. Boss +50% life and drops an additional unique item |

Resonance (3 played cards of one suit, on by default): Crimson +20% quantity/+10% monster damage ·
Azure +2 magic packs/+10% pack size · Verdant +25% quantity/+20% rarity · Obsidian +15% quantity/+10% rarity.

## Commands

| Command | Does |
|---|---|
| `/deck` | Collection, deck, piles, hand and staged cards |
| `/deck draw` | Draw up to a 5-card hand (reshuffles the discard in when the draw pile empties) |
| `/deck play <card>` | Stage a hand card for the next map (by id or name, max 3, Aether-checked) |
| `/deck unplay <1-3>` | Take a staged card back into your hand |
| `/deck add <card>` / `/deck remove <card>` | Edit the active deck (15-20 cards; you cannot deck more copies than you own) |
| `/deck upgrade <card>` | Combine 3 plain copies into 1 Gilded copy (50% stronger effects) |
| `/deck purge <card>` | Destroy 1 owned copy for good (deck thinning) |
| `/deck reset` | Restore the starter collection and deck |

Card names can be typed by id (`bloodfrenzy`) or by name (`Blood Frenzy`).

## Settings

| Setting | Default | Does |
|---|---|---|
| `aetherPerMap` | 3 | Aether budget for cards played into one map (generated Aether adds to it) |
| `cardDropChance` | ×1 | Multiplier on in-map card drop chances; 0 disables card drops |
| `resonanceEnabled` | true | Three-of-a-suit resonance bonuses |

Edit them in Waypoint's Mods panel or in `data/mods/aetherdeck.json`.

## Not in v1

- **No LECE client half yet**: no native Deck Box panel, keybinds or card art — `/deck` chat is the interface.
- **No physical items**: no Folio Packs, Arcane Card items or stash tab; the collection is virtual.
- **No drafting NPC or Drafting Altars**: deck editing is `/deck` commands; there is no upgrade/purge currency cost.
- **Azure is pack pressure, not terrain**: Tectonic Shift does not collapse dead-ends or gather bosses into one
  arena, and Crimson's extra avatar / Blood Frenzy's explode-on-death are not implemented (no hooks for them yet).
- Map items are unchanged by cards: effects compose into the run when the map opens, so the map's own tooltip
  lines do not show card bonuses (the run's totals do).

Works with LocalExile v0.7.2-beta, v0.7.3-beta and v0.8.0-beta. Requires the generic map-stats hook
(`GameHooks.AreaStatsComposed`) shipped in those versions; no LocalExile change is needed.
