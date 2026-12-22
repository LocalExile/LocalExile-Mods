using System.Globalization;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace GameServer.Modules.Idols;

/// <summary>
/// Server-authoritative 32-cell Phrecia Idol Board operations backed by real PoE Idol items
/// persisted in <see cref="PlayerInventories"/> (<see cref="IdolRules.BoardRow"/> = row 89, <c>MapRelics1</c>)
/// alongside full backward compatibility with the vanilla 4×5 side panel (<see cref="IdolRules.Row"/> = row 62).
/// </summary>
internal static class IdolBoardService
{
    public static IdolBoardStateSync BuildSync(
        Player player,
        string statusMessage,
        bool succeeded = true,
        bool openPanel = false)
    {
        var items = ItemsOf(player);
        var catalog = ItemsFor(player);

        PlacedIdolItem[] placed = SnapshotBoard(items, catalog);
        InventoryIdolItem[] inventory = SnapshotInventoryIdols(items, catalog);
        int legacyCount = items.Items(IdolRules.Row).Count(i => IdolRules.IsIdol(catalog.ByHash(i.Item.TypeHash)));
        int occupied = IdolBoardGeometry.CountOccupiedCells(placed);

        var activeIdols = IdolRules.Placed(items, catalog);
        var activeStats = activeIdols.Count > 0
            ? ItemModStats.Sum(activeIdols, catalog.Mods)
            : new Dictionary<uint, int>();
        string[] activeSummary = IdolRules.FormatStatLines(activeStats);

        return new IdolBoardStateSync(
            Placed: placed,
            Inventory: inventory,
            ActiveCellsTotal: IdolBoardGeometry.ActiveCellCount,
            OccupiedCells: occupied,
            LegacyPanelCount: legacyCount,
            ActiveModSummary: activeSummary,
            StatusMessage: statusMessage,
            Succeeded: succeeded,
            OpenPanel: openPanel,
            MainInventoryId: PlayerInventories.InventoryId(PlayerInventories.MainInventory));
    }

    public static string? MutationRefusal(Player player) =>
        player.Closed || player.LeavingArea ? IdolsLang.T("Wait until you finish changing areas.", "请等待区域切换完成。")
        : player.Trade is not null || player.Sale is not null ? IdolsLang.T("Finish trading or selling before moving Idols.", "移动圣像前请先完成交易或出售。")
        : null;

    static (IdolBoardStateSync, IdolBoardToast) Reject(Player player, string reason) =>
        (BuildSync(player, reason, succeeded: false), new IdolBoardToast(IdolsLang.T("Idol Board", "圣像棋盘"), reason, "Warning"));

    public static Task<(IdolBoardStateSync Sync, IdolBoardToast? Toast)> PlaceIdolAsync(Player player, PlaceIdolRequest request) =>
        MoveAsync(player, request.ItemId, PlayerInventories.Row(request.SourceInventoryId), IdolRules.BoardRow,
            request.Col, request.Row, reposition: false);

    public static Task<(IdolBoardStateSync Sync, IdolBoardToast? Toast)> RepositionIdolAsync(Player player, RepositionIdolRequest request) =>
        MoveAsync(player, request.ItemId, IdolRules.BoardRow, IdolRules.BoardRow, request.Col, request.Row, reposition: true);

    public static Task<(IdolBoardStateSync Sync, IdolBoardToast? Toast)> RemoveIdolAsync(Player player, RemoveIdolRequest request) =>
        MoveAsync(player, request.ItemId, IdolRules.BoardRow,
            request.TargetInventoryId is uint id ? PlayerInventories.Row(id) : PlayerInventories.MainInventory,
            request.TargetCol, request.TargetRow, reposition: false);

