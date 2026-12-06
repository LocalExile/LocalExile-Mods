using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Data.Terrain.Generation;
using GameServer.Modding;

namespace GameServer.Modules.Crucible;

/// <summary>
/// Forge of the Titans (<c>CrucibleLeagueArea</c>, <c>CrucibleLeagueAreaUber</c>):
/// - Sends S→C <c>0x1f</c> <c>CrucibleMapRules</c> (<c>0x8c</c>), which is only the area's music (<c>0x141682250</c>).
/// - Puts a <c>CrucibleEndgameMonsterPacks</c> pack at the <c>CrucibleEndgameMonstersSpawnerBase</c> spots.
/// - Places <c>CrucibleCombiningBench</c> (from <c>arena_01.tmd</c>), which opens the client's combining window
///   (<c>0x7b</c> <c>0x4a</c>) and is used up by one combine (C→S <c>0x299</c> → S→C <c>0x29a</c>).
/// </summary>
public static class CrucibleForgeOfTheTitans
{
    sealed class WorldObject
    {
        public uint Id;
        public string Type = "";
        public int X, Y;
        public float Rotation;
        public byte TransitionState = 1;
        public Dictionary<string, int> States = [];
    }

    sealed class FurnaceEntry
    {
        public uint ObjectId;
        /// <summary>0 = Antique Furnace (uncorrupted Unique), 1 = Antique Furnace (any Unique, corrupted ok), 2 = Scouring Furnace (remove tree from non-Unique).</summary>
        public byte Mode;
        public volatile bool Used;
    }

    sealed class ForgeAreaState
    {
        public readonly SemaphoreSlim Gate = new(1, 1);
        public bool Built;
        public bool Uber;
        public int Level;
        public CrucibleTreeEngine.CombineModifiers CombineMods = CrucibleTreeEngine.CombineModifiers.From(MapMods.None);
        public uint CombiningBenchId;
        public bool CombiningUsed;
        public List<FurnaceEntry> Furnaces = [];
        public Dictionary<Player, FurnaceEntry> ActiveFurnace = [];
        public List<WorldObject> Objects = [];
        public bool PacksSpawned;
        /// <summary>Who the bench opened its window for: only they can combine.</summary>
        public HashSet<Player> Opened = [];
    }

    static readonly ConditionalWeakTable<InstanceState, ForgeAreaState> Areas = new();

    // Our own number, GGG never published it: how many of the area's 45 spawner spots stay empty.
    const int EmptySpawnerPercent = 30;

    public static void Clear() => Areas.Clear();

    /// <summary>Populates Forge of the Titans once on <see cref="GameEvents.AreaGenerated"/>.</summary>
    public static async Task OnAreaGenerated(Player player)
    {
        if (!CrucibleTables.IsForgeArea(player.Layout.Id) || player.Instance is null || player.Layout.Level is not { } level)
            return;

        var area = Areas.GetOrCreateValue(player.Instance);
        WorldObject[] created = [];
        bool spawn;
        await area.Gate.WaitAsync();
        try
        {
            if (!area.Built)
            {
                Build(player, area, level);
                area.Built = true;
                created = [.. area.Objects];
            }
            spawn = !area.PacksSpawned;
            area.PacksSpawned = true;
        }
        finally { area.Gate.Release(); }

        foreach (var obj in created)
            await CreateObject(player, obj);

        if (spawn)
            await SpawnEndgamePacks(player, area, level);
    }

    /// <summary>Sends <c>CrucibleMapRules</c> and applies object blockers per player on <see cref="GameEvents.PlayerEntered"/>.</summary>
    public static async Task OnPlayerEntered(Player player)
    {
        if (!CrucibleTables.IsForgeArea(player.Layout.Id) || player.Instance is null)
            return;

        // Idempotent fallback if loaded mid-instance after AreaGenerated.
        await OnAreaGenerated(player);

        await Send(player, InstanceProtocol.AddRuleset(CrucibleProtocol.CrucibleMapRulesetRow),
            "0x001f ruleset CrucibleMapRules");

        if (!Areas.TryGetValue(player.Instance, out var area)) return;
        foreach (var obj in area.Objects)
            ApplyBlocker(player, obj);
    }

