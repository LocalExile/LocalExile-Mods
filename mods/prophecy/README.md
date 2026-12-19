# Prophecy

The Prophecy league's mechanic as a server + LECE client mod for LocalExile: keep up to seven active prophecies, spend Silver Coins to seek a new one, seal a prophecy into an item, and meet the conditions to claim its reward.

The roster has 173 prophecies covering the campaign and maps: kill targets, area visits, strongboxes, Vaal side areas, object interactions, shrines, gem drops, crafting, vendor recipes and map openings. Rewards include currency and fragment drops, spawned packs and unique monsters, extra rares, unique items, timed buffs, map modifiers (twins, tempests, master missions) and completing the Day of Sacrifice and Unbearable Whispers chains.

`icon.png` is the sealed-prophecy orb (supplied by the mod's author) shown by Waypoint for the mod.

## Server half

`Server/` is a project mod built against the Gateway and Game module. It owns the active slots, Silver Coins, sealed items, prophecy activation/completion and every reward. `roster.json` sits beside the built assembly (`Mods/Binaries/prophecy/roster.json`), so adding or editing prophecies only touches that file; a bad entry is logged and skipped and the game never fails on a broken roster.

Persistent state (active prophecies, Silver Coins, sealed-item map, generated client catalogue and overlay images/sounds) is stored under `data/mods/prophecy/`, never in the mod's own folder.

## Client half (LECE)

`Client/` builds `prophecy.Client.dll` against LECE (SDK 1.8.x). It adds a **Prophecies** tab to the game's native left-side panel, with the active-prophecy board and slots, prophecy cards and hover tooltips, the sealed-prophecy catalogue, glow/eye/coin HUD rendering, and sealed-prophecy search highlighting in the stash. It reads the files the server writes under `data/mods/prophecy/`; on a client without LECE, or with the client half disabled, the server half remains fully playable through chat commands, the Prophecy item type and the native UI.

`client-assets/` carries the custom UI atlas (`spritePatches` in `mod.json`), the coin/eye overlay textures and the `patches/prophecy.datpatch.json` DAT patch. It deliberately ships no retail-extracted UI manifest, audio or plaque art: the optional voice lines, sound cues and painted plaque DDS files are read from `data/mods/prophecy/{voice,sounds,plaque}` when a local install provides them, and simply stay silent/absent on a fresh install. The client uses LECE raw memory access only to tint the runtime-created Prophecies tab button (background/foreground colour fields); no code hooks or stock-tab changes. The client has no settings UI; `data/mods/prophecy/client.json` can choose the glow renderer (`{"glow":"overlay"}` default or `"ui"`). The client half is optional (`nativeClient.required: false`).

## Commands

| Command | Effect |
|---|---|
| `/prophecy` | list the active prophecies and their slots |
| `/prophecy info <n>` | show one active prophecy's prediction, seal cost and state |
| `/prophecy seek` | spend Silver Coins to seek a new prophecy |
| `/prophecy seal <1-7>` | seal an active prophecy into an item (the item goes to the inventory) |
| `/prophecy insert` | use a sealed prophecy item as a prophecy |
| `/prophecy coin <n>` | development: receive Silver Coins |
| `/prophecy activate <id\|name>` | development: activate a roster prophecy directly in a slot |
| `/prophecy quad [tab]` | development: stock one sealed prophecy of every roster entry into the Quad stash |

A sealed prophecy is an ordinary item; right-click it in the inventory to add it to an active slot. Sealing costs Silver Coins or the listed vendor currency as usual.

## Settings

None; the mod has no `settings.json`. The client-only glow choice lives in `data/mods/prophecy/client.json` and is optional.

## Compatibility

Works with LocalExile **v0.9.1-beta** (the latest release at submission), LECE **1.8.x** (`>=1.8.0 <2.0.0`) and the 3.29.3d / 3.29.3c clients. It needs no LocalExile server change: it uses only public `GameEvents` hooks, the `Game` module API and the public LECE SDK.

Tested in game on a live 3.29.3d client with LECE 1.8.1 and the real Prophecy panel: the Day of Sacrifice chain and Vaal Vessel, Deadly Twins (two bosses), Tempests, master missions, Fated Connections (6-link completion / plaque), strongbox anti-respawn, Kalandra's Craft, Fallow At Last, The Lost Maps, Defiled in the Sceptre, The Plaguemaw III/IV, and the Unbearable Whispers II–IV Whisperer's Tome chain.

## Known limitations

- The Dream Trial map opening sets `MapForceLabyrinthTrial` but the map generator has no consumer for it, so no Trial of Ascendancy appears yet; the step completes on entering the map.
- Hidden Vaal Pathways completes on entering a map without opening a Vaal side area.
- The Plaguemaw IV area condition works, but the spawned reward is still an ordinary strongbox rather than the unique Plaguemaw's Offering and ambush.
- `MapBossDropsRareMap` and `AreaSpawnsUndead` have no effect beyond the kill counter.
- The vendor and gem prophecies are implemented against the public hooks but were not exercised by the live test session; a few unique-dropping entries were verified only by their drop logs.
