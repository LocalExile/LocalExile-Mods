using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.BugReporter;

/// <summary>
/// Minimal zero-dependency LECE <c>HostRuleset</c> (<c>0xA0</c>) <c>NMOD</c> envelope transport
/// over <c>S→C 0x02C9</c> / <c>C→S 0x02CA</c>. Uses <see cref="Utf8JsonWriter"/> and <see cref="JsonDocument"/>
/// directly so <c>System.Text.Json</c> never caches mod types in a collectible <c>AssemblyLoadContext</c>.
/// </summary>
internal sealed class NativeBridgeProtocol
{
    public const byte HostRulesetId = 0xA0;
    public const uint EnvelopeMagic = 0x4E4D4F44; // "NMOD"
    public const ushort ProtocolVersion = 1;
    public const string SystemChannel = "__host";
    public const string ModChannel = BugReporterProtocol.ChannelName;
    public const string ClientHandshakeType = "ClientHandshake";
    public const string ServerHandshakeType = "ServerHandshake";
    const string GatewayBusDomainKey = "LocalExile.NativeMods.GatewayBus.v1";
    const int MaxResponseFieldChars = 512;
    const int MaxResponseIdChars = 128;

    public static readonly JsonDocumentOptions UntrustedJsonOptions = new()
    {
        AllowDuplicateProperties = false,
        MaxDepth = 8,
    };

    sealed class ClientStatus
    {
        public volatile bool HasPlugin;
    }

    readonly ConditionalWeakTable<Player, ClientStatus> _clients = new();
    Action<string>? _log;
    long _sequence;

    public void SetLogger(Action<string>? log) => _log = log;

    public bool IsPluginReady(Player player) =>
        _clients.TryGetValue(player, out var status) && status.HasPlugin;

    public void Remove(Player player) => _clients.Remove(player);

    public void Clear() => _clients.Clear();

    public async Task<bool> TryHandleRulesetActionAsync(
        Player player,
        byte[] message,
        Func<Player, string, string, Task<bool>> onMessage)
    {
        byte row;
        byte[] payload;
        try { (row, payload) = InstanceRulesets.ReadAction(message); }
        catch (InvalidDataException) { return false; }

        if (row != HostRulesetId) return false;
        if (!TryDecodeEnvelope(payload, out string channel, out string messageType, out string payloadJson))
            return false;

        if (string.Equals(channel, SystemChannel, StringComparison.Ordinal)
            && string.Equals(messageType, ClientHandshakeType, StringComparison.Ordinal))
        {
            ClientStatus status = _clients.GetOrCreateValue(player);
            status.HasPlugin = ParseHasPlugin(payloadJson);
            if (!HasExternalGatewayBus())
            {
                await SendEnvelopeAsync(player, SystemChannel, ServerHandshakeType, SerializeServerHandshakeJson(),
                    "0x02c9 LECE ServerHandshake (0xA0)").ConfigureAwait(false);
            }
            return false; // allow other dual-side mods to observe ClientHandshake
        }

        if (!string.Equals(channel, ModChannel, StringComparison.Ordinal))
            return false;

        _clients.GetOrCreateValue(player).HasPlugin = true;
        return await onMessage(player, messageType, payloadJson).ConfigureAwait(false);
    }

    public static bool CanSend(Player player) =>
        !player.Closed && !player.LeavingArea && player.HasClient && !Program.OutputEnded(player);

    public static bool IsOutputFailure(Player player, Exception ex) =>
        ex is IOException or SocketException or ObjectDisposedException
        || (ex is OperationCanceledException or InvalidOperationException && Program.OutputEnded(player));

