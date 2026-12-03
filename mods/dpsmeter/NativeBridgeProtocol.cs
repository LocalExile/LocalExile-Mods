using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.DpsMeter;

/// <summary>LECE <c>HostRuleset</c> (<c>0xA0</c>) <c>NMOD</c> envelope transport over <c>S→C 0x02C9</c> /
/// <c>C→S 0x02CA</c>, as deathrecap's (Utf8JsonWriter / JsonDocument only: no mod type cached by System.Text.Json).</summary>
internal sealed class NativeBridgeProtocol
{
    public const byte HostRulesetId = 0xA0;
    public const uint EnvelopeMagic = 0x4E4D4F44; // "NMOD"
    public const ushort ProtocolVersion = 1;
    public const string SystemChannel = "__host";
    public const string ModChannel = DpsMeterProtocol.ChannelName;
    public const string ClientHandshakeType = "ClientHandshake";
    public const string ServerHandshakeType = "ServerHandshake";
    const string GatewayBusDomainKey = "LocalExile.NativeMods.GatewayBus.v1";

    sealed class ClientStatus { public bool HasPlugin; }

    readonly ConditionalWeakTable<Player, ClientStatus> _clients = new();
    long _sequence;

    public bool IsPluginReady(Player player) => _clients.TryGetValue(player, out var status) && status.HasPlugin;

    public void Remove(Player player) => _clients.Remove(player);

    public void Clear() => _clients.Clear();

