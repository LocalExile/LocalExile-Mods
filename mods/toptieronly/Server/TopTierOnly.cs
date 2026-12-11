// ============================================================================
// Top Tier Only (toptieronly) for LocalExile (0.7.3-beta) — v1.5.0
// ============================================================================
// Author: FBecalli
//
// Layout:
//   [Mod Base]
//     - Status (Enabled): Master switch for the entire mod.
//     - Using Currency - Top Item Tier Only (CraftItems): Upgrades newly rolled
//       explicit modifiers on Magic/Rare items during currency crafting to the
//       highest tier allowed by the item's Item Level (Level <= ItemLevel).
//     - On Drop Ground Loot - Top Item Tier Only (ApplyToGroundDrops): Upgrades
//       explicit modifiers on Magic/Rare ground drops to the highest tier
//       allowed by the item's Item Level.
//   [Max Rolls]
//     - Currency (MaxRollsCurrency)
//     - On Drop Ground Loot (MaxRollsGroundDrops)
//     - Crafting Bench (PerfectCraftingBench)
//     - Unique (MaxUniqueRolls)
//     - Implicit (MaxImplicitRolls)
//     - Base Item Percentile (MaxBasePercentile)
//   [Exclude]
//     - Exclude Maps (ExcludeMaps)
// ============================================================================

using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.TopTierOnly;

public sealed class TopTierOnlyMod : IMod
{
    sealed record ModBaseGroup(
        bool Enabled = true,
        bool CraftItems = true,
        bool ApplyToGroundDrops = false
    );

    sealed record MaxRollsGroup(
        bool MaxRollsCurrency = false,
        bool MaxRollsGroundDrops = false,
        bool PerfectCraftingBench = true,
        bool MaxUniqueRolls = true,
        bool MaxImplicitRolls = true,
        bool MaxBasePercentile = true
    );

    sealed record ExcludeGroup(
        bool ExcludeMaps = true
    );

    sealed record SettingsModel(
        ModBaseGroup? ModBase = null,
        MaxRollsGroup? MaxRolls = null,
        ExcludeGroup? Exclude = null
    );

    bool _enabled;
    bool _craftItems;
    bool _applyToGroundDrops;
    bool _maxRollsCurrency;
    bool _maxRollsGroundDrops;
    bool _perfectCraftingBench;
    bool _maxUniqueRolls;
    bool _maxImplicitRolls;
    bool _maxBasePercentile;
    bool _excludeMaps;

    IModContext _mod = null!;

