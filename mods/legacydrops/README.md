# Legacy Drops

An optional mod for LocalExile that keeps the game's stock drops at 3.29 parity while making the
owner-directed legacy and custom drop policies opt-in. It changes only runtime registration and
events, so disabling or reloading the mod removes every policy without leaving world-database rows
behind.

Version 1.0.4 requires LocalExile 0.11.0-beta (the roll random generator overload on
`DropRoll.AddTransform` added by LocalExile pull request #2697). The mod uses the kill's seeded roll
to decide which bonus boss drops to add. Loot previews use their own roll.

## Policies

- **Retired / legacy boss uniques:** Atziri's Mirror on Uber Atziri (2% chance, mapped like
  Atziri's Reflection), the legacy/drop-disabled boss assignments from the 2026-12-19 unique audit
  (Ancient Waystones, Blood Sacrifice, Brittle Barrier, Combustibles, Corrupted Energy, From Dust,
  Hair Trigger, Hungry Abyss, Martial Artistry, Mutated Growth, Sacrificial Harvest, Spirited
  Response, Unstable Payload, Vaal Sentencing, Weight of Sin, Endless Misery, Bisco's Collar,
  Broadstroke, El'Abin's Visage, Spine of the First Claimant, The Ascetic, The Geomantic Gyre,
  The Peregrine, The Redblade, Hotfooted, Bloodboil, Iron Heart, Worldcarver).
- **Content substitutes:** Delve's Primordial Might, Primordial Harmony and Primordial Eminence on
  Aul, the Crystal King (the Delve city chest is not simulated); Mirage's Coin of Restoration
  uniques on Ridan, Afarud Commander (Fleshrender, Skysunder) and Saresh, of the Weeping Black
  (Solerai's Radiance, Khatal's Weeping, Khatal's Geyser, The Bane of Hope, The Flame of Hope,
  The Desecrated Chalice, The Sacred Chalice).
- **Shipping specials:** Honoured Alliance and Warrior's Tale on Ngakanu, Te Onui and Moti Aro
  port-quota completions at level 20 or higher; Serle's Masterwork on Kalguuran shipments at level
  53 or higher.
- **Blight chests:** Rotting Legion on reward chests only inside Blighted or Blight-ravaged maps
  (never ordinary maps).
- **Quality currency weights:** Armourer's Scrap and Blacksmith's Whetstone currency drop weights
  halved on monster kills.

## Enabling

Use Waypoint or `/mod_enable legacydrops` (and `/mod_disable legacydrops` to return to stock).
No restart is needed; the policy registrations are released on unload.
