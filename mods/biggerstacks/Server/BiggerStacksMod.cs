using GameServer.Core;
using GameServer.Modding;

namespace LocalExile.Mods.BiggerStacks;

/// <summary>
/// Raises per-cell stack limits with LocalExile's <see cref="GameEvents.ItemStackLimit"/> hook for ordinary stackable item
/// types in the player inventory and normal stash tabs. The catalogue's own stack sizes stay at the stock values, so loot
/// and rewards from every source (including the Genesis Tree's full-stack currency rolls) keep their base stack sizes.
/// Divination cards (a set is a full stack), gold, microtransactions and types that become another item when full are
/// left alone, as are item types whose stock stack size is at or above the configured cutoff. Special stash tabs keep
/// their own limits.
/// </summary>
public sealed class BiggerStacksMod : IMod
{
    sealed record Choices(int MaxStack, int BelowStack);

    public void Load(IModContext mod)
    {
        var choices = mod.Settings<Choices>();
        int maxStack = Math.Clamp(choices.MaxStack, 2, ushort.MaxValue);
        int belowStack = Math.Clamp(choices.BelowStack, 2, ushort.MaxValue);
        if (global::Program.Items is not { } items
            || !ClientTables.Has("CurrencyItems") || !ClientTables.Has("BaseItemTypes") || !ClientTables.Has("ItemClasses"))
        {
            mod.Log("stacks: item tables unavailable");
            return;
        }
        var bases = ClientTables.Table("BaseItemTypes");
        var classes = ClientTables.Table("ItemClasses");
        var limits = new Dictionary<uint, ushort>();
        foreach (var row in ClientTables.Table("CurrencyItems"))
        {
            if (row.LongOrNull("BaseItemTypesKey") is not long baseKey || baseKey < 0 || baseKey >= bases.Count) continue;
            var baseRow = bases[(int)baseKey];
            string? id = baseRow.Text("Id");
            if (string.IsNullOrEmpty(id) || id.Contains("LocalExile", StringComparison.OrdinalIgnoreCase)) continue;
            string cls = baseRow.LongOrNull("ItemClassesKey") is long classKey && classKey >= 0 && classKey < classes.Count
                ? classes[(int)classKey].Text("Id") ?? "" : "";
            if (cls is "DivinationCard" or "Gold" or "Microtransaction" or "InstanceLocalItem") continue;
            if (row.BoolOrNull("IsGold") == true || row.LongOrNull("FullStack_BaseItemTypesKey") is not null) continue;
            int stock = row.Int("StackSize");
            if (stock <= 1 || stock >= belowStack) continue;
            if (items.ById(id) is not { } type || !type.Components.Contains("Stack") || type.BecomesWhenFull) continue;
            int target = Math.Clamp(Math.Max(stock, maxStack), 1, ushort.MaxValue);
            if (target <= type.MaxStack) continue;
            limits[type.Hash] = (ushort)target;
        }
        if (limits.Count > 0)
            mod.Lifetime.Own(GameEvents.ItemStackLimit.Add(mod.Manifest.Id, (itemType, limit) =>
                limits.TryGetValue(itemType, out ushort raised) ? Math.Max(limit, raised) : limit));
        mod.Log($"stacks: {limits.Count} item type(s) below {belowStack} raised to {maxStack} per cell"
            + (limits.Count > 0 ? " (ItemStackLimit hook)" : "; ItemStackLimit hook not registered"));
    }
}
