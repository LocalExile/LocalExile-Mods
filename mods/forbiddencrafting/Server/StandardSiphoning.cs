// Derived from Orb of Siphoning (siphon-orb 1.1.0) by mrnamwen, LocalExile-Mods commit cd5366c,
// mods/siphon-orb/Server/SiphonAffixService.cs (GetAffixCaps, InspectItem, DescribeMod, ValidateStealTarget,
// CanReplaceAffix, RerollValues). Licensed under the Apache License, Version 2.0.
// Modified by Gerden for Forbidden Crafting: rewritten as rules without the inventory, on Forbidden Crafting's
// sessions and transaction; modifiers implanted by the Orb of Unique Siphoning are left out; a choice is
// checked again against the item as it is at the pick. See docs/SIPHON_ORIGIN.md.
using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.ForbiddenCrafting;

/// <summary>
/// Orb of Siphoning's rules (Siphon Orb's own, unchanged): a magic or rare item gives up one explicit modifier into a
/// Charged Orb of Siphoning, which replaces a chosen explicit modifier of another magic or rare item. Fractured
/// modifiers stay. The prefix and suffix caps hold (magic 1/1, rare 3/3, jewels 2/2), a prefix replaces a suffix only
/// when <see cref="Rules.CrossSlot"/> and the caps allow it, and the item never gets a second modifier of one group or
/// the same modifier twice. Values move exactly, or are rolled again in the modifier's range without
/// <see cref="Rules.ExactValues"/>. Modifiers the Orb of Unique Siphoning implanted (generation type 3) are not offered
/// and not replaced: only that orb moves them.
/// </summary>
public static class StandardSiphoning
{
    public sealed record Rules(bool CrossSlot, bool ExactValues);

    sealed record Affix(int Index, ItemMod Mod, bool Prefix, bool Suffix, string Group, string Id, bool Fractured, string Text);

    /// <summary>The prefix and suffix caps, as Siphon Orb has them.</summary>
    public static (int Prefixes, int Suffixes) Caps(Item item, ItemCatalog.BaseType? type) => item.Rarity switch
    {
        ItemRarity.Magic => (1, 1),
        ItemRarity.Rare => type?.Class is "Jewel" or "AbyssJewel" or "AtlasRelic" ? (2, 2) : (3, 3),
        _ => (0, 0),
    };

    static string Group(ModCatalog.Mod? mod, ushort hash) => mod is null ? ""
        : mod.Families.Count > 0 ? "Family:" + string.Join(",", mod.Families.Order())
        : !string.IsNullOrEmpty(mod.ModType) ? mod.ModType : mod.Id;

    static string Tag(bool prefix, bool suffix) => prefix ? "[Prefix] " : suffix ? "[Suffix] " : "";

    /// <summary>Every explicit of the item, with what Siphon Orb needs to know of it; <paramref name="implanted"/> keeps
    /// those of generation type 3 too (for the group checks), which are otherwise left out.</summary>
    static List<Affix> Explicits(Item item, ItemCatalog catalog, bool implanted = false)
    {
        var list = new List<Affix>();
        int ordinal = 0;
        for (int i = 0; i < item.Mods.Count; i++)
        {
            var m = item.Mods[i];
            if (m.Section != ModSection.Explicit) continue;
            bool fractured = ordinal++ < item.FracturedCount;
            var def = catalog.Mods.ByHash(m.Hash);
            if (def?.GenerationType == 3 && !implanted) continue;
            bool prefix = def?.GenerationType == 1, suffix = def?.GenerationType == 2;
            list.Add(new(i, m, prefix, suffix, Group(def, m.Hash), def?.Id ?? $"0x{m.Hash:X4}", fractured,
                Tag(prefix, suffix) + ModText.Of(m, catalog.Mods)));
        }
        return list;
    }

    static string? Unusable(Item item)
    {
        if (item.Corrupted) return ForbiddenCraftingLang.T("the item is corrupted", "物品已腐化");
        if (item.Mirrored) return ForbiddenCraftingLang.T("the item is mirrored", "物品是镜像物品");
        if (!item.Identified) return ForbiddenCraftingLang.T("the item is unidentified", "物品尚未鉴定");
        if (item.Rarity is not (ItemRarity.Magic or ItemRarity.Rare)) return ForbiddenCraftingLang.T("only magic or rare items can be siphoned", "只有魔法或稀有物品可以被汲取");
        return null;
    }

    static Siphoning.Option Option(Affix a, string? disabled = null) => new(a.Index, a.Mod.Hash, [.. a.Mod.Values], a.Text, disabled);

