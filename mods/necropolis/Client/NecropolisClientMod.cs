using System.Diagnostics;
using System.Globalization;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Necropolis.Client;

/// <summary>
/// LECE 1.6.0 client-side 2D UI for Necropolis Morgue &amp; Coffin Locker.
/// </summary>
public sealed class NecropolisClientMod : IClientMod
{
    const int GridWidth = 14;
    const int GridHeight = 7;
    const int GraveCount = 64;

    static readonly string[] Layout =
    [
        "###.##..##.###",
        "###.######.###",
        "..#.######.#..",
        "###..####..###",
        "###.######.###",
        ".##.######.##.",
        "......##......",
    ];

    static readonly string[] CorpseFilters = ["All", "Undead", "Beast", "Demon", "Construct", "Humanoid", "Eldritch"];
    static readonly string[] BaseTagFilters =
    [
        "All", "Life", "Mana", "Speed", "Crit", "Fire", "Cold", "Lightning", "Chaos", "Physical", "Defence"
    ];
    static readonly string[] ModTypeFilters = ["All", "More", "Rarer", "Tier", "Cond"];
    static readonly string[] ExtraTagFilters =
    [
        "Resistance", "Attribute", "Gem", "Caster", "Attack", "Minion", "Elemental"
    ];
    static readonly string[] GlobalCraftFilters =
    [
        "Mirror", "Fracture", "Split", "Copy", "Unique", "Quality", "Explicit", "Adjacent", "Base"
    ];

    // Path of Exile palette (ABGR packed)
    static readonly uint PoeWindowBg = OverlayColors.Rgba(14, 13, 17, 248);
    static readonly uint PoeChildBg = OverlayColors.Rgba(19, 18, 24, 240);
    static readonly uint PoePopupBg = OverlayColors.Rgba(17, 16, 22, 250);
    static readonly uint PoeBorder = OverlayColors.Rgba(128, 96, 52, 220);
    static readonly uint PoeTitleBg = OverlayColors.Rgba(34, 25, 18, 255);
    static readonly uint PoeTitleActive = OverlayColors.Rgba(52, 37, 22, 255);
    static readonly uint PoeFrameBg = OverlayColors.Rgba(28, 25, 32, 255);
    static readonly uint PoeFrameHover = OverlayColors.Rgba(44, 38, 48, 255);
    static readonly uint PoeFrameActive = OverlayColors.Rgba(58, 48, 34, 255);
    static readonly uint PoeButton = OverlayColors.Rgba(62, 46, 28, 245);
    static readonly uint PoeButtonHover = OverlayColors.Rgba(92, 68, 38, 255);
    static readonly uint PoeButtonActive = OverlayColors.Rgba(118, 86, 44, 255);
    static readonly uint PoeHeader = OverlayColors.Rgba(58, 44, 26, 230);
    static readonly uint PoeHeaderHover = OverlayColors.Rgba(86, 64, 34, 240);
    static readonly uint PoeHeaderActive = OverlayColors.Rgba(110, 82, 42, 255);
    static readonly uint PoeSeparator = OverlayColors.Rgba(96, 72, 40, 200);
    static readonly uint PoeScrollBg = OverlayColors.Rgba(16, 15, 20, 230);
    static readonly uint PoeScrollGrab = OverlayColors.Rgba(92, 70, 42, 230);
    static readonly uint PoeScrollGrabHover = OverlayColors.Rgba(128, 96, 54, 255);
    static readonly uint PoeGoldText = OverlayColors.Rgba(226, 188, 114);
    static readonly uint PoeCraftBtn = OverlayColors.Rgba(46, 98, 52, 255);
    static readonly uint PoeCraftBtnHover = OverlayColors.Rgba(62, 126, 68, 255);

    sealed record GraveSlot(int SlotId, int X, int Y, List<int> AdjacentSlotIds);

    static readonly GraveSlot[] Slots;
    static readonly List<(int A, int B)> Edges;

    static NecropolisClientMod()
    {
        var coordToSlot = new Dictionary<(int X, int Y), int>(GraveCount);
        var coords = new List<(int X, int Y)>(GraveCount);
        for (int y = 0; y < GridHeight; y++)
        {
            for (int x = 0; x < GridWidth; x++)
            {
                if (Layout[y][x] == '#')
                {
                    coordToSlot[(x, y)] = coords.Count;
                    coords.Add((x, y));
                }
            }
        }

        Slots = new GraveSlot[coords.Count];
        Edges = new List<(int A, int B)>();
        Span<(int Dx, int Dy)> dirs = [(1, 0), (-1, 0), (0, 1), (0, -1)];

        for (int i = 0; i < coords.Count; i++)
        {
            var (x, y) = coords[i];
            var adj = new List<int>(4);
            foreach (var (dx, dy) in dirs)
            {
                if (coordToSlot.TryGetValue((x + dx, y + dy), out int nb))
                {
                    adj.Add(nb);
                    if (i < nb)
                        Edges.Add((i, nb));
                }
            }
            Slots[i] = new GraveSlot(i, x, y, adj);
        }
    }

    IClientContext? _ctx;
    bool _unloading;
    bool _open;
    int _activeTab; // 0 = Morgue Craft (default), 1 = Coffin Locker
    bool _hideoutWidgetExpanded;
    bool _hideoutWidgetDismissed;
    bool _moreFiltersExpanded;

    readonly object _stateLock = new();
    MorgueStateSyncMsg _state = new([], [], null, [], "Auto", ["Auto"]);

    readonly object _toastLock = new();
    readonly List<(CoffinToastMsg Msg, long CreatedTicks)> _coffinToasts = [];

    string _searchQuery = string.Empty;
    int _corpseFilterIndex;
    int _baseTagFilterIndex;
    int _modTypeFilterIndex;
    string _moreFilterTag = "All";
    long _selectedLockerId;
    readonly HashSet<long> _selectedLockerIds = [];
    int _hoveredSlotId = -1;
    int _selectedArchetypeIndex;
    string? _lastStatus;

    readonly record struct WindowRect(float X, float Y, float W, float H)
    {
        public bool Contains(int px, int py) =>
            W > 0f && H > 0f && px >= X && px <= X + W && py >= Y && py <= Y + H;
    }

    WindowRect _morgueRect;
    WindowRect _widgetRect;

