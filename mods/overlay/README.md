# In-Game Overlay (`overlay`)

Dual-side Dear ImGui + ImPlot in-game overlay and shared **Mod-Tab Hub** for LocalExile, powered by **LocalExile-ClientExtender (LECE) 1.6.0+** on DirectX 12 (Windows) and Vulkan (Linux/Proton).

Unmodified clients receive zero custom overlay packets and can still run `/overlay` in chat for a quick area/position summary.

The connection notification identifies the running LocalExile Gateway. Open **Status** for the server build,
network mode observed by the server, PoE build, LECE SDK and overlay version. Packaged releases show their
version. A playtest launcher can supply the revision and local changes. An unstamped local build shows
`development build`. Network mode stays unconfirmed until the server observes a mode-specific message.
Older server overlays never report it.

## Hotkeys

- **`Insert`** — Toggle overlay window open/closed (game input pauses only when the overlay wants mouse/keyboard; held keys always release cleanly)
- **`Home`** — Capture snapshot bundle (`snapshots/<timestamp>/screen.png`, `state.txt`, `log.txt`)
- **`Ctrl+P`** — Search pages and commands. Commands this server does not accept from you are listed with the reason
- **`Ctrl+F`** — Focus the filter box of the page, or the page list where the page has none
- **`Ctrl+PageUp` / `Ctrl+PageDown`** — Cycle the tabs of a page that has tabs, otherwise the sidebar pages
- **`Escape`** — Close palette or cancel hotkey capture

## Pages

- **PLAY:** `Status`, `Player` (`Overview`, `Stats` with 3 s change highlights, `Actions`, `Quest Flags`), `Entities`
- **MODS:** Shared Mod-Tab Hub. Any LECE 1.6.0+ mod calling `context.Game.Overlay.RegisterTab(...)` shows up here automatically without referencing this mod. The group is hidden while there are none
- **DEBUG:** `Debug` (`Help` with searchable forms generated from `Program.CommandUsages()`, including `gm-commands`; `Console` with history and Tab completion; `World`; `Character`), `Minimap` (chunked compressed server walkable grid, drag pan, wheel zoom, right-click teleport), `Sync` (client and server position drift chart)
- **RESEARCH:** `Packets` (S→C opcode counters and notes saved to `packet_notes.tsv`), `Capture checklist` (built-in sample and `checklists/*.json`, bindable pass-through hotkeys, `markers.jsonl`, compact click-through HUD strip while the overlay is hidden), `Timing` (frame ms, server work per frame, pkt/s chart)
- **Footer:** `Log` (merged native and managed ring), `Settings` (UI scale, opaque background, checklist HUD, and the server permissions and file locations in use)

Sidebar groups fold. The overlay remembers the open page, the tab of each page, folded groups and panel sizes in `overlay-settings.json` and `imgui.ini`.

A page or button that cannot work right now stays visible and says why: no server overlay, connection still being set up, server stopped answering, server overlay too old, turned off in the server settings, or account not on the list. `Entities` and `Minimap` say above the list or map why teleporting is off. The server checks every request itself. The overlay never sends a refused command through chat instead.

### Player → Overview

Compares what the client shows with what the server last reported, with the age of the server's values. A difference is only marked after it has lasted a second, because the server's values are always a little old and Predictive mode moves the character before the server answers. The input rows cover mouse buttons and the default skill and movement keys. Keys are hidden while you type.

### Player → Actions

A list of your character's own actions, newest first, bounded to the last 5,000 rows.

| Shown | Where it comes from |
|---|---|
| Exact start, end and "never started" rows | The client itself, on LECE builds with player action events and PoE 3.29.3d |
| Start and end rows with "Client: looked at once per frame" above the list | Frame-by-frame sampling on other builds. Very short actions can be missed, how one ended is unknown, and refused or never started actions are not seen |
| Server column | The server half's own record of requests received and starts sent, matched by the action number both sides share |

