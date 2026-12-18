using System.Globalization;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using GameServer.Modules.Atlas;

namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>
/// What the nodes do to Maps (PLAN.md §4.2). When a player opens an Atlas Map, <see cref="OnMapOpening"/> reads the
/// opener's state once and fixes the run's share: activation effects change the opening itself (modifiers removed or
/// added, the map kept), and the stats the nodes give are written into the run's content data by name.
/// <see cref="OnMapAtlas"/> adds those stats to the run's Atlas stats each time its area stats are built, the way an
/// Atlas passive's do. Only the opener's Atlas Ascendancy applies; a change takes effect on the next Map.
/// </summary>
internal sealed class AscEffects
{
    /// <summary>Content data key: the opener's effective node Ids, '|' separated (for logs and later checks).</summary>
    public const string NodesKey = "atlasascendancy.nodes";
    /// <summary>Content data key: the run's stats, <c>name=value</c> pairs separated by ';'.</summary>
    public const string StatsKey = "atlasascendancy.stats";

    const string RegularMapBase = "Metadata/Items/Maps/MapKeyTier";
    /// <summary>poewiki "Map": a non-unique unidentified map gives 30% increased item quantity (as the device adds it).</summary>
    const int UnidentifiedMapQuantity = 30;

    readonly IModContext _mod;
    readonly AscDefinitions _defs;

    AscEffects(IModContext mod, AscDefinitions defs)
    {
        _mod = mod;
        _defs = defs;
    }

    /// <summary>Checks that the client knows every stat the definitions name; a typo stops the mod from loading.</summary>
    public static AscEffects Create(IModContext mod, AscDefinitions defs)
    {
        var unknown = defs.StatNames().Where(name => !global::Program.Stats.Has(name)).ToList();
        if (unknown.Count > 0)
            throw new InvalidDataException($"definitions.json names stats the client does not have: {string.Join(", ", unknown)}");
        return new AscEffects(mod, defs);
    }

    static int FirstMapIndex(IReadOnlyList<MapDevice.Slot> slots)
    {
        for (int i = 0; i < slots.Count; i++)
            if (slots[i].IsMap) return i;
        return -1;
    }

    /// <summary>GameEvents.MapOpening: applies the opener's effective nodes to an Atlas Map activation.</summary>
    public void OnMapOpening(MapOpening request)
    {
        if (request.Opening is not { } opening || request.Campaign || !opening.Area.UsesAtlas) return;
        int mapIndex = FirstMapIndex(request.Slots);
        if (mapIndex < 0) return;
        var player = request.Player;
        if (!AscService.HasAtlas(player)) return;

        var read = AscStore.Read(global::Program.WorldOf(player).AccountData.Get(AscStore.Key));
        var state = read.State;
        if (!AscRules.Unlocked(state)) return;
        var nodes = AscRules.EffectiveNodes(_defs, state, global::Game.AtlasActivePreset(player));
        if (nodes.Count == 0) return;

        var slot = request.Slots[mapIndex];
        var mods = opening.Mods;
        var stats = new Dictionary<string, int>(StringComparer.Ordinal);
        void AddStats(IReadOnlyDictionary<string, int> add, int times)
        {
            foreach (var (name, value) in add)
                stats[name] = (int)Math.Clamp((long)stats.GetValueOrDefault(name) + (long)value * times, int.MinValue, int.MaxValue);
        }
        foreach (var node in nodes) AddStats(node.Stats, 1);

        List<string> notes = [];
        // The opening's own modifiers first (removed, then added), so the counts below see the map as it opens.
        foreach (var effect in Effects(nodes, AscEffectKind.RemoveMapStats))
        {
            int removed = 0;
            (mods, removed) = RemoveStats(mods, effect.Remove);
            if (removed > 0) notes.Add($"removed {removed} modifier stat(s)");
        }
        // A unique map keeps its fixed modifiers.
        foreach (var effect in Effects(nodes, AscEffectKind.ExtraMapMod))
        {
            if (slot.Rarity == ItemRarity.Unique) break;
            int added;
            (mods, added) = AddRandomMods(player, opening, slot, mods, effect.Value);
            if (added > 0) notes.Add($"added {added} modifier(s)");
        }
        foreach (var effect in Effects(nodes, AscEffectKind.PerCorruptedImplicit))
        {
            int implicits = slot.Corrupted ? slot.Mods.Count(IsCorruptionImplicit) : 0;
            if (implicits == 0) continue;
            AddStats(effect.Stats, implicits);
            notes.Add($"{implicits} corrupted implicit(s)");
        }
        foreach (var effect in Effects(nodes, AscEffectKind.ManyExplicitMods))
        {
            if (mods.ExplicitMods.Count < effect.Value) continue;
            AddStats(effect.Stats, 1);
            notes.Add($"{mods.ExplicitMods.Count} explicit modifiers");
        }
        IReadOnlyList<int>? consume = null;
        foreach (var effect in Effects(nodes, AscEffectKind.KeepMap))
        {
            if (KeepMap(request, opening, mapIndex, slot, effect.Value, ref mods) is not { } kept) continue;
            consume = kept;
            notes.Add("map kept");
            break;
        }

        var content = opening.ContentData?.ToDictionary() ?? new Dictionary<string, string>(StringComparer.Ordinal);
        content[NodesKey] = string.Join('|', nodes.Select(n => n.Id));
        content[StatsKey] = FormatStats(stats);
        // Everything is computed: change the request last, all of it or nothing.
        request.Opening = opening with { Mods = mods, ContentData = content };
        if (consume is not null) request.ConsumeSlots = consume;
        _mod.Log($"{AscService.Who(player)}: {nodes[0].Ascendancy.Key} on {opening.Area.Id}: {nodes.Count} node(s), " +
            $"stats [{content[StatsKey]}]{(notes.Count > 0 ? ", " + string.Join(", ", notes) : "")}");
    }