    public void Load(IClientContext context)
    {
        _ctx = context;
        _unloading = false;

        context.TrackDisposable(context.Net.OnGameThread<MorgueOpenMsg>(msg =>
        {
            _open = msg.Open;
            if (!string.IsNullOrWhiteSpace(msg.Mode))
                _activeTab = msg.Mode.Equals("stash", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            if (_open)
                RequestState();
        }, NecropolisProtocol.MsgOpenMorgue));

        context.TrackDisposable(context.Net.OnGameThread<CoffinToastMsg>(msg =>
        {
            float dur;
            bool autoCollect;
            lock (_stateLock)
            {
                dur = _state.ToastDurationSec;
                autoCollect = _state.AutoCollectEnabled;
            }
            if (!autoCollect || dur <= 0.01f)
                return;

            lock (_toastLock)
            {
                _coffinToasts.Add((msg, Stopwatch.GetTimestamp()));
                if (_coffinToasts.Count > 4)
                    _coffinToasts.RemoveAt(0);
            }
        }, NecropolisProtocol.MsgCoffinToast));

        context.TrackDisposable(context.Net.OnGameThread<MorgueStateSyncMsg>(msg =>
        {
            lock (_stateLock)
            {
                _state = msg;
                _selectedArchetypeIndex = Math.Max(0, msg.AvailableArchetypes.FindIndex(
                    a => a.Equals(msg.SelectedArchetype, StringComparison.OrdinalIgnoreCase)));
                if (_selectedLockerId != 0 && !msg.LockerCoffins.Any(c => c.Id == _selectedLockerId))
                    _selectedLockerId = 0;
                if (_selectedLockerIds.Count > 0)
                {
                    var valid = msg.LockerCoffins.Select(c => c.Id).ToHashSet();
                    _selectedLockerIds.IntersectWith(valid);
                }
            }
            if (!string.IsNullOrWhiteSpace(msg.StatusToast))
            {
                _lastStatus = msg.StatusToast;
                try { context.Game.Toasts.Show("Necropolis", msg.StatusToast, ToastSeverity.Info, TimeSpan.FromSeconds(3.5)); }
                catch { }
            }
        }, NecropolisProtocol.MsgMorgueState));

        context.TrackDisposable(context.Game.Overlay.RegisterTab(
            new OverlayTabDescriptor(
                Id: "necropolis.morgue_tab",
                Label: "Necropolis Morgue",
                Group: "MODS",
                Order: 55,
                Summary: "Coffin Locker, 64-grave Morgue map, live craft preview, and Reward Tray.",
                OwnerModId: "necropolis"),
            DrawHubTab));

        context.TrackDisposable(context.Game.Overlay.RegisterRenderer(
            "necropolis.morgue_window",
            DrawMorgueWindow,
            priority: 30,
            drawWhenHidden: true));

        context.TrackDisposable(context.Game.Overlay.RegisterRenderer(
            "necropolis.hideout_widget",
            DrawHideoutWidget,
            priority: 25,
            drawWhenHidden: true));

        context.TrackDisposable(context.Game.Overlay.RegisterRenderer(
            "necropolis.coffin_toast",
            DrawCoffinToast,
            priority: 35,
            drawWhenHidden: true));

        context.TrackDisposable(context.Game.Input.OnMouse(OnMouseBlockClickThrough, priority: 100));

        context.Net.HandshakeCompleted += OnHandshakeCompleted;
        context.Game.Lifecycle.AreaEntered += OnAreaEntered;
        context.Game.Screens.ScreenChanged += OnScreenChanged;
        if (context.Net.IsHandshakeComplete)
            RequestState();

        context.Logger.Info("Necropolis 2D Morgue Client UI loaded (Arimor / Hideout Widget / /necro_morgue).");
    }

    public void Unload()
    {
        _unloading = true;
        _open = false;
        _morgueRect = default;
        _widgetRect = default;
        if (_ctx is { } ctx)
        {
            ctx.Net.HandshakeCompleted -= OnHandshakeCompleted;
            ctx.Game.Lifecycle.AreaEntered -= OnAreaEntered;
            ctx.Game.Screens.ScreenChanged -= OnScreenChanged;
        }
        _ctx = null;
    }

    void OnHandshakeCompleted(LocalExile.Client.Sdk.Protocol.ServerHandshake _) => RequestState();

    void OnAreaEntered(AreaEventArgs _)
    {
        _hideoutWidgetExpanded = false;
        lock (_stateLock)
            _state = _state with { IsInHideout = false };
        RequestState();
    }

    void OnScreenChanged(ScreenChangedEventArgs args)
    {
        if (!_unloading && args.Panel is GamePanel.Stash or GamePanel.Inventory)
            RequestState();
    }

    void OnMouseBlockClickThrough(MouseEventArgs e)
    {
        if (_unloading || e.Handled || _ctx is null || !_ctx.Game.Screens.IsInGame)
            return;

        if (e.Kind is not (InputEventKind.Down or InputEventKind.Up or InputEventKind.Wheel))
            return;

        if ((_open && _morgueRect.Contains(e.X, e.Y)) || _widgetRect.Contains(e.X, e.Y))
            e.Handled = true;
    }

    void RequestState(string? archetypeOverride = null)
    {
        try
        {
            if (_ctx?.Net.IsHandshakeComplete == true)
                _ctx.Net.Send(new MorgueRequestStateMsg(archetypeOverride), NecropolisProtocol.MsgRequestState);
        }
        catch { }
    }

    void SendAction<T>(T msg, string msgType)
    {
        try { _ctx?.Net.Send(msg, msgType); }
        catch { }
    }

    void DrawHubTab(IOverlayDraw ui)
    {
        MorgueStateSyncMsg snap;
        lock (_stateLock) snap = _state;

        ui.TextColored(PoeGoldText, "Necropolis Morgue & Coffin Locker");
        ui.Separator();
        ui.Text($"Locker: {snap.LockerCoffins.Count} coffin(s) | Buried: {snap.BuriedGraves.Count}/64 | Reward Tray: {snap.RewardTray.Count} item(s)");
        ui.Spacing();
        if (ui.Button(_open ? "Close Morgue Window" : "Open Craft Menu", 210f, 34f))
        {
            if (_open)
                _open = false;
            else
            {
                _activeTab = 0;
                _open = true;
                RequestState();
            }
        }
        ui.SameLine();
        if (ui.Button("Open Coffin Locker", 170f, 34f))
        {
            _activeTab = 1;
            _open = true;
            RequestState();
        }
        ui.SameLine();
        if (ui.Button("Refresh State", 120f, 34f))
            RequestState();
    }

    static int PushPoeTheme(IOverlayDraw ui)
    {
        ui.PushStyleColor(OverlayStyleColor.WindowBg, PoeWindowBg);
        ui.PushStyleColor(OverlayStyleColor.ChildBg, PoeChildBg);
        ui.PushStyleColor(OverlayStyleColor.PopupBg, PoePopupBg);
        ui.PushStyleColor(OverlayStyleColor.Border, PoeBorder);
        ui.PushStyleColor(OverlayStyleColor.TitleBg, PoeTitleBg);
        ui.PushStyleColor(OverlayStyleColor.TitleBgActive, PoeTitleActive);
        ui.PushStyleColor(OverlayStyleColor.FrameBg, PoeFrameBg);
        ui.PushStyleColor(OverlayStyleColor.FrameBgHovered, PoeFrameHover);
        ui.PushStyleColor(OverlayStyleColor.FrameBgActive, PoeFrameActive);
        ui.PushStyleColor(OverlayStyleColor.Button, PoeButton);
        ui.PushStyleColor(OverlayStyleColor.ButtonHovered, PoeButtonHover);
        ui.PushStyleColor(OverlayStyleColor.ButtonActive, PoeButtonActive);
        ui.PushStyleColor(OverlayStyleColor.Header, PoeHeader);
        ui.PushStyleColor(OverlayStyleColor.HeaderHovered, PoeHeaderHover);
        ui.PushStyleColor(OverlayStyleColor.HeaderActive, PoeHeaderActive);
        ui.PushStyleColor(OverlayStyleColor.Separator, PoeSeparator);
        ui.PushStyleColor(OverlayStyleColor.ScrollbarBg, PoeScrollBg);
        ui.PushStyleColor(OverlayStyleColor.ScrollbarGrab, PoeScrollGrab);
        ui.PushStyleColor(OverlayStyleColor.ScrollbarGrabHovered, PoeScrollGrabHover);
        ui.PushStyleColor(OverlayStyleColor.Tab, OverlayColors.Rgba(30, 25, 22, 245));
        ui.PushStyleColor(OverlayStyleColor.TabHovered, OverlayColors.Rgba(88, 66, 36, 255));
        ui.PushStyleColor(OverlayStyleColor.TabSelected, OverlayColors.Rgba(68, 50, 28, 255));
        ui.PushStyleColor(OverlayStyleColor.TabSelectedOverline, PoeGoldText);
        ui.PushStyleColor(OverlayStyleColor.TabDimmed, OverlayColors.Rgba(22, 19, 18, 235));
        ui.PushStyleColor(OverlayStyleColor.TabDimmedSelected, OverlayColors.Rgba(52, 39, 24, 245));
        ui.PushStyleColor(OverlayStyleColor.TabDimmedSelectedOverline, PoeBorder);

        ui.PushStyleVar(OverlayStyleVar.WindowRounding, 4f);
        ui.PushStyleVar(OverlayStyleVar.WindowBorderSize, 1.5f);
        ui.PushStyleVar(OverlayStyleVar.ChildRounding, 3f);
        ui.PushStyleVar(OverlayStyleVar.ChildBorderSize, 1.0f);
        ui.PushStyleVar(OverlayStyleVar.FrameRounding, 2f);
        ui.PushStyleVar(OverlayStyleVar.FrameBorderSize, 1.0f);
        return 26;
    }

    void DrawHideoutWidget(IOverlayDraw ui)
    {
        if (_hideoutWidgetDismissed || _unloading || _open || _ctx is null || !_ctx.Game.Screens.IsInGame)
            return;

        MorgueStateSyncMsg snap;
        lock (_stateLock) snap = _state;

        // Strictly visible in Hideout only (when enabled in Waypoint); completely hidden on maps/acts.
        if (!snap.IsInHideout || !snap.ShowHideoutWidget)
        {
            _widgetRect = default;
            return;
        }

        float dispW = ui.State.DisplayWidth > 100f ? ui.State.DisplayWidth : 1280f;
        float dispH = ui.State.DisplayHeight > 100f ? ui.State.DisplayHeight : 720f;

        // Anchored left of Skill Bar and above XP Bar (bottom-right-center HUD).
        ui.SetNextWindowPos(dispW * 0.735f, dispH * 0.915f, OverlayCond.Always, pivotX: 1.0f, pivotY: 1.0f);
        ui.SetNextWindowBgAlpha(0.93f);

        int pushed = PushPoeTheme(ui);
        try
        {
            var flags = OverlayWindowFlags.NoTitleBar
                | OverlayWindowFlags.AlwaysAutoResize
                | OverlayWindowFlags.NoMove
                | OverlayWindowFlags.NoSavedSettings
                | OverlayWindowFlags.NoFocusOnAppearing;
            ui.BeginWindow("##necropolis_hideout_widget", flags);
            var wPos = ui.GetWindowPos();
            var wSize = ui.GetWindowSize();
            _widgetRect = new WindowRect(wPos.X, wPos.Y, wSize.X, wSize.Y);

            // When expanded, render actions to the LEFT of the coffin icon on the same horizontal row.
            if (_hideoutWidgetExpanded)
            {
                if (snap.InventoryCoffinCount > 0)
                {
                    ui.PushStyleColor(OverlayStyleColor.Button, PoeCraftBtn);
                    ui.PushStyleColor(OverlayStyleColor.ButtonHovered, PoeCraftBtnHover);
                    if (ui.Button($"Deposit Coffins ({snap.InventoryCoffinCount})##necro_hw_deposit", 156f, 30f))
                        SendAction(new MorgueCollectMsg(), NecropolisProtocol.MsgCollectFromInventory);
                    ui.PopStyleColor(2);
                    ui.SameLine(0f, 6f);
                }

                if (ui.Button("Morgue Craft##necro_hw_craft", 112f, 30f))
                {
                    _activeTab = 0;
                    _open = true;
                    _hideoutWidgetExpanded = false;
                    RequestState();
                }
                ui.SameLine(0f, 6f);

                if (ui.Button("Coffin Locker##necro_hw_stash", 112f, 30f))
                {
                    _activeTab = 1;
                    _open = true;
                    _hideoutWidgetExpanded = false;
                    RequestState();
                }
                ui.SameLine(0f, 8f);
            }

            // Compact vector coffin icon button
            float btnW = snap.InventoryCoffinCount > 0 ? 66f : 36f;
            var canvas = ui.BeginCanvas("necro_hw_coffin", btnW, 30f, OverlayColors.Rgba(24, 20, 28, 240));
            uint borderCol = canvas.IsHovered || _hideoutWidgetExpanded ? PoeGoldText : PoeBorder;
            ui.CanvasRect(0f, 0f, btnW, 30f, borderCol, filled: false, thickness: 1.4f);

            uint coffinFill = snap.InventoryCoffinCount > 0
                ? OverlayColors.Rgba(72, 118, 64, 245)
                : OverlayColors.Rgba(64, 48, 30, 245);
            uint coffinStroke = PoeGoldText;
            ui.CanvasRect(13f, 6f, 23f, 24f, coffinFill, filled: true);
            ui.CanvasLine(14f, 5f, 22f, 5f, coffinStroke, 1.5f);
            ui.CanvasLine(22f, 5f, 25f, 11f, coffinStroke, 1.5f);
            ui.CanvasLine(25f, 11f, 22f, 25f, coffinStroke, 1.5f);
            ui.CanvasLine(22f, 25f, 14f, 25f, coffinStroke, 1.5f);
            ui.CanvasLine(14f, 25f, 11f, 11f, coffinStroke, 1.5f);
            ui.CanvasLine(11f, 11f, 14f, 5f, coffinStroke, 1.5f);
            ui.CanvasLine(18f, 9f, 18f, 21f, coffinStroke, 1.3f);
            ui.CanvasLine(14.5f, 13f, 21.5f, 13f, coffinStroke, 1.3f);

            if (snap.InventoryCoffinCount > 0)
                ui.CanvasText(31f, 8f, OverlayColors.Ok, $"({snap.InventoryCoffinCount})");

            ui.EndCanvas();

            if (canvas.IsHovered)
            {
                ui.BeginTooltip();
                ui.TextColored(PoeGoldText, "Necropolis - Coffin Locker & Morgue");
                ui.TextDisabled(_hideoutWidgetExpanded ? "Left-Click to Collapse actions" : "Left-Click to Expand actions");
                ui.TextDisabled("Right-Click to Remove icon");
                ui.EndTooltip();

                if (canvas.LeftClicked)
                    _hideoutWidgetExpanded = !_hideoutWidgetExpanded;
                else if (canvas.RightClicked)
                {
                    _hideoutWidgetDismissed = true;
                    _hideoutWidgetExpanded = false;
                }
            }

            ui.EndWindow();
        }
        finally
        {
            ui.PopStyleVar(6);
            ui.PopStyleColor(pushed);
        }
    }

    void DrawCoffinToast(IOverlayDraw ui)
    {
        if (_unloading || _ctx is null || !_ctx.Game.Screens.IsInGame)
            return;

        float duration;
        bool autoCollect;
        lock (_stateLock)
        {
            duration = Math.Clamp(_state.ToastDurationSec, 0.0f, 10.0f);
            autoCollect = _state.AutoCollectEnabled;
        }
        if (!autoCollect || duration <= 0.01f)
        {
            lock (_toastLock) _coffinToasts.Clear();
            return;
        }

        List<(CoffinToastMsg Msg, double Elapsed)> active;
        long nowTicks = Stopwatch.GetTimestamp();
        double freq = Stopwatch.Frequency;
        lock (_toastLock)
        {
            if (_coffinToasts.Count == 0)
                return;
            _coffinToasts.RemoveAll(t => (nowTicks - t.CreatedTicks) / freq >= duration);
            if (_coffinToasts.Count == 0)
                return;
            active = new List<(CoffinToastMsg, double)>(_coffinToasts.Count);
            foreach (var (msg, ticks) in _coffinToasts)
                active.Add((msg, (nowTicks - ticks) / freq));
        }

        float dispW = ui.State.DisplayWidth > 100f ? ui.State.DisplayWidth : 1280f;
        float dispH = ui.State.DisplayHeight > 100f ? ui.State.DisplayHeight : 720f;

        float baseY = dispH - 165f;
        double fadeWindow = Math.Min(0.5, duration * 0.35);
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var (t, elapsed) = active[i];
            double remaining = duration - elapsed;
            float alpha = fadeWindow > 0.01 && remaining < fadeWindow
                ? Math.Clamp((float)(remaining / fadeWindow), 0f, 1f)
                : 1.0f;
            if (alpha <= 0.01f)
                continue;

            int reverseIdx = active.Count - 1 - i;
            ui.SetNextWindowPos(dispW * 0.5f, baseY - reverseIdx * 34f, OverlayCond.Always, pivotX: 0.5f, pivotY: 1f);
            ui.SetNextWindowBgAlpha(0.88f * alpha);

            int pushed = PushPoeTheme(ui);
            ui.PushStyleVar(OverlayStyleVar.Alpha, alpha);
            try
            {
                var flags = OverlayWindowFlags.NoTitleBar
                    | OverlayWindowFlags.AlwaysAutoResize
                    | OverlayWindowFlags.NoMove
                    | OverlayWindowFlags.NoSavedSettings
                    | OverlayWindowFlags.NoFocusOnAppearing
                    | OverlayWindowFlags.NoMouseInputs;
                ui.BeginWindow($"##necropolis_coffin_toast_{i}", flags);

                var (kind, color) = ResolveTagStyle($"{t.Tag} {t.SummaryText}");
                DrawTagIcon(ui, $"toast_ico_{i}", kind, color);
                ui.SameLine(0f, 8f);
                string cleanSummary = t.SummaryText.Replace('—', '-').Replace('–', '-').Replace("?", "");
                ui.TextColored(PoeGoldText, $"+ Coffin Stored: iLvl {t.ItemLevel} {t.Category} - {cleanSummary}");

                ui.EndWindow();
            }
            finally
            {
                ui.PopStyleVar(7);
                ui.PopStyleColor(pushed);
            }
        }
    }

