using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>What the mod keeps per account and league: the chosen ascendancy, the passives of each Atlas tree in the
/// order they were taken, and how many points were earned. Immutable; a change is a new value.</summary>
public sealed record AscState
{
    /// <summary>Atlas trees (presets) the game has: one allocation list each.</summary>
    public const int Presets = 3;

    /// <summary>Bits of <see cref="Announced"/>: which "you earned points" messages were sent.</summary>
    public const int AnnouncedUnlock = 1, AnnouncedVoidstones = 2;

    public static readonly AscState Empty = new();

    /// <summary>The chosen ascendancy's Id, null before the first choice.</summary>
    public string? Choice { get; init; }

    /// <summary>Per tree, the node Ids allocated, oldest first (the order decides which are dormant).</summary>
    public IReadOnlyList<IReadOnlyList<string>> Alloc { get; init; } = [[], [], []];

    /// <summary>The most points ever earned: points are never taken back.</summary>
    public int EarnedHigh { get; init; }

    /// <summary>When the whole Atlas was first seen completed (UTC). Never cleared.</summary>
    public DateTimeOffset? AtlasCompleteAt { get; init; }

    /// <summary>When four voidstones were first seen socketed (UTC). Never cleared.</summary>
    public DateTimeOffset? Voidstones4At { get; init; }

    public int Announced { get; init; }

    /// <summary>Changes of ascendancy after the first choice: the first is free.</summary>
    public int Switches { get; init; }

    /// <summary>Raised by every write (by one or more in one transaction: a latch and the request both count), for logs
    /// and the client's cache; nothing relies on steps of exactly one.</summary>
    public long Rev { get; init; }

    public IReadOnlyList<string> AllocOf(int preset) =>
        preset >= 0 && preset < Alloc.Count ? Alloc[preset] : [];

    public AscState WithAlloc(int preset, IReadOnlyList<string> nodes)
    {
        var alloc = Enumerable.Range(0, Presets).Select(i => i == preset ? nodes : AllocOf(i)).ToArray();
        return this with { Alloc = alloc };
    }

    public AscState WithoutAllocations() => this with { Alloc = [[], [], []] };
}

/// <summary>How a saved state was read.</summary>
public enum AscReadStatus
{
    /// <summary>Nothing saved yet: the empty state.</summary>
    Empty,
    Ok,
    /// <summary>Written by a newer version of the mod: shown, never written over.</summary>
    NewerVersion,
    /// <summary>Not readable: never written over, so a fix can still recover it.</summary>
    Corrupt,
}

public readonly record struct AscRead(AscReadStatus Status, AscState State, string? Error)
{
    public bool Writable => Status is AscReadStatus.Empty or AscReadStatus.Ok;
}

/// <summary>The saved form (<c>AccountData["atlasascendancy.state"]</c>): versioned JSON, read strictly.</summary>
public static class AscStore
{
    public const string Key = "atlasascendancy.state";
    public const int Version = 1;
    const int MaxNodesPerPreset = 64;

    public static AscRead Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new(AscReadStatus.Empty, AscState.Empty, null);

        // The version first: a newer file may hold fields this version does not know.
        int version;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object
                || !doc.RootElement.TryGetProperty("v", out var v) || v.ValueKind != JsonValueKind.Number
                || !v.TryGetInt32(out version))
                return new(AscReadStatus.Corrupt, AscState.Empty, "no version");
        }
        catch (JsonException ex)
        {
            return new(AscReadStatus.Corrupt, AscState.Empty, ex.Message);
        }
        if (version > Version) return new(AscReadStatus.NewerVersion, AscState.Empty, $"version {version}");
        if (version < 1) return new(AscReadStatus.Corrupt, AscState.Empty, $"version {version}");

        StateFile file;
        try
        {
            file = JsonSerializer.Deserialize(json, AscStateJson.Default.StateFile)
                ?? throw new JsonException("null");
        }
        catch (JsonException ex)
        {
            return new(AscReadStatus.Corrupt, AscState.Empty, ex.Message);
        }

        if (file.Alloc is { Count: > AscState.Presets } || file.Alloc?.Any(p => p is null || p.Count > MaxNodesPerPreset || p.Any(string.IsNullOrEmpty)) == true
            || file.EarnedHigh < 0 || file.Switches < 0 || file.Rev < 0)
            return new(AscReadStatus.Corrupt, AscState.Empty, "values out of range");

        var alloc = Enumerable.Range(0, AscState.Presets)
            .Select(i => (IReadOnlyList<string>)(file.Alloc is { } a && i < a.Count ? a[i].Distinct(StringComparer.Ordinal).ToArray() : []))
            .ToArray();
        var state = new AscState
        {
            Choice = string.IsNullOrEmpty(file.Choice) ? null : file.Choice,
            Alloc = alloc,
            EarnedHigh = file.EarnedHigh,
            AtlasCompleteAt = file.Latch?.AtlasComplete,
            Voidstones4At = file.Latch?.Voidstones4,
            Announced = file.Announced,
            Switches = file.Switches,
            Rev = file.Rev,
        };
        return new(AscReadStatus.Ok, state, null);
    }

    public static string Write(AscState state)
    {
        var file = new StateFile(Version, state.Choice,
            Enumerable.Range(0, AscState.Presets).Select(i => state.AllocOf(i).ToList()).ToList(),
            state.EarnedHigh,
            state.AtlasCompleteAt is null && state.Voidstones4At is null ? null
                : new LatchFile(state.AtlasCompleteAt?.ToUniversalTime(), state.Voidstones4At?.ToUniversalTime()),
            state.Announced, state.Switches, state.Rev);
        return JsonSerializer.Serialize(file, AscStateJson.Default.StateFile);
    }

    internal sealed record StateFile(int V, string? Choice, List<List<string>>? Alloc, int EarnedHigh, LatchFile? Latch,
        int Announced, int Switches, long Rev);

    internal sealed record LatchFile(DateTimeOffset? AtlasComplete, DateTimeOffset? Voidstones4);
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(AscStore.StateFile))]
internal sealed partial class AscStateJson : JsonSerializerContext;
