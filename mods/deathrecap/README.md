# Death Recap

A Path of Exile 2–style **Death Summary** panel for Path of Exile 1, by **shefskii**.

When you die, Death Recap summarizes monster hits, reflected and self-inflicted damage, and damage over time from the last 10 seconds in your current area. It shows damage by type and lists the ailments and debuffs active at the latest damage snapshot. Open the summary with the death-screen button or read it in chat with /recap.

## Features

- **Death-screen skull button & `Alt+D` toggle:** Opens the Death Summary window right under the Resurrect panel (rebindable in LECE keybinds as *Toggle Death Recap*).
- **Damage Taken by type:** Physical, Fire, Cold, Lightning, and Chaos bars showing taken vs. mitigated hit damage, paired with each type's DoT total (shown in the row and its tooltip).
- **Numbered, scrollable Attackers list:** Every monster that hit you in the last 10 seconds, ranked by damage dealt, with the hit count on the row and the damage-type split in the hover tooltip, mouse-wheel scrolling, and a PoE-orange scrollbar when more than 4 attackers landed hits. Damage a monster dealt back to your own hits (reflect, thorns, impales) has a row of its own marked *(reflected)*, and damage your own items or skills dealt to you is listed as *Yourself*; both can be the killing blow.
- **All ailments & debuffs:** Elemental ailments (Ignite, Chill, Freeze, Shock), alternate ailments (Scorch, Brittle, Sap), damaging ailments/DoTs (Bleeding, Poison, Corrupted Blood, Decay), and combat/ground/curse debuffs (Crushed, Maimed, Hindered, Blinded, Intimidated, Unnerved, Withered, Covered in Ash/Frost, Fire/Cold/Lightning Exposure, Curses/Marks, and hostile grounds) with percentages, stack counts, colored damage-type tooltips, and a scrollable icon strip.
- **Zero extra downloads or custom assets:** Uses only built-in PoE1 (3.29.3c/3.29.3d) UI sprites and the two small mod DLLs.
- **Graceful fallback:** Works without LECE via `/recap` in chat.

## Chat Commands

| Command | Description |
|---|---|
| `/recap` | Prints your last death summary in chat (and reopens the panel if LECE is active) |

## Controls (LECE)

| Input | Action |
|---|---|
| Death-screen skull button / `Alt+D` | Toggle Death Summary panel |
| Mouse wheel / scrollbar click | Scroll Attackers or Debuffs when the list overflows |
| Hover any row or debuff icon | View detailed breakdown tooltip |
| `Alt+Shift+D` | Toggle cursor-check debug readout in the footer |

## Requirements

- **LocalExile with the `SelfHitTaken` hook** ([LocalExile/LocalExile#2743](https://github.com/LocalExile/LocalExile/pull/2743); the versions are listed in `mod.json`): 1.4.0 reads reflected and self-inflicted damage from it. The monster hit, damage-over-time, and active-debuff hooks come from [LocalExile/LocalExile#1861](https://github.com/LocalExile/LocalExile/pull/1861). An older LocalExile needs Death Recap 1.3.8.
- **LECE (optional):** Client SDK `>= 1.6.11 < 2.0.0` on 3.29.3c / 3.29.3d for the native HUD panel; without LECE, `/recap` works in chat. The localization APIs the panel uses (`IDatTables.ActiveLanguage`, `IDatTables.GetTable`) have existed since 1.6.0; `1.6.11` is the floor this panel is built and tested against, not a localization requirement.
- **Server half 1.3.4 or newer:** `mod.json` refuses an older server half. 1.3.4 is the first server half that skips its own on-death chat line when the client half posts the summary itself (`SupportsClientChatSummary`, read from the handshake); a 1.3.0–1.3.3 server half would post a second, English line next to the client's localized one. Separately, 1.3.0 changed the recap payload on the wire — the killing blow is structured data (`kind`, `attacker`, `damage`, `type`, `amount`) instead of one preformatted string — so a 1.2.4 or older server half would fail to deserialize the notification instead of showing the panel.
  The reverse direction is handled too: the server half reads the client half's version from its handshake and only sends the
  structured payload to a 1.3.0 or newer client half; an older client half stays on chat instead of failing to parse it.

## Settings

| Setting | Default | Values | Description |
|---|---|---|---|
| `language` | `en` | `en`, `zh-Hans` | Language of the `/recap` reply and its localized usage line. The on-death summary is posted by the LECE client half (1.3.4+) in the panel language, and the `/recap` help line stays English in every mode. |

Edit it in Waypoint's mod settings or in `data/mods/deathrecap.json`; the file is watched, so a change reloads the mod. The `/recap` help line is English and is not rebuilt from this value. `settings.json` is the schema and is overwritten on update. Only `en` and `zh-Hans` are accepted: any other value (including `zh-CN`, `zh-Hant` or `zh-TW`) is rejected and reset to `en`.

## Language

Server chat replies default to English; `"language": "zh-Hans"` switches them to Simplified Chinese. Logs and packet labels stay English in both modes.

The panel follows the **game client's** detected language instead of the server setting, so a Chinese client shows a Chinese panel even on a server set to `en`. Detection reads the client's `BaseItemTypes` table and caches the answer; while the tables are not loaded yet (or an attempt throws) it retries at most once every 2 seconds and shows English meanwhile, and repeated fruitless attempts latch English for the session.

- **Simplified Chinese only.** A Traditional Chinese client falls back to the English panel (there is no `zh-Hant` translation), and so does an unrecognized client language.
- **Monster names:** the panel and the LECE on-death chat line both map each attacker's English variety name through `MonsterVarieties` in the client language, so `Hillock` reads `西拉克`. Without the client half, the server's own chat line uses `Server/NamesZh.cs`, a copy of the client's Simplified Chinese monster names (keyed by the English variety name); an attacker not in that table keeps its English name.
- **Damage-type colours** are applied to both English and Simplified Chinese tooltips.
