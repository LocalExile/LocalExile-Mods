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

/// <summary>3.18.0 哨兵缺失的 14 条词缀的中文显示名（本地化构建；仅中文语言时覆盖 Mods.Name，骰子/哈希/标识不变）。
/// 英文原文仍是静态 datpatch 与英文模式的唯一来源；中文名按词缀含义翻译，供魔法/稀有哨兵的物品名称显示。</summary>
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
        ["SentinelReducedDifficulty1"] = "纾解之",
        ["SentinelReducedDifficulty2"] = "慰藉之",
        ["SentinelReducedDifficulty3"] = "安宁之",
        ["SentinelDroneSentinelRewardChance1"] = "神秘之",
        ["SentinelDroneSentinelRewardChance2"] = "神秘之",
        ["SentinelDroneSentinelRewardChance3"] = "神秘之",
    };

    public static string Localize(string id, string english, bool chinese) =>
        chinese && Chinese.TryGetValue(id, out string? zh) ? zh : english;
}

/// <summary>An item the player may put in: Rarity 0 normal, 1 magic, 2 rare. Only two items of the same Group (the
/// Sentinel type, or the item class) assemble together.</summary>
public sealed record SentinelAssemblyCandidate(int Index, string Name, string BaseType, int Rarity, int Group,
    string Detail, IReadOnlyList<string> Mods);

/// <summary>Opens the window for a Power Core or a Recombinator: its name and text, and the items that fit.</summary>
public sealed record SentinelAssemblyOpen(string SessionToken, string Title, string Description, string Prompt,
    IReadOnlyList<SentinelAssemblyCandidate> Candidates);

/// <summary>The player assembles the two chosen candidates.</summary>
public sealed record SentinelAssemblyRequest(string SessionToken, int First, int Second);

/// <summary>The player closes the window without assembling.</summary>
public sealed record SentinelAssemblyCancel(string SessionToken);

/// <summary>The client could not open the assembly window; the server lists the candidates in chat instead.</summary>
public sealed record SentinelAssemblyUnavailable(string SessionToken);

/// <summary>The server's answer: the result's text, and whether the window closes.</summary>
public sealed record SentinelAssemblyResult(string SessionToken, bool Success, string Message, bool Close);
