# Atlas Ascendancy: design plan

Code links point to LocalExile `main` at
[`b9aeb7736`](https://github.com/LocalExile/LocalExile/tree/b9aeb7736b14246a2951a95457ce2bc8053192de) and to LECE
1.8.1. Items marked "spike" can only be answered by a live 3.29.3d client.

## 0. Summary

- The Atlas ascendancy is a **separate system**. It never changes the character's ascendancy or Bloodline, never takes
  Labyrinth or Atlas passive points, and is not tied to the character's class.
- It **looks and works like a normal ascendancy**. The Atlas passive tree gets an ascendancy button, like the character
  tree. The button opens a round panel with a background, nodes and an "Atlas Ascendancy Points: N" counter. Nodes are
  allocated and refunded by clicking, like any passive.
- Choice and progress are stored **per account, per league**, like Atlas progress itself
  (`IPlayerWorld.AccountData`, [IPlayerWorld.cs:91](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/src/GameServer.Gateway/Modding/IPlayerWorld.cs#L91)).
- **At most 4 points:**
  - 2 for completing the Atlas (100/100 bonus objectives);
  - 1 for all 5 Nightmare/T17 bonus objectives (proposed);
  - 1 for holding all 4 Voidstones (proposed).
- After completing the Atlas, opening the Atlas shows a **choice between two Atlas ascendancies**, like the Labyrinth
  selection window.
- **This cannot be done natively without LECE and LocalExile changes.** It needs a few general LECE features (appending
  `Ascendancy` rows, an "Atlas ascendancy context" for the ascendancy panel, a separate point counter, the selection
  window), two or three general server hooks, and this mod with its own art.
- A short **spike on 3.29.3d comes first** (section 8). It shows whether the Atlas mode of `PassiveSkillTreeUI` can draw
  an ascendancy panel at all, which decides most of the LECE cost.

## 1. What "separate" means: invariants

| # | Rule | Why |
|---|---|---|
| 1 | The character's ascendancy and Bloodline never change | The server stores the character's choice on its own (`CharacterSaves.ChangeMainAscendancy`, [Progression.cs:3614–3638](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/Game/Passive/Progression.cs#L3614-L3638)) |
| 2 | A separate pool of 0–4 points, not Atlas points and not Labyrinth points | Bloodline counts its points together with the character's ascendancy (`MainAscendancy.EarnedPoints + descendancyPoints`, [Progression.cs:4121](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/Game/Passive/Progression.cs#L4121)). The Atlas ascendancy must **not** do that. `AtlasPointRules.PointsHook` and `GameEvents.AtlasExtraPointsSpent` change or deduct native Atlas points, so they do not fit either |
| 3 | Atlas ascendancy nodes are not stored in the native preset node list | The server budgets presets as `nodes.Count + extraSpent` ([AtlasModule.cs:1560](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/World/Atlas/AtlasModule.cs#L1560)), so ascendancy nodes would eat Atlas points |
| 4 | The choice is per account and league; allocations are per Atlas preset (I/II/III) | Atlas presets are account-level, and players treat each tab as its own build |
| 5 | Effects apply only to maps the owner opened | The whole Atlas works this way (`GameHooks.MapAtlas` builds map stats from the opener's nodes, [GameHooks.cs:54](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/Game/Modding/GameHooks.cs#L54)) |
| 6 | Saves hold string Ids only, never row numbers | Rows appended through LECE move when other mods append rows. The server already does this for ascendancies: "Table rows ... are deliberately not save identifiers" ([AscendancyCatalog.cs:59](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/src/GameServer.Gateway/Player/AscendancyCatalog.cs#L59)) |
| 7 | Without LECE, or on 3.29.3c, nothing breaks | Effects run on the server; chat commands replace the interface |

## 2. Player flow

1. **Before unlocking.** The Atlas tree shows a disabled ascendancy button with a tooltip such as "Complete the Atlas:
   87/100 bonus objectives". Hiding the button until unlock is possible, but a disabled button explains the system.
2. **Unlocking.** The player completes the 100th bonus objective. The server grants 2 points, sets `pendingChoice` and
   posts "Atlas Ascendancy available: open the Atlas" in chat.
3. **Choice on opening the Atlas.** LECE sees the Atlas screen open and asks the server whether a choice is pending. If
   so, a Labyrinth-style window opens: two illustrations, names, descriptions and a "Choose" button, then a confirmation
   that states the price of changing later.
   - "Later" closes the window. The Atlas map then shows a "Choose your Atlas Ascendancy" beacon through the existing
     Atlas Widgets API (`RegisterBeacon`), and the window opens again on every Atlas visit.
4. **After choosing.** The Atlas tree's ascendancy button is active, as in the character tree. It opens the panel with
   the chosen background, nodes and "Atlas Ascendancy Points: 2".
5. **Allocating.** Click to allocate. Refunds work like Atlas nodes: Orb of Unmaking or Atlas respec points
   (`AtlasRespecPoints`). The start node is free and always allocated.
6. **Presets I/II/III.** Switching the tab shows that tab's allocations. The chosen ascendancy is shared by all tabs.
7. **Changing the ascendancy.** Allowed for a price: full refund on all tabs plus, for example, 10 Orbs of Unmaking or
   gold. The selection window then opens again.

## 3. Points: at most 4

| Point | Condition | How it is counted | Status |
|---|---|---|---|
| 1–2 | 100/100 regular map bonus objectives | `AtlasProgress.BonusCompleted(AccountData).Count >= 100` ([AtlasProgress.cs:90](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/World/Atlas/AtlasProgress.cs#L90), `MapCompletionPoints = 100` at [AtlasModule.cs:14](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/World/Atlas/AtlasModule.cs#L14)) | requested |
| 3 | All 5 Nightmare/T17 bonus objectives | the cap already exists: `NightmareMapPoints = 5` ([AtlasModule.cs:15](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/World/Atlas/AtlasModule.cs#L15)) | **recommended** |
| 4 | Hold all 4 Voidstones | Voidstones exist: 4 slots, `VoidstoneDeltaMessage` ([AtlasProgress.cs:268](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/World/Atlas/AtlasProgress.cs#L268)) | **recommended** |
| (alt.) 4 | Kill N uber bosses | `KillContext` in the mod, one-time flags | alternative |
| (alt.) 3/4 | A custom "Atlas Trial" map, like the Labyrinth | new content | expensive, later |

Both recommended conditions are "beyond 100% Atlas", so the theme stays about mapping rather than boss kills. Rules:

- **Points are derived from state, not added by events.** The count is recomputed on login, on opening the Atlas and
  when a condition is met. That rules out double grants, and accounts that already have 100/100 get their points as soon
  as the mod is installed.
- One-time achievements, such as "has held 4 Voidstones" or kills, are stored as monotonic flags. If the condition can
  later be lost, the point stays.
- If earned points drop below spent points (for example, league progress was reset), the most recently allocated nodes
  are refunded for free.

## 4. The two ascendancies

Both share one shape: a free start and 3 branches of 2 notables. That is 6 notables, of which 4 can be taken: two full
branches, or the three first notables plus one deep one.

```
          [A2]   [B2]   [C2]
            \     |     /
          [A1]  [B1]  [C1]
              \   |   /
              (START)
```

Edges exist only inside the ascendancy group, never to the main Atlas tree. LECE requires this for ascendancy panels.

### The Cartographer: order, control, predictability

| Node | Effect idea | Implementation |
|---|---|---|
| A1 Precise Coordinates | Maps you open never roll "reflect" or "no regeneration" modifiers | filter the map mod roll (check for a hook) |
| A2 Unchanging Borders | 15% chance the Map Device does not consume the map | mod code on map open |
| B1 Charted Route | The map boss drops an extra map of the same tier | `KillContext` / `Drops` |
| B2 The Atlas Remembers | 10% chance a found map is one tier higher | drop mutation |
| C1 Clean Canvas | Scarabs in your maps are 15% stronger | `GameHooks.MapAtlas` |
| C2 Creator's Design | The first boss of each map drops a guaranteed extra scarab | `KillContext` |

### The Voidbound: risk, corruption, reward

| Node | Effect idea | Implementation |
|---|---|---|
| A1 Hunger of the Abyss | +1 random map modifier; +8% item quantity | `GameHooks.MapAtlas` / `AreaStatsComposed` |
| A2 Price of Knowledge | Map bosses have +50% life and drop extra currency | `KillContext` |
| B1 Fractures | Corrupted maps give +X% item rarity per implicit | `AreaStatsComposed` |
| B2 Gaze from Beyond | Better choices on Eldritch Altars in your maps | hook in Eldritch Altars (check) |
| C1 Void Debt | 10% of monster packs become void-touched (stronger, better loot) | mod code |
| C2 The Abyss Gazes Back | Killing the boss of a 6+ mod map opens a small extra wave | mod code |

Numbers are placeholders for balance. The main rule: **effects reuse existing Atlas and map stats**. LECE offers only
30 dead stat slots through `allocateDeadStat`, shared by **all** mods. Tooltip text with no stock stat goes through
`ClientStrings` and custom descriptions.

Before final names, check them against existing ascendancy and Phrecia names in the `Ascendancy` table, which already
has, for example, "Architect of Chaos", "Harbinger" and "Herald". Names must not collide.

## 5. Background and all art

### 5.1 Assets (for each of the two)

| Asset | Stock equivalent | Used for |
|---|---|---|
| Panel background | `BackgroundImage`, e.g. `Art/2DArt/UIImages/InGame/Classes/Str/Juggernaut/PassiveSkillScreenBackground` | round frame and backdrop under the nodes |
| Illustration | `PassiveTreeImage`, e.g. `Art/2DArt/BaseClassIllustrations/JuggernaughtAscendency.dds` | selection window (and the panel, if the client draws it there) |
| Button / league icon | `LeagueIcon`, e.g. `Art/2DArt/UIImages/Common/IconStrAscendancy1` | ascendancy button in the Atlas tree |
| 6 notable + start icons | stock notable icons | nodes; ascendancy frames stay stock |
| Open/accept sounds | `SoundEffectOpen/Accept` in `Descendancy`, `OGGFile` in `Ascendancy` | stock, no custom sounds needed |

In total: **2 backgrounds, 2 illustrations, 2 button icons and about 14 node icons**. Node icons can start as stock
Atlas icons.

### 5.2 Concepts

**The Cartographer: "the Creator's star chart"**
- Palette: deep indigo and teal; metal details in old silver with dull gold.
- Frame: astrolabe rings with sextant-like ticks. Around the circle, 8 engraved region glyphs of our own design (not the
  stock region icons).
- Backdrop: a faint compass rose and thin triangulation lines between "stars"; above, a pale, muted silhouette of the
  Atlas world tree.
- Illustration: a hooded figure holding a glowing sextant-lantern, unrolled maps hanging in the air around it; cold,
  geometric light.

**The Voidbound: "the cracked map"**
- Palette: black and violet with sickly magenta and teal highlights.
- Frame: shattered obsidian with tentacles reaching in from the edges. **They never enter the node area.**
- Backdrop: a faint void spiral or eye with map shards in orbit.
- Illustration: the lower half of a figure dissolving into the void, holding a cracked map that leaks darkness.

The shapes differ on purpose: circles and straight lines against cracks and curves. The two stay distinguishable
without color, which matters for colorblind players.

### 5.3 Technical requirements

1. **Node layout first, then the painting.** The backdrop keeps a low-contrast "safe zone" without fine detail where
   nodes and edges sit, so nodes read at any zoom.
2. **Same size and crop as the stock background.** Measure the stock `PassiveSkillScreenBackground` sprite in the spike
   (`art/uiimages1.txt`), together with `CoordinateRect` and the row offsets (`__col9/__col10`, e.g. −1736/−1550).
   Paint the source at 2× and scale down.
3. **Transparency outside the circle.** DDS BC7 with alpha, dimensions a multiple of 4, converted with LECE `convert-dds`
   (PNG to DX10 `.dds` + `.dds.header`).
4. **No text in the art.** Names come from data so they can be localized.
5. **Unique sprite names**, e.g. `Art/2DArt/UIImages/Mods/AtlasAscendancy/CartographerBackground`, so stock sprites are
   never overwritten.
6. **Delivery.** Either `ui-sprite` to `nativeClient.spritePatches` (applied **only by Waypoint**) or
   `IFileOverlayService.RegisterSprite` at runtime. A manual install without Waypoint gets no art, so keep a fallback to
   the stock `CustomAscendancy/PassiveSkillScreenBackground`.
7. **Rights.** Original art only: no pieces or repaints of GGG art. Generated concepts are fine as a starting point;
   finals should be cleaned up by hand.

## 6. What to add

### 6.1 Client data (in this mod, through a LECE `.datpatch.json`)

- `Ascendancy`: 2 new rows with Ids `AtlasAsc_Cartographer` and `AtlasAsc_Voidbound`, name, description, background,
  illustration and icon. The table **cannot be appended today**: it is not in `AppendableRegistryTables` in LECE 1.8.1
  (see L1).
- `PassiveSkills`: 14 rows, each with:
  - `SkillType = 1` (Atlas);
  - an Id with the `atlas_` prefix, which the server uses to find Atlas nodes;
  - `AscendancyKey` pointing at our row;
  - `IsAscendancyStartingNode` on the starts;
  - a unique, nonzero `PassiveSkillGraphId`.
- `Metadata/AtlasSkillGraphs/AtlasSkillGraph.psg`: 2 groups flagged `isAscendancy`, edges only inside each group.
- `ClientStrings`: button, counter, confirmation and beacon text.
- The art from section 5.

### 6.2 LECE (general features that know nothing about this mod)

| Code | What | Why |
|---|---|---|
| L1 | Allow appending `Ascendancy` rows (and maybe `Descendancy`) and **hide them** from the Labyrinth and the character tree | no own rows means no own names or backgrounds |
| L2 | An "Atlas ascendancy context": in Atlas mode, `PassiveSkillTreeUI` uses a row set by the mod as the current ascendancy instead of the character's. Button, panel, background (`RenderAscendancyPanels`, 0x14099b090 on 3.29.3d) | the core of "looks like a normal ascendancy". **The biggest unknown; the spike answers it** |
| L3 | A separate ascendancy point counter in Atlas mode and a local click check against that pool. The main Atlas counter ignores ascendancy nodes | otherwise the client refuses clicks or shows the wrong remaining points |
| L4 | Selection window: the native Labyrinth window (`AscendancySelectUi`) with a replaced row list **and an intercepted result**. The result goes through the mod channel, not packet 0x39 | see pitfall 1 |
| L5 | SDK: `IGameServices.AtlasAscendancy` with `IsAvailable`, `SetState(row, earned, spent, nodes)`, `ShowSelection(rows)` and the events `Selected`, `AllocateRequested` and `RefundRequested` | so any mod can use it |
| L6 | Waypoint installs node patches (`PassiveSkills`, `.psg`). Today they are offline-only (DAT033) | otherwise regular players cannot install the mod |
| L7 | Addresses for 3.29.3c (327984/328126) | all tree hooks are 3.29.3d-only today (fail-closed) |

### 6.3 LocalExile server (general hooks in `src/` or `Core`, no game rules)

| Code | What | Where |
|---|---|---|
| S1 | Atlas graph from merged content, or a hook to extend it. Today `AtlasPassives` reads links from the stock `client.db` (`PassiveGraphs.Links("atlas")`) | [AtlasPassives.cs:94](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/Game/Passive/AtlasPassives.cs#L94) |
| S2 | A hook at the start of `ChangeAtlasPassive` so a mod can handle its own nodes before the native checks, for example `GameEvents.AtlasPassiveChanging` returning Handled. The hook names no mod | [AtlasModule.cs:1523](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/World/Atlas/AtlasModule.cs#L1523) |
| S3 | No new opcode: state and requests go through the mod channel over HostRuleset 0xA0 (`IServerModChannel`) | exists in LECE |
| S4 | Send ascendancy state only to clients whose LECE content matched, checked through `LeceHandshake` | [LeceHandshake.cs:36](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/src/GameServer.Gateway/Modding/LeceHandshake.cs#L36) |
| S5 | Reject the Labyrinth reply 0x39 `ChooseAscendancyClass` outside a Labyrinth selection (a guard for pitfall 1), or give mods a hook to veto it | [Progression.cs:3781](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/Game/Passive/Progression.cs#L3781) |

Checked at `b9aeb7736`: there is still no hook that extends the Atlas graph or intercepts `ChangeAtlasPassive`. The
existing `AtlasPassives.StatsHook`, `GameHooks.MapAtlas`, `GameHooks.AreaStatsComposed`,
`GameEvents.AtlasPresetChanged` and `AtlasPointRules.PointsHook` cover effects and preset changes, not a separate pool.

### 6.4 This mod

- `leagues: "all"`, `depends: ["Game", "Atlas"]`, optional client DLL, `supportsGracefulFallback: true`.
- State in `AccountData` (account + league):

```json
{
  "v": 1,
  "choice": "AtlasAsc_Cartographer",
  "pendingChoice": false,
  "alloc": { "0": ["atlas_asc_carto_a1", "atlas_asc_carto_a2"], "1": [], "2": [] },
  "milestones": { "voidstones4": true },
  "switches": 0
}
```

- Points: `2·[bonus ≥ 100] + [nightmare ≥ 5] + [voidstones4]`, recomputed every time.
- Effects come from the map opener through `GameHooks.MapAtlas` / `AreaStatsComposed` / `KillContext`. Custom mechanics
  live in the mod.
- Every change is saved atomically (`Saves.Atomically`), as `ChangeAtlasPassive` does.
- Fallback: `/atlasasc status | choose <name> | alloc <node> | refund <node> | reset`.

## 7. Pitfalls and how to avoid them

| # | Pitfall | Consequence | Avoidance |
|---|---|---|---|
| 1 | The native Labyrinth selection window replies with packet 0x39 `ChooseAscendancyClass` ([Progression.cs:3781](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/Game/Passive/Progression.cs#L3781)) | the server may **change the character's ascendancy** | intercept the result in LECE (L4); on the server, reject 0x39 outside the Labyrinth while `pendingChoice` is set (S5) |
| 2 | An appended `Ascendancy` row with an invalid `Character` | `AscendancyCatalog.Build` throws ([AscendancyCatalog.cs:190](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/src/GameServer.Gateway/Player/AscendancyCatalog.cs#L190)) and **the server does not start** | use an existing `Character`. The server skips rows with no node in the normal graph ([AscendancyCatalog.cs:207](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/src/GameServer.Gateway/Player/AscendancyCatalog.cs#L207)). A client-side filter is required (L1) |
| 3 | The client builds the Labyrinth list from all rows of the class | the Atlas ascendancy shows up in that class's Labyrinth | filter in L1/L4, check in the spike |
| 4 | Ascendancy nodes stored in the native preset list | they eat Atlas points ([AtlasModule.cs:1560](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/World/Atlas/AtlasModule.cs#L1560)) | separate storage in the mod (invariant 3) |
| 5 | Native logic refunds off-graph nodes for free ([AtlasModule.cs:1590](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/World/Atlas/AtlasModule.cs#L1590)) | disabling the mod loses allocations | separate storage: with the mod off, native presets stay clean; with it back on, the state is still there |
| 6 | The main Atlas counter counts ascendancy nodes as spent | wrong "points left" | L3. Temporary workaround: the server raises the "allowed" field in 0x3d by the number of allocated ascendancy nodes |
| 7 | An unmodded client receives unknown node Ids | possible crash or garbage in the tree | S4: state only after a successful `LeceHandshake` |
| 8 | 3.29.3c | tree hooks are off (fail-closed) | chat fallback; effects still run on the server; L7 later |
| 9 | The client builds the panel only after a zone reload, as in the Labyrinth and Bloodline (`AscendancyReload`, [Progression.cs:3759–3814](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/Game/Passive/Progression.cs#L3759-L3814)) | the panel does not appear right away | rebuild in LECE (L2); fallback: reload the hideout, as the Labyrinth does |
| 10 | Start node | in Bloodline an explicit start would cost a point ([Progression.cs:3723](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/Game/Passive/Progression.cs#L3723)) | start with `IsAscendancyStartingNode`, `PointCost = 0` ([AscendancyCatalog.cs:103](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/src/GameServer.Gateway/Player/AscendancyCatalog.cs#L103)); the client must show it allocated (spike) |
| 11 | Switching the Atlas tab: the client switches only on a 0x3d holding that preset alone ([AtlasModule.cs:1017](https://github.com/LocalExile/LocalExile/blob/b9aeb7736b14246a2951a95457ce2bc8053192de/Modules/Core/World/Atlas/AtlasModule.cs#L1017)) | the panel shows another tab's allocations | send ascendancy state for the active preset after every 0x3d (`AtlasPresetChanged`) |
| 12 | Effects are captured when the map is created | changes mid-map do nothing | intended, like the whole Atlas; say so in the tooltip |
| 13 | Co-op | players expect everyone's ascendancy to apply | only the map opener's ascendancy applies, like the Atlas tree; document it |
| 14 | `PassiveSkillGraphId` collisions between mods | broken graph | reserve an Id range and record it in the LECE guide |
| 15 | Row numbers shift when another mod appends rows | broken saves | string Ids only (invariant 6) |
| 16 | Dead stats (30 shared by all mods) | no way to show a new stat in a tooltip | reuse existing Atlas stats; custom text through `ClientStrings` |
| 17 | The panel overlaps Atlas nodes, Atlas cluster jewel radii or mastery popups | cluttered screen | tune the panel offset; check at minimum and maximum zoom |
| 18 | Node frames: Atlas vs ascendancy | nodes look like Atlas nodes | check in the spike which frame the client picks in Atlas mode |
| 19 | The player already had 100/100 before installing | no points granted | derived points (section 3) |
| 20 | Progress reset or a new league | more spent than earned | refund the latest nodes for free; `AccountData` is already per league |
| 21 | Hardcore death and migration to Standard | the ascendancy is lost or duplicated | follow Atlas progress; test separately |
| 22 | Mod hot reload | hooks vanish or register twice | register on load, unregister on unload/dispose; the saved state is unaffected |
| 23 | Art only through Waypoint (`spritePatches`) | black background on a manual install | stock `CustomAscendancy` fallback |
| 24 | `Ascendancy` row text has one language | no translations | names and descriptions in English, as in the game |
| 25 | Changing the choice | abuse or a "stuck" tab | full atomic refund of all 3 tabs, a price, a `switches` counter |

## 8. Spike (before any other work), 3.29.3d only, through `scripts/dev/live.ps1`

1. **The deciding question.** Add one Atlas `PassiveSkills` row with `AscendancyKey` = the test character's ascendancy
   and an `isAscendancy` group in the Atlas `.psg` (offline merge). What does the Atlas tree show?
   - a button and panel: L2 only has to "swap which ascendancy is current";
   - nothing: L2 has to add rendering in Atlas mode, which costs much more.
2. Does the panel take its background from the row's `BackgroundImage`?
3. What happens to the main Atlas counter when the server sends such a node in 0x3d?
4. Can the node be clicked, and what does the client send (0x3e)?
5. Stock background sprite size, `CoordinateRect` and offset behavior.
6. Is a zone reload needed for the panel to appear?

The spike ends with one table, "already in the client / must be written". It drives an RFC for LECE (L1–L5) and the
LocalExile PRs (S1, S2, S4, S5); then this mod and its art; then L6/L7.

## 9. Open decisions

| # | Question | Recommended default |
|---|---|---|
| 1 | Does "complete Atlas" mean 100/100 bonus objectives, with both points at once? | yes |
| 2 | Points 3 and 4: T17 bonuses and 4 Voidstones, or uber bosses? | T17 bonuses and Voidstones |
| 3 | Can the choice be changed, and for what price? | yes: full refund plus 10 Orbs of Unmaking or gold |
| 4 | Allocations per Atlas tab or shared? | per tab |
| 5 | Themes and names: Cartographer / Voidbound, or others? | Cartographer / Voidbound, after a name collision check |
| 6 | Generate background and illustration concepts? | yes, as a starting point for hand-finished art |

## 10. Milestones

- [ ] Spike on 3.29.3d (section 8) and its result table
- [ ] LECE RFC and PRs: L1–L5, then L6 (Waypoint node patches) and L7 (3.29.3c)
- [ ] LocalExile PRs: S1 (Atlas graph), S2 (`ChangeAtlasPassive` hook), S4 (handshake gating), S5 (0x39 guard)
- [ ] Server half: state, derived points, chat fallback, effects for both ascendancies
- [ ] Client half: `.datpatch.json` rows, `.psg` delta, LECE plugin using L5
- [ ] Art: 2 backgrounds, 2 illustrations, 2 button icons, node icons
- [ ] Live checks on 3.29.3d (and 3.29.3c fallback): unlock, choice, allocate/refund, tab switch, change choice,
      co-op opener, mod off/on, hot reload, league reset
