using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Necropolis;

public sealed partial class NecropolisMod
{
    public const int GraveRows = 8;
    public const int GraveCols = 11;
    public const int GraveCount = GraveRows * GraveCols; // 88 graves (GraveRows / GraveCols number the slots only)

    /// <summary>Each grave slot's place in the real graveyard: NecropolisMain.arm's 88 graves stand in 17 rows of up to 9
    /// (rows about 24 cells apart, columns about 34), with gaps. A slot's row and column come from those positions (the
    /// slot numbering, kept for saves, does not follow them), and its neighbours are the graves next to it up, down, left
    /// and right; a gap breaks the chain.</summary>
    static (int Row, int Col)[]? _graveCells;
    static Dictionary<(int Row, int Col), int>? _graveAt;

    static (int Row, int Col) GraveCell(int slot)
    {
        var cells = GraveCells();
        return (uint)slot < (uint)cells.Length ? cells[slot] : (slot / GraveCols, slot % GraveCols);
    }

    static IEnumerable<int> GraveNeighbours(int slot)
    {
        GraveCells();
        var (r, c) = GraveCell(slot);
        foreach (var at in new[] { (r - 1, c), (r + 1, c), (r, c - 1), (r, c + 1) })
            if (_graveAt!.TryGetValue(at, out int n)) yield return n;
    }

    static (int Row, int Col)[] GraveCells()
    {
        if (_graveCells is { } known) return known;
        var spots = LoadGraveRoomSpots();
        var cells = new (int Row, int Col)[spots.Count];
        if (spots.Count == GraveCount)
        {
            var rows = Bands(spots.Select(p => p.Y), 10);
            var cols = Bands(spots.Select(p => p.X), 12);
            for (int i = 0; i < spots.Count; i++) cells[i] = (rows[spots[i].Y], cols[spots[i].X]);
        }
        else
            for (int i = 0; i < cells.Length; i++) cells[i] = (i / GraveCols, i % GraveCols);   // no layout: the old grid
        _graveAt = [];
        for (int i = 0; i < cells.Length; i++) _graveAt.TryAdd(cells[i], i);
        return _graveCells = cells;
    }

    /// <summary>Each value's band: the values sorted, a new band starting after a gap wider than <paramref name="gap"/>.</summary>
    static Dictionary<int, int> Bands(IEnumerable<int> values, int gap)
    {
        var sorted = values.Distinct().Order().ToArray();
        var band = new Dictionary<int, int>();
        int current = 0;
        for (int i = 0; i < sorted.Length; i++)
        {
            if (i > 0 && sorted[i] - sorted[i - 1] > gap) current++;
            band[sorted[i]] = current;
        }
        return band;
    }

    public sealed record GraveyardSummary(
        int BuriedCount,
        int AverageLevel,
        int FinalItemLevel,
        int ExplicitCount,
        int Quality,
        int TierRatingAll,
        int FractureChance,
        int SplitChance,
        int MirrorChance,
        int ExtraItemChance,
        int MinLinks,
        bool Corrupt,
        string? SpecialBase,
        string? InfluenceKind,
        string? UniqueLineage,
        Dictionary<string, int> TagMore,
        Dictionary<string, int> TagRarer,
        Dictionary<string, int> TagTier,
        Dictionary<string, int> FamilyNotConsumed,
        int PrefixMore,
        int SuffixMore,
        int RerollValues)
    {
        /// <summary>The "+N to Item Level" corpses' total (the item level is the corpses' average level plus this).</summary>
        public int ItemLevelBonus { get; init; }
        public int RerollSockets { get; init; }
        public int RerollLinks { get; init; }
        public int RerollDefences { get; init; }
        public int RerollImplicits { get; init; }
        /// <summary>Haunted (exclusive) modifiers' increased weight; null without an ExclusiveMods corpse (they cannot roll).</summary>
        public int? ExclusiveWeight { get; init; }
        /// <summary>Base rerolls keeping the highest level (RollBaseTypeHigherLevel).</summary>
        public int BaseRerolls { get; init; }
        /// <summary>A base group (Talisman, MinionWand, Ritual, Ward, Experimented) or a Ruthless base class (Ring, Amulet, Belt).</summary>
        public string? BaseGroup { get; init; }
        public string? BaseClass { get; init; }
        /// <summary>Attribute requirements the base must have ("+Str") or lack ("-Dex").</summary>
        public IReadOnlySet<string> AttributeRules { get; init; } = new HashSet<string>();
    }

