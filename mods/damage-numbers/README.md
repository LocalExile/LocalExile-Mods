# Damage Numbers

Floating damage numbers above the monsters you hit, drawn by the LECE client half from the values the server dealt.
Cosmetic: the numbers are the real hit and damage-over-time values, nothing is recalculated. Every part below is its own
setting, so you can switch parts on and off to see what suits you.

- **Rolling** (`style` rolling, the default): stacked on each monster, top to bottom, all centred on it:
  - **Hit feed**: each single hit as its own line, newest at the bottom, just above the total. A new hit pushes the older
    lines up. At most `feedLines` lines show (the oldest is pushed out and fades). Each line lives 1 s and fades over its
    last 0.3 s. Hits that come within 60 ms of each other on one monster merge into the newest line.
  - **Hit total**: the sum of your hits on the monster. Each hit makes it pulse and count up. When no hit lands on the
    monster for 0.6 s, the total pops and floats up while fading. The next hit starts a new total.
  - **Damage over time total**: the sum of its ticks (ignite, poison, bleed and other ticks), under the hit total at 0.85x
    its size, with its own pulse and count-up. It ends together with the hit total (or on its own 0.6 s idle when there
    were no hits).
- **Simple** (`style` simple): one number per hit, no totals. Each drifts up about 40 px and fades over about 1 s. Hits
  that come fast on one monster stack: the newer numbers push the older ones up, eased. Damage over time ticks are smaller
  and greyer.
- **Colour** (`colourByType`, on by default): every number takes its damage type's colour: physical light grey-white,
  fire orange, cold light blue, lightning yellow, chaos violet. Totals use their dominant type. Each number has a dark
  outline in the same colour. `colourByLife` instead colours by the share of the monster's life (white, pale yellow,
  orange, red-orange).
- **Crits**: a crit in the feed (rolling) or a crit in the simple style is drawn 1.2x with a gold outline, slightly thicker.
- **Size** (`sizeByLife`): by default a total grows with its share of the monster's maximum life plus maximum energy
  shield (1.0x below 5%, 1.6x at 50%). Off: fixed size.
- **Minion damage** (`showMinions`): hits by minions, totems and other proxies, drawn at 80% alpha.
- **Animations** (`animations`): pulse, count-up, pop, feed lift and drift. Off, numbers appear at their final size and
  value and only fade.
- Every number has a drop shadow and an outline, whatever the options, so it stays readable on any background. Numbers
  are shown as `950`, `12.4k`, `1.23M`. At most 60 monsters are tracked at once.

Requires the LECE client half (LocalExile-ClientExtender). Without it the server sends nothing for that player.

## Chat commands

- `/dmgnumbers on|off`: turns the numbers on or off for your character. It is on by default.

## Options

Settings are in Waypoint's mod settings (`settings.json`). Each takes effect on the next numbers shown.

- `enabled` (true): the numbers for everyone on this server. Off sends nothing.
- `style` (rolling): `rolling` (hit feed and totals per monster) or `simple` (one number per hit).
- `feedLines` (4, 1 to 8): rolling only: how many single hits show above the total at once.
- `sizeByLife` (true): size grows with the share of the monster's life. Off: fixed size.
- `colourByLife` (false): white, yellow, orange, red-orange by share of life.
- `colourByType` (true): colour by damage type. With `colourByLife` on, only the outline takes the type.
- `showDamageOverTime` (true): damage over time numbers.
- `showMinions` (true): minion and proxy hit numbers.
- `animations` (true): pulse, count-up, pop, feed lift and drift. Off: fade only.
- `scale` (1.0, client only): size of the numbers, from 0.25 to 3.0.
- `font` (friz, client only): `friz` (Friz Quadrata) or `fontin` (Fontin SmallCaps).

## Recipes

**Plain numbers** (nothing fancy): set `style` to `simple`, `colourByType` and `colourByLife` off (white), and
`showDamageOverTime` and `showMinions` off. `enabled` stays on.

Unloading the mod removes its hooks and the drawing.