    public Task SendResponseAsync(Player player, BugReportSubmitResponse response)
    {
        if (!CanSend(player)) return Task.CompletedTask;
        string? reportId = TruncateSafe(response.ReportId, MaxResponseIdChars);
        string? shortId = TruncateSafe(response.ShortId, MaxResponseIdChars);
        string? issueUrl = TruncateSafe(response.IssueUrl, MaxResponseFieldChars);
        string? error = TruncateSafe(response.Error, MaxResponseFieldChars);

        var buffer = new ArrayBufferWriter<byte>(256);
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteBoolean("ok", response.Ok);
            w.WriteNumber("requestId", response.RequestId);
            if (reportId is not null) w.WriteString("reportId", reportId);
            else w.WriteNull("reportId");
            if (shortId is not null) w.WriteString("shortId", shortId);
            else w.WriteNull("shortId");
            if (issueUrl is not null) w.WriteString("issueUrl", issueUrl);
            else w.WriteNull("issueUrl");
            if (error is not null) w.WriteString("error", error);
            else w.WriteNull("error");
            w.WriteEndObject();
        }
        return SendEnvelopeAsync(
            player,
            ModChannel,
            BugReporterProtocol.SubmitResponseType,
            Encoding.UTF8.GetString(buffer.WrittenSpan),
            "0x02c9 bug-reporter response");
    }

    static string? TruncateSafe(string? value, int maxChars)
    {
        if (value is null || value.Length <= maxChars)
            return value;
        int len = maxChars;
        if (len > 0 && char.IsHighSurrogate(value[len - 1]))
            len--;
        return value[..len];
    }

    async Task SendEnvelopeAsync(
        Player player,
        string channel,
        string messageType,
        string payloadJson,
        string label)
    {
        if (!CanSend(player)) return;
        long seq = Interlocked.Increment(ref _sequence);
        byte[] envelope = EncodeEnvelope(channel, messageType, payloadJson, seq);
        if (envelope.Length > 65_500)
        {
            _log?.Invoke($"Dropped oversized {channel}/{messageType} frame ({envelope.Length} bytes > 65500).");
            return;
        }
        byte[] packet = InstanceRulesets.Data(HostRulesetId, envelope);
        try
        {
            await Program.Send(player, packet, label).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsOutputFailure(player, ex))
        {
            // Player disconnected or output closed while sending.
        }
    }

    static bool ParseHasPlugin(string payloadJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(payloadJson, UntrustedJsonOptions);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return false;
            if (!TryGetPropertyIgnoreCase(doc.RootElement, "installedMods", out JsonElement modsProp)
                && !TryGetPropertyIgnoreCase(doc.RootElement, "mods", out modsProp))
                return false;
            if (modsProp.ValueKind != JsonValueKind.Array) return false;

            foreach (JsonElement entry in modsProp.EnumerateArray())
            {
                if (entry.ValueKind == JsonValueKind.Object
                    && TryGetPropertyIgnoreCase(entry, "id", out JsonElement idProp)
                    && idProp.ValueKind == JsonValueKind.String
                    && string.Equals(idProp.GetString(), BugReporterProtocol.ModId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.ValueKind == JsonValueKind.Object)
        {
            if (obj.TryGetProperty(name, out value)) return true;
            foreach (JsonProperty prop in obj.EnumerateObject())
            {
                if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = prop.Value;
                    return true;
                }
            }
        }
        value = default;
        return false;
    }

    public static string GetString(JsonElement obj, string name, string fallback = "") =>
        TryGetPropertyIgnoreCase(obj, name, out JsonElement v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? fallback
            : fallback;

    public static bool GetBool(JsonElement obj, string name, bool fallback = false) =>
        TryGetPropertyIgnoreCase(obj, name, out JsonElement v)
        && v.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? v.GetBoolean()
            : fallback;

    public static int GetInt(JsonElement obj, string name, int fallback = 0) =>
        TryGetPropertyIgnoreCase(obj, name, out JsonElement v)
        && v.ValueKind == JsonValueKind.Number
        && v.TryGetInt32(out int parsed)
            ? parsed
            : fallback;

    static bool HasExternalGatewayBus() =>
        AppDomain.CurrentDomain.GetData(GatewayBusDomainKey) is ConcurrentDictionary<string, object> state
        && state.TryGetValue("participants", out object? registered)
        && registered is ConcurrentDictionary<string, object[]> participants
        && !participants.IsEmpty;

    static string SerializeServerHandshakeJson()
    {
        var buffer = new ArrayBufferWriter<byte>(256);
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteString("serverVersion", "LocalExile-3.29.3d");
            w.WriteString("bridgeVersion", "1.6.11");
            w.WriteNumber("protocolVersion", ProtocolVersion);
            w.WriteNumber("hostRulesetId", HostRulesetId);
            w.WriteNumber("preferredTransport", 1); // NetTransportKind.HostRuleset
            w.WriteStartArray("requiredMods");
            w.WriteEndArray();
            w.WriteStartArray("serverCapabilities");
            w.WriteStringValue(ModChannel);
            w.WriteEndArray();
            w.WriteNull("expectedContentRowMapDigest");
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    public static byte[] EncodeEnvelope(string channel, string messageType, string payloadJson, long sequence)
    {
        byte[] channelBytes = Encoding.UTF8.GetBytes(channel);
        byte[] typeBytes = Encoding.UTF8.GetBytes(messageType);
        byte[] payloadBytes = Encoding.UTF8.GetBytes(payloadJson);

        int totalLength = 4 + 2 + 2 + channelBytes.Length + 2 + typeBytes.Length + 4 + payloadBytes.Length + 8;
        byte[] buffer = new byte[totalLength];
        Span<byte> span = buffer;
        int offset = 0;

        BinaryPrimitives.WriteUInt32BigEndian(span.Slice(offset, 4), EnvelopeMagic);
        offset += 4;
        BinaryPrimitives.WriteUInt16BigEndian(span.Slice(offset, 2), ProtocolVersion);
        offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(span.Slice(offset, 2), (ushort)channelBytes.Length);
        offset += 2;
        channelBytes.CopyTo(span.Slice(offset, channelBytes.Length));
        offset += channelBytes.Length;
        BinaryPrimitives.WriteUInt16BigEndian(span.Slice(offset, 2), (ushort)typeBytes.Length);
        offset += 2;
        typeBytes.CopyTo(span.Slice(offset, typeBytes.Length));
        offset += typeBytes.Length;
        BinaryPrimitives.WriteUInt32BigEndian(span.Slice(offset, 4), (uint)payloadBytes.Length);
        offset += 4;
        payloadBytes.CopyTo(span.Slice(offset, payloadBytes.Length));
        offset += payloadBytes.Length;
        BinaryPrimitives.WriteInt64BigEndian(span.Slice(offset, 8), sequence);

        return buffer;
    }

    public static bool TryDecodeEnvelope(
        ReadOnlySpan<byte> frame,
        out string channel,
        out string messageType,
        out string payloadJson)
    {
        channel = string.Empty;
        messageType = string.Empty;
        payloadJson = string.Empty;

        if (frame.Length < 22) return false;
        int offset = 0;
        if (BinaryPrimitives.ReadUInt32BigEndian(frame.Slice(offset, 4)) != EnvelopeMagic)
            return false;
        offset += 4;

        // protocolVersion (u16 BE)
        offset += 2;

        ushort channelLen = BinaryPrimitives.ReadUInt16BigEndian(frame.Slice(offset, 2));
        offset += 2;
        if (offset + channelLen + 2 > frame.Length) return false;
        channel = Encoding.UTF8.GetString(frame.Slice(offset, channelLen));
        offset += channelLen;

        if (!string.Equals(channel, SystemChannel, StringComparison.Ordinal)
            && !string.Equals(channel, ModChannel, StringComparison.Ordinal))
            return false;

        ushort typeLen = BinaryPrimitives.ReadUInt16BigEndian(frame.Slice(offset, 2));
        offset += 2;
        if (offset + typeLen + 4 > frame.Length) return false;
        messageType = Encoding.UTF8.GetString(frame.Slice(offset, typeLen));
        offset += typeLen;

        uint payloadLen = BinaryPrimitives.ReadUInt32BigEndian(frame.Slice(offset, 4));
        offset += 4;
        if (offset + (long)payloadLen + 8 > frame.Length) return false;
        payloadJson = Encoding.UTF8.GetString(frame.Slice(offset, (int)payloadLen));
        return true;
    }
}
