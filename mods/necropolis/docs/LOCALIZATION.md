# Simplified Chinese localization

Necropolis Craft & Coffins supports English (`en`) and Simplified Chinese (`zh-CN`) as optional display languages.
The Waypoint setting `language` selects one; English is the default. The value is read by the server at load and
sent to the LECE client with every `MorgueState` message.

## Layers

| Layer | Files | What is translated |
| --- | --- | --- |
| Settings metadata | `settings.json` | Not translated. Labels and descriptions stay plain English; the `language` option values are `en` (default) and `zh-CN`. |
| Server replies | `Server/lang/zh-CN.tsv`, `NecropolisText.cs` | Chat and command replies, status toasts, NPC/dialogue hints, the visible chat preview and crafting-error display text. The table is embedded in `necropolis.dll`. |
| Server display wording | `Server/NecropolisZh.cs` | Reviewed Chinese wording for Necropolis-specific crafting stat ids, archetype names, corpse types, unique families, tag names, tier-cut hints and preview effect lines. There is no embedded game-data dump. |
| LECE client UI | `Client/lang/zh-CN.tsv`, `NecropolisClientMod.cs` | Window titles, tabs, buttons, checkboxes, sliders, tooltips, labels, hints, filter chips, auto-delete rule names, simulation wording and mod-drawn notifications. The table is embedded in `necropolis.Client.dll`. |

`NecropolisText.cs` is shared: both projects compile the same small line-based translator. The English line is the
key, optionally with `{0}` / `{1?}` placeholders (a placeholder may be repeated in a line). Lookup is exact line,
case-folded line, `{N}` pattern (values are translated recursively), then the parts of a joined line. Regular
expressions carry a timeout. ImGui ids after `##` are kept verbatim only when the client enables that mode; server
strings treat `##` as ordinary text. A line without a translation is returned unchanged and logged once (`lang
miss`), so new English wording can never silently corrupt an existing string.

## Logic and protocol boundary

Only displayed values are translated. Item, modifier, stat, filter-rule (`tag:` / `sub:`), setting and protocol
identifiers remain English/independent; numbers, weights and probabilities are untouched. `FormatStatsText` and
`HumanizeStat` always produce the English rule text; `NecropolisCoffinFilter`, auto-delete, bulk delete, tag styling,
search and sorting therefore keep reading English fields. `NecropolisZh.Humanize` is used only by the display-only
`FormatStatsTextZh`.

Wire additions are optional trailing parameters and keep older senders compatible:

- `MorgueLockerItemDto` and `MorgueGraveDto` gained `ModTextZh`; `ModText` remains the English rule text.
- `CoffinToastMsg` gained `SummaryTextZh`; `SummaryText` still drives the toast tag and English fallback.
- `MorgueStateSyncMsg.Language` remains the server setting. The new `DisplayLanguage` says which language actually
  composed this snapshot's display-only fields (archetype name, top base names, tier-cut hints, unique family,
  special effects, Reward Tray text and `StatusToast`). An older sender omits it and the client accepts `Language`.
- `MorgueRequestStateMsg.ClientCanRenderChinese` lets the client report that it cannot render Chinese because its
  font is unavailable. The server then composes the same snapshot in English for that player only, without changing
  the global setting or any other player. An older client omits it and keeps the previous optimistic behavior.

Reward Tray item names, base names and the per-modifier game description lines use the game's existing English
wording; reviewed Chinese wording covers item classes and Necropolis-specific stat lines such as `necropolis_*` modifiers.
Missing or unknown wording falls back to the English field. Monster variety ids shown in a few tooltips are game
ids. No retail Path of Exile dump, client file export, or other game-data table is committed in this mod.

## Data sources

- **Wording tables:** `Server/lang/zh-CN.tsv` and `Client/lang/zh-CN.tsv` are the reviewed English → Simplified
  Chinese source. They are compiled as embedded resources named `necropolis.zh-CN.tsv`.
- **Runtime stat wording:** `Server/NecropolisZh.cs` contains the reviewed Chinese wording for Necropolis-specific
  stat ids and small composed preview strings. It is compiled into `necropolis.dll`.
- **Terms:** official Path of Exile (Simplified Chinese) wording is used where it exists, for example 死寂亡城 / 亡城
  (Necropolis), 满载之棺 (Filled Coffin), 灵柩 (coffin/corpse), 亡城灵殿 (Necropolis Morgue), 送葬者阿利摩
  (Undertaker Arimor), 词缀等阶 (Modifier Tier Rating), 外延词缀 / 基底词缀, 破裂 / 分裂 / 镜像.
  Mod-specific names were reviewed against that vocabulary and recorded in the localization glossary.

## Fonts and rendering

In Chinese mode the client plugin loads the game's own `Art/2DArt/Fonts/hkyt.ttf` at the ImGui base size, pushes
it around every Necropolis renderer/tab callback and warms the glyphs only while one of its own elements is actually
visible. The font is a game asset resolved by the existing LECE `LoadFontFromFile` path, not copied into the mod. In
English mode the font is not loaded or pushed.

