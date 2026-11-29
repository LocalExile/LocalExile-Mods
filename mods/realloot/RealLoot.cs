using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using GameServer.Core.Protocol.Instance;

/// <summary>Loot Rework: rolls a killed monster's ordinary drops the way the real game does (3.29 rules by default, the
/// 3.30 rules as a setting): how many items, each item's rarity first, then the kind of item from the game's drop pool
/// shares, then the item. The server's own ordinary roll is switched off for the kill (its four kinds get weight 0);
/// boss tables, map drops, gold, league rewards and other mods' drops are separate and stay. The items are added in the
/// kill's last step, after passing through every mod's changes, so mods that alter drops treat them as the server's.</summary>
public sealed class LootReworkMod : IMod
{
    sealed record RarityChoices(double Unique = 0.04, double Rare = 1.2, double Magic = 8);
    sealed record PlayerChoices(double QuantityScale = 4.5, double QuantityPower = 0.25, double RarityScale = 3, double RarityPower = 0.3333);
    sealed record MonsterChoices(int MagicQuantity = 600, int RareQuantity = 1400, int UniqueQuantity = 2850,
        int MagicRarity = 200, int RareRarity = 1000, int UniqueRarity = 1000, bool OwnStats = true);
    sealed record CutChoices(double MagicMonsters = 50, double RareMonsters = 80);
    sealed record NewRules(int RareQuantity = 1700, double CurrencyFactor = 2, string[]? RareCurrency = null);
    sealed record CardChoices(bool Enabled = true);
    sealed record ChestChoices(bool Enabled = true, int Rarity = 0, int RichRarity = 700, string RichPattern = "Large|Silver|Golden|Epic",
        int StrongboxRarity = 1000, string GeneralStrongboxes = "StrongBoxes/(Strongbox|Large|Ornate)", bool StrongboxOrbs = true);
    sealed record PartyChoices(double QuantityPerPlayer = 50);
    sealed record StackChoices(bool Enabled = true, string[]? Orbs = null, Dictionary<string, double>? SizeFromLevel = null);
    sealed record RewardChoices(double Chance = 8, Dictionary<string, double>? Kinds = null, int MaxQuality = 30);
    sealed record Choices(bool Enabled = true, string Rules = "3.29", double DropChance = 16, RarityChoices? Rarity = null,
        PlayerChoices? Player = null, MonsterChoices? Monsters = null, CutChoices? NonRarity = null, NewRules? Rules330 = null,
        bool DropPenalty = true, string HeistPattern = "E\\d+$", int HeistBasesOutsideHeist = 0, string[]? NeverBases = null,
        Dictionary<string, double>? Pools = null, Dictionary<string, double>? Currency = null,
        Dictionary<string, double>? QualityCurrency = null, Dictionary<string, double>? WeaponClasses = null,
        CardChoices? Cards = null, ChestChoices? Chests = null, PartyChoices? Party = null, StackChoices? Stacks = null,
        RewardChoices? Rewards = null, MapChoices? Maps = null);

    /// <summary>Map drops (the server decides when a map drops; this decides which). Lower: weights for 0, 1, 2 ... tiers
    /// below the dropped tier. Up: the chance (%) of one tier higher by the monster's rarity, and of two for a unique
    /// (bosses). Then a share become unique maps, Originator-influenced (tier 16) or Nightmare (tier 17) maps.</summary>
    sealed record MapChoices(bool Enabled = true, double[]? Lower = null, double MagicUp = 10, double RareUp = 20, double UniqueUp = 35,
        double UniqueUpTwo = 10, double UniqueMapChance = 1.5, double OriginatorChance = 10, int OriginatorAreaTier = 16,
        double NightmareChance = 0, bool NoNightmareInNightmare = true, double ExtraNormal = 0.5, double ExtraMagic = 1.5,
        double ExtraRare = 5, double ExtraUnique = 50, bool LogMaps = true);

