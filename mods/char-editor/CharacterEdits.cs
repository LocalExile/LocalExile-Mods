using System.Text.Json.Nodes;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.CharEditor;

/// <summary>
/// The editor's writes on the character in game, each inside the player's frame gate (<c>player.Frames.Run</c>), so it
/// never races the game: replace or add an item at a place, or delete one. An item is built before anything is taken
/// away, so a refused edit leaves the character as it was. The client gets the inventory change, and an equipment row's
/// change also goes through <c>SendEquipment</c>, the path the game takes when an item is equipped (pools, auras,
/// skills, stats, model).
/// </summary>
static class CharacterEdits
{
    public sealed record PutRequest(byte Row, int X, int Y, uint? ExpectId, ItemCodec.EditSpec Edit);
    public sealed record DeleteRequest(byte Row, uint Id);
    public sealed record Result(bool Ok, string? Error = null, JsonObject? Item = null, string? Warning = null);

    const int MainWidth = 12, MainHeight = 5, FlaskSlots = 5;

    static bool _backedUp;
    static readonly Lock BackupLock = new();

    public static async Task<Result> Put(Player player, PutRequest request)
    {
        Result result = new(false, "The edit did not run");
        await player.Frames.Run(async () => result = await PutOnFrame(player, request));
        return result;
    }

    public static async Task<Result> Delete(Player player, DeleteRequest request)
    {
        Result result = new(false, "The edit did not run");
        await player.Frames.Run(async () => result = await DeleteOnFrame(player, request));
        return result;
    }

    static async Task<Result> PutOnFrame(Player player, PutRequest r)
    {
        if (!CharacterView.Edited(r.Row)) return new(false, $"Row {r.Row} is not edited here");
        var items = ItemsOf(player);
        var catalog = ItemsFor(player);
        InventoryItem? old = null;
        if (r.ExpectId is uint expected && (old = items.Items(r.Row).FirstOrDefault(i => i.Id == expected)) is null)
            return new(false, "The item changed in game meanwhile: the page reloads it");
        bool slot = r.Row is not (PlayerInventories.MainInventory or PlayerInventories.Flask);
        if (old is null && slot && items.Items(r.Row).Count > 0) return new(false, "The slot is taken: edit or delete its item");

        var built = ItemCodec.Build(catalog, RollsFor(player), UniquesFor(player), r.Edit, old?.Item, player.Pools.Level,
            Random.Shared, out var displaced, out string? error);
        if (built is null) return new(false, error ?? "The item could not be built");
        if (catalog.ByHash(built.TypeHash) is not { } type) return new(false, "The item's base is not in the game data");
        if (r.Row != PlayerInventories.MainInventory && !PlayerInventories.AcceptsItem(r.Row, built.TypeHash, type.Class, player))
            return new(false, $"A {type.Class} does not go in that slot");

        // Where it goes: an equipment slot's only cell; a flask's slot; in the main inventory the old item's cell, else the
        // cell asked for, else the first free one.
        int x = 0, y = 0;
        if (r.Row == PlayerInventories.Flask)
        {
            x = old?.X ?? r.X;
            if (x is < 0 or >= FlaskSlots || old is null && items.Items(r.Row).Any(i => i.X == x)) return new(false, "That flask slot is taken");
        }
        else if (r.Row == PlayerInventories.MainInventory)
        {
            (x, y) = old is not null ? (old.X, old.Y) : (r.X, r.Y);
            if (!Fits(items, catalog, x, y, type.Width, type.Height, old?.Id))
            {
                if (old is not null) return new(false, $"{type.Name} ({type.Width}×{type.Height}) does not fit where the old item was");
                if (items.FreeCell(PlayerInventories.MainInventory, type.Width, type.Height, ShapeOf) is not { } free)
                    return new(false, "No room in the inventory");
                (x, y) = (free.X, free.Y);
            }
        }

        string? warning = BackupOnce();

        uint id = old?.Id ?? items.NewItemId();
        if (old is not null) items.Remove(r.Row, old.Id);
        var placed = items.Put(r.Row, new InventoryItem(id, (byte)x, (byte)y, built));

        // The old gems with no socket now go to the inventory; with no room, the edit is undone.
        var gemsPlaced = new List<InventoryItem>();
        foreach (var gem in displaced)
        {
            if (items.FreeCell(PlayerInventories.MainInventory, 1, 1, ShapeOf) is not { } cell)
            {
                foreach (var g in gemsPlaced) items.Remove(PlayerInventories.MainInventory, g.Id);
                items.Remove(r.Row, placed.Id);
                if (old is not null) items.Put(r.Row, old);
                return new(false, "No room in the inventory for the gems of the sockets that went");
            }
            gemsPlaced.Add(items.Put(PlayerInventories.MainInventory, new InventoryItem(items.NewItemId(), cell.X, cell.Y, gem)));
        }

        await SendRow(player, items, r.Row, old is null ? [] : [old.Id], [placed], "char-editor put");
        if (gemsPlaced.Count > 0) await SendRow(player, items, PlayerInventories.MainInventory, [], gemsPlaced, "char-editor gems out");
        if (ItemModStats.EquipmentRows.Contains(r.Row)) await SendEquipment(player, items);
        return new(true, Item: CharacterView.ItemJson(player, placed), Warning: warning);
    }

    static async Task<Result> DeleteOnFrame(Player player, DeleteRequest r)
    {
        if (!CharacterView.Edited(r.Row)) return new(false, $"Row {r.Row} is not edited here");
        var items = ItemsOf(player);
        if (!items.Items(r.Row).Any(i => i.Id == r.Id)) return new(false, "The item changed in game meanwhile: the page reloads it");
        string? warning = BackupOnce();
        if (items.Remove(r.Row, r.Id) is null) return new(false, "The item cannot be taken now (offered in a trade?)");
        await SendRow(player, items, r.Row, [r.Id], [], "char-editor delete");
        if (ItemModStats.EquipmentRows.Contains(r.Row)) await SendEquipment(player, items);
        return new(true, Warning: warning);
    }

    static Task SendRow(Player player, PlayerInventories items, byte row, IReadOnlyList<uint> removed, IReadOnlyList<InventoryItem> added, string why) =>
        Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), items.NextRevision(row), removed, added),
            $"0x00bf inventory {PlayerInventories.InventoryId(row)}: {why}");

    /// <summary>Whether a w×h item fits at (x, y) of the main inventory, the item <paramref name="ignore"/> aside.</summary>
    static bool Fits(PlayerInventories items, ItemCatalog catalog, int x, int y, int w, int h, uint? ignore)
    {
        if (x < 0 || y < 0 || x + w > MainWidth || y + h > MainHeight) return false;
        foreach (var it in items.Items(PlayerInventories.MainInventory))
        {
            if (it.Id == ignore) continue;
            var t = catalog.ByHash(it.Item.TypeHash);
            int iw = t?.Width ?? 1, ih = t?.Height ?? 1;
            if (x < it.X + iw && it.X < x + w && y < it.Y + ih && it.Y < y + h) return false;
        }
        return true;
    }

    /// <summary>A snapshot of the saves before the first edit since the mod loaded; the reason when it failed (the edit
    /// still runs, as gm-web's fuse does, so a broken backup cannot lock the editor).</summary>
    static string? BackupOnce()
    {
        lock (BackupLock)
        {
            if (_backedUp) return null;
            var taken = Backup.Take(keep: 10);
            if (!taken.Ok) return "Backup failed: " + taken.Error;
            _backedUp = true;
            return null;
        }
    }
}
