# GM Commands Plus

Extra development chat commands beside [GM Commands](../gm-commands/README.md). It is a mod of its own, so updating GM
Commands never touches it. It works in every league and lists `Game` in `depends`: it reloads whenever the Game module does.

| Command | What it does |
|---|---|
| `/quest_all [kill\|alira\|oak\|kraityn]` | Completes every story and side quest of Acts 1-10 and the epilogue, and activates every waypoint. Saved. |
| `/item_all [tab] [count]` | Fills the personal stash's special tabs (or only the one named) with every item the server can create. Missing tabs are added first. |
| `/imbue <support \| none \| list [text]>` | Imbues a support into the skill gem on the cursor, or takes it out; `list` names the supports that can be imbued. |

## /quest_all

Sets the quest flags each quest's "Quest Complete" state needs (the client's `QuestStates`, Order 0), plus the area gates
those flags stand for, as GM Commands' `/quest_preset` does for one act. Everything that follows from the flags follows on
its own: the passive, refund and ascendancy points of the quest books, the bandit's reward, Kitava's resistance penalties.

- **Bandits.** `kill` (default) kills all three lords for Eramir's reward; `alira`, `oak` or `kraityn` helps that lord. Only
  the chosen allegiance's flags are set, even where another quest's completion names a lord's reward.
- **Left out:** the Trials of Ascendancy (use GM Commands' `/trials on`), missions and league tutorial quests.
- Waypoints already active stay; every waypoint area is added and every World panel pin is visited.
- Re-enter the area or relog to see NPCs and the quest log catch up.

## /item_all

`tab` is one of `currency`, `fragment`, `essence`, `divination`, `delve`, `blight`, `delirium`, `ultimatum`, `flask`, `gem`,
`unique`, `map` (also `div`, `frag`, `gems`, `maps`, …); without it every tab is filled. The same fillers as GM Commands'
`/item_tab`:

- Currency, Fragment, Essence, Divination, Delve, Blight, Delirium and Ultimatum: without `count`, each item type's slot in
  the first tab of that type is filled as far as it holds. With `count` (at most 100000), that many **more** of each item
  type: what its slot cannot hold goes into the same slot of the next tab of that type, and when there is none the command
  adds one right after the last, named with a number ("Currency 2", "Currency 3", …). At most 5 new tabs per type a run;
  what is left over is reported. New tabs show their items after a relog. `/item_all currency 20000`.
- Flask: one of each flask and tincture base and unique flask.
- Gem: one of each gem variant, transfigured and Vaal included. A Gem tab is the client's 250 x 2 grid (500 gems) and
  there are over a thousand variants, so the rest go into further Gem tabs ("Gem 2", "Gem 3", at most 4 Gem tabs) that
  the command adds right after the last Gem tab. A gem already in any Gem tab is not added again. New Gem tabs show their
  gems after a relog.
- Unique: one of each unique in the collection tab. The Sanctum relics (Curio of …, The Original Scripture, …) are
  listed as unavailable: the server cannot create them. A Unique tab added by the command loads its pages only after
  LocalExile restarts: restart, then run `/item_all` again.
- Map: normal maps of each map base the Map tab has pages for (the 16 tier bases and the special maps), on the base's
  own six pages (the page the game puts a map dropped on the tab into). Without `count` every page of every base is filled;
  with it, until the tab holds `count` of each base (`/item_all map 3`). Unique, conqueror and guardian maps are not
  included. Relog to see them.

A missing tab is added with its plain name (at most 40 visible tabs, or `Game_STASH_TAB_CAP`); re-enter the area or relog
to see it.

A Hardcore character whose death is being recorded is refused by `/quest_all` and `/item_all`.

## /imbue

Imbuing came with the Mirage league (3.28) and left the game with it; an imbued gem keeps its support. This command gives
it back for development: hold a skill gem (not a support) on the cursor and name the support, e.g. `/imbue Lifetap` or
`/imbue power charge on critical`. The exact name comes first (with or without "Support"), then the one name that contains
the text. `/imbue none` takes the support out; `/imbue list charge` names the imbuable supports that contain "charge".

- Only the supports the client lists in `IndexableSupportGems` can be imbued (172 in 3.29.3): many supports cannot.
- The gem shows its imbued support at once. It supports the gem's skill as if linked, at level 1, wherever the gem is
  socketed.
- Needs a LocalExile that saves the imbued support with the gem (the `support_gem_index` item column) and applies it when
  it builds the skill; without that the imbue shows but is lost at the next save and does nothing.

## Versions

Built against LocalExile `v0.8.0-beta` and later `main`.
