using GameServer.Core.Protocol.Instance;
using GameServer.Core;

/// <summary>
/// The best map /item_all map rare and corrupt make of a base: identified, item level 84, its affixes the set that gives the
/// most reward together (quantity times pack size, then currency, scarabs, maps and rarity: see <see cref="Weight"/>), each
/// at the top of its range, and 20% quality of the chosen kind. A tier-16 map and the Nightmare Map carry the Originator's
/// implicit, which opens the tier-17 affixes. Corrupt: four prefixes and four suffixes on every base and the corruption
/// implicit worth the most, which the game never gives together with eight affixes: a development map, not a drop.
/// </summary>
static class MapRolls
{
    internal const byte ItemLevel = 84;
    const byte Quality = 20;

    /// <summary>The map quality kinds, by the word that picks one: the AlternateQualityTypes Id (null is the plain quality
    /// the map device counts as quantity).</summary>
    internal static readonly (string Word, string? Id, string Label)[] Qualities =
    [
        ("quantity", null, "quantity"),
        ("rarity", "MapRarityQuality", "rarity"),
        ("pack", "MapPackSizeQuality", "pack size"),
        ("currency", "MapCurrencyQuality", "currency"),
        ("scarab", "MapScarabQuality", "scarabs"),
        ("div", "MapDivinationCardQuality", "divination cards"),
    ];

    internal static int? QualityOf(string word) => word.ToLowerInvariant() switch
    {
        "quantity" or "quant" or "iiq" => 0,
        "rarity" or "iir" => 1,
        "pack" or "packsize" or "pack_size" => 2,
        "currency" => 3,
        "scarab" or "scarabs" => 4,
        "div" or "divination" or "cards" => 5,
        _ => null,
    };

    // What a map's reward stats come to: the kind each counts towards (quantity, pack size, rarity, currency, scarabs, maps,
    // more magic and rare packs, experience) and how much a kind weighs. The loot of a map grows with quantity times pack
    // size (more monsters, each dropping more), so the set of affixes is scored as a product: the sum of each kind's
    // weight times ln(1 + its total). That spreads the affixes over the kinds instead of stacking one; a stat not named
    // counts nothing, so a mod that only makes the map harder is never chosen for itself.
    enum Kind { Quantity, PackSize, Rarity, Currency, Scarab, Maps, Packs, Experience }

    static readonly double[] Weight = [1, 1, 0.3, 0.5, 0.5, 0.5, 0.2, 0.1];

    static Kind? KindOf(string stat) => stat switch
    {
        "map_item_drop_quantity_+%" or "map_implicit_item_drop_quantity_+%" or "map_unscaled_item_drop_quantity_+%" => Kind.Quantity,
        "map_pack_size_+%" or "map_implicit_pack_size_+%" or "map_unscaled_pack_size_+%" => Kind.PackSize,
        "map_item_drop_rarity_+%" or "map_implicit_item_drop_rarity_+%" => Kind.Rarity,
        "map_currency_drop_chance_+%_final_from_uber_mod" => Kind.Currency,
        "map_scarab_drop_chance_+%_final_from_uber_mod" => Kind.Scarab,
        "map_map_item_drop_chance_+%_final_from_uber_mod" => Kind.Maps,
        "map_number_of_magic_packs_+%" or "map_number_of_rare_packs_+%" => Kind.Packs,
        "map_experience_gain_+%" => Kind.Experience,
        _ => null,
    };

    // The reward totals of affixes (times the explicit mod effect, in percent) and other mods.
    static double[] Totals(IEnumerable<ModCatalog.Mod> explicits, int effect, IEnumerable<ModCatalog.Mod> others)
    {
        var totals = new double[Weight.Length];
        void Add(ModCatalog.Mod mod, double factor)
        {
            var max = mod.MaxValues();
            for (int i = 0; i < max.Count; i++)
                if (KindOf(mod.Stats[i].Name) is Kind k) totals[(int)k] += max[i] * factor;
        }
        foreach (var mod in explicits) Add(mod, (100 + effect) / 100.0);
        foreach (var mod in others) Add(mod, 1);
        return totals;
    }

    static double Objective(double[] totals) =>
        totals.Select((t, k) => Weight[k] * Math.Log(1 + Math.Max(-99, t) / 100.0)).Sum();

    static double Objective(IEnumerable<ModCatalog.Mod> explicits) => Objective(Totals(explicits, 0, []));

