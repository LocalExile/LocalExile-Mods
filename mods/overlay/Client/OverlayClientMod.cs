using System.Globalization;
using System.Text;
using System.Text.Json;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

/// <summary>
/// Dear ImGui + ImPlot in-game overlay shell and shared Mod-Tab Hub powered by LECE 1.6.0+.
/// Models the WaystoneWorks U5 sidebar layout: PLAY, MODS, DEBUG, RESEARCH (folded by default),
/// pinned Log &amp; Settings footer, collapsible Debug Results drawer, Ctrl+P command palette,
/// Home snapshot capture, and delegated loopback control-plane actions (zero listening sockets).
/// </summary>
public sealed partial class OverlayClientMod : IClientMod
{
    sealed record PageDef(string Id, string Label, string Group, bool IsDebug = false, string Summary = "");
    sealed record ResultEntry(DateTime Utc, int RequestId, string Command, bool? Ok, double ElapsedMs, IReadOnlyList<string> Lines);
    sealed record ToastEntry(string Text, uint Color, long ExpiresAtMs);
    readonly record struct CachedLogRow(uint Color, string Text);

    /// <summary>Holds a one-shot UI flag across game ticks until Present() actually advances.</summary>
    struct PendingFrameFlag
    {
        bool _armed;
        bool _emitted;
        ulong _emittedAtFrame;
        public void Arm() { _armed = true; _emitted = false; }
        public void Clear() { _armed = false; _emitted = false; }
        public bool Take(ulong renderedFrames)
        {
            if (!_armed) return false;
            if (!_emitted) { _emitted = true; _emittedAtFrame = renderedFrames; return true; }
            if (renderedFrames == _emittedAtFrame) return true;
            _armed = false;
            _emitted = false;
            return false;
        }
    }

    static string GroupLabel(string group) => group switch
    {
        "PLAY" => OverlayClientLang.T("PLAY", "游戏"),
        "DEBUG" => OverlayClientLang.T("DEBUG", "调试"),
        "RESEARCH" => OverlayClientLang.T("RESEARCH", "研究"),
        "FOOTER" => OverlayClientLang.T("FOOTER", "底栏"),
        _ => group,
    };

    sealed class LocalizedSnapshot<T>(bool zh, T value) where T : class
    {
        public bool Zh { get; } = zh;
        public T Value { get; } = value;
    }

    static volatile LocalizedSnapshot<PageDef[]>? _builtinPages;
    static PageDef[] BuiltinPages
    {
        get
        {
            bool zh = OverlayClientLang.IsZh();
            LocalizedSnapshot<PageDef[]>? cached = _builtinPages;
            if (cached is null || cached.Zh != zh)
            {
                cached = new LocalizedSnapshot<PageDef[]>(zh, BuildBuiltinPages(zh));
                _builtinPages = cached;
            }
            return cached.Value;
        }
    }

    static PageDef[] BuildBuiltinPages(bool zh) =>
    [
        new("status", OverlayClientLang.T(zh, "Status", "状态"), "PLAY", Summary: OverlayClientLang.T(zh, "Backend, handshake, sync health, FPS, loaded mods", "后端、握手、同步健康、FPS、已加载模组")),
        new("player", OverlayClientLang.T(zh, "Player", "玩家"), "PLAY", Summary: OverlayClientLang.T(zh, "Overview, live stats with 3s change highlights, quest flags", "概览、实时属性（3 秒变化高亮）、任务旗标")),
        new("entities", OverlayClientLang.T(zh, "Entities", "实体"), "PLAY", Summary: OverlayClientLang.T(zh, "Filterable live area entity table", "可筛选的区域实时实体表")),
        new("console", OverlayClientLang.T(zh, "Console", "控制台"), "DEBUG", IsDebug: true, Summary: OverlayClientLang.T(zh, "Server slash commands with history and Tab completion", "服务器斜杠命令（含历史与 Tab 补全）")),
        new("help", OverlayClientLang.T(zh, "Help", "帮助"), "DEBUG", IsDebug: true, Summary: OverlayClientLang.T(zh, "Searchable command catalog with auto-generated forms", "可搜索的命令目录，自动生成表单")),
        new("world", OverlayClientLang.T(zh, "World / Travel", "世界 / 传送"), "DEBUG", IsDebug: true, Summary: OverlayClientLang.T(zh, "Live instances, quick travel, waypoints, quest flags, Save now", "实时实例、快速传送、传送点、任务旗标、立即保存")),
        new("character", OverlayClientLang.T(zh, "Character", "角色"), "DEBUG", IsDebug: true, Summary: OverlayClientLang.T(zh, "Level, gold, passive refund points, stat refresh", "等级、金币、天赋重置点、属性刷新")),
        new("minimap", OverlayClientLang.T(zh, "Minimap", "小地图"), "DEBUG", IsDebug: true, Summary: OverlayClientLang.T(zh, "Authoritative walkable grid with pan, zoom, right-click TP", "权威可行走网格：平移、缩放、右键传送")),
        new("sync", OverlayClientLang.T(zh, "Sync", "同步"), "RESEARCH", Summary: OverlayClientLang.T(zh, "Client vs server position drift chart", "客户端与服务器位置漂移图表")),
        new("timing", OverlayClientLang.T(zh, "Timing", "时序"), "RESEARCH", Summary: OverlayClientLang.T(zh, "Frame ms, server tick ms, and packet rate chart", "帧耗时、服务器 tick 与数据包速率图表")),
        new("packets", OverlayClientLang.T(zh, "Packets", "数据包"), "RESEARCH", Summary: OverlayClientLang.T(zh, "S->C opcode counters and persistent notes", "S->C opcode 计数与持久备注")),
        new("checklist", OverlayClientLang.T(zh, "Capture checklist", "采集检查清单"), "RESEARCH", Summary: OverlayClientLang.T(zh, "Step tracker, pass-through hotkeys, click-through HUD strip", "步骤跟踪、穿透热键、点击穿透 HUD 条")),
        new("log", OverlayClientLang.T(zh, "Log", "日志"), "FOOTER", Summary: OverlayClientLang.T(zh, "Unified native and managed host log ring", "统一的原生与托管宿主日志环")),
        new("settings", OverlayClientLang.T(zh, "Settings", "设置"), "FOOTER", Summary: OverlayClientLang.T(zh, "UI scale, opaque background, hotkeys, and paths", "界面缩放、不透明背景、热键与路径")),
    ];

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly string[] QuickCommands = ["/overlay", "/commands", "/lastpackets", "/reload"];
    const int MaxHistory = 100;
    const int MaxResults = 40;
    const int ChartCapacity = 240;

    static bool IsDebugPage(string id) => id is "console" or "help" or "world" or "character" or "minimap";

    IClientContext? _ctx;
    OverlayFontHandle _cjkFont;
    readonly List<OverlayFontHandle> _retiredCjkFonts = [];
    readonly object _retiredFontGate = new();
    readonly object _fontLoadGate = new();
    int _cjkFontLoadGen;
    bool _cjkFontLoadInFlight;
    float _cjkFontLoadingScale;
    PendingFontLoad? _pendingCjkFont;
    float _cjkFontScale;
    volatile bool _unloading;
    long _cjkFontRetryAtMs;
    bool _cjkFontWarned;
    float _cjkFontPendingScale;
    long _cjkFontPendingAtMs;
    const long CjkFontRetryMs = 5000;
    const long CjkFontSettleMs = 150;

    readonly record struct PendingFontLoad(int Generation, float Scale, OverlayFontHandle Handle, string? Error);

    // Navigation & global UI state
    string _activePage = "status";
    string _navFilter = "";
    bool _showPalette;
    PendingFrameFlag _openPaletteNow;
    string _paletteFilter = "";
    PendingFrameFlag _focusPageFilterPending;
    bool _focusPageFilterNext;
    bool _showResultsDrawer = true;
    bool _windowSizedOnce;

    // Persisted client settings
    bool _autoScale = true;
    float _manualScale = 1.0f;
    bool _opaqueBackground = true;
    bool _showHudStripWhenHidden;
    ushort _hkNextStep = 0x77; // F8
    ushort _hkPrevStep = 0x76; // F7
    ushort _hkMarkPass = 0x78; // F9
    ushort _hkMarkFail = 0x79; // F10
    string _settingsPath = "";
    string _iniPath = "";
    string _notesPath = "";
    string _markersPath = "";
    string _snapshotsDir = "";
    bool _settingsDirty;
    long _settingsDirtyAtMs;

    // Hotkey sync watermark: emit on every drawn frame, and while hidden keep emitting until Present() advances past _hotkeysAckFrame.
    ulong _hotkeysAckFrame = 2;
    ushort _sentPrev;
    ushort _sentNext;
    ushort _sentPass;
    ushort _sentFail;
    bool _sentCapturing;
    bool _hotkeysTrackedOnce;

    // Bridge & synced server state
    OverlayHelloAck? _hello;
    OverlaySyncTick? _lastSync;
    int _lastServerGen;
    long _lastSyncAtMs;
    long _lastSyncReqMs;
    long _lastHelloAttemptMs;
    int _nextReqId;
    readonly List<OverlayCmdEntry> _commands = [];
    readonly Dictionary<int, IReadOnlyList<OverlayCmdEntry>> _cmdChunks = [];
    int _cmdExpectedChunkCount;

    // Results & toasts (with cached snapshots to avoid 500 FPS allocs)
    readonly List<ResultEntry> _results = [];
    ResultEntry[] _resultsSnap = [];
    bool _resultsDirty;
    readonly List<ToastEntry> _toasts = [];
    readonly List<ToastEntry> _toastSnap = [];
    readonly object _dataGate = new();

    // Player stats & quest flag throttled snapshots
    readonly Dictionary<int, (int Value, long ChangedAtMs)> _statMemory = [];
    readonly List<KeyValuePair<int, int>> _sortedStatsCache = [];
    long _lastStatsSnapMs;
    long _lastQuestSnapMs;
    IReadOnlyList<uint> _cachedCharFlags = [];
    IReadOnlyList<uint> _cachedLeagueFlags = [];
    string _cachedCharFlagsText = "";
    string _cachedCharFlagsPreview = "(none read on client)";
    string _cachedLeagueFlagsText = "";
    string _statFilter = "";
    bool _statChangedOnly;

    // Entities page
    IReadOnlyList<WorldEntitySnapshot> _cachedEntities = [];
    long _lastEntitiesSnapMs;
    string _entityFilter = "";
    int _entityKindFilter; // 0=All, 1=Monster, 2=WorldItem, 3=Npc, 4=Chest, 5=Transition/Portal, 6=Player
    bool _entityAliveOnly;
    static volatile LocalizedSnapshot<string[]>? _entityKindLabels;
    static string[] EntityKindLabels
    {
        get
        {
            bool zh = OverlayClientLang.IsZh();
            LocalizedSnapshot<string[]>? cached = _entityKindLabels;
            if (cached is null || cached.Zh != zh)
            {
                cached = new LocalizedSnapshot<string[]>(zh, zh
                    ? ["全部", "怪物", "战利品", "NPC", "宝箱", "出口/传送门", "玩家"]
                    : ["All", "Monsters", "Loot", "NPC", "Chests", "Exits/Portals", "Players"]);
                _entityKindLabels = cached;
            }
            return cached.Value;
        }
    }

    // Console page
    string _consoleInput = "";
    PendingFrameFlag _consoleForceSet;
    PendingFrameFlag _consoleRefocus;
    readonly List<string> _cmdHistory = [];
    int _cmdHistoryIndex = -1;

    // Help page
    string _helpFilter = "";
    string _selectedCmdName = "";
    string _cachedHelpCmdName = "";
    List<string> _cachedHelpLabels = [];
    readonly string[] _helpArgValues = new string[8];

    // World / Travel page
    OverlayWorldResp? _worldSnapshot;
    string _areaSearch = "";
    string _questFlagInput = "";
    int _tpX;
    int _tpY;
    long _lastWorldReqMs;

    // Character page
    int _charLevelInput = 1;
    int _charGoldDelta = 10_000;
    int _charRefundInput = 20;
    bool _charInputsSeeded;

    // Log page (throttled snapshot + cached formatted rows and copy text)
    IReadOnlyList<OverlayLogEntry> _cachedLogs = [];
    readonly List<CachedLogRow> _cachedVisibleLogs = [];
    long _lastLogsSnapMs;
    long _cachedLogLastSeq = -1;
    int _cachedLogCount = -1;
    string _cachedLogFilter = "";
    int _cachedLogSource = -1;
    string _cachedVisibleLogText = "";
    string _logFilter = "";
    int _logSourceFilter; // 0=All, 1=native, 2=managed
    bool _logAutoScroll = true;
    static volatile LocalizedSnapshot<string[]>? _logSourceLabels;
    static string[] LogSourceLabels
    {
        get
        {
            bool zh = OverlayClientLang.IsZh();
            LocalizedSnapshot<string[]>? cached = _logSourceLabels;
            if (cached is null || cached.Zh != zh)
            {
                cached = new LocalizedSnapshot<string[]>(zh, zh ? ["全部", "原生", "托管"] : ["All", "Native", "Managed"]);
                _logSourceLabels = cached;
            }
            return cached.Value;
        }
    }

    // Snapshot guard
    int _snapshotInFlight;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _ctx = context;
        OverlayClientLang.Init(context);
        _unloading = false;
        Interlocked.Increment(ref _cjkFontLoadGen);
        lock (_fontLoadGate)
        {
            _cjkFontLoadInFlight = false;
            _cjkFontLoadingScale = 0f;
            _pendingCjkFont = null;
        }
        _cjkFontRetryAtMs = 0;
        _cjkFontWarned = false;
        _cjkFontPendingScale = 0f;
        _cjkFontPendingAtMs = 0;

        string dir = context.ModDirectory;
        _settingsPath = Path.Combine(dir, "overlay-settings.json");
        _iniPath = Path.Combine(dir, "imgui.ini");
        _notesPath = Path.Combine(dir, "packet_notes.tsv");
        _markersPath = Path.Combine(dir, "markers.jsonl");
        _snapshotsDir = Path.Combine(dir, "snapshots");

        LoadClientSettings();
        LoadPacketNotes();
        _checklistDir = dir;
        ResetChecklistLoadState();

        IOverlayService ov = context.Game.Overlay;
        ApplyOverlayConfig(ov);

        ov.VisibilityChanged += OnVisibilityChanged;
        ov.SnapshotRequested += OnSnapshotRequested;
        ov.ShortcutPressed += OnShortcutPressed;
        ov.PassthroughHotkeyPressed += OnPassthroughHotkey;
        ov.HotkeyCaptured += OnHotkeyCaptured;
        _hotkeysTrackedOnce = false;
        _hotkeysAckFrame = 2;

        context.TrackDisposable(ov.RegisterRenderer("overlay.shell", DrawFrame, priority: 0, drawWhenHidden: true));

        // Delegated loopback playtest control actions (no sockets in mod).
        context.TrackDisposable(ov.RegisterControlAction("results", _ => BuildResultsJson()));
        context.TrackDisposable(ov.RegisterControlAction("packets", _ =>
        {
            RequestPackets(reset: false);
            return BuildPacketsJson();
        }));
        context.TrackDisposable(ov.RegisterControlAction("drift", HandleDriftAction));
        context.TrackDisposable(ov.RegisterControlAction("navigate", HandleNavigateAction));
        context.TrackDisposable(ov.RegisterControlAction("cmd", HandleControlCmdAction));

