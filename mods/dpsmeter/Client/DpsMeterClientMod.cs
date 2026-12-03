using System.Globalization;
using System.Text;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DpsMeter.Client;

/// <summary>
/// LECE client plugin for <c>dpsmeter</c>: a small WoW-style meter window in the HUD. Drag its title to move it, its
/// bottom-right corner to resize it. Views: a menu (Damage done / Damage taken / Healing), the damage dealt by skill, the damage
/// taken, and the damage taken by type. Left click goes into a line, right click goes back (to the menu at the top).
/// The X turns the meter off (the server stops counting); /dps opens it again. Where it is, its size and its view are
/// kept in %LOCALAPPDATA%\LocalExile\dpsmeter.txt.
/// </summary>
public sealed class DpsMeterClientMod : IClientMod
{
    const int MaxRows = 24;
    const int RowGap = 2, Pad = 5, GripSize = 14, CloseSize = 22, ValueW = 132, ButtonGap = 4;
    const int MinW = 260, MaxW = 1000, MaxH = 900;
    const int MinRowH = 16, MaxRowH = 40;
    int MinH => HeaderH + _rowH + (2 * Pad) + GripSize;
    const int MinTitleH = 20, MaxTitleH = 44, MinBarH = 20, MaxBarH = 44;
    // Text sizes: the font, and how wide a character is taken to be (a little wide, so nothing ever overlaps).
    static readonly string[] FontNames = ["Fonts.Small", "Fonts.NormalSC"];
    static readonly string[] FontLabels = ["Small", "Large"];
    static readonly float[] FontCharW = [8.6f, 11.5f];
    // One window file per text size of the rows and of the buttons.
    static string UiPath(int font, int buttonFont) => font == 0 && buttonFont == 0
        ? DpsMeterProtocol.WindowUiPath : DpsMeterProtocol.WindowUiPath.Replace(".ui", $"_{font}{buttonFont}.ui");

    // The bar's buttons: 0 Actual, 1 Total (one of them lit), 2 Reset, 3 Options; each has a few texts to pick from.
    const int Buttons = 4;
    static readonly string[] ButtonRoles = ["Actual button", "Total button", "Reset button", "Options button"];
    static readonly string[][] ButtonTexts =
    [
        ["Actual", "Fight", "Now", "A"],
        ["Total", "All", "Sum", "T"],
        ["Reset", "Clear", "R", "0"],
        ["Opt", "Options", "Settings", "..."],
    ];
    const float Parked = -100000f;

    // Bar colours: 0 grey, 1 red, 2 green, 3 blue, 4 white, 5 yellow, 6 purple, 7 dim.
    static readonly string[] FillColours =
    [
        "argb( 235, 110, 100, 90 )", "argb( 235, 176, 46, 34 )", "argb( 235, 58, 150, 52 )", "argb( 235, 46, 96, 196 )",
        "argb( 235, 190, 186, 176 )", "argb( 235, 206, 176, 40 )", "argb( 235, 140, 60, 176 )",
        "argb( 235, 66, 58, 50 )", // 7: the darker part (mitigated)
    ];
    const int DimFill = 7;
    // Taken by type: Physical (white), Fire (red), Cold (blue), Lightning (yellow), Chaos (purple).
    static readonly int[] TypeFill = [4, 1, 3, 5, 6];
    const string Gold = "rgb( 244, 192, 118 )";
    const string Rim = "rgb( 126, 72, 28 )";

    enum View { Menu, Dealt, Skill, Taken, TakenTypes, Heals, Heal, Options, Buttons }

    IClientContext? _context;
    bool _unloading;
    DpsMeterSnapshot? _actual, _totalSnap;
    DpsMeterSnapshot? _snap => _total ? _totalSnap : _actual;

    IUiWindow? _window;
    IUiControl? _frame, _titleBg, _grip;
    readonly IUiControl?[] _btnBg = new IUiControl?[Buttons], _btnOn = new IUiControl?[Buttons];
    readonly ILabel?[] _btnLabel = new ILabel?[Buttons];
    IButton? _closeButton;
    ILabel? _title;
    readonly IUiControl?[] _rowBg = new IUiControl?[MaxRows];
    readonly IUiControl?[,] _rowFill = new IUiControl?[MaxRows, FillColours.Length];
    readonly ILabel?[] _rowName = new ILabel?[MaxRows], _rowValue = new ILabel?[MaxRows];

    // Kept between games.
    bool _wantOpen;
    View _view = View.Dealt;
    float _w = 340, _h = 210;          // layout units
    float? _x, _y;                      // top-left, rect units
    bool _total;                        // Total (every fight since the reset) rather than Actual (this fight)
    int _rowH = 22, _font;              // options, for every view
    int _titleH = 28, _barH = 30, _buttonFont;
    readonly int[] _buttonText = new int[Buttons];
    int HeaderH => _titleH + _barH + 2;
    float ButtonCharW => FontCharW[_buttonFont];
    View _beforeOptions = View.Menu;
    float CharW => FontCharW[_font];

    bool _pendingClose, _pendingReopen, _sentOn;
    double _sinceSnapshot;
    enum Drag { None, Move, Resize }
    Drag _drag;
    float _dragX, _dragY, _startW, _startH;
    float _pollScaleX = 1f, _pollScaleY = 1f;
    float _unitX = 1f, _unitY = 1f;     // layout units per rect unit
    bool _loggedLayout;
    string? _detail;                    // the skill or healing source of the Skill / Heal sheet
    int _scroll;
    // What each control was last given: a control is only touched when it changes (each native call costs a frame).
    readonly Dictionary<IUiControl, (float X, float Y, float W, float H)> _placed = new(ReferenceEqualityComparer.Instance);
    readonly HashSet<IUiControl> _hidden = new(ReferenceEqualityComparer.Instance);
    readonly Dictionary<ILabel, string> _texts = new(ReferenceEqualityComparer.Instance);
    double _renderMs, _worstMs;
    int _renders;
    long _statsAt = Environment.TickCount64;

