namespace LocalExile.Mods.Overlay;

/// <summary>
/// Shared channel identifiers and wire message DTOs compiled directly into both the server mod
/// and the LECE client plugin (zero cross-assembly dependency, safe for collectible ALCs).
/// </summary>
public static class OverlayProtocol
{
    public const string ModId = "overlay";
    public const string ChannelName = "overlay";

    public const string HelloReqType = nameof(OverlayHelloReq);
    public const string HelloAckType = nameof(OverlayHelloAck);
    public const string CmdListType = nameof(OverlayCmdList);
    public const string CmdReqType = nameof(OverlayCmdReq);
    public const string CmdRespType = nameof(OverlayCmdResp);
    public const string SyncTickType = nameof(OverlaySyncTick);
    public const string SyncReqType = nameof(OverlaySyncReq);
    public const string MinimapReqType = nameof(OverlayMinimapReq);
    public const string MinimapChunkType = nameof(OverlayMinimapChunk);
    public const string WorldReqType = nameof(OverlayWorldReq);
    public const string WorldRespType = nameof(OverlayWorldResp);
    public const string WorldActionType = nameof(OverlayWorldAction);
    public const string CharActionType = nameof(OverlayCharAction);
    public const string ActionAckType = nameof(OverlayActionAck);
    public const string PacketReqType = nameof(OverlayPacketReq);
    public const string PacketRespType = nameof(OverlayPacketResp);
    public const string ActionReqType = nameof(OverlayActionReq);
    public const string ActionRespType = nameof(OverlayActionResp);

    /// <summary>Maximum base64 payload characters per minimap chunk to stay well under the 65,535-byte ruleset frame cap.</summary>
    public const int MinimapChunkChars = 36_000;
}

public sealed record OverlayHelloReq(string ClientVersion = "1.0.0", string SdkVersion = "1.6.0");

public sealed record OverlayHelloAck(
    string ServerVersion,
    bool AllowGmActions,
    bool AllowWorldTravel,
    bool AllowCharacterEdits,
    bool AllowMinimapTeleport,
    bool AllowPacketCounters,
    int SyncIntervalMs,
    bool AccountAllowed,
    string AccountName,
    int TotalAreas,
    string? ServerBuild = null,
    // Absent from overlays before 1.2.0, so null means "older server overlay".
    string? OverlayVersion = null,
    bool AllowActionTiming = false);

public sealed record OverlayCmdEntry(string Name, string Usage, IReadOnlyList<string> Arguments);

public sealed record OverlayCmdList(int ChunkIndex, int ChunkCount, IReadOnlyList<OverlayCmdEntry> Commands);

public sealed record OverlayCmdReq(int RequestId, string CommandLine);

public sealed record OverlayCmdResp(int RequestId, string CommandLine, bool Ok, double ElapsedMs, IReadOnlyList<string> Lines);

public sealed record OverlaySyncTick(
    long ServerTimeMs,
    string AreaId,
    string AreaName,
    ushort AreaHash,
    uint AreaSeed,
    int GridX,
    int GridY,
    int GridW,
    int GridH,
    bool HasWalkable,
    bool ServerGenerated,
    float TickMs,
    uint Life,
    uint MaxLife,
    uint Mana,
    uint MaxMana,
    string CharacterName,
    string League,
    int Level,
    uint Experience,
    uint Gold,
    int PassiveCount,
    int RefundPoints,
    int WaypointCount,
    int QuestFlagCount,
    int LiveInstanceCount,
    int OnlinePlayerCount,
    float OutgoingPacketsPerSec,
    int ServerGeneration = 0,
    string? ObservedMode = null,
    OverlaySyncDetails? Details = null);

/// <summary>
/// Sent since 1.2.0. <paramref name="FacingKnown"/> is false when the server only has its default direction.
/// </summary>
public sealed record OverlaySyncDetails(
    uint ObjectId,
    long Instance,
    int ClassRow,
    string? Ascendancy,
    uint EnergyShield,
    uint MaxEnergyShield,
    uint ReservedLife,
    uint ReservedMana,
    int FacingX,
    int FacingY,
    bool FacingKnown,
    bool Moving,
    int DestinationX,
    int DestinationY,
    long Frame,
    float WorkMs,
    float MaxWorkMs);

public sealed record OverlaySyncReq(ushort ExpectedHash = 0);

public sealed record OverlayMinimapReq(ushort ExpectedHash = 0);

public sealed record OverlayMinimapMarker(int X, int Y, string Kind, string Label, ushort DestHash = 0);

public sealed record OverlayMinimapChunk(
    ushort AreaHash,
    string AreaId,
    uint AreaSeed,
    int GridW,
    int GridH,
    int SpawnX,
    int SpawnY,
    bool HasWalkable,
    bool ServerGenerated,
    int ChunkIndex,
    int ChunkCount,
    string DataBase64,
    IReadOnlyList<OverlayMinimapMarker> Markers);

public sealed record OverlayWorldReq(string Filter = "", int MaxAreas = 120);

public sealed record OverlayLiveInstance(string AreaId, string AreaName, ushort Hash, uint Seed, int GridW, int GridH, string ViewPlayer);

public sealed record OverlayAreaSummary(string Id, string Name);

public sealed record OverlayWorldResp(
    IReadOnlyList<OverlayLiveInstance> Instances,
    IReadOnlyList<OverlayMinimapMarker> Transitions,
    IReadOnlyList<OverlayAreaSummary> Areas,
    int TotalAreas);

public sealed record OverlayWorldAction(
    int RequestId,
    string Action,
    int X = 0,
    int Y = 0,
    string Target = "",
    bool FlagValue = true);

public sealed record OverlayCharAction(
    int RequestId,
    string Action,
    long Value = 0);

public sealed record OverlayActionAck(int RequestId, string Action, bool Ok, string Message);

public sealed record OverlayPacketReq(bool Reset = false, int Limit = 128);

public sealed record OverlayPacketCount(ushort Opcode, long Count);

public sealed record OverlayPacketResp(long TotalOutgoing, float PacketsPerSec, IReadOnlyList<OverlayPacketCount> Outgoing);

/// <summary>
/// Asks for the server's own times of this character's actions after <paramref name="After"/>. The server records them
/// only while these requests keep coming.
/// </summary>
public sealed record OverlayActionReq(long Session = 0, long After = 0);

/// <summary>One thing the server did with an action. Times are the server's clock.</summary>
/// <param name="Kind">1 request received, 2 start sent, 3 channel end sent, 4 instant skill request received, 5 instant
/// skill use sent.</param>
/// <param name="Sequence">Number shared with the client. 0 for Lockstep requests and instant skills, which have
/// none.</param>
/// <param name="Stay">Which stay in an area it belongs to. Object ids and numbers can repeat in the next one.</param>
public sealed record OverlayServerAction(
    long Order,
    long TimeMs,
    int Kind,
    uint ObjectId,
    ushort SkillId,
    ushort Sequence,
    uint TargetId = 0,
    int X = 0,
    int Y = 0,
    long Stay = 0);

/// <param name="Session">Changes when the server started recording again, so earlier actions are missing.</param>
/// <param name="Lost">Actions dropped before the client asked for them.</param>
/// <param name="More">Whether another request returns more at once.</param>
/// <param name="Stay">The stay of the connection that answered. Events from before an area change carry an earlier
/// one.</param>
public sealed record OverlayActionResp(
    long Session,
    long ServerTimeMs,
    long Lost,
    bool More,
    IReadOnlyList<OverlayServerAction> Events,
    long Stay = 0);
