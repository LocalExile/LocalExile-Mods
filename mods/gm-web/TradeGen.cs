using System.Text.Json;
using System.Text.RegularExpressions;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.Trade;

namespace LocalExile.Mods.GmWeb;

/// <summary>
/// The trade house's item maths. A Mods.dat row has no tier number, so a line is the Id without its trailing digits and
/// the line's mods ordered by Level are its tiers, highest last; the price formulas score a pick by where it sits in its
/// line. Both builders take their randomness from one seeded Random, so a bargain batch regenerates identically from
/// its seed — the page buys from a batch by regenerating it.
/// </summary>
static partial class TradeGen
{
    [GeneratedRegex(@"\d+$")]
    private static partial Regex TrailingDigits();

    internal static string LineOf(string id) => TrailingDigits().Replace(id, "");

    static Dictionary<string, HashSet<int>>? _lineFamilies;

    /// <summary>Every line's mod-family set: a shared family makes two lines mutually exclusive on one item (flat
    /// life and increased life, an essence roll and the pool roll of the same stat …) — the real pools go by this.</summary>
    internal static IReadOnlyDictionary<string, HashSet<int>> LineFamilies(ItemCatalog catalog)
    {
        if (_lineFamilies is not null) return _lineFamilies;
        _lineFamilies = [];
        foreach (var m in catalog.Mods.All)
        {
            var key = LineOf(m.Id);
            if (!_lineFamilies.TryGetValue(key, out var set)) _lineFamilies[key] = set = [];
            foreach (var f in m.Families) set.Add(f);
        }
        return _lineFamilies;
    }

    /// <summary>Classifies the explicit filter lines into prefix/suffix sides, returning them when no candidate
    /// base's per-side caps can hold the split — the essence, delve and veiled lines occupy the ordinary six too,
    /// only synthesis implicits live outside them. The caps quoted are the best any candidate base offers.</summary>
    internal static (List<string> Prefixes, List<string> Suffixes, int CapPrefix, int CapSuffix)? UnSplittable(
        ItemCatalog catalog, ItemRolls rolls, MarketQuery query)
    {
        var prefixes = new List<string>();
        var suffixes = new List<string>();
        foreach (var f in query.Filters)
        {
            if (f.Implicit) continue;
            var mod = catalog.Mods.All.FirstOrDefault(m => LineOf(m.Id) == f.Line);
            if (mod is null) return null; // a line we don't know: not this check's story to tell
            (mod.GenerationType == ItemRolls.Prefix ? prefixes : suffixes).Add(f.Line);
        }
        if (prefixes.Count <= 3 && suffixes.Count <= 3) return null;
        IEnumerable<ItemCatalog.BaseType> bases = BargainBases(catalog)
            .Where(t => string.IsNullOrEmpty(query.Class) || t.Class == query.Class);
        if (!string.IsNullOrEmpty(query.Name))
            bases = bases.Where(t => t.Name.Contains(query.Name, StringComparison.OrdinalIgnoreCase)
                || Cn(t.Name).Contains(query.Name, StringComparison.Ordinal));
        int capPrefix = 3, capSuffix = 3, seen = 0;
        foreach (var type in bases)
        {
            seen++;
            var (p, s) = rolls.RareMaxAffixes(ItemCatalog.Create(type));
            if (prefixes.Count <= p && suffixes.Count <= s) return null;
            capPrefix = Math.Max(capPrefix, p);
            capSuffix = Math.Max(capSuffix, s);
        }
        return seen == 0 ? null : (prefixes, suffixes, capPrefix, capSuffix);
    }

    /// <summary>The base's affix lines at an item level: every line with its tiers, lowest Level first.</summary>
    internal static List<(string Key, int Generation, List<ModCatalog.Mod> Tiers)> PoolLines(
        ItemRolls rolls, ItemCatalog.BaseType type, int itemLevel) =>
        [.. rolls.Pool(type, itemLevel)
            .GroupBy(p => LineOf(p.Mod.Id))
            .Select(g => (g.Key, g.First().Mod.GenerationType,
                g.Select(p => p.Mod).DistinctBy(m => m.Hash).OrderBy(m => m.Level).ToList()))
            .OrderBy(l => l.Key, StringComparer.Ordinal)];

    /// <summary>1-based tier of a mod on its line, or 0 when the pool at this level does not carry it.</summary>
    internal static (int Tier, int Tiers) TierOf(
        IEnumerable<(string Key, int Generation, List<ModCatalog.Mod> Tiers)> lines, ModCatalog.Mod mod)
    {
        var line = lines.FirstOrDefault(l => l.Key == LineOf(mod.Id));
        // FirstOrDefault's default tuple carries a null Tiers: a mod whose line is not in the pool (an implicit).
        int at = line.Tiers?.FindIndex(m => m.Hash == mod.Hash) ?? -1;
        return at < 0 ? (0, 0) : (at + 1, line.Tiers!.Count);
    }

    /// <summary>A tier's price weight: 1..4, the top tier always 4.</summary>
    internal static int Score(int tier, int tiers) =>
        tiers == 0 || tier == 0 ? 2 : tier >= tiers ? 4 : 1 + 3 * (tier - 1) / Math.Max(1, tiers - 1);

    /// <summary>A bag item's suggested asking price: its explicit tiers, a bonus for a full rare and a high item level.</summary>
    internal static int SuggestPrice(Item item, ItemCatalog catalog, ItemRolls rolls)
    {
        if (catalog.ByHash(item.TypeHash) is not { } type) return 1;
        var lines = PoolLines(rolls, type, item.ItemLevel);
        int price = 1, explicits = 0;
        foreach (var mod in item.Mods.Where(m => m.Section == ModSection.Explicit)
                     .Select(m => catalog.Mods.ByHash(m.Hash)).OfType<ModCatalog.Mod>())
        {
            explicits++;
            var (tier, tiers) = TierOf(lines, mod);
            price += Score(tier, tiers);
        }
        var (maxPrefix, maxSuffix) = rolls.RareMaxAffixes(item);
        if (explicits >= maxPrefix + maxSuffix) price += 2;
        if (item.ItemLevel >= 84) price += 2;
        else if (item.ItemLevel >= 75) price += 1;
        return Math.Clamp(price, 1, 99);
    }

    /// <summary>The custom order's price was replaced by the market search: same tier maths prices its results
    /// through <see cref="SuggestPrice"/>.</summary>

    static ItemCatalog? _basesFor;
    static List<ItemCatalog.BaseType> _bases = [];

    /// <summary>The bases the bargain bin picks from: craftable gear, without the classes nobody hunts for.</summary>
    internal static List<ItemCatalog.BaseType> BargainBases(ItemCatalog catalog)
    {
        if (_basesFor == catalog && _bases.Count > 0) return _bases;
        string[] skip = ["Flask", "Map", "Contract", "HeistBlueprint", "Leaguestone", "Incubator", "Scarab"];
        _basesFor = catalog;
        _bases = [.. catalog.All.Where(t => ItemCrafter.Craftable(catalog, t) && !skip.Contains(t.Class))];
        return _bases;
    }

    internal sealed record BargainItem(Item Item, ItemCatalog.BaseType Type, int Price);

    /// <summary>One bargain batch, fully from the seeded Random (the base, the item level, sockets, affixes, values and
    /// the rare name), so a seed is the batch.</summary>
    internal static List<BargainItem> BargainBatch(ItemCatalog catalog, ItemRolls rolls, int seed, int count = 12)
    {
        var rng = new Random(seed);
        var bases = BargainBases(catalog);
        var batch = new List<BargainItem>();
        if (bases.Count == 0) return batch;
        for (int i = 0; i < count; i++)
        {
            var type = bases[rng.Next(bases.Count)];
            int itemLevel = rng.Next(60, 101);
            var (sockets, links) = catalog.DefaultSockets(type, itemLevel, 0, rng);
            var created = ItemCatalog.Create(type, sockets, links, rng) with { ItemLevel = (byte)itemLevel };
            var (maxPrefix, maxSuffix) = rolls.RareMaxAffixes(created);
            int want = rng.Next(12) switch { < 8 => 4, < 11 => 5, _ => 6 };
            var chosen = new List<ModCatalog.Mod>();
            bool Fits(ModCatalog.Mod m) => chosen.All(c => c.Hash != m.Hash)
                && chosen.All(c => !c.Families.Intersect(m.Families).Any())
                && chosen.Count(c => c.GenerationType == m.GenerationType)
                    < (m.GenerationType == ItemRolls.Prefix ? maxPrefix : maxSuffix);
            var pool = rolls.Pool(type, itemLevel).ToList();
            while (chosen.Count < want)
            {
                var fits = pool.Where(p => Fits(p.Mod)).ToList();
                if (fits.Count == 0) break;
                long pick = rng.NextInt64(fits.Sum(f => (long)f.Weight));
                foreach (var fit in fits)
                {
                    if (pick < fit.Weight) { chosen.Add(fit.Mod); break; }
                    pick -= fit.Weight;
                }
            }
            if (chosen.Count == 0) continue;
            var ordered = chosen.Where(m => m.GenerationType == ItemRolls.Prefix)
                .Concat(chosen.Where(m => m.GenerationType == ItemRolls.Suffix)).ToList();
            var crafted = created with
            {
                Rarity = ItemRarity.Rare,
                Identified = true,
                NameWords = rolls.RareName(type, rng),
                Mods = [.. created.Mods, .. ordered.Select(m => m.Roll(ModSection.Explicit, rng))],
            };
            batch.Add(new BargainItem(crafted, type, Math.Clamp(1 + chosen.Count + (chosen.Count >= 6 ? 1 : 0), 1, 8)));
        }
        return batch;
    }

