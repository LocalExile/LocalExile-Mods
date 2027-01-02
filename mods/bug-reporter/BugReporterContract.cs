namespace LocalExile.Mods.BugReporter;

/// <summary>
/// Shared constants and wire DTOs for <c>bug-reporter</c>, compiled into both the server and client DLLs.
/// </summary>
public static class BugReporterProtocol
{
    public const string ModId = "bug-reporter";
    public const string ChannelName = "bug-reporter";

    public const string OpenKeybindId = "bug-reporter.open";
    public const string HudMenuEntryId = "bug-reporter.submit_bug";
    public const string RendererId = "bug-reporter.modal";

    public const string SubmitRequestType = nameof(BugReportSubmitRequest);
    public const string SubmitResponseType = nameof(BugReportSubmitResponse);

    public const int MinSummaryLength = 3;
    public const int MaxSummaryLength = 200;
    public const int MaxDescriptionLength = 4000;
    public const int MaxCategoryLength = 32;

    /// <summary>Supported bug report categories in UI order.</summary>
    public static readonly string[] Categories =
    [
        "gameplay",
        "combat",
        "quest",
        "ui",
        "crash",
        "other",
    ];
}

/// <summary>Client-to-server request to capture a bug report draft or submit an issue directly.</summary>
public sealed record BugReportSubmitRequest(
    string Action,
    string Category,
    string Summary,
    string Description,
    bool SubmitNow,
    int RequestId = 0);

/// <summary>Server-to-client outcome of a bug report capture or submission request.</summary>
public sealed record BugReportSubmitResponse(
    bool Ok,
    string? ReportId = null,
    string? ShortId = null,
    string? IssueUrl = null,
    string? Error = null,
    int RequestId = 0);