    public void Load(IModContext mod)
    {
        _mod = mod;
        var cfg = mod.Settings<SettingsModel>() ?? new SettingsModel();
        var modBase = cfg.ModBase ?? new ModBaseGroup();
        var maxRolls = cfg.MaxRolls ?? new MaxRollsGroup();
        var exclude = cfg.Exclude ?? new ExcludeGroup();

        Volatile.Write(ref _enabled, modBase.Enabled);
        Volatile.Write(ref _craftItems, modBase.CraftItems);
        Volatile.Write(ref _applyToGroundDrops, modBase.ApplyToGroundDrops);
        Volatile.Write(ref _maxRollsCurrency, maxRolls.MaxRollsCurrency);
        Volatile.Write(ref _maxRollsGroundDrops, maxRolls.MaxRollsGroundDrops);
        Volatile.Write(ref _perfectCraftingBench, maxRolls.PerfectCraftingBench);
        Volatile.Write(ref _maxUniqueRolls, maxRolls.MaxUniqueRolls);
        Volatile.Write(ref _maxImplicitRolls, maxRolls.MaxImplicitRolls);
        Volatile.Write(ref _maxBasePercentile, maxRolls.MaxBasePercentile);
        Volatile.Write(ref _excludeMaps, exclude.ExcludeMaps);

        string id = mod.Manifest.Id;

        // 1. Currency Orb crafting (Base Item Percentile applies specifically to Sacred Orb)
        GameEvents.CurrencyCrafted.Add(id, ctx =>
        {
            if (!Volatile.Read(ref _enabled))
                return;

            bool isSacredOrb = Program.Items.ByHash(ctx.CurrencyTypeHash)?.Id == CurrencyEffects.SacredOrb;

            ctx.Result = ProcessItem(
                before: ctx.Before,
                result: ctx.Result,
                random: ctx.Random,
                onlyNewMods: true,
                promoteTier: Volatile.Read(ref _craftItems),
                maximizeExplicitValues: Volatile.Read(ref _maxRollsCurrency),
                maximizeUniques: Volatile.Read(ref _maxUniqueRolls),
                maximizeImplicits: Volatile.Read(ref _maxImplicitRolls),
                maximizeBaseDefence: Volatile.Read(ref _maxBasePercentile) && isSacredOrb,
                excludeMaps: Volatile.Read(ref _excludeMaps));
        });

        // 2. Crafting Bench crafts (maximizes numeric values for Domain == 9 crafted modifiers)
        GameEvents.MessagesHandled.Add(id, async (player, messageIds) =>
        {
            if (!Volatile.Read(ref _enabled)
                || !Volatile.Read(ref _perfectCraftingBench)
                || !messageIds.Contains(InstanceBench.CraftId))
            {
                return;
            }

            string charName = string.IsNullOrEmpty(player.Character.Name) ? "Exile" : player.Character.Name;
            var items = PlayerInventories.For(charName, Program.Items);
            var benchItems = items.Items(PlayerInventories.CraftingBench);
            if (benchItems.Count != 1)
                return;

            var target = benchItems[0];
            var original = target.Item;
            if (original.Mods.Count == 0)
                return;

            if (Volatile.Read(ref _excludeMaps) && IsMapBase(original.TypeHash))
                return;

            var perfected = MaximizeCraftedMods(original);
            if (ReferenceEquals(perfected, original))
                return;

            var updated = items.Change(PlayerInventories.CraftingBench, target.Id, _ => perfected);
            if (updated is null)
                return;

            var pkt = InstanceItems.InventoryChange(
                PlayerInventories.InventoryId(PlayerInventories.CraftingBench),
                items.NextRevision(PlayerInventories.CraftingBench),
                [updated.Id],
                [updated]);

            await Program.Send(player, pkt, $"0x00bf TopTierOnly perfect bench craft {updated.Id}");
        });

        // 3. Ground Drops (Base Percentile applies when ground-loot tier or max-roll is enabled)
        GameEvents.GroundItemPreparing.Add(id, (_, item) =>
        {
            if (!Volatile.Read(ref _enabled))
                return item;

            bool promoteGroundTier = Volatile.Read(ref _applyToGroundDrops);
            bool maxGroundRolls = Volatile.Read(ref _maxRollsGroundDrops);
            bool maxUniques = Volatile.Read(ref _maxUniqueRolls);
            bool maxImplicits = Volatile.Read(ref _maxImplicitRolls);
            bool maxGroundBase = Volatile.Read(ref _maxBasePercentile) && (promoteGroundTier || maxGroundRolls);

            if (!promoteGroundTier && !maxGroundRolls && !maxUniques && !maxImplicits && !maxGroundBase)
                return item;

            return ProcessItem(
                before: null,
                result: item,
                random: Random.Shared,
                onlyNewMods: false,
                promoteTier: promoteGroundTier,
                maximizeExplicitValues: maxGroundRolls,
                maximizeUniques: maxUniques,
                maximizeImplicits: maxImplicits,
                maximizeBaseDefence: maxGroundBase,
                excludeMaps: Volatile.Read(ref _excludeMaps));
        });

        // 4. Chat Commands
        GameEvents.Command(id, "tto", "/tto - Show Top Tier Only status and settings",
            (conn, args) => conn.Commands!.Reply(RenderStatus()));

        GameEvents.Command(id, "tto_toggle", "/tto_toggle - Enable or disable the entire mod", (conn, args) =>
        {
            bool next = !Volatile.Read(ref _enabled);
            Volatile.Write(ref _enabled, next);
            Save();
            return conn.Commands!.Reply($"[Top Tier Only] Status: {State(next)}.");
        });

        GameEvents.Command(id, "tto_items", "/tto_items - Toggle Using Currency - Top Item Tier Only", (conn, args) =>
        {
            bool next = !Volatile.Read(ref _craftItems);
            Volatile.Write(ref _craftItems, next);
            Save();
            return conn.Commands!.Reply($"[Top Tier Only] Using Currency - Top Item Tier Only: {State(next)}.");
        });

        GameEvents.Command(id, "tto_drops", "/tto_drops - Toggle On Drop Ground Loot - Top Item Tier Only", (conn, args) =>
        {
            bool next = !Volatile.Read(ref _applyToGroundDrops);
            Volatile.Write(ref _applyToGroundDrops, next);
            Save();
            return conn.Commands!.Reply($"[Top Tier Only] On Drop Ground Loot - Top Item Tier Only: {State(next)}.");
        });

        GameEvents.Command(id, "tto_maxroll", "/tto_maxroll - Toggle Max Rolls for Currency", (conn, args) =>
        {
            bool next = !Volatile.Read(ref _maxRollsCurrency);
            Volatile.Write(ref _maxRollsCurrency, next);
            Save();
            return conn.Commands!.Reply($"[Top Tier Only] Max Rolls - Currency: {State(next)}.");
        });

        GameEvents.Command(id, "tto_drops_maxroll", "/tto_drops_maxroll - Toggle Max Rolls for On Drop Ground Loot", (conn, args) =>
        {
            bool next = !Volatile.Read(ref _maxRollsGroundDrops);
            Volatile.Write(ref _maxRollsGroundDrops, next);
            Save();
            return conn.Commands!.Reply($"[Top Tier Only] Max Rolls - On Drop Ground Loot: {State(next)}.");
        });

        GameEvents.Command(id, "tto_bench", "/tto_bench - Toggle Max Rolls for Crafting Bench", (conn, args) =>
        {
            bool next = !Volatile.Read(ref _perfectCraftingBench);
            Volatile.Write(ref _perfectCraftingBench, next);
            Save();
            return conn.Commands!.Reply($"[Top Tier Only] Max Rolls - Crafting Bench: {State(next)}.");
        });

        GameEvents.Command(id, "tto_uniques", "/tto_uniques - Toggle Max Rolls for Unique", (conn, args) =>
        {
            bool next = !Volatile.Read(ref _maxUniqueRolls);
            Volatile.Write(ref _maxUniqueRolls, next);
            Save();
            return conn.Commands!.Reply($"[Top Tier Only] Max Rolls - Unique: {State(next)}.");
        });

        GameEvents.Command(id, "tto_implicits", "/tto_implicits - Toggle Max Rolls for Implicit", (conn, args) =>
        {
            bool next = !Volatile.Read(ref _maxImplicitRolls);
            Volatile.Write(ref _maxImplicitRolls, next);
            Save();
            return conn.Commands!.Reply($"[Top Tier Only] Max Rolls - Implicit: {State(next)}.");
        });

        GameEvents.Command(id, "tto_base", "/tto_base - Toggle Max Rolls for Base Item Percentile", (conn, args) =>
        {
            bool next = !Volatile.Read(ref _maxBasePercentile);
            Volatile.Write(ref _maxBasePercentile, next);
            Save();
            return conn.Commands!.Reply($"[Top Tier Only] Max Rolls - Base Item Percentile: {State(next)}.");
        });

        GameEvents.Command(id, "tto_maps", "/tto_maps - Toggle Exclude Maps", (conn, args) =>
        {
            bool next = !Volatile.Read(ref _excludeMaps);
            Volatile.Write(ref _excludeMaps, next);
            Save();
            return conn.Commands!.Reply($"[Top Tier Only] Exclude Maps: {(next ? "ON (Maps ignored)" : "OFF (Affects maps)")}.");
        });

        mod.Log($"Top Tier Only v1.5.0 loaded: Status={_enabled}, CurrencyTier={_craftItems}, GroundLootTier={_applyToGroundDrops}, MaxCurrency={_maxRollsCurrency}, MaxGroundLoot={_maxRollsGroundDrops}, Bench={_perfectCraftingBench}, Unique={_maxUniqueRolls}, Implicit={_maxImplicitRolls}, BasePercentile={_maxBasePercentile}, ExcludeMaps={_excludeMaps}");
    }

