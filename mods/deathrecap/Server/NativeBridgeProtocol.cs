using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.DeathRecap;

/// <summary>
/// Minimal zero-dependency LECE <c>HostRuleset</c> (<c>0xA0</c>) <c>NMOD</c> envelope transport
/// over <c>S→C 0x02C9</c> / <c>C→S 0x02CA</c>. Uses <see cref="Utf8JsonWriter"/> and <see cref="JsonDocument"/>
/// directly so <c>System.Text.Json</c> never caches mod types in a collectible <c>AssemblyLoadContext</c>.
/// </summary>
internal sealed class NativeBridgeProtocol
{
    public const byte HostRulesetId = 0xA0;
    public const uint EnvelopeMagic = 0x4E4D4F44; // "NMOD"
    /// <summary>LECE <c>NMOD</c> envelope codec version, matching <c>SdkVersion.ProtocolVersion</c>. The envelope is
    /// unchanged; the payload schema bump is gated by <c>serverHalf.minVersion</c> in <c>mod.json</c>.</summary>
    public const ushort ProtocolVersion = 1;
    public const string SystemChannel = "__host";
    public const string ModChannel = DeathRecapProtocol.ChannelName;
    public const string ClientHandshakeType = "ClientHandshake";
    public const string ServerHandshakeType = "ServerHandshake";
    const string GatewayBusDomainKey = "LocalExile.NativeMods.GatewayBus.v1";

    sealed class ClientStatus
    {
        public volatile bool HasPlugin;
        /// <summary>The client half's version from its handshake, or null when the handshake did not name one.</summary>
        public volatile Version? ClientVersion;
        /// <summary>The prerelease identifier from a SemVer client version, or null for a release.</summary>
        public volatile string? ClientPrerelease;
        /// <summary>Whether the handshake named a version at or above <see cref="FirstStructuredRecap"/>.</summary>
        public volatile bool SupportsStructuredRecap;
        /// <summary>Whether the handshake named a version at or above <see cref="FirstClientChatSummary"/>.</summary>
        public volatile bool SupportsClientChatSummary;
    }

    /// <summary>The first client half that understands the structured <c>killingBlow</c> payload.</summary>
    static readonly Version FirstStructuredRecap = new(1, 3, 0);

    /// <summary>The first client half that posts the one-line chat summary itself instead of relying on the server.</summary>
    static readonly Version FirstClientChatSummary = new(1, 3, 4);

    readonly ConditionalWeakTable<Player, ClientStatus> _clients = new();
    long _sequence;

    public bool IsPluginReady(Player player) =>
        _clients.TryGetValue(player, out var status) && status.HasPlugin;

    /// <summary>
    /// Whether the connected client half writes the one-line chat summary itself. Only then may the server skip its
    /// own line: a 1.3.0-1.3.3 client has no summary of its own, so skipping would leave the player with no chat line
    /// at all, and a 1.3.4 client already skips its re-sends, so the server's line would appear twice.
    /// </summary>
    public bool PostsClientChatSummary(Player player) =>
        _clients.TryGetValue(player, out var status) && status.HasPlugin && status.SupportsClientChatSummary;

    public void Remove(Player player) => _clients.Remove(player);

    public void Clear() => _clients.Clear();

