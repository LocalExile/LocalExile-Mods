namespace GameServer.Mods.Sentinel;

/// <summary>The Sentinel Assembly window's messages between the server and the LECE client half (channel
/// <see cref="ChannelName"/>, JSON in camelCase). Without the client half the server offers the same assembly in chat.</summary>
public static class SentinelAssemblyProtocol
{
    public const string ModId = "sentinel";
    public const string ChannelName = "sentinel";
    public const string WindowPath = "Metadata/UI/Mods/sentinel/SentinelAssembly.ui";
    public const string WindowId = "sentinel_assembly";

    /// <summary>Candidate rows a page of the window shows.</summary>
    public const int Rows = 6;

    /// <summary>Modifier lines a chosen item's card shows.</summary>
    public const int ModLines = 6;
}

/// <summary>The 14 custom Sentinel affix names that the 3.29 client lacks, with their Simplified Chinese display names.</summary>
public static class SentinelAffixNames
{
    public static readonly IReadOnlyDictionary<string, string> Chinese = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["SentinelAggroRadius1"] = "敌对",
        ["SentinelAggroRadius2"] = "执着",
        ["SentinelAggroRadius3"] = "好战",
        ["SentinelLocalCharge1"] = "充足",
        ["SentinelLocalCharge2"] = "浩瀚",
        ["SentinelLocalCharge3"] = "丰厚",
        ["SentinelLocalCharge4"] = "广延",
        ["SentinelLocalCharge5"] = "宽绰",
        ["SentinelReducedDifficulty1"] = "纾解",
        ["SentinelReducedDifficulty2"] = "慰藉",
        ["SentinelReducedDifficulty3"] = "安宁",
        ["SentinelDroneSentinelRewardChance1"] = "神秘",
        ["SentinelDroneSentinelRewardChance2"] = "神秘",
        ["SentinelDroneSentinelRewardChance3"] = "神秘",
    };

    public static string Localize(string id, string english, bool chinese) =>
        chinese && Chinese.TryGetValue(id, out string? zh) ? zh : english;
}

/// <summary>An item the player may put in: Rarity 0 normal, 1 magic, 2 rare. Only two items of the same Group (the
/// Sentinel type, or the item class) assemble together.</summary>
/// <param name="BaseId">The base item's metadata Id, so the client can show its own (localized) name.</param>
/// <param name="PrefixId">The magic prefix's mod Id, so the client can show its own (localized) name; empty when the
/// item has none or is not magic.</param>
/// <param name="SuffixId">The magic suffix's mod Id; empty when the item has none or is not magic.</param>
/// <param name="WordKeys">A rare item's two name words as <c>Words.dat</c> <c>HASH32</c> values, so the client can
/// show them in its own language; empty for other rarities and for an item with a custom name.</param>
public sealed record SentinelAssemblyCandidate(int Index, string Name, string BaseType, string BaseId,
    string PrefixId, string SuffixId, IReadOnlyList<uint> WordKeys, int Rarity, int Group, string Detail,
    IReadOnlyList<string> Mods);

/// <summary>Opens the window for a Power Core or a Recombinator: its name and text, and the items that fit.</summary>
/// <param name="BaseId">The core's metadata Id, so the client can show its own (localized) description.</param>
public sealed record SentinelAssemblyOpen(string SessionToken, string Title, string Description, string BaseId,
    string Prompt, IReadOnlyList<SentinelAssemblyCandidate> Candidates);

/// <summary>The player assembles the two chosen candidates.</summary>
public sealed record SentinelAssemblyRequest(string SessionToken, int First, int Second);

/// <summary>The player closes the window without assembling.</summary>
public sealed record SentinelAssemblyCancel(string SessionToken);

/// <summary>The client could not open the assembly window; the server lists the candidates in chat instead.</summary>
public sealed record SentinelAssemblyUnavailable(string SessionToken);

/// <summary>The league category (1 to 60, 60 none) the league's other content plays the area in. The client half shows
/// that content by it and the Sentinel slots by <see cref="SentinelLake"/>, whichever of the two the area was sent
/// with. Sent for each handshake in a league with the mod, and as the answer to a
/// <see cref="SentinelLeagueCategoryRequest"/>. Request is the number of the connection's last request, 0 before the
/// first.</summary>
public sealed record SentinelLeagueCategory(int Category, int Request = 0)
{
    /// <summary>The category the client's Sentinel interface needs ("SentinelLake"; Sentinel itself is 44).</summary>
    public const int SentinelLake = 51;

    public const int None = 60;
}

/// <summary>The client has entered an area and asks for its category. Only a server with the mod in the area's league
/// answers, so an unanswered request ends what an earlier area started.</summary>
public sealed record SentinelLeagueCategoryRequest(int Request);

/// <summary>The server's answer: the result's text, and whether the window closes.</summary>
public sealed record SentinelAssemblyResult(string SessionToken, bool Success, string Message, bool Close);