    static void Build(Player player, ForgeAreaState area, ServerLevels.Level level)
    {
        area.Uber = CrucibleTables.IsUberForgeArea(player.Layout.Id);
        var mapRun = MapRunOf(player);
        var mapMods = mapRun?.Mods ?? MapMods.None;
        area.Level = mapRun?.Area.Level is > 0 ? mapRun.Area.Level : ServerLevels.AreaLevel(player.Layout.Id);
        area.CombineMods = CrucibleTreeEngine.CombineModifiers.From(mapMods);

        // CrucibleCombiningBench from arena_01.tmd (TileQuestObjects). The 3.29 client creates it, though no table of
        // its object register names it (seen live on 3.29.3d).
        int anchorX = player.Layout.SpawnX, anchorY = player.Layout.SpawnY;
        if (level.TileQuestObjects.FirstOrDefault(o =>
            o.Type.Equals(CrucibleTables.CombiningBenchType, StringComparison.OrdinalIgnoreCase)) is { } bp)
        {
            var bench = new WorldObject
            {
                Id = player.Instance.World.NewMonsterId(),
                Type = CrucibleTables.CombiningBenchType,
                X = bp.X,
                Y = bp.Y,
                Rotation = bp.Rotation,
                TransitionState = 1,
            };
            area.CombiningBenchId = bench.Id;
            area.Objects.Add(bench);
            anchorX = bench.X;
            anchorY = bench.Y;
        }

        // Antique Furnace (adds a Crucible tree to a Unique item) and/or Scouring Furnace (removes a tree from a
        // non-Unique item) when rolled on the Remnant (Mods 6266/6267/6268).
        var furnaceModes = new List<byte>();
        int addUnique = mapMods.Get(Stat.MapCrucibleContainsForgeThatCanApplyWeaponTreeToUnique);
        if (addUnique > 0) furnaceModes.Add((byte)(addUnique >= 2 ? 1 : 0));
        if (mapMods.Get(Stat.MapCrucibleContainsForgeThatCanRemoveWeaponTree) > 0) furnaceModes.Add(2);

        var uniqueForgeMarkers = level.RoomObjects
            .Where(o => o.Type.Equals(CrucibleTables.UniqueForgeType, StringComparison.OrdinalIgnoreCase))
            .ToList();
        (int Dx, int Dy)[] offsets = [(22, 0), (-22, 0), (0, 22), (0, -22), (18, 18), (-18, 18), (18, -18), (-18, -18)];
        var occupied = new List<(int X, int Y)> { (anchorX, anchorY) };
        for (int idx = 0; idx < furnaceModes.Count; idx++)
        {
            byte mode = furnaceModes[idx];
            (int X, int Y) spot;
            float rotation;
            if (idx < uniqueForgeMarkers.Count)
            {
                var marker = uniqueForgeMarkers[idx];
                spot = player.Layout.Near((marker.X, marker.Y));
                rotation = marker.Rotation;
            }
            else
            {
                spot = (X: anchorX, Y: anchorY);
                foreach (var (dx, dy) in offsets)
                {
                    var candidate = player.Layout.Near((anchorX + dx, anchorY + dy));
                    if (occupied.All(o => (candidate.X - o.X) * (candidate.X - o.X) + (candidate.Y - o.Y) * (candidate.Y - o.Y) >= 14 * 14))
                    {
                        spot = candidate;
                        break;
                    }
                }
                if (spot.X == anchorX && spot.Y == anchorY)
                    spot = player.Layout.Near((anchorX + 20, anchorY));
                rotation = 0f;
            }
            occupied.Add(spot);

            var furnaceObj = new WorldObject
            {
                Id = player.Instance.World.NewMonsterId(),
                Type = CrucibleTables.UniqueForgeType,
                X = spot.X,
                Y = spot.Y,
                Rotation = rotation,
                TransitionState = 1,
                States = new() { ["removetreeforge"] = mode == 2 ? 1 : 0 },
            };
            area.Objects.Add(furnaceObj);
            area.Furnaces.Add(new FurnaceEntry { ObjectId = furnaceObj.Id, Mode = mode });
        }

        // CrucibleEndgameMonstersSpawnerBase pool visuals along the walkway.
        foreach (var spawner in level.RoomObjects.Where(o =>
            o.Type.Equals(CrucibleTables.SpawnerBaseType, StringComparison.OrdinalIgnoreCase)))
        {
            area.Objects.Add(new WorldObject
            {
                Id = player.Instance.World.NewMonsterId(),
                Type = CrucibleTables.SpawnerBaseType,
                X = spawner.X,
                Y = spawner.Y,
                Rotation = spawner.Rotation,
                TransitionState = 1,
                States = new() { ["pool"] = 1 },
            });
        }

        Console.WriteLine($"[crucible] Forge of the Titans ({player.Layout.Id}, lvl {area.Level}, uber={area.Uber}): "
            + $"bench=0x{area.CombiningBenchId:x}, furnaces={area.Furnaces.Count}"
            + $", spawners={area.Objects.Count(o => o.Type == CrucibleTables.SpawnerBaseType)}");
    }