    static async Task<(IdolBoardStateSync Sync, IdolBoardToast? Toast)> MoveAsync(
        Player player, uint itemId, byte? source, byte? destination, int? col, int? row, bool reposition)
    {
        if (source is not byte from || destination is not byte to
            || from is not (PlayerInventories.MainInventory or PlayerInventories.ExpandedInventory or IdolRules.Row or IdolRules.BoardRow)
            || to is not (PlayerInventories.MainInventory or PlayerInventories.ExpandedInventory or IdolRules.BoardRow)
            || (from == to) != reposition
            || ((from == PlayerInventories.ExpandedInventory || to == PlayerInventories.ExpandedInventory) && player.ExpandedInventoryMode != 1))
            return Reject(player, IdolsLang.T("Invalid Idol inventory.", "无效的圣像物品栏。"));

        var items = ItemsOf(player);
        var catalog = ItemsFor(player);
        PlayerInventories.Shape? ShapeOf(Item item) => IdolRules.ShapeOf(item, catalog);
        InventoryItem? moved = null;
        string name = IdolsLang.T("Idol", "圣像");

        // A normal return commits. Complete every check before removing the single source item.
        string? error = Saves.Atomically<string?>(() =>
        {
            if (MutationRefusal(player) is { } busy) return busy;
            if (items.RowOf(itemId) != from || items.Items(from).FirstOrDefault(i => i.Id == itemId) is not { } found)
                return IdolsLang.T("That Idol is no longer in its original inventory.", "该圣像已不在它原来的物品栏中。");
            if (catalog.ByHash(found.Item.TypeHash) is not { } type || !IdolRules.IsIdol(type))
                return IdolsLang.T("Only Idols can be moved here.", "只有圣像可以移动到这里。");

            int x, y;
            if (to == IdolRules.BoardRow)
            {
                if (col is not int c || row is not int r) return IdolsLang.T("Choose a board cell.", "请选择一个棋盘格。");
                if (!IdolBoardGeometry.CanPlace(c, r, type.Width, type.Height, SnapshotBoard(items, catalog),
                        out string reason, reposition ? itemId : null)) return reason;
                if (IdolRules.LimitRefusal(items, found.Item, IdolRules.IsIdolRow(from) ? found : null) is { } limit)
                    return limit;
                (x, y) = (c, r);
            }
            else if (col is null && row is null)
            {
                var free = items.FreeCell(to, type.Width, type.Height, ShapeOf);
                if (free is null && to == PlayerInventories.MainInventory && player.ExpandedInventoryMode == 1)
                {
                    to = PlayerInventories.ExpandedInventory;
                    free = items.FreeCell(to, type.Width, type.Height, ShapeOf);
                }
                if (free is not { } cell) return IdolsLang.T($"No room in Inventory for {type.Name}.", $"物品栏中没有足够空间放置 {type.Name}。");
                (x, y) = cell;
            }
            else
            {
                var bag = InstanceInventories.PlayerDefaults[to];
                if (col is not int c || row is not int r || c < 0 || r < 0 || c > bag.Width - type.Width || r > bag.Height - type.Height)
                    return IdolsLang.T("The whole Idol must fit inside Inventory.", "整个圣像必须能完整放入物品栏。");
                foreach (var other in items.Items(to))
                    if (ShapeOf(other.Item) is not { } shape || (c < other.X + shape.Width && c + type.Width > other.X
                        && r < other.Y + shape.Height && r + type.Height > other.Y))
                        return IdolsLang.T("That space in Inventory is occupied.", "物品栏中的该位置已被占用。");
                (x, y) = (c, r);
            }

            name = IdolRules.DisplayNameOf(found.Item, type, catalog.Mods);
            if (items.Remove(from, itemId) is not { } taken) return IdolsLang.T("That Idol is no longer available.", "该圣像已不可用。");
            moved = items.Put(to, taken with { X = checked((byte)x), Y = checked((byte)y) });
            return null;
        });

        if (error is not null || moved is null) return Reject(player, error ?? IdolsLang.T("Could not move that Idol.", "无法移动该圣像。"));
        await PublishMove(player, from, to, [moved]).ConfigureAwait(false);
        string status = to != IdolRules.BoardRow ? IdolsLang.T($"Returned {name} to Inventory.", $"已将{name}放回物品栏。")
            : !moved.Item.Identified ? IdolsLang.T("Identify this Idol to activate its map modifiers.", "请鉴定此圣像以激活它的地图词缀。")
            : reposition ? IdolsLang.T($"Moved {name}.", $"已移动{name}。") : IdolsLang.T($"Placed {name}.", $"已放置{name}。");
        return (BuildSync(player, status), null);
    }