    // The game's drop pool (about 3.19, total 8,000,259) with the 3.28 change: equipment 6% less, that share to currency.
    static readonly Dictionary<string, double> StockPools = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Weapons"] = 2655842, ["BodyArmours"] = 1055581, ["Helmets"] = 528280, ["Shields"] = 469060, ["Boots"] = 410780,
        ["Gloves"] = 353651, ["Rings"] = 117500, ["Belts"] = 117500, ["Quivers"] = 117500, ["Amulets"] = 58280,
        ["ScrollOfWisdom"] = 600000, ["ScrollOfPortal"] = 260000, ["Currency"] = 698650, ["QualityCurrency"] = 141538,
        ["Flasks"] = 210000, ["UtilityFlasks"] = 10000, ["SkillGems"] = 55919, ["SupportGems"] = 19081, ["Jewels"] = 20000,
        ["HeistEquipment"] = 62000,
    };

    // The 2013-14 weight table (Alteration 8,000) with the later patch notes applied as estimates.
    static readonly Dictionary<string, double> StockCurrency = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Orb of Transmutation"] = 30256, ["Orb of Augmentation"] = 15000, ["Orb of Alteration"] = 8000, ["Orb of Chance"] = 8000,
        ["Jeweller's Orb"] = 8000, ["Chromatic Orb"] = 5000, ["Orb of Fusing"] = 5000, ["Orb of Alchemy"] = 4000,
        ["Chaos Orb"] = 2400, ["Orb of Scouring"] = 2000, ["Vaal Orb"] = 1000, ["Orb of Regret"] = 600, ["Orb of Unmaking"] = 600,
        ["Regal Orb"] = 900, ["Exalted Orb"] = 1200, ["Orb of Binding"] = 500, ["Blessed Orb"] = 400, ["Instilling Orb"] = 400,
        ["Enkindling Orb"] = 400, ["Stacked Deck"] = 120, ["Orb of Annulment"] = 60, ["Ancient Orb"] = 60, ["Divine Orb"] = 50,
        ["Sacred Orb"] = 15, ["Fracturing Orb"] = 5, ["Mirror of Kalandra"] = 0.05, ["Hinekora's Lock"] = 0.05,
    };

    static readonly Dictionary<string, double> StockQuality = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Armourer's Scrap"] = 30250, ["Blacksmith's Whetstone"] = 16115, ["Glassblower's Bauble"] = 990, ["Gemcutter's Prism"] = 400,
    };

    static readonly Dictionary<string, double> StockWeapons = new(StringComparer.OrdinalIgnoreCase)
    {
        ["One Hand Sword"] = 2, ["Thrusting One Hand Sword"] = 1.5, ["One Hand Axe"] = 2, ["One Hand Mace"] = 2, ["Sceptre"] = 2,
        ["Dagger"] = 2, ["Rune Dagger"] = 1, ["Claw"] = 2, ["Wand"] = 2, ["Two Hand Sword"] = 2, ["Two Hand Axe"] = 2,
        ["Two Hand Mace"] = 2, ["Staff"] = 2, ["Warstaff"] = 1, ["Bow"] = 3,
    };

    // 3.30: these may only drop on a "rare" rarity roll; every other orb and the quality currency on a "magic" one.
    static readonly string[] StockRareCurrency =
    [
        "Orb of Alchemy", "Chaos Orb", "Divine Orb", "Mirror of Kalandra", "Orb of Fusing", "Orb of Scouring", "Vaal Orb",
        "Orb of Regret", "Orb of Unmaking", "Regal Orb", "Exalted Orb", "Orb of Binding", "Blessed Orb", "Instilling Orb",
        "Enkindling Orb", "Stacked Deck", "Orb of Annulment", "Ancient Orb", "Sacred Orb", "Fracturing Orb", "Hinekora's Lock",
    ];

    // Common orbs wait and drop as one stack: the same number of orbs, in fewer piles (size by monster level).
    static readonly string[] StockStacked =
    [
        "Scroll of Wisdom", "Portal Scroll", "Orb of Transmutation", "Orb of Augmentation", "Orb of Alteration", "Orb of Chance",
        "Jeweller's Orb", "Chromatic Orb", "Armourer's Scrap", "Blacksmith's Whetstone",
    ];
    static readonly Dictionary<string, double> StockStackSizes = new() { ["45"] = 2, ["68"] = 3, ["78"] = 4 };

    // A rare monster's hidden reward modifier: what all its ordinary drops become. The game's chances are not published.
    static readonly Dictionary<string, double> StockRewards = new(StringComparer.OrdinalIgnoreCase)
    {
        ["currency"] = 30, ["cards"] = 8, ["maps"] = 8, ["scarabs"] = 8, ["gems"] = 6, ["jewels"] = 6, ["rings"] = 8,
        ["amulets"] = 6, ["utilityFlasks"] = 5, ["rarityUp"] = 8, ["duplicated"] = 3, ["quality"] = 6,
    };

    static readonly string[] StockNever = ["(Ring|Amulet|Belt)(B|K|R)\\d", "Victor", "BeltAbyss", "Demigods"];

    static readonly Dictionary<string, string[]> PoolClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BodyArmours"] = ["Body Armour"], ["Helmets"] = ["Helmet"], ["Shields"] = ["Shield"], ["Boots"] = ["Boots"],
        ["Gloves"] = ["Gloves"], ["Rings"] = ["Ring"], ["Belts"] = ["Belt"], ["Quivers"] = ["Quiver"], ["Amulets"] = ["Amulet"],
        ["Jewels"] = ["Jewel"], ["Flasks"] = ["LifeFlask", "ManaFlask", "HybridFlask"],
        ["UtilityFlasks"] = ["UtilityFlask", "UtilityFlaskCritical"],
    };

    static readonly HashSet<string> NoRarityPools = new(StringComparer.OrdinalIgnoreCase)
        { "ScrollOfWisdom", "ScrollOfPortal", "Currency", "QualityCurrency", "SkillGems", "SupportGems" };

    enum Roll : byte { Normal, Magic, Rare, Unique }

    /// <summary>One kill's numbers, as /loot why shows them.</summary>
    sealed record Kill(int Level, MonsterRarity Monster, double Expected, double RarityFactor, double Penalty, bool New,
        double PlayerQuantity, double PlayerRarity, int MonsterRarityPct, int AreaRarityPct, double OtherQuantity)
    {
        public CardPool? Cards { get; init; }
        public double CardFactor { get; init; } = 1;
        public int MapTier { get; init; }
        public int Party { get; init; }
        public bool Chest { get; init; }
    }

    /// <summary>The cards an area drops, with their weights on the drop pool's scale.</summary>
    sealed record CardPool(string Area, ItemCatalog.BaseType[] Types, double[] Sums)
    {
        public double Total => Sums.Length > 0 ? Sums[^1] : 0;
    }

    sealed class Tally
    {
        public long Kills, Items;
        /// <summary>True for real kills: common orbs wait here until a stack's worth has dropped.</summary>
        public bool Real;
        public readonly Dictionary<string, int> Waiting = new(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, long> Counts = new(StringComparer.OrdinalIgnoreCase);
        public void Add(string key) { Counts[key] = Counts.GetValueOrDefault(key) + 1; }
    }

    sealed class Bases(ItemCatalog catalog, Regex? heist, Regex[] never)
    {
        readonly ConcurrentDictionary<(string Class, int Level, bool Heist), ItemCatalog.BaseType[]> _lists = new();
        readonly ConcurrentDictionary<(string Name, int Level), ItemCatalog.BaseType?> _named = new();

        public ItemCatalog.BaseType[] Of(string cls, int level, bool heistOnly = false) => _lists.GetOrAdd((cls, level, heistOnly), key =>
            [.. catalog.All.Where(t => t.DropLevel <= key.Level && ItemDrops.Droppable(t)
                && (key.Heist ? ItemDrops.EquipmentClasses.Contains(t.Class) : t.Class == key.Class)
                && IsHeist(t) == key.Heist && !never.Any(n => n.IsMatch(t.Id)))]);

        bool IsHeist(ItemCatalog.BaseType t) => heist is not null && ItemDrops.EquipmentClasses.Contains(t.Class) && heist.IsMatch(t.Id);

        public ItemCatalog.BaseType? Named(string name, int level) => _named.GetOrAdd((name, level), key =>
            catalog.Find(key.Name) is { Supported: true } t && t.DropLevel <= key.Level ? t : null);
    }

    Choices _c = new();
    Action<string> _log = _ => { };
    volatile bool _off;
    (string Name, double Weight, bool NoRarity)[] _pools = [];
    (string Name, double Weight, bool Rare)[] _currency = [], _quality = [];
    (string Class, double Weight)[] _weapons = [];
    Regex? _heist, _richChest, _generalBox;
    Regex[] _never = [];
    Dictionary<string, double> _cardWeights = new(StringComparer.OrdinalIgnoreCase);
    Dictionary<string, string[]> _cardAreas = new(StringComparer.OrdinalIgnoreCase);
    static readonly Lazy<Dictionary<string, string>> AreaNames = new(() =>
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (GameServer.Core.ClientTables.TableOrNull("WorldAreas") is { } table)
            foreach (var row in table)
                if (row.Text("Id") is { Length: > 0 } id && row.Text("Name") is { Length: > 0 } name) names[id] = name;
        return names;
    });
    HashSet<string> _stacked = new(StringComparer.OrdinalIgnoreCase);
    (int Level, int Size)[] _stackSizes = [];
    (string Kind, double Weight)[] _rewards = [];
    readonly ConcurrentDictionary<(object, string, int, int), CardPool?> _cardPools = new();
    const double Hidden = 1e-9;   // the server's own card chance is scaled by this, so other mods' factors on it can be read back
    readonly ConcurrentDictionary<object, Bases> _bases = new();
    readonly ConcurrentDictionary<(object, long, int), (UniqueCatalog.Definition[] Definitions, double[] Sums)> _uniques = new();
    readonly ConcurrentDictionary<string, Tally> _stats = new(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<string, Kill> _last = new(StringComparer.OrdinalIgnoreCase);

    RarityChoices R => _c.Rarity ?? new();
    PlayerChoices P => _c.Player ?? new();
    MonsterChoices M => _c.Monsters ?? new();
    CutChoices Cut => _c.NonRarity ?? new();
    NewRules N => _c.Rules330 ?? new();
    CardChoices Cd => _c.Cards ?? new();
    ChestChoices Ch => _c.Chests ?? new();
    StackChoices St => _c.Stacks ?? new();
    RewardChoices Rw => _c.Rewards ?? new();
    MapChoices Mp => _c.Maps ?? new();
    bool NewRulesOn => _c.Rules.Trim() is "3.30" or "330";

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        _c = mod.Settings<Choices>();
        _log = mod.Log;
        var rare = new HashSet<string>(N.RareCurrency is { Length: > 0 } list ? list : StockRareCurrency, StringComparer.OrdinalIgnoreCase);
        _pools = [.. Filled(_c.Pools, StockPools).Where(p => p.Value > 0 && StockPools.ContainsKey(p.Key))
            .Select(p => (p.Key, p.Value, NoRarityPools.Contains(p.Key)))];
        _currency = [.. Filled(_c.Currency, StockCurrency).Where(p => p.Value > 0).Select(p => (p.Key, p.Value, rare.Contains(p.Key)))];
        _quality = [.. Filled(_c.QualityCurrency, StockQuality).Where(p => p.Value > 0).Select(p => (p.Key, p.Value, rare.Contains(p.Key)))];
        _weapons = [.. Filled(_c.WeaponClasses, StockWeapons).Where(p => p.Value > 0).Select(p => (p.Key, p.Value))];
        _heist = Pattern(_c.HeistPattern);
        _never = [.. (_c.NeverBases ?? StockNever).Select(Pattern).OfType<Regex>()];
        _richChest = Pattern(Ch.RichPattern);
        _generalBox = Pattern(Ch.GeneralStrongboxes);
        _stacked = new(St.Orbs ?? StockStacked, StringComparer.OrdinalIgnoreCase);
        _stackSizes = [.. (St.SizeFromLevel is { Count: > 0 } sizes ? sizes : StockStackSizes)
            .Select(p => (Level: int.TryParse(p.Key, out int from) ? from : 0, Size: (int)Math.Clamp(p.Value, 1, 1000))).OrderBy(p => p.Level)];
        _rewards = [.. Filled(Rw.Kinds, StockRewards).Where(p => p.Value > 0 && StockRewards.ContainsKey(p.Key)).Select(p => (p.Key, p.Value))];
        _cardWeights = LoadCards(Path.Combine(mod.Folder, "cards.json"));
        // Chests and strongboxes go through GameEvents.ChestDrops, looked up by name: a LocalExile without that event
        // (the official releases) still loads this mod, and chests keep the server's own loot there.
        if (typeof(GameEvents).GetField("ChestDrops")?.GetValue(null) is GameEvent<Action<Player, string, string, List<ItemDrops.Drop>>> chests)
            chests.Add(id, OnChest);
        else mod.Log("this LocalExile has no GameEvents.ChestDrops: chests and strongboxes keep the server's loot");
        GameEvents.Drops.Add(id, OnDrops);
        // Every ground item passes here before it appears (kills, Tormented Spirits, chests, strongboxes, other mods):
        // looked up by name, as an older LocalExile does not have it.
        if (typeof(GameEvents).GetField("GroundItemPreparing")?.GetValue(null) is GameEvent<Func<Player, Item, Item>> preparing)
            preparing.Add(id, HeistBasesInHeist);
        else mod.Log("this LocalExile has no GameEvents.GroundItemPreparing: Heist bases can drop anywhere the server drops them");
        GameEvents.Command(id, "loot", "/loot on | off | sim <kills> [normal|magic|rare|unique] [level] | stats | reset | why", Command);
        mod.Log($"{(_c.Enabled ? "on" : "off (setting enabled)")}, rules {(NewRulesOn ? "3.30" : "3.29")}, {_pools.Length} pools, {_currency.Length} orbs, {_cardWeights.Count} card weights");
    }

    /// <summary>Heist's experimented bases (Micro-Distillery Belt, Mechalarm Belt ...) drop only in Heist in the real
    /// game. Outside a Heist one that drops becomes an ordinary base of its kind, with its rarity and modifiers, unless
    /// the setting's chance keeps it. Uniques are left alone.</summary>
    Item HeistBasesInHeist(Player player, Item item)
    {
        try
        {
            if (_c.HeistBasesOutsideHeist >= 100 || _heist is null || item.Rarity == ItemRarity.Unique) return item;
            var catalog = Game.ItemsFor(player);
            if (catalog.ByHash(item.TypeHash) is not { } type || !ItemDrops.EquipmentClasses.Contains(type.Class) || !_heist.IsMatch(type.Id)) return item;
            if ((Program.PlayerOf(player).AreaId ?? "").StartsWith("Heist", StringComparison.OrdinalIgnoreCase)) return item;
            if (_c.HeistBasesOutsideHeist > 0 && Random.Shared.Next(100) < _c.HeistBasesOutsideHeist) return item;
            var bases = _bases.GetOrAdd(catalog.All, _ => new Bases(catalog, _heist, _never));
            var others = bases.Of(type.Class, Math.Max(1, (int)item.ItemLevel));
            if (others.Length == 0) return item;
            var fresh = ItemCatalog.Create(ItemDrops.PickLevelWeighted(others, item.ItemLevel, Random.Shared));
            return item with
            {
                TypeHash = fresh.TypeHash,
                Mods = [.. fresh.Mods.Where(m => m.Section == ModSection.Implicit), .. item.Mods.Where(m => m.Section != ModSection.Implicit)],
            };
        }
        catch (Exception e) { _log($"a Heist base was left as it was: {e.Message}"); return item; }
    }

    static Dictionary<string, double> Filled(Dictionary<string, double>? given, Dictionary<string, double> stock) =>
        given is { Count: > 0 } ? new(given, StringComparer.OrdinalIgnoreCase) : stock;

    Dictionary<string, double> LoadCards(string file)
    {
        var cards = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var root = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!.AsObject();
            foreach (var (name, weight) in root["weights"]!.AsObject())
                if (weight is not null && weight.GetValue<double>() > 0) cards[name] = weight.GetValue<double>();
            var areas = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (var (area, list) in root["areas"]?.AsObject() ?? [])
                if (list is not null) areas[area] = [.. list.AsArray().Select(c => c!.GetValue<string>())];
            _cardAreas = areas;
        }
        catch (Exception e) when (e is IOException or System.Text.Json.JsonException or NullReferenceException or InvalidOperationException or FormatException)
        {
            _log($"cards.json could not be read ({e.Message}): no divination cards from this mod");
        }
        return cards;
    }

    static Regex? Pattern(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        try { return new Regex(text, RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromMilliseconds(50)); }
        catch (ArgumentException) { return null; }
    }

    // ---- the kill ----

    void OnDrops(DropRoll d)
    {
        if (!_c.Enabled || _off) return;
        // The server's ordinary roll picks among these four kinds; with none it rolls nothing. Its map card and scarab
        // extras, boss tables, maps and gold are other code and stay.
        d.Weights.Currency = d.Weights.Gems = d.Weights.Flasks = d.Weights.Equipment = 0;
        bool cards = Cd.Enabled && _cardWeights.Count > 0;
        if (cards) d.Weights.Cards *= Hidden;   // this mod drops the cards; what other mods multiply the chance by is kept
        d.AddTransform(drops =>
        {
            var player = d.Player;
            var monster = Spawned(player, d.Monster.ObjectId);
            var kill = Numbers(player, d.Monster.Level, d.Monster.Rarity, monster, Math.Max(0, d.Quantity), Math.Max(0, d.Rarity));
            if (cards) kill = kill with { CardFactor = Math.Clamp(d.Weights.Cards / Hidden, 0, 1000) };
            string who = player.Character.Name ?? "";
            _last[who] = kill;
            var tally = _stats.GetOrAdd(who, _ => new Tally { Real = true });
            List<ItemDrops.Drop> mine;
            lock (tally) mine = RollKill(player, kill, Random.Shared, tally);
            if (mine.Count > 0) drops.AddRange(d.Changed(mine, Random.Shared));
            if (ExtraMap(player, d.Monster.Rarity, d.Monster.Level, Random.Shared) is { } extra)
                drops.AddRange(d.Changed([extra], Random.Shared));
            for (int i = 0; i < drops.Count; i++)
                if (drops[i].Type.Class is "Map" or "MapKey" && drops[i].Item.Rarity != ItemRarity.Unique)
                    drops[i] = MapDrop(player, drops[i], d.Monster.Rarity, Random.Shared);
        });
    }

    // ---- maps ----

    const string NightmareMap = "Metadata/Items/Maps/MapKeyNightmareBoss";
    static readonly Regex MapTier = new(@"/MapKeyTier(\d+)$", RegexOptions.Compiled);
    static readonly double[] StockLower = [70, 15, 8, 4, 3];
    HashSet<string>? _noDropUniqueMaps;

    /// <summary>The map the server dropped, as the real game's maps fall: its tier, sometimes lower (any tier down to
    /// tier 1 can drop), one higher from magic and rare monsters, up to two from uniques; then a share become unique
    /// maps (of that tier or lower), Originator-influenced tier 16 maps, or Nightmare (tier 17) maps. The server's
    /// own atlas and Voidstone upgrades are kept: they decided the tier this starts from.</summary>
    /// <summary>The level of the area the player is in. A map's is its tier's (tier 1 = 68 ... tier 16 = 83, Nightmare 84):
    /// ServerLevels.AreaLevel is the area's own WorldAreas level (Forbidden Woods is 77 whatever its tier).</summary>
    static int AreaLevelOf(Player player)
    {
        if (Game.MapRunOf(player)?.Area.Tier is int tier and > 0) return 67 + Math.Min(tier, 17);
        return ServerLevels.AreaLevel(player.Layout.Id);
    }

    ItemDrops.Drop MapDrop(Player player, ItemDrops.Drop drop, MonsterRarity rarity, Random rng)
    {
        var mp = Mp;
        if (!mp.Enabled) return drop;
        var made = MapPick(player, drop, rarity, rng, mp);
        if (mp.LogMaps) _log($"map: {drop.Type.Name} from a {rarity} monster in {player.Layout.Id} -> {made.Type.Name}{(made.Item.Rarity == ItemRarity.Unique ? " (unique)" : "")}");
        return made;
    }

    /// <summary>Maps the server does not drop: in maps, each kill has the "extra map" chance for its rarity of dropping a
    /// map of the area's tier (then rolled like any other map drop: lower, higher, unique...).</summary>
    ItemDrops.Drop? ExtraMap(Player player, MonsterRarity rarity, int level, Random rng)
    {
        var mp = Mp;
        if (!mp.Enabled || !player.Layout.Id.StartsWith("Map", StringComparison.Ordinal)) return null;
        int areaLevel = AreaLevelOf(player) is > 0 and var al ? al : level;
        int areaTier = Math.Clamp(areaLevel - 67, 0, 16);
        if (areaTier < 1) return null;
        double chance = rarity switch { MonsterRarity.Magic => mp.ExtraMagic, MonsterRarity.Rare => mp.ExtraRare, MonsterRarity.Unique => mp.ExtraUnique, _ => mp.ExtraNormal };
        if (rng.NextDouble() * 100 >= chance) return null;
        if (Game.ItemsFor(player).Find($"Metadata/Items/Maps/MapKeyTier{areaTier}") is not { Supported: true } type) return null;
        return new(ItemCatalog.Create(type) with { ItemLevel = (byte)Math.Clamp(areaLevel, 1, 100) }, type);
    }

    ItemDrops.Drop MapPick(Player player, ItemDrops.Drop drop, MonsterRarity rarity, Random rng, MapChoices mp)
    {
        try
        {
            var catalog = Game.ItemsFor(player);
            int areaLevel = AreaLevelOf(player) is > 0 and var al ? al : drop.Item.ItemLevel;
            int areaTier = Math.Clamp(areaLevel - 67, 0, 17);
            ItemDrops.Drop Generic(int tier, ItemDrops.Drop from) =>
                catalog.Find($"Metadata/Items/Maps/MapKeyTier{Math.Clamp(tier, 1, 16)}") is { Supported: true } type
                    ? new(from.Item with { TypeHash = ItemCatalog.Create(type).TypeHash }, type) : from;
            // A Nightmare Map does not drop inside one (the real game's rule).
            if (drop.Type.Id == NightmareMap)
                return mp.NoNightmareInNightmare && areaTier >= 17 ? Generic(16, drop) : drop;
            if (MapTier.Match(drop.Type.Id) is not { Success: true } m) return drop;
            int tier = int.Parse(m.Groups[1].Value);
            var lower = mp.Lower is { Length: > 0 } given ? given : StockLower;
            double total = lower.Sum(w => Math.Max(0, w)), pick = rng.NextDouble() * total;
            for (int down = 0; down < lower.Length; down++)
            {
                if ((pick -= Math.Max(0, lower[down])) < 0) { tier -= down; break; }
            }
            double up = rarity switch { MonsterRarity.Magic => mp.MagicUp, MonsterRarity.Rare => mp.RareUp, MonsterRarity.Unique => mp.UniqueUp, _ => 0 };
            if (rarity == MonsterRarity.Unique && rng.NextDouble() * 100 < mp.UniqueUpTwo) tier += 2;
            else if (rng.NextDouble() * 100 < up) tier += 1;
            tier = Math.Clamp(tier, 1, 16);
            if (rng.NextDouble() * 100 < mp.UniqueMapChance && UniqueMap(catalog, tier, rng) is { } unique)
                return new(unique.Item with { ItemLevel = drop.Item.ItemLevel, Identified = false }, unique.Type);
            if (tier == 16 && areaTier is >= 16 and < 17 && rng.NextDouble() * 100 < mp.NightmareChance
                && catalog.Find(NightmareMap) is { Supported: true } nightmare)
                return new(ItemCatalog.Create(nightmare) with { ItemLevel = (byte)Math.Max(84, (int)drop.Item.ItemLevel) }, nightmare);
            var made = Generic(tier, drop);
            if (tier == 16 && areaTier >= mp.OriginatorAreaTier && rng.NextDouble() * 100 < mp.OriginatorChance
                && catalog.Mods.ById("MapZanaInfluenced") is { } originator
                && !made.Item.Mods.Any(x => x.Hash == originator.Hash))
                made = made with { Item = made.Item with { Mods = [.. made.Item.Mods, originator.With(ModSection.Implicit, [1, 5], rng)] } };
            return made;
        }
        catch (Exception e) { _log($"a map was left as the server dropped it: {e.Message}"); return drop; }
    }

    /// <summary>A unique map of the tier or lower, one the game lets drop (UniqueMaps.IsDropDisabled).</summary>
    NessaMapStock.Entry? UniqueMap(ItemCatalog catalog, int tier, Random rng)
    {
        if (_noDropUniqueMaps is null)
        {
            var off = new HashSet<string>(StringComparer.Ordinal);
            if (GameServer.Core.ClientTables.TableOrNull("UniqueMaps") is { } table)
                foreach (var row in table)
                    if (row.LongOrNull("IsDropDisabled") is long v && v != 0 && row.Text("Name") is { } name) off.Add(name);
            _noDropUniqueMaps = off;
        }
        var pool = catalog.MapStock.Where(e => e.Item.Rarity == ItemRarity.Unique && e.Tier <= tier && !_noDropUniqueMaps.Contains(e.Name)).ToArray();
        return pool.Length == 0 ? null : pool[rng.Next(pool.Length)];
    }

    static SpawnedMonster? Spawned(Player player, uint id)
    {
        if (id == 0) return null;
        try { return player.Area.Monsters.TryGetValue(id, out var m) ? m : null; }
        catch (InvalidOperationException) { return null; }
    }

    double PlayerFactor(int raw, double scale, double power) =>
        raw <= 0 ? Math.Max(0, 1 + raw / 100.0) : Math.Pow(1 + scale * raw / 100.0, power);

    Kill Numbers(Player player, int level, MonsterRarity rarity, SpawnedMonster? monster, double otherQuantity, double otherRarity, bool simulated = false)
    {
        var stats = Game.PlayerStatValues(player);
        int Get(uint key) => stats.GetValueOrDefault(key);
        bool newRules = NewRulesOn;
        var m = M;

        // Quantity: the server's own factor (the kill's bonuses, the monster's quantity above its rarity's usual, the map)
        // with its player part swapped for this mod's formula.
        int rawQuantity = Get(Stat.BaseItemFoundQuantityPlusPct) + Get(Stat.ItemFoundQuantityPlusPct)
            + (rarity == MonsterRarity.Normal ? Get(Stat.NormalMonsterDroppedItemQuantityPlusPct) : 0);
        double theirs = Math.Max(0, 1 + ItemDrops.EffectivePlayerIiq(rawQuantity));
        double playerQuantity = PlayerFactor(rawQuantity, P.QuantityScale, P.QuantityPower);
        double rest = theirs > 0 ? Game.ItemQuantityFactor(player, monster) / theirs : 0;
        int usual = rarity switch
        {
            MonsterRarity.Magic => m.MagicQuantity,
            MonsterRarity.Rare => newRules ? N.RareQuantity : m.RareQuantity,
            MonsterRarity.Unique => m.UniqueQuantity,
            _ => 0,
        };
        double league = Program.LeagueFor(player).Rules.ItemDropMultiplier;
        // Each further party member adds quantity, beside the monster's own (they add; the rest multiplies).
        int party = Math.Max(0, player.PartySize - 1);
        double partyQuantity = party * Math.Max(0, (_c.Party ?? new()).QuantityPerPlayer);
        double expected = _c.DropChance / 100.0 * (1 + (usual + partyQuantity) / 100.0) * rest * playerQuantity * otherQuantity * league;

        // Rarity: monster, player and area multiply.
        int rawRarity = Get(Stat.BaseItemFoundRarityPlusPct) + Get(Stat.ItemFoundRarityPlusPct)
            + (rarity == MonsterRarity.Magic ? Get(Stat.MagicMonsterDroppedItemRarityPlusPct) : 0)
            + Math.Max(0, monster?.KilledWithItemRarityPct ?? 0);
        double playerRarity = PlayerFactor(rawRarity, P.RarityScale, P.RarityPower);
        (int stock, int set) = rarity switch
        {
            MonsterRarity.Magic => (200, m.MagicRarity),
            MonsterRarity.Rare => (1000, m.RareRarity),
            MonsterRarity.Unique => (1000, m.UniqueRarity),
            _ => (0, 0),
        };
        int monsterRarity = set;
        if (m.OwnStats && monster is not null && monster.Effects[Stat.MonsterDroppedItemRarityPlusPct] is var own && (own != 0 || rarity == MonsterRarity.Normal))
            monsterRarity = own + (set - stock);
        int area = Game.MapModsOf(player)?.Rarity ?? 0;
        double factor = Math.Max(0, 1 + monsterRarity / 100.0) * playerRarity * Math.Max(0, 1 + area / 100.0) * otherRarity
            * Program.LeagueFor(player).Rules.EquipmentRarityMultiplier;

        // A simulated kill is in an area of the level asked for.
        int areaLevel = !simulated && AreaLevelOf(player) is > 0 and var al ? al : level;
        double penalty = _c.DropPenalty ? ItemDrops.DropPenaltyMultiplier(player.Pools.Level, areaLevel) : 1;
        var run = Game.MapRunOf(player);
        int tier = run?.Area.Tier ?? 0;
        return new(level, rarity, expected, factor, penalty, newRules, playerQuantity, playerRarity, monsterRarity, area, otherQuantity)
        {
            Cards = Cd.Enabled ? CardsOf(player, run?.Area.DivinationCardArea ?? player.Layout.Id, tier, level) : null,
            MapTier = tier, Party = party,
        };
    }

    List<ItemDrops.Drop> RollKill(Player player, Kill kill, Random rng, Tally tally)
    {
        tally.Kills++;
        List<ItemDrops.Drop> drops = [];
        if (!(kill.Expected > 0)) return drops;
        int count = (int)Math.Min(Math.Floor(kill.Expected), 5000);
        if (rng.NextDouble() < kill.Expected - Math.Floor(kill.Expected)) count++;
        string? reward = kill.Monster == MonsterRarity.Rare && !kill.Chest && count > 0 && rng.NextDouble() < Rw.Chance / 100.0 ? Reward(rng) : null;
        if (reward is not null) tally.Add("reward: " + reward);
        for (int i = 0; i < count; i++)
        {
            if (RollItem(player, kill, rng, tally, reward) is not { } drop) continue;
            if (reward == "quality" && drop.Type.Components.Contains("Quality") && drop.Type.Class != "StackableCurrency")
                drop = drop with { Item = drop.Item with { Quality = (byte)Math.Max(drop.Item.Quality, 1 + rng.Next(Math.Clamp(Rw.MaxQuality, 1, 30))) } };
            drops.Add(drop); tally.Items++;
            if (reward == "duplicated") { drops.Add(drop with { Item = drop.Item }); tally.Items++; }
        }
        return drops;
    }

    string? Reward(Random rng)
    {
        double total = 0;
        foreach (var (_, weight) in _rewards) total += weight;
        if (total <= 0) return null;
        double pick = rng.NextDouble() * total;
        foreach (var (kind, weight) in _rewards)
        {
            if (pick < weight) return kind;
            pick -= weight;
        }
        return null;
    }

    // What a reward modifier makes of one drop; null when it cannot here (the drop then rolls as usual).
    ItemDrops.Drop? Converted(Player player, string reward, Kill kill, Roll rolled, int itemLevel, Random rng, Tally tally)
    {
        var drops = Game.DropsFor(player);
        switch (reward)
        {
            case "currency":
            {
                // "Based on rarity": a rare or unique roll gives one of the valuable orbs, the others a common one.
                var catalog = Game.ItemsFor(player);
                var bases = _bases.GetOrAdd(catalog.All, _ => new Bases(catalog, _heist, _never));
                bool valuable = rolled >= Roll.Rare;
                double total = 0;
                foreach (var (name, weight, rare) in _currency) if (rare == valuable && bases.Named(name, kill.Level) is not null) total += weight;
                if (total <= 0) return null;
                double pick = rng.NextDouble() * total;
                foreach (var (name, weight, rare) in _currency)
                {
                    if (rare != valuable || bases.Named(name, kill.Level) is not { } type) continue;
                    if (pick < weight) return Stack(type, kill with { Penalty = 1 }, rng, tally);
                    pick -= weight;
                }
                return null;
            }
            case "cards": return Card(kill, rng, tally);
            case "maps": return kill.MapTier > 0 ? drops.Map(kill.Level, MonsterRarity.Rare, kill.MapTier, rng, chanceFactor: 1e9) : null;
            case "scarabs": return kill.MapTier > 0 ? drops.Scarab(rng, kill.Level) : null;
            case "gems": return drops.GemDrop(kill.Level, rng);
            case "jewels": return FromPool(player, "Jewels", kill, rolled, itemLevel, rng, tally);
            case "rings": return FromPool(player, "Rings", kill, rolled, itemLevel, rng, tally);
            case "amulets": return FromPool(player, "Amulets", kill, rolled, itemLevel, rng, tally);
            case "utilityFlasks": return FromPool(player, "UtilityFlasks", kill, rolled, itemLevel, rng, tally);
            default: return null;
        }
    }

    ItemDrops.Drop? Card(Kill kill, Random rng, Tally tally)
    {
        if (kill.Cards is not { Total: > 0 } cards) return null;
        int at = Array.BinarySearch(cards.Sums, rng.NextDouble() * cards.Total);
        if (at < 0) at = ~at;
        var type = cards.Types[Math.Min(at, cards.Types.Length - 1)];
        tally.Add("card: " + type.Name);
        return new(ItemCatalog.Create(type) with { StackSize = 1 }, type);
    }

    // The server's card table (world.db drop_card_areas). Its row type lives in a library script mods are not given, so
    // the rows are read by name.
    static List<(string AreaId, string AreaName, string CardId, int MinTier)> CardRows()
    {
        List<(string, string, string, int)> rows = [];
        object snapshot = DropDataProvider.Default.Current;
        if (snapshot.GetType().GetProperty("CardAreas")?.GetValue(snapshot) is not System.Collections.IDictionary table) return rows;
        foreach (object? row in table.Values)
        {
            if (row is null) continue;
            var t = row.GetType();
            if (t.GetProperty("AreaId")?.GetValue(row) is string areaId && t.GetProperty("CardId")?.GetValue(row) is string cardId)
                rows.Add((areaId, t.GetProperty("AreaName")?.GetValue(row) as string ?? "", cardId, t.GetProperty("MinMapTier")?.GetValue(row) is int tier ? tier : 0));
        }
        return rows;
    }

    // The cards the server's card table gives the area (and the map tier), weighted by the stacked-deck sheet.
    CardPool? CardsOf(Player player, string? area, int tier, int level)
    {
        if (string.IsNullOrEmpty(area) || _cardWeights.Count == 0) return null;
        var catalog = Game.ItemsFor(player);
        return _cardPools.GetOrAdd((catalog.All, area, tier, level), key =>
        {
            if (_cardPools.Count > 2000) _cardPools.Clear();
            // The area by its id, by its name, and each without " Map".
            static string Bare(string text) => text.EndsWith(" Map", StringComparison.OrdinalIgnoreCase) ? text[..^4] : text;
            string name = key.Item2, bare = Bare(name);
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { name, bare };
            if (AreaNames.Value.TryGetValue(name, out string? shown)) { known.Add(shown); known.Add(Bare(shown)); bare = Bare(shown); }
            bool Here(string? id) => id is not null && known.Contains(id);
            List<ItemCatalog.BaseType> types = [];
            List<double> sums = [];
            double total = 0;
            // The Divcord sheet's locations first, then the server's own card table.
            foreach (string area in known)
                foreach (string card in _cardAreas.GetValueOrDefault(area) ?? [])
                    if (catalog.Find(card) is { Supported: true } type && type.DropLevel <= key.Item4 && !types.Contains(type)
                        && _cardWeights.TryGetValue(type.Name, out double weight))
                    {
                        types.Add(type);
                        sums.Add(total += weight);
                    }
            foreach (var (areaId, areaName, cardId, minTier) in CardRows())
            {
                if (!(Here(areaId) || Here(areaName)) || minTier > Math.Max(0, key.Item3)) continue;
                if (catalog.Find(cardId) is not { Supported: true } type || type.DropLevel > key.Item4 || types.Contains(type)) continue;
                if (!_cardWeights.TryGetValue(type.Name, out double weight)) continue;
                types.Add(type);
                sums.Add(total += weight);
            }
            return types.Count == 0 ? null : new CardPool(bare, [.. types], [.. sums]);
        });
    }

    ItemDrops.Drop? RollItem(Player player, Kill kill, Random rng, Tally tally, string? reward = null)
    {
        // Rarity first: unique, then rare, then magic, else normal.
        var r = R;
        var rolled = rng.NextDouble() < r.Unique / 100.0 * kill.RarityFactor ? Roll.Unique
            : rng.NextDouble() < r.Rare / 100.0 * kill.RarityFactor ? Roll.Rare
            : rng.NextDouble() < r.Magic / 100.0 * kill.RarityFactor ? Roll.Magic : Roll.Normal;
        if (reward == "rarityUp" && rolled < Roll.Unique) rolled++;
        int itemLevel = kill.Chest ? kill.Level : kill.Level + ItemDrops.ItemLevelBonus(kill.Monster);
        if (reward is not null && Converted(player, reward, kill, rolled, itemLevel, rng, tally) is { } converted) return converted;
        if (rolled == Roll.Unique)
        {
            if (Unique(player, kill.Level, itemLevel, rng) is { } unique) { tally.Add("rarity: unique"); tally.Add("unique: " + unique.Type.Name); return unique; }
            rolled = Roll.Rare;
        }

        double cut = kill.New ? 1 : kill.Monster switch
        {
            MonsterRarity.Magic => 1 - Math.Clamp(Cut.MagicMonsters, 0, 100) / 100.0,
            MonsterRarity.Rare or MonsterRarity.Unique => 1 - Math.Clamp(Cut.RareMonsters, 0, 100) / 100.0,
            _ => 1,
        };
        // The area's cards are one more slice of the pool, at their own weights (the 3.29 cut applies: a card has no rarity).
        double cardWeight = (kill.Cards?.Total ?? 0) * kill.CardFactor * cut;
        Span<double> weights = stackalloc double[_pools.Length];
        for (int attempt = 0; attempt < 4; attempt++)
        {
            double total = cardWeight;
            for (int i = 0; i < _pools.Length; i++)
            {
                var pool = _pools[i];
                double w = attempt == 0 || weights[i] > 0 ? pool.Weight : 0;
                if (w > 0 && pool.NoRarity) w *= cut;
                if (w > 0 && kill.New) w *= NewRuleFactor(pool.Name, rolled);
                total += weights[i] = w;
            }
            if (total <= 0) return null;
            double pick = rng.NextDouble() * total;
            if (pick < cardWeight) return kill.Penalty < 1 && rng.NextDouble() >= kill.Penalty ? null : Card(kill, rng, tally);
            pick -= cardWeight;
            int chosen = 0;
            for (; chosen < _pools.Length - 1; chosen++)
            {
                if (pick < weights[chosen]) break;
                pick -= weights[chosen];
            }
            string name = _pools[chosen].Name;
            if (FromPool(player, name, kill, rolled, itemLevel, rng, tally) is { } drop)
            {
                tally.Add("kind: " + name);
                return drop;
            }
            if (Emptied(name)) return null;   // a currency or scroll the drop penalty or drop level took away: nothing drops
            weights[chosen] = 0;              // nothing of that kind can drop at this level: pick another
        }
        return null;
    }

    static bool Emptied(string pool) => pool is "Currency" or "QualityCurrency" or "ScrollOfWisdom" or "ScrollOfPortal";

    // 3.30: the rarity roll decides which pools may be picked.
    double NewRuleFactor(string pool, Roll rolled) => pool switch
    {
        "ScrollOfWisdom" or "ScrollOfPortal" => rolled == Roll.Normal ? 1 : 0,
        "Currency" => rolled is Roll.Magic or Roll.Rare ? Math.Max(0, N.CurrencyFactor) : 0,
        "QualityCurrency" => rolled == Roll.Magic ? Math.Max(0, N.CurrencyFactor) : 0,
        _ => 1,
    };

    ItemDrops.Drop? FromPool(Player player, string pool, Kill kill, Roll rolled, int itemLevel, Random rng, Tally tally)
    {
        var catalog = Game.ItemsFor(player);
        var bases = _bases.GetOrAdd(catalog.All, _ => { if (_bases.Count > 6) _bases.Clear(); return new Bases(catalog, _heist, _never); });
        switch (pool)
        {
            case "ScrollOfWisdom": return Stack(bases.Named("Scroll of Wisdom", kill.Level), kill, rng, tally);
            case "ScrollOfPortal": return Stack(bases.Named("Portal Scroll", kill.Level), kill, rng, tally);
            case "Currency": return Stack(Orb(bases, _currency, kill, rolled, rng), kill, rng, tally);
            case "QualityCurrency": return Stack(Orb(bases, _quality, kill, rolled, rng), kill, rng, tally);
            case "SkillGems": return Game.DropsFor(player).GemDrop(kill.Level, rng);
            case "SupportGems": return Game.DropsFor(player).GemDrop(kill.Level, rng, supportsOnly: true);
            case "Weapons":
            {
                double total = 0;
                foreach (var (cls, weight) in _weapons) if (bases.Of(cls, kill.Level).Length > 0) total += weight;
                if (total <= 0) return null;
                double pick = rng.NextDouble() * total;
                foreach (var (cls, weight) in _weapons)
                {
                    var list = bases.Of(cls, kill.Level);
                    if (list.Length == 0) continue;
                    if (pick < weight) return Made(player, ItemDrops.PickLevelWeighted(list, kill.Level, rng), rolled, itemLevel, rng, tally);
                    pick -= weight;
                }
                return null;
            }
            case "HeistEquipment":
            {
                var list = bases.Of("", kill.Level, heistOnly: true);
                return list.Length == 0 ? null : Made(player, list[rng.Next(list.Length)], rolled, itemLevel, rng, tally);
            }
            default:
            {
                if (!PoolClasses.TryGetValue(pool, out var classes)) return null;
                ItemCatalog.BaseType[] list = classes.Length == 1 ? bases.Of(classes[0], kill.Level) : [.. classes.SelectMany(c => bases.Of(c, kill.Level))];
                return list.Length == 0 ? null : Made(player, ItemDrops.PickLevelWeighted(list, kill.Level, rng), rolled, itemLevel, rng, tally);
            }
        }
    }

    ItemCatalog.BaseType? Orb(Bases bases, (string Name, double Weight, bool Rare)[] table, Kill kill, Roll rolled, Random rng)
    {
        double total = 0;
        foreach (var (name, weight, rare) in table)
            if (Allowed(rare) && bases.Named(name, kill.Level) is not null) total += weight;
        if (total <= 0) return null;
        double pick = rng.NextDouble() * total;
        foreach (var (name, weight, rare) in table)
        {
            if (!Allowed(rare) || bases.Named(name, kill.Level) is not { } type) continue;
            if (pick < weight) return type;
            pick -= weight;
        }
        return null;

        bool Allowed(bool rare) => !kill.New || rare == (rolled == Roll.Rare);
    }

    ItemDrops.Drop? Stack(ItemCatalog.BaseType? type, Kill kill, Random rng, Tally tally)
    {
        if (type is null) return null;
        // The penalty for out-levelling the area: currency (and cards), not scrolls' own pools apart.
        if (kill.Penalty < 1 && rng.NextDouble() >= kill.Penalty) return null;
        tally.Add("orb: " + type.Name);
        int stack = 1;
        if (tally.Real && St.Enabled && _stacked.Contains(type.Name) && StackSize(kill.Level, type) is > 1 and var size)
        {
            // Common orbs wait until a stack's worth has dropped: as many orbs in the end, in fewer piles.
            int waiting = tally.Waiting.GetValueOrDefault(type.Name) + 1;
            if (waiting < size) { tally.Waiting[type.Name] = waiting; return null; }
            tally.Waiting.Remove(type.Name);
            stack = waiting;
        }
        return new(ItemCatalog.Create(type) with { StackSize = (ushort)stack, ItemLevel = (byte)Math.Clamp(kill.Level, 1, 100) }, type);
    }

    int StackSize(int level, ItemCatalog.BaseType type)
    {
        int size = 1;
        foreach (var (from, to) in _stackSizes) if (level >= from) size = to;
        return Math.Clamp(size, 1, Math.Max(1, (int)type.MaxStack));
    }

    static bool IsFlask(ItemCatalog.BaseType type) => type.Class is "LifeFlask" or "ManaFlask" or "HybridFlask" or "UtilityFlask" or "UtilityFlaskCritical";

    ItemDrops.Drop Made(Player player, ItemCatalog.BaseType type, Roll rolled, int itemLevel, Random rng, Tally tally)
    {
        var catalog = Game.ItemsFor(player);
        var (sockets, links) = catalog.DropSockets(type, itemLevel, rng);
        byte quality = 0;
        if (type.Components.Contains("Quality") && rng.NextDouble() < SystemSettings.Default.DropNaturalQualityChancePct / 100.0)
            quality = (byte)Math.Clamp(1 + (int)(Math.Pow(rng.NextDouble(), 1.5) * 20), 1, 20);
        var item = ItemCatalog.Create(type, sockets, links, random: rng) with { ItemLevel = (byte)Math.Clamp(itemLevel, 1, 100), Quality = quality };
        // A flask is magic at most; a jewel is magic at least.
        var rarity = IsFlask(type) ? (rolled >= Roll.Magic ? Roll.Magic : Roll.Normal)
            : type.Class is "Jewel" or "AbyssJewel" ? (rolled >= Roll.Rare ? Roll.Rare : Roll.Magic) : rolled;
        var rolls = Game.RollsFor(player);
        if (rarity == Roll.Rare) item = rolls.Roll(item, ItemRarity.Rare, rng) with { Identified = false };
        else if (rarity == Roll.Magic) item = rolls.Roll(item, ItemRarity.Magic, rng) with { Identified = false };
        tally.Add(rarity switch { Roll.Rare => "rarity: rare", Roll.Magic => "rarity: magic", _ => "rarity: normal" });
        return new(item, type);
    }

    // A unique roll picks among every unique the level allows, by the server's own weights (the client's disenchant values).
    ItemDrops.Drop? Unique(Player player, int level, int itemLevel, Random rng)
    {
        var uniques = Game.UniquesFor(player);
        var catalog = Game.ItemsFor(player);
        var drops = Game.DropsFor(player);
        var (definitions, sums) = _uniques.GetOrAdd((uniques, uniques.Revision, level), _ =>
        {
            if (_uniques.Count > 300) _uniques.Clear();
            List<UniqueCatalog.Definition> list = [];
            List<double> running = [];
            double total = 0;
            foreach (var definition in uniques.All)
            {
                if (catalog.Find(definition.BaseTypeId) is not { Supported: true } type) continue;
                if (!(ItemDrops.EquipmentClasses.Contains(type.Class) || IsFlask(type))) continue;
                if (!drops.IsDropEligibleUnique(definition, level)) continue;
                double weight = drops.UniqueWeight(definition.Name);
                if (!(weight > 0)) continue;
                list.Add(definition);
                running.Add(total += weight);
            }
            return ([.. list], [.. running]);
        });
        if (definitions.Length == 0) return null;
        double pick = rng.NextDouble() * sums[^1];
        int at = Array.BinarySearch(sums, pick);
        if (at < 0) at = ~at;
        var chosen = definitions[Math.Min(at, definitions.Length - 1)];
        if (uniques.Create(chosen, rng) is not { } made) return null;
        made = made with { Identified = false, ItemLevel = (byte)Math.Clamp(itemLevel, 1, 100) };
        return catalog.ByHash(made.TypeHash) is { } type ? new(made, type) : null;
    }

    // ---- chests and strongboxes ----

    // The server has rolled the container: its ordinary items (gear, flasks, jewels, gems, orbs, scrolls) are rolled again
    // here, one for one, so the count and everything special (maps, gold, scarabs, uniques, a box's own extras) stay.
    // Your quantity and rarity do not count for containers; the container's own rarity and the area's do.
    void OnChest(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        if (!_c.Enabled || _off || !Ch.Enabled || drops.Count == 0) return;
        bool box = kind == "strongbox";
        if (!box && kind != "chest") return;   // a corrupted strongbox's contents are corrupted already: left alone
        bool general = !box || _generalBox?.IsMatch(id) == true;
        if (!general && !Ch.StrongboxOrbs) return;
        var catalog = Game.ItemsFor(player);
        int level = 0;
        foreach (var d in drops) level = Math.Max(level, d.Item.ItemLevel);
        if (level <= 0) level = AreaLevelOf(player) is > 0 and var al ? al : player.Pools.Level;
        int rarity = box ? Ch.StrongboxRarity : _richChest?.IsMatch(id) == true ? Ch.RichRarity : Ch.Rarity;
        int area = Game.MapModsOf(player)?.Rarity ?? 0;
        int areaLevel = AreaLevelOf(player) is > 0 and var l ? l : level;
        var run = Game.MapRunOf(player);
        var kill = new Kill(level, rarity >= 1000 ? MonsterRarity.Rare : rarity >= 200 ? MonsterRarity.Magic : MonsterRarity.Normal, 0,
            Math.Max(0, 1 + rarity / 100.0) * Math.Max(0, 1 + area / 100.0), _c.DropPenalty ? ItemDrops.DropPenaltyMultiplier(player.Pools.Level, areaLevel) : 1,
            NewRulesOn, 1, 1, rarity, area, 1)
        {
            Chest = true, MapTier = run?.Area.Tier ?? 0,
            Cards = general && Cd.Enabled ? CardsOf(player, run?.Area.DivinationCardArea ?? player.Layout.Id, run?.Area.Tier ?? 0, level) : null,
        };
        var tally = _stats.GetOrAdd(player.Character.Name ?? "", _ => new Tally { Real = true });
        lock (tally)
        {
            var bases = _bases.GetOrAdd(catalog.All, _ => new Bases(catalog, _heist, _never));
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                bool orb = d.Type.Class == "StackableCurrency" && (StockCurrency.ContainsKey(d.Type.Name) || StockQuality.ContainsKey(d.Type.Name)
                    || _currency.Any(c => c.Name.Equals(d.Type.Name, StringComparison.OrdinalIgnoreCase)) || d.Type.Name is "Scroll of Wisdom" or "Portal Scroll");
                if (general)
                {
                    bool ordinary = orb || d.Item.Rarity != ItemRarity.Unique && (ItemDrops.EquipmentClasses.Contains(d.Type.Class) || IsFlask(d.Type)
                        || d.Type.Class == "Jewel" || catalog.Gem(d.Type) is not null);
                    if (!ordinary) continue;
                    if (RollItem(player, kill, Random.Shared, tally) is { } mine) { drops[i] = mine; tally.Items++; }
                    else drops.RemoveAt(i);
                }
                else if (orb && d.Type.Name is not ("Scroll of Wisdom" or "Portal Scroll"))
                {
                    // A box of a kind (Arcanist's and the like): its orbs are picked again by this mod's weights.
                    bool quality = StockQuality.ContainsKey(d.Type.Name);
                    if (Orb(bases, quality ? _quality : _currency, kill with { New = false }, Roll.Normal, Random.Shared) is { } type)
                        drops[i] = new(ItemCatalog.Create(type) with { StackSize = Math.Max((ushort)1, Math.Min(d.Item.StackSize, type.MaxStack)), ItemLevel = d.Item.ItemLevel }, type);
                }
            }
        }
    }

    // ---- /loot ----

    async Task Command(Player player, string[] args)
    {
        string who = player.Character.Name ?? "";
        string verb = args.Length > 0 ? args[0].ToLowerInvariant() : "";
        switch (verb)
        {
            case "on" or "off":
                _off = verb == "off";
                await player.Commands!.Reply(_off ? "Loot Rework: off. The server's own loot rolls again (until the server restarts or /loot on)."
                    : _c.Enabled ? $"Loot Rework: on, {(NewRulesOn ? "3.30" : "3.29")} rules." : "Loot Rework: the setting \"enabled\" is off; turn it on in the mod's settings.");
                return;
            case "reset":
                _stats.TryRemove(who, out _);
                await player.Commands!.Reply("Loot Rework: your drop counts are cleared.");
                return;
            case "stats":
                if (!_stats.TryGetValue(who, out var seen) || seen.Kills == 0) { await player.Commands!.Reply("Loot Rework: nothing counted yet. Kill something, then /loot stats."); return; }
                string[] lines;
                lock (seen) lines = Report(seen, "since the last reset");
                foreach (string line in lines) await player.Commands!.Reply(line);
                return;
            case "why":
                if (!_last.TryGetValue(who, out var k)) { await player.Commands!.Reply("Loot Rework: no kill yet."); return; }
                await player.Commands!.Reply($"Loot Rework, last kill: level {k.Level} {k.Monster}, {(k.New ? "3.30" : "3.29")} rules. Items expected {k.Expected:0.###} "
                    + $"(your quantity x{k.PlayerQuantity:0.##}, other mods x{k.OtherQuantity:0.##}). Rarity x{k.RarityFactor:0.##} (monster +{k.MonsterRarityPct}%, yours x{k.PlayerRarity:0.##}, area +{k.AreaRarityPct}%): "
                    + $"unique {Math.Min(100, R.Unique * k.RarityFactor):0.###}%, rare {Math.Min(100, R.Rare * k.RarityFactor):0.##}%, magic {Math.Min(100, R.Magic * k.RarityFactor):0.##}%. Currency penalty x{k.Penalty:0.##}. Party members beside you: {k.Party}. "
                    + (k.Cards is { } pool ? $"Cards here ({pool.Area}): {pool.Types.Length}, {pool.Total / (7961162 + pool.Total) * 100:0.##}% of drops." : "No cards in this area's table."));
                return;
            case "sim":
            {
                int kills = args.Length > 1 && int.TryParse(args[1], out int n) ? Math.Clamp(n, 1, 200000) : 10000;
                var rarity = (args.Length > 2 ? args[2].ToLowerInvariant() : "normal") switch
                {
                    "magic" => MonsterRarity.Magic, "rare" => MonsterRarity.Rare, "unique" or "boss" => MonsterRarity.Unique, _ => MonsterRarity.Normal,
                };
                int level = args.Length > 3 && int.TryParse(args[3], out int l) ? Math.Clamp(l, 1, 100)
                    : AreaLevelOf(player) is > 0 and var al ? al : player.Pools.Level;
                var kill = Numbers(player, level, rarity, null, 1, 1, simulated: true);
                var tally = new Tally();
                var rng = new Random();
                await Task.Run(() => { for (int i = 0; i < kills; i++) RollKill(player, kill, rng, tally); });
                foreach (string line in Report(tally, $"simulated: {kills} {rarity.ToString().ToLowerInvariant()} monsters, level {level}, {(kill.New ? "3.30" : "3.29")} rules, your gear and this area's bonuses"))
                    await player.Commands!.Reply(line);
                return;
            }
            default:
                await player.Commands!.Reply($"Loot Rework ({(_c.Enabled && !_off ? "on" : "off")}, {(NewRulesOn ? "3.30" : "3.29")} rules): /loot on | off, /loot sim <kills> [normal|magic|rare|unique] [level] (rolls without dropping), /loot stats | reset (what has dropped), /loot why (the last kill's numbers).");
                return;
        }
    }

    static string[] Report(Tally t, string title)
    {
        string Part(string prefix, int most) => string.Join(", ", t.Counts.Where(c => c.Key.StartsWith(prefix, StringComparison.Ordinal))
            .OrderByDescending(c => c.Value).Take(most).Select(c => $"{c.Key[prefix.Length..]} {c.Value}"));
        List<string> lines = [$"Loot Rework, {title}: {t.Kills} kills, {t.Items} items ({(t.Kills > 0 ? (double)t.Items / t.Kills : 0):0.###} per kill)."];
        if (Part("rarity: ", 4) is { Length: > 0 } rarity) lines.Add("Gear by rarity: " + rarity + ".");
        if (Part("kind: ", 20) is { Length: > 0 } kinds) lines.Add("By kind: " + kinds + ".");
        if (Part("orb: ", 30) is { Length: > 0 } orbs) lines.Add("Currency: " + orbs + ".");
        if (Part("unique: ", 12) is { Length: > 0 } uniques) lines.Add("Unique bases: " + uniques + ".");
        if (Part("card: ", 16) is { Length: > 0 } cards) lines.Add("Cards: " + cards + ".");
        if (Part("reward: ", 12) is { Length: > 0 } rewards) lines.Add("Rare monsters with a reward modifier: " + rewards + ".");
        return [.. lines];
    }
}
