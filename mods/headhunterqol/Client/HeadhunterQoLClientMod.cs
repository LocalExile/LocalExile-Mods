using System.Buffers;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.HeadhunterQoL.Client;

/// <summary>
/// LECE client plugin for <c>headhunterqol</c>. Alt+H toggles a panel beside the minimap listing every active
/// stolen monster modifier with its timer; hover or click a row for a blue description box. Zero per-frame work
/// while closed.
/// </summary>
/// <remarks>
/// In-game findings this code relies on (3.29.3d):
/// <list type="bullet">
/// <item>Mouse events and control rects share "UI units"; the polled cursor is in raw window pixels.</item>
/// <item>Plain mouse moves never reach OnMouse (only clicks, wheel, drags), so hover polls the cursor.</item>
/// <item>SetPosition is an offset from where the layout centres a control in its parent.</item>
/// <item>Row label rects don't match the mouse; the scroll track's rect does and spans the rows exactly.</item>
/// <item>Toggling Visible on Frames is unreliable; the tooltip box is hidden by parking it off-screen.</item>
/// <item>Ui.Load sometimes attaches to a bogus root and crashes; attach into the HUD instead.</item>
/// </list>
/// </remarks>
public sealed class HeadhunterQoLClientMod : IClientMod
{
    const float TimerTickIntervalSeconds = 0.25f;
    const int WheelScrollStep = 3;

    // Panel geometry (layout units).
    const int PanelWidth = 500;
    const int PanelPad = 14;
    const int Inner = PanelWidth - (PanelPad * 2);
    const int TitleButtonSize = 34;
    const int RowHeight = 31;
    const int ListPadY = 8;
    const int ScrollBarWidth = 14;
    const int ScrollTrackHeight = HeadhunterQoLProtocol.VisibleRows * RowHeight;
    const int MinThumbHeight = 24;

    // Description box (layout units).
    const int TipWidth = Inner;
    const int TipMaxLines = 12;
    const int TipPadY = 8, TipTitleHeight = 24, TipLineHeight = 21, TipBottomPad = 14;
    const int TipWrapChars = 44; // Fonts.Small across ~452 units; 54 overflowed in-game
    const float TipParkedY = -100000f;
    static int TipHeight(int lines) => TipPadY + TipTitleHeight + (lines * TipLineHeight) + TipBottomPad;

    // Advanced Options window (~60% width of the 500x902 main menu, opened to the left of it).
    const int AdvWidth = 360;
    const int AdvHeight = 690;
    const int AdvPad = 12;
    const int AdvInner = AdvWidth - (AdvPad * 2);
    const int AdvCloseSize = 28;
    const int AdvBtnHeight = 30;
    const float AdvGapLayoutUnits = 12f;
    const string SettingsIconSprite = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonEngravedOrbIcon";

    // Hover: the shown row is kept until the cursor is this far into a neighbour (no flicker on dividers).
    const float HoverHysteresis = 5f;

    // Minimap is pinned to the right edge and sized from screen height (measured at 3440x1440).
    const float MinimapWidthOfHeight = 0.257f;
    const float MinimapGapOfHeight = 0.11f;
    const float TopMarginOfHeight = 0.01f;

    sealed class LiveBuff
    {
        public required string Name;
        public required string ModId;
        public required string Source;
        public double RemainingSeconds;
    }

    IClientContext? _context;
    bool _unloading;
    bool _serverNotifiedOpen;

    // Main window and its controls (valid while open).
    IUiWindow? _panelWindow;
    IUiControl? _panelFrame, _scrollTrack, _scrollThumb, _tipBox, _settingsButtonControl, _closeButtonControl;
    ILabel? _titleLabel, _scrollLabel, _tipTitle;
    IButton? _closeButton, _prevButton, _nextButton, _settingsButton;

    // Advanced Options window and its controls (valid while open).
    IUiWindow? _advWindow;
    IUiControl? _advFrame;
    IUiControl? _advCloseControl, _advPolyControl, _advIconsControl, _advHoverControl, _advSourceControl, _advSortControl, _advPauseControl;
    IUiControl? _advShroudControl, _advClutterControl, _advSizeControl, _advRmbRemoveControl, _advClearControl;
    IUiControl? _advEssenceControl, _advTormentControl, _advDeliriumControl, _advWispControl, _advMagicControl;
    IButton? _advCloseButton, _advPolyButton, _advIconsButton, _advHoverButton, _advSourceButton, _advSortButton, _advPauseButton;
    IButton? _advShroudButton, _advClutterButton, _advSizeButton, _advRmbRemoveButton, _advClearButton;
    IButton? _advEssenceButton, _advTormentButton, _advDeliriumButton, _advWispButton, _advMagicButton;
    ILabel? _advPolyLabel, _advIconsLabel, _advHoverLabel, _advSourceLabel, _advSortLabel, _advPauseLabel;
    ILabel? _advShroudLabel, _advClutterLabel, _advSizeLabel, _advRmbRemoveLabel;
    ILabel? _advEssenceLabel, _advTormentLabel, _advDeliriumLabel, _advWispLabel, _advMagicLabel;

    // Live user settings (toggled from Advanced Options).
    enum BuffSortMode { TimeDesc, TimeAsc, NameAsc, NameDesc, Category, Source }
    bool _polychromaticBuffIcon = true;
    bool _showRowIcons = true;
    bool _hoverDescriptions = true;
    bool _showSourceTags = true;
    bool _freezeOnPause = true;
    bool _blockShroudWalker;
    bool _hideVisualClutter;
    bool _disableGiantSize;
    bool _rightClickRemove;
    bool _stealEssenceMods;
    bool _stealTormentedMods;
    bool _stealDeliriumMods;
    bool _stealWispMods;
    bool _stealMagicMods;
    BuffSortMode _sortMode = BuffSortMode.TimeDesc;
    string? _settingsPath;
    bool _settingsDirty;
    bool _serverOptionsSynced;
    readonly Lock _settingsWriteGate = new();

    // Deferred native-button actions (run on next frame so the native Button handles its own press animation & click sound).
    bool _pendingClose, _pendingAdvToggle, _pendingAdvClose;
    int _pendingAdvAction; // 1..10 = QoL/HUD, 11..15 = Cheats (Fun)
    long _lastAdvToggleAt, _lastAdvActionAt;
    readonly IUiControl?[] _modIconFrames = new IUiControl?[HeadhunterModIcons.TotalSlots];
    readonly int[] _rowAssignedSlot = new int[HeadhunterQoLProtocol.VisibleRows];
    float _iconOriginX = float.NaN, _iconOriginY = float.NaN;
    readonly IUiControl?[] _rowZones = new IUiControl?[HeadhunterQoLProtocol.VisibleRows];
    readonly Dictionary<nint, int> _rowByHandle = new(HeadhunterQoLProtocol.VisibleRows);
    readonly Dictionary<nint, int> _advActionByHandle = new(18); // -1 = close X, 1..15 = options
    readonly ILabel?[] _nameLabels = new ILabel?[HeadhunterQoLProtocol.VisibleRows];
    readonly ILabel?[] _timerLabels = new ILabel?[HeadhunterQoLProtocol.VisibleRows];

    readonly ILabel?[] _tipLines = new ILabel?[TipMaxLines];

    // List state.
    readonly List<LiveBuff> _buffs = [];
    int _scrollIndex;
    float _timerElapsed;
    float _tooltipPollElapsed;
    bool _paused;

    // Description box & hover state.
    int _hoveredRow = -1;
    int _pinnedRow = -1; // opened by a click; stays until clicked again
    readonly Dictionary<string, string[]> _descriptionCache = new(StringComparer.Ordinal);

    // Cursor tracking (same model as deathrecap): native HoveredControl first, then Camera.TryScreenToUiPosition
    // + click-measured offset fallback, plus fresh mouse-event coordinates.
    bool _gameHoverWorks;
    nint _lastHandle;
    float _pollScaleX = 1f, _pollScaleY = 1f;
    float _clickDx, _clickDy;
    int _pollSamples;
    const int MaxPollSamples = 16;
    float _lastMouseX = float.NaN, _lastMouseY = float.NaN;
    float _eventX, _eventY;
    long _eventAt;

    bool IsPanelOpen => _panelWindow is { IsOpen: true };
    bool IsAdvOpen => _advWindow is { IsOpen: true };

    // ───────────────────────── lifecycle ─────────────────────────

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _unloading = false;
        _serverOptionsSynced = false;
        IGameServices game = context.Game;

        _settingsPath = ResolveSettingsPath();
        LoadSettings(context);

        if (_polychromaticBuffIcon)
            HeadhunterBuffOverlay.Register(context, game);
        context.TrackDisposable(game.Files.RegisterVirtualTextFile(HeadhunterQoLProtocol.PanelUiPath, BuildPanelUiMarkup(), priority: 60));
        context.TrackDisposable(game.Files.RegisterVirtualTextFile(HeadhunterQoLProtocol.SettingsUiPath, BuildAdvancedOptionsUiMarkup(), priority: 60));
        context.TrackDisposable(game.Input.Keybinds.Register(
            HeadhunterQoLProtocol.ToggleKeybindId,
            "Toggle Headhunter Buffs Panel",
            KeyChord.FromKey('H', KeyModifiers.Alt),
            OnToggleKeybind,
            allowWhenTextInputFocused: false,
            suppressGameInput: true));
        context.TrackDisposable(game.Input.OnMouse(OnMouse, priority: 10, allowWhenTextInputFocused: false));
        context.TrackDisposable(context.Net.On<HeadhunterSnapshotNotification>(
            snapshot => DispatchOnGameThread(() => HandleSnapshot(snapshot))));

        game.Lifecycle.AreaLeft += OnAreaLeft;
        game.Lifecycle.Disconnected += OnDisconnected;
        game.Lifecycle.Frame += OnFrame;
        AppDomain.CurrentDomain.ProcessExit += OnProcessExit;

