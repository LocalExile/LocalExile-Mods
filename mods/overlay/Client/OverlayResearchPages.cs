using System.IO.Compression;
using System.Text;
using System.Text.Json;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

public sealed partial class OverlayClientMod
{
    // ── Minimap state ──
    OverlayTextureHandle _minimapTex;
    ushort _minimapAreaHash;
    uint _minimapAreaSeed;
    ushort _minimapRequestedHash;
    uint _minimapRequestedSeed;
    long _minimapAskedMs;
    ushort _minimapChunkHash;
    uint _minimapChunkSeed;
    int _minimapChunkCount;
    string _minimapAreaId = "";
    int _minimapGridW;
    int _minimapGridH;
    int _minimapSpawnX;
    int _minimapSpawnY;
    bool _minimapServerGenerated;
    readonly Dictionary<int, string> _minimapChunks = [];
    IReadOnlyList<OverlayMinimapMarker> _minimapMarkers = [];
    float _mapZoom = 1.6f;
    float _mapPanX;
    float _mapPanY;
    float _lastCanvasW = 600f;
    float _lastCanvasH = 360f;
    bool _mapFollowPlayer = true;
    bool _mapShowGrid = true;

    // ── Sync & Timing ring buffers ──
    readonly float[] _driftRing = new float[ChartCapacity];
    int _driftHead;
    int _driftCount;
    float _lastDriftCells;
    float _maxDriftCells;
    (int ClientX, int ClientY, int ServerX, int ServerY)? _lastPositions;
    long _stableSinceMs;
    bool _stationary;

    readonly float[] _frameMsRing = new float[ChartCapacity];
    int _frameMsHead;
    int _frameMsCount;
    readonly float[] _workMsRing = new float[ChartCapacity];
    int _workMsHead;
    int _workMsCount;
    readonly float[] _pktRateRing = new float[ChartCapacity];
    int _pktRateHead;
    int _pktRateCount;
    long _lastTimingSampleMs;
    readonly float[] _plotScratch = new float[ChartCapacity];

    // ── Packet counters & notes ──
    OverlayPacketResp? _packetSnap;
    DateTime _packetSnapReceivedUtc;
    long _lastPacketReqMs;
    string _packetFilter = "";
    string _packetHideCsv = "";
    string _packetHideCsvCached = "";
    HashSet<ushort>? _packetHideSet;
    ushort _editingOpcode;
    string _editingNote = "";
    PendingFrameFlag _editingNoteForce;
    readonly Dictionary<ushort, string> _packetNotes = [];

    // ── Capture checklist ──
    sealed class ChecklistStep(string id, string title, string hint)
    {
        public string Id { get; } = id;
        public string Title { get; } = title;
        public string Hint { get; } = hint;
        public string Status { get; set; } = "pending"; // pending | pass | fail | skip
        public string Note { get; set; } = "";
    }

    sealed class ChecklistDoc(string id, string name, List<ChecklistStep> steps)
    {
        public string Id { get; } = id;
        public string Name { get; } = name;
        public List<ChecklistStep> Steps { get; } = steps;
    }

    readonly List<ChecklistDoc> _checklists = [];
    string[] _checklistNames = [];
    string? _checklistDir;
    bool _checklistsZh;
    bool _checklistsLoaded;
    bool _checklistReloadRequested;
    int _selectedChecklistIdx;
    ChecklistDoc? _activeChecklist;
    int _activeStepIdx;
    string _stepNoteInput = "";
    PendingFrameFlag _stepNoteForce;
    int _capturingHotkeySlot; // 0=none, 1=prev, 2=next, 3=pass, 4=fail

    // Cached HUD strip strings (zero per-frame allocs while hidden)
    ChecklistDoc? _hudCachedDoc;
    int _hudCachedStep = -1;
    ushort _hudCachedPass;
    ushort _hudCachedFail;
    ushort _hudCachedPrev;
    ushort _hudCachedNext;
    string _hudTitleLine = "";
    string _hudHintLine = "";
    bool _hudCachedZh;

    // ───────────────────────── Minimap ─────────────────────────

    /// <summary>
    /// A right-click on the map teleports, so that of another area must not be used. The next server can answer before
    /// LECE reports its area.
    /// </summary>
    bool MapIsHere => _minimapGridW > 0 && _minimapGridH > 0 && _lastSync is { } sync
        && (sync.AreaHash, sync.AreaSeed) == (_minimapAreaHash, _minimapAreaSeed);

    void RequestMinimap()
    {
        ushort hash = _lastSync?.AreaHash ?? 0;
        if (!Check(Need.Server).Ok || !TrySend(new OverlayMinimapReq(hash), OverlayProtocol.MinimapReqType)) return;
        (_minimapRequestedHash, _minimapRequestedSeed, _minimapAskedMs) =
            (hash, _lastSync?.AreaSeed ?? 0, Environment.TickCount64);
    }

    void OnMinimapChunk(OverlayMinimapChunk chunk)
    {
        if (chunk.ChunkCount <= 0 || chunk.ChunkCount > 128 || chunk.ChunkIndex < 0 || chunk.ChunkIndex >= chunk.ChunkCount)
            return;
        if (chunk.ChunkIndex == 0)
        {
            _minimapChunks.Clear();
            _minimapChunkHash = chunk.AreaHash;
            _minimapChunkSeed = chunk.AreaSeed;
            _minimapChunkCount = chunk.ChunkCount;
            _minimapMarkers = chunk.Markers;
        }
        else if (_minimapChunkCount == 0
            || chunk.AreaHash != _minimapChunkHash
            || chunk.AreaSeed != _minimapChunkSeed
            || chunk.ChunkCount != _minimapChunkCount)
        {
            return;
        }
        _minimapChunks[chunk.ChunkIndex] = chunk.DataBase64;
        if (_minimapChunks.Count < _minimapChunkCount) return;

        var sb = new StringBuilder();
        for (int i = 0; i < _minimapChunkCount; i++)
        {
            if (_minimapChunks.TryGetValue(i, out string? part))
                sb.Append(part);
        }
        _minimapChunks.Clear();
        _minimapChunkCount = 0;

        if (chunk.HasWalkable && (chunk.GridW is <= 0 or > 2048 || chunk.GridH is <= 0 or > 2048))
        {
            _ctx?.Logger.Warn($"Rejected invalid minimap grid dimensions {chunk.GridW}x{chunk.GridH}.");
            return;
        }

        _minimapAreaHash = chunk.AreaHash;
        _minimapAreaSeed = chunk.AreaSeed;
        _minimapAreaId = chunk.AreaId;
        _minimapGridW = Math.Clamp(chunk.GridW, 0, 2048);
        _minimapGridH = Math.Clamp(chunk.GridH, 0, 2048);
        _minimapSpawnX = chunk.SpawnX;
        _minimapSpawnY = chunk.SpawnY;
        _minimapServerGenerated = chunk.ServerGenerated;

        if (_ctx is not { } ctx) return;
        if (!chunk.HasWalkable || _minimapGridW <= 0 || _minimapGridH <= 0 || sb.Length == 0)
        {
            ReleaseMinimapTexture(ctx.Game.Overlay);
            return;
        }

        try
        {
            byte[] compressed = Convert.FromBase64String(sb.ToString());
            int bitBytes = (chunk.GridW * chunk.GridH + 7) / 8;
            byte[] bits = new byte[bitBytes];
            using (var ms = new MemoryStream(compressed))
            using (var ds = new DeflateStream(ms, CompressionMode.Decompress))
            {
                int readTotal = 0;
                while (readTotal < bitBytes)
                {
                    int n = ds.Read(bits, readTotal, bitBytes - readTotal);
                    if (n <= 0) break;
                    readTotal += n;
                }
            }

            // Flip Y when uploading so PoE north (+Y) draws toward the top of the canvas.
            int w = chunk.GridW;
            int h = chunk.GridH;
            byte[] rgba = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            {
                int dstRow = (h - 1 - y) * w * 4;
                int rowBit = y * w;
                for (int x = 0; x < w; x++)
                {
                    int bi = rowBit + x;
                    bool walk = (bits[bi >> 3] & (1 << (bi & 7))) != 0;
                    int o = dstRow + (x * 4);
                    if (walk)
                    {
                        rgba[o] = 58;
                        rgba[o + 1] = 88;
                        rgba[o + 2] = 114;
                        rgba[o + 3] = 255;
                    }
                    else
                    {
                        rgba[o] = 18;
                        rgba[o + 1] = 21;
                        rgba[o + 2] = 27;
                        rgba[o + 3] = 255;
                    }
                }
            }

            _minimapTex = ctx.Game.Overlay.CreateOrUpdateTexture((uint)w, (uint)h, rgba, _minimapTex);
        }
        catch (Exception ex)
        {
            AddToast(OverlayClientLang.IsZh() ? $"小地图解码错误：{ex.Message}" : $"Minimap decode error: {ex.Message}", OverlayColors.Bad);
        }
    }

