using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>One passive of an Atlas ascendancy. <see cref="Id"/> is what saves hold; <see cref="Key"/> is the short chat
/// name (<c>a1</c>); <see cref="Links"/> are the node Ids it touches, both ways.</summary>
public sealed record AscNode(string Id, string Key, string Name, bool Start, IReadOnlyList<string> Text, string? PassiveSkillId)
{
    public IReadOnlySet<string> Links { get; internal set; } = new HashSet<string>(StringComparer.Ordinal);
    public AscAscendancy Ascendancy { get; internal set; } = null!;

    /// <summary>Stock map stats (Stats.dat names) the node adds to the Maps its owner opens, as an Atlas passive does.</summary>
    public IReadOnlyDictionary<string, int> Stats { get; init; } = new Dictionary<string, int>(StringComparer.Ordinal);

    /// <summary>What the node does to the Map Device activation itself, beyond stats.</summary>
    public AscEffect? Effect { get; init; }

    // A node and its ascendancy point at each other: compare, hash and print by Id so neither recurses.
    public bool Equals(AscNode? other) =>
        ReferenceEquals(this, other) || other is not null && string.Equals(Id, other.Id, StringComparison.Ordinal);
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Id);
    public override string ToString() => Id;
}

/// <summary>The kinds of activation effects a node can have.</summary>
public enum AscEffectKind
{
    /// <summary>The opened map's explicit modifiers lose the stats named in <see cref="AscEffect.Remove"/>.</summary>
    RemoveMapStats,
    /// <summary><see cref="AscEffect.Value"/>% chance the device does not consume a regular, non-unique map.</summary>
    KeepMap,
    /// <summary>The opened map gets <see cref="AscEffect.Value"/> additional random explicit modifiers.</summary>
    ExtraMapMod,
    /// <summary>A corrupted map adds <see cref="AscEffect.Stats"/> once per implicit modifier it has.</summary>
    PerCorruptedImplicit,
    /// <summary>A map with at least <see cref="AscEffect.Value"/> explicit modifiers adds <see cref="AscEffect.Stats"/>.</summary>
    ManyExplicitMods,
}

/// <summary>A node's activation effect (<see cref="AscEffectKind"/>).</summary>
public sealed record AscEffect(AscEffectKind Kind, int Value, IReadOnlyDictionary<string, int> Stats, IReadOnlyList<string> Remove);

/// <summary>One Atlas ascendancy: a start node and the passives around it.</summary>
public sealed record AscAscendancy(string Id, string Key, string Name, string Description, IReadOnlyList<AscNode> Nodes)
{
    public AscNode Start { get; internal set; } = null!;

    /// <summary>The name without a leading "The ", for chat ("Cartographer").</summary>
    public string ShortName => Name.StartsWith("The ", StringComparison.OrdinalIgnoreCase) ? Name[4..] : Name;

    // See AscNode: by Id, so the node and ascendancy references never recurse.
    public bool Equals(AscAscendancy? other) =>
        ReferenceEquals(this, other) || other is not null && string.Equals(Id, other.Id, StringComparison.Ordinal);
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Id);
    public override string ToString() => Id;
}

/// <summary>Points granted per condition and the cap.</summary>
public sealed record AscPoints(int AtlasComplete, int Voidstones, int Max);

/// <summary>Prices: one passive refund, and a change of ascendancy after the first.</summary>
public sealed record AscCosts(int RefundRespecPoints, int RefundGold, int SwitchOrbs, int SwitchGold);

/// <summary>The server's data for the mod (<c>definitions.json</c>), checked on load: a broken file fails the load
/// rather than playing with half the data.</summary>
public sealed class AscDefinitions
{
    public const int SupportedVersion = 1;
    const int MaxNodesPerAscendancy = 32;

    readonly Dictionary<string, AscNode> _nodes = new(StringComparer.Ordinal);

    public AscPoints Points { get; }
    public AscCosts Costs { get; }
    public IReadOnlyList<AscAscendancy> Ascendancies { get; }

    /// <summary>SHA-256 of the file's bytes (lowercase hex): ties a client's copy to the server's.</summary>
    public string Hash { get; }

