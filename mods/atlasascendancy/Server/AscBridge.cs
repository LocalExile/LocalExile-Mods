using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>A request read from the client half, already checked: its type and fields.</summary>
internal sealed record AscClientMessage(string Type, string? Id = null, string? Pay = null, bool Confirm = false)
{
    /// <summary>A change sent within 100 ms of the previous one: not done, answered with <see cref="AscCode.Busy"/>.</summary>
    public bool TooSoon { get; init; }

    public bool IsChange => Type != nameof(AtlasAscRequest);
}

/// <summary>
/// The LECE client half's transport: LECE's <c>NMOD</c> envelope in the host ruleset (<c>0xA0</c>) over
/// S→C <c>0x02C9</c> / C→S <c>0x02CA</c>, as <c>passiveloadouts</c> and <c>deathrecap</c> do it. JSON is read with
/// <see cref="JsonDocument"/> and written with <see cref="Utf8JsonWriter"/>, so no serializer caches this mod's types.
/// A client without the half never sends on the channel, and then nothing is sent to it. LECE's own handshake
/// (<c>__host</c>) is left to the Gateway (<c>LeceHandshake</c>), which answers it only on a server with mod areas;
/// whether the client half needs that answer before it may use this channel is not tested yet (PLAN.md 6.5).
/// </summary>
internal sealed class AscBridge
{
    const byte HostRulesetId = 0xA0;
    const uint EnvelopeMagic = 0x4E4D4F44; // "NMOD"
    const ushort ProtocolVersion = 1;
    const string Channel = AtlasAscProtocol.ChannelName;
    const int MaxRequestBytes = 1024;
    // A 0x02C9 payload holds up to 0xffff bytes with the envelope.
    const int MaxSendBytes = 60_000;

    static readonly UTF8Encoding StrictUtf8 = new(false, true);

    sealed class Seen
    {
        public long LastRequest = -1000;
        public long LastChange = -1000;
        public string? DefinitionsHash;
    }

    readonly ConditionalWeakTable<Player, Seen> _clients = new();
    readonly string _definitionsHash;
    readonly string _definitionsJson;
    long _sequence;

    /// <summary>Builds the definitions message once; throws when it could never be sent (too big for one packet), so a
    /// <c>definitions.json</c> the client half cannot receive fails the mod's load instead of every panel.</summary>
    public AscBridge(AscDefinitions defs)
    {
        _definitionsHash = defs.Hash;
        _definitionsJson = DefinitionsJson(defs);
        int size = Encode(Channel, nameof(AtlasAscDefinitions), _definitionsJson, 0).Length;
        if (size > MaxSendBytes)
            throw new InvalidDataException($"definitions.json is too big for the client half: {size} bytes sent, at most {MaxSendBytes}");
    }

    /// <summary>The client half spoke on this connection (the table is per <see cref="Player"/>, which is per
    /// connection).</summary>
    public bool HasClient(Player player) => _clients.TryGetValue(player, out _);

    /// <summary>Whether the client holds definitions <paramref name="hash"/> (it said so, or they were sent).</summary>
    public bool ClientHas(Player player, string hash) =>
        _clients.TryGetValue(player, out var seen) && Volatile.Read(ref seen.DefinitionsHash) == hash;

