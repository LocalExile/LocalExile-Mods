using GameServer.Core.Protocol.Instance;

/// <summary>
/// /item_all: the personal stash's special tabs filled with every item the server can create, as GM Commands' /item_tab does
/// one tab at a time: up to the count more of each stackable (currency, essences, fragments, divination cards, delve, blight,
/// delirium, ultimatum), one of each flask and tincture, one of each gem variant (over several Gem tabs), one of each unique
/// and every page of each map base full. A missing tab is added first (as /stash_add). One tab can be named to fill only that one.
/// </summary>
static class ItemAll
{
    // Without a count each slot is filled as far as it holds; with one, what the slot cannot hold spills into more tabs.
    internal const int MaxCount = 100000;
    // The most visible tabs, as GM Commands' /stash_add (Game_STASH_TAB_CAP overrides it).
    static readonly int TabCap =
        int.TryParse(Environment.GetEnvironmentVariable("Game_STASH_TAB_CAP"), out int cap) && cap > 0 ? cap : 40;

    enum Fill { Slots, Flasks, Gems, Uniques, Maps }

    readonly record struct TabSpec(string Word, byte Type, string Name, byte R, byte G, byte B, Fill Fill);

    // The tabs, in the order they are filled: the word that picks one, StashType row, the new tab's name and colour (the
    // starter tabs', as /stash_add), filler.
    static readonly TabSpec[] Tabs =
    [
        new("currency", StashRules.Currency, "Currency", 0xd2, 0xb4, 0x28, Fill.Slots),
        new("fragment", StashRules.Fragment, "Fragment", 0xa0, 0x3c, 0x3c, Fill.Slots),
        new("essence", StashRules.Essence, "Essence", 0x3c, 0xb4, 0x50, Fill.Slots),
        new("divination", StashRules.Divination, "Divination", 0x3c, 0x78, 0xc8, Fill.Slots),
        new("delve", StashRules.Delve, "Delve", 0x8c, 0x64, 0x3c, Fill.Slots),
        new("blight", StashRules.Blight, "Blight", 0x5a, 0xa0, 0x3c, Fill.Slots),
        new("delirium", StashRules.Delirium, "Delirium", 0x78, 0x78, 0x78, Fill.Slots),
        new("ultimatum", StashRules.Ultimatum, "Ultimatum", 0xb4, 0x8c, 0x3c, Fill.Slots),
        new("flask", StashRules.Flask, "Flask", 0xb4, 0x28, 0x28, Fill.Flasks),
        new("gem", StashRules.Gem, "Gem", 0x28, 0xa0, 0x78, Fill.Gems),
        new("unique", StashRules.Unique, "Unique", 0xaf, 0x60, 0x25, Fill.Uniques),
        new("map", StashRules.Map, "Map", 0x50, 0x82, 0xb4, Fill.Maps),
    ];

    internal static readonly string Usage = $"/item_all [{string.Join('|', Tabs.Select(t => t.Word))}] [count] (dev: fill the stash's special tabs " +
        "with every item, or only the one named: each stackable's slot as full as it goes, or with a count (at most " +
        $"{MaxCount}) that many more, spilling into new tabs next to the full one (\"Currency 2\"...); one of each flask, gem variant " +
        "and unique; maps on all six pages of each base (or count of each); adds missing tabs first, e.g. /item_all, /item_all currency 20000, /item_all map 3)";

    // A few other names for a tab word, as /stash_add takes them.
    static string? Word(string text) => text.ToLowerInvariant() switch
    {
        "frag" or "fragments" => "fragment",
        "div" or "divcard" or "cards" => "divination",
        "flasks" or "tinctures" => "flask",
        "gems" => "gem",
        "uniques" => "unique",
        "maps" => "map",
        "essences" => "essence",
        string w when Tabs.Any(t => t.Word == w) => w,
        _ => null,
    };

