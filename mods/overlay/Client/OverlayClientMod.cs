using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

/// <summary>
/// Dear ImGui + ImPlot in-game overlay shell and shared Mod-Tab Hub powered by LECE 1.6.0+.
/// Sidebar groups PLAY, MODS, DEBUG and RESEARCH (folded by default), pinned Log &amp; Settings footer,
/// collapsible Debug Results drawer, Ctrl+P command palette, Home snapshot capture, and delegated
/// loopback control-plane actions (zero listening sockets).
/// </summary>
public sealed partial class OverlayClientMod : IClientMod
{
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

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly string[] QuickCommands = ["/overlay", "/commands", "/lastpackets", "/reload"];
    const int MaxHistory = 100;
    const int MaxResults = 40;
    const int ChartCapacity = 240;

    /// <summary>Pages whose commands answer in the results drawer.</summary>
    static bool ShowsResults(string id) => id is "console" or "help" or "world" or "character" or "minimap";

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
    bool _showPalette;
    PendingFrameFlag _openPaletteNow;
    string _paletteFilter = "";
    PendingFrameFlag _focusPageFilterPending;
    bool _focusPageFilterNext;
    bool _showResultsDrawer = true;
    bool _windowSizedOnce;
    (float Width, float Height, float Scale) _windowFitsFor;
    int _fitWindowInFrames;
    (float X, float Y)? _moveWindowTo;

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
    OverlaySyncTick? _lastSync;
    int _lastServerGen;
    long _lastSyncAtMs;
    long _lastSyncReqMs;
    /// <summary>When the last unanswered sync request left, and how long the last answered one took.</summary>
    long _syncAskedAt;
    double _syncReplyMs = -1;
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
        context.TrackDisposable(ov.RegisterControlAction("pages", _ => BuildPagesJson()));
        context.TrackDisposable(ov.RegisterControlAction("actions", HandleActionsAction));
        context.TrackDisposable(ov.RegisterControlAction("cmd", HandleControlCmdAction));

        // Wire subscriptions on the "overlay" HostRuleset channel.
        // Any message shows that the server overlay still answers.
        void From<T>(string type, Action<T> handle) where T : class =>
            context.TrackDisposable(context.Net.On<T>(m => OnGameThread(() => { _link.Heard(); handle(m); }), type));
        From<OverlayHelloAck>(OverlayProtocol.HelloAckType, OnHelloAck);
        From<OverlayCmdList>(OverlayProtocol.CmdListType, OnCommandListChunk);
        From<OverlayCmdResp>(OverlayProtocol.CmdRespType, OnCommandResponse);
        From<OverlaySyncTick>(OverlayProtocol.SyncTickType, OnSyncTick);
        From<OverlayMinimapChunk>(OverlayProtocol.MinimapChunkType, OnMinimapChunk);
        From<OverlayWorldResp>(OverlayProtocol.WorldRespType, m => _worldSnapshot = m);
        From<OverlayActionAck>(OverlayProtocol.ActionAckType, OnActionAck);
        From<OverlayPacketResp>(OverlayProtocol.PacketRespType, OnPacketResp);
        From<OverlayActionResp>(OverlayProtocol.ActionRespType, OnActionTimes);

        _capture = new(context, _history);
        IGameLifecycle life = context.Game.Lifecycle;
        life.AreaEntered += OnAreaEntered;
        life.AreaLeft += OnAreaLeft;
        life.Disconnected += OnDisconnected;
        life.Frame += OnFrameTick;
        // Loaded again in the middle of an area: nothing will report entering it.
        if (context.Game.Screens.IsInGame) _link.AreaEntered();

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
            _capture?.Stop();
            _capture = null;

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

    void OnHelloAck(OverlayHelloAck m)
    {
        bool wasConnected = _link.State == LinkState.Connected;
        _link.Answered(m, Environment.TickCount64);
        // A new handshake can precede AreaLeft. Wait for its own sync data.
        _lastSync = null;
        _lastSyncAtMs = 0;
        // What an earlier permission allowed to be shown goes with it.
        if (!Check(Need.Packets).Ok) _packetSnap = null;
        _worldSnapshot = null;
        AddLinkEvent(wasConnected ? $"Handshake renewed with {m.ServerVersion}" : $"Handshake with {m.ServerVersion}",
            wasConnected ? $"已与 {m.ServerVersion} 重新握手" : $"已与 {m.ServerVersion} 握手", OverlayColors.Ok);
        AddToast(OverlayClientLang.IsZh() ? $"覆盖层已连接到 {m.ServerVersion}" : $"Overlay connected to {m.ServerVersion}",
            OverlayColors.Ok, replaceDuplicate: true);
        RequestWorldSnapshot();
        RequestMinimap();
        RequestPackets(reset: false);
    }

