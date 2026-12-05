// Adapted from LocalExile feature/pob-import, 5394de0a. See NOTICE.md.
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

/// <summary>
/// Mods.dat (data/tables/Mods.json, loaded on first use): what the server needs to put mods on items
/// (Agents/docs/protocol/13-items.md §2a). The client identifies a mod by its HASH16 and counts its stats itself
/// (StatsKey1..8 up to the first empty one), so every <see cref="ItemMod"/> is built here with exactly that many values.
/// </summary>
sealed class ModCatalog(string folder = "data", bool ruthless = false)
{
    /// <summary>A stat of a mod: its client key (Stats.dat row + 1, the server's <see cref="Stat"/> constants) and
    /// Stats.dat Id, the Stat{n}Min / Stat{n}Max roll range, and Stats.dat IsLocal (the stat changes the item it is on,
    /// not the character). The same shape as the server's, so its linked item rules compile unchanged.</summary>
    public sealed record ModStat(uint Id, string Name, int Min, int Max, bool Local = false, bool Scalable = true);

    /// <summary>A Mods.dat row. GenerationType 1 prefix, 2 suffix, 3 unique / base implicit, 10 enchantment …;
    /// Domain 1 items.</summary>
    /// <summary>A Mods.dat row. Rolling (ItemRolls): SpawnWeights is the (Tags.dat Id, weight) list where the first tag the
    /// item has decides, GenerationWeights multiply that by weight / 100, Families exclude each other on one item.</summary>
    public sealed record Mod(int Row, string Id, ushort Hash, string Name, int Domain, int GenerationType, int Level,
        IReadOnlyList<ModStat> Stats)
    {
        public IReadOnlyList<int> Families { get; init; } = [];
        public IReadOnlyList<(string Tag, int Weight)> SpawnWeights { get; init; } = [];
        public IReadOnlyList<(string Tag, int Weight)> GenerationWeights { get; init; } = [];
        public bool EssenceOnly { get; init; }
        /// <summary>ModType.dat's Name for ModTypeKey: the Harvest conversion groups (ColdResistance, FireDamage …).</summary>
        public string ModType { get; init; } = "";
        public IReadOnlySet<string> Tags { get; init; } = new HashSet<string>();
        /// <summary>What a mod does beyond its stats (monster mods: MonsterModCatalog): its BuffTemplates row (an aura or
        /// buff, BuffTemplate1), the monster it leaves on death (MonsterOnDeath) and its granted skills
        /// (GrantedEffectsPerLevelKeys).</summary>
        public int? BuffTemplate { get; init; }
        public string MonsterOnDeath { get; init; } = "";
        public int GrantedEffects { get; init; }
        public bool Unscalable { get; init; }

        /// <summary>The weight for an item with these tags: the first spawn tag it has, times the first generation tag
        /// it has / 100; 0 when no spawn tag matches.</summary>
        public int WeightFor(IReadOnlySet<string> tags)
        {
            int weight = SpawnWeights.FirstOrDefault(w => tags.Contains(w.Tag)).Weight;
            if (weight > 0 && GenerationWeights.FirstOrDefault(w => tags.Contains(w.Tag)) is { Tag: not null } g) weight = weight * g.Weight / 100;
            return weight;
        }

        /// <summary>An enchantment: GenerationType 10, or a 3.29 talisman enchantment. The client keeps those as
        /// GenerationType 3 rows whose only marker is the TalismanEnchant Id; they belong in the enchant list, which
        /// Eyes of the Greatwolf's local_enchant_stat_magnitude_+% scales.</summary>
        public bool Enchantment => GenerationType == 10 || TalismanEnchantment;
        public bool TalismanEnchantment => GenerationType == 3 && Id.StartsWith("TalismanEnchant", StringComparison.Ordinal);

        /// <summary>A 3.29 vestigial implicit: the Divergent copy of a unique modifier that a Crystal of Permutation leaves on
        /// the unique it makes. The Id is the client's only marker; such a mod appears nowhere else.</summary>
        public bool Vestigial => GenerationType == 3 && Id.StartsWith("Divergent", StringComparison.Ordinal);

        /// <summary>The list a mod goes into when nothing else says so: prefixes and suffixes are explicit,
        /// enchantments enchants, everything else (base implicits, corruptions …) implicit.</summary>
        public ModSection DefaultSection => Enchantment ? ModSection.Enchant : GenerationType is 1 or 2 ? ModSection.Explicit : ModSection.Implicit;

        /// <summary>The mod with a value per stat rolled in its range.</summary>
        public ItemMod Roll(ModSection section, Random random) =>
            new(section, Hash, [.. Stats.Select(s => random.Next(Math.Min(s.Min, s.Max), Math.Max(s.Min, s.Max) + 1))]);

        /// <summary>The mod with these values: missing ones are rolled, extra ones dropped (the client reads exactly one
        /// per stat).</summary>
        public ItemMod With(ModSection section, IReadOnlyList<int> values, Random random)
        {
            var rolled = Roll(section, random).Values;
            return new(section, Hash, [.. rolled.Select((v, i) => i < values.Count ? values[i] : v)]);
        }

        public override string ToString() => $"{Id} (row {Row})";
    }

