# Character Editor

A live character editor for LocalExile. With the game running, open **http://127.0.0.1:6113/**: the page shows the
equipment, flasks and inventory of the character in game.

- Click an item to edit it in the panel: base, rarity, rare name, item level, quality, states, influences, modifiers
  (value sliders, tiers, add and remove), sockets, links and socketed gems. **Save** applies it in game at once.
- Click an empty slot or inventory cell (or **+ New item**) to add a base, a unique or a gem there.
- **Maps** (Map Tier 1–16, Nightmare, Shaper Guardian, Vaal Temple) get their own rows: the chisel (Cartographer's
  quantity quality or a Maven's Chisel's Rarity, Pack Size, Divination Cards, Scarabs or Currency), the Originator's
  influence, up to five Delirium Orbs with each one's reward type (20% delirium each, as the Delirium module reads
  them), "Best tiers" and "Clear affixes"; a corrupted rare map takes four prefixes and four suffixes (8-mod).
- **Paste item**, or Ctrl+V on the page: the text the game copies with Ctrl+C or Ctrl+Alt+C over an item, matched to
  its base, rarity, sockets, influences and every modifier with its values (Ctrl+Alt+C's affix names and tiers make the
  match exact); a preview shows what each line became before the item is added.
- **No rules** allows any modifier, any value and any count; without it the base's pools, item level and the
  3 prefix / 3 suffix limit apply.
- Before the first edit after the mod loads, `data/characters.db` and `data/auth.db` are copied to
  `data/char-editor-backups/<time>/` (restore with every server stopped).

Loopback only: a request from another site is refused. Port: the `port` setting (default 6113).

## Item art

The page shows the game's own item art once it is extracted from your client: press **Extract icons** on the page
(it shows its progress; a second press only fills what is missing), or run the extractor below. Either way the art is read from your own client (read only, about 1.5 minutes, 400 MB
of PNG in `data/char-editor/icons/`, named by each art's `ItemVisualIdentity` HASH16, which items carry as their
`VisualIdentity`). From the checkout's root, with Node and `Tools/ooz` installed (the game-data extraction's setup):

```powershell
dotnet run --project ..\LocalExile-Mods\mods\char-editor\tools\IconExtractor --artifacts-path $env:TEMP\char-editor-tools
```

A second run skips the icons already there. Without them the page shows item names instead.

## Build

```powershell
dotnet build mods/char-editor/char-editor.csproj -p:LocalExileRoot=<LocalExile checkout>
```

The build goes to the checkout's `Mods/Binaries/char-editor/`, where a running Gateway reloads it.

## Limits

- Gems above their maximum level (21/20 corrupted) are not made by the server; existing ones are kept as they are.
- Abyss and delve sockets stay as the item has them.
- Stash and character stats are not edited.

## Chat commands and versions

The mod adds no chat commands. It works with LocalExile 0.7.2-beta.
