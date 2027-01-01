using System.Buffers;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Overlay;

/// <summary>
/// Server-side companion for the LECE <c>overlay</c> mod. Answers sync requests with the server's own state,
/// serves command metadata + captured command replies, compresses server walkable minimap grids,
/// executes permission-gated world/character actions, tracks lightweight atomic S→C opcode counts, and
/// records the times of the player's own actions while the overlay asks for them (<see cref="ActionWatch"/>).
/// </summary>
public sealed class OverlayMod : IMod, IDisposable
{
    sealed class OverlaySettings
    {
        public bool AllowGmActions { get; set; } = true;
        public bool AllowWorldTravel { get; set; } = true;
        public bool AllowCharacterEdits { get; set; } = true;
        public bool AllowMinimapTeleport { get; set; } = true;
        public bool AllowPacketCounters { get; set; } = true;
        public bool AllowActionTiming { get; set; } = true;
        public int SyncIntervalMs { get; set; } = 200;
        public string AllowedAccounts { get; set; } = "";
        /// <summary>Server reply language: en (default) or zh-Hans.</summary>
        public string Language { get; set; } = "en";
    }

    // Command usage is EN-only: ChatCommands shares one Usage string with /commands, /com and the CLI
    // JSON, and ShortUsage splits on the ASCII " (" separator, which fullwidth parentheses defeat.
    static string ChatUsage => "/overlay (show area/position summary and LECE overlay bridge status)";
    const int MaxMinimapGridDim = 2048;
    const int MaxChunkJsonBytes = 48_000;
    const int MaxMinimapCacheEntries = 16;

    sealed class PlayerState
    {
        public readonly SemaphoreSlim CommandGate = new(1, 1);
        public long LastMinimapMs;
        public ushort LastMinimapHash;
        public uint LastMinimapSeed;
        public long LastSaveMs;
        public long TimingAtMs;
        public (float Interval, float Work, float MaxWork) Timing;
    }

    readonly record struct MinimapCacheKey(ushort Hash, uint Seed, int GridW, int GridH);

    readonly NativeBridgeProtocol _bridge = new();
    readonly ActionWatch _actions = new();
    readonly List<IDisposable> _subscriptions = [];
    readonly ConditionalWeakTable<Player, PlayerState> _players = new();
    readonly object _minimapCacheGate = new();
    readonly Dictionary<MinimapCacheKey, string> _minimapCache = [];
    readonly Queue<MinimapCacheKey> _minimapCacheOrder = new();
    readonly long[] _outgoingCounts = new long[65_536];
    long _totalOutgoing;
    long _rateSampleTick = Stopwatch.GetTimestamp();
    long _rateSampleTotal;
    float _outgoingRate;
    long _countsCacheTick;
    int _cachedLiveInstances;
    int _cachedOnlinePlayers;
    int _serverGeneration;

    OverlaySettings _settings = new();
    HashSet<string>? _allowedAccounts;
    bool _outgoingHooked;
    int _langToken;
    string _version = "";

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        _version = mod.Manifest.Version;
        _settings = mod.Settings<OverlaySettings>();
        _langToken = OverlayLang.Claim(IsSimplifiedChinese(_settings.Language));
        _settings.SyncIntervalMs = Math.Clamp(_settings.SyncIntervalMs, 50, 5000);
        _allowedAccounts = ParseAllowedAccounts(_settings.AllowedAccounts);
        _serverGeneration = Random.Shared.Next(1, int.MaxValue);
        _bridge.SetLogger(msg => mod.Log(msg));

        if (_settings.AllowPacketCounters || _settings.AllowActionTiming)
        {
            Program.Outgoing += OnOutgoingPacket;
            _outgoingHooked = true;
        }

        _subscriptions.Add(GameEvents.Packet(InstanceRulesets.ActionId).Add(id,
            (player, msg) => _bridge.TryHandleRulesetActionAsync(player, msg, OnOverlayMessageAsync, SendHelloBundleAsync)));

        _subscriptions.Add(GameEvents.PlayerLeaving.Add(id, (player, _) =>
        {
            _bridge.Remove(player);
            _players.Remove(player);
            return Task.CompletedTask;
        }));

        if (_settings.AllowActionTiming)
        {
            // Watch only: false leaves the message to the server's own handler.
            foreach (ushort opcode in (ushort[])[InstanceProtocol.UseSkillAtLocationId,
                InstanceTransfer.UseSkillOnObjectId,
                InstanceProtocol.LockstepMoveStartId, InstanceProtocol.LockstepUseOnObjectId,
                InstanceProtocol.UseInstantSkillAtLocationId, InstanceProtocol.UseInstantSkillId])
            {
                _subscriptions.Add(GameEvents.Packet(opcode).Add(id, (player, msg) =>
                {
                    _actions.OnRequest(player, opcode, msg);
                    return Task.FromResult(false);
                }));
            }
            _subscriptions.Add(GameEvents.CharacterAtRest.Add(id, player =>
            {
                _actions.Forget(player);
                return Task.CompletedTask;
            }));
        }

        _subscriptions.Add(GameEvents.Command(id, "overlay", ChatUsage, async (player, _) =>
        {
            var (x, y) = player.Walk.Position(player.Clock.Elapsed.TotalSeconds);
            bool ready = _bridge.IsPluginReady(player);
            int areas = AreaFrames.LiveAreas().Length;
            bool zh = OverlayLang.Zh;
            await player.Commands!.Reply(
                (zh
                    ? $"覆盖层：区域={player.Layout.Id}（0x{player.Layout.Hash:x4}，种子 {player.Seed}）位置=({x}, {y}) 网格={player.Layout.GridW}x{player.Layout.GridH} "
                    : $"Overlay: area={player.Layout.Id} (0x{player.Layout.Hash:x4}, seed {player.Seed}) pos=({x}, {y}) grid={player.Layout.GridW}x{player.Layout.GridH} ") +
                (zh
                    ? $"实例数={areas} 桥接={(ready ? "已连接（按 Insert）" : "未连接（使用聊天替代）")}。"
                    : $"instances={areas} bridge={(ready ? "connected (press Insert)" : "not connected (chat fallback)")}."));
        }));

