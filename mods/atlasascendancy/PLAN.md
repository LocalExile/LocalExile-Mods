# Atlas Ascendancy: design plan

> Planning document. The server half (points, choice, allocation, refunds, changes, `/atlasasc` and the map effects of
> sections 4.3-4.4) is implemented in `Server/`, with the server end of the client protocol (section 6). Spike stage A
> showed that the stock client does not draw ascendancy rows in the Atlas tree (section 8.1), so the native wheel
> (sections 5-6.3) waits for new LECE rendering. README.md lists what works.
>
> Labels: **[code]** checked in source at the commits below; **[inferred]** follows from the code but was not run;
> **[live]** needs the real 3.29.3d client; **[proposal]** a design choice. Numbers are balance placeholders unless
> marked "(stock)".

## Sources

| Tag | Repository | Commit |
|---|---|---|
| SRV | LocalExile/LocalExile | [`6d4c0b183`](https://github.com/LocalExile/LocalExile/tree/6d4c0b18387abc659cd803db8164b79ec6b1981e) (`main`; the Atlas, passive and modding code is unchanged since `b9aeb7736`) |
| LECE | LocalExile/LocalExile-ClientExtender | [`0f69a2b`](https://github.com/LocalExile/LocalExile-ClientExtender/tree/0f69a2b48888c05a426336564c2d8f841364d639) (release 1.8.1) |
| WP | LocalExile/Waypoint | [`c031d1e`](https://github.com/LocalExile/Waypoint/tree/c031d1e94f70c2bde2f04cb7500fa6c29141a46d) |
| MODS | LocalExile/LocalExile-Mods | `a5748c5` |
| DB | `client.db` extracted from the 3.29.3c client | local |

References are written as `File.cs:line`. [Appendix B](#appendix-b-file-index) maps each file name to its repository and
path and links it at the pinned commit.

## 0. Summary

- **A separate system.** The Atlas ascendancy never changes the character's ascendancy or Bloodline, never uses
  Labyrinth, Bloodline or Atlas passive points, and does not depend on the character's class. It does not use Atlas Tree
  Expansion.
- **The native wheel.** The Atlas passive tree gets the stock ascendancy button and the stock round ascendancy panel,
  drawn by the client's own `PassiveSkillTreeUI`, with its own background, nodes and an "Atlas Ascendancy Points"
  counter. Nodes are allocated and refunded by clicking. A look-alike panel drawn by LECE was considered and rejected
  (section 6.8).
- **Unlock.** Completing every regular map bonus objective (100 today, counted by map kind, section 3) grants 2 points.
  The next time the Atlas is opened, a selection window offers **The Cartographer** or **The Voidbound**.
- **Points 3 and 4.** Having all 4 Voidstones socketed at the same time grants 2 more points, once and for good.
- **Respec like a character ascendancy.** One node costs 5 Atlas refund points or 10,000 gold. Changing the ascendancy
  refunds all three Atlas trees; the first change is free, later ones cost 10 Orbs of Unmaking or 50,000 gold.
- **Scope.** The choice is per account and league, allocations are per Atlas tree (I/II/III), and effects apply to maps
  the player opens.
- **The server half needs no LocalExile change.** State, points, payments and requests live in the mod and travel over
  the existing mod channel (HostRuleset `0xA0`). The hooks S6 ("Atlas window opened") and S7 turned out not to be
  needed: the mod refreshes on `ClientReady`, `MapCompleted` and `MapDeviceOpened`, and copies the additional-modifier
  roll.
- **The client half needs new LECE work:** appending `Ascendancy` rows hidden from the Labyrinth (L1), an Atlas ascendancy
  context for the panel (L2), a separate allocation set and counter with clicks routed to the mod channel (L3), and
  Waypoint installation of passive-node data (L6). 3.29.3c needs L7.
- **Consequence:** `PassiveSkills` and `Ascendancy` are gameplay tables. A server that installs the client half admits
  only clients with the same LECE content. The server half alone (chat commands and effects) works with any client.
- **Spike first.** Stage A of the spike (section 8) shows whether the Atlas mode of `PassiveSkillTreeUI` can draw an
  ascendancy panel at all. It blocks the client half; the server half can be built in the meantime.

## 1. Invariants

| # | Rule | Why |
|---|---|---|
| 1 | The character's ascendancy and Bloodline never change | The character's choice is stored on its own (`Progression.cs:3614-3638`). `AscendancyPolicies` is keyed on the character's `MainAscendancy.Selection` and the native class selector (`AscendancyPolicies.cs:35,141-157`), so an Atlas ascendancy cannot be an ascendancy family [code] |
| 2 | A separate pool of 0-4 points, never Atlas or Labyrinth points | Bloodline adds its points to the character's ascendancy (`Progression.cs:4121`). `AtlasPointRules.PointsHook` and `GameEvents.AtlasExtraPointsSpent` change or deduct native Atlas points (`AtlasPointRules.cs:27`, `GameEvents.cs:1362,1936-1954`) [code] |
| 3 | Ascendancy nodes never enter the native preset lists | Presets are budgeted as `nodes.Count + extraSpent` (`AtlasModule.cs:1560`). A saved node missing from `AtlasPassiveNodes` blocks editing that preset (`Atlas.cs:104-125`, `AtlasModule.cs:418-419,1422-1427`). Off-graph nodes are refunded for free (`AtlasModule.cs:1588-1589`) [code] |
| 4 | The choice is per account and league; allocations are per Atlas tree | Atlas data lives in `AccountData`, keyed by account and league (`Atlas.cs:33`, `IPlayerWorld.cs:91`, `Stash.cs:16`) [code] |
| 5 | Effects apply only to maps the owner opened; a party gets the opener's effects | The native Atlas reads the opener's tree (`MapAreaStats.cs:156-162,217-248`) [code] |
| 6 | Saves hold string Ids, never row numbers | Appended rows move when other mods append rows; the server already avoids row numbers (`AscendancyCatalog.cs:59`) [code] |
| 7 | The server half works with any client; once the client half is installed on a server, every client needs it | `PassiveSkills` and `Ascendancy` are gameplay tables (`Dat64TablePolicy.cs:110-124`). With gameplay content merged, the server waits 15 s for a matching LECE handshake, then disconnects (`LeceHandshake.cs:36-49,66-112`, `Program.Connection.cs:255-289`) [code] |
| 8 | The mod never writes `atlas.*` keys; its only key is `atlasascendancy.state.v1` | `AccountData` is the same dictionary as the native Atlas keys; only 4 keys are protected (`AccountStash.cs:151-152,465-466`) [code] |
| 9 | The server is authoritative | The client only shows state and sends requests. The server checks every request again (section 6.5) [proposal] |

## 2. Player flow

1. **Before unlocking.** The ascendancy button in the Atlas tree is locked, with a tooltip such as "Complete every
   regular Atlas bonus objective to unlock (87/100)". Whether the stock button can show a locked state in the Atlas
   tree is a [live] question; if not, the button stays hidden and `/atlasasc status` shows progress.
2. **Unlocking.** On the last regular bonus objective the server recomputes points (on `MapCompleted`), grants 2 and
   posts "You have charted the whole Atlas. Open your Atlas to choose an Atlas Ascendancy."
3. **Choice when the Atlas opens.** On the next Atlas visit (S6 `AtlasWindowOpened`, or the first Atlas tree open
   detected by LECE) the client opens a selection window: two illustrations, names, descriptions and a "Choose"
   button, then a confirmation that states the price of changing later. The window is a LECE `.ui` window that uses
   stock ascendancy art; the native Labyrinth selector cannot be reused (section 6.2, L4).
   - "Later" closes the window until the next Atlas visit. The Atlas map shows a "Choose your Atlas Ascendancy" beacon
     (`IAtlasWidgetService.RegisterBeacon`, 3.29.3d only), and the chat line stays.
4. **After choosing.** The stock ascendancy button in the Atlas tree opens the round panel: the chosen background,
   7 nodes and "N Atlas Ascendancy Points Left".
5. **Allocating and refunding.** A click sends a request over the mod channel. The server checks it, saves it and pushes
   the new state; LECE updates its own allocation set and counter without a zone change, as it already does for Atlas
   cluster jewels. The start node is free, always allocated and never refunded.
6. **Atlas trees I/II/III.** The panel follows the active tree. The server pushes state after every
   `AtlasPresetChanged`, and the client also reads `IPassiveTreeService.GetTreeState`. The chosen ascendancy is shared
   by all three trees.
7. **Banked points.** Points earned before the choice (for example, Voidstones first) are kept and become usable after
   unlocking.
8. **Changing the ascendancy.** From the selection window, opened from the panel or with `/atlasasc switch`, with a
   confirmation and the price. All three trees are refunded in one save.
9. **Party play.** Only the opener's Atlas ascendancy applies to a map. Tooltips say so.

## 3. Points: at most 4

| Points | Condition | How it is counted | Status |
|---|---|---|---|
| 1-2 | Every regular map bonus objective | Count maps where `IsNormalMap && !RequiresSpecificItem && !IsNightmareMap` and the Id is in the bonus set; the total comes from data (100 today) | decided |
| 3-4 | All 4 Voidstones socketed at the same time | `BitOperations.PopCount((uint)Game.SocketedVoidstoneMask(player)) == 4` (`MapModApply.cs:573-574`), stored as a one-time latch | decided |

**Facts the rule depends on** [code]:

- The bonus set mixes map kinds: 100 regular, 23 unique, 5 Nightmare and 5 others (Chimera, Hydra, Minotaur, Phoenix,
  Vaal Temple) in DB. `BonusCompleted(...).Count >= 100` would unlock too early, so the mod counts by kind using the public
  `AtlasProgress.Maps` and node flags (`AtlasProgress.cs:15,23-34,45`). The constants `MapCompletionPoints` and
  `NightmareMapPoints` are `internal` (`AtlasModule.cs:14-15`).
- Bonus progress is a CSV under `atlas.bonusCompleted`, with an old fallback key `completed` (`AtlasProgress.cs:36,84-91`).
  Unique and guardian maps are in the same set (`AtlasProgress.cs:113-141`, `AtlasModule.cs:121-124`).
- The 4 Voidstones come from the Maven, Shaper and Elder, Eater and Exarch, and the Incarnation of Dread. They are items in
  the shared row `atlas.voidstones.v1` (`MapBossFights.cs:27-28`) and can be taken out again
  (`MapBossFights.cs:189-200`, `AtlasModule.cs:1746-1763,1810-1843`). There is no event for it. Voidstones in a bag do
  not count. Pinnacle fights in LocalExile are still being tuned (`monsters.md:271-289`).

**Rules** [proposal]:

- `derived = 2·atlasComplete + 2·voidstones4`, capped at 4; `earned = max(earnedHigh, derived)`. `earnedHigh` is stored,
  so points never go down. Both conditions are latched with a UTC timestamp and never cleared.
- The choice opens only after `atlasComplete`. Voidstone points earned earlier are banked.
- Recompute on `ClientReady`, `MapCompleted` (fires per party member after bonus progress is saved,
  `AtlasModule.cs:103-171`), `MapDeviceOpened`, `AtlasWindowOpened` (S6), on mod load for every player in
  `Program.InGame`, and before every request. `/atlas_complete` does not fire `MapCompleted` (`AtlasModule.cs:345-366`);
  the next trigger covers it.
- Skip leagues whose module list has no `Atlas` (`Program.LeagueFor(player).Modules.Contains("Atlas")`).
- Refuse to unlock when the regular-map total from data is 0 (broken data), and log it.
- If spent points ever exceed earned ones (restored save, hand edit), the longest connected chain from the start stays
  active; the rest becomes dormant and refunds for free.

**Edge cases:**

| Case | Result |
|---|---|
| The Atlas was complete before the mod was installed | Points appear on the next trigger |
| Old saves with the `completed` key | Read through `AtlasProgress`, which handles the fallback |
| Last objective done on a unique, guardian or Nightmare map | No unlock; only regular maps count |
| Standard catch-up after a league ends | Counts, since `MapCompleted` fires after catch-up |
| `/atlas_reset` | Native points do not drop (`AtlasModule.cs:41-49,367-378`); the latches keep the mod's points |
| A Voidstone is removed after the latch | Points stay |
| Party map | Each member's progress is counted on its own (`AtlasModule.cs:108-128`) |
| Two sessions on one account | Both share the stash object; writes are atomic per change |
| Dead Hardcore character | Requests refused (`Experience.cs:59-60`); the state stays in the Hardcore league |
| Saved node or choice Id unknown (definitions changed) | Node dormant and free to refund; unknown choice gives a free new choice |
| State with a higher `v` than the mod knows | Read-only; requests refused with `bad_version` |
| A payment throws | Nothing is charged and nothing changes (one `Saves.Atomically`) |
| Hot reload during a write | The write is atomic; on load the mod recomputes for everyone in game |

## 4. The two ascendancies

### 4.1 Shape and budget

Each ascendancy has a free start and 3 branches of 2 notables: 7 nodes, of which 4 can be taken (two full branches, or
the three first notables plus one deep one).

```
          [A2]   [B2]   [C2]
            \     |     /
          [A1]  [B1]  [C1]
              \   |   /
              (START)
```

Edges exist only inside the ascendancy group, never to the Atlas root.

Calibration (stock 3.29 values): the Atlas tree has 138 points, 100 of them from bonus objectives; a stock notable costs
about 3 points; "Shaping the Mountains" gives 15% chance for maps to drop one tier higher
(`map_tier_bonus_permillage = 150`); small nodes give about 2% more maps found. Target [proposal]: a first-row
ascendancy notable is worth about 1.5 stock notables, a second-row one 2-2.5, with a drawback above 2. Four points then
equal 6-9 stock notables, 13-20% of the Atlas tree.

### 4.2 Where effects come from

| Code | Hook | Use |
|---|---|---|
| MO | `GameEvents.MapOpening` at Map Device activation (`PortalsFeature.cs:505,590`) | The opener is online, so the mod reads their state; it can change map modifiers and consumed slots (`ConsumeSlots`), then records a tag such as `atlasasc:AtlasAsc_Cartographer:b1` in `opening.Mods.ContentFlags` |
| MA | `GameHooks.MapAtlas` (`GameHooks.cs:54`) | A pure function that adds stock map stats for tagged maps. It runs twice and has no seed (`MapAreaStats.cs:156-162,183-191`), so it must not roll |

Rules [code]:

- Stock map stats added in MA need no other code: kill, drop, monster and altar code already reads them.
- Only maps with `Map is { Atlas: true }`; never the 3.29 anomaly areas the Atlas tree does not affect, pinnacles,
  uber fights or invitations. "Map boss" means the map's own final boss (`KillRewards.cs:462-465`).
- Only the opener: `MapOpening.Player`, `map.Owner`, `Game.MapOwnerOf`. `AreaStatsRequest.Character` is the first player
  to enter (`InstancePlayers.cs:243-250`), not the opener.
- No per-hit or per-kill hooks, no `AtlasPassives.StatsHook` (a single global holder, `AtlasPassives.cs:38-83`), and no
  changes to the frozen `KeptAreaStats` (`MapModApply.cs:22-38`).
- The native tree is read on the first instance entry (`InstanceStore.cs:300-305`); the mod captures at Map Device
  activation. Both are frozen for the map.
- [live] Check that `ContentFlags` reaches `MapAtlas` and survives a Gateway restart; otherwise use a
  `ConditionalWeakTable` keyed on the map run.

### 4.3 The Cartographer: order, control, predictability

| Node | Effect (placeholder) | Hook and stat | Notes |
|---|---|---|---|
| START | 2% increased Maps found | MA `map_map_item_drop_chance_+%` (`MapModApply.cs:488-490`) | implemented server-side |
| A1 Precise Coordinates | Maps you open have no Thorns or "no regeneration" modifiers | MO: drop the stat keys `map_rare_monsters_physical_thorns_for_x_damage`, `map_rare_monsters_elemental_thorns_for_x_damage`, `map_players_no_regeneration_including_es`, `map_player_no_regeneration`, keep the mod record (pattern `PortalsFeature.cs:559-570`) | 3.29 "reflect" is rare-monster Thorns; the stock "cannot take reflected damage" stat does not cover it |
| A2 Unchanging Borders | 12% chance the Map Device does not consume a non-unique map | MO: remove the map slot from `ConsumeSlots`, roll with `AreaRng`, combine with Horned Scarab (`PortalsFeature.cs:576-589`) | excludes unique, Nightmare, guardian, conqueror, synthesised and Valdo maps and invitations |
| B1 Charted Route | Map bosses have 25% chance to drop an additional map | MA `map_boss_chance_to_drop_additional_map_permillage` (`MapModApply.cs:614-617`) | stock drop; the tier is not guaranteed |
| B2 Surveyed Ground | +0.4% chance for tier 16 maps to drop as Nightmare maps | conversion code not found [code]; fallbacks: "Steady Survey" (20-30% Maps found) or "Mapped Lairs" (`map_boss_item_rarity_+%`, `map_boss_dropped_item_quantity_+%`) | the old "10% chance one tier higher" is worthless next to stock nodes and Voidstones |
| C1 Clean Canvas | Scarabs in your maps are 15% more effective | MO: add 15% of the scalable scarab stats (`PortalsFeature.cs:583-585`, `MapAreaStats.cs:271-283`) | the stock scarab-effect stat has no server code (`Stat.g.cs:19988`); cheaper alternative: `map_+%_increased_scarab_drops` |
| C2 Creator's Design | Map bosses drop an additional scarab | MA `map_boss_additional_scarabs_to_drop = 1` (`MapModApply.cs:625-629`) | disabled by `map_disable_scarab_drops`; branch C does nothing with Unwavering Vision |

### 4.4 The Voidbound: risk, corruption, reward

| Node | Effect (placeholder) | Hook and stat | Notes |
|---|---|---|---|
| START | 2% increased effect of explicit modifiers on non-unique maps | MA `map_mod_effect_+%_for_non_unique_maps` | server support unverified; fallback `map_item_drop_quantity_+% = 1` (`MapAreaStats.cs:342-364`) |
| A1 Ravenous Deep | Maps you open have 1 additional random modifier; 4% increased item quantity | MO: copy the stock roll (`RollsFor`, `ItemCatalog.Create`) or S7 | `map_number_of_additional_mods` is rolled before MO runs (`PortalsFeature.cs:530-571`) |
| A2 Price of Knowledge | Map bosses have 60% more life, drop 3 additional currency items and 30% more items | MA `map_boss_maximum_life_+%` (`MapModApply.cs:362-371`), `map_boss_drops_additional_currency_items` (`:591-594`), `map_boss_dropped_item_quantity_+%` | all implemented; no "more damage" stat exists |
| B1 Hairline Faults | Corrupted maps you open: 8% increased item rarity per implicit modifier | MO: count implicits on the corrupted map slot (`PortalsFeature.cs:512-519`) | [live] how many implicits a 3.29 corrupted map has |
| B2 Eyes Beyond the Veil | 25% increased effect of Eldritch Altar upsides | MA `map_primordial_altar_upside_effect_+%`; optional extra-upside stats (`EldritchAltars.cs:450-547`) | overlaps two stock keystones; "Gaze from Beyond" renamed because of the stock "Gaze into the Abyss" |
| C1 Hollow Champions | Rare monsters have 1 additional modifier; 20% more rare packs | MA `map_rare_monster_num_additional_modifiers` (`MonsterMods.cs:269-273`), `map_number_of_rare_packs_+%` (`MapRun.cs:97`) | replaces "void-touched packs": monster events carry no entity Id (`GameEventPayloads.cs:6`) and the client already has "Voidtouched" |
| C2 Glutted Abyss | Maps with 6 or more explicit modifiers: the boss drops 2 additional currency items and 1 scarab | MO `opening.Mods.ExplicitMods.Count >= 6`, MA `map_boss_additional_currency_to_drop`, `map_boss_additional_scarabs_to_drop` | replaces "an extra wave": `Game.SpawnMonster` per map is too costly |

### 4.5 Idea pool

Alternates, if playtests show a node is weak or broken [proposal]:

- **Cartographer:** Steady Survey (Maps found), Measured Hands (`map_dropped_maps_rarity_+%`), Mapped Lairs (boss
  rarity and quantity), Preserved Specimens (25% chance not to consume scarabs, MO), Second Entrance (portal not consumed
  on entry, MO only), Collector's Instinct (`map_+%_increased_scarab_drops`), Plotted Course (rare maps with 4+ explicit
  modifiers get a bonus), Cartographer's Ledger (3% chance for an extra unique map from the boss), Sealed Instructions
  (the first scarab of each type is 30% stronger), Clean Signal, Fixed Stars.
- **Voidbound:** Whispering Host (`map_rare_monsters_possessed_with_touched_minions_chance_%`), Tainted Spoils (25% of
  rare-monster drops corrupted, plus rarity), Price in Blood, Eldritch Appetite (`map_primordial_altar_extra_downside`
  with a bigger upside), Magnetized Void (`map_magic_monster_num_additional_modifiers` plus 5% quantity), Open Wound
  (25% explicit modifier effect), Double Corruption, Debt Collector.
- **Later:** a third ascendancy, The Harrower (boss and fragment hunting); The Lodestar; an "Atlas Trial" map in the
  style of the Labyrinth.

### 4.6 Names

- Ids: `AtlasAsc_Cartographer`, `AtlasAsc_Voidbound`.
- "The Cartographer" is also a divination card (DB `BaseItemTypes` row 3190); kept on purpose. "The Voidbound" is free.
- Before final text, check every name against both `Name` and `LeagueName` in the `Ascendancy` table (the Phrecia
  column has "Architect of Chaos", "Harbinger" and "Herald"). Unchecked so far: Hairline Faults, Eyes Beyond the Veil,
  Ravenous Deep, Hollow Champions, Glutted Abyss.

## 5. Background and art

### 5.1 Assets (for each ascendancy)

| Asset | Stock equivalent | Used for |
|---|---|---|
| Panel background | `Ascendancy.BackgroundImage`, a sprite, e.g. `Art/2DArt/UIImages/InGame/Classes/CustomAscendancy/PassiveSkillScreenBackground` | the round panel |
| Illustration | `Ascendancy.PassiveTreeImage`, a plain `.dds` | selection window (and the panel, if the client draws it) |
| Node icons (7) | stock Atlas notable icons | nodes; frames stay stock |
| Button, frames, info plate | `UIArtAscendancy` row 0 (`PassiveSkillScreenAscendancyButton`, `…Highlight`, `…Pressed`, `AscendancyInfoPlate`, `NameBackground`), `PassiveSkillTreeUIArtAscendancy` row 0 (`AscendancyMiddle`, `Frame{Small,Large}{Normal,CanAllocate,Allocated}`) | reused as they are |
| Sounds | `Ascendancy.OGGFile` | stock |

In total: 2 backgrounds, 2 illustrations and up to 14 node icons. Node icons start as stock Atlas icons.

### 5.2 Concepts

**The Cartographer: "the Creator's star chart"**
- Palette: deep indigo and teal; metal in old silver with dull gold.
- Frame: astrolabe rings with sextant ticks; 8 engraved region glyphs of our own design (not the stock region icons).
- Backdrop: a faint compass rose and thin triangulation lines between stars; above, a pale silhouette of the Atlas tree.
- Illustration: a hooded figure with a glowing sextant-lantern, unrolled maps floating around it; cold, geometric light.

**The Voidbound: "the cracked map"**
- Palette: black and violet with sickly magenta and teal highlights.
- Frame: shattered obsidian with tentacles reaching in from the edges; **they never enter the node area.**
- Backdrop: a faint void spiral or eye with map shards in orbit.
- Illustration: the lower half of a figure dissolving into the void, holding a cracked map that leaks darkness.

Circles and straight lines against cracks and curves: the two stay distinguishable without color.

### 5.3 Technical requirements

1. **Node layout first, then the painting.** Keep a low-contrast safe zone where nodes and edges sit.
2. **Same size and crop as the stock background.** No `art/uiimages1.txt` is extracted yet, so stock sizes, the
   `CoordinateRect` and the row offsets (`__col9/__col10`) are measured in spike stage D0. Paint at 2x and scale down.
3. **Formats.** `ui-sprite` and `convert-dds` accept RGBA8, BC3 and BC7 with alpha; BC1/BC4/BC5 are refused
   (`UiSpriteBuilder.cs:52-60,81-95`). Sizes are multiples of 4. Large art in BC7 (a 2048x2048 image with mips is about
   5.3 MiB in BC7 and 21 MiB in RGBA8), small icons in RGBA8. Every sprite gets a `4K/` twin.
4. **No text in the art.** Names come from data.
5. **Paths under the mod's own segment**, e.g.
   `Art/Textures/Interface/2D/2DArt/UIImages/Mods/atlasascendancy/CartographerBackground.dds`; payload files outside
   `Mods/<id>/` need `replaces` (WP `DualModPackageValidator.cs:343-361`).
6. **Delivery.** The background is a sprite, so it ships only through `nativeClient.spritePatches`, which only Waypoint
   applies; a manual install shows an empty background and the host logs a warning (`content-and-assets.md:484-485`).
   `Files.RegisterSprite` in `OnLoad` is too late for sprite sheets (`ui-and-screens.md:423,612,626`). Plain `.dds`
   files (illustrations, icons) work from any enabled mod payload. Until the art is final, the rows point at the stock
   `CustomAscendancy` background.
7. **Size budget.** The mod folder stays under 50 MB; CI refuses `.dll`, `.pdb`, `.exe`, `.zip` and `.ps1` files.
8. **Rights.** Original art only, no pieces or repaints of GGG art. Generated concepts are a starting point; finals are
   finished by hand.

## 6. Implementation

### 6.1 Client data (the mod's `.datpatch.json` and `.psg`)

- **`Ascendancy`: 2 rows**, `AtlasAsc_Cartographer` and `AtlasAsc_Voidbound`. `Character` must be a real class
  (0-6): a null `Character` makes `AscendancyCatalog.Build` throw and the server will not start; with a valid class and
  no node in the character graph, the server skips the row (`AscendancyCatalog.cs:190-207`). `ClassNo` at most 7 (try 6
  and 7 in the spike). `BackgroundImage` is a sprite name, `PassiveTreeImage` a `.dds` path, `LeagueName` equal to the
  name or empty. Other rows refer to them only as `$ref:Ascendancy:<Id>`.
- **`PassiveSkills`: 14 rows.** Each is cloned from a stock Atlas notable with `cloneFromId` (the merger drops an explicit
  enum, so this is how `SkillType = 1` is kept), with `AscendancyKey` set, `IsAscendancyStartingNode` on the starts,
  `AtlasGroup = null` and `IsJustIcon = false` (clicking an Atlas `IsJustIcon` node without a group crashes stock 3.29.3d,
  `passive-and-node-systems.md:97-99`). Ids use the prefix `atlasasc_` rather than `atlas_` (pitfall 39), unless the spike
  shows the client needs `atlas_`.
- **`PassiveSkillGraphId`s from a reserved range, 45950-45999** (the free gap in DB is 45948-46060). A duplicate makes
  `AscendancyCatalog.Build` throw and the server does not start (`AscendancyCatalog.cs:173-179`). The range is recorded
  in the LECE guide (L6).
- **`Metadata/AtlasSkillGraphs/AtlasSkillGraph.psg`.** LECE cannot patch a graph, only replace the whole file through
  `replaces`, as `phreciaascendancies` does for the character graph; two mods replacing the same graph conflict
  (CNF002, WP `DualModPackageValidator.cs:514-525`). Build it from the stock file (SHA-256 `CF58DDD5…F8DA88`, root 29045,
  orbits `[1,6,16,16,40,72,72]`) with `GameServer.Data.PassiveSkillGraph`: 2 new groups of 7 nodes on orbits 0/2/3,
  centred outside the stock bounds (x from -5843.5 to 5526.2, y from -10833.1 to 0.235), edges only inside each group,
  roots unchanged, and a round-trip check. The file has no "ascendancy group" flag: the client marks a group by its nodes'
  `AscendancyKey` at runtime (`passive_tree_patch.hpp:35-36`).
- **Alternative:** `Descendancy`-style rows have their own frames and are not in the Labyrinth list, but
  `DescendancyCatalog` would pick them up (`DescendancyCatalog.cs:86-129`). Checked in the spike.
- **`ClientStrings`:** button, counter, selection and beacon text (Appendix A).

### 6.2 LECE (general features that know nothing about this mod)

| Code | What | Notes |
|---|---|---|
| L1 | `Ascendancy` (and `Descendancy`) schema, append support and checks | LECE 1.8.1 has no `Ascendancy` schema at all; `AppendableRegistryTables` has `PassiveSkills` but not `Ascendancy` (`Dat64Schema.cs:303-374`). Take the 20-column PoE1 schema from SRV `data/schema/schema.min.json`. Checks: `Character` 0-6 and not null, unique Id, at most 255 rows (the `0x39` reply is a `u8`), `ClassNo` at most 7 |
| L1b | Hide appended rows from the Labyrinth selector and the character tree | No stock hide flag (`__col19` is set only on Reliquarian and Luminary). The list builder is known only on 3.29.3b (`0x14242c900`) |
| L2 | Atlas ascendancy context in `PassiveSkillTreeUI` | The character ascendancy is a packed class byte in the character tree state (`PassiveTreeState+0x268`, `address_table.cpp:2207`); the Atlas tree state (`BasePassiveTreeState`, `address_table.cpp:2213-2218`) has no class byte and no ascendancy points, and no stock Atlas node has an `AscendancyKey`. L2 supplies three things: which row to draw (consumers at `0x140984040` and `0x1409a0360`, documented only on 3.29.3b), where to place the panel (the Atlas graph has only root 29045, no class start), and the button. Today the `RenderAscendancyPanels` hook (`0x14099b090` on 3.29.3d, `passive_tree_patch.cpp:218-234,635-643`) only layers jewel radii. **Stage A of the spike decides the cost** |
| L3 | A separate allocation set and counter in Atlas mode, with clicks routed to the mod channel | Precedent: Atlas cluster jewels already detour allocate and refund checks before stock, keep their nodes out of the server list and refresh the tree without a zone change (`atlas_cluster_jewels.cpp:1006-1175`). `IsAllocated` (`passive_tree_patch.cpp:353-372`) must return true for the side set and the start node; the Atlas tree has no implicit-start rule. Ascendancy clicks must not send native `0x3e`; the address of the native Atlas allocate sender is not known yet. If LECE cannot stop it, S2 is the fallback |
| L4 | **Rejected:** reusing the native Labyrinth selector | It opens only for unascended characters (an ascended character gets the passive tree instead), builds its list from the class byte, and LECE can observe outgoing packets but not cancel them (`InstanceWaypoints.cs:144-153`, `GameStateTypes.cs:413-442`, `capabilities-and-limits.md:20`). The selection window is a LECE `.ui` window (`IUiService.CreateWindowInto`) with stock ascendancy art |
| L5 | Optional SDK helpers | An "Atlas map shown" signal (LECE 1.8.1 has none; Atlas tree open is visible through `GamePanel.AtlasPassiveTree` and `IsAtlasTree`, `GameStateTypes.cs:339,356`), and an Atlas preset change event |
| L6 | Waypoint installs passive-node data | Today node tables are offline-only: `DatPatchMerger.NodeTableNames` (`DatPatchMerger.cs:434-445`), output marked `.offline-node-dat` (`:3865-3948`), Waypoint refuses it with DAT033 (`DualModPackageValidator.cs:71-73,342-350,1158-1162,2130-2133`, `LeceCacheBridge.cs:893-896`, `WaypointModInstaller.cs:1734-1737`). Steps: (1) an installable graph-table class instead of the offline list; (2) relax DAT033/NC028 for it; (3) cross-check graph Ids against the `.psg` and reserve graph paths; (4) put the `.psg` hash in the gameplay digest, which ignores `.psg` today (`content-and-assets.md:584`); (5) keep graph artifacts on uninstall until the server migrates; (6) tests. Narrower first step: allow appends only inside a declared graph-Id range in packages with a `serverHalf` (`passive-graph-api-rfc.md:93-94,142`) |
| L7 | 3.29.3c (327984 and 328126) | Mostly porting: the code is the same on 3.29.3c, its hotfix and 3.29.3d, only data moves (SRV `common.js:13-17`, `tooling.md:486-492`). Blockers: hard 3.29.3d-only gates, 3.29.3d data RVAs in the cluster jewel code (`atlas_cluster_jewels.cpp:215-224`), `ui.vtable_atlas_passive_panel` unverified on 3.29.3c (`address_table.cpp:583,1145,1707`) |

### 6.3 LocalExile server (general hooks only)

| Code | Status | What |
|---|---|---|
| S1 | **dropped** | An extensible Atlas graph. Merged `PassiveSkills` rows already reach the server (the overlay is applied in `LoadClientTables` before modules, `MergedContentLoader.cs:9-25`), but links come only from the stock graph tables, captured once (`AtlasPassives.cs:93-98`, `PassiveGraphs.cs:3-11,34-51`; the extractor accepts one `.psg` hash, `Program.cs:13-15,47-49` in `scripts/re/passive-graphs`). The mod keeps its own adjacency and reuses the public `AtlasPassives.CanAllocate/CanRefund`. Even with S1, native `0x3e` would be refused (no edge to root 29045, `AtlasPassives.cs:101,105-112`), and the random-unallocated-notables mechanic could pick ascendancy nodes (`MapAreaStats.cs:250-266`) |
| S2 | fallback | Only if L3 cannot stop native clicks: `public static readonly GameEvent<Func<AtlasPassiveRequest, Task<bool>>> AtlasPassiveChanging` with `public sealed record AtlasPassiveRequest(Player Player, byte Preset, uint Node, bool Allocate, bool Gold)`, run on the first line of `ChangeAtlasPassive` (`AtlasModule.cs:1523`) with the semantics of `RunRulesetAction` (`GameEvents.cs:897-905`). A mod cannot subscribe to the native packet instead: Atlas handlers run first and always take the packet (`AtlasModule.cs:379-421`, `GameEvents.cs:16-20,49-58,1087-1096`). Without S2, a native `0x3e`/`0x3f` for an ascendancy node logs one line and resyncs all three trees; nothing is saved (`AtlasModule.cs:1527-1548`, `Atlas.cs:353-369`) |
| S3 | exists | Server: `Client.For(player)` and `Client.OnRuleset(owner, 0xA0, …)` (`Client.cs:8-34,56-62,81-120`). Client: `IServerModChannel` in LECE ServerBridge (`ServerBridgeRpc.cs:14,304`) |
| S4 | in the mod | No PR. The mod waits for its own `AscHello` on each connection; with the client half installed it also checks `LeceHandshake.HasConfirmedHandshake/IsContentCompatible` and `MergedContentSnapshot.Current` (`LeceHandshake.cs:12-64`) |
| S5 | **dropped** | The server already ignores `0x39` for rows without character-tree nodes: they never enter the catalog, so `NativeChoice` is null (`Progression.cs:3781-3787`, `AscendancyCatalog.cs:192-207`). A "selector offered" flag would break `endlessstrand`, which opens the selector itself (MODS `EndlessStrand.Milestones.cs:68,148`) |
| S6 | **recommended** | `GameEvents.AtlasWindowOpened`: the Atlas module takes the "Atlas window shown" packet `0x129` and returns true (`AtlasModule.cs:411-421`, `InstanceEntities.cs:89-91`), so no mod sees it. One PR, `feat(atlas): GameEvents.AtlasWindowOpened for Atlas window subscribers`, which also fixes docs: the `AtlasPresetChanged` summary (`GameEvents.cs:1363-1364`; it fires only at `AtlasModule.cs:1036,1635`), the unload order in `IMod.cs:6-7` (vs `ModHost.cs:861-886`), the hook table in `modding.md` and the per-connection note on `LeceHandshake` |
| S7 | for one node | Roll `map_number_of_additional_mods` after `ResolveMapOpening` (`PortalsFeature.cs:530-571` vs `:590`). Needed only by Voidbound A1; the alternative is to copy the roll in the mod |
| S8 | optional | Server code for the stock scarab-effect stats (`Stat.g.cs:16032,19988`). Low value |
| S9 | optional | `VoidstoneSocketed` / `AtlasProgressChanged` events (none in `GameEvents.cs`). Without them the mod recomputes on the triggers in section 3 |

### 6.4 This mod: server half

- `leagues: "all"`, `depends: ["Game", "Atlas"]`; does nothing in leagues without the Atlas module.
- **State** under `atlasascendancy.state.v1` in `AccountData`:

```json
{
  "v": 1,
  "choice": null,
  "alloc": [[], [], []],
  "earnedHigh": 0,
  "latch": { "atlasComplete": null, "voidstones4": null },
  "announced": 0,
  "switches": 0,
  "rev": 0
}
```

  `alloc` holds node Ids per Atlas tree in allocation order, without the start. Latches are ISO-8601 UTC and never
  cleared. `pendingChoice` is derived (`latch.atlasComplete` set and `choice` null), not stored.
- **Definitions** live in a server-owned `definitions.json`: names, texts, positions, adjacency, stats per node, and the
  mapping from mod node Id to `PassiveSkills.Id`. The client receives them in the `AscHello` reply.
- **Payments** [code]:
  - An Orb of Unmaking (`CurrencyAtlasPassiveRefund`, HASH32 3892935821) adds one Atlas refund point; the native single
    refund costs 1 point or 2000 gold (`Items.cs:2300-2337`, `AtlasModule.cs:1041-1060`). Refund points are shared
    through `Game.AtlasRespecPoints/SetAtlasRespecPoints` plus `SendAtlasSlots` (`Atlas.cs:87-92,364`).
  - Orbs: `IPlayerWorld.PayCurrency(currency, amount, gold, commit, log)` needs `amount > 0` and throws if `commit`
    returns false (`IPlayerWorld.cs:125-127`, `ItemMoves.cs:655-664`).
  - Gold only: `Saves.Atomically` with `AccountStash.TrySpendGold` and then `AddGoldAsync(0, …)` to refresh the client,
    as in MODS `EndlessStrand.Forge.cs:484-497`.
  - Verify the Orb's `TypeHash` once on load.
- **Prices** (decided): one node refund = 5 Atlas refund points or 10,000 gold; changing the ascendancy = free refund of
  all three trees, the first change free, then 10 Orbs of Unmaking or 50,000 gold; `switches` counts changes. No
  cooldown and no portal lock, only a warning. A `freeRespec` setting turns all prices off for test servers.
- **Effects** through MO and MA (section 4.2).
- **Chat fallback** through `GameEvents.Command(id, "atlasasc", …)` (pattern MODS `LootToolsMod.cs:26-47`):
  `/atlasasc status | choose <name> | alloc <node> | refund <node> [gold] | switch <name> confirm`. It works without the
  client half, which makes it the test path and the path for servers that do not install the client data.

### 6.5 Protocol over the mod channel

As built (server end in `Server/AscBridge.cs` and `Server/AscClient.cs`, messages in `AtlasAscendancyContract.cs`). It
replaces the first draft (`AscHello`/`AscResult`, a `rev` check on requests), which was dropped before any client used it.

- **Transport.** Channel `atlasascendancy` (the mod Id) on HostRuleset `0xA0`: S→C `0x02C9`, C→S `0x02CA`; NMOD
  envelope, big-endian `[u32 "NMOD"][u16 protocol 1][u16+utf8 channel][u16+utf8 type][u32+utf8 json][i64 sequence]`,
  as MODS `passiveloadouts` and `deathrecap` send it. Message type = the record's name, JSON camel case. Requests are at
  most 1 KiB of JSON and read strictly (exact fields, no duplicates, Ids 1-64 characters); anything else on the channel is
  dropped. A sent message is at most 60,000 bytes; `definitions.json` is checked against that when the mod loads.
- **Handshake.** LECE's `__host` handshake is left to the Gateway (`LeceHandshake.cs`); the mod neither reads nor
  answers it. The Gateway answers it only on a server with mod areas or merged content (`LeceHandshake.cs:38`), and lists
  only `mod.areas` as a capability. Open: whether the client half needs that answer before it may use the channel on a
  server where this mod is the only one; check it in the first live run of the client half.
  A connection is "with the client half" once it sends anything on the channel, and only then does the server push.
- **Connections.** Every zone change is a new connection and a new `Player`; per-connection data is in
  `ConditionalWeakTable<Player, …>` and dies with it. The client asks again after each area load.
- **Messages.**

| Direction | Message | Fields |
|---|---|---|
| C→S | `AtlasAscRequest` | `definitionsHash` (optional: the definitions the client holds) |
| C→S | `AtlasAscChoose` | `ascendancy` |
| C→S | `AtlasAscAllocate` | `node` |
| C→S | `AtlasAscRefund` | `node`, `pay` (`"respec"` or `"gold"`) |
| C→S | `AtlasAscSwitch` | `ascendancy`, `pay` (`"orbs"` or `"gold"`), `confirm` |
| S→C | `AtlasAscDefinitions` | `hash`, `maxPoints`, `costs`, `ascendancies[{id, key, name, description, nodes[{id, key, name, start, links, text}]}]` |
| S→C | `AtlasAscState` | `definitionsHash`, `status`, `unlocked`, `atlasComplete`, `voidstones4`, `mapsDone`, `mapsTotal`, `voidstones`, `earned`, `choice`, `activePreset`, `presetUnlocked`, `allocated`, `dormant`, `switches`, `freeRespec`, `respecPoints`, `gold`, `orbs`, `rev`, `code`, `message` |
| S→C | `AtlasAscReply` | `code`, `message`: an answer without a state (see below) |

- **Answers.** Every change is answered with `AtlasAscState` carrying its `code` and the chat's `message`, or with
  `AtlasAscReply` when no state comes with it: `busy` (a change within 100 ms of the last, or while it runs), `internal`
  (the server failed), or the code of a change whose state could not be read afterwards (then the client asks again).
  Definitions go first whenever the client's hash differs. Changes act on the active Atlas tree; the chat and the client
  run the same code (`AscService.HandleAsync`).
- **Pushes.** `AtlasAscState` after `ClientReady`, `MapCompleted`, `MapDeviceOpened`, a chat command and
  `AtlasPresetChanged` (a synchronous `Action`: noted and sent on the player's next area frame, pattern MODS
  `PassiveMultiplierMod.cs:113-126`). `AtlasPresetChanged` fires only on tab selection and single allocate/refund, so the
  `ClientReady` push covers the rest.
- **Status** (`status`): `ok`, `no_atlas`, `read_only` (state saved by a newer version), `unreadable` (corrupt state),
  `hardcore_dead`.
- **Codes:** `ok`, `noop`, `hardcore_dead`, `locked`, `already_chosen`, `unknown_choice`, `no_choice`, `unknown_node`,
  `wrong_ascendancy`, `is_start`, `preset_locked`, `not_active_preset`, `not_adjacent`, `no_points`,
  `would_disconnect`, `no_respec`, `not_enough_gold`, `not_enough_currency`, `confirm_required`, `bad_version`,
  `internal`, `busy` (`Server/AscRules.cs`, `AscCode`). Allocate and refund are idempotent (`noop`); a change of
  ascendancy needs `confirm`.
- **Validation order** (`AscRules.Decide`): Hardcore death; unlocked; then per request: the choice, the node in the chosen
  ascendancy (the start is never refunded), the tree (unlocked and active), adjacency or connectivity (a refund may not
  cut off a passive that hangs from the start), points, payment. Recompute, decision, payment and the write run in one
  `Saves.Atomically`; orbs are paid through `PayCurrency` with the decision repeated as its commit. Every write raises
  `rev`, by one or more (a latch and the request in one transaction both count); `rev` is 0 for a state that is not
  `ok`, restarts after an owner reset and differs per league.
- **Client rules.** One snapshot per state message; apply a state whose `rev` is not below the held one (wallet, tree,
  map progress, Voidstones and `freeRespec` change without a new `rev`), and drop the cache on a new connection. One
  change at a time: a reply names no request. A request (`AtlasAscRequest`) within 100 ms of the previous one, or while
  a change runs, is dropped without an answer, so the client asks again after a timeout. While a request is pending,
  the node shows its old state; a stale or partial answer never replaces the state the client shows.

### 6.6 Storage and lifecycle

- `AccountData` is the same dictionary as the native Atlas keys, per account and league (`AccountStash.cs:156-158`,
  `LeagueCatalog.cs:308-311`). `ChangeModuleData` runs its lambda under the stash lock (`AccountStash.cs:472-482`), so
  the lambda stays pure. Saves flush every 45 s, on area change, logout and shutdown (`Saves.cs:5-13,254-364`,
  `Program.cs:355-359`). `LeagueData` is shared by all accounts and does not fit.
- A Hardcore death moves only the character (`Hardcore.cs:9-10,36-54`, `HardcoreDeathPersistence.cs:7-8`); Atlas
  progress and the mod's state stay in the Hardcore league. No migration code.
- Load and unload: `IMod.Load` runs on every load and statics are reset (`IMod.cs:3-16`). Unload stops the lifetime,
  removes subscriptions, then disposes (`ModHost.cs:861-886`; the doc comment in `IMod.cs` says the opposite). On load
  the mod recomputes for every player in `Program.InGame` (`InstancePlayers.cs:265`) and checks `Lifetime.IsActive` in
  async continuations. A mod that depends on `Game` reloads with it (`modding.md:422-426`).
- Turning the mod off leaves native presets clean; turning it back on restores the state.

### 6.7 Package layout

- `Server/` (this project), `Client/` (one LECE plugin project plus `Directory.Build.props`, no reference to `Server/`),
  `client-assets/` (payload).
- `mod.json` gains `payloadDir: "client-assets"`, `nativeClient.spritePatches` with `4K/` twins, `supportedBuilds`,
  `sdkVersionRange`, and `serverHalf.supportsGracefulFallback: true`.

### 6.8 Rejected alternatives

| Alternative | Why not |
|---|---|
| A LECE-drawn panel from existing SDK 1.8.1 APIs (a button in `ScreenSlot.AtlasTreeHeader`, a `.ui` window with stock ascendancy sprites) | Needs no L1/L2/L3/L6, but it is a fixed window that does not pan or zoom with the tree. Rejected for v1 in favour of the native wheel; it stays the contingency if spike stage A fails |
| The native Labyrinth selector (L4) | See L4 |
| An ascendancy family through `AscendancyPolicies` | Character-bound (invariant 1) |
| `AtlasPointRules.PointsHook`, `AtlasExtraPointsSpent` | They change native Atlas points (invariant 2) |
| Storing ascendancy nodes in native presets | Invariant 3 |
| Raising the "allowed" field of `0x3d` to hide spent ascendancy points | Each `0x3d` replaces the whole list and `ResolveAtlasExtraPointsSpent` sums only positive values (`GameEvents.cs:1936-1954`, `Atlas.cs:336-351`); the counter belongs to L3 |
| S1 and S5 | Section 6.3 |

## 7. Pitfalls

Pitfalls 1-25 come from the first version of this plan; 26-42 were found during the follow-up research.

| # | Pitfall | Status and avoidance |
|---|---|---|
| 1 | The Labyrinth selector replies with `0x39` and could change the character's ascendancy | Rewritten: the server ignores `0x39` for rows without character-tree nodes (`Progression.cs:3781-3787`). If the native selector is ever reused, guard it in a LECE detour of the Ascend handler (`0x140b6f890`), not in the shared writer (`0x140e27920`), which also sends `0x212` (`InstanceWaypoints.cs:140-153`) |
| 2 | An appended `Ascendancy` row with a null `Character`, or a duplicate graph Id | Server does not start (`AscendancyCatalog.cs:173-179,190`). `Character` 0-6, reserved Id range |
| 3 | The Labyrinth lists all rows of a class | Confirmed, no stock hide flag: L1b |
| 4 | Ascendancy nodes in native presets | Eat Atlas points, and an unknown saved Id blocks editing that preset (invariant 3) |
| 5 | Native code refunds off-graph nodes for free | Separate storage; native presets never hold ascendancy nodes |
| 6 | The native Atlas counter counts ascendancy nodes | L3 keeps them out of the native list; no server workaround (section 6.8) |
| 7 | An unmodded client receives unknown node Ids | Rewritten: with the client half installed, the whole server refuses clients without the same content (invariant 7); the digest ignores `.psg` until L6 step 4 |
| 8 | 3.29.3c | Tree hooks are 3.29.3d-only; the server half and chat work; L7 |
| 9 | The panel appears only after a zone reload | L2/L3 rebuild in place; fallback: reload the hideout, as the Labyrinth does (`Progression.cs:3759-3814`) |
| 10 | The start node | The Atlas tree has no implicit-start rule (`passive_tree_patch.cpp:353-372`); L3 reports the start as allocated; the server never charges or refunds it |
| 11 | Switching the Atlas tab | Push state after `AtlasPresetChanged` and on `ClientReady` |
| 12 | Effects are frozen when the map is created | Captured at Map Device activation (the native tree at first entry); tooltips say "changes take effect on your next Map" |
| 13 | Party play | Only the opener; tooltip |
| 14 | `PassiveSkillGraphId` collisions | Reserve 45950-45999 and record it in the LECE guide |
| 15 | Row numbers shift | String Ids only |
| 16 | Dead stats (30, shared by all mods) | Stock Atlas stats render on nodes; custom text through `FlavourText`/`ReminderStrings`. Which stat descriptions the Atlas tree reads is [live] |
| 17 | The panel overlaps Atlas nodes, jewel radii or popups | Groups outside the stock bounds; check at minimum and maximum zoom |
| 18 | Atlas vs ascendancy node frames | Spike stage B |
| 19 | The Atlas was complete before installing | Points are derived |
| 20 | Progress reset or a new league | `earnedHigh` and latches; dormant nodes instead of automatic refunds |
| 21 | Hardcore death | Resolved: state stays with the Hardcore league stash |
| 22 | Hot reload | Unload order, statics reset, recompute over `Program.InGame` |
| 23 | Art without Waypoint | Sprites need `spritePatches`; `RegisterSprite` is too late; stock background until the art is final |
| 24 | One language in `Ascendancy` rows | English, as in the game |
| 25 | Changing the choice | Atomic refund of all three trees, a price, `switches`; `PayCurrency` throws if `commit` fails |
| 26 | The bonus set mixes map kinds | Count regular maps by flags (section 3) |
| 27 | `/atlas_complete` does not fire `MapCompleted` | Recompute on `ClientReady` and other triggers |
| 28 | Voidstones can be removed and have no event | Latch; S9 optional |
| 29 | `AtlasPresetChanged` fires only on tab select and single allocate/refund | Also push on `ClientReady`; fix the doc in the S6 PR |
| 30 | `MapAtlas` runs twice with no seed | MA is pure; rolls happen in MO |
| 31 | Other code reads `run.Mods` | MO changes are visible to them (`PortalsFeature.cs:251,650`); keep changes minimal and documented |
| 32 | Additional map mods are rolled before MO | S7, or copy the roll |
| 33 | Hot paths | No per-hit or per-kill code; MA/MO run once per activation or instance |
| 34 | Writing `atlas.*` keys | Never (invariant 8) |
| 35 | Frozen `KeptAreaStats` | Never mutate; add stats in MA |
| 36 | `0x39` is a `u8`; 256+ rows wrap | L1 refuses more than 255 rows |
| 37 | Two mods with a full `ClientBridgeHost` on one client | RPC coexistence is [live]; check in the spike protocol stage |
| 38 | Graph Ids collide with other mods' rows | Reserved range; the server refuses to start on duplicates |
| 39 | With no passive graphs in `client.db`, an `atlas_`-prefixed node is allocatable natively (`AtlasModule.cs:1540-1576`) | Prefix `atlasasc_`; check whether the client requires `atlas_` |
| 40 | `ForbiddenJewels` keeps Atlas notables out only while passive graphs exist (`ForbiddenJewels.cs:72-106`) | Check the ascendancy rows never become Forbidden jewel candidates |
| 41 | Two Frida tools at once crash the client (`0xc0000409`, `live-testing.md:153-154`) | One agent; use LECE logs, or attach after the first instructions |
| 42 | Unwavering Vision disables scarab drops | Branch C tooltips say so |

## 8. Spike (3.29.3d, through `scripts/dev/live.ps1`)

Stage A blocks the client half. Use disposable saves, the real renderer (not `-Nullifier`) and one Frida agent at most.

| Stage | Steps | Decides |
|---|---|---|
| D0 data | Extract `art/uiimages1.txt` (LECE `IGameArchiveReader` or `scripts/dev/extract-data.ps1`); measure `PassiveSkillScreenBackground`, `Icon*Ascendancy*`, `*Ascendency.dds` and their `4K/` twins; read the `.psg` group fields | art sizes (section 5.3) |
| 0 baseline | Characters: C1 Elementalist, C2 unascended Witch, C3 Hierophant, C4 Juggernaut; `/atlas_complete`; LECE logs show `Recognized client build: 3.29.3d`, `[PASSIVE_TREE] Patched…`, `[ATLAS-CLUSTER] Armed…`, `SetGraph Atlas renderer=` | stop on any signature mismatch |
| Protocol | How often `0x129` is sent; whether the client sends `0x2a8` on login; `AscHello` next to another full `ClientBridgeHost` mod; the Orb of Unmaking `TypeHash` | S6, push triggers, pitfall 37 |
| **A (deciding)** | Offline-merge three variants into a new `.psg` group: F1 a canary without `AscendancyKey`, F2 `AscendancyKey = 7`, F3 `= 13`; cold start for each; open the Atlas at once and after a hideout reload | **PASS-A1**: button and round panel, L2 only swaps row and position. **A1-coupled**: only with the character's class, L2 hooks the consumers. **PARTIAL-A2**: free nodes, no panel, the native wheel needs an RFC for rendering. **FAIL-A3 / crash**: stop the client half and return to the user with the contingency |
| B (after PASS) | Background from the row or from the character; geometry relative to the root and `__col9/__col10`; pan and zoom | L2 size, art crop |
| C | A local test mod sends a sorted `0x3d`, or the plugin calls `Atlas_AllocateInternal`: does the native counter count ascendancy nodes (expected yes)? | L3 |
| D | Click a node; watch `ObserveClientPackets(0x3e)` and the Gateway log | `0x3e` sent: S2 or a sender hook. Nothing sent: L3 before stock. Optimistic insert: split on `SyncFromServer` |
| E | `0x7b` kind `0x0a` in the hideout for C1 (expect the tree) and C2 (expect the selector); Esc sends no `0x39` | confirms dropping L4 |
| F | `live.ps1 -Stop`, remove the overlay, restore the save, cold start stock | clean state |

The spike ends with one table, "already in the client / must be written / what it decides", with rows for: button and
panel in the Atlas, class binding, background from the row, geometry, native counter, points label, `0x3e`, implicit
start, reload, selector for ascended characters.

### 8.1 Stage A result (2026-12-18, 3.29.3d, LECE 1.8.1) [live]

Twelve robot runs with a drawn client. The variants were merged offline (LECE CLI `merge`: `PassiveSkills` 5706 → 5710
rows, a new `.psg` group of 4 nodes on graph ids 45950-45953) and mounted through an overlay folder, so the shared
client folder was never changed.

| Run | Variant | Character | New nodes drawn | Ascendancy button or panel | Crash |
|---|---|---|---|---|---|
| 0, 6 | stock | Witch | - | no | no |
| 1 | F1, no `AscendancyKey` | Witch | **yes** (the tree grows to fit the group) | no | no |
| 2, 3 | F2, `AscendancyKey` = Elementalist | Witch, Marauder | no | no | no |
| 4, 5 | F3, `AscendancyKey` = Hierophant | Templar, Marauder | no | no | no |
| 7-9 | stock | Elementalist Witch, Hierophant Templar (ascended) | - | no | no |
| 10 | F2 | Elementalist Witch (ascended) | no | no | no |
| 11 | F3 | Hierophant Templar (ascended) | no | no | no |

- The overlay's Atlas graph and passive rows load and draw (F1). As soon as the rows carry an `AscendancyKey`, the Atlas
  tree leaves them out for every class, and no ascendancy button or round panel appears: **FAIL-A3** on the "nodes
  missing" branch, without a crash.
- The same holds for characters with the matching ascendancy: an ascended Elementalist with F2 and an ascended
  Hierophant with F3 show an Atlas tree identical to stock (the rows do not even count toward the tree's bounds), and
  their character trees are unchanged as well.
- Offline reverse engineering of 3.29.3d agrees: the Atlas tree uses the same screen and view classes as the character
  tree, but the wheel is only created for a character graph next to a class start, and the main Atlas view always hides
  rows with an `AscendancyKey`.
- Consequence: the native wheel needs new LECE rendering (L2/L3), not only data. The client half waits for it: the
  contingency of section 6.8 (a LECE-drawn panel) was built and tested locally but is not part of this mod, and an RFC
  for drawing the ascendancy in the Atlas tree goes to LECE first. Until then the mod is played through `/atlasasc`.

## 9. Decisions

### 9.1 Decided

| # | Question | Decision |
|---|---|---|
| 1 | Native wheel or a LECE-drawn panel? | Native wheel only |
| 2 | What unlocks it? | Every regular map bonus objective (100 today), counted by kind: 2 points |
| 3 | Points 3 and 4? | All 4 Voidstones socketed at the same time: 2 points, latched |
| 4 | Names? | The Cartographer and The Voidbound |
| 5 | Respec prices? | Like a character ascendancy: one node 5 Atlas refund points or 10,000 gold; change = full refund, first free, then 10 Orbs of Unmaking or 50,000 gold |

### 9.2 Open (recommended default in brackets)

| # | Question | Default |
|---|---|---|
| 6 | Can Voidstone points be spent before the Atlas is complete? | [no: banked until unlock] |
| 7 | Allocations per Atlas tree or shared? | [per tree, shared choice] |
| 8 | Changing ascendancy or refunding while portals to your map are open? | [allowed, with a warning] |
| 9 | Dormant nodes or automatic refunds when spent exceeds earned? | [dormant, free to refund] |
| 10 | Voidbound A1: upstream S7 or a copied roll in the mod? | [S7 in the same PR as S6] |
| 11 | Cartographer B2: Nightmare conversion (needs new code) or a fallback node? | [fallback until conversion code exists] |
| 12 | Upstream PR S6 now or with the server half? | [with the server half] |
| 13 | Generate background and illustration concepts? | [yes, as a start for hand-finished art] |
| 14 | A third ascendancy (The Harrower) later? | [after v1] |

## 10. Milestones

- [x] Design plan and follow-up research (this PR)
- [x] Spike D0 and **stage A** (section 8.1: FAIL-A3 without a crash); baseline and protocol stages not run
- [x] Server half: state, derived points, triggers, choose/allocate/refund/switch with payments, `/atlasasc`; full cycle
      through chat on 3.29.3d (3.29.3c not run)
- [x] Effects: MA stats and MO nodes, party opener (checked live for The Voidbound in a map)
- [ ] Effects: check the exclusions (anomalies, pinnacles, invitations) and The Cartographer's nodes in a live map
- [x] Server end of the client protocol (definitions, state, requests over the mod channel)
- [ ] LECE RFC: draw an ascendancy group in the Atlas tree (L2/L3); then the native client half
- [ ] Contingency client half (section 6.8): a LECE panel was built and tested locally; not shipped, by decision
- [-] Upstream LocalExile PR S6 (+S7): not needed for the server half (refresh on existing events, copied roll); the
      doc fixes can go in a separate docs PR
- [ ] LECE RFC and PRs: L1/L1b, L2, L3 with click routing, L5 helpers, L6, graph-Id reservation (stage A failed, so
      L2/L3 must draw the group themselves)
- [ ] Client half: `.datpatch.json` rows, `.psg`, LECE plugin with the protocol, selection `.ui` window
- [ ] Art: concepts, finals, `spritePatches` with `4K/`, BC7/RGBA8, under 50 MB, Waypoint install without warnings
- [ ] Live checks on 3.29.3d: unlock, choice, allocate/refund, tab switch, change of choice, party opener, mod off/on, hot
      reload, Hardcore death, new league
- [ ] 3.29.3c: L7, or the documented chat fallback
- If stage A fails: stop the client half and return to the user with the contingency (section 6.8)

## 11. PR policy

- Upstream LocalExile PRs carry no committed tests (SRV `AGENTS.md:48` at `6d4c0b183`, `review-checklist.md:59-60`);
  gameplay changes are checked in game with `logs\`; the PR description names the layer.
- Upstream hooks name no mod: S6 is "Atlas window opened" for any subscriber.
- When this mod first depends on an unmerged LocalExile PR, this PR gets the `Requires LocalExile Update` label and a
  link to it.
- Mod changes stay inside `mods/atlasascendancy/`; the version goes up with the first functional change.

## Appendix A: UI strings (draft)

| Where | Text |
|---|---|
| Locked button tooltip | Atlas Ascendancy — Locked\nComplete every regular Atlas bonus objective to unlock ({0}/{1}). |
| Unlock (chat) | You have charted the whole Atlas. Open your Atlas to choose an Atlas Ascendancy. |
| Beacon | Choose your Atlas Ascendancy |
| Selection subtitle | Atlas Ascendancies change the Maps you open. Your character's Ascendancy and Bloodline are not affected. |
| Confirmation | Become the {0}? You can change your Atlas Ascendancy later. Your first change is free; after that it costs {1}. All Atlas Ascendancy passives on every Atlas tree are refunded when you change. |
| Later | You can choose at any time from the Atlas. |
| Counter | {0} Atlas Ascendancy Points Left (stock: "{0} Ascendancy Points Left") |
| Counter tooltip | Atlas completed ({1}/{2}): {3}/2\nAll four Voidstones socketed ({4}/4): {5}/2 |
| Banked | {0} point(s) banked — choose an Atlas Ascendancy to use them. |
| Node footer | Affects Maps you open. Applied when a Map is opened; changes take effect on your next Map. |
| Party | In a party, only the Atlas Ascendancy of the player who opened the Map applies. |
| Refund errors | Not enough Atlas Refund Points (requires {0}). / Refund the passives that depend on {0} first. |
| Switch confirmation | Change your Atlas Ascendancy? All Atlas Ascendancy passives on Atlas trees I, II and III will be refunded. Cost: {0}. |
| Dormant node | This passive is inactive: you have fewer Atlas Ascendancy Points than you spent. Refunding it is free. |
| Branch C note | Has no effect while Unwavering Vision is allocated. |

## Appendix B: File index

| File | Repo | Path |
|---|---|---|
| `AccountStash.cs` | SRV | [src/GameServer.Gateway/Saves/AccountStash.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Saves/AccountStash.cs) |
| `AscendancyCatalog.cs` | SRV | [src/GameServer.Gateway/Player/AscendancyCatalog.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Player/AscendancyCatalog.cs) |
| `AscendancyPolicies.cs` | SRV | [src/GameServer.Gateway/Player/AscendancyPolicies.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Player/AscendancyPolicies.cs) |
| `Atlas.cs` | SRV | [Modules/Core/Game/World/Atlas.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/World/Atlas.cs) |
| `AtlasModule.cs` | SRV | [Modules/Core/World/Atlas/AtlasModule.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/World/Atlas/AtlasModule.cs) |
| `AtlasPassives.cs` | SRV | [Modules/Core/Game/Passive/AtlasPassives.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/Passive/AtlasPassives.cs) |
| `AtlasPointRules.cs` | SRV | [src/GameServer.Gateway/Player/AtlasPointRules.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Player/AtlasPointRules.cs) |
| `AtlasProgress.cs` | SRV | [Modules/Core/World/Atlas/AtlasProgress.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/World/Atlas/AtlasProgress.cs) |
| `Client.cs` | SRV | [src/GameServer.Gateway/Modding/Client.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Modding/Client.cs) |
| `common.js` | SRV | [scripts/re/frida/common.js](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/scripts/re/frida/common.js) |
| `DescendancyCatalog.cs` | SRV | [src/GameServer.Gateway/Player/DescendancyCatalog.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Player/DescendancyCatalog.cs) |
| `EldritchAltars.cs` | SRV | [Modules/Core/World/Atlas/EldritchAltars.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/World/Atlas/EldritchAltars.cs) |
| `Experience.cs` | SRV | [Modules/Core/Game/Passive/Experience.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/Passive/Experience.cs) |
| `ForbiddenJewels.cs` | SRV | [src/GameServer.Gateway/Item/ForbiddenJewels.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Item/ForbiddenJewels.cs) |
| `GameEventPayloads.cs` | SRV | [src/GameServer.Gateway/Modding/GameEventPayloads.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Modding/GameEventPayloads.cs) |
| `GameEvents.cs` | SRV | [src/GameServer.Gateway/Modding/GameEvents.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Modding/GameEvents.cs) |
| `GameHooks.cs` | SRV | [Modules/Core/Game/Modding/GameHooks.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/Modding/GameHooks.cs) |
| `Hardcore.cs` | SRV | [Modules/Core/Game/Player/Hardcore.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/Player/Hardcore.cs) |
| `HardcoreDeathPersistence.cs` | SRV | [src/GameServer.Gateway/Saves/HardcoreDeathPersistence.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Saves/HardcoreDeathPersistence.cs) |
| `IMod.cs` | SRV | [src/GameServer.Modding/IMod.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Modding/IMod.cs) |
| `InstanceEntities.cs` | SRV | [src/GameServer.Core/Protocol/Instance/InstanceEntities.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Core/Protocol/Instance/InstanceEntities.cs) |
| `InstancePlayers.cs` | SRV | [src/GameServer.Gateway/Connection/InstancePlayers.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Connection/InstancePlayers.cs) |
| `InstanceStore.cs` | SRV | [src/GameServer.Gateway/Saves/InstanceStore.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Saves/InstanceStore.cs) |
| `InstanceWaypoints.cs` | SRV | [src/GameServer.Core/Protocol/Instance/InstanceWaypoints.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Core/Protocol/Instance/InstanceWaypoints.cs) |
| `IPlayerWorld.cs` | SRV | [src/GameServer.Gateway/Modding/IPlayerWorld.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Modding/IPlayerWorld.cs) |
| `Items.cs` | SRV | [Modules/Core/Game/Item/Items.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/Item/Items.cs) |
| `ItemMoves.cs` | SRV | [Modules/Core/Game/Item/ItemMoves.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/Item/ItemMoves.cs) |
| `KillRewards.cs` | SRV | [Modules/Core/Game/Combat/KillRewards.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/Combat/KillRewards.cs) |
| `LeagueCatalog.cs` | SRV | [src/GameServer.Core/Accounts/LeagueCatalog.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Core/Accounts/LeagueCatalog.cs) |
| `LeceHandshake.cs` | SRV | [src/GameServer.Gateway/Modding/LeceHandshake.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Modding/LeceHandshake.cs) |
| `MapAreaStats.cs` | SRV | [Modules/Core/Game/World/MapAreaStats.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/World/MapAreaStats.cs) |
| `MapBossFights.cs` | SRV | [src/GameServer.Gateway/World/MapBossFights.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/World/MapBossFights.cs) |
| `MapModApply.cs` | SRV | [Modules/Core/Game/World/MapModApply.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/World/MapModApply.cs) |
| `MapRun.cs` | SRV | [src/GameServer.Gateway/World/MapRun.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/World/MapRun.cs) |
| `MergedContentLoader.cs` | SRV | [src/GameServer.Gateway/Data/MergedContentLoader.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Data/MergedContentLoader.cs) |
| `ModHost.cs` | SRV | [src/GameServer.Gateway/Modding/ModHost.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Modding/ModHost.cs) |
| `MonsterMods.cs` | SRV | [Modules/Core/Game/Monster/Mods/MonsterMods.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/Monster/Mods/MonsterMods.cs) |
| `PassiveGraphs.cs` | SRV | [src/GameServer.Gateway/Passive/PassiveGraphs.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Passive/PassiveGraphs.cs) |
| `PortalsFeature.cs` | SRV | [Modules/Core/World/Portals/PortalsFeature.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/World/Portals/PortalsFeature.cs) |
| `Program.Connection.cs` | SRV | [src/GameServer.Gateway/Connection/Program.Connection.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Connection/Program.Connection.cs) |
| `Program.cs` | SRV | [src/GameServer.Gateway/Connection/Program.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Connection/Program.cs); in S1, [scripts/re/passive-graphs/Program.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/scripts/re/passive-graphs/Program.cs) |
| `Progression.cs` | SRV | [Modules/Core/Game/Passive/Progression.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/Passive/Progression.cs) |
| `Saves.cs` | SRV | [src/GameServer.Gateway/Saves/Saves.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Saves/Saves.cs) |
| `Stash.cs` | SRV | [Modules/Core/Game/Item/Stash.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Modules/Core/Game/Item/Stash.cs) |
| `Stat.g.cs` | SRV | [src/GameServer.Gateway/Data/Stat.g.cs](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/src/GameServer.Gateway/Data/Stat.g.cs) |
| `AGENTS.md`, `modding.md`, `live-testing.md`, `review-checklist.md`, `tooling.md`, `monsters.md` | SRV | [AGENTS.md](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/AGENTS.md), [Agents/docs/dev/modding.md](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Agents/docs/dev/modding.md), [Agents/docs/dev/live-testing.md](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Agents/docs/dev/live-testing.md), [Agents/docs/dev/review-checklist.md](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Agents/docs/dev/review-checklist.md), [Agents/docs/re/tooling.md](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Agents/docs/re/tooling.md), [Agents/status/monsters.md](https://github.com/LocalExile/LocalExile/blob/6d4c0b18387abc659cd803db8164b79ec6b1981e/Agents/status/monsters.md) |
| `address_table.cpp` | LECE | [src/native-shim/src/address_table.cpp](https://github.com/LocalExile/LocalExile-ClientExtender/blob/0f69a2b48888c05a426336564c2d8f841364d639/src/native-shim/src/address_table.cpp) |
| `atlas_cluster_jewels.cpp` | LECE | [src/native-shim/src/atlas_cluster_jewels.cpp](https://github.com/LocalExile/LocalExile-ClientExtender/blob/0f69a2b48888c05a426336564c2d8f841364d639/src/native-shim/src/atlas_cluster_jewels.cpp) |
| `passive_tree_patch.cpp`, `.hpp` | LECE | [src/native-shim/src/passive_tree_patch.cpp](https://github.com/LocalExile/LocalExile-ClientExtender/blob/0f69a2b48888c05a426336564c2d8f841364d639/src/native-shim/src/passive_tree_patch.cpp), [passive_tree_patch.hpp](https://github.com/LocalExile/LocalExile-ClientExtender/blob/0f69a2b48888c05a426336564c2d8f841364d639/src/native-shim/src/passive_tree_patch.hpp) |
| `Dat64Schema.cs` | LECE | [src/LocalExile.Client.AssetPipeline/Dat64/Dat64Schema.cs](https://github.com/LocalExile/LocalExile-ClientExtender/blob/0f69a2b48888c05a426336564c2d8f841364d639/src/LocalExile.Client.AssetPipeline/Dat64/Dat64Schema.cs) |
| `Dat64TablePolicy.cs` | LECE | [src/LocalExile.Client.AssetPipeline/Dat64/Dat64TablePolicy.cs](https://github.com/LocalExile/LocalExile-ClientExtender/blob/0f69a2b48888c05a426336564c2d8f841364d639/src/LocalExile.Client.AssetPipeline/Dat64/Dat64TablePolicy.cs) |
| `DatPatchMerger.cs` | LECE | [src/LocalExile.Client.AssetPipeline/Dat64/DatPatchMerger.cs](https://github.com/LocalExile/LocalExile-ClientExtender/blob/0f69a2b48888c05a426336564c2d8f841364d639/src/LocalExile.Client.AssetPipeline/Dat64/DatPatchMerger.cs) |
| `UiSpriteBuilder.cs` | LECE | [src/LocalExile.Client.AssetPipeline/UI/UiSpriteBuilder.cs](https://github.com/LocalExile/LocalExile-ClientExtender/blob/0f69a2b48888c05a426336564c2d8f841364d639/src/LocalExile.Client.AssetPipeline/UI/UiSpriteBuilder.cs) |
| `DualModPackageValidator.cs`, `LeceCacheBridge.cs`, `WaypointModInstaller.cs` | LECE | [src/LocalExile.Client.Waypoint/](https://github.com/LocalExile/LocalExile-ClientExtender/tree/0f69a2b48888c05a426336564c2d8f841364d639/src/LocalExile.Client.Waypoint) |
| `ServerBridgeRpc.cs` | LECE | [src/LocalExile.Client.ServerBridge/ServerBridgeRpc.cs](https://github.com/LocalExile/LocalExile-ClientExtender/blob/0f69a2b48888c05a426336564c2d8f841364d639/src/LocalExile.Client.ServerBridge/ServerBridgeRpc.cs) |
| `GameStateTypes.cs` | LECE | [src/LocalExile.Client.Sdk/Engine/GameStateTypes.cs](https://github.com/LocalExile/LocalExile-ClientExtender/blob/0f69a2b48888c05a426336564c2d8f841364d639/src/LocalExile.Client.Sdk/Engine/GameStateTypes.cs) |
| `passive-and-node-systems.md`, `content-and-assets.md`, `ui-and-screens.md`, `capabilities-and-limits.md`, `server-bridge.md` | LECE | [docs/guides/](https://github.com/LocalExile/LocalExile-ClientExtender/tree/0f69a2b48888c05a426336564c2d8f841364d639/docs/guides) |
| `passive-graph-api-rfc.md` | LECE | [docs/architecture/passive-graph-api-rfc.md](https://github.com/LocalExile/LocalExile-ClientExtender/blob/0f69a2b48888c05a426336564c2d8f841364d639/docs/architecture/passive-graph-api-rfc.md) |
| `DualModPackageValidator.cs` (WP) | WP | [src/Launcher.Core/NativeMods/Waypoint/DualModPackageValidator.cs](https://github.com/LocalExile/Waypoint/blob/c031d1e94f70c2bde2f04cb7500fa6c29141a46d/src/Launcher.Core/NativeMods/Waypoint/DualModPackageValidator.cs) |
| `EndlessStrand.Forge.cs`, `EndlessStrand.Milestones.cs` | MODS | `mods/endlessstrand/Server/` |
| `PassiveMultiplierMod.cs` | MODS | `mods/passivemultiplier/Server/` |
| `ServerBridgeLite.cs` | MODS | `mods/necropolis/Server/` |
| `LootToolsMod.cs`, `NativeBridgeProtocol.cs` | MODS | `mods/loottools/Server/` |