    AscDefinitions(AscPoints points, AscCosts costs, IReadOnlyList<AscAscendancy> ascendancies, string hash)
    {
        Points = points;
        Costs = costs;
        Ascendancies = ascendancies;
        Hash = hash;
        foreach (var asc in ascendancies)
            foreach (var node in asc.Nodes)
                _nodes[node.Id] = node;
    }

    /// <summary>An ascendancy by exact Id (as saved).</summary>
    public AscAscendancy? ById(string? id) =>
        id is null ? null : Ascendancies.FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.Ordinal));

    /// <summary>A node by exact Id (as saved).</summary>
    public AscNode? NodeById(string? id) => id is not null && _nodes.TryGetValue(id, out var node) ? node : null;

    /// <summary>An ascendancy by what a player types: key, Id, name, or name without "The" (case does not matter).</summary>
    public AscAscendancy? FindAscendancy(string? text)
    {
        string t = Normalize(text);
        if (t.Length == 0) return null;
        return Ascendancies.FirstOrDefault(a =>
            Same(a.Key, t) || Same(a.Id, t) || Same(a.Name, t) || Same(a.ShortName, t));
    }

    /// <summary>A node of <paramref name="asc"/> by what a player types: key, Id or name (case does not matter).</summary>
    public static AscNode? FindNode(AscAscendancy asc, string? text)
    {
        string t = Normalize(text);
        if (t.Length == 0) return null;
        return asc.Nodes.FirstOrDefault(n => Same(n.Key, t) || Same(n.Id, t) || Same(n.Name, t));
    }

    static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    static string Normalize(string? text) =>
        string.Join(' ', (text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    public static AscDefinitions Load(string path) => Parse(File.ReadAllBytes(path));

    /// <summary>Reads and checks the file. Throws <see cref="FormatException"/> naming the first problem.</summary>
    public static AscDefinitions Parse(byte[] bytes)
    {
        DefinitionsFile file;
        try
        {
            file = JsonSerializer.Deserialize(bytes, AscDefinitionsJson.Default.DefinitionsFile)
                ?? throw new FormatException("definitions.json is empty");
        }
        catch (JsonException ex)
        {
            throw new FormatException($"definitions.json: {ex.Message}", ex);
        }

        if (file.Version != SupportedVersion)
            throw new FormatException($"definitions.json: version {file.Version} is not supported (expected {SupportedVersion})");

        var p = file.Points ?? throw new FormatException("definitions.json: points missing");
        if (p.AtlasComplete is < 0 or > 64 || p.Voidstones is < 0 or > 64 || p.Max is < 1 or > 64)
            throw new FormatException("definitions.json: points out of range (0-64, max 1-64)");
        var c = file.Costs ?? throw new FormatException("definitions.json: costs missing");
        if (c.RefundRespecPoints is < 0 or > ushort.MaxValue || c.RefundGold is < 0 || c.SwitchOrbs is < 0 or > 10_000 || c.SwitchGold is < 0)
            throw new FormatException("definitions.json: costs out of range");

        if (file.Ascendancies is not { Count: > 0 } ascList)
            throw new FormatException("definitions.json: no ascendancies");

        HashSet<string> ascIds = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> ascNames = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> nodeIds = new(StringComparer.OrdinalIgnoreCase);
        List<AscAscendancy> ascendancies = [];
        foreach (var a in ascList)
        {
            if (a is null) throw new FormatException("definitions.json: an ascendancy entry is null");
            string aid = Id(a.Id, "ascendancy id");
            string where = $"definitions.json: ascendancy {aid}";
            string key = Required(a.Key, $"{where}: key");
            string name = Required(a.Name, $"{where}: name");
            if (!IsKey(key)) throw new FormatException($"{where}: key '{key}' must be lowercase letters, digits or '_'");
            // One ascendancy's own id, key, name and short name may coincide; two ascendancies may share none of them.
            if (new[] { aid, key }.Distinct(StringComparer.OrdinalIgnoreCase).Any(x => !ascIds.Add(x)))
                throw new FormatException($"{where}: id or key used twice");
            var asc = new AscAscendancy(aid, key, name, a.Description ?? "", []);
            if (new[] { name, asc.ShortName }.Distinct(StringComparer.OrdinalIgnoreCase).Any(x => !ascNames.Add(x)))
                throw new FormatException($"{where}: name used twice");

            if (a.Nodes is not { Count: >= 2 } nodeList || nodeList.Count > MaxNodesPerAscendancy)
                throw new FormatException($"{where}: needs 2-{MaxNodesPerAscendancy} nodes");

            Dictionary<string, AscNode> byKey = new(StringComparer.Ordinal);
            List<AscNode> nodes = [];
            if (nodeList.Any(n => n is null)) throw new FormatException($"{where}: a node entry is null");
            foreach (var n in nodeList)
            {
                string nid = Id(n.Id, $"{where}: node id");
                string nkey = Required(n.Key, $"{where}: node {nid}: key");
                string nname = Required(n.Name, $"{where}: node {nid}: name");
                if (!IsKey(nkey)) throw new FormatException($"{where}: node {nid}: key '{nkey}' must be lowercase letters, digits or '_'");
                if (!nodeIds.Add(nid)) throw new FormatException($"{where}: node id {nid} used twice");
                if (byKey.ContainsKey(nkey)) throw new FormatException($"{where}: node key {nkey} used twice");
                var node = new AscNode(nid, nkey, nname, n.Start, (n.Text ?? []).Where(t => !string.IsNullOrWhiteSpace(t)).ToList(),
                    string.IsNullOrWhiteSpace(n.PassiveSkillId) ? null : n.PassiveSkillId)
                {
                    Ascendancy = null!,
                    Stats = StatsOf(n.Stats, $"{where}: node {nid}: stats"),
                    Effect = EffectOf(n.Effect, $"{where}: node {nid}: effect"),
                };
                byKey[nkey] = node;
                nodes.Add(node);
            }

            var starts = nodes.Where(n => n.Start).ToList();
            if (starts.Count != 1) throw new FormatException($"{where}: needs exactly one start node");

            // Links are undirected: a link listed on either side counts for both.
            Dictionary<string, HashSet<string>> links = nodes.ToDictionary(n => n.Id, _ => new HashSet<string>(StringComparer.Ordinal));
            for (int i = 0; i < nodeList.Count; i++)
            {
                string nid = nodes[i].Id; // trimmed, as built above
                foreach (string? target in nodeList[i].Links ?? [])
                {
                    if (target is null) throw new FormatException($"{where}: node {nid}: a link is null");
                    if (!byKey.TryGetValue(target.Trim(), out var other))
                        throw new FormatException($"{where}: node {nid}: link to unknown key '{target}'");
                    if (other.Id == nid) throw new FormatException($"{where}: node {nid} links to itself");
                    links[nid].Add(other.Id);
                    links[other.Id].Add(nid);
                }
            }

            asc = asc with { Nodes = nodes };
            asc.Start = starts[0];
            foreach (var node in nodes)
            {
                node.Links = links[node.Id];
                node.Ascendancy = asc;
            }

            // Every node must be reachable from the start, or it could never be allocated.
            HashSet<string> seen = [asc.Start.Id];
            Queue<string> queue = new([asc.Start.Id]);
            while (queue.TryDequeue(out var id))
                foreach (var next in links[id])
                    if (seen.Add(next)) queue.Enqueue(next);
            if (seen.Count != nodes.Count)
                throw new FormatException($"{where}: {nodes.Count - seen.Count} node(s) not reachable from the start");

            ascendancies.Add(asc);
        }

        var points = new AscPoints(p.AtlasComplete, p.Voidstones, p.Max);
        var costs = new AscCosts(c.RefundRespecPoints, c.RefundGold, c.SwitchOrbs, c.SwitchGold);
        return new AscDefinitions(points, costs, ascendancies, Convert.ToHexStringLower(SHA256.HashData(bytes)));
    }

    static string Required(string? value, string what) =>
        string.IsNullOrWhiteSpace(value) ? throw new FormatException($"{what} missing") : value.Trim();

    /// <summary>An id the client half can name in its messages (the bridge refuses longer ones).</summary>
    static string Id(string? value, string what) =>
        Required(value, what) is { Length: <= AtlasAscProtocol.MaxIdLength } id
            ? id
            : throw new FormatException($"{what} longer than {AtlasAscProtocol.MaxIdLength} characters");

    static bool IsKey(string key) => key.All(ch => ch is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_');

    /// <summary>A Stats.dat name as data holds it: lowercase letters, digits and <c>_ + % -</c>. Whether the client knows
    /// it is checked by the server side on load.</summary>
    static bool IsStatName(string name) =>
        name.Length is > 0 and <= 128 && name.All(ch => ch is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_' or '+' or '%' or '-');

    const int MaxStatValue = 1_000_000;

    static IReadOnlyDictionary<string, int> StatsOf(Dictionary<string, int>? stats, string where)
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (name, value) in stats ?? [])
        {
            if (!IsStatName(name)) throw new FormatException($"{where}: '{name}' is not a stat name");
            if (value == 0 || Math.Abs((long)value) > MaxStatValue) throw new FormatException($"{where}: {name} = {value} out of range");
            result[name] = value;
        }
        return result;
    }

    static AscEffect? EffectOf(EffectFile? e, string where)
    {
        if (e is null) return null;
        AscEffectKind kind = Required(e.Kind, $"{where}: kind") switch
        {
            "remove_map_stats" => AscEffectKind.RemoveMapStats,
            "keep_map" => AscEffectKind.KeepMap,
            "extra_map_mod" => AscEffectKind.ExtraMapMod,
            "per_corrupted_implicit" => AscEffectKind.PerCorruptedImplicit,
            "many_explicit_mods" => AscEffectKind.ManyExplicitMods,
            var other => throw new FormatException($"{where}: unknown kind '{other}'"),
        };
        var stats = StatsOf(e.Stats, $"{where}: stats");
        var remove = new List<string>();
        foreach (string? entry in e.Remove ?? [])
        {
            string name = entry?.Trim() ?? "";
            if (!IsStatName(name)) throw new FormatException($"{where}: remove: '{entry}' is not a stat name");
            if (!remove.Contains(name, StringComparer.Ordinal)) remove.Add(name);
        }
        bool ok = kind switch
        {
            AscEffectKind.RemoveMapStats => remove.Count > 0 && stats.Count == 0 && e.Value == 0,
            AscEffectKind.KeepMap => e.Value is >= 1 and <= 100 && stats.Count == 0 && remove.Count == 0,
            AscEffectKind.ExtraMapMod => e.Value is >= 1 and <= 3 && stats.Count == 0 && remove.Count == 0,
            AscEffectKind.PerCorruptedImplicit => stats.Count > 0 && e.Value == 0 && remove.Count == 0,
            AscEffectKind.ManyExplicitMods => e.Value is >= 1 and <= 20 && stats.Count > 0 && remove.Count == 0,
            _ => false,
        };
        if (!ok) throw new FormatException($"{where}: value, stats or remove do not fit kind '{e.Kind}'");
        return new AscEffect(kind, e.Value, stats, remove);
    }

    /// <summary>Every stat name the file uses (node stats, effect stats and removed stats), for the load check.</summary>
    public IEnumerable<string> StatNames() =>
        Ascendancies.SelectMany(a => a.Nodes).SelectMany(n => n.Stats.Keys
            .Concat(n.Effect?.Stats.Keys ?? []).Concat(n.Effect?.Remove ?? [])).Distinct(StringComparer.Ordinal);

    internal sealed record DefinitionsFile(int Version, PointsFile? Points, CostsFile? Costs, List<AscendancyFile>? Ascendancies);
    internal sealed record PointsFile(int AtlasComplete, int Voidstones, int Max);
    internal sealed record CostsFile(int RefundRespecPoints, int RefundGold, int SwitchOrbs, int SwitchGold);
    internal sealed record AscendancyFile(string? Id, string? Key, string? Name, string? Description, List<NodeFile>? Nodes);
    internal sealed record NodeFile(string? Id, string? Key, string? Name, bool Start, List<string>? Links, List<string>? Text,
        string? PassiveSkillId, Dictionary<string, int>? Stats = null, EffectFile? Effect = null);
    internal sealed record EffectFile(string? Kind, int Value = 0, Dictionary<string, int>? Stats = null, List<string>? Remove = null);
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(AscDefinitions.DefinitionsFile))]
internal sealed partial class AscDefinitionsJson : JsonSerializerContext;
