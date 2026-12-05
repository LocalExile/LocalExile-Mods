using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.AtlasExpansion;

/// <summary>
/// NativeMods <c>0x02c9</c>/<c>0x02ca</c> GatewayBus bridge (<c>HostRulesetId = 0xA0</c>, magic <c>0x4E4D4F44</c>
/// <c>"NMOD"</c>) matching <c>LocalExile.Client.Sdk.Protocol.MessageCodec</c> so <c>atlasexpansion.Client.dll</c> talks
/// over <c>INetChannel</c> natively with zero HTTP polling and zero conflict with <c>crucible.dll</c>.
/// </summary>
internal static class AtlasExpansionBus
{
    public const byte HostRulesetId = 0xA0;
    public const uint EnvelopeMagic = 0x4E4D4F44; // "NMOD"
    public const ushort ProtocolVersion = 1;
    public const string SystemChannel = "__host";
    public const string ModChannel = "atlasexpansion";
    const string GatewayBusDomainKey = "LocalExile.NativeMods.GatewayBus.v1";

    static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    static readonly ConditionalWeakTable<Player, ClientState> Clients = new();
    static long _sequence;

    sealed class ClientState
    {
        public bool HasNativeHost;
        public bool HasClientPlugin;
    }

    public static bool HasClientPlugin(Player player) =>
        Clients.TryGetValue(player, out var st) && st.HasClientPlugin;

    public static void Remove(Player player) => Clients.Remove(player);

    public static async Task<bool> TryHandleRulesetActionAsync(
        Player player,
        byte[] packet,
        Func<Player, Task> onRequestState,
        Func<Player, string, Task> onAllocate,
        Func<Player, string, Task> onRefund,
        Func<Player, Task> onRefundAll)
    {
        // C→S 0x02ca: decoded via InstanceRulesets.ReadAction
        if (packet.Length < 4) return false;
        var (row, rawPayload) = InstanceRulesets.ReadAction(packet);
        if (row != HostRulesetId) return false;
        if (!TryDecodeEnvelope(rawPayload, out string channel, out string msgType, out string payloadJson))
            return false;

        if (channel == SystemChannel && msgType == "ClientHandshake")
        {
            var st = Clients.GetOrCreateValue(player);
            st.HasNativeHost = true;
            if (ParseHasPlugin(payloadJson, ModChannel))
                st.HasClientPlugin = true;

            // Only emit ServerHandshake if no external GatewayBus is loaded AND crucible didn't already answer.
            // Crucible registers at LeagueModRank (before ModRank), so if crucible didn't consume it, we reply cleanly.
            if (AppDomain.CurrentDomain.GetData(GatewayBusDomainKey) is null)
            {
                var hs = new
                {
                    serverVersion = "3.29.3d",
                    bridgeVersion = "1.0.0",
                    protocolVersion = 1,
                    hostRulesetId = (int)HostRulesetId,
                    preferredTransport = 1,
                    requiredMods = Array.Empty<string>(),
                    serverCapabilities = new[] { "ruleset-0x2c9", "atlasexpansion" },
                    expectedContentRowMapDigest = ""
                };
                await SendEnvelopeAsync(player, SystemChannel, "ServerHandshake", JsonSerializer.Serialize(hs, JsonOpts),
                    "0x02c9 NativeMods ServerHandshake (atlasexpansion)");
            }
            if (st.HasClientPlugin)
                await onRequestState(player);
            // Return false so other NativeMods server bridges (like crucible) can also observe ClientHandshake if needed.
            return false;
        }

        if (!string.Equals(channel, ModChannel, StringComparison.OrdinalIgnoreCase))
            return false;

        Clients.GetOrCreateValue(player).HasClientPlugin = true;
        switch (msgType)
        {
            case "RequestState":
                await onRequestState(player);
                return true;
            case "AllocateNode":
                if (ReadNodeId(payloadJson) is { Length: > 0 } allocId)
                    await onAllocate(player, allocId);
                return true;
            case "RefundNode":
                if (ReadNodeId(payloadJson) is { Length: > 0 } refundId)
                    await onRefund(player, refundId);
                return true;
            case "RefundAll":
                await onRefundAll(player);
                return true;
            default:
                return false;
        }
    }

