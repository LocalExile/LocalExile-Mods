namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>Shared by the server and the LECE client half of <c>atlasascendancy</c>: the channel and its messages, sent as
/// camel-case JSON in LECE's <c>NMOD</c> envelope (message type = the record's name). Ids are the ones in
/// <c>definitions.json</c>; the client holds no rules and no data of its own: it shows what the server sends.</summary>
public static class AtlasAscProtocol
{
    public const string ModId = "atlasascendancy";
    public const string ChannelName = ModId;

    /// <summary>Longest ascendancy or node Id a request may carry.</summary>
    public const int MaxIdLength = 64;

    /// <summary>Ways to pay (<see cref="AtlasAscRefund.Pay"/>, <see cref="AtlasAscSwitch.Pay"/>).</summary>
    public const string PayRespec = "respec", PayGold = "gold", PayOrbs = "orbs";

    /// <summary><see cref="AtlasAscState.Status"/> values.</summary>
    public const string StatusOk = "ok", StatusNoAtlas = "no_atlas", StatusReadOnly = "read_only",
        StatusUnreadable = "unreadable", StatusHardcoreDead = "hardcore_dead";

    /// <summary>Codes of an answer that may carry no state (<see cref="AtlasAscReply"/>): the server failed, or dropped
    /// a change sent too soon after another.</summary>
    public const string CodeInternal = "internal", CodeBusy = "busy";
}

/// <summary>Client to server: send me the state (the Atlas tree window opened). With the hash of the definitions the
/// client already holds, they are not sent again.</summary>
public sealed record AtlasAscRequest(string? DefinitionsHash = null);

/// <summary>Client to server: choose <see cref="Ascendancy"/> (an ascendancy Id) for the first time.</summary>
public sealed record AtlasAscChoose(string Ascendancy);

/// <summary>Client to server: allocate <see cref="Node"/> (a node Id) on the active Atlas tree.</summary>
public sealed record AtlasAscAllocate(string Node);

/// <summary>Client to server: refund <see cref="Node"/> on the active Atlas tree, paying with
/// <see cref="AtlasAscProtocol.PayRespec"/> or <see cref="AtlasAscProtocol.PayGold"/> (ignored when it is free).</summary>
public sealed record AtlasAscRefund(string Node, string Pay);

/// <summary>Client to server: change to <see cref="Ascendancy"/>, refunding every passive on every Atlas tree, paying
/// with <see cref="AtlasAscProtocol.PayOrbs"/> or <see cref="AtlasAscProtocol.PayGold"/> (ignored when it is free).
/// <see cref="Confirm"/> says the player confirmed it; without it the server only answers what it would cost.</summary>
public sealed record AtlasAscSwitch(string Ascendancy, string Pay, bool Confirm);

/// <summary>Server to client: what the ascendancies are (sent before the first state, and whenever the client's hash
/// differs).</summary>
public sealed record AtlasAscDefinitions(string Hash, int MaxPoints, AtlasAscCosts Costs,
    IReadOnlyList<AtlasAscAscendancyInfo> Ascendancies);

/// <summary>Prices: a refund (Atlas Refund Points, or gold) and a change of ascendancy after the first (Orbs of Unmaking,
/// or gold).</summary>
public sealed record AtlasAscCosts(int RefundRespecPoints, int RefundGold, int SwitchOrbs, int SwitchGold);

/// <summary>An ascendancy and its passives; <see cref="Description"/> may be empty.</summary>
public sealed record AtlasAscAscendancyInfo(string Id, string Key, string Name, string Description,
    IReadOnlyList<AtlasAscNodeInfo> Nodes);

/// <summary>A passive: <see cref="Start"/> is the always-allocated start; <see cref="Links"/> are the Ids it connects to
/// (both ways); <see cref="Text"/> is its effect, one line per entry.</summary>
public sealed record AtlasAscNodeInfo(string Id, string Key, string Name, bool Start, IReadOnlyList<string> Links,
    IReadOnlyList<string> Text);

