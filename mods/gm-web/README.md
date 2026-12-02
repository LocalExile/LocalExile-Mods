# GM Web Tool

Serves [gm-commands](../gm-commands/)' commands as a browser page at http://127.0.0.1:6111/: pick a command and it
runs in game, without typing it in the client's chat. One machine only — the page is served on 127.0.0.1, and a
request body that is not a slash command is refused. A request from another site (another `Host` or `Origin`) is
refused too, so a web page open in the browser cannot run commands in game.

On the same port, `/trade` serves a trade house for the character in game — [its own section](#the-trade-house)
below. The trade house needs LocalExile 0.7.1 (the item rolls' corrupted implicit pool, the forbidden jewels table);
the command page works on every listed version.

- The tabs search everything the commands resolve, with a button per row: the areas `/goto` finds, the monsters
  `/spawn_mob` can create, every base type and unique `/item` gives, every gem `/gem` takes with its level and quality
  boxes, and every jewel the jewel commands make — `/unique_jewel`, `/radius_jewel`, `/timeless`, and the three
  `/cluster_jewel` sizes, each row carrying the command that makes it. `GET /names` builds those tables from the
  server's own catalogs, in English — nothing is read from the client.
- The In-area TP tab lists the current area's targets — monsters, NPCs, exits, the waypoint, the captured objects —
  the same candidates in-game `/tp list` shows, and one click teleports (`GET /tp`).
- Quick buttons for the everyday commands (heal, kill, ascendancy points, waypoints…), and a command bar that runs
  any slash command. The header shows who is in game (`GET /online`).

## How a picked command runs

The way typing it in the client's chat does: on the online player's connection, through the same command table the
chat path builds (`Program.Commands`), under the frames gate. Its reply goes to the in-game chat, so the result of
a picked command is seen in game. With nobody in game `/run` answers 503.

## The fuse: a snapshot before a command

A command that goes wrong — a `/roll` on the wrong item, a `/set_level` on the wrong character — is only undoable if
the saves from before it still exist. So the first command of a window snapshots them first:

- `data/characters.db` and `data/auth.db` are copied into `data/gm-backups/<yyyyMMdd-HHmmss-fffZ>/` (UTC) through
  SQLite's own online backup API, so the copy is consistent while the server keeps writing. The server writes the
  progress it holds in memory first, so the copy is of now and not of when the players entered their area. It is as
  large as the databases. A `manifest.json` beside them records the stamp, when it was taken and the files it holds.
- One snapshot serves every command for `fuseMinutes` (10 by default), so a run of twenty commands writes one folder
  rather than twenty. The header shows which snapshot is in force and how long is left; clicking it takes one now.
- `keep` older snapshots are kept (12 by default), the rest are removed. Nothing else is ever deleted: a
  snapshot's folder renamed to something else is yours to keep.
- A snapshot that fails does not stop the command: the failure is logged and the command runs, so a full disk cannot
  lock the panel. `fuse` off in the settings turns the whole thing off; `POST /fuse` snapshots on demand either way.

To go back to a snapshot, stop every server (the Gateway and Auth both hold the files), delete `characters.db-wal`,
`characters.db-shm`, `auth.db-wal` and `auth.db-shm` from `data/` where they exist, then copy `characters.db` and
`auth.db` out of `data/gm-backups/<stamp>/` back into `data/`. Do not skip the delete: SQLite would replay an old `-wal`
into the restored database and corrupt it. Snapshots are of the saves only — the client's own files are not touched.

## The trade house

`/trade` on the same loopback serves a trade house for the character in game, a page in Chinese like the command
page's, in the shape of the real thing: your own listings that sell to buyers who take their time, a market of other
players' items to search, and a bargain bin — everything paid in the character's own chaos.

### Selling

The bag lists the character's inventory (a currency held in the stash counts toward its balance). An item goes up
for 1–9999 chaos or divine — the two currencies the trade house prices in, divine at its live rate from the
Currency Exchange's own file — with at most 40 listings at once. A socketed gem has to come off first; a stack
cannot be listed. Behind the price box sits a suggestion scored from the item itself — the tiers of its affixes,
all affix slots filled, the item level — and a buyer's patience follows the asking price against it: near the
suggestion one comes in 30 seconds to 3 minutes, twice it over in 2–12 minutes, four times over in 10–60 minutes,
six times over in 1–4 hours, and past that nobody ever buys. The item leaves the bag when the listing is written;
when the buyer's patience runs out, the next request settles the sale — the payment lands through the world's own
currency pipeline, and the in-game chat reports the sale. A cancel takes the item back instead. The listings live in
`data/trade-listings.json`, so a restart or a hot reload loses nothing.

### The market

The search is the official trade site in miniature: a class and base, an item level, rarity, quality, synthesised
bases, corrupted items with a chosen corrupted implicit, and any number of affix lines with minimum rolls — rare
prefixes and suffixes, a unique's affixes, veiled and essence specials, synthesis implicits. The market it searches
is stocked from the seed in the page by a deterministic generator built on the game's own catalogs and rolls, so the
same seed and filters always show the same items. Buying one charges chaos — bag and stash together — and pays and
delivers in one commit under the frames gate, so a refused buy (not enough chaos, no room in the bag) changes
nothing.

### The bargain bin

A seed's batch of twelve identified rares — four to six affixes, item level 60 to 100 — priced five to eight chaos
by affix count. Cheap rolls for a new character; the next seed rolls the next batch.

## Endpoints

| Request | Answer |
|---|---|
| `GET /` or `/index.html` | the page (`gm.html`) |
| `GET /online` | the name of the character in game, or empty |
| `GET /names` | the search tables: `{area, mob, item, gem, jewel}`, rows of `[cn, hans, en, id, command]`, a gem's also with its highest level |
| `GET /tp` | the current area's teleport targets |
| `GET /ping` | `{ok, version, port, mod, game, fuse:{on, strict, stamp, age, window, bytes, where}}` — `age` and `window` in seconds |
| `POST /fuse` | takes a snapshot now: `{ok, stamp, bytes, seconds, where}` |
| `POST /run` | runs the body as a slash command: `{ok, ran, fuse, fuseError, stamp, game}`, `fuse` one of `off`, `fresh`, `reused`, `failed` |
| `GET /trade` | the trade page (`trade.html`) |
| `GET /trade/state` | the character's balances, the currencies it prices in, and its listings |
| `GET /trade/inventory` | the bag the trade page consigns from, each item with a suggested price |
| `POST /trade/sell` / `POST /trade/cancel` | list an item in chaos or divine / take a listing back |
| `GET /trade/classes`, `/trade/bases`, `/trade/lines`, `/trade/synthlines`, `/trade/corruptionlines`, `/trade/uniquelines` | the catalogs the market's filters are built from |
| `POST /trade/search` | searches the seeded market with the page's filters |
| `POST /trade/search/buy` | buys one of the results, charging chaos |
| `GET /trade/bargain` | the bargain bin of a seed: twelve cheap rares |
| `POST /trade/bargain/buy` | buys one of them, charging chaos |

## Settings

`settings.json`, editable from Waypoint's Mods page or by hand in `data/mods/gm-web.json`:

| Setting | Default | What it does |
|---|---|---|
| `port` | `6111` | the loopback port the page is served on; set another one to run a second page beside this one |
| `fuse` | `true` | snapshot the saves before the first command of a window |
| `fuseMinutes` | `10` | how long one snapshot serves the commands after it; `0` snapshots before every command |
| `keep` | `12` | how many snapshots to keep, oldest removed beyond this |

## The page

`gm.html` ships with the mod. A `gm.html` in the LocalExile folder takes its place, so a server can carry its own
page — another language, other buttons — without touching the mod. The trade page (`trade.html`) works the same
way.