    internal static async Task Run(Player player, string[] args)
    {
        int count = MaxCount;
        bool counted = false;
        string? only = null;
        foreach (string arg in args)
        {
            if (int.TryParse(arg, out int n) && n >= 1) { count = Math.Min(n, MaxCount); counted = true; }
            else if (only is null && Word(arg) is { } w) only = w;
            else throw new ArgumentException($"unknown \"{arg}\". {Usage}");
        }
        // A Hardcore character whose death is being recorded gains no items (as /item).
        if (HardcoreProgressBlocked(player)) { await player.Commands!.Reply("Refused: this Hardcore character's death is being recorded."); return; }
        var catalog = ItemsFor(player);
        if (catalog.Error is { } error) { await player.Commands!.Reply(error); return; }

        var stash = PersonalStashOf(player);
        var lines = new List<string>();
        bool relog = false, restart = false;
        foreach (var t in Tabs.Where(t => only is null || t.Word == only))
        {
            int? tab = TabOf(stash, t.Type);
            if (tab is null)
            {
                var (made, refused) = AddTab(player, stash, t.Type, t.Name, t.R, t.G, t.B);
                if (refused is not null) { lines.Add($"{t.Name}: {refused}"); continue; }
                tab = made;
                // A Unique tab's pages load when the servers start: it is filled by the next /item_all after a restart.
                if (t.Fill == Fill.Uniques) { lines.Add($"{t.Name}: tab added; restart LocalExile, then run /item_all again to fill it."); restart = true; continue; }
                relog = true;
            }
            try { lines.Add(await FillTab(player, stash, tab.Value, t, counted ? count : null)); }
            catch (IOException e)
            {
                Console.WriteLine($"[gm-commands-plus] /item_all {t.Name} save failed: {e.Message}");
                lines.Add($"{t.Name}: could not save the stash (see the Gateway log).");
            }
            if (t.Fill == Fill.Maps) relog = true;
        }
        foreach (string line in lines) await player.Commands!.Reply(line);
        await player.Commands!.Reply("/item_all done." + (relog ? " Re-enter the area or relog to see new tabs and the maps." : "")
            + (restart ? " Restart LocalExile for the new Unique tab." : ""));
    }

    // The first shown tab of a type.
    static int? TabOf(AccountStash stash, byte type) =>
        Enumerable.Range(0, stash.Count).Where(t => stash.IsShownTab(t) && stash.TabType(t) == type).Select(t => (int?)t).FirstOrDefault();

    // The shown tabs of a type in panel order (by position): the tab and the ones that continue it.
    static List<int> SeriesOf(AccountStash stash, byte type)
    {
        var positions = stash.Records(null).Where(r => r.HiddenKey == 0 && !r.Hidden).ToDictionary(r => (int)r.Index, r => r.Position);
        return [.. Enumerable.Range(0, stash.Count).Where(t => stash.IsShownTab(t) && stash.TabType(t) == type)
            .OrderBy(t => positions.GetValueOrDefault(t, (ushort)t)).ThenBy(t => t)];
    }

    // Moves a tab's button right after another's (in its folder, if it is in one): the tabs after that one move along by one.
    static void PlaceAfter(AccountStash stash, int tab, int after)
    {
        var records = stash.Records(null).Where(r => r.HiddenKey == 0 && !r.Hidden).ToList();
        if (records.FirstOrDefault(r => r.Index == after) is not { } anchor) return;
        if (anchor.Parent != ushort.MaxValue) stash.MoveToFolder(tab, anchor.Parent);
        var order = records.Where(r => r.Index != tab && r.Parent == anchor.Parent && r.Position > anchor.Position)
            .Select(r => (r.Index, (ushort)(r.Position + 1))).ToList();
        order.Add(((ushort)tab, (ushort)(anchor.Position + 1)));
        stash.SetPositions(order);
    }

    // The stack of each item type in a tab.
    static Dictionary<uint, int> Stacks(AccountStash stash, int tab) =>
        stash.Inventory(tab).Items.GroupBy(i => i.Item.TypeHash).ToDictionary(g => g.Key, g => g.Sum(i => (int)i.Item.StackSize));

    // The most tabs one /item_all adds to continue one full tab type.
    const int MaxNewTabsPerType = 5;