    /// <summary>True when the message was ours (a <see cref="DpsMeterControl"/>), handed to <paramref name="control"/>.</summary>
    public async Task<bool> TryHandleRulesetActionAsync(Player player, byte[] message, Func<Player, DpsMeterControl, Task> control)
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
            _clients.GetOrCreateValue(player).HasPlugin = ParseHasPlugin(payloadJson);
            if (!HasExternalGatewayBus())
                await SendEnvelopeAsync(player, SystemChannel, ServerHandshakeType, SerializeServerHandshakeJson(),
                    "0x02c9 LECE ServerHandshake (0xA0)").ConfigureAwait(false);
            return false;
        }

        if (!string.Equals(channel, ModChannel, StringComparison.Ordinal) || messageType != nameof(DpsMeterControl)) return false;
        _clients.GetOrCreateValue(player).HasPlugin = true;
        if (ParseControl(payloadJson) is { } request) await control(player, request).ConfigureAwait(false);
        return true;
    }

    /// <summary>Sends a snapshot's text (<see cref="DpsMeterProtocol.EncodePair"/>) as a JSON string.</summary>
    public Task SendTextAsync(Player player, string text)
    {
        var buffer = new ArrayBufferWriter<byte>(1024);
        using (var w = new Utf8JsonWriter(buffer)) w.WriteStringValue(text);
        return SendEnvelopeAsync(player, ModChannel, DpsMeterProtocol.SnapshotType,
            Encoding.UTF8.GetString(buffer.WrittenSpan), "0x02c9 dpsmeter snapshot");
    }

    static DpsMeterControl? ParseControl(string payloadJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            bool on = TryGetPropertyIgnoreCase(root, "on", out var o) && o.ValueKind == JsonValueKind.True;
            bool reset = TryGetPropertyIgnoreCase(root, "reset", out var r) && r.ValueKind == JsonValueKind.True;
            return new DpsMeterControl(on, reset);
        }
        catch (JsonException) { return null; }
    }

    static bool ParseHasPlugin(string payloadJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return false;
            if (!TryGetPropertyIgnoreCase(doc.RootElement, "installedMods", out var modsProp)
                && !TryGetPropertyIgnoreCase(doc.RootElement, "mods", out modsProp))
                return false;
            if (modsProp.ValueKind != JsonValueKind.Array) return false;
            foreach (var entry in modsProp.EnumerateArray())
                if (entry.ValueKind == JsonValueKind.Object && TryGetPropertyIgnoreCase(entry, "id", out var idProp)
                    && idProp.ValueKind == JsonValueKind.String
                    && string.Equals(idProp.GetString(), DpsMeterProtocol.ModId, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
        catch (JsonException) { return false; }
    }

    static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.TryGetProperty(name, out value)) return true;
        foreach (var prop in obj.EnumerateObject())
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase)) { value = prop.Value; return true; }
        value = default;
        return false;
    }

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
            w.WriteString("bridgeVersion", "1.2.3");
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

    Task SendEnvelopeAsync(Player player, string channel, string messageType, string payloadJson, string label)
    {
        if (player.Closed || player.LeavingArea) return Task.CompletedTask;
        long seq = Interlocked.Increment(ref _sequence);
        byte[] packet = InstanceRulesets.Data(HostRulesetId, EncodeEnvelope(channel, messageType, payloadJson, seq));
        return Program.Send(player, packet, label);
    }

    public static byte[] EncodeEnvelope(string channel, string messageType, string payloadJson, long sequence)
    {
        byte[] channelBytes = Encoding.UTF8.GetBytes(channel);
        byte[] typeBytes = Encoding.UTF8.GetBytes(messageType);
        byte[] payloadBytes = Encoding.UTF8.GetBytes(payloadJson);
        byte[] buffer = new byte[4 + 2 + 2 + channelBytes.Length + 2 + typeBytes.Length + 4 + payloadBytes.Length + 8];
        Span<byte> span = buffer;
        int offset = 0;
        BinaryPrimitives.WriteUInt32BigEndian(span.Slice(offset, 4), EnvelopeMagic); offset += 4;
        BinaryPrimitives.WriteUInt16BigEndian(span.Slice(offset, 2), ProtocolVersion); offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(span.Slice(offset, 2), (ushort)channelBytes.Length); offset += 2;
        channelBytes.CopyTo(span.Slice(offset)); offset += channelBytes.Length;
        BinaryPrimitives.WriteUInt16BigEndian(span.Slice(offset, 2), (ushort)typeBytes.Length); offset += 2;
        typeBytes.CopyTo(span.Slice(offset)); offset += typeBytes.Length;
        BinaryPrimitives.WriteUInt32BigEndian(span.Slice(offset, 4), (uint)payloadBytes.Length); offset += 4;
        payloadBytes.CopyTo(span.Slice(offset)); offset += payloadBytes.Length;
        BinaryPrimitives.WriteInt64BigEndian(span.Slice(offset, 8), sequence);
        return buffer;
    }

    public static bool TryDecodeEnvelope(ReadOnlySpan<byte> frame, out string channel, out string messageType, out string payloadJson)
    {
        channel = messageType = payloadJson = string.Empty;
        if (frame.Length < 22) return false;
        int offset = 0;
        if (BinaryPrimitives.ReadUInt32BigEndian(frame.Slice(offset, 4)) != EnvelopeMagic) return false;
        offset += 4 + 2;
        ushort channelLen = BinaryPrimitives.ReadUInt16BigEndian(frame.Slice(offset, 2)); offset += 2;
        if (offset + channelLen + 2 > frame.Length) return false;
        channel = Encoding.UTF8.GetString(frame.Slice(offset, channelLen)); offset += channelLen;
        ushort typeLen = BinaryPrimitives.ReadUInt16BigEndian(frame.Slice(offset, 2)); offset += 2;
        if (offset + typeLen + 4 > frame.Length) return false;
        messageType = Encoding.UTF8.GetString(frame.Slice(offset, typeLen)); offset += typeLen;
        uint payloadLen = BinaryPrimitives.ReadUInt32BigEndian(frame.Slice(offset, 4)); offset += 4;
        if (offset + (long)payloadLen + 8 > frame.Length) return false;
        payloadJson = Encoding.UTF8.GetString(frame.Slice(offset, (int)payloadLen));
        return true;
    }
}