    void ReleaseMinimapTexture(IOverlayService ov)
    {
        if (_minimapTex.IsValid)
        {
            ov.DestroyTexture(_minimapTex);
            _minimapTex = default;
        }
    }

    void DrawMinimapPage(IOverlayDraw ui, IClientContext ctx)
    {
        bool zh = OverlayClientLang.IsZh();
        WorldEntitySnapshot? local = ctx.Game.World.GetLocalPlayer();
        float focusX = _lastSync?.GridX ?? local?.GridX ?? _minimapSpawnX;
        float focusY = _lastSync?.GridY ?? local?.GridY ?? _minimapSpawnY;
        void SeedPanFromFocus()
        {
            if (_minimapGridW > 0 && _minimapGridH > 0)
            {
                _mapPanX = ((_minimapGridW * 0.5f) - (focusX + 0.5f)) * _mapZoom;
                _mapPanY = ((_minimapGridH * 0.5f) - (_minimapGridH - 0.5f - focusY)) * _mapZoom;
            }
        }

        bool prevFollow = _mapFollowPlayer;
        ui.Checkbox(OverlayClientLang.T("Follow player##map_follow", "跟随玩家##map_follow"), ref _mapFollowPlayer);
        if (prevFollow && !_mapFollowPlayer)
            SeedPanFromFocus();
        ui.SameLine();
        ui.Checkbox(OverlayClientLang.T("23-cell tile grid##map_grid", "23 格图块网格##map_grid"), ref _mapShowGrid);
        ui.SameLine();
        ui.SetNextItemWidth(130f * ui.Scale);
        float prevZoom = _mapZoom;
        ui.SliderFloat(OverlayClientLang.T("Zoom##map_zoom", "缩放##map_zoom"), ref _mapZoom, 0.4f, 8.0f, "%.1fx");
        if (MathF.Abs(_mapZoom - prevZoom) > 0.0001f && prevZoom > 0.0001f)
        {
            float ratio = _mapZoom / prevZoom;
            _mapPanX *= ratio;
            _mapPanY *= ratio;
        }
        ui.SameLine();
        if (ui.SmallButton(OverlayClientLang.T("Reload Grid", "重新加载网格"))) RequestMinimap();
        ui.SameLine();
        if (ui.SmallButton(OverlayClientLang.T("Center", "居中")))
        {
            _mapPanX = 0f;
            _mapPanY = 0f;
            _mapFollowPlayer = true;
        }

        Access teleport = Check(Need.Teleport);
        string rightClick = teleport.Ok ? T("right-click to teleport", "右键传送")
            : T("no teleport: ", "无法传送：") + teleport.Reason;
        string source = _minimapServerGenerated ? T("server-gen", "服务器生成") : T("layout", "布局");
        string meta = MapIsHere
            ? (zh
                ? $"{_minimapAreaId}（{_minimapGridW}x{_minimapGridH}，{source}）— 拖动平移，滚轮缩放，{rightClick}"
                : $"{_minimapAreaId} ({_minimapGridW}x{_minimapGridH}, {source}) - drag to pan, wheel to zoom, "
                    + rightClick)
            : OverlayClientLang.T("No walkable grid loaded for current area.", "当前区域未加载可行走网格。");
        ui.TextWrapped(meta, OverlayColors.Muted);

        OverlayCanvasInput canvas = ui.BeginCanvas("lece_minimap_canvas", -1f, -1f, OverlayColors.CanvasBg);
        if (canvas.Width > 0f) _lastCanvasW = canvas.Width;
        if (canvas.Height > 0f) _lastCanvasH = canvas.Height;
        float cw = _lastCanvasW;
        float ch = _lastCanvasH;

        if (canvas.IsHovered && canvas.Wheel != 0f)
        {
            float oldZ = _mapZoom;
            _mapZoom = Math.Clamp(_mapZoom * MathF.Pow(1.15f, canvas.Wheel), 0.4f, 8.0f);
            float ratio = _mapZoom / oldZ;
            _mapPanX *= ratio;
            _mapPanY *= ratio;
        }

        if (canvas.IsDragging && (canvas.DragDeltaX != 0f || canvas.DragDeltaY != 0f))
        {
            if (_mapFollowPlayer)
            {
                SeedPanFromFocus();
                _mapFollowPlayer = false;
            }
            _mapPanX += canvas.DragDeltaX;
            _mapPanY += canvas.DragDeltaY;
        }

        if (MapIsHere)
        {
            float baseX = _mapFollowPlayer ? (cw * 0.5f) - ((focusX + 0.5f) * _mapZoom) : (cw * 0.5f) - (_minimapGridW * 0.5f * _mapZoom) + _mapPanX;
            float baseY = _mapFollowPlayer ? (ch * 0.5f) - ((_minimapGridH - 0.5f - focusY) * _mapZoom) : (ch * 0.5f) - (_minimapGridH * 0.5f * _mapZoom) + _mapPanY;

            float x0 = baseX;
            float y0 = baseY;
            float x1 = x0 + (_minimapGridW * _mapZoom);
            float y1 = y0 + (_minimapGridH * _mapZoom);

            if (_minimapTex.IsValid)
                ui.CanvasImage(_minimapTex, x0, y0, x1, y1);
            else
                ui.CanvasRect(x0, y0, x1, y1, OverlayColors.Muted, filled: false, thickness: 1f);

            if (_mapShowGrid && _mapZoom >= 0.8f)
            {
                uint gridCol = OverlayColors.Rgba(255, 255, 255, 28);
                for (int gx = 0; gx <= _minimapGridW; gx += 23)
                {
                    float px = x0 + (gx * _mapZoom);
                    ui.CanvasLine(px, y0, px, y1, gridCol, 1f);
                }
                for (int gy = 0; gy <= _minimapGridH; gy += 23)
                {
                    float py = y0 + ((_minimapGridH - gy) * _mapZoom);
                    ui.CanvasLine(x0, py, x1, py, gridCol, 1f);
                }
            }

            foreach (OverlayMinimapMarker m in _minimapMarkers)
            {
                float mx = x0 + ((m.X + 0.5f) * _mapZoom);
                float my = y0 + ((_minimapGridH - 0.5f - m.Y) * _mapZoom);
                uint col = m.Kind switch
                {
                    "waypoint" => OverlayColors.Accent,
                    "transition" => OverlayColors.Gold,
                    _ => OverlayColors.Muted,
                };
                ui.CanvasCircle(mx, my, m.Kind == "spawn" ? 3.5f : 5f, col, filled: true);
                if (_mapZoom >= 1.2f)
                    ui.CanvasText(mx + 6f, my - 6f, col, m.Label);
            }

            // Server authoritative position (green dot)
            if (_lastSync is { } sy)
            {
                float sx = x0 + ((sy.GridX + 0.5f) * _mapZoom);
                float syPx = y0 + ((_minimapGridH - 0.5f - sy.GridY) * _mapZoom);
                ui.CanvasCircle(sx, syPx, 5f, OverlayColors.Ok, filled: true);
            }

            // Client local player position (yellow triangle)
            if (local is not null)
            {
                float cx = x0 + ((local.GridX + 0.5f) * _mapZoom);
                float cy = y0 + ((_minimapGridH - 0.5f - local.GridY) * _mapZoom);
                ui.CanvasTriangle(cx, cy - 6f, cx - 5f, cy + 5f, cx + 5f, cy + 5f, OverlayColors.Warn, filled: true);
            }

            if (canvas.IsHovered)
            {
                int hoverGx = (int)MathF.Floor((canvas.MouseX - x0) / _mapZoom);
                int hoverGy = _minimapGridH - 1 - (int)MathF.Floor((canvas.MouseY - y0) / _mapZoom);
                if (hoverGx >= 0 && hoverGx < _minimapGridW && hoverGy >= 0 && hoverGy < _minimapGridH)
                {
                    ui.CanvasText(8f, 8f, OverlayColors.Text, zh ? $"光标：（{hoverGx}, {hoverGy}）" : $"Cursor: ({hoverGx}, {hoverGy})");
                    if (canvas.RightClicked && teleport.Ok)
                    {
                        _tpX = hoverGx;
                        _tpY = hoverGy;
                        SendWorldAction("tp", hoverGx, hoverGy);
                    }
                }
            }
        }
        else
        {
            ui.CanvasText(16f, 16f, OverlayColors.Muted, OverlayClientLang.T("Waiting for server area layout...", "正在等待服务器区域布局…"));
        }
        ui.EndCanvas();
    }