    // ---------- 市场搜索：官方交易网风格，想要啥都有人在卖 ----------

    internal sealed record MarketFilter(string Line, int[] Mins)
    {
        /// <summary>A filter on a synthesis implicit line: the Id prefix the whole pool shares.</summary>
        public bool Implicit => Line.StartsWith("SynthesisImplicit", StringComparison.Ordinal);

        /// <summary>A unique search's corrupted-implicit condition: the line key of a GenerationType 5 mod from the
        /// base's Vaal corruption pool (Hands of the High Templar stacks up to five of them).</summary>
        public bool Corrupted { get; init; }

        /// <summary>A unique search's free-text condition: <see cref="Line"/> is a needle matched against the
        /// rendered modifier lines, not a mod pool line key.</summary>
        public bool Text { get; init; }
    }

    internal sealed record MarketQuery(string? Class, string? Name, int ItemLevelMin, List<MarketFilter> Filters,
        bool Unique = false, bool Synthesised = false, string? Base = null, int Quality = 0);

    internal sealed record MarketItem(Item Item, ItemCatalog.BaseType Type, int Price);

    /// <summary>One search's results, everything from the seeded Random so the page's seed buys what it showed.
    /// Every result matches the query: its base carries each filter line at the item level with a tier that can
    /// reach the wanted minimums; the rest of the affixes are ordinary weighted rolls. Priced by
    /// <see cref="SuggestPrice"/>, so better rolls honestly cost more.</summary>
    internal static List<MarketItem> MarketBatch(ItemCatalog catalog, ItemRolls rolls, MarketQuery query, int seed,
        int count = 12)
    {
        var rng = new Random(seed);
        int levelMin = Math.Clamp(query.ItemLevelMin, 1, 100);
        IEnumerable<ItemCatalog.BaseType> bases = BargainBases(catalog)
            .Where(t => string.IsNullOrEmpty(query.Class) || t.Class == query.Class);
        if (!string.IsNullOrEmpty(query.Name))
            bases = bases.Where(t => t.Name.Contains(query.Name, StringComparison.OrdinalIgnoreCase)
                || Cn(t.Name).Contains(query.Name, StringComparison.Ordinal));
        var list = bases.ToList();
        // A rare's single corrupted implicit comes from its own base's Vaal pool, so a corrupted condition pins
        // the batch to the base picked for it.
        var corruptedFilters = query.Filters.Where(f => f.Corrupted).ToList();
        if (corruptedFilters.Count > 0)
            list.RemoveAll(t => !string.Equals(t.Name, query.Base, StringComparison.OrdinalIgnoreCase));
        var markets = new List<MarketItem>();
        if (list.Count == 0) return markets;
        // The synthesis implicit filters apply to the global synth pool, not the base's own; a base is viable when
        // every ordinary filter line is in its pool with some tier reaching the wanted minimums. Results roll
        // itemLevel in [levelMin, levelMin+20], and both pools only grow with level: a base with no lines at the top
        // of that range cannot roll anything anywhere in it — the market never lists a blank rare.
        int levelTop = Math.Min(100, levelMin + 20);
        var baseFilters = query.Filters.Where(f => !f.Implicit && !f.Corrupted && !IsSpecialLine(catalog, f.Line)).ToList();
        var synthFilters = query.Filters.Where(f => f.Implicit).ToList();
        // The special lines are gated per base by their spawn weights, so their viability check lives in the base loop.
        var specialFilters = query.Filters.Where(f => !f.Implicit && !f.Corrupted && IsSpecialLine(catalog, f.Line)).ToList();
        var synthTop = SynthLines(catalog, levelTop);
        bool synthOk = synthFilters.All(f => synthTop.FirstOrDefault(l => l.Key == f.Line).Tiers
            ?.Any(m => Reaches(m, f.Mins)) == true);
        var viable = new List<ItemCatalog.BaseType>();
        foreach (var type in list)
        {
            var lines = PoolLines(rolls, type, levelTop);
            if (lines.Count == 0) continue;
            var specialTop = SpecialLinesFor(catalog, type, levelTop);
            bool ok = synthOk
                && baseFilters.All(f => lines.FirstOrDefault(l => l.Key == f.Line).Tiers
                    ?.Any(m => Reaches(m, f.Mins)) == true)
                && specialFilters.All(f => specialTop.FirstOrDefault(l => l.Key == f.Line).Tiers
                    ?.Any(m => Reaches(m, f.Mins)) == true)
                && (corruptedFilters.Count == 0 || corruptedFilters.All(f => rolls.CorruptedImplicitPool(type, levelTop)
                    .Any(p => LineOf(p.Mod.Id) == f.Line && Reaches(p.Mod, f.Mins))));
            if (ok) viable.Add(type);
        }
        if (viable.Count == 0) return markets;
        for (int i = 0; i < count; i++)
        {
            var type = viable[rng.Next(viable.Count)];
            int itemLevel = Math.Clamp(levelMin + rng.Next(0, 21), 1, 100);
            var lines = PoolLines(rolls, type, itemLevel);
            var (sockets, links) = catalog.DefaultSockets(type, itemLevel, 0, rng);
            var created = ItemCatalog.Create(type, sockets, links, rng) with { ItemLevel = (byte)itemLevel };
            var (maxPrefix, maxSuffix) = rolls.RareMaxAffixes(created);
            var chosen = new List<(ModCatalog.Mod Mod, int[]? Values)>();
            var synthChosen = new List<(ModCatalog.Mod Mod, int[]? Values)>();
            bool Fits(ModCatalog.Mod m) => chosen.All(c => c.Mod.Hash != m.Hash)
                && chosen.All(c => LineOf(c.Mod.Id) != LineOf(m.Id))
                && chosen.All(c => !c.Mod.Families.Intersect(m.Families).Any())
                && chosen.Count(c => c.Mod.GenerationType == m.GenerationType)
                    < (m.GenerationType == ItemRolls.Prefix ? maxPrefix : maxSuffix);
            bool fail = false;
            foreach (var f in query.Filters)
            {
                // The corrupted implicit displaces the base's own rather than taking an affix slot: it is rolled
                // onto the finished item below, not picked here.
                if (f.Corrupted) continue;
                // A synthesis implicit filter picks from the global synth pool, a special one from the pools legal on
                // this base, an ordinary one from the base's own.
                var tiers = f.Implicit
                    ? SynthLines(catalog, itemLevel).FirstOrDefault(l => l.Key == f.Line).Tiers
                    : IsSpecialLine(catalog, f.Line)
                        ? SpecialLinesFor(catalog, type, itemLevel).FirstOrDefault(l => l.Key == f.Line).Tiers
                        : lines.FirstOrDefault(l => l.Key == f.Line).Tiers;
                var able = tiers?.Where(m => Reaches(m, f.Mins)).ToList();
                if (able is not { Count: > 0 }) { fail = true; break; }
                var mod = able[rng.Next(able.Count)];
                // The filtered explicit lines obey the same caps as any affix: six conditions must still split into
                // the base's prefix/suffix slots (and no family collisions) — an impossible split skips this item.
                if (!f.Implicit && !Fits(mod)) { fail = true; break; }
                var values = new int[mod.Stats.Count];
                for (int s = 0; s < values.Length; s++)
                {
                    // Roll in display terms, lift to the wanted minimum, stay inside the tier's own range — then a
                    // negate line's value goes back to the negative the stat stores.
                    var (dmin, dmax) = DisplayRange(mod, s);
                    int lo = Math.Min(dmin, dmax), hi = Math.Max(dmin, dmax);
                    int want = s < f.Mins.Length ? f.Mins[s] : 0;
                    int got = rng.Next(lo, hi + 1);
                    if (want > 0) got = Math.Clamp(Math.Max(got, want), lo, hi);
                    values[s] = Negated(mod, s) ? -got : got;
                }
                (f.Implicit ? synthChosen : chosen).Add((mod, values));
            }
            if (fail) continue;
            var pool = rolls.Pool(type, itemLevel).ToList();
            int target = rng.Next(12) switch { < 8 => 4, < 11 => 5, _ => 6 };
            while (chosen.Count < target)
            {
                var fits = pool.Where(p => Fits(p.Mod)).ToList();
                if (fits.Count == 0) break;
                long pick = rng.NextInt64(fits.Sum(f => (long)f.Weight));
                foreach (var fit in fits)
                {
                    if (pick < fit.Weight) { chosen.Add((fit.Mod, null)); break; }
                    pick -= fit.Weight;
                }
            }
            // Nothing fitted (a pool empty at this rolled level, or a base with zero rare affix slots): skip rather
            // than sell a blank rare.
            if (chosen.Count == 0) continue;
            // A synthesised base replaces its implicit mods with 1-3 synthesis implicits (the real ones do too): the
            // filtered lines first, then unweighted filler — local stats are skipped, they are dead on a foreign base.
            if (query.Synthesised)
            {
                var synthPool = SynthLines(catalog, itemLevel).SelectMany(l => l.Tiers)
                    .Where(m => !m.Stats.Any(s => s.Local) && !SynthMarkers.Any(LineOf(m.Id).Contains)).ToList();
                int total = 1 + rng.Next(3);
                while (synthChosen.Count < total && synthPool.Count > 0)
                {
                    var fits = synthPool.Where(m => synthChosen.All(c => LineOf(c.Mod.Id) != LineOf(m.Id))).ToList();
                    if (fits.Count == 0) break;
                    synthChosen.Add((fits[rng.Next(fits.Count)], null));
                }
            }
            bool synth = query.Synthesised && synthChosen.Count > 0;
            var ordered = chosen.Where(c => c.Mod.GenerationType == ItemRolls.Prefix)
                .Concat(chosen.Where(c => c.Mod.GenerationType == ItemRolls.Suffix)).ToList();
            var explicits = ordered.Select(c => new ItemMod(ModSection.Explicit, c.Mod.Hash,
                c.Values ?? c.Mod.Roll(ModSection.Explicit, rng).Values));
            var crafted = created with
            {
                Rarity = ItemRarity.Rare,
                Identified = true,
                NameWords = rolls.RareName(type, rng),
                Synthesised = synth,
                Mods = synth
                    ? [.. synthChosen.Select(c => new ItemMod(ModSection.Implicit, c.Mod.Hash,
                            c.Values ?? c.Mod.Roll(ModSection.Implicit, rng).Values)),
                        .. explicits]
                    : [.. created.Mods, .. explicits],
            };
            int price = SuggestPrice(crafted, catalog, rolls);
            if (synth)
            {
                // The implicits are what a synth base is hunted for: the tier maths prices them like affixes on top.
                var synthLevel = SynthLines(catalog, itemLevel);
                price = Math.Clamp(price + 1 + synthChosen.Sum(c =>
                    Score(TierOf(synthLevel, c.Mod).Tier, TierOf(synthLevel, c.Mod).Tiers)), 1, 500);
            }
            // The seller's vaal orb, three ways: nothing; a corrupted implicit added behind the base's own; or —
            // two rolls in ten — the jackpot, a random corrupted implicit plus the values outcome with one explicit
            // modifier rolled past its cap. A synth base keeps its synthesis implicits, so it never takes these.
            if (!synth)
            {
                int vaal = corruptedFilters.Count > 0 ? 0 : rng.Next(10);
                if (vaal < 5)
                {
                    if (CorruptImplicit(rolls, type, crafted,
                            corruptedFilters.Count > 0 ? corruptedFilters[0] : null, rng) is { } corruptMod)
                    {
                        var implicits = crafted.Mods.Where(m => m.Section == ModSection.Implicit).ToList();
                        var rest = crafted.Mods.Where(m => m.Section != ModSection.Implicit).ToList();
                        crafted = crafted with { Corrupted = true, Mods = [.. implicits, corruptMod, .. rest] };
                        price = Math.Clamp(price + 3, 1, 500);
                    }
                }
                if (vaal >= 3 && vaal < 5)
                {
                    crafted = CorruptOverflow(catalog, crafted, rng);
                    price = Math.Clamp(price + 2, 1, 500);
                }
            }
            // Quality was applied before corrupting — a corrupted item takes no further currency (unless it can be
            // modified while corrupted).
            if (query.Quality > 0)
            {
                int q = query.Quality + rng.Next(0, 21 - query.Quality);
                crafted = crafted with { Quality = (byte)q };
                price = Math.Clamp(price + (q >= 20 ? 2 : 1), 1, 500);
            }
            markets.Add(new MarketItem(crafted, type, price));
        }
        return markets;
    }