    static bool IsMapBase(uint typeHash)
    {
        if (Program.Items.ByHash(typeHash) is not { } baseType)
            return false;

        return baseType.Class is "Map" or "MiscMapItem"
            || baseType.Components.Contains("Map");
    }

    static Item MaximizeCraftedMods(Item item)
    {
        var modCatalog = Program.Items.Mods;
        bool changed = false;
        var updatedMods = new List<ItemMod>(item.Mods.Count);

        for (int i = 0; i < item.Mods.Count; i++)
        {
            var current = item.Mods[i];
            if (current.Section != ModSection.Explicit
                || modCatalog.ByHash(current.Hash) is not { Domain: 9 } modRow)
            {
                updatedMods.Add(current);
                continue;
            }

            ItemMod maxed = RollMaxValues(modRow, ModSection.Explicit);
            if (!maxed.Values.SequenceEqual(current.Values))
            {
                updatedMods.Add(maxed);
                changed = true;
            }
            else
            {
                updatedMods.Add(current);
            }
        }

        return changed ? item with { Mods = updatedMods } : item;
    }

    static ItemMod RollMaxValues(ModCatalog.Mod modRow, ModSection section) =>
        modRow.Roll(section, Random.Shared, idx =>
            idx < modRow.Stats.Count ? (modRow.RangeAt(idx).Max, modRow.RangeAt(idx).Max) : null);