    // A set of affixes the item can have: at most perSide prefixes and suffixes, no two of one mod family, each allowed by
    // the ones already there.
    static bool Fits(List<ModCatalog.Mod> chosen, ModCatalog.Mod mod, int perSide, IReadOnlySet<string> tags) =>
        !chosen.Contains(mod) && chosen.Count(m => m.GenerationType == mod.GenerationType) < perSide
        && !chosen.Any(m => m.Families.Any(mod.Families.Contains)) && mod.CanGenerateWith(tags, chosen);

    // The affixes worth the most together by score: each next one the best addition, then single swaps while any raises
    // the score.
    static List<ModCatalog.Mod> Choose(IReadOnlyList<ModCatalog.Mod> pool, int perSide, IReadOnlySet<string> tags,
        Func<IEnumerable<ModCatalog.Mod>, double> score)
    {
        var chosen = new List<ModCatalog.Mod>();
        while (chosen.Count < 2 * perSide
               && pool.Where(m => Fits(chosen, m, perSide, tags)).MaxBy(m => score([.. chosen, m])) is { } next)
            chosen.Add(next);
        for (int pass = 0; pass < 50; pass++)
        {
            double now = score(chosen);
            bool better = false;
            for (int i = 0; i < chosen.Count && !better; i++)
            {
                var rest = chosen.Where((_, j) => j != i).ToList();
                if (pool.Where(m => Fits(rest, m, perSide, tags)).MaxBy(m => score([.. rest, m])) is { } swap
                    && score([.. rest, swap]) > now + 1e-9)
                { chosen = [.. rest, swap]; better = true; }
            }
            if (!better) break;
        }
        // Prefixes first, as the game lists them.
        return [.. chosen.OrderBy(m => m.GenerationType)];
    }

    // How far below the best set's score another set of affixes may be and still count as keeping the rewards: 0.08 is
    // about 8% less of the weighted product of quantity, pack size and the rest.
    const double Tolerance = 0.08;

    // Different sets of affixes for one base, the best first: each next one chosen from a random part of the pool (a third
    // left out) with the kinds weighed a little differently, kept when its true score is within Tolerance of the best and
    // it is not a set already found.
    static List<List<ModCatalog.Mod>> Sets(IReadOnlyList<ModCatalog.Mod> pool, int perSide, IReadOnlySet<string> tags, int count, Random rng)
    {
        var vectors = pool.ToDictionary(m => m, m => Totals([m], 0, []));
        double Score(IEnumerable<ModCatalog.Mod> mods, double[] weight)
        {
            var t = new double[Weight.Length];
            foreach (var m in mods) { var v = vectors[m]; for (int k = 0; k < t.Length; k++) t[k] += v[k]; }
            double sum = 0;
            for (int k = 0; k < t.Length; k++) sum += weight[k] * Math.Log(1 + Math.Max(-99, t[k]) / 100.0);
            return sum;
        }
        var best = Choose(pool, perSide, tags, m => Score(m, Weight));
        double top = Score(best, Weight);
        var sets = new List<List<ModCatalog.Mod>> { best };
        var seen = new HashSet<string> { Key(best) };
        for (int attempt = 0; sets.Count < count && attempt < count * 3; attempt++)
        {
            var part = pool.Where(_ => rng.NextDouble() >= 1 / 3.0).ToList();
            var weight = Weight.Select(w => w * (0.6 + 0.8 * rng.NextDouble())).ToArray();
            var set = Choose(part, perSide, tags, m => Score(m, weight));
            if (set.Count == best.Count && Score(set, Weight) >= top - Tolerance && seen.Add(Key(set))) sets.Add(set);
        }
        return sets;
        static string Key(List<ModCatalog.Mod> set) => string.Join(",", set.Select(m => m.Id).Order(StringComparer.Ordinal));
    }

    static ItemMod Top(ModCatalog.Mod mod, ModSection section) => new(section, mod.Hash, [.. mod.MaxValues()]);

    /// <summary>The map of this base at its best: rare with six affixes, or with <paramref name="corrupt"/> eight and the
    /// best corruption implicit. <paramref name="guardian"/> is the implicit that makes it a conqueror's or an elder
    /// guardian's map (MapConquerorContainsBossN, MapElderContainsBossN), on a tier-16 map as the server drops them. Null
    /// with why when the base has no affixes to roll.</summary>
    internal static Item? Best(Player player, ItemCatalog.BaseType type, bool corrupt, int quality, out string? why,
        ModCatalog.Mod? guardian = null) =>
        Variants(player, type, corrupt, quality, 1, out why, guardian) is [var best, ..] ? best : null;