        context.Logger.Info("HeadhunterQoL client plugin loaded (Alt+H, /hh fallback).");
    }

    public void Unload()
    {
        _unloading = true;
        AppDomain.CurrentDomain.ProcessExit -= OnProcessExit;
        SaveSettings();
        if (_context is { } ctx)
        {
            ctx.Game.Lifecycle.AreaLeft -= OnAreaLeft;
            ctx.Game.Lifecycle.Disconnected -= OnDisconnected;
            ctx.Game.Lifecycle.Frame -= OnFrame;
            HeadhunterBuffOverlay.UnregisterPolychromaticIcon(ctx.Game);
        }
        ClosePanel(notifyServer: false);
        _buffs.Clear();
        _context = null;
    }

    void OnProcessExit(object? sender, EventArgs e) => SaveSettings();

    void OnAreaLeft(string _) => ResetAndClose();

    void OnDisconnected(string? _)
    {
        _serverOptionsSynced = false;
        ResetAndClose();
    }

    void ResetAndClose()
    {
        _buffs.Clear();
        _scrollIndex = 0;
        _paused = false;
        ClosePanel(notifyServer: false);
    }

    // ───────────────────────── open / close ─────────────────────────

    void OnToggleKeybind()
    {
        if (_unloading || _context is not { } ctx || ctx.Game.Input.IsTextInputFocused) return;
        DispatchOnGameThread(() =>
        {
            if (IsPanelOpen) ClosePanel(notifyServer: true);
            else OpenPanel();
        });
    }

    void OpenPanel()
    {
        if (_unloading || _context is not { } ctx || IsPanelOpen) return;

        IUiControl? hud = ctx.Game.Screens.GetPanelControl(GamePanel.Hud);
        IUiWindow window = hud is not null
            ? ctx.Game.Ui.CreateWindowInto(hud, HeadhunterQoLProtocol.PanelUiPath, HeadhunterQoLProtocol.PanelWindowId)
            : ctx.Game.Ui.Load(HeadhunterQoLProtocol.PanelUiPath, HeadhunterQoLProtocol.PanelWindowId);
        if (!window.IsOpen)
        {
            ctx.Logger.Warn($"Headhunter panel failed to open (parent={(hud is null ? "ui root" : "hud")}); see the [UI] error above.");
            Discard(window);
            return;
        }

        // A failed build can still report IsOpen (seen twice in-game, then crashed on use): require our own controls.
        // The window may itself be the root frame, so Find(its own id) can miss it.
        IUiControl? frame = window.Find<IUiControl>(HeadhunterQoLProtocol.PanelWindowId) ?? window as IUiControl;
        if (frame is null || window.Find<ILabel>("title_label") is null)
        {
            ctx.Logger.Warn($"Headhunter panel was built incompletely (frame {(frame is null ? "missing" : "ok")}); closing it.");
            // Left attached to the HUD, a half-built window crashed the client (access violation) on the next frame.
            Discard(window);
            return;
        }

        _panelWindow = window;
        window.Closed += OnWindowClosed;
        _panelFrame = frame;
        _titleLabel = window.Find<ILabel>("title_label");
        _scrollLabel = window.Find<ILabel>("scroll_label");
        _closeButtonControl = window.Find<IUiControl>("close_button");
        _closeButton = window.Find<IButton>("close_button");
        if (_closeButton is not null) _closeButton.Clicked += CloseFromX;
        _prevButton = window.Find<IButton>("prev_button");
        _nextButton = window.Find<IButton>("next_button");
        _settingsButtonControl = window.Find<IUiControl>("settings_button");
        _settingsButton = window.Find<IButton>("settings_button");
        if (_settingsButton is not null) _settingsButton.Clicked += ToggleAdvancedOptionsFromClick;
        _scrollTrack = window.Find<IUiControl>("scroll_track");
        _scrollThumb = window.Find<IUiControl>("scroll_thumb");
        _tipBox = window.Find<IUiControl>("tip_box");
        _tipTitle = window.Find<ILabel>("tip_title");
        for (int k = 0; k < _tipLines.Length; k++) _tipLines[k] = window.Find<ILabel>($"tip_line_{k}");
        for (int k = 0; k < _modIconFrames.Length; k++)
        {
            _modIconFrames[k] = window.Find<IUiControl>($"mod_icon_{k}");
            if (_modIconFrames[k] is { } iconFrame)
            {
                iconFrame.Visible = false;
                iconFrame.SetPosition(0f, TipParkedY);
            }
        }
        Array.Fill(_rowAssignedSlot, -1);
        _iconOriginX = float.NaN;
        _iconOriginY = float.NaN;
        _rowByHandle.Clear();
        _lastHandle = 0;
        _lastMouseX = float.NaN;
        _lastMouseY = float.NaN;
        for (int i = 0; i < HeadhunterQoLProtocol.VisibleRows; i++)
        {
            _rowZones[i] = window.Find<IUiControl>($"row_zone_{i}");
            if (_rowZones[i] is { NativeHandle: var h } && h != 0)
                _rowByHandle[h] = i;
            _nameLabels[i] = window.Find<ILabel>($"row_name_{i}");
            _timerLabels[i] = window.Find<ILabel>($"row_timer_{i}");
        }


        PlaceBesideMinimap(_panelFrame, out float uiScreenW, out float uiScreenH);
        SeedPollScale(uiScreenW, uiScreenH);
        HideDescription();
        CloseAdvancedOptions();
        _scrollIndex = 0;
        _timerElapsed = 0f;

        RenderPanel();
        NotifyServerOpen(true);
    }

    void ClosePanel(bool notifyServer)
    {
        CloseAdvancedOptions();
        IUiWindow? window = _panelWindow;
        DetachWindow();
        if (window is not null)
        {
            window.Closed -= OnWindowClosed;
            window.Visible = false; // hide at once even if the native close is deferred
            if (window.IsOpen) window.Close();
        }

        if (notifyServer) NotifyServerOpen(false);
        else _serverNotifiedOpen = false;
    }

    static void Discard(IUiWindow window)
    {
        try
        {
            window.Visible = false;
            if (window.IsOpen) window.Close();
        }
        catch (Exception) { } // best effort: the window is already broken
    }

    void OnWindowClosed()
    {
        DetachWindow();
        NotifyServerOpen(false);
    }

    void DetachWindow()
    {
        if (_closeButton is not null) _closeButton.Clicked -= CloseFromX;
        if (_settingsButton is not null) _settingsButton.Clicked -= ToggleAdvancedOptionsFromClick;
        _panelWindow = null;
        _panelFrame = _scrollTrack = _scrollThumb = _tipBox = _settingsButtonControl = _closeButtonControl = null;
        _titleLabel = _scrollLabel = _tipTitle = null;
        _closeButton = _prevButton = _nextButton = _settingsButton = null;
        _pendingClose = false;
        _pendingAdvToggle = false;
        Array.Clear(_modIconFrames);
        Array.Fill(_rowAssignedSlot, -1);
        _iconOriginX = float.NaN;
        _iconOriginY = float.NaN;
        Array.Clear(_rowZones);
        _rowByHandle.Clear();
        _lastHandle = 0;
        Array.Clear(_nameLabels);
        Array.Clear(_timerLabels);
        Array.Clear(_tipLines);
        _hoveredRow = _pinnedRow = -1;
    }

    /// <summary>Places the panel top-right, a fixed gap left of the minimap; outputs the screen size in UI units.</summary>
    static void PlaceBesideMinimap(IUiControl panel, out float screenW, out float screenH)
    {
        // At offset 0 the layout centres the panel, so its origin recovers the true screen size (the HUD rect
        // is not the screen on ultrawide: 2560x1600 reported vs the real 3822x1600 at 3440x1440).
        panel.SetPosition(0f, 0f);
        UiRect r = panel.Rect;
        screenW = (2f * r.X) + r.Width;
        screenH = (2f * r.Y) + r.Height;
        if (r.Width <= 0f || r.Height <= 0f) return;

        float minimapLeft = screenW - (MinimapWidthOfHeight * screenH);
        float x = Math.Max(0f, minimapLeft - (MinimapGapOfHeight * screenH) - r.Width);
        float y = TopMarginOfHeight * screenH;
        panel.SetPosition(x - r.X, y - r.Y);
    }

    // ───────────────────────── input ─────────────────────────

    void OnMouse(MouseEventArgs args)
    {
        if (_unloading || _context is not { } ctx || !IsPanelOpen || _panelFrame is null || !ctx.Game.Screens.IsInGame)
            return;

        _eventX = args.X;
        _eventY = args.Y;
        _eventAt = Environment.TickCount64;

        // Separate Advanced Options window: check native HoveredControl first (100% pixel-exact), then Rect fallback.
        nint hoveredHandle = ctx.Game.Hover.HoveredControl?.NativeHandle ?? 0;
        if (IsAdvOpen && _advFrame is not null)
        {
            int nativeAdvAction = 0;
            bool nativeAdvHit = hoveredHandle != 0 && _advActionByHandle.TryGetValue(hoveredHandle, out nativeAdvAction);
            bool insideAdv = Inside(_advFrame.Rect, args.X, args.Y);
            if (nativeAdvHit || insideAdv)
            {
                if (args.Kind is InputEventKind.Down or InputEventKind.Wheel)
                    CalibratePoll(ctx, args);
                if (args.Button != MouseButton.Left || args.Kind != InputEventKind.Down) return;

                // Leave native Button clicks unhandled so PoE plays the pressed animation & click sound;
                // execute the action on the next frame (debounced against IButton.Clicked).
                if (nativeAdvHit)
                {
                    if (nativeAdvAction == -1) _pendingAdvClose = true;
                    else _pendingAdvAction = nativeAdvAction;
                    return;
                }

                if (HitControl(_advCloseControl, args) || HitAdvCloseCorner(args)) { _pendingAdvClose = true; return; }
                if (HitControl(_advPolyControl, args)) { _pendingAdvAction = 1; return; }
                if (HitControl(_advIconsControl, args)) { _pendingAdvAction = 2; return; }
                if (HitControl(_advHoverControl, args)) { _pendingAdvAction = 3; return; }
                if (HitControl(_advSourceControl, args)) { _pendingAdvAction = 4; return; }
                if (HitControl(_advSortControl, args)) { _pendingAdvAction = 5; return; }
                if (HitControl(_advPauseControl, args)) { _pendingAdvAction = 6; return; }
                if (HitControl(_advShroudControl, args)) { _pendingAdvAction = 7; return; }
                if (HitControl(_advClutterControl, args)) { _pendingAdvAction = 8; return; }
                if (HitControl(_advSizeControl, args)) { _pendingAdvAction = 9; return; }
                if (HitControl(_advRmbRemoveControl, args)) { _pendingAdvAction = 16; return; }
                if (HitControl(_advClearControl, args)) { _pendingAdvAction = 10; return; }
                if (HitControl(_advEssenceControl, args)) { _pendingAdvAction = 11; return; }
                if (HitControl(_advTormentControl, args)) { _pendingAdvAction = 12; return; }
                if (HitControl(_advDeliriumControl, args)) { _pendingAdvAction = 13; return; }
                if (HitControl(_advWispControl, args)) { _pendingAdvAction = 14; return; }
                if (HitControl(_advMagicControl, args)) { _pendingAdvAction = 15; return; }

                args.Handled = true;
                return;
            }
        }

        // Also check native HoveredControl on main panel's Adv. ops / X / Up / Down before Rect fallback.
        bool onSettingsNative = hoveredHandle != 0 && _settingsButtonControl is { NativeHandle: var sh } && sh != 0 && hoveredHandle == sh;
        bool onCloseNative = hoveredHandle != 0 && _closeButtonControl is { NativeHandle: var ch } && ch != 0 && hoveredHandle == ch;
        bool onPrevNative = hoveredHandle != 0 && _prevButton is { NativeHandle: var ph } && ph != 0 && hoveredHandle == ph;
        bool onNextNative = hoveredHandle != 0 && _nextButton is { NativeHandle: var nh } && nh != 0 && hoveredHandle == nh;
        bool onRowNative = hoveredHandle != 0 && _rowByHandle.ContainsKey(hoveredHandle);

        if (!onSettingsNative && !onCloseNative && !onPrevNative && !onNextNative && !onRowNative && !Inside(_panelFrame.Rect, args.X, args.Y))
        {
            if (_pinnedRow < 0) HideDescription();
            return;
        }

        if (args.Kind is InputEventKind.Down or InputEventKind.Wheel)
            CalibratePoll(ctx, args);

        // Wheel anywhere over the panel scrolls, even if the game's UI under the cursor claimed it.
        if (args.Kind == InputEventKind.Wheel && args.WheelDelta != 0)
        {
            args.Handled = true;
            ScrollBy(args.WheelDelta > 0 ? -WheelScrollStep : WheelScrollStep);
            RefreshDescription(args.X, args.Y); // a different mod is now under the cursor
            return;
        }

        // Right-click remove: when enabled, right-clicking a buff row immediately removes that single mod off your character.
        if (args.Button == MouseButton.Right && args.Kind == InputEventKind.Down && _rightClickRemove)
        {
            int rmbRow = hoveredHandle != 0 && _rowByHandle.TryGetValue(hoveredHandle, out int nr)
                ? nr
                : RowAt(args.X, args.Y, out _, sticky: false);
            if (rmbRow >= 0)
            {
                int idx = _scrollIndex + rmbRow;
                if (idx >= 0 && idx < _buffs.Count)
                {
                    string modId = _buffs[idx].ModId;
                    _buffs.RemoveAt(idx);
                    if (_pinnedRow == rmbRow || _hoveredRow == rmbRow) HideDescription();
                    RenderPanel();
                    ctx.Net.Send(new HeadhunterRemoveBuffRequest(modId));
                    args.Handled = true;
                    return;
                }
            }
        }

        if (args.Button != MouseButton.Left || args.Kind != InputEventKind.Down) return;

        // Native PoE Buttons (Adv. ops and X): leave unhandled so PoE plays hover/press animation & click sound,
        // and queue the action for next frame.
        if (onSettingsNative || HitControl(_settingsButtonControl, args) || HitSettingsCorner(args))
        {
            _pendingAdvToggle = true;
            return;
        }
        if (onCloseNative || HitControl(_closeButtonControl, args) || HitCloseCorner(args))
        {
            _pendingClose = true;
            return;
        }

        args.Handled = true; // the panel owns every other left click over it

        // Cell click: prefer native hovered row zone, fall back to geometric RowAt.
        int row = -1;
        UiRect rowRect = default;
        if (hoveredHandle != 0 && _rowByHandle.TryGetValue(hoveredHandle, out int nativeRow))
        {
            row = nativeRow;
            rowRect = _rowZones[nativeRow]?.Rect ?? RowRect(nativeRow);
        }
        else
        {
            row = RowAt(args.X, args.Y, out rowRect, sticky: false);
        }

        if (row >= 0)
        {
            if (row == _pinnedRow) HideDescription();
            else
            {
                _pinnedRow = -1;
                ShowDescription(row, rowRect, force: true);
                _pinnedRow = _hoveredRow;
            }
            return;
        }

        // Up/Down: one click = one wheel notch.
        if (onPrevNative || HitButton(_prevButton, args)) { ScrollBy(-WheelScrollStep); return; }
        if (onNextNative || HitButton(_nextButton, args)) { ScrollBy(WheelScrollStep); return; }
    }

    bool HitCloseCorner(MouseEventArgs args)
    {
        if (_panelFrame is null) return false;
        UiRect p = _panelFrame.Rect;
        if (p.Width <= 0f || p.Height <= 0f) return false;
        float right = p.X + p.Width;
        return args.X >= right - PanelPad - TitleButtonSize - 6f
            && args.X <= right
            && args.Y >= p.Y
            && args.Y <= p.Y + 10f + TitleButtonSize + 6f;
    }

    void OnFrame(float deltaSeconds)
    {
        if (_unloading || _context is not { } ctx) return;

        if (ctx.Game.Screens.IsInGame)
        {
            if (!_serverOptionsSynced)
            {
                _serverOptionsSynced = true;
                if (HasAnyServerOptionEnabled())
                    SendOptionsToServer(ctx);
            }

            _tooltipPollElapsed += deltaSeconds;
            if (_tooltipPollElapsed >= 0.05f)
            {
                _tooltipPollElapsed = 0f;
                HeadhunterBuffOverlay.TryPatchHoveredBuffTooltip(ctx.Game, _panelFrame?.NativeHandle ?? IntPtr.Zero);
            }
        }

        if (!IsPanelOpen || _panelFrame is null) return;

        // Deferred native Button clicks: run on next frame after the native button plays its press animation & sound.
        if (_pendingClose) { _pendingClose = false; CloseFromX(); return; }
        if (_pendingAdvToggle) { _pendingAdvToggle = false; ToggleAdvancedOptionsFromClick(); }
        if (_pendingAdvClose) { _pendingAdvClose = false; CloseAdvancedOptions(); }
        if (_pendingAdvAction != 0)
        {
            int act = _pendingAdvAction;
            _pendingAdvAction = 0;
            ExecuteAdvancedAction(act);
        }

        if (_pinnedRow < 0 && _hoverDescriptions)
            PollHover(ctx);

        if (_paused && _freezeOnPause)
        {
            _timerElapsed = 0f;
            return;
        }

        _timerElapsed += deltaSeconds;
        if (_timerElapsed < TimerTickIntervalSeconds) return;
        float elapsed = _timerElapsed;
        _timerElapsed = 0f;
        if (_buffs.Count == 0) return;

        for (int i = _buffs.Count - 1; i >= 0; i--)
        {
            _buffs[i].RemainingSeconds -= elapsed;
            if (_buffs[i].RemainingSeconds <= 0) _buffs.RemoveAt(i);
        }
        RenderPanel();
    }

    /// <summary>Every frame while open: O(1) native engine hit-test via HoveredControl, with TryScreenToUiPosition fallback.</summary>
    void PollHover(IClientContext ctx)
    {
        if (!IsPanelOpen || _panelFrame is null) return;
        if (_buffs.Count == 0)
        {
            if (_hoveredRow != -1) HideDescription();
            return;
        }

        nint handle = ctx.Game.Hover.HoveredControl?.NativeHandle ?? 0;

        // Fast path: once native hit-testing is confirmed, skip Camera.GetState() completely (zero allocations).
        if (_gameHoverWorks)
        {
            if (handle == _lastHandle) return;
            _lastHandle = handle;
            if (handle == 0 || !_rowByHandle.TryGetValue(handle, out int fastRow))
            {
                if (_hoveredRow != -1) HideDescription();
                return;
            }
            ShowDescription(fastRow, _rowZones[fastRow]?.Rect ?? RowRect(fastRow), force: false);
            return;
        }

        if (handle != 0 && _rowByHandle.TryGetValue(handle, out int nativeRow))
        {
            _gameHoverWorks = true;
            _lastHandle = handle;
            ShowDescription(nativeRow, _rowZones[nativeRow]?.Rect ?? RowRect(nativeRow), force: false);
            return;
        }

        var (mx, my) = CursorUi(ctx);
        if (mx == _lastMouseX && my == _lastMouseY && handle == _lastHandle) return;
        _lastMouseX = mx;
        _lastMouseY = my;
        _lastHandle = handle;

        if (Inside(_panelFrame.Rect, mx, my))
        {
            int row = RowAt(mx, my, out UiRect rowRect, sticky: true);
            ShowDescription(row, rowRect, force: false);
        }
        else if (_hoveredRow != -1)
        {
            HideDescription();
        }
    }

    /// <summary>Seeds the pixel→UI-unit ratio from the game window's client size before any click.</summary>
    void SeedPollScale(float uiScreenW, float uiScreenH)
    {
        if (uiScreenW <= 0f || uiScreenH <= 0f) return;
        IntPtr hwnd = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
        if (hwnd == IntPtr.Zero) hwnd = GetActiveWindow();
        if (hwnd == IntPtr.Zero || !GetClientRect(hwnd, out NativeRect c)) return;
        int w = c.Right - c.Left, h = c.Bottom - c.Top;
        if (w < 320 || h < 240) return;
        SetPollScale(uiScreenW / w, uiScreenH / h);
    }

    /// <summary>The polled cursor in UI units: fresh mouse event if recent, else SDK pixel→UI conversion + click offset.</summary>
    (float X, float Y) CursorUi(IClientContext ctx)
    {
        if (Environment.TickCount64 - _eventAt < 120) return (_eventX, _eventY);
        var (x, y) = RawCursorUi(ctx);
        return (x + _clickDx, y + _clickDy);
    }

    (float X, float Y) RawCursorUi(IClientContext ctx)
    {
        var m = ctx.Game.Input.MousePosition;
        if (ctx.Game.Camera.GetState().TryScreenToUiPosition(m.X, m.Y, out float ux, out float uy)) return (ux, uy);
        return (m.X * _pollScaleX, m.Y * _pollScaleY);
    }

    /// <summary>Averages the difference between a click/scroll's true UI position and the converted poll.</summary>
    void CalibratePoll(IClientContext ctx, MouseEventArgs args)
    {
        var (rx, ry) = RawCursorUi(ctx);
        float dx = args.X - rx, dy = args.Y - ry;
        if (Math.Abs(dx) > 400f || Math.Abs(dy) > 400f) return;
        int n = Math.Min(_pollSamples, MaxPollSamples - 1);
        _clickDx = ((_clickDx * n) + dx) / (n + 1);
        _clickDy = ((_clickDy * n) + dy) / (n + 1);
        _pollSamples++;
        _lastMouseX = float.NaN;
    }

    bool SetPollScale(float sx, float sy)
    {
        if (sx is < 0.25f or > 4f || sy is < 0.25f or > 4f) return false; // implausible
        _pollScaleX = sx;
        _pollScaleY = sy;
        _lastMouseX = float.NaN; // re-evaluate hover with the new ratio
        return true;
    }

    [DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr hWnd, out NativeRect rect);

    [DllImport("user32.dll")]
    static extern IntPtr GetActiveWindow();

    [StructLayout(LayoutKind.Sequential)]
    struct NativeRect { public int Left, Top, Right, Bottom; }

    static bool Inside(UiRect r, float x, float y) =>
        r.Width > 0f && x >= r.X && x <= r.X + r.Width && y >= r.Y && y <= r.Y + r.Height;

    static bool HitButton(IButton? button, MouseEventArgs args) =>
        button is { Visible: true } && Inside(button.Rect, args.X, args.Y);

    static bool HitControl(IUiControl? control, MouseEventArgs args) =>
        control is { Visible: true } && Inside(control.Rect, args.X, args.Y);

    bool HitSettingsCorner(MouseEventArgs args)
    {
        if (_panelFrame is null) return false;
        UiRect p = _panelFrame.Rect;
        if (p.Width <= 0f || p.Height <= 0f) return false;
        float unit = p.Width / PanelWidth;
        float btnW = 128f * unit;
        float btnH = 56f * unit;
        return args.X >= p.X + p.Width - PanelPad * unit - btnW
            && args.X <= p.X + p.Width
            && args.Y >= p.Y + p.Height - btnH - (16f * unit)
            && args.Y <= p.Y + p.Height;
    }

    // ───────────────────────── description box ─────────────────────────

    /// <summary>The list row at a point: full panel width, one row tall, from the scroll track's rect. -1 = none.
    /// With <paramref name="sticky"/>, keeps the shown row within the hysteresis band (hover only).</summary>
    int RowAt(float x, float y, out UiRect rowRect, bool sticky)
    {
        rowRect = default;
        if (_scrollTrack is not { } track || _panelFrame is null) return -1;
        UiRect t = track.Rect, panel = _panelFrame.Rect;
        if (t.Height <= 0f || x < panel.X || x >= panel.X + panel.Width || y < t.Y || y >= t.Y + t.Height) return -1;

        float rowH = t.Height / HeadhunterQoLProtocol.VisibleRows;
        int row = Math.Clamp((int)((y - t.Y) / rowH), 0, HeadhunterQoLProtocol.VisibleRows - 1);
        if (sticky && _hoveredRow >= 0 && row != _hoveredRow)
        {
            float top = t.Y + (_hoveredRow * rowH);
            if (y >= top - HoverHysteresis && y < top + rowH + HoverHysteresis) row = _hoveredRow;
        }
        rowRect = new UiRect(panel.X, t.Y + (row * rowH), panel.Width, rowH);
        return row;
    }

    /// <summary>After scrolling: re-show the pinned row's new mod, or the row now under the cursor.</summary>
    void RefreshDescription(float x, float y)
    {
        if (_pinnedRow >= 0)
        {
            int pinned = _pinnedRow;
            _pinnedRow = -1;
            ShowDescription(pinned, RowRect(pinned), force: true);
            _pinnedRow = _hoveredRow;
            return;
        }
        int row = RowAt(x, y, out UiRect rowRect, sticky: false);
        ShowDescription(row, rowRect, force: true);
    }

    UiRect RowRect(int row)
    {
        if (_scrollTrack is not { } track || _panelFrame is null) return default;
        UiRect t = track.Rect, panel = _panelFrame.Rect;
        float rowH = t.Height / HeadhunterQoLProtocol.VisibleRows;
        return new UiRect(panel.X, t.Y + (row * rowH), panel.Width, rowH);
    }

    void ShowDescription(int row, UiRect rowRect, bool force)
    {
        if (row == _hoveredRow && !force) return;
        _hoveredRow = row;
        int idx = _scrollIndex + row;
        if (row < 0 || idx >= _buffs.Count || _tipBox is null || _panelFrame is null || rowRect.Height <= 0f)
        {
            HideDescription();
            return;
        }

        LiveBuff buff = _buffs[idx];
        string[] lines = DescriptionLines(buff.ModId);
        if (_tipTitle is not null) _tipTitle.Text = buff.Name;
        for (int k = 0; k < _tipLines.Length; k++)
        {
            if (_tipLines[k] is not { } label) continue;
            bool used = k < lines.Length;
            label.Text = used ? lines[k] : string.Empty;
            label.Visible = used;
        }

        // Just under the row (above it near the bottom), placed in exact rect units (same as deathrecap).
        _tipBox.Visible = true;
        _tipBox.SetSize(TipWidth, TipHeight(lines.Length));
        _tipBox.SetPosition(0f, 0f);
        UiRect at = _tipBox.Rect, panel = _panelFrame.Rect;
        float x = Math.Clamp(panel.X + ((panel.Width - at.Width) * 0.5f), panel.X + 4f, panel.X + panel.Width - at.Width - 4f);
        float y = rowRect.Y + rowRect.Height + 2f;
        if (y + at.Height > panel.Y + panel.Height - 8f) y = rowRect.Y - at.Height - 2f;
        _tipBox.SetPosition(x - at.X, y - at.Y);
    }

    void CloseFromX()
    {
        if (IsPanelOpen) ClosePanel(notifyServer: true);
    }

    void ToggleAdvancedOptionsFromClick()
    {
        long now = Environment.TickCount64;
        if (now - _lastAdvToggleAt < 250) return;
        _lastAdvToggleAt = now;
        if (IsAdvOpen) CloseAdvancedOptions();
        else OpenAdvancedOptions();
    }

    void ExecuteAdvancedAction(int action)
    {
        long now = Environment.TickCount64;
        if (now - _lastAdvActionAt < 180) return;
        _lastAdvActionAt = now;
        if (_context is not { } ctx) return;

        switch (action)
        {
            case 1:
                _polychromaticBuffIcon = !_polychromaticBuffIcon;
                HeadhunterBuffOverlay.SetPolychromaticEnabled(ctx, _polychromaticBuffIcon);
                break;
            case 2:
                _showRowIcons = !_showRowIcons;
                RenderRowIcons(_showRowIcons ? _buffs.Count : 0);
                break;
            case 3:
                _hoverDescriptions = !_hoverDescriptions;
                if (!_hoverDescriptions && _pinnedRow < 0) HideDescription();
                break;
            case 4:
                _showSourceTags = !_showSourceTags;
                RenderPanel();
                break;
            case 5:
                _sortMode = _sortMode switch
                {
                    BuffSortMode.TimeDesc => BuffSortMode.TimeAsc,
                    BuffSortMode.TimeAsc => BuffSortMode.NameAsc,
                    BuffSortMode.NameAsc => BuffSortMode.NameDesc,
                    BuffSortMode.NameDesc => BuffSortMode.Category,
                    BuffSortMode.Category => BuffSortMode.Source,
                    _ => BuffSortMode.TimeDesc,
                };
                SortBuffs();
                RenderPanel();
                break;
            case 6:
                _freezeOnPause = !_freezeOnPause;
                break;
            case 7:
                _blockShroudWalker = !_blockShroudWalker;
                SendOptionsToServer(ctx);
                break;
            case 8:
                _hideVisualClutter = !_hideVisualClutter;
                SendOptionsToServer(ctx);
                break;
            case 9:
                _disableGiantSize = !_disableGiantSize;
                SendOptionsToServer(ctx);
                break;
            case 10:
                ctx.Net.Send(new HeadhunterClearBuffsRequest(true));
                break;
            case 11:
                _stealEssenceMods = !_stealEssenceMods;
                SendOptionsToServer(ctx);
                break;
            case 12:
                _stealTormentedMods = !_stealTormentedMods;
                SendOptionsToServer(ctx);
                break;
            case 13:
                _stealDeliriumMods = !_stealDeliriumMods;
                SendOptionsToServer(ctx);
                break;
            case 14:
                _stealWispMods = !_stealWispMods;
                SendOptionsToServer(ctx);
                break;
            case 15:
                _stealMagicMods = !_stealMagicMods;
                SendOptionsToServer(ctx);
                break;
            case 16:
                _rightClickRemove = !_rightClickRemove;
                break;
        }
        if (action != 10)
        {
            _settingsDirty = true;
            SaveSettings(asyncWrite: true);
        }
        UpdateAdvancedLabels();
    }

    bool HasAnyServerOptionEnabled() =>
        _blockShroudWalker || _hideVisualClutter || _disableGiantSize
        || _stealEssenceMods || _stealTormentedMods || _stealDeliriumMods
        || _stealWispMods || _stealMagicMods;

    static string ResolveSettingsPath()
    {
        try
        {
            string? dir = Path.GetDirectoryName(typeof(HeadhunterQoLClientMod).Assembly.Location);
            if (!string.IsNullOrWhiteSpace(dir))
                return Path.Combine(dir, "headhunterqol.settings.json");
        }
        catch (Exception) { }

        try
        {
            string cwdModDir = Path.Combine(Environment.CurrentDirectory, "Mods", HeadhunterQoLProtocol.ModId);
            if (Directory.Exists(cwdModDir))
                return Path.Combine(cwdModDir, "headhunterqol.settings.json");

            string baseModDir = Path.Combine(AppContext.BaseDirectory, "Mods", HeadhunterQoLProtocol.ModId);
            if (Directory.Exists(baseModDir))
                return Path.Combine(baseModDir, "headhunterqol.settings.json");
        }
        catch (Exception) { }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LocalExile", "headhunterqol.settings.json");
    }

    void LoadSettings(IClientContext ctx)
    {
        if (string.IsNullOrWhiteSpace(_settingsPath) || !File.Exists(_settingsPath)) return;
        try
        {
            byte[] raw = File.ReadAllBytes(_settingsPath);
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return;
            var root = doc.RootElement;

            static bool ReadBool(JsonElement obj, string name, bool fallback) =>
                obj.TryGetProperty(name, out var prop) && prop.ValueKind is JsonValueKind.True or JsonValueKind.False
                    ? prop.GetBoolean()
                    : fallback;

            _polychromaticBuffIcon = ReadBool(root, "polychromaticBuffIcon", _polychromaticBuffIcon);
            _showRowIcons = ReadBool(root, "showRowIcons", _showRowIcons);
            _hoverDescriptions = ReadBool(root, "hoverDescriptions", _hoverDescriptions);
            _showSourceTags = ReadBool(root, "showSourceTags", _showSourceTags);
            _freezeOnPause = ReadBool(root, "freezeOnPause", _freezeOnPause);
            _blockShroudWalker = ReadBool(root, "blockShroudWalker", _blockShroudWalker);
            _hideVisualClutter = ReadBool(root, "hideVisualClutter", _hideVisualClutter);
            _disableGiantSize = ReadBool(root, "disableGiantSize", _disableGiantSize);
            _rightClickRemove = ReadBool(root, "rightClickRemove", _rightClickRemove);
            _stealEssenceMods = ReadBool(root, "stealEssenceMods", _stealEssenceMods);
            _stealTormentedMods = ReadBool(root, "stealTormentedMods", _stealTormentedMods);
            _stealDeliriumMods = ReadBool(root, "stealDeliriumMods", _stealDeliriumMods);
            _stealWispMods = ReadBool(root, "stealWispMods", _stealWispMods);
            _stealMagicMods = ReadBool(root, "stealMagicMods", _stealMagicMods);

            if (root.TryGetProperty("sortMode", out var sortProp) && sortProp.ValueKind == JsonValueKind.String
                && Enum.TryParse<BuffSortMode>(sortProp.GetString(), ignoreCase: true, out var parsedSort))
            {
                _sortMode = parsedSort;
            }
            _settingsDirty = false;
        }
        catch (Exception ex)
        {
            ctx.Logger.Warn($"HeadhunterQoL: failed to load settings ({ex.Message}); using defaults.");
        }
    }

    void SaveSettings(bool asyncWrite = false)
    {
        if (string.IsNullOrWhiteSpace(_settingsPath)) return;
        if (!_settingsDirty && File.Exists(_settingsPath)) return;
        try
        {
            var buffer = new ArrayBufferWriter<byte>(512);
            using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();
                writer.WriteBoolean("polychromaticBuffIcon", _polychromaticBuffIcon);
                writer.WriteBoolean("showRowIcons", _showRowIcons);
                writer.WriteBoolean("hoverDescriptions", _hoverDescriptions);
                writer.WriteBoolean("showSourceTags", _showSourceTags);
                writer.WriteBoolean("freezeOnPause", _freezeOnPause);
                writer.WriteString("sortMode", _sortMode.ToString());
                writer.WriteBoolean("blockShroudWalker", _blockShroudWalker);
                writer.WriteBoolean("hideVisualClutter", _hideVisualClutter);
                writer.WriteBoolean("disableGiantSize", _disableGiantSize);
                writer.WriteBoolean("rightClickRemove", _rightClickRemove);
                writer.WriteBoolean("stealEssenceMods", _stealEssenceMods);
                writer.WriteBoolean("stealTormentedMods", _stealTormentedMods);
                writer.WriteBoolean("stealDeliriumMods", _stealDeliriumMods);
                writer.WriteBoolean("stealWispMods", _stealWispMods);
                writer.WriteBoolean("stealMagicMods", _stealMagicMods);
                writer.WriteEndObject();
            }

            byte[] data = buffer.WrittenSpan.ToArray();
            string path = _settingsPath;
            _settingsDirty = false;

            if (asyncWrite)
            {
                ThreadPool.QueueUserWorkItem(_ => WriteSettingsBytes(path, data));
            }
            else
            {
                WriteSettingsBytes(path, data);
            }
        }
        catch (Exception) { } // best effort
    }

    void WriteSettingsBytes(string path, byte[] data)
    {
        try
        {
            lock (_settingsWriteGate)
            {
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(path, data);
            }
        }
        catch (Exception) { }
    }

    void SendOptionsToServer(IClientContext ctx)
    {
        if (!_unloading)
            ctx.Net.Send(new HeadhunterOptionsRequest(
                _blockShroudWalker,
                _hideVisualClutter,
                _disableGiantSize,
                _stealEssenceMods,
                _stealTormentedMods,
                _stealDeliriumMods,
                _stealWispMods,
                _stealMagicMods));
    }

    void OpenAdvancedOptions()
    {
        if (_unloading || _context is not { } ctx || IsAdvOpen || _panelFrame is null) return;

        IUiControl? hud = ctx.Game.Screens.GetPanelControl(GamePanel.Hud);
        IUiWindow window = hud is not null
            ? ctx.Game.Ui.CreateWindowInto(hud, HeadhunterQoLProtocol.SettingsUiPath, HeadhunterQoLProtocol.SettingsWindowId)
            : ctx.Game.Ui.Load(HeadhunterQoLProtocol.SettingsUiPath, HeadhunterQoLProtocol.SettingsWindowId);
        if (!window.IsOpen)
        {
            ctx.Logger.Warn("Headhunter Advanced Options window failed to open.");
            Discard(window);
            return;
        }

        IUiControl? frame = window.Find<IUiControl>(HeadhunterQoLProtocol.SettingsWindowId) ?? window as IUiControl;
        if (frame is null || window.Find<ILabel>("adv_title") is null)
        {
            Discard(window);
            return;
        }

        _advWindow = window;
        window.Closed += OnAdvWindowClosed;
        _advFrame = frame;
        _advCloseControl = window.Find<IUiControl>("adv_close_button");
        _advCloseButton = window.Find<IButton>("adv_close_button");
        if (_advCloseButton is not null) _advCloseButton.Clicked += CloseAdvancedOptions;

        _advPolyControl = window.Find<IUiControl>("adv_poly_button");
        _advIconsControl = window.Find<IUiControl>("adv_icons_button");
        _advHoverControl = window.Find<IUiControl>("adv_hover_button");
        _advSourceControl = window.Find<IUiControl>("adv_source_button");
        _advSortControl = window.Find<IUiControl>("adv_sort_button");
        _advPauseControl = window.Find<IUiControl>("adv_pause_button");
        _advShroudControl = window.Find<IUiControl>("adv_shroud_button");
        _advClutterControl = window.Find<IUiControl>("adv_clutter_button");
        _advSizeControl = window.Find<IUiControl>("adv_size_button");
        _advRmbRemoveControl = window.Find<IUiControl>("adv_rmb_remove_button");
        _advClearControl = window.Find<IUiControl>("adv_clear_button");
        _advEssenceControl = window.Find<IUiControl>("adv_essence_button");
        _advTormentControl = window.Find<IUiControl>("adv_torment_button");
        _advDeliriumControl = window.Find<IUiControl>("adv_delirium_button");
        _advWispControl = window.Find<IUiControl>("adv_wisp_button");
        _advMagicControl = window.Find<IUiControl>("adv_magic_button");

        _advActionByHandle.Clear();
        void MapAdv(IUiControl? ctrl, int act)
        {
            if (ctrl is { NativeHandle: var h } && h != 0) _advActionByHandle[h] = act;
        }
        MapAdv(_advCloseControl, -1);
        MapAdv(_advPolyControl, 1);
        MapAdv(_advIconsControl, 2);
        MapAdv(_advHoverControl, 3);
        MapAdv(_advSourceControl, 4);
        MapAdv(_advSortControl, 5);
        MapAdv(_advPauseControl, 6);
        MapAdv(_advShroudControl, 7);
        MapAdv(_advClutterControl, 8);
        MapAdv(_advSizeControl, 9);
        MapAdv(_advRmbRemoveControl, 16);
        MapAdv(_advClearControl, 10);
        MapAdv(_advEssenceControl, 11);
        MapAdv(_advTormentControl, 12);
        MapAdv(_advDeliriumControl, 13);
        MapAdv(_advWispControl, 14);
        MapAdv(_advMagicControl, 15);

        _advPolyButton = window.Find<IButton>("adv_poly_button");
        _advIconsButton = window.Find<IButton>("adv_icons_button");
        _advHoverButton = window.Find<IButton>("adv_hover_button");
        _advSourceButton = window.Find<IButton>("adv_source_button");
        _advSortButton = window.Find<IButton>("adv_sort_button");
        _advPauseButton = window.Find<IButton>("adv_pause_button");
        _advShroudButton = window.Find<IButton>("adv_shroud_button");
        _advClutterButton = window.Find<IButton>("adv_clutter_button");
        _advSizeButton = window.Find<IButton>("adv_size_button");
        _advRmbRemoveButton = window.Find<IButton>("adv_rmb_remove_button");
        _advClearButton = window.Find<IButton>("adv_clear_button");
        _advEssenceButton = window.Find<IButton>("adv_essence_button");
        _advTormentButton = window.Find<IButton>("adv_torment_button");
        _advDeliriumButton = window.Find<IButton>("adv_delirium_button");
        _advWispButton = window.Find<IButton>("adv_wisp_button");
        _advMagicButton = window.Find<IButton>("adv_magic_button");

        if (_advPolyButton is not null) _advPolyButton.Clicked += OnAdvPolyClicked;
        if (_advIconsButton is not null) _advIconsButton.Clicked += OnAdvIconsClicked;
        if (_advHoverButton is not null) _advHoverButton.Clicked += OnAdvHoverClicked;
        if (_advSourceButton is not null) _advSourceButton.Clicked += OnAdvSourceClicked;
        if (_advSortButton is not null) _advSortButton.Clicked += OnAdvSortClicked;
        if (_advPauseButton is not null) _advPauseButton.Clicked += OnAdvPauseClicked;
        if (_advShroudButton is not null) _advShroudButton.Clicked += OnAdvShroudClicked;
        if (_advClutterButton is not null) _advClutterButton.Clicked += OnAdvClutterClicked;
        if (_advSizeButton is not null) _advSizeButton.Clicked += OnAdvSizeClicked;
        if (_advRmbRemoveButton is not null) _advRmbRemoveButton.Clicked += OnAdvRmbRemoveClicked;
        if (_advClearButton is not null) _advClearButton.Clicked += OnAdvClearClicked;
        if (_advEssenceButton is not null) _advEssenceButton.Clicked += OnAdvEssenceClicked;
        if (_advTormentButton is not null) _advTormentButton.Clicked += OnAdvTormentClicked;
        if (_advDeliriumButton is not null) _advDeliriumButton.Clicked += OnAdvDeliriumClicked;
        if (_advWispButton is not null) _advWispButton.Clicked += OnAdvWispClicked;
        if (_advMagicButton is not null) _advMagicButton.Clicked += OnAdvMagicClicked;

        _advPolyLabel = window.Find<ILabel>("adv_poly_label");
        _advIconsLabel = window.Find<ILabel>("adv_icons_label");
        _advHoverLabel = window.Find<ILabel>("adv_hover_label");
        _advSourceLabel = window.Find<ILabel>("adv_source_label");
        _advSortLabel = window.Find<ILabel>("adv_sort_label");
        _advPauseLabel = window.Find<ILabel>("adv_pause_label");
        _advShroudLabel = window.Find<ILabel>("adv_shroud_label");
        _advClutterLabel = window.Find<ILabel>("adv_clutter_label");
        _advSizeLabel = window.Find<ILabel>("adv_size_label");
        _advRmbRemoveLabel = window.Find<ILabel>("adv_rmb_remove_label");
        _advEssenceLabel = window.Find<ILabel>("adv_essence_label");
        _advTormentLabel = window.Find<ILabel>("adv_torment_label");
        _advDeliriumLabel = window.Find<ILabel>("adv_delirium_label");
        _advWispLabel = window.Find<ILabel>("adv_wisp_label");
        _advMagicLabel = window.Find<ILabel>("adv_magic_label");

        PlaceLeftOfMainMenu(frame, _panelFrame);
        UpdateAdvancedLabels();
    }

    void OnAdvPolyClicked() => ExecuteAdvancedAction(1);
    void OnAdvIconsClicked() => ExecuteAdvancedAction(2);
    void OnAdvHoverClicked() => ExecuteAdvancedAction(3);
    void OnAdvSourceClicked() => ExecuteAdvancedAction(4);
    void OnAdvSortClicked() => ExecuteAdvancedAction(5);
    void OnAdvPauseClicked() => ExecuteAdvancedAction(6);
    void OnAdvShroudClicked() => ExecuteAdvancedAction(7);
    void OnAdvClutterClicked() => ExecuteAdvancedAction(8);
    void OnAdvSizeClicked() => ExecuteAdvancedAction(9);
    void OnAdvRmbRemoveClicked() => ExecuteAdvancedAction(16);
    void OnAdvClearClicked() => ExecuteAdvancedAction(10);
    void OnAdvEssenceClicked() => ExecuteAdvancedAction(11);
    void OnAdvTormentClicked() => ExecuteAdvancedAction(12);
    void OnAdvDeliriumClicked() => ExecuteAdvancedAction(13);
    void OnAdvWispClicked() => ExecuteAdvancedAction(14);
    void OnAdvMagicClicked() => ExecuteAdvancedAction(15);

    void CloseAdvancedOptions()
    {
        IUiWindow? window = _advWindow;
        DetachAdvancedWindow();
        if (window is not null)
        {
            window.Closed -= OnAdvWindowClosed;
            window.Visible = false;
            if (window.IsOpen) window.Close();
        }
    }

    void OnAdvWindowClosed() => DetachAdvancedWindow();

    void DetachAdvancedWindow()
    {
        if (_advCloseButton is not null) _advCloseButton.Clicked -= CloseAdvancedOptions;
        if (_advPolyButton is not null) _advPolyButton.Clicked -= OnAdvPolyClicked;
        if (_advIconsButton is not null) _advIconsButton.Clicked -= OnAdvIconsClicked;
        if (_advHoverButton is not null) _advHoverButton.Clicked -= OnAdvHoverClicked;
        if (_advSourceButton is not null) _advSourceButton.Clicked -= OnAdvSourceClicked;
        if (_advSortButton is not null) _advSortButton.Clicked -= OnAdvSortClicked;
        if (_advPauseButton is not null) _advPauseButton.Clicked -= OnAdvPauseClicked;
        if (_advShroudButton is not null) _advShroudButton.Clicked -= OnAdvShroudClicked;
        if (_advClutterButton is not null) _advClutterButton.Clicked -= OnAdvClutterClicked;
        if (_advSizeButton is not null) _advSizeButton.Clicked -= OnAdvSizeClicked;
        if (_advRmbRemoveButton is not null) _advRmbRemoveButton.Clicked -= OnAdvRmbRemoveClicked;
        if (_advClearButton is not null) _advClearButton.Clicked -= OnAdvClearClicked;
        if (_advEssenceButton is not null) _advEssenceButton.Clicked -= OnAdvEssenceClicked;
        if (_advTormentButton is not null) _advTormentButton.Clicked -= OnAdvTormentClicked;
        if (_advDeliriumButton is not null) _advDeliriumButton.Clicked -= OnAdvDeliriumClicked;
        if (_advWispButton is not null) _advWispButton.Clicked -= OnAdvWispClicked;
        if (_advMagicButton is not null) _advMagicButton.Clicked -= OnAdvMagicClicked;
        _advWindow = null;
        _advFrame = null;
        _advActionByHandle.Clear();
        _advCloseControl = _advPolyControl = _advIconsControl = _advHoverControl = _advSourceControl = _advSortControl = _advPauseControl = null;
        _advShroudControl = _advClutterControl = _advSizeControl = _advRmbRemoveControl = _advClearControl = null;
        _advEssenceControl = _advTormentControl = _advDeliriumControl = _advWispControl = _advMagicControl = null;
        _advCloseButton = _advPolyButton = _advIconsButton = _advHoverButton = _advSourceButton = _advSortButton = _advPauseButton = null;
        _advShroudButton = _advClutterButton = _advSizeButton = _advRmbRemoveButton = _advClearButton = null;
        _advEssenceButton = _advTormentButton = _advDeliriumButton = _advWispButton = _advMagicButton = null;
        _advPolyLabel = _advIconsLabel = _advHoverLabel = _advSourceLabel = _advSortLabel = _advPauseLabel = null;
        _advShroudLabel = _advClutterLabel = _advSizeLabel = _advRmbRemoveLabel = null;
        _advEssenceLabel = _advTormentLabel = _advDeliriumLabel = _advWispLabel = _advMagicLabel = null;
        _pendingAdvClose = false;
        _pendingAdvAction = 0;
    }

    static void PlaceLeftOfMainMenu(IUiControl advFrame, IUiControl mainPanel)
    {
        advFrame.SetPosition(0f, 0f);
        UiRect at = advFrame.Rect;
        UiRect main = mainPanel.Rect;
        if (at.Width <= 0f || at.Height <= 0f || main.Width <= 0f) return;

        float unit = at.Height / AdvHeight;
        float x = Math.Max(0f, main.X - at.Width - (AdvGapLayoutUnits * unit));
        float y = main.Y;
        advFrame.SetPosition(x - at.X, y - at.Y);
    }

    void UpdateAdvancedLabels()
    {
        if (_advPolyLabel is not null)
            _advPolyLabel.Text = $"{(_polychromaticBuffIcon ? "[x]" : "[ ]")} Polychromatic Icon";
        if (_advIconsLabel is not null)
            _advIconsLabel.Text = $"{(_showRowIcons ? "[x]" : "[ ]")} Show Modifier Icons";
        if (_advHoverLabel is not null)
            _advHoverLabel.Text = $"{(_hoverDescriptions ? "[x]" : "[ ]")} Hover Descriptions";
        if (_advSourceLabel is not null)
            _advSourceLabel.Text = $"{(_showSourceTags ? "[x]" : "[ ]")} Show Source Tags";
        if (_advPauseLabel is not null)
            _advPauseLabel.Text = $"{(_freezeOnPause ? "[x]" : "[ ]")} Freeze on Pause";
        if (_advSortLabel is not null)
            _advSortLabel.Text = _sortMode switch
            {
                BuffSortMode.TimeAsc => "Sort: Shortest First",
                BuffSortMode.NameAsc => "Sort: A -> Z",
                BuffSortMode.NameDesc => "Sort: Z -> A",
                BuffSortMode.Category => "Sort: By Category",
                BuffSortMode.Source => "Sort: By Source",
                _ => "Sort: Longest First",
            };
        if (_advShroudLabel is not null)
            _advShroudLabel.Text = $"{(_blockShroudWalker ? "[x]" : "[ ]")} No Teleporting (Shroud)";
        if (_advClutterLabel is not null)
            _advClutterLabel.Text = $"{(_hideVisualClutter ? "[x]" : "[ ]")} Hide Visual Clutter";
        if (_advSizeLabel is not null)
            _advSizeLabel.Text = $"{(_disableGiantSize ? "[x]" : "[ ]")} Cap Character Size";
        if (_advRmbRemoveLabel is not null)
            _advRmbRemoveLabel.Text = $"{(_rightClickRemove ? "[x]" : "[ ]")} Right Click to Remove Buffs";
        if (_advEssenceLabel is not null)
            _advEssenceLabel.Text = $"{(_stealEssenceMods ? "[x]" : "[ ]")} Steal Essence Mods";
        if (_advTormentLabel is not null)
            _advTormentLabel.Text = $"{(_stealTormentedMods ? "[x]" : "[ ]")} Steal Tormented Grips";
        if (_advDeliriumLabel is not null)
            _advDeliriumLabel.Text = $"{(_stealDeliriumMods ? "[x]" : "[ ]")} Steal Delirium Mods";
        if (_advWispLabel is not null)
            _advWispLabel.Text = $"{(_stealWispMods ? "[x]" : "[ ]")} Steal Wisp Mods";
        if (_advMagicLabel is not null)
            _advMagicLabel.Text = $"{(_stealMagicMods ? "[x]" : "[ ]")} Steal Magic Mods";
    }

    bool HitAdvCloseCorner(MouseEventArgs args)
    {
        if (_advFrame is null) return false;
        UiRect r = _advFrame.Rect;
        if (r.Width <= 0f || r.Height <= 0f) return false;
        float unit = r.Height / AdvHeight;
        float pad = (AdvPad + AdvCloseSize + 6f) * unit;
        return args.X >= r.X + r.Width - pad && args.X <= r.X + r.Width
            && args.Y >= r.Y && args.Y <= r.Y + pad;
    }

    void HideDescription()
    {
        _hoveredRow = _pinnedRow = -1;
        if (_tipBox is { } tip) { tip.Visible = false; tip.SetPosition(0f, TipParkedY); }
    }

    /// <summary>Wrapped description lines per mod Id, built once and reused.</summary>
    string[] DescriptionLines(string modId)
    {
        if (_descriptionCache.TryGetValue(modId, out string[]? cached)) return cached;
        string text = HeadhunterModDescriptions.Get(modId);
        var lines = new List<string>();
        foreach (string line in text.Split(" / ")) Wrap(line, TipWrapChars, lines);
        if (lines.Count > TipMaxLines) lines.RemoveRange(TipMaxLines, lines.Count - TipMaxLines);
        return _descriptionCache[modId] = [.. lines];
    }

    static void Wrap(string line, int width, List<string> output)
    {
        while (line.Length > width)
        {
            int cut = line.LastIndexOf(' ', width);
            if (cut <= 0) cut = width;
            output.Add(line[..cut].TrimEnd());
            line = "  " + line[cut..].TrimStart(); // indent continuations: one effect, several lines
        }
        output.Add(line);
    }

    // ───────────────────────── data and rendering ─────────────────────────

    void ScrollBy(int delta)
    {
        if (!IsPanelOpen) return;
        int next = Math.Clamp(_scrollIndex + delta, 0, MaxScroll());
        if (next == _scrollIndex) return;
        _scrollIndex = next;
        RenderPanel();
    }

    int MaxScroll() => Math.Max(0, _buffs.Count - HeadhunterQoLProtocol.VisibleRows);

    void NotifyServerOpen(bool open)
    {
        if (_serverNotifiedOpen == open) return;
        _serverNotifiedOpen = open;
        if (!_unloading && _context is { } ctx)
        {
            ctx.Net.Send(new HeadhunterTabStateRequest(open));
            if (open && (_blockShroudWalker || _hideVisualClutter || _disableGiantSize))
                SendOptionsToServer(ctx);
        }
    }

    void HandleSnapshot(HeadhunterSnapshotNotification snapshot)
    {
        _paused = snapshot.Paused;
        if (_paused) _timerElapsed = 0f;
        _buffs.Clear();
        foreach (var entry in snapshot.Buffs)
        {
            if (entry.RemainingSeconds <= 0) continue;
            _buffs.Add(new LiveBuff { Name = entry.Name, ModId = entry.ModId, Source = entry.Source, RemainingSeconds = entry.RemainingSeconds });
        }
        SortBuffs();
        if (IsPanelOpen) RenderPanel();
    }

    void SortBuffs()
    {
        switch (_sortMode)
        {
            case BuffSortMode.TimeAsc:
                _buffs.Sort(static (a, b) =>
                {
                    int cmp = a.RemainingSeconds.CompareTo(b.RemainingSeconds);
                    return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
                });
                break;
            case BuffSortMode.NameAsc:
                _buffs.Sort(static (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));
                break;
            case BuffSortMode.NameDesc:
                _buffs.Sort(static (a, b) => StringComparer.OrdinalIgnoreCase.Compare(b.Name, a.Name));
                break;
            case BuffSortMode.Category:
                _buffs.Sort(static (a, b) =>
                {
                    int cmp = CategoryOrder(a.ModId).CompareTo(CategoryOrder(b.ModId));
                    if (cmp != 0) return cmp;
                    cmp = b.RemainingSeconds.CompareTo(a.RemainingSeconds);
                    return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
                });
                break;
            case BuffSortMode.Source:
                _buffs.Sort(static (a, b) =>
                {
                    int cmp = StringComparer.Ordinal.Compare(a.Source, b.Source);
                    if (cmp != 0) return cmp;
                    cmp = b.RemainingSeconds.CompareTo(a.RemainingSeconds);
                    return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
                });
                break;
            default:
                _buffs.Sort(static (a, b) =>
                {
                    int cmp = b.RemainingSeconds.CompareTo(a.RemainingSeconds);
                    return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
                });
                break;
        }
    }

    static int CategoryOrder(string modId)
    {
        if (modId.StartsWith("Essence", StringComparison.Ordinal) || modId.StartsWith("RemnantOfCorruption", StringComparison.Ordinal)
            || modId.StartsWith("DecayOnHitEssence", StringComparison.Ordinal)) return 0;
        if (modId.StartsWith("Torment", StringComparison.Ordinal)) return 1;
        if (modId.StartsWith("MonsterAffliction", StringComparison.Ordinal)) return 2;
        if (modId.StartsWith("AzmeriDust", StringComparison.Ordinal)) return 3;
        if (modId.Contains("Touched", StringComparison.Ordinal)) return 4;
        if (modId.Contains("Aura", StringComparison.Ordinal)) return 5;
        return 6;
    }

    void RenderPanel()
    {
        if (!IsPanelOpen) return;

        int total = _buffs.Count;
        int maxScroll = MaxScroll();
        _scrollIndex = Math.Min(_scrollIndex, maxScroll);
        if (_titleLabel is not null) _titleLabel.Text = total > 0 ? $"Headhunter QoL ({total})" : "Headhunter QoL";

        for (int i = 0; i < HeadhunterQoLProtocol.VisibleRows; i++)
        {
            int idx = _scrollIndex + i;
            bool hasBuff = idx < total;
            (string name, string timer) = total == 0 && i == 0 ? ("No active Headhunter buffs.", "")
                : hasBuff ? (FormatBuffName(_buffs[idx]), FormatTimer(_buffs[idx].RemainingSeconds))
                : ("", "");
            if (_nameLabels[i] is { } nameLabel) { nameLabel.Text = name; nameLabel.Visible = name.Length > 0; }
            if (_timerLabels[i] is { } timerLabel) { timerLabel.Text = timer; timerLabel.Visible = timer.Length > 0; }
        }

        RenderRowIcons(_showRowIcons ? total : 0);

        if (_scrollLabel is not null)
        {
            _scrollLabel.Text = total == 0 ? "Alt+H to close"
                : total <= HeadhunterQoLProtocol.VisibleRows ? $"{total} active"
                : $"{_scrollIndex + 1}-{Math.Min(_scrollIndex + HeadhunterQoLProtocol.VisibleRows, total)} of {total}";
        }
        if (_prevButton is not null) _prevButton.Enabled = _scrollIndex > 0;
        if (_nextButton is not null) _nextButton.Enabled = _scrollIndex < maxScroll;

        if (_scrollThumb is { } thumb)
        {
            // Thumb size = visible share; top = scroll progress. SetPosition is centre-relative: convert.
            int visible = HeadhunterQoLProtocol.VisibleRows;
            float thumbH = total <= visible
                ? ScrollTrackHeight
                : Math.Clamp(ScrollTrackHeight * (float)visible / total, MinThumbHeight, ScrollTrackHeight);
            float top = maxScroll == 0 ? 0f : (ScrollTrackHeight - thumbH) * _scrollIndex / maxScroll;
            thumb.SetSize(ScrollBarWidth - 2, thumbH);
            thumb.SetPosition(0f, top - ((ScrollTrackHeight - thumbH) / 2f));
        }
    }

    void RenderRowIcons(int total)
    {
        Span<int> desired = stackalloc int[HeadhunterQoLProtocol.VisibleRows];
        desired.Fill(-1);

        if (total > 0 && _panelFrame is not null && _scrollTrack is not null)
        {
            for (int i = 0; i < HeadhunterQoLProtocol.VisibleRows; i++)
            {
                int idx = _scrollIndex + i;
                if (idx >= total) break;
                desired[i] = HeadhunterModIcons.RentSlot(_buffs[idx].ModId, desired[..i]);
            }
        }

        // Fast path: 0 native UI calls on 0.25s timer ticks when the visible row slots haven't changed.
        bool changed = false;
        for (int i = 0; i < desired.Length; i++)
        {
            if (_rowAssignedSlot[i] != desired[i]) { changed = true; break; }
        }
        if (!changed) return;

        // Park only slots that are no longer visible in any row.
        for (int i = 0; i < _rowAssignedSlot.Length; i++)
        {
            int prevSlot = _rowAssignedSlot[i];
            if (prevSlot >= 0 && !desired.Contains(prevSlot) && _modIconFrames[prevSlot] is { } prev)
            {
                prev.Visible = false;
                prev.SetPosition(0f, TipParkedY);
            }
        }

        if (_panelFrame is null || _scrollTrack is not { } track)
        {
            Array.Fill(_rowAssignedSlot, -1);
            return;
        }

        UiRect panel = _panelFrame.Rect;
        UiRect t = track.Rect;
        if (panel.Width <= 0f || t.Height <= 0f)
        {
            Array.Fill(_rowAssignedSlot, -1);
            return;
        }

        float rowH = t.Height / HeadhunterQoLProtocol.VisibleRows;
        float unit = rowH / RowHeight;
        float iconLeft = panel.X + ((PanelPad + 6f) * unit);
        float yInset = ((RowHeight - HeadhunterModIcons.IconSize) * 0.5f) * unit;

        for (int i = 0; i < desired.Length; i++)
        {
            int slot = desired[i];
            int prev = _rowAssignedSlot[i];
            _rowAssignedSlot[i] = slot;
            if (slot < 0 || slot == prev) continue;
            if (_modIconFrames[slot] is not { } frame) continue;

            frame.Visible = true;
            if (float.IsNaN(_iconOriginX))
            {
                frame.SetPosition(0f, 0f);
                UiRect at = frame.Rect;
                _iconOriginX = at.X;
                _iconOriginY = at.Y;
            }
            float ty = t.Y + (i * rowH) + yInset;
            frame.SetPosition(iconLeft - _iconOriginX, ty - _iconOriginY);
        }
    }

    string FormatBuffName(LiveBuff buff) =>
        !_showSourceTags || string.Equals(buff.Source, "HH", StringComparison.Ordinal) ? buff.Name : $"{buff.Name} [{buff.Source}]";

    static string FormatTimer(double remainingSeconds)
    {
        int total = Math.Max(0, (int)Math.Ceiling(remainingSeconds));
        return string.Create(CultureInfo.InvariantCulture, $"{total / 60}:{total % 60:D2}");
    }

    void DispatchOnGameThread(Action action)
    {
        if (_unloading || _context is not { } ctx) return;
        if (ctx.Scheduler.IsOnGameThread) { action(); return; }
        ctx.Scheduler.RunOnGameThread(() => { if (!_unloading) action(); });
    }

    // ───────────────────────── layout ─────────────────────────

    /// <summary>The panel's .ui layout: title bar, list of rows with cell dividers and a scroll bar, footer,
    /// credit line, and the description box (a direct child of the panel so it overlays the list).</summary>
    static string BuildPanelUiMarkup()
    {
        const int listHeight = (ListPadY * 2) + ScrollTrackHeight;
        const int timerW = 62;
        const int timerX = Inner - ScrollBarWidth - 4 - 6 - timerW; // right-aligned, just left of the scroll bar
        const int iconX = 6;
        const int iconSize = HeadhunterModIcons.IconSize;
        const int nameX = iconX + iconSize + 8;
        const int nameW = timerX - 8 - nameX;
        const int titleSide = TitleButtonSize + 4; // symmetric so the title stays centred clear of the X

        var sb = new StringBuilder(32768);
        sb.AppendLine("// Headhunter QoL panel (3.29.3d)");
        sb.AppendLine("<DEFINITIONS>");
        sb.AppendLine("begin Frame");
        sb.AppendLine($"\tid = {HeadhunterQoLProtocol.PanelWindowId};");
        sb.AppendLine("\taspect_mode = scaley;");
        sb.AppendLine($"\tsize = {PanelWidth}, {listHeight + 150};");
        sb.AppendLine("\tauto_size = false, false;");
        sb.AppendLine("\tvisible = true;");
        sb.AppendLine("\tmouse_enabled = true;");
        sb.AppendLine("\tpropagate_properties = false;");
        sb.AppendLine("\tbackground_colour = argb( 232, 12, 14, 20 );");
        sb.AppendLine("\tpixel_border_colour = rgb( 137, 100, 64 );");

        sb.AppendLine("\tbegin StackLayout");
        sb.AppendLine("\t\tid = body;");
        sb.AppendLine("\t\tauto_size = true, true;");
        sb.AppendLine($"\t\tmargin = {PanelPad}, 10, {PanelPad}, 12;");
        sb.AppendLine("\t\tfloat = centre;");

        // Title bar: title + X.
        sb.AppendLine("\t\tbegin Frame");
        sb.AppendLine("\t\t\tid = title_bar;");
        sb.AppendLine($"\t\t\tsize = {Inner}, {TitleButtonSize};");
        sb.AppendLine("\t\t\tmargin = 0, 0, 0, 6;");
        sb.AppendLine("\t\t\tbegin Label");
        sb.AppendLine("\t\t\t\tid = title_label;");
        sb.AppendLine($"\t\t\t\tlocation = {titleSide}, 0;");
        sb.AppendLine($"\t\t\t\tsize = {Inner - (titleSide * 2)}, {TitleButtonSize};");
        sb.AppendLine("\t\t\t\tauto_size = false;");
        sb.AppendLine("\t\t\t\ttext_align = MiddleCentre;");
        sb.AppendLine("\t\t\t\tfont = Fonts.NormalSC;");
        sb.AppendLine("\t\t\t\tforeground_colour = rgb( 227, 194, 146 );");
        sb.AppendLine("\t\t\t\toutline_colour = rgb( 0, 0, 0 );");
        sb.AppendLine("\t\t\t\ttext = \"Headhunter QoL\";");
        sb.AppendLine("\t\t\tend");
        sb.AppendLine("\t\t\tbegin Button");
        sb.AppendLine("\t\t\t\tid = close_button;");
        sb.AppendLine($"\t\t\t\tlocation = {Inner - TitleButtonSize}, 0;");
        sb.AppendLine($"\t\t\t\tsize = {TitleButtonSize}, {TitleButtonSize};");
        sb.AppendLine("\t\t\t\tmouse_enabled = true;");
        sb.AppendLine("\t\t\t\ttext = \"\";");
        sb.AppendLine("\t\t\t\tbegin Frame");
        sb.AppendLine("\t\t\t\t\tlocation = 3, 3;");
        sb.AppendLine($"\t\t\t\t\tsize = {TitleButtonSize - 6}, {TitleButtonSize - 6};");
        sb.AppendLine("\t\t\t\t\tmouse_enabled = false;");
        sb.AppendLine("\t\t\t\t\tbackground = \"Art/2DArt/UIImages/Common/ButtonCloseNormal\", stretch;");
        sb.AppendLine("\t\t\t\tend");
        sb.AppendLine("\t\t\tend");
        sb.AppendLine("\t\tend");

        sb.AppendLine("\t\tbegin Frame");
        sb.AppendLine("\t\t\tid = header_divider;");
        sb.AppendLine("\t\t\tfloat = centre;");
        sb.AppendLine("\t\t\tbackground = \"Art/2DArt/UIImages/InGame/Divider\", stretch;");
        sb.AppendLine($"\t\t\tsize = {Inner - 12}, 8;");
        sb.AppendLine("\t\t\tmargin = 0, 0, 0, 8;");
        sb.AppendLine("\t\tend");

        // List: rows, cell dividers, scroll bar.
        sb.AppendLine("\t\tbegin Frame");
        sb.AppendLine("\t\t\tid = buffs_box;");
        sb.AppendLine($"\t\t\tsize = {Inner}, {listHeight};");
        sb.AppendLine("\t\t\tmargin = 0, 0, 0, 8;");
        sb.AppendLine("\t\t\tbackground_colour = argb( 210, 18, 21, 29 );");
        sb.AppendLine("\t\t\tpixel_border_colour = rgb( 98, 78, 56 );");
        for (int i = 0; i < HeadhunterQoLProtocol.VisibleRows; i++)
        {
            int y = ListPadY + (i * RowHeight);
            sb.AppendLine("\t\t\tbegin Frame");
            sb.AppendLine($"\t\t\t\tid = row_zone_{i};");
            sb.AppendLine($"\t\t\t\tlocation = 6, {y};");
            sb.AppendLine($"\t\t\t\tsize = {timerX + timerW - 6}, {RowHeight};");
            sb.AppendLine("\t\t\t\tmouse_enabled = true;");
            sb.AppendLine("\t\t\tend");
            AppendLabel(sb, "\t\t\t", $"row_name_{i}", nameX, y, nameW, RowHeight, "MiddleLeft", "Fonts.Small", "rgb( 200, 174, 130 )");
            AppendLabel(sb, "\t\t\t", $"row_timer_{i}", timerX, y, timerW, RowHeight, "MiddleRight", "Fonts.Small", "rgb( 227, 194, 146 )");
            if (i < HeadhunterQoLProtocol.VisibleRows - 1)
            {
                sb.AppendLine("\t\t\tbegin Frame");
                sb.AppendLine($"\t\t\t\tid = row_divider_{i};");
                sb.AppendLine($"\t\t\t\tlocation = 6, {y + RowHeight - 1};");
                sb.AppendLine($"\t\t\t\tsize = {timerX + timerW}, 2;");
                sb.AppendLine("\t\t\t\tmouse_enabled = false;");
                sb.AppendLine("\t\t\t\tbackground_colour = argb( 255, 137, 100, 64 );");
                sb.AppendLine("\t\t\tend");
            }
        }
        sb.AppendLine("\t\t\tbegin Frame");
        sb.AppendLine("\t\t\t\tid = scroll_track;");
        sb.AppendLine($"\t\t\t\tlocation = {Inner - ScrollBarWidth - 4}, {ListPadY};");
        sb.AppendLine($"\t\t\t\tsize = {ScrollBarWidth}, {ScrollTrackHeight};");
        sb.AppendLine("\t\t\t\tbackground_colour = argb( 200, 8, 9, 12 );");
        sb.AppendLine("\t\t\t\tpixel_border_colour = rgb( 70, 56, 40 );");
        sb.AppendLine("\t\t\t\tbegin Frame");
        sb.AppendLine("\t\t\t\t\tid = scroll_thumb;");
        sb.AppendLine($"\t\t\t\t\tsize = {ScrollBarWidth - 2}, {ScrollTrackHeight};");
        sb.AppendLine("\t\t\t\t\tbackground_colour = argb( 235, 137, 100, 64 );");
        sb.AppendLine("\t\t\t\t\tpixel_border_colour = rgb( 200, 160, 110 );");
        sb.AppendLine("\t\t\t\tend");
        sb.AppendLine("\t\t\tend");
        sb.AppendLine("\t\tend");

        // Footer: Up, Down, status, and native PoE "Adv. ops" Button (hover/press animation + click sound) at bottom-right.
        sb.AppendLine("\t\tbegin Frame");
        sb.AppendLine("\t\t\tid = footer_bar;");
        sb.AppendLine($"\t\t\tsize = {Inner}, 36;");
        const int upW = 56;
        const int downW = 76;
        const int advBtnW = 122;
        AppendFooterButton(sb, "prev", 0, "Up", upW);
        AppendFooterButton(sb, "next", upW + 6, "Down", downW);
        int statusX = upW + 6 + downW + 4;
        AppendLabel(sb, "\t\t\t", "scroll_label", statusX, 0, Inner - statusX - advBtnW - 4, 36, "MiddleCentre", "Fonts.Small", "rgb( 176, 168, 152 )", "Alt+H to close");
        sb.AppendLine("\t\t\tbegin Button");
        sb.AppendLine("\t\t\t\tid = settings_button;");
        sb.AppendLine($"\t\t\t\tlocation = {Inner - advBtnW}, 0;");
        sb.AppendLine($"\t\t\t\tsize = {advBtnW}, 36;");
        sb.AppendLine("\t\t\t\tmouse_enabled = true;");
        sb.AppendLine("\t\t\t\ttext = \"\";");
        sb.AppendLine("\t\t\t\tbegin Frame");
        sb.AppendLine("\t\t\t\t\tlocation = 8, 8;");
        sb.AppendLine("\t\t\t\t\tsize = 20, 20;");
        sb.AppendLine("\t\t\t\t\tmouse_enabled = false;");
        sb.AppendLine($"\t\t\t\t\tbackground = \"{SettingsIconSprite}\", stretch;");
        sb.AppendLine("\t\t\t\tend");
        AppendLabel(sb, "\t\t\t\t", "settings_label", 32, 0, advBtnW - 38, 36, "MiddleLeft", "Fonts.Small", "rgb( 244, 212, 160 )", "Adv. ops");
        sb.AppendLine("\t\t\tend");
        sb.AppendLine("\t\tend");

        sb.AppendLine("\t\tbegin Label");
        sb.AppendLine("\t\t\tid = credit_label;");
        sb.AppendLine($"\t\t\tsize = {Inner}, 16;");
        sb.AppendLine("\t\t\tauto_size = false;");
        sb.AppendLine("\t\t\ttext_align = MiddleCentre;");
        sb.AppendLine("\t\t\tfont = Fonts.Small;");
        sb.AppendLine("\t\t\tforeground_colour = rgb( 128, 118, 102 );");
        sb.AppendLine("\t\t\ttext = \"mod by shefskii\";");
        sb.AppendLine("\t\tend");
        sb.AppendLine("\tend");


        // Compact pool of 29x29 single-Frame icon controls (no nested child Frames and no background_colour tint):
        // ~6x fewer native controls than per-mod pairs, keeping Alt+H frame time lean even in dense maps.
        for (int k = 0; k < HeadhunterModIcons.TotalSlots; k++)
        {
            sb.AppendLine("\tbegin Frame");
            sb.AppendLine($"\t\tid = mod_icon_{k};");
            sb.AppendLine($"\t\tsize = {iconSize}, {iconSize};");
            sb.AppendLine("\t\tvisible = false;");
            sb.AppendLine("\t\tmouse_enabled = false;");
            sb.AppendLine($"\t\tbackground = \"{HeadhunterModIcons.SpriteAt(k)}\", stretch;");
            if (HeadhunterModIcons.TintAt(k) is { } tint)
                sb.AppendLine($"\t\tbackground_colour = {tint};");
            sb.AppendLine("\tend");
        }

        // Description box: parked off-screen until shown; click-through so it never steals hover from rows.
        sb.AppendLine("\tbegin Frame");
        sb.AppendLine("\t\tid = tip_box;");
        sb.AppendLine($"\t\tsize = {TipWidth}, {TipHeight(TipMaxLines)};");
        sb.AppendLine("\t\tvisible = false;");
        sb.AppendLine("\t\tmouse_enabled = false;");
        sb.AppendLine("\t\tbackground_colour = argb( 245, 6, 6, 12 );");
        sb.AppendLine("\t\tpixel_border_colour = rgb( 96, 96, 176 );");
        AppendLabel(sb, "\t\t", "tip_title", 10, TipPadY, TipWidth - 20, TipTitleHeight, "MiddleLeft", "Fonts.SmallNormalSC", "rgb( 227, 194, 146 )");
        for (int k = 0; k < TipMaxLines; k++)
            AppendLabel(sb, "\t\t", $"tip_line_{k}", 10, TipPadY + TipTitleHeight + (k * TipLineHeight), TipWidth - 20, TipLineHeight, "MiddleLeft", "Fonts.Small", "rgb( 136, 136, 255 )");
        sb.AppendLine("\tend");

        sb.AppendLine("end");
        return sb.ToString();
    }

    /// <summary>Separate Advanced Options window (~60% of the main menu), opened right to the left of it.</summary>
    static string BuildAdvancedOptionsUiMarkup()
    {
        const int titleSide = AdvCloseSize + 4;
        var sb = new StringBuilder(4096);
        sb.AppendLine("// Headhunter QoL Advanced Options window (3.29.3d)");
        sb.AppendLine("<DEFINITIONS>");
        sb.AppendLine("begin Frame");
        sb.AppendLine($"\tid = {HeadhunterQoLProtocol.SettingsWindowId};");
        sb.AppendLine("\taspect_mode = scaley;");
        sb.AppendLine($"\tsize = {AdvWidth}, {AdvHeight};");
        sb.AppendLine("\tauto_size = false, false;");
        sb.AppendLine("\tvisible = true;");
        sb.AppendLine("\tmouse_enabled = true;");
        sb.AppendLine("\tpropagate_properties = false;");
        sb.AppendLine("\tbackground_colour = argb( 236, 12, 14, 20 );");
        sb.AppendLine("\tpixel_border_colour = rgb( 137, 100, 64 );");

        sb.AppendLine("\tbegin StackLayout");
        sb.AppendLine("\t\tid = adv_body;");
        sb.AppendLine("\t\tauto_size = true, true;");
        sb.AppendLine($"\t\tmargin = {AdvPad}, 10, {AdvPad}, 12;");
        sb.AppendLine("\t\tfloat = centre;");

        // Title bar: "Advanced Options" + X.
        sb.AppendLine("\t\tbegin Frame");
        sb.AppendLine("\t\t\tid = adv_title_bar;");
        sb.AppendLine($"\t\t\tsize = {AdvInner}, {AdvCloseSize};");
        sb.AppendLine("\t\t\tmargin = 0, 0, 0, 6;");
        sb.AppendLine("\t\t\tbegin Label");
        sb.AppendLine("\t\t\t\tid = adv_title;");
        sb.AppendLine($"\t\t\t\tlocation = {titleSide}, 0;");
        sb.AppendLine($"\t\t\t\tsize = {AdvInner - (titleSide * 2)}, {AdvCloseSize};");
        sb.AppendLine("\t\t\t\tauto_size = false;");
        sb.AppendLine("\t\t\t\tmouse_enabled = false;");
        sb.AppendLine("\t\t\t\ttext_align = MiddleCentre;");
        sb.AppendLine("\t\t\t\tfont = Fonts.SmallNormalSC;");
        sb.AppendLine("\t\t\t\tforeground_colour = rgb( 227, 194, 146 );");
        sb.AppendLine("\t\t\t\toutline_colour = rgb( 0, 0, 0 );");
        sb.AppendLine("\t\t\t\ttext = \"Advanced Options\";");
        sb.AppendLine("\t\t\tend");
        sb.AppendLine("\t\t\tbegin Button");
        sb.AppendLine("\t\t\t\tid = adv_close_button;");
        sb.AppendLine($"\t\t\t\tlocation = {AdvInner - AdvCloseSize}, 0;");
        sb.AppendLine($"\t\t\t\tsize = {AdvCloseSize}, {AdvCloseSize};");
        sb.AppendLine("\t\t\t\tmouse_enabled = true;");
        sb.AppendLine("\t\t\t\ttext = \"\";");
        sb.AppendLine("\t\t\t\tbegin Frame");
        sb.AppendLine("\t\t\t\t\tlocation = 2, 2;");
        sb.AppendLine($"\t\t\t\t\tsize = {AdvCloseSize - 4}, {AdvCloseSize - 4};");
        sb.AppendLine("\t\t\t\t\tmouse_enabled = false;");
        sb.AppendLine("\t\t\t\t\tbackground = \"Art/2DArt/UIImages/Common/ButtonCloseNormal\", stretch;");
        sb.AppendLine("\t\t\t\tend");
        sb.AppendLine("\t\t\tend");
        sb.AppendLine("\t\tend");

        sb.AppendLine("\t\tbegin Frame");
        sb.AppendLine("\t\t\tid = adv_divider;");
        sb.AppendLine("\t\t\tfloat = centre;");
        sb.AppendLine("\t\t\tmouse_enabled = false;");
        sb.AppendLine("\t\t\tbackground = \"Art/2DArt/UIImages/InGame/Divider\", stretch;");
        sb.AppendLine($"\t\t\tsize = {AdvInner - 8}, 8;");
        sb.AppendLine("\t\t\tmargin = 0, 0, 0, 10;");
        sb.AppendLine("\t\tend");

        // Options container (native PoE Buttons with hover/press animation & click sound).
        sb.AppendLine("\t\tbegin Frame");
        sb.AppendLine("\t\t\tid = adv_content;");
        sb.AppendLine($"\t\t\tsize = {AdvInner}, {AdvHeight - 78};");
        sb.AppendLine("\t\t\tbackground_colour = argb( 210, 18, 21, 29 );");
        sb.AppendLine("\t\t\tpixel_border_colour = rgb( 98, 78, 56 );");
        AppendSettingsToggleButton(sb, "adv_poly", 10, 8, AdvInner - 20, "[x] Polychromatic Icon");
        AppendSettingsToggleButton(sb, "adv_icons", 10, 42, AdvInner - 20, "[x] Show Modifier Icons");
        AppendSettingsToggleButton(sb, "adv_hover", 10, 76, AdvInner - 20, "[x] Hover Descriptions");
        AppendSettingsToggleButton(sb, "adv_source", 10, 110, AdvInner - 20, "[x] Show Source Tags");
        AppendSettingsToggleButton(sb, "adv_pause", 10, 144, AdvInner - 20, "[x] Freeze on Pause");
        AppendSettingsToggleButton(sb, "adv_sort", 10, 178, AdvInner - 20, "Sort: Longest First");
        sb.AppendLine("\t\t\tbegin Frame");
        sb.AppendLine("\t\t\t\tlocation = 14, 214;");
        sb.AppendLine($"\t\t\t\tsize = {AdvInner - 28}, 2;");
        sb.AppendLine("\t\t\t\tmouse_enabled = false;");
        sb.AppendLine("\t\t\t\tbackground_colour = argb( 255, 137, 100, 64 );");
        sb.AppendLine("\t\t\tend");
        AppendSettingsToggleButton(sb, "adv_shroud", 10, 222, AdvInner - 20, "[ ] No Teleporting (Shroud)");
        AppendSettingsToggleButton(sb, "adv_clutter", 10, 256, AdvInner - 20, "[ ] Hide Visual Clutter");
        AppendSettingsToggleButton(sb, "adv_size", 10, 290, AdvInner - 20, "[ ] Cap Character Size");
        AppendSettingsToggleButton(sb, "adv_rmb_remove", 10, 324, AdvInner - 20, "[ ] Right Click to Remove Buffs");
        AppendSettingsToggleButton(sb, "adv_clear", 10, 358, AdvInner - 20, "Clear All Stolen Buffs");
        sb.AppendLine("\t\t\tbegin Frame");
        sb.AppendLine("\t\t\t\tlocation = 14, 396;");
        sb.AppendLine($"\t\t\t\tsize = {AdvInner - 28}, 2;");
        sb.AppendLine("\t\t\t\tmouse_enabled = false;");
        sb.AppendLine("\t\t\t\tbackground_colour = argb( 255, 137, 100, 64 );");
        sb.AppendLine("\t\t\tend");
        AppendLabel(sb, "\t\t\t", "adv_cheats_header", 10, 402, AdvInner - 20, 24, "MiddleCentre", "Fonts.SmallNormalSC", "rgb( 227, 194, 146 )", "Cheats (Fun)");
        AppendSettingsToggleButton(sb, "adv_essence", 10, 430, AdvInner - 20, "[ ] Steal Essence Mods");
        AppendSettingsToggleButton(sb, "adv_torment", 10, 464, AdvInner - 20, "[ ] Steal Tormented Grips");
        AppendSettingsToggleButton(sb, "adv_delirium", 10, 498, AdvInner - 20, "[ ] Steal Delirium Mods");
        AppendSettingsToggleButton(sb, "adv_wisp", 10, 532, AdvInner - 20, "[ ] Steal Wisp Mods");
        AppendSettingsToggleButton(sb, "adv_magic", 10, 566, AdvInner - 20, "[ ] Steal Magic Mods");
        sb.AppendLine("\t\tend");

        sb.AppendLine("\tend");
        sb.AppendLine("end");
        return sb.ToString();
    }

    static void AppendLabel(StringBuilder sb, string indent, string id, int x, int y, int w, int h,
        string align, string font, string colour, string text = "")
    {
        sb.AppendLine($"{indent}begin Label");
        sb.AppendLine($"{indent}\tid = {id};");
        sb.AppendLine($"{indent}\tlocation = {x}, {y};");
        sb.AppendLine($"{indent}\tsize = {w}, {h};");
        sb.AppendLine($"{indent}\tauto_size = false;");
        sb.AppendLine($"{indent}\tmouse_enabled = false;");
        sb.AppendLine($"{indent}\ttext_align = {align};");
        sb.AppendLine($"{indent}\tfont = {font};");
        sb.AppendLine($"{indent}\tforeground_colour = {colour};");
        sb.AppendLine($"{indent}\ttext = \"{text}\";");
        sb.AppendLine($"{indent}end");
    }

    static void AppendFooterButton(StringBuilder sb, string name, int x, string text, int width = 68)
    {
        sb.AppendLine("\t\t\tbegin BasicButton");
        sb.AppendLine($"\t\t\t\tid = {name}_button;");
        sb.AppendLine($"\t\t\t\tlocation = {x}, 4;");
        sb.AppendLine($"\t\t\t\tsize = {width}, 28;");
        sb.AppendLine("\t\t\t\tmouse_enabled = true;");
        sb.AppendLine("\t\t\t\tbackground_colour = argb( 220, 34, 30, 26 );");
        sb.AppendLine("\t\t\t\tpixel_border_colour = rgb( 120, 96, 68 );");
        AppendLabel(sb, "\t\t\t\t", $"{name}_label", 0, 0, width, 28, "MiddleCentre", "Fonts.Small", "rgb( 227, 194, 146 )", text);
        sb.AppendLine("\t\t\tend");
    }

    static void AppendSettingsToggleButton(StringBuilder sb, string name, int x, int y, int width, string text)
    {
        sb.AppendLine("\t\t\tbegin Button");
        sb.AppendLine($"\t\t\t\tid = {name}_button;");
        sb.AppendLine($"\t\t\t\tlocation = {x}, {y};");
        sb.AppendLine($"\t\t\t\tsize = {width}, {AdvBtnHeight};");
        sb.AppendLine("\t\t\t\tmouse_enabled = true;");
        sb.AppendLine("\t\t\t\ttext = \"\";");
        AppendLabel(sb, "\t\t\t\t", $"{name}_label", 12, 0, width - 24, AdvBtnHeight, "MiddleLeft", "Fonts.Small", "rgb( 244, 212, 160 )", text);
        sb.AppendLine("\t\t\tend");
    }
}