    static Item ProcessItem(
        Item? before,
        Item result,
        Random random,
        bool onlyNewMods,
        bool promoteTier,
        bool maximizeExplicitValues,
        bool maximizeUniques,
        bool maximizeImplicits,
        bool maximizeBaseDefence,
        bool excludeMaps)
    {
        var catalog = Program.Items;
        if (catalog.ByHash(result.TypeHash) is not { } baseType)
            return result;

        if (excludeMaps && (baseType.Class is "Map" or "MiscMapItem" || baseType.Components.Contains("Map")))
            return result;

        Item working = result;

        // Base Item Defence Percentile (Armour component: 0..31, where 31 = MaximumDefenceBaseRoll)
        if (maximizeBaseDefence
            && baseType.Components.Contains("Armour")
            && working.DefenceBaseRoll < Item.MaximumDefenceBaseRoll)
        {
            working = working with { DefenceBaseRoll = Item.MaximumDefenceBaseRoll };
        }

        if (working.Mods.Count == 0 || !baseType.Components.Contains("Mods"))
            return working;

        var modCatalog = catalog.Mods;
        var allMods = modCatalog.All;
        var fractured = working.FracturedIndexes();
        bool isUnique = working.Rarity == ItemRarity.Unique;
        bool isMagicOrRare = working.Rarity is ItemRarity.Magic or ItemRarity.Rare;

        var preservedExplicits = new Dictionary<ushort, int>();
        if (onlyNewMods && before is not null)
        {
            foreach (var m in before.Mods)
            {
                if (m.Section == ModSection.Explicit)
                    preservedExplicits[m.Hash] = preservedExplicits.GetValueOrDefault(m.Hash) + 1;
            }
        }

        var effectiveTags = new HashSet<string>(baseType.Tags, StringComparer.Ordinal);
        foreach (var m in working.Mods)
        {
            if (m.Section != ModSection.Explicit && modCatalog.ByHash(m.Hash) is { AddedTags.Count: > 0 } implicitRow)
            {
                foreach (string tag in implicitRow.AddedTags)
                    effectiveTags.Add(tag);
            }
        }

        int itemLevel = working.ItemLevel;
        bool changed = false;
        var updatedMods = new List<ItemMod>(working.Mods.Count);

        for (int i = 0; i < working.Mods.Count; i++)
        {
            var current = working.Mods[i];

            // 1. Implicits (base, Vaal corrupt, Synthesis, etc.)
            if (current.Section == ModSection.Implicit)
            {
                if (maximizeImplicits && modCatalog.ByHash(current.Hash) is { } impRow)
                {
                    ItemMod maxedImp = RollMaxValues(impRow, ModSection.Implicit);
                    if (!maxedImp.Values.SequenceEqual(current.Values))
                    {
                        updatedMods.Add(maxedImp);
                        changed = true;
                        continue;
                    }
                }

                updatedMods.Add(current);
                continue;
            }

            // 2. Ignore Enchants and non-Explicit sections
            if (current.Section != ModSection.Explicit)
            {
                updatedMods.Add(current);
                continue;
            }

            // 3. Uniques (maximize explicit numeric values)
            if (isUnique)
            {
                if (maximizeUniques && modCatalog.ByHash(current.Hash) is { } uniqueModRow)
                {
                    ItemMod maxedUnique = RollMaxValues(uniqueModRow, ModSection.Explicit);
                    if (!maxedUnique.Values.SequenceEqual(current.Values))
                    {
                        updatedMods.Add(maxedUnique);
                        changed = true;
                        continue;
                    }
                }

                updatedMods.Add(current);
                continue;
            }

            // 4. Magic / Rare items (tier promotion and/or numeric maximization)
            if ((!promoteTier && !maximizeExplicitValues) || !isMagicOrRare || fractured.Contains(i))
            {
                updatedMods.Add(current);
                continue;
            }

            if (preservedExplicits.TryGetValue(current.Hash, out int remaining) && remaining > 0)
            {
                preservedExplicits[current.Hash] = remaining - 1;
                updatedMods.Add(current);
                continue;
            }

            if (modCatalog.ByHash(current.Hash) is not { } modRow
                || modRow.GenerationType is not (1 or 2)
                || modRow.EssenceOnly
                || modRow.Families.Count == 0)
            {
                updatedMods.Add(current);
                continue;
            }

            ModCatalog.Mod targetTier = modRow;

            if (promoteTier)
            {
                var familySet = modRow.Families.ToHashSet();
                for (int j = 0; j < allMods.Count; j++)
                {
                    var candidate = allMods[j];
                    if (candidate.Domain != modRow.Domain
                        || candidate.GenerationType != modRow.GenerationType
                        || candidate.EssenceOnly
                        || candidate.Level > itemLevel
                        || itemLevel > candidate.MaxLevel
                        || candidate.Level <= targetTier.Level
                        || !candidate.Families.Any(familySet.Contains))
                    {
                        continue;
                    }

                    if (candidate.WeightFor(effectiveTags) > 0 || modRow.WeightFor(effectiveTags) == 0)
                        targetTier = candidate;
                }
            }

            if (targetTier.Hash != modRow.Hash || maximizeExplicitValues)
            {
                ItemMod rolled = maximizeExplicitValues
                    ? RollMaxValues(targetTier, ModSection.Explicit)
                    : targetTier.Roll(ModSection.Explicit, random);

                if (!rolled.Values.SequenceEqual(current.Values) || targetTier.Hash != modRow.Hash)
                {
                    updatedMods.Add(rolled);
                    changed = true;
                    continue;
                }
            }

            updatedMods.Add(current);
        }

        return changed ? working with { Mods = updatedMods } : working;
    }