    private readonly Lazy<(List<Mod> Rows, Dictionary<ushort, Mod> ByHash, Dictionary<string, Mod> ById)> _mods = new(() => Load(folder, ruthless));

    public bool Loaded => _mods.Value.Rows.Count > 0;

    public Mod? Row(int row) => row >= 0 && row < _mods.Value.Rows.Count ? _mods.Value.Rows[row] : null;

    public Mod? ByHash(ushort hash) => _mods.Value.ByHash.GetValueOrDefault(hash);

    public Mod? ById(string id) => _mods.Value.ById.GetValueOrDefault(id);

    public IReadOnlyList<Mod> All => _mods.Value.Rows;

    /// <summary>A mod by row number, exact Id (any case), then the first Id that contains the text.</summary>
    public Mod? Find(string query)
    {
        if (int.TryParse(query, out int row)) return Row(row);
        return ById(query) ?? _mods.Value.Rows.FirstOrDefault(m => m.Id.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>"SpellDamageOnWeaponImplicitWand1 implicit: spell_damage_+% 10" for logs and /mods.</summary>
    public string Describe(ItemMod m) => ByHash(m.Hash) is { } mod
        ? $"{mod.Id} {m.Section.ToString().ToLowerInvariant()}: " + string.Join(", ", mod.Stats.Select((s, i) => $"{s.Name} {(i < m.Values.Count ? m.Values[i] : 0)}"))
        : $"0x{m.Hash:x4} {m.Section.ToString().ToLowerInvariant()}: {string.Join(", ", m.Values)}";

    private static (List<Mod>, Dictionary<ushort, Mod>, Dictionary<string, Mod>) Load(string folder, bool ruthless)
    {
        string path = Path.Combine(folder, "tables", "Mods.json"), statsPath = Path.Combine(folder, "tables", "Stats.json"),
            tagsPath = Path.Combine(folder, "tables", "Tags.json"), modTypePath = Path.Combine(folder, "tables", "ModType.json");
        var rows = new List<Mod>();
        if (!NativeData.Exists(path) || !NativeData.Exists(statsPath)) return (rows, [], []);
        List<(string Id, bool Local, bool Scalable)> stats;
        using (var s = NativeData.Read(statsPath))
            stats = [.. s.RootElement.EnumerateArray().Select(r => (r.GetProperty("Id").GetString() ?? "", r.GetProperty("IsLocal").GetBoolean(), r.GetProperty("IsScalable").GetBoolean()))];
        // The linked server rules name stats by the generated keys (Stat.g.cs): they must be this table's, as the
        // Gateway checks at startup (StatCatalog.Checksum).
        ulong checksum = 0xcbf29ce484222325;
        foreach (byte b in System.Text.Encoding.UTF8.GetBytes(string.Join('\n', stats.Select(s => s.Id)))) checksum = (checksum ^ b) * 0x100000001b3;
        if (checksum != Stat.Checksum)
            throw new InvalidDataException("The client's Stats table differs from the server's Stat.g.cs; build the converter against the LocalExile checkout whose data it reads.");
        List<string> modTypes = [];
        if (NativeData.Exists(modTypePath))
            using (var t = NativeData.Read(modTypePath))
                modTypes = [.. t.RootElement.EnumerateArray().Select(r => r.GetProperty("Name").GetString() ?? "")];
        List<string> tags = [];
        if (NativeData.Exists(tagsPath))
            using (var t = NativeData.Read(tagsPath))
                tags = [.. t.RootElement.EnumerateArray().Select(r => r.GetProperty("Id").GetString() ?? "")];
        List<(string, int)> Weights(JsonElement r, string keys, string values) =>
            [.. r.GetProperty(keys).EnumerateArray().Zip(r.GetProperty(values).EnumerateArray(),
                (k, v) => (k.GetInt32() < tags.Count ? tags[k.GetInt32()] : $"#{k.GetInt32()}", v.GetInt32()))];
        using var d = NativeData.Read(path);
        foreach (var r in d.RootElement.EnumerateArray())
        {
            bool alternate = ruthless && r.TryGetProperty("HasHardmodeStatValues", out var hardmode) && hardmode.GetBoolean();
            string suffix = alternate ? "Hardmode" : "";
            // The client's stat iterator (0x142430710) stops at the first empty key, so the count does too.
            var modStats = new List<ModStat>();
            for (int i = 1; i <= 8; i++)
            {
                if (r.GetProperty($"StatsKey{i}") is not { ValueKind: JsonValueKind.Number } k) break;
                int key = k.GetInt32();
                var (statId, local, scalable) = key < stats.Count ? stats[key] : ($"#{key}", false, false);
                // Explicit zero is meaningful (for example disabled boss rarity bonuses); it must not fall back.
                modStats.Add(new((uint)key + 1, statId, r.GetProperty($"Stat{i}Min{suffix}").GetInt32(), r.GetProperty($"Stat{i}Max{suffix}").GetInt32(), local, scalable));
            }
            rows.Add(new Mod(rows.Count, r.GetProperty("Id").GetString() ?? "", (ushort)r.GetProperty("HASH16").GetInt32(),
                r.GetProperty("Name").GetString() ?? "", r.GetProperty("Domain").GetInt32(), r.GetProperty("GenerationType").GetInt32(),
                r.GetProperty("Level").GetInt32(), modStats)
            {
                Families = [.. r.GetProperty("Families").EnumerateArray().Select(f => f.GetInt32())],
                SpawnWeights = Weights(r, "SpawnWeight_TagsKeys", "SpawnWeight_Values"),
                GenerationWeights = Weights(r, "GenerationWeight_TagsKeys", "GenerationWeight_Values"),
                EssenceOnly = r.GetProperty("IsEssenceOnlyModifier").GetBoolean(),
                ModType = r.TryGetProperty("ModTypeKey", out var modType) && modType.ValueKind == JsonValueKind.Number &&
                    modType.GetInt32() is int mt && mt >= 0 && mt < modTypes.Count ? modTypes[mt] : "",
                BuffTemplate = r.TryGetProperty("BuffTemplate1", out var buff) && buff.ValueKind == JsonValueKind.Number ? buff.GetInt32() : null,
                MonsterOnDeath = r.TryGetProperty("MonsterOnDeath", out var death) ? death.GetString() ?? "" : "",
                GrantedEffects = r.TryGetProperty("GrantedEffectsPerLevelKeys", out var granted) ? granted.GetArrayLength() : 0,
                Unscalable = r.TryGetProperty("IsUnscalable", out var unscalable) && unscalable.GetBoolean(),
                Tags = new[] { "TagsKeys", "ImplicitTagsKeys" }
                    .Where(key => r.TryGetProperty(key, out _))
                    .SelectMany(key => r.GetProperty(key).EnumerateArray().Select(k => k.GetInt32()))
                    .Where(k => k >= 0 && k < tags.Count).Select(k => tags[k]).ToHashSet(),
            });
        }
        var byHash = new Dictionary<ushort, Mod>();
        var byId = new Dictionary<string, Mod>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in rows) { byHash.TryAdd(m.Hash, m); byId.TryAdd(m.Id, m); }
        return (rows, byHash, byId);
    }
}
