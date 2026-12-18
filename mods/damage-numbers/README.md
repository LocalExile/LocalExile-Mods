# Damage Numbers

Floating damage numbers above the monsters you hit, drawn by the LECE client half from the values the server dealt.
Cosmetic: the numbers are the real hit and damage-over-time values, nothing is recalculated.

- **Hits** show the post-mitigation damage, coloured by the largest damage type of the hit: physical white-ish, fire red,
  cold blue, lightning yellow, chaos purple.
- **Stacking**: numbers on one monster stack. A new number appears at the base point and pushes the older ones up, smoothly.
- **Size by amount**: a hit is drawn between 0.85x and 1.25x (a normal hit about 18 px high on screen), by its size on a
  log scale relative to the recent biggest hit (decaying over about 5 s).
- **Crits** are 1.6x size, popping in and settling, with a gold outline and a longer life.
- **Motion by type**: fire sways while rising, lightning zigzags at first, cold rises slower, chaos drips down at the end,
  physical is thrown sideways and settles.
- Every number has a dark shadow and a white outline, and uses the game's Friz Quadrata font (or Fontin, see `font`).
- **Damage over time** (ignite, poison, bleed and other ticks) is merged per monster and type, sent at most every half
  second, drawn 0.75x in a grey tint.
- **Minion hits** (minions, totems and other proxies) are drawn at 0.8 alpha.
- Numbers are shown in the form `950`, `12.4k`, `1.23M`, and fade over the last third of about 1.1 s. At most 60 are on
  screen at once; the oldest go first.

Requires the LECE client half (LocalExile-ClientExtender). Without it the server sends nothing for that player.

## Chat commands

- `/dmgnumbers on|off`: turns the numbers on or off for your character. It is on by default.

## Settings

- `enabled` (true): the numbers for everyone on this server. Off sends nothing.
- `showDamageOverTime` (true): damage over time numbers.
- `showMinions` (true): minion and proxy hit numbers.
- `scale` (1.0, client only): size of the numbers, from 0.25 to 3.0. Read by the server and sent with every batch.
- `font` (friz, client only): `friz` (Friz Quadrata) or `fontin` (Fontin SmallCaps). Read by the server and sent with
  every batch; a change applies to the numbers drawn after it.

Unloading the mod removes its hooks and the drawing.