    /// <summary>Line-key markers meaning a synth mod belongs to that equipment family (the real pool gates these by
    /// spawn tags, which this data set leaves empty). The filter dropdown offers every line — hunting shields can pick
    /// shield lines — but the random filler stays on the universal ones so a ring never fills with weapon junk.</summary>
    static readonly string[] SynthMarkers =
        ["Jewel", "TwoHand", "OneHand", "Bow", "Shield", "Staff", "Claw", "Dagger", "Quiver", "Wand"];

    static ItemCatalog? _synthFor;
    static List<(string Key, int Generation, List<ModCatalog.Mod> Tiers)> _synthLines = [];

    /// <summary>The synthesis implicit lines: Mods.dat's SynthesisImplicit rows carry no spawn weights (the real
    /// pool is global, not per base), so the only gate is the row's Level like any affix pool. Cached grouped at the
    /// top level, then tier-filtered per item level.</summary>
    internal static List<(string Key, int Generation, List<ModCatalog.Mod> Tiers)> SynthLines(
        ItemCatalog catalog, int itemLevel)
    {
        if (_synthFor != catalog)
        {
            _synthFor = catalog;
            _synthLines = [.. catalog.Mods.All
                .Where(m => m.Domain == 1 && m.Id.StartsWith("SynthesisImplicit", StringComparison.Ordinal))
                .GroupBy(m => LineOf(m.Id))
                .Select(g => (g.Key, g.First().GenerationType,
                    g.DistinctBy(m => m.Hash).OrderBy(m => m.Level).ToList()))
                .OrderBy(l => l.Key, StringComparer.Ordinal)];
        }
        return [.. _synthLines
            .Select(l => (l.Key, l.Generation, Tiers: (List<ModCatalog.Mod>)[.. l.Tiers.Where(m => m.Level <= itemLevel)]))
            .Where(l => l.Tiers.Count > 0)];
    }

    static ItemCatalog? _specialFor;
    static List<(string Key, int Domain, int Generation, List<ModCatalog.Mod> Tiers, HashSet<string>? Classes)> _specialAll = [];
    static HashSet<string> _specialKeys = [];
    static Dictionary<string, HashSet<string>>? _essenceClasses;

    /// <summary>The essences' per-class guaranteed mod rows turned inside out: which item classes a mod line can land
    /// on. Essence-only rows carry no spawn weights, so this is their only gate.</summary>
    static Dictionary<string, HashSet<string>> EssenceClasses(ItemCatalog catalog)
    {
        if (_essenceClasses is not null) return _essenceClasses;
        _essenceClasses = [];
        foreach (var essence in Essences.All)
            foreach (var (itemClass, row) in essence.ModRows)
            {
                if (catalog.Mods.Row(row) is not { } mod) continue;
                var key = LineOf(mod.Id);
                if (!_essenceClasses.TryGetValue(key, out var set)) _essenceClasses[key] = set = [];
                set.Add(itemClass);
            }
        return _essenceClasses;
    }

    /// <summary>The special affixes the ordinary roll never touches — Delve's (Domain 16) and Betrayal's veiled
    /// (Domain 28) prefixes and suffixes, the pools behind fossil crafting and unveiling, plus the essence-only
    /// lines (this server widens those into the market and /veilcraft too).</summary>
    static void LoadSpecial(ItemCatalog catalog)
    {
        if (_specialFor == catalog) return;
        _specialFor = catalog;
        var byEssence = EssenceClasses(catalog);
        _specialAll = [.. catalog.Mods.All
            .Where(m => m.Domain is 16 or 28 && m.GenerationType is ItemRolls.Prefix or ItemRolls.Suffix && !m.EssenceOnly
                || m.EssenceOnly && m.GenerationType is ItemRolls.Prefix or ItemRolls.Suffix
                    && byEssence.ContainsKey(LineOf(m.Id)))
            .GroupBy(m => LineOf(m.Id))
            .Select(g => (g.Key, g.First().Domain, g.First().GenerationType,
                g.DistinctBy(m => m.Hash).OrderBy(m => m.Level).ToList(),
                g.First().EssenceOnly ? byEssence[g.Key] : null))
            .OrderBy(l => l.Key, StringComparer.Ordinal)];
        _specialKeys = [.. _specialAll.Select(l => l.Key)];
    }

