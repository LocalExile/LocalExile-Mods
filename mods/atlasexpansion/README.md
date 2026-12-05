# Atlas Tree Expansion

> **Compatibility:** LocalExile `0.7.1-beta` / `0.7.2-beta`+  
> **In-Game UI:** Optional LECE client plugin (`atlasexpansion.Client.dll`) — full `/atlasexp` chat fallback works without LECE  
> **Current Mod Compatibility:** Built-in compatibility with the official **Crucible** mod (full Crucible Forge Atlas branch), optional keystone integration when **Exciting Items** is installed, and a public `AtlasExpansionApi` for any other mod to add radial Atlas branches.

Adds an expandable radial **Atlas Passive Tree** window opened right from the Atlas Passive Tree screen. Expansion nodes share your real Atlas Passive Points per Atlas Preset and refund with Orbs of Unmaking.

---

## Features

- **Shared Atlas Points & Presets:** Uses your active Atlas Preset's available passive points and Orbs of Unmaking — switching presets automatically switches your expansion allocations.
- **Crucible Mod Compatibility (Built-in Crucible Branch):** Currently compatible with the **Crucible** mod — enables **Crucible Forges** in maps in any league, with clusters for Crucible Forge spawn chance, Crucible XP, higher tree depth/tiers, and Igneous Geode drops.
- **Interactive Radial UI (LECE):** Pan, zoom, hover node tooltips, click to allocate/refund, and open/close cleanly from the Atlas Tree screen.
- **Public Branch API:** Other mods can register their own radial expansion branches through `AtlasExpansionApi`.

---

## Commands (`/atlasexp`)

| Command | Description |
| --- | --- |
| `/atlasexp` | Show active preset, allocated node count, free Atlas points, and Orbs of Unmaking |
| `/atlasexp list` | List every branch and node (`[ON]` allocated, `[OPEN]` reachable, `[LOCK]` locked) with point costs and effects |
| `/atlasexp alloc <node_id>` | Allocate a reachable expansion node (alias: `/atlasexp allocate <node_id>`) |
| `/atlasexp refund <node_id>` | Refund an allocated expansion node using an Orb of Unmaking (alias: `/atlasexp unalloc <node_id>`) |
| `/atlasexp reset` | Refund all expansion nodes on the active Atlas Preset (alias: `/atlasexp refundall`) |

---

## Settings

Configured in Waypoint's Mods panel or `data/mods/atlasexpansion.json` (defaults in `settings.json`).