    /// <summary>Asks the server overlay for a new handshake. It does not reload any mod.</summary>
    void ReconnectBridge()
    {
        if (_ctx is not { } ctx || !ctx.Game.Screens.IsInGame)
        {
            AddToast(Check(Need.Server).Reason, OverlayColors.Warn, replaceDuplicate: true);
            return;
        }
        _link.Retry();
        AddLinkEvent("Reconnect requested", "已请求重新连接", OverlayColors.Accent);
        AddToast(OverlayClientLang.T("Requested server overlay handshake", "已请求服务器覆盖层握手"), OverlayColors.Accent,
            replaceDuplicate: true);
    }

    void OnAreaEntered(AreaEventArgs args)
    {
        // LECE reports leaving an area on the way out of the game world, but not on a jump straight to another area.
        if (_link.InArea) LeaveArea();
        _link.AreaEntered();
        AddLinkEvent($"Entered {args.AreaId}", $"进入 {args.AreaId}", OverlayColors.Text);
        _capture?.Break(OverlayClientLang.IsZh() ? $"进入 {args.AreaId}" : $"Entered {args.AreaId}");
        _minimapAreaHash = 0;
        _minimapAreaSeed = 0;
        _minimapChunks.Clear();
        _minimapChunkCount = 0;
        _minimapRequestedHash = 0;
        _minimapRequestedSeed = 0;
        _charInputsSeeded = false;
        if (_hello is null) return;
        RequestMinimap();
        RequestWorldSnapshot();
    }

    void OnAreaLeft(string areaId)
    {
        AddLinkEvent($"Left {areaId}", $"离开 {areaId}", OverlayColors.Muted);
        _capture?.Break(OverlayClientLang.IsZh() ? $"离开 {areaId}" : $"Left {areaId}");
        LeaveArea();
    }

    void LeaveArea()
    {
        _link.AreaLeft();
        if (_hello is null) ForgetServerData();
        _serverActions.NewArea(++_history.Area);
        _lastSync = null;
        _lastSyncAtMs = 0;
        // The question may have gone to the server of the old area, which will not answer it any more.
        _syncAskedAt = 0;
        _syncReplyMs = -1;
        ResetDrift();
        _minimapChunks.Clear();
        _minimapChunkCount = 0;
    }

    /// <summary>What a server sent under its permissions. It must not outlive the handshake that allowed it.</summary>
    void ForgetServerData()
    {
        _commands.Clear();
        _cmdChunks.Clear();
        _cmdExpectedChunkCount = 0;
        _cachedHelpCmdName = "";
        _worldSnapshot = null;
        _packetSnap = null;
        _packetSnapReceivedUtc = default;
    }

