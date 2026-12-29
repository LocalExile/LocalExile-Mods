using System.Globalization;
using System.Runtime.CompilerServices;
using GameServer.Mods.Sentinel;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using LocalExile.Client.Sdk.Extend;

namespace LocalExile.Mods.Sentinel.Client;

/// <summary>
/// LECE client half of the sentinel mod: the Sentinel Assembly window. 3.18 combined two Sentinels with a Power Core,
/// and two items with a Recombinator, in a window the 3.29 client no longer has. The server sends the core's text and
/// the items that fit (<see cref="SentinelAssemblyOpen"/>); the player picks two of the same kind and assembles them,
/// and the server answers with the result (<see cref="SentinelAssemblyResult"/>). The window is closed on leaving an area
/// and forgotten on a disconnect, and every use loads a fresh one, since the game destroys its native controls then.
/// Without this half the server offers the same assembly in chat.
/// It also shows the Sentinel slots together with another league's own content (<see cref="SentinelLeagueCategory"/>).
/// </summary>
public sealed class SentinelClientMod : IClientMod
{
    const int Rows = SentinelAssemblyProtocol.Rows;
    const int ModLines = SentinelAssemblyProtocol.ModLines;
    const int MaxTokenLength = 128, MaxNameLength = 1024, MaxTextLength = 4096, MaxCandidates = 512, MaxMods = 64;
    /// <summary>A metadata id, a mod id or a base id: generous for real data, small enough to bound a hostile frame.</summary>
    const int MaxIdLength = 256;
    /// <summary>A rare item has two name words; allow a couple more so a future server is not refused outright.</summary>
    const int MaxWordKeys = 4;
    /// <summary>UI units kept free left of the window for its frame, which the .ui draws outside its rectangle.</summary>
    const float BorderRoom = 40;
    /// <summary>The server has 6 ticks, up to 3 seconds, to answer for the category of the area just entered.</summary>
    static readonly TimeSpan CategoryTick = TimeSpan.FromSeconds(0.5);
    const int CategoryWait = 6;