        // Wire subscriptions on the "overlay" HostRuleset channel.
        context.TrackDisposable(context.Net.On<OverlayHelloAck>(m => OnGameThread(() =>
        {
            _hello = m;
            // A new handshake can precede AreaLeft. Wait for its own sync data.
            _lastSync = null;
            _lastSyncAtMs = 0;
            AddToast(OverlayClientLang.IsZh() ? $"覆盖层已连接到 {m.ServerVersion}" : $"Overlay connected to {m.ServerVersion}", OverlayColors.Ok, replaceDuplicate: true);
            RequestWorldSnapshot();
            RequestMinimap();
            RequestPackets(reset: false);
        }), OverlayProtocol.HelloAckType));

        context.TrackDisposable(context.Net.On<OverlayCmdList>(m => OnGameThread(() => OnCommandListChunk(m)), OverlayProtocol.CmdListType));
        context.TrackDisposable(context.Net.On<OverlayCmdResp>(m => OnGameThread(() => OnCommandResponse(m)), OverlayProtocol.CmdRespType));
        context.TrackDisposable(context.Net.On<OverlaySyncTick>(m => OnGameThread(() => OnSyncTick(m)), OverlayProtocol.SyncTickType));
        context.TrackDisposable(context.Net.On<OverlayMinimapChunk>(m => OnGameThread(() => OnMinimapChunk(m)), OverlayProtocol.MinimapChunkType));
        context.TrackDisposable(context.Net.On<OverlayWorldResp>(m => OnGameThread(() => _worldSnapshot = m), OverlayProtocol.WorldRespType));
        context.TrackDisposable(context.Net.On<OverlayActionAck>(m => OnGameThread(() => OnActionAck(m)), OverlayProtocol.ActionAckType));
        context.TrackDisposable(context.Net.On<OverlayPacketResp>(m => OnGameThread(() => OnPacketResp(m)), OverlayProtocol.PacketRespType));

        IGameLifecycle life = context.Game.Lifecycle;
        life.AreaEntered += OnAreaEntered;
        life.AreaLeft += OnAreaLeft;
        life.Disconnected += OnDisconnected;
        life.Frame += OnFrameTick;