    // A slotted tab type (currency, fragment, essence, divination, delve, blight, delirium, ultimatum) given count more of each
    // item type, across its tabs: what a slot cannot hold goes into the same slot of the next tab of that type, and when
    // there is none a new one is added right after the last ("Currency 2", "Currency 3"...).
    // Without a count only the first tab, each slot as full as it goes.
    static async Task<string> FillSlotSeries(Player player, AccountStash stash, int first, TabSpec t, int? wanted)
    {
        var catalog = ItemsFor(player);
        int count = wanted ?? MaxCount;
        string label = $"\"{stash.NameOf(first)}\" ({stash.TypeOf(first)})";
        // The item types with a slot of their own in this tab type, each owed count more; the ones the server can't
        // create are left out.
        var slotted = catalog.Stash.Slots(t.Type).Keys.Distinct().ToList();
        int cannot = slotted.Count(h => catalog.ByHash(h) is not { Supported: true });
        var owed = slotted.Where(h => catalog.ByHash(h) is { Supported: true }).ToDictionary(h => h, _ => count);
        int full = 0, newTabs = 0;
        var used = new List<string>();
        var series = SeriesOf(stash, t.Type);
        if (series.Count == 0 || series[0] != first) series = [first, .. series.Where(s => s != first)];
        for (int i = 0; owed.Count > 0 && (i == 0 || wanted is not null); i++)
        {
            int tab;
            bool fresh = false;
            if (i < series.Count) tab = series[i];
            else
            {
                if (newTabs >= MaxNewTabsPerType) break;
                string name = $"{t.Name} {series.Count + 1}";
                var (made, refused) = AddTab(player, stash, t.Type, name, t.R, t.G, t.B, extra: true);
                if (refused is not null) { used.Add($"\"{name}\" {refused}"); break; }
                PlaceAfter(stash, made, series[^1]);
                series.Add(made);
                tab = made;
                fresh = true;
                newTabs++;
            }
            var before = Stacks(stash, tab);
            var changed = new List<InventoryItem>();
            var gone = new List<uint>();
            bool failed = false;
            // One fill per amount still owed: the first tab gives every type count more.
            foreach (var group in owed.GroupBy(o => o.Value).ToList())
            {
                var types = group.Select(o => o.Key).ToHashSet();
                Item? Create(uint hash) => types.Contains(hash) && catalog.ByHash(hash) is { Supported: true } type ? ItemCatalog.Create(type) : null;
                var slots = stash.FillSlots(tab, group.Key, Create, ShapeOf, out string why);
                if (slots is null) { used.Add($"\"{stash.NameOf(tab)}\": {why}"); failed = true; break; }
                changed.AddRange(slots.Changed);
                changed.AddRange(slots.Added);
                gone.AddRange(slots.Changed.Select(c => c.Id));
                if (i == 0) full += slots.Full;
            }
            var after = Stacks(stash, tab);
            int placed = 0;
            foreach (uint type in owed.Keys.ToList())
            {
                int got = Math.Max(0, after.GetValueOrDefault(type) - before.GetValueOrDefault(type));
                placed += got;
                if (owed[type] > got) owed[type] -= got; else owed.Remove(type);
            }
            // A tab added just now is not the client's yet: it shows its items after a relog.
            if (changed.Count > 0 && !fresh)
                await SendTabChange(player, stash, tab, gone, changed, $"0x00bf stash tab {tab}: /item_all {count}, {changed.Count} slot(s)");
            if (placed > 0) used.Add($"\"{stash.NameOf(tab)}\" +{placed}");
            // A new tab that takes nothing: stop rather than add more.
            if (failed || (fresh && placed == 0)) break;
        }
        if (wanted is null)
            return $"{label}: filled {(used.Count > 0 ? string.Join(", ", used) : "nothing")}"
                + (full > 0 ? $", {full} slot(s) already full" : "") + (cannot > 0 ? $", {cannot} type(s) the server can't create" : "") + ".";
        long left = owed.Values.Sum(v => (long)v);
        return $"{label}: {count} more of each item type ({(used.Count > 0 ? string.Join(", ", used) : "nothing placed")})"
            + (newTabs > 0 ? $", {newTabs} tab(s) added next to it (relog to see them)" : "")
            + (cannot > 0 ? $", {cannot} type(s) the server can't create" : "")
            + (left > 0 ? $", {left} item(s) found no room (at most {MaxNewTabsPerType} new tabs a run)" : "") + ".";
    }

    // One tab of the type added to the personal stash in one save, as GM Commands' /stash_add, and given exactly this name
    // (the stash numbers the name it adds a tab with: "Gem 1"): its index, or why not. With extra, a further tab of a type
    // the stash already has.
    static (int Tab, string? Refused) AddTab(Player player, AccountStash stash, byte type, string name, byte r, byte g, byte b, bool extra = false) => Saves.Atomically(() =>
    {
        if (!extra && TabOf(stash, type) is int had) return (had, (string?)null);
        if (stash.VisibleCount + 1 > TabCap) return (-1, $"not added: the stash has {stash.VisibleCount} visible tabs, at most {TabCap}.");
        var rules = ItemsFor(player).Stash;
        int pages = type switch
        {
            StashRules.Unique => rules.Uniques.Categories.Count,
            StashRules.Map => (rules.MapBases.Count + 2 * AccountStash.SpecialGroups) * AccountStash.MapPages + rules.LegendaryMaps.Count,
            _ => 0,
        };
        if (type is StashRules.Unique or StashRules.Map && pages == 0) return (-1, $"not added: missing layout for the {name} tab.");
        if (stash.InventoryOf(stash.Count) + 1 + pages > AccountStash.GuildFirstInventoryId) return (-1, "not added: not enough inventory IDs.");
        var added = stash.AddTabs(type, 1, name, r, g, b);
        if (added.Count == 0) return (-1, "not added: the stash refused a new tab.");
        stash.Rename(added[0], name);
        if (type == StashRules.Map) stash.EnsureMapChildren();
        return (added[0], (string?)null);
    });

