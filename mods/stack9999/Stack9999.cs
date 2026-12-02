using System.Collections.Frozen;
using System.Reflection;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using HarmonyLib;

public sealed class Stack9999 : IMod, IDisposable
{
    const ushort Limit = 65500;
    const string PatchOwner = "localexile.stack9999.stash";
    static FrozenSet<uint> dedicatedTypes = FrozenSet<uint>.Empty;
    readonly List<(ItemCatalog.BaseType Item, ushort Limit)> originals = [];
    MethodInfo? setLimit;
    MethodInfo? stashLimit;
    Harmony? harmony;

    public void Load(IModContext mod)
    {
        // LocalExile has no stack-limit hook. Its consumers hold the catalog's shared item records.
        // Update the existing records so inventories, stash handling and drops use the same limit.
        setLimit = typeof(ItemCatalog.BaseType).GetProperty(nameof(ItemCatalog.BaseType.MaxStack))?.SetMethod
            ?? throw new InvalidOperationException("This LocalExile build does not expose the supported item stack limit.");
        if (Program.Items is not { } standard)
            throw new InvalidOperationException("The item catalog has not finished loading.");

        var dedicated = new HashSet<uint>();
        int count = RaiseLimits(standard, dedicated);
        if (Game.HardModeItems is { } ruthless && !ReferenceEquals(ruthless, standard)) RaiseLimits(ruthless, dedicated);
        if (count == 0)
            throw new InvalidOperationException("No eligible stock item limits found.");

        // Dedicated stash slots use their own limits. AccountStash funnels add, merge and fill through this helper.
        stashLimit = AccessTools.DeclaredMethod(typeof(AccountStash), "MaxStack")
            ?? throw new InvalidOperationException("This LocalExile build does not expose the supported stash stack limit.");
        if (stashLimit.ReturnType != typeof(int) || !stashLimit.GetParameters().Select(p => p.ParameterType).Skip(1)
                .SequenceEqual(new[] { typeof(Item), typeof(PlayerInventories.Shape), typeof(int), typeof(int) }))
            throw new InvalidOperationException("This LocalExile build has a different stash stack limit signature.");
        Volatile.Write(ref dedicatedTypes, dedicated.ToFrozenSet());
        harmony = new Harmony(PatchOwner);
        harmony.Patch(stashLimit, postfix: new HarmonyMethod(typeof(Stack9999), nameof(RaiseDedicatedLimit)));
        mod.Log($"Raised inventory and stash stack limits to {Limit} ({count} inventory item types).");

        GameEvents.Command(mod.Manifest.Id, "stack9999", "/stack9999 [item name or base id]", (conn, args) =>
        {
            if (args.Length == 0)
                return conn.Commands!.Reply($"Stack {Limit} is active for the inventory and supported stash slots. The client tooltip may show the original limit.");

            string query = string.Join(' ', args);
            var item = Game.ItemsFor(conn).Find(query);
            return conn.Commands!.Reply(item is null
                ? $"No item found for {query}."
                : $"{item.Name}: inventory stack limit {item.MaxStack}.");
        });
    }

    int RaiseLimits(ItemCatalog catalog, HashSet<uint> dedicated)
    {
        int count = 0;
        foreach (var item in catalog.All)
        {
            if (item.BecomesWhenFull || !item.Supported || !item.Components.Contains("Stack")
                || item.Class is "DivinationCard" or "QuestItem" or "Microtransaction" or "InstanceLocalItem" or "Gold") continue;
            dedicated.Add(item.Hash);
            if (item.MaxStack is <= 1 or >= Limit) continue;

            originals.Add((item, item.MaxStack));
            SetLimit(item, Limit);
            count++;
        }
        return count;
    }

    void SetLimit(ItemCatalog.BaseType item, ushort limit) => setLimit!.Invoke(item, [limit]);

    static void RaiseDedicatedLimit(Item __1, ref int __result)
    {
        if (__result is > 1 and < Limit && Volatile.Read(ref dedicatedTypes).Contains(__1.TypeHash))
            __result = Limit;
    }

    public void Dispose()
    {
        Volatile.Write(ref dedicatedTypes, FrozenSet<uint>.Empty);
        if (stashLimit is not null) harmony?.Unpatch(stashLimit, HarmonyPatchType.Postfix, PatchOwner);
        foreach (var (item, original) in originals)
            if (item.MaxStack == Limit) SetLimit(item, original);
        originals.Clear();
    }
}
