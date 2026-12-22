using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.ForbiddenCrafting;

/// <summary>
/// Orb of Implicit Siphoning's rules, without the inventory: which implicits an item gives up, what the Charged Orb
/// holds, and where its modifier goes. By default only extra implicits move (see <see cref="Awakening"/>); with
/// <see cref="Rules.Core"/> every implicit can be taken. The modifier keeps its values exactly. There is no slot
/// restriction: a modifier bound to a kind of item gets a warning on another, never a refusal.
/// </summary>
public static class Siphoning
{
    public sealed record Rules(int Max, bool Core);

    /// <summary>One modifier to choose: where it is on the item and what it is. <paramref name="Disabled"/>: why it is
    /// listed but cannot be chosen (Orb of Siphoning's locked rows); null when it can.</summary>
    public sealed record Option(int Index, ushort Hash, int[] Values, string Text, string? Disabled = null);

    public sealed record StealPlan(List<Option> Options, string? Refusal);

    /// <summary>What the Charged Orb does on an item: added straight, or one of <see cref="Choices"/> replaced.</summary>
    public sealed record ImplantPlan(List<Option> Choices, bool MustReplace, string? Refusal, string? Warning);

    static string? Unusable(Item item, ItemCatalog catalog, out ItemCatalog.BaseType? type)
    {
        type = catalog.ByHash(item.TypeHash);
        if (!item.Identified) return ForbiddenCraftingLang.T("the item is unidentified", "物品尚未鉴定");
        if (item.Corrupted) return ForbiddenCraftingLang.T("the item is corrupted", "物品已腐化");
        if (item.Mirrored) return ForbiddenCraftingLang.T("the item is mirrored", "物品是镜像物品");
        if (type is null || !Awakening.Target(type)) return ForbiddenCraftingLang.T("this kind of item has no implicits to move", "此类物品没有可转移的固定词缀");
        return null;
    }

    static List<int> Movable(Item item, ItemCatalog.BaseType type, ItemCatalog catalog, UniqueCatalog uniques, IReadOnlyList<Awakening.Source> pool, bool core) =>
        core
            ? [.. item.Mods.Select((m, i) => (m, i)).Where(p => p.m.Section == ModSection.Implicit && p.m.Values.Count > 0).Select(p => p.i)]
            : Awakening.ExtraImplicits(item, type, catalog, uniques, pool);

    /// <summary>The implicits an item can give up into a Charged Orb.</summary>
    public static StealPlan PlanSteal(Item item, ItemCatalog catalog, UniqueCatalog uniques, IReadOnlyList<Awakening.Source> pool, Rules rules)
    {
        if (Unusable(item, catalog, out var type) is { } why) return new([], why);
        var options = Movable(item, type!, catalog, uniques, pool, rules.Core).Select(i => OptionAt(item, i, catalog)).ToList();
        if (options.Count == 0)
            return new([], rules.Core ? ForbiddenCraftingLang.T("the item has no implicit to siphon", "该物品没有可汲取的固定词缀") : ForbiddenCraftingLang.T("the item has no extra implicit to siphon (only those Exciting Items or an Orb of Awakening added)", "该物品没有可汲取的额外固定词缀（仅限激动人心的物品或觉醒石添加的那些）"));
        return new(options, null);
    }

    static Option OptionAt(Item item, int i, ItemCatalog catalog) =>
        new(i, item.Mods[i].Hash, [.. item.Mods[i].Values], ModText.Of(item.Mods[i], catalog.Mods));

    /// <summary>The option as it is on the item now: the same modifier with the same values, or null when it is gone
    /// (the item changed since the choice was offered).</summary>
    public static Option? Current(Item item, Option chosen, ItemCatalog catalog)
    {
        int i = item.Mods.ToList().FindIndex(m => m.Section == ModSection.Implicit && m.Hash == chosen.Hash && m.Values.SequenceEqual(chosen.Values));
        return i < 0 ? null : OptionAt(item, i, catalog);
    }

