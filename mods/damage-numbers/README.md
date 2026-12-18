# Damage Numbers

Floating damage numbers above the monsters you hit, drawn by the LECE client half from the values the server dealt.
Cosmetic: the numbers are the real hit and damage-over-time values, nothing is recalculated.

- **Hits** show the post-mitigation damage, coloured by the largest damage type of the hit: physical white-ish, fire red,
  cold blue, lightning yellow, chaos purple, with a small icon of that type on the left.
- **Crits** are 2x size with a `!` after the number, popping in at 2.6x and settling over the first 150 ms, with a gold outline.
- Every number has a white outline and uses the game's own Fontin font.
- **Damage over time** (ignite, poison, bleed and other ticks) is merged per monster and type, sent at most every half
  second, drawn 0.75x in a grey tint.
- **Minion hits** (minions, totems and other proxies) are drawn at 0.8 alpha.
- Numbers are shown in the form `950`, `12.4k`, `1.23M`, rise about 40 px and fade over one second. At most 60 are on
  screen at once; the oldest go first.

Requires the LECE client half (LocalExile-ClientExtender). Without it the server sends nothing for that player.

## Chat commands

- `/dmgnumbers on|off`: turns the numbers on or off for your character. It is on by default.

## Settings

- `enabled` (true): the numbers for everyone on this server. Off sends nothing.
- `showDamageOverTime` (true): damage over time numbers.
- `showMinions` (true): minion and proxy hit numbers.
- `scale` (1.0, client only): size of the numbers, from 0.25 to 3.0.

Unloading the mod removes its hooks and the drawing.
