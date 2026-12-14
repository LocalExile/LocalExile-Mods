# Official mod translations for Waypoint

[waypoint.json](waypoint.json) supplies Simplified Chinese and Russian translations
for English text missing from [Waypoint](https://github.com/LocalExile/Waypoint)
at revision `28200dc`. It covers mod names and descriptions, league text, setting
labels, descriptions, units and choices. Entries already shipped by Waypoint are
omitted. Identical English text uses one translation across mods.

## Import into Waypoint

From a Waypoint checkout with this repository beside it, run the
[Waypoint translation tools](https://github.com/LocalExile/Waypoint/blob/main/docs/localization.md)
and review the resource diff before building the launcher.

```sh
python tools/add-translations.py ../LocalExile-Mods/localization/waypoint.json
python tools/missing-translations.py
git diff -- src/Launcher.Core/Resources
```

The importer can update existing translations. When importing into a newer
Waypoint revision, check the diff for text already translated upstream.
Waypoint embeds the resources at build time. Installing a mod alone leaves
the launcher, in-game panels and chat language unchanged.

## Updating the batch

Use the exact English display string as the key, including case, punctuation
and spacing. Read names and summaries from the manifests and follow nested
groups, list items and map values in `settings.json`. When a choice has no label,
Waypoint displays its value. Translate that display text only. Keep saved values,
command syntax, paths and placeholders intact.

Each entry needs both `zh-CN` and `ru`. Keep keys sorted and check the import
with Waypoint's `tests/Launcher.Checks`. Its format checks parse every string
as a .NET composite format, so spell out literal braces in setting labels.
