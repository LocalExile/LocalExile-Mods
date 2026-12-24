# Bigger Stacks

Raises the per-cell stack limit of ordinary stackable item types in the player inventory and normal stash tabs.

| Setting | Default | |
|---|---|---|
| `maxStack` | 65535 | per-cell stack limit, up to the wire maximum; types whose stock limit is higher keep their own |
| `belowStack` | 1000 | only item types whose stock stack size is below this are raised (2 to 65,535; set 65,535 to cover every ordinary type) |

Types that turn into another item when full (shards, splinters) keep their own stock limit so their conversion still happens at the stock threshold. High-cap types at or above `belowStack` (Rogue's Markers, Expedition artifacts, lifeforce, gold and the other 1,000/5,000/25,000/50,000 stacks) keep their own limits. Special stash tabs keep their own stack limits.

The setting applies to the player inventory and normal stash tabs through LocalExile's `GameEvents.ItemStackLimit` hook. The catalogue's own stack sizes are left at their stock values, so loot and rewards from every source, including the Genesis Tree's full-stack currency rolls, use the base stack size. Existing stacks above a lowered limit stay as they are until split or moved. No chat commands. Works with LocalExile 0.10.0-beta (which includes the `ItemStackLimit` hook, LocalExile#2535).
