using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.HeadhunterQoL;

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
    public const string ModChannel = HeadhunterQoLProtocol.ChannelName;
    public const string ClientHandshakeType = "ClientHandshake";
    public const string ServerHandshakeType = "ServerHandshake";
    const string GatewayBusDomainKey = "LocalExile.NativeMods.GatewayBus.v1";

    sealed class ClientStatus
    {
        public bool HasPlugin;
    }

    readonly ConditionalWeakTable<Player, ClientStatus> _clients = new();
    long _sequence;

    public bool IsPluginReady(Player player) =>
        _clients.TryGetValue(player, out var status) && status.HasPlugin;

    public void Remove(Player player) => _clients.Remove(player);

    public void Clear() => _clients.Clear();

    public async Task<bool> TryHandleRulesetActionAsync(
        Player player,
        byte[] message,
        Func<Player, HeadhunterTabStateRequest, Task> onTabState,
        Func<Player, HeadhunterOptionsRequest, Task> onOptions,
        Func<Player, HeadhunterClearBuffsRequest, Task> onClearBuffs,
        Func<Player, HeadhunterRemoveBuffRequest, Task> onRemoveBuff)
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
            var status = _clients.GetOrCreateValue(player);
            status.HasPlugin = ParseHasPlugin(payloadJson);

            if (!HasExternalGatewayBus())
            {
                string handshakeJson = SerializeServerHandshakeJson();
                await SendEnvelopeAsync(player, SystemChannel, ServerHandshakeType, handshakeJson,
                    "0x02c9 LECE ServerHandshake (0xA0)").ConfigureAwait(false);
            }

            return false;
        }

        if (!string.Equals(channel, ModChannel, StringComparison.Ordinal))
            return false;

        _clients.GetOrCreateValue(player).HasPlugin = true;

        if (string.Equals(messageType, HeadhunterQoLProtocol.TabStateRequestType, StringComparison.Ordinal))
        {
            var req = ReadTabStateRequest(payloadJson);
            if (req is not null)
                await onTabState(player, req).ConfigureAwait(false);
        }
        else if (string.Equals(messageType, HeadhunterQoLProtocol.OptionsRequestType, StringComparison.Ordinal))
        {
            var req = ReadOptionsRequest(payloadJson);
            if (req is not null)
                await onOptions(player, req).ConfigureAwait(false);
        }
        else if (string.Equals(messageType, HeadhunterQoLProtocol.ClearBuffsRequestType, StringComparison.Ordinal))
        {
            await onClearBuffs(player, new HeadhunterClearBuffsRequest(true)).ConfigureAwait(false);
        }
        else if (string.Equals(messageType, HeadhunterQoLProtocol.RemoveBuffRequestType, StringComparison.Ordinal))
        {
            var req = ReadRemoveBuffRequest(payloadJson);
            if (req is not null)
                await onRemoveBuff(player, req).ConfigureAwait(false);
        }

        return true;
    }

    public Task SendSnapshotAsync(Player player, HeadhunterSnapshotNotification snapshot)
    {
        if (player.Closed || player.LeavingArea) return Task.CompletedTask;

        var buffer = new ArrayBufferWriter<byte>(512);
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteNumber("totalCount", snapshot.TotalCount);
            writer.WriteBoolean("paused", snapshot.Paused);
            writer.WriteStartArray("buffs");
            for (int i = 0; i < snapshot.Buffs.Count; i++)
            {
                var buff = snapshot.Buffs[i];
                writer.WriteStartObject();
                writer.WriteString("name", buff.Name);
                writer.WriteString("modId", buff.ModId);
                writer.WriteNumber("remainingSeconds", Math.Round(buff.RemainingSeconds, 2));
                writer.WriteString("source", buff.Source);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        string json = Encoding.UTF8.GetString(buffer.WrittenSpan);
        return SendEnvelopeAsync(player, ModChannel, HeadhunterQoLProtocol.SnapshotNotificationType, json,
            "0x02c9 headhunterqol snapshot");
    }

    static HeadhunterTabStateRequest? ReadTabStateRequest(string payloadJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            if (TryGetPropertyIgnoreCase(doc.RootElement, "open", out var openProp)
                && openProp.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                return new HeadhunterTabStateRequest(openProp.GetBoolean());
            }
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    static HeadhunterOptionsRequest? ReadOptionsRequest(string payloadJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            bool blockShroud = TryGetPropertyIgnoreCase(doc.RootElement, "blockShroudWalker", out var p1) && p1.ValueKind == JsonValueKind.True;
            bool hideClutter = TryGetPropertyIgnoreCase(doc.RootElement, "hideVisualClutter", out var p2) && p2.ValueKind == JsonValueKind.True;
            bool noGiantSize = TryGetPropertyIgnoreCase(doc.RootElement, "disableGiantSize", out var p3) && p3.ValueKind == JsonValueKind.True;
            bool stealEssence = TryGetPropertyIgnoreCase(doc.RootElement, "stealEssenceMods", out var p4) && p4.ValueKind == JsonValueKind.True;
            bool stealTorment = TryGetPropertyIgnoreCase(doc.RootElement, "stealTormentedMods", out var p5) && p5.ValueKind == JsonValueKind.True;
            bool stealDelirium = TryGetPropertyIgnoreCase(doc.RootElement, "stealDeliriumMods", out var p6) && p6.ValueKind == JsonValueKind.True;
            bool stealWisp = TryGetPropertyIgnoreCase(doc.RootElement, "stealWispMods", out var p7) && p7.ValueKind == JsonValueKind.True;
            bool stealMagic = TryGetPropertyIgnoreCase(doc.RootElement, "stealMagicMods", out var p8) && p8.ValueKind == JsonValueKind.True;
            return new HeadhunterOptionsRequest(blockShroud, hideClutter, noGiantSize,
                stealEssence, stealTorment, stealDelirium, stealWisp, stealMagic);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    static HeadhunterRemoveBuffRequest? ReadRemoveBuffRequest(string payloadJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            if (TryGetPropertyIgnoreCase(doc.RootElement, "modId", out var idProp)
                && idProp.ValueKind == JsonValueKind.String
                && idProp.GetString() is { Length: > 0 } modId)
            {
                return new HeadhunterRemoveBuffRequest(modId);
            }
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    static bool ParseHasPlugin(string payloadJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            if (!TryGetPropertyIgnoreCase(doc.RootElement, "installedMods", out var modsProp)
                && !TryGetPropertyIgnoreCase(doc.RootElement, "mods", out modsProp))
            {
                return false;
            }
            if (modsProp.ValueKind != JsonValueKind.Array)
                return false;

            foreach (var entry in modsProp.EnumerateArray())
            {
                if (entry.ValueKind == JsonValueKind.Object
                    && TryGetPropertyIgnoreCase(entry, "id", out var idProp)
                    && idProp.ValueKind == JsonValueKind.String
                    && string.Equals(idProp.GetString(), HeadhunterQoLProtocol.ModId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.TryGetProperty(name, out value)) return true;
        foreach (var prop in obj.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    static bool HasExternalGatewayBus() =>
        AppDomain.CurrentDomain.GetData(GatewayBusDomainKey) is not null;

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
        byte[] envelope = EncodeEnvelope(channel, messageType, payloadJson, seq);
        byte[] packet = InstanceRulesets.Data(HostRulesetId, envelope);
        return Program.Send(player, packet, label);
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

    public static bool TryDecodeEnvelope(ReadOnlySpan<byte> frame, out string channel, out string messageType, out string payloadJson)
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