        mod.Log($"Loaded (sync={_settings.SyncIntervalMs}ms, packets={_settings.AllowPacketCounters}, gm={_settings.AllowGmActions}).");
    }

    public void Dispose()
    {
        if (_outgoingHooked)
        {
            Program.Outgoing -= OnOutgoingPacket;
            _outgoingHooked = false;
        }
        foreach (IDisposable sub in _subscriptions) sub.Dispose();
        _subscriptions.Clear();
        _bridge.Clear();
        _bridge.SetLogger(null);
        _actions.Clear();
        _players.Clear();
        lock (_minimapCacheGate)
        {
            _minimapCache.Clear();
            _minimapCacheOrder.Clear();
        }
        OverlayLang.Release(_langToken);
        _langToken = 0;
    }

    // ModSettings choice validation accepts only the exact values en and zh-Hans; mirror that strict comparison.
    static bool IsSimplifiedChinese(string? language) => string.Equals(language, "zh-Hans", StringComparison.Ordinal);

    (int LiveInstances, int OnlinePlayers) GetCachedPopulationCounts()
    {
        long now = Stopwatch.GetTimestamp();
        long prev = Interlocked.Read(ref _countsCacheTick);
        if (prev == 0 || (now - prev) >= Stopwatch.Frequency)
        {
            if (Interlocked.CompareExchange(ref _countsCacheTick, now, prev) == prev)
            {
                int live = AreaFrames.LiveAreas().Length;
                int online = Program.InGame.Count;
                Volatile.Write(ref _cachedLiveInstances, live);
                Volatile.Write(ref _cachedOnlinePlayers, online);
                return (live, online);
            }
            if (prev == 0)
                return (AreaFrames.LiveAreas().Length, Program.InGame.Count);
        }
        return (Volatile.Read(ref _cachedLiveInstances), Volatile.Read(ref _cachedOnlinePlayers));
    }

    void OnOutgoingPacket(Player player, byte[] bytes)
    {
        // Zero-allocation fast path; skip completely when no overlay client has completed handshake.
        if (_bridge.ReadyClientCount <= 0 || bytes.Length < 2) return;
        _actions.OnOutgoing(player, bytes);
        if (!_settings.AllowPacketCounters) return;
        ushort opcode = BinaryPrimitives.ReadUInt16BigEndian(bytes);
        Interlocked.Increment(ref _outgoingCounts[opcode]);
        Interlocked.Increment(ref _totalOutgoing);
    }

    float SampleOutgoingRate()
    {
        long now = Stopwatch.GetTimestamp();
        long prev = Interlocked.Read(ref _rateSampleTick);
        double elapsed = (now - prev) / (double)Stopwatch.Frequency;
        if (elapsed >= 0.5 && Interlocked.CompareExchange(ref _rateSampleTick, now, prev) == prev)
        {
            long total = Interlocked.Read(ref _totalOutgoing);
            long prevTotal = Interlocked.Exchange(ref _rateSampleTotal, total);
            float rate = (float)Math.Max(0.0, (total - prevTotal) / elapsed);
            Volatile.Write(ref _outgoingRate, rate);
            return rate;
        }
        return Volatile.Read(ref _outgoingRate);
    }

    /// <summary>How often this area's frames ran over the last second, and how long their work took. There is no global
    /// server tick: each area has its own frames, and they stop while it is paused.</summary>
    static (float Interval, float Work, float MaxWork) FrameTiming(Player player, PlayerState state)
    {
        long now = Environment.TickCount64;
        // Budget() locks and copies the whole ring.
        if (state.TimingAtMs != 0 && now - state.TimingAtMs < 1000) return state.Timing;
        var frames = player.Frames.Budget().AsSpan();
        if (frames.Length > 31) frames = frames[^31..];
        if (frames.Length < 2) return default;
        state.TimingAtMs = now;
        double work = 0, most = 0;
        foreach (ref readonly var frame in frames)
        {
            work += frame.TotalMs;
            most = Math.Max(most, frame.TotalMs);
        }
        double interval = (frames[^1].Time - frames[0].Time) * 1000.0 / (frames.Length - 1);
        return state.Timing = (double.IsFinite(interval) ? (float)interval : 0f, (float)(work / frames.Length),
            (float)most);
    }

    static HashSet<string>? ParseAllowedAccounts(string csv)
    {
        if (string.IsNullOrWhiteSpace(csv)) return null;
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string part in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            set.Add(part);
        return set.Count > 0 ? set : null;
    }

    bool IsAccountAllowed(Player player) =>
        _allowedAccounts is null || (!string.IsNullOrEmpty(player.Character.Account) && _allowedAccounts.Contains(player.Character.Account));

    async Task SendHelloBundleAsync(Player player)
    {
        await SendHelloAckAsync(player).ConfigureAwait(false);
        await SendCommandListAsync(player).ConfigureAwait(false);
        await SendSyncTickAsync(player).ConfigureAwait(false);
    }

    async Task<bool> OnOverlayMessageAsync(Player player, string messageType, string payloadJson)
    {
        JsonDocument? doc = null;
        try
        {
            doc = string.IsNullOrWhiteSpace(payloadJson) ? JsonDocument.Parse("{}") : JsonDocument.Parse(payloadJson);
        }
        catch (JsonException)
        {
            return true;
        }

        using (doc)
        {
            JsonElement root = doc.RootElement;
            switch (messageType)
            {
                case OverlayProtocol.HelloReqType:
                    await SendHelloBundleAsync(player).ConfigureAwait(false);
                    return true;

                case OverlayProtocol.CmdReqType:
                    await HandleCommandReqAsync(player, root).ConfigureAwait(false);
                    return true;

                case OverlayProtocol.SyncReqType:
                    await SendSyncTickAsync(player).ConfigureAwait(false);
                    return true;

                case OverlayProtocol.MinimapReqType:
                    await HandleMinimapReqAsync(player, root).ConfigureAwait(false);
                    return true;

                case OverlayProtocol.WorldReqType:
                    await HandleWorldReqAsync(player, root).ConfigureAwait(false);
                    return true;

                case OverlayProtocol.WorldActionType:
                    await HandleWorldActionAsync(player, root).ConfigureAwait(false);
                    return true;

                case OverlayProtocol.CharActionType:
                    await HandleCharActionAsync(player, root).ConfigureAwait(false);
                    return true;

                case OverlayProtocol.PacketReqType:
                    await HandlePacketReqAsync(player, root).ConfigureAwait(false);
                    return true;

                case OverlayProtocol.ActionReqType:
                    await HandleActionReqAsync(player, root).ConfigureAwait(false);
                    return true;

                default:
                    return false;
            }
        }
    }

    Task SendHelloAckAsync(Player player)
    {
        int totalAreas = AreaTransitionCatalog.Areas.Count();
        bool allowed = IsAccountAllowed(player);
        string account = player.Character.Account ?? "";
        return _bridge.SendJsonAsync(player, OverlayProtocol.HelloAckType, w =>
        {
            w.WriteStartObject();
            w.WriteString("serverVersion", ServerBuild.Current.Label);
            w.WriteString("serverBuild", ServerBuild.Current.Details);
            w.WriteBoolean("allowGmActions", _settings.AllowGmActions && allowed);
            w.WriteBoolean("allowWorldTravel", _settings.AllowWorldTravel && allowed);
            w.WriteBoolean("allowCharacterEdits", _settings.AllowCharacterEdits && allowed);
            w.WriteBoolean("allowMinimapTeleport", _settings.AllowMinimapTeleport && allowed);
            w.WriteBoolean("allowPacketCounters", _settings.AllowPacketCounters && allowed);
            w.WriteNumber("syncIntervalMs", _settings.SyncIntervalMs);
            w.WriteBoolean("accountAllowed", allowed);
            w.WriteString("accountName", account);
            w.WriteNumber("totalAreas", totalAreas);
            w.WriteString("overlayVersion", _version);
            w.WriteBoolean("allowActionTiming", _settings.AllowActionTiming && allowed);
            w.WriteEndObject();
        });
    }

    async Task SendCommandListAsync(Player player)
    {
        var all = Program.CommandUsages()
            .OrderBy(static c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Batch by exact UTF-8 JSON byte budget so chunks stay below the 65,500-byte envelope cap.
        var chunks = new List<List<(string Name, string Usage, IReadOnlyList<string> Arguments)>>();
        var current = new List<(string Name, string Usage, IReadOnlyList<string> Arguments)>(64);
        int currentBytes = 64;
        var scratch = new ArrayBufferWriter<byte>(256);

        int maxEntryBytes = MaxChunkJsonBytes - 64;
        static int MeasureEntry(ArrayBufferWriter<byte> buf, string name, string usage, IReadOnlyList<string> args)
        {
            buf.Clear();
            using (var w = new Utf8JsonWriter(buf))
            {
                w.WriteStartObject();
                w.WriteString("name", name);
                w.WriteString("usage", usage);
                w.WriteStartArray("arguments");
                foreach (string a in args) w.WriteStringValue(a);
                w.WriteEndArray();
                w.WriteEndObject();
            }
            return buf.WrittenCount + 1;
        }

        foreach (var entry in all)
        {
            string name = entry.Name;
            string usage = entry.Usage;
            IReadOnlyList<string> args = entry.Arguments;
            int entryBytes = MeasureEntry(scratch, name, usage, args);
            if (entryBytes > maxEntryBytes)
            {
                args = [];
                name = TruncateSafe(name, 256);
                int maxUsage = Math.Min(usage.Length, 4096);
                usage = TruncateSafe(usage, maxUsage);
                entryBytes = MeasureEntry(scratch, name, usage, args);
                while (entryBytes > maxEntryBytes && maxUsage > 0)
                {
                    maxUsage /= 2;
                    usage = TruncateSafe(usage, maxUsage);
                    entryBytes = MeasureEntry(scratch, name, usage, args);
                }
            }
            if (current.Count > 0 && currentBytes + entryBytes > MaxChunkJsonBytes)
            {
                chunks.Add(current);
                current = new List<(string Name, string Usage, IReadOnlyList<string> Arguments)>(64);
                currentBytes = 64;
            }
            current.Add((name, usage, args));
            currentBytes += entryBytes;
        }
        chunks.Add(current);

        int chunkCount = chunks.Count;
        for (int ci = 0; ci < chunkCount; ci++)
        {
            var batch = chunks[ci];
            int idx = ci;
            await _bridge.SendJsonAsync(player, OverlayProtocol.CmdListType, w =>
            {
                w.WriteStartObject();
                w.WriteNumber("chunkIndex", idx);
                w.WriteNumber("chunkCount", chunkCount);
                w.WriteStartArray("commands");
                foreach (var (name, usage, args) in batch)
                {
                    w.WriteStartObject();
                    w.WriteString("name", name);
                    w.WriteString("usage", usage);
                    w.WriteStartArray("arguments");
                    foreach (string a in args) w.WriteStringValue(a);
                    w.WriteEndArray();
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                w.WriteEndObject();
            }).ConfigureAwait(false);
        }
    }

    async Task HandleCommandReqAsync(Player player, JsonElement root)
    {
        int reqId = NativeBridgeProtocol.GetInt(root, "requestId");
        string raw = NativeBridgeProtocol.GetString(root, "commandLine").Trim();
        bool zh = OverlayLang.Zh;
        if (string.IsNullOrEmpty(raw))
        {
            await SendCmdRespAsync(player, reqId, raw, false, 0, [OverlayLang.T(zh, "Empty command.", "命令为空。")]).ConfigureAwait(false);
            return;
        }

        if (!_settings.AllowGmActions || !IsAccountAllowed(player))
        {
            await SendCmdRespAsync(player, reqId, raw, false, 0, [OverlayLang.T(zh, "Blocked by overlay settings.json (allowGmActions / allowedAccounts).", "已被 overlay 的 settings.json 阻止（allowGmActions / allowedAccounts）。")]).ConfigureAwait(false);
            return;
        }

        string line = raw.StartsWith('/') ? raw : "/" + raw;
        var scratch = new ArrayBufferWriter<byte>(256);
        static int MeasureJsonString(ArrayBufferWriter<byte> buf, string s)
        {
            buf.Clear();
            using (var w = new Utf8JsonWriter(buf))
                w.WriteStringValue(s);
            return buf.WrittenCount + 1;
        }

        string respLine = MeasureJsonString(scratch, line) > 4096 ? TruncateSafe(line, 512) : line;
        var captured = new List<string>(8);
        int capturedBytes = 96 + MeasureJsonString(scratch, respLine);
        bool truncated = false;
        void AddCapturedLine(string s)
        {
            if (truncated) return;
            // Measure exact escaped UTF-8 JSON bytes so escape-heavy lines never blow the 65,500 B envelope.
            int exact = MeasureJsonString(scratch, s);
            if (captured.Count >= 120 || capturedBytes + exact > MaxChunkJsonBytes)
            {
                truncated = true;
                captured.Add(zh ? "...（已截断）" : "... (truncated)");
                return;
            }
            captured.Add(s);
            capturedBytes += exact;
        }

        var sw = Stopwatch.StartNew();
        bool ok = false;

        try
        {
            // Handle /commands directly so output stays in the overlay Results drawer instead of chat.
            string[] parts = line[1..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 0 && (parts[0].Equals("commands", StringComparison.OrdinalIgnoreCase) || parts[0].Equals("com", StringComparison.OrdinalIgnoreCase)))
            {
                string filter = parts.Length > 1 ? parts[1] : "";
                var matched = Program.CommandUsages()
                    .Where(c => filter.Length == 0 || c.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) || c.Usage.Contains(filter, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(static c => c.Name, StringComparer.OrdinalIgnoreCase)
                    .Take(100);
                foreach (var c in matched) AddCapturedLine(c.Usage);
                ok = true;
            }
            else
            {
                ok = await RunCapturedAsync(player, line, AddCapturedLine).ConfigureAwait(false);
                if (!ok && captured.Count == 0 && parts.Length > 0)
                    AddCapturedLine(zh ? $"未知命令 /{parts[0]}。请使用帮助标签页或 /commands。" : $"Unknown command /{parts[0]}. Use Help tab or /commands.");
                else if (captured.Count == 0 && ok)
                    AddCapturedLine(OverlayLang.T(zh, "(command executed with no text output)", "（命令已执行，无文本输出）"));
            }
        }
        catch (Exception ex)
        {
            ok = false;
            AddCapturedLine(zh ? $"错误：{ex.Message}" : $"Error: {ex.Message}");
        }

        sw.Stop();
        await SendCmdRespAsync(player, reqId, respLine, ok, Math.Round(sw.Elapsed.TotalMilliseconds, 2), captured).ConfigureAwait(false);
    }

    async Task<bool> RunCapturedAsync(Player player, string line, Action<string> append)
    {
        PlayerState state = _players.GetOrCreateValue(player);
        await state.CommandGate.WaitAsync().ConfigureAwait(false);
        try
        {
            // Leaving or unloading removes the state. Do not run requests queued behind a departing player.
            if (!_players.TryGetValue(player, out var current) || current != state)
                return false;

            ChatCommands commands = Program.Commands(player);
            // Handlers read player.Commands.Reply, but only replies in this async flow belong to this request.
            var inCommand = new AsyncLocal<bool>();
            var gate = new object();
            bool active = true;
            ChatCommands? previous = null;
            var capture = new ChatCommands
            {
                Send = commands.Send,
                Reply = text =>
                {
                    lock (gate)
                    {
                        if (active && inCommand.Value)
                        {
                            if (!string.IsNullOrEmpty(text))
                                foreach (string part in text.Split('\n')) append(part.TrimEnd('\r'));
                            return Task.CompletedTask;
                        }
                    }
                    return (previous ?? commands).Reply(text);
                },
            };

            previous = Interlocked.Exchange(ref player.Commands, capture);
            try
            {
                inCommand.Value = true;
                return await commands.RunAsync(line).ConfigureAwait(false);
            }
            finally
            {
                lock (gate) active = false;
                inCommand.Value = false;
                // ForgetCommands can replace our table with Emptied() during a reload. It copies Reply,
                // so detach that copy too, without reattaching unloaded handlers or replacing fresh chat.
                ChatCommands? installed = Interlocked.CompareExchange(ref player.Commands, previous, capture);
                if (installed != capture && installed?.Reply == capture.Reply)
                    Interlocked.CompareExchange(ref player.Commands, commands.Emptied(), installed);
            }
        }
        finally
        {
            state.CommandGate.Release();
        }
    }

    static string TruncateSafe(string s, int maxChars)
    {
        if (s.Length <= maxChars) return s;
        if (maxChars <= 0) return "...";
        int end = maxChars;
        if (end < s.Length && char.IsHighSurrogate(s[end - 1])) end--;
        return end > 0 ? string.Concat(s.AsSpan(0, end), "...") : "...";
    }

    Task SendCmdRespAsync(Player player, int reqId, string line, bool ok, double elapsedMs, IReadOnlyList<string> lines) =>
        _bridge.SendJsonAsync(player, OverlayProtocol.CmdRespType, w =>
        {
            w.WriteStartObject();
            w.WriteNumber("requestId", reqId);
            w.WriteString("commandLine", line);
            w.WriteBoolean("ok", ok);
            w.WriteNumber("elapsedMs", elapsedMs);
            w.WriteStartArray("lines");
            foreach (string l in lines) w.WriteStringValue(l);
            w.WriteEndArray();
            w.WriteEndObject();
        });

    Task SendSyncTickAsync(Player player)
    {
        AreaLayout layout = player.Layout;
        double now = player.Clock.Elapsed.TotalSeconds;
        var (gx, gy) = player.Walk.Position(now);
        var (faceX, faceY) = player.Walk.Facing(now);
        bool moving = player.Walk.Moving(now);
        var destination = player.Walk.Destination;
        var timing = FrameTiming(player, _players.GetOrCreateValue(player));
        IPlayerWorld world = Program.WorldOf(player);
        var pools = player.Pools;
        string areaName = AreaTransitionCatalog.NameOf(layout.Hash) ?? layout.Id;
        var (liveInstances, onlinePlayers) = GetCachedPopulationCounts();
        float rate = _settings.AllowPacketCounters && IsAccountAllowed(player) ? SampleOutgoingRate() : 0f;
        long serverMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        int gen = _serverGeneration;

        return _bridge.SendJsonAsync(player, OverlayProtocol.SyncTickType, w =>
        {
            w.WriteStartObject();
            w.WriteNumber("serverTimeMs", serverMs);
            w.WriteString("areaId", layout.Id);
            w.WriteString("areaName", areaName);
            w.WriteNumber("areaHash", layout.Hash);
            w.WriteNumber("areaSeed", player.Seed);
            w.WriteNumber("gridX", gx);
            w.WriteNumber("gridY", gy);
            w.WriteNumber("gridW", layout.GridW);
            w.WriteNumber("gridH", layout.GridH);
            w.WriteBoolean("hasWalkable", layout.Walkable is not null);
            w.WriteBoolean("serverGenerated", layout.ServerGenerated);
            w.WriteNumber("tickMs", MathF.Round(timing.Interval, 2));
            w.WriteNumber("life", player.PlayerLife);
            w.WriteNumber("maxLife", pools.Life);
            w.WriteNumber("mana", player.PlayerMana);
            w.WriteNumber("maxMana", pools.Mana);
            w.WriteString("characterName", Program.CharacterName(player));
            w.WriteString("league", player.Character.League ?? "Standard");
            w.WriteNumber("level", pools.Level);
            w.WriteNumber("experience", player.Character.Experience);
            w.WriteNumber("gold", world.Gold);
            w.WriteNumber("passiveCount", player.Character.Passives.Count);
            w.WriteNumber("refundPoints", world.RefundPoints);
            w.WriteNumber("waypointCount", player.Character.Waypoints.Count);
            w.WriteNumber("questFlagCount", player.Character.QuestFlags.Count);
            w.WriteNumber("liveInstanceCount", liveInstances);
            w.WriteNumber("onlinePlayerCount", onlinePlayers);
            w.WriteNumber("outgoingPacketsPerSec", MathF.Round(rate, 1));
            w.WriteNumber("serverGeneration", gen);
            w.WriteString("observedMode", player.Connection.LockstepConfirmed ? "lockstep"
                : player.Connection.LockstepClient ? "unconfirmed" : "predictive");
            w.WriteStartObject("details");
            w.WriteNumber("objectId", player.Id);
            w.WriteNumber("instance", player.InstanceNumber);
            w.WriteNumber("classRow", player.Character.ClassRow);
            w.WriteString("ascendancy", player.Character.MainAscendancy.Selection?.Id);
            w.WriteNumber("energyShield", player.EnergyShield.Current);
            w.WriteNumber("maxEnergyShield", player.EnergyShield.Maximum);
            w.WriteNumber("reservedLife", player.PlayerReservedLife);
            w.WriteNumber("reservedMana", Math.Max(0, Game.ReservedMana(player)));
            w.WriteNumber("facingX", faceX);
            w.WriteNumber("facingY", faceY);
            // Before the character has turned or walked the server answers (0, -1), and older ones (0, 0).
            w.WriteBoolean("facingKnown", (faceX, faceY) != (0, 0) && (moving || (faceX, faceY) != (0, -1)));
            w.WriteBoolean("moving", moving);
            w.WriteNumber("destinationX", destination.X);
            w.WriteNumber("destinationY", destination.Y);
            w.WriteNumber("frame", player.Frames.Frame);
            w.WriteNumber("workMs", MathF.Round(timing.Work, 3));
            w.WriteNumber("maxWorkMs", MathF.Round(timing.MaxWork, 3));
            w.WriteEndObject();
            w.WriteEndObject();
        });
    }

    async Task HandleMinimapReqAsync(Player player, JsonElement root)
    {
        _ = root;
        AreaLayout layout = player.Layout;
        long nowMs = Environment.TickCount64;
        PlayerState cd = _players.GetOrCreateValue(player);
        if (cd.LastMinimapHash == layout.Hash && cd.LastMinimapSeed == player.Seed && nowMs - cd.LastMinimapMs < 1000)
            return;
        cd.LastMinimapMs = nowMs;
        cd.LastMinimapHash = layout.Hash;
        cd.LastMinimapSeed = player.Seed;

        int gw = Math.Clamp(layout.GridW, 0, MaxMinimapGridDim);
        int gh = Math.Clamp(layout.GridH, 0, MaxMinimapGridDim);
        var markers = CollectMarkers(layout);

        string encoded = string.Empty;
        bool hasWalk = layout.Walkable is not null && gw > 0 && gh > 0;
        if (hasWalk)
        {
            var cacheKey = new MinimapCacheKey(layout.Hash, player.Seed, gw, gh);
            string? cached;
            lock (_minimapCacheGate)
                _minimapCache.TryGetValue(cacheKey, out cached);

            if (cached is not null)
            {
                encoded = cached;
            }
            else
            {
                int byteCount = (gw * gh + 7) / 8;
                byte[] bits = new byte[byteCount];
                Func<int, int, bool> walkable = layout.Walkable!;
                int bitIdx = 0;
                for (int y = 0; y < gh; y++)
                {
                    for (int x = 0; x < gw; x++)
                    {
                        if (walkable(x, y))
                            bits[bitIdx >> 3] |= (byte)(1 << (bitIdx & 7));
                        bitIdx++;
                    }
                }

                using var ms = new MemoryStream(Math.Min(byteCount, 8192));
                using (var ds = new DeflateStream(ms, CompressionLevel.Fastest, leaveOpen: true))
                    ds.Write(bits, 0, bits.Length);
                encoded = Convert.ToBase64String(ms.GetBuffer(), 0, (int)ms.Length);

                lock (_minimapCacheGate)
                {
                    if (!_minimapCache.ContainsKey(cacheKey))
                    {
                        if (_minimapCacheOrder.Count >= MaxMinimapCacheEntries)
                            _minimapCache.Remove(_minimapCacheOrder.Dequeue());
                        _minimapCache[cacheKey] = encoded;
                        _minimapCacheOrder.Enqueue(cacheKey);
                    }
                }
            }
        }

        int chunkSize = OverlayProtocol.MinimapChunkChars;
        int chunkCount = Math.Max(1, (encoded.Length + chunkSize - 1) / chunkSize);
        for (int ci = 0; ci < chunkCount; ci++)
        {
            int start = ci * chunkSize;
            int len = Math.Min(chunkSize, Math.Max(0, encoded.Length - start));
            string slice = len > 0 ? encoded.Substring(start, len) : string.Empty;
            int idx = ci;
            await _bridge.SendJsonAsync(player, OverlayProtocol.MinimapChunkType, w =>
            {
                w.WriteStartObject();
                w.WriteNumber("areaHash", layout.Hash);
                w.WriteString("areaId", layout.Id);
                w.WriteNumber("areaSeed", player.Seed);
                w.WriteNumber("gridW", gw);
                w.WriteNumber("gridH", gh);
                w.WriteNumber("spawnX", layout.SpawnX);
                w.WriteNumber("spawnY", layout.SpawnY);
                w.WriteBoolean("hasWalkable", hasWalk);
                w.WriteBoolean("serverGenerated", layout.ServerGenerated);
                w.WriteNumber("chunkIndex", idx);
                w.WriteNumber("chunkCount", chunkCount);
                w.WriteString("dataBase64", slice);
                w.WriteStartArray("markers");
                if (idx == 0)
                {
                    foreach (var m in markers)
                    {
                        w.WriteStartObject();
                        w.WriteNumber("x", m.X);
                        w.WriteNumber("y", m.Y);
                        w.WriteString("kind", m.Kind);
                        w.WriteString("label", m.Label);
                        w.WriteNumber("destHash", m.DestHash);
                        w.WriteEndObject();
                    }
                }
                w.WriteEndArray();
                w.WriteEndObject();
            }).ConfigureAwait(false);
        }
    }

    static List<OverlayMinimapMarker> CollectMarkers(AreaLayout layout)
    {
        var list = new List<OverlayMinimapMarker>(layout.AreaTransitions.Length + 2)
        {
            new(layout.SpawnX, layout.SpawnY, "spawn", "Spawn"),
        };
        if (layout.Waypoint is { } wp)
            list.Add(new(wp.GridX, wp.GridY, "waypoint", "Waypoint"));
        foreach (var (_, t) in layout.AreaTransitions)
        {
            string label = AreaTransitionCatalog.NameOf(t.DestinationHash16)
                ?? AreaTransitionCatalog.IdOf(t.DestinationHash16)
                ?? $"0x{t.DestinationHash16:x4}";
            list.Add(new(t.GridX, t.GridY, "transition", label, t.DestinationHash16));
        }
        return list;
    }

    Task HandleWorldReqAsync(Player player, JsonElement root)
    {
        string filter = NativeBridgeProtocol.GetString(root, "filter").Trim();
        int maxAreas = Math.Clamp(NativeBridgeProtocol.GetInt(root, "maxAreas", 120), 10, 250);
        bool canSeeAllInstances = IsAccountAllowed(player);
        var live = canSeeAllInstances ? AreaFrames.LiveAreas() : [];
        var transitions = CollectMarkers(player.Layout);

        int total = 0;
        var matched = new List<OverlayAreaSummary>(maxAreas);
        foreach (var (id, name) in AreaTransitionCatalog.Areas)
        {
            total++;
            if (matched.Count >= maxAreas) continue;
            string display = string.IsNullOrEmpty(name) ? id : name;
            if (filter.Length == 0
                || id.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || display.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                matched.Add(new(id, display));
            }
        }

        return _bridge.SendJsonAsync(player, OverlayProtocol.WorldRespType, w =>
        {
            w.WriteStartObject();
            w.WriteStartArray("instances");
            if (canSeeAllInstances)
            {
                foreach (var (_, view) in live.Take(64))
                {
                    AreaLayout l = view.Layout;
                    w.WriteStartObject();
                    w.WriteString("areaId", l.Id);
                    w.WriteString("areaName", AreaTransitionCatalog.NameOf(l.Hash) ?? l.Id);
                    w.WriteNumber("hash", l.Hash);
                    w.WriteNumber("seed", view.Seed);
                    w.WriteNumber("gridW", l.GridW);
                    w.WriteNumber("gridH", l.GridH);
                    w.WriteString("viewPlayer", Program.CharacterName(view));
                    w.WriteEndObject();
                }
            }
            else
            {
                AreaLayout l = player.Layout;
                w.WriteStartObject();
                w.WriteString("areaId", l.Id);
                w.WriteString("areaName", AreaTransitionCatalog.NameOf(l.Hash) ?? l.Id);
                w.WriteNumber("hash", l.Hash);
                w.WriteNumber("seed", player.Seed);
                w.WriteNumber("gridW", l.GridW);
                w.WriteNumber("gridH", l.GridH);
                w.WriteString("viewPlayer", Program.CharacterName(player));
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteStartArray("transitions");
            foreach (var m in transitions)
            {
                w.WriteStartObject();
                w.WriteNumber("x", m.X);
                w.WriteNumber("y", m.Y);
                w.WriteString("kind", m.Kind);
                w.WriteString("label", m.Label);
                w.WriteNumber("destHash", m.DestHash);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteStartArray("areas");
            foreach (var a in matched)
            {
                w.WriteStartObject();
                w.WriteString("id", a.Id);
                w.WriteString("name", a.Name);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteNumber("totalAreas", total);
            w.WriteEndObject();
        });
    }

    async Task HandleWorldActionAsync(Player player, JsonElement root)
    {
        int reqId = NativeBridgeProtocol.GetInt(root, "requestId");
        string action = NativeBridgeProtocol.GetString(root, "action").Trim().ToLowerInvariant();
        int x = NativeBridgeProtocol.GetInt(root, "x");
        int y = NativeBridgeProtocol.GetInt(root, "y");
        string target = NativeBridgeProtocol.GetString(root, "target").Trim();
        bool flagValue = NativeBridgeProtocol.GetBool(root, "flagValue", true);

        if (!IsAccountAllowed(player))
        {
            await SendAckAsync(player, reqId, action, false, "Account not in overlay allowedAccounts.").ConfigureAwait(false);
            return;
        }

        try
        {
            switch (action)
            {
                case "tp":
                {
                    if (!_settings.AllowMinimapTeleport)
                    {
                        await SendAckAsync(player, reqId, action, false, "Minimap teleport disabled in settings.json.").ConfigureAwait(false);
                        return;
                    }
                    if (player.PlayerLife == 0)
                    {
                        await SendAckAsync(player, reqId, action, false, "Cannot teleport while dead.").ConfigureAwait(false);
                        return;
                    }
                    int tx = Math.Clamp(x, 0, Math.Max(0, player.Layout.GridW - 1));
                    int ty = Math.Clamp(y, 0, Math.Max(0, player.Layout.GridH - 1));
                    if (player.Layout.Walkable is { } walk && !walk(tx, ty))
                    {
                        var near = player.Layout.Near((tx, ty));
                        tx = near.X;
                        ty = near.Y;
                    }
                    using (Game.ProjectileMutation(player))
                    {
                        Interlocked.Increment(ref player.ActionCount);
                        player.Walk.Teleport(tx, ty, Game.ProjectileWorldTime(player));
                    }
                    await Game.SendWorldRecord(player, player.Id, InstanceProtocol.Teleport(player.Id, tx, ty),
                        $"0x01b7 overlay tp to ({tx}, {ty})").ConfigureAwait(false);
                    await SendAckAsync(player, reqId, action, true, $"Teleported to ({tx}, {ty}).").ConfigureAwait(false);
                    return;
                }

                case "travel":
                {
                    if (!_settings.AllowWorldTravel)
                    {
                        await SendAckAsync(player, reqId, action, false, "World travel disabled in settings.json.").ConfigureAwait(false);
                        return;
                    }
                    if (string.IsNullOrEmpty(target))
                    {
                        await SendAckAsync(player, reqId, action, false, "Missing target area id.").ConfigureAwait(false);
                        return;
                    }
                    bool moved = await Program.WorldOf(player).TravelTo(target, "overlay travel").ConfigureAwait(false);
                    await SendAckAsync(player, reqId, action, moved, moved ? $"Traveling to {target}." : $"Cannot travel to '{target}'.").ConfigureAwait(false);
                    return;
                }

                case "unlock_waypoint":
                {
                    if (!_settings.AllowWorldTravel)
                    {
                        await SendAckAsync(player, reqId, action, false, "World actions disabled in settings.json.").ConfigureAwait(false);
                        return;
                    }
                    string areaId = string.IsNullOrEmpty(target) ? player.Layout.Id : target;
                    int added = await Program.WorldOf(player).GrantWaypointsAsync([areaId], "overlay").ConfigureAwait(false);
                    await SendAckAsync(player, reqId, action, true, added > 0 ? $"Unlocked waypoint for {areaId}." : $"Waypoint {areaId} already active or unavailable.").ConfigureAwait(false);
                    return;
                }

                case "unlock_all_waypoints":
                {
                    if (!_settings.AllowWorldTravel)
                    {
                        await SendAckAsync(player, reqId, action, false, "World actions disabled in settings.json.").ConfigureAwait(false);
                        return;
                    }
                    int added = await Program.WorldOf(player).GrantWaypointsAsync(AreaTransitionCatalog.Areas.Select(static a => a.Id), "overlay").ConfigureAwait(false);
                    await SendAckAsync(player, reqId, action, true, $"Unlocked {added} new waypoint(s).").ConfigureAwait(false);
                    return;
                }

                case "set_quest_flag":
                {
                    if (!_settings.AllowWorldTravel)
                    {
                        await SendAckAsync(player, reqId, action, false, "Quest actions disabled in settings.json.").ConfigureAwait(false);
                        return;
                    }
                    if (string.IsNullOrEmpty(target) || target.Length > 128 || target.Any(char.IsControl))
                    {
                        await SendAckAsync(player, reqId, action, false, "Quest flag name must be 1..128 printable characters.").ConfigureAwait(false);
                        return;
                    }
                    await Program.WorldOf(player).SetQuestFlagsAsync([target], flagValue).ConfigureAwait(false);
                    await SendAckAsync(player, reqId, action, true, $"Quest flag '{target}' = {(flagValue ? "ON" : "OFF")}.").ConfigureAwait(false);
                    return;
                }

                case "save_now":
                {
                    if (!_settings.AllowGmActions)
                    {
                        await SendAckAsync(player, reqId, action, false, "Save now disabled in settings.json (allowGmActions).").ConfigureAwait(false);
                        return;
                    }
                    long nowMs = Environment.TickCount64;
                    PlayerState cd = _players.GetOrCreateValue(player);
                    if (nowMs - cd.LastSaveMs < 1000)
                    {
                        await SendAckAsync(player, reqId, action, false, "Save now cooldown active (1 s).").ConfigureAwait(false);
                        return;
                    }
                    cd.LastSaveMs = nowMs;
                    Program.SaveUnsavedProgressNow("overlay Save now");
                    // It reports a failed save only in the server log.
                    await SendAckAsync(player, reqId, action, true,
                        "Server ran a save. Its log reports any failure.").ConfigureAwait(false);
                    return;
                }

                default:
                    await SendAckAsync(player, reqId, action, false, $"Unknown world action '{action}'.").ConfigureAwait(false);
                    return;
            }
        }
        catch (Exception ex)
        {
            await SendAckAsync(player, reqId, action, false, ex.Message).ConfigureAwait(false);
        }
    }

    async Task HandleCharActionAsync(Player player, JsonElement root)
    {
        int reqId = NativeBridgeProtocol.GetInt(root, "requestId");
        string action = NativeBridgeProtocol.GetString(root, "action").Trim().ToLowerInvariant();
        long value = NativeBridgeProtocol.GetLong(root, "value");

        if (!_settings.AllowCharacterEdits || !IsAccountAllowed(player))
        {
            await SendAckAsync(player, reqId, action, false, "Character edits disabled in settings.json.").ConfigureAwait(false);
            return;
        }

        IPlayerWorld world = Program.WorldOf(player);
        try
        {
            switch (action)
            {
                case "set_level":
                {
                    int lvl = (int)Math.Clamp(value, 1, 100);
                    bool ok = await world.SetLevelAsync(lvl, "overlay").ConfigureAwait(false);
                    await SendAckAsync(player, reqId, action, ok, ok ? $"Level set to {lvl}." : "SetLevelAsync refused.").ConfigureAwait(false);
                    break;
                }
                case "add_gold":
                {
                    long clampedDelta = Math.Clamp(value, -(long)uint.MaxValue, uint.MaxValue);
                    uint total = await world.AddGoldAsync(clampedDelta, "overlay").ConfigureAwait(false);
                    await SendAckAsync(player, reqId, action, true, $"Gold updated ({clampedDelta:+#;-#;0}) -> {total:N0}.").ConfigureAwait(false);
                    break;
                }
                case "set_refunds":
                {
                    ushort pts = (ushort)Math.Clamp(value, 0, 200);
                    ushort now = await world.SetRefundPointsAsync(pts).ConfigureAwait(false);
                    await SendAckAsync(player, reqId, action, true, $"Refund points set to {now}.").ConfigureAwait(false);
                    break;
                }
                case "refresh_stats":
                {
                    await world.RefreshStats().ConfigureAwait(false);
                    await SendAckAsync(player, reqId, action, true, "Stats rebuilt and synced.").ConfigureAwait(false);
                    break;
                }
                default:
                    await SendAckAsync(player, reqId, action, false, $"Unknown character action '{action}'.").ConfigureAwait(false);
                    return;
            }
            await SendSyncTickAsync(player).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await SendAckAsync(player, reqId, action, false, ex.Message).ConfigureAwait(false);
        }
    }

    Task HandlePacketReqAsync(Player player, JsonElement root)
    {
        bool allowed = IsAccountAllowed(player);
        bool packetsAllowed = _settings.AllowPacketCounters && allowed;
        bool reset = NativeBridgeProtocol.GetBool(root, "reset");
        int limit = Math.Clamp(NativeBridgeProtocol.GetInt(root, "limit", 128), 8, 256);
        if (reset && packetsAllowed && _settings.AllowGmActions)
        {
            for (int i = 0; i < _outgoingCounts.Length; i++)
                Interlocked.Exchange(ref _outgoingCounts[i], 0);
            Interlocked.Exchange(ref _totalOutgoing, 0);
            Interlocked.Exchange(ref _rateSampleTotal, 0);
            Volatile.Write(ref _outgoingRate, 0f);
        }

        var top = new List<(ushort Op, long Count)>(128);
        if (packetsAllowed)
        {
            for (int i = 0; i < _outgoingCounts.Length; i++)
            {
                long c = Volatile.Read(ref _outgoingCounts[i]);
                if (c > 0) top.Add(((ushort)i, c));
            }
            top.Sort(static (a, b) => b.Count.CompareTo(a.Count));
            if (top.Count > limit) top.RemoveRange(limit, top.Count - limit);
        }

        long total = packetsAllowed ? Interlocked.Read(ref _totalOutgoing) : 0L;
        float rate = packetsAllowed ? SampleOutgoingRate() : 0f;
        return _bridge.SendJsonAsync(player, OverlayProtocol.PacketRespType, w =>
        {
            w.WriteStartObject();
            w.WriteNumber("totalOutgoing", total);
            w.WriteNumber("packetsPerSec", MathF.Round(rate, 1));
            w.WriteStartArray("outgoing");
            foreach (var (op, c) in top)
            {
                w.WriteStartObject();
                w.WriteNumber("opcode", op);
                w.WriteNumber("count", c);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        });
    }

    Task HandleActionReqAsync(Player player, JsonElement root)
    {
        if (!_settings.AllowActionTiming || !IsAccountAllowed(player)
            || _actions.Answer(player, NativeBridgeProtocol.GetLong(root, "session"),
                NativeBridgeProtocol.GetLong(root, "after")) is not { } answer)
            return Task.CompletedTask;
        return _bridge.SendJsonAsync(player, OverlayProtocol.ActionRespType, w =>
        {
            w.WriteStartObject();
            w.WriteNumber("session", answer.Session);
            w.WriteNumber("serverTimeMs", answer.ServerTimeMs);
            w.WriteNumber("lost", answer.Lost);
            w.WriteBoolean("more", answer.More);
            w.WriteStartArray("events");
            foreach (var e in answer.Events)
            {
                w.WriteStartObject();
                w.WriteNumber("order", e.Order);
                w.WriteNumber("timeMs", e.TimeMs);
                w.WriteNumber("kind", e.Kind);
                w.WriteNumber("objectId", e.ObjectId);
                w.WriteNumber("skillId", e.SkillId);
                w.WriteNumber("sequence", e.Sequence);
                if (e.TargetId != 0) w.WriteNumber("targetId", e.TargetId);
                w.WriteNumber("x", e.X);
                w.WriteNumber("y", e.Y);
                w.WriteNumber("stay", e.Stay);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteNumber("stay", answer.Stay);
            w.WriteEndObject();
        });
    }

    Task SendAckAsync(Player player, int reqId, string action, bool ok, string message) =>
        _bridge.SendJsonAsync(player, OverlayProtocol.ActionAckType, w =>
        {
            w.WriteStartObject();
            w.WriteNumber("requestId", reqId);
            w.WriteString("action", action);
            w.WriteBoolean("ok", ok);
            w.WriteString("message", message);
            w.WriteEndObject();
        });
}
