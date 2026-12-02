using System.Net.Sockets;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.Trade;

namespace LocalExile.Mods.GmWeb;

/// <summary>
/// The /trade/* endpoints: the page's state (listings and chaos balance), the bag it consigns from, the bases and
/// affix pools behind a custom order, and the seeded bargain bin. Every request settles due sales first, and every
/// player change goes through the frames gate with the world's commit-callback payment, so a refused buy or a full
/// bag changes nothing.
/// </summary>
static class TradeApi
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    static readonly Dictionary<string, string> ClassCn = new()
    {
        ["Ring"] = "戒指", ["Amulet"] = "项链", ["Belt"] = "腰带", ["Jewel"] = "珠宝",
        ["Helmet"] = "头盔", ["Body Armour"] = "胸甲", ["Gloves"] = "手套", ["Boots"] = "鞋子",
        ["Shield"] = "盾牌", ["Quiver"] = "箭袋", ["Wand"] = "法杖", ["Staff"] = "长杖",
        ["Bow"] = "弓", ["Dagger"] = "匕首", ["Claw"] = "爪", ["Sceptre"] = "权杖",
        ["One Hand Sword"] = "单手剑", ["Thrusting One Hand Sword"] = "细剑",
        ["One Hand Axe"] = "单手斧", ["One Hand Mace"] = "单手锤",
        ["Two Hand Sword"] = "双手剑", ["Two Hand Axe"] = "双手斧", ["Two Hand Mace"] = "双手锤",
        ["Fishing Rod"] = "鱼竿", ["Abyss Jewel"] = "深渊珠宝",
        ["Rune Dagger"] = "符文匕首", ["Warstaff"] = "战长杖",
        ["LifeFlask"] = "生命药剂", ["ManaFlask"] = "魔力药剂", ["HybridFlask"] = "复合药剂",
        ["UtilityFlask"] = "万灵药剂", ["MapKey"] = "地图钥匙", ["DeepwaterChart"] = "深海图",
    };

    sealed class TradeError(int status, string message) : Exception(message)
    {
        public int Status { get; } = status;
    }

    sealed record StatRange(int Min, int Max);
    sealed record ModView(string Id, string En, string Cn, string Line, int Tier, int Tiers, string Kind);
    sealed record ItemView(string Cn, string BaseId, string BaseName, string Class, int ItemLevel, string Rarity,
        string Name, string Sockets, int Stack, byte W, byte H, List<ModView> Mods, bool Synth = false,
        bool Corrupted = false, int Quality = 0);
    sealed record CurrencyInfo(string Id, string Cn, string En, double Rate, int Balance);
    sealed record ListingView(int Id, string State, int Price, string CurrencyCn, double Rate, int Suggest,
        bool Never, long SecondsLeft, ItemView? Item);
    sealed record StateView(bool Online, string Character, int Chaos, List<CurrencyInfo> Currencies,
        List<ListingView> Listings);
    sealed record BagView(uint ItemId, byte X, byte Y, int Price, bool Sellable, ItemView Item);
    sealed record ClassInfo(string En, string Cn, int Bases);
    sealed record LineInfo(string Line, string Kind, int Stats, string En, string Cn, List<StatRange> Ranges);
    sealed record MarketFilterReq(string Line, List<int>? Mins, bool Text = false, bool Corrupted = false);
    record MarketReq(string? Class, string? Q, int ItemLevel, List<MarketFilterReq>? Filters, string? Rarity = null,
        bool Synthesised = false, string? Base = null, int Quality = 0);
    sealed record MarketBuyReq(string? Class, string? Q, int ItemLevel, List<MarketFilterReq>? Filters, string? Rarity,
        bool Synthesised, string? Base, int Quality, int Seed, int Index)
        : MarketReq(Class, Q, ItemLevel, Filters, Rarity, Synthesised, Base, Quality);
    sealed record MarketRow(int Index, int Price, ItemView Item);
    sealed record MarketView(int Seed, int Total, string? Note, List<MarketRow> Items);
    sealed record BargainView(int Index, int Price, ItemView Item);
    sealed record BatchView(int Seed, List<BargainView> Items);

    sealed record SellReq(uint ItemId, int Price, string? Currency);
    sealed record CancelReq(int Id);
    sealed record BargainBuyReq(int Seed, int Index);

    internal static async Task Handle(NetworkStream stream, string method, string pathWithQuery, byte[] body)
    {
        string path = pathWithQuery.Split('?')[0];
        var query = Query(pathWithQuery);
        try
        {
            var player = GmWebMod.OnlinePlayer();
            if (player is null) { await WriteJson(stream, 503, new { online = false, error = "游戏里没有人" }); return; }
            var catalog = ItemsFor(player);
            var rolls = RollsFor(player);
            uint chaos = catalog.Find(ExchangeRates.Chaos)?.Hash ?? 0;
            if (chaos == 0) { await WriteJson(stream, 500, new { error = "找不到混沌石（CurrencyRerollRare）" }); return; }
            await TradeState.SettleDue(player, WorldOf(player), catalog, rolls, chaos,
                (type, words) => words.Count > 0 ? $"{TradeGen.Cn(type.Name)}「{rolls.NameOf(words)}」" : TradeGen.Cn(type.Name));

            string Describe(Item item) => catalog.ByHash(item.TypeHash) is { } t
                ? item.NameWords.Count > 0 ? $"{TradeGen.Cn(t.Name)}「{rolls.NameOf(item.NameWords)}」" : TradeGen.Cn(t.Name)
                : "未知物品";

            ItemView View(Item item)
            {
                var type = catalog.ByHash(item.TypeHash);
                // The synth implicit and special affix lines ride along, so those mods get their tier chips too.
                List<(string Key, int Generation, List<ModCatalog.Mod> Tiers)> lines =
                    type is null ? [] : [.. TradeGen.PoolLines(rolls, type, item.ItemLevel),
                        .. TradeGen.SynthLines(catalog, item.ItemLevel),
                        .. TradeGen.SpecialLinesFor(catalog, type, item.ItemLevel)
                            .Select(l => (l.Key, l.Generation, l.Tiers))];
                var mods = item.Mods.Select(m =>
                {
                    var mod = catalog.Mods.ByHash(m.Hash);
                    var (tier, tiers) = mod is null ? (0, 0) : TradeGen.TierOf(lines, mod);
                    var (en, cn) = mod is null ? (m.Hash.ToString(), m.Hash.ToString())
                        : TradeGen.FormatMod(mod, m.Values);
                    return new ModView(mod?.Id ?? m.Hash.ToString(), en, cn,
                        mod is null ? "" : TradeGen.LineOf(mod.Id), tier, tiers, KindOf(mod, m.Section));
                }).ToList();
                return new ItemView(type is null ? "?" : TradeGen.Cn(type.Name), type?.Id ?? "", type?.Name ?? "", type?.Class ?? "",
                    item.ItemLevel, item.Rarity.ToString(),
                    item.NameWords.Count > 0 ? rolls.NameOf(item.NameWords) : "",
                    SocketLayout.Describe(item), item.StackSize,
                    type?.Width ?? (byte)1, type?.Height ?? (byte)1, mods, item.Synthesised, item.Corrupted,
                    item.Quality);
            }

            object StateOf()
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var items = ItemsOf(player);
                var stash = StashOf(player);
                var currencies = new List<CurrencyInfo>();
                int balance = 0;
                foreach (var (id, _) in TradeGen.PricedIn)
                {
                    var type = catalog.Find(id);
                    if (type is null) continue;
                    int have = items.Count(PlayerInventories.MainInventory, type.Hash) + stash.CountOf(type.Hash);
                    if (id == ExchangeRates.Chaos) balance = have;
                    currencies.Add(new CurrencyInfo(id, TradeGen.Cn(type.Name), type.Name, TradeGen.RateOf(id), have));
                }
                var listings = new List<ListingView>();
                foreach (var l in TradeState.List())
                {
                    ItemView? view = null;
                    if (l.Item is not null)
                        try { view = View(TradeState.FromDto(l.Item, catalog, Random.Shared)); }
                        catch (InvalidOperationException) { }
                    string curId = string.IsNullOrEmpty(l.Currency) ? ExchangeRates.Chaos : l.Currency;
                    var curType = catalog.Find(curId);
                    listings.Add(new ListingView(l.Id, l.State, l.Price,
                        curType is null ? "?" : TradeGen.Cn(curType.Name), TradeGen.RateOf(curId), l.Suggest,
                        l.SettleAt == long.MaxValue, l.SettleAt == long.MaxValue ? 0 : Math.Max(0, l.SettleAt - now),
                        view));
                }
                return new StateView(true, player.Character.Name ?? "", balance, currencies, listings);
            }

            object BagOf()
            {
                var result = new List<BagView>();
                foreach (var inv in ItemsOf(player).Items(PlayerInventories.MainInventory))
                {
                    bool sellable = ShapeOf(inv.Item) is { MaxStack: 1 }
                        && catalog.ByHash(inv.Item.TypeHash) is { Supported: true }
                        && !inv.Item.Sockets.Any(s => s.Gem is not null);
                    result.Add(new BagView(inv.Id, inv.X, inv.Y,
                        sellable ? TradeGen.SuggestPrice(inv.Item, catalog, rolls) : 0, sellable, View(inv.Item)));
                }
                return new { items = result };
            }

            async Task<(int, object)> DoSell(SellReq req)
            {
                if (req.Price is < 1 or > 9999) throw new TradeError(400, "价格要在 1 到 9999 之间");
                if (TradeState.Count() >= 40) throw new TradeError(400, "挂单太多了（最多同时 40 条）");
                string curId = req.Currency ?? ExchangeRates.Chaos;
                if (TradeGen.PricedIn.All(c => c.Id != curId))
                    throw new TradeError(400, "目前只能用混沌石或神聖石定价");
                string curCn = TradeGen.Cn(catalog.Find(curId)?.Name ?? curId);
                string? error = null;
                long delay = 0;
                var items = ItemsOf(player);
                await player.Frames.Run(async () =>
                {
                    var inv = items.Items(PlayerInventories.MainInventory).FirstOrDefault(i => i.Id == req.ItemId);
                    if (inv is null) { error = "背包里没有这件东西"; return; }
                    if (ShapeOf(inv.Item) is not { MaxStack: 1 } || catalog.ByHash(inv.Item.TypeHash) is not { Supported: true })
                    { error = "这件东西不能挂单"; return; }
                    if (inv.Item.Sockets.Any(s => s.Gem is not null)) { error = "先取下上面的宝石再挂单"; return; }
                    int suggest = TradeGen.SuggestPrice(inv.Item, catalog, rolls);
                    // The asking price and the suggestion compared in chaos, then the buyer's patience from it.
                    delay = TradeGen.BuyerDelay(req.Price * TradeGen.RateOf(curId) / Math.Max(1, suggest), Random.Shared);
                    // The item leaves the bag before the listing is written: a crash in between loses the item, never
                    // mints a sale of something still in the bag.
                    if (items.Remove(PlayerInventories.MainInventory, req.ItemId) is null)
                    { error = "这件东西现在拿不走（正在出售？）"; return; }
                    await Send(player, InstanceItems.InventoryChange(
                        PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                        items.NextRevision(PlayerInventories.MainInventory), [req.ItemId], []),
                        "0x00bf inventory 1: trade sell");
                    var listing = TradeState.Add(req.Price, curId, suggest,
                        delay == long.MaxValue ? long.MaxValue : DateTimeOffset.UtcNow.ToUnixTimeSeconds() + delay,
                        player.Character.Name ?? "", TradeState.ToDto(inv.Item, catalog));
                    await Send(player, InstanceChat.ChatLine(
                        $"[交易行] 挂单成功：{Describe(inv.Item)}，要价 {req.Price} {curCn}"), $"0x0017 trade list #{listing.Id}");
                });
                if (error is not null) throw new TradeError(400, error);
                return (200, new { ok = true, hint = TradeGen.DelayHint(delay) });
            }

            /// <summary>Takes a listing back: the state flips to returned and is saved before the item returns to
            /// the bag, so a crash can only leave a returned listing to clean up, never a second copy of the item.</summary>
            async Task<(int, object)> DoCancel(CancelReq req)
            {
                var listing = TradeState.List().FirstOrDefault(l => l.Id == req.Id)
                    ?? throw new TradeError(404, "没有这条挂单");
                if (listing.State == "sold") throw new TradeError(400, "这条挂单正在入账，取消不了");
                if (listing.State == "returned") { TradeState.Remove(req.Id); return (200, new { ok = true }); }
                if (listing.Item is null || catalog.Find(listing.Item.Base) is not { } type)
                {
                    TradeState.Remove(req.Id);
                    return (200, new { ok = true, hint = "挂单里的物品数据已经失效，直接清掉了" });
                }
                string? error = null;
                var items = ItemsOf(player);
                await player.Frames.Run(async () =>
                {
                    TradeState.MarkReturned(req.Id);
                    var restored = TradeState.FromDto(listing.Item!, catalog, Random.Shared);
                    var cell = items.FreeCell(PlayerInventories.MainInventory, type.Width, type.Height, ShapeOf);
                    if (cell is null) { error = "背包满了，放不回来（清点后再试）"; return; }
                    var put = items.Put(PlayerInventories.MainInventory,
                        new InventoryItem(items.NewItemId(), cell.Value.X, cell.Value.Y, restored));
                    await Send(player, InstanceItems.InventoryChange(
                        PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                        items.NextRevision(PlayerInventories.MainInventory), [], [put]),
                        "0x00bf inventory 1: trade cancel");
                    await Send(player, InstanceChat.ChatLine($"[交易行] 已取消挂单，{Describe(restored)} 回到背包"),
                        $"0x0017 trade cancel #{req.Id}");
                });
                if (error is not null) throw new TradeError(400, error);
                TradeState.Remove(req.Id);
                return (200, new { ok = true });
            }

            // ---------- 市场搜索：官方交易网风格 ----------

            object ClassesOf()
            {
                var classes = TradeGen.BargainBases(catalog).GroupBy(t => t.Class)
                    .Select(g => new ClassInfo(g.Key, ClassCn.GetValueOrDefault(g.Key, g.Key), g.Count()))
                    .OrderBy(c => c.Cn, StringComparer.Ordinal);
                return new { classes };
            }

            /// <summary>The class's affix lines for the filter rows: a representative (top tier) text both ways and
            /// the stat ranges the minimums are typed against.</summary>
            object LinesOf(string cls, string levelText)
            {
                var bases = TradeGen.BargainBases(catalog).Where(t => t.Class == cls).ToList();
                if (bases.Count == 0) throw new TradeError(404, $"没有 {cls} 这个类别");
                int itemLevel = int.TryParse(levelText, out int level) ? Math.Clamp(level, 1, 100) : 100;
                var byLine = new Dictionary<string, (string Kind, List<ModCatalog.Mod> Tiers)>();
                foreach (var b in bases)
                {
                    foreach (var line in TradeGen.PoolLines(rolls, b, itemLevel))
                        if (!byLine.TryGetValue(line.Key, out var cur) || line.Tiers[^1].Level > cur.Tiers[^1].Level)
                            byLine[line.Key] = (line.Generation == ItemRolls.Prefix ? "前缀" : "后缀", line.Tiers);
                    // The Delve and veiled pools gate by each base's spawn tags, so a line belongs to the class when
                    // any of its bases can carry it.
                    foreach (var line in TradeGen.SpecialLinesFor(catalog, b, itemLevel))
                        if (!byLine.TryGetValue(line.Key, out var cur) || line.Tiers[^1].Level > cur.Tiers[^1].Level)
                            byLine[line.Key] = (TradeGen.SpecialKind(line.Domain), line.Tiers);
                }
                var lines = byLine.OrderBy(k => k.Key, StringComparer.Ordinal).Select(pair =>
                {
                    var (line, (kind, tiers)) = pair;
                    var top = tiers[^1];
                    var (en, cn) = TradeGen.FormatMod(top, top.MaxValues());
                    return new LineInfo(line, kind, top.Stats.Count, en, cn,
                        [.. top.Stats.Select((_, i) => RangeOf(tiers, i))]);
                }).ToList();
                return new { itemLevel, lines };
            }

            /// <summary>The class's bases for the base dropdown, cheapest (lowest drop level) first. Unique mode
            /// only lists the bases that actually carry a unique — Impossible Escape joins from its own catalogue,
            /// so Viridian Jewel is always among them.</summary>
            object BasesOf(string cls, bool unique)
            {
                IEnumerable<ItemCatalog.BaseType> bases = TradeGen.BargainBases(catalog).Where(t => t.Class == cls);
                if (unique)
                {
                    var uniques = UniquesFor(player).All;
                    bases = bases.Where(t => t.Name == "Viridian Jewel" || uniques.Any(d => d.BaseTypeId == t.Id));
                }
                var list = bases.OrderBy(t => t.DropLevel).ThenBy(t => t.Name, StringComparer.Ordinal).ToList();
                if (list.Count == 0) throw new TradeError(404, $"没有 {cls} 这个类别");
                return new { bases = list.Select(t => new { en = t.Name, cn = TradeGen.Cn(t.Name), level = t.DropLevel }) };
            }

            /// <summary>The synthesis implicit lines for the filter rows — the same shape as a class's affix lines,
            /// but from the global synth pool (any class can carry them, so no class parameter).</summary>
            object SynthLinesOf(string levelText)
            {
                int itemLevel = int.TryParse(levelText, out int level) ? Math.Clamp(level, 1, 100) : 100;
                var lines = TradeGen.SynthLines(catalog, itemLevel).Select(line =>
                {
                    var top = line.Tiers[^1];
                    var (en, cn) = TradeGen.FormatMod(top, top.MaxValues());
                    return new LineInfo(line.Key, "忆境", top.Stats.Count, en, cn,
                        [.. top.Stats.Select((_, i) => RangeOf(line.Tiers, i))]);
                }).ToList();
                return new { itemLevel, lines };
            }

            /// <summary>The corrupted implicit lines one base's Vaal corruption pool can stack onto a
            /// repeat-corruption unique (Hands of the High Templar) — the same shape as the synth lines, but from
            /// the base's own GenerationType 5 pool, so the base parameter is required.</summary>
            object CorruptionLinesOf(string? baseName, string? levelText)
            {
                if (string.IsNullOrWhiteSpace(baseName))
                    throw new TradeError(400, "腐化隐式要先选基底（点基底下拉挑一个）");
                var type = TradeGen.BargainBases(catalog).FirstOrDefault(t =>
                    t.Name.Equals(baseName.Trim(), StringComparison.OrdinalIgnoreCase));
                if (type is null) throw new TradeError(404, $"没有 {baseName} 这个基底");
                int itemLevel = int.TryParse(levelText, out int level) ? Math.Clamp(level, 1, 100) : 100;
                var lines = TradeGen.CorruptionLines(rolls, type, itemLevel)
                    .OrderBy(l => l.Key, StringComparer.Ordinal).Select(l =>
                {
                    var tiers = l.Tiers.OrderByDescending(m => m.Level).ToList();
                    var top = tiers[0];
                    var (en, cn) = TradeGen.FormatMod(top, top.MaxValues());
                    return new LineInfo(l.Key, "腐化", top.Stats.Count, en, cn,
                        [.. top.Stats.Select((_, i) => RangeOf(tiers, i))]);
                }).ToList();
                if (lines.Count == 0) throw new TradeError(404, $"{TradeGen.Cn(type.Name)} 没有能腐化出的隐式词缀");
                return new { itemLevel, lines };
            }

            /// <summary>The mod lines a unique search can filter on: every line the class's uniques (optionally of
            /// one base) actually carry, with the range their rolls can reach. A generated unique's random content
            /// has no fixed line — that stays a text condition.</summary>
            object UniqueLinesOf(string cls, string? baseName)
            {
                var definitions = UniquesFor(player).All
                    .Where(d => catalog.Find(d.BaseTypeId) is { Supported: true } type && type.Class == cls
                        && (string.IsNullOrWhiteSpace(baseName)
                            || type.Name.Equals(baseName, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
                if (definitions.Count == 0)
                    throw new TradeError(404, string.IsNullOrWhiteSpace(baseName)
                        ? $"没有 {cls} 这个类别" : $"{TradeGen.Cn(baseName!)} 上没有传奇");
                var lines = TradeGen.UniqueLines(catalog, definitions)
                    .Select(l => new LineInfo(l.Key, l.Kind, l.Stats, l.En, l.Cn,
                        [.. l.Ranges.Select(r => new StatRange(r.Min, r.Max))]))
                    .ToList();
                return new { lines };
            }

            /// <summary>A search after validation: class and name for the base pool, a level floor, and affix lines
            /// with wanted minimums. Filter lines need a class — hunting them over every base at once is too slow.
            /// A unique search only takes the class and the name: a unique's mods are fixed.</summary>
            TradeGen.MarketQuery ParseMarket(MarketReq req)
            {
                var filters = new List<TradeGen.MarketFilter>();
                foreach (var f in (req.Filters ?? []).Where(f => !string.IsNullOrWhiteSpace(f.Line)))
                {
                    if (filters.Any(x => x.Line == f.Line && x.Text == f.Text))
                        throw new TradeError(400, $"词缀线 {f.Line} 加了两次");
                    filters.Add(new TradeGen.MarketFilter(f.Line!, [.. (f.Mins ?? []).Select(m => m)])
                        { Text = f.Text, Corrupted = f.Corrupted });
                }
                bool unique = req.Rarity == "unique";
                // A unique search's conditions come in three kinds: mod lines it actually carries (with optional
                // minimums on the rolls), free text on its rendered modifier lines (a rolled value range, a
                // generated jewel's random keystone or ascendancy notable), and corrupted implicits stacked by
                // repeat Vaal corruption (Hands of the High Templar's five).
                if (unique)
                {
                    if (filters.Count(f => f.Text) > 4) throw new TradeError(400, "传奇最多 4 条词缀文字条件");
                    if (filters.Count(f => f.Corrupted) > 5) throw new TradeError(400, "腐化隐式最多 5 条");
                    if (filters.Any(f => f.Corrupted) && string.IsNullOrWhiteSpace(req.Base))
                        throw new TradeError(400, "腐化隐式筛选要先选基底（点基底下拉挑一个）");
                    if (filters.Count(f => !f.Text && !f.Corrupted) > 6) throw new TradeError(400, "传奇最多 6 条词缀线条件");
                    if (req.Synthesised) throw new TradeError(400, "传奇的基底是固定的，没有忆境版本");
                }
                else
                {
                    // A rare holds a single corrupted implicit — it displaces the base's own, so it neither takes
                    // an affix slot nor rides alongside the synthesis implicits that claim the same section.
                    if (filters.Count(f => f.Corrupted) > 1)
                        throw new TradeError(400, "黄装最多 1 条腐化隐式（能叠 5 条的只有可反复腐化的传奇）");
                    if (filters.Any(f => f.Corrupted))
                    {
                        if (req.Synthesised) throw new TradeError(400, "忆境基底和腐化隐式不能一起筛");
                        if (string.IsNullOrWhiteSpace(req.Q)
                            || TradeGen.BargainBases(catalog).FirstOrDefault(t =>
                                t.Name.Equals(req.Q.Trim(), StringComparison.OrdinalIgnoreCase)) is null)
                            throw new TradeError(400, "腐化隐式筛选要先选具体基底（基底下拉挑一个，不能「不限基底」）");
                    }
                    // Synthesis implicits replace the base's implicit section, so they don't compete with the six
                    // explicit affix slots — the caps are counted separately (a BD ring: 1 synth implicit + 6 explicits).
                    if (filters.Count(f => !f.Implicit && !f.Corrupted) > 6) throw new TradeError(400, "显式词缀最多 6 条");
                    if (filters.Count(f => f.Implicit) > 3)
                        throw new TradeError(400, "忆境隐式最多 3 条");
                    if (filters.Count > 0 && string.IsNullOrWhiteSpace(req.Class))
                        throw new TradeError(400, "带词缀条件时必须先选类别");
                    if (!req.Synthesised && filters.Any(f => f.Implicit))
                        throw new TradeError(400, "忆境词缀要先勾上「忆境基底」");
                }
                // The rare mode picks its base as the Q field, so a corrupted condition takes its base from there.
                string? corruptBase = !unique && filters.Any(f => f.Corrupted) ? req.Q!.Trim() : req.Base?.Trim();
                return new TradeGen.MarketQuery(req.Class, req.Q?.Trim(), Math.Clamp(req.ItemLevel, 1, 100),
                    filters, unique, req.Synthesised, corruptBase, Math.Clamp(req.Quality, 0, 20));
            }

            List<TradeGen.MarketItem> MarketBatchOf(TradeGen.MarketQuery query, int seed) => query.Unique
                ? TradeGen.UniqueBatch(catalog, rolls, UniquesFor(player), query, seed)
                : TradeGen.MarketBatch(catalog, rolls, query, seed);

            object DoSearch(MarketReq req)
            {
                var query = ParseMarket(req);
                int seed = Random.Shared.Next();
                var batch = MarketBatchOf(query, seed);
                Console.WriteLine($"[trade] search {(query.Unique ? "unique " : "")}{query.Class} '{query.Name}'"
                    + (string.IsNullOrWhiteSpace(query.Base) ? "" : $" base='{query.Base}'")
                    + $" lv>={query.ItemLevelMin} synth={query.Synthesised} "
                    + string.Join(", ", query.Filters.Select(f => $"{(f.Text ? "text " : "")}{f.Line}[{string.Join("/", f.Mins)}]"))
                    + $" -> {batch.Count}");
                string? note = null;
                if (batch.Count == 0)
                    note = query.Unique
                        ? "没有匹配的传奇（传奇名字是英文，打名字的一部分，比如 mage）"
                            + (string.IsNullOrWhiteSpace(query.Base) ? "" : $"；基底 {TradeGen.Cn(query.Base)} 上没有叫这个的传奇")
                            + (query.Filters.Any(f => f.Corrupted)
                                ? "；腐化隐式没匹配上（每个传奇只能带 1 条腐化隐式，能同时带多条的只有可反复腐化的传奇如 Hands of the High Templar——多条腐化线在别的传奇上拼不出来，最小值也别超过词缀上限）"
                                : "")
                            + (query.Filters.Any(f => !f.Text && !f.Corrupted)
                                ? "；词缀线条件一件都没匹配上（传奇的词缀列表是固定的，没有哪件传奇同时带这些线或数值到不了最小值——去掉某条线或把最小值降一降）"
                                : "")
                            + (query.Filters.Any(f => f.Text)
                                ? "；词缀文字一件都没匹配上（条件按整行词缀原文包含匹配，试试更短的词，比如核心天赋/升华天赋名）"
                                : "")
                        : FamilyClash(query)
                            ?? SideOverflowNote(query)
                            ?? (filtersOrBases(query) == 0
                                ? "没有符合条件的基底（类别/关键字/物品等级筛得太狠？）"
                                : "没有符合条件的组合（试着把最小值降一降，或把物品等级提上去；词缀条数多时注意一件装备最多 3 前缀 + 3 后缀，全挑前缀线是拼不出来的）");
                return new MarketView(seed, batch.Count, note,
                    [.. batch.Select((m, i) => new MarketRow(i, m.Price, View(m.Item)))]);

                int filtersOrBases(TradeGen.MarketQuery q) => q.Filters.Count;

                /// <summary>Two filter lines of the same mod family can never sit on one item — say so instead of a
                /// generic "no results". Synthesis implicits live in their own section, they don't clash.</summary>
                string? FamilyClash(TradeGen.MarketQuery q)
                {
                    var families = TradeGen.LineFamilies(catalog);
                    var lines = q.Filters.Where(f => !f.Implicit).Select(f => f.Line).ToList();
                    for (int i = 0; i < lines.Count; i++)
                        for (int j = i + 1; j < lines.Count; j++)
                        {
                            var a = families.GetValueOrDefault(lines[i]) ?? [];
                            var b = families.GetValueOrDefault(lines[j]) ?? [];
                            if (a.Count > 0 && a.Overlaps(b))
                                return $"「{CnOf(lines[i])}」和「{CnOf(lines[j])}」是同一家族的词缀，同一件装备上本来就不能共存（像平坦生命和增加生命%、精华点的线和普通池的同词条），换掉其中一条再搜";
                        }
                    return null;
                }

                /// <summary>Four suffix lines on a 3-suffix ring and its kin: the split itself is impossible on
                /// every candidate base, so name the side and its lines — the essence and delve lines count too.</summary>
                string? SideOverflowNote(TradeGen.MarketQuery q)
                {
                    var over = TradeGen.UnSplittable(catalog, rolls, q);
                    if (over is not { } o) return null;
                    bool pre = o.Prefixes.Count > o.CapPrefix;
                    var lines = pre ? o.Prefixes : o.Suffixes;
                    string side = pre ? "前缀" : "后缀";
                    int cap = pre ? o.CapPrefix : o.CapSuffix;
                    return $"选的{side}线有 {lines.Count} 条（{string.Join("、", lines.Select(CnOf))}），基底最多 {cap} 条{side}"
                        + "——精华/深掘/隐匿线也占普通的前后缀格（只有忆境隐式不占格），去掉一条再搜";
                }
            }

            /// <summary>A line's short Chinese text for notes: any of its mods, formatted at max roll.</summary>
            string CnOf(string line)
            {
                var mod = catalog.Mods.All.FirstOrDefault(m => TradeGen.LineOf(m.Id) == line);
                if (mod is null) return line;
                string cn = TradeGen.FormatMod(mod, mod.MaxValues()).Cn;
                return cn.Length > 24 ? cn[..24] + "…" : cn;
            }

            async Task<(int, object)> DoMarketBuy(MarketBuyReq req)
            {
                var query = ParseMarket(req);
                // The batch is regenerated from the seed, so what is bought is exactly what the page showed.
                var batch = MarketBatchOf(query, req.Seed);
                if (req.Index < 0 || req.Index >= batch.Count)
                    throw new TradeError(400, "这批货里没有这一件（搜索条件变过了？重新搜一下）");
                var pick = batch[req.Index];
                string? error = await BuyItem(pick.Type, pick.Item, pick.Price, $"trade market {req.Seed}#{req.Index}");
                if (error is not null) throw new TradeError(400, error);
                return (200, new { price = pick.Price });
            }

            /// <summary>Pays and delivers an item: everything under the frames gate, the payment and the placement in
            /// one commit, so a failure changes nothing. Null when it went through, the reason when it did not.</summary>
            async Task<string?> BuyItem(ItemCatalog.BaseType type, Item item, int price, string log)
            {
                string? error = null;
                var items = ItemsOf(player);
                await player.Frames.Run(async () =>
                {
                    int have = items.Count(PlayerInventories.MainInventory, chaos) + StashOf(player).CountOf(chaos);
                    if (have < price) { error = $"混沌石不够（要 {price}，背包加仓库只有 {have}）"; return; }
                    InventoryItem? bought = null;
                    bool paid = await WorldOf(player).PayCurrency(chaos, price, 0, () =>
                    {
                        var cell = items.FreeCell(PlayerInventories.MainInventory, type.Width, type.Height, ShapeOf);
                        if (cell is null) return false;
                        bought = items.Put(PlayerInventories.MainInventory,
                            new InventoryItem(items.NewItemId(), cell.Value.X, cell.Value.Y, item));
                        return true;
                    }, log);
                    if (!paid) { error = "支付没有成功（背包满了或混沌石不够）"; return; }
                    await Send(player, InstanceItems.InventoryChange(
                        PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                        items.NextRevision(PlayerInventories.MainInventory), [], [bought!]), $"0x00bf inventory 1: {log}");
                    await Send(player, InstanceChat.ChatLine($"[交易行] 买到 {Describe(item)}，-{price} 混沌石"),
                        $"0x0017 {log}");
                });
                return error;
            }

            object BatchOf(string seedText)
            {
                int seed = int.TryParse(seedText, out int s) ? s : 0;
                var batch = TradeGen.BargainBatch(catalog, rolls, seed);
                return new BatchView(seed,
                    [.. batch.Select((b, i) => new BargainView(i, b.Price, View(b.Item)))]);
            }

            async Task<(int, object)> DoBargainBuy(BargainBuyReq req)
            {
                // The batch is regenerated from the seed, so what is bought is exactly what the page showed.
                var batch = TradeGen.BargainBatch(catalog, rolls, req.Seed);
                if (req.Index < 0 || req.Index >= batch.Count)
                    throw new TradeError(400, "这批货里没有这一件（批次换过了？刷新看看）");
                var pick = batch[req.Index];
                string? error = await BuyItem(pick.Type, pick.Item, pick.Price, $"trade bargain {req.Seed}#{req.Index}");
                if (error is not null) throw new TradeError(400, error);
                return (200, new { price = pick.Price });
            }

            async Task<(int, object)> Route()
            {
                switch ((method, path))
                {
                    case ("GET", "/trade/state"): return (200, StateOf());
                    case ("GET", "/trade/inventory"): return (200, BagOf());
                    case ("POST", "/trade/sell"): return await DoSell(Parse<SellReq>(body));
                    case ("POST", "/trade/cancel"): return await DoCancel(Parse<CancelReq>(body));
                    case ("GET", "/trade/classes"): return (200, ClassesOf());
                    case ("GET", "/trade/bases"): return (200, BasesOf(query.GetValueOrDefault("class") ?? "",
                        query.GetValueOrDefault("unique") == "1"));
                    case ("GET", "/trade/lines"): return (200, LinesOf(query.GetValueOrDefault("class") ?? "",
                        query.GetValueOrDefault("itemLevel") ?? "100"));
                    case ("GET", "/trade/synthlines"): return (200, SynthLinesOf(query.GetValueOrDefault("itemLevel") ?? "100"));
                    case ("GET", "/trade/corruptionlines"): return (200, CorruptionLinesOf(
                        query.GetValueOrDefault("base"), query.GetValueOrDefault("itemLevel") ?? "100"));
                    case ("GET", "/trade/uniquelines"): return (200, UniqueLinesOf(query.GetValueOrDefault("class") ?? "",
                        query.GetValueOrDefault("base")));
                    case ("POST", "/trade/search"): return (200, DoSearch(Parse<MarketReq>(body)));
                    case ("POST", "/trade/search/buy"): return await DoMarketBuy(Parse<MarketBuyReq>(body));
                    case ("GET", "/trade/bargain"): return (200, BatchOf(query.GetValueOrDefault("seed") ?? "0"));
                    case ("POST", "/trade/bargain/buy"): return await DoBargainBuy(Parse<BargainBuyReq>(body));
                    default: throw new TradeError(404, "没有这个接口");
                }
            }
            var (status, payload) = await Route();
            await WriteJson(stream, status, payload);
        }
        catch (TradeError e) { await WriteJson(stream, e.Status, new { error = e.Message }); }
        catch (Exception e) { Console.WriteLine($"[trade] {path}: {e}"); await WriteJson(stream, 500, new { error = e.Message }); }
    }

    static string KindOf(ModCatalog.Mod? mod, ModSection section) => section != ModSection.Explicit
        ? section == ModSection.Implicit
            ? mod?.Id.StartsWith("SynthesisImplicit", StringComparison.Ordinal) == true ? "忆境" : "隐式"
            : section.ToString()
        : mod?.GenerationType switch
        {
            ItemRolls.Prefix => "前缀",
            ItemRolls.Suffix => "后缀",
            _ => "词缀",
        };

    /// <summary>A line's display-terms range as the filter rows ship it: all tiers merged, negate lines positive.</summary>
    static StatRange RangeOf(IReadOnlyList<ModCatalog.Mod> tiers, int index)
    {
        var (min, max) = TradeGen.LineDisplayRange(tiers, index);
        return new StatRange(min, max);
    }

    static T Parse<T>(byte[] body)
    {
        try { return JsonSerializer.Deserialize<T>(body, Json) ?? throw new TradeError(400, "请求体是空的"); }
        catch (JsonException e) { throw new TradeError(400, $"请求体不是合法的 JSON：{e.Message}"); }
    }

    static Dictionary<string, string> Query(string pathWithQuery)
    {
        var query = new Dictionary<string, string>();
        int at = pathWithQuery.IndexOf('?');
        if (at < 0) return query;
        foreach (string pair in pathWithQuery[(at + 1)..].Split('&'))
        {
            int eq = pair.IndexOf('=');
            if (eq <= 0) continue;
            query[Uri.UnescapeDataString(pair[..eq])] = Uri.UnescapeDataString(pair[(eq + 1)..]);
        }
        return query;
    }

    static async Task WriteJson(NetworkStream stream, int status, object payload) =>
        await GmWebMod.Write(stream, status, "application/json; charset=utf-8", JsonSerializer.SerializeToUtf8Bytes(payload, Json));
}