    /// <summary>A filter line from the special pools: it rides a different domain than the base's own affixes.</summary>
    internal static bool IsSpecialLine(ItemCatalog catalog, string line)
    {
        LoadSpecial(catalog);
        return _specialKeys.Contains(line);
    }

    internal static string SpecialKind(int domain) => domain == 16 ? "深掘" : domain == 28 ? "隐匿" : "精华";

    /// <summary>The special lines legal on this base at this item level: delve and veiled tiers count when the base
    /// carries one of their spawn tags with a positive weight — the same gate the real pools go by; essence lines
    /// are gated by the essences' own per-class mod keys instead.</summary>
    internal static List<(string Key, int Domain, int Generation, List<ModCatalog.Mod> Tiers)> SpecialLinesFor(
        ItemCatalog catalog, ItemCatalog.BaseType type, int itemLevel)
    {
        LoadSpecial(catalog);
        return [.. _specialAll
            .Select(l => (l.Key, l.Domain, l.Generation,
                Tiers: l.Tiers.Where(m => m.Level <= itemLevel
                    && (l.Classes is null ? m.WeightFor(type.Tags) > 0 : l.Classes.Contains(type.Class))).ToList()))
            .Where(l => l.Tiers.Count > 0)];
    }

    /// <summary>Whether a stat shows through a negate handler: the mod stores negative values but the client (and
    /// the page) shows positives, so its ranges and minimums work in display terms — "减少承受 13% 反射伤害" is
    /// stored as -13 and the user types 13.</summary>
    static bool Negated(ModCatalog.Mod mod, int index)
    {
        var (_, max) = mod.RangeAt(index);
        if (max >= 0) return false;
        var descs = Descriptions();
        if (descs is null) return false;
        var desc = descs.For(Stats.Name(mod.Stats[index].Id));
        if (desc is null) return false;
        int at = 1 + desc.Stats.TakeWhile(s => s != Stats.Name(mod.Stats[index].Id)).Count();
        return at > 0 && desc.Variants.Any(v =>
            v.Handlers.Any(h => h.Stat == at && h.Name is "negate" or "negate_and_double"));
    }

    /// <summary>One stat's tier range in the terms the user sees and types: negate lines flip to positives.</summary>
    internal static (int Min, int Max) DisplayRange(ModCatalog.Mod mod, int index)
    {
        var (min, max) = mod.RangeAt(index);
        return Negated(mod, index) ? (-max, -min) : (min, max);
    }

    /// <summary>A whole line's range across its tiers, in display terms — the range the filter rows show.</summary>
    internal static (int Min, int Max) LineDisplayRange(IReadOnlyList<ModCatalog.Mod> tiers, int index)
    {
        int lo = int.MaxValue, hi = int.MinValue;
        foreach (var t in tiers)
        {
            var (min, max) = DisplayRange(t, index);
            lo = Math.Min(lo, min);
            hi = Math.Max(hi, max);
        }
        return (lo, hi);
    }

    /// <summary>Whether one tier of a filter line can roll every wanted minimum (0 or missing means no minimum),
    /// in the display terms the minimums were typed in.</summary>
    static bool Reaches(ModCatalog.Mod mod, int[] mins)
    {
        for (int i = 0; i < mod.Stats.Count && i < mins.Length; i++)
        {
            if (mins[i] <= 0) continue;
            var (min, max) = DisplayRange(mod, i);
            if (Math.Max(min, max) < mins[i]) return false;
        }
        return true;
    }

    /// <summary>The mods a unique search's line filters never see: a generated jewel's random content rides a
    /// passive-hash stat whose "value" is a PassiveSkillGraphId, not a roll — those stay text conditions.</summary>
    internal static bool IsPassiveHashMod(ModCatalog.Mod mod) => mod.Stats.Any(s =>
        s.Id == Stat.LocalUniqueJewelDisconnectedPassivesCanBeAllocatedAroundKeystoneHash
        || s.Id == Stat.UniqueJewelGrantsNotableHashPart1 || s.Id == Stat.UniqueJewelGrantsNotableHashPart2);

    /// <summary>One stat's roll on one unique: the definition's own override (world.db mod_stat_overrides) wins,
    /// otherwise the mod's ordinary range. Mirrors UniqueCatalog.RollOf, which the host assembly keeps private.</summary>
    static (int Min, int Max) UniqueRoll(ModCatalog.Mod mod, UniqueCatalog.Definition definition, bool implicitSection,
        int stat) =>
        !mod.RangeOverridden(stat)
            && definition.Ranges?.FirstOrDefault(r => r.Mod == mod.Id && r.Stat == stat
                && r.Implicit == implicitSection) is { } own ? (own.Min, own.Max) : mod.RangeAt(stat);

    /// <summary>The same roll in the terms the user sees and types: negate lines flip to positives.</summary>
    static (int Min, int Max) UniqueDisplay(ModCatalog.Mod mod, UniqueCatalog.Definition definition, bool implicitSection,
        int stat)
    {
        var (min, max) = UniqueRoll(mod, definition, implicitSection, stat);
        return Negated(mod, stat) ? (Math.Min(-max, -min), Math.Max(-max, -min)) : (min, max);
    }

    /// <summary>Whether a unique's roll of one line can reach every wanted minimum. A min above the definition's
    /// own ceiling never rolls — checking it up front keeps impossible batches from burning the sample budget.</summary>
    static bool UniqueReaches(ModCatalog.Mod mod, UniqueCatalog.Definition definition, bool implicitSection, int[] mins)
    {
        for (int i = 0; i < mod.Stats.Count && i < mins.Length; i++)
        {
            if (mins[i] <= 0) continue;
            var (min, max) = UniqueDisplay(mod, definition, implicitSection, i);
            if (Math.Max(min, max) < mins[i]) return false;
        }
        return true;
    }

    internal sealed record UniqueLine(string Key, string Kind, int Stats, string En, string Cn,
        List<(int Min, int Max)> Ranges);

    /// <summary>Uniques that are synthesised by nature: poedb carries them with 1-3 random synthesis implicits on
    /// top of their fixed mods, which the definition tables do not model at all (no roll group, no synth marker) —
    /// the market rolls them itself.</summary>
    static readonly HashSet<string> SynthUniques = ["Rational Doctrine"];

    /// <summary>The synthesis implicit pool a synth unique draws its 1-3 lines from: a jewel base takes the jewel
    /// synth lines (the belt's AbyssJewelEffect line that merely contains "Jewel" is not one of them), gated by
    /// the definition's item level.</summary>
    static List<(string Key, List<ModCatalog.Mod> Tiers)> SynthPoolFor(ItemCatalog catalog,
        UniqueCatalog.Definition d)
    {
        if (!SynthUniques.Contains(d.Name) || !d.BaseTypeId.Contains("Jewel")) return [];
        return [.. SynthLines(catalog, d.ItemLevel)
            .Where(l => l.Key.Contains("Jewel") && !l.Key.Contains("AbyssJewelEffect"))
            .Select(l => (l.Key, l.Tiers))];
    }

    /// <summary>One synthesis implicit rolled the rare mode's way: in display terms, lifted to the wanted
    /// minimums, a negate line's value stored back as the negative the stat keeps.</summary>
    static ItemMod RolledSynth(ModCatalog.Mod mod, int[] mins, Random rng)
    {
        var values = new int[mod.Stats.Count];
        for (int s = 0; s < values.Length; s++)
        {
            var (dmin, dmax) = DisplayRange(mod, s);
            int lo = Math.Min(dmin, dmax), hi = Math.Max(dmin, dmax);
            int want = s < mins.Length ? mins[s] : 0;
            int got = rng.Next(lo, hi + 1);
            if (want > 0) got = Math.Clamp(Math.Max(got, want), lo, hi);
            values[s] = Negated(mod, s) ? -got : got;
        }
        return new ItemMod(ModSection.Implicit, mod.Hash, values);
    }

    /// <summary>One synth-unique listing: 1-3 random synthesis implicits in the implicit section (the item flagged
    /// synthesised), the filtered lines forced in first — the same rule the rare mode plays by.</summary>
    static Item SynthDecorated(ItemCatalog catalog, UniqueCatalog.Definition d, Item made, Random rng,
        IReadOnlyList<MarketFilter> lineFilters)
    {
        var pool = SynthPoolFor(catalog, d);
        if (pool.Count == 0) return made;
        var chosen = new List<ItemMod>();
        var used = new HashSet<string>();
        foreach (var f in lineFilters.Where(f => f.Implicit))
        {
            var tiers = pool.FirstOrDefault(l => l.Key == f.Line).Tiers?
                .Where(m => Reaches(m, f.Mins)).ToList();
            if (tiers is not { Count: > 0 }) continue;
            var mod = tiers[rng.Next(tiers.Count)];
            chosen.Add(RolledSynth(mod, f.Mins, rng));
            used.Add(LineOf(mod.Id));
        }
        int total = 1 + rng.Next(3);
        var flat = pool.SelectMany(l => l.Tiers).ToList();
        while (chosen.Count < total && flat.Count > 0)
        {
            var fits = flat.Where(m => !used.Contains(LineOf(m.Id))).ToList();
            if (fits.Count == 0) break;
            var mod = fits[rng.Next(fits.Count)];
            chosen.Add(mod.Roll(ModSection.Implicit, rng));
            used.Add(LineOf(mod.Id));
        }
        return chosen.Count == 0 ? made
            : made with { Synthesised = true, Mods = [.. chosen, .. made.Mods] };
    }