    IClientContext? _context;
    IUiWindow? _window;
    SentinelAssemblyOpen? _active;
    int _first;
    int _second;
    int _page;
    int _loadCount;
    volatile bool _busy;
    volatile bool _unloading;
    IDisposable? _sentinelPanel;
    IDisposable? _leagueContent;
    int _category;
    int _categoryRequest;
    int _categoryTicks;
    bool _categoryEarly;
    bool _categoryMissing;
    bool _offLogged;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_context is not null) return; // repeated Load without Unload is idempotent
        _unloading = false;
        _context = context;
        SentinelClientLang.Init(context);
        context.TrackDisposable(context.Net.On<SentinelAssemblyOpen>(o => DispatchOnGameThread(() => HandleOpen(o))));
        context.TrackDisposable(context.Net.On<SentinelAssemblyResult>(r => DispatchOnGameThread(() => HandleResult(r))));
        context.TrackDisposable(context.Net.On<SentinelLeagueCategory>(c =>
            DispatchOnGameThread(() => HandleCategory(c.Category, c.Request))));
        // One timer for the whole load: LECE keeps the handle of every timer until the mod unloads.
        context.Scheduler.RunEvery(CategoryTick, () => DispatchOnGameThread(CountCategoryWait));
        context.Game.Lifecycle.AreaEntered += OnAreaEntered;
        context.Game.Lifecycle.AreaLeft += OnAreaLeft;
        context.Game.Lifecycle.Disconnected += OnDisconnected;
    }

    public void Unload()
    {
        _unloading = true;
        if (_context is not null)
        {
            _context.Game.Lifecycle.AreaEntered -= OnAreaEntered;
            _context.Game.Lifecycle.AreaLeft -= OnAreaLeft;
            _context.Game.Lifecycle.Disconnected -= OnDisconnected;
        }
        CloseWindow("unload", touchNative: true);
        EndCategory("unload");
        _context = null;
        SentinelClientLang.Reset();
    }

    void OnAreaLeft(string _) => DispatchOnGameThread(() =>
    {
        CloseWindow("area left", touchNative: true);
        _categoryTicks = 0;
        if (!_categoryEarly) EndCategory("area left");
    });

    void OnDisconnected(string? _) => DispatchOnGameThread(() =>
    {
        CloseWindow("disconnected", touchNative: false);
        EndCategory("disconnected");
    });

    /// <summary>Only a server with the mod in the area's league sends the category: on the connection, which starts
    /// the overrides before the area is entered. LECE does not report a disconnect when the next character logs in
    /// quickly, and the order of the events does not tell which area a message was for, so every area entered is asked
    /// about: without an answer the overrides end.</summary>
    void OnAreaEntered(AreaEventArgs _) => DispatchOnGameThread(() =>
    {
        if (!_categoryEarly) EndCategory("area entered without a category");
        _categoryEarly = false;
        if (_context is not { } context) return;
        _categoryTicks = CategoryWait;
        context.Net.Send(new SentinelLeagueCategoryRequest(++_categoryRequest));
    });

    void CountCategoryWait()
    {
        if (_categoryTicks > 0 && --_categoryTicks == 0) EndCategory("no category for this area");
    }

    /// <summary>The client shows the Sentinel slots, and another league's quests and map pins, each only in its own
    /// category. An area has one, so LECE gives both parts theirs.</summary>
    void HandleCategory(int category, int request)
    {
        if (_categoryMissing || category is < 1 or > SentinelLeagueCategory.None) return;
        // A half loaded while in an area has not asked yet, so it takes the number the server has from the one before.
        if (request != 0 && _categoryRequest != 0 && request != _categoryRequest) return;
        // The server numbers all it sends after a connection's first request. So a message without a number is not a
        // late one for the area already answered for: it is for the next area, or its area's answer is still to come.
        _categoryEarly = request == 0;
        _categoryTicks = 0;
        if (category == _category) return;
        // The old overrides end after the new ones start, so neither part falls back to the area's category in between.
        var (panel, content) = (_sentinelPanel, _leagueContent);
        _sentinelPanel = _leagueContent = null;
        try { StartCategory(category); }
        catch (Exception ex) when (ex is MissingMethodException or TypeLoadException)
        {
            _categoryMissing = true;
            LogOff("this LECE has no league category overrides; the area's own category decides what shows");
        }
        catch
        {
            EndCategory("failed");
            throw;
        }
        finally
        {
            panel?.Dispose();
            content?.Dispose();
        }
        _category = _sentinelPanel is null ? 0 : category;
    }

    // Apart from its caller: a LECE without IGameServices.LeagueCategory fails when this method is compiled.
    [MethodImpl(MethodImplOptions.NoInlining)]
    void StartCategory(int category)
    {
        if (_context?.Game.LeagueCategory is not { IsAvailable: true } categories)
        {
            LogOff("this LECE's league category overrides are off; the area's own category decides what shows");
            return;
        }
        _sentinelPanel = categories.Override(LeagueCategoryUse.SentinelPanel, SentinelLeagueCategory.SentinelLake);
        if (category != SentinelLeagueCategory.None)
            _leagueContent = categories.Override(LeagueCategoryUse.LeagueContent, category);
        Log($"Sentinel slots shown by category {SentinelLeagueCategory.SentinelLake}, "
            + $"the league's content by {category}");
    }

    void EndCategory(string reason)
    {
        if (_sentinelPanel is not null) Log($"league category overrides end: {reason}");
        _sentinelPanel?.Dispose();
        _leagueContent?.Dispose();
        _sentinelPanel = _leagueContent = null;
        _category = _categoryTicks = 0;
        _categoryEarly = false;
    }

    // Once per load, not in every area.
    void LogOff(string message)
    {
        if (!_offLogged) Log(message);
        _offLogged = true;
    }

    void DispatchOnGameThread(Action action)
    {
        var context = _context;
        if (_unloading || context is null) return;
        void Run()
        {
            if (_unloading || !ReferenceEquals(_context, context)) return;
            try { action(); }
            catch (Exception ex) { context.Logger.Warn($"[sentinel] handler failed: {ex.Message}"); }
        }
        if (context.Scheduler.IsOnGameThread) Run();
        else context.Scheduler.RunOnGameThread(Run);
    }

    static bool ValidText(string? text, int max) => text is not null && text.Length <= max;

    /// <summary>An id may be absent on an older server half (the codec leaves the new fields null), but its length is
    /// still bounded so a hostile frame cannot hand the client an unbounded string.</summary>
    static bool ValidId(string? id) => id is null || id.Length <= MaxIdLength;

    static bool ValidCandidate(SentinelAssemblyCandidate? c) =>
        c is not null && c.Index > 0 && ValidText(c.Name, MaxNameLength) && ValidText(c.BaseType, MaxNameLength)
        && ValidId(c.BaseId) && ValidId(c.PrefixId) && ValidId(c.SuffixId)
        && c.WordKeys is null or { Count: <= MaxWordKeys }
        && ValidText(c.Detail, MaxTextLength) && c.Mods is not null && c.Mods.Count <= MaxMods
        && c.Mods.All(m => ValidText(m, MaxTextLength));

    static bool ValidOpen(SentinelAssemblyOpen? open)
    {
        if (open is null || !ValidText(open.SessionToken, MaxTokenLength) || open.SessionToken.Length == 0
            || !ValidText(open.Title, 512) || !ValidText(open.Description, MaxTextLength) || !ValidText(open.Prompt, MaxTextLength)
            || !ValidId(open.BaseId)
            || open.Candidates is not { Count: > 0 and <= MaxCandidates })
            return false;
        var seen = new HashSet<int>();
        foreach (var candidate in open.Candidates)
            if (!ValidCandidate(candidate) || !seen.Add(candidate.Index)) return false;
        return true;
    }

    void HandleOpen(SentinelAssemblyOpen open)
    {
        if (_unloading || _context is null) return;
        if (!ValidOpen(open))
        {
            Log("ignored a malformed assembly window message; use the core again", warn: true);
            return;
        }
        _active = open;
        _first = 0;
        _second = 0;
        _page = 0;
        _busy = false;
        Log($"assembly {open.SessionToken} ({open.Title}, {open.Candidates.Count} item(s))");

        if (!EnsureWindowLoaded() || _window is not { IsOpen: true })
        {
            Log("the assembly window did not open; falling back to chat", warn: true);
            _active = null;
            _first = _second = 0;
            try { _context.Net.Send(new SentinelAssemblyUnavailable(open.SessionToken)); }
            catch (Exception ex) { Log($"could not report the unavailable window: {ex.Message}", warn: true); }
            return;
        }
        _window.Visible = true;
        bool zh = SentinelClientLang.IsZh();
        SetLabel("title_label", open.Title);
        SetLabel("description_label", SentinelClientLang.ItemDescription(open.BaseId, open.Description));
        SetLabel("prompt_label", open.Prompt);
        if (_window.Find<IButton>("confirm_button") is { } confirm) confirm.Text = zh ? "合成" : "Assemble";
        if (_window.Find<IButton>("cancel_button") is { } cancel) cancel.Text = zh ? "取消" : "Cancel";
        Refresh();
        Dock(_window);
    }

    /// <summary>Centres the window in the room left of the open inventory, as 3.18's Sentinel Assembly panel sat, so it
    /// never covers the items it lists (the core's stack among them). Without an open inventory it stays centred.</summary>
    void Dock(IUiWindow window)
    {
        if (_context is not { } context) return;
        try
        {
            window.UpdateLayout();
            var rect = window.Rect;
            var view = context.Game.Camera.GetState();
            if (rect.Width <= 0 || view.ViewportWidth <= 0 || view.ViewportHeight <= 0) return;
            float width = 1600f * view.ViewportWidth / view.ViewportHeight;  // UI units: the screen is 1600 high
            float right = context.Game.Screens.GetPanelControl(GamePanel.Inventory) is { Visible: true } inventory
                && inventory.Rect is { Width: > 0 } panel ? panel.X : width;
            float x = Math.Max(BorderRoom, (right - rect.Width) / 2);
            // A long candidate list makes the frame taller than the screen, and the layout centres it, which pushes
            // the title and its close button past the top edge. Keep the frame inside the screen instead.
            float y = Math.Clamp(rect.Y, 0f, Math.Max(0f, 1600f - rect.Height));
            if (Math.Abs(rect.X - x) > 1f || Math.Abs(rect.Y - y) > 1f) window.MoveTo(x, y);
        }
        catch (Exception ex)
        {
            Log($"placing the assembly window failed: {ex.Message}", warn: true);
        }
    }

    void HandleResult(SentinelAssemblyResult result)
    {
        if (_unloading || _context is null || _active is null || result is null
            || result.SessionToken != _active.SessionToken || !ValidText(result.Message, MaxTextLength)) return;
        _busy = false;
        SetLabel("status_label", result.Message);
        SetColour("status_label", result.Success ? 0x7DE17DFFu : 0xFF7A6AFFu);
        if (result.Close) HideWindow();
        else SetReady();
    }

    static bool HasBoundControls(IUiWindow window)
    {
        bool Bound<T>(string id) where T : class, IUiControl => window.Find<T>(id) is { NativeHandle: not 0 };

        if (!window.IsOpen || window.NativeHandle == 0
            || !Bound<IButton>("confirm_button") || !Bound<IButton>("cancel_button") || !Bound<IButton>("close_button")
            || !Bound<IButton>("page_prev") || !Bound<IButton>("page_next")
            || !Bound<ILabel>("title_label") || !Bound<ILabel>("description_label") || !Bound<ILabel>("prompt_label")
            || !Bound<ILabel>("status_label") || !Bound<ILabel>("page_label")
            || !Bound<ILabel>("first_name") || !Bound<ILabel>("first_base") || !Bound<ILabel>("first_detail")
            || !Bound<ILabel>("second_name") || !Bound<ILabel>("second_base") || !Bound<ILabel>("second_detail"))
            return false;
        for (int i = 0; i < Rows; i++)
            if (!Bound<IUiControl>($"cand_row_{i}") || !Bound<IButton>($"cand_btn_{i}")
                || !Bound<IUiControl>($"cand_sel_bg_{i}") || !Bound<IUiControl>($"cand_sel_border_{i}")
                || !Bound<IUiControl>($"cand_lock_bg_{i}")
                || !Bound<ILabel>($"cand_name_{i}") || !Bound<ILabel>($"cand_title_{i}")
                || !Bound<ILabel>($"cand_base_{i}") || !Bound<ILabel>($"cand_detail_{i}")
                || !Bound<ILabel>($"cand_state_{i}"))
                return false;
        for (int i = 0; i < ModLines; i++)
            if (!Bound<ILabel>($"first_mod_{i}") || !Bound<ILabel>($"second_mod_{i}"))
                return false;
        return true;
    }

    void ReleaseWindow()
    {
        if (_window is not { } old) return;
        _window = null;
        old.Closed -= OnWindowClosed;
        try { if (old.IsOpen) old.Close(); }
        catch (Exception) { }
    }

    static void ApplyStaticLocalization(IUiWindow window)
    {
        bool zh = SentinelClientLang.IsZh();
        void Set(string id, string en, string zhText)
        {
            if (window.Find<IUiControl>(id) is { } control) control.Text = zh ? zhText : en;
        }
        Set("title_label", "Sentinel Assembly", "哨兵合成");
        Set("description_label", "Combines two Sentinels of the same type.", "将两枚同类型的哨兵合成为一枚。");
        Set("prompt_label", "Choose two items below.", "请在下方选择两件物品。");
        Set("first_caption", "FIRST ITEM", "第一件物品");
        Set("second_caption", "SECOND ITEM", "第二件物品");
        Set("page_prev", "Previous", "上一页");
        Set("page_next", "Next", "下一页");
        Set("cancel_button", "Cancel", "取消");
        Set("confirm_button", "Assemble", "合成");
        Set("status_label", "Choose the first item.", "请选择第一件物品。");
    }

    bool EnsureWindowLoaded()
    {
        if (_unloading || _context is null) return false;
        if (_window is { IsOpen: true } && HasBoundControls(_window))
        {
            ApplyStaticLocalization(_window);
            return true;
        }
        ReleaseWindow();
        try
        {
            // A fresh id per load: re-using one would make Ui.Load replace a window that may be destroyed natively.
            _loadCount++;
            string id = string.Create(CultureInfo.InvariantCulture, $"{SentinelAssemblyProtocol.WindowId}_{_loadCount}");
            var ui = _context.Game.Ui;
            var root = ui.GetRootControl();
            // Into the game's active UI root: Ui.Load mounts under the control the game last loaded unparented, which
            // using an item can leave a piece that never shows. Ui.Load stays the fallback without an active root.
            var loaded = root is { NativeHandle: not 0 }
                ? ui.CreateWindowInto(root, SentinelAssemblyProtocol.WindowPath, id)
                : ui.Load(SentinelAssemblyProtocol.WindowPath, id);
            // LECE can return an open managed tree even when native creation failed; check the whole bound layout.
            if (!HasBoundControls(loaded) || (root is { } parent && loaded.NativeHandle == parent.NativeHandle))
            {
                try { loaded.Close(); }
                catch (Exception) { }
                return false;
            }
            _window = loaded;
            ApplyStaticLocalization(loaded);
        }
        catch (Exception ex)
        {
            _window = null;
            _context.Logger.Error($"[sentinel] loading '{SentinelAssemblyProtocol.WindowPath}' failed; use /assemble in chat.", ex);
            return false;
        }
        _window.Closed += OnWindowClosed;
        for (int i = 0; i < Rows; i++)
        {
            int row = i;
            if (_window.Find<IButton>($"cand_btn_{row}") is { } button) button.Clicked += () => Pick(row);
        }
        if (_window.Find<IButton>("page_prev") is { } prev) prev.Clicked += () => Turn(-1);
        if (_window.Find<IButton>("page_next") is { } next) next.Clicked += () => Turn(1);
        if (_window.Find<IButton>("confirm_button") is { } confirm) confirm.Clicked += () => Confirm();
        if (_window.Find<IButton>("cancel_button") is { } cancel) cancel.Clicked += Cancel;
        if (_window.Find<IButton>("close_button") is { } close) close.Clicked += Cancel;
        return true;
    }

    /// <summary>A click on a row: the first item, then the second; clicking a chosen one puts it back.</summary>
    bool Pick(int row)
    {
        if (_active is null || _busy || Candidate(_page * Rows + row) is not { } c) return false;
        if (c.Index == _first) { _first = _second; _second = 0; }
        else if (c.Index == _second) _second = 0;
        else if (!Fits(c))
        {
            bool zh = SentinelClientLang.IsZh();
            SetStatus(_first == 0
                ? (zh ? "此物品已无法与其他同类物品一起放入。" : "Nothing else of this kind can go in with it.")
                : (zh ? "请选择一件与第一件同类的物品。" : "Choose an item of the same kind as the first."), warn: true);
            return false;
        }
        else if (_first == 0) _first = c.Index;
        else _second = c.Index;
        Refresh();
        return true;
    }

    bool Turn(int by)
    {
        if (_active is null) return false;
        int pages = Pages();
        int page = Math.Clamp(_page + by, 0, pages - 1);
        if (page == _page) return false;
        _page = page;
        Refresh();
        return true;
    }

    bool Confirm()
    {
        if (_context is null || _active is null || _busy) return false;
        if (_first == 0 || _second == 0)
        {
            SetStatus(SentinelClientLang.IsZh() ? "请先选择两件同类物品。" : "Choose two items of the same kind first.", warn: true);
            return false;
        }
        _busy = true;
        SetReady();
        bool zh = SentinelClientLang.IsZh();
        SetStatus(zh ? "正在合成…" : "Assembling...");
        try { _context.Net.Send(new SentinelAssemblyRequest(_active.SessionToken, _first, _second)); }
        catch (Exception ex)
        {
            _busy = false;
            SetStatus(zh ? "无法发送请求，请重试。" : "Could not send the request; try again.", warn: true);
            SetReady();
            Log($"could not send the assembly request: {ex.Message}", warn: true);
            return false;
        }
        return true;
    }

    void Cancel()
    {
        var token = _active?.SessionToken;
        HideWindow();
        if (token is null || _context is null) return;
        try { _context.Net.Send(new SentinelAssemblyCancel(token)); }
        catch (Exception ex) { Log($"could not send the assembly cancel: {ex.Message}", warn: true); }
    }

    void OnWindowClosed()
    {
        if (_window is { } closed) closed.Closed -= OnWindowClosed;
        _window = null;
        var token = _active?.SessionToken;
        _active = null;
        if (_unloading || token is null || _context is null) return;
        try { _context.Net.Send(new SentinelAssemblyCancel(token)); }
        catch (Exception ex) { Log($"could not send the assembly cancel: {ex.Message}", warn: true); }
    }

    /// <summary>Closes and forgets the window: never write to a window the game destroyed.</summary>
    void CloseWindow(string reason, bool touchNative)
    {
        var window = _window;
        _window = null;
        _active = null;
        _first = _second = 0;
        if (window is null) return;
        window.Closed -= OnWindowClosed;
        if (!touchNative) { Log($"assembly window forgotten ({reason})"); return; }
        try
        {
            window.Visible = false;
            if (window.IsOpen) window.Close();
        }
        catch (Exception ex)
        {
            _context?.Logger.Warn($"[sentinel] closing the assembly window ({reason}) failed: {ex.GetType().Name}: {ex.Message}");
            return;
        }
        Log($"assembly window closed ({reason})");
    }

    void HideWindow()
    {
        _active = null;
        _first = _second = 0;
        _busy = false;
        if (_window is { IsOpen: true } window) window.Visible = false;
    }

    SentinelAssemblyCandidate? Candidate(int position) =>
        _active is { } a && position >= 0 && position < a.Candidates.Count ? a.Candidates[position] : null;

    SentinelAssemblyCandidate? ByIndex(int index) => index == 0 ? null : _active?.Candidates.FirstOrDefault(c => c.Index == index);

    int Pages() => _active is null ? 1 : Math.Max(1, (_active.Candidates.Count + Rows - 1) / Rows);

    /// <summary>Whether this item may go in next: of the first item's kind, or, for the first, of a kind with a partner.</summary>
    bool Fits(SentinelAssemblyCandidate c)
    {
        if (_active is null) return false;
        if (ByIndex(_first) is { } first) return c.Group == first.Group;
        return _active.Candidates.Count(o => o.Group == c.Group) >= 2;
    }

    void Refresh()
    {
        if (_window is not { IsOpen: true } || _active is null) return;
        bool zh = SentinelClientLang.IsZh();
        for (int i = 0; i < Rows; i++)
        {
            var c = Candidate(_page * Rows + i);
            bool shown = c is not null;
            bool named = c is not null && c.BaseType.Length > 0 && c.BaseType != c.Name;
            SetVisible($"cand_row_{i}", shown);
            SetVisible($"cand_btn_{i}", shown);
            SetVisible($"cand_name_{i}", shown && !named);
            SetVisible($"cand_title_{i}", named);
            SetVisible($"cand_base_{i}", named);
            SetVisible($"cand_detail_{i}", shown);
            SetVisible($"cand_state_{i}", shown);
            if (c is null)
            {
                SetVisible($"cand_sel_bg_{i}", false);
                SetVisible($"cand_sel_border_{i}", false);
                SetVisible($"cand_lock_bg_{i}", false);
                continue;
            }
            bool chosen = c.Index == _first || c.Index == _second;
            bool locked = !chosen && !Fits(c);
            SetVisible($"cand_sel_bg_{i}", chosen);
            SetVisible($"cand_sel_border_{i}", chosen);
            SetVisible($"cand_lock_bg_{i}", locked);
            uint colour = locked ? 0x8A8A8AFFu : RarityColour(c.Rarity);
            string name = named ? $"cand_title_{i}" : $"cand_name_{i}";
            SetLabel(name, DisplayName(c, named));
            SetColour(name, colour);
            SetLabel($"cand_base_{i}", named ? SentinelClientLang.ItemName(c.BaseId, c.BaseType) : "");
            SetLabel($"cand_detail_{i}", c.Detail);
            SetLabel($"cand_state_{i}", c.Index == _first ? (zh ? "第一件" : "FIRST")
                : c.Index == _second ? (zh ? "第二件" : "SECOND")
                : locked ? (zh ? "其他类型" : "OTHER KIND") : "");
        }

        int pages = Pages();
        SetLabel("page_label", string.Create(CultureInfo.InvariantCulture, $"{_page + 1} / {pages}"));
        SetVisible("page_prev", _page > 0);
        SetVisible("page_next", _page < pages - 1);

        ShowCard("first", ByIndex(_first), zh ? "请点击下方的一件物品" : "Click an item below");
        ShowCard("second", ByIndex(_second), _first == 0
            ? (zh ? "再选择一件同类物品" : "Then a second of its kind")
            : (zh ? "请选择第二件同类物品" : "Click a second item of its kind"));

        if (_first != 0 && _second != 0) SetStatus(zh
            ? "合成这两件物品：它们会被消耗，结果将放入你的背包。"
            : "Assemble the two items: they are consumed, and the result goes to your inventory.");
        else SetStatus(_first == 0
            ? (zh ? "请选择第一件物品。" : "Choose the first item.")
            : (zh ? "请选择第二件物品。" : "Choose the second item."));
        SetReady();
    }

    /// <summary>ASSEMBLE responds only with two items chosen and no assembly under way.</summary>
    void SetReady()
    {
        if (_window?.Find<IButton>("confirm_button") is { } confirm) confirm.Enabled = _first != 0 && _second != 0 && !_busy;
    }

    void ShowCard(string slot, SentinelAssemblyCandidate? c, string empty)
    {
        bool named = c is not null && c.BaseType.Length > 0 && c.BaseType != c.Name;
        SetLabel($"{slot}_name", c is null ? empty : DisplayName(c, named));
        SetColour($"{slot}_name", c is null ? 0x8A8A8AFFu : RarityColour(c.Rarity));
        SetLabel($"{slot}_base", named ? SentinelClientLang.ItemName(c!.BaseId, c.BaseType) : "");
        SetVisible($"{slot}_base", named);
        SetLabel($"{slot}_detail", c?.Detail ?? "");
        SetVisible($"{slot}_detail", c is not null);
        var mods = c?.Mods ?? [];
        for (int i = 0; i < ModLines; i++)
        {
            string text = i < mods.Count ? mods[i] : "";
            if (i == ModLines - 1 && mods.Count > ModLines)
            {
                int more = mods.Count - ModLines + 1;
                text = SentinelClientLang.IsZh()
                    ? string.Create(CultureInfo.InvariantCulture, $"……还有 {more} 条")
                    : string.Create(CultureInfo.InvariantCulture, $"... and {more} more");
            }
            SetLabel($"{slot}_mod_{i}", text);
            SetVisible($"{slot}_mod_{i}", text.Length > 0);
        }
    }

    /// <summary>The name to show: the client's own name for the base, a magic item's prefix and suffix from its Mods
    /// table, and a rare item's two name words from its Words table; the server's name when it has no Chinese.</summary>
    static string DisplayName(SentinelAssemblyCandidate c, bool named)
    {
        if (!named) return SentinelClientLang.ItemName(c.BaseId, c.Name);
        string baseName = SentinelClientLang.ItemName(c.BaseId, c.BaseType);
        return SentinelClientLang.MagicName(c.PrefixId, c.SuffixId, baseName)
            ?? SentinelClientLang.RareName(c.WordKeys)
            ?? c.Name;
    }

    /// <summary>The item name colours of the game's item headers (normal, magic, rare, unique).</summary>
    static uint RarityColour(int rarity) => rarity switch
    {
        1 => 0x8888FFFFu,
        2 => 0xFFFF77FFu,
        3 => 0xAF6025FFu,
        _ => 0xC8C8C8FFu,
    };

    void SetStatus(string text, bool warn = false)
    {
        SetLabel("status_label", text);
        SetColour("status_label", warn ? 0xFF7A6AFFu : 0xEBE1C8FFu);
    }

    void SetLabel(string id, string text)
    {
        if (_window is { IsOpen: true } window && window.Find<ILabel>(id) is { } label) label.Text = text;
    }

    void SetColour(string id, uint rgba)
    {
        if (_window is { IsOpen: true } window && window.Find<ILabel>(id) is { } label) label.SetForegroundColorRgba(rgba);
    }

    void SetVisible(string id, bool visible)
    {
        if (_window is { IsOpen: true } window && window.Find<IUiControl>(id) is { } control) control.Visible = visible;
    }

    void Log(string message, bool warn = false)
    {
        if (_context?.Logger is not { } logger) return;
        if (warn) logger.Warn($"[sentinel] {message}");
        else logger.Info($"[sentinel] {message}");
    }
}
