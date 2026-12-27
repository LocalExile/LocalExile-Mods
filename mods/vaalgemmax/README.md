# Vaal Gem Max

Applies customizable guaranteed outcomes when corrupting an uncorrupted, non-mirrored, non-vestigial Skill Gem with a **Vaal Orb** (including **Hinekora's Lock** foresight previews).

## Features

- **Force Max Level +1 (`forceLevel21`):** Sets the corrupted gem's experience to `-1` (`MaxLevel + 1`, such as Level 21 for standard skill gems).
- **Force 23% Quality (`forceQuality23`):** Sets the corrupted gem's quality to `23%` on gems that support quality.
- **Convert to Vaal Variant (`forceVaalVariant`):** Converts supported gems into their matching creatable Vaal variant while preserving transfigured variant matching and gem level scaling when `forceLevel21` is disabled. Gems without a Vaal variant keep their base gem type.

While any override is active, unchecked options keep the original gem's corresponding properties. Turning off all three overrides or the master switch leaves the ordinary Vaal Orb roll intact. Changes only affect future rolls. Completed corruptions remain on the item.

## Chat Commands

Anyone can check status. Only a loopback connection on the server machine can change the shared settings in chat.

| Command | Description |
| --- | --- |
| `/vgm` | Displays current mod status and toggle states. |
| `/vgm_toggle` | Enables or disables the mod's corruption overrides. |
| `/vgm_lvl` | Toggles forced `MaxLevel + 1` (Level 21). |
| `/vgm_qual` | Toggles forced `23%` quality. |
| `/vgm_vaal` | Toggles forced conversion to the Vaal variant. |

## Settings

Configured via Waypoint or `data/mods/vaalgemmax.json`:

| Key | Type | Default | Description |
| --- | --- | --- | --- |
| `enabled` | `bool` | `true` | Master toggle for custom Vaal Orb gem corruption. |
| `forceLevel21` | `bool` | `true` | Sets corrupted gem to `MaxLevel + 1` (e.g., Level 21). |
| `forceQuality23` | `bool` | `true` | Sets corrupted gem quality to `23%`. |
| `forceVaalVariant` | `bool` | `true` | Converts supported gems to their Vaal variant. |
| `language` | `choice` | `en` | Language of `/vgm` and `/vgm_*` replies, usage and loopback errors: `en` or `zh-Hans`. The registered `/vgm` and `/vgm_*` usages, and the `/commands` help lines built from them, are English only and do not follow this setting. |

LocalExile watches `data/mods/vaalgemmax.json` and reloads the mod when the file changes; `/mod_reload vaalgemmax` also reloads it.

## Compatibility

- Compatible with LocalExile `0.7.3-beta`, `0.8.0-beta`, `0.9.0-beta`, `0.9.1-beta` and `0.10.0-beta`; live smoke-tested on LocalExile 1.0.0.

## Language

Server chat replies, usage and loopback errors default to English. Set the `language` setting
to `zh-Hans` for Simplified Chinese, or `en` for English. The settings schema offers exactly those two values; any other
tag (for example `zh-CN`, `zh-SG`, `zh-Hans-CN` or `zh-hans`) is logged and falls back to `en` when the settings are read. Saving a toggle
normalizes `language` to `en` or `zh-Hans`; because `en` is the default, `ModSettings.Saved` omits it from the saved file.
The registered usages are English only: `/vgm` and each `/vgm_*` entry, and the `/commands` help lines built from them, stay English in both modes, with an ASCII ` (` before the explanation so `ShortUsage` trims it. This is a server-only mod: only its server chat replies and errors are localized; logs and item data stay in
English, and the mod metadata in `mod.json` and `settings.json` stays English.