    /// <summary>The corrupted implicit lines a Vaal Orb can roll on one base (GenerationType 5 of its domain),
    /// grouped by line for the unique mode's corrupted-implicit filter — the counterpart of the synth lines.</summary>
    internal static List<(string Key, List<ModCatalog.Mod> Tiers)> CorruptionLines(ItemRolls rolls,
        ItemCatalog.BaseType type, int itemLevel) =>
        [.. rolls.CorruptedImplicitPool(type, itemLevel)
            .GroupBy(p => LineOf(p.Mod.Id))
            .Select(g => (g.Key, g.Select(p => p.Mod).ToList()))];

    /// <summary>One corrupted listing of a stacking-corruption unique: the wanted corrupted implicits rolled onto
    /// the item up to its own implicit limit (<c>local_item_implicit_modifier_limit</c>, five on the High Templar
    /// gloves), added behind the base's own implicit — and the item flagged corrupted. Rolls use
    /// <see cref="RolledSynth"/>, so a wanted minimum is always reached.</summary>
    static Item CorruptDecorated(ItemCatalog catalog, ItemRolls rolls, ItemCatalog.BaseType type, Item made,
        IReadOnlyList<MarketFilter> corruptedFilters, Random rng)
    {
        var pool = rolls.CorruptedImplicitPool(type, made.ItemLevel);
        if (pool.Count == 0) return made;
        int limit = Math.Max(1, ItemModStats.LocalValue(made, catalog.Mods, Stat.LocalItemImplicitModifierLimit));
        var chosen = new List<ItemMod>();
        var used = new HashSet<string>();
        foreach (var f in corruptedFilters)
        {
            var tiers = pool.Where(p => LineOf(p.Mod.Id) == f.Line && !used.Contains(f.Line)
                && Reaches(p.Mod, f.Mins)).Select(p => p.Mod).ToList();
            if (tiers.Count == 0) continue;
            var mod = tiers[rng.Next(tiers.Count)];
            chosen.Add(RolledSynth(mod, f.Mins, rng));
            used.Add(f.Line);
        }
        if (chosen.Count == 0 || chosen.Count > limit) return made;
        return StackImplicits(made, chosen);
    }

    /// <summary>The implicit outcome of the seller's vaal orb on a stack-capable unique: one corrupted implicit at
    /// least, each further one a 40% follow-up (a full set of five is the seed's luckiest stroke).</summary>
    static Item CorruptRandom(ItemCatalog catalog, ItemRolls rolls, ItemCatalog.BaseType type, Item made, Random rng)
    {
        var pool = rolls.CorruptedImplicitPool(type, made.ItemLevel);
        if (pool.Count == 0) return made;
        int limit = Math.Max(1, ItemModStats.LocalValue(made, catalog.Mods, Stat.LocalItemImplicitModifierLimit));
        int total = 1;
        while (total < limit && rng.Next(5) < 2) total++;
        var used = new HashSet<string>();
        var chosen = new List<ItemMod>();
        while (chosen.Count < total)
        {
            var fits = pool.Where(p => !used.Contains(LineOf(p.Mod.Id))).ToList();
            if (fits.Count == 0) break;
            var mod = fits[rng.Next(fits.Count)].Mod;
            chosen.Add(mod.Roll(ModSection.Implicit, rng));
            used.Add(LineOf(mod.Id));
        }
        return chosen.Count == 0 ? made : StackImplicits(made, chosen);
    }

    /// <summary>The base implicits stay while the new corrupted lines leave room for them; the explicits follow
    /// behind. The item comes out flagged corrupted.</summary>
    /// <summary>A rare's single corrupted implicit: the wanted line rolled to its minimums, or a random line of the
    /// base's pool with plain rolled values.</summary>
    static ItemMod? CorruptImplicit(ItemRolls rolls, ItemCatalog.BaseType type, Item made, MarketFilter? want, Random rng)
    {
        var pool = rolls.CorruptedImplicitPool(type, made.ItemLevel);
        if (pool.Count == 0) return null;
        if (want is not null)
        {
            var tiers = pool.Where(p => LineOf(p.Mod.Id) == want.Line && Reaches(p.Mod, want.Mins))
                .Select(p => p.Mod).ToList();
            if (tiers.Count == 0) return null;
            return RolledSynth(tiers[rng.Next(tiers.Count)], want.Mins, rng);
        }
        return pool[rng.Next(pool.Count)].Mod.Roll(ModSection.Implicit, rng);
    }

    /// <summary>The vaal orb's values outcome: no implicit gained, but one of the item's explicit modifiers is
    /// rolled past its normal maximum — a corrupt can reach half again beyond the cap (The Gull's 50% increased
    /// shrine effect goes to 75%). The listing comes out corrupted.</summary>
    static Item CorruptOverflow(ItemCatalog catalog, Item made, Random rng)
    {
        int TopOf(ModCatalog.Mod mod, int only)
        {
            int top = 0;
            for (int s = 0; s < mod.Stats.Count; s++)
            {
                if (only >= 0 && s != only) continue;
                var (dmin, dmax) = DisplayRange(mod, s);
                top = Math.Max(top, Math.Max(Math.Abs(dmin), Math.Abs(dmax)));
            }
            return top;
        }
        var candidates = new List<int>();
        for (int i = 0; i < made.Mods.Count; i++)
            if (made.Mods[i].Section == ModSection.Explicit && catalog.Mods.ByHash(made.Mods[i].Hash) is not null)
                candidates.Add(i);
        if (candidates.Count == 0) return made;
        int best = candidates[rng.Next(candidates.Count)];
        if (catalog.Mods.ByHash(made.Mods[best].Hash) is not { } mod) return made;
        var values = new int[mod.Stats.Count];
        for (int s = 0; s < values.Length; s++)
        {
            int cap = TopOf(mod, s);
            int got = cap + rng.Next(cap / 2 + 1);
            values[s] = Negated(mod, s) ? -got : got;
        }
        var mods = made.Mods.ToList();
        mods[best] = new ItemMod(ModSection.Explicit, made.Mods[best].Hash, values);
        return made with { Corrupted = true, Mods = mods };
    }

    /// <summary>The base's own implicits stay untouched — a corrupted implicit rides after them, it never displaces
    /// one (a corrupt's power is additive). The explicits follow behind. The item comes out flagged corrupted.</summary>
    static Item StackImplicits(Item made, List<ItemMod> chosen)
    {
        var baseImplicits = made.Mods.Where(m => m.Section == ModSection.Implicit).ToList();
        var rest = made.Mods.Where(m => m.Section != ModSection.Implicit).ToList();
        return made with { Corrupted = true, Mods = [.. baseImplicits, .. chosen, .. rest] };
    }