    /// <summary>The explicits an item can give up; fractured ones are listed, locked.</summary>
    public static Siphoning.StealPlan PlanSteal(Item item, ItemCatalog catalog)
    {
        if (Unusable(item) is { } why) return new([], why);
        var affixes = Explicits(item, catalog);
        if (affixes.Count == 0) return new([], ForbiddenCraftingLang.T("the item has no explicit modifier to siphon", "该物品没有可汲取的词缀"));
        if (affixes.All(a => a.Fractured)) return new([], ForbiddenCraftingLang.T("every explicit modifier of the item is fractured", "该物品的所有词缀都已被裂解"));
        return new([.. affixes.Select(a => Option(a, a.Fractured ? ForbiddenCraftingLang.T("fractured modifiers cannot be siphoned", "裂解词缀无法被汲取") : null))], null);
    }

    /// <summary>The option as it is on the item now: the same explicit with the same values, or null when it is gone.</summary>
    public static Siphoning.Option? Current(Item item, Siphoning.Option chosen, ItemCatalog catalog) =>
        Explicits(item, catalog).FirstOrDefault(a => a.Mod.Hash == chosen.Hash && a.Mod.Values.SequenceEqual(chosen.Values)) is { } a
            ? Option(a) : null;

    /// <summary>What the Charged Orb can replace on an item: every explicit, those it cannot replace locked with the reason.
    /// The orb always replaces (Siphon Orb's way), so <see cref="Siphoning.ImplantPlan.MustReplace"/> is always true.</summary>
    public static Siphoning.ImplantPlan PlanImplant(Item target, ItemMod stored, ItemCatalog catalog, Rules rules)
    {
        if (Unusable(target) is { } why) return new([], false, why, null);
        if (catalog.Mods.ByHash(stored.Hash) is not { } mod) return new([], false, ForbiddenCraftingLang.T("the stored modifier is unknown", "已存词缀未知"), null);
        var affixes = Explicits(target, catalog);
        if (affixes.Count == 0) return new([], false, ForbiddenCraftingLang.T("the item has no explicit modifier to replace", "该物品没有可被替换的词缀"), null);
        var all = Explicits(target, catalog, implanted: true);
        bool prefix = mod.GenerationType == 1, suffix = mod.GenerationType == 2;
        string group = Group(mod, stored.Hash);
        var (maxPrefixes, maxSuffixes) = Caps(target, catalog.ByHash(target.TypeHash));

        string? Reason(Affix replaced)
        {
            if (replaced.Fractured) return ForbiddenCraftingLang.T("fractured modifiers cannot be replaced", "裂解词缀无法被替换");
            if (!rules.CrossSlot && prefix && !replaced.Prefix) return ForbiddenCraftingLang.T("a prefix can only replace a prefix (cross-slot replacement is off)", "前缀只能替换前缀（跨槽位替换已关闭）");
            if (!rules.CrossSlot && suffix && !replaced.Suffix) return ForbiddenCraftingLang.T("a suffix can only replace a suffix (cross-slot replacement is off)", "后缀只能替换后缀（跨槽位替换已关闭）");
            var others = all.Where(a => a.Index != replaced.Index).ToList();
            if (group.Length > 0 && others.FirstOrDefault(a => a.Group.Equals(group, StringComparison.OrdinalIgnoreCase)) is { } clash)
                return ForbiddenCraftingLang.T($"it clashes with \"{ModText.Of(clash.Mod, catalog.Mods)}\"", $"与「{ModText.Of(clash.Mod, catalog.Mods)}」冲突");
            if (others.Any(a => a.Id.Equals(mod.Id, StringComparison.OrdinalIgnoreCase))) return ForbiddenCraftingLang.T("the item already has this modifier", "物品已有这条词缀");
            if (others.Count(a => a.Prefix) + (prefix ? 1 : 0) > maxPrefixes) return ForbiddenCraftingLang.T($"the prefixes would be over {maxPrefixes}", $"前缀数量会超过 {maxPrefixes}");
            if (others.Count(a => a.Suffix) + (suffix ? 1 : 0) > maxSuffixes) return ForbiddenCraftingLang.T($"the suffixes would be over {maxSuffixes}", $"后缀数量会超过 {maxSuffixes}");
            return null;
        }

        var choices = affixes.Select(a => Option(a, Reason(a))).ToList();
        if (choices.All(o => o.Disabled is not null)) return new([], false, choices[0].Disabled, null);
        return new(choices, true, null, null);
    }

    /// <summary>The item with the stored modifier in the place of <paramref name="replace"/>: its values exactly, or rolled
    /// again in the modifier's range.</summary>
    public static Item Implant(Item target, ItemMod stored, Siphoning.Option replace, ItemCatalog catalog, Rules rules, Random random)
    {
        int[] values = [.. stored.Values];
        if (!rules.ExactValues && catalog.Mods.ByHash(stored.Hash) is { Stats.Count: > 0 } mod)
            values = [.. Enumerable.Range(0, mod.Stats.Count).Select(i => mod.RangeAt(i) is var (min, max) && min < max ? random.Next(min, max + 1) : mod.RangeAt(i).Min)];
        var mods = target.Mods.ToList();
        mods[replace.Index] = new ItemMod(ModSection.Explicit, stored.Hash, values);
        return target with { Mods = mods };
    }
}
