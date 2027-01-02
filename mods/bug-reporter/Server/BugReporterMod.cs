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
    const long MinRequestIntervalMs = 500;
    const int BoundedRequestIdScanChars = 256;

    sealed class PlayerGate
    {
        public int InFlight;
        public long LastMessageTickMs = long.MinValue;
    }

    static readonly HashSet<string> AllowedCategories = new(
        BugReporterProtocol.Categories,
        StringComparer.OrdinalIgnoreCase);

    readonly NativeBridgeProtocol _bridge = new();
    readonly List<IDisposable> _subscriptions = [];
    readonly ConditionalWeakTable<Player, PlayerGate> _gates = new();
    readonly CancellationTokenSource _disposeCts = new();
    int _disposed;
    int _activeHandlers;
    int _ctsDisposed;
    Action<string>? _log;

    bool IsDisposed => Volatile.Read(ref _disposed) != 0;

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
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        foreach (IDisposable sub in _subscriptions)
            sub.Dispose();
        _subscriptions.Clear();

        try { _disposeCts.Cancel(); }
        catch (ObjectDisposedException) { }

        TryDisposeCtsIfIdle();

        _bridge.SetLogger(null);
        _bridge.Clear();
        _gates.Clear();
        _log = null;
    }

    void TryDisposeCtsIfIdle()
    {
        if (IsDisposed
            && Volatile.Read(ref _activeHandlers) == 0
            && Interlocked.Exchange(ref _ctsDisposed, 1) == 0)
        {
            _disposeCts.Dispose();
        }
    }

    async Task<bool> OnChannelMessageAsync(Player player, string messageType, string payloadJson)
    {
        if (!string.Equals(messageType, BugReporterProtocol.SubmitRequestType, StringComparison.Ordinal))
            return false;

        Interlocked.Increment(ref _activeHandlers);
        try
        {
            if (IsDisposed || !NativeBridgeProtocol.CanSend(player))
                return true;

            PlayerGate gate = _gates.GetOrCreateValue(player);
            long nowMs = Environment.TickCount64;
            long prevMs = Volatile.Read(ref gate.LastMessageTickMs);
            if (prevMs != long.MinValue && nowMs - prevMs < MinRequestIntervalMs)
                return true;
            if (Interlocked.CompareExchange(ref gate.LastMessageTickMs, nowMs, prevMs) != prevMs)
                return true;

            if (payloadJson.Length > MaxPayloadChars)
            {
                int oversizedRequestId = TryExtractRequestIdBounded(payloadJson);
                await TrySendResponseAsync(
                    player,
                    new BugReportSubmitResponse(
                        false,
                        Error: "Bug report payload is too large.",
                        RequestId: oversizedRequestId)).ConfigureAwait(false);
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

            CancellationToken ct = _disposeCts.Token;
            try
            {
                BugReportOutcome outcome = await Game.BugReports.CaptureAsync(
                    player,
                    new BugReportRequest(
                        request!.Summary,
                        request.Description,
                        request.Category,
                        request.SubmitNow),
                    ct).ConfigureAwait(false);

                if (IsDisposed)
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
            catch (OperationCanceledException) when (IsDisposed || ct.IsCancellationRequested)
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
        finally
        {
            if (Interlocked.Decrement(ref _activeHandlers) == 0 && IsDisposed)
                TryDisposeCtsIfIdle();
        }
    }

    async Task TrySendResponseAsync(Player player, BugReportSubmitResponse response)
    {
        if (IsDisposed || !NativeBridgeProtocol.CanSend(player)) return;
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
            if (summary.Length < BugReporterProtocol.MinSummaryLength)
            {
                error = $"Summary must be at least {BugReporterProtocol.MinSummaryLength} characters.";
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

    static int TryExtractRequestIdBounded(string payloadJson)
    {
        if (string.IsNullOrEmpty(payloadJson))
            return 0;

        int headLen = Math.Min(BoundedRequestIdScanChars, payloadJson.Length);
        if (TryScanRequestId(payloadJson.AsSpan(0, headLen), out int id))
            return id;

        if (payloadJson.Length > BoundedRequestIdScanChars)
        {
            int tailStart = payloadJson.Length - BoundedRequestIdScanChars;
            if (TryScanRequestId(payloadJson.AsSpan(tailStart), out id))
                return id;
        }

        return 0;
    }

    static bool TryScanRequestId(ReadOnlySpan<char> slice, out int requestId)
    {
        requestId = 0;
        const string needle = "\"requestId\"";
        int idx = slice.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
            return false;

        int i = idx + needle.Length;
        while (i < slice.Length && char.IsWhiteSpace(slice[i]))
            i++;
        if (i >= slice.Length || slice[i] != ':')
            return false;
        i++;
        while (i < slice.Length && char.IsWhiteSpace(slice[i]))
            i++;

        int start = i;
        if (i < slice.Length && slice[i] == '-')
            i++;
        int digitStart = i;
        while (i < slice.Length && char.IsAsciiDigit(slice[i]))
            i++;

        return i > digitStart && int.TryParse(slice[start..i], out requestId);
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