    /// <summary>C→S 0x2CA: a message of this mod's channel; null for anything else (left to others), or a message of the
    /// channel that is malformed, too big or too frequent (dropped).</summary>
    public AscClientMessage? Read(Player player, byte[] message)
    {
        if (message.Length > 16 * 1024 || InstanceRulesets.ActionLength(message) != message.Length) return null;
        byte row;
        byte[] payload;
        try { (row, payload) = InstanceRulesets.ReadAction(message); }
        catch (InvalidDataException) { return null; }
        if (row != HostRulesetId || !TryDecode(payload, out string type, out string json)) return null;

        AscClientMessage? parsed;
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 2, AllowDuplicateProperties = false });
            parsed = Parse(type, doc.RootElement);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException) { return null; }
        if (parsed is null) return null;

        var seen = _clients.GetOrCreateValue(player);
        long now = Environment.TickCount64;
        lock (seen)
        {
            bool request = !parsed.IsChange;
            ref long last = ref request ? ref seen.LastRequest : ref seen.LastChange;
            // A request too soon is dropped (the client asks again); a change too soon gets a "busy" answer.
            if (now - last < 100) return request ? null : parsed with { TooSoon = true };
            last = now;
            if (request) seen.DefinitionsHash = parsed.Id;
        }
        return parsed;
    }

    /// <summary>A message's fields, exactly as the contract has them; null when anything is missing, extra or wrong.</summary>
    static AscClientMessage? Parse(string type, JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) return null;
        int count = root.EnumerateObject().Count();
        switch (type)
        {
            case nameof(AtlasAscRequest):
                if (count == 0) return new AscClientMessage(type);
                if (count != 1 || !root.TryGetProperty("definitionsHash", out var hash)) return null;
                if (hash.ValueKind == JsonValueKind.Null) return new AscClientMessage(type);
                return hash.ValueKind == JsonValueKind.String && hash.GetString() is { Length: > 0 and <= 128 } h
                    ? new AscClientMessage(type, h) : null;

            case nameof(AtlasAscChoose):
                return count == 1 && Id(root, "ascendancy") is { } choice ? new AscClientMessage(type, choice) : null;

            case nameof(AtlasAscAllocate):
                return count == 1 && Id(root, "node") is { } node ? new AscClientMessage(type, node) : null;

            case nameof(AtlasAscRefund):
                return count == 2 && Id(root, "node") is { } refund
                    && Pay(root) is AtlasAscProtocol.PayRespec or AtlasAscProtocol.PayGold
                    ? new AscClientMessage(type, refund, Pay(root)) : null;

            case nameof(AtlasAscSwitch):
                return count == 3 && Id(root, "ascendancy") is { } target
                    && Pay(root) is AtlasAscProtocol.PayOrbs or AtlasAscProtocol.PayGold
                    && root.TryGetProperty("confirm", out var confirm) && confirm.ValueKind is JsonValueKind.True or JsonValueKind.False
                    ? new AscClientMessage(type, target, Pay(root), confirm.GetBoolean()) : null;

            default:
                return null;
        }

        static string? Id(JsonElement root, string name) =>
            root.TryGetProperty(name, out var e) && e.ValueKind == JsonValueKind.String
            && e.GetString() is { Length: > 0 and <= AtlasAscProtocol.MaxIdLength } id && id == id.Trim() ? id : null;

        static string? Pay(JsonElement root) =>
            root.TryGetProperty("pay", out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;
    }

    /// <summary>Sends the definitions; once sent, the client holds them.</summary>
    public async Task SendDefinitions(Player player)
    {
        if (!await Send(player, nameof(AtlasAscDefinitions), _definitionsJson, "0x02c9 atlasascendancy definitions")) return;
        if (_clients.TryGetValue(player, out var seen)) Volatile.Write(ref seen.DefinitionsHash, _definitionsHash);
    }

    static string DefinitionsJson(AscDefinitions defs) =>
        Json(w =>
        {
            w.WriteString("hash", defs.Hash);
            w.WriteNumber("maxPoints", defs.Points.Max);
            w.WriteStartObject("costs");
            w.WriteNumber("refundRespecPoints", defs.Costs.RefundRespecPoints);
            w.WriteNumber("refundGold", defs.Costs.RefundGold);
            w.WriteNumber("switchOrbs", defs.Costs.SwitchOrbs);
            w.WriteNumber("switchGold", defs.Costs.SwitchGold);
            w.WriteEndObject();
            w.WriteStartArray("ascendancies");
            foreach (var asc in defs.Ascendancies)
            {
                w.WriteStartObject();
                w.WriteString("id", asc.Id);
                w.WriteString("key", asc.Key);
                w.WriteString("name", asc.Name);
                w.WriteString("description", asc.Description);
                w.WriteStartArray("nodes");
                foreach (var node in asc.Nodes)
                {
                    w.WriteStartObject();
                    w.WriteString("id", node.Id);
                    w.WriteString("key", node.Key);
                    w.WriteString("name", node.Name);
                    w.WriteBoolean("start", node.Start);
                    Strings(w, "links", node.Links.Order(StringComparer.Ordinal));
                    Strings(w, "text", node.Text);
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                w.WriteEndObject();
            }
            w.WriteEndArray();
        });

    /// <summary>Sends the state of <paramref name="view"/> (or only a status, without a view), with a request's answer.</summary>
    public Task SendState(Player player, AscDefinitions defs, string status, AscView? view, string? code, string? message)
    {
        var state = view?.State ?? AscState.Empty;
        var allocation = view?.Allocation;
        var world = view?.World;
        string json = Json(w =>
        {
            w.WriteString("definitionsHash", defs.Hash);
            w.WriteString("status", status);
            w.WriteBoolean("unlocked", AscRules.Unlocked(state));
            w.WriteBoolean("atlasComplete", state.AtlasCompleteAt is not null);
            w.WriteBoolean("voidstones4", state.Voidstones4At is not null);
            w.WriteNumber("mapsDone", view?.MapsDone ?? 0);
            w.WriteNumber("mapsTotal", view?.MapsTotal ?? 0);
            w.WriteNumber("voidstones", view?.Voidstones ?? 0);
            w.WriteNumber("earned", AscRules.Earned(defs, state));
            if (AscRules.Chosen(defs, state) is { } chosen) w.WriteString("choice", chosen.Id); else w.WriteNull("choice");
            w.WriteNumber("activePreset", view?.ActivePreset ?? -1);
            w.WriteBoolean("presetUnlocked", view?.PresetUnlocked ?? false);
            Strings(w, "allocated", allocation?.Valid.Select(n => n.Id) ?? []);
            Strings(w, "dormant", allocation?.Dormant.Select(n => n.Id) ?? []);
            w.WriteNumber("switches", state.Switches);
            w.WriteBoolean("freeRespec", world?.FreeRespec ?? false);
            w.WriteNumber("respecPoints", world?.RespecPoints ?? -1);
            w.WriteNumber("gold", world?.Gold ?? -1);
            w.WriteNumber("orbs", world?.Orbs ?? -1);
            w.WriteNumber("rev", state.Rev);
            if (code is null) w.WriteNull("code"); else w.WriteString("code", code);
            if (message is null) w.WriteNull("message"); else w.WriteString("message", message);
        });
        return Send(player, nameof(AtlasAscState), json, $"0x02c9 atlasascendancy state{(code is null ? "" : $" ({code})")}");
    }

    /// <summary>Sends an answer without a state (<see cref="AtlasAscReply"/>).</summary>
    public Task SendReply(Player player, string code, string message)
    {
        string json = Json(w =>
        {
            w.WriteString("code", code);
            w.WriteString("message", message);
        });
        return Send(player, nameof(AtlasAscReply), json, $"0x02c9 atlasascendancy reply ({code})");
    }

    static void Strings(Utf8JsonWriter w, string name, IEnumerable<string> values)
    {
        w.WriteStartArray(name);
        foreach (string value in values) w.WriteStringValue(value);
        w.WriteEndArray();
    }

    static string Json(Action<Utf8JsonWriter> body)
    {
        var buffer = new ArrayBufferWriter<byte>(1024);
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            body(w);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>Sends one message of the channel; false when the player is leaving (nothing sent).</summary>
    async Task<bool> Send(Player player, string type, string json, string label)
    {
        if (player.Closed || player.LeavingArea) return false;
        byte[] envelope = Encode(Channel, type, json, Interlocked.Increment(ref _sequence));
        if (envelope.Length > MaxSendBytes) throw new InvalidOperationException($"{type} is {envelope.Length} bytes, over {MaxSendBytes}");
        await global::Program.Send(player, InstanceRulesets.Data(HostRulesetId, envelope), label);
        return true;
    }

    // u32 magic, u16 version, u16+bytes channel, u16+bytes type, u32+bytes JSON, i64 sequence; all big-endian.
    static byte[] Encode(string channel, string type, string json, long sequence)
    {
        byte[] c = Encoding.UTF8.GetBytes(channel), t = Encoding.UTF8.GetBytes(type), p = Encoding.UTF8.GetBytes(json);
        byte[] buffer = new byte[4 + 2 + 2 + c.Length + 2 + t.Length + 4 + p.Length + 8];
        Span<byte> s = buffer;
        int o = 0;
        BinaryPrimitives.WriteUInt32BigEndian(s[o..], EnvelopeMagic); o += 4;
        BinaryPrimitives.WriteUInt16BigEndian(s[o..], ProtocolVersion); o += 2;
        BinaryPrimitives.WriteUInt16BigEndian(s[o..], (ushort)c.Length); o += 2;
        c.CopyTo(s[o..]); o += c.Length;
        BinaryPrimitives.WriteUInt16BigEndian(s[o..], (ushort)t.Length); o += 2;
        t.CopyTo(s[o..]); o += t.Length;
        BinaryPrimitives.WriteUInt32BigEndian(s[o..], (uint)p.Length); o += 4;
        p.CopyTo(s[o..]); o += p.Length;
        BinaryPrimitives.WriteInt64BigEndian(s[o..], sequence);
        return buffer;
    }

    /// <summary>A request of this mod's channel, at most <see cref="MaxRequestBytes"/> of JSON.</summary>
    static bool TryDecode(ReadOnlySpan<byte> frame, out string type, out string json)
    {
        type = json = "";
        if (frame.Length < 22 || BinaryPrimitives.ReadUInt32BigEndian(frame) != EnvelopeMagic
            || BinaryPrimitives.ReadUInt16BigEndian(frame[4..]) != ProtocolVersion) return false;
        int o = 6;
        int cl = BinaryPrimitives.ReadUInt16BigEndian(frame[o..]); o += 2;
        if (cl is 0 or > 128 || o + cl + 2 > frame.Length) return false;
        string channel = Encoding.UTF8.GetString(frame.Slice(o, cl)); o += cl;
        int tl = BinaryPrimitives.ReadUInt16BigEndian(frame[o..]); o += 2;
        if (tl is 0 or > 128 || o + tl + 4 > frame.Length) return false;
        type = Encoding.UTF8.GetString(frame.Slice(o, tl)); o += tl;
        long pl = BinaryPrimitives.ReadUInt32BigEndian(frame[o..]); o += 4;
        if (o + pl + 8 != frame.Length || channel != Channel || pl > MaxRequestBytes) return false;
        try { json = StrictUtf8.GetString(frame.Slice(o, (int)pl)); }
        catch (DecoderFallbackException) { return false; }
        return true;
    }
}
