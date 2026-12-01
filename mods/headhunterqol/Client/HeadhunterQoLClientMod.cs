using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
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
    const long DoubleClickMs = 400;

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

    // Window and its controls (valid while open).
    IUiWindow? _panelWindow;
    IUiControl? _panelFrame, _scrollTrack, _scrollThumb, _tipBox;
    ILabel? _titleLabel, _scrollLabel, _tipTitle;
    IButton? _closeButton, _prevButton, _nextButton;
    readonly ILabel?[] _nameLabels = new ILabel?[HeadhunterQoLProtocol.VisibleRows];
    readonly ILabel?[] _timerLabels = new ILabel?[HeadhunterQoLProtocol.VisibleRows];

    readonly ILabel?[] _tipLines = new ILabel?[TipMaxLines];

    // List state.
    readonly List<LiveBuff> _buffs = [];
    int _scrollIndex;
    float _timerElapsed;
    long _lastCloseClickAt;

    // Description box state.
    int _hoveredRow = -1;
    int _pinnedRow = -1; // opened by a click; stays until clicked again
    readonly Dictionary<string, string[]> _descriptionCache = new(StringComparer.Ordinal);

    // Cursor polling: UI units per polled pixel, seeded from the window size, refined by click/scroll samples.
    float _pollScaleX = 1f, _pollScaleY = 1f;
    int _pollSamples;
    const int MaxPollSamples = 16;
    float _lastMouseX = float.NaN, _lastMouseY = float.NaN;

    bool IsPanelOpen => _panelWindow is { IsOpen: true };

    // ───────────────────────── lifecycle ─────────────────────────

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _unloading = false;
        IGameServices game = context.Game;

        context.TrackDisposable(game.Files.RegisterVirtualTextFile(HeadhunterQoLProtocol.PanelUiPath, BuildPanelUiMarkup(), priority: 60));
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

        context.Logger.Info("HeadhunterQoL client plugin loaded (Alt+H, /hh fallback).");
    }

    public void Unload()
    {
        _unloading = true;
        if (_context is { } ctx)
        {
            ctx.Game.Lifecycle.AreaLeft -= OnAreaLeft;
            ctx.Game.Lifecycle.Disconnected -= OnDisconnected;
            ctx.Game.Lifecycle.Frame -= OnFrame;
        }
        ClosePanel(notifyServer: false);
        _buffs.Clear();
        _context = null;
    }

    void OnAreaLeft(string _) => ResetAndClose();

    void OnDisconnected(string? _) => ResetAndClose();

    void ResetAndClose()
    {
        _buffs.Clear();
        _scrollIndex = 0;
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
            return;
        }

        // A failed build can still report IsOpen (seen twice in-game, then crashed on use): require our own controls.
        if (window.Find<IUiControl>(HeadhunterQoLProtocol.PanelWindowId) is not { } frame || window.Find<ILabel>("title_label") is null)
        {
            ctx.Logger.Warn("Headhunter panel was built incompletely; not using it.");
            return;
        }

        _panelWindow = window;
        window.Closed += OnWindowClosed;
        _panelFrame = frame;
        _titleLabel = window.Find<ILabel>("title_label");
        _scrollLabel = window.Find<ILabel>("scroll_label");
        _closeButton = window.Find<IButton>("close_button");
        _prevButton = window.Find<IButton>("prev_button");
        _nextButton = window.Find<IButton>("next_button");
        _scrollTrack = window.Find<IUiControl>("scroll_track");
        _scrollThumb = window.Find<IUiControl>("scroll_thumb");
        _tipBox = window.Find<IUiControl>("tip_box");
        _tipTitle = window.Find<ILabel>("tip_title");
        for (int k = 0; k < _tipLines.Length; k++) _tipLines[k] = window.Find<ILabel>($"tip_line_{k}");
        for (int i = 0; i < HeadhunterQoLProtocol.VisibleRows; i++)
        {
            _nameLabels[i] = window.Find<ILabel>($"row_name_{i}");
            _timerLabels[i] = window.Find<ILabel>($"row_timer_{i}");
        }


        PlaceBesideMinimap(_panelFrame, out float uiScreenW, out float uiScreenH);
        SeedPollScale(uiScreenW, uiScreenH);
        HideDescription();
        _scrollIndex = 0;
        _timerElapsed = 0f;

        RenderPanel();
        NotifyServerOpen(true);
    }

    void ClosePanel(bool notifyServer)
    {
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

    void OnWindowClosed()
    {
        DetachWindow();
        NotifyServerOpen(false);
    }

    void DetachWindow()
    {
        _panelWindow = null;
        _panelFrame = _scrollTrack = _scrollThumb = _tipBox = null;
        _titleLabel = _scrollLabel = _tipTitle = null;
        _closeButton = _prevButton = _nextButton = null;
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

        if (!Inside(_panelFrame.Rect, args.X, args.Y))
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

        if (args.Button != MouseButton.Left || args.Kind != InputEventKind.Down) return;
        args.Handled = true; // the panel owns every left click over it

        // Cell click: describe the mod in that cell now (same cell again closes it).
        int row = RowAt(args.X, args.Y, out UiRect rowRect, sticky: false);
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
        if (HitButton(_prevButton, args)) { ScrollBy(-WheelScrollStep); return; }
        if (HitButton(_nextButton, args)) { ScrollBy(WheelScrollStep); return; }

        // The X needs a double click so the panel isn't closed by accident.
        if (HitButton(_closeButton, args))
        {
            long now = Environment.TickCount64;
            if (now - _lastCloseClickAt <= DoubleClickMs)
            {
                _lastCloseClickAt = 0;
                ClosePanel(notifyServer: true);
            }
            else
            {
                _lastCloseClickAt = now;
            }
        }
    }

    void OnFrame(float deltaSeconds)
    {
        if (_unloading || !IsPanelOpen || _context is not { } ctx || _panelFrame is null) return;


        // Hover by polling (moves never reach OnMouse). Row lookup runs only when the cursor actually moved.
        var mouse = ctx.Game.Input.MousePosition;
        float mx = mouse.X * _pollScaleX, my = mouse.Y * _pollScaleY;
        if (mx != _lastMouseX || my != _lastMouseY)
        {
            _lastMouseX = mx;
            _lastMouseY = my;
            if (_pinnedRow < 0)
            {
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

    /// <summary>Seeds the pixel→UI-unit ratio from the game window's client size before any click.</summary>
    void SeedPollScale(float uiScreenW, float uiScreenH)
    {
        if (_pollSamples > 0 || uiScreenW <= 0f || uiScreenH <= 0f) return;
        IntPtr hwnd = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
        if (hwnd == IntPtr.Zero) hwnd = GetActiveWindow();
        if (hwnd == IntPtr.Zero || !GetClientRect(hwnd, out NativeRect c)) return;
        int w = c.Right - c.Left, h = c.Bottom - c.Top;
        if (w < 320 || h < 240) return;
        SetPollScale(uiScreenW / w, uiScreenH / h);
    }

    /// <summary>Refines the ratio from a click/scroll (UI units) against the polled cursor (pixels), averaged.</summary>
    void CalibratePoll(IClientContext ctx, MouseEventArgs args)
    {
        var poll = ctx.Game.Input.MousePosition;
        if (poll.X <= 50 || poll.Y <= 50 || args.X <= 50 || args.Y <= 50) return; // too near 0 to be precise
        float sx = args.X / (float)poll.X, sy = args.Y / (float)poll.Y;
        int n = Math.Min(_pollSamples, MaxPollSamples - 1);
        if (_pollSamples > 0)
        {
            sx = ((_pollScaleX * n) + sx) / (n + 1);
            sy = ((_pollScaleY * n) + sy) / (n + 1);
        }
        if (SetPollScale(sx, sy)) _pollSamples++;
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

        // Just under the row (above it near the bottom), converted to the layout's centre-relative offset.
        UiRect panel = _panelFrame.Rect;
        int tipH = TipHeight(lines.Length);
        float top = rowRect.Y + rowRect.Height - panel.Y + 2f;
        if (top + tipH > panel.Height - 8f) top = rowRect.Y - panel.Y - tipH - 2f;
        _tipBox.SetSize(TipWidth, tipH);
        _tipBox.SetPosition(PanelPad - ((panel.Width - TipWidth) / 2f), top - ((panel.Height - tipH) / 2f));
    }

    void HideDescription()
    {
        _hoveredRow = _pinnedRow = -1;
        _tipBox?.SetPosition(0f, TipParkedY);
    }

    /// <summary>Wrapped description lines per mod Id, built once and reused.</summary>
    string[] DescriptionLines(string modId)
    {
        if (_descriptionCache.TryGetValue(modId, out string[]? cached)) return cached;
        string text = HeadhunterModDescriptions.ById.GetValueOrDefault(modId) ?? "No description available.";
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
        if (!_unloading && _context is { } ctx) ctx.Net.Send(new HeadhunterTabStateRequest(open));
    }

    void HandleSnapshot(HeadhunterSnapshotNotification snapshot)
    {
        _buffs.Clear();
        foreach (var entry in snapshot.Buffs)
        {
            if (entry.RemainingSeconds <= 0) continue;
            _buffs.Add(new LiveBuff { Name = entry.Name, ModId = entry.ModId, Source = entry.Source, RemainingSeconds = entry.RemainingSeconds });
        }
        if (IsPanelOpen) RenderPanel();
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
            (string name, string timer) = total == 0 && i == 0 ? ("No active Headhunter buffs.", "")
                : idx < total ? (FormatBuffName(_buffs[idx]), FormatTimer(_buffs[idx].RemainingSeconds))
                : ("", "");
            if (_nameLabels[i] is { } nameLabel) { nameLabel.Text = name; nameLabel.Visible = name.Length > 0; }
            if (_timerLabels[i] is { } timerLabel) { timerLabel.Text = timer; timerLabel.Visible = timer.Length > 0; }

        }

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

    static string FormatBuffName(LiveBuff buff) =>
        string.Equals(buff.Source, "HH", StringComparison.Ordinal) ? buff.Name : $"{buff.Name} [{buff.Source}]";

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
        const int nameX = 12;
        const int nameW = timerX - 8 - nameX;
        const int titleSide = TitleButtonSize + 4; // symmetric so the title stays centred clear of the X

        var sb = new StringBuilder(32768);
        sb.AppendLine("// Headhunter QoL panel (3.29.3d)");
        sb.AppendLine("<DEFINITIONS>");
        sb.AppendLine("begin Frame");
        sb.AppendLine($"\tid = {HeadhunterQoLProtocol.PanelWindowId};");
        sb.AppendLine("\taspect_mode = scaley;");
        sb.AppendLine($"\tsize = {PanelWidth}, {listHeight + 142};");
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
        sb.AppendLine("\t\t\tbegin BasicButton");
        sb.AppendLine("\t\t\t\tid = close_button;");
        sb.AppendLine($"\t\t\t\tlocation = {Inner - TitleButtonSize}, 0;");
        sb.AppendLine($"\t\t\t\tsize = {TitleButtonSize}, {TitleButtonSize};");
        sb.AppendLine("\t\t\t\tmouse_enabled = true;");
        sb.AppendLine("\t\t\t\tbackground = \"Art/2DArt/UIImages/Common/ButtonCloseNormal\", stretch;");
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
            AppendLabel(sb, "\t\t\t", $"row_name_{i}", nameX, y, nameW, RowHeight, "MiddleLeft", "Fonts.Small", "rgb( 200, 174, 130 )");
            AppendLabel(sb, "\t\t\t", $"row_timer_{i}", timerX, y, timerW, RowHeight, "MiddleRight", "Fonts.Small", "rgb( 227, 194, 146 )");
            if (i < HeadhunterQoLProtocol.VisibleRows - 1)
            {
                sb.AppendLine("\t\t\tbegin Frame");
                sb.AppendLine($"\t\t\t\tid = row_divider_{i};");
                sb.AppendLine($"\t\t\t\tlocation = 6, {y + RowHeight - 1};");
                sb.AppendLine($"\t\t\t\tsize = {timerX + timerW}, 2;");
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

        // Footer: Up, status, Down.
        sb.AppendLine("\t\tbegin Frame");
        sb.AppendLine("\t\t\tid = footer_bar;");
        sb.AppendLine($"\t\t\tsize = {Inner}, 28;");
        AppendFooterButton(sb, "prev", 0, "Up");
        AppendLabel(sb, "\t\t\t", "scroll_label", 74, 0, Inner - 148, 28, "MiddleCentre", "Fonts.Small", "rgb( 176, 168, 152 )", "Alt+H to close");
        AppendFooterButton(sb, "next", Inner - 68, "Down");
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


        // Description box: parked off-screen until shown; code sizes and places it.
        sb.AppendLine("\tbegin Frame");
        sb.AppendLine("\t\tid = tip_box;");
        sb.AppendLine($"\t\tsize = {TipWidth}, {TipHeight(TipMaxLines)};");
        sb.AppendLine("\t\tbackground_colour = argb( 245, 6, 6, 12 );");
        sb.AppendLine("\t\tpixel_border_colour = rgb( 96, 96, 176 );");
        AppendLabel(sb, "\t\t", "tip_title", 10, TipPadY, TipWidth - 20, TipTitleHeight, "MiddleLeft", "Fonts.SmallNormalSC", "rgb( 227, 194, 146 )");
        for (int k = 0; k < TipMaxLines; k++)
            AppendLabel(sb, "\t\t", $"tip_line_{k}", 10, TipPadY + TipTitleHeight + (k * TipLineHeight), TipWidth - 20, TipLineHeight, "MiddleLeft", "Fonts.Small", "rgb( 136, 136, 255 )");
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
        sb.AppendLine($"{indent}\ttext_align = {align};");
        sb.AppendLine($"{indent}\tfont = {font};");
        sb.AppendLine($"{indent}\tforeground_colour = {colour};");
        sb.AppendLine($"{indent}\ttext = \"{text}\";");
        sb.AppendLine($"{indent}end");
    }

    static void AppendFooterButton(StringBuilder sb, string name, int x, string text)
    {
        sb.AppendLine("\t\t\tbegin BasicButton");
        sb.AppendLine($"\t\t\t\tid = {name}_button;");
        sb.AppendLine($"\t\t\t\tlocation = {x}, 0;");
        sb.AppendLine("\t\t\t\tsize = 68, 28;");
        sb.AppendLine("\t\t\t\tmouse_enabled = true;");
        sb.AppendLine("\t\t\t\tbackground_colour = argb( 220, 34, 30, 26 );");
        sb.AppendLine("\t\t\t\tpixel_border_colour = rgb( 120, 96, 68 );");
        AppendLabel(sb, "\t\t\t\t", $"{name}_label", 0, 0, 68, 28, "MiddleCentre", "Fonts.SmallNormalSC", "rgb( 227, 194, 146 )", text);
        sb.AppendLine("\t\t\tend");
    }
}
