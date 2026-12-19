# Damage Numbers

Floating damage numbers above the monsters you hit. The numbers follow the monster and are the real values the server
dealt. Requires the LECE client half (LocalExile-ClientExtender); without it the server sends nothing to that player.

## What you see

Above each monster you damage, at most three rows, top to bottom:

1. **Your hits**: either one running total (`hitsMode` total), or one line per hit, newest at the bottom (`lines`). Hits
   within 60 ms on the same monster are one line.
2. **Damage over time**: the running total of ignite, poison, bleed and other ticks.
3. **Minion damage**: the running total of hits by your minions, totems and other proxies.

A total fades after 1.5 s without damage of its kind; the next damage starts it again from zero. A killing blow fades
all of the monster's numbers at once. Numbers are coloured by damage type (physical grey, fire orange, cold blue,
lightning yellow, chaos violet) with a dark outline, and crit lines end in "!" and are slightly bigger.
Numbers read `950`, `12.4k`, `1.23M`.

## Chat command

- `/dmgnumbers on|off`: turns the numbers on or off for your character. On by default.

## Settings

- `enabled` (on): the numbers for everyone on this server.
- `hitsMode` (total): `total` or `lines`.
- `hitLines` (4, 1 to 8): lines mode, how many hit lines show at once.
- `showDamageOverTime` (on): damage over time total.
- `showMinions` (on): minion damage total.
- `font` (friz): `friz` (Friz Quadrata) or `fontin` (Fontin SmallCaps).
- `hitsSize`, `dotSize`, `minionSize` (2.0 each, 0.25 to 3.0): size of each row. 1.0 is 18 px, so the default is 36 px.
- `maxMonsters` (20, 1 to 60): how many monsters show numbers at once; past it, the monster hit longest ago loses its
  numbers.
- `hideBelow` (0): lines mode, a hit smaller than this shows no line (totals still count every hit).