    /// <summary>Buries a corpse from the character's Morgue into a Graveyard plot (0..87).</summary>
    async Task<bool> BuryCorpseAsync(Player player, int corpseId, int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= GraveCount) return false;
        if (_exorcising.ContainsKey(CharacterKey(player))) { await Tell(player, "Wait for Undertaker Arimor to finish the Exorcism."); return false; }
        var st = StateOf(player);
        CorpseEntry? corpse;
        lock (st)
        {
            if (st.Graves.ContainsKey(slotIndex)) return false;
            corpse = st.Morgue.FirstOrDefault(c => c.Id == corpseId);
            if (corpse is null) return false;
            st.Morgue.Remove(corpse);
            st.Graves[slotIndex] = corpse;
            // ReplaceWithRandomMod(AOE): buried, it (and its row and column neighbours) become random corpses, rarer crafts
            // more often (necropolis_random_craft_rare_crafts_more_common).
            if (NecropolisData.CraftModsById.TryGetValue(corpse.ModId, out var cm) && cm.EffectKind is "random_when_buried" or "random_aoe_when_buried")
            {
                var slots = new List<int> { slotIndex };
                if (cm.EffectKind == "random_aoe_when_buried")
                {
                    slots.AddRange(GraveNeighbours(slotIndex));
                }
                foreach (int at in slots)
                    if (st.Graves.TryGetValue(at, out var buried))
                    {
                        var fresh = RollCorpse(null, buried.Level, null, Random.Shared, Program.LeagueFor(player).HardMode, rareChance: 0.35);
                        buried.ModId = fresh.ModId;
                        buried.ModDisplay = fresh.ModDisplay;
                    }
            }
        }
        SaveState(player);
        await UpdateGraveVisualAsync(player, slotIndex, filled: true, playBeam: true);
        await Tell(player, $"Buried #{corpse.Id} [{corpse.Family} Lv{corpse.Level}] ({corpse.ModDisplay}) in Grave #{slotIndex + 1} (R{GraveCell(slotIndex).Row + 1}C{GraveCell(slotIndex).Col + 1}).");
        await PushState(player);
        return true;
    }

    /// <summary>Exhumes a buried corpse from a Graveyard plot back to the Morgue.</summary>
    async Task<bool> ExhumeCorpseAsync(Player player, int slotIndex)
    {
        if (_exorcising.ContainsKey(CharacterKey(player))) { await Tell(player, "Wait for Undertaker Arimor to finish the Exorcism."); return false; }
        var st = StateOf(player);
        CorpseEntry? corpse;
        lock (st)
        {
            if (!st.Graves.TryGetValue(slotIndex, out corpse)) return false;
            if (st.Morgue.Count >= _settings.MaxMorgueCorpses) return false;
            st.Graves.Remove(slotIndex);
            st.Morgue.Add(corpse);
        }
        SaveState(player);
        await UpdateGraveVisualAsync(player, slotIndex, filled: false);
        await Tell(player, $"Exhumed #{corpse.Id} ({corpse.ModDisplay}) back to Morgue.");
        await PushState(player);
        return true;
    }

    /// <summary>Returns all buried corpses back to the Morgue (up to capacity).</summary>
    async Task ClearGravesAsync(Player player)
    {
        if (_exorcising.ContainsKey(CharacterKey(player))) { await Tell(player, "Wait for Undertaker Arimor to finish the Exorcism."); return; }
        var st = StateOf(player);
        int moved = 0;
        var cleared = new List<int>();
        lock (st)
        {
            foreach (var kv in st.Graves.ToList())
            {
                if (st.Morgue.Count >= _settings.MaxMorgueCorpses) break;
                st.Graves.Remove(kv.Key);
                st.Morgue.Add(kv.Value);
                cleared.Add(kv.Key);
                moved++;
            }
        }
        SaveState(player);
        foreach (int s in cleared) await UpdateGraveVisualAsync(player, s, filled: false);
        await Tell(player, $"Exhumed {moved} corpse(s) back to the Morgue.");
        await PushState(player);
    }

    /// <summary>Computes the full Necropolis Graveyard crafting summary with row, column, and adjacent family multipliers.</summary>
    public static GraveyardSummary SummarizeGraves(Dictionary<int, CorpseEntry> graves)
    {
        var tagMore = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var tagRarer = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var tagTier = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var famNotConsumed = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        if (graves.Count == 0)
            return new GraveyardSummary(0, 68, 68, 4, 0, 0, 0, 0, 0, 0, 0, false, null, null, null,
                tagMore, tagRarer, tagTier, famNotConsumed, 0, 0, 0);

        // Pass 1: compute row, column, and adjacent family effect multipliers
        // Rows and columns are the graveyard's real ones (GraveCell), not the slot numbering.
        var rowBonus = new Dictionary<int, int>();
        var colBonus = new Dictionary<int, int>();
        foreach (var (slot, corpse) in graves)
        {
            if (!NecropolisData.CraftModsById.TryGetValue(corpse.ModId, out var cm)) continue;
            var (r, c) = GraveCell(slot);
            if (cm.EffectKind == "row_effect") rowBonus[r] = rowBonus.GetValueOrDefault(r) + cm.EffectValue;
            else if (cm.EffectKind == "col_effect") colBonus[c] = colBonus.GetValueOrDefault(c) + cm.EffectValue;
        }

        double MultiplierFor(int slot, CorpseEntry corpse)
        {
            var (r, c) = GraveCell(slot);
            int bonusPct = rowBonus.GetValueOrDefault(r) + colBonus.GetValueOrDefault(c);
            // The corpses in the graves next to it (up, down, left, right) that raise its family's effect
            foreach (int nSlot in GraveNeighbours(slot))
            {
                if (!graves.TryGetValue(nSlot, out var nb)) continue;
                if (!NecropolisData.CraftModsById.TryGetValue(nb.ModId, out var ncm)) continue;
                if (ncm.EffectKind == "adj_family_effect" && ncm.FamilyTarget.Equals(corpse.Family, StringComparison.OrdinalIgnoreCase))
                    bonusPct += ncm.EffectValue;
            }
            return 1.0 + bonusPct / 100.0;
        }

        // Pass 2: accumulate scaled effects
        int levelSum = 0, ilvlBonus = 0, explicitDelta = 0, quality = 0, tierAll = 0;
        int fracture = 0, split = 0, mirror = 0, extraItem = 0, minLinks = 0;
        int prefixMore = 0, suffixMore = 0, rerollValues = 0;
        int rerollSockets = 0, rerollLinks = 0, rerollDefences = 0, rerollImplicits = 0, baseRerolls = 0;
        int? exclusiveWeight = null;
        string? baseGroup = null, baseClass = null;
        var attributeRules = new HashSet<string>(StringComparer.Ordinal);
        bool corrupt = false;
        string? specialBase = null, influenceKind = null, uniqueLineage = null;

        foreach (var (slot, corpse) in graves)
        {
            levelSum += corpse.Level;
            if (!NecropolisData.CraftModsById.TryGetValue(corpse.ModId, out var cm)) continue;
            double mult = MultiplierFor(slot, corpse);
            int scaled = (int)Math.Round(cm.EffectValue * mult);

            switch (cm.EffectKind)
            {
                case "explicit_add": explicitDelta += cm.EffectValue; break;
                case "ilvl": ilvlBonus += scaled; break;
                case "quality": quality += scaled; break;
                case "tier_all": tierAll += scaled; break;
                case "fracture": fracture += scaled; break;
                case "split": split += scaled; break;
                case "mirror": mirror += scaled; break;
                case "extra_item": extraItem += scaled; break;
                case "min_links": minLinks = Math.Max(minLinks, cm.EffectValue); break;
                case "corrupt": corrupt = true; break;
                case "influence_se": influenceKind = "ShaperElder"; break;
                case "influence_conq": influenceKind = "Conqueror"; break;
                case "base_special": specialBase = cm.FamilyTarget; break;
                case "unique_lineage": uniqueLineage = cm.FamilyTarget; break;
                case "more_prefix": prefixMore += scaled; break;
                case "more_suffix": suffixMore += scaled; break;
                case "reroll_values": rerollValues += scaled; break;
                case "reroll_sockets": rerollSockets += scaled; break;
                case "reroll_links": rerollLinks += scaled; break;
                case "reroll_defences": rerollDefences += scaled; break;
                case "reroll_implicits": rerollImplicits += scaled; break;
                case "base_higher": baseRerolls += scaled; break;
                case "exclusive_mods": exclusiveWeight = (exclusiveWeight ?? 0) + scaled; break;
                case "base_group": baseGroup = cm.FamilyTarget; break;
                case "base_class": baseClass = cm.FamilyTarget; break;
                case "attr_req": attributeRules.Add(cm.FamilyTarget); break;
                case "more_tag" when !string.IsNullOrEmpty(cm.ModTag):
                    tagMore[cm.ModTag] = tagMore.GetValueOrDefault(cm.ModTag) + scaled; break;
                case "rarer_tag" when !string.IsNullOrEmpty(cm.ModTag):
                    tagRarer[cm.ModTag] = tagRarer.GetValueOrDefault(cm.ModTag) + scaled; break;
                case "tier_tag" when !string.IsNullOrEmpty(cm.ModTag):
                    tagTier[cm.ModTag] = tagTier.GetValueOrDefault(cm.ModTag) + scaled; break;
                case "not_consumed" when !string.IsNullOrEmpty(cm.FamilyTarget):
                    famNotConsumed[cm.FamilyTarget] = famNotConsumed.GetValueOrDefault(cm.FamilyTarget) + scaled; break;
            }
        }

        int avgLvl = Math.Clamp((int)Math.Round((double)levelSum / graves.Count), 1, 86);
        int finalIlvl = Math.Clamp(avgLvl + ilvlBonus, 1, 100);
        int explicitCount = Math.Clamp(4 + explicitDelta, 1, 6);

        return new GraveyardSummary(
            graves.Count, avgLvl, finalIlvl, explicitCount, Math.Clamp(quality, 0, 30),
            tierAll, fracture, split, mirror, extraItem, minLinks, corrupt,
            specialBase, influenceKind, uniqueLineage, tagMore, tagRarer, tagTier, famNotConsumed,
            prefixMore, suffixMore, rerollValues)
        {
            ItemLevelBonus = ilvlBonus, RerollSockets = rerollSockets, RerollLinks = rerollLinks, RerollDefences = rerollDefences, RerollImplicits = rerollImplicits,
            ExclusiveWeight = exclusiveWeight, BaseRerolls = baseRerolls, BaseGroup = baseGroup, BaseClass = baseClass,
            AttributeRules = attributeRules,
        };
    }

    /// <summary>Executes the Necropolis Exorcism crafting ritual, generating real PoE item(s) into the player's inventory.</summary>
    async Task<bool> ExorciseCraftAsync(Player player, string? itemTypeOverride = null, int graveSlot = -1, string? baseId = null)
    {
        var st = StateOf(player);
        Dictionary<int, CorpseEntry> snapshot;
        string itemTypeId;
        lock (st)
        {
            if (st.Graves.Count == 0)
            {
                _ = Tell(player, "Bury at least one corpse in the Graveyard before exorcising!");
                return false;
            }
            if (graveSlot < 0) graveSlot = st.TomeSlot;
            // Retail: the craft takes the corpse the Tome was opened on and every corpse connected to it by row or column.
            snapshot = graveSlot >= 0 && st.Graves.ContainsKey(graveSlot) ? ConnectedGraves(st.Graves, graveSlot) : new Dictionary<int, CorpseEntry>(st.Graves);
            if (!string.IsNullOrEmpty(itemTypeOverride)) st.SelectedItemType = itemTypeOverride;
            itemTypeId = st.SelectedItemType;
            baseId ??= st.SelectedBaseId;
        }

        var summary = SummarizeGraves(snapshot);
        // A Ruthless ring / amulet / belt corpse sets the craft's item type.
        if (summary.BaseClass is { } forcedClass) { itemTypeId = forcedClass; baseId = null; }
        var catalog = Game.ItemsFor(player);
        var rolls = Game.RollsFor(player);
        if (catalog is null || rolls is null) return false;

        var rng = Random.Shared;
        // Four corpses haunted by four different members of one family craft that family's unique (retail).
        string? uniqueName = CompleteUniqueFamily(snapshot) is { } family ? UniqueOfFamily.GetValueOrDefault(family) : null;
        var baseType = uniqueName is null ? ChosenCraftBase(catalog, itemTypeId, baseId, summary) ?? PickCraftBaseType(catalog, itemTypeId, summary, rng) : null;
        if (uniqueName is null && baseType is not null && !MeetsAttributeRules(catalog, baseType, summary))
            baseType = PickCraftBaseType(catalog, itemTypeId, summary, rng) ?? baseType;
        if (uniqueName is null && baseType is null)
        {
            await Tell(player, $"Could not find a craftable base item for '{itemTypeId}'.");
            return false;
        }

        // Determine how many items to produce (base 1 + additional item chance)
        int itemCount = 1 + summary.ExtraItemChance / 100;
        if (rng.Next(100) < summary.ExtraItemChance % 100) itemCount++;
        itemCount = Math.Clamp(itemCount, 1, 4);

        var craftedItems = new List<Item>();
        for (int n = 0; n < itemCount; n++)
        {
            Item item;
            if (uniqueName is not null)
            {
                // The family's unique, still affected by the other corpses: item level and corruption.
                if (Game.UniquesFor(player).Create(uniqueName, rng) is not { } unique)
                {
                    await Tell(player, $"{uniqueName} is not available on this server.");
                    return false;
                }
                item = unique with
                {
                    ItemLevel = (byte)Math.Clamp(Math.Max(unique.ItemLevel, summary.FinalItemLevel), 1, 100),
                    Corrupted = unique.Corrupted || summary.Corrupt,
                };
                baseType ??= catalog.ByHash(item.TypeHash);
            }
            else item = RollExorcisedItem(catalog, rolls, baseType!, summary, rng);
            // Split: the item and its copy are both Split, as a Beastcrafted split.
            bool split = summary.SplitChance > 0 && rng.Next(100) < Math.Min(100, summary.SplitChance);
            if (split) item = item with { Split = true };
            craftedItems.Add(item);
            if (split) craftedItems.Add(item);
            // Mirrored copy
            if (summary.MirrorChance > 0 && rng.Next(100) < Math.Min(100, summary.MirrorChance))
            {
                craftedItems.Add(item with { Mirrored = true });
            }
        }

        string craftedName = uniqueName ?? baseType?.Name ?? "item";

        // Where the area allows no loot on its ground the items go to the inventory instead: that needs the room first.
        bool toGround = GameEvents.AllowsLoot(player);
        if (!toGround && !Game.ItemsOf(player).Fits(PlayerInventories.MainInventory, craftedItems[0], Game.ShapeOf))
        {
            await Tell(player, "Make room in your inventory to receive the exorcised item!");
            return false;
        }

        // One Exorcism at a time per character (and no burying or exhuming meanwhile): the graves stay as they are until
        // the ritual has played and the items are delivered.
        if (!_exorcising.TryAdd(CharacterKey(player), 0))
        {
            await Tell(player, "Undertaker Arimor is already performing an Exorcism.");
            return false;
        }
        bool ritual = false;
        var ritualInstance = player.Instance;
        try
        {
            // Which corpses the craft consumes (respecting FamilyCorpsesNotConsumed chances), decided now and applied only
            // when the items are delivered: leaving during the ritual keeps every corpse and makes nothing.
            int kept = 0;
            var consumedSlots = new List<int>();
            foreach (var (slot, corpse) in snapshot)
            {
                int keepChance = summary.FamilyNotConsumed.GetValueOrDefault(corpse.Family);
                if (keepChance > 0 && rng.Next(100) < Math.Min(90, keepChance)) { kept++; continue; }
                consumedSlots.Add(slot);
            }

            // The retail ritual: Arimor reads from his tome (his performing_craft state) while the spirits rise from the
            // graves (their beams; the graves keep their corpses until the items are delivered), then closes it.
            ritual = await SetArimorCraftingAsync(player, true);
            foreach (int slot in consumedSlots) await PlayGraveBeamAsync(player, slot);
            if (ritual)
            {
                await Task.Delay(ExorcismReadingTime);
                ritual = !await ResetArimorAsync(player, ritualInstance);
                await Task.Delay(ExorcismCloseTime);
            }
            if (player.Closed || player.LeavingArea)
            {
                // Left during the ritual: nothing is consumed and nothing made; the graves still show their corpses.
                _mod.Log($"necropolis: {player.Character.Name} left during an Exorcism; its {consumedSlots.Count} corpse(s) stay buried");
                return false;
            }
            lock (st)
                foreach (int slot in consumedSlots)
                    if (st.Graves.TryGetValue(slot, out var buried) && ReferenceEquals(buried, snapshot[slot])) st.Graves.Remove(slot);
            SaveState(player);
            foreach (int slot in consumedSlots) await UpdateGraveVisualAsync(player, slot, filled: false);

            // Every crafted item is delivered: on the ground where the area allows loot, else into the inventory, and
            // what does not fit there drops at the player's feet rather than being lost.
            var overflow = new List<Item>();
            if (toGround) overflow.AddRange(craftedItems);
            else
            {
                var inv = Game.ItemsOf(player);
                const byte row = PlayerInventories.MainInventory;
                foreach (var item in craftedItems)
                {
                    if (!inv.Fits(row, item, Game.ShapeOf)) { overflow.Add(item); continue; }
                    var added = Saves.Atomically(() =>
                    {
                        var res = inv.AddStacked(row, item, Game.ShapeOf);
                        if (res.Left != 0) throw new InvalidOperationException("Inventory full during Exorcism");
                        return res;
                    });
                    await Program.PlayerOf(player).Send(
                        InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), added.RemovedIds, added.AddedItems),
                        $"0x00bf Necropolis Exorcism crafted {craftedName}");
                }
            }
            if (overflow.Count > 0)
            {
                var pos = player.Walk.Position(player.Frames.Now(player));
                for (int i = 0; i < overflow.Count; i++)
                {
                    double angle = rng.NextDouble() * Math.Tau + i * 1.3;
                    int radius = 3 + i % 4;
                    var cell = player.Layout.Near(((int)Math.Round(pos.X + Math.Cos(angle) * radius), (int)Math.Round(pos.Y + Math.Sin(angle) * radius)));
                    var ground = new WorldItemObject(cell.X, cell.Y, GameEvents.PrepareGroundItem(player, overflow[i]));
                    uint gid = player.Instance.Ground.Add(ground, player);
                    await Game.SendGroundItem(player, gid, ground, $"0x02bb Necropolis Exorcism crafted {craftedName} 0x{gid:x} at ({cell.X}, {cell.Y})", justDropped: true);
                }
            }
            lock (st) st.TotalCrafted += craftedItems.Count;
            SaveState(player);

            await Tell(player, $"Exorcism complete! Crafted {craftedItems.Count}x {craftedName} (iLvl {summary.FinalItemLevel}, {summary.ExplicitCount} mods)" +
                (!toGround && overflow.Count > 0 ? $" — {overflow.Count} did not fit your inventory and dropped at your feet" : "") +
                (kept > 0 ? $" — {kept} corpse(s) were spared!" : "."));
            await PushState(player);
            return true;
        }
        finally
        {
            // Arimor never stays mid-ritual for the others, even when the crafting player left during it.
            if (ritual) await ResetArimorAsync(player, ritualInstance);
            _exorcising.TryRemove(CharacterKey(player), out _);
        }
    }

    readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> _exorcising = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>How long Arimor reads from his tome (tomb_reading_from_idle_01) before he closes it, and how long the
    /// close takes (close_book_01) before the items come.</summary>
    static readonly TimeSpan ExorcismReadingTime = TimeSpan.FromSeconds(3.5), ExorcismCloseTime = TimeSpan.FromSeconds(1.2);

    /// <summary>Sets Undertaker Arimor's shared state performing_craft (GraveyardKeeperNecropolis.ot): 1 opens his tome
    /// and plays grave_craft/teleport.ao, 0 closes it. False where he is not standing (outside The Necropolis).</summary>
    /// <summary>Ends Arimor's ritual pose for the instance: through the crafting player, or, when they left during it,
    /// through another player still there. True once sent (or nobody is left to see it).</summary>
    async Task<bool> ResetArimorAsync(Player player, InstanceState instance)
    {
        var sender = !player.Closed && !player.LeavingArea && ReferenceEquals(player.Instance, instance) ? player
            : instance.InGamePlayers().FirstOrDefault(p => !p.Closed && !p.LeavingArea && ReferenceEquals(p.Instance, instance));
        if (sender is null) return true;
        try { return await SetArimorCraftingAsync(sender, false); }
        catch (Exception ex) { _mod.Log($"necropolis: resetting Arimor failed: {ex.Message}"); return false; }
    }

    /// <summary>A grave's Exorcism spirit beam, its corpse left as it is.</summary>
    async Task PlayGraveBeamAsync(Player player, int slot)
    {
        if (!_hubInstances.TryGetValue(player.Instance, out var hub) || !hub.SlotToGrave.TryGetValue(slot, out var entry)) return;
        try { await Game.PlayEffect(player, NecropolisCraftBeamAo, (entry.X, entry.Y), 2.5, 1.0f); }
        catch { }
    }

    async Task<bool> SetArimorCraftingAsync(Player player, bool on)
    {
        if (!IsHub(player) || !_hubInstances.TryGetValue(player.Instance, out var hub) || hub.ArimorId == 0) return false;
        if (Game.Npcs.Find(ArimorNpcId) is not { StateMachine: { } sm, Components: { } components }) return false;
        int index = components.ToList().IndexOf("StateMachine");
        if (index < 0 || sm.IndexOf("performing_craft") < 0) return false;
        await Game.SendWorldRecord(player, hub.ArimorId,
            InstanceEntities.StateMachineUpdate(hub.ArimorId, (byte)index, sm.Set("performing_craft", on ? 1 : 0)),
            $"0x02bc Undertaker Arimor performing_craft={(on ? 1 : 0)}");
        return true;
    }

    static readonly Dictionary<string, string> ClassOfItemType = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Helmet"] = "Helmet", ["BodyArmour"] = "Body Armour", ["Gloves"] = "Gloves", ["Boots"] = "Boots", ["Shield"] = "Shield",
        ["Belt"] = "Belt", ["Amulet"] = "Amulet", ["Ring"] = "Ring", ["Dagger"] = "Dagger", ["RuneDagger"] = "Rune Dagger",
        ["Bow"] = "Bow", ["Quiver"] = "Quiver", ["OneHandMace"] = "One Hand Mace", ["Sceptre"] = "Sceptre",
        ["TwoHandMace"] = "Two Hand Mace", ["OneHandAxe"] = "One Hand Axe", ["TwoHandAxe"] = "Two Hand Axe",
        ["OneHandSword"] = "One Hand Sword", ["TwoHandSword"] = "Two Hand Sword", ["Staff"] = "Staff", ["Warstaff"] = "Warstaff",
        ["Claw"] = "Claw", ["Wand"] = "Wand",
    };

    /// <summary>The bases of an exclusive-craft group (BaseItemTypes ids): Talismans, minion wands, Ritual and Ward (Expedition)
    /// armour, and Heist's experimented weapons.</summary>
    static bool InBaseGroup(ItemCatalog.BaseType b, string group)
    {
        string id = b.Id;
        return group switch
        {
            "Talisman" => id.Contains("/Talismans/", StringComparison.Ordinal),
            "MinionWand" => id.Contains("/Wands/WandMinion", StringComparison.Ordinal) || id.EndsWith("/WandAtlas1", StringComparison.Ordinal),
            "Ritual" => id.Contains("/Armours/", StringComparison.Ordinal) && System.Text.RegularExpressions.Regex.IsMatch(id, @"Ritual\d+$"),
            "Ward" => id.Contains("/Armours/", StringComparison.Ordinal) && System.Text.RegularExpressions.Regex.IsMatch(id, @"Expedition\d+$"),
            "Experimented" => id.Contains("/Weapons/", StringComparison.Ordinal) && System.Text.RegularExpressions.Regex.IsMatch(id, @"[A-Za-z]E[123]$"),
            _ => false,
        };
    }

    /// <summary>Whether the base meets the corpses' attribute rules ("+Str": requires Strength, "-Str": does not).</summary>
    static bool MeetsAttributeRules(ItemCatalog catalog, ItemCatalog.BaseType b, GraveyardSummary summary)
    {
        if (summary.AttributeRules.Count == 0) return true;
        var (str, dex, intel) = catalog.Requirements(b);
        foreach (string rule in summary.AttributeRules)
        {
            int value = rule[1..] switch { "Str" => str, "Dex" => dex, _ => intel };
            if (rule[0] == '+' ? value <= 0 : value > 0) return false;
        }
        return true;
    }

    /// <summary>A random base for the craft: the forced special base, else one of the corpses' base group, else one of the
    /// item type's retail Tome bases (NecropolisCraftBases) at or below the item level, meeting the attribute rules;
    /// RollBaseTypeHigherLevel rolls it again and keeps the highest level.</summary>
    static ItemCatalog.BaseType? PickCraftBaseType(ItemCatalog catalog, string itemTypeId, GraveyardSummary summary, Random rng)
    {
        if (!string.IsNullOrEmpty(summary.SpecialBase))
        {
            var special = catalog.All.FirstOrDefault(b => b.Supported && b.Name.Equals(summary.SpecialBase, StringComparison.OrdinalIgnoreCase));
            if (special is not null) return special;
        }
        int level = Math.Max(1, summary.FinalItemLevel);
        List<ItemCatalog.BaseType> candidates;
        if (summary.BaseGroup is { } group)
        {
            var all = catalog.All.Where(b => b.Supported && InBaseGroup(b, group)).ToList();
            candidates = all.Where(b => b.DropLevel <= level).ToList();
            if (candidates.Count == 0) candidates = [.. all.OrderBy(b => b.DropLevel).Take(1)];
        }
        else
        {
            candidates = CraftBasesFor(catalog, itemTypeId, level);
            if (candidates.Count == 0 && ClassOfItemType.TryGetValue(itemTypeId, out string? cls))
                candidates = catalog.All.Where(b => b.Supported && b.Class.Equals(cls, StringComparison.OrdinalIgnoreCase) && b.DropLevel <= level).ToList();
        }
        var allowed = candidates.Where(b => MeetsAttributeRules(catalog, b, summary)).ToList();
        if (allowed.Count > 0) candidates = allowed;
        if (candidates.Count == 0) return null;
        var pick = candidates[rng.Next(candidates.Count)];
        for (int i = 0; i < summary.BaseRerolls; i++)
        {
            var next = candidates[rng.Next(candidates.Count)];
            if (next.DropLevel > pick.DropLevel) pick = next;
        }
        return pick;
    }

    /// <summary>The buried corpses connected to <paramref name="slot"/> through row or column neighbours (never diagonals),
    /// as the retail craft takes them.</summary>
    static Dictionary<int, CorpseEntry> ConnectedGraves(IReadOnlyDictionary<int, CorpseEntry> graves, int slot)
    {
        var group = new Dictionary<int, CorpseEntry>();
        var todo = new Stack<int>();
        todo.Push(slot);
        while (todo.Count > 0)
        {
            int s = todo.Pop();
            if (group.ContainsKey(s) || !graves.TryGetValue(s, out var corpse)) continue;
            group[s] = corpse;
            foreach (int n in GraveNeighbours(s)) todo.Push(n);
        }
        return group;
    }

    /// <summary>The five Eternal families' uniques (retail, poewiki "The Necropolis").</summary>
    static readonly Dictionary<string, string> UniqueOfFamily = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Perandus"] = "The Perandus Pact", ["Phrecia"] = "The Hand of Phrecia", ["Veruso"] = "Veruso's Ambition",
        ["Nevalius"] = "Nevalius Inheritance", ["Grattus"] = "Grattus Signet",
    };

    /// <summary>The family whose four members (crafting mods &lt;Family&gt;1..4) are all among the corpses, or null.</summary>
    static string? CompleteUniqueFamily(IReadOnlyDictionary<int, CorpseEntry> graves)
    {
        foreach (string family in UniqueOfFamily.Keys)
        {
            var members = graves.Values.Select(c => c.ModId)
                .Where(id => id.StartsWith(family, StringComparison.OrdinalIgnoreCase) && id.Length > family.Length && char.IsDigit(id[family.Length]))
                .Select(id => id[family.Length]).Distinct().Count();
            if (members >= 4) return family;
        }
        return null;
    }

    /// <summary>The Tome's bases for an item type (NecropolisCraftBases, the retail list), at or below the craft's item level,
    /// lowest level first.</summary>
    static List<ItemCatalog.BaseType> CraftBasesFor(ItemCatalog catalog, string itemTypeId, int itemLevel)
    {
        var list = new List<ItemCatalog.BaseType>();
        if (ClientTables.TableOrNull("NecropolisCraftBases") is not { } bases || ClientTables.TableOrNull("NecropolisCraftItemTypes") is not { } types
            || ClientTables.TableOrNull("BaseItemTypes") is not { } bit) return list;
        int? typeRow = types.FirstOrDefault(t => string.Equals(t.TextOrNull("Id"), itemTypeId, StringComparison.OrdinalIgnoreCase)).Table is null ? null
            : types.First(t => string.Equals(t.TextOrNull("Id"), itemTypeId, StringComparison.OrdinalIgnoreCase)).Index;
        if (typeRow is null) return list;
        foreach (var b in bases)
        {
            if (b.IntOrNull("CraftItemType") != typeRow || b.IntOrNull("BaseItem") is not int row) continue;
            if (bit.Row(row)?.TextOrNull("Id") is { } id && catalog.Find(id) is { Supported: true } t && t.DropLevel <= Math.Max(1, itemLevel))
                list.Add(t);
        }
        return [.. list.DistinctBy(t => t.Id).OrderBy(t => t.DropLevel).ThenBy(t => t.Name)];
    }

    /// <summary>The base chosen in the Tome, while it is still one of the craft's bases.</summary>
    static ItemCatalog.BaseType? ChosenCraftBase(ItemCatalog catalog, string itemTypeId, string? baseId, GraveyardSummary summary) =>
        string.IsNullOrEmpty(baseId) || !string.IsNullOrEmpty(summary.SpecialBase) || summary.BaseGroup is not null ? null
            : CraftBasesFor(catalog, itemTypeId, summary.FinalItemLevel).FirstOrDefault(t => t.Id == baseId);

    /// <summary>The Haunted explicit modifiers grave crafts can give armour (Mods spawning on the necropolis_&lt;slot&gt;
    /// tags, which only grave-crafted items carry), with their spawn weight.</summary>
    static IEnumerable<(ModCatalog.Mod Mod, int Weight)> HauntedItemMods(ItemCatalog catalog, ItemCatalog.BaseType baseType)
    {
        string? tag = baseType.Class switch
        {
            "Helmet" => "necropolis_helmet", "Body Armour" => "necropolis_body_armour",
            "Gloves" => "necropolis_gloves", "Boots" => "necropolis_boots", _ => null,
        };
        if (tag is null) yield break;
        foreach (var mod in catalog.Mods.All)
            if (mod.Id.StartsWith("NecropolisCrafting", StringComparison.Ordinal)
                && mod.SpawnWeights.FirstOrDefault(sw => sw.Tag == tag).Weight is > 0 and var w)
                yield return (mod, w);
    }

    static Item RollExorcisedItem(ItemCatalog catalog, ItemRolls rolls, ItemCatalog.BaseType baseType, GraveyardSummary summary, Random rng)
    {
        // Base defences: the best of 1 + RerollBaseDefences rolls.
        byte? defence = null;
        if (baseType.Components.Contains("Armour"))
        {
            defence = ItemCatalog.RollDefence(rng);
            for (int i = 0; i < summary.RerollDefences; i++) defence = Math.Max(defence.Value, ItemCatalog.RollDefence(rng));
        }
        var item = ItemCatalog.Create(baseType, random: rng, defenceBaseRoll: defence) with
        {
            ItemLevel = (byte)Math.Clamp(summary.FinalItemLevel, 1, 100),
            Rarity = ItemRarity.Rare,
            Identified = true,
            Quality = (byte)Math.Clamp(summary.Quality, 0, 30),
        };
        // The base's own implicits stay (Create rolled them); RerollImplicits keeps the best of several rolls of each.
        var implicits = item.Mods.Where(m => m.Section != ModSection.Explicit).ToList();
        if (summary.RerollImplicits > 0)
            for (int i = 0; i < implicits.Count; i++)
                if (implicits[i].Section == ModSection.Implicit && catalog.Mods.ByHash(implicits[i].Hash) is { } imod)
                    implicits[i] = RollBestModValues(imod, 1 + summary.RerollImplicits, rng) with { Section = ModSection.Implicit };

        // Influence
        if (summary.InfluenceKind == "ShaperElder")
        {
            item = item with { Influences = rng.Next(2) == 0 ? ItemInfluence.Shaper : ItemInfluence.Elder };
        }
        else if (summary.InfluenceKind == "Conqueror")
        {
            ItemInfluence[] conqs = [ItemInfluence.Crusader, ItemInfluence.Redeemer, ItemInfluence.Hunter, ItemInfluence.Warlord];
            item = item with { Influences = conqs[rng.Next(conqs.Length)] };
        }

        // Build weighted mod pool using Necropolis tag multipliers & Modifier Tier Rating
        // Haunted (exclusive) modifiers only with an ExclusiveMods corpse, at its increased weight.
        var rawPool = rolls.Pool(baseType, item).ToList();
        if (summary.ExclusiveWeight is int exclusive)
            rawPool.AddRange(HauntedItemMods(catalog, baseType).Select(h => (h.Mod, (int)Math.Round(h.Weight * (1 + exclusive / 100.0)))));
        var chosenMods = new List<ItemMod>();
        var usedFamilies = new HashSet<int>();
        int prefixes = 0, suffixes = 0;

        // Modifier Tier Rating: within each modifier family, weight moves from its lower tiers to its higher ones, more the
        // higher the rating (the corpses' all-modifier rating plus the tag ratings the modifier matches); the family's
        // total weight is kept, so the rating raises tiers without changing which kinds of modifiers roll.
        var tierShift = new Dictionary<ModCatalog.Mod, double>();
        foreach (var family in rawPool.Where(p => p.Mod.Families.Count > 0 && p.Weight > 0).GroupBy(p => p.Mod.Families[0]))
        {
            var members = family.ToList();
            int top = members.Max(p => p.Mod.Level), bottom = members.Min(p => p.Mod.Level);
            if (top <= bottom) continue;
            var factors = new List<(ModCatalog.Mod Mod, int Weight, double Factor)>();
            foreach (var (mod, weight) in members)
            {
                int rating = summary.TierRatingAll;
                foreach (var kv in summary.TagTier)
                    if (ModMatchesTag(mod, kv.Key)) rating += kv.Value;
                if (rating <= 0) { factors.Add((mod, weight, 1.0)); continue; }
                double rank = (mod.Level - bottom) / (double)(top - bottom);         // 0 the lowest tier, 1 the highest
                factors.Add((mod, weight, Math.Exp(rating / 100.0 * 3.0 * (rank - 0.5))));
            }
            double before = factors.Sum(x => (double)x.Weight), after = factors.Sum(x => x.Weight * x.Factor);
            if (after <= 0) continue;
            foreach (var x in factors) tierShift[x.Mod] = x.Factor * before / after;
        }

        for (int i = 0; i < summary.ExplicitCount; i++)
        {
            var weighted = new List<(ModCatalog.Mod Mod, double Weight)>();
            double totalWeight = 0;

            foreach (var (mod, baseWeight) in rawPool)
            {
                if (baseWeight <= 0) continue;
                if (mod.GenerationType == ItemRolls.Prefix && prefixes >= 3) continue;
                if (mod.GenerationType == ItemRolls.Suffix && suffixes >= 3) continue;
                if (mod.GenerationType is not (ItemRolls.Prefix or ItemRolls.Suffix)) continue;
                if (mod.Families.Any(usedFamilies.Contains)) continue;

                double w = baseWeight * tierShift.GetValueOrDefault(mod, 1.0);
                if (mod.GenerationType == ItemRolls.Prefix && summary.PrefixMore > 0)
                    w *= 1.0 + summary.PrefixMore / 100.0;
                if (mod.GenerationType == ItemRolls.Suffix && summary.SuffixMore > 0)
                    w *= 1.0 + summary.SuffixMore / 100.0;

                foreach (var kv in summary.TagMore)
                    if (ModMatchesTag(mod, kv.Key)) w *= 1.0 + kv.Value / 100.0;
                foreach (var kv in summary.TagRarer)
                    if (ModMatchesTag(mod, kv.Key)) w /= 1.0 + kv.Value / 100.0;

                if (w <= 0.01) continue;
                weighted.Add((mod, w));
                totalWeight += w;
            }

            if (weighted.Count == 0 || totalWeight <= 0) break;

            double pick = rng.NextDouble() * totalWeight;
            ModCatalog.Mod selected = weighted[^1].Mod;
            foreach (var (mod, w) in weighted)
            {
                pick -= w;
                if (pick <= 0) { selected = mod; break; }
            }

            // Roll explicit stat values (keeping best if RerollExplicitValues corpses were buried)
            int rollCount = 1 + Math.Clamp(summary.RerollValues, 0, 12);
            var rolled = RollBestModValues(selected, rollCount, rng);
            chosenMods.Add(rolled);
            foreach (int fam in selected.Families) usedFamilies.Add(fam);
            if (selected.GenerationType == ItemRolls.Prefix) prefixes++;
            else suffixes++;
        }

        // Apply Fracturing (in LocalExile, the first FracturedCount explicit mods are fractured)
        byte fracturedCount = 0;
        if (summary.FractureChance > 0 && chosenMods.Count > 0)
        {
            int fracCount = summary.FractureChance / 100 + (rng.Next(100) < summary.FractureChance % 100 ? 1 : 0);
            // Retail: each full 100% fractures one explicit modifier and the rest is a chance for one more, so stacked
            // Fracture corpses made items with several fractured modifiers (poewiki "Fractured item": up to six).
            fracturedCount = (byte)Math.Clamp(fracCount, 0, chosenMods.Count);
        }

        var allMods = new List<ItemMod>(implicits.Count + chosenMods.Count + 1);
        allMods.AddRange(implicits);
        allMods.AddRange(chosenMods);

        // Corrupt if requested
        bool corrupted = false;
        if (summary.Corrupt)
        {
            corrupted = true;
            if (rng.Next(100) < 50 && rolls.RollCorruptedImplicit(baseType, item.ItemLevel, rng, null, item) is { } imp)
            {
                // A corrupted implicit replaces the base's implicits, as a Vaal Orb's does.
                allMods.RemoveAll(m => m.Section == ModSection.Implicit);
                allMods.Insert(0, imp);
            }
        }

        item = item with
        {
            Mods = allMods,
            FracturedCount = fracturedCount,
            Corrupted = corrupted,
        };

        return WithCraftSockets(catalog, baseType, item, summary, rng);
    }

    /// <summary>The crafted item's sockets: a drop's roll, the best of 1 + RerollSockets rolls by count and of 1 + RerollLinks
    /// link rolls by largest group, then the Minimum Linked Sockets corpses (never past what the base and item level allow).</summary>
    static Item WithCraftSockets(ItemCatalog catalog, ItemCatalog.BaseType baseType, Item item, GraveyardSummary summary, Random rng)
    {
        if (!baseType.Components.Contains("Sockets") || baseType.HasOneSocket) return item;
        var (sockets, links) = catalog.DropSockets(baseType, item.ItemLevel, rng);
        for (int i = 0; i < summary.RerollSockets; i++)
        {
            var next = catalog.DropSockets(baseType, item.ItemLevel, rng);
            if (next.Sockets.Count > sockets.Count) (sockets, links) = next;
        }
        item = item with { Sockets = sockets, Links = links };
        static int Largest(Item i) => i.Links is { Count: > 0 } l ? l.Max() : i.Sockets.Count > 0 ? 1 : 0;
        for (int i = 0; i < summary.RerollLinks && item.Sockets.Count > 1; i++)
            if (CurrencyEffects.Fusing(item, baseType, rng) is { } fused && Largest(fused) > Largest(item)) item = fused;

        int max = CurrencyEffects.MaximumSockets(item, baseType);
        int want = Math.Min(summary.MinLinks, max);
        if (want > 0 && Largest(item) < want)
        {
            var list = item.Sockets.ToList();
            while (list.Count < want) list.Add(new ItemSocket((SocketColour)(rng.Next(3) + 1)));
            var groups = new List<byte> { (byte)want };
            for (int rem = list.Count - want; rem > 0; rem--) groups.Add(1);
            item = item with { Sockets = list, Links = groups };
        }
        return item;
    }

    static ItemMod RollBestModValues(ModCatalog.Mod mod, int rolls, Random rng)
    {
        int[] best = new int[mod.Stats.Count];
        long bestScore = long.MinValue;
        for (int r = 0; r < rolls; r++)
        {
            var cur = new int[mod.Stats.Count];
            long score = 0;
            for (int i = 0; i < mod.Stats.Count; i++)
            {
                int lo = Math.Min(mod.Stats[i].Min, mod.Stats[i].Max);
                int hi = Math.Max(mod.Stats[i].Min, mod.Stats[i].Max);
                cur[i] = lo == hi ? lo : rng.Next(lo, hi + 1);
                score += Math.Abs(cur[i]);
            }
            if (score > bestScore) { bestScore = score; best = cur; }
        }
        return new ItemMod(ModSection.Explicit, mod.Hash, best);
    }

    static bool ModMatchesTag(ModCatalog.Mod mod, string tag)
    {
        if (mod.Tags is { Count: > 0 } && mod.Tags.Any(t => t.Contains(tag, StringComparison.OrdinalIgnoreCase)))
            return true;
        return mod.Id.Contains(tag, StringComparison.OrdinalIgnoreCase)
            || mod.ModType.Contains(tag, StringComparison.OrdinalIgnoreCase);
    }
}
