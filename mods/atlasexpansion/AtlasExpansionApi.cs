using System.Collections.Concurrent;

namespace LocalExile.AtlasExpansion;

/// <summary>Visual size/tier of an Atlas Expansion passive node.</summary>
public enum ExpansionNodeKind
{
    Hub = 0,
    Small = 1,
    Notable = 2,
    Keystone = 3,
}

/// <summary>One passive node in the Atlas Tree Expansion graph. Positions <see cref="X"/> and <see cref="Y"/> are offsets
/// from the center hub <c>(0, 0)</c> in logical canvas units (each branch radiates outward into its own sector).</summary>
public sealed record ExpansionNode(
    string Id,
    string BranchId,
    string Name,
    ExpansionNodeKind Kind,
    int Cost,
    float X,
    float Y,
    string[] Links,
    string[] Lines,
    IReadOnlyDictionary<string, int>? Stats = null,
    string? RequiresMod = null,
    string? AccentHex = null);

/// <summary>One modular branch radiating from the Atlas Tree Expansion center hub. Any mod can register a branch via
/// <see cref="AtlasExpansionApi.RegisterBranch"/>.</summary>
public sealed record ExpansionBranch(
    string Id,
    string Name,
    string Description,
    string AccentHex,
    IReadOnlyList<ExpansionNode> Nodes);

/// <summary>
/// Public registry and query API for the Atlas Tree Expansion mod. Other mods can register their own outward branches
/// from the center hub and query whether a player has allocated any expansion node or stat on their active Atlas preset.
/// </summary>
public static class AtlasExpansionApi
{
    public const string HubNodeId = "atlas_core";

    static readonly Lock Gate = new();
    static readonly List<ExpansionBranch> RegisteredBranches = [];
    static readonly Dictionary<string, ExpansionNode> NodesById = new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, HashSet<string>> Adjacency = new(StringComparer.OrdinalIgnoreCase);

    internal static Func<Player, int, IReadOnlySet<string>>? AllocatedReader;
    internal static Func<string, bool>? ModLoadedChecker;

    /// <summary>Fired whenever a player allocates or refunds nodes in the Atlas Tree Expansion.</summary>
    public static event Action<Player, int>? AllocationsChanged;

    internal static void NotifyChanged(Player player, int preset) => AllocationsChanged?.Invoke(player, preset);