    // ───────────────────────── RESEARCH: Sync & Timing ─────────────────────────

    void ResetDrift()
    {
        _lastPositions = null;
        _stationary = false;
        _lastDriftCells = _maxDriftCells = 0;
        _driftCount = _driftHead = 0;
    }

    void SampleDrift(OverlaySyncTick tick, WorldEntitySnapshot? local)
    {
        // The client snapshot is newer than the server tick. Let both positions settle before comparing.
        _stationary = false;
        if (local is null)
        {
            _lastPositions = null;
            return;
        }

        var positions = (local.GridX, local.GridY, tick.GridX, tick.GridY);
        if (_lastPositions != positions || tick.ServerTimeMs < _stableSinceMs)
        {
            _lastPositions = positions;
            _stableSinceMs = tick.ServerTimeMs;
            return;
        }
        if (tick.ServerTimeMs - _stableSinceMs < 200) return;

        _stationary = true;
        float dx = local.GridX - tick.GridX;
        float dy = local.GridY - tick.GridY;
        _lastDriftCells = MathF.Sqrt(dx * dx + dy * dy);
        _maxDriftCells = Math.Max(_maxDriftCells, _lastDriftCells);
        PushSample(_driftRing, ref _driftHead, ref _driftCount, _lastDriftCells);
    }

    void DrawSyncPage(IOverlayDraw ui, IClientContext ctx)
    {
        bool zh = OverlayClientLang.IsZh();
        WorldEntitySnapshot? local = ctx.Game.World.GetLocalPlayer();
        ui.SeparatorText(OverlayClientLang.T("Client vs Server Position Drift", "客户端与服务器位置漂移"));
        ui.Text(zh
            ? $"最近静止漂移：{_lastDriftCells:0.00} 格   |   峰值漂移：{_maxDriftCells:0.00} 格   |   阈值：1.50 格"
            : $"Last stationary drift: {_lastDriftCells:0.00} cells   |   Peak drift: {_maxDriftCells:0.00} cells   |   Threshold: 1.50 cells");
        ui.SameLine();
        if (ui.SmallButton(OverlayClientLang.T("Reset Peak", "重置峰值")))
            ResetDrift();
        if (!_stationary) ui.TextDisabled(OverlayClientLang.T("Waiting for both positions to settle.", "等待客户端与服务器位置稳定。"));
        if (local is not null && _lastSync is { } s)
            ui.TextDisabled(zh
                ? $"客户端（{local.GridX}, {local.GridY}）   对比   服务器（{s.GridX}, {s.GridY}）   |   差值（{local.GridX - s.GridX:+#;-#;0}, {local.GridY - s.GridY:+#;-#;0}）"
                : $"Client ({local.GridX}, {local.GridY})   vs   Server ({s.GridX}, {s.GridY})   |   Delta ({local.GridX - s.GridX:+#;-#;0}, {local.GridY - s.GridY:+#;-#;0})");

        int n = CopyRing(_driftRing, _driftHead, _driftCount, _plotScratch);
        ui.BeginPlot(OverlayClientLang.T("Position Drift (cells)##drift_plot", "位置漂移（格）##drift_plot"), -1f, 220f * ui.Scale, xLabel: OverlayClientLang.T("Stationary samples", "静止采样"), yLabel: OverlayClientLang.T("Cells", "格"), autoFit: true);
        if (n > 0)
        ui.PlotLine(OverlayClientLang.T("Drift##plot_drift", "漂移##plot_drift"), _plotScratch.AsSpan(0, n), OverlayColors.Accent, shaded: true);
        ui.PlotHorizontalLine(OverlayClientLang.T("1.5 cell warn##plot_drift_warn", "1.5 格警戒##plot_drift_warn"), 1.5, OverlayColors.Warn);
        ui.EndPlot();
    }