    // Remove before adding so the client never sees the same ID in two inventories.
    // A reposition replaces the item in a single row-89 revision, even with a full bag.
    static async Task PublishMove(Player player, byte from, byte to, IReadOnlyList<InventoryItem> moved)
    {
        var items = ItemsOf(player);
        Task Change(byte row, uint[] removed, IReadOnlyList<InventoryItem> added) =>
            Program.Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(row),
                items.NextRevision(row), removed, added), $"0x00bf idols: row {row}, -{removed.Length} +{added.Count}");

        uint[] ids = [.. moved.Select(i => i.Id)];
        if (from == to)
            await Change(to, ids, moved).ConfigureAwait(false);
        else
        {
            await Change(from, ids, []).ConfigureAwait(false);
            await Change(to, [], moved).ConfigureAwait(false);
        }
        if (IdolRules.IsIdolRow(from) && IdolRules.IsIdolRow(to))
            await Change(PlayerInventories.MainInventory, [], []).ConfigureAwait(false);
    }

    public static async Task<(int Moved, int Remaining, IdolBoardStateSync Sync, IdolBoardToast Toast)> MigrateLegacyToBoardAsync(Player player)
    {
        var items = ItemsOf(player);
        var catalog = ItemsFor(player);

        var addedToBoard = new List<InventoryItem>();
        int remaining = 0;

        if (MutationRefusal(player) is { } busy)
            return (0, 0, BuildSync(player, busy, succeeded: false), new IdolBoardToast(IdolsLang.T("Idol Migration", "圣像迁移"), busy, "Warning"));
        Saves.Atomically(() =>
        {
            var legacy = items.Items(IdolRules.Row)
                .Select(i => (Entry: i, Type: catalog.ByHash(i.Item.TypeHash)))
                .Where(x => x.Type is not null && IdolRules.IsIdol(x.Type))
                .OrderByDescending(x => x.Type!.Width * x.Type.Height)
                .ThenBy(x => x.Entry.Y)
                .ThenBy(x => x.Entry.X)
                .ToList();

            var boardList = SnapshotBoard(items, catalog).ToList();
            foreach (var (entry, baseType) in legacy)
            {
                if (items.RowOf(entry.Id) != IdolRules.Row)
                {
                    remaining++;
                    continue;
                }

                (int Col, int Row)? free = IdolBoardGeometry.FindFirstFreeCell(baseType!.Width, baseType.Height, boardList);
                if (free is null)
                {
                    remaining++;
                    continue;
                }

                if (IdolRules.LimitRefusal(items, entry.Item, replaced: entry) is not null)
                {
                    remaining++;
                    continue;
                }

                InventoryItem? taken = items.Remove(IdolRules.Row, entry.Id);
                if (taken is null)
                {
                    remaining++;
                    continue;
                }

                InventoryItem placed = items.Put(IdolRules.BoardRow, taken with { X = (byte)free.Value.Col, Y = (byte)free.Value.Row });
                addedToBoard.Add(placed);
                boardList.Add(ToPlacedItem(placed, baseType, catalog));
            }
        });

        if (addedToBoard.Count > 0)
            await PublishMove(player, IdolRules.Row, IdolRules.BoardRow, addedToBoard).ConfigureAwait(false);

        string message;
        string severity;
        if (addedToBoard.Count == 0 && remaining == 0)
        {
            message = IdolsLang.T("No Idols found in the 4x5 Atlas side panel to migrate.", "4x5 异界图鉴侧栏中没有可迁移的圣像。");
            severity = "Info";
        }
        else if (remaining == 0)
        {
            message = IdolsLang.T(string.Create(CultureInfo.InvariantCulture, $"Migrated {addedToBoard.Count} Idol(s) from the 4x5 side panel to the 32-cell board."), string.Create(CultureInfo.InvariantCulture, $"已将 {addedToBoard.Count} 个圣像从 4x5 侧栏迁移到 32 格棋盘。"));
            severity = "Success";
        }
        else
        {
            message = IdolsLang.T(string.Create(CultureInfo.InvariantCulture, $"Migrated {addedToBoard.Count} Idol(s). {remaining} stayed in the Atlas side panel."), string.Create(CultureInfo.InvariantCulture, $"已迁移 {addedToBoard.Count} 个圣像，{remaining} 个留在异界图鉴侧栏。"));
            severity = "Warning";
        }

        return (addedToBoard.Count, remaining, BuildSync(player, message, succeeded: addedToBoard.Count > 0 || remaining == 0), new IdolBoardToast(IdolsLang.T("Idol Migration", "圣像迁移"), message, severity));
    }

    public static async Task<IdolBoardStateSync> ClearBoardAsync(Player player, bool toLegacy)
    {
        var items = ItemsOf(player);
        var catalog = ItemsFor(player);
        PlayerInventories.Shape? ShapeOf(Item item) => IdolRules.ShapeOf(item, catalog);

        byte destination = toLegacy ? IdolRules.Row : PlayerInventories.MainInventory;
        var returned = new List<InventoryItem>();
        int remaining = 0;

        if (MutationRefusal(player) is { } busy)
            return BuildSync(player, busy, succeeded: false);
        Saves.Atomically(() =>
        {
            var boardItems = items.Items(IdolRules.BoardRow)
                .Select(i => (Entry: i, Type: catalog.ByHash(i.Item.TypeHash)))
                .Where(x => x.Type is not null && IdolRules.IsIdol(x.Type))
                .OrderByDescending(x => x.Type!.Width * x.Type.Height)
                .ThenBy(x => x.Entry.Y)
                .ThenBy(x => x.Entry.X)
                .ToList();

            foreach (var (entry, baseType) in boardItems)
            {
                if (items.RowOf(entry.Id) != IdolRules.BoardRow)
                {
                    remaining++;
                    continue;
                }
                (byte X, byte Y)? free = items.FreeCell(destination, baseType!.Width, baseType.Height, ShapeOf);
                if (free is null)
                {
                    remaining++;
                    continue;
                }

                InventoryItem? taken = items.Remove(IdolRules.BoardRow, entry.Id);
                if (taken is null)
                {
                    remaining++;
                    continue;
                }

                InventoryItem placed = items.Put(destination, taken with { X = free.Value.X, Y = free.Value.Y });
                returned.Add(placed);
            }
        });

        if (returned.Count > 0)
            await PublishMove(player, IdolRules.BoardRow, destination, returned).ConfigureAwait(false);

        string target = toLegacy ? IdolsLang.T("the Atlas side panel", "异界图鉴侧栏") : IdolsLang.T("Inventory", "物品栏");
        string status = returned.Count == 0 && remaining == 0
            ? IdolsLang.T("There are no Idols on the board.", "棋盘上没有圣像。")
            : IdolsLang.T($"Moved {returned.Count} Idol(s) to {target}.", $"已将 {returned.Count} 个圣像移到{target}。") + (remaining > 0 ? IdolsLang.T($" {remaining} stayed on the board.", $" 另有 {remaining} 个留在棋盘上。") : "");
        return BuildSync(player, status, succeeded: returned.Count > 0 || remaining == 0);
    }

    static PlacedIdolItem[] SnapshotBoard(PlayerInventories items, ItemCatalog catalog)
    {
        var result = new List<PlacedIdolItem>();
        foreach (InventoryItem entry in items.Items(IdolRules.BoardRow))
        {
            if (catalog.ByHash(entry.Item.TypeHash) is not { } baseType || !IdolRules.IsIdol(baseType)) continue;
            result.Add(ToPlacedItem(entry, baseType, catalog));
        }
        result.Sort(static (a, b) => a.Row != b.Row ? a.Row.CompareTo(b.Row) : a.Col.CompareTo(b.Col));
        return [.. result];
    }

    static InventoryIdolItem[] SnapshotInventoryIdols(PlayerInventories items, ItemCatalog catalog)
    {
        var result = new List<InventoryIdolItem>();
        ReadOnlySpan<byte> rows = [PlayerInventories.MainInventory, PlayerInventories.ExpandedInventory];
        foreach (byte row in rows)
        {
            uint invId = PlayerInventories.InventoryId(row);
            foreach (InventoryItem entry in items.Items(row))
            {
                if (items.RowOf(entry.Id) != row) continue; // skip items offered for sale
                if (catalog.ByHash(entry.Item.TypeHash) is not { } baseType || !IdolRules.IsIdol(baseType)) continue;
                result.Add(new InventoryIdolItem(
                    SourceInventoryId: invId,
                    ItemId: entry.Id,
                    Col: entry.X,
                    Row: entry.Y,
                    Width: baseType.Width,
                    Height: baseType.Height,
                    Name: IdolRules.DisplayNameOf(entry.Item, baseType, catalog.Mods),
                    BaseName: baseType.Name,
                    Rarity: (int)entry.Item.Rarity,
                    Identified: entry.Item.Identified,
                    IconPath: IdolRules.IconPathOf(entry.Item, baseType),
                    ModLines: IdolRules.FormatItemModLines(entry.Item, catalog),
                    PlacementRefusal: IdolRules.LimitRefusal(items, entry.Item)));
            }
        }
        result.Sort(static (a, b) =>
            a.SourceInventoryId != b.SourceInventoryId ? a.SourceInventoryId.CompareTo(b.SourceInventoryId)
            : a.Row != b.Row ? a.Row.CompareTo(b.Row)
            : a.Col.CompareTo(b.Col));
        return [.. result];
    }

    static PlacedIdolItem ToPlacedItem(InventoryItem entry, ItemCatalog.BaseType baseType, ItemCatalog catalog) =>
        new(
            ItemId: entry.Id,
            Col: entry.X,
            Row: entry.Y,
            Width: baseType.Width,
            Height: baseType.Height,
            Name: IdolRules.DisplayNameOf(entry.Item, baseType, catalog.Mods),
            BaseName: baseType.Name,
            Rarity: (int)entry.Item.Rarity,
            Identified: entry.Item.Identified,
            IconPath: IdolRules.IconPathOf(entry.Item, baseType),
            ModLines: IdolRules.FormatItemModLines(entry.Item, catalog));
}