    internal static void ResetRegistry()
    {
        lock (Gate)
        {
            RegisteredBranches.Clear();
            NodesById.Clear();
            Adjacency.Clear();
            var hub = new ExpansionNode(
                HubNodeId, "core", "Atlas Nexus", ExpansionNodeKind.Hub, 0, 0f, 0f, [],
                [
                    "The heart of the Expanded Atlas.",
                    "Branches radiate outward from here — one per league or mod expansion.",
                    "Allocations share your Atlas Passive Points per Atlas Preset (I / II / III).",
                    "Refunding any node costs 1 Atlas Respec Point (Orb of Unmaking)."
                ],
                AccentHex: "D4AF37");
            NodesById[HubNodeId] = hub;
            Adjacency[HubNodeId] = new(StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>Registers a branch and its nodes (bidirectional edges are built automatically from each node's
    /// <see cref="ExpansionNode.Links"/>). Returns a handle that removes the branch on dispose.</summary>
    public static IDisposable RegisterBranch(ExpansionBranch branch)
    {
        ArgumentNullException.ThrowIfNull(branch);
        lock (Gate)
        {
            RegisteredBranches.RemoveAll(b => b.Id.Equals(branch.Id, StringComparison.OrdinalIgnoreCase));
            RegisteredBranches.Add(branch);
            RebuildGraphLocked();
        }
        return new BranchHandle(branch.Id);
    }

    static void UnregisterBranch(string branchId)
    {
        lock (Gate)
        {
            if (RegisteredBranches.RemoveAll(b => b.Id.Equals(branchId, StringComparison.OrdinalIgnoreCase)) > 0)
                RebuildGraphLocked();
        }
    }

    static void RebuildGraphLocked()
    {
        var hub = NodesById[HubNodeId];
        NodesById.Clear();
        Adjacency.Clear();
        NodesById[HubNodeId] = hub;
        Adjacency[HubNodeId] = new(StringComparer.OrdinalIgnoreCase);

        foreach (var branch in RegisteredBranches)
        {
            foreach (var node in branch.Nodes)
            {
                NodesById[node.Id] = node;
                Adjacency.TryAdd(node.Id, new(StringComparer.OrdinalIgnoreCase));
            }
        }
        foreach (var branch in RegisteredBranches)
        {
            foreach (var node in branch.Nodes)
            {
                foreach (string target in node.Links)
                {
                    if (!NodesById.ContainsKey(target)) continue;
                    Adjacency[node.Id].Add(target);
                    Adjacency[target].Add(node.Id);
                }
            }
        }
    }

    /// <summary>Snapshot of all registered branches.</summary>
    public static IReadOnlyList<ExpansionBranch> Branches
    {
        get { lock (Gate) return [.. RegisteredBranches]; }
    }

    /// <summary>Snapshot of all nodes (including the center hub).</summary>
    public static IReadOnlyList<ExpansionNode> AllNodes
    {
        get { lock (Gate) return [.. NodesById.Values]; }
    }

    public static ExpansionNode? FindNode(string nodeId)
    {
        lock (Gate) return NodesById.TryGetValue(nodeId, out var n) ? n : null;
    }

    public static IReadOnlySet<string> NeighborsOf(string nodeId)
    {
        lock (Gate) return Adjacency.TryGetValue(nodeId, out var set) ? new HashSet<string>(set, StringComparer.OrdinalIgnoreCase) : new HashSet<string>();
    }

    /// <summary>Whether an optional mod (such as <c>excitingitems</c> or <c>crucible</c>) is currently loaded.</summary>
    public static bool IsModLoaded(string modId) =>
        string.IsNullOrWhiteSpace(modId) || (ModLoadedChecker?.Invoke(modId) ?? false);

    /// <summary>Whether a node is available (its <see cref="ExpansionNode.RequiresMod"/> is loaded, if any).</summary>
    public static bool IsNodeAvailable(ExpansionNode node) =>
        string.IsNullOrWhiteSpace(node.RequiresMod) || IsModLoaded(node.RequiresMod);

    /// <summary>Whether <paramref name="player"/> has <paramref name="nodeId"/> allocated on their active Atlas preset.</summary>
    public static bool HasNode(Player player, string nodeId)
    {
        int preset = Game.AtlasActivePreset(player);
        return HasNode(player, preset, nodeId);
    }

    public static bool HasNode(Player player, int preset, string nodeId)
    {
        if (AllocatedReader is null) return false;
        var set = AllocatedReader(player, preset);
        if (!set.Contains(nodeId)) return false;
        return FindNode(nodeId) is { } node && IsNodeAvailable(node);
    }

    /// <summary>Sums a custom stat key across all allocated (and available) Atlas Expansion nodes on the player's active preset.</summary>
    public static int StatTotal(Player player, string statKey) =>
        StatTotal(player, Game.AtlasActivePreset(player), statKey);

    public static int StatTotal(Player player, int preset, string statKey)
    {
        if (AllocatedReader is null) return 0;
        var set = AllocatedReader(player, preset);
        int sum = 0;
        lock (Gate)
        {
            foreach (string id in set)
            {
                if (!NodesById.TryGetValue(id, out var node) || !IsNodeAvailable(node)) continue;
                if (node.Stats is not null && node.Stats.TryGetValue(statKey, out int val))
                    sum += val;
            }
        }
        return sum;
    }

    /// <summary>Checks graph connectivity: whether every allocated node remains reachable from <see cref="HubNodeId"/>
    /// if <paramref name="withoutNodeId"/> is removed.</summary>
    public static bool StaysConnectedWithout(IReadOnlySet<string> allocated, string withoutNodeId)
    {
        var remaining = new HashSet<string>(allocated, StringComparer.OrdinalIgnoreCase);
        remaining.Remove(withoutNodeId);
        remaining.Add(HubNodeId);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { HubNodeId };
        var queue = new Queue<string>();
        queue.Enqueue(HubNodeId);
        lock (Gate)
        {
            while (queue.Count > 0)
            {
                string cur = queue.Dequeue();
                if (!Adjacency.TryGetValue(cur, out var nbrs)) continue;
                foreach (string next in nbrs)
                {
                    if (remaining.Contains(next) && visited.Add(next))
                        queue.Enqueue(next);
                }
            }
        }
        return visited.Count == remaining.Count;
    }

    /// <summary>Whether <paramref name="nodeId"/> is adjacent to at least one currently allocated node (or the center hub).</summary>
    public static bool CanReach(IReadOnlySet<string> allocated, string nodeId)
    {
        lock (Gate)
        {
            if (!NodesById.TryGetValue(nodeId, out var node) || !IsNodeAvailable(node)) return false;
            if (!Adjacency.TryGetValue(nodeId, out var nbrs)) return false;
            foreach (string nbr in nbrs)
                if (nbr.Equals(HubNodeId, StringComparison.OrdinalIgnoreCase) || allocated.Contains(nbr))
                    return true;
            return false;
        }
    }

    sealed class BranchHandle(string branchId) : IDisposable
    {
        public void Dispose() => UnregisterBranch(branchId);
    }
}
