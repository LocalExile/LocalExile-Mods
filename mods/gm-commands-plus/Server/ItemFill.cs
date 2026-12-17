using GameServer.Core.Protocol.Instance;

/// <summary>
/// /item_fill: a new Quad tab, named after the item, full of one item: a map base's best corrupted maps (as /item_all map
/// makes them, with varied affixes; plain for unrolled maps), full stacks of a stackable, or copies of anything else. The
/// tab is temporary: once the last item is taken out of it, it is removed from the stash (the stash's module data
/// <c>gm-commands-plus.temp-tabs</c> lists such tabs; a removed tab keeps its place, so the other tabs' indices stay).
/// </summary>
static class ItemFill
{
    internal const string Usage = "/item_fill <item name> [count] [plain] (dev: a new Quad tab full of that item, e.g. /item_fill Nightmare Map, " +
        "/item_fill Chaos Orb; maps are the best corrupted ones, plain for unrolled; count caps how many; the tab is removed once emptied)";

    const string TempTabsKey = "gm-commands-plus.temp-tabs";
    const byte QuadType = 7, QuadSize = 24;
    const int MapVariants = 12;

    internal static async Task Run(Player player, string[] args)
    {
        int? count = null;
        bool plain = false;
        var words = new List<string>();
        foreach (string arg in args)
        {
            if (arg.Equals("plain", StringComparison.OrdinalIgnoreCase)) plain = true;
            else if (words.Count > 0 && int.TryParse(arg.Replace(",", ""), out int n) && n >= 1) count = n;
            else words.Add(arg);
        }
        if (words.Count == 0) throw new ArgumentException(Usage);
        if (HardcoreProgressBlocked(player)) { await player.Commands!.Reply("Refused: this Hardcore character's death is being recorded."); return; }
        var catalog = ItemsFor(player);
        if (catalog.Error is { } error) { await player.Commands!.Reply(error); return; }
        string query = string.Join(' ', words);
        if (catalog.Find(query) is not { Supported: true } type)
        {
            await player.Commands!.Reply($"/item_fill: no item the server can make is called \"{query}\".");
            return;
        }

        var make = Maker(player, type, plain, out string kind);
        if (make is null) { await player.Commands!.Reply($"/item_fill: the server can't make {type.Name}."); return; }

        var stash = PersonalStashOf(player);
        var (tab, refused) = Saves.Atomically(() =>
        {
            if (stash.InventoryOf(stash.Count) + 1 > AccountStash.GuildFirstInventoryId) return (-1, "the stash has no room for another tab.");
            var added = stash.AddTabs(QuadType, 1, type.Name, 0x8a, 0x2b, 0xe2);
            if (added.Count == 0) return (-1, "the stash refused a new tab (too many tabs?).");
            stash.Rename(added[0], type.Name);
            return (added[0], (string?)null);
        });
        if (refused is not null) { await player.Commands!.Reply($"/item_fill: {refused}"); return; }

        int put = 0, limit = count ?? int.MaxValue;
        for (int y = 0; y < QuadSize && put < limit; y++)
            for (int x = 0; x < QuadSize && put < limit; x++)
            {
                if (stash.Inventory(tab).Items.Any(i => x >= i.X && y >= i.Y && ShapeOf(i.Item) is { } s && x < i.X + s.Width && y < i.Y + s.Height))
                    continue;
                var item = make(put);
                if (stash.Place(tab, x, y, new InventoryItem(stash.NewItemId(), (byte)x, (byte)y, item), ShapeOf, out _) is not null) put++;
            }
        if (put == 0)
        {
            stash.RemoveTab(tab);
            await player.Commands!.Reply($"/item_fill: no {type.Name} fit in a Quad tab; nothing added.");
            return;
        }
        Track(stash, tab);
        Console.WriteLine($"[gm-commands-plus] /item_fill: {CharacterName(player)} tab {tab} \"{type.Name}\", {put} {kind}");
        await player.Commands!.Reply($"/item_fill: a new tab \"{type.Name}\" with {put} {kind}. Re-enter the area or relog to see it; " +
            "it is removed once you take the last item out.");
    }

    // What one item of the fill is (by its index): best corrupted maps cycling through varied affix sets, full stacks, or a
    // plain copy; null when the server makes none.
    static Func<int, Item>? Maker(Player player, ItemCatalog.BaseType type, bool plain, out string kind)
    {
        bool map = type.Class is "Map" or "MapKey" || type.Id.StartsWith("Metadata/Items/Maps/", StringComparison.Ordinal);
        if (map && !plain)
        {
            var variants = MapRolls.Variants(player, type, true, 0, MapVariants, out _);
            if (variants.Count > 0) { kind = $"best corrupted map(s), {variants.Count} affix set(s)"; return i => variants[i % variants.Count]; }
        }
        var item = ItemCatalog.Create(type);
        if (map) item = item with { ItemLevel = MapRolls.ItemLevel, Identified = true };
        if (ShapeOf(item) is not { } shape) { kind = ""; return null; }
        if (shape.MaxStack > 1) { item = item with { StackSize = shape.MaxStack }; kind = $"stack(s) of {shape.MaxStack}"; }
        else kind = map ? "map(s)" : "item(s)";
        return _ => item;
    }

    static List<int> Tracked(AccountStash stash) =>
        [.. (stash.ModuleData(TempTabsKey) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => int.TryParse(s, out int t) ? t : -1).Where(t => t >= 0)];

    static void Track(AccountStash stash, int tab) =>
        stash.ChangeModuleData(TempTabsKey, old => string.Join(',', Tracked(stash).Append(tab).Distinct()));

    /// <summary>After the client's messages are handled (and on entering an area): every temporary tab that is now empty is
    /// removed and the stash's tab list sent again; one the player removed is forgotten.</summary>
    internal static async Task Sweep(Player player)
    {
        if (player.Closed) return;
        var stash = PersonalStashOf(player);
        if (string.IsNullOrEmpty(stash.ModuleData(TempTabsKey))) return;
        var tabs = Tracked(stash);
        var empty = tabs.Where(t => t < stash.Count && stash.IsShownTab(t) && stash.Inventory(t).Items.Count == 0).ToList();
        var forget = tabs.Where(t => t >= stash.Count || !stash.IsShownTab(t)).Concat(empty).ToHashSet();
        if (forget.Count == 0) return;
        foreach (int t in empty)
        {
            stash.RemoveTab(t);
            Console.WriteLine($"[gm-commands-plus] /item_fill: temporary tab {t} emptied, removed");
        }
        stash.ChangeModuleData(TempTabsKey, _ => string.Join(',', tabs.Where(t => !forget.Contains(t))));
        if (empty.Count > 0) await SendTabListAgain(player, InstanceStash.Personal);
    }
}
