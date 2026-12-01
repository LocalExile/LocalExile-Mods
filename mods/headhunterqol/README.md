# Headhunter QoL

See every modifier your Headhunter has stolen at a glance: a panel beside the minimap lists each active stolen
monster modifier with its time left and, on hover or click, a plain description of what it does.

## Features

- **Headhunter panel (`Alt+H`).** Opens beside the minimap (placed for any resolution or aspect ratio, ultrawide
  included) and lists every active stolen modifier, longest timer first, with a live countdown.
  - **Readable names.** Monster affix names such as "of Venom" or "Fecund" are shown as what they do:
    "Poisons on Hit", "Increased Life", "Extra Chaos Damage", "Fire Resistant".
  - **Descriptions.** Hover a row, or click it to keep it open, for a box describing the modifier. 54 of the 115
    monster modifiers use the game's own 3.29 wording and values; the rest (skill, aura and on-death effects with no
    stat text in the game files) have short hand-written summaries.
  - **Scrolling.** Mouse wheel anywhere over the panel, the **Up** / **Down** buttons (3 rows per click), and a scroll
    bar showing where you are in the list.
  - **Close** with `Alt+H` again, or double-click the **X**.
- **Every source.** Reads the server's real stolen-modifier list, so it shows what actually grants you stats:
  Headhunter, Inspired Learning and Haemophilia, plus Replica Headhunter's magic-monster steals (tagged
  `[Replica]`). Modifiers survive area changes, as they do in game.
- **Pinned Headhunter buff.** Keeps the Headhunter buff icon in your buff bar with the total number of stolen
  modifiers as its stack count, and stops it being right-clicked away.
- **`/hh` in chat** lists your active stolen modifiers and their timers, with or without the client extender.

## Getting started

1. Install the mod from Waypoint's **Browse** panel (or from this folder), and make sure it is turned on in
   **My Mods**.
2. For the panel, run the client with **LECE** (the LocalExile Client Extender, SDK 1.2.3 or later). Without LECE
   the server half still works: use `/hh` in chat.
3. Start LocalExile and the client the usual way (`LocalExile.exe`, or `scripts/dev/live.ps1` from a checkout).
4. Equip Headhunter (or Inspired Learning / Replica Headhunter) and kill some rare monsters.
5. Press **`Alt+H`** to open the panel. Hover a row to read what the modifier does; click it to keep the
   description open (click again to close it).

The keybind can be changed in LECE's keybinds (`Client/Mods/keybinds.json`), as **Toggle Headhunter Buffs Panel**.

## Controls

| Input | What it does |
|---|---|
| `Alt+H` | Open or close the panel |
| Mouse wheel over the panel | Scroll the list |
| **Up** / **Down** | Scroll 3 rows |
| Hover a row | Show that modifier's description |
| Click a row | Keep its description open; click again to close |
| Double-click **X** | Close the panel |

## Chat commands

| Command | What it does |
|---|---|
| `/hh` | Lists your active stolen Headhunter modifiers and their timers in chat |

## Settings

None.

## Compatibility

- Needs the LocalExile change that lets mods list a player's stolen modifiers (`StolenMods.Active`), linked from
  this mod's pull request. Works on Path of Exile 3.29.3c / 3.29.3d clients.
- The panel needs LECE (client SDK 1.2.3 or later); without it, use `/hh`.

## How it was tested

Played with the real 3.29.3d client through `live.ps1` on a 3440x1440 ultrawide: killed rares with Headhunter, then
checked the panel lists the same modifiers as the server, keeps them across area changes, counts down, scrolls with
the wheel and the buttons, sits beside the minimap, and shows the right description on hover and on click.
