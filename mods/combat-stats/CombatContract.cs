namespace LocalExile.Mods.CombatStats;

/// <summary>
/// Shared channel identifiers and wire DTOs compiled into both the server mod and the LECE client plugin
/// (no cross-assembly dependency, safe for collectible ALCs).
/// </summary>
public static class CombatProtocol
{
    public const string ModId = "combat-stats";
    public const string ChannelName = "combat-stats";

    public const string SnapshotType = nameof(CombatSnapshot);
    public const string RequestType = nameof(CombatRequest);
    public const string CommandType = nameof(CombatCommand);
    public const string MeterCommandType = nameof(CombatMeterCommand);
}

/// <summary>Client to server: send the current snapshot now (sent on load and when the tab opens).</summary>
public sealed record CombatRequest;

/// <summary>Client to server: an action the chat commands also offer. Action is "reset" or "export".</summary>
public sealed record CombatCommand(string Action);

/// <summary>Server to client: show, hide or toggle the DPS meter window. Action is "toggle", "show" or "hide".</summary>
public sealed record CombatMeterCommand(string Action);

/// <summary>
/// Server to client: the tracker state as JSON (the encounter summaries, see README "Snapshot"). The JSON is one string
/// so the schema can grow (for example a new grouping key) without changing the wire type.
/// </summary>
public sealed record CombatSnapshot(string Json);