    public static Item Without(Item item, Option option)
    {
        var mods = item.Mods.ToList();
        mods.RemoveAt(option.Index);
        return item with { Mods = mods };
    }

    /// <summary>A Charged Orb holding the modifier, as Siphon Orb's (mrnamwen, Apache-2.0) holds its own: an enchantment line, so its tooltip
    /// shows it.</summary>
    public static Item Charged(ItemCatalog.BaseType charged, Option option) => ItemCatalog.Create(charged) with
    {
        Rarity = ItemRarity.Normal, Identified = true, ItemLevel = 1, RequiredLevel = 0, StackSize = 1,
        Mods = [new ItemMod(ModSection.Enchant, option.Hash, option.Values)],
    };

    public static ItemMod? Stored(Item chargedOrb) => chargedOrb.Mods.FirstOrDefault(m => m.Section == ModSection.Enchant);

    public static ImplantPlan PlanImplant(Item target, ItemMod stored, ItemCatalog catalog, UniqueCatalog uniques, IReadOnlyList<Awakening.Source> pool, Rules rules)
    {
        if (Unusable(target, catalog, out var type) is { } why) return new([], false, why, null);
        if (catalog.Mods.ByHash(stored.Hash) is not { } mod) return new([], false, ForbiddenCraftingLang.T("the stored modifier is unknown", "已存词缀未知"), null);
        if (target.Mods.Any(m => m.Hash == stored.Hash)) return new([], false, ForbiddenCraftingLang.T("the item already has this modifier", "物品已有这条词缀"), null);

        var natural = Awakening.NaturalImplicits(target, type!, catalog, uniques);
        var movable = Movable(target, type!, catalog, uniques, pool, rules.Core).Where(i => !natural.Contains(target.Mods[i].Hash)).ToList();
        // Two modifiers of one family would be the same line twice: one that clashes must be the one replaced.
        var families = mod.Families.ToHashSet();
        var clashing = target.Mods.Select((m, i) => (m, i)).Where(p => (catalog.Mods.ByHash(p.m.Hash)?.Families ?? []).Any(families.Contains)).Select(p => p.i).ToList();
        if (clashing.Any(i => !movable.Contains(i)))
            return new([], false, ForbiddenCraftingLang.T($"it clashes with \"{ModText.Of(target.Mods[clashing.First(i => !movable.Contains(i))], catalog.Mods)}\"", $"与「{ModText.Of(target.Mods[clashing.First(i => !movable.Contains(i))], catalog.Mods)}」冲突"), null);

        string? warning = null;
        if (pool.FirstOrDefault(s => s.Mod.Hash == stored.Hash) is { Bound: true } source && !source.Classes.Contains(type!.Class))
            warning = ForbiddenCraftingLang.T($"this modifier may only work on {string.Join(", ", source.Classes.Order())}", $"此词缀可能只对 {string.Join("、", source.Classes.Order())} 生效");

        if (clashing.Count > 0) return new([.. clashing.Select(i => OptionAt(target, i, catalog))], true, null, warning);
        if (movable.Count >= rules.Max) return new([.. movable.Select(i => OptionAt(target, i, catalog))], true, null, warning);
        return new([], false, null, warning);
    }

    /// <summary>The item with the stored modifier as an implicit: in the place of <paramref name="replace"/>, or after the
    /// last implicit.</summary>
    public static Item Implant(Item target, ItemMod stored, Option? replace)
    {
        var mods = target.Mods.ToList();
        var added = new ItemMod(ModSection.Implicit, stored.Hash, [.. stored.Values]);
        if (replace is not null) { mods[replace.Index] = added; return target with { Mods = mods }; }
        int at = mods.FindLastIndex(m => m.Section == ModSection.Implicit) + 1;
        if (at == 0) at = mods.FindIndex(m => m.Section == ModSection.Explicit) is int first and >= 0 ? first : mods.Count;
        mods.Insert(at, added);
        return target with { Mods = mods };
    }
}
