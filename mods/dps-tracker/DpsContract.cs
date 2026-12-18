namespace LocalExile.Mods.DpsTracker;

/// <summary>
/// Shared channel identifiers and wire DTOs compiled into both the server mod and the LECE client plugin
/// (no cross-assembly dependency, safe for collectible ALCs).
/// </summary>
public static class DpsProtocol
{
    public const string ModId = "dps-tracker";
    public const string ChannelName = "dps-tracker";

    public const string SnapshotType = nameof(DpsSnapshot);
    public const string RequestType = nameof(DpsRequest);
    public const string CommandType = nameof(DpsCommand);
    public const string MeterCommandType = nameof(DpsMeterCommand);
}

/// <summary>Client to server: send the current snapshot now (sent on load and when the tab opens).</summary>
public sealed record DpsRequest;

/// <summary>Client to server: an action the chat commands also offer. Action is "reset" or "export".</summary>
public sealed record DpsCommand(string Action);

/// <summary>Server to client: show, hide or toggle the DPS meter window. Action is "toggle", "show" or "hide".</summary>
public sealed record DpsMeterCommand(string Action);

/// <summary>
/// Server to client: the tracker state as JSON (the encounter summaries, see README "Snapshot"). The JSON is one string
/// so the schema can grow (for example a new grouping key) without changing the wire type.
/// </summary>
public sealed record DpsSnapshot(string Json);