    /// <summary>Up to <paramref name="count"/> maps of this base with different affixes (<see cref="Sets"/>), each scoring
    /// within <see cref="Tolerance"/> of the best map (which comes first); fewer when the base has fewer such sets. Empty
    /// with why when the base has no affixes to roll.</summary>
    internal static List<Item> Variants(Player player, ItemCatalog.BaseType type, bool corrupt, int quality, int count, out string? why,
        ModCatalog.Mod? guardian = null)
    {
        why = null;
        var catalog = ItemsFor(player);
        var rolls = RollsFor(player);
        var item = ItemCatalog.Create(type) with { ItemLevel = ItemLevel };
        if (guardian is not null) item = item with { Mods = [Top(guardian, ModSection.Implicit), .. item.Mods] };
        int? tier = catalog.Stash.MapTier(type.Hash);
        if ((tier >= 16 || type.Tags.Contains("uber_tier_map")) && catalog.Mods.ById("MapZanaInfluenced") is { } originator)
            item = item with { Mods = [.. item.Mods, Top(originator, ModSection.Implicit)] };
        // Rolled first for the rare name and the rarity; the affixes are then replaced.
        item = rolls.Roll(item, ItemRarity.Rare, Random.Shared);
        var pool = rolls.Pool(type, item).Select(p => p.Mod).Where(m => m.GenerationType is 1 or 2)
            .OrderBy(m => m.Id, StringComparer.Ordinal).ToList();
        if (pool.Count == 0) { why = "no affixes roll on it"; return []; }
        var baseImplicits = item.Mods.Where(m => m.Section != ModSection.Explicit).ToList();
        var corruptions = corrupt ? rolls.CorruptedImplicitPool(type, ItemLevel).Select(p => p.Mod).ToList() : [];
        byte? alternate = Qualities[quality].Id is { } id ? AlternateQuality(catalog, id) : null;
        var maps = new List<Item>();
        foreach (var chosen in Sets(pool, corrupt ? 4 : 3, type.Tags, Math.Max(1, count), Random.Shared))
        {
            var implicits = baseImplicits.ToList();
            if (corrupt)
            {
                // The corruption implicit worth the most: one of its own (more quantity, rarity or pack size) or more
                // effect of all the affixes.
                double Value(ModCatalog.Mod m)
                {
                    int effect = m.MaxValues().Where((_, i) => m.Stats[i].Name == "local_explicit_mod_effect_+%").Sum();
                    return Objective(Totals(chosen, effect, [m]));
                }
                double without = Objective(chosen);
                if (corruptions.MaxBy(Value) is { } best && Value(best) > without)
                    implicits.Add(Top(best, ModSection.Implicit));
            }
            maps.Add(item with
            {
                Mods = [.. implicits, .. chosen.Select(m => Top(m, ModSection.Explicit))],
                Identified = true,
                Corrupted = corrupt,
                Quality = Quality,
                AlternateQualityType = alternate,
            });
        }
        return maps;
    }

    // The AlternateQualityTypes row of a map quality kind, by its Id.
    static byte? AlternateQuality(ItemCatalog catalog, string id)
    {
        if (!ClientTables.Has("AlternateQualityTypes")) return null;
        int row = 0;
        foreach (var r in ClientTables.Table("AlternateQualityTypes"))
        {
            if (r.Text("Id") == id) return catalog.IsAlternateQuality((byte)row) ? (byte)row : null;
            row++;
        }
        return null;
    }

    /// <summary>What a map's affixes and quality add up to, for the reply: quantity, rarity and pack size.</summary>
    internal static string Summary(ItemCatalog catalog, Item item)
    {
        var explicits = new List<ModCatalog.Mod>();
        var others = new List<ModCatalog.Mod>();
        int effect = 0;
        foreach (var on in item.Mods)
        {
            if (catalog.Mods.ByHash(on.Hash) is not { } mod) continue;
            (on.Section == ModSection.Explicit ? explicits : others).Add(mod);
            for (int i = 0; i < mod.Stats.Count && i < on.Values.Count; i++)
                if (mod.Stats[i].Name == "local_explicit_mod_effect_+%") effect += on.Values[i];
        }
        var t = Totals(explicits, effect, others);
        string Part(Kind k, string name) => t[(int)k] > 0 ? $", {t[(int)k]:0}% {name}" : "";
        return $"{t[(int)Kind.Quantity]:0}% quantity{Part(Kind.PackSize, "pack size")}{Part(Kind.Rarity, "rarity")}"
            + $"{Part(Kind.Currency, "more currency")}{Part(Kind.Scarab, "more scarabs")}{Part(Kind.Maps, "more maps")}"
            + (effect > 0 ? $" (with {effect}% more affix effect)" : "");
    }
}
