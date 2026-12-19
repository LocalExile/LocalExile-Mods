using GameServer.Core.Protocol.Instance;

/// <summary>
/// /discard: deletes every item in the main inventory (with all, the expanded inventory's too), except Portal Scrolls,
/// Scrolls of Wisdom and quest items. Without confirm it only says what would go: deleted items are gone.
/// </summary>
static class Discard
{
    internal const string Usage = "/discard [all] [confirm] (dev: delete every item in the main inventory, with all the expanded " +
        "inventory's too, except Portal Scrolls, Scrolls of Wisdom and quest items; without confirm it only counts them)";

    static readonly HashSet<string> Kept = new(StringComparer.OrdinalIgnoreCase) { "Portal Scroll", "Scroll of Wisdom" };

    internal static async Task Run(Player player, string[] args)
    {
        bool all = false, confirm = false;
        foreach (string arg in args)
            switch (arg.ToLowerInvariant())
            {
                case "all": all = true; break;
                case "confirm" or "yes": confirm = true; break;
                default: throw new ArgumentException(Usage);
            }
        if (player.Closed || player.LeavingArea) return;
        var items = ItemsOf(player);
        var catalog = ItemsFor(player);
        if (catalog.Error is { } error) { await player.Commands!.Reply($"/discard: {error}"); return; }
        byte[] rows = all ? [PlayerInventories.MainInventory, PlayerInventories.ExpandedInventory] : [PlayerInventories.MainInventory];
        // Quest items as LocalExile tells them (vendors, the Bestiary altar): a Quest component or the stash's quest item
        // rule, which takes in Labyrinth Trinkets, Cursed Ducats and contracts. An item of a type the catalog does not know
        // stays too.
        bool Goes(InventoryItem i) => catalog.ByHash(i.Item.TypeHash) is { } t && !Kept.Contains(t.Name)
            && !i.Item.Components.Contains("Quest") && !catalog.Stash.IsQuestItem(i.Item.TypeHash);
        var doomed = rows.Select(r => (Row: r, Items: items.Items(r).Where(Goes).ToList())).ToList();
        int total = doomed.Sum(d => d.Items.Count);
        string where = all ? "main and expanded inventory" : "main inventory";
        if (total == 0) { await player.Commands!.Reply($"/discard: nothing to delete in the {where}."); return; }
        if (!confirm)
        {
            await player.Commands!.Reply($"/discard: {total} item(s) in the {where} would be deleted (Portal Scrolls, Scrolls of " +
                $"Wisdom and quest items stay). Type /discard {(all ? "all " : "")}confirm to delete them.");
            return;
        }
        int gone = 0;
        foreach (var (row, list) in doomed)
        {
            if (list.Count == 0) continue;
            List<uint> removed;
            try { removed = Saves.Atomically(() => list.Where(i => items.Remove(row, i.Id) is not null).Select(i => i.Id).ToList()); }
            catch (IOException e)
            {
                Console.WriteLine($"[gm-commands-plus] /discard save failed: {e.Message}");
                await player.Commands!.Reply($"/discard: could not save the inventory (see the Gateway log); {gone} item(s) deleted before that.");
                return;
            }
            if (removed.Count == 0) continue;
            gone += removed.Count;
            uint inventoryId = PlayerInventories.InventoryId(row);
            await Send(player, InstanceItems.InventoryChange(inventoryId, items.NextRevision(row), removed, []),
                $"0x00bf inventory {inventoryId}: /discard, {removed.Count} item(s) deleted");
            await GameEvents.RunInventoryChanged(player, row);
        }
        Console.WriteLine($"[gm-commands-plus] /discard: {CharacterName(player)} deleted {gone} item(s) from the {where}");
        await player.Commands!.Reply($"/discard: {gone} item(s) deleted from the {where}.");
    }
}