    static async Task SpawnEndgamePacks(Player player, ForgeAreaState area, ServerLevels.Level level)
    {
        var spawners = level.RoomObjects
            .Where(o => o.Type.Equals(CrucibleTables.SpawnerBaseType, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (spawners.Count == 0) return;

        var rng = new Random(unchecked((int)(player.Seed ^ 0x43525543u)));
        var tables = CrucibleTables.Current;
        var scaling = CrucibleMonsters.ScalingMods(area.Level);
        byte monsterLevel = (byte)Math.Clamp(area.Level, 1, 100);

        int totalSpawned = 0;

        foreach (var sp in spawners)
        {
            if (player.Closed || player.LeavingArea) break;
            if (rng.Next(100) < EmptySpawnerPercent) continue;

            // Ours: a random theme per spawner.
            var theme = CrucibleMonsters.ThemeFor(rng.Next(Math.Max(1, CrucibleMonsters.Pools.Count)), rng);
            var pack = CrucibleMonsters.RollEndgamePack(tables, theme, rng);

            for (int k = 0; k < pack.Count; k++)
            {
                if (player.Closed || player.LeavingArea) break;
                var (variety, rarity) = pack[k];
                var cell = player.Layout.Near((sp.X + (k % 3 - 1) * 4, sp.Y + (k / 3 - 1) * 4));
                uint id = await SpawnMonster(player, variety, monsterLevel, rarity,
                    cell.X, cell.Y, unrisen: false, alone: false, extraMods: scaling);
                if (id != 0) totalSpawned++;
            }
        }

        Console.WriteLine($"[crucible] Forge of the Titans: spawned {totalSpawned} Crucible monsters across {spawners.Count} spawners");
    }

    static (QuestObject Object, CrucibleTables.ObjectTypeInfo Info)? Describe(WorldObject obj)
    {
        if (!CrucibleTables.Current.Objects.TryGetValue(obj.Type, out var info)) return null;
        var states = info.States;
        if (states is not null)
        {
            foreach (var (k, v) in obj.States)
                states = states.Set(k, v);
        }
        var quest = new QuestObject(obj.X, obj.Y, info.Components, obj.Rotation, TransitionState: obj.TransitionState)
        {
            StateMachine = states,
        };
        return QuestObject.CanSerialize(info.Components, states is not null) ? (quest, info) : null;
    }

    static async Task CreateObject(Player player, WorldObject obj)
    {
        if (Describe(obj) is not var (quest, _)) return;
        byte[] blob = InstanceEntities.CreateObject(obj.Id, InstanceEntities.ObjectTypeHash(obj.Type), quest.Blob());
        await SendWorldCreate(player, obj.Id, () => blob, $"crucible {obj.Type.Split('/')[^1]} 0x{obj.Id:x} at ({obj.X},{obj.Y})",
            wake: true, awaitBirth: false);
    }

    static void ApplyBlocker(Player player, WorldObject obj)
    {
        if (!CrucibleTables.Current.Objects.TryGetValue(obj.Type, out var info) || !info.Blocking) return;
        if (info.HasStationaryCollision)
        {
            var (size, hull) = StationaryCollision.Resolve(obj.Type);
            if (size >= 0) player.SetBlocker(obj.Id, obj.X, obj.Y, size, hull);
        }
        else
        {
            player.SetBlocker(obj.Id, obj.X, obj.Y, Math.Max(0, info.Size - 1), null);
        }
    }

    static async Task TransitionUsed(Player player, WorldObject obj)
    {
        obj.TransitionState = 2;
        if (!CrucibleTables.Current.Objects.TryGetValue(obj.Type, out var info)) return;
        int trIndex = QuestObject.TransitionableIndex(info.Components);
        if (trIndex < 0) return;

        await SendWorldRecord(player, obj.Id,
            InstanceEntities.TransitionableUpdate(obj.Id, (byte)trIndex, 2),
            $"0x02bc crucible {obj.Type.Split('/')[^1]} transitioned (used)");
    }

    /// <summary>A click on the unused <c>CrucibleCombiningBench</c> or <c>CrucibleUniqueForge</c> opens its crafting window.</summary>
    public static async Task<bool> UseObject(Player player, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if (!CrucibleTables.IsForgeArea(player.Layout.Id) || player.Instance is null || !Areas.TryGetValue(player.Instance, out var area))
            return false;

        if (use.TargetId == area.CombiningBenchId && !area.CombiningUsed
            && area.Objects.FirstOrDefault(o => o.Id == use.TargetId) is { } bench)
        {
            if (!await WorldOf(player).WalkUpTo(bench.X, bench.Y, 16, requestedAt))
                return true;

            lock (area.Opened) area.Opened.Add(player);
            await Send(player, CrucibleProtocol.OpenCombiningUi(area.Uber),
                $"0x007b open CrucibleCombiningWindow (uber={area.Uber})");
            return true;
        }

        if (area.Furnaces.FirstOrDefault(f => f.ObjectId == use.TargetId && !f.Used) is { } furnace
            && area.Objects.FirstOrDefault(o => o.Id == use.TargetId) is { } furnaceObj)
        {
            if (!await WorldOf(player).WalkUpTo(furnaceObj.X, furnaceObj.Y, 18, requestedAt))
                return true;

            lock (area.ActiveFurnace) area.ActiveFurnace[player] = furnace;
            await Send(player, CrucibleProtocol.OpenFurnaceUi(furnace.Mode),
                $"0x007b open CrucibleAddWeaponTreeToItemWindow (mode={furnace.Mode})");
            return true;
        }

        return false;
    }

    /// <summary>Handles C→S <c>0x0299</c>: combine the top item's tree into the bottom item's at the bench. The window
    /// enables Forge only for a pair it accepts, so a refused request gets a log line and no answer.</summary>
    public static async Task<bool> HandleCombine(Player player, byte[] bytes)
    {
        var req = CrucibleProtocol.ReadCombineRequest(bytes);
        if (player.Instance is null || !Areas.TryGetValue(player.Instance, out var area) || area.CombiningUsed)
            return true;
        // Only from the window the bench opened: a request sent from the entrance combines nothing.
        lock (area.Opened)
            if (!area.Opened.Contains(player)) return true;

        var items = ItemsOf(player);
        var catalog = ItemsFor(player);
        (byte Row, InventoryItem Item, ItemCatalog.BaseType Type)? Find(uint inventoryId, uint itemId) =>
            PlayerInventories.Row(inventoryId) is byte row && row != PlayerInventories.Cursor
            && items.Items(row).FirstOrDefault(i => i.Id == itemId) is { } item
            && catalog.ByHash(item.Item.TypeHash) is { } type ? (row, item, type) : null;
        if (Find(req.TopInventoryId, req.TopItemId) is not var (topRow, topItem, topType)
            || Find(req.BottomInventoryId, req.BottomItemId) is not var (botRow, botItem, botType))
        {
            Console.WriteLine($"[crucible] {CharacterName(player)} combine refused: no item at inventory {req.TopInventoryId} id {req.TopItemId}"
                + $" or inventory {req.BottomInventoryId} id {req.BottomItemId}");
            return true;
        }

        // ClientStrings 6790 "Inputs cannot be the same item." (0x1424bb850).
        int refusal = topItem.Id == botItem.Id ? 6790
            : CrucibleTreeEngine.CombineRefusal(topItem.Item, topType, botItem.Item, botType, catalog.Mods, area.Uber);
        if (refusal != 0)
        {
            Console.WriteLine($"[crucible] {CharacterName(player)} combine of {topType.Name} into {botType.Name} refused: ClientStrings {refusal}");
            return true;
        }

        InventoryItem? updatedBottom;
        IReadOnlyList<CrucibleProtocol.NodeMutation> mutations;
        bool hardMode = LeagueFor(player).HardMode;
        await area.Gate.WaitAsync();
        try
        {
            if (area.CombiningUsed) return true;
            (var combined, mutations) = CrucibleTreeEngine.CombineTrees(
                topItem.Item, botItem.Item, botType, catalog.Mods, area.CombineMods, Random.Shared, hardMode);
            // The throw takes the removal back out of the save and closes the connection (Saves).
            updatedBottom = Saves.Atomically(() => items.Remove(topRow, topItem.Id) is null ? null
                : items.Change(botRow, botItem.Id, _ => combined)
                    ?? throw new InvalidOperationException("Crucible combine: the surviving item is gone"));
            if (updatedBottom is null) return true;
            area.CombiningUsed = true;
        }
        finally { area.Gate.Release(); }

        uint topInventory = PlayerInventories.InventoryId(topRow), bottomInventory = PlayerInventories.InventoryId(botRow);
        if (topRow == botRow)
            await Send(player,
                InstanceItems.InventoryChange(bottomInventory, items.NextRevision(botRow), [topItem.Id, botItem.Id], [updatedBottom]),
                $"0x00bf inventory {bottomInventory}: Crucible combine destroyed {topItem.Id}, updated {updatedBottom.Id}");
        else
        {
            await Send(player,
                InstanceItems.InventoryChange(topInventory, items.NextRevision(topRow), [topItem.Id], []),
                $"0x00bf inventory {topInventory}: Crucible combine destroyed {topItem.Id}");
            await Send(player,
                InstanceItems.InventoryChange(bottomInventory, items.NextRevision(botRow), [botItem.Id], [updatedBottom]),
                $"0x00bf inventory {bottomInventory}: Crucible combine updated {updatedBottom.Id}");
        }

        await Send(player, CrucibleProtocol.CombineResult(bottomInventory, updatedBottom.Id, mutations),
            $"0x029a Crucible combine result inv={bottomInventory} item={updatedBottom.Id} "
            + $"flags=[{string.Join(" ", mutations.Select(m => $"({m.Column},{m.Row})={(byte)m.Flags}"))}]");

        if (area.Objects.FirstOrDefault(o => o.Id == area.CombiningBenchId) is { } benchObj)
            await TransitionUsed(player, benchObj);

        if (CrucibleItemActions.IsEquipmentRow(topRow) || CrucibleItemActions.IsEquipmentRow(botRow))
        {
            player.MarkStatsDirty(StatInput.Items);
            await WorldOf(player).RefreshStats();
        }
        // An equipped top item leaves the hands.
        if (CrucibleItemActions.IsEquipmentRow(topRow))
            await SendModelIfHandsChanged(player);

        Console.WriteLine($"[crucible] {CharacterName(player)} combined {topType.Name} into {botType.Name} ({mutations.Count} changed skill(s))");
        return true;
    }

    /// <summary>
    /// Handles C→S <c>0x029b</c>: Antique Furnace (add a Crucible Passive Skill Tree to a Unique item; mode 0
    /// uncorrupted, mode 1 corrupted ok) or Scouring Furnace (mode 2: remove a tree from a non-Unique item).
    /// </summary>
    public static async Task<bool> HandleFurnaceCraft(Player player, byte[] bytes)
    {
        var req = CrucibleProtocol.ReadFurnaceCraftRequest(bytes);
        if (player.Instance is null || !Areas.TryGetValue(player.Instance, out var area))
            return true;

        FurnaceEntry? furnace;
        lock (area.ActiveFurnace) area.ActiveFurnace.TryGetValue(player, out furnace);
        if (furnace is null || furnace.Used) return true;

        var items = ItemsOf(player);
        var catalog = ItemsFor(player);
        if (PlayerInventories.Row(req.InventoryId) is not byte row || row == PlayerInventories.Cursor
            || items.Items(row).FirstOrDefault(i => i.Id == req.ItemId) is not { } targetItem
            || catalog.ByHash(targetItem.Item.TypeHash) is not { } targetType)
        {
            Console.WriteLine($"[crucible] {CharacterName(player)} furnace craft refused: no item at inventory {req.InventoryId} id {req.ItemId}");
            return true;
        }

        if (targetItem.Item.SkinTransferSource is not null
            || targetType.Components.Contains("Transformed")
            || targetType.Unmodifiable
            || !targetItem.Item.Components.Contains("Mods")
            || !targetItem.Item.Identified)
        {
            Console.WriteLine($"[crucible] {CharacterName(player)} furnace craft (mode={furnace.Mode}) refused for ineligible item {targetType.Name}");
            return true;
        }

        var existingTree = CrucibleTreeStorage.GetTree(targetItem.Item, catalog.Mods);
        bool valid = furnace.Mode switch
        {
            0 => targetItem.Item.Rarity == ItemRarity.Unique && !targetItem.Item.Corrupted && !targetItem.Item.Mirrored
                && CrucibleTreeEngine.CanHaveTree(targetItem.Item, targetType, catalog.Mods)
                && existingTree is not { HasTree: true, Layout: not 0 },
            1 => targetItem.Item.Rarity == ItemRarity.Unique && !targetItem.Item.Mirrored
                && CrucibleTreeEngine.CanHaveTree(targetItem.Item, targetType, catalog.Mods)
                && existingTree is not { HasTree: true, Layout: not 0 },
            2 => targetItem.Item.Rarity != ItemRarity.Unique && !targetItem.Item.Corrupted && !targetItem.Item.Mirrored
                && existingTree is { HasTree: true, Layout: not 0 },
            _ => false,
        };
        if (!valid)
        {
            Console.WriteLine($"[crucible] {CharacterName(player)} furnace craft (mode={furnace.Mode}) refused for {targetType.Name}");
            return true;
        }

        InventoryItem? updatedItem;
        bool hardMode = LeagueFor(player).HardMode;
        await area.Gate.WaitAsync();
        try
        {
            if (furnace.Used) return true;
            Item crafted = furnace.Mode == 2
                ? CrucibleTreeStorage.WithTree(targetItem.Item, null, catalog.Mods)
                : CrucibleTreeStorage.WithTree(
                    targetItem.Item,
                    CrucibleTreeEngine.GenerateTree(targetItem.Item, targetType, catalog.Mods, Random.Shared, hardMode),
                    catalog.Mods);
            updatedItem = Saves.Atomically(() => items.Change(row, targetItem.Id, _ => crafted));
            if (updatedItem is null) return true;
            furnace.Used = true;
        }
        finally { area.Gate.Release(); }

        uint invId = PlayerInventories.InventoryId(row);
        await Send(player,
            InstanceItems.InventoryChange(invId, items.NextRevision(row), [targetItem.Id], [updatedItem]),
            $"0x00bf inventory {invId}: Crucible furnace (mode={furnace.Mode}) updated {updatedItem.Id}");
        await Send(player, CrucibleProtocol.FurnaceCraftResult(invId, updatedItem.Id),
            $"0x029c Crucible furnace result inv={invId} item={updatedItem.Id}");

        if (area.Objects.FirstOrDefault(o => o.Id == furnace.ObjectId) is { } furnaceObj)
            await TransitionUsed(player, furnaceObj);

        if (CrucibleItemActions.IsEquipmentRow(row))
        {
            player.MarkStatsDirty(StatInput.Items);
            await WorldOf(player).RefreshStats();
        }

        Console.WriteLine($"[crucible] {CharacterName(player)} used {(furnace.Mode == 2 ? "Scouring Furnace" : "Antique Furnace")} (mode={furnace.Mode}) on {targetType.Name}");
        return true;
    }
}
