# Atlas Ascendancy

> **Status: design plan only.** The mod loads, logs that it is a plan, and changes nothing. It ships disabled. See
> [PLAN.md](PLAN.md) for the full design.

A separate ascendancy for the Atlas, with its own points, that looks and works like a character's ascendancy.

- **Unlock:** complete the Atlas (100/100 bonus objectives). The next time you open the Atlas, a Labyrinth-style window
  offers a choice between two Atlas ascendancies: **The Cartographer** (order and control) and **The Voidbound** (risk
  and corruption).
- **Native look:** an ascendancy button in the Atlas passive tree opens a round panel with its own background, nodes and
  an "Atlas Ascendancy Points" counter.
- **Separate points:** up to 4, never taken from Atlas, Labyrinth or character ascendancy points. Two come from
  completing the Atlas; the plan proposes one for the 5 Nightmare/T17 bonus objectives and one for holding all 4
  Voidstones.
- **Separate from the character:** the character's ascendancy and Bloodline never change. The choice is per account and
  league; allocations are per Atlas tree tab.
- **Effects** apply to maps you open, like the Atlas tree.

## What it needs first

- A spike on the 3.29.3d client to see whether the Atlas tree can draw an ascendancy panel.
- General LECE features: appending `Ascendancy` rows, an Atlas ascendancy context for the panel, a separate point
  counter and the selection window (PLAN.md section 6.2).
- General LocalExile hooks: an extensible Atlas graph, a hook before Atlas passive allocation, handshake gating and a
  guard for the Labyrinth selection reply (PLAN.md section 6.3).

Without LECE, or on 3.29.3c, the finished mod will fall back to chat commands (`/atlasasc`).

Requires LocalExile 0.9.1-beta or later; the finished mod will need the LocalExile and LECE changes listed above.