    public static Task SendTypedAsync<T>(Player player, string msgType, T payload, string log) =>
        SendEnvelopeAsync(player, ModChannel, msgType, JsonSerializer.Serialize(payload, JsonOpts), log);

    static Task SendEnvelopeAsync(Player player, string channel, string msgType, string payloadJson, string log)
    {
        if (player.Closed || player.LeavingArea) return Task.CompletedTask;
        byte[] frame = EncodeEnvelope(channel, msgType, payloadJson, Interlocked.Increment(ref _sequence));
        return Program.Send(player, InstanceRulesets.Data(HostRulesetId, frame), log);
    }

    static bool ParseHasPlugin(string json, string id)
    {
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return false;
            foreach (string prop in new[] { "loadedMods", "mods", "plugins", "clientMods" })
            {
                if (doc.RootElement.TryGetProperty(prop, out var arr) && arr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in arr.EnumerateArray())
                    {
                        if (el.ValueKind == JsonValueKind.String && string.Equals(el.GetString(), id, StringComparison.OrdinalIgnoreCase))
                            return true;
                        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty("id", out var idEl)
                            && string.Equals(idEl.GetString(), id, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }
        }
        catch { }
        return false;
    }

    static string? ReadNodeId(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("nodeId", out var n)) return n.GetString();
            if (doc.RootElement.TryGetProperty("NodeId", out var n2)) return n2.GetString();
        }
        catch { }
        return null;
    }

    public static byte[] EncodeEnvelope(string channel, string messageType, string payloadJson, long sequence)
    {
        byte[] ch = Encoding.UTF8.GetBytes(channel);
        byte[] ty = Encoding.UTF8.GetBytes(messageType);
        byte[] pl = Encoding.UTF8.GetBytes(payloadJson);
        byte[] buf = new byte[4 + 2 + 2 + ch.Length + 2 + ty.Length + 4 + pl.Length + 8];
        int o = 0;
        BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(o, 4), EnvelopeMagic); o += 4;
        BinaryPrimitives.WriteUInt16BigEndian(buf.AsSpan(o, 2), ProtocolVersion); o += 2;
        BinaryPrimitives.WriteUInt16BigEndian(buf.AsSpan(o, 2), (ushort)ch.Length); o += 2;
        ch.CopyTo(buf, o); o += ch.Length;
        BinaryPrimitives.WriteUInt16BigEndian(buf.AsSpan(o, 2), (ushort)ty.Length); o += 2;
        ty.CopyTo(buf, o); o += ty.Length;
        BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(o, 4), (uint)pl.Length); o += 4;
        pl.CopyTo(buf, o); o += pl.Length;
        BinaryPrimitives.WriteInt64BigEndian(buf.AsSpan(o, 8), sequence);
        return buf;
    }

    public static bool TryDecodeEnvelope(ReadOnlySpan<byte> frame, out string channel, out string messageType, out string payloadJson)
    {
        channel = messageType = payloadJson = "";
        if (frame.Length < 4 + 2 + 2 + 2 + 4 + 8) return false;
        int o = 0;
        if (BinaryPrimitives.ReadUInt32BigEndian(frame.Slice(o, 4)) != EnvelopeMagic) return false; o += 4;
        ushort ver = BinaryPrimitives.ReadUInt16BigEndian(frame.Slice(o, 2)); o += 2;
        if (ver != ProtocolVersion) return false;
        ushort chLen = BinaryPrimitives.ReadUInt16BigEndian(frame.Slice(o, 2)); o += 2;
        if (o + chLen + 2 > frame.Length) return false;
        channel = Encoding.UTF8.GetString(frame.Slice(o, chLen)); o += chLen;
        ushort tyLen = BinaryPrimitives.ReadUInt16BigEndian(frame.Slice(o, 2)); o += 2;
        if (o + tyLen + 4 > frame.Length) return false;
        messageType = Encoding.UTF8.GetString(frame.Slice(o, tyLen)); o += tyLen;
        uint plLen = BinaryPrimitives.ReadUInt32BigEndian(frame.Slice(o, 4)); o += 4;
        if (plLen > 512 * 1024 || o + (int)plLen + 8 > frame.Length) return false;
        payloadJson = Encoding.UTF8.GetString(frame.Slice(o, (int)plLen));
        return true;
    }
}