    static IEnumerable<AscEffect> Effects(IReadOnlyList<AscNode> nodes, AscEffectKind kind) =>
        nodes.Select(n => n.Effect).OfType<AscEffect>().Where(e => e.Kind == kind);

    /// <summary>An implicit a Vaal Orb gave (Mods.dat GenerationType 5), not one the map came with (influence, blight).</summary>
    static bool IsCorruptionImplicit(ItemMod mod) => mod.Section == ModSection.Implicit
        && global::Program.Items.Mods.ByHash(mod.Hash)?.GenerationType == ItemRolls.CorruptedImplicit;

    /// <summary>GameHooks.MapAtlas: adds the stats the opener's nodes gave the run. Pure (it runs for the area stats and
    /// again for the shown stats).</summary>
    public static void OnMapAtlas(string? league, MapDevice.Run run, IReadOnlyList<AtlasPassives.Node> nodes, Dictionary<uint, int> atlas)
    {
        if (run.ContentData is not { } data || !data.TryGetValue(StatsKey, out string? text)) return;
        foreach (var (name, value) in ParseStats(text))
            if (global::Program.Stats.Key(name) is uint id)
                atlas[id] = (int)Math.Clamp((long)atlas.GetValueOrDefault(id) + value, int.MinValue, int.MaxValue);
    }

