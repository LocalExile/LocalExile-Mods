using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.BugReporter;

/// <summary>
/// Server half of <c>bug-reporter</c>. Receives bug report capture/submit requests from authenticated
/// players over the <c>bug-reporter</c> LECE <c>HostRuleset</c> channel, validates and sanitizes inputs,
/// delegates to Core's <c>Game.BugReports.CaptureAsync</c>, and returns the JSON outcome.
/// </summary>
public sealed class BugReporterMod : IMod, IDisposable
{
    const int MaxPayloadChars = 16_384;

    sealed class PlayerGate
    {
        public int InFlight;
    }

    static readonly HashSet<string> AllowedCategories = new(
        BugReporterProtocol.Categories,
        StringComparer.OrdinalIgnoreCase);

    readonly NativeBridgeProtocol _bridge = new();
    readonly List<IDisposable> _subscriptions = [];
    readonly ConditionalWeakTable<Player, PlayerGate> _gates = new();
    readonly CancellationTokenSource _disposeCts = new();
    volatile bool _disposed;
    Action<string>? _log;

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        _log = msg => mod.Log(msg);
        _bridge.SetLogger(_log);

        _subscriptions.Add(GameEvents.Packet(InstanceRulesets.ActionId).Add(id,
            (player, msg) => _bridge.TryHandleRulesetActionAsync(player, msg, OnChannelMessageAsync)));

        _subscriptions.Add(GameEvents.PlayerLeaving.Add(id, (player, _) =>
        {
            _bridge.Remove(player);
            _gates.Remove(player);
            return Task.CompletedTask;
        }));