    /// <summary>The mod lines the given unique definitions actually carry, aggregated for the unique mode's filter
    /// dropdown — the counterpart of a rare class's pool lines. A line's range is the union of what each carrier's
    /// roll (its own override or the mod's own range) can reach, in display terms; the shown text is the carrier
    /// that reaches furthest, at max roll.</summary>
    internal static List<UniqueLine> UniqueLines(ItemCatalog catalog, IReadOnlyList<UniqueCatalog.Definition> definitions)
    {
        var byLine = new Dictionary<string, (string Kind,
            List<(ModCatalog.Mod Mod, UniqueCatalog.Definition Def, bool Implicit)> Carriers)>();
        void Add(UniqueCatalog.Definition d, string[]? ids, bool implicitSection, string kind)
        {
            if (ids is null) return;
            foreach (string id in ids)
                if (catalog.Mods.ById(id) is { } mod && !IsPassiveHashMod(mod))
                {
                    string key = LineOf(mod.Id);
                    var entry = byLine.TryGetValue(key, out var cur) ? cur : (kind, []);
                    entry.Carriers.Add((mod, d, implicitSection));
                    byLine[key] = entry;
                }
        }
        foreach (var d in definitions)
        {
            // A timeless jewel's real mods are seeded at creation, its definition list is not what it rolls.
            if (d.BaseTypeId == TimelessJewelCatalog.BaseId) continue;
            Add(d, d.Mods, false, "传奇");
            Add(d, d.Implicits, true, "隐式");
            if (d.Variants is { Length: > 0 } variants)
                foreach (var v in variants) Add(d, v.Mods, false, "传奇");
            // Watcher's Eye and its kin draw a few mods out of a pool (87 aura lines, 2-3 drawn) — the pool's
            // lines are filterable too, rolled values and all.
            foreach (var pool in d.RollGroups ?? []) Add(d, pool.Options, false, "传奇");
            // A synth unique's 1-3 random synthesis implicits are as filterable as its fixed lines.
            foreach (var line in SynthPoolFor(catalog, d)) Add(d, [.. line.Tiers.Select(m => m.Id)], true, "忆境");
        }
        int Reach((ModCatalog.Mod Mod, UniqueCatalog.Definition Def, bool Implicit) c) =>
            Enumerable.Range(0, c.Mod.Stats.Count)
                .Sum(i => Math.Max(Math.Abs(UniqueDisplay(c.Mod, c.Def, c.Implicit, i).Min),
                    Math.Abs(UniqueDisplay(c.Mod, c.Def, c.Implicit, i).Max)));
        return byLine.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv =>
        {
            var (kind, carriers) = kv.Value;
            var top = carriers.OrderByDescending(Reach).First();
            int stats = top.Mod.Stats.Count;
            var values = Enumerable.Range(0, stats)
                .Select(i => Math.Max(UniqueDisplay(top.Mod, top.Def, top.Implicit, i).Min,
                    UniqueDisplay(top.Mod, top.Def, top.Implicit, i).Max)).ToArray();
            var (en, cn) = FormatMod(top.Mod, values);
            var ranges = Enumerable.Range(0, stats).Select(i =>
            {
                int lo = int.MaxValue, hi = int.MinValue;
                foreach (var c in carriers)
                {
                    if (c.Mod.Stats.Count <= i) continue;
                    var (min, max) = UniqueDisplay(c.Mod, c.Def, c.Implicit, i);
                    lo = Math.Min(lo, Math.Min(min, max));
                    hi = Math.Max(hi, Math.Max(min, max));
                }
                return (lo == int.MaxValue ? 0 : lo, hi == int.MinValue ? 0 : hi);
            }).ToList();
            return new UniqueLine(kv.Key, kind, stats, en, cn, ranges);
        }).ToList();
    }

    /// <summary>The unique listings a search matches, everything from the seeded Random: each listing is one
    /// definition re-created (its own affix and socket rolls), so the same seed shows and buys the same batch. The
    /// class, base, name and line conditions pick the definitions; a line's rolled values must reach the wanted
    /// minimums, and free-text conditions match the rendered lines (a generated jewel's random content).</summary>
    internal static List<MarketItem> UniqueBatch(ItemCatalog catalog, ItemRolls rolls, UniqueCatalog uniques,
        MarketQuery query, int seed, int count = 12)
    {
        var rng = new Random(seed);
        string? name = query.Name?.Trim();
        string? wanted = query.Base?.Trim();
        bool BaseWanted(ItemCatalog.BaseType type) => string.IsNullOrEmpty(wanted)
            || type.Name.Equals(wanted, StringComparison.OrdinalIgnoreCase);
        bool NameWanted(string candidate) => string.IsNullOrEmpty(name)
            || candidate.Contains(name, StringComparison.OrdinalIgnoreCase)
            || UniqueCatalog.NameKey(candidate).Contains(name, StringComparison.OrdinalIgnoreCase);
        var textFilters = query.Filters.Where(f => f.Text).ToList();
        var lineFilters = query.Filters.Where(f => !f.Text && !f.Corrupted).ToList();
        var corruptedFilters = query.Filters.Where(f => f.Corrupted).ToList();
        // A corrupted-implicit condition needs the base's Vaal corruption pool to carry the line at a roll that
        // reaches — but only a stacking-corruption unique (Hands of the High Templar's CorruptUntilFiveImplicits)
        // can hold more than one corrupted implicit: every other displaces its base implicit with a single one.
        bool Stacks(UniqueCatalog.Definition d) =>
            catalog.Mods.ById("CorruptUntilFiveImplicits") is { } marker
            && d.Mods.Contains(marker.Id, StringComparer.OrdinalIgnoreCase);
        bool CarriesCorrupted(UniqueCatalog.Definition d) => corruptedFilters.Count <= (Stacks(d) ? 5 : 1)
            && catalog.Find(d.BaseTypeId) is { } baseType
            && corruptedFilters.All(f => rolls.CorruptedImplicitPool(baseType, d.ItemLevel)
                .Any(p => LineOf(p.Mod.Id) == f.Line && Reaches(p.Mod, f.Mins)));
        // A line condition needs the definition to actually carry the line with a roll that can reach the minimums —
        // checked before anything is created, so the sample budget is not burned on impossible candidates. A
        // timeless jewel's real mods are seeded at creation, so no definition list ever vouches for it.
        bool Carries(UniqueCatalog.Definition d, MarketFilter f)
        {
            if (d.BaseTypeId == TimelessJewelCatalog.BaseId) return false;
            bool AnyOf(string[]? ids, bool implicitSection) => ids?.Any(id => catalog.Mods.ById(id) is { } mod
                && LineOf(mod.Id) == f.Line && UniqueReaches(mod, d, implicitSection, f.Mins)) == true;
            return AnyOf(d.Mods, false) || AnyOf(d.Implicits, true)
                || d.Variants?.Any(v => AnyOf(v.Mods, false)) == true
                || d.RollGroups?.Any(pool => AnyOf(pool.Options, false)) == true
                // A synth unique can draw any of its synthesis pool's lines with a roll that reaches.
                || (f.Implicit && SynthPoolFor(catalog, d).Any(l => l.Key == f.Line
                    && l.Tiers.Any(m => UniqueReaches(m, d, true, f.Mins))));
        }
        // A pooled unique (Watcher's Eye draws 2-3 of 87 aura lines) only satisfies a condition when the draw
        // happens to pick it — two conditions are a one-in-a-hundred shot, which reads as "often no results".
        // Before creating, the wanted options' weights are boosted so a conditioned draw is a coin flip.
        const int boost = 40;
        UniqueCatalog.Definition Tuned(UniqueCatalog.Definition d)
        {
            if (d.RollGroups is not { Length: > 0 } groups || query.Filters.Count == 0) return d;
            bool Wanted(string id)
            {
                if (catalog.Mods.ById(id) is not { } mod) return false;
                if (lineFilters.Any(f => LineOf(mod.Id) == f.Line)) return true;
                var (en, cn) = FormatMod(mod, mod.MaxValues());
                return textFilters.Any(f =>
                {
                    string needle = f.Line.Trim();
                    return needle.Length > 0
                        && (en.Contains(needle, StringComparison.OrdinalIgnoreCase)
                            || cn.Contains(needle, StringComparison.OrdinalIgnoreCase));
                });
            }
            bool changed = false;
            var tuned = new UniqueCatalog.RollGroup[groups.Length];
            for (int g = 0; g < groups.Length; g++)
            {
                var pool = groups[g];
                if (!pool.Options.Any(Wanted)) { tuned[g] = pool; continue; }
                changed = true;
                tuned[g] = pool with { Weights = [.. pool.Options.Select(id => Wanted(id) ? boost : 1)] };
            }
            return changed ? d with { RollGroups = tuned } : d;
        }
        var matches = uniques.All
            .Where(d => catalog.Find(d.BaseTypeId) is { Supported: true } type
                && BaseWanted(type)
                && (string.IsNullOrEmpty(query.Class) || type.Class == query.Class)
                && NameWanted(d.Name)
                && lineFilters.All(f => Carries(d, f))
                && CarriesCorrupted(d))
            .OrderBy(d => d.Name, StringComparer.Ordinal)
            .ToList();
        // Generated uniques the database has no definition for join the pool from their own catalogue: Impossible
        // Escape rolls one of its keystones per listing, the seed alone deciding — a reroll offers another keystone.
        // Their only mod is the passive-hash one, so a line condition keeps them out.
        var generated = new List<(ItemCatalog.BaseType Type, Func<Random, Item?> Create)>();
        if (lineFilters.Count == 0 && ImpossibleEscapeCatalogue.All.Count > 0
            && catalog.Find("Viridian Jewel") is { Supported: true } viridian
            && (string.IsNullOrEmpty(query.Class) || viridian.Class == query.Class)
            && BaseWanted(viridian) && NameWanted("Impossible Escape"))
            generated.Add((viridian, rng => ImpossibleEscapeCatalogue.Create(catalog,
                ImpossibleEscapeCatalogue.All[rng.Next(ImpossibleEscapeCatalogue.All.Count)].Name)));
        if (matches.Count + generated.Count == 0) return new();
        // A text condition is matched against the rendered modifier lines: a rolled value range, a generated jewel's
        // keystone or ascendancy notable — every line's formatted text (English or Chinese) must contain the
        // condition. Text only; the minimums are ignored.
        bool TextWanted(Item made)
        {
            foreach (var filter in textFilters)
            {
                string needle = filter.Line.Trim();
                if (needle.Length == 0) continue;
                bool hit = false;
                foreach (var itemMod in made.Mods)
                {
                    if (catalog.Mods.ByHash(itemMod.Hash) is not { } mod) continue;
                    var (en, cn) = FormatMod(mod, itemMod.Values);
                    if (en.Contains(needle, StringComparison.OrdinalIgnoreCase)
                        || cn.Contains(needle, StringComparison.OrdinalIgnoreCase)) { hit = true; break; }
                }
                if (!hit) return false;
            }
            return true;
        }
        // Carrying the line is half the truth: the created item's rolled values must reach the minimums too —
        // a reroll of a narrow roll is simply another listing of the same unique.
        bool ValuesWanted(Item made)
        {
            foreach (var filter in lineFilters)
            {
                bool hit = false;
                foreach (var itemMod in made.Mods)
                {
                    if (catalog.Mods.ByHash(itemMod.Hash) is not { } mod || LineOf(mod.Id) != filter.Line) continue;
                    bool ok = true;
                    for (int s = 0; s < mod.Stats.Count && s < itemMod.Values.Count; s++)
                    {
                        int want = s < filter.Mins.Length ? filter.Mins[s] : 0;
                        if (want <= 0) continue;
                        int shown = Negated(mod, s) ? -itemMod.Values[s] : itemMod.Values[s];
                        if (shown < want) { ok = false; break; }
                    }
                    if (ok) { hit = true; break; }
                }
                if (!hit) return false;
            }
            return true;
        }
        // A text condition keeps only the few listings whose random content happens to carry it, so the pool of
        // candidates is drawn more often than the batch size before giving up short. A wanted minimum narrows
        // further (a top-of-range roll is one in twenty), so that case draws four times as often.
        bool hasMinimums = lineFilters.Any(f => f.Mins.Any(m => m > 0));
        int attempts = query.Filters.Count > 0 ? count * (hasMinimums ? 48 : 12) : count;
        var markets = new List<MarketItem>();
        for (int i = 0; i < attempts && markets.Count < count; i++)
        {
            int pick = rng.Next(matches.Count + generated.Count);
            Item? created;
            ItemCatalog.BaseType type;
            int price;
            if (pick < matches.Count)
            {
                var definition = matches[pick];
                // Create can refuse (an unsupported base, an identity the client data lacks): deterministic per
                // definition, so the same seed keeps skipping the same ones.
                if (uniques.Create(Tuned(definition), rng) is not { } made) continue;
                if (catalog.ByHash(made.TypeHash) is not { } madeType) continue;
                // A synth unique's 1-3 synthesis implicits ride on top of the fixed mods.
                made = SynthDecorated(catalog, definition, made, rng, lineFilters);
                // The seller's vaal orb, three ways: nothing; corrupted implicits stacked on behind the base's
                // own (the stack-capable uniques only ever take implicits, that is their whole point); or the
                // jackpot — a random corrupted implicit plus the values outcome, one explicit modifier rolled
                // past its cap.
                bool overflowed = false;
                if (corruptedFilters.Count > 0)
                    made = CorruptDecorated(catalog, rolls, madeType, made, corruptedFilters, rng);
                else if (Stacks(definition))
                {
                    if (rng.Next(2) == 0) made = CorruptRandom(catalog, rolls, madeType, made, rng);
                }
                else
                {
                    int vaal = rng.Next(10);
                    if (vaal < 5) made = CorruptRandom(catalog, rolls, madeType, made, rng);
                    if (vaal >= 3 && vaal < 5)
                    {
                        made = CorruptOverflow(catalog, made, rng);
                        overflowed = true;
                    }
                }
                // Quality went on before corrupting — a corrupted item takes no further currency.
                if (query.Quality > 0)
                    made = made with { Quality = (byte)(query.Quality + rng.Next(0, 21 - query.Quality)) };
                int corrupted = made.Mods.Count(m => catalog.Mods.ByHash(m.Hash) is { GenerationType: 5 });
                created = made; type = madeType;
                price = Math.Clamp(UniquePrice(definition) + 3 * corrupted
                    + (overflowed ? 2 : 0)
                    + (made.Quality >= 20 ? 2 : made.Quality > 0 ? 1 : 0), 2, 999);
            }
            else
            {
                var (baseType, create) = generated[pick - matches.Count];
                if (create(rng) is not { } made) continue;
                created = made; type = baseType; price = PriceOf("Impossible Escape");
            }
            if (!TextWanted(created) || !ValuesWanted(created)) continue;
            markets.Add(new MarketItem(created, type, price));
        }
        return markets;
    }

    /// <summary>A unique's asking price from the client's own rarity measure: the disenchant value behind
    /// <see cref="UniqueWeightProvider"/> (Wanderlust ~1, Kaom's Heart ~43, Mageblood ~891) bent into chaos —
    /// `2 · value^0.7`, so junk is a couple of chaos and the chase pieces a few hundred.</summary>
    static int UniquePrice(UniqueCatalog.Definition definition) => PriceOf(definition.Name);

    static int PriceOf(string name)
    {
        double weight = UniqueWeightProvider.Default.Weight(name, ruthless: false);
        // Weight 0 = the drop table leaves the name out (does not drop): price it like a mid rarity.
        double disenchant = weight > 0 ? 1 / weight : 5;
        return Math.Clamp((int)Math.Round(2 * Math.Pow(disenchant, 0.7)), 2, 500);
    }

    // ---------- 挂单通货与买家耐心 ----------

    /// <summary>The currencies a listing may ask for. Chaos is the unit; divine reads its live rate from the
    /// Currency Exchange's file, with a sane fallback when the file is not there.</summary>
    internal static readonly (string Id, double Fallback)[] PricedIn =
        [(ExchangeRates.Chaos, 1.0), (ExchangeRates.Divine, 150.0)];

    static double _divineRate;
    static bool _divineTried;

    internal static double RateOf(string currencyId) => currencyId == ExchangeRates.Divine ? DivineRate() : 1.0;

    static double DivineRate()
    {
        if (_divineTried) return _divineRate;
        _divineTried = true;
        double rate = 150;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(
                Environment.CurrentDirectory, "data", "currency-exchange-rates.json")));
            var root = doc.RootElement;
            string league = root.GetProperty("current").GetString() ?? "";
            if (root.GetProperty("leagues").TryGetProperty(league, out var prices)
                && prices.TryGetProperty(ExchangeRates.Divine, out var divine))
                rate = divine.GetProperty("chaos").GetDouble();
        }
        catch (Exception) { }
        _divineRate = rate > 0.5 ? rate : 150;
        return _divineRate;
    }

    /// <summary>How long the simulated buyer takes at a price ratio (asking's chaos value ÷ the suggestion): a fair
    /// price sells in minutes, each step greedier takes much longer, and beyond six times the suggestion nobody
    /// ever comes — cancel and reprice.</summary>
    internal static long BuyerDelay(double ratio, Random rng) => ratio switch
    {
        <= 1.5 => rng.Next(30, 181),
        <= 2.5 => rng.Next(120, 721),
        <= 4 => rng.Next(600, 3601),
        <= 6 => rng.Next(3600, 14401),
        _ => long.MaxValue,
    };

    internal static string DelayHint(long seconds)
    {
        if (seconds == long.MaxValue) return "这个价没人买（超过建议价 6 倍），想卖掉就取消重挂";
        if (seconds < 181) return "买家很快就来（30 秒～3 分钟）";
        if (seconds < 721) return "价格偏高，买家要犹豫一会（约 2～12 分钟）";
        if (seconds < 3601) return "价格明显偏高（约 10～60 分钟才有买家）";
        return "这个价要等很久（1～4 小时）";
    }

    static Dictionary<string, string>? _cn;

    /// <summary>The Chinese item names (data/item-names-cn.json, en → cn); empty when the file is not there, so the
    /// English name shows instead.</summary>
    internal static Dictionary<string, string> CnMap()
    {
        if (_cn is not null) return _cn;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine("data", "item-names-cn.json")));
            var map = new Dictionary<string, string>();
            foreach (var e in doc.RootElement.EnumerateArray())
            {
                string en = e.GetProperty("en").GetString() ?? "", cn = e.GetProperty("cn").GetString() ?? "";
                if (en.Length > 0 && cn.Length > 0) map.TryAdd(en, cn);
            }
            _cn = map;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { _cn = []; }
        return _cn;
    }

    internal static string Cn(string en) => CnMap().GetValueOrDefault(en, en);

    /// <summary>A mod the way the page shows it, in both languages: the client's stat descriptions with the values
    /// filled in ("+159 to maximum Life" / "+159 最大生命"); a stat without a description falls back to
    /// "stat_id value", and Chinese falls back to the English text.</summary>
    internal static (string En, string Cn) FormatMod(ModCatalog.Mod mod, IReadOnlyList<int> values)
    {
        // Impossible Escape's keystone stat carries a PassiveSkillGraphId, which the generic number substitution
        // would print raw; name the keystone instead.
        int keystoneAt = -1;
        for (int i = 0; i < mod.Stats.Count; i++)
            if (mod.Stats[i].Id == Stat.LocalUniqueJewelDisconnectedPassivesCanBeAllocatedAroundKeystoneHash) { keystoneAt = i; break; }
        if (keystoneAt >= 0 && keystoneAt < values.Count
            && Program.Passives.Find((ushort)values[keystoneAt]) is { } around)
            return ($"Passive skills in radius of {around.Name} can be allocated without being connected to your tree",
                $"「{around.Name}」範圍內未連結的天賦仍然可以配置");
        // A Forbidden Flame/Flesh's PuzzlePiece stat carries the ascendancy notable's PassiveSkillGraphId; name the
        // notable and the class the client derives as the requirement, instead of printing the hash.
        int forbiddenAt = -1; bool flame = false;
        for (int i = 0; i < mod.Stats.Count; i++)
            if (mod.Stats[i].Id == Stat.UniqueJewelGrantsNotableHashPart1) { forbiddenAt = i; flame = true; break; }
            else if (mod.Stats[i].Id == Stat.UniqueJewelGrantsNotableHashPart2) { forbiddenAt = i; break; }
        if (forbiddenAt >= 0 && forbiddenAt < values.Count
            && Program.Passives.Find((ushort)values[forbiddenAt]) is { } granted)
        {
            ushort hash = (ushort)values[forbiddenAt];
            // Upstream 0.7.1 keeps the class pools internal; ClassRowOf gives the Characters.dat row, which names
            // the class the same way the pools used to.
            string? poolClass = ForbiddenJewels.ClassRowOf(hash) is int classRow && classRow is >= 0 and < 7
                ? new[] { "Marauder", "Witch", "Scion", "Ranger", "Duelist", "Shadow", "Templar" }[classRow]
                : null;
            string partner = flame ? "Forbidden Flesh" : "Forbidden Flame";
            string partnerCn = flame ? "禁忌血肉" : "禁忌之焰";
            return ($"Allocates {granted.Name} if you have the matching modifier on {partner}" + (poolClass is null ? "" : $" ({poolClass})"),
                $"若{partnerCn}上有對應的詞綴，配置{granted.Name}" + (poolClass is null ? "" : $"（{poolClass}）"));
        }
        string en = FormatOne(Descriptions(), mod, values);
        string? cn = CnDescriptions() is { } cnDescs ? FormatOne(cnDescs, mod, values) : null;
        return (en, cn ?? en);
    }

    static string FormatOne(StatDescriptions? descs, ModCatalog.Mod mod, IReadOnlyList<int> values)
    {
        var used = new bool[mod.Stats.Count];
        var lines = new List<string>();
        int ValueAt(int i) => i < values.Count ? values[i] : 0;
        for (int i = 0; i < mod.Stats.Count; i++)
        {
            if (used[i]) continue;
            string stat = Stats.Name(mod.Stats[i].Id);
            var desc = descs?.For(stat);
            // The description's stats that this mod carries, at the description's positions (null: not on the mod).
            List<int?> order = desc is null
                ? [i]
                : [.. desc.Stats.Select(s =>
                {
                    for (int j = 0; j < mod.Stats.Count; j++)
                        if (!used[j] && Stats.Name(mod.Stats[j].Id) == s) return j;
                    return (int?)null;
                })];
            if (desc is null || order.All(k => k is null))
            {
                // A display dummy the client table has no description for shows nothing.
                if (!stat.StartsWith("dummy_")) lines.Add($"{stat} {ValueAt(i)}");
                used[i] = true;
                continue;
            }
            foreach (int j in order.OfType<int>()) used[j] = true;
            var vals = order.Select(k => k is null ? 0d : ValueAt(k.Value)).ToArray();
            var variant = desc.Variants.FirstOrDefault(v =>
                v.Conditions.Select((c, k) => (c, k)).All(p => Matches(p.c, vals[p.k])))
                ?? desc.Variants.FirstOrDefault();
            if (variant is null) { lines.Add(string.Join(", ", vals.Select(v => Num(v, false)))); continue; }
            foreach (var (name, at) in variant.Handlers)
                if (at >= 1 && at <= vals.Length)
                    vals[at - 1] = ApplyHandler(name, vals[at - 1]);
            lines.Add(Token().Replace(variant.Text, m =>
            {
                int k = int.Parse(m.Groups[1].Value);
                return k < vals.Length ? Num(vals[k], m.Groups[2].Value == "+") : m.Value;
            }));
        }
        return string.Join(", ", lines);
    }

    [GeneratedRegex(@"\{(\d+)(?::([+]))?[^\}]*\}")]
    private static partial Regex Token();

    /// <summary>A description condition on one stat: "#" any, "5" exactly, "1|#" at least 1, "#|-1" at most -1,
    /// "!0" not 0.</summary>
    static bool Matches(string condition, double value)
    {
        if (condition.StartsWith('!')) return !Matches(condition[1..], value);
        string[] parts = condition.Split('|');
        if (parts.Length == 1)
            return parts[0] == "#" || double.TryParse(parts[0], out double exact) && value == exact;
        bool ok = parts[0] == "#" || double.TryParse(parts[0], out double low) && value >= low;
        return ok && (parts[1] == "#" || double.TryParse(parts[1], out double high) && value <= high);
    }

    static double ApplyHandler(string name, double v) => name switch
    {
        "negate" => -v,
        "double" => v * 2,
        "negate_and_double" => -v * 2,
        "times_twenty" => v * 20,
        "times_one_point_five" => v * 1.5,
        "30%_of_value" => v * 0.30,
        "60%_of_value" => v * 0.60,
        "divide_by_one_hundred" or "old_leech_percent" => v / 100,
        "divide_by_one_hundred_2dp" => Math.Round(v / 100, 2),
        "divide_by_one_hundred_2dp_if_required" => v / 100,
        "divide_by_one_thousand" => v / 1000,
        "divide_by_ten" or "deciseconds_to_seconds" or "locations_to_metres" => v / 10,
        "divide_by_ten_0dp" => Math.Round(v / 10),
        "divide_by_ten_1dp" => Math.Round(v / 10, 1),
        "divide_by_ten_1dp_if_required" => v / 10,
        "divide_by_two_0dp" => Math.Round(v / 2),
        "divide_by_five" => v / 5,
        "divide_by_six" => v / 6,
        "divide_by_twelve" => v / 12,
        "per_minute_to_per_second" or "per_minute_to_per_second_2dp_if_required" => v / 60,
        "per_minute_to_per_second_0dp" => Math.Round(v / 60),
        "per_minute_to_per_second_1dp" => Math.Round(v / 60, 1),
        "per_minute_to_per_second_2dp" => Math.Round(v / 60, 2),
        "permyriad_per_minute_to_%_per_second" => v / 6000,
        "milliseconds_to_seconds" or "milliseconds_to_seconds_2dp_if_required" => v / 1000,
        "milliseconds_to_seconds_0dp" => Math.Round(v / 1000),
        "milliseconds_to_seconds_1dp" => Math.Round(v / 1000, 1),
        "milliseconds_to_seconds_2dp" => Math.Round(v / 1000, 2),
        _ => v,
    };

    static string Num(double v, bool sign)
    {
        string s = v == Math.Floor(v) ? ((long)v).ToString() : v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        return sign && v > 0 ? "+" + s : s;
    }

    static StatDescriptions? _descriptions;
    static bool _descriptionsTried;

    static StatDescriptions? Descriptions()
    {
        if (_descriptionsTried) return _descriptions;
        _descriptionsTried = true;
        try { _descriptions = StatDescriptions.Load(); }
        catch (Exception) { _descriptions = null; }
        return _descriptions;
    }

    static StatDescriptions? _cnDescriptions;
    static bool _cnTried;

    /// <summary>The Traditional Chinese descriptions (data/stat-descriptions-cn.txt, generated from the client's
    /// stat_descriptions.txt by Tools/make_stat_desc_cn.py — same file syntax, so this reuses the parser).</summary>
    static StatDescriptions? CnDescriptions()
    {
        if (_cnTried) return _cnDescriptions;
        _cnTried = true;
        try
        {
            string file = Path.Combine(Environment.CurrentDirectory, "data", "stat-descriptions-cn.txt");
            _cnDescriptions = StatDescriptions.Parse(File.ReadLines(file));
        }
        catch (Exception) { _cnDescriptions = null; }
        return _cnDescriptions;
    }
}