    public async Task<bool> TryHandleRulesetActionAsync(Player player, byte[] message, Func<Player, DeathRecapNotification?> lastRecap)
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
            bool hasPlugin = ParseHasPlugin(payloadJson, out Version? clientVersion, out string? clientPrerelease);
            // The 1.3.0 payload carries killingBlow as an object; an older client half would fail to parse it, so
            // keep that client on chat until it is updated. Fail closed: without a parseable version we cannot tell
            // whether the client understands the structured payload, so it stays on chat only.
            bool supportsStructured = clientVersion is { } version
                && (version > FirstStructuredRecap
                    || version == FirstStructuredRecap && string.IsNullOrEmpty(clientPrerelease));
            status.ClientVersion = clientVersion;
            status.ClientPrerelease = clientPrerelease;
            status.SupportsStructuredRecap = supportsStructured;
            // The chat summary moved to the client half in 1.3.4; an older client keeps the server's line.
            status.SupportsClientChatSummary = clientVersion is { } chatVersion
                && (chatVersion > FirstClientChatSummary
                    || chatVersion == FirstClientChatSummary && string.IsNullOrEmpty(clientPrerelease));
            status.HasPlugin = hasPlugin && supportsStructured;
            if (!HasExternalGatewayBus())
                await SendEnvelopeAsync(player, SystemChannel, ServerHandshakeType, SerializeServerHandshakeJson(),
                    "0x02c9 LECE ServerHandshake (0xA0)").ConfigureAwait(false);
            return false;
        }

        if (!string.Equals(channel, ModChannel, StringComparison.Ordinal) || messageType != nameof(DeathRecapRequest))
            return false;
        // A request only from a client whose handshake proved it understands the structured payload; a request
        // must never lift the handshake downgrade (fail closed for old or unidentified clients).
        var requester = _clients.GetOrCreateValue(player);
        if (!requester.SupportsStructuredRecap) return false;
        requester.HasPlugin = true;
        if (lastRecap(player) is { } last)
            // A request only reopens or refreshes the panel, so it must not look like a fresh death: the client
            // writes the one-line chat summary for OpenPanel = false only.
            await SendRecapAsync(player, last with { OpenPanel = true }).ConfigureAwait(false);
        return true;
    }

    public Task SendRecapAsync(Player player, DeathRecapNotification recap) =>
        SendEnvelopeAsync(player, ModChannel, DeathRecapProtocol.RecapNotificationType, Payload(recap),
            "0x02c9 deathrecap recap");

    internal static string Payload(DeathRecapNotification recap)
    {
        var buffer = new ArrayBufferWriter<byte>(1024);
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteBoolean("openPanel", recap.OpenPanel);
            w.WriteNumber("totalDamage", recap.TotalDamage);
            w.WriteNumber("seconds", Math.Round(recap.Seconds, 2));
            w.WriteNumber("hits", recap.Hits);
            w.WriteStartArray("types");
            foreach (var t in recap.Types)
            {
                w.WriteStartObject();
                w.WriteString("type", t.Type);
                w.WriteNumber("taken", t.Taken);
                w.WriteNumber("mitigated", t.Mitigated);
                w.WriteNumber("overTime", t.OverTime);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteStartArray("attackers");
            foreach (var a in recap.Attackers)
            {
                w.WriteStartObject();
                w.WriteString("name", a.Name);
                w.WriteNumber("hits", a.Hits);
                w.WriteNumber("damage", a.Damage);
                w.WriteNumber("physical", a.Physical);
                w.WriteNumber("fire", a.Fire);
                w.WriteNumber("cold", a.Cold);
                w.WriteNumber("lightning", a.Lightning);
                w.WriteNumber("chaos", a.Chaos);
                w.WriteBoolean("reflected", a.Reflected);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteStartObject("killingBlow");
            w.WriteString("kind", recap.KillingBlow.Kind);
            w.WriteString("attacker", recap.KillingBlow.Attacker);
            w.WriteNumber("damage", recap.KillingBlow.Damage);
            w.WriteNumber("type", recap.KillingBlow.Type);
            w.WriteNumber("amount", recap.KillingBlow.Amount);
            w.WriteBoolean("reflected", recap.KillingBlow.Reflected);
            w.WriteEndObject();
            w.WriteStartArray("debuffs");
            foreach (var d in recap.Debuffs)
            {
                w.WriteStartObject();
                w.WriteString("kind", d.Kind);
                w.WriteString("name", d.Name);
                w.WriteStartArray("lines");
                foreach (string line in d.Lines) w.WriteStringValue(line);
                w.WriteEndArray();
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    static bool ParseHasPlugin(string payloadJson, out Version? version, out string? prerelease)
    {
        version = null;
        prerelease = null;
        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return false;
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
                    && string.Equals(idProp.GetString(), DeathRecapProtocol.ModId, StringComparison.OrdinalIgnoreCase))
                {
                    if (TryGetPropertyIgnoreCase(entry, "version", out var versionProp) && versionProp.ValueKind == JsonValueKind.String
                        && TryParseVersion(versionProp.GetString(), out Version? parsed, out string? parsedPrerelease))
                    {
                        version = parsed;
                        prerelease = parsedPrerelease;
                    }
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

    /// <summary>Parses a SemVer client half version, separating build metadata and a prerelease suffix.</summary>
    internal static bool TryParseVersion(string? text, out Version? version, out string? prerelease)
    {
        version = null;
        prerelease = null;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string core = text.Trim();
        int build = core.IndexOf('+');
        if (build >= 0) core = core[..build];
        int dash = core.IndexOf('-');
        if (dash >= 0)
        {
            prerelease = core[(dash + 1)..];
            if (prerelease.Length == 0) return false;
            core = core[..dash];
        }
        if (!Version.TryParse(core, out Version? parsed)) return false;
        // Strict 3-part SemVer: Version.TryParse also accepts "1.3.0.0", whose revision makes a
        // 1.3.0-alpha client look newer than 1.3.0 and bypasses the prerelease gate.
        if (parsed.Revision >= 0 || parsed.Build < 0) return false;
        string[] parts = core.Split('.');
        if (parts.Length != 3 || parts.Any(p => p.Length == 0 || (p.Length > 1 && p[0] == '0'))) return false;
        version = parsed;
        return true;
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
            w.WriteString("bridgeVersion", "1.6.11"); // the LECE SDK this mod's copy of the bridge is built against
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