        mod.Log("Loaded Advanced Bug Reporter server half.");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _disposeCts.Cancel(); }
        catch (ObjectDisposedException) { }
        _disposeCts.Dispose();

        foreach (IDisposable sub in _subscriptions)
            sub.Dispose();
        _subscriptions.Clear();
        _bridge.SetLogger(null);
        _bridge.Clear();
        _gates.Clear();
        _log = null;
    }

    async Task<bool> OnChannelMessageAsync(Player player, string messageType, string payloadJson)
    {
        if (!string.Equals(messageType, BugReporterProtocol.SubmitRequestType, StringComparison.Ordinal))
            return false;

        if (_disposed || !NativeBridgeProtocol.CanSend(player))
            return true;

        if (payloadJson.Length > MaxPayloadChars)
        {
            await TrySendResponseAsync(
                player,
                new BugReportSubmitResponse(false, Error: "Bug report payload is too large.")).ConfigureAwait(false);
            return true;
        }

        if (!TryParseRequest(
                payloadJson,
                out BugReportSubmitRequest? request,
                out int requestId,
                out string? validationError))
        {
            await TrySendResponseAsync(
                player,
                new BugReportSubmitResponse(
                    false,
                    Error: validationError ?? "Invalid bug report request.",
                    RequestId: requestId)).ConfigureAwait(false);
            return true;
        }

        PlayerGate gate = _gates.GetOrCreateValue(player);
        if (Interlocked.CompareExchange(ref gate.InFlight, 1, 0) != 0)
        {
            await TrySendResponseAsync(
                player,
                new BugReportSubmitResponse(
                    false,
                    Error: "Another bug report request is already in progress.",
                    RequestId: request!.RequestId)).ConfigureAwait(false);
            return true;
        }

        try
        {
            BugReportOutcome outcome = await Game.BugReports.CaptureAsync(
                player,
                new BugReportRequest(
                    request!.Summary,
                    request.Description,
                    request.Category,
                    request.SubmitNow),
                _disposeCts.Token).ConfigureAwait(false);

            if (_disposed)
                return true;

            var response = new BugReportSubmitResponse(
                Ok: outcome.Ok,
                ReportId: outcome.ReportId,
                ShortId: outcome.ShortId,
                IssueUrl: outcome.IssueUrl,
                Error: outcome.Error,
                RequestId: request.RequestId);

            await TrySendResponseAsync(player, response).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_disposed || _disposeCts.IsCancellationRequested)
        {
            // Mod is unloading; suppress post-unload response.
        }
        catch (Exception ex)
        {
            _log?.Invoke($"Bug report capture failed for player: {ex.Message}");
            await TrySendResponseAsync(
                player,
                new BugReportSubmitResponse(
                    false,
                    Error: "Server error while capturing bug report.",
                    RequestId: request!.RequestId)).ConfigureAwait(false);
        }
        finally
        {
            Interlocked.Exchange(ref gate.InFlight, 0);
        }

        return true;
    }

    async Task TrySendResponseAsync(Player player, BugReportSubmitResponse response)
    {
        if (_disposed || !NativeBridgeProtocol.CanSend(player)) return;
        try
        {
            await _bridge.SendResponseAsync(player, response).ConfigureAwait(false);
        }
        catch (Exception ex) when (NativeBridgeProtocol.IsOutputFailure(player, ex))
        {
            // Player disconnected or output closed while sending.
        }
        catch (Exception ex)
        {
            _log?.Invoke($"Failed to send bug-reporter response: {ex.Message}");
        }
    }

    static bool TryParseRequest(
        string payloadJson,
        out BugReportSubmitRequest? request,
        out int requestId,
        out string? error)
    {
        request = null;
        requestId = 0;
        error = null;

        try
        {
            using var doc = JsonDocument.Parse(payloadJson, NativeBridgeProtocol.UntrustedJsonOptions);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                error = "Malformed bug report payload.";
                return false;
            }

            JsonElement root = doc.RootElement;
            requestId = NativeBridgeProtocol.GetInt(root, "requestId", 0);
            string rawAction = NativeBridgeProtocol.GetString(root, "action", "capture").Trim();
            bool submitNow = NativeBridgeProtocol.GetBool(root, "submitNow",
                fallback: string.Equals(rawAction, "submit", StringComparison.OrdinalIgnoreCase));

            if (!string.Equals(rawAction, "capture", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(rawAction, "submit", StringComparison.OrdinalIgnoreCase))
            {
                error = "Unsupported bug report action.";
                return false;
            }

            string rawCategory = SanitizeSingleLine(NativeBridgeProtocol.GetString(root, "category", "other"));
            if (rawCategory.Length > BugReporterProtocol.MaxCategoryLength || !AllowedCategories.Contains(rawCategory))
                rawCategory = "other";
            else
                rawCategory = rawCategory.ToLowerInvariant();

            string summary = SanitizeSingleLine(NativeBridgeProtocol.GetString(root, "summary", ""));
            if (summary.Length == 0)
            {
                error = "Summary is required.";
                return false;
            }
            if (summary.Length > BugReporterProtocol.MaxSummaryLength)
            {
                error = $"Summary exceeds {BugReporterProtocol.MaxSummaryLength} characters.";
                return false;
            }

            string description = SanitizeMultiline(NativeBridgeProtocol.GetString(root, "description", ""));
            if (description.Length > BugReporterProtocol.MaxDescriptionLength)
            {
                error = $"Details exceed {BugReporterProtocol.MaxDescriptionLength} characters.";
                return false;
            }

            request = new BugReportSubmitRequest(
                Action: submitNow ? "submit" : "capture",
                Category: rawCategory,
                Summary: summary,
                Description: description,
                SubmitNow: submitNow,
                RequestId: requestId);
            return true;
        }
        catch (JsonException)
        {
            error = "Invalid JSON in bug report request.";
            return false;
        }
    }

    static string SanitizeSingleLine(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (c is '\r' or '\n' or '\t')
                sb.Append(' ');
            else if (!char.IsControl(c))
                sb.Append(c);
        }
        return sb.ToString().Trim();
    }

    static string SanitizeMultiline(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (c == '\r')
                continue;
            if (c is '\n' or '\t' || !char.IsControl(c))
                sb.Append(c);
        }
        return sb.ToString().Trim();
    }
}