    // The most Gem tabs /item_all uses: a Gem tab is the client's 250 x 2 grid (StashType GemStash), 500 gems, and there
    // are over a thousand gem variants.
    const int MaxGemTabs = 4;

    static string GemKey(Item item) => $"{item.TypeHash:x8}:{item.GemVariant}";

    // One of every creatable gem variant (transfigured and Vaal too), red, green, blue then white, actives first, across
    // the Gem tabs: the first tab, then "Gem 2", "Gem 3"..., added when the ones there are full. A gem already in any Gem
    // tab is not added again.
    static async Task<string> FillGems(Player player, AccountStash stash, string label)
    {
        var catalog = ItemsFor(player);
        var all = new[] { 1, 2, 3, 4 }.SelectMany(colour => new[] { false, true }.SelectMany(support => catalog.FullShopGems(colour, support)))
            .Select(gem => ItemCatalog.Create(gem.Type) with { GemVariant = gem.Variant.Index })
            .Where(item => ShapeOf(item) is not null).ToList();
        List<int> GemTabs() => SeriesOf(stash, StashRules.Gem);
        var have = GemTabs().SelectMany(t => stash.Inventory(t).Items).Select(i => GemKey(i.Item)).ToHashSet();
        int present = all.Count(item => have.Contains(GemKey(item)));
        var remaining = all.Where(item => !have.Contains(GemKey(item))).DistinctBy(GemKey).ToList();

        int added = 0, newTabs = 0;
        var used = new List<string>();
        foreach (int tab in GemTabs().Concat(Enumerable.Repeat(-1, MaxGemTabs)))
        {
            if (remaining.Count == 0) break;
            int target = tab;
            bool fresh = false;
            if (target < 0)
            {
                if (GemTabs().Count >= MaxGemTabs) break;
                var series = SeriesOf(stash, StashRules.Gem);
                string name = $"Gem {series.Count + 1}";
                var (made, refused) = AddTab(player, stash, StashRules.Gem, name, 0x28, 0xa0, 0x78, extra: true);
                if (refused is not null) { used.Add($"\"{name}\" {refused}"); break; }
                PlaceAfter(stash, made, series[^1]);
                target = made;
                fresh = true;
                newTabs++;
            }
            var cells = stash.FillCells(target, remaining, GemKey, ShapeOf, out string why);
            if (cells is null) { used.Add($"\"{stash.NameOf(target)}\": {why}"); break; }
            if (cells.Added.Count == 0) { if (fresh) break; continue; }
            // A tab added just now is not the client's yet: it shows its gems after a relog.
            if (!fresh) await SendTabChange(player, stash, target, [], cells.Added, $"0x00bf stash tab {target}: /item_all, {cells.Added.Count} gem(s)");
            var placed = cells.Added.Select(i => GemKey(i.Item)).ToHashSet();
            remaining.RemoveAll(item => placed.Contains(GemKey(item)));
            added += cells.Added.Count;
            used.Add($"\"{stash.NameOf(target)}\" {cells.Added.Count}");
        }
        return $"{label}: {added} gem(s) added" + (used.Count > 0 ? $" ({string.Join(", ", used)})" : "")
            + (present > 0 ? $", {present} already there" : "") + (newTabs > 0 ? $", {newTabs} Gem tab(s) added (relog to see them)" : "")
            + (remaining.Count > 0 ? $", {remaining.Count} found no room" : "") + ".";
    }