    bool IsOpen => _window is { IsOpen: true };

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _unloading = false;
        LoadSettings();
        IGameServices game = context.Game;
        // One window file per text size (a file, once loaded, may be kept by the game: changing the font means another file).
        for (int f = 0; f < FontNames.Length; f++)
            for (int b = 0; b < FontNames.Length; b++)
                context.TrackDisposable(game.Files.RegisterVirtualTextFile(UiPath(f, b), BuildMarkup(FontNames[f], FontNames[b]), priority: 60));
        context.TrackDisposable(context.Net.On<string>(text => OnGameThread(() =>
        {
            if (DpsMeterProtocol.DecodePair(text) is { } pair) OnSnapshot(pair.Actual, pair.Total);
        }), DpsMeterProtocol.SnapshotType));
        context.TrackDisposable(game.Input.OnMouse(OnMouse, priority: 10, allowWhenTextInputFocused: false));
        game.Lifecycle.AreaLeft += OnAreaLeft;
        game.Lifecycle.Disconnected += OnDisconnected;
        game.Lifecycle.Frame += OnFrame;
        context.Logger.Info($"DPS meter client plugin loaded (open last time: {_wantOpen}; /dps opens it).");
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
        CloseWindow();
        _context = null;
    }

    // The window belongs to the area's HUD: it goes with the area and comes back with the next snapshot.
    void OnAreaLeft(string _) { CloseWindow(); _sentOn = false; }

    void OnDisconnected(string? _) { CloseWindow(); _sentOn = false; _actual = _totalSnap = null; }

    void OnSnapshot(DpsMeterSnapshot actual, DpsMeterSnapshot total)
    {
        _actual = actual;
        _totalSnap = total;
        _sinceSnapshot = 0;
        if (actual.Open && !_wantOpen) { _wantOpen = true; SaveSettings(); }
        if (_wantOpen && !IsOpen) OpenWindow();
        else Render();
    }

    void OnFrame(float deltaSeconds)
    {
        if (_unloading || _context is not { } ctx) return;
        if (_pendingClose) { _pendingClose = false; CloseFromX(); }
        if (_pendingReopen)
        {
            // Another text size: the window is built again from the file with that font.
            _pendingReopen = false;
            CloseWindow();
            OpenWindow();
        }
        if (!_wantOpen || !ctx.Game.Screens.IsInGame) return;
        _sinceSnapshot += deltaSeconds;
        // Open last time (or the server's mod reloaded and forgot): ask for the meter again.
        if (!_sentOn || _sinceSnapshot > 5)
        {
            _sentOn = true;
            _sinceSnapshot = 0;
            Send(new DpsMeterControl(true));
        }
    }

    void OpenWindow()
    {
        if (_unloading || _context is not { } ctx || IsOpen || !ctx.Game.Screens.IsInGame) return;
        IUiControl? hud = ctx.Game.Screens.GetPanelControl(GamePanel.Hud);
        IUiWindow window = hud is not null
            ? ctx.Game.Ui.CreateWindowInto(hud, UiPath(_font, _buttonFont), DpsMeterProtocol.WindowId)
            : ctx.Game.Ui.Load(UiPath(_font, _buttonFont), DpsMeterProtocol.WindowId);
        IUiControl? frame = window.IsOpen ? window.Find<IUiControl>(DpsMeterProtocol.WindowId) ?? window as IUiControl : null;
        if (frame is null || window.Find<ILabel>("title_label") is null)
        {
            ctx.Logger.Warn($"DPS meter window failed to build (open={window.IsOpen}); closing it.");
            Discard(window); // left half-built in the HUD, it can crash the client later
            return;
        }
        _window = window;
        window.Closed += Detach;
        _frame = frame;
        _titleBg = window.Find<IUiControl>("title_bg");
        _title = window.Find<ILabel>("title_label");
        _grip = window.Find<IUiControl>("grip");
        _closeButton = window.Find<IButton>("close_button");
        if (_closeButton is not null) _closeButton.Clicked += CloseFromX;
        for (int b = 0; b < Buttons; b++)
        {
            _btnBg[b] = window.Find<IUiControl>($"btn_bg_{b}");
            _btnOn[b] = window.Find<IUiControl>($"btn_on_{b}");
            _btnLabel[b] = window.Find<ILabel>($"btn_label_{b}");
        }
        for (int i = 0; i < MaxRows; i++)
        {
            _rowBg[i] = window.Find<IUiControl>($"row_bg_{i}");
            _rowName[i] = window.Find<ILabel>($"row_name_{i}");
            _rowValue[i] = window.Find<ILabel>($"row_value_{i}");
            for (int c = 0; c < FillColours.Length; c++) _rowFill[i, c] = window.Find<IUiControl>($"row_fill_{i}_{c}");
        }
        frame.SetPosition(0f, 0f);
        UiRect r = frame.Rect;
        SeedPollScale((2f * r.X) + r.Width, (2f * r.Y) + r.Height);
        Layout();
        Render();
    }

    static void Discard(IUiWindow window)
    {
        try { window.Visible = false; if (window.IsOpen) window.Close(); }
        catch (Exception) { }
    }

    void CloseFromX()
    {
        if (!IsOpen) return;
        _wantOpen = false;
        SaveSettings();
        CloseWindow();
        Send(new DpsMeterControl(false));
    }

    /// <summary>Sends to the server; refused while the connection is not ready yet (the next frames try again).</summary>
    void Send(DpsMeterControl control)
    {
        try { _context?.Net.Send(control); }
        catch (InvalidOperationException ex)
        {
            _sinceSnapshot = 3; // try again in 2 s
            _context?.Logger.Info($"DPS meter: server not reachable yet ({ex.Message}).");
        }
    }

    void CloseWindow()
    {
        IUiWindow? window = _window;
        Detach();
        if (window is null) return;
        window.Closed -= Detach;
        window.Visible = false;
        if (window.IsOpen) window.Close();
    }

    void Detach()
    {
        _window = null;
        _frame = _titleBg = _grip = null;
        _closeButton = null;
        _title = null;
        Array.Clear(_btnBg); Array.Clear(_btnOn); Array.Clear(_btnLabel);
        Array.Clear(_rowBg); Array.Clear(_rowName); Array.Clear(_rowValue); Array.Clear(_rowFill);
        _placed.Clear(); _hidden.Clear(); _texts.Clear();
        _drag = Drag.None;
    }

    // ───────────────────────── layout ─────────────────────────

    int VisibleRows => Math.Clamp((int)((_h - HeaderH - (2 * Pad) - GripSize + RowGap) / (_rowH + RowGap)), 1, MaxRows);

    // The title's buttons, from the right: X, options, reset (layout units from the window's left).
    // The bar under the title: Actual and Total on the left, Reset and Options on the right (layout units).
    string ButtonText(int b) => ButtonTexts[b][_buttonText[b]];
    float ButtonW(int b) => MathF.Round((ButtonText(b).Length * ButtonCharW) + 16);
    float ButtonX(int b) => b switch
    {
        0 => Pad,
        1 => Pad + ButtonW(0) + ButtonGap,
        3 => _w - Pad - ButtonW(3),
        _ => _w - Pad - ButtonW(3) - ButtonGap - ButtonW(2),
    };
    float BarY => _titleH + 2;

    /// <summary>Sizes the window and places everything in it. Children have no layout location: the game centres them in
    /// the window, so SetPosition (rect units) moves them from there.</summary>
    void Layout()
    {
        if (_frame is not { } frame || _context is not { } ctx) return;
        frame.SetSize(_w, _h);
        frame.UpdateLayout();
        frame.SetPosition(0f, 0f);
        UiRect r = frame.Rect;
        if (r.Width <= 0f || r.Height <= 0f) return;
        _unitX = _w / r.Width;
        _unitY = _h / r.Height;
        float screenW = (2f * r.X) + r.Width, screenH = (2f * r.Y) + r.Height;
        float x = _x ?? (screenW - r.Width - (0.02f * screenW));
        float y = _y ?? (0.30f * screenH);
        x = Math.Clamp(x, 0f, Math.Max(0f, screenW - r.Width));
        y = Math.Clamp(y, 0f, Math.Max(0f, screenH - r.Height));
        _x = x; _y = y;
        frame.SetPosition(x - r.X, y - r.Y);

        _placed.Clear();
        Place(_titleBg, 1, 1, _w - 2, _titleH);
        Place(_title, Pad + 4, 1, TitleTextW, _titleH);
        float close = Math.Min(CloseSize, _titleH - 4);
        Place(_closeButton, _w - Pad - close, (_titleH - close) / 2f + 1, close, close);
        PlaceButtons();
        Place(_grip, _w - GripSize - 2, _h - GripSize - 2, GripSize, GripSize);
        int rows = VisibleRows;
        for (int i = 0; i < MaxRows; i++)
        {
            float ry = HeaderH + Pad + (i * (_rowH + RowGap));
            if (i >= rows) { Hide(_rowBg[i]); Hide(_rowName[i]); Hide(_rowValue[i]); for (int c = 0; c < FillColours.Length; c++) Hide(_rowFill[i, c]); continue; }
            Place(_rowBg[i], Pad, ry, _w - (2 * Pad), _rowH);
        }
        if (!_loggedLayout && _rowBg[0] is { } first)
        {
            _loggedLayout = true;
            UiRect f = first.Rect;
            ctx.Logger.Info($"DPS meter layout: window {r.X:0},{r.Y:0} {r.Width:0}x{r.Height:0} (units {_unitX:0.00}), row 0 at {f.X:0},{f.Y:0} {f.Width:0}x{f.Height:0}.");
        }
    }

    float TitleTextW => _w - (2 * Pad) - CloseSize - 12;

    /// <summary>The bar's buttons: the box exactly holds its label (the text is measured, the box grows with it), the
    /// lit one (Actual or Total) in a brighter colour.</summary>
    void PlaceButtons()
    {
        float y = BarY + 2, h = _barH - 4;
        for (int b = 0; b < Buttons; b++)
        {
            float x = ButtonX(b), w = ButtonW(b);
            bool lit = (b == 0 && !_total) || (b == 1 && _total);
            Place(lit ? _btnOn[b] : _btnBg[b], x, y, w, h);
            Hide(lit ? _btnBg[b] : _btnOn[b]);
            Place(_btnLabel[b], x, y, w, h);
            string colour = lit ? "255,236,190" : "244,192,118";
            Set(_btnLabel[b], $"<rgb({colour})>{{{ButtonText(b)}}}");
        }
    }

    // x, y, w, h: layout units from the window's top-left.
    void Place(IUiControl? c, float x, float y, float w, float h)
    {
        if (c is null) return;
        x = MathF.Round(x); y = MathF.Round(y); w = MathF.Round(w); h = MathF.Round(h);
        bool wasHidden = _hidden.Remove(c);
        if (_placed.TryGetValue(c, out var at) && at == (x, y, w, h) && !wasHidden) return;
        _placed[c] = (x, y, w, h);
        if (wasHidden || !c.Visible) c.Visible = true;
        if (at.W != w || at.H != h) c.SetSize(w, h);
        c.SetPosition((x + (w / 2f) - (_w / 2f)) / _unitX, (y + (h / 2f) - (_h / 2f)) / _unitY);
    }

    void Hide(IUiControl? c)
    {
        if (c is null || !_hidden.Add(c)) return;
        c.Visible = false;
        c.SetPosition(0f, Parked);
        if (_placed.TryGetValue(c, out var at)) _placed[c] = (float.NaN, float.NaN, at.W, at.H);
    }

    // ───────────────────────── content ─────────────────────────

    /// <summary>A row: its name, bar colour, bar length (share of the longest), a darker part after it (mitigated) and its
    /// value, written from the right.</summary>
    sealed record Line(string Name, int Colour, double Share, string Value, double Dim = 0);

    void Render()
    {
        if (_frame is null) return;
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        var s = _snap;
        double secs = Math.Max(1, s?.Seconds ?? 1);
        string clock = s is null ? "" : $"  <rgb(160,150,130)>{{{(_total ? "Total " : "")}{Clock(secs)}{(_total || s.InFight ? "" : " - ended")}}}";
        var lines = new List<Line>();
        string title;
        switch (_view)
        {
            case View.Options:
                title = "Options"; clock = "";
                lines.Add(new("Row height", 0, 0, PlusMinus(_rowH)));
                lines.Add(new("Text size", 0, 0, FontLabels[_font]));
                lines.Add(new("Header height", 0, 0, PlusMinus(_titleH)));
                lines.Add(new("Buttons  >", 0, 0, ""));
                lines.Add(new("Reset size and position", 0, 0, ""));
                lines.Add(new("Back", 0, 0, ""));
                break;
            case View.Buttons:
                title = "Options - buttons"; clock = "";
                lines.Add(new("Button height", 0, 0, PlusMinus(_barH)));
                lines.Add(new("Button text size", 0, 0, FontLabels[_buttonFont]));
                for (int b = 0; b < Buttons; b++) lines.Add(new(ButtonRoles[b], 0, 0, ButtonText(b)));
                lines.Add(new("Back", 0, 0, ""));
                break;
            case View.Menu:
                title = _total ? "DPS Meter - Total" : "DPS Meter - Actual"; clock = "";
                lines.Add(new("Damage done", 0, 0, s is null ? "" : $"{Num(s.DealtTotal)}  {Num(s.DealtTotal / secs)}/s"));
                lines.Add(new("Damage taken", 0, 0, s is null ? "" : $"{Num(s.TakenTotal)}  {Num(s.TakenTotal / secs)}/s"));
                lines.Add(new("Healing", 0, 0, s is null ? "" : $"{Num(s.HealedTotal)}  {Num(s.HealedTotal / secs)}/s"));
                break;
            case View.Dealt:
                title = $"Damage done  {Num(s?.DealtTotal ?? 0)}  {Num((s?.DealtTotal ?? 0) / secs)}/s";
                long top = s?.Skills.Count > 0 ? Math.Max(1, s.Skills[0].Damage) : 1;
                foreach (var k in s?.Skills ?? [])
                    lines.Add(new(k.Name, k.Colour, (double)k.Damage / top, $"{Num(k.Damage)}  {Num(k.Damage / secs)}/s"));
                if (lines.Count == 0) lines.Add(new("No damage yet", 0, 0, ""));
                break;
            case View.Skill:
                title = _detail ?? "";
                var sk = s?.Skills.FirstOrDefault(k => k.Name == _detail);
                if (sk is null) { lines.Add(new("Not in this fight", 0, 0, "")); break; }
                long hitDamage = sk.ByType.Sum();
                string I(long v) => v.ToString(CultureInfo.InvariantCulture);
                // Always the same lines, in the same order.
                lines.Add(new("Damage", sk.Colour, 1, $"{Num(sk.Damage)}  {Num(sk.Damage / secs)}/s"));
                lines.Add(new("Average hit", 0, 0, sk.Hits > 0 ? Num((double)hitDamage / sk.Hits)
                    : sk.Ticks > 0 ? $"{Num((double)sk.Damage / sk.Ticks)} per tick" : "-"));
                lines.Add(new("Biggest hit", 0, 0, sk.Hits > 0 ? Num(sk.MaxHit) : "-"));
                lines.Add(new("Critical hits", 0, 0, sk.Hits > 0 ? $"{I(sk.Crits)}  ({Pct(sk.Crits, sk.Hits)}%)" : "-"));
                lines.Add(new("Hits", 0, 0, sk.Hits > 0 ? I(sk.Hits) : sk.Ticks > 0 ? $"{I(sk.Ticks)} ticks" : "0"));
                lines.Add(new("Casts", 0, 0, I(sk.Casts)));
                long elemental = sk.ByType[1] + sk.ByType[2] + sk.ByType[3];
                long[] parts = [sk.ByType[0], elemental, sk.ByType[4]];
                long partMax = Math.Max(1, parts.Max());
                string[] partNames = ["Physical", "Elemental", "Chaos"];
                int[] partFill = [4, 1, 6];
                for (int i = 0; i < 3; i++)
                    lines.Add(new(partNames[i], partFill[i], (double)parts[i] / partMax, hitDamage > 0 ? $"{Num(parts[i])}  ({Pct(parts[i], hitDamage)}%)" : "-"));
                break;
            case View.Taken:
            {
                title = $"Damage taken  {Num(s?.TakenTotal ?? 0)}  {Num((s?.TakenTotal ?? 0) / secs)}/s";
                long taken = s?.TakenTotal ?? 0, mit = s?.TakenMitigated.Sum() ?? 0;
                double whole = Math.Max(1, taken + mit);
                lines.Add(new("Total (click: by type)", 1, taken / whole, $"{Num(taken)}  mit. {Num(mit)}", mit / whole));
                break;
            }
            case View.TakenTypes:
            {
                title = "Taken by type";
                long[] totals = new long[5], mits = new long[5];
                for (int i = 0; i < 5; i++)
                {
                    totals[i] = (s?.TakenHits.ElementAtOrDefault(i) ?? 0) + (s?.TakenOverTime.ElementAtOrDefault(i) ?? 0);
                    mits[i] = s?.TakenMitigated.ElementAtOrDefault(i) ?? 0;
                }
                double max = Math.Max(1, Enumerable.Range(0, 5).Max(i => totals[i] + mits[i]));
                for (int i = 0; i < 5; i++) // always the five, in the same order
                    lines.Add(new(DpsMeterProtocol.Types[i], TypeFill[i], totals[i] / max,
                        mits[i] > 0 ? $"{Num(totals[i])}  mit. {Num(mits[i])}" : Num(totals[i]), mits[i] / max));
                break;
            }
            case View.Heals:
                title = $"Healing  {Num(s?.HealedTotal ?? 0)}  {Num((s?.HealedTotal ?? 0) / secs)}/s";
                long healTop = s?.Heals.Count > 0 ? Math.Max(1, s.Heals[0].Amount) : 1;
                foreach (var h in s?.Heals ?? [])
                    lines.Add(new(h.Name, 2, (double)h.Amount / healTop, $"{Num(h.Amount)}  {Num(h.Amount / secs)}/s"));
                if (lines.Count == 0) lines.Add(new("No healing in this fight", 0, 0, ""));
                break;
            default:
                title = _detail ?? "";
                var heal = s?.Heals.FirstOrDefault(h => h.Name == _detail);
                if (heal is null) { lines.Add(new("Not in this fight", 0, 0, "")); break; }
                lines.Add(new("Healed", 2, 1, $"{Num(heal.Amount)}  {Num(heal.Amount / secs)}/s"));
                lines.Add(new("Share of healing", 0, 0, $"{Pct(heal.Amount, s!.HealedTotal)}%"));
                lines.Add(new("Count", 0, 0, heal.Count.ToString(CultureInfo.InvariantCulture)));
                lines.Add(new("Average", 0, 0, Num((double)heal.Amount / Math.Max(1, heal.Count))));
                break;
        }
        int clockChars = clock.Length > 0 ? (_total ? 15 : 9) : 0;
        int titleChars = Math.Max(6, (int)(TitleTextW / FontCharW[0]) - clockChars);
        Set(_title, $"<rgb(244,192,118)>{{{Clean(Clip(title, titleChars))}}}{clock}");

        int rows = VisibleRows;
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, lines.Count - rows));
        float rowW = _w - (2 * Pad), barW = rowW - 2;
        for (int i = 0; i < Math.Min(rows, MaxRows); i++)
        {
            Line? line = i + _scroll < lines.Count ? lines[i + _scroll] : null;
            if (line is null)
            {
                Hide(_rowBg[i]);
                Set(_rowName[i], "");
                Set(_rowValue[i], "");
                for (int c = 0; c < FillColours.Length; c++) Hide(_rowFill[i, c]);
                continue;
            }
            float ry = HeaderH + Pad + (i * (_rowH + RowGap));
            Place(_rowBg[i], Pad, ry, rowW, _rowH);
            float fw = MathF.Round((float)(barW * Math.Clamp(line.Share, 0, 1)));
            float dw = MathF.Round(Math.Min(barW - fw, (float)(barW * Math.Clamp(line.Dim, 0, 1))));
            for (int c = 0; c < FillColours.Length; c++)
            {
                if (c == line.Colour && fw >= 1f) Place(_rowFill[i, c], Pad + 1, ry + 1, fw, _rowH - 2);
                else if (c == DimFill && dw >= 1f) Place(_rowFill[i, c], Pad + 1 + fw, ry + 1, dw, _rowH - 2);
                else Hide(_rowFill[i, c]);
            }
            // One line each, on the row: the value's label spans the whole row and is written from its right end, so it
            // never wraps (a label too narrow for its text breaks it into lines, which spill over the next rows); the name
            // is cut short enough to end before the value starts.
            string value = Clean(line.Value);
            float textW = rowW - 12;
            int valueChars = Math.Min(value.Length, Math.Max(3, (int)(textW * 0.7f / CharW)));
            value = Clip(value, valueChars);
            string more = i == rows - 1 && i + _scroll < lines.Count - 1 ? " v" : "";
            int nameChars = Math.Max(3, (int)(textW / CharW) - (value.Length > 0 ? value.Length + 2 : 0) - more.Length);
            Place(_rowName[i], Pad + 6, ry, textW, _rowH);
            Place(_rowValue[i], Pad + 6, ry, textW, _rowH);
            Set(_rowName[i], $"<rgb(240,232,214)>{{{Clean(Clip(line.Name, nameChars))}{more}}}");
            Set(_rowValue[i], value.Length == 0 ? "" : $"<rgb(240,232,214)>{{{value}}}");
        }

        double ms = System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        _renderMs += ms; _worstMs = Math.Max(_worstMs, ms); _renders++;
        if (Environment.TickCount64 - _statsAt > 30_000 && _context is { } ctx)
        {
            ctx.Logger.Info(string.Create(CultureInfo.InvariantCulture,
                $"DPS meter render: {_renders} in 30 s, average {_renderMs / Math.Max(1, _renders):0.00} ms, worst {_worstMs:0.00} ms."));
            _statsAt = Environment.TickCount64; _renderMs = _worstMs = 0; _renders = 0;
        }
    }

    static long Pct(long part, long whole) => whole <= 0 ? 0 : (long)Math.Round(100.0 * part / whole);

    static string Num(double v) => v switch
    {
        >= 1_000_000_000 => (v / 1_000_000_000).ToString("0.00", CultureInfo.InvariantCulture) + "G",
        >= 1_000_000 => (v / 1_000_000).ToString(v >= 10_000_000 ? "0.0" : "0.00", CultureInfo.InvariantCulture) + "M",
        >= 10_000 => (v / 1_000).ToString(v >= 100_000 ? "0" : "0.0", CultureInfo.InvariantCulture) + "k",
        _ => Math.Round(v).ToString("0", CultureInfo.InvariantCulture),
    };

    static string Clock(double seconds) => seconds >= 60
        ? $"{(int)(seconds / 60)}:{(int)(seconds % 60):00}"
        : ((int)seconds).ToString(CultureInfo.InvariantCulture) + " s";

    static string Clip(string text, int maxChars) => text.Length <= maxChars ? text : text[..(maxChars - 1)].TrimEnd() + "…";

    static string Clean(string text) => text.Replace("{", "(").Replace("}", ")").Replace("<", "‹").Replace(">", "›").Replace("\"", "'");

    void Set(ILabel? label, string text)
    {
        if (label is null || (_texts.TryGetValue(label, out string? was) && was == text)) return;
        _texts[label] = text;
        label.Text = text;
        label.Visible = text.Length > 0;
    }

    // ───────────────────────── mouse ─────────────────────────

    void OnMouse(MouseEventArgs args)
    {
        if (_unloading || _context is not { } ctx || !IsOpen || _frame is not { } frame) return;
        if (args.Kind == InputEventKind.Wheel)
        {
            // Windows gives wheel positions in desktop pixels and the other mouse positions in client pixels.
            var p = new NativePoint { X = args.X, Y = args.Y };
            nint hwnd = GetActiveWindow();
            if (hwnd != 0) ScreenToClient(hwnd, ref p);
            var (wx, wy) = PixelsToUi(ctx, p.X, p.Y);
            if (args.WheelDelta == 0 || !Inside(frame.Rect, wx, wy)) return;
            _scroll = Math.Max(0, _scroll + (args.WheelDelta > 0 ? -1 : 1));
            Render();
            args.Handled = true;
            return;
        }
        if (_drag != Drag.None)
        {
            // The button's release can reach the game without us: a released button ends the drag on the next move.
            bool released = args.Kind == InputEventKind.Up || (GetAsyncKeyState(0x01) & 0x8000) == 0;
            if (released)
            {
                _drag = Drag.None;
                SaveSettings();
                args.Handled = args.Kind != InputEventKind.Move;
                return;
            }
            if (args.Kind == InputEventKind.Move)
            {
                var (dx, dy) = PixelsToUi(ctx, args.X, args.Y);
                if (_drag == Drag.Move)
                {
                    _x = (_x ?? 0f) + (dx - _dragX);
                    _y = (_y ?? 0f) + (dy - _dragY);
                    _dragX = dx; _dragY = dy;
                    MoveOnly();
                }
                else
                {
                    _w = Math.Clamp(_startW + ((dx - _dragX) * _unitX), MinW, MaxW);
                    _h = Math.Clamp(_startH + ((dy - _dragY) * _unitY), MinH, MaxH);
                    Layout();
                    Render();
                }
                args.Handled = true;
            }
            return;
        }
        if (args.Kind != InputEventKind.Down) return;
        var (mx, my) = PixelsToUi(ctx, args.X, args.Y);
        if (!Inside(frame.Rect, mx, my)) return;
        args.Handled = true; // a click on the meter never moves the character or casts
        UiRect r = frame.Rect;
        float lx = (mx - r.X) * _unitX, ly = (my - r.Y) * _unitY; // layout units in the window
        if (args.Button == MouseButton.Right)
        {
            Go(_view switch
            {
                View.Skill => View.Dealt, View.TakenTypes => View.Taken, View.Heal => View.Heals,
                View.Options => _beforeOptions,
                View.Buttons => View.Options,
                _ => View.Menu,
            });
            return;
        }
        if (args.Button != MouseButton.Left) return;
        if (ly <= _titleH && lx >= _w - Pad - CloseSize - 2) { _pendingClose = true; return; }
        if (ly > _titleH && ly <= HeaderH)
        {
            for (int b = 0; b < Buttons; b++)
            {
                if (lx < ButtonX(b) - 1 || lx > ButtonX(b) + ButtonW(b) + 1) continue;
                switch (b)
                {
                    case 0 or 1:
                        _total = b == 1;
                        SaveSettings();
                        PlaceButtons();
                        Render();
                        break;
                    case 2:
                        // Everything starts again from zero: this fight and the total.
                        Send(new DpsMeterControl(true, Reset: true));
                        break;
                    default:
                        if (_view is View.Options or View.Buttons) Go(_beforeOptions);
                        else { _beforeOptions = _view; Go(View.Options); }
                        break;
                }
                return;
            }
            return;
        }
        if (lx >= _w - GripSize - 6 && ly >= _h - GripSize - 6)
        {
            _drag = Drag.Resize;
            _dragX = mx; _dragY = my; _startW = _w; _startH = _h;
            return;
        }
        if (ly <= _titleH)
        {
            _drag = Drag.Move;
            _dragX = mx; _dragY = my;
            return;
        }
        int row = (int)((ly - HeaderH - Pad) / (_rowH + RowGap));
        if (row < 0 || row >= VisibleRows) return;
        int index = row + _scroll;
        switch (_view)
        {
            case View.Options when index == 0:
                _rowH = Math.Clamp(_rowH + Step(lx, _rowH), MinRowH, MaxRowH);
                Relayout();
                break;
            case View.Options when index == 1:
                _font = (_font + 1) % FontNames.Length;
                SaveSettings();
                _pendingReopen = true; // not from inside the window's own mouse event
                break;
            case View.Options when index == 2:
                _titleH = Math.Clamp(_titleH + Step(lx, _titleH), MinTitleH, MaxTitleH);
                Relayout();
                break;
            case View.Options when index == 3: Go(View.Buttons); break;
            case View.Options when index == 4:
                _w = 340; _h = 240; _x = _y = null;
                Relayout();
                break;
            case View.Options when index == 5: Go(_beforeOptions); break;
            case View.Buttons when index == 0:
                _barH = Math.Clamp(_barH + Step(lx, _barH), MinBarH, MaxBarH);
                Relayout();
                break;
            case View.Buttons when index == 1:
                _buttonFont = (_buttonFont + 1) % FontNames.Length;
                SaveSettings();
                _pendingReopen = true;
                break;
            case View.Buttons when index >= 2 && index < 2 + Buttons:
                int which = index - 2;
                _buttonText[which] = (_buttonText[which] + 1) % ButtonTexts[which].Length;
                Relayout();
                break;
            case View.Buttons when index == 2 + Buttons: Go(View.Options); break;
            case View.Menu when index <= 2: Go(index == 0 ? View.Dealt : index == 1 ? View.Taken : View.Heals); break;
            case View.Taken when index == 0: Go(View.TakenTypes); break;
            case View.Dealt when _snap?.Skills.ElementAtOrDefault(index) is { } skill: _detail = skill.Name; Go(View.Skill); break;
            case View.Heals when _snap?.Heals.ElementAtOrDefault(index) is { } heal: _detail = heal.Name; Go(View.Heal); break;
        }
    }

    /// <summary>-2 or +2 for a "-  n  +" value: it is written from the row's right end, so its "-" is left of its own
    /// middle (not of the window's).</summary>
    int Step(float lx, int value)
    {
        float textW = PlusMinus(value).Length * CharW;
        return lx < _w - Pad - 6 - (textW / 2f) ? -2 : 2;
    }

    static string PlusMinus(int value) => $"-  {value}  +";

    void Relayout()
    {
        _h = Math.Clamp(_h, MinH, MaxH);
        SaveSettings();
        Layout();
        Render();
    }

    void Go(View next)
    {
        if (next == _view) return;
        _view = next;
        _scroll = 0;
        if (next is not (View.Skill or View.Heal)) SaveSettings();
        Render();
    }

    /// <summary>Moves the window without touching what is in it (children follow their parent).</summary>
    void MoveOnly()
    {
        if (_frame is not { } frame) return;
        frame.SetPosition(0f, 0f);
        UiRect r = frame.Rect;
        float screenW = (2f * r.X) + r.Width, screenH = (2f * r.Y) + r.Height;
        _x = Math.Clamp(_x ?? 0f, 0f, Math.Max(0f, screenW - r.Width));
        _y = Math.Clamp(_y ?? 0f, 0f, Math.Max(0f, screenH - r.Height));
        frame.SetPosition(_x.Value - r.X, _y.Value - r.Y);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetActiveWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ScreenToClient(nint hWnd, ref NativePoint point);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct NativePoint { public int X, Y; }

    static bool Inside(UiRect r, float x, float y) =>
        r.Width > 0f && x >= r.X && x <= r.X + r.Width && y >= r.Y && y <= r.Y + r.Height;

    (float X, float Y) PixelsToUi(IClientContext ctx, int x, int y)
    {
        if (ctx.Game.Camera.GetState().TryScreenToUiPosition(x, y, out float ux, out float uy)) return (ux, uy);
        return (x * _pollScaleX, y * _pollScaleY);
    }

    /// <summary>Seeds the pixel→UI ratio from the game window's client size (deathrecap's fallback).</summary>
    void SeedPollScale(float uiScreenW, float uiScreenH)
    {
        if (uiScreenW <= 0f || uiScreenH <= 0f) return;
        IntPtr hwnd = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
        if (hwnd == IntPtr.Zero || !GetClientRect(hwnd, out NativeRect cr)) return;
        int w = cr.Right - cr.Left, h = cr.Bottom - cr.Top;
        if (w < 320 || h < 240) return;
        float sx = uiScreenW / w, sy = uiScreenH / h;
        if (sx is < 0.25f or > 4f || sy is < 0.25f or > 4f) return;
        _pollScaleX = sx;
        _pollScaleY = sy;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr hWnd, out NativeRect rect);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct NativeRect { public int Left, Top, Right, Bottom; }

    void OnGameThread(Action action)
    {
        if (_unloading || _context is not { } ctx) return;
        if (ctx.Scheduler.IsOnGameThread) { action(); return; }
        ctx.Scheduler.RunOnGameThread(() => { if (!_unloading) action(); });
    }

    // ───────────────────────── settings ─────────────────────────

    static string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LocalExile", "dpsmeter.txt");

    void LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;
            foreach (string raw in File.ReadAllLines(SettingsPath))
            {
                int eq = raw.IndexOf('=');
                if (eq <= 0) continue;
                string key = raw[..eq].Trim(), value = raw[(eq + 1)..].Trim();
                bool isNum = float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float f);
                switch (key)
                {
                    case "open": _wantOpen = value == "1"; break;
                    case "view" when Enum.TryParse(value, out View v):
                        _view = v switch { View.Skill => View.Dealt, View.Heal => View.Heals, View.Options or View.Buttons => View.Menu, _ => v };
                        break;
                    case "total": _total = value == "1"; break;
                    case "rowh" when isNum: _rowH = Math.Clamp((int)f, MinRowH, MaxRowH); break;
                    case "font" when isNum: _font = Math.Clamp((int)f, 0, FontNames.Length - 1); break;
                    case "titleh" when isNum: _titleH = Math.Clamp((int)f, MinTitleH, MaxTitleH); break;
                    case "barh" when isNum: _barH = Math.Clamp((int)f, MinBarH, MaxBarH); break;
                    case "buttonfont" when isNum: _buttonFont = Math.Clamp((int)f, 0, FontNames.Length - 1); break;
                    case "buttons":
                        string[] picks = value.Split(',');
                        for (int b = 0; b < Buttons && b < picks.Length; b++)
                            if (int.TryParse(picks[b], out int pick)) _buttonText[b] = Math.Clamp(pick, 0, ButtonTexts[b].Length - 1);
                        break;
                    case "w" when isNum: _w = Math.Clamp(f, MinW, MaxW); break;
                    case "h" when isNum: _h = Math.Clamp(f, MinH, MaxH); break;
                    case "x" when isNum: _x = f; break;
                    case "y" when isNum: _y = f; break;
                }
            }
        }
        catch (Exception ex) { _context?.Logger.Warn($"DPS meter settings not read: {ex.Message}"); }
    }

    void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            var c = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine(_wantOpen ? "open=1" : "open=0");
            sb.AppendLine($"view={(_view is View.Options or View.Buttons ? View.Menu : _view)}");
            sb.AppendLine(string.Create(c, $"titleh={_titleH}"));
            sb.AppendLine(string.Create(c, $"barh={_barH}"));
            sb.AppendLine(string.Create(c, $"buttonfont={_buttonFont}"));
            sb.AppendLine("buttons=" + string.Join(",", _buttonText));
            sb.AppendLine(_total ? "total=1" : "total=0");
            sb.AppendLine(string.Create(c, $"rowh={_rowH}"));
            sb.AppendLine(string.Create(c, $"font={_font}"));
            sb.AppendLine(string.Create(c, $"w={_w:0}"));
            sb.AppendLine(string.Create(c, $"h={_h:0}"));
            if (_x is { } x) sb.AppendLine(string.Create(c, $"x={x:0.0}"));
            if (_y is { } y) sb.AppendLine(string.Create(c, $"y={y:0.0}"));
            File.WriteAllText(SettingsPath, sb.ToString());
        }
        catch (Exception ex) { _context?.Logger.Warn($"DPS meter settings not saved: {ex.Message}"); }
    }

    // ───────────────────────── markup ─────────────────────────

    /// <summary>The window: a dark frame with a bronze rim, a title strip with the X, <see cref="MaxRows"/> rows (a dark
    /// track, a fill per colour, the name and the value) and the resize grip. Nothing has a location: Layout places it.</summary>
    static string BuildMarkup(string font, string buttonFont)
    {
        var sb = new StringBuilder(32768);
        sb.AppendLine("// DPS meter window (3.29.3d)");
        sb.AppendLine("<DEFINITIONS>");
        sb.AppendLine("begin Frame");
        sb.AppendLine($"\tid = {DpsMeterProtocol.WindowId};");
        sb.AppendLine("\taspect_mode = scaley;");
        sb.AppendLine("\tsize = 340, 210;");
        sb.AppendLine("\tauto_size = false, false;");
        sb.AppendLine("\tvisible = true;");
        sb.AppendLine("\tmouse_enabled = true;");
        sb.AppendLine("\tpropagate_properties = false;");
        sb.AppendLine("\tbackground_colour = argb( 205, 14, 11, 9 );");
        sb.AppendLine($"\tpixel_border_colour = {Rim};");
        Box(sb, "title_bg", 300, 28, "argb( 235, 58, 26, 10 )", Rim);
        for (int i = 0; i < MaxRows; i++)
        {
            Box(sb, $"row_bg_{i}", 300, 22, "argb( 200, 30, 24, 20 )", "argb( 0, 0, 0, 0 )");
            for (int c = 0; c < FillColours.Length; c++) Box(sb, $"row_fill_{i}_{c}", 100, 20, FillColours[c], null);
        }
        // Labels after the bars so they draw on top.
        Label(sb, "title_label", 280, 28, "MiddleLeft", "Fonts.SmallNormalSC", Gold);
        for (int i = 0; i < MaxRows; i++)
        {
            Label(sb, $"row_name_{i}", 180, 22, "MiddleLeft", font, "rgb( 240, 232, 214 )");
            Label(sb, $"row_value_{i}", ValueW, 22, "MiddleRight", font, "rgb( 240, 232, 214 )");
        }
        for (int b = 0; b < Buttons; b++)
        {
            Box(sb, $"btn_bg_{b}", 50, 24, "argb( 235, 70, 34, 14 )", Rim);
            Box(sb, $"btn_on_{b}", 50, 24, "argb( 245, 150, 84, 30 )", Gold);
        }
        for (int b = 0; b < Buttons; b++) Label(sb, $"btn_label_{b}", 50, 24, "MiddleCentre", buttonFont, Gold);
        Box(sb, "grip", GripSize, GripSize, "argb( 200, 168, 108, 48 )", Gold);
        sb.AppendLine("\tbegin BasicButton");
        sb.AppendLine("\t\tid = close_button;");
        sb.AppendLine($"\t\tsize = {CloseSize}, {CloseSize};");
        sb.AppendLine("\t\tmouse_enabled = true;");
        sb.AppendLine("\t\tbackground = \"Art/2DArt/UIImages/Common/ButtonCloseNormal\", stretch;");
        sb.AppendLine("\tend");
        sb.AppendLine("end");
        return sb.ToString();
    }

    static void Box(StringBuilder sb, string id, int w, int h, string fill, string? border)
    {
        sb.AppendLine("\tbegin Frame");
        sb.AppendLine($"\t\tid = {id};");
        sb.AppendLine($"\t\tsize = {w}, {h};");
        sb.AppendLine($"\t\tbackground_colour = {fill};");
        if (border is not null) sb.AppendLine($"\t\tpixel_border_colour = {border};");
        sb.AppendLine("\t\tmouse_enabled = false;");
        sb.AppendLine("\tend");
    }

    static void Label(StringBuilder sb, string id, int w, int h, string align, string font, string colour)
    {
        sb.AppendLine("\tbegin Label");
        sb.AppendLine($"\t\tid = {id};");
        sb.AppendLine($"\t\tsize = {w}, {h};");
        sb.AppendLine("\t\tauto_size = false;");
        sb.AppendLine($"\t\ttext_align = {align};");
        sb.AppendLine($"\t\tfont = {font};");
        sb.AppendLine($"\t\tforeground_colour = {colour};");
        sb.AppendLine("\t\tmouse_enabled = false;");
        sb.AppendLine("\t\ttext = \"\";");
        sb.AppendLine("\tend");
    }
}
