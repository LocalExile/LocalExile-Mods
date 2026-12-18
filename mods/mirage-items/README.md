# Mirage Items

> **Status: design plan only.** The mod loads, logs that it is a plan, and changes nothing. It ships disabled. See
> [PLAN.md](PLAN.md) for the full design.

An add-on to the `mirage` mod: rare items can be Miraged, with raised values and a shimmering foil look.

- **Raised values:** every number on a Miraged rare's implicit and explicit mods is raised by one rolled percentage,
  +2.5% to +25%, except discrete values such as "+2 Arrows" or gem levels.
- **Any other modifier restores the item:** a craft, a Vaal Orb or corruption, and every other change to the item's
  mods ends the Mirage and gives back exactly what the item was, then applies as usual. Quality, sockets, links and
  colours keep the Mirage.
- **Shimmer:** an animated, shimmering "Miraged" label and shimmering raised numbers, both in the mod's own font
  (Uncial Antiqua).
- **Own look:** its own foil gradient and the hologram shader on its art.
- **Sources:** rares in the `mirage` mod's Mirage areas are Miraged at 10%, and the new Mirror of Mirage currency
  Mirages a rare or rerolls a Miraged one.

## What it needs first

- A general `GameEvents.ItemView` hook in LocalExile (the derived view of an item's mods, relic style and art).
- LECE extensions X1-X5: animated tooltip text (X1), a stock tooltip line editor (X2), item facts and a
  server request/answer (X3), a custom tooltip font (X4) and `RelicItemEffectVariations` rows in the appendable
  allowlist (X5). See PLAN.md.
- The real-client probes in PLAN.md.

## Compatibility

- Needs the `mirage` mod (`depends`). The `mirage` mod itself needs no client mod and stays playable without LECE.
- The client half adds gameplay tables (the Mirror of Mirage currency rows, the "Mirage" relic row and the hologram
  art rows). A server that installs it admits only clients with the same LECE content.
- The server half needs the LocalExile hook; every player needs LECE and the mod's client half.

Requires LocalExile 0.9.1-beta or later; the finished mod will need the LocalExile and LECE changes listed above.