    void DrawTimingPage(IOverlayDraw ui, OverlayState st)
    {
        bool zh = OverlayClientLang.IsZh();
        ui.SeparatorText(OverlayClientLang.T("Frame Time & Server Frames", "帧耗时与服务器帧"));
        ui.Text(zh
            ? $"客户端：{st.Fps:0.0} FPS（{st.FrameMs:0.00} ms）   |   "
                + (_lastSync is { TickMs: > 0f } a ? $"服务器帧计划间隔：{a.TickMs:0.00} ms"
                + (Check(Need.Packets).Ok ? $"   |   S->C 速率：{a.OutgoingPacketsPerSec:0.0} 包/秒" : "") : "暂无服务器数据")
            : $"Client: {st.Fps:0.0} FPS ({st.FrameMs:0.00} ms)   |   " + (_lastSync is { TickMs: > 0f } b
                ? $"Server frame due every {b.TickMs:0.00} ms" + (Check(Need.Packets).Ok
                    ? $"   |   S->C rate: {b.OutgoingPacketsPerSec:0.0} pkt/s" : "") : "no server data yet"));

        int nf = CopyRing(_frameMsRing, _frameMsHead, _frameMsCount, _plotScratch);
        ui.BeginPlot(OverlayClientLang.T("Client Frame Time (ms)##frame_plot", "客户端帧耗时（ms）##frame_plot"), -1f, 175f * ui.Scale, xLabel: OverlayClientLang.T("Samples (5 Hz)", "采样（5 Hz）"), yLabel: "ms", autoFit: true);
        if (nf > 0)
        ui.PlotLine(OverlayClientLang.T("Frame ms##plot_frame_ms", "帧耗时 ms##plot_frame_ms"), _plotScratch.AsSpan(0, nf), OverlayColors.Ok, shaded: true);
        ui.PlotHorizontalLine(OverlayClientLang.T("60 FPS (16.67 ms)##plot_60fps", "60 FPS（16.67 ms）##plot_60fps"), 16.67, OverlayColors.Warn);
        ui.EndPlot();

        int nw = CopyRing(_workMsRing, _workMsHead, _workMsCount, _plotScratch);
        ui.BeginPlot(OverlayClientLang.T("Server Frame Work (ms)##work_plot", "服务器帧耗时（ms）##work_plot"), -1f,
            150f * ui.Scale, xLabel: OverlayClientLang.T("Samples (5 Hz)", "采样（5 Hz）"), yLabel: "ms", autoFit: true);
        if (nw > 0)
        ui.PlotLine(OverlayClientLang.T("Work ms##plot_work_ms", "耗时 ms##plot_work_ms"), _plotScratch.AsSpan(0, nw),
            OverlayColors.Accent);
        ui.EndPlot();

        int np = CopyRing(_pktRateRing, _pktRateHead, _pktRateCount, _plotScratch);
        ui.BeginPlot(OverlayClientLang.T("Outgoing S->C Packet Rate (pkt/s)##pkt_plot", "发送 S->C 数据包速率（pkt/s）##pkt_plot"), -1f, 140f * ui.Scale, xLabel: OverlayClientLang.T("Samples (5 Hz)", "采样（5 Hz）"), yLabel: "pkt/s", autoFit: true);
        if (np > 0)
        ui.PlotLine("pkt/s##plot_pkt_rate", _plotScratch.AsSpan(0, np), OverlayColors.Gold);
        ui.EndPlot();
    }

    static void PushSample(float[] ring, ref int head, ref int count, float value)
    {
        ring[head] = value;
        head = (head + 1) % ring.Length;
        if (count < ring.Length) count++;
    }

    static int CopyRing(float[] ring, int head, int count, float[] dst)
    {
        int start = (head - count + ring.Length) % ring.Length;
        for (int i = 0; i < count; i++)
            dst[i] = ring[(start + i) % ring.Length];
        return count;
    }

    // ───────────────────────── RESEARCH: Packets ─────────────────────────

    void RequestPackets(bool reset)
    {
        if (!Check(reset ? Need.Gm : Need.Packets).Ok || !Check(Need.Packets).Ok) return;
        _lastPacketReqMs = Environment.TickCount64;
        TrySend(new OverlayPacketReq(reset, 128), OverlayProtocol.PacketReqType);
    }

    void OnPacketResp(OverlayPacketResp resp)
    {
        _packetSnap = resp;
        _packetSnapReceivedUtc = DateTime.UtcNow;
    }

    void DrawPacketsPage(IOverlayDraw ui)
    {
        bool zh = OverlayClientLang.IsZh();
        if (_focusPageFilterNext) ui.SetKeyboardFocusHere();
        ui.SetNextItemWidth(160f * ui.Scale);
        ui.InputText("##pkt_filter", ref _packetFilter, hint: OverlayClientLang.T("Filter hex/note...", "筛选十六进制/备注…"), maxLength: 64);
        ui.SameLine();
        ui.SetNextItemWidth(170f * ui.Scale);
        ui.InputText("##pkt_hide", ref _packetHideCsv, hint: OverlayClientLang.T("Hide opcodes (0x02c9,...)", "隐藏的 opcode（0x02c9,...）"), maxLength: 128);
        ui.SameLine();
        if (ui.SmallButton(OverlayClientLang.T("Refresh", "刷新"))) RequestPackets(reset: false);
        ui.SameLine();
        if (OverlayUi.Button(ui, OverlayClientLang.T("Reset Counters", "重置计数器"), Check(Need.Gm), small: true))
            RequestPackets(reset: true);

        if (_packetSnap is { } ps)
            ui.TextDisabled(zh
                ? $"S->C 总计：{ps.TotalOutgoing:N0}   |   速率：{ps.PacketsPerSec:0.0} 包/秒   |   显示的去重数量：{ps.Outgoing.Count}"
                : $"Total S->C: {ps.TotalOutgoing:N0}   |   Rate: {ps.PacketsPerSec:0.0} pkt/s   |   Distinct shown: {ps.Outgoing.Count}");
        else
            ui.TextDisabled(OverlayClientLang.T("Waiting for server packet counter snapshot...", "正在等待服务器数据包计数器快照…"));

        if (!string.Equals(_packetHideCsvCached, _packetHideCsv, StringComparison.Ordinal))
        {
            _packetHideCsvCached = _packetHideCsv;
            _packetHideSet = ParseOpcodeCsv(_packetHideCsv);
        }
        HashSet<ushort>? hidden = _packetHideSet;
        string f = _packetFilter.Trim();

        float noteBarH = 38f * ui.Scale;
        ui.BeginTable("pkt_tbl", 4, OverlayTableFlags.DataTable, 0f, -noteBarH);
        ui.TableSetupScrollFreeze(0, 1);
        ui.TableSetupColumn("Opcode", OverlayTableColumnFlags.WidthFixed, 88f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Count##pkt_count", "次数##pkt_count"), OverlayTableColumnFlags.WidthFixed, 100f * ui.Scale);
        ui.TableSetupColumn(OverlayClientLang.T("Note##pkt_note", "备注##pkt_note"), OverlayTableColumnFlags.WidthStretch, 1f);
        ui.TableSetupColumn("##ed", OverlayTableColumnFlags.WidthFixed, 54f * ui.Scale);
        ui.TableHeadersRow();

        if (_packetSnap is not null)
        {
            foreach (OverlayPacketCount row in _packetSnap.Outgoing)
            {
                if (hidden is not null && hidden.Contains(row.Opcode)) continue;
                string hex = $"0x{row.Opcode:x4}";
                string note = _packetNotes.GetValueOrDefault(row.Opcode, "");
                if (f.Length > 0 && !hex.Contains(f, StringComparison.OrdinalIgnoreCase) && !note.Contains(f, StringComparison.OrdinalIgnoreCase))
                    continue;

                ui.TableNextRow();
                ui.PushId(row.Opcode);
                ui.TableNextColumn(); ui.TextColored(OverlayColors.Accent, hex);
                ui.TableNextColumn(); ui.Text(row.Count.ToString("N0", Inv));
                ui.TableNextColumn(); ui.Text(note);
                ui.TableNextColumn();
                if (ui.SmallButton(OverlayClientLang.T("Note", "备注")))
                {
                    _editingOpcode = row.Opcode;
                    _editingNote = note;
                    _editingNoteForce.Arm();
                }
                ui.PopId();
            }
        }
        ui.EndTable();

        ui.Text($"0x{_editingOpcode:x4}:");
        ui.SameLine();
        ui.SetNextItemWidth(-(76f * ui.Scale));
        var nr = ui.InputText("##pkt_note_in", ref _editingNote, hint: OverlayClientLang.T("Select a row's Note button to annotate opcode...", "点击某行的“备注”按钮为 opcode 添加注释…"), maxLength: 160, flags: OverlayInputTextFlags.EnterReturnsTrue, forceSetBuffer: _editingNoteForce.Take(ui.State.RenderedFrames));
        ui.SameLine();
        if ((ui.Button(OverlayClientLang.T("Save", "保存"), 68f * ui.Scale, 0f) || nr.Submitted) && _editingOpcode != 0)
        {
            string cleaned = _editingNote.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (cleaned.Length == 0) _packetNotes.Remove(_editingOpcode);
            else _packetNotes[_editingOpcode] = cleaned;
            SavePacketNotes();
            AddToast(zh ? $"已保存 0x{_editingOpcode:x4} 的备注" : $"Saved note for 0x{_editingOpcode:x4}", OverlayColors.Ok);
        }
    }

    static HashSet<ushort>? ParseOpcodeCsv(string csv)
    {
        if (string.IsNullOrWhiteSpace(csv)) return null;
        HashSet<ushort>? set = null;
        foreach (string raw in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string s = raw.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? raw[2..] : raw;
            if (ushort.TryParse(s, System.Globalization.NumberStyles.HexNumber, Inv, out ushort op))
                (set ??= []).Add(op);
        }
        return set;
    }

    void LoadPacketNotes()
    {
        _packetNotes.Clear();
        if (!File.Exists(_notesPath)) return;
        try
        {
            foreach (string line in File.ReadAllLines(_notesPath))
            {
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string raw = line[..tab].Trim();
                if (raw.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) raw = raw[2..];
                if (ushort.TryParse(raw, System.Globalization.NumberStyles.HexNumber, Inv, out ushort op))
                    _packetNotes[op] = line[(tab + 1)..].Trim();
            }
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"Failed to load packet notes '{_notesPath}': {ex.Message}");
        }
    }

