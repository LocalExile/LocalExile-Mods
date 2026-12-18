# Atlas Ascendancy

> **Status: design plan only.** The mod loads, logs that it is a plan, and changes nothing. It ships disabled. See
> [PLAN.md](PLAN.md) for the full design.

A separate ascendancy for the Atlas, with its own points, shown in the Atlas passive tree the way a character's
ascendancy is shown in the character tree.

- **Unlock:** complete every regular Atlas bonus objective (100 today). The next time you open the Atlas, a selection
  window offers two Atlas ascendancies: **The Cartographer** (order and control) and **The Voidbound** (risk and
  corruption).
- **Native look:** the stock ascendancy button in the Atlas passive tree opens the stock round panel with its own
  background, nodes and an "Atlas Ascendancy Points" counter.
- **Separate points:** up to 4, never taken from Atlas, Labyrinth, Bloodline or character ascendancy points. 2 come from
  completing the Atlas and 2 from having all 4 Voidstones socketed at the same time. Points come from Atlas progress, so
  accounts that already finished the Atlas get them on install, and they are never taken away.
- **Separate from the character:** the character's ascendancy and Bloodline never change. The choice is per account and
  league; allocations are per Atlas tree (I/II/III).
- **Respec like a character ascendancy:** one node costs 5 Atlas refund points or 10,000 gold. Changing the ascendancy
  refunds all three Atlas trees; the first change is free, later ones cost 10 Orbs of Unmaking or 50,000 gold.
- **Effects** apply to maps you open, like the Atlas tree. In a party, the opener's Atlas ascendancy applies.

## What it needs first

- A spike on the 3.29.3d client (PLAN.md section 8). Its stage A shows whether the Atlas tree can draw an ascendancy
  panel at all and blocks the client half.
- New LECE features: appending `Ascendancy` rows hidden from the Labyrinth, an Atlas ascendancy context for the panel,
  a separate allocation set and counter with clicks sent over the mod channel, and Waypoint installation of passive-node
  data (PLAN.md section 6.2). 3.29.3c needs its own addresses.
- The server half needs no LocalExile change. A small general "Atlas window opened" hook is recommended, and one
  Voidbound node needs its extra map modifier rolled later (PLAN.md section 6.3).

## Compatibility

- The server half (points, choice, effects and `/atlasasc` chat commands) works with any client.
- The client half adds gameplay tables (`PassiveSkills`, `Ascendancy`). A server that installs it admits only clients
  with the same LECE content.
- The mod does not use Atlas Tree Expansion.

Requires LocalExile 0.9.1-beta or later; the finished mod will need the LECE changes listed above.