    // Of every map base the Map tab has pages for (StashRules.MapBases: the 16 tier bases and the special maps), normal maps
    // on the base's own pages (the page the game puts a map dropped on the tab into, AccountStash.MapDestination): without a
    // count until all six pages are full, with one until the tab holds count of it. Placed as Ctrl + click does
    // (AddStacked: FillCells refuses Map pages, as the Map tab type itself shows nothing at grid cells); a map does not
    // stack, so one call with a quantity puts one map in each free cell of the page. The pages are hidden children of the
    // tab: the client shows them after a relog.
    static string FillMaps(Player player, AccountStash stash, int tab, string label, int? wanted)
    {
        var catalog = ItemsFor(player);
        stash.EnsureMapChildren();
        var have = stash.MapChildren(tab).SelectMany(page => stash.Inventory(page).Items)
            .GroupBy(i => i.Item.TypeHash).ToDictionary(g => g.Key, g => g.Count());
        int added = 0, bases = 0, present = 0, unknown = 0, short_ = 0;
        string? firstWhy = null;
        foreach (uint hash in catalog.Stash.MapBases)
        {
            int need = wanted is int n ? n - have.GetValueOrDefault(hash) : int.MaxValue;
            if (need <= 0) { present++; continue; }
            if (catalog.ByHash(hash) is not { Supported: true } type) { unknown++; continue; }
            int before = added;
            // At most one round per page, and one more to find them all full.
            for (int round = 0; need > 0 && round <= AccountStash.MapPages; round++)
            {
                var item = ItemCatalog.Create(type);
                int page = stash.MapDestination(tab, item, ShapeOf);
                if (page == tab) { firstWhy ??= $"{type.Name}: no page of its own"; break; }
                var put = stash.AddStacked(page, item with { StackSize = (ushort)Math.Min(need, ushort.MaxValue) }, ShapeOf, out string why);
                if (put is not { Added.Count: > 0 })
                {
                    if (put is null) firstWhy ??= $"{type.Name}: {why}";
                    break;
                }
                added += put.Added.Count;
                if (need != int.MaxValue) need -= put.Added.Count;
            }
            if (added > before) bases++;
            else if (added == before && have.GetValueOrDefault(hash) > 0 && wanted is null) present++;
            if (wanted is not null && need > 0) short_++;
        }
        if (firstWhy is not null) Console.WriteLine($"[gm-commands-plus] /item_all map: {firstWhy}");
        string goal = wanted is int c ? $"{c} of each base" : "every page full";
        return $"{label} ({goal}): {added} map(s) added over {bases} base(s)" + (present > 0 ? $", {present} base(s) already done" : "")
            + (unknown > 0 ? $", {unknown} base(s) the server can't create" : "")
            + (short_ > 0 ? $", {short_} base(s) ran out of room" : "") + (firstWhy is not null ? $" ({firstWhy})" : "")
            + ". Unique, conqueror and guardian maps are not included.";
    }

    static async Task<string> FillTab(Player player, AccountStash stash, int tab, TabSpec t, int? count)
    {
        string label = $"\"{stash.NameOf(tab)}\" ({stash.TypeOf(tab)})";
        var catalog = ItemsFor(player);
        switch (t.Fill)
        {
            case Fill.Flasks:
            {
                var flasks = stash.FillFlasks(tab, catalog, ShapeOf, out string why);
                if (flasks is null) return $"{label}: {why}";
                if (flasks.Added.Count > 0)
                    await SendTabChange(player, stash, tab, [], flasks.Added, $"0x00bf stash tab {tab}: /item_all, {flasks.Added.Count} flask(s)");
                return $"{label}: {flasks.Added.Count} flask(s) added, {flasks.Full} already there, {flasks.Skipped} unavailable.";
            }
            case Fill.Gems:
                return await FillGems(player, stash, label);
            case Fill.Maps:
                return FillMaps(player, stash, tab, label, count);
            case Fill.Uniques:
            {
                if (stash.UniqueChildren(tab).Count == 0) return $"{label}: no Unique pages loaded; restart LocalExile, then run /item_all again.";
                var collection = stash.FillUniques(tab, UniquesFor(player), ShapeOf);
                await RefreshUniqueCollection(player, stash, tab);
                if (collection.Skipped.Count > 0) Console.WriteLine($"[gm-commands-plus] /item_all unique unavailable: {string.Join(", ", collection.Skipped)}");
                return $"{label}: {collection.Added} unique(s) added, {collection.Present} already there, {collection.Skipped.Count} unavailable"
                    + (collection.Skipped.Count > 0 ? " (Sanctum relics and the like)" : "") + ".";
            }
            default:
                return await FillSlotSeries(player, stash, tab, t, count);
        }
    }
}
