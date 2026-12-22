using GameServer.Core.Protocol.Instance;

public sealed partial class PassiveLoadoutsMod
{
    // Validate against the prospective row, before replacing any live inventory. Each measured ring
    // has one entrance, either from an ordinary socket or an allocated socket on its parent ring.
    static string? ValidateSockets(PassiveTree tree, HashSet<ushort> ordinary, HashSet<ushort> cluster,
        List<(byte Slot, Item Item)> jewels, ItemCatalog catalog, int level)
    {
        var cells = new Dictionary<int, Item>();
        var layouts = new Dictionary<int, ClusterJewelLayout.Layout>();
        foreach (var (slot, item) in jewels)
        {
            if (!cells.TryAdd(slot, item) || !IsTreeJewel(tree, slot) || !item.Identified || LockedItem(item)
                || catalog.ByHash(item.TypeHash) is not { Class: "Jewel" or "AbyssJewel" } type
                || !JewelFitsCell(slot, item)) return LoadoutLang.T("invalid jewel or duplicate socket.", "珠宝无效或插槽重复。");
            if ((item.RequiredLevel ?? Item.LevelRequirementOf?.Invoke(item)
                ?? ItemModStats.LevelRequirement(item, type.DropLevel, catalog.Mods)) > level)
                return LoadoutLang.T("a jewel requires a higher level.", "某颗珠宝需要更高的等级。");
            if (ClusterSize(item) is null) continue;
            if (ClusterJewelLayout.For(slot, item) is not { } layout || ClusterNodeBudget(item) <= 0)
                return LoadoutLang.T("unsupported cluster jewel layout.", "不支持的星团珠宝布局。");
            layouts.Add(slot, layout);
        }
        foreach (var (slot, item) in cells)
        {
            if (tree.JewelNodeForSlot(slot) is ushort node)
            {
                if (!ordinary.Contains(node)) return LoadoutLang.T("a jewel socket is not allocated.", "有珠宝插槽未点亮。");
            }
            else if (tree.ClusterNodeForSlot(slot) is null || tree.ClusterParent(slot) is not int parent
                || !layouts.TryGetValue(parent, out var layout)
                || !layout.ChildSockets.TryGetValue(slot, out int offset)
                || !cluster.Contains((ushort)(layout.Base + offset))
                || ClusterSize(item) >= ClusterSize(cells[parent]))
                return LoadoutLang.T("a nested jewel socket is not open.", "有嵌套珠宝插槽未开启。");
        }

        var reached = new HashSet<ushort>();
        foreach (var (slot, layout) in layouts)
        {
            var ring = layout.ByOffset.Keys.Order().Select(i => checked((ushort)(layout.Base + i))).ToArray();
            if (ring.Count(cluster.Contains) > ClusterNodeBudget(cells[slot])) return LoadoutLang.T("cluster jewel budget exceeded.", "超出星团珠宝点数上限。");
            int start = Array.IndexOf(ring, (ushort)(layout.Base + layout.EntryOffset));
            if (start >= 0) ReachRing(ring, start, cluster, reached);
        }
        return reached.SetEquals(cluster) ? null : LoadoutLang.T("missing or disconnected cluster passives.", "星团天赋缺失或未连通。");
    }

    internal static void ReachRing(ushort[] ring, int start, HashSet<ushort> cluster, HashSet<ushort> reached)
    {
        for (int direction = -1; direction <= 1; direction += 2)
            for (int step = 0; step < ring.Length; step++)
            {
                ushort id = ring[(start + direction * step + ring.Length) % ring.Length];
                if (!cluster.Contains(id)) break;
                reached.Add(id);
            }
    }
}