- `Finished` means that the animation reached its end by itself. It does not mean that the skill hit. `Replaced`, `Interrupted` and `Stopped` actions may still have hit.
- Holding the button starts a new walk 20 to 30 times a second, even against a wall. The list shows one start and one end for the whole walk. `Every step` shows them all where the client reports the actions itself.
- `Instant` rows come from the server half alone: instant skills such as Frostblink take none of the client's action slots. The row says whether the server used the skill or only received the request, for example during its cooldown.
- `got it, no start` is not always a refusal. In Predictive, the server never tells your own client about the start of Leap Slam, Whirling Blades or Shield Charge.
- When the client refuses the key press itself, for example without mana, it creates no action and nothing is listed.
- In Lockstep the key press carries no action number, so the request time is matched by skill and time and marked with `~`. If you ask for the same skill twice before it starts, the later request counts.
- `Freeze` stops the list while recording continues. `Clear` empties it.
- Recording starts when the page is first opened. `Keep recording when closed` on the page decides whether it goes on while the page is closed. The server half records only while an overlay asks and stops five seconds later.

## Server Permissions (`settings.json`)

Edit through Waypoint or `data/mods/overlay.json`:

- `allowGmActions` (default `true`)
- `allowWorldTravel` (default `true`)
- `allowCharacterEdits` (default `true`)
- `allowMinimapTeleport` (default `true`)
- `allowPacketCounters` (default `true`)
- `allowActionTiming` (default `true`): each player can see when the server received and started that player's own actions. This and the packet counters look at every message the server sends. With both off, the overlay looks at none of them
- `syncIntervalMs` (`50..5000`, default `200`)
- `allowedAccounts` (optional comma-separated allowlist; empty = all accounts for solo local play)
- `language` (`en` default, or `zh-Hans`; exact values only, other tags are rejected and fall back to `en`)

## Opt-In Loopback Playtest Control

This mod opens **no** sockets. When launching the client with `LECE_CTL_PORT=<port>`, LECE itself hosts an authenticated `127.0.0.1` JSON control server and delegates `results`, `packets`, `drift`, `pages`, `navigate`, `actions`, and `cmd` actions to this mod via `IOverlayService.RegisterControlAction`.

- POST `/action/cmd` with `{"command":"/overlay"}`. A queued command returns `{"queued":true,"requestId":1,"command":"/overlay","via":"overlay_bridge"}`. Match the ID in `/results` (latest 40 entries) for the server's `ok` result. A `chat_fallback` entry has `"status":"sent"` and `"ok":null` because chat provides no acknowledgement. A failed send returns `queued: false`. While the overlay is connecting, has lost the server (noticed within about ten seconds while hidden, later with a `syncIntervalMs` above 2000) or is not allowed to run commands, the answer is `"error":"not_allowed"` with the `reason`, and nothing is sent. An area transfer can close the connection before a reply arrives.
- `/action/pages` lists every page with `available` and, if not, the `reason`. POST `/action/navigate` with `{"page":"player.actions"}`. Earlier page names still work. Unknown names return `unknown_page`.
- `/action/actions` returns the newest action rows. The body can hold `limit`, `record` and `clear`. `record` starts or stops recording at once, whether or not the page is open. That holds until the page is next opened, which starts recording again and brings `Keep recording when closed` back into effect. Changing that box also ends a start asked for here.
- `/action/packets` requests fresh counters and returns the latest cached snapshot with `receivedUtc` and `ageMs`. Poll again for the asynchronous reply. Before the first snapshot, `available` is false and `ageMs` is null.
- `/action/drift` samples only after both positions stay still for 200 ms. Check `stationary` before interpreting the last sample. `serverAgeMs` is the age of the server position, up to about two seconds while the overlay is hidden, or `syncIntervalMs` if that is longer. `markers.jsonl` and `state.txt` record it too. The history and peak reset on area changes or when posting `{"reset":true}`.
- The hidden checklist HUD defaults to off. Enable it in Settings or on the Checklist page.

## Language

The server setting defaults to `en`. Set `language` to `zh-Hans` for Simplified Chinese, or keep `en` for English; only those two exact values are accepted by the settings schema. This setting covers the `/overlay` chat reply and the overlay bridge's command messages (empty or blocked command, unknown command, no-output note, error lines and the truncation marker). The registered `/overlay` usage line stays English in every mode. Action acknowledgements for world/character actions, packet descriptions, minimap marker labels and logs stay English-only.

The in-game overlay window follows the game client's detected language separately from the server setting and falls back to English for other languages. Its built-in tabs, sidebar, HUD strip and toasts switch to Simplified Chinese when the client reports a Simplified Chinese language, or when its localized currency names identify Simplified Chinese without Traditional Chinese or Kana/Hangul text. Third-party mod tabs drawn inside the overlay use their own fonts and text.