    void OnDisconnected(string? _)
    {
        AddLinkEvent("Disconnected from the area server", "已与区域服务器断开", OverlayColors.Bad);
        _capture?.Break(OverlayClientLang.T("Disconnected", "已断开连接"));
        LeaveArea();
        _link.Disconnected();
        ForgetServerData();
        _lastServerGen = 0;
        _minimapAreaHash = 0;
        _minimapAreaSeed = 0;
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
        bool visible = ctx.Game.Overlay.IsVisible;
        if (!_link.WantsHello(now, ctx.Game.Screens.IsInGame)) RequestSyncIfIdle(now, visible);
        else if (!TrySendHello()) _link.HelloNotSent();
        ReportLinkChanges();
        TickActions(ctx, now, visible);

        // Poll packet counters at 1 Hz only while the Packets page is visible.
        if (visible && _activePage == "packets" && Check(Need.Packets).Ok && now - _lastPacketReqMs > 1000)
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
            // No server data is a gap in the chart, not a zero.
            if (_lastSync is { } sync && now - _lastSyncAtMs < SyncStaleMs)
            {
                if (sync.TickMs > 0f) PushSample(_tickMsRing, ref _tickMsHead, ref _tickMsCount, sync.TickMs);
                if (Check(Need.Packets).Ok)
                    PushSample(_pktRateRing, ref _pktRateHead, ref _pktRateCount, sync.OutgoingPacketsPerSec);
            }
        }
    }

    const long SyncStaleMs = 2500;

    /// <summary>
    /// Asks for server data unless an older server overlay is sending it by itself. While hidden it asks now and then,
    /// so that the control port still notices a server that went silent.
    /// </summary>
    void RequestSyncIfIdle(long now, bool shown)
    {
        if (_ctx is not { } ctx || _hello is not { } hello || !ctx.Game.Screens.IsInGame) return;
        bool asksOnly = hello.OverlayVersion is not null;
        // Only pages that show live server values need them at the server's full rate.
        long every = !shown ? Math.Max(hello.SyncIntervalMs, 2000)
            : !asksOnly ? Math.Max(hello.SyncIntervalMs, 400)
            : _activePage is "status" or "player.overview" or "sync" or "timing" or "minimap"
                ? Math.Max(hello.SyncIntervalMs, 100)
            : Math.Max(hello.SyncIntervalMs, 1000);
        if (now - _lastSyncReqMs < every || !asksOnly && now - _lastSyncAtMs < Math.Max(hello.SyncIntervalMs * 2, 500))
            return;

        _lastSyncReqMs = now;
        if (!TrySend(new OverlaySyncReq(ctx.Game.Lifecycle.CurrentArea?.Hash16 ?? 0), OverlayProtocol.SyncReqType))
            return;
        _link.Polled();
        if (_syncAskedAt == 0) _syncAskedAt = Stopwatch.GetTimestamp();
    }

    bool TrySendHello() => _ctx is { } ctx
        && TrySend(new OverlayHelloReq(ctx.Manifest.Version, ctx.SdkVersion), OverlayProtocol.HelloReqType);

    /// <summary>
    /// LECE throws while there is no connection, and switches a mod off after a few errors it did not catch.
    /// </summary>
    bool TrySend<T>(T message, string type) where T : class
    {
        try
        {
            _ctx?.Net.Send(message, type);
            return _ctx is not null;
        }
        catch (Exception) { return false; }
    }

    void TellNotSent() => AddToast(T("Not sent. LECE could not reach the server.", "未发送。LECE 无法连接到服务器。"),
        OverlayColors.Bad, replaceDuplicate: true);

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
                AddLinkEvent("The server overlay was reloaded", "服务器覆盖层已重新加载", OverlayColors.Accent);
                _link.Refreshing(Environment.TickCount64);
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
        if (_syncAskedAt != 0) _syncReplyMs = Stopwatch.GetElapsedTime(_syncAskedAt).TotalMilliseconds;
        _syncAskedAt = 0;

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

    /// <summary>How a command left, or why it was refused. Both are empty when sending failed.</summary>
    readonly record struct SentCommand(int RequestId, string Via, string Refused = "");

    SentCommand? SendCommand(string raw)
    {
        if (_unloading || _ctx is not { } ctx) return null;
        string trimmed = raw.Trim();
        if (string.IsNullOrEmpty(trimmed)) return null;
        // Chat must not become a way around a server overlay that said no or has not answered yet.
        if (Check(Need.Commands) is { Ok: false } denied)
        {
            AddToast(denied.Reason, OverlayColors.Warn, replaceDuplicate: true);
            return new(0, "", denied.Reason);
        }

        if (_cmdHistory.Count == 0 || !string.Equals(_cmdHistory[^1], trimmed, StringComparison.Ordinal))
        {
            _cmdHistory.Add(trimmed);
            if (_cmdHistory.Count > MaxHistory) _cmdHistory.RemoveAt(0);
        }
        _cmdHistoryIndex = -1;

        int id = Interlocked.Increment(ref _nextReqId);
        if (_link.State != LinkState.NoServerHalf)
        {
            if (TrySend(new OverlayCmdReq(id, trimmed), OverlayProtocol.CmdReqType)) return new(id, "overlay_bridge");
            TellNotSent();
            return new(id, "");
        }

        string line = trimmed.StartsWith('/') ? trimmed : "/" + trimmed;
        try { ctx.Game.Chat.SendLine(line); }
        catch (Exception)
        {
            TellNotSent();
            return new(id, "");
        }
        lock (_dataGate)
        {
            _results.Insert(0, new ResultEntry(DateTime.UtcNow, id, line, null, 0,
                [OverlayClientLang.T("Sent as chat because this server has no overlay mod. The answer appears in chat.",
                    "此服务器没有覆盖层模组，已作为聊天发送。结果会显示在聊天中。")]));
            if (_results.Count > MaxResults) _results.RemoveRange(MaxResults, _results.Count - MaxResults);
            _resultsDirty = true;
        }
        return new(id, "chat_fallback");
    }

    static Need NeedOf(string worldAction) => worldAction switch
    {
        "tp" => Need.Teleport,
        "save_now" => Need.Gm,
        _ => Need.Travel,
    };

    void SendWorldAction(string action, int x = 0, int y = 0, string target = "", bool flagValue = true)
    {
        if (!Allowed(NeedOf(action))) return;
        int id = Interlocked.Increment(ref _nextReqId);
        if (!TrySend(new OverlayWorldAction(id, action, x, y, target, flagValue), OverlayProtocol.WorldActionType))
            TellNotSent();
    }

    void SendCharAction(string action, long value = 0)
    {
        if (!Allowed(Need.CharacterEdits)) return;
        int id = Interlocked.Increment(ref _nextReqId);
        if (!TrySend(new OverlayCharAction(id, action, value), OverlayProtocol.CharActionType)) TellNotSent();
    }

    void RequestWorldSnapshot()
    {
        if (_hello is null) return;
        _lastWorldReqMs = Environment.TickCount64;
        TrySend(new OverlayWorldReq(_areaSearch.Trim(), 120), OverlayProtocol.WorldReqType);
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
        float initW = Math.Min(maxW, 1180f * scale);
        float initH = Math.Min(maxH, 720f * scale);

        ui.SetNextWindowSizeConstraints(Math.Min(560f * scale, maxW), Math.Min(360f * scale, maxH), maxW, maxH);
        if (!_windowSizedOnce)
        {
            ui.SetNextWindowPos((dispW - initW) * 0.5f, (dispH - initH) * 0.5f, OverlayCond.FirstUseEver);
            ui.SetNextWindowSize(initW, initH, OverlayCond.FirstUseEver);
            _windowSizedOnce = true;
        }
        if (_moveWindowTo is { } to) ui.SetNextWindowPos(to.X, to.Y, OverlayCond.Always);
        _moveWindowTo = null;
        ui.SetNextWindowBgAlpha(_opaqueBackground ? 1.0f : 0.92f);

        OverlayUi.PushTheme(ui);
        bool open = true;
        ui.BeginWindow(OverlayClientLang.T("LocalExile Overlay###lece_overlay_main", "LocalExile 覆盖层###lece_overlay_main"), ref open, OverlayWindowFlags.NoCollapse);
        if (!open)
        {
            ctx.Game.Overlay.IsVisible = false;
        }
        // A window remembered from a larger screen would hang over the edge of this one.
        if (_windowFitsFor != (dispW, dispH, scale))
        {
            _windowFitsFor = (dispW, dispH, scale);
            _fitWindowInFrames = 10;
        }
        if (_fitWindowInFrames > 0)
        {
            // LECE answers with what it drew a frame or two ago, so ask until that is the new size.
            OverlayVec2 pos = ui.GetWindowPos(), size = ui.GetWindowSize();
            float x = Math.Clamp(pos.X, 0f, Math.Max(0f, dispW - size.X)),
                y = Math.Clamp(pos.Y, 0f, Math.Max(0f, dispH - size.Y));
            if (--_fitWindowInFrames == 0 && size.X > 0f && (x, y) != (pos.X, pos.Y)) _moveWindowTo = (x, y);
        }

        DrawTopStatusBar(ui, ctx, st);
        ui.Separator();

        const float Any = 100_000f;
        ui.SetNextWindowSizeConstraints(170f * scale, 0f, 320f * scale, Any);
        ui.BeginChild("##sidebar", 190f * scale, 0f, OverlayChildFlags.Borders | OverlayChildFlags.ResizeX);
        DrawSidebar(ui, ctx);
        ui.EndChild();

        ui.SameLine();
        ui.BeginGroup();
        if (ShowsResults(_activePage))
        {
            float room = ui.GetContentRegionAvail().Y;
            if (_showResultsDrawer && room > 240f * scale)
            {
                // ImGui remembers the dragged height; the limits keep the drawer reachable after the window shrinks.
                ui.SetNextWindowSizeConstraints(0f, 120f * scale, Any, room - 90f * scale);
                ui.BeginChild("##content_split", 0f, room - 170f * scale, OverlayChildFlags.ResizeY);
            }
            else ui.BeginChild("##content", 0f, -34f * scale, OverlayChildFlags.None);
            DrawActivePage(ui, ctx, st, cjkPushed);
            ui.EndChild();
            DrawResultsDrawer(ui);
        }
        else
        {
            ui.BeginChild("##content", 0f, 0f, OverlayChildFlags.None);
            DrawActivePage(ui, ctx, st, cjkPushed);
            ui.EndChild();
        }
        ui.EndGroup();

        ui.EndWindow();
        OverlayUi.PopTheme(ui);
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

        (string link, uint linkBg, uint linkColor) = _link.State switch
        {
            LinkState.Connected =>
                (OverlayClientLang.T("SERVER OK", "服务器正常"), OverlayColors.ChipOkBg, OverlayColors.Ok),
            LinkState.Waiting =>
                (OverlayClientLang.T("CONNECTING", "连接中"), OverlayColors.ChipWarnBg, OverlayColors.Warn),
            LinkState.NotResponding =>
                (OverlayClientLang.T("SERVER SILENT", "服务器无响应"), OverlayColors.ChipBadBg, OverlayColors.Bad),
            LinkState.NoServerHalf =>
                (OverlayClientLang.T("CLIENT ONLY", "仅客户端"), OverlayColors.ChipWarnBg, OverlayColors.Warn),
            _ => (OverlayClientLang.T("NOT IN GAME", "未进入游戏"), OverlayColors.ChipBg, OverlayColors.Muted),
        };
        ui.BadgeChip(link, linkBg, linkColor);
        ui.SameLine();

        if (_link.State is LinkState.Connected or LinkState.NotResponding)
        {
            long syncAge = _lastSync is not null ? Environment.TickCount64 - _lastSyncAtMs : -1;
            if (syncAge < 0)
                ui.BadgeChip(OverlayClientLang.T("NO DATA YET", "暂无数据"), OverlayColors.ChipBg, OverlayColors.Muted);
            else if (syncAge < SyncStaleMs)
                ui.BadgeChip(OverlayClientLang.T("SYNC OK", "同步正常"), OverlayColors.ChipOkBg, OverlayColors.Ok);
            else
                ui.BadgeChip(zh ? $"同步过期（{syncAge / 1000} 秒）" : $"SYNC STALE ({syncAge / 1000} s)",
                    OverlayColors.ChipWarnBg, OverlayColors.Warn);
            ui.SameLine();
        }

        if (ctx.Game.Overlay.ControlPort > 0)
        {
            ui.BadgeChip(zh ? $"控制端口：{ctx.Game.Overlay.ControlPort}" : $"CTL :{ctx.Game.Overlay.ControlPort}", OverlayColors.ChipBg, OverlayColors.Accent);
            ui.SameLine();
        }

        // Chips are taller than plain text and small buttons, so those start a little lower.
        ui.BeginGroup();
        ui.PushStyleVar(OverlayStyleVar.ItemSpacing, 8f * st.EffectiveScale, 2f * st.EffectiveScale);
        ui.Dummy(0f, 0f);
        ui.PopStyleVar();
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
        ui.SameLine();
        // Last, so that a narrow window cuts this off and not the buttons.
        string areaText = _lastSync?.AreaId ?? ctx.Game.Lifecycle.CurrentAreaId
            ?? OverlayClientLang.T("pre-game", "游戏前");
        ui.TextDisabled(zh
            ? $"{areaText}  |  {st.Fps:0.0} FPS（{st.FrameMs:0.0} ms）  |  缩放 {st.EffectiveScale:0.00}x"
            : $"{areaText}  |  {st.Fps:0.0} FPS ({st.FrameMs:0.0} ms)  |  scale {st.EffectiveScale:0.00}x");
        ui.EndGroup();
    }

    // ───────────────────────── PLAY Pages ─────────────────────────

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

        Access teleport = Check(Need.Teleport);
        ui.TextWrapped((zh ? $"快照：{entities.Count} 个实体（最多 300）。" : $"Snapshot: {entities.Count} entities (max 300). ")
            + (teleport.Ok ? T("Click TP to teleport.", "点击“传送”直接传送。")
                : T("No teleport: ", "无法传送：") + teleport.Reason), OverlayColors.Muted);
        ui.BeginTable("ent_tbl", 6, OverlayTableFlags.DataTable, 0f, 0f);
        ui.TableSetupScrollFreeze(0, 1);
        ui.TableSetupColumn("ID", OverlayTableColumnFlags.WidthFixed, 76f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Kind##ent_kind", "类型##ent_kind"), OverlayTableColumnFlags.WidthFixed, 105f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Grid##ent_grid", "网格##ent_grid"), OverlayTableColumnFlags.WidthFixed, 86f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("HP##ent_hp", "生命##ent_hp"), OverlayTableColumnFlags.WidthFixed, 96f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Metadata Path##ent_path", "元数据路径##ent_path"), OverlayTableColumnFlags.WidthStretch, 1f);
        ui.TableSetupColumn("##act", OverlayTableColumnFlags.WidthFixed, 44f * ui.Scale);
        ui.TableHeadersRow();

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
            if (teleport.Ok && ui.SmallButton(zh ? "传送" : "TP"))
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
        if (_link.State == LinkState.NoServerHalf)
            ui.TextColored(OverlayColors.Warn, OverlayClientLang.T("This server has no overlay mod. Commands are sent "
                + "as chat and answered in chat.", "此服务器没有覆盖层模组。命令会作为聊天发送，结果显示在聊天中。"));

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
            if (OverlayUi.Button(ui, QuickCommands[i], CheckCommand(QuickCommands[i][1..]), small: true))
                SendCommand(QuickCommands[i]);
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
            ui.TextDisabled(OverlayClientLang.T("Waiting for the server's command list.", "正在等待服务器的命令列表。"));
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
                OpenPage("console");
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
        Access travel = Check(Need.Travel);
        Access teleport = Check(Need.Teleport);
        if (!teleport.Ok) ui.TextColored(OverlayColors.Warn, teleport.Reason);
        if (!travel.Ok && travel.Reason != teleport.Reason) ui.TextColored(OverlayColors.Warn, travel.Reason);

        ui.BeginDisabled(!teleport.Ok);
        ui.SetNextItemWidth(100f * ui.Scale);
        ui.InputInt("X##tpx", ref _tpX, 10);
        ui.SameLine();
        ui.SetNextItemWidth(100f * ui.Scale);
        ui.InputInt("Y##tpy", ref _tpY, 10);
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Teleport Here", "传送到此"))) SendWorldAction("tp", _tpX, _tpY);
        ui.EndDisabled();

        ui.SameLine();
        if (OverlayUi.Button(ui, OverlayClientLang.T("Use Spawn", "使用出生点"),
            _minimapGridW > 0 ? Access.Yes : new(false, T("The area map has not arrived yet.", "区域地图尚未到达。"))))
        {
            _tpX = _minimapSpawnX;
            _tpY = _minimapSpawnY;
        }
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Refresh World", "刷新世界"))) RequestWorldSnapshot();
        ui.SameLine();
        if (OverlayUi.Button(ui, OverlayClientLang.T("Save Now", "立即保存"), Check(Need.Gm))) SendWorldAction("save_now");

        ui.Spacing();
        ui.BeginDisabled(!travel.Ok);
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
                ui.BeginDisabled(!travel.Ok);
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
        if (_lastSync is { } s)
        {
            ui.Text(zh
                ? $"{s.CharacterName}  |  等级 {s.Level}  |  经验 {s.Experience:N0}  |  金币 {s.Gold:N0}  |  天赋点 {s.PassiveCount}  |  天赋重置点 {s.RefundPoints}"
                : $"{s.CharacterName}  |  Level {s.Level}  |  XP {s.Experience:N0}  |  Gold {s.Gold:N0}  |  Passives {s.PassiveCount}  |  Refunds {s.RefundPoints}");
            ui.Separator();
        }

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
        if (OverlayUi.Button(ui, OverlayClientLang.T("Save Character Now", "立即保存角色"), Check(Need.Gm)))
            SendWorldAction("save_now");
    }

    void DrawResultsDrawer(IOverlayDraw ui)
    {
        if (!_showResultsDrawer) ui.Separator();
        int count;
        lock (_dataGate) count = _results.Count;
        bool zh = OverlayClientLang.IsZh();
        string toggleMark = _showResultsDrawer ? "[-]" : "[+]";
        string toggleLabel = zh ? $"结果（{count}） {toggleMark}###results_toggle" : $"Results ({count}) {toggleMark}###results_toggle";
        if (ui.SmallButton(toggleLabel))
        {
            _showResultsDrawer = !_showResultsDrawer;
            SaveClientSettings();
        }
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

        ui.BeginChild("##results_body", 0f, 0f, OverlayChildFlags.Borders);
        if (snap.Length == 0)
        {
            ui.TextDisabled(OverlayClientLang.T("Command and action output will appear here.", "命令与操作输出会显示在这里。"));
        }
        else
        {
            foreach (ResultEntry r in snap)
            {
                uint c = r.Ok switch { true => OverlayColors.Ok, false => OverlayColors.Bad, null => OverlayColors.Muted };
                ui.TextColored(c,
                    $"[{r.Utc.ToLocalTime():HH:mm:ss}] {r.Command}" + (r.Ok is null ? "" : $" ({r.ElapsedMs:0.0} ms)"));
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
        ui.BulletText(OverlayClientLang.T("Ctrl+F - Focus the page's filter, or the page list where it has none",
            "Ctrl+F - 聚焦当前页面的筛选框；没有时聚焦页面列表"));
        ui.BulletText(OverlayClientLang.T("Ctrl+PageUp / Ctrl+PageDown - Previous / next subtab, or sidebar page when "
            + "there are no subtabs", "Ctrl+PageUp / Ctrl+PageDown - 上一个 / 下一个子标签页；没有子标签页时切换侧栏页面"));

        ui.Spacing();
        ui.SeparatorText(OverlayClientLang.T("Server Permissions (from settings.json)", "服务器权限（来自 settings.json）"));
        if (_hello is { } h)
        {
            ui.BulletText($"allowGmActions: {h.AllowGmActions}");
            ui.BulletText($"allowWorldTravel: {h.AllowWorldTravel}");
            ui.BulletText($"allowCharacterEdits: {h.AllowCharacterEdits}");
            ui.BulletText($"allowMinimapTeleport: {h.AllowMinimapTeleport}");
            ui.BulletText($"allowPacketCounters: {h.AllowPacketCounters}");
            ui.BulletText(h.OverlayVersion is null
                ? OverlayClientLang.T("allowActionTiming: not reported (server overlay older than 1.2.0)",
                    "allowActionTiming：未报告（服务器覆盖层早于 1.2.0）")
                : $"allowActionTiming: {h.AllowActionTiming}");
            ui.BulletText($"syncIntervalMs: {h.SyncIntervalMs} ms");
            ui.BulletText(zh
                ? $"accountAllowed: {h.AccountAllowed}（{(h.AccountName.Length > 0 ? h.AccountName : "任意")}）"
                : $"accountAllowed: {h.AccountAllowed} ({(h.AccountName.Length > 0 ? h.AccountName : "any")})");
        }
        else
        {
            ui.TextDisabled(Check(Need.Server).Reason);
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
        long syncAgeMs = Environment.TickCount64 - _lastSyncAtMs;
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
                    sb.AppendLine($"serverArea={sync.AreaId} hash=0x{sync.AreaHash:x4} seed={sync.AreaSeed} "
                        + $"pos=({sync.GridX},{sync.GridY}) ageMs={syncAgeMs} lvl={sync.Level} gold={sync.Gold}");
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
            bool Flag(string name, bool now) => r.TryGetProperty(name, out var v)
                && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : now;
            ushort Key(string name, ushort now) => r.TryGetProperty(name, out var v)
                && v.ValueKind == JsonValueKind.Number && v.TryGetUInt16(out ushort key) ? key : now;
            _autoScale = Flag("autoScale", _autoScale);
            if (r.TryGetProperty("manualScale", out var ms) && ms.ValueKind == JsonValueKind.Number
                && ms.TryGetSingle(out float f)) _manualScale = Math.Clamp(f, 0.5f, 4.0f);
            _opaqueBackground = Flag("opaqueBackground", _opaqueBackground);
            _showHudStripWhenHidden = Flag("showHudStripWhenHidden", _showHudStripWhenHidden);
            _hkPrevStep = Key("hkPrevStep", _hkPrevStep);
            _hkNextStep = Key("hkNextStep", _hkNextStep);
            _hkMarkPass = Key("hkMarkPass", _hkMarkPass);
            _hkMarkFail = Key("hkMarkFail", _hkMarkFail);

            // Since 1.2.0. Files from older versions lack these and keep the defaults.
            _showResultsDrawer = Flag("showResults", _showResultsDrawer);
            _recordInBackground = Flag("recordActionsInBackground", _recordInBackground);
            if (r.TryGetProperty("subtabs", out var subtabs) && subtabs.ValueKind == JsonValueKind.Object)
                foreach (JsonProperty p in subtabs.EnumerateObject())
                    if (p.Value.ValueKind == JsonValueKind.String) _lastChild[p.Name] = p.Value.GetString()!;
            if (r.TryGetProperty("openGroups", out var groups) && groups.ValueKind == JsonValueKind.Array)
            {
                var open = groups.EnumerateArray().Where(g => g.ValueKind == JsonValueKind.String)
                    .Select(g => g.GetString()).ToHashSet();
                foreach (NavGroup g in _navGroups) g.Open = open.Contains(g.Id);
            }
            if (r.TryGetProperty("page", out var page) && page.ValueKind == JsonValueKind.String)
                _activePage = PageNav.Resolve(BuiltinPages, page.GetString()!, _lastChild) ?? _activePage;
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"Failed to load overlay settings '{_settingsPath}': {ex.Message}");
            _settingsUnread = true;
        }
    }

    bool _settingsUnread;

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
                w.WriteBoolean("showResults", _showResultsDrawer);
                w.WriteBoolean("recordActionsInBackground", _recordInBackground);
                w.WriteString("page", _activePage);
                w.WriteStartObject("subtabs");
                foreach (var (parent, child) in _lastChild) w.WriteString(parent, child);
                w.WriteEndObject();
                w.WriteStartArray("openGroups");
                foreach (NavGroup g in _navGroups) if (g.Open) w.WriteStringValue(g.Id);
                w.WriteEndArray();
                w.WriteEndObject();
            });
            // Opening another page saves the settings too, so keep a copy of the file that could not be read.
            if (_settingsUnread && File.Exists(_settingsPath))
                File.Copy(_settingsPath, _settingsPath + ".bad", overwrite: true);
            _settingsUnread = false;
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
            if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("page", out var p)
                && p.ValueKind == JsonValueKind.String)
            {
                string page = (p.GetString() ?? "").Trim();
                if (page.Length > 0)
                {
                    // LECE dispatches control actions on the game thread.
                    if (!OpenPage(page)) return """{"ok":false,"error":"unknown_page"}""";
                    Access access = CheckPage(_activePage);
                    return WriteJson(w =>
                    {
                        w.WriteStartObject();
                        w.WriteBoolean("ok", true);
                        w.WriteString("page", page);
                        w.WriteString("active", _activePage);
                        w.WriteBoolean("available", access.Ok);
                        if (!access.Ok) w.WriteString("reason", access.Reason);
                        w.WriteEndObject();
                    });
                }
            }
        }
        catch (JsonException) { }
        return """{"ok":false,"error":"missing_page"}""";
    }

    string BuildPagesJson() => WriteJson(w =>
    {
        void Page(string id, string label, string group, Access access)
        {
            w.WriteStartObject();
            w.WriteString("id", id);
            w.WriteString("label", label);
            w.WriteString("group", group);
            w.WriteBoolean("available", access.Ok);
            if (!access.Ok) w.WriteString("reason", access.Reason);
            w.WriteEndObject();
        }
        w.WriteStartObject();
        w.WriteString("active", _activePage);
        w.WriteString("connection", _link.State.ToString());
        w.WriteStartArray("pages");
        foreach (PageDef p in BuiltinPages)
            if (!HasChildren(p.Id)) Page(p.Id, p.Label, p.Group, Check(p.Need));
        if (_ctx is { } ctx)
            foreach (OverlayRegisteredTab t in ctx.Game.Overlay.RegisteredTabs)
                Page(PageNav.ModPrefix + t.Descriptor.Id, t.Descriptor.Label, "MODS", Access.Yes);
        w.WriteEndArray();
        w.WriteEndObject();
    });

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
                    if (sent.Refused.Length > 0)
                        return WriteJson(w =>
                        {
                            w.WriteStartObject();
                            w.WriteBoolean("queued", false);
                            w.WriteString("error", "not_allowed");
                            w.WriteString("reason", sent.Refused);
                            w.WriteEndObject();
                        });
                    // LECE can reject a send at once, for example without a connection.
                    if (sent.Via.Length == 0)
                        return """{"queued":false,"error":"send_failed"}""";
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

    static string WriteJson(Action<Utf8JsonWriter> write)
    {
        using var ms = new MemoryStream(256);
        using (var w = new Utf8JsonWriter(ms))
            write(w);
        return Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
    }
}
