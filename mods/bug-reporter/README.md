# Advanced Bug Reporter (`bug-reporter`)

Dual-side LocalExile + LECE mod that provides a clean, standalone in-game ImGui modal for capturing bug report drafts or submitting bug reports directly to `LocalExile/bug-reports` via Core's `Game.BugReports` API.

## Requirements

- **LocalExile:** `0.10.0-beta` (requires Core `Game.BugReports` API)
- **LECE (LocalExile-ClientExtender):** `>=1.6.11 <2.0.0` (client half required)

## Features & Toggles

Every entry point and optional behavior can be toggled off from the **Mod Settings** section inside the Bug Reporter modal:

- **PoE HUD Menu Button (`Show "Submit Bug" in PoE HUD menu`, default: on):** Registers a `"Submit Bug"` entry in the in-game PoE HUD Menu dropdown. Toggling it off removes the entry immediately without restarting.
- **Quick-Open Keybind (`Enable quick-open keybind`, default: on, default key: `F10`):** Opens or closes the Bug Reporter modal from anywhere in-game (suppressed while typing in chat or text boxes). Persisted in `Client/Mods/keybinds.json` under `bug-reporter.open`. Supports **Rebind**, **Clear** (unbind), **Reset** (`F10`), or toggling off completely.
- **Standalone ImGui Modal:** Renders independently of the main In-Game Overlay shell (`Insert` does not need to be open). Includes:
  - **Category** selector (`gameplay`, `combat`, `quest`, `ui`, `crash`, `other`)
  - **Summary** (required, 3-200 characters)
  - **Details / Steps to Reproduce** (optional multiline input, up to 4000 characters)
  - **Save Draft** (captures report locally on the server so you can review and confirm via `/bug confirm <shortId>` or the Waypoint Bug Reports tab)
  - **Submit Bug** (captures and submits directly, returning the issue link with a one-click **Copy URL** button)
- **Optional Local-Only Screenshot (`Save local screenshot`, default: off):** When checked, captures a clean backbuffer PNG (`includeOverlay: false`) and writes it locally under the mod data directory at `Client/Mods/.data/bug-reporter/screenshots/<reportId>.png`.

## Privacy

- Screenshots are **off by default** and are **never uploaded** to the server or GitHub. They are saved strictly on your local machine so you can review or attach them manually if desired.
- Client settings are stored locally at `Client/Mods/.data/bug-reporter/bug-reporter-settings.json`.
- Keybind overrides are stored in `Client/Mods/keybinds.json`.

## Controls

- `F10` (default, rebindable): Toggle the Bug Reporter modal.
- `Escape`: Cancel active keybind capture, or close the Bug Reporter modal.
- PoE HUD Menu -> **Submit Bug**: Open the Bug Reporter modal.