    static string State(bool value) => value ? "ON" : "OFF";

    string RenderStatus() => string.Join('\n',
        "=== [ TOP TIER ONLY v1.5.0 ] ===",
        "--- Mod Base ---",
        $"  Status:                        {State(Volatile.Read(ref _enabled))}  (/tto_toggle)",
        $"  Using Currency:           {State(Volatile.Read(ref _craftItems))}  (/tto_items)",
        $"  On Drop Ground Loot:  {State(Volatile.Read(ref _applyToGroundDrops))}  (/tto_drops)",
        "--- Max Rolls ---",
        $"  Currency:                    {State(Volatile.Read(ref _maxRollsCurrency))}  (/tto_maxroll)",
        $"  On Drop Ground Loot:  {State(Volatile.Read(ref _maxRollsGroundDrops))}  (/tto_drops_maxroll)",
        $"  Crafting Bench:            {State(Volatile.Read(ref _perfectCraftingBench))}  (/tto_bench)",
        $"  Unique:                       {State(Volatile.Read(ref _maxUniqueRolls))}  (/tto_uniques)",
        $"  Implicit:                      {State(Volatile.Read(ref _maxImplicitRolls))}  (/tto_implicits)",
        $"  Base Item Percentile:    {State(Volatile.Read(ref _maxBasePercentile))}  (/tto_base)",
        "--- Exclude ---",
        $"  Exclude Maps:              {State(Volatile.Read(ref _excludeMaps))}  (/tto_maps)"
    );

    void Save() => _mod.SaveSettings(new SettingsModel(
        ModBase: new ModBaseGroup(
            Volatile.Read(ref _enabled),
            Volatile.Read(ref _craftItems),
            Volatile.Read(ref _applyToGroundDrops)
        ),
        MaxRolls: new MaxRollsGroup(
            Volatile.Read(ref _maxRollsCurrency),
            Volatile.Read(ref _maxRollsGroundDrops),
            Volatile.Read(ref _perfectCraftingBench),
            Volatile.Read(ref _maxUniqueRolls),
            Volatile.Read(ref _maxImplicitRolls),
            Volatile.Read(ref _maxBasePercentile)
        ),
        Exclude: new ExcludeGroup(
            Volatile.Read(ref _excludeMaps)
        )
    ));
}