The LECE host draws tab labels and host toasts with its own font, which a mod cannot replace with its ImGui font.
Those host-owned descriptors therefore stay English. `StatusToast` is drawn by the mod's own font-pushed renderer in
Chinese mode instead of through `Toasts.Show`. All content inside the Necropolis tab/window uses the pushed Chinese font.

The Chinese glyphs are wider and taller than the font the fixed button boxes were sized for. In Chinese mode
`FitWidth` / `FitHeight` measure the label about to be drawn (`IOverlayDraw.CalcTextSize`, ignoring the `##` id)
and grow fixed-width buttons, their heights and the base-preview progress bars just enough to keep the text fully
visible. The sidebar button pair stacks onto two rows when a narrow pane cannot hold both grown labels. English
mode keeps the original dimensions.

## Fallbacks

- The English path is unchanged: `NecropolisText.T` returns its input verbatim when the language is `en`, and
  `HumanizeStat` never emits Chinese.
- If `hkyt.ttf` is missing or invalid, the client translator switches to English, reports `ClientCanRenderChinese =
  false` to the server, and accepts only snapshots whose `DisplayLanguage` is English. Chinese server-composed
  fields (`TargetCraftItemTypeName`, `TopBases`, `TierCutHint`, `SpecialEffects`, `UniqueFamily`, `RewardTray.*`,
  `StatusToast`, base/class names and toast summaries) are therefore not drawn with the Latin font. The client
  retries the font only after the raw language setting switches back to `en` and later to `zh-CN`; the English
  fallback snapshot itself never clears the unavailable state.
- Unknown stat ids fall back to the existing English humanized text.
- Without the LECE client plugin the chat and command replies still follow the setting; the 2D window is not
  available, exactly as before.

## Packaging and the client half

`mod.json`'s `nativeClient.assembly` is `necropolis.Client.dll`; a release or hand-made archive must ship it.
The repository's official release staging (`.github/scripts/build-release.ps1`) puts `necropolis.dll`,
`necropolis.Client.dll`, `mod.json`, `settings.json`, `icon.png` and `sql/` in one flat ZIP root; Waypoint copies
`necropolis.Client.dll` to `Client/Mods/necropolis/`. A manual archive must either reproduce that layout plus the
client copy step or keep the two install folders (`Mods/Binaries/necropolis/...` and `Client/Mods/necropolis/...`)
in a folder-structured package that is extracted over the LocalExile root. A package with only the server DLL is
incomplete.

Before shipping, compare SHA-256 hashes: the archive's server `necropolis.dll` with
`Mods/Binaries/necropolis/necropolis.dll`, and the archive's `necropolis.Client.dll` and `mod.json` with
`Client/Mods/necropolis/` (the installed client folder also holds the copied `mod.json`). For 1.4.12 both installed
copies should match the ZIP. A mod without `nativeClient` needs no client half, but the packaging check should
record that conclusion.

## Owner and simulation freshness (1.4.12)

`MorgueRequestStateMsg` carries a client-generated `StateToken` and monotonic `StateGeneration`; the server keeps the newest epoch and echoes token/generation on every
`MorgueStateSyncMsg` from an epoch captured at the start of that push. The client rotates both on load, area entry and unload and rejects
snapshots from an older epoch before they can change state, caches or `_ownerStateReady`. `StateGeneration` is seeded from the LECE `ReloadState` bag (plus UTC ticks and a
process-wide counter as fallbacks), so a client-only mod reload starts above the previous high-water mark. The server admits a request epoch with one atomic compare/replace; a request whose token is missing or
malformed (or whose generation is not positive) is ignored without clearing the active epoch. The token is a freshness/ordering marker, not an authentication credential.

Both halves of 1.4.12 must be installed together: `mod.json` sets `serverHalf.minVersion` to `1.4.12` and `supportsGracefulFallback` to `false`. LECE only checks
`nativeClient.sdkVersionRange`; it does not enforce `serverHalf.minVersion` at runtime. Instead, every `MorgueStateSyncMsg` from a 1.4.12 server carries
`StateEpochProtocol: 1` (`NecropolisProtocol.StateEpochProtocolVersion`). This marker is on necropolis's own channel and is the only runtime capability signal:
`ServerHandshake` is not channel-scoped, fires for other mods' replies too, and a multi-mod bridge bus may omit or replace this mod's advertised capabilities. A
legacy snapshot (missing marker, deserialized as 0) is rejected and sets the outdated-server-half warning once; the client stops issuing epoch requests until a load,
area entry or unload resets the owner, which probes again. `HandshakeCompleted` only asks for a state refresh in the current epoch; it never rotates the owner or
gates capability. An older client cannot send this epoch and its un-epoched requests are ignored by the new server.

Accepted snapshots also carry an opaque `OwnerKey` (account/league identity). A pending Auto-Delete draft
survives an area reset only when the fresh snapshot has the same `OwnerKey`; it is discarded for another
owner or when the server confirms Auto-Delete is disabled. Estimate requests carry a unique `RequestId`
which is echoed only in that request's snapshot; stale or mismatched simulations are not cached, and a
matching null/rejected response clears the in-flight wait immediately. Configuration signatures are stable
64-bit FNV-1a values over language-independent fields (including raw `ModText` and preview base data).