    void DrawMorgueWindow(IOverlayDraw ui)
    {
        if (_unloading || !_open || _ctx is null || !_ctx.Game.Screens.IsInGame)
        {
            _morgueRect = default;
            return;
        }

        MorgueStateSyncMsg snap;
        lock (_stateLock) snap = _state;

        float dispW = ui.State.DisplayWidth > 100f ? ui.State.DisplayWidth : 1280f;
        float dispH = ui.State.DisplayHeight > 100f ? ui.State.DisplayHeight : 720f;
        float initW = Math.Clamp(dispW * 0.88f, 960f, MathF.Min(1760f, dispW - 24f));
        float initH = Math.Clamp(dispH * 0.85f, 580f, MathF.Min(1080f, dispH - 24f));

        ui.SetNextWindowSize(initW, initH, OverlayCond.FirstUseEver);
        ui.SetNextWindowSizeConstraints(900f, 540f, dispW - 12f, dispH - 12f);
        ui.SetNextWindowBgAlpha(0.98f);

        int pushedColors = PushPoeTheme(ui);
        try
        {
            bool open = _open;
            if (!ui.BeginWindow("Necropolis - Coffin Locker & Morgue###necropolis_morgue_win", ref open))
            {
                ui.EndWindow();
                _open = open;
                _morgueRect = default;
                return;
            }
            _open = open;
            var mPos = ui.GetWindowPos();
            var mSize = ui.GetWindowSize();
            _morgueRect = new WindowRect(mPos.X, mPos.Y, mSize.X, mSize.Y);

            float fontScale = dispW >= 2400f ? 1.06f : (dispW <= 1366f ? 0.95f : 1.0f);
            ui.SetWindowFontScale(fontScale);

            // Top status bar
            ui.TextColored(PoeGoldText, "NECROPOLIS");
            ui.SameLine();
            ui.BadgeChip($"Locker: {snap.LockerCoffins.Count}", OverlayColors.ChipBg, OverlayColors.Text);
            ui.SameLine();
            ui.BadgeChip($"Buried: {snap.BuriedGraves.Count}/64", OverlayColors.ChipOkBg, OverlayColors.Ok);
            ui.SameLine();
            ui.BadgeChip($"Tray: {snap.RewardTray.Count}",
                snap.RewardTray.Count > 0 ? OverlayColors.ChipWarnBg : OverlayColors.ChipBg,
                snap.RewardTray.Count > 0 ? OverlayColors.Warn : OverlayColors.Muted);
            if (!string.IsNullOrWhiteSpace(_lastStatus))
            {
                ui.SameLine();
                ui.TextDisabled($"| {_lastStatus}");
            }

            float fallbackW = MathF.Max(840f, initW - 32f);
            float fallbackH = MathF.Max(420f, initH - 125f);

            // Direct PoE-styled Tab Buttons (zero BeginTabBar/BeginTabItem flicker)
            if (DrawTabButton(ui, "Morgue Craft##poe_tab_craft", active: _activeTab == 0, width: 150f))
                _activeTab = 0;
            ui.SameLine(0f, 6f);
            if (DrawTabButton(ui, $"Coffin Locker ({snap.LockerCoffins.Count})##poe_tab_locker", active: _activeTab == 1, width: 185f))
                _activeTab = 1;
            ui.Separator();

            if (_activeTab == 0)
                DrawMorgueCraftTab(ui, snap, fallbackW, fallbackH);
            else
                DrawCoffinLockerTab(ui, snap, dispW, dispH, fallbackW, fallbackH);

            ui.EndWindow();
        }
        finally
        {
            ui.PopStyleVar(6);
            ui.PopStyleColor(pushedColors);
        }
    }

    static bool DrawTabButton(IOverlayDraw ui, string label, bool active, float width)
    {
        uint bg = active ? OverlayColors.Rgba(72, 52, 26, 255) : OverlayColors.Rgba(24, 21, 25, 240);
        uint bgHover = active ? OverlayColors.Rgba(96, 70, 36, 255) : OverlayColors.Rgba(44, 37, 32, 245);
        uint border = active ? PoeGoldText : OverlayColors.Rgba(82, 64, 40, 180);
        uint text = active ? PoeGoldText : OverlayColors.Rgba(175, 148, 102, 220);

        ui.PushStyleColor(OverlayStyleColor.Button, bg);
        ui.PushStyleColor(OverlayStyleColor.ButtonHovered, bgHover);
        ui.PushStyleColor(OverlayStyleColor.ButtonActive, OverlayColors.Rgba(114, 84, 42, 255));
        ui.PushStyleColor(OverlayStyleColor.Border, border);
        ui.PushStyleColor(OverlayStyleColor.Text, text);
        ui.PushStyleVar(OverlayStyleVar.FrameBorderSize, active ? 1.8f : 1.0f);
        bool clicked = ui.Button(label, width, 30f);
        ui.PopStyleVar();
        ui.PopStyleColor(5);
        return clicked;
    }

