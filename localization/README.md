# Official mod translations for Waypoint

[waypoint.json](waypoint.json) contains the 112 display strings missing from
[Waypoint `7ac4617`](https://github.com/LocalExile/Waypoint/tree/7ac46170e949d95e84facd36c02c5f7ac4a4783e)
for the 44 official mods at `a490306`. Each source has Simplified Chinese and
Russian translations. The batch omits the earlier 257 translations shipped in
[Waypoint #92](https://github.com/LocalExile/Waypoint/pull/92).

| Mod | New or revised display strings |
| --- | ---: |
| Unique Collection Tracker | 54 |
| Socket Control | 24 |
| Mirage | 21 |
| Forbidden Crafting | 10 |
| Endless Strand | 3 |

Waypoint looks up the exact source text. A revised description can fall back
to English even when the title still appears in the selected language.
Some sources already contain two languages. Keep the whole source as the key
so the launcher can show the selected translation.

## Import into Waypoint

From a Waypoint checkout with this repository beside it, run the
[translation tools](https://github.com/LocalExile/Waypoint/blob/main/docs/localization.md)
and review the resource diff before building the launcher.

```sh
python tools/add-translations.py ../LocalExile-Mods/localization/waypoint.json
python tools/missing-translations.py
git diff -- src/Launcher.Core/Resources
```

On the revision above, each catalog gains 112 entries with no overwrites.
On newer revisions, check for translations already present before importing.
Waypoint embeds its resources at build time. Installing a mod alone leaves
the launcher, in-game panels and chat language unchanged.

## Updating the batch

Read titles and descriptions from mod and league manifests. Follow nested
groups, list items and map values in `settings.json`. Include labels, units,
descriptions and choices. When a choice has no label, Waypoint displays its
value. Preserve saved values, command syntax, stat IDs and placeholders.

Keep English source keys sorted and unique, with both `zh-CN` and `ru`.
Validate the import with Waypoint's `tests/Launcher.Checks` and compare the
catalogs with the mod declarations. The launcher's source scan alone cannot
detect new display strings from external mods.