    void SavePacketNotes()
    {
        try
        {
            var sb = new StringBuilder();
            foreach (var kv in _packetNotes.OrderBy(static k => k.Key))
                sb.AppendLine($"0x{kv.Key:x4}\t{kv.Value}");
            string tmp = _notesPath + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            File.Move(tmp, _notesPath, overwrite: true);
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"Failed to save packet notes '{_notesPath}': {ex.Message}");
            AddToast(OverlayClientLang.IsZh() ? $"保存数据包备注失败：{ex.Message}" : $"Failed to save packet notes: {ex.Message}", OverlayColors.Bad);
        }
    }

    // ───────────────────────── RESEARCH: Capture Checklist ─────────────────────────

    readonly object _checklistGate = new();
    int _checklistLoadGen;
    bool _checklistLoadInFlight;
    bool _checklistLoadTargetZh;
    PendingChecklistLoad? _pendingChecklistLoad;

    sealed record PendingChecklistLoad(int Generation, bool Zh, List<ChecklistDoc> FileDocs, List<string> Warnings);

    void ResetChecklistLoadState()
    {
        Interlocked.Increment(ref _checklistLoadGen);
        lock (_checklistGate)
        {
            _checklistLoadInFlight = false;
            _pendingChecklistLoad = null;
        }
        _checklistsLoaded = false;
    }

    void DrainPendingChecklists(IClientContext ctx)
    {
        PendingChecklistLoad? ready = null;
        lock (_checklistGate)
        {
            if (_pendingChecklistLoad is { } p)
            {
                ready = p;
                _pendingChecklistLoad = null;
            }
        }
        if (ready is null || ready.Generation != Volatile.Read(ref _checklistLoadGen) || _unloading) return;
        foreach (string warn in ready.Warnings)
            ctx.Logger.Warn(warn);
        ApplyLoadedChecklists(ready.FileDocs);
        _checklistsLoaded = true;
        _checklistsZh = ready.Zh;
    }

    void StartChecklistLoadAsync(string modDir, bool targetZh, bool force = false)
    {
        if (_checklists.Count == 0)
            ApplyLoadedChecklists([]);

        int gen;
        lock (_checklistGate)
        {
            if (!force && _checklistLoadInFlight && _checklistLoadTargetZh == targetZh) return;
            _checklistLoadInFlight = true;
            _checklistLoadTargetZh = targetZh;
            gen = Interlocked.Increment(ref _checklistLoadGen);
        }

        _ = Task.Run(() =>
        {
            List<ChecklistDoc> docs = [];
            List<string> warnings = [];
            try
            {
                if (_unloading || Volatile.Read(ref _checklistLoadGen) != gen) return;
                (docs, warnings) = ReadFileChecklists(modDir);
            }
            catch (Exception ex)
            {
                warnings.Add($"Failed to load checklists from '{modDir}': {ex.Message}");
            }
            finally
            {
                lock (_checklistGate)
                {
                    if (Volatile.Read(ref _checklistLoadGen) == gen)
                    {
                        if (!_unloading)
                            _pendingChecklistLoad = new PendingChecklistLoad(gen, targetZh, docs, warnings);
                        _checklistLoadInFlight = false;
                    }
                }
            }
        });
    }

    static (List<ChecklistDoc> Docs, List<string> Warnings) ReadFileChecklists(string modDir)
    {
        var docs = new List<ChecklistDoc>();
        var warnings = new List<string>();
        string folder = Path.Combine(modDir, "checklists");
        if (!Directory.Exists(folder)) return (docs, warnings);

        string[] files;
        try
        {
            files = Directory.GetFiles(folder, "*.json");
        }
        catch (Exception ex)
        {
            warnings.Add($"Failed to enumerate checklists in '{folder}': {ex.Message}");
            return (docs, warnings);
        }

        foreach (string file in files.OrderBy(static f => f, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file));
                JsonElement r = doc.RootElement;
                string name = r.TryGetProperty("name", out var np) && np.ValueKind == JsonValueKind.String
                    ? np.GetString() ?? Path.GetFileNameWithoutExtension(file)
                    : Path.GetFileNameWithoutExtension(file);
                var steps = new List<ChecklistStep>();
                if (r.TryGetProperty("steps", out var sp) && sp.ValueKind == JsonValueKind.Array)
                {
                    int idx = 1;
                    foreach (JsonElement item in sp.EnumerateArray())
                    {
                        string id = item.TryGetProperty("id", out var ip) && ip.ValueKind == JsonValueKind.String
                            ? ip.GetString() ?? $"s{idx}"
                            : $"s{idx}";
                        string title = item.TryGetProperty("title", out var tp)
                            && tp.ValueKind == JsonValueKind.String
                            ? tp.GetString() ?? id
                            : id;
                        string hint = item.TryGetProperty("hint", out var hp) && hp.ValueKind == JsonValueKind.String
                            ? hp.GetString() ?? ""
                            : "";
                        steps.Add(new ChecklistStep(id, title, hint));
                        idx++;
                    }
                }
                if (steps.Count > 0) docs.Add(new ChecklistDoc("file:" + Path.GetFileName(file), name, steps));
            }
            catch (Exception ex)
            {
                warnings.Add($"Skipped invalid checklist '{Path.GetFileName(file)}': {ex.Message}");
            }
        }

        return (docs, warnings);
    }

    void ApplyLoadedChecklists(List<ChecklistDoc> fileDocs)
    {
        string unsavedNote = _stepNoteInput;
        var savedSteps = new Dictionary<(string Doc, string Step), (string Status, string Note)>();
        foreach (ChecklistDoc doc in _checklists)
            foreach (ChecklistStep step in doc.Steps)
                if (step.Status != "pending" || step.Note.Length > 0)
                    savedSteps[(doc.Id, step.Id)] = (step.Status, step.Note);
        string? savedDoc = _checklists.Count > 0 && _selectedChecklistIdx >= 0 && _selectedChecklistIdx < _checklists.Count
            ? _checklists[_selectedChecklistIdx].Id : null;
        string? savedStep = _activeChecklist is { Steps.Count: > 0 } && _activeStepIdx >= 0 && _activeStepIdx < _activeChecklist.Steps.Count
            ? _activeChecklist.Steps[_activeStepIdx].Id : null;

        _checklists.Clear();
        // Built-in and file-backed checklists keep stable ids across language flips; display names are localized.
        _checklists.Add(new ChecklistDoc("builtin.smoke", OverlayClientLang.T("Built-in Smoke Checklist", "内置冒烟检查清单"),
        [
            new("login", OverlayClientLang.T("Verify login & town spawn", "验证登录与城镇出生"),
                OverlayClientLang.T("Check Status chips: DX12/VULKAN, SERVER OK, SYNC OK.",
                    "检查状态徽章：DX12/VULKAN、服务器正常、同步正常。")),
            new("walk", OverlayClientLang.T("Walk around & check drift", "走动并检查漂移"), OverlayClientLang.T("Stop moving, then check stationary drift on Sync stays under 1.50 cells.", "停下后检查“同步”页的静止漂移保持在 1.50 格以内。")),
            new("minimap", OverlayClientLang.T("Inspect walkable minimap", "查看可行走小地图"), OverlayClientLang.T("Pan, zoom, and right-click teleport to a walkable cell.", "平移、缩放，并右键传送到可行走的格子。")),
            new("console", OverlayClientLang.T("Run slash command", "执行斜杠命令"), OverlayClientLang.T("Test /overlay or /commands in Console with Tab completion.", "在控制台测试 /overlay 或 /commands，以及 Tab 补全。")),
            new("transition", OverlayClientLang.T("Change areas", "切换区域"), OverlayClientLang.T("Enter an adjacent area and confirm minimap reloads.", "进入相邻区域并确认小地图重新加载。")),
            new("snapshot", OverlayClientLang.T("Capture snapshot (Home)", "捕获快照（Home）"), OverlayClientLang.T("Confirm screen.png, state.txt, and log.txt are written.", "确认已写入 screen.png、state.txt 和 log.txt。")),
        ]));
        _checklists.AddRange(fileDocs);

        foreach (ChecklistDoc doc in _checklists)
            foreach (ChecklistStep step in doc.Steps)
                if (savedSteps.TryGetValue((doc.Id, step.Id), out var saved))
                {
                    step.Status = saved.Status;
                    step.Note = saved.Note;
                }

        _checklistNames = [.. _checklists.Select(static c => c.Name)];
        int selectedIdx = savedDoc is not null
            ? _checklists.FindIndex(d => string.Equals(d.Id, savedDoc, StringComparison.Ordinal))
            : 0;
        _selectedChecklistIdx = selectedIdx >= 0 ? selectedIdx : 0;
        _activeChecklist = _checklists[_selectedChecklistIdx];
        _activeStepIdx = savedStep is not null && savedDoc is not null && string.Equals(_activeChecklist.Id, savedDoc, StringComparison.Ordinal)
            ? Math.Max(0, _activeChecklist.Steps.FindIndex(s => s.Id == savedStep))
            : 0;
        if (_activeStepIdx >= _activeChecklist.Steps.Count) _activeStepIdx = 0;
        string committedNote = _activeChecklist.Steps.Count > 0 ? _activeChecklist.Steps[_activeStepIdx].Note : "";
        _stepNoteInput = savedStep is not null && _activeChecklist.Steps.Count > _activeStepIdx
            && string.Equals(_activeChecklist.Id, savedDoc, StringComparison.Ordinal)
            && string.Equals(_activeChecklist.Steps[_activeStepIdx].Id, savedStep, StringComparison.Ordinal)
            ? unsavedNote : committedNote;
        _stepNoteForce.Arm();
        _hudCachedDoc = null;
        _hudHintLine = "";
    }

    void OnPassthroughHotkey(ushort vk)
    {
        if (_activeChecklist is null || _activeChecklist.Steps.Count == 0 || _capturingHotkeySlot != 0) return;
        void ToastStep()
        {
            bool zh = OverlayClientLang.IsZh();
            int stepNo = _activeStepIdx + 1;
            string title = _activeChecklist.Steps[_activeStepIdx].Title;
            AddToast(zh ? $"步骤 {stepNo}/{_activeChecklist.Steps.Count}：{title}" : $"Step {stepNo}/{_activeChecklist.Steps.Count}: {title}", OverlayColors.Accent);
        }
        if (vk == _hkPrevStep)
        {
            _activeStepIdx = (_activeStepIdx - 1 + _activeChecklist.Steps.Count) % _activeChecklist.Steps.Count;
            _stepNoteInput = _activeChecklist.Steps[_activeStepIdx].Note;
            _stepNoteForce.Arm();
            ToastStep();
        }
        else if (vk == _hkNextStep)
        {
            _activeStepIdx = (_activeStepIdx + 1) % _activeChecklist.Steps.Count;
            _stepNoteInput = _activeChecklist.Steps[_activeStepIdx].Note;
            _stepNoteForce.Arm();
            ToastStep();
        }
        else if (vk == _hkMarkPass)
        {
            MarkCurrentStep("pass");
        }
        else if (vk == _hkMarkFail)
        {
            MarkCurrentStep("fail");
        }
    }

    void OnHotkeyCaptured(ushort vk)
    {
        if (_capturingHotkeySlot == 0) return;
        if (vk == 0x1B) // VK_ESCAPE cancels capture
        {
            _capturingHotkeySlot = 0;
            AddToast(OverlayClientLang.T("Hotkey capture canceled", "已取消快捷键捕获"), OverlayColors.Muted);
            return;
        }
        bool isBareMod = vk is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C or >= 0xA0 and <= 0xA5;
        if (isBareMod || vk is 0x2D or 0x24) // ignore bare modifiers, Insert (toggle), Home (snapshot)
            return;

        switch (_capturingHotkeySlot)
        {
            case 1: _hkPrevStep = vk; break;
            case 2: _hkNextStep = vk; break;
            case 3: _hkMarkPass = vk; break;
            case 4: _hkMarkFail = vk; break;
        }
        _capturingHotkeySlot = 0;
        SaveClientSettings();
        AddToast(OverlayClientLang.IsZh() ? $"已绑定热键到 {VkLabel(vk)}" : $"Bound hotkey to {VkLabel(vk)}", OverlayColors.Ok);
    }

    void MarkCurrentStep(string status)
    {
        if (_activeChecklist is null || _activeStepIdx < 0 || _activeStepIdx >= _activeChecklist.Steps.Count) return;
        ChecklistStep step = _activeChecklist.Steps[_activeStepIdx];
        step.Status = status;
        step.Note = _stepNoteInput.Trim();
        AppendMarker(step);
        uint col = status == "pass" ? OverlayColors.Ok : status == "fail" ? OverlayColors.Bad : OverlayColors.Muted;
        bool zh = OverlayClientLang.IsZh();
        string tag = zh ? status switch { "pass" => "通过", "fail" => "失败", "skip" => "跳过", _ => status } : status.ToUpperInvariant();
        AddToast($"[{tag}] {step.Title}", col);
        if (_activeStepIdx + 1 < _activeChecklist.Steps.Count)
        {
            _activeStepIdx++;
            _stepNoteInput = _activeChecklist.Steps[_activeStepIdx].Note;
            _stepNoteForce.Arm();
        }
    }

    void AppendMarker(ChecklistStep step)
    {
        try
        {
            string line = WriteJson(w =>
            {
                w.WriteStartObject();
                w.WriteString("utc", DateTimeOffset.UtcNow.ToString("O", Inv));
                w.WriteString("checklist", _activeChecklist?.Name ?? "");
                w.WriteString("checklistId", _activeChecklist?.Id ?? "");
                w.WriteString("locale", OverlayClientLang.IsZh() ? "zh-Hans" : "en");
                w.WriteString("stepId", step.Id);
                w.WriteString("title", step.Title);
                w.WriteString("status", step.Status);
                w.WriteString("note", step.Note);
                w.WriteString("areaId", _lastSync?.AreaId ?? _ctx?.Game.Lifecycle.CurrentAreaId ?? "");
                w.WriteNumber("gridX", _lastSync?.GridX ?? 0);
                w.WriteNumber("gridY", _lastSync?.GridY ?? 0);
                if (_lastSync is not null) w.WriteNumber("serverAgeMs", Environment.TickCount64 - _lastSyncAtMs);
                w.WriteEndObject();
            });
            File.AppendAllText(_markersPath, line + Environment.NewLine, new UTF8Encoding(false));
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"Failed to append marker to '{_markersPath}': {ex.Message}");
            AddToast(OverlayClientLang.IsZh() ? $"写入标记失败：{ex.Message}" : $"Failed to write marker: {ex.Message}", OverlayColors.Bad);
        }
    }

    void DrawChecklistPage(IOverlayDraw ui)
    {
        bool zh = OverlayClientLang.IsZh();
        ui.SetNextItemWidth(260f * ui.Scale);
        if (ui.Combo(OverlayClientLang.T("Checklist##chk_combo", "检查清单##chk_combo"), ref _selectedChecklistIdx, _checklistNames))
        {
            _activeChecklist = _checklists[_selectedChecklistIdx];
            _activeStepIdx = 0;
            _stepNoteInput = _activeChecklist.Steps.Count > 0 ? _activeChecklist.Steps[0].Note : "";
            _stepNoteForce.Arm();
        }
        ui.SameLine();
        if (ui.SmallButton(OverlayClientLang.T("Reload checklists/*.json##chk_reload", "重新加载 checklists/*.json##chk_reload")) && _ctx is not null)
            _checklistReloadRequested = true;
        ui.SameLine();
        if (ui.Checkbox(OverlayClientLang.T("HUD strip when hidden##chk_hud", "隐藏时显示 HUD 条##chk_hud"), ref _showHudStripWhenHidden))
            SaveClientSettings();

        // Pass-through hotkey bindings
        ui.TextDisabled(OverlayClientLang.T("Pass-through hotkeys (work while overlay is hidden):", "穿透热键（覆盖层隐藏时仍有效）："));
        DrawHotkeyButton(ui, OverlayClientLang.T("Prev", "上一步"), 1, _hkPrevStep); ui.SameLine();
        DrawHotkeyButton(ui, OverlayClientLang.T("Next", "下一步"), 2, _hkNextStep); ui.SameLine();
        DrawHotkeyButton(ui, OverlayClientLang.T("Pass", "通过"), 3, _hkMarkPass); ui.SameLine();
        DrawHotkeyButton(ui, OverlayClientLang.T("Fail", "失败"), 4, _hkMarkFail);
        if (_capturingHotkeySlot != 0)
        {
            ui.SameLine();
            ui.TextColored(OverlayColors.Warn, OverlayClientLang.T("Press any key (Esc cancels)...", "请按任意键（Esc 取消）…"));
        }

        ui.Separator();
        if (_activeChecklist is null || _activeChecklist.Steps.Count == 0)
        {
            ui.TextDisabled(OverlayClientLang.T("No checklist steps.", "没有检查步骤。"));
            return;
        }

        _activeStepIdx = Math.Clamp(_activeStepIdx, 0, _activeChecklist.Steps.Count - 1);
        ChecklistStep cur = _activeChecklist.Steps[_activeStepIdx];
        int done = _activeChecklist.Steps.Count(static s => s.Status != "pending");
        ui.ProgressBar((float)done / _activeChecklist.Steps.Count, -1f, 0f, zh ? $"{done} / {_activeChecklist.Steps.Count} 已完成" : $"{done} / {_activeChecklist.Steps.Count} completed");

        ui.SeparatorText(zh ? $"当前步骤 {_activeStepIdx + 1}/{_activeChecklist.Steps.Count}：{cur.Title}" : $"Active Step {_activeStepIdx + 1}/{_activeChecklist.Steps.Count}: {cur.Title}");
        if (!string.IsNullOrEmpty(cur.Hint)) ui.TextWrapped(cur.Hint, OverlayColors.Muted);
        ui.SetNextItemWidth(-1f);
        ui.InputText("##step_note", ref _stepNoteInput, hint: OverlayClientLang.T("Optional marker note...", "可选的标记备注…"), maxLength: 200, forceSetBuffer: _stepNoteForce.Take(ui.State.RenderedFrames));

        if (ui.Button((zh ? $"通过（{VkLabel(_hkMarkPass)}）" : $"Pass ({VkLabel(_hkMarkPass)})") + "###chk_pass")) MarkCurrentStep("pass");
        ui.SameLine();
        if (ui.Button((zh ? $"失败（{VkLabel(_hkMarkFail)}）" : $"Fail ({VkLabel(_hkMarkFail)})") + "###chk_fail")) MarkCurrentStep("fail");
        ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Skip###chk_skip", "跳过###chk_skip"))) MarkCurrentStep("skip");
        ui.SameLine();
        if (ui.Button((zh ? $"上一步（{VkLabel(_hkPrevStep)}）" : $"Prev ({VkLabel(_hkPrevStep)})") + "###chk_prev"))
        {
            _activeStepIdx = (_activeStepIdx - 1 + _activeChecklist.Steps.Count) % _activeChecklist.Steps.Count;
            _stepNoteInput = _activeChecklist.Steps[_activeStepIdx].Note;
            _stepNoteForce.Arm();
        }
        ui.SameLine();
        if (ui.Button((zh ? $"下一步（{VkLabel(_hkNextStep)}）" : $"Next ({VkLabel(_hkNextStep)})") + "###chk_next"))
        {
            _activeStepIdx = (_activeStepIdx + 1) % _activeChecklist.Steps.Count;
            _stepNoteInput = _activeChecklist.Steps[_activeStepIdx].Note;
            _stepNoteForce.Arm();
        }

        ui.Separator();
        ui.BeginChild("##chk_steps", 0f, 0f, OverlayChildFlags.Borders);
        for (int i = 0; i < _activeChecklist.Steps.Count; i++)
        {
            ChecklistStep s = _activeChecklist.Steps[i];
            string tag = s.Status switch { "pass" => OverlayClientLang.T("[PASS]", "[通过]"), "fail" => OverlayClientLang.T("[FAIL]", "[失败]"), "skip" => OverlayClientLang.T("[SKIP]", "[跳过]"), _ => "[    ]" };
            if (ui.Selectable($"{i + 1}. {tag} {s.Title}{(s.Note.Length > 0 ? $" - {s.Note}" : "")}##cs_{i}", i == _activeStepIdx))
            {
                _activeStepIdx = i;
                _stepNoteInput = s.Note;
                _stepNoteForce.Arm();
            }
        }
        ui.EndChild();
    }

    void DrawHotkeyButton(IOverlayDraw ui, string label, int slot, ushort vk)
    {
        string txt = _capturingHotkeySlot == slot ? $"{label}: [...]" : $"{label}: {VkLabel(vk)}";
        if (ui.SmallButton($"{txt}###hk_{slot}"))
            _capturingHotkeySlot = _capturingHotkeySlot == slot ? 0 : slot;
    }

    void DrawChecklistHudStrip(IOverlayDraw ui, OverlayState st)
    {
        if (_activeChecklist is null || _activeChecklist.Steps.Count == 0) return;
        int idx = Math.Clamp(_activeStepIdx, 0, _activeChecklist.Steps.Count - 1);
        if (!ReferenceEquals(_hudCachedDoc, _activeChecklist) || _hudCachedStep != idx)
        {
            _hudCachedDoc = _activeChecklist;
            _hudCachedStep = idx;
            _hudTitleLine = $"[{idx + 1}/{_activeChecklist.Steps.Count}] {_activeChecklist.Steps[idx].Title}";
        }
        bool zh = OverlayClientLang.IsZh();
        if (_hudCachedPass != _hkMarkPass || _hudCachedFail != _hkMarkFail || _hudCachedPrev != _hkPrevStep || _hudCachedNext != _hkNextStep || _hudCachedZh != zh || _hudHintLine.Length == 0)
        {
            _hudCachedPass = _hkMarkPass;
            _hudCachedFail = _hkMarkFail;
            _hudCachedPrev = _hkPrevStep;
            _hudCachedNext = _hkNextStep;
            _hudCachedZh = zh;
            string pass = VkLabel(_hkMarkPass);
            string fail = VkLabel(_hkMarkFail);
            string prev = VkLabel(_hkPrevStep);
            string next = VkLabel(_hkNextStep);
            _hudHintLine = zh
                ? $"{pass}=通过  {fail}=失败  {prev}/{next}=步骤  Ins=覆盖层"
                : $"{pass}=Pass  {fail}=Fail  {prev}/{next}=Step  Ins=Overlay";
        }
        float scale = Math.Max(0.5f, ui.Scale);
        float w = st.DisplayWidth > 0 ? st.DisplayWidth : 1600f;

        ui.SetNextWindowPos(w - (16f * scale), 16f * scale, OverlayCond.Always, 1f, 0f);
        ui.SetNextWindowBgAlpha(0.88f);
        ui.BeginWindow("##lece_checklist_hud", OverlayWindowFlags.HudStrip);
        ui.TextColored(OverlayColors.Gold, _hudTitleLine);
        ui.TextDisabled(_hudHintLine);
        ui.EndWindow();
    }

    static string VkLabel(ushort vk) => vk switch
    {
        >= 0x70 and <= 0x87 => $"F{vk - 0x6F}",
        >= 0x30 and <= 0x39 => ((char)vk).ToString(),
        >= 0x41 and <= 0x5A => ((char)vk).ToString(),
        0x2D => "Ins",
        0x24 => "Home",
        0x2E => "Del",
        0x21 => "PgUp",
        0x22 => "PgDn",
        _ => $"0x{vk:X2}",
    };

    // ───────────────────────── Control Plane JSON Helpers ─────────────────────────

    string BuildPacketsJson() => WriteJson(w =>
    {
        w.WriteStartObject();
        w.WriteBoolean("available", _packetSnap is not null);
        if (_packetSnap is { } ps)
        {
            w.WriteNumber("ageMs", Math.Max(0L, (long)(DateTime.UtcNow - _packetSnapReceivedUtc).TotalMilliseconds));
            w.WriteString("receivedUtc", _packetSnapReceivedUtc);
            w.WriteNumber("totalOutgoing", ps.TotalOutgoing);
            w.WriteNumber("packetsPerSec", ps.PacketsPerSec);
            w.WriteStartArray("outgoing");
            foreach (var r in ps.Outgoing)
            {
                w.WriteStartObject();
                w.WriteString("opcode", $"0x{r.Opcode:x4}");
                w.WriteNumber("count", r.Count);
                if (_packetNotes.TryGetValue(r.Opcode, out string? note))
                    w.WriteString("note", note);
                w.WriteEndObject();
            }
            w.WriteEndArray();
        }
        else w.WriteNull("ageMs");
        w.WriteEndObject();
    });

    string HandleDriftAction(string? body)
    {
        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                    doc.RootElement.TryGetProperty("reset", out var reset) && reset.ValueKind == JsonValueKind.True)
                    ResetDrift();
            }
            catch (JsonException) { return """{"error":"invalid_json"}"""; }
        }
        RequestSyncIfIdle(Environment.TickCount64, shown: true);
        return BuildDriftJson();
    }

    string BuildDriftJson() => WriteJson(w =>
    {
        WorldEntitySnapshot? local = _ctx?.Game.World.GetLocalPlayer();
        w.WriteStartObject();
        w.WriteBoolean("available", _lastSync is not null);
        w.WriteNumber("lastDriftCells", MathF.Round(_lastDriftCells, 3));
        w.WriteNumber("maxDriftCells", MathF.Round(_maxDriftCells, 3));
        w.WriteNumber("samples", _driftCount);
        // The character can have moved since the server's last answer.
        w.WriteBoolean("stationary", _stationary && local is not null && _lastPositions is { } settled
            && (local.GridX, local.GridY) == (settled.ClientX, settled.ClientY));
        if (_lastSync is { } s)
        {
            w.WriteNumber("serverGridX", s.GridX);
            w.WriteNumber("serverGridY", s.GridY);
            w.WriteString("areaId", s.AreaId);
            w.WriteNumber("tickMs", s.TickMs);
            w.WriteNumber("serverAgeMs", Environment.TickCount64 - _lastSyncAtMs);
        }
        if (local is not null)
        {
            w.WriteNumber("clientGridX", local.GridX);
            w.WriteNumber("clientGridY", local.GridY);
        }
        w.WriteEndObject();
    });
}