        context.Logger.Info("In-Game Overlay client plugin loaded (Insert toggles, Home captures snapshot).");
    }

    public void Unload()
    {
        _unloading = true;
        if (_settingsDirty && SaveClientSettingsNow())
            _settingsDirty = false;
        if (_ctx is { } ctx)
        {
            IOverlayService ov = ctx.Game.Overlay;
            ov.VisibilityChanged -= OnVisibilityChanged;
            ov.SnapshotRequested -= OnSnapshotRequested;
            ov.ShortcutPressed -= OnShortcutPressed;
            ov.PassthroughHotkeyPressed -= OnPassthroughHotkey;
            ov.HotkeyCaptured -= OnHotkeyCaptured;

            IGameLifecycle life = ctx.Game.Lifecycle;
            life.AreaEntered -= OnAreaEntered;
            life.AreaLeft -= OnAreaLeft;
            life.Disconnected -= OnDisconnected;
            life.Frame -= OnFrameTick;

            ReleaseMinimapTexture(ov);
            OverlayFontHandle pendingFont = default;
            OverlayFontHandle activeFont = default;
            lock (_fontLoadGate)
            {
                Interlocked.Increment(ref _cjkFontLoadGen);
                if (_pendingCjkFont is { Handle.IsValid: true } pending)
                    pendingFont = pending.Handle;
                _pendingCjkFont = null;
                _cjkFontLoadInFlight = false;
                _cjkFontLoadingScale = 0f;
                activeFont = _cjkFont;
                _cjkFont = default;
            }
            if (pendingFont.IsValid) { try { ov.DestroyFont(pendingFont); } catch { } }
            if (activeFont.IsValid) { try { ov.DestroyFont(activeFont); } catch { } }
            DrainRetiredFonts(ov);
        }
        else
        {
            lock (_fontLoadGate)
            {
                Interlocked.Increment(ref _cjkFontLoadGen);
                _pendingCjkFont = null;
                _cjkFontLoadInFlight = false;
                _cjkFontLoadingScale = 0f;
                _cjkFont = default;
            }
        }
        _cjkFontScale = 0f;
        _cjkFontRetryAtMs = 0;
        _cjkFontWarned = false;
        _cjkFontPendingScale = 0f;
        _cjkFontPendingAtMs = 0;
        _ctx = null;
        _checklistDir = null;
        ResetChecklistLoadState();
        _checklistsZh = false;
        _hudCachedZh = false;
        OverlayClientLang.Reset();
        ResetStaticCaches();
    }

    static void ResetStaticCaches()
    {
        _builtinPages = null;
        _entityKindLabels = null;
        _logSourceLabels = null;
    }

    void OnGameThread(Action action)
    {
        if (_unloading || _ctx is not { } ctx) return;
        if (ctx.Scheduler.IsOnGameThread) action();
        else ctx.Scheduler.RunOnGameThread(() => { if (!_unloading) action(); });
    }

    void OnVisibilityChanged(bool visible)
    {
        if (!visible && _capturingHotkeySlot != 0)
            _capturingHotkeySlot = 0;
    }

    void OnAreaEntered(AreaEventArgs args)
    {
        _minimapAreaHash = 0;
        _minimapAreaSeed = 0;
        _minimapChunks.Clear();
        _minimapChunkCount = 0;
        _minimapRequestedHash = 0;
        _minimapRequestedSeed = 0;
        _charInputsSeeded = false;
        if (_hello is null) TrySendHello();
        else
        {
            RequestMinimap();
            RequestWorldSnapshot();
        }
    }

    void OnAreaLeft(string _)
    {
        _lastSync = null;
        _lastSyncAtMs = 0;
        ResetDrift();
        _minimapChunks.Clear();
        _minimapChunkCount = 0;
    }

    void OnDisconnected(string? _)
    {
        _hello = null;
        _lastSync = null;
        _lastServerGen = 0;
        _worldSnapshot = null;
        _packetSnap = null;
        _packetSnapReceivedUtc = default;
        ResetDrift();
        _cmdChunks.Clear();
        _cmdExpectedChunkCount = 0;
        _cachedHelpCmdName = "";
        _minimapAreaHash = 0;
        _minimapAreaSeed = 0;
        _minimapChunks.Clear();
        _minimapChunkCount = 0;
        _minimapRequestedHash = 0;
        _minimapRequestedSeed = 0;
        _cachedEntities = [];
        _sortedStatsCache.Clear();
        _statMemory.Clear();
        _cachedCharFlags = [];
        _cachedLeagueFlags = [];
        _cachedCharFlagsText = "";
        _cachedCharFlagsPreview = "";
        _cachedLeagueFlagsText = "";
        _cachedLogs = [];
        _cachedVisibleLogs.Clear();
        _cachedVisibleLogText = "";
        _cachedLogLastSeq = -1;
        _cachedLogCount = -1;
    }

    void OnFrameTick(float deltaSeconds)
    {
        if (_unloading || _ctx is not { } ctx) return;
        DrainRetiredFonts(ctx.Game.Overlay);
        if (_checklistDir is { } checklistDir)
        {
            DrainPendingChecklists(ctx);
            bool checklistZh = OverlayClientLang.IsZh();
            if (!_checklistsLoaded || _checklistsZh != checklistZh || _checklistReloadRequested)
            {
                bool forceReload = _checklistReloadRequested;
                _checklistReloadRequested = false;
                StartChecklistLoadAsync(checklistDir, checklistZh, forceReload);
            }
        }
        long now = Environment.TickCount64;
        if (_settingsDirty && now - _settingsDirtyAtMs >= 300)
        {
            if (SaveClientSettingsNow())
                _settingsDirty = false;
            else
                _settingsDirtyAtMs = now;
        }
        if (ctx.Game.Screens.IsInGame && _hello is null && now - _lastHelloAttemptMs > 2500)
        {
            _lastHelloAttemptMs = now;
            TrySendHello();
        }
        else if (ctx.Game.Overlay.IsVisible)
            RequestSyncIfIdle(now);

        // Poll packet counters at 1 Hz only while the Packets page is visible.
        if (ctx.Game.Overlay.IsVisible && _activePage == "packets" && _hello is { AllowPacketCounters: true } && now - _lastPacketReqMs > 1000)
        {
            RequestPackets(reset: false);
        }

        // Record frame time sample at ~5 Hz for smooth ImPlot chart without per-frame churn.
        if (now - _lastTimingSampleMs >= 200)
        {
            _lastTimingSampleMs = now;
            OverlayState st = ctx.Game.Overlay.GetState();
            float frameMs = st.FrameMs > 0f ? st.FrameMs : deltaSeconds * 1000f;
            PushSample(_frameMsRing, ref _frameMsHead, ref _frameMsCount, frameMs);
            PushSample(_tickMsRing, ref _tickMsHead, ref _tickMsCount, _lastSync?.TickMs ?? 0f);
            PushSample(_pktRateRing, ref _pktRateHead, ref _pktRateCount, _lastSync?.OutgoingPacketsPerSec ?? 0f);
        }
    }

    // Idle towns may not fire AreaTick continuously. Share the throttle with control-plane polls.
    void RequestSyncIfIdle(long now)
    {
        if (_ctx is not { } ctx || _hello is not { } hello || !ctx.Game.Screens.IsInGame
            || now - _lastSyncAtMs < Math.Max(hello.SyncIntervalMs * 2, 500)
            || now - _lastSyncReqMs < Math.Max(hello.SyncIntervalMs, 400)) return;

        _lastSyncReqMs = now;
        try { ctx.Net.Send(new OverlaySyncReq(ctx.Game.Lifecycle.CurrentArea?.Hash16 ?? 0), OverlayProtocol.SyncReqType); }
        catch (Exception) { }
    }

    void TrySendHello()
    {
        if (_ctx is not { } ctx) return;
        try { ctx.Net.Send(new OverlayHelloReq(ctx.Manifest.Version, ctx.SdkVersion), OverlayProtocol.HelloReqType); }
        catch (Exception) { }
    }

    void OnCommandListChunk(OverlayCmdList msg)
    {
        if (msg.ChunkCount is <= 0 or > 64 || msg.ChunkIndex < 0 || msg.ChunkIndex >= msg.ChunkCount)
            return;
        if (msg.ChunkIndex == 0)
        {
            _cmdChunks.Clear();
            _cmdExpectedChunkCount = msg.ChunkCount;
        }
        else if (_cmdExpectedChunkCount == 0 || msg.ChunkCount != _cmdExpectedChunkCount)
        {
            return;
        }

        _cmdChunks[msg.ChunkIndex] = msg.Commands;
        if (_cmdChunks.Count < _cmdExpectedChunkCount) return;

        _commands.Clear();
        for (int i = 0; i < _cmdExpectedChunkCount; i++)
        {
            if (_cmdChunks.TryGetValue(i, out var list))
                _commands.AddRange(list);
        }
        _cmdChunks.Clear();
        _cmdExpectedChunkCount = 0;
        _cachedHelpCmdName = "";
    }

    void OnCommandResponse(OverlayCmdResp resp)
    {
        lock (_dataGate)
        {
            _results.Insert(0, new ResultEntry(DateTime.UtcNow, resp.RequestId, resp.CommandLine, resp.Ok, resp.ElapsedMs, resp.Lines));
            if (_results.Count > MaxResults) _results.RemoveRange(MaxResults, _results.Count - MaxResults);
            _resultsDirty = true;
        }
        _showResultsDrawer = true;
        if (!resp.Ok)
            AddToast(OverlayClientLang.IsZh() ? $"命令失败：{resp.CommandLine}" : $"Command failed: {resp.CommandLine}", OverlayColors.Bad);
    }

    void OnActionAck(OverlayActionAck ack)
    {
        lock (_dataGate)
        {
            _results.Insert(0, new ResultEntry(DateTime.UtcNow, ack.RequestId, $"[{ack.Action}]", ack.Ok, 0.0, [ack.Message]));
            if (_results.Count > MaxResults) _results.RemoveRange(MaxResults, _results.Count - MaxResults);
            _resultsDirty = true;
        }
        AddToast(ack.Message, ack.Ok ? OverlayColors.Ok : OverlayColors.Bad);
    }

    void OnSyncTick(OverlaySyncTick tick)
    {
        if (tick.ServerGeneration != 0)
        {
            if (_lastServerGen != 0 && tick.ServerGeneration != _lastServerGen)
            {
                // Server mod reloaded while connected; refresh hello permissions and command catalog.
                _lastServerGen = tick.ServerGeneration;
                TrySendHello();
            }
            else
            {
                _lastServerGen = tick.ServerGeneration;
            }
        }
        if (_lastSync is not { } previous || tick.AreaHash != previous.AreaHash || tick.AreaSeed != previous.AreaSeed)
            ResetDrift();
        _lastSync = tick;
        _lastSyncAtMs = Environment.TickCount64;

        if (!_charInputsSeeded)
        {
            _charLevelInput = Math.Clamp(tick.Level, 1, 100);
            _charRefundInput = Math.Clamp(tick.RefundPoints, 0, 200);
            _charInputsSeeded = true;
        }

        SampleDrift(tick, _ctx?.Game.World.GetLocalPlayer());

        if (tick.HasWalkable
            && (tick.AreaHash != _minimapAreaHash || tick.AreaSeed != _minimapAreaSeed)
            && (tick.AreaHash != _minimapRequestedHash || tick.AreaSeed != _minimapRequestedSeed))
        {
            RequestMinimap();
        }
    }

    void OnShortcutPressed(OverlayShortcut shortcut)
    {
        switch (shortcut)
        {
            case OverlayShortcut.CommandPalette:
                _showPalette = !_showPalette;
                if (_showPalette) _openPaletteNow.Arm(); else _openPaletteNow.Clear();
                _paletteFilter = "";
                break;
            case OverlayShortcut.FocusFilter:
                _focusPageFilterPending.Arm();
                break;
            case OverlayShortcut.PrevTab:
                CyclePage(-1);
                break;
            case OverlayShortcut.NextTab:
                CyclePage(1);
                break;
            case OverlayShortcut.Escape:
                if (_capturingHotkeySlot != 0)
                {
                    _capturingHotkeySlot = 0;
                    AddToast(OverlayClientLang.T("Hotkey capture canceled", "已取消快捷键捕获"), OverlayColors.Muted);
                }
                else if (_showPalette)
                {
                    _showPalette = false;
                }
                break;
        }
    }

    void CyclePage(int delta)
    {
        List<string> order = GetAllPageIds();
        if (order.Count == 0) return;
        int idx = order.FindIndex(id => string.Equals(id, _activePage, StringComparison.OrdinalIgnoreCase));
        int next = idx < 0 ? 0 : (idx + delta + order.Count) % order.Count;
        _activePage = order[next];
    }

    List<string> GetAllPageIds()
    {
        var ids = new List<string>(BuiltinPages.Length + 8);
        foreach (PageDef p in BuiltinPages)
            if (p.Group == "PLAY") ids.Add(p.Id);
        if (_ctx is { } ctx)
        {
            foreach (OverlayRegisteredTab t in ctx.Game.Overlay.RegisteredTabs)
                ids.Add("mod:" + t.Descriptor.Id);
        }
        foreach (PageDef p in BuiltinPages)
            if (p.Group is "DEBUG" or "RESEARCH" or "FOOTER") ids.Add(p.Id);
        return ids;
    }

    void AddToast(string text, uint color, bool replaceDuplicate = false)
    {
        long exp = Environment.TickCount64 + 5000;
        lock (_dataGate)
        {
            // A rapid area transition can repeat the same handshake before the previous toast expires.
            if (replaceDuplicate)
                for (int i = _toasts.Count - 1; i >= 0; i--)
                    if (_toasts[i].Text == text) _toasts.RemoveAt(i);
            _toasts.Add(new ToastEntry(text, color, exp));
            if (_toasts.Count > 6) _toasts.RemoveAt(0);
        }
    }

    (int RequestId, string Via)? SendCommand(string raw)
    {
        if (_unloading || _ctx is not { } ctx) return null;
        string trimmed = raw.Trim();
        if (string.IsNullOrEmpty(trimmed)) return null;

        if (_cmdHistory.Count == 0 || !string.Equals(_cmdHistory[^1], trimmed, StringComparison.Ordinal))
        {
            _cmdHistory.Add(trimmed);
            if (_cmdHistory.Count > MaxHistory) _cmdHistory.RemoveAt(0);
        }
        _cmdHistoryIndex = -1;

        int id = Interlocked.Increment(ref _nextReqId);
        if (_hello is not null)
        {
            ctx.Net.Send(new OverlayCmdReq(id, trimmed), OverlayProtocol.CmdReqType);
            return (id, "overlay_bridge");
        }

        string line = trimmed.StartsWith('/') ? trimmed : "/" + trimmed;
        ctx.Game.Chat.SendLine(line);
        lock (_dataGate)
        {
            _results.Insert(0, new ResultEntry(DateTime.UtcNow, id, line, null, 0, [OverlayClientLang.T("Sent via chat fallback (bridge not connected).", "已通过聊天回退发送（桥接未连接）。")]));
            if (_results.Count > MaxResults) _results.RemoveRange(MaxResults, _results.Count - MaxResults);
            _resultsDirty = true;
        }
        return (id, "chat_fallback");
    }

    void SendWorldAction(string action, int x = 0, int y = 0, string target = "", bool flagValue = true)
    {
        if (_ctx is not { } ctx) return;
        if (_hello is null)
        {
            AddToast(OverlayClientLang.T("Server bridge not connected yet.", "服务器桥接尚未连接。"), OverlayColors.Warn);
            return;
        }
        int id = Interlocked.Increment(ref _nextReqId);
        ctx.Net.Send(new OverlayWorldAction(id, action, x, y, target, flagValue), OverlayProtocol.WorldActionType);
    }

    void SendCharAction(string action, long value = 0)
    {
        if (_ctx is not { } ctx) return;
        if (_hello is null)
        {
            AddToast(OverlayClientLang.T("Server bridge not connected yet.", "服务器桥接尚未连接。"), OverlayColors.Warn);
            return;
        }
        int id = Interlocked.Increment(ref _nextReqId);
        ctx.Net.Send(new OverlayCharAction(id, action, value), OverlayProtocol.CharActionType);
    }

    void RequestWorldSnapshot()
    {
        if (_ctx is not { } ctx || _hello is null) return;
        _lastWorldReqMs = Environment.TickCount64;
        ctx.Net.Send(new OverlayWorldReq(_areaSearch.Trim(), 120), OverlayProtocol.WorldReqType);
    }

    // ───────────────────────── Root Draw Frame ─────────────────────────

    bool PushCjkFont(IOverlayDraw ui)
    {
        if (_unloading || !OverlayClientLang.IsZh() || _ctx is not { } ctx) return false;
        float fontSize = 13f * Math.Max(0.5f, ui.Scale);
        float quantized = MathF.Round(fontSize * 4f) / 4f;
        long now = Environment.TickCount64;
        // Apply any font loaded on the background worker before checking if we need a new load.
        PendingFontLoad? failedLoad = null;
        OverlayFontHandle toRetire = default;
        lock (_fontLoadGate)
        {
            if (_pendingCjkFont is { } res)
            {
                _pendingCjkFont = null;
                if (!_unloading && res.Generation == Volatile.Read(ref _cjkFontLoadGen))
                {
                    if (res.Handle.IsValid)
                    {
                        if (_cjkFont.IsValid) toRetire = _cjkFont;
                        _cjkFont = res.Handle;
                        _cjkFontScale = res.Scale;
                        _cjkFontPendingScale = res.Scale;
                        _cjkFontPendingAtMs = 0;
                        _cjkFontRetryAtMs = 0;
                        _cjkFontWarned = false;
                    }
                    else
                    {
                        failedLoad = res;
                    }
                }
                else if (res.Handle.IsValid)
                {
                    toRetire = res.Handle;
                }
            }
        }
        if (toRetire.IsValid)
            RetireFont(toRetire, ctx.Game.Overlay);
        if (failedLoad is { } failed)
        {
            _cjkFontRetryAtMs = now + CjkFontRetryMs;
            if (!_cjkFontWarned)
            {
                _cjkFontWarned = true;
                ctx.Logger.Warn(failed.Error is not null
                    ? $"[overlay] Failed to load CJK font: {failed.Error}"
                    : "[overlay] CJK font hkyt.ttf could not be loaded (invalid handle); "
                      + "retrying at most once every 5 s.");
            }
        }

        bool wantsAnotherSize = _cjkFont.IsValid && Math.Abs(_cjkFontScale - quantized) > 0.001f;
        if (wantsAnotherSize)
        {
            if (_cjkFontPendingScale != quantized)
            {
                _cjkFontPendingScale = quantized;
                _cjkFontPendingAtMs = now;
            }
            if (now - _cjkFontPendingAtMs < CjkFontSettleMs)
            {
                // Wait for a scale drag to settle before rebuilding the glyph atlas.
                ui.PushFont(_cjkFont, _cjkFontScale);
                return true;
            }
        }
        else
        {
            _cjkFontPendingScale = 0;
            _cjkFontPendingAtMs = 0;
        }
        if (!_cjkFont.IsValid || wantsAnotherSize)
        {
            if (now >= _cjkFontRetryAtMs)
            {
                int loadGen = 0;
                bool startLoad = false;
                lock (_fontLoadGate)
                {
                    if (!_unloading
                        && (!_cjkFontLoadInFlight || Math.Abs(_cjkFontLoadingScale - quantized) > 0.001f))
                    {
                        _cjkFontLoadInFlight = true;
                        _cjkFontLoadingScale = quantized;
                        loadGen = Interlocked.Increment(ref _cjkFontLoadGen);
                        startLoad = true;
                    }
                }
                if (startLoad)
                {
                    IOverlayService ov = ctx.Game.Overlay;
                    float targetSize = quantized;
                    _ = Task.Run(() =>
                    {
                        if (_unloading || Volatile.Read(ref _cjkFontLoadGen) != loadGen) return;
                        OverlayFontHandle loaded = default;
                        string? error = null;
                        try
                        {
                            loaded = ov.LoadFontFromFile("Art/2DArt/Fonts/hkyt.ttf", targetSize);
                        }
                        catch (Exception e)
                        {
                            error = e.Message;
                        }

                        OverlayFontHandle discard = default;
                        lock (_fontLoadGate)
                        {
                            bool isCurrent = !_unloading && Volatile.Read(ref _cjkFontLoadGen) == loadGen;
                            if (isCurrent)
                            {
                                if (_pendingCjkFont is { Handle.IsValid: true } prev)
                                    discard = prev.Handle;
                                _pendingCjkFont = new PendingFontLoad(loadGen, targetSize, loaded, error);
                                _cjkFontLoadInFlight = false;
                            }
                            else
                            {
                                discard = loaded;
                            }
                        }
                        if (discard.IsValid)
                        {
                            try { ov.DestroyFont(discard); } catch { }
                        }
                    });
                }
            }
        }
        if (!_cjkFont.IsValid) return false;
        ui.PushFont(_cjkFont, _cjkFontScale);
        return true;
    }

    void RetireFont(OverlayFontHandle font, IOverlayService ov)
    {
        bool destroyNow = false;
        lock (_retiredFontGate)
        {
            if (_unloading) destroyNow = true;
            else _retiredCjkFonts.Add(font);
        }
        if (destroyNow)
            try { ov.DestroyFont(font); } catch { }
    }

    void DrainRetiredFonts(IOverlayService ov)
    {
        List<OverlayFontHandle> retired;
        lock (_retiredFontGate)
        {
            if (_retiredCjkFonts.Count == 0) return;
            retired = [.. _retiredCjkFonts];
            _retiredCjkFonts.Clear();
        }
        foreach (OverlayFontHandle font in retired)
            try { ov.DestroyFont(font); } catch { }
    }

    void DrawFrame(IOverlayDraw ui)
    {
        if (_unloading) return;
        OverlayState st = ui.State;
        bool hasToasts;
        lock (_dataGate) hasToasts = _toasts.Count > 0;
        bool hasHud = !st.IsVisible && _showHudStripWhenHidden && _activeChecklist is not null;
        bool needsDraw = st.IsVisible || hasHud || hasToasts;
        int priorZh = OverlayClientLang.BeginFrame();
        bool pushed = false;
        try
        {
            pushed = needsDraw && PushCjkFont(ui);
            DrawFrameCore(ui, pushed);
        }
        finally
        {
            if (pushed) ui.PopFont();
            OverlayClientLang.EndFrame(priorZh);
        }
    }

    void DrawFrameCore(IOverlayDraw ui, bool cjkPushed)
    {
        if (_unloading || _ctx is not { } ctx) return;

        OverlayState st = ui.State;
        if (!st.IsVisible && _capturingHotkeySlot != 0)
            _capturingHotkeySlot = 0;

        bool capturing = _capturingHotkeySlot != 0;
        if (!_hotkeysTrackedOnce || _sentPrev != _hkPrevStep || _sentNext != _hkNextStep || _sentPass != _hkMarkPass || _sentFail != _hkMarkFail || _sentCapturing != capturing)
        {
            _hotkeysTrackedOnce = true;
            _sentPrev = _hkPrevStep;
            _sentNext = _hkNextStep;
            _sentPass = _hkMarkPass;
            _sentFail = _hkMarkFail;
            _sentCapturing = capturing;
            _hotkeysAckFrame = st.RenderedFrames + 2;
        }

        bool hasToasts;
        lock (_dataGate) hasToasts = _toasts.Count > 0;
        bool hasHud = !st.IsVisible && _showHudStripWhenHidden && _activeChecklist is not null;
        if (st.IsVisible || hasHud || hasToasts || st.RenderedFrames < _hotkeysAckFrame)
        {
            ReadOnlySpan<ushort> hotkeys = [_hkPrevStep, _hkNextStep, _hkMarkPass, _hkMarkFail];
            ui.SetPassthroughHotkeys(hotkeys);
            ui.SetHotkeyCapture(capturing);
        }

        _focusPageFilterNext = st.IsVisible && _focusPageFilterPending.Take(st.RenderedFrames);
        if (st.IsVisible)
        {
            DrawMainWindow(ui, ctx, st, cjkPushed);
            DrawCommandPalette(ui, ctx, st);
        }
        else if (hasHud)
        {
            DrawChecklistHudStrip(ui, st);
        }

        DrawToasts(ui, st);
        _focusPageFilterNext = false;
    }

    void DrawMainWindow(IOverlayDraw ui, IClientContext ctx, OverlayState st, bool cjkPushed)
    {
        float scale = Math.Max(0.5f, ui.Scale);
        float margin = 16f * scale;
        float dispW = st.DisplayWidth > 0 ? st.DisplayWidth : 1600f;
        float dispH = st.DisplayHeight > 0 ? st.DisplayHeight : 900f;
        float maxW = Math.Max(480f, dispW - (margin * 2f));
        float maxH = Math.Max(320f, dispH - (margin * 2f));
        float initW = Math.Min(maxW, 1080f * scale);
        float initH = Math.Min(maxH, 680f * scale);

        ui.SetNextWindowSizeConstraints(Math.Min(560f * scale, maxW), Math.Min(360f * scale, maxH), maxW, maxH);
        if (!_windowSizedOnce)
        {
            ui.SetNextWindowPos((dispW - initW) * 0.5f, (dispH - initH) * 0.5f, OverlayCond.FirstUseEver);
            ui.SetNextWindowSize(initW, initH, OverlayCond.FirstUseEver);
            _windowSizedOnce = true;
        }
        ui.SetNextWindowBgAlpha(_opaqueBackground ? 1.0f : 0.92f);

        bool open = true;
        ui.BeginWindow(OverlayClientLang.T("LocalExile Overlay###lece_overlay_main", "LocalExile 覆盖层###lece_overlay_main"), ref open, OverlayWindowFlags.NoCollapse);
        if (!open)
        {
            ctx.Game.Overlay.IsVisible = false;
        }

        DrawTopStatusBar(ui, ctx, st);
        ui.Separator();

        float sidebarW = Math.Clamp(195f * scale, 150f, 320f);
        ui.BeginChild("##sidebar", sidebarW, 0f, OverlayChildFlags.Borders);
        DrawSidebar(ui, ctx);
        ui.EndChild();

        ui.SameLine();

        bool isDebugPage = IsDebugPage(_activePage);
        float drawerH = isDebugPage && _showResultsDrawer ? Math.Clamp(155f * scale, 110f, 240f) : 0f;
        float mainH = drawerH > 0f ? -(drawerH + (8f * scale)) : 0f;

        ui.BeginGroup();
        ui.BeginChild("##content", 0f, mainH, OverlayChildFlags.None);
        DrawActivePage(ui, ctx, st, cjkPushed);
        ui.EndChild();

        if (isDebugPage)
        {
            DrawResultsDrawer(ui, drawerH);
        }
        ui.EndGroup();

        ui.EndWindow();
    }

    void DrawTopStatusBar(IOverlayDraw ui, IClientContext ctx, OverlayState st)
    {
        bool zh = OverlayClientLang.IsZh();
        bool backendOk = st.Backend != OverlayBackend.None;
        string backendLabel = st.Backend switch
        {
            OverlayBackend.Dx12 => "DX12",
            OverlayBackend.Vulkan => "VULKAN",
            _ => OverlayClientLang.T("NO GPU", "无 GPU"),
        };
        ui.BadgeChip(backendLabel, backendOk ? OverlayColors.ChipOkBg : OverlayColors.ChipBadBg, backendOk ? OverlayColors.Ok : OverlayColors.Bad);
        ui.SameLine();

        bool bridgeOk = _hello is not null;
        ui.BadgeChip(bridgeOk ? OverlayClientLang.T("BRIDGE OK", "桥接正常") : OverlayClientLang.T("LOCAL ONLY", "仅本地"), bridgeOk ? OverlayColors.ChipOkBg : OverlayColors.ChipWarnBg, bridgeOk ? OverlayColors.Ok : OverlayColors.Warn);
        ui.SameLine();

        long syncAge = _lastSync is not null ? Environment.TickCount64 - _lastSyncAtMs : -1;
        if (syncAge >= 0 && syncAge < 2500)
            ui.BadgeChip(OverlayClientLang.T("SYNC OK", "同步正常"), OverlayColors.ChipOkBg, OverlayColors.Ok);
        else if (syncAge >= 2500)
            ui.BadgeChip(zh ? $"同步过期（{syncAge / 1000.0:0.0} 秒）" : $"SYNC STALE ({syncAge / 1000.0:0.0}s)", OverlayColors.ChipWarnBg, OverlayColors.Warn);
        else
            ui.BadgeChip(OverlayClientLang.T("NO SYNC", "无同步"), OverlayColors.ChipBg, OverlayColors.Muted);
        ui.SameLine();

        if (ctx.Game.Overlay.ControlPort > 0)
        {
            ui.BadgeChip(zh ? $"控制端口：{ctx.Game.Overlay.ControlPort}" : $"CTL :{ctx.Game.Overlay.ControlPort}", OverlayColors.ChipBg, OverlayColors.Accent);
            ui.SameLine();
        }

        string areaText = _lastSync?.AreaId ?? ctx.Game.Lifecycle.CurrentAreaId ?? OverlayClientLang.T("pre-game", "游戏前");
        ui.TextDisabled(zh
            ? $"{areaText}  |  {st.Fps:0.0} FPS（{st.FrameMs:0.0} ms）  |  缩放 {st.EffectiveScale:0.00}x"
            : $"{areaText}  |  {st.Fps:0.0} FPS ({st.FrameMs:0.0} ms)  |  scale {st.EffectiveScale:0.00}x");
        ui.SameLine();

        if (ui.SmallButton(OverlayClientLang.T("Palette (Ctrl+P)", "命令面板（Ctrl+P）")))
        {
            _showPalette = true;
            _openPaletteNow.Arm();
            _paletteFilter = "";
        }
        ui.SameLine();
        if (ui.SmallButton(OverlayClientLang.T("Snapshot (Home)", "快照（Home）")))
        {
            TriggerSnapshot();
        }
        ui.SameLine();
        if (ui.SmallButton(OverlayClientLang.T("Hide (Ins)", "隐藏（Ins）")))
        {
            ctx.Game.Overlay.IsVisible = false;
        }
    }

    void DrawSidebar(IOverlayDraw ui, IClientContext ctx)
    {
        ui.SetNextItemWidth(-1f);
        ui.InputText("##nav_filter", ref _navFilter, hint: OverlayClientLang.T("Filter pages...", "筛选页面…"), maxLength: 64);
        string filter = _navFilter.Trim();
        bool filtering = filter.Length > 0;
        ui.Spacing();

        float footerReserve = 66f * Math.Max(0.75f, ui.Scale);
        ui.BeginChild("##nav_scroll", 0f, -footerReserve, OverlayChildFlags.None);

        DrawNavGroup(ui, "PLAY", defaultOpen: true, filter, filtering);

        IReadOnlyList<OverlayRegisteredTab> modTabs = ctx.Game.Overlay.RegisteredTabs;
        if (modTabs.Count > 0 || filtering)
        {
            bool anyMod = false;
            foreach (var t in modTabs)
            {
                if (!filtering || t.Descriptor.Label.Contains(filter, StringComparison.OrdinalIgnoreCase)
                    || (t.Descriptor.OwnerModId?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false))
                {
                    anyMod = true;
                    break;
                }
            }
            if (anyMod)
            {
                ui.BeginCollapsingHeader(OverlayClientLang.IsZh() ? $"模组（{modTabs.Count}）##grp_mods" : $"MODS ({modTabs.Count})##grp_mods", OverlayTreeNodeFlags.DefaultOpen, filtering ? true : null);
                foreach (OverlayRegisteredTab t in modTabs)
                {
                    if (filtering && !t.Descriptor.Label.Contains(filter, StringComparison.OrdinalIgnoreCase)
                        && !(t.Descriptor.OwnerModId?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false))
                        continue;
                    string key = "mod:" + t.Descriptor.Id;
                    if (ui.Selectable($"  {t.Descriptor.Label}##{key}", _activePage == key))
                        _activePage = key;
                }
                ui.EndCollapsingHeader();
            }
        }

        DrawNavGroup(ui, "DEBUG", defaultOpen: true, filter, filtering);
        DrawNavGroup(ui, "RESEARCH", defaultOpen: false, filter, filtering);

        ui.EndChild();
        ui.Separator();

        foreach (PageDef p in BuiltinPages)
        {
            if (p.Group != "FOOTER") continue;
            if (ui.Selectable($"{p.Label}##foot_{p.Id}", _activePage == p.Id))
                _activePage = p.Id;
        }
    }

    void DrawNavGroup(IOverlayDraw ui, string group, bool defaultOpen, string filter, bool filtering)
    {
        bool any = false;
        foreach (PageDef p in BuiltinPages)
        {
            if (p.Group != group) continue;
            if (!filtering || p.Id.Contains(filter, StringComparison.OrdinalIgnoreCase) || p.Label.Contains(filter, StringComparison.OrdinalIgnoreCase) || p.Summary.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                any = true;
                break;
            }
        }
        if (!any) return;

        var flags = defaultOpen ? OverlayTreeNodeFlags.DefaultOpen : OverlayTreeNodeFlags.None;
        ui.BeginCollapsingHeader($"{GroupLabel(group)}##grp_{group}", flags, filtering ? true : null);
        foreach (PageDef p in BuiltinPages)
        {
            if (p.Group != group) continue;
            if (filtering && !p.Id.Contains(filter, StringComparison.OrdinalIgnoreCase) && !p.Label.Contains(filter, StringComparison.OrdinalIgnoreCase) && !p.Summary.Contains(filter, StringComparison.OrdinalIgnoreCase))
                continue;
            if (ui.Selectable($"  {p.Label}##nav_{p.Id}", _activePage == p.Id))
                _activePage = p.Id;
        }
        ui.EndCollapsingHeader();
    }

    void DrawActivePage(IOverlayDraw ui, IClientContext ctx, OverlayState st, bool cjkPushed)
    {
        if (_activePage.StartsWith("mod:", StringComparison.Ordinal))
        {
            string tabId = _activePage[4..];
            foreach (OverlayRegisteredTab t in ctx.Game.Overlay.RegisteredTabs)
            {
                if (string.Equals(t.Descriptor.Id, tabId, StringComparison.OrdinalIgnoreCase))
                {
                    ui.SeparatorText($"{t.Descriptor.Label}  ({t.Descriptor.OwnerModId ?? "mod"})");
                    if (!string.IsNullOrEmpty(t.Descriptor.Summary))
                        ui.TextDisabled(t.Descriptor.Summary);
                    ui.Spacing();
                    // Third-party mod tabs draw with their own fonts; keep our CJK push off their ImGui frame.
                    Exception? drawError = null;
                    bool popped = cjkPushed;
                    if (popped) ui.PopFont();
                    try
                    {
                        t.OnDraw(ui);
                    }
                    catch (Exception ex)
                    {
                        drawError = ex;
                    }
                    finally
                    {
                        if (popped) ui.PushFont(_cjkFont, _cjkFontScale);
                    }
                    if (drawError is not null)
                    {
                        bool zh = OverlayClientLang.IsZh();
                        ui.TextColored(OverlayColors.Bad, zh
                            ? $"模组标签页“{t.Descriptor.Id}”渲染失败：{drawError.GetType().Name}：{drawError.Message}"
                            : $"Mod tab '{t.Descriptor.Id}' failed: {drawError.GetType().Name}: {drawError.Message}");
                    }
                    return;
                }
            }
            ui.TextColored(OverlayColors.Warn, OverlayClientLang.IsZh() ? $"模组标签页“{tabId}”已不再加载。" : $"Mod tab '{tabId}' is no longer loaded.");
            return;
        }

        switch (_activePage)
        {
            case "status": DrawStatusPage(ui, ctx, st); break;
            case "player": DrawPlayerPage(ui, ctx); break;
            case "entities": DrawEntitiesPage(ui, ctx); break;
            case "console": DrawConsolePage(ui); break;
            case "help": DrawHelpPage(ui); break;
            case "world": DrawWorldPage(ui, ctx); break;
            case "character": DrawCharacterPage(ui); break;
            case "minimap": DrawMinimapPage(ui, ctx); break;
            case "sync": DrawSyncPage(ui, ctx); break;
            case "timing": DrawTimingPage(ui, st); break;
            case "packets": DrawPacketsPage(ui); break;
            case "checklist": DrawChecklistPage(ui); break;
            case "log": DrawLogPage(ui, ctx); break;
            case "settings": DrawSettingsPage(ui, ctx, st); break;
            default: DrawStatusPage(ui, ctx, st); break;
        }
    }

    // ───────────────────────── PLAY Pages ─────────────────────────

    void DrawStatusPage(IOverlayDraw ui, IClientContext ctx, OverlayState st)
    {
        bool zh = OverlayClientLang.IsZh();
        ui.SeparatorText(OverlayClientLang.T("Runtime & Connection", "运行状态与连接"));
        ui.BeginTable("status_kv", 2, OverlayTableFlags.BordersInnerH | OverlayTableFlags.RowBg | OverlayTableFlags.SizingStretchProp);
        ui.TableSetupColumn(OverlayClientLang.T("Key##st_key", "键##st_key"), OverlayTableColumnFlags.WidthFixed, 175f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Value##st_val", "值##st_val"), OverlayTableColumnFlags.WidthStretch, 1f);

        KvRow(ui, OverlayClientLang.T("Overlay Backend", "覆盖层后端"), zh
            ? $"{st.Backend}（{st.DisplayWidth}x{st.DisplayHeight}，{st.RenderedFrames:N0} 已渲染帧，{st.TextureCount} 个纹理）"
            : $"{st.Backend}  ({st.DisplayWidth}x{st.DisplayHeight}, {st.RenderedFrames:N0} rendered frames, {st.TextureCount} textures)");
        KvRow(ui, OverlayClientLang.T("Client / SDK / Overlay", "客户端 / SDK / 覆盖层"), zh
            ? $"PoE {ctx.Addresses.BuildVersion}  |  LECE SDK {ctx.SdkVersion}  |  覆盖层 {ctx.Manifest.Version}"
            : $"PoE {ctx.Addresses.BuildVersion}  |  LECE SDK {ctx.SdkVersion}  |  Overlay {ctx.Manifest.Version}");
        KvRow(ui, OverlayClientLang.T("Screen / Panels", "界面 / 面板"), $"{ctx.Game.Screens.CurrentPreGameScreen}  |  {ctx.Game.Screens.ActivePanels}");
        if (_hello is { } hello)
        {
            KvRow(ui, OverlayClientLang.T("Server", "服务器"), hello.ServerVersion);
            if (hello.ServerBuild is { Length: > 0 } build) KvRow(ui, OverlayClientLang.T("Gateway Build", "网关构建"), build);
            KvRow(ui, OverlayClientLang.T("Server Bridge", "服务器桥接"), zh
                ? $"已连接（账号={(hello.AccountName.Length > 0 ? hello.AccountName : "无")}，同步间隔={hello.SyncIntervalMs}ms）"
                : $"Connected (account={(hello.AccountName.Length > 0 ? hello.AccountName : "n/a")}, sync={hello.SyncIntervalMs}ms)");
            if (_lastSync?.ObservedMode is { Length: > 0 } mode) KvRow(ui, OverlayClientLang.T("Network Mode", "网络模式"), mode);
        }
        else KvRow(ui, OverlayClientLang.T("Server Bridge", "服务器桥接"), OverlayClientLang.T("Local-only (waiting for in-game HostRuleset 0xA0 handshake)", "仅本地（等待游戏内 HostRuleset 0xA0 握手）"));
        KvRow(ui, OverlayClientLang.T("Loopback Control", "回环控制"), ctx.Game.Overlay.ControlPort > 0
            ? (zh ? $"http://127.0.0.1:{ctx.Game.Overlay.ControlPort}/（需要 bearer 令牌）" : $"http://127.0.0.1:{ctx.Game.Overlay.ControlPort}/ (bearer token required)")
            : OverlayClientLang.T("Disabled (set LECE_CTL_PORT to enable)", "已禁用（设置 LECE_CTL_PORT 启用）"));

        AreaInfo? area = ctx.Game.Lifecycle.CurrentArea;
        if (_lastSync is { } sy)
        {
            KvRow(ui, OverlayClientLang.T("Current Area", "当前区域"), zh
                ? $"{sy.AreaName} [{sy.AreaId}]  hash=0x{sy.AreaHash:x4}  seed={sy.AreaSeed}  grid={sy.GridW}x{sy.GridH}  {(sy.ServerGenerated ? "（服务器生成）" : "（布局）")}"
                : $"{sy.AreaName} [{sy.AreaId}]  hash=0x{sy.AreaHash:x4}  seed={sy.AreaSeed}  grid={sy.GridW}x{sy.GridH}  {(sy.ServerGenerated ? "(server-gen)" : "(layout)")}");
            KvRow(ui, OverlayClientLang.T("Instances / Players", "实例 / 玩家"), zh
                ? $"{sy.LiveInstanceCount} 个实时实例，{sy.OnlinePlayerCount} 名在线玩家，{sy.OutgoingPacketsPerSec:0.0} S->C 包/秒"
                : $"{sy.LiveInstanceCount} live instance(s), {sy.OnlinePlayerCount} online player(s), {sy.OutgoingPacketsPerSec:0.0} S->C pkt/s");
        }
        else if (area is not null)
        {
            KvRow(ui, OverlayClientLang.T("Current Area", "当前区域"), zh
                ? $"{area.AreaName} [{area.AreaId}]  hash=0x{area.Hash16:x4}  seed={area.AreaSeed}  等级={area.AreaLevel}"
                : $"{area.AreaName} [{area.AreaId}]  hash=0x{area.Hash16:x4}  seed={area.AreaSeed}  lvl={area.AreaLevel}");
        }
        KvRow(ui, OverlayClientLang.T("Dropped Native Events", "丢弃的原生事件"), st.DroppedEvents.ToString(Inv));
        ui.EndTable();

        ui.Spacing();
        if (ui.Button(OverlayClientLang.T("Reconnect Bridge", "重新连接桥接")))
        {
            TrySendHello();
            AddToast(OverlayClientLang.T("Requested server overlay handshake", "已请求服务器覆盖层握手"), OverlayColors.Accent);
        }
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Capture Snapshot (Home)", "捕获快照（Home）"))) TriggerSnapshot();
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Save Server Progress", "保存服务器进度"))) SendWorldAction("save_now");

        ui.Spacing();
        IReadOnlyList<string> mods = ctx.Game.Overlay.GetLoadedModSummaries();
        IReadOnlyList<OverlayRegisteredTab> tabs = ctx.Game.Overlay.RegisteredTabs;
        ui.SeparatorText(zh
            ? $"已加载客户端模组（{mods.Count}）  |  模组标签页（{tabs.Count}）"
            : $"Loaded Client Mods ({mods.Count})  |  Mod-Tab Hub Tabs ({tabs.Count})");
        if (mods.Count == 0)
        {
            ui.TextDisabled(OverlayClientLang.T("No client mod summaries reported.", "没有客户端模组摘要。"));
        }
        else
        {
            foreach (string m in mods)
                ui.BulletText(m);
        }

        if (tabs.Count == 0)
        {
            ui.Spacing();
            ui.TextDisabled(OverlayClientLang.T("Tip: other LECE 1.6.0+ mods can call context.Game.Overlay.RegisterTab(...) to appear under MODS automatically.", "提示：其他 LECE 1.6.0+ 模组可调用 context.Game.Overlay.RegisterTab(...) 自动显示在“模组”下。"));
        }
    }

    void DrawPlayerPage(IOverlayDraw ui, IClientContext ctx)
    {
        bool zh = OverlayClientLang.IsZh();
        WorldEntitySnapshot? local = ctx.Game.World.GetLocalPlayer();
        EntityLifePoolsSnapshot? pools = ctx.Game.World.GetEntityLifePools(0);

        ui.BeginTabBar("player_tabs");

        ui.BeginTabItem(OverlayClientLang.T("Overview###player_overview", "概览###player_overview"));
        if (local is null && _lastSync is null)
        {
            ui.TextDisabled(OverlayClientLang.T("Enter an area to inspect live player state.", "进入一个区域以查看实时玩家状态。"));
        }
        else
        {
            ui.BeginTable("player_overview", 2, OverlayTableFlags.BordersInnerH | OverlayTableFlags.RowBg | OverlayTableFlags.SizingStretchProp);
        ui.TableSetupColumn(OverlayClientLang.T("Field##sync_field", "字段##sync_field"), OverlayTableColumnFlags.WidthFixed, 175f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Value##sync_val", "值##sync_val"), OverlayTableColumnFlags.WidthStretch, 1f);
            if (_lastSync is { } s)
            {
                KvRow(ui, OverlayClientLang.T("Character", "角色"), zh ? $"{s.CharacterName}（等级 {s.Level}，{s.League}）" : $"{s.CharacterName}  (Level {s.Level}, {s.League})");
                KvRow(ui, OverlayClientLang.T("Experience / Gold", "经验 / 金币"), zh ? $"{s.Experience:N0} 经验  |  {s.Gold:N0} 金币" : $"{s.Experience:N0} XP  |  {s.Gold:N0} Gold");
                KvRow(ui, OverlayClientLang.T("Passives / Refunds", "天赋 / 天赋重置点"), zh ? $"已分配 {s.PassiveCount} 点  |  天赋重置点 {s.RefundPoints}" : $"{s.PassiveCount} allocated  |  {s.RefundPoints} refund point(s)");
                KvRow(ui, OverlayClientLang.T("Waypoints / Quests", "传送点 / 任务"), zh ? $"{s.WaypointCount} 个传送点  |  {s.QuestFlagCount} 个任务旗标" : $"{s.WaypointCount} waypoint(s)  |  {s.QuestFlagCount} quest flag(s)");
                KvRow(ui, OverlayClientLang.T("Server Grid Pos", "服务器网格坐标"), $"({s.GridX}, {s.GridY})");
            }
            if (local is not null)
            {
                KvRow(ui, OverlayClientLang.T("Entity ID", "实体 ID"), $"0x{local.EntityId:x} ({local.EntityId})");
                KvRow(ui, OverlayClientLang.T("Client Grid Pos", "客户端网格坐标"), zh ? $"({local.GridX}, {local.GridY})  最近静止漂移={_lastDriftCells:0.00} 格" : $"({local.GridX}, {local.GridY})  last stationary drift={_lastDriftCells:0.00} cells");
                KvRow(ui, OverlayClientLang.T("Client World Pos", "客户端世界坐标"), $"({local.Position.X:0.0}, {local.Position.Y:0.0}, {local.Position.Z:0.0})");
            }
            ui.EndTable();

            ui.Spacing();
            int rawLife = pools?.Life.Current ?? local?.Hp ?? (int)Math.Min(_lastSync?.Life ?? 0u, int.MaxValue);
            int rawMaxLife = pools?.Life.Maximum ?? local?.MaxHp ?? (int)Math.Min(_lastSync?.MaxLife ?? 1u, int.MaxValue);
            uint life = (uint)Math.Max(0, rawLife);
            uint maxLife = Math.Max(1u, (uint)Math.Max(0, rawMaxLife));
            ui.Text((zh ? $"生命：{life:N0} / {maxLife:N0}" : $"Life: {life:N0} / {maxLife:N0}") + (pools is { Life.TotalReserved: > 0 } ? (zh ? $"  （已保留 {pools.Life.TotalReserved:N0}）" : $"  (reserved {pools.Life.TotalReserved:N0})") : ""));
            ui.ProgressBar(Math.Clamp((float)life / maxLife, 0f, 1f), -1f, 0f, $"{life}/{maxLife}");

            int rawMana = pools?.Mana.Current ?? (int)Math.Min(_lastSync?.Mana ?? 0u, int.MaxValue);
            int rawMaxMana = pools?.Mana.Maximum ?? (int)Math.Min(_lastSync?.MaxMana ?? 1u, int.MaxValue);
            uint mana = (uint)Math.Max(0, rawMana);
            uint maxMana = Math.Max(1u, (uint)Math.Max(0, rawMaxMana));
            ui.Text((zh ? $"魔力：{mana:N0} / {maxMana:N0}" : $"Mana: {mana:N0} / {maxMana:N0}") + (pools is { Mana.TotalReserved: > 0 } ? (zh ? $"  （已保留 {pools.Mana.TotalReserved:N0}）" : $"  (reserved {pools.Mana.TotalReserved:N0})") : ""));
            ui.ProgressBar(Math.Clamp((float)mana / maxMana, 0f, 1f), -1f, 0f, $"{mana}/{maxMana}");

            if (pools is { EnergyShield.Maximum: > 0 })
            {
                float frac = Math.Clamp((float)pools.EnergyShield.Current / Math.Max(1, pools.EnergyShield.Maximum), 0f, 1f);
                ui.Text(zh ? $"能量护盾：{pools.EnergyShield.Current:N0} / {pools.EnergyShield.Maximum:N0}" : $"Energy Shield: {pools.EnergyShield.Current:N0} / {pools.EnergyShield.Maximum:N0}");
                ui.ProgressBar(frac, -1f, 0f, $"{pools.EnergyShield.Current}/{pools.EnergyShield.Maximum}");
            }
        }
        ui.EndTabItem();

        ui.BeginTabItem(OverlayClientLang.T("Stats (3s highlight)###player_stats", "属性（3 秒高亮）###player_stats"));
        {
            if (_focusPageFilterNext) ui.SetKeyboardFocusHere();
            ui.SetNextItemWidth(240f * ui.Scale);
            ui.InputText("##stat_filter", ref _statFilter, hint: OverlayClientLang.T("Filter stat id or value...", "筛选属性 ID 或数值…"), maxLength: 64);
            ui.SameLine();
        ui.Checkbox(OverlayClientLang.T("Changed (3s) only##stat_changed", "仅显示 3 秒内变化##stat_changed"), ref _statChangedOnly);

            long now = Environment.TickCount64;
            if (now - _lastStatsSnapMs >= 150)
            {
                _lastStatsSnapMs = now;
                IReadOnlyDictionary<int, int> stats = ctx.Game.Stats.GetLocalPlayerStats();
                _sortedStatsCache.Clear();
                if (_sortedStatsCache.Capacity < stats.Count) _sortedStatsCache.Capacity = stats.Count;
                foreach (KeyValuePair<int, int> kv in stats)
                {
                    _sortedStatsCache.Add(kv);
                    if (_statMemory.TryGetValue(kv.Key, out var prev))
                    {
                        if (prev.Value != kv.Value)
                            _statMemory[kv.Key] = (kv.Value, now);
                    }
                    else
                    {
                        _statMemory[kv.Key] = (kv.Value, 0);
                    }
                }
                _sortedStatsCache.Sort(static (a, b) => a.Key.CompareTo(b.Key));
            }

            string f = _statFilter.Trim();
            ui.TextDisabled(zh ? $"{_sortedStatsCache.Count} 条客户端实时属性（黄色 = 最近 3 秒有变化）" : $"{_sortedStatsCache.Count} live client stats (yellow = changed in last 3 s)");
            ui.BeginTable("stats_tbl", 3, OverlayTableFlags.DataTable, 0f, 0f);
            ui.TableSetupScrollFreeze(0, 1);
        ui.TableSetupColumn(OverlayClientLang.T("Stat ID##stat_id", "属性 ID##stat_id"), OverlayTableColumnFlags.WidthFixed, 110f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Value##stat_val", "值##stat_val"), OverlayTableColumnFlags.WidthFixed, 120f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Age##stat_age", "时长##stat_age"), OverlayTableColumnFlags.WidthStretch, 1f);
            ui.TableHeadersRow();

            int shown = 0;
            for (int i = 0; i < _sortedStatsCache.Count; i++)
            {
                KeyValuePair<int, int> kv = _sortedStatsCache[i];
                long changedAt = _statMemory.TryGetValue(kv.Key, out var mem) ? mem.ChangedAtMs : 0;
                bool recent = changedAt > 0 && now - changedAt <= 3000;
                if (_statChangedOnly && !recent) continue;
                string idStr = kv.Key.ToString(Inv);
                string valStr = kv.Value.ToString(Inv);
                if (f.Length > 0 && !idStr.Contains(f, StringComparison.OrdinalIgnoreCase) && !valStr.Contains(f, StringComparison.OrdinalIgnoreCase))
                    continue;

                ui.TableNextRow();
                ui.TableNextColumn();
                if (recent) ui.TextColored(OverlayColors.Warn, idStr); else ui.Text(idStr);
                ui.TableNextColumn();
                if (recent) ui.TextColored(OverlayColors.Warn, valStr); else ui.Text(valStr);
                ui.TableNextColumn();
                ui.TextDisabled(recent ? (zh ? $"{(now - changedAt) / 1000.0:0.0} 秒前" : $"{(now - changedAt) / 1000.0:0.0}s ago") : "");
                if (++shown >= 400) break;
            }
            ui.EndTable();
        }
        ui.EndTabItem();

        ui.BeginTabItem(OverlayClientLang.T("Quest Flags###player_quest_flags", "任务旗标###player_quest_flags"));
        {
            long now = Environment.TickCount64;
            if (now - _lastQuestSnapMs >= 200)
            {
                _lastQuestSnapMs = now;
                _cachedCharFlags = ctx.Game.World.GetPlayerQuestFlags(isLeagueFlag: false, 0);
                _cachedLeagueFlags = ctx.Game.World.GetPlayerQuestFlags(isLeagueFlag: true, 0);
                _cachedCharFlagsText = string.Join(", ", _cachedCharFlags);
                _cachedCharFlagsPreview = string.Join(", ", _cachedCharFlags.Take(200));
                _cachedLeagueFlagsText = string.Join(", ", _cachedLeagueFlags);
            }
            ui.Text(zh ? $"角色当前任务旗标 ID：{_cachedCharFlags.Count}   |   联盟旗标 ID：{_cachedLeagueFlags.Count}" : $"Active character quest flag IDs: {_cachedCharFlags.Count}   |   League flag IDs: {_cachedLeagueFlags.Count}");
            ui.CopyButton(OverlayClientLang.T("Copy Character Flags", "复制角色旗标"), _cachedCharFlagsText);
            ui.SameLine();
            ui.CopyButton(OverlayClientLang.T("Copy League Flags", "复制联盟旗标"), _cachedLeagueFlagsText);
            ui.Separator();
            ui.TextWrapped(_cachedCharFlags.Count > 0 ? _cachedCharFlagsPreview : OverlayClientLang.T("(none read on client)", "（客户端未读取到）"));
        }
        ui.EndTabItem();

        ui.EndTabBar();
    }

    void DrawEntitiesPage(IOverlayDraw ui, IClientContext ctx)
    {
        bool zh = OverlayClientLang.IsZh();
        if (_focusPageFilterNext) ui.SetKeyboardFocusHere();
        ui.SetNextItemWidth(240f * ui.Scale);
        ui.InputText("##ent_filter", ref _entityFilter, hint: OverlayClientLang.T("Filter path or id...", "筛选路径或 ID…"), maxLength: 96);
        ui.SameLine();
        ui.SetNextItemWidth(135f * ui.Scale);
        ui.Combo("##ent_kind", ref _entityKindFilter, EntityKindLabels);
        ui.SameLine();
        ui.Checkbox(OverlayClientLang.T("Alive only##ent_alive", "仅存活##ent_alive"), ref _entityAliveOnly);

        WorldEntityKind? reqKind = _entityKindFilter switch
        {
            1 => WorldEntityKind.Monster,
            2 => WorldEntityKind.WorldItem,
            3 => WorldEntityKind.Npc,
            4 => WorldEntityKind.Chest,
            5 => WorldEntityKind.AreaTransition,
            6 => WorldEntityKind.Player,
            _ => null,
        };
        long now = Environment.TickCount64;
        if (now - _lastEntitiesSnapMs >= 150)
        {
            _lastEntitiesSnapMs = now;
            _cachedEntities = ctx.Game.World.GetEntities(new WorldEntityQuery(MaxResults: 300));
        }
        IReadOnlyList<WorldEntitySnapshot> entities = _cachedEntities;
        string f = _entityFilter.Trim();

        ui.TextDisabled(zh
            ? $"快照：{entities.Count} 个实体（最多 300）。桥接允许时可点击“传送”直接传送。"
            : $"Snapshot: {entities.Count} entities (max 300). Click TP to teleport when bridge allows.");
        ui.BeginTable("ent_tbl", 6, OverlayTableFlags.DataTable, 0f, 0f);
        ui.TableSetupScrollFreeze(0, 1);
        ui.TableSetupColumn("ID", OverlayTableColumnFlags.WidthFixed, 76f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Kind##ent_kind", "类型##ent_kind"), OverlayTableColumnFlags.WidthFixed, 105f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Grid##ent_grid", "网格##ent_grid"), OverlayTableColumnFlags.WidthFixed, 86f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("HP##ent_hp", "生命##ent_hp"), OverlayTableColumnFlags.WidthFixed, 96f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Metadata Path##ent_path", "元数据路径##ent_path"), OverlayTableColumnFlags.WidthStretch, 1f);
        ui.TableSetupColumn("##act", OverlayTableColumnFlags.WidthFixed, 44f * ui.Scale);
        ui.TableHeadersRow();

        bool canTp = _hello is { AllowMinimapTeleport: true };
        for (int i = 0; i < entities.Count; i++)
        {
            WorldEntitySnapshot e = entities[i];
            if (_entityAliveOnly && (e.Kind & WorldEntityKind.Alive) == 0) continue;
            if (reqKind is { } rk)
            {
                if (_entityKindFilter == 5)
                {
                    if ((e.Kind & (WorldEntityKind.AreaTransition | WorldEntityKind.Portal)) == 0) continue;
                }
                else if ((e.Kind & rk) == 0) continue;
            }
            if (f.Length > 0 && !e.MetadataPath.Contains(f, StringComparison.OrdinalIgnoreCase) && !e.EntityId.ToString("x", Inv).Contains(f, StringComparison.OrdinalIgnoreCase))
                continue;

            ui.TableNextRow();
            ui.PushId(i);
            ui.TableNextColumn(); ui.Text($"0x{e.EntityId:x}");
            ui.TableNextColumn(); ui.TextDisabled(ShortKind(e.Kind, zh));
            ui.TableNextColumn(); ui.Text($"{e.GridX},{e.GridY}");
            ui.TableNextColumn(); ui.Text(e.MaxHp > 0 ? $"{e.Hp}/{e.MaxHp}" : "-");
            ui.TableNextColumn(); ui.Text(ShortMeta(e.MetadataPath));
            ui.TableNextColumn();
            if (canTp && ui.SmallButton(zh ? "传送" : "TP"))
                SendWorldAction("tp", e.GridX, e.GridY);
            ui.PopId();
        }
        ui.EndTable();
    }

    static string ShortKind(WorldEntityKind k, bool zh)
    {
        if ((k & WorldEntityKind.LocalPlayer) != 0) return OverlayClientLang.T(zh, "LocalPlayer", "本地玩家");
        if ((k & WorldEntityKind.Player) != 0) return OverlayClientLang.T(zh, "Player", "玩家");
        if ((k & WorldEntityKind.Monster) != 0) return OverlayClientLang.T(zh, "Monster", "怪物");
        if ((k & WorldEntityKind.Npc) != 0) return "NPC";
        if ((k & WorldEntityKind.WorldItem) != 0) return OverlayClientLang.T(zh, "Loot", "战利品");
        if ((k & WorldEntityKind.AreaTransition) != 0) return OverlayClientLang.T(zh, "Exit", "出口");
        if ((k & WorldEntityKind.Portal) != 0) return OverlayClientLang.T(zh, "Portal", "传送门");
        if ((k & WorldEntityKind.Chest) != 0) return OverlayClientLang.T(zh, "Chest", "宝箱");
        if ((k & WorldEntityKind.MinimapIcon) != 0) return OverlayClientLang.T(zh, "Icon", "图标");
        if ((k & WorldEntityKind.Targetable) != 0) return OverlayClientLang.T(zh, "Object", "物体");
        if ((k & WorldEntityKind.ClientOnly) != 0) return OverlayClientLang.T(zh, "ClientOnly", "仅客户端");
        return k.ToString();
    }

    static string ShortMeta(string path) =>
        path.StartsWith("Metadata/", StringComparison.Ordinal) ? path[9..] : path;

    // ───────────────────────── DEBUG Pages ─────────────────────────

    void DrawConsolePage(IOverlayDraw ui)
    {
        bool zh = OverlayClientLang.IsZh();
        ui.SeparatorText(OverlayClientLang.T("Server Slash Command Console", "服务器斜杠命令控制台"));
        if (_hello is { AllowGmActions: false })
            ui.TextColored(OverlayColors.Warn, OverlayClientLang.T("Console execution disabled by server settings.json (allowGmActions / allowedAccounts).", "服务器 settings.json 已禁用控制台执行（allowGmActions / allowedAccounts）。"));

        if (_consoleRefocus.Take(ui.State.RenderedFrames) || _focusPageFilterNext)
            ui.SetKeyboardFocusHere();
        ui.SetNextItemWidth(-(84f * ui.Scale));
        var flags = OverlayInputTextFlags.EnterReturnsTrue | OverlayInputTextFlags.CallbackCompletion | OverlayInputTextFlags.CallbackHistory;
        bool forceSet = _consoleForceSet.Take(ui.State.RenderedFrames);
        OverlayInputTextResult res = ui.InputText("##console_in", ref _consoleInput, hint: zh ? "输入 /commands、/tp 120 200、/item_give 等命令…" : "/commands, /tp 120 200, /item_give ...", maxLength: 512, flags: flags, forceSetBuffer: forceSet);

        ui.SameLine();
        bool runClicked = ui.Button(OverlayClientLang.T("Run", "执行"), 76f * ui.Scale, 0f);

        if (res.TabPressed)
            ApplyConsoleTabCompletion();

        if (res.HistoryDelta != 0 && _cmdHistory.Count > 0)
        {
            if (_cmdHistoryIndex < 0)
                _cmdHistoryIndex = res.HistoryDelta < 0 ? _cmdHistory.Count - 1 : 0;
            else
                _cmdHistoryIndex = Math.Clamp(_cmdHistoryIndex + res.HistoryDelta, 0, _cmdHistory.Count - 1);
            _consoleInput = _cmdHistory[_cmdHistoryIndex];
            _consoleForceSet.Arm();
        }

        if ((res.Submitted || runClicked) && !string.IsNullOrWhiteSpace(_consoleInput))
        {
            SendCommand(_consoleInput);
            _consoleInput = "";
            _consoleForceSet.Arm();
            _consoleRefocus.Arm();
        }

        // Inline command suggestion strip
        string prefix = _consoleInput.TrimStart().TrimStart('/');
        int space = prefix.IndexOf(' ');
        string cmdToken = space >= 0 ? prefix[..space] : prefix;
        if (cmdToken.Length > 0 && _commands.Count > 0)
        {
            int hits = 0;
            for (int i = 0; i < _commands.Count && hits < 8; i++)
            {
                OverlayCmdEntry c = _commands[i];
                if (!c.Name.StartsWith(cmdToken, StringComparison.OrdinalIgnoreCase)) continue;
                if (hits > 0) ui.SameLine();
                if (ui.SmallButton($"/{c.Name}##sug_{i}"))
                {
                    _consoleInput = "/" + c.Name + " ";
                    _consoleForceSet.Arm();
                    _consoleRefocus.Arm();
                }
                hits++;
            }
            if (hits > 0) ui.Spacing();
        }

        ui.Separator();
        ui.TextDisabled(zh ? $"快捷命令（服务器已注册 {_commands.Count} 条，含已加载的 gm-commands）：" : $"Quick commands ({_commands.Count} registered on server, including gm-commands when loaded):");
        for (int i = 0; i < QuickCommands.Length; i++)
        {
            if (i > 0) ui.SameLine();
            if (ui.SmallButton(QuickCommands[i])) SendCommand(QuickCommands[i]);
        }

        ui.Spacing();
        ui.SeparatorText(zh ? $"历史记录（{_cmdHistory.Count}）" : $"History ({_cmdHistory.Count})");
        for (int i = _cmdHistory.Count - 1; i >= Math.Max(0, _cmdHistory.Count - 20); i--)
        {
            string h = _cmdHistory[i];
            if (ui.Selectable($"{h}##hist_{i}"))
            {
                _consoleInput = h;
                _consoleForceSet.Arm();
                _consoleRefocus.Arm();
            }
        }
    }

    void ApplyConsoleTabCompletion()
    {
        string token = _consoleInput.TrimStart().TrimStart('/');
        if (token.Contains(' ') || token.Length == 0) return;
        foreach (OverlayCmdEntry c in _commands)
        {
            if (c.Name.StartsWith(token, StringComparison.OrdinalIgnoreCase))
            {
                _consoleInput = "/" + c.Name + " ";
                _consoleForceSet.Arm();
                return;
            }
        }
    }

    void DrawHelpPage(IOverlayDraw ui)
    {
        bool zh = OverlayClientLang.IsZh();
        if (_focusPageFilterNext) ui.SetKeyboardFocusHere();
        ui.SetNextItemWidth(260f * ui.Scale);
        ui.InputText("##help_filter", ref _helpFilter, hint: OverlayClientLang.T("Search command name or usage...", "搜索命令名或用法…"), maxLength: 64);
        ui.SameLine();
        ui.TextDisabled(zh ? $"{_commands.Count} 条命令" : $"{_commands.Count} command(s)");
        ui.Separator();

        if (_commands.Count == 0)
        {
            ui.TextDisabled(OverlayClientLang.T("Command list will populate once connected to the server overlay bridge.", "连接到服务器覆盖层桥接后将填充命令列表。"));
            return;
        }

        float listW = Math.Clamp(220f * ui.Scale, 160f, 320f);
        ui.BeginChild("##help_list", listW, 0f, OverlayChildFlags.Borders);
        string f = _helpFilter.Trim();
        OverlayCmdEntry? selected = null;
        for (int i = 0; i < _commands.Count; i++)
        {
            OverlayCmdEntry c = _commands[i];
            if (f.Length > 0 && !c.Name.Contains(f, StringComparison.OrdinalIgnoreCase) && !c.Usage.Contains(f, StringComparison.OrdinalIgnoreCase))
                continue;
            bool isSel = string.Equals(_selectedCmdName, c.Name, StringComparison.OrdinalIgnoreCase);
            if (isSel) selected = c;
            if (ui.Selectable($"/{c.Name}##hc_{i}", isSel))
            {
                _selectedCmdName = c.Name;
                selected = c;
                Array.Clear(_helpArgValues);
            }
        }
        ui.EndChild();

        ui.SameLine();
        ui.BeginChild("##help_form", 0f, 0f, OverlayChildFlags.Borders);
        if (selected is null)
        {
            ui.TextDisabled(OverlayClientLang.T("Select a command on the left to build and execute it.", "在左侧选择一条命令来构建并执行它。"));
        }
        else
        {
            ui.TextColored(OverlayColors.Gold, $"/{selected.Name}");
            ui.TextWrapped(selected.Usage, OverlayColors.Muted);
            ui.Separator();

            if (!string.Equals(_cachedHelpCmdName, selected.Name, StringComparison.Ordinal))
            {
                _cachedHelpCmdName = selected.Name;
                _cachedHelpLabels = ParseArgPlaceholders(selected);
            }
            List<string> labels = _cachedHelpLabels;
            int fieldCount = Math.Min(labels.Count, _helpArgValues.Length);
            for (int i = 0; i < fieldCount; i++)
            {
                _helpArgValues[i] ??= "";
                ui.TextDisabled(labels[i]);
                ui.SetNextItemWidth(-1f);
                ui.InputText($"##arg_{i}", ref _helpArgValues[i], hint: labels[i], maxLength: 256);
            }

            if (fieldCount == 0)
            {
                _helpArgValues[0] ??= "";
                ui.TextDisabled(OverlayClientLang.T("Optional args", "可选参数"));
                ui.SetNextItemWidth(-1f);
                ui.InputText("##arg_opt", ref _helpArgValues[0], hint: OverlayClientLang.T("optional arguments...", "可选参数…"), maxLength: 256);
            }

            var sb = new StringBuilder();
            sb.Append('/').Append(selected.Name);
            int maxIdx = fieldCount == 0 ? 1 : fieldCount;
            for (int i = 0; i < maxIdx; i++)
            {
                string v = (_helpArgValues[i] ?? "").Trim();
                if (v.Length > 0) sb.Append(' ').Append(v);
            }
            string built = sb.ToString();

            ui.Spacing();
            ui.TextDisabled(zh ? $"预览：{built}" : $"Preview: {built}");
        if (ui.Button((zh ? $"执行 /{selected.Name}" : $"Run /{selected.Name}") + "###run_selected"))
                SendCommand(built);
            ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Send to Console###send_console", "发送到控制台###send_console")))
            {
                _consoleInput = built;
                _consoleForceSet.Arm();
                _activePage = "console";
            }
            ui.SameLine();
            ui.CopyButton(OverlayClientLang.T("Copy", "复制"), built);
        }
        ui.EndChild();
    }

    static List<string> ParseArgPlaceholders(OverlayCmdEntry entry)
    {
        var list = new List<string>(4);
        string u = entry.Usage;
        int paren = u.IndexOf('(');
        string head = paren > 0 ? u[..paren] : u;
        int pos = 0;
        while (pos < head.Length && list.Count < 8)
        {
            int open = head.IndexOfAny(['<', '['], pos);
            if (open < 0) break;
            char closeCh = head[open] == '<' ? '>' : ']';
            int close = head.IndexOf(closeCh, open + 1);
            if (close < 0) break;
            string token = head.Substring(open, close - open + 1).Trim();
            if (token.Length > 2) list.Add(token);
            pos = close + 1;
        }
        if (list.Count == 0 && entry.Arguments.Count > 0)
        {
            foreach (string a in entry.Arguments)
                list.Add($"<{a}>");
        }
        return list;
    }

    void DrawWorldPage(IOverlayDraw ui, IClientContext ctx)
    {
        bool zh = OverlayClientLang.IsZh();
        if (_hello is not null && _worldSnapshot is null && Environment.TickCount64 - _lastWorldReqMs > 2000)
            RequestWorldSnapshot();

        ui.SeparatorText(OverlayClientLang.T("Quick Actions & Coordinates", "快捷操作与坐标"));
        bool canTravel = _hello is { AllowWorldTravel: true };
        bool canTp = _hello is { AllowMinimapTeleport: true };

        ui.BeginDisabled(!canTp);
        ui.SetNextItemWidth(100f * ui.Scale);
        ui.InputInt("X##tpx", ref _tpX, 10);
        ui.SameLine();
        ui.SetNextItemWidth(100f * ui.Scale);
        ui.InputInt("Y##tpy", ref _tpY, 10);
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Teleport Here", "传送到此"))) SendWorldAction("tp", _tpX, _tpY);
        ui.EndDisabled();

        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Use Spawn", "使用出生点")) && _minimapGridW > 0)
        {
            _tpX = _minimapSpawnX;
            _tpY = _minimapSpawnY;
        }
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Refresh World", "刷新世界"))) RequestWorldSnapshot();
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Save Now", "立即保存"))) SendWorldAction("save_now");

        ui.Spacing();
        ui.BeginDisabled(!canTravel);
        if (ui.Button(OverlayClientLang.T("Unlock Current Waypoint", "解锁当前传送点"))) SendWorldAction("unlock_waypoint");
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Unlock All Waypoints", "解锁所有传送点"))) SendWorldAction("unlock_all_waypoints");

        ui.SetNextItemWidth(240f * ui.Scale);
        ui.InputText("##qf_in", ref _questFlagInput, hint: OverlayClientLang.T("Quest flag name...", "任务旗标名称…"), maxLength: 128);
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Set Flag ON", "设置旗标（开）")) && !string.IsNullOrWhiteSpace(_questFlagInput))
            SendWorldAction("set_quest_flag", target: _questFlagInput.Trim(), flagValue: true);
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Set Flag OFF", "设置旗标（关）")) && !string.IsNullOrWhiteSpace(_questFlagInput))
            SendWorldAction("set_quest_flag", target: _questFlagInput.Trim(), flagValue: false);
        ui.EndDisabled();

        ui.Spacing();
        ui.SeparatorText(zh ? $"服务器实时实例（{_worldSnapshot?.Instances.Count ?? 0}）" : $"Live Server Instances ({_worldSnapshot?.Instances.Count ?? 0})");
        if (_worldSnapshot is { Instances.Count: > 0 } ws)
        {
            ui.BeginTable("inst_tbl", 5, OverlayTableFlags.DataTable, 0f, 110f * ui.Scale);
            ui.TableSetupScrollFreeze(0, 1);
        ui.TableSetupColumn(OverlayClientLang.T("Area##wi_area", "区域##wi_area"), OverlayTableColumnFlags.WidthStretch, 1f);
        ui.TableSetupColumn("ID##wi_id", OverlayTableColumnFlags.WidthFixed, 130f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Seed##wi_seed", "种子##wi_seed"), OverlayTableColumnFlags.WidthFixed, 92f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Grid##wi_grid", "网格##wi_grid"), OverlayTableColumnFlags.WidthFixed, 82f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Player##wi_player", "玩家##wi_player"), OverlayTableColumnFlags.WidthFixed, 100f * ui.Scale);
            ui.TableHeadersRow();
            foreach (OverlayLiveInstance inst in ws.Instances)
            {
                ui.TableNextRow();
                ui.TableNextColumn(); ui.Text(inst.AreaName);
                ui.TableNextColumn(); ui.TextDisabled(inst.AreaId);
                ui.TableNextColumn(); ui.Text(inst.Seed.ToString(Inv));
                ui.TableNextColumn(); ui.Text($"{inst.GridW}x{inst.GridH}");
                ui.TableNextColumn(); ui.Text(inst.ViewPlayer);
            }
            ui.EndTable();
        }
        else
        {
            ui.TextDisabled(OverlayClientLang.T("No live instance snapshot yet.", "尚无实时实例快照。"));
        }

        ui.Spacing();
        ui.SeparatorText(zh ? $"区域快速传送（共 {_worldSnapshot?.TotalAreas ?? 0} 个）" : $"Area Quick Travel ({_worldSnapshot?.TotalAreas ?? 0} total)");
        if (_focusPageFilterNext) ui.SetKeyboardFocusHere();
        ui.SetNextItemWidth(260f * ui.Scale);
        var sr = ui.InputText("##area_search", ref _areaSearch, hint: OverlayClientLang.T("Filter area id or name...", "筛选区域 ID 或名称…"), maxLength: 64, flags: OverlayInputTextFlags.EnterReturnsTrue);
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Search", "搜索")) || sr.Submitted) RequestWorldSnapshot();

        if (_worldSnapshot is { Areas.Count: > 0 } wsa)
        {
            ui.BeginTable("areas_tbl", 3, OverlayTableFlags.DataTable, 0f, 0f);
            ui.TableSetupScrollFreeze(0, 1);
        ui.TableSetupColumn(OverlayClientLang.T("Area ID##wp_area", "区域 ID##wp_area"), OverlayTableColumnFlags.WidthFixed, 180f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Name##wp_name", "名称##wp_name"), OverlayTableColumnFlags.WidthStretch, 1f);
            ui.TableSetupColumn("##go", OverlayTableColumnFlags.WidthFixed, 58f * ui.Scale);
            ui.TableHeadersRow();
            for (int i = 0; i < wsa.Areas.Count; i++)
            {
                OverlayAreaSummary a = wsa.Areas[i];
                ui.TableNextRow();
                ui.PushId(i);
                ui.TableNextColumn(); ui.Text(a.Id);
                ui.TableNextColumn(); ui.Text(a.Name);
                ui.TableNextColumn();
                ui.BeginDisabled(!canTravel);
                if (ui.SmallButton(OverlayClientLang.T("Travel", "传送"))) SendWorldAction("travel", target: a.Id);
                ui.EndDisabled();
                ui.PopId();
            }
            ui.EndTable();
        }
        _ = ctx;
    }

    void DrawCharacterPage(IOverlayDraw ui)
    {
        bool zh = OverlayClientLang.IsZh();
        ui.SeparatorText(OverlayClientLang.T("Character Tools", "角色工具"));
        bool canEdit = _hello is { AllowCharacterEdits: true };
        if (_hello is not null && !canEdit)
            ui.TextColored(OverlayColors.Warn, OverlayClientLang.T("Character edits disabled by server settings.json (allowCharacterEdits / allowedAccounts).", "服务器 settings.json 已禁用角色编辑（allowCharacterEdits / allowedAccounts）。"));

        if (_lastSync is { } s)
        {
            ui.Text(zh
                ? $"{s.CharacterName}  |  等级 {s.Level}  |  经验 {s.Experience:N0}  |  金币 {s.Gold:N0}  |  天赋点 {s.PassiveCount}  |  天赋重置点 {s.RefundPoints}"
                : $"{s.CharacterName}  |  Level {s.Level}  |  XP {s.Experience:N0}  |  Gold {s.Gold:N0}  |  Passives {s.PassiveCount}  |  Refunds {s.RefundPoints}");
            ui.Separator();
        }

        ui.BeginDisabled(!canEdit);

        ui.SetNextItemWidth(140f * ui.Scale);
        ui.InputInt(OverlayClientLang.T("Target Level (1..100)##char_level", "目标等级（1..100）##char_level"), ref _charLevelInput, 1);
        _charLevelInput = Math.Clamp(_charLevelInput, 1, 100);
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Set Level###set_level", "设置等级###set_level"))) SendCharAction("set_level", _charLevelInput);

        ui.SetNextItemWidth(140f * ui.Scale);
        ui.InputInt(OverlayClientLang.T("Gold Delta##char_gold", "金币增减##char_gold"), ref _charGoldDelta, 1000);
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Add Gold###add_gold", "增加金币###add_gold"))) SendCharAction("add_gold", _charGoldDelta);
        ui.SameLine();
        if (ui.SmallButton("+10k###add_gold_10k")) SendCharAction("add_gold", 10_000);
        ui.SameLine();
        if (ui.SmallButton("+100k###add_gold_100k")) SendCharAction("add_gold", 100_000);

        ui.SetNextItemWidth(140f * ui.Scale);
        ui.InputInt(OverlayClientLang.T("Refund Points (0..200)##char_refund", "天赋重置点（0..200）##char_refund"), ref _charRefundInput, 5);
        _charRefundInput = Math.Clamp(_charRefundInput, 0, 200);
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Set Refunds###set_refunds", "设置天赋重置点###set_refunds"))) SendCharAction("set_refunds", _charRefundInput);

        ui.Spacing();
        if (ui.Button(OverlayClientLang.T("Refresh Stats", "刷新属性"))) SendCharAction("refresh_stats");
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Save Character Now", "立即保存角色"))) SendWorldAction("save_now");

        ui.EndDisabled();
    }

    void DrawResultsDrawer(IOverlayDraw ui, float drawerH)
    {
        ui.Separator();
        int count;
        lock (_dataGate) count = _results.Count;
        bool zh = OverlayClientLang.IsZh();
        string toggleMark = _showResultsDrawer ? "[-]" : "[+]";
        string toggleLabel = zh ? $"结果（{count}） {toggleMark}###results_toggle" : $"Results ({count}) {toggleMark}###results_toggle";
        if (ui.SmallButton(toggleLabel))
            _showResultsDrawer = !_showResultsDrawer;
        if (!_showResultsDrawer) return;

        ui.SameLine();
        if (ui.SmallButton(OverlayClientLang.T("Clear##res_clr", "清除##res_clr")))
        {
            lock (_dataGate)
            {
                _results.Clear();
                _resultsDirty = true;
            }
        }

        if (_resultsDirty)
        {
            lock (_dataGate)
            {
                _resultsSnap = _results.Count == 0 ? [] : [.. _results];
                _resultsDirty = false;
            }
        }
        ResultEntry[] snap = _resultsSnap;

        ui.BeginChild("##results_body", 0f, Math.Max(60f, drawerH - (28f * ui.Scale)), OverlayChildFlags.Borders);
        if (snap.Length == 0)
        {
            ui.TextDisabled(OverlayClientLang.T("Command and action output will appear here.", "命令与操作输出会显示在这里。"));
        }
        else
        {
            foreach (ResultEntry r in snap)
            {
                uint c = r.Ok switch { true => OverlayColors.Ok, false => OverlayColors.Bad, null => OverlayColors.Muted };
                ui.TextColored(c, $"[{r.Utc:HH:mm:ss}] {r.Command} ({r.ElapsedMs:0.0} ms)");
                foreach (string line in r.Lines)
                    ui.TextWrapped("  " + line);
            }
        }
        ui.EndChild();
    }

    // ───────────────────────── Footer Pages ─────────────────────────

    void DrawLogPage(IOverlayDraw ui, IClientContext ctx)
    {
        if (_focusPageFilterNext) ui.SetKeyboardFocusHere();
        ui.SetNextItemWidth(240f * ui.Scale);
        ui.InputText("##log_filter", ref _logFilter, hint: OverlayClientLang.T("Filter log text...", "筛选日志文本…"), maxLength: 96);
        ui.SameLine();
        ui.SetNextItemWidth(110f * ui.Scale);
        ui.Combo("##log_src", ref _logSourceFilter, LogSourceLabels);
        ui.SameLine();
        ui.Checkbox(OverlayClientLang.T("Auto-scroll##log_autoscroll", "自动滚动##log_autoscroll"), ref _logAutoScroll);

        long now = Environment.TickCount64;
        if (now - _lastLogsSnapMs >= 150)
        {
            _lastLogsSnapMs = now;
            _cachedLogs = ctx.Game.Overlay.GetRecentLogs(400);
        }

        string f = _logFilter.Trim();
        int logCount = _cachedLogs.Count;
        long lastSeq = logCount > 0 ? _cachedLogs[^1].Sequence : -1;
        if (lastSeq != _cachedLogLastSeq || logCount != _cachedLogCount || _cachedLogSource != _logSourceFilter || !string.Equals(_cachedLogFilter, f, StringComparison.Ordinal))
        {
            _cachedLogLastSeq = lastSeq;
            _cachedLogCount = logCount;
            _cachedLogSource = _logSourceFilter;
            _cachedLogFilter = f;
            _cachedVisibleLogs.Clear();
            var sb = new StringBuilder(512);
            foreach (OverlayLogEntry l in _cachedLogs)
            {
                if (_logSourceFilter == 1 && !string.Equals(l.Source, "native", StringComparison.OrdinalIgnoreCase)) continue;
                if (_logSourceFilter == 2 && string.Equals(l.Source, "native", StringComparison.OrdinalIgnoreCase)) continue;
                if (f.Length > 0 && !l.Message.Contains(f, StringComparison.OrdinalIgnoreCase) && !l.Source.Contains(f, StringComparison.OrdinalIgnoreCase))
                    continue;
                uint color = l.Level.ToUpperInvariant() switch
                {
                    "ERROR" or "ERR" or "FATAL" => OverlayColors.Bad,
                    "WARN" or "WARNING" => OverlayColors.Warn,
                    "DEBUG" or "TRACE" => OverlayColors.Muted,
                    _ => OverlayColors.Text,
                };
                _cachedVisibleLogs.Add(new CachedLogRow(color, $"#{l.Sequence} [{l.Source}/{l.Level}] {l.Message}"));
                sb.Append('[').Append(l.Source).Append('/').Append(l.Level).Append("] ").AppendLine(l.Message);
            }
            _cachedVisibleLogText = sb.ToString();
        }

        ui.SameLine();
        ui.CopyButton(OverlayClientLang.T("Copy Visible", "复制可见内容"), _cachedVisibleLogText);

        ui.BeginChild("##log_scroll", 0f, 0f, OverlayChildFlags.Borders);
        for (int i = 0; i < _cachedVisibleLogs.Count; i++)
        {
            CachedLogRow row = _cachedVisibleLogs[i];
            ui.TextColored(row.Color, row.Text);
        }
        if (_logAutoScroll) ui.SetScrollHereY(1.0f);
        ui.EndChild();
    }

    void DrawSettingsPage(IOverlayDraw ui, IClientContext ctx, OverlayState st)
    {
        bool zh = OverlayClientLang.IsZh();
        ui.SeparatorText(OverlayClientLang.T("Appearance & Scaling", "外观与缩放"));
        bool dirty = false;
        dirty |= ui.Checkbox(OverlayClientLang.T("Auto DPI scale (non-compounding quarter-step)##set_auto_scale", "自动 DPI 缩放（非累积四分之一档）##set_auto_scale"), ref _autoScale);
        ui.BeginDisabled(_autoScale);
        ui.SetNextItemWidth(260f * ui.Scale);
        dirty |= ui.SliderFloat(OverlayClientLang.T("Manual UI scale##set_manual_scale", "手动界面缩放##set_manual_scale"), ref _manualScale, 0.5f, 4.0f, "%.2fx");
        ui.EndDisabled();
        dirty |= ui.Checkbox(OverlayClientLang.T("Opaque window background (prevents DX12/Vulkan bleed-through)##set_opaque", "不透明窗口背景（防止 DX12/Vulkan 透底）##set_opaque"), ref _opaqueBackground);
        dirty |= ui.Checkbox(OverlayClientLang.T("Show compact Capture Checklist HUD strip while overlay is hidden##set_hud_strip", "覆盖层隐藏时显示紧凑的检查清单 HUD 条##set_hud_strip"), ref _showHudStripWhenHidden);

        ui.TextDisabled(zh
            ? $"当前有效缩放：{st.EffectiveScale:0.00}x   |   显示：{st.DisplayWidth}x{st.DisplayHeight}"
            : $"Current effective scale: {st.EffectiveScale:0.00}x   |   Display: {st.DisplayWidth}x{st.DisplayHeight}");
        if (dirty)
        {
            ApplyOverlayConfig(ctx.Game.Overlay);
            SaveClientSettings();
        }

        ui.Spacing();
        ui.SeparatorText(OverlayClientLang.T("Built-in Shortcuts", "内置快捷键"));
        ui.BulletText(OverlayClientLang.T("Insert - Toggle main overlay window", "Insert - 切换主覆盖层窗口"));
        ui.BulletText(OverlayClientLang.T("Home - Save PNG + state.txt + log.txt snapshot bundle", "Home - 保存 PNG + state.txt + log.txt 快照包"));
        ui.BulletText(OverlayClientLang.T("Ctrl+P - Quick page & command palette", "Ctrl+P - 快速页面与命令面板"));
        ui.BulletText(OverlayClientLang.T("Ctrl+F - Focus active page filter", "Ctrl+F - 聚焦当前页面筛选框"));
        ui.BulletText(OverlayClientLang.T("Ctrl+PageUp / Ctrl+PageDown - Cycle sidebar pages", "Ctrl+PageUp / Ctrl+PageDown - 切换侧栏页面"));

        ui.Spacing();
        ui.SeparatorText(OverlayClientLang.T("Server Permissions (from settings.json)", "服务器权限（来自 settings.json）"));
        if (_hello is { } h)
        {
            ui.BulletText($"allowGmActions: {h.AllowGmActions}");
            ui.BulletText($"allowWorldTravel: {h.AllowWorldTravel}");
            ui.BulletText($"allowCharacterEdits: {h.AllowCharacterEdits}");
            ui.BulletText($"allowMinimapTeleport: {h.AllowMinimapTeleport}");
            ui.BulletText($"allowPacketCounters: {h.AllowPacketCounters}");
            ui.BulletText($"syncIntervalMs: {h.SyncIntervalMs} ms");
            ui.BulletText(zh
                ? $"accountAllowed: {h.AccountAllowed}（{(h.AccountName.Length > 0 ? h.AccountName : "任意")}）"
                : $"accountAllowed: {h.AccountAllowed} ({(h.AccountName.Length > 0 ? h.AccountName : "any")})");
        }
        else
        {
            ui.TextDisabled(OverlayClientLang.T("Connect to an instance server to view active server permissions.", "连接到实例服务器后查看当前服务器权限。"));
        }

        ui.Spacing();
        ui.SeparatorText(OverlayClientLang.T("Local Files", "本地文件"));
        ui.TextDisabled(zh ? $"设置：{_settingsPath}" : $"Settings: {_settingsPath}");
        ui.TextDisabled(zh ? $"布局 ini：{_iniPath}" : $"Layout ini: {_iniPath}");
        ui.TextDisabled(zh ? $"快照：{_snapshotsDir}" : $"Snapshots: {_snapshotsDir}");
        ui.TextDisabled(zh ? $"数据包备注：{_notesPath}" : $"Packet notes: {_notesPath}");
        ui.TextDisabled(zh ? $"检查清单标记：{_markersPath}" : $"Checklist markers: {_markersPath}");
    }

    // ───────────────────────── Palette, Toasts & Snapshots ─────────────────────────

    void DrawCommandPalette(IOverlayDraw ui, IClientContext ctx, OverlayState st)
    {
        bool openNow = _openPaletteNow.Take(st.RenderedFrames);
        if (!_showPalette && !openNow) return;
        bool zh = OverlayClientLang.IsZh();

        ui.SetNextWindowBgAlpha(1.0f);
        ui.SetNextWindowSize(480f * ui.Scale, 360f * ui.Scale, OverlayCond.Always);
        bool closed = ui.BeginPopupModal(OverlayClientLang.T("Quick Palette (Ctrl+P)###lece_palette", "命令面板（Ctrl+P）###lece_palette"), openNow, OverlayWindowFlags.NoResize);
        if (closed) _showPalette = false;

        if (openNow) ui.SetKeyboardFocusHere();
        ui.SetNextItemWidth(-1f);
        var res = ui.InputText("##pal_in", ref _paletteFilter, hint: OverlayClientLang.T("Jump to page or run /command...", "跳转到页面或运行 /命令…"), maxLength: 128, flags: OverlayInputTextFlags.EnterReturnsTrue, forceSetBuffer: openNow);
        string q = _paletteFilter.Trim();

        if (res.Submitted && q.StartsWith('/'))
        {
            SendCommand(q);
            _showPalette = false;
            ui.CloseCurrentPopup();
        }

        ui.Separator();
        ui.BeginChild("##pal_list", 0f, -(30f * ui.Scale), OverlayChildFlags.None);
        foreach (PageDef p in BuiltinPages)
        {
            if (q.Length > 0 && !p.Label.Contains(q, StringComparison.OrdinalIgnoreCase) && !p.Id.Contains(q, StringComparison.OrdinalIgnoreCase))
                continue;
            if (ui.Selectable($"[{GroupLabel(p.Group)}] {p.Label} - {p.Summary}##pal_p_{p.Id}"))
            {
                _activePage = p.Id;
                _showPalette = false;
                ui.CloseCurrentPopup();
            }
        }
        foreach (OverlayRegisteredTab t in ctx.Game.Overlay.RegisteredTabs)
        {
            if (q.Length > 0 && !t.Descriptor.Label.Contains(q, StringComparison.OrdinalIgnoreCase))
                continue;
            if (ui.Selectable(zh
                ? $"[模组] {t.Descriptor.Label}（{t.Descriptor.OwnerModId ?? "模组"}）##pal_m_{t.Descriptor.Id}"
                : $"[MOD] {t.Descriptor.Label} ({t.Descriptor.OwnerModId ?? "mod"})##pal_m_{t.Descriptor.Id}"))
            {
                _activePage = "mod:" + t.Descriptor.Id;
                _showPalette = false;
                ui.CloseCurrentPopup();
            }
        }
        if (q.Length > 0)
        {
            string cmdQ = q.TrimStart('/');
            int shown = 0;
            for (int i = 0; i < _commands.Count && shown < 20; i++)
            {
                OverlayCmdEntry c = _commands[i];
                if (!c.Name.Contains(cmdQ, StringComparison.OrdinalIgnoreCase)) continue;
                if (ui.Selectable(zh ? $"[命令] /{c.Name}##pal_c_{i}" : $"[CMD] /{c.Name}##pal_c_{i}"))
                {
                    _consoleInput = "/" + c.Name + " ";
                    _consoleForceSet.Arm();
                    _consoleRefocus.Arm();
                    _activePage = "console";
                    _showPalette = false;
                    ui.CloseCurrentPopup();
                }
                shown++;
            }
        }
        ui.EndChild();

        if (ui.Button(OverlayClientLang.T("Close (Esc)", "关闭（Esc）")))
        {
            _showPalette = false;
            ui.CloseCurrentPopup();
        }
        ui.EndPopup();
    }

    void DrawToasts(IOverlayDraw ui, OverlayState st)
    {
        _toastSnap.Clear();
        lock (_dataGate)
        {
            if (_toasts.Count == 0) return;
            long now = Environment.TickCount64;
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                if (_toasts[i].ExpiresAtMs <= now) _toasts.RemoveAt(i);
            }
            if (_toasts.Count == 0) return;
            for (int i = 0; i < _toasts.Count; i++) _toastSnap.Add(_toasts[i]);
        }

        float scale = Math.Max(0.5f, ui.Scale);
        float w = st.DisplayWidth > 0 ? st.DisplayWidth : 1600f;
        float h = st.DisplayHeight > 0 ? st.DisplayHeight : 900f;
        ui.SetNextWindowPos(w - (16f * scale), h - (16f * scale), OverlayCond.Always, 1f, 1f);
        ui.SetNextWindowBgAlpha(0.95f);
        ui.BeginWindow("##lece_toasts", OverlayWindowFlags.HudStrip);
        for (int i = 0; i < _toastSnap.Count; i++)
            ui.TextColored(_toastSnap[i].Color, _toastSnap[i].Text);
        ui.EndWindow();
    }

    void OnSnapshotRequested() => TriggerSnapshot();

    void TriggerSnapshot()
    {
        if (_ctx is not { } ctx) return;
        if (Interlocked.CompareExchange(ref _snapshotInFlight, 1, 0) != 0) return;

        OverlayState st = ctx.Game.Overlay.GetState();
        IReadOnlyList<OverlayLogEntry> logs = ctx.Game.Overlay.GetRecentLogs(300);
        OverlaySyncTick? sync = _lastSync;
        WorldEntitySnapshot? player = ctx.Game.World.GetLocalPlayer();
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", Inv);
        string outDir = Path.Combine(_snapshotsDir, stamp);

        _ = Task.Run(async () =>
        {
            try
            {
                Directory.CreateDirectory(outDir);
                byte[]? png = await ctx.Game.Overlay.CaptureScreenshotPngAsync(includeOverlay: true, timeoutMs: 3000).ConfigureAwait(false);
                if (png is not null)
                    await File.WriteAllBytesAsync(Path.Combine(outDir, "screen.png"), png).ConfigureAwait(false);

                var sb = new StringBuilder();
                sb.AppendLine($"timestamp={DateTimeOffset.Now:O}");
                sb.AppendLine($"backend={st.Backend} display={st.DisplayWidth}x{st.DisplayHeight} scale={st.EffectiveScale:0.00} fps={st.Fps:0.0} frameMs={st.FrameMs:0.00}");
                if (sync is not null)
                    sb.AppendLine($"serverArea={sync.AreaId} hash=0x{sync.AreaHash:x4} seed={sync.AreaSeed} pos=({sync.GridX},{sync.GridY}) lvl={sync.Level} gold={sync.Gold}");
                if (player is not null)
                    sb.AppendLine($"clientPos=({player.GridX},{player.GridY}) world=({player.Position.X:0.0},{player.Position.Y:0.0},{player.Position.Z:0.0}) drift={_lastDriftCells:0.00}");
                await File.WriteAllTextAsync(Path.Combine(outDir, "state.txt"), sb.ToString()).ConfigureAwait(false);

                var logSb = new StringBuilder();
                foreach (OverlayLogEntry l in logs)
                    logSb.AppendLine($"#{l.Sequence} [{l.Source}/{l.Level}] {l.Message}");
                await File.WriteAllTextAsync(Path.Combine(outDir, "log.txt"), logSb.ToString()).ConfigureAwait(false);

                bool zh = OverlayClientLang.IsZh();
                AddToast(png is not null
                    ? (zh ? $"快照已保存：snapshots/{stamp}" : $"Snapshot saved: snapshots/{stamp}")
                    : (zh ? $"快照已保存（无 PNG）：snapshots/{stamp}" : $"Snapshot saved (no PNG): snapshots/{stamp}"), OverlayColors.Ok);
            }
            catch (Exception ex)
            {
                AddToast(OverlayClientLang.IsZh() ? $"快照失败：{ex.Message}" : $"Snapshot failed: {ex.Message}", OverlayColors.Bad);
            }
            finally
            {
                Interlocked.Exchange(ref _snapshotInFlight, 0);
            }
        });
    }

    // ───────────────────────── Persistence & Control Actions ─────────────────────────

    void ApplyOverlayConfig(IOverlayService ov)
    {
        ov.SetConfig(ov.Config with
        {
            ScaleOverride = _autoScale ? 0f : Math.Clamp(_manualScale, 0.5f, 4.0f),
            OpaqueBackground = _opaqueBackground,
            IniPath = _iniPath,
        });
    }

    void LoadClientSettings()
    {
        if (!File.Exists(_settingsPath)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(_settingsPath));
            JsonElement r = doc.RootElement;
            if (r.TryGetProperty("autoScale", out var a) && a.ValueKind is JsonValueKind.True or JsonValueKind.False) _autoScale = a.GetBoolean();
            if (r.TryGetProperty("manualScale", out var ms) && ms.TryGetSingle(out float f)) _manualScale = Math.Clamp(f, 0.5f, 4.0f);
            if (r.TryGetProperty("opaqueBackground", out var ob) && ob.ValueKind is JsonValueKind.True or JsonValueKind.False) _opaqueBackground = ob.GetBoolean();
            if (r.TryGetProperty("showHudStripWhenHidden", out var hs) && hs.ValueKind is JsonValueKind.True or JsonValueKind.False) _showHudStripWhenHidden = hs.GetBoolean();
            if (r.TryGetProperty("hkPrevStep", out var k0) && k0.TryGetUInt16(out ushort v0)) _hkPrevStep = v0;
            if (r.TryGetProperty("hkNextStep", out var k1) && k1.TryGetUInt16(out ushort v1)) _hkNextStep = v1;
            if (r.TryGetProperty("hkMarkPass", out var k2) && k2.TryGetUInt16(out ushort v2)) _hkMarkPass = v2;
            if (r.TryGetProperty("hkMarkFail", out var k3) && k3.TryGetUInt16(out ushort v3)) _hkMarkFail = v3;
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"Failed to load overlay settings '{_settingsPath}': {ex.Message}");
        }
    }

    void SaveClientSettings()
    {
        _settingsDirty = true;
        _settingsDirtyAtMs = Environment.TickCount64;
    }

    bool SaveClientSettingsNow()
    {
        try
        {
            string json = WriteJson(w =>
            {
                w.WriteStartObject();
                w.WriteBoolean("autoScale", _autoScale);
                w.WriteNumber("manualScale", MathF.Round(_manualScale, 2));
                w.WriteBoolean("opaqueBackground", _opaqueBackground);
                w.WriteBoolean("showHudStripWhenHidden", _showHudStripWhenHidden);
                w.WriteNumber("hkPrevStep", _hkPrevStep);
                w.WriteNumber("hkNextStep", _hkNextStep);
                w.WriteNumber("hkMarkPass", _hkMarkPass);
                w.WriteNumber("hkMarkFail", _hkMarkFail);
                w.WriteEndObject();
            });
            string tmp = _settingsPath + ".tmp";
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            File.Move(tmp, _settingsPath, overwrite: true);
            return true;
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"Failed to save overlay settings '{_settingsPath}': {ex.Message}");
            return false;
        }
    }

    string HandleNavigateAction(string? body)
    {
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            if (doc.RootElement.TryGetProperty("page", out var p) && p.ValueKind == JsonValueKind.String)
            {
                string page = (p.GetString() ?? "").Trim();
                if (page.Length > 0)
                {
                    OnGameThread(() => _activePage = page.ToLowerInvariant().StartsWith("mod:", StringComparison.Ordinal) ? page : page.ToLowerInvariant());
                    return WriteJson(w =>
                    {
                        w.WriteStartObject();
                        w.WriteBoolean("ok", true);
                        w.WriteString("page", page);
                        w.WriteEndObject();
                    });
                }
            }
        }
        catch (JsonException) { }
        return """{"ok":false,"error":"missing_page"}""";
    }

    string HandleControlCmdAction(string? body)
    {
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("command", out var c) && c.ValueKind == JsonValueKind.String)
            {
                string cmd = (c.GetString() ?? "").Trim();
                if (cmd.Length > 0)
                {
                    // LECE dispatches control actions on the game thread. Report the route actually used.
                    if (SendCommand(cmd) is not { } sent)
                        return """{"queued":false,"error":"unavailable"}""";
                    return WriteJson(w =>
                    {
                        w.WriteStartObject();
                        w.WriteBoolean("queued", true);
                        w.WriteNumber("requestId", sent.RequestId);
                        w.WriteString("command", cmd);
                        w.WriteString("via", sent.Via);
                        w.WriteEndObject();
                    });
                }
            }
        }
        catch (InvalidOperationException ex)
        {
            // LECE can reject a send synchronously, e.g. chat at the login screen.
            _ctx?.Logger.Warn($"Command could not be queued: {ex.Message}");
            return """{"queued":false,"error":"send_failed"}""";
        }
        catch (JsonException) { }
        return """{"queued":false,"ok":false,"error":"missing_command"}""";
    }

    string BuildResultsJson()
    {
        List<ResultEntry> snap;
        lock (_dataGate) snap = [.. _results];
        return WriteJson(w =>
        {
            w.WriteStartObject();
            w.WriteBoolean("available", true);
            w.WriteNumber("count", snap.Count);
            w.WriteStartArray("results");
            foreach (ResultEntry r in snap)
            {
                w.WriteStartObject();
                w.WriteString("utc", r.Utc.ToString("O", Inv));
                w.WriteString("command", r.Command);
                w.WriteNumber("requestId", r.RequestId);
                if (r.Ok is bool ok) w.WriteBoolean("ok", ok);
                else w.WriteNull("ok");
                w.WriteString("status", r.Ok switch { true => "ok", false => "failed", null => "sent" });
                w.WriteNumber("elapsedMs", r.ElapsedMs);
                w.WriteStartArray("lines");
                foreach (string l in r.Lines) w.WriteStringValue(l);
                w.WriteEndArray();
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        });
    }

    static void KvRow(IOverlayDraw ui, string key, string value)
    {
        ui.TableNextRow();
        ui.TableNextColumn(); ui.TextDisabled(key);
        ui.TableNextColumn(); ui.Text(value);
    }

    static string WriteJson(Action<Utf8JsonWriter> write)
    {
        using var ms = new MemoryStream(256);
        using (var w = new Utf8JsonWriter(ms))
            write(w);
        return Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
    }
}
