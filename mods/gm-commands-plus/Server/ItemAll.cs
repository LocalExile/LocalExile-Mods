using GameServer.Core.Protocol.Instance;
using GameServer.Modules.Blight;
using GameServer.Modules.Delirium;
using GameServer.Modules.Breach;
using GameServer.Modules.Ultimatum;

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
    internal static readonly int TabCap =
        int.TryParse(Environment.GetEnvironmentVariable("Game_STASH_TAB_CAP"), out int cap) && cap > 0 ? cap : 40;

    enum Fill { Slots, Flasks, Gems, Uniques, Maps, Breach }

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
        new("breach", StashRules.Breach, "Breach", 0x78, 0x3c, 0xa0, Fill.Breach),
    ];

    // What /item_all map makes: every base at its best (MapRolls) corrupted with eight affixes and each unique map's page full
    // (Default, also what a plain /item_all makes); one of the parts alone (Corrupt, Unique); rare with six affixes; or
    // plain normal maps and the unique maps (Normal).
    enum MapMode { Default, Normal, Unique, Rare, Corrupt }

    internal static readonly string Usage = $"/item_all [{string.Join('|', Tabs.Select(t => t.Word))}] [count] (dev: fill the stash's special tabs " +
        "with every item, or only the one named: each stackable's slot as full as it goes, or with a count (at most " +
        $"{MaxCount}) that many more, spilling into new tabs next to the full one (\"Currency 2\"...); one of each flask, gem variant " +
        "and unique; every page of each map base full of its best corrupted map (or count of each) and each unique map's page full; adds missing tabs first, e.g. /item_all, " +
        "/item_all currency 20000, /item_all map 3). /item_all map unique|rare|corrupt|normal [quantity|rarity|pack|currency|scarab|div] [count]: " +
        "only the unique maps, only the best maps (every page full, or until the tab holds count of each base), or plain normal maps; a best map has the affixes that give the most quantity, pack size, currency, scarabs, maps " +
        "and rarity together, at their top values, 20% quality of that kind (default quantity); rare has six affixes, corrupt eight and a corruption implicit. " +
        "Add clear to empty the Map tab's pages first (the maps there are deleted), e.g. /item_all map corrupt clear";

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
        var mapMode = MapMode.Default;
        int quality = 0;
        bool clear = false;
        foreach (string arg in args)
        {
            if (int.TryParse(arg, out int n) && n >= 1) { count = Math.Min(n, MaxCount); counted = true; }
            else if (only is null && Word(arg) is { } w) only = w;
            else if (mapMode == MapMode.Default && arg.ToLowerInvariant() switch
                     {
                         "unique" or "uniques" => MapMode.Unique,
                         "rare" => MapMode.Rare,
                         "corrupt" or "corrupted" => MapMode.Corrupt,
                         "normal" or "white" or "plain" => MapMode.Normal,
                         _ => MapMode.Default,
                     } is var mode and not MapMode.Default) mapMode = mode;
            else if (MapRolls.QualityOf(arg) is int q) quality = q;
            else if (arg.ToLowerInvariant() is "clear" or "fresh") clear = true;
            else throw new ArgumentException($"unknown \"{arg}\". {Usage}");
        }
        // The map words name the Map tab themselves ("/item_all map rare"; "/item_all unique" stays the Unique tab).
        if (mapMode != MapMode.Default && only is not (null or "map")) throw new ArgumentException($"{mapMode.ToString().ToLowerInvariant()} is for maps. {Usage}");
        if (clear && only is not (null or "map")) throw new ArgumentException($"clear is for maps. {Usage}");
        if (mapMode != MapMode.Default || clear) only = "map";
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
            // A Breach tab's Wombgift pages load when the servers start: /stash_add breach, restart, then /item_all.
            if (tab is null && t.Fill == Fill.Breach) { lines.Add($"{t.Name}: no Breach tab; add one with /stash_add breach, restart LocalExile, then run /item_all again."); continue; }
            if (tab is null)
            {
                var (made, refused) = AddTab(player, stash, t.Type, t.Name, t.R, t.G, t.B);
                if (refused is not null) { lines.Add($"{t.Name}: {refused}"); continue; }
                tab = made;
                // The client's tab list gets the new tab before the fill sends its items (0x00bf) to it.
                await SendTabListAgain(player, InstanceStash.Personal);
                // A Unique tab's pages load when the servers start: it is filled by the next /item_all after a restart.
                if (t.Fill == Fill.Uniques) { lines.Add($"{t.Name}: tab added; restart LocalExile, then run /item_all again to fill it."); restart = true; continue; }
                relog = true;
            }
            try
            {
                if (clear && t.Fill == Fill.Maps) lines.Add($"{t.Name}: {ClearMaps(stash, tab.Value)} map(s) removed first.");
                lines.Add(await FillTab(player, stash, tab.Value, t, counted ? count : null, mapMode, quality));
            }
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

    // Takes the stacks sitting in another item type's slot (the server once gave the Beyond Scarabs of Haemophilia and
    // Corruption one slot): FillSlots then puts each type in its own. Returns their ids, for the client.
    static List<uint> TakeMisplaced(AccountStash stash, int tab, byte tabType, ItemCatalog catalog)
    {
        if (!AccountStash.Types.TryGetValue(tabType, out var size)) return [];
        var slots = catalog.Stash.Slots(tabType);
        var owners = slots.GroupBy(kv => kv.Value).ToDictionary(g => (g.Key % size.Width, g.Key / size.Width), g => g.Select(kv => kv.Key).ToHashSet());
        var gone = new List<uint>();
        foreach (var i in stash.Inventory(tab).Items.ToList())
            if (owners.TryGetValue((i.X, i.Y), out var types) && !types.Contains(i.Item.TypeHash) && stash.Take(tab, i.Id) is not null)
                gone.Add(i.Id);
        return gone;
    }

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
            var changed = new List<InventoryItem>();
            var gone = fresh ? [] : TakeMisplaced(stash, tab, t.Type, catalog);
            var before = Stacks(stash, tab);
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
            if ((changed.Count > 0 || gone.Count > 0) && !fresh)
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
        // The Gem tabs the client has now; one added by this command shows its gems after a relog.
        var known = SeriesOf(stash, StashRules.Gem).ToHashSet();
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
        // Then every Gem tab, up to the most (MaxGemTabs), full: more of each gem variant, spread evenly over the tabs.
        int copies = 0, pointer = 0;
        var kinds = all.DistinctBy(GemKey).ToList();
        foreach (int tab in GemTabs().Concat(Enumerable.Repeat(-1, MaxGemTabs)))
        {
            int target = tab;
            if (target < 0)
            {
                if (GemTabs().Count >= MaxGemTabs) break;
                var series = SeriesOf(stash, StashRules.Gem);
                string name = $"Gem {series.Count + 1}";
                var (made, refused) = AddTab(player, stash, StashRules.Gem, name, 0x28, 0xa0, 0x78, extra: true);
                if (refused is not null) { used.Add($"\"{name}\" {refused}"); break; }
                PlaceAfter(stash, made, series[^1]);
                target = made;
                newTabs++;
            }
            var (placed, next) = await SpreadCopies(player, stash, target, kinds, pointer, fresh: !known.Contains(target));
            copies += placed;
            pointer = next;
        }
        if (copies > 0) used.Add($"{copies} more copies to fill the tabs");
        return $"{label}: {added} gem(s) added" + (used.Count > 0 ? $" ({string.Join(", ", used)})" : "")
            + (present > 0 ? $", {present} already there" : "") + (newTabs > 0 ? $", {newTabs} Gem tab(s) added (relog to see them)" : "")
            + (remaining.Count > 0 ? $", {remaining.Count} found no room" : "") + ".";
    }

    // Fills every free cell of a Flask or Gem tab with copies of kinds, spread evenly: the kinds in turn from pointer (so
    // tabs filled one after another share the copies out between them), in one save. Returns how many went in and where
    // the turn stopped. A tab the client has not got yet (added just now) shows them after a relog.
    static async Task<(int Added, int Pointer)> SpreadCopies(Player player, AccountStash stash, int tab, IReadOnlyList<Item> kinds,
        int pointer, bool fresh)
    {
        if (kinds.Count == 0 || stash.TabType(tab) is not byte type || !AccountStash.Types.TryGetValue(type, out var size)) return (0, pointer);
        // Cells free now; an item taller than one cell (a flask) takes more, so FillCells stops when none is left.
        int used = stash.Inventory(tab).Items.Sum(i => ShapeOf(i.Item) is { } s ? s.Width * s.Height : 1);
        int area = kinds.Sum(k => ShapeOf(k) is { } s ? s.Width * s.Height : 1) / kinds.Count;
        int free = (size.Width * size.Height - used) / Math.Max(1, area);
        if (free <= 0) return (0, pointer);
        var batch = new List<Item>(free);
        for (int i = 0; i < free; i++) batch.Add(kinds[(pointer + i) % kinds.Count] with { });
        // Every copy is new: its own key, so FillCells places each (it skips an item whose key the tab already has).
        var keys = new Dictionary<Item, string>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < batch.Count; i++) keys[batch[i]] = $"copy:{i}";
        var cells = stash.FillCells(tab, batch, item => keys.TryGetValue(item, out string? k) ? k : "there", ShapeOf, out _);
        if (cells is not { Added.Count: > 0 }) return (0, pointer);
        if (!fresh) await SendTabChange(player, stash, tab, [], cells.Added, $"0x00bf stash tab {tab}: /item_all, {cells.Added.Count} copies");
        return (cells.Added.Count, (pointer + cells.Added.Count) % kinds.Count);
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
            + ". Conqueror and guardian maps are not included.";
    }

    // Empties every page of the Map tab (its hidden children): what /item_all map clear does before it fills. Returns how
    // many items went. They are gone for good, as when deleted.
    static int ClearMaps(AccountStash stash, int tab)
    {
        int removed = 0;
        foreach (int page in stash.MapChildren(tab))
            foreach (var item in stash.Inventory(page).Items.ToList())
                if (stash.Take(page, item.Id) is not null) removed++;
        return removed;
    }

    // Puts count copies of a map on its own pages (MapDestination: the base's pages, or a unique map's page), page after
    // page while there is room. Returns how many went in; why says why none did.
    static int PutMaps(AccountStash stash, int tab, Item item, int count, out string? why)
    {
        why = null;
        int put = 0;
        for (int round = 0; put < count && round <= AccountStash.MapPages; round++)
        {
            int page = stash.MapDestination(tab, item, ShapeOf);
            if (page == tab) { why = "no page of its own"; break; }
            var added = stash.AddStacked(page, item with { StackSize = (ushort)Math.Min(count - put, ushort.MaxValue) }, ShapeOf, out string refused);
            if (added is not { Added.Count: > 0 }) { why = added is null ? refused : "its pages are full"; break; }
            put += added.Added.Count;
        }
        return put;
    }

    // Each unique map's page of the Map tab full of it (count of each with a count): the catalogue's unique maps (world.db
    // unique_items, with their own mods; The Beachhead on each of its bases) and the named maps it does not list. A unique map
    // already there counts. The ones the Map tab has no page for (the Replicas, The Beachhead, The Tower of Ordeals, ...)
    // go into the first normal, premium or quad tab with room, one of each (count with one), unless it is there already.
    static async Task<string> FillUniqueMaps(Player player, AccountStash stash, int tab, string label, int? wanted)
    {
        var uniques = UniquesFor(player);
        stash.EnsureMapChildren();
        var have = stash.MapChildren(tab).SelectMany(page => stash.Inventory(page).Items).Where(i => i.Item.Rarity == ItemRarity.Unique)
            .GroupBy(i => (i.Item.TypeHash, i.Item.VisualIdentity)).ToDictionary(g => g.Key, g => g.Count());
        var maps = uniques.CollectionItems(Random.Shared)
            .Where(e => e.Item is { Rarity: ItemRarity.Unique } i && (i.Components.Contains("MapKey") || i.Components.Contains("Map")))
            .Select(e => (e.Name, Item: e.Item! with { Identified = true })).ToList();
        // The grid tabs a page-less unique map can go into, in panel order, and the unique maps already in them.
        var grids = Enumerable.Range(0, stash.Count).Where(t => stash.IsShownTab(t) && stash.TabType(t) is 0 or 1 or 7).ToList();
        foreach (int g in grids)
            foreach (var i in stash.Inventory(g).Items.Where(i => i.Item.Rarity == ItemRarity.Unique))
                have[(i.Item.TypeHash, i.Item.VisualIdentity)] = have.GetValueOrDefault((i.Item.TypeHash, i.Item.VisualIdentity)) + 1;
        int added = 0, present = 0;
        var refused = new List<string>();
        var elsewhere = new Dictionary<int, List<InventoryItem>>();
        foreach (var (name, item) in maps)
        {
            int there = have.GetValueOrDefault((item.TypeHash, item.VisualIdentity));
            // Its page full without a count, or until count with one.
            int need = wanted is int w ? w - there : int.MaxValue;
            if (need <= 0) { present++; continue; }
            int put = PutMaps(stash, tab, item, need, out string? why);
            bool noPage = put == 0 && why == "no page of its own";
            if (noPage)
            {
                // One (or count) in a normal tab: those are not filled.
                need = (wanted ?? 1) - there;
                if (need <= 0) { present++; continue; }
                foreach (int g in grids)
                {
                    var into = stash.AddStacked(g, item with { StackSize = (ushort)Math.Min(need, ushort.MaxValue) }, ShapeOf, out _);
                    if (into is not { Added.Count: > 0 }) continue;
                    put = into.Added.Count;
                    (elsewhere.TryGetValue(g, out var list) ? list : elsewhere[g] = []).AddRange(into.Added);
                    break;
                }
            }
            added += put;
            if (wanted is null && !noPage) { if (put == 0) present++; }
            else if (put < need) refused.Add($"{name} ({(noPage ? "no page of its own and no room in a normal, premium or quad tab" : why)})");
            have[(item.TypeHash, item.VisualIdentity)] = there + put;
        }
        foreach (var (g, list) in elsewhere)
            await SendTabChange(player, stash, g, [], list, $"0x00bf stash tab {g}: /item_all map, {list.Count} unique map(s)");
        if (refused.Count > 0) Console.WriteLine($"[gm-commands-plus] /item_all map unique not placed: {string.Join(", ", refused)}");
        return $"{label}: {added} added" + (elsewhere.Count > 0 ? $" ({elsewhere.Values.Sum(l => l.Count)} without a Map tab page into \"{string.Join("\", \"", elsewhere.Keys.Select(stash.NameOf))}\")" : "")
            + (present > 0 ? $", {present} already there" : "")
            + (refused.Count > 0 ? $", {refused.Count} not placed ({string.Join(", ", refused.Take(4))}{(refused.Count > 4 ? ", ..." : "")})" : "") + ".";
    }

    // Each base at its best (MapRolls.Variants), on its base's pages: rare with six affixes, or corrupted with eight. Without
    // a count every page of each base is filled; with one, until the tab holds count maps of that base (any maps of it
    // count). The maps of a base share out up to MapVariants sets of affixes, each within a little of the best rewards.
    const int MapVariants = 12, MapBatch = 12;

    static string FillBestMaps(Player player, AccountStash stash, int tab, string label, int? wanted, bool corrupt, int quality)
    {
        var catalog = ItemsFor(player);
        stash.EnsureMapChildren();
        // Counted by kind of page: a base, or a conqueror's or elder guardian's map (a tier-16 map with its implicit).
        (int, uint) Key(Item item) => stash.MapIdentity(item) is var (group, id) && group == 0 ? (0, item.TypeHash) : (group, (uint)id);
        var have = stash.MapChildren(tab).SelectMany(page => stash.Inventory(page).Items).Where(i => i.Item.Rarity != ItemRarity.Unique)
            .GroupBy(i => Key(i.Item)).ToDictionary(g => g.Key, g => g.Count());
        var kinds = catalog.Stash.MapBases.Select(hash => (Hash: hash, Guardian: (ModCatalog.Mod?)null)).ToList();
        if (catalog.Find("Metadata/Items/Maps/MapKeyTier16") is { Supported: true } tier16)
            foreach (string id in (string[])["MapConquerorContainsBoss1_", "MapConquerorContainsBoss2", "MapConquerorContainsBoss3_",
                "MapConquerorContainsBoss4", "MapElderContainsBoss1", "MapElderContainsBoss2", "MapElderContainsBoss3", "MapElderContainsBoss4_"])
                if (catalog.Mods.ById(id) is { } guardian) kinds.Add((tier16.Hash, guardian));
        int added = 0, bases = 0, present = 0, sets = 0;
        var refused = new List<string>();
        string? sample = null;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        foreach (var (hash, guardian) in kinds)
        {
            if (catalog.ByHash(hash) is not { Supported: true } type) { refused.Add($"{hash:x8} (the server can't create it)"); continue; }
            var variants = MapRolls.Variants(player, type, corrupt, quality, MapVariants, out string? cannot, guardian);
            if (variants is not [var map, ..]) { refused.Add($"{type.Name} ({cannot})"); continue; }
            sets += variants.Count;
            int count = wanted is int n ? n - have.GetValueOrDefault(Key(map)) : int.MaxValue;
            if (count <= 0) { present++; continue; }
            // A few of each set in turn, until count are in or the pages are full.
            int put = 0;
            string? why = null;
            for (int v = 0; put < count; v = (v + 1) % variants.Count)
            {
                int got = PutMaps(stash, tab, variants[v], Math.Min(MapBatch, count - put), out why);
                put += got;
                if (got == 0) break;
            }
            if (put > 0) { bases++; added += put; }
            // Without a count the pages filling up is the goal, not a shortfall.
            if (wanted is not null && put < count || put == 0 && why != "its pages are full") refused.Add($"{type.Name} ({why})");
            else if (put == 0) present++;
            if (guardian is null && (sample is null || catalog.Stash.MapTier(hash) == 16))
                sample = $"{type.Name}: {MapRolls.Summary(catalog, map)}";
        }
        Console.WriteLine($"[gm-commands-plus] /item_all map: {sets} affix set(s) over {kinds.Count} kind(s), {added} map(s), {clock.ElapsedMilliseconds} ms");
        if (refused.Count > 0) Console.WriteLine($"[gm-commands-plus] /item_all map {(corrupt ? "corrupt" : "rare")} not placed: {string.Join(", ", refused)}");
        return $"{label} ({(corrupt ? "corrupted, 8 affixes" : "rare, 6 affixes")}, 20% {MapRolls.Qualities[quality].Label} quality): "
            + $"{added} map(s) added over {bases} base(s) and guardian(s)" + (present > 0 ? $", {present} already full" : "") + (sample is not null ? $"; {sample}" : "")
            + (refused.Count > 0 ? $"; {refused.Count} short ({string.Join(", ", refused.Take(4))}{(refused.Count > 4 ? ", ..." : "")})" : "") + ".";
    }

    static async Task<string> FillTab(Player player, AccountStash stash, int tab, TabSpec t, int? count, MapMode mapMode = MapMode.Default, int quality = 0)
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
                // Then every free cell: more of each flask and tincture there, spread evenly.
                var kinds = stash.Inventory(tab).Items.OrderBy(i => i.X).ThenBy(i => i.Y).Select(i => i.Item)
                    .DistinctBy(i => i.Rarity == ItemRarity.Unique ? $"u:{i.TypeHash:x8}:{i.VisualIdentity:x4}:{string.Join(",", i.NameWords)}" : $"b:{i.TypeHash:x8}")
                    .ToList();
                var (copies, _) = await SpreadCopies(player, stash, tab, kinds, 0, fresh: false);
                return $"{label}: {flasks.Added.Count} flask(s) added, then {copies} more copies to fill the tab, {flasks.Full} already there, {flasks.Skipped} unavailable.";
            }
            case Fill.Gems:
                return await FillGems(player, stash, label);
            case Fill.Maps:
                return mapMode switch
                {
                    MapMode.Unique => await FillUniqueMaps(player, stash, tab, label, count),
                    MapMode.Rare or MapMode.Corrupt => FillBestMaps(player, stash, tab, label, count, mapMode == MapMode.Corrupt, quality),
                    MapMode.Normal => FillMaps(player, stash, tab, label, count) + " " + await FillUniqueMaps(player, stash, tab, "Unique maps", count),
                    // The unique maps first: the best maps fill every page that is left.
                    _ => await FillUniqueMaps(player, stash, tab, "Unique maps", count) + " " + FillBestMaps(player, stash, tab, label, count, true, quality),
                };
            case Fill.Uniques:
            {
                if (stash.UniqueChildren(tab).Count == 0) return $"{label}: no Unique pages loaded; restart LocalExile, then run /item_all again.";
                var collection = stash.FillUniques(tab, UniquesFor(player), ShapeOf);
                await RefreshUniqueCollection(player, stash, tab);
                if (collection.Skipped.Count > 0) Console.WriteLine($"[gm-commands-plus] /item_all unique unavailable: {string.Join(", ", collection.Skipped)}");
                return $"{label}: {collection.Added} unique(s) added, {collection.Present} already there, {collection.Skipped.Count} unavailable"
                    + (collection.Skipped.Count > 0 ? " (Sanctum relics and the like)" : "") + ".";
            }
            case Fill.Breach:
                return FillWombgifts(player, stash, tab, label, count);
            default:
            {
                string line = await FillSlotSeries(player, stash, tab, t, count);
                // The cells beside the slots: the Blight tab's map row, the Ultimatum tab's trial grid.
                if (t.Type == StashRules.Blight) line += " " + await FillBlightedMaps(player, stash, tab);
                if (t.Type == StashRules.Ultimatum) line += " " + await FillTrials(player, stash, tab);
                if (t.Type == StashRules.Delirium) line += " " + await FillDeliriousMaps(player, stash, tab);
                if (t.Type == StashRules.Fragment) line += " " + await FillEldritch(player, stash, tab);
                if (t.Type == StashRules.Essence) line += " " + await FillSpares(player, stash, tab, "Essence spare cells",
                    "CurrencyEssenceHysteria1", "CurrencyEssenceInsanity1", "CurrencyEssenceHorror1", "CurrencyEssenceDelirium1");
                return line;
            }
        }
    }

    // Puts items into the given free cells of a tab one by one, as a drop does (Place: the tab checks each, e.g. that a map
    // cell takes a Blighted map), and tells the client. Returns how many went in.
    static async Task<int> PlaceInCells(Player player, AccountStash stash, int tab, IEnumerable<(byte X, byte Y)> cells,
        Func<int, Item?> make, string what, IReadOnlyList<uint>? gone = null)
    {
        var placed = new List<InventoryItem>();
        int n = 0;
        foreach (var (x, y) in cells)
        {
            if (make(n++) is not { } item) break;
            if (stash.Place(tab, x, y, new InventoryItem(stash.NewItemId(), x, y, item), ShapeOf, out string why) is { } put)
                placed.Add(put.Placed);
            else { Console.WriteLine($"[gm-commands-plus] /item_all {what} at ({x}, {y}): {why}"); break; }
        }
        if (placed.Count > 0 || gone is { Count: > 0 })
            await SendTabChange(player, stash, tab, gone ?? [], placed, $"0x00bf stash tab {tab}: /item_all, {placed.Count} {what}");
        return placed.Count;
    }

    // Takes the items in these cells of a tab that keep returns false for; returns their ids, for the client.
    static List<uint> TakeUnless(AccountStash stash, int tab, IEnumerable<(byte X, byte Y)> cells, Func<Item, bool> keep)
    {
        var set = cells.Select(c => ((int)c.X, (int)c.Y)).ToHashSet();
        var gone = new List<uint>();
        foreach (var i in stash.Inventory(tab).Items.Where(i => set.Contains((i.X, i.Y)) && !keep(i.Item)).ToList())
            if (stash.Take(tab, i.Id) is not null) gone.Add(i.Id);
        return gone;
    }

    // The cells of a tab type's map row (BlightedMapSlots, DeliriousMapsSlots: 60 cells of row 0).
    static List<(byte X, byte Y)> MapRow(ItemCatalog catalog, byte tabType) =>
        [.. Enumerable.Range(0, 255).Where(x => catalog.Stash.IsMapSlot(tabType, x, 0)).Select(x => ((byte)x, (byte)0))];

    static List<(byte X, byte Y)> FreeOf(AccountStash stash, int tab, IEnumerable<(byte X, byte Y)> cells) =>
        [.. cells.Where(c => !stash.Inventory(tab).Items.Any(i => i.X == c.X && i.Y == c.Y))];

    // The Blight tab's map row (BlightStashTabLayout BlightedMapSlots, 60 cells) full of tier-16 maps, Blight-ravaged and
    // Blighted in turn, as the Blight module makes them; a map of another tier there is replaced.
    static async Task<string> FillBlightedMaps(Player player, AccountStash stash, int tab)
    {
        var catalog = ItemsFor(player);
        if (catalog.Find("Metadata/Items/Maps/MapKeyTier16") is not { Supported: true } type) return "Blighted maps: the server can't make tier-16 maps.";
        var row = MapRow(catalog, StashRules.Blight);
        var gone = TakeUnless(stash, tab, row, i => i.TypeHash == type.Hash);
        var free = FreeOf(stash, tab, row);
        int put = await PlaceInCells(player, stash, tab, free,
            i => BlightChests.MakeBlightedMap(ItemCatalog.Create(type) with { ItemLevel = MapRolls.ItemLevel, Identified = true },
                i % 2 == 0, false, Random.Shared, catalog.Mods), "blighted map(s)", gone);
        return $"Blighted maps (tier 16): {put} added" + (gone.Count > 0 ? $" in place of {gone.Count} of lower tiers" : "")
            + (free.Count == 0 ? " (the map row is full)" : "") + ".";
    }

    // The Delirium tab's map row (DeliriumStashTabLayout DeliriousMapsSlots, 60 cells) full of delirious tier-16 maps: the
    // best corrupted maps (MapRolls.Variants) with five Delirium Orbs of different rewards applied, as the Delirium module
    // applies them (100% delirious).
    static async Task<string> FillDeliriousMaps(Player player, AccountStash stash, int tab)
    {
        var catalog = ItemsFor(player);
        var row = MapRow(catalog, StashRules.Delirium);
        if (row.Count == 0) return "Delirious maps: the server has no Delirium map row (it needs the LocalExile update).";
        var free = FreeOf(stash, tab, row);
        if (free.Count == 0) return "Delirious maps: the map row is full.";
        if (catalog.Find("Metadata/Items/Maps/MapKeyTier16") is not { Supported: true } type) return "Delirious maps: the server can't make tier-16 maps.";
        var orbs = catalog.All.Where(b => b.Supported && DeliriumScarabs.IsDeliriumOrb(catalog, b)).ToList();
        var maps = MapRolls.Variants(player, type, true, 0, MapVariants, out string? why);
        if (maps.Count == 0 || orbs.Count == 0) return $"Delirious maps: none made ({why ?? "no Delirium Orbs"}).";
        Item? Make(int i)
        {
            var map = maps[i % maps.Count] with { Corrupted = false };
            foreach (var orb in orbs.OrderBy(_ => Random.Shared.Next()).Take(5))
                map = DeliriumScarabs.ApplyOrb(map, catalog, orb) ?? map;
            return map with { Corrupted = true };
        }
        int put = await PlaceInCells(player, stash, tab, free, Make, "delirious map(s)");
        return $"Delirious maps (tier 16): {put} added" + (put < free.Count ? $", {free.Count - put} cell(s) left (see the Gateway log)" : "") + ".";
    }

    // A slotted tab's spare cells (EssenceStashTabLayout GenericSlot0-3: they take any item the tab holds) each a full stack
    // of one of these types in turn (Metadata/Items/Currency/ ids), as Ctrl + click puts what its own slot has no room for.
    static async Task<string> FillSpares(Player player, AccountStash stash, int tab, string label, params string[] ids)
    {
        var catalog = ItemsFor(player);
        var types = ids.Select(id => catalog.Find("Metadata/Items/Currency/" + id)).OfType<ItemCatalog.BaseType>().Where(t => t.Supported).ToList();
        var spares = catalog.Stash.OverflowSlots(stash.TabType(tab) ?? 0)
            .Select(x => ((byte)x, (byte)0)).ToList();
        var free = FreeOf(stash, tab, spares);
        if (types.Count == 0 || free.Count == 0) return $"{label}: {(free.Count == 0 ? "full" : "none made")}.";
        int put = await PlaceInCells(player, stash, tab, free, i => ItemCatalog.Create(types[i % types.Count]) with { StackSize = StashRules.SlotStack },
            label.ToLowerInvariant());
        return $"{label}: {put} stack(s) added.";
    }

    // The Fragment tab's Eldritch page (FragmentStashTabLayout PrimordialBosses, 72 cells) half Incandescent Invitations
    // (the Searing Exarch) and half Screaming Invitations (the Eater of Worlds); any other item there is replaced.
    static async Task<string> FillEldritch(Player player, AccountStash stash, int tab)
    {
        var catalog = ItemsFor(player);
        if (catalog.Find("Metadata/Items/MapFragments/Primordial/CurrencyCleansingFireBossKey") is not { Supported: true } exarch
            || catalog.Find("Metadata/Items/MapFragments/Primordial/CurrencyTangleBossKey") is not { Supported: true } eater)
            return "Eldritch invitations: the server can't make them.";
        var cells = catalog.Stash.AreaCells(StashRules.Fragment, exarch.Hash);
        if (cells.Count == 0) return "Eldritch invitations: the server has no Eldritch page (it needs the LocalExile update).";
        int half = cells.Count / 2;
        var want = cells.Select((c, i) => (c, Type: i < half ? exarch : eater)).ToDictionary(p => ((int)p.c.X, (int)p.c.Y), p => p.Type);
        var gone = new List<uint>();
        foreach (var i in stash.Inventory(tab).Items.Where(i => want.TryGetValue((i.X, i.Y), out var w) && i.Item.TypeHash != w.Hash).ToList())
            if (stash.Take(tab, i.Id) is not null) gone.Add(i.Id);
        var free = FreeOf(stash, tab, cells);
        Item Make(ItemCatalog.BaseType t)
        {
            var item = ItemCatalog.Create(t);
            return ShapeOf(item) is { MaxStack: > 1 } s ? item with { StackSize = s.MaxStack } : item;
        }
        int put = await PlaceInCells(player, stash, tab, free, n => Make(want[(free[n].X, free[n].Y)]), "Eldritch invitation(s)", gone);
        return $"Eldritch invitations: {put} added ({half} Incandescent, {cells.Count - half} Screaming in all)"
            + (gone.Count > 0 ? $", {gone.Count} other(s) replaced" : "") + ".";
    }

    // The Ultimatum tab's trial grid (MetamorphosisStashTabLayout ItemisedTrial, 12 x 5) full of Inscribed Ultimatums, as
    // the Ultimatum module makes its rewards, at area level 83.
    static async Task<string> FillTrials(Player player, AccountStash stash, int tab)
    {
        var catalog = ItemsFor(player);
        var free = catalog.Stash.TrialCells(StashRules.Ultimatum)
            .Where(c => !stash.Inventory(tab).Items.Any(i => i.X == c.X && i.Y == c.Y)).ToList();
        int put = await PlaceInCells(player, stash, tab, free, _ => UltimatumModule.CreateInscribedReward(player, 83, Random.Shared),
            "Inscribed Ultimatum(s)");
        return $"Inscribed Ultimatums: {put} added" + (free.Count == 0 ? " (the trial grid is full)" : "")
            + (put < free.Count ? $", {free.Count - put} cell(s) left (see the Gateway log)" : "") + ".";
    }

    // Every page of the Breach tab (its 24 Wombgift pages: six of each kind) full of its Wombgift, as the Breach module makes
    // them, at item level 84; with a count, until the tab holds that many of each. The pages show after a relog.
    static string FillWombgifts(Player player, AccountStash stash, int tab, string label, int? wanted)
    {
        stash.EnsureBreachChildren();
        var lines = new List<string>();
        int added = 0;
        foreach (string id in (string[])[BreachGenesisTree.EquipmentFruitId, BreachGenesisTree.CurrencyFruitId,
            BreachGenesisTree.UniqueItemFruitId, BreachGenesisTree.MiscFruitId])
        {
            if (BreachGenesisTree.CreateWombgift(player, id, 84, Random.Shared) is not { } gift) { lines.Add($"{id.Split('/')[^1]}: the server can't make it"); continue; }
            int there = Enumerable.Range(0, stash.Count).Where(t => stash.TabType(t) == StashRules.Breach && t != tab)
                .SelectMany(t => stash.Inventory(t).Items).Count(i => i.Item.TypeHash == gift.TypeHash);
            int need = wanted is int w ? w - there : int.MaxValue;
            if (need <= 0) continue;
            int put = PutMaps(stash, tab, gift, need, out string? why);
            added += put;
            if (put == 0 && why != "its pages are full") lines.Add($"{ItemsFor(player).ByHash(gift.TypeHash)?.Name}: {why}");
        }
        return $"{label}: {added} Wombgift(s) added" + (lines.Count > 0 ? $" ({string.Join("; ", lines)})" : "") + ". Relog to see them.";
    }
}
