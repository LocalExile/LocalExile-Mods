namespace LocalExile.Mods.HeadhunterQoL;

/// <summary>
/// Shared constants and wire message contracts for <c>headhunterqol</c>.
/// Compiled directly into both <c>headhunterqol.dll</c> and <c>headhunterqol.Client.dll</c>.
/// </summary>
public static class HeadhunterQoLProtocol
{
    public const string ModId = "headhunterqol";
    public const string ChannelName = "headhunterqol";

    public const string PanelUiPath = "Metadata/UI/Mods/HeadhunterQoL/HeadhunterPanel.ui";
    public const string PanelWindowId = "headhunterqol_panel";
    public const string SettingsUiPath = "Metadata/UI/Mods/HeadhunterQoL/HeadhunterAdvancedOptions.ui";
    public const string SettingsWindowId = "headhunterqol_adv_options";
    public const string ToggleKeybindId = "headhunterqol.toggle_panel";

    public const int VisibleRows = 24;

    public const string TabStateRequestType = nameof(HeadhunterTabStateRequest);
    public const string OptionsRequestType = nameof(HeadhunterOptionsRequest);
    public const string ClearBuffsRequestType = nameof(HeadhunterClearBuffsRequest);
    public const string RemoveBuffRequestType = nameof(HeadhunterRemoveBuffRequest);
    public const string SnapshotNotificationType = nameof(HeadhunterSnapshotNotification);
}

/// <summary>
/// Client-to-server notification indicating whether the Headhunter QoL panel is currently open.
/// The server only streams live snapshots while <see cref="Open"/> is <c>true</c>.
/// </summary>
public sealed record HeadhunterTabStateRequest(bool Open);

/// <summary>Client-to-server character options (all lightweight on-the-fly light switches).</summary>
public sealed record HeadhunterOptionsRequest(
    bool BlockShroudWalker,
    bool HideVisualClutter,
    bool DisableGiantSize,
    bool StealEssenceMods = false,
    bool StealTormentedMods = false,
    bool StealDeliriumMods = false,
    bool StealWispMods = false,
    bool StealMagicMods = false);

/// <summary>Client-to-server request to immediately clear all active stolen monster modifiers.</summary>
public sealed record HeadhunterClearBuffsRequest(bool Clear);

/// <summary>Client-to-server request to immediately remove a single stolen monster modifier by its Mods.dat Id.</summary>
public sealed record HeadhunterRemoveBuffRequest(string ModId);

/// <summary>
/// One active stolen monster modifier entry with its remaining duration in seconds.
/// </summary>
public sealed record HeadhunterBuffEntry(
    string Name,
    string ModId,
    double RemainingSeconds,
    string Source);

/// <summary>
/// Server-to-client snapshot of all active stolen monster modifiers for the player.
/// </summary>
public sealed record HeadhunterSnapshotNotification(
    int TotalCount,
    IReadOnlyList<HeadhunterBuffEntry> Buffs,
    bool Paused = false);
