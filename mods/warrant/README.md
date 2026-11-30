# Mercenary Warrant

Builds a Mercenary Warrant holding exactly the skills and supports you pick, so the mercenary that comes out of it
fights with that loadout. A warrant is the item the Mercenaries league's contracts are bought with: put one in the map
device and open a map and the mercenary appears; clicking it in a town or a hideout does nothing. The same warrant is
reusable, so it brings the mercenary back after they die.

Everything is a warrant field the server reads, so the supports are the ones you pick even when the game would not let
you socket them, and no item is faked.

## Chat commands

| Command | What it does |
|---|---|
| `/warrant <build> <level> <first> <second> <flavour> [skill[:support,support]]...` | builds a warrant and puts it in the bag |
| `/warrant list build` | the build rows: name, class, its always-taken and optional skills |
| `/warrant list skill` | the mercenary skill rows |
| `/warrant list support` | the mercenary support rows |
| `/warrant list name` | the first-name and epithet rows, and how many flavour rows there are |

Rows are the numbers the page shows. Name one skill at least; with none the build's own always-taken skills are used,
bare, so the warrant still makes a mercenary. At most twelve skills, and at most five supports on one.

```
/warrant 0 84 0 0 0 1
/warrant 6 84 12 34 5 1:2,3 7:2
```

## The page

`http://127.0.0.1:6120/` lays the command out with dropdowns: the build (with a search box), the level, the mercenary's
first name, epithet and flavour line, then a skill for each card with the supports the game data allows for it. The
preview at the bottom is the command; **Send to game** runs it, **Copy command** copies it for the chat.

- The skill search matches the English name, the Chinese name and the skill's row number; `Enter` adds the first match
  and `/` jumps to the box. The build search matches the build, its Chinese name, its class and its row number.
- **Fill from build** adds the build's always-taken skills, and its optional ones the way the game rolls them: one tier
  of each support family, weighted by level, up to the count the skill's support mode allows.
- 中 / EN switches the page; `?lang=en` pins it, and the choice is remembered.
- The header's dot is green while somebody is in game, and the only one who can be sent to.

The page is served on loopback only, refuses a request whose `Host` is another name (DNS rebinding), and refuses a
send that is not a slash command.

## Settings

| Setting | Default | |
|---|---|---|
| `port` | 6120 | the loopback port the page is served on; 6111 is the GM Web Tool's |

Editable in Waypoint or `data/mods/warrant.json`.

## Compatibility

Works with LocalExile v0.7.1-beta, the first with the Mercenaries rows the warrant reads (`MercenaryBuilds`,
`MercenarySkills`, `MercenarySupports`, `MercenaryFlavourText`) and the `MercenaryContract` item field.
