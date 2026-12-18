# WASD Movement

Move your character with **W A S D** instead of clicking, so the mouse cursor stays free to aim skills, hover items and
interact. The mod works in both of the game's network modes, **Lockstep** and **Predictive**. It can also turn your
character to face the cursor, as in Path of Exile 2.

> **Experimental.** WASD movement in a game built for click-to-move has rough edges; see
> [Known issues](#known-issues). To go back at any time, press **F7** (Click to Move) or disable the mod in Waypoint:
> your keybinds go back to how they were.

This is a client mod for [LocalExile-ClientExtender (LECE)](https://github.com/LocalExile/LocalExile-ClientExtender).
It sends the same movement packets that the game's own click-to-move sends, so the server needs no special rules and
every league works as normal.

## Turning the modes on and off

The mod adds a third choice to the game's **Input Method**: **WASD**, **Click to Move** (the game's normal mouse
movement) and **Controller**.

| To do this | Do this |
|---|---|
| Choose the input method | **Options > Input > Input Method**, at character select. The choice is locked while you are in an area, so pick it before you log in. |
| Switch between WASD and Click to Move in game | Press **F7**. A toast confirms the new mode. Rebind F7 under **Options > Input** ("Toggle WASD Movement"). |
| Play with a controller | Choose **Controller** in **Options > Input > Input Method** with a controller connected. WASD is off in this mode. |
| Use Lockstep or Predictive | Use the game's own network mode setting. The mod detects which mode the client is in and adapts on its own. |
| Turn cursor facing or the F skill key on or off | Press **Esc**, click **Mods**, and open **WASD Movement**. Cursor facing starts on and the F skill key starts off; changes apply at once. |
| Turn the whole mod off | Disable **WASD Movement** in Waypoint. Your skill-bar key goes back to W. |

Your choice is remembered between sessions.

## Controls in WASD mode

- **W A S D** move relative to the camera; two keys together move diagonally.
- **Your W skill slot can move to F** (off by default). W is now a movement key, so with **Move the W skill key to F**
  turned on, the mod rebinds the game's W skill-bar key to **F** in WASD mode, and the skill bar label shows F. If F was already bound (by default to key pickup), the two keys swap. Back in
  Click to Move, both return to how they were. Only bindings the mod moved itself are touched; your Ctrl+W slot is not.
- **Skills, loot and NPCs** work as normal with the mouse. While you cast, attack or use a movement skill, WASD pauses
  and then picks up again the moment the skill ends.
- **Ctrl and Alt shortcuts** (such as Alt+D or Ctrl+W) are never taken over.
- WASD pauses while a panel that needs the mouse is open: the stash, vendors, trade, the passive tree, the crafting
  bench, the map device and similar windows. It also pauses while you type in chat.

## Settings

The two toggles are in the in-game mod menu (**Esc > Mods > WASD Movement**) and apply at once:

| Setting | Default | What it does |
|---|---|---|
| **Face the cursor** (`faceCursor`) | on | Your character turns to face the cursor while standing and walking. This is visual only. |
| **Move the W skill key to F** (`skillKeyOnF`) | off | Moves the W skill-bar key to F in WASD mode. Turning it off puts it back on W. |

The rest are saved in `Client/Mods/.data/wasd/user-settings.json` and read when the client starts.

| Setting | Default | What it does |
|---|---|---|
| `enabled` | `true` | WASD (`true`) or Click to Move (`false`). F7 and the Input Method dropdown change it. |
| `facingTurnSpeed` | `24` | How fast the character turns toward the cursor, in radians per second. |
| `stepCells` | `7` | Lockstep: how far ahead each movement order reaches (5–30). Lower stops sooner; higher holds speed better under lag. |
| `updateIntervalMs` | `30` | Lockstep: how often a held direction is refreshed, in milliseconds (16–120). |

The other fields in the file (`skillKeyMovedActions`, `skillKeyDisplacedActions`, `facingTurner*`) are kept by the mod
itself; leave them as they are.

## Working within Path of Exile 1

Path of Exile 1 was built around click-to-move, and some of what a WASD game offers depends on content the client does
not have. The mod works within those limits rather than around them:

- **No strafing or backpedal animations.** The client has a single forward run cycle. When you face the cursor while
  moving away from it, the character keeps the forward run animation. Directional movement animations would need new
  art, which a mod cannot add.
- **Movement skills aim at the cursor.** Dashes, blinks and leaps go where the game sends them, toward the cursor, rather
  than in the direction you hold.
- **Responsiveness follows the network mode.** In Lockstep, every movement order is confirmed by the server, so
  responsiveness depends on the server's frame rate. In Predictive, the client waits for the server to acknowledge each
  movement order. The mod sends orders as early and as often as each mode allows.
- **Cursor facing is cosmetic.** It turns the character model only; the direction your skills fire is still decided by
  the game, as it always is.

## Known issues

- **Movement skills feel heavier than with click-to-move.** WASD pauses for the length of the skill and then resumes,
  so chaining a dash straight into walking has a short gap.
- **Lockstep can stutter** when the server is under load, because every step waits for the server.
- **Frostblink (and other blinks) aimed into a corner** can occasionally do nothing and show no cooldown.
- **No strafe or backpedal animations** (see below).

### Reporting a problem

Open an issue with your client version (3.29.3c or 3.29.3d), your network mode (Lockstep or Predictive), the skill or
situation involved, and the file `logs/nativemods-shim.log` from the session where it happened.

## Compatibility

- LocalExile 0.8.0-beta, with LECE (client SDK 1.6.11 or newer).
- Path of Exile clients 3.29.3c and 3.29.3d. The skill-key swap, the Input Method dropdown's Controller switch and cursor
  facing check the client's code before they run; on a build where it does not match, that feature turns itself off and
  WASD movement keeps working.
- No chat commands. The server half is empty: everything runs in the client.