    void DrawCoffinLockerTab(IOverlayDraw ui, MorgueStateSyncMsg snap, float dispW, float dispH, float fallbackW, float fallbackH)
    {
        // Top control bar
        bool hasInv = snap.InventoryCoffinCount > 0;
        ui.BeginDisabled(!hasInv);
        if (hasInv)
        {
            ui.PushStyleColor(OverlayStyleColor.Button, PoeCraftBtn);
            ui.PushStyleColor(OverlayStyleColor.ButtonHovered, PoeCraftBtnHover);
        }
        if (ui.Button($"Deposit Coffins from Inv ({snap.InventoryCoffinCount})##tab_deposit", 240f, 30f))
            SendAction(new MorgueCollectMsg(), NecropolisProtocol.MsgCollectFromInventory);
        if (hasInv)
            ui.PopStyleColor(2);
        ui.EndDisabled();

        ui.SameLine(0f, 10f);
        int selCount = _selectedLockerIds.Count;
        ui.BeginDisabled(selCount == 0);
        if (ui.Button($"Take Selected to Inv ({selCount})##tab_take_sel", 210f, 30f))
        {
            SendAction(new MorgueWithdrawMsg(0, [.. _selectedLockerIds]), NecropolisProtocol.MsgWithdrawToInventory);
            _selectedLockerIds.Clear();
        }
        ui.EndDisabled();

        ui.SameLine(0f, 10f);
        if (ui.Button("Clear Sel##tab_clear_sel", 85f, 30f))
            _selectedLockerIds.Clear();

        ui.SameLine(0f, 18f);
        bool autoLoot = snap.AutoCollectEnabled;
        if (ui.Checkbox("Auto-Collect Coffins (Radius)##tab_autoloot", ref autoLoot))
            SendAction(new MorgueSetAutoLootMsg(autoLoot), NecropolisProtocol.MsgSetAutoLoot);

        if (snap.AutoCollectEnabled)
        {
            ui.SameLine(0f, 16f);
            ui.SetNextItemWidth(135f);
            float toastDur = snap.ToastDurationSec;
            if (ui.SliderFloat("Toast Duration (s)##tab_toast_dur", ref toastDur, 0.0f, 10.0f, "%.1f"))
            {
                float snapped = MathF.Round(Math.Clamp(toastDur, 0.0f, 10.0f) * 2f) * 0.5f;
                if (MathF.Abs(snapped - snap.ToastDurationSec) > 0.01f)
                {
                    lock (_stateLock)
                        _state = _state with { ToastDurationSec = snapped };
                    SendAction(new MorgueSetToastDurationMsg(snapped), NecropolisProtocol.MsgSetToastDuration);
                }
            }
        }

        ui.Separator();

        var (rawW, _) = ui.GetContentRegionAvail();
        float availW = rawW >= 300f ? rawW : fallbackW;
        DrawLockerFilters(ui, availW);
        ui.Separator();

        var (rawGridW, remH) = ui.GetContentRegionAvail();
        float scrollH = MathF.Max(180f, remH >= 120f ? remH : fallbackH - 185f);
        var filtered = FilterLockerCoffins(snap.LockerCoffins);

        ui.BeginChild("necro_full_locker_scroll", 0f, scrollH, OverlayChildFlags.Borders);
        if (filtered.Count == 0)
        {
            ui.TextWrapped(snap.LockerCoffins.Count == 0
                ? "Locker is empty. Pick up Filled Coffins on maps or deposit from inventory."
                : "No coffins match the current filters.", OverlayColors.Muted);
        }
        else
        {
            var (innerW, _) = ui.GetContentRegionAvail();
            float gridAvailW = innerW >= 260f ? innerW : MathF.Max(420f, (rawGridW >= 300f ? rawGridW : availW) - 24f);
            float scale = dispW >= 2400f ? 1.15f : (dispW <= 1366f ? 0.92f : 1.0f);
            float spacingX = 8f;
            float targetCellW = MathF.Floor(225f * scale);
            int columns = Math.Max(3, (int)MathF.Floor((gridAvailW + spacingX) / (targetCellW + spacingX)));
            float cellW = MathF.Max(140f, MathF.Floor((gridAvailW - spacingX * (columns - 1) - 14f) / columns));
            float cellH = MathF.Floor(56f * scale);
            int maxModChars = Math.Max(16, (int)((cellW - 34f) / (6.6f * scale)));

            for (int i = 0; i < filtered.Count; i++)
            {
                var c = filtered[i];
                if (i % columns > 0)
                    ui.SameLine(0f, spacingX);

                bool isSelected = _selectedLockerIds.Contains(c.Id);
                uint typeCol = CorpseColor(c.CorpseType);
                var (tagKind, tagColor) = ResolveTagStyle($"{c.ModId} {c.ModText}");

                uint bgCol = isSelected
                    ? OverlayColors.Rgba(58, 44, 24, 248)
                    : OverlayColors.Rgba(22, 20, 26, 238);
                var cell = ui.BeginCanvas($"grid_cell_{c.Id}", cellW, cellH, bgCol);

                uint borderCol = isSelected
                    ? PoeGoldText
                    : (cell.IsHovered ? OverlayColors.Rgba(196, 156, 86, 245) : OverlayColors.Rgba(78, 62, 44, 195));
                ui.CanvasRect(0f, 0f, cellW, cellH, borderCol, filled: false, thickness: isSelected ? 2.0f : 1.1f);

                // Top row: iLvl + Category (+ [BUF])
                string headerLeft = $"iLvl {c.CorpseLevel}";
                ui.CanvasText(8f, 6f, OverlayColors.Text, headerLeft);
                string catText = c.IsAdjacencyBuffer ? $"{c.CorpseType} [BUF]" : c.CorpseType;
                ui.CanvasText(62f, 6f, typeCol, catText);

                // Subtle divider inside cell
                ui.CanvasLine(6f, 24f, cellW - 6f, 24f, OverlayColors.Rgba(64, 54, 42, 140), 1.0f);

                // Bottom row: Vector Tag Icon + Mod summary
                DrawTagIconOnActiveCanvas(ui, 8f, cellH - 22f, tagKind, tagColor);
                string modSummary = TruncateCellText(c.ModText, maxModChars);
                ui.CanvasText(27f, cellH - 22f, isSelected ? PoeGoldText : OverlayColors.Text, modSummary);

                ui.EndCanvas();

                if (cell.IsHovered)
                {
                    ui.BeginTooltip();
                    ui.TextColored(typeCol, $"#{c.Id} | iLvl {c.CorpseLevel} {c.CorpseType} ({c.MonsterName})");
                    DrawTagBadgeAndLabel(ui, $"grid_tt_{c.Id}", $"{c.ModId} {c.ModText}", c.ModText, tagColor);
                    ui.TextDisabled(isSelected
                        ? "Selected - Left-Click to deselect."
                        : "Left-Click to select for withdrawal.");
                    ui.EndTooltip();

                    if (cell.LeftClicked)
                    {
                        if (isSelected) _selectedLockerIds.Remove(c.Id);
                        else _selectedLockerIds.Add(c.Id);
                    }
                }
            }
        }
        ui.EndChild();
    }