/// <summary>Server to client: the player's Atlas ascendancy on the active Atlas tree, after a request (with its
/// <see cref="Code"/> and <see cref="Message"/>), on request, and when something changed it (points earned, the active
/// tree changed, a chat command).</summary>
/// <param name="DefinitionsHash">The definitions this state refers to.</param>
/// <param name="Status">An <see cref="AtlasAscProtocol"/> status: <c>ok</c>, or why nothing can change.</param>
/// <param name="Unlocked">The whole Atlas was completed once: an ascendancy can be chosen.</param>
/// <param name="AtlasComplete">The points for completing the Atlas were earned.</param>
/// <param name="Voidstones4">The points for four socketed Voidstones were earned.</param>
/// <param name="MapsDone">Regular Atlas maps with their bonus objective done.</param>
/// <param name="MapsTotal">Regular Atlas maps.</param>
/// <param name="Voidstones">Voidstones socketed now.</param>
/// <param name="Earned">Atlas Ascendancy Points earned (to spend on every tree).</param>
/// <param name="Choice">The chosen ascendancy's Id, null before the first choice.</param>
/// <param name="ActivePreset">The active Atlas tree, 0-2 (-1 when unknown).</param>
/// <param name="PresetUnlocked">Whether the active Atlas tree can be changed.</param>
/// <param name="Allocated">Allocated passives of the active tree (not the start), oldest first.</param>
/// <param name="Dormant">The allocated ones without effect (fewer points than spent): refunded free.</param>
/// <param name="Switches">Changes of ascendancy after the first choice: the first change is free.</param>
/// <param name="FreeRespec">The server made refunds and changes free.</param>
/// <param name="RespecPoints">Atlas Refund Points held (-1 when unknown).</param>
/// <param name="Gold">Gold held (-1 when unknown).</param>
/// <param name="Orbs">Orbs of Unmaking held, inventory and stash (-1 when unknown).</param>
/// <param name="Rev">Version of the saved state: every write raises it, by one or more; 0 when <c>Status</c> is not
/// <c>ok</c>, after an owner reset, and it differs per league. Apply a state when its Rev is not below the held one:
/// wallet, Atlas tree, map progress, Voidstones and <c>FreeRespec</c> change without a new Rev. Drop the cache when
/// the connection changes.</param>
/// <param name="Code">The answered request's code (<c>ok</c>, <c>noop</c> or an error code), null when not an answer.</param>
/// <param name="Message">What to tell the player about it, null when nothing.</param>
public sealed record AtlasAscState(string DefinitionsHash, string Status, bool Unlocked, bool AtlasComplete,
    bool Voidstones4, int MapsDone, int MapsTotal, int Voidstones, int Earned, string? Choice, int ActivePreset,
    bool PresetUnlocked, IReadOnlyList<string> Allocated, IReadOnlyList<string> Dormant, int Switches, bool FreeRespec,
    int RespecPoints, long Gold, int Orbs, long Rev, string? Code = null, string? Message = null);

/// <summary>Server to client: an answer without a state: a change or request was not done (<see cref="AtlasAscProtocol.CodeBusy"/>,
/// <see cref="AtlasAscProtocol.CodeInternal"/>), or, rarely, a change was done (or refused) but the state could not be
/// read afterwards (its code). The client keeps the state it has and shows <see cref="Message"/>; after <c>ok</c> it asks
/// for the state again (<see cref="AtlasAscRequest"/>). A reply names no request, so the client sends one change at a
/// time and waits for its answer. A change within 100 ms of the previous change, or while another message of that
/// player is handled, is answered <c>busy</c>; an <see cref="AtlasAscRequest"/> then (or within 100 ms of the previous
/// one) is dropped without an answer: a client that gets no state asks again after a timeout, at least 100 ms later.</summary>
public sealed record AtlasAscReply(string Code, string Message);
