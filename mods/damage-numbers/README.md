# Damage Numbers

Floating damage numbers above the monsters you hit, drawn by the LECE client half from the values the server dealt.
Cosmetic: the numbers are the real hit and damage-over-time values, nothing is recalculated.

Floating damage numbers above the monsters you hit, drawn by the LECE client half from the values the server dealt.
Cosmetic: the numbers are the real hit and damage-over-time values, nothing is recalculated. Every part below is its own
setting, so you can switch parts on and off to see what suits you.

- **Rolling** (`style` rolling, the default): each monster you hit shows one number, the sum of your hits on it. Every hit
  makes it pulse and count up to the new total. When no hit or tick lands on that monster for 0.6 s, the total pops and
  floats up while fading. The next hit starts a new total.
- **Simple** (`style` simple): one number per hit, no totals. Each drifts up about 40 px and fades over about 1 s. Hits
  that come fast on one monster stack: the newer numbers push the older ones up, eased.
- **Damage over time** (ignite, poison, bleed and other ticks, `showDamageOverTime`): merged on the server to at most one
  number every half second per type. Rolling shows it as a small grey number under the total; simple as a smaller, greyer
  number of its own.
- **Size and colour** (`sizeByLife`, `colourByLife`, `colourByType`): by default a number grows with its share of the
  monster's maximum life plus maximum energy shield (1.0x below 5%, 1.6x at 50%) and goes white, pale yellow, orange,
  then red-orange. Colour by damage type fills it with the type's colour instead (or only tints the outline when colour
  by life is on).
- **Crit and big-hit stamps** (`critStamps`, `bigHitPercent`): a crit, or a single hit of at least `bigHitPercent` of the
  monster's pool, stamps in above the number: it starts large, overshoots and settles, then fades. Without `critStamps`
  a crit is drawn 1.3x and gold in the normal flow.
- **Kill bursts and overkill** (`killBursts`, `overkill`): a killing blow bursts its number into shards, and an OVERKILL
  label shows under it when the blow dealt more than the monster had left.
- **Animations** (`animations`): pulse, count-up, pop, drift and stamp overshoot. Off, numbers appear at their final size
  and value and only fade.
- **Minion damage** (`showMinions`): hits by minions, totems and other proxies, drawn at 80% alpha.
- Every number has a drop shadow and a dark outline (the dark side of its colour), whatever the options, so it stays
  readable on any background. Numbers are shown as `950`, `12.4k`, `1.23M`. At most 60 monsters are tracked at once.

Requires the LECE client half (LocalExile-ClientExtender). Without it the server sends nothing for that player.

## Chat commands

- `/dmgnumbers on|off`: turns the numbers on or off for your character. It is on by default.

## Options

Settings are in Waypoint's mod settings (`settings.json`). Each takes effect on the next numbers shown.

- `enabled` (true): the numbers for everyone on this server. Off sends nothing.
- `style` (rolling): `rolling` (one total per monster) or `simple` (one number per hit).
- `sizeByLife` (true): size grows with the share of the monster's life. Off: fixed size.
- `colourByLife` (true): white, yellow, orange, red-orange by share of life. Off: white.
- `colourByType` (false): colour by main damage type. With `colourByLife` on, only the outline takes the type.
- `critStamps` (true): crits stamp in. Off: crits are 1.3x and gold in the normal flow.
- `bigHitPercent` (15, 0 to 100): a single hit of at least this percent of the monster's life gets a stamp. 0 is off.
- `stampMinPercent` (0, 0 to 100): single hits below this percent get no stamp. Formerly `minPercent`.
- `killBursts` (true): a killing blow bursts into shards.
- `overkill` (true): OVERKILL label on a killing blow that overkilled.
- `animations` (true): pulse, count-up, pop, drift and stamp overshoot. Off: fade only.
- `showDamageOverTime` (true): damage over time numbers.
- `showMinions` (true): minion and proxy hit numbers.
- `scale` (1.0, client only): size of the numbers, from 0.25 to 3.0.
- `font` (friz, client only): `friz` (Friz Quadrata) or `fontin` (Fontin SmallCaps).

Formerly `showRollingTotal`: it is replaced by `style`.

## Recipes

**Plain numbers** (nothing fancy): set `style` to `simple` and everything else off: `sizeByLife`, `colourByLife`,
`critStamps`, `bigHitPercent` (0), `killBursts`, `overkill`, `animations`, `showDamageOverTime` and `showMinions`. `enabled`
stays on.

Unloading the mod removes its hooks and the drawing.
