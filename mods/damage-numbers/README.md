# Damage Numbers

Floating damage numbers above the monsters you hit, drawn by the LECE client half from the values the server dealt.
Cosmetic: the numbers are the real hit and damage-over-time values, nothing is recalculated.

- **Rolling total**: each monster you hit shows one number, the sum of your hits on it. Every hit makes it pulse and
  count up to the new total. When no hit or tick lands on that monster for 0.6 s, the total pops (1.2x) and floats up
  while fading. The next hit starts a new total.
- **Damage over time** (ignite, poison, bleed and other ticks) is a smaller grey number under the total, merged on the
  server to at most one number every half second per type.
- **Size and colour by share of life**: a total is sized and coloured by its share of the monster's maximum life plus
  maximum energy shield. Size is 1.0x below 5%, growing smoothly to 1.6x at 50%. Colour goes white, pale yellow,
  orange, then red-orange. The damage type only tints the outline.
- **Crit stamps**: a crit, or a single hit of 15% or more of that pool, stamps in above the total: it starts large,
  overshoots and settles, with a brief white flash, then fades after about 0.9 s.
- **Killing blow**: the total bursts into shards that fly out under gravity while fading. If the blow overkilled, an
  `OVERKILL` label shows under it.
- Every number has a dark outline (the dark side of its colour) and a drop shadow, so it stays readable on any
  background. The game's Friz Quadrata font is used (or Fontin, see `font`).
- Numbers are shown in the form `950`, `12.4k`, `1.23M`. At most 60 monsters are tracked at once; the oldest go first.
- Minion hits (minions, totems and other proxies) add to the same totals; `showMinions` turns them off.

Requires the LECE client half (LocalExile-ClientExtender). Without it the server sends nothing for that player.

## Chat commands

- `/dmgnumbers on|off`: turns the numbers on or off for your character. It is on by default.

## Settings

- `enabled` (true): the numbers for everyone on this server. Off sends nothing.
- `showDamageOverTime` (true): damage over time numbers.
- `showMinions` (true): minion and proxy hit numbers.
- `showRollingTotal` (true): the running total per monster. Off shows only the crit stamps and kill bursts.
- `minPercent` (0, from 0 to 100): single hits below this percent of the monster's maximum life (plus energy shield)
  get no crit or big-hit stamp. They still add to the rolling total. Use it to reduce clutter.
- `scale` (1.0, client only): size of the numbers, from 0.25 to 3.0. Read by the server and sent with every batch.
- `font` (friz, client only): `friz` (Friz Quadrata) or `fontin` (Fontin SmallCaps). Read by the server and sent with
  every batch; a change applies to the numbers drawn after it.

Unloading the mod removes its hooks and the drawing.
