# Deposit All

Stand at your stash and type `/deposit`: everything in your main inventory that belongs in a special stash tab goes
there in one go, the same as a Ctrl + click on each item. That covers currency, fragments (scarabs included), divination
cards, essences, gems, flasks and the league tabs (Delve, Blight, Delirium, Ultimatum).

- Gear, and anything no chosen special tab holds, stays in your inventory.
- Items on the keep list stay (by default Portal Scroll and Scroll of Wisdom, so you keep your scrolls).
- A stack that doesn't fit stays, or the part of it that doesn't fit.
- Items go to the first special tab of their kind. Affinity tags set on normal tabs in the tab settings are not used.

Enable it with Waypoint or `/mod_enable deposit`.

## Chat commands

| Command | What it does |
|---|---|
| `/deposit` | At your stash: sends the items to their special tabs |
| `/deposit keep` | Lists the items `/deposit` leaves in your inventory |
| `/deposit keep add <item>` | Keeps this item too (exact name, e.g. `Orb of Transmutation`) |
| `/deposit keep remove <item>` | Takes it off the keep list |

## Settings

Editable in Waypoint's Mods panel, or in `data/mods/deposit.json`:

| Setting | Default | What it does |
|---|---|---|
| Items to keep (`keep`) | Portal Scroll, Scroll of Wisdom | Exact item names or metadata ids that stay in your inventory |
| Tabs to fill (`tabs`) | all | Which special tabs it fills: currency, fragments, cards, essences, gems, flasks, league |
| Language (`language`) | `en` | Language of `/deposit` chat replies, usage and error messages, and command help text: `en` or `zh-Hans` |

## LocalExile versions

0.6.0-beta, 0.6.1-beta, 0.7.0-beta and 0.7.1-beta.

## Language

The `/deposit` chat replies, usage and error messages, and the command help text default to English. Set the
`language` setting to `zh-Hans` for Simplified Chinese, or `en` for English. The settings schema offers exactly those two
values; any other tag (for example `zh-CN`, `zh-SG` or `zh-Hans-CN`) is logged by `ModSettings` and falls back to
`en` when the settings are read. This is a server-only mod: logs stay in English. Edit the setting in `data/mods/deposit.json` (not the schema
`settings.json`); LocalExile watches that file and reloads the mod when it changes, and `/mod_reload deposit` does the
same. Both the command help text and chat replies refresh on the next load or reload; chat replies also read the current
settings on every call. `/deposit keep add|remove` saves the settings back; the mod normalizes an unrecognized
`language` value to `en`, and `ModSettings.Saved` omits values equal to their default, so `en` is not written back.
(`ModSettings.Saved` itself throws `ArgumentException` when handed an invalid schema value.)