    internal static string FormatStats(IReadOnlyDictionary<string, int> stats) =>
        string.Join(';', stats.Where(kv => kv.Value != 0).OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => $"{kv.Key}={kv.Value.ToString(CultureInfo.InvariantCulture)}"));

    /// <summary>Reads <see cref="FormatStats"/> output; malformed pairs are skipped (saved runs outlive versions).</summary>
    internal static IEnumerable<(string Name, int Value)> ParseStats(string? text)
    {
        if (string.IsNullOrEmpty(text)) yield break;
        foreach (string pair in text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int eq = pair.LastIndexOf('=');
            if (eq <= 0 || eq == pair.Length - 1) continue;
            if (int.TryParse(pair.AsSpan(eq + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value) && value != 0)
                yield return (pair[..eq], value);
        }
    }

    /// <summary>The opening's modifiers without the given stats. A modifier keeps its place (and still counts) with
    /// whatever else it has; only the named stats go.</summary>
    static (MapMods Mods, int Removed) RemoveStats(MapMods mods, IReadOnlyList<string> names)
    {
        var ids = names.Select(n => global::Program.Stats.Key(n)).OfType<uint>().ToHashSet();
        if (ids.Count == 0) return (mods, 0);
        var sum = mods.Stats.ToDictionary();
        var explicitMods = new List<IReadOnlyDictionary<uint, int>>(mods.ExplicitMods.Count);
        int removed = 0;
        foreach (var mod in mods.ExplicitMods)
        {
            if (!mod.Keys.Any(ids.Contains))
            {
                explicitMods.Add(mod);
                continue;
            }
            var kept = new Dictionary<uint, int>();
            foreach (var (id, value) in mod)
            {
                if (!ids.Contains(id)) { kept[id] = value; continue; }
                removed++;
                int left = sum.GetValueOrDefault(id) - value;
                if (left == 0) sum.Remove(id); else sum[id] = left;
            }
            explicitMods.Add(kept);
        }
        if (removed == 0) return (mods, 0);
        return (Rebuild(mods, sum, explicitMods, mods.ExplicitModKinds), removed);
    }

    /// <summary>Rolls <paramref name="count"/> more explicit modifiers onto the map, as the Cartography Scarab of Risk
    /// does in the device.</summary>
    static (MapMods Mods, int Added) AddRandomMods(Player player, MapDevice.Opening opening, MapDevice.Slot slot, MapMods mods, int count)
    {
        if (global::Program.Items.ByHash(slot.TypeHash) is not { } mapType) return (mods, 0);
        var explicitMods = mods.ExplicitMods.ToList();
        var kinds = mods.ExplicitModKinds.ToList();
        var sum = mods.Stats.ToDictionary();
        var probe = ItemCatalog.Create(mapType) with { ItemLevel = (byte)Math.Clamp(opening.Area.Level, 1, 100), Rarity = ItemRarity.Rare };
        var rolled = global::Game.RollsFor(player).Roll(probe, ItemRarity.Rare, global::Game.AreaRng(player),
            shape: (count, Math.Max(1, (count + 1) / 2)));
        int added = 0;
        foreach (var mod in rolled.Mods.Where(m => m.Section == ModSection.Explicit).Take(count))
        {
            if (global::Program.Items.Mods.ByHash(mod.Hash) is not { } def) continue;
            var own = new Dictionary<uint, int>();
            for (int s = 0; s < def.Stats.Count && s < mod.Values.Count; s++)
            {
                if (mod.Values[s] == 0) continue;
                uint id = def.Stats[s].Id;
                own[id] = own.GetValueOrDefault(id) + mod.Values[s];
                sum[id] = sum.GetValueOrDefault(id) + mod.Values[s];
            }
            if (own.Count == 0) continue;
            explicitMods.Add(own);
            // Keep the kinds list parallel when it was (a flat opening may have none).
            if (kinds.Count == explicitMods.Count - 1) kinds.Add(def.GenerationType);
            added++;
        }
        return added == 0 ? (mods, 0) : (Rebuild(mods, sum, explicitMods, kinds), added);
    }

    static MapMods Rebuild(MapMods mods, IReadOnlyDictionary<uint, int> sum, IReadOnlyList<IReadOnlyDictionary<uint, int>> explicitMods,
        IReadOnlyList<int> kinds) => new(sum, mods.Quality)
    {
        ExplicitMods = explicitMods, ExplicitModKinds = kinds, Implicit = mods.Implicit, Fragments = mods.Fragments,
        FragmentCount = mods.FragmentCount, ScarabCount = mods.ScarabCount, ScarabKinds = mods.ScarabKinds,
        MapRarity = mods.MapRarity, Corrupted = mods.Corrupted, AtlasFamilies = mods.AtlasFamilies, ContentFlags = mods.ContentFlags,
    };

    /// <summary>Regular Atlas map areas: what <see cref="KeepMap"/> may keep.</summary>
    static bool IsRegularMapArea(ushort hash16) => AtlasProgress.Maps.Any(n =>
        n.IsNormalMap && !n.RequiresSpecificItem && !n.IsNightmareMap && !n.IsUniqueMap && n.AreaHashes.Contains(hash16));

    /// <summary>Rolls the chance not to consume the map: only a lone regular, non-unique map with nothing attached (no
    /// implicit, enchantment or other non-explicit modifier: influence, blight, corruption). Returns the slots to consume
    /// without the map, or null. The device would make an unidentified map's run unidentified only for a consumed map, so
    /// a kept one gets that here.</summary>
    static IReadOnlyList<int>? KeepMap(MapOpening request, MapDevice.Opening opening, int mapIndex, MapDevice.Slot slot, int chance, ref MapMods mods)
    {
        if (request.Slots.Count(s => s.IsMap) != 1
            || !slot.BaseId.StartsWith(RegularMapBase, StringComparison.Ordinal)
            || slot.Rarity == ItemRarity.Unique
            || slot.SourceItem?.ContentData is { Count: > 0 }
            || slot.Mods.Any(m => m.Section != ModSection.Explicit)
            || !IsRegularMapArea(opening.Area.Hash16))
            return null;
        var consume = request.ConsumeSlots ?? Enumerable.Range(0, request.Slots.Count).ToList();
        if (!consume.Contains(mapIndex)) return null;
        if (global::Game.AreaRng(request.Player).Next(100) >= chance) return null;

        var kept = consume.Where(i => i != mapIndex).ToList();
        if (!slot.Identified && mods.Get(Stat.MapIsUnidentified) == 0)
            mods = mods.WithFragmentStats(new Dictionary<uint, int>
            {
                [Stat.MapIsUnidentified] = 1,
                [Stat.MapUnscaledItemDropQuantityPlusPct] =
                    mods.Fragments.GetValueOrDefault(Stat.MapUnscaledItemDropQuantityPlusPct) + UnidentifiedMapQuantity,
            });
        return kept;
    }
}