    static string TruncateCellText(string text, int maxChars)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxChars)
            return text;
        return maxChars > 3 ? text[..(maxChars - 3)] + "..." : text[..maxChars];
    }

    void DrawMorgueCraftTab(IOverlayDraw ui, MorgueStateSyncMsg snap, float fallbackW, float fallbackH)
    {
        var (rawW, rawH) = ui.GetContentRegionAvail();
        float availW = rawW >= 300f ? rawW : fallbackW;
        float availH = rawH >= 200f ? rawH : fallbackH;
        float bodyH = MathF.Max(360f, availH - 6f);
        float colGap = 12f;
        float usableW = MathF.Max(820f, availW - colGap * 2f);

        float lockerW = MathF.Floor(usableW * 0.27f);
        float centerW = MathF.Floor(usableW * 0.43f);

        // Panel 1: Coffin Locker (Left)
        ui.BeginChild("necro_locker_pane", lockerW, bodyH, OverlayChildFlags.Borders);
        DrawCraftLockerSidebar(ui, snap, lockerW, bodyH);
        ui.EndChild();

        ui.SameLine();

        // Center column: Panel 2 (Graveyard Map) + Panel 4 (Reward Tray)
        ui.BeginChild("necro_center_pane", centerW, bodyH, OverlayChildFlags.None);
        float mapH = MathF.Max(180f, MathF.Floor(bodyH * 0.56f));
        float trayH = MathF.Max(120f, bodyH - mapH - 6f);
        ui.BeginChild("necro_map_pane", 0f, mapH, OverlayChildFlags.Borders);
        DrawGraveyardPanel(ui, snap);
        ui.EndChild();

        ui.BeginChild("necro_tray_pane", 0f, trayH, OverlayChildFlags.Borders);
        DrawRewardTrayPanel(ui, snap);
        ui.EndChild();
        ui.EndChild();

        ui.SameLine();

        // Panel 3: Live Preview & Craft (Right)
        ui.BeginChild("necro_preview_pane", 0f, bodyH, OverlayChildFlags.Borders);
        DrawPreviewPanel(ui, snap);
        ui.EndChild();
    }

    void DrawCraftLockerSidebar(IOverlayDraw ui, MorgueStateSyncMsg snap, float fallbackPaneW, float fallbackBodyH)
    {
        ui.TextColored(PoeGoldText, $"Coffin Locker ({snap.LockerCoffins.Count})");
        ui.Separator();

        var (rawPaneW, _) = ui.GetContentRegionAvail();
        float paneW = rawPaneW >= 180f ? rawPaneW : MathF.Max(200f, fallbackPaneW - 16f);
        float btnW = MathF.Max(80f, (paneW - 8f) * 0.5f);

        if (ui.Button("Collect Inv##necro_collect", btnW, 26f))
            SendAction(new MorgueCollectMsg(), NecropolisProtocol.MsgCollectFromInventory);
        ui.SameLine();
        bool hasSelected = _selectedLockerId > 0 && snap.LockerCoffins.Any(c => c.Id == _selectedLockerId);
        ui.BeginDisabled(!hasSelected);
        if (ui.Button("Take to Inv##necro_take", btnW, 26f))
            SendAction(new MorgueWithdrawMsg(_selectedLockerId), NecropolisProtocol.MsgWithdrawToInventory);
        ui.EndDisabled();

        DrawLockerFilters(ui, paneW);
        ui.Separator();

        var (_, remH) = ui.GetContentRegionAvail();
        float scrollH = MathF.Max(120f, remH >= 100f ? remH : fallbackBodyH - 220f);
        var filtered = FilterLockerCoffins(snap.LockerCoffins);
        ui.BeginChild("necro_locker_scroll", 0f, scrollH, OverlayChildFlags.None);
        if (filtered.Count == 0)
        {
            ui.TextWrapped(snap.LockerCoffins.Count == 0
                ? "Locker is empty. Collect coffins from inventory."
                : "No coffins match the current filters.", OverlayColors.Muted);
        }
        else
        {
            for (int i = 0; i < filtered.Count; i++)
            {
                var c = filtered[i];
                bool selected = c.Id == _selectedLockerId;
                uint typeCol = CorpseColor(c.CorpseType);
                string tag = c.IsAdjacencyBuffer ? " [BUF]" : "";
                string label = $"Lv.{c.CorpseLevel} {c.CorpseType}{tag} - {c.ModText}###lk_{c.Id}";

                var (tagKind, tagColor) = ResolveTagStyle($"{c.ModId} {c.ModText}");
                DrawTagIcon(ui, $"lk_ico_{c.Id}", tagKind, tagColor);
                ui.SameLine(0f, 6f);

                ui.PushStyleColor(OverlayStyleColor.Text, typeCol);
                if (ui.Selectable(label, selected, OverlaySelectableFlags.None))
                    _selectedLockerId = selected ? 0 : c.Id;
                ui.PopStyleColor();

                ui.BeginItemTooltip();
                ui.TextColored(typeCol, $"#{c.Id} | Lv.{c.CorpseLevel} {c.CorpseType} ({c.MonsterName})");
                DrawTagBadgeAndLabel(ui, $"lk_tt_{c.Id}", $"{c.ModId} {c.ModText}", c.ModText, tagColor);
                ui.TextDisabled("Click to select, then click an empty grave slot to bury.");
                ui.EndTooltip();
            }
        }
        ui.EndChild();
    }

    void DrawLockerFilters(IOverlayDraw ui, float availW)
    {
        float wrapW = MathF.Max(200f, availW);

        // 1. Search bar
        ui.SetNextItemWidth(-1f);
        ui.InputText("##necro_search", ref _searchQuery, hint: "Search mod or monster...", maxLength: 96);

        // 2. Row 1: Monster Category
        DrawFilterButtonRow(ui, "cf", CorpseFilters, ref _corpseFilterIndex, wrapW, null);

        // 3. Row 2: Base Affix Tags (independent!)
        DrawFilterButtonRow(ui, "bt", BaseTagFilters, ref _baseTagFilterIndex, wrapW,
            tag => tag == "All" ? null : ResolveTagStyle(TagFilterProbe(tag)).Color);

        // 4. Row 3: Modifier Type (independent of Affix Tag!) + More toggle
        float modRowX = 0f;
        for (int i = 0; i < ModTypeFilters.Length; i++)
        {
            string label = ModTypeFilters[i];
            float estW = label.Length * 7.2f + 16f;
            if (i > 0 && modRowX + estW <= wrapW)
                ui.SameLine(0f, 4f);
            else if (i > 0)
                modRowX = 0f;
            modRowX += estW + 4f;

            bool active = _modTypeFilterIndex == i;
            if (active) ui.PushStyleColor(OverlayStyleColor.Button, PoeHeaderActive);
            if (ui.SmallButton($"{label}##mt_{i}"))
                _modTypeFilterIndex = (active && i != 0) ? 0 : i;
            if (active) ui.PopStyleColor();
        }

        float moreW = 70f;
        if (modRowX + moreW <= wrapW)
            ui.SameLine(0f, 8f);
        bool hasMoreActive = _moreFilterTag != "All";
        if (_moreFiltersExpanded || hasMoreActive)
            ui.PushStyleColor(OverlayStyleColor.Button, PoeHeaderActive);
        string moreLabel = (_moreFiltersExpanded ? "▼ More" : "▶ More") + (hasMoreActive ? $" ({_moreFilterTag})" : "");
        if (ui.SmallButton($"{moreLabel}##necro_more_btn"))
            _moreFiltersExpanded = !_moreFiltersExpanded;
        if (_moreFiltersExpanded || hasMoreActive)
            ui.PopStyleColor();

        // 5. Expandable ▼ More panel
        if (_moreFiltersExpanded)
        {
            ui.BeginChild("necro_more_filters", -1f, 86f, OverlayChildFlags.Borders);
            float innerW = MathF.Max(180f, wrapW - 16f);

            float x = 0f;
            for (int i = 0; i < ExtraTagFilters.Length; i++)
            {
                string tag = ExtraTagFilters[i];
                float estW = tag.Length * 7.2f + 16f;
                if (i > 0 && x + estW <= innerW)
                    ui.SameLine(0f, 4f);
                else if (i > 0)
                    x = 0f;
                x += estW + 4f;

                bool active = _moreFilterTag.Equals(tag, StringComparison.OrdinalIgnoreCase);
                uint tc = ResolveTagStyle(TagFilterProbe(tag)).Color;
                if (active) ui.PushStyleColor(OverlayStyleColor.Button, PoeHeaderActive);
                ui.PushStyleColor(OverlayStyleColor.Text, tc);
                if (ui.SmallButton($"{tag}##ex_{i}"))
                    _moreFilterTag = active ? "All" : tag;
                ui.PopStyleColor();
                if (active) ui.PopStyleColor();
            }

            x = 0f;
            for (int i = 0; i < GlobalCraftFilters.Length; i++)
            {
                string g = GlobalCraftFilters[i];
                float estW = g.Length * 7.2f + 16f;
                if (i > 0 && x + estW <= innerW)
                    ui.SameLine(0f, 4f);
                else if (i > 0)
                    x = 0f;
                x += estW + 4f;

                bool active = _moreFilterTag.Equals(g, StringComparison.OrdinalIgnoreCase);
                if (active) ui.PushStyleColor(OverlayStyleColor.Button, PoeHeaderActive);
                ui.PushStyleColor(OverlayStyleColor.Text, PoeGoldText);
                if (ui.SmallButton($"{g}##gl_{i}"))
                    _moreFilterTag = active ? "All" : g;
                ui.PopStyleColor();
                if (active) ui.PopStyleColor();
            }

            ui.SameLine(0f, 8f);
            if (ui.SmallButton("Reset Filters##necro_reset_filters"))
            {
                _searchQuery = string.Empty;
                _corpseFilterIndex = 0;
                _baseTagFilterIndex = 0;
                _modTypeFilterIndex = 0;
                _moreFilterTag = "All";
            }
            ui.EndChild();
        }
    }

    static void DrawFilterButtonRow(
        IOverlayDraw ui,
        string prefix,
        string[] labels,
        ref int selectedIndex,
        float wrapW,
        Func<string, uint?>? colorResolver)
    {
        float rowX = 0f;
        for (int i = 0; i < labels.Length; i++)
        {
            string label = labels[i];
            float estW = label.Length * 7.2f + 16f;
            if (i > 0 && rowX + estW <= wrapW)
                ui.SameLine(0f, 4f);
            else if (i > 0)
                rowX = 0f;
            rowX += estW + 4f;

            bool active = selectedIndex == i;
            uint? col = colorResolver?.Invoke(label);
            if (active) ui.PushStyleColor(OverlayStyleColor.Button, PoeHeaderActive);
            if (col is uint c) ui.PushStyleColor(OverlayStyleColor.Text, c);

            if (ui.SmallButton($"{label}##{prefix}_{i}"))
                selectedIndex = (active && i != 0) ? 0 : i;

            if (col.HasValue) ui.PopStyleColor();
            if (active) ui.PopStyleColor();
        }
    }

    List<MorgueLockerItemDto> FilterLockerCoffins(List<MorgueLockerItemDto> coffins)
    {
        string activeCat = CorpseFilters[_corpseFilterIndex];
        string activeBaseTag = BaseTagFilters[_baseTagFilterIndex];
        string activeModType = ModTypeFilters[_modTypeFilterIndex];
        string activeMore = _moreFilterTag;

        var filtered = new List<MorgueLockerItemDto>(coffins.Count);
        foreach (var c in coffins)
        {
            if (activeCat != "All" && !c.CorpseType.Equals(activeCat, StringComparison.OrdinalIgnoreCase))
                continue;
            if (activeBaseTag != "All" && !MatchesTagFilter(c, activeBaseTag))
                continue;
            if (activeModType != "All" && !MatchesModTypeFilter(c, activeModType))
                continue;
            if (activeMore != "All" && !MatchesMoreFilter(c, activeMore))
                continue;
            if (!string.IsNullOrWhiteSpace(_searchQuery))
            {
                bool match = c.ModText.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase)
                    || c.ModId.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase)
                    || c.MonsterName.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase);
                if (!match)
                    continue;
            }
            filtered.Add(c);
        }
        return filtered;
    }

    static string TagFilterProbe(string tagName) => tagName switch
    {
        "Defence" or "Def" => "defences",
        "Resistance" or "Res" => "resistance",
        "Attribute" or "Attr" => "attribute",
        _ => tagName,
    };

    static bool MatchesTagFilter(MorgueLockerItemDto c, string tagFilter)
    {
        string text = $"{c.ModId} {c.ModText}";
        var (kind, _) = ResolveTagStyle(text);
        return tagFilter switch
        {
            "Life" => kind == TagKind.Life,
            "Mana" => kind == TagKind.Mana,
            "Speed" => kind == TagKind.Speed,
            "Crit" => kind == TagKind.Critical,
            "Fire" => kind == TagKind.Fire,
            "Cold" => kind == TagKind.Cold,
            "Lightning" => kind == TagKind.Lightning,
            "Chaos" => kind == TagKind.Chaos,
            "Physical" => kind == TagKind.Physical,
            "Defence" or "Def" => kind == TagKind.Defences,
            "Resistance" or "Res" => kind == TagKind.Resistance,
            "Attribute" or "Attr" => kind == TagKind.Attribute,
            "Gem" => kind == TagKind.Gem,
            "Caster" => kind == TagKind.Caster,
            "Attack" => kind == TagKind.Attack,
            "Minion" => kind == TagKind.Minion,
            "Elemental" => kind == TagKind.Elemental,
            _ => true,
        };
    }

    static bool MatchesModTypeFilter(MorgueLockerItemDto c, string modType)
    {
        string text = $"{c.ModId} {c.ModText}";
        return modType switch
        {
            "More" => ContainsAny(text, "More", "ModWeighting") && !ContainsAny(text, "Rarer", "Scarcer"),
            "Rarer" => ContainsAny(text, "Rarer"),
            "Tier" => ContainsAny(text, "Tier", "TierRating", "ModTier"),
            "Cond" => ContainsAny(text, "Condens"),
            _ => true,
        };
    }

    static bool MatchesMoreFilter(MorgueLockerItemDto c, string filter)
    {
        if (filter is "Resistance" or "Attribute" or "Gem" or "Caster" or "Attack" or "Minion" or "Elemental")
            return MatchesTagFilter(c, filter);

        string text = $"{c.ModId} {c.ModText}";
        return filter switch
        {
            "Mirror" => ContainsAny(text, "Mirror"),
            "Fracture" => ContainsAny(text, "Fracture"),
            "Split" => ContainsAny(text, "Split"),
            "Copy" => ContainsAny(text, "Copy", "AdditionalItem"),
            "Unique" => ContainsAny(text, "Unique", "Perandus", "Phrecia", "Veruso", "Nevalius", "Grattus"),
            "Quality" => ContainsAny(text, "Quality"),
            "Explicit" => ContainsAny(text, "Explicit", "AdditionalExplicit"),
            "Adjacent" => c.IsAdjacencyBuffer || ContainsAny(text, "Adjacent", "RowEffect", "ColumnEffect", "CorpseEffect"),
            "Base" => ContainsAny(text, "Base", "RequiresStr", "RequiresDex", "RequiresInt", "Socket", "Link", "Influence"),
            _ => true,
        };
    }

    void DrawGraveyardPanel(IOverlayDraw ui, MorgueStateSyncMsg snap)
    {
        ui.TextColored(PoeGoldText, $"Graveyard Map (14x7, {snap.BuriedGraves.Count}/64)");
        ui.Separator();

        if (ui.Button("Smart Auto-Layout##necro_autobury", 150f, 25f))
            SendAction(new MorgueAutoBuryMsg(64), NecropolisProtocol.MsgAutoBury);
        ui.SameLine();
        ui.BeginDisabled(snap.BuriedGraves.Count == 0);
        if (ui.Button("Clear All##necro_clear", 90f, 25f))
            SendAction(new MorgueUnburyMsg(-1), NecropolisProtocol.MsgUnburyCoffin);
        ui.EndDisabled();
        ui.SameLine();
        if (_selectedLockerId > 0)
        {
            var sel = snap.LockerCoffins.FirstOrDefault(c => c.Id == _selectedLockerId);
            ui.TextColored(PoeGoldText, sel is not null ? $"Selected: #{sel.Id} Lv.{sel.CorpseLevel}" : "Selected: Auto");
        }
        else
        {
            ui.TextDisabled("LMB: Bury | RMB: Unbury");
        }

        var buriedMap = new Dictionary<int, MorgueGraveDto>(snap.BuriedGraves.Count);
        foreach (var g in snap.BuriedGraves)
            buriedMap[g.SlotId] = g;

        var bufferSet = new HashSet<int>();
        foreach (var g in snap.BuriedGraves)
        {
            if (g.ModId.Contains("Adjacent", StringComparison.OrdinalIgnoreCase) ||
                g.ModId.Contains("RowEffect", StringComparison.OrdinalIgnoreCase) ||
                g.ModId.Contains("ColumnEffect", StringComparison.OrdinalIgnoreCase) ||
                g.ModText.Contains("Adjacent", StringComparison.OrdinalIgnoreCase))
            {
                bufferSet.Add(g.SlotId);
            }
        }

        var (availW, availH) = ui.GetContentRegionAvail();
        float canvasW = MathF.Max(260f, availW);
        float canvasH = MathF.Max(160f, availH - 2f);

        var canvas = ui.BeginCanvas("necro_graveyard_canvas", canvasW, canvasH, OverlayColors.Rgba(10, 10, 14));

        float pad = 8f;
        float cellW = (canvasW - pad * 2f) / GridWidth;
        float cellH = (canvasH - pad * 2f) / GridHeight;
        float boxW = MathF.Max(14f, cellW - 5f);
        float boxH = MathF.Max(14f, cellH - 5f);

        int newHovered = -1;
        for (int i = 0; i < Slots.Length; i++)
        {
            var s = Slots[i];
            float x0 = pad + s.X * cellW + (cellW - boxW) * 0.5f;
            float y0 = pad + s.Y * cellH + (cellH - boxH) * 0.5f;
            if (canvas.IsHovered &&
                canvas.MouseX >= x0 && canvas.MouseX <= x0 + boxW &&
                canvas.MouseY >= y0 && canvas.MouseY <= y0 + boxH)
            {
                newHovered = s.SlotId;
                break;
            }
        }
        _hoveredSlotId = newHovered;

        HashSet<int>? hoveredAdj = _hoveredSlotId >= 0 ? [.. Slots[_hoveredSlotId].AdjacentSlotIds] : null;

        // Draw adjacency paths
        foreach (var (a, b) in Edges)
        {
            var sa = Slots[a];
            var sb = Slots[b];
            float ax = pad + sa.X * cellW + cellW * 0.5f;
            float ay = pad + sa.Y * cellH + cellH * 0.5f;
            float bx = pad + sb.X * cellW + cellW * 0.5f;
            float by = pad + sb.Y * cellH + cellH * 0.5f;

            bool isHighlighted = _hoveredSlotId == a || _hoveredSlotId == b;
            bool bothOccupied = buriedMap.ContainsKey(a) && buriedMap.ContainsKey(b);
            uint lineCol = isHighlighted
                ? PoeGoldText
                : (bothOccupied ? OverlayColors.Rgba(148, 118, 68, 220) : OverlayColors.Rgba(52, 48, 44, 170));
            ui.CanvasLine(ax, ay, bx, by, lineCol, isHighlighted ? 2.4f : 1.3f);
        }

        // Draw 64 grave slots
        for (int i = 0; i < Slots.Length; i++)
        {
            var s = Slots[i];
            float x0 = pad + s.X * cellW + (cellW - boxW) * 0.5f;
            float y0 = pad + s.Y * cellH + (cellH - boxH) * 0.5f;
            float x1 = x0 + boxW;
            float y1 = y0 + boxH;

            bool occupied = buriedMap.TryGetValue(s.SlotId, out var grave);
            bool isBuf = occupied && bufferSet.Contains(s.SlotId);
            bool isHov = s.SlotId == _hoveredSlotId;
            bool isAdj = hoveredAdj?.Contains(s.SlotId) == true;

            uint fillCol = occupied
                ? CorpseFillColor(grave!.CorpseType)
                : OverlayColors.Rgba(22, 22, 28, 240);
            uint borderCol = isHov
                ? PoeGoldText
                : (isAdj ? OverlayColors.Accent : (isBuf ? OverlayColors.Ok : (occupied ? CorpseColor(grave!.CorpseType) : OverlayColors.Rgba(74, 64, 52, 200))));

            ui.CanvasRect(x0, y0, x1, y1, fillCol, filled: true);
            ui.CanvasRect(x0, y0, x1, y1, borderCol, filled: false, thickness: isHov || isAdj || isBuf ? 2.1f : 1.1f);

            if (isBuf)
                ui.CanvasCircle(x1 - 4f, y0 + 4f, 2.5f, OverlayColors.Ok, filled: true);

            string shortTxt = occupied ? $"{grave!.CorpseLevel}" : $"{s.SlotId}";
            uint txtCol = occupied ? OverlayColors.Text : OverlayColors.Muted;
            ui.CanvasText(x0 + 3f, y0 + (boxH - 14f) * 0.5f, txtCol, shortTxt);

            if (isHov)
            {
                if (canvas.LeftClicked && !occupied)
                    SendAction(new MorgueBuryMsg(s.SlotId, _selectedLockerId), NecropolisProtocol.MsgBuryCoffin);
                else if (canvas.RightClicked && occupied)
                    SendAction(new MorgueUnburyMsg(s.SlotId), NecropolisProtocol.MsgUnburyCoffin);
            }
        }

        ui.EndCanvas();

        if (_hoveredSlotId >= 0)
        {
            ui.BeginTooltip();
            var node = Slots[_hoveredSlotId];
            if (buriedMap.TryGetValue(_hoveredSlotId, out var g))
            {
                ui.TextColored(CorpseColor(g.CorpseType), $"Grave #{g.SlotId} ({node.X},{node.Y}) - Lv.{g.CorpseLevel} {g.CorpseType}");
                ui.TextDisabled($"Monster: {g.MonsterName}");
                var (_, ttColor) = ResolveTagStyle($"{g.ModId} {g.ModText}");
                DrawTagBadgeAndLabel(ui, $"gr_tt_{g.SlotId}", $"{g.ModId} {g.ModText}", g.ModText, ttColor);
                uint multCol = g.EffectMultiplier > 1.001 ? OverlayColors.Ok : OverlayColors.Muted;
                ui.TextColored(multCol, $"Neighbor Effect Multiplier: x{g.EffectMultiplier:0.00}");
                ui.TextDisabled("Right-click to unbury back to Locker.");
            }
            else
            {
                ui.TextColored(PoeGoldText, $"Empty Grave #{node.SlotId} ({node.X},{node.Y})");
                ui.TextDisabled($"Adjacent graves: {node.AdjacentSlotIds.Count}");
                ui.TextDisabled("Left-click to bury selected (or first) coffin.");
            }
            ui.EndTooltip();
        }
    }

    void DrawPreviewPanel(IOverlayDraw ui, MorgueStateSyncMsg snap)
    {
        ui.TextColored(PoeGoldText, "Live Preview & Craft");
        ui.Separator();

        if (snap.AvailableArchetypes.Count > 0)
        {
            ui.SetNextItemWidth(-1f);
            int idx = Math.Clamp(_selectedArchetypeIndex, 0, snap.AvailableArchetypes.Count - 1);
            if (ui.Combo("##necro_arch", ref idx, snap.AvailableArchetypes))
            {
                _selectedArchetypeIndex = idx;
                RequestState(snap.AvailableArchetypes[idx]);
            }
        }

        bool canCraft = snap.BuriedGraves.Count > 0 && snap.RewardTray.Count == 0;
        ui.BeginDisabled(!canCraft);
        ui.PushStyleColor(OverlayStyleColor.Button, PoeCraftBtn);
        ui.PushStyleColor(OverlayStyleColor.ButtonHovered, PoeCraftBtnHover);
        if (ui.Button("CRAFT ITEM##necro_craft_btn", -1f, 34f))
        {
            string? arch = snap.AvailableArchetypes.ElementAtOrDefault(_selectedArchetypeIndex);
            SendAction(new MorgueCraftMsg(arch), NecropolisProtocol.MsgExecuteCraft);
        }
        ui.PopStyleColor(2);
        ui.EndDisabled();

        if (snap.RewardTray.Count > 0)
            ui.TextWrapped("Claim items from Reward Tray first!", OverlayColors.Warn);
        else if (snap.BuriedGraves.Count == 0)
            ui.TextWrapped("Bury at least 1 coffin to preview & craft.", OverlayColors.Muted);

        ui.Separator();

        var p = snap.Preview;
        if (p is null)
            return;

        ui.BeginChild("necro_preview_scroll", 0f, 0f, OverlayChildFlags.None);

        ui.TextWrapped($"Target: {p.TargetCraftItemTypeName}", PoeGoldText);
        ui.TextWrapped($"Final iLvl: {p.FinalItemLevel} (Avg Corpse Lv.{p.AverageCorpseLevel})", OverlayColors.Text);

        string tierHint = p.GlobalTierRating > 0
            ? $"Tier Rating: +{p.GlobalTierRating:0.#} (removes low-tier mods)"
            : "Tier Rating: +0 (all tiers possible)";
        ui.TextWrapped(tierHint, p.GlobalTierRating > 0 ? OverlayColors.Ok : OverlayColors.Muted);

        ui.SeparatorText("Top-5 Probable Bases");
        if (p.TopBases.Count == 0)
        {
            ui.TextDisabled("No matching base types.");
        }
        else
        {
            ui.PushStyleColor(OverlayStyleColor.PlotHistogram, OverlayColors.Rgba(176, 132, 54, 230));
            foreach (var b in p.TopBases)
            {
                float frac = Math.Clamp((float)(b.ProbabilityPct / 100.0), 0f, 1f);
                ui.ProgressBar(frac, -1f, 18f, $"{b.Name} ({b.ProbabilityPct:0.#}%)");
            }
            ui.PopStyleColor();
        }

        // Active Craft Modifiers (only non-zero effects)
        var activeMods = new List<(string Text, uint Color)>();
        if (p.GlobalTierRating > 0)
            activeMods.Add(($"+{p.GlobalTierRating:0.#} Global Tier Rating", OverlayColors.Ok));
        foreach (var t in p.TagEffects.Where(t => t.TierRating > 0.01))
            activeMods.Add(($"+{t.TierRating:0.#} {TitleCase(t.Tag)} Tier Rating", OverlayColors.Ok));
        if (p.ExplicitModDelta != 0)
            activeMods.Add(($"{p.ExplicitModDelta:+#;-#;0} Explicit Modifiers", p.ExplicitModDelta > 0 ? OverlayColors.Ok : OverlayColors.Warn));
        if (p.QualityBonus > 0)
            activeMods.Add(($"+{p.QualityBonus}% Quality", OverlayColors.Ok));
        if (p.FractureChancePct > 0)
            activeMods.Add(($"{p.FractureChancePct:0.#}% Chance to Fracture", PoeGoldText));
        if (p.SplitChancePct > 0)
            activeMods.Add(($"{p.SplitChancePct:0.#}% Chance to Split", OverlayColors.Accent));
        if (p.MirrorChancePct > 0)
            activeMods.Add(($"{p.MirrorChancePct:0.#}% Chance to Mirror", OverlayColors.Accent));
        if (p.AdditionalCopyChancePct > 0)
            activeMods.Add(($"{p.AdditionalCopyChancePct:0.#}% Additional Copy", OverlayColors.Accent));
        if (p.UniqueCraftChancePct > 0)
            activeMods.Add(($"{p.UniqueCraftChancePct:0.#}% Unique Chance{(p.UniqueFamily is not null ? $" ({p.UniqueFamily})" : "")}", PoeGoldText));
        if (p.AddShaperOrElderInfluence)
            activeMods.Add(("Adds Shaper or Elder Influence", OverlayColors.Warn));
        if (p.AddConquerorInfluence)
            activeMods.Add(("Adds Conqueror Influence", OverlayColors.Warn));
        if (p.CorruptItem)
            activeMods.Add(($"Corrupts Item ({p.CorruptedImplicitChancePct:0.#}% Implicit)", OverlayColors.Bad));
        if (Math.Abs(p.PrefixWeightBonusPct) > 0.01)
            activeMods.Add(($"{p.PrefixWeightBonusPct:+#;-#;0}% Prefix Weighting", OverlayColors.Ok));
        if (Math.Abs(p.SuffixWeightBonusPct) > 0.01)
            activeMods.Add(($"{p.SuffixWeightBonusPct:+#;-#;0}% Suffix Weighting", OverlayColors.Ok));
        if (p.ExplicitValueRerolls > 0)
            activeMods.Add(($"Reroll Explicit Values {p.ExplicitValueRerolls} Times (Keep Best)", OverlayColors.Ok));
        if (p.BaseDefenceRerolls > 0)
            activeMods.Add(($"Reroll Base Defences {p.BaseDefenceRerolls} Times", OverlayColors.Ok));
        if (p.ImplicitRerolls > 0)
            activeMods.Add(($"Reroll Implicits {p.ImplicitRerolls} Times", OverlayColors.Ok));
        if (p.SocketRerolls > 0)
            activeMods.Add(($"Reroll Sockets {p.SocketRerolls} Times", OverlayColors.Ok));
        if (p.LinkRerolls > 0)
            activeMods.Add(($"Reroll Links {p.LinkRerolls} Times", OverlayColors.Ok));
        if (p.MinLinkedSockets > 0)
            activeMods.Add(($"Minimum {p.MinLinkedSockets} Linked Sockets", OverlayColors.Accent));
        if (p.RollBaseHigherLevelCount > 0)
            activeMods.Add(($"Roll Base {p.RollBaseHigherLevelCount} Times for Highest Level", OverlayColors.Ok));
        if (p.SpecialEffects is { Count: > 0 })
        {
            foreach (string eff in p.SpecialEffects)
                activeMods.Add((eff, OverlayColors.Accent));
        }

        if (activeMods.Count > 0)
        {
            ui.SeparatorText("Active Craft Modifiers");
            foreach (var (txt, col) in activeMods)
                ui.TextWrapped(txt, col);
        }

        var activeTagWeights = p.TagEffects
            .Where(t => Math.Abs(t.WeightBonusPct) > 0.01 || Math.Abs(t.CondensingPct) > 0.01)
            .OrderByDescending(t => t.WeightBonusPct)
            .ToList();

        if (activeTagWeights.Count > 0)
        {
            ui.SeparatorText("Tag Multipliers");
            foreach (var t in activeTagWeights)
            {
                uint col = t.WeightBonusPct >= 0 ? OverlayColors.Ok : OverlayColors.Bad;
                var parts = new List<string>();
                if (Math.Abs(t.WeightBonusPct) > 0.01)
                    parts.Add(t.WeightBonusPct >= 0 ? $"+{t.WeightBonusPct:0.#}% More" : $"{t.WeightBonusPct:0.#}% Scarcer");
                if (t.CondensingPct > 0.01)
                    parts.Add($"{t.CondensingPct:0.#}% Scarcer {TitleCase(t.Tag)} Modifiers");
                DrawTagBadgeAndLabel(ui, $"pv_tag_{t.Tag}", t.Tag, $"{TitleCase(t.Tag)}: {string.Join(" | ", parts)}", col);
            }
        }

        ui.EndChild();
    }

    void DrawRewardTrayPanel(IOverlayDraw ui, MorgueStateSyncMsg snap)
    {
        ui.TextColored(PoeGoldText, $"Reward Tray ({snap.RewardTray.Count})");
        ui.SameLine();
        ui.BeginDisabled(snap.RewardTray.Count == 0);
        if (ui.SmallButton("Claim All##necro_claim_all"))
            SendAction(new MorgueClaimMsg(0), NecropolisProtocol.MsgClaimReward);
        ui.EndDisabled();
        ui.Separator();

        if (snap.RewardTray.Count == 0)
        {
            ui.TextWrapped("Crafted items (including Split / Mirrored / Additional Copies) appear here.", OverlayColors.Muted);
            return;
        }

        ui.BeginChild("necro_tray_scroll", 0f, 0f, OverlayChildFlags.None);
        foreach (var item in snap.RewardTray)
        {
            uint rCol = RarityColor(item.Rarity);
            string namePart = item.Name.Equals(item.BaseName, StringComparison.OrdinalIgnoreCase)
                ? item.BaseName
                : $"{item.Name} ({item.BaseName})";
            string classPart = string.IsNullOrWhiteSpace(item.ItemClass) ? item.Rarity : $"{item.Rarity} {item.ItemClass}";
            string flags = $"{(item.FracturedCount > 0 ? $" [Frac:{item.FracturedCount}]" : "")}{(item.Split ? " [Split]" : "")}{(item.Mirrored ? " [Mirrored]" : "")}{(item.Corrupted ? " [Corrupted]" : "")}";

            if (ui.SmallButton($"Claim##claim_{item.Id}"))
                SendAction(new MorgueClaimMsg(item.Id), NecropolisProtocol.MsgClaimReward);
            ui.SameLine();
            ui.TextWrapped($"{namePart} - {classPart} | iLvl {item.ItemLevel} | Quality {item.Quality}%{flags}", rCol);

            if (item.Mods.Count > 0)
            {
                ui.Indent(14f);
                foreach (var mod in item.Mods)
                {
                    uint modCol = mod.Contains("[Fractured]", StringComparison.Ordinal)
                        ? PoeGoldText
                        : (mod.StartsWith("[I]", StringComparison.Ordinal) ? OverlayColors.Accent : OverlayColors.Text);
                    ui.TextWrapped(mod, modCol);
                }
                ui.Unindent(14f);
            }
            ui.Separator();
        }
        ui.EndChild();
    }

    enum TagKind
    {
        Cold, Fire, Lightning, Chaos, Life, Mana, Speed, Critical,
        Defences, Physical, Resistance, Attribute, Gem, Caster, Attack, Minion, Elemental, Special
    }

    static (TagKind Kind, uint Color) ResolveTagStyle(string text)
    {
        if (ContainsAny(text, "cold", "freeze", "chill"))
            return (TagKind.Cold, OverlayColors.Rgba(120, 215, 255));
        if (ContainsAny(text, "fire", "ignite", "burn"))
            return (TagKind.Fire, OverlayColors.Rgba(255, 120, 55));
        if (ContainsAny(text, "lightning", "shock"))
            return (TagKind.Lightning, OverlayColors.Rgba(255, 230, 75));
        if (ContainsAny(text, "chaos", "poison"))
            return (TagKind.Chaos, OverlayColors.Rgba(205, 105, 245));
        if (ContainsAny(text, "life", "regen"))
            return (TagKind.Life, OverlayColors.Rgba(235, 70, 75));
        if (ContainsAny(text, "mana"))
            return (TagKind.Mana, OverlayColors.Rgba(85, 150, 255));
        if (ContainsAny(text, "speed"))
            return (TagKind.Speed, OverlayColors.Rgba(80, 225, 205));
        if (ContainsAny(text, "crit"))
            return (TagKind.Critical, OverlayColors.Rgba(255, 205, 65));
        if (ContainsAny(text, "defenc", "defens", "armour", "evasion", "energy_shield"))
            return (TagKind.Defences, OverlayColors.Rgba(175, 195, 215));
        if (ContainsAny(text, "physical", "phys"))
            return (TagKind.Physical, OverlayColors.Rgba(210, 165, 115));
        if (ContainsAny(text, "resistance", "resist"))
            return (TagKind.Resistance, OverlayColors.Rgba(140, 210, 130));
        if (ContainsAny(text, "attribute", "attr"))
            return (TagKind.Attribute, OverlayColors.Rgba(225, 175, 95));
        if (ContainsAny(text, "gem"))
            return (TagKind.Gem, OverlayColors.Rgba(95, 215, 180));
        if (ContainsAny(text, "caster", "spell"))
            return (TagKind.Caster, OverlayColors.Rgba(145, 135, 250));
        if (ContainsAny(text, "attack"))
            return (TagKind.Attack, OverlayColors.Rgba(235, 115, 90));
        if (ContainsAny(text, "minion"))
            return (TagKind.Minion, OverlayColors.Rgba(155, 215, 145));
        if (ContainsAny(text, "elemental", "ele"))
            return (TagKind.Elemental, OverlayColors.Rgba(130, 220, 240));
        return (TagKind.Special, PoeGoldText);
    }

    static bool ContainsAny(string haystack, params string[] needles)
    {
        foreach (string n in needles)
        {
            if (haystack.Contains(n, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    static void DrawTagBadgeAndLabel(IOverlayDraw ui, string id, string tagOrText, string label, uint? textColorOverride = null)
    {
        var (kind, color) = ResolveTagStyle(tagOrText);
        DrawTagIcon(ui, id, kind, color);
        ui.SameLine(0f, 6f);
        ui.TextWrapped(label, textColorOverride ?? color);
    }

    static void DrawTagIcon(IOverlayDraw ui, string id, TagKind kind, uint color)
    {
        ui.BeginCanvas(id, 14f, 14f, 0u);
        DrawTagIconOnActiveCanvas(ui, 0f, 0f, kind, color);
        ui.EndCanvas();
    }

    static void DrawTagIconOnActiveCanvas(IOverlayDraw ui, float ox, float oy, TagKind kind, uint color)
    {
        switch (kind)
        {
            case TagKind.Cold:
                ui.CanvasLine(ox + 7f, oy + 1f, ox + 7f, oy + 13f, color, 1.4f);
                ui.CanvasLine(ox + 1f, oy + 7f, ox + 13f, oy + 7f, color, 1.4f);
                ui.CanvasLine(ox + 2.5f, oy + 2.5f, ox + 11.5f, oy + 11.5f, color, 1.2f);
                ui.CanvasLine(ox + 11.5f, oy + 2.5f, ox + 2.5f, oy + 11.5f, color, 1.2f);
                break;
            case TagKind.Fire:
                ui.CanvasTriangle(ox + 7f, oy + 1f, ox + 2f, oy + 12f, ox + 12f, oy + 12f, color, filled: true);
                ui.CanvasCircle(ox + 7f, oy + 10f, 2.4f, OverlayColors.Rgba(255, 220, 120), filled: true);
                break;
            case TagKind.Lightning:
                ui.CanvasLine(ox + 9f, oy + 1f, ox + 4f, oy + 7f, color, 1.8f);
                ui.CanvasLine(ox + 4f, oy + 7f, ox + 9f, oy + 7f, color, 1.8f);
                ui.CanvasLine(ox + 9f, oy + 7f, ox + 5f, oy + 13f, color, 1.8f);
                break;
            case TagKind.Chaos:
                ui.CanvasCircle(ox + 7f, oy + 7f, 4.5f, color, filled: false, thickness: 1.5f);
                ui.CanvasLine(ox + 3f, oy + 3f, ox + 11f, oy + 11f, color, 1.3f);
                ui.CanvasLine(ox + 11f, oy + 3f, ox + 3f, oy + 11f, color, 1.3f);
                break;
            case TagKind.Life:
                ui.CanvasRect(ox + 5.5f, oy + 2f, ox + 8.5f, oy + 12f, color, filled: true);
                ui.CanvasRect(ox + 2f, oy + 5.5f, ox + 12f, oy + 8.5f, color, filled: true);
                break;
            case TagKind.Mana:
                ui.CanvasCircle(ox + 7f, oy + 7f, 5f, color, filled: true);
                ui.CanvasCircle(ox + 5.5f, oy + 5.5f, 1.6f, OverlayColors.Rgba(210, 235, 255), filled: true);
                break;
            case TagKind.Speed:
                ui.CanvasLine(ox + 2f, oy + 3f, ox + 7f, oy + 7f, color, 1.6f);
                ui.CanvasLine(ox + 7f, oy + 7f, ox + 2f, oy + 11f, color, 1.6f);
                ui.CanvasLine(ox + 7f, oy + 3f, ox + 12f, oy + 7f, color, 1.6f);
                ui.CanvasLine(ox + 12f, oy + 7f, ox + 7f, oy + 11f, color, 1.6f);
                break;
            case TagKind.Critical:
                ui.CanvasLine(ox + 7f, oy + 1f, ox + 7f, oy + 13f, color, 1.5f);
                ui.CanvasLine(ox + 1f, oy + 7f, ox + 13f, oy + 7f, color, 1.5f);
                ui.CanvasCircle(ox + 7f, oy + 7f, 2.5f, color, filled: true);
                break;
            case TagKind.Defences:
                ui.CanvasRect(ox + 3f, oy + 2f, ox + 11f, oy + 8f, color, filled: true);
                ui.CanvasTriangle(ox + 3f, oy + 8f, ox + 11f, oy + 8f, ox + 7f, oy + 13f, color, filled: true);
                break;
            case TagKind.Physical:
                ui.CanvasLine(ox + 3f, oy + 11f, ox + 11f, oy + 3f, color, 2.0f);
                ui.CanvasLine(ox + 3f, oy + 8f, ox + 6f, oy + 11f, color, 1.6f);
                break;
            case TagKind.Resistance:
                ui.CanvasTriangle(ox + 7f, oy + 1f, ox + 2f, oy + 7f, ox + 12f, oy + 7f, color, filled: true);
                ui.CanvasTriangle(ox + 2f, oy + 7f, ox + 12f, oy + 7f, ox + 7f, oy + 13f, color, filled: true);
                break;
            case TagKind.Attribute:
                ui.CanvasCircle(ox + 7f, oy + 3.5f, 2.1f, OverlayColors.Rgba(235, 90, 90), filled: true);
                ui.CanvasCircle(ox + 3.5f, oy + 10f, 2.1f, OverlayColors.Rgba(100, 220, 110), filled: true);
                ui.CanvasCircle(ox + 10.5f, oy + 10f, 2.1f, OverlayColors.Rgba(95, 165, 255), filled: true);
                break;
            case TagKind.Gem:
                ui.CanvasTriangle(ox + 7f, oy + 1.5f, ox + 2.5f, oy + 7f, ox + 11.5f, oy + 7f, color, filled: false);
                ui.CanvasTriangle(ox + 2.5f, oy + 7f, ox + 11.5f, oy + 7f, ox + 7f, oy + 12.5f, color, filled: false);
                break;
            case TagKind.Caster:
                ui.CanvasCircle(ox + 9.5f, oy + 4.5f, 2.8f, color, filled: true);
                ui.CanvasLine(ox + 2.5f, oy + 11.5f, ox + 8f, oy + 6f, color, 1.6f);
                break;
            case TagKind.Attack:
                ui.CanvasLine(ox + 2.5f, oy + 11.5f, ox + 11.5f, oy + 2.5f, color, 1.6f);
                ui.CanvasLine(ox + 2.5f, oy + 2.5f, ox + 11.5f, oy + 11.5f, color, 1.6f);
                break;
            case TagKind.Minion:
                ui.CanvasCircle(ox + 7f, oy + 6f, 4f, color, filled: false, thickness: 1.5f);
                ui.CanvasCircle(ox + 5.5f, oy + 5.5f, 1f, color, filled: true);
                ui.CanvasCircle(ox + 8.5f, oy + 5.5f, 1f, color, filled: true);
                ui.CanvasRect(ox + 5f, oy + 10f, ox + 9f, oy + 12.5f, color, filled: true);
                break;
            case TagKind.Elemental:
                ui.CanvasCircle(ox + 7f, oy + 4f, 2.2f, OverlayColors.Rgba(255, 120, 55), filled: true);
                ui.CanvasCircle(ox + 4f, oy + 9.5f, 2.2f, OverlayColors.Rgba(120, 215, 255), filled: true);
                ui.CanvasCircle(ox + 10f, oy + 9.5f, 2.2f, OverlayColors.Rgba(255, 230, 75), filled: true);
                break;
            default:
                ui.CanvasTriangle(ox + 7f, oy + 2f, ox + 2f, oy + 7f, ox + 12f, oy + 7f, color, filled: true);
                ui.CanvasTriangle(ox + 2f, oy + 7f, ox + 12f, oy + 7f, ox + 7f, oy + 12f, color, filled: true);
                break;
        }
    }

    static string TitleCase(string s) =>
        string.IsNullOrWhiteSpace(s) ? s : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s);

    static uint CorpseColor(string type) => type.ToLowerInvariant() switch
    {
        "undead" => OverlayColors.Rgba(110, 220, 170),
        "demon" => OverlayColors.Rgba(240, 105, 95),
        "beast" => OverlayColors.Rgba(235, 175, 85),
        "construct" => OverlayColors.Rgba(125, 185, 235),
        "humanoid" => OverlayColors.Rgba(235, 215, 130),
        "eldritch" => OverlayColors.Rgba(195, 125, 240),
        _ => OverlayColors.Text,
    };

    static uint CorpseFillColor(string type) => type.ToLowerInvariant() switch
    {
        "undead" => OverlayColors.Rgba(24, 62, 48, 240),
        "demon" => OverlayColors.Rgba(68, 26, 26, 240),
        "beast" => OverlayColors.Rgba(66, 48, 22, 240),
        "construct" => OverlayColors.Rgba(28, 48, 68, 240),
        "humanoid" => OverlayColors.Rgba(64, 58, 30, 240),
        "eldritch" => OverlayColors.Rgba(54, 30, 72, 240),
        _ => OverlayColors.Rgba(40, 44, 52, 240),
    };

    static uint RarityColor(string rarity) => rarity.ToLowerInvariant() switch
    {
        "unique" => OverlayColors.Rgba(235, 130, 55),
        "rare" => OverlayColors.Rgba(255, 225, 110),
        "magic" => OverlayColors.Rgba(130, 165, 255),
        _ => OverlayColors.Text,
    };
}
