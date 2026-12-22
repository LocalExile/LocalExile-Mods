using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using static LocalExile.Mods.LootTools.LootToolsProtocol;

namespace LocalExile.Mods.LootTools.Client;

public sealed partial class LootToolsClientMod : IClientMod
{
    sealed record Tool(string Icon, string Caption, string Binding, char Key, Action Run);

    IClientContext? _context;
    Tool[] _tools = [];
    readonly List<IDisposable> _keyRegs = [];
    bool _toolsZh;
    IHudMenuEntry? _menu;
    LootToolsState? _state;
    LootToolsState? _incoming;
    LootToolsFilterPass? _pass;
    LootToolsToastNotification? _notification;
    ItemFilterReloadedEventArgs? _filterEvent;
    bool _reloadRequested;
    long _reloadDeadline;
    long _nextSnapshotRequest;
    long _nextRefresh;
    long _stableAfter;
    nint _hudHandle;
    string? _character;
    string? _filterProblem;
    string? _enteredArea;

    static IClientContext? _langContext;
    static bool _zhDecided, _zh;

    static bool IsSimplifiedClientLanguage(string? lang) =>
        string.Equals(lang, "zh-Hans", StringComparison.OrdinalIgnoreCase)
        || string.Equals(lang, "zh-CN", StringComparison.OrdinalIgnoreCase)
        || string.Equals(lang, "zh-SG", StringComparison.OrdinalIgnoreCase)
        || (lang?.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase) ?? false);

    static bool IsZh()
    {
        if (_zhDecided) return _zh;
        try
        {
            var tables = _langContext?.Game.DatTables;
            if (tables is null) return false;
            string lang = tables.ActiveLanguage ?? "";
            if (IsSimplifiedClientLanguage(lang))
            { _zhDecided = true; return _zh = true; }
            if (!(lang.Length == 0 || lang.Equals("English", StringComparison.OrdinalIgnoreCase) || lang.StartsWith("en", StringComparison.OrdinalIgnoreCase)))
            { _zhDecided = true; return _zh = false; }
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return false;
            bool any = false, sawCjk = false;
            foreach (IDatRow row in baseTypes.Rows)
            {
                any = true;
                string? id = row.GetString("Id");
                if (id is null || !id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("Metadata/Items/Currency/Mods/", StringComparison.OrdinalIgnoreCase)) continue;
                string? name = row.GetString("Name");
                if (name is null) continue;
                foreach (char ch in name)
                {
                    if ((ch >= '\u3040' && ch <= '\u30FF') || (ch >= '\uAC00' && ch <= '\uD7AF') || (ch >= '\u1100' && ch <= '\u11FF'))
                    { _zhDecided = true; return _zh = false; }
                }
                foreach (char ch in name) if (ch >= '\u4E00' && ch <= '\u9FFF') { sawCjk = true; break; }
            }
            if (!any) return false;
            _zhDecided = true;
            return _zh = sawCjk;
        }
        catch { return false; }
    }

    static string L(string en, string zh) => IsZh() ? zh : en;

    public void Load(IClientContext context)
    {
        _context = context;
        _langContext = context;
        _zhDecided = false;
        _zh = false;
        var game = context.Game;
        RegisterTools();

        const string art = "Art/2DArt/UIImages/InGame/LootToolsSettings";
        _menu = game.Screens.RegisterHudMenuEntry("settings", Caption(_tools[4]), art + "Normal",
            TogglePanel, art + "Hover", art + "Down");
        context.TrackDisposable(_menu);
        EnsureRail(game);
        context.TrackDisposable(context.Net.OnGameThread<LootToolsState>(state => _incoming = state));
        context.TrackDisposable(context.Net.OnGameThread<LootToolsFilterPass>(pass => _pass = pass));
        context.TrackDisposable(context.Net.OnGameThread<LootToolsToastNotification>(notice => _notification = notice));
        context.TrackDisposable(game.Input.OnKey(OnKey));
        game.ItemFilter.FilterReloaded += OnFilterLoaded;
        game.Lifecycle.AreaEntered += OnAreaEntered;
        game.Lifecycle.AreaLeft += OnAreaLeft;
        game.Lifecycle.Disconnected += OnDisconnected;
        game.Screens.HudChanged += OnHudChanged;
        game.Lifecycle.Frame += OnFrame;
    }

    public void Unload()
    {
        _langContext = null;
        _zhDecided = false;
        _zh = false;
        if (_context is not { } ctx) return;
        var game = ctx.Game;
        game.Lifecycle.Frame -= OnFrame;
        game.Screens.HudChanged -= OnHudChanged;
        game.Lifecycle.AreaEntered -= OnAreaEntered;
        game.Lifecycle.AreaLeft -= OnAreaLeft;
        game.Lifecycle.Disconnected -= OnDisconnected;
        game.ItemFilter.FilterReloaded -= OnFilterLoaded;
        ClosePanel();
        ReleaseRail();
        ResetArea();
        foreach (IDisposable reg in _keyRegs) reg.Dispose();
        _keyRegs.Clear();
        _tools = [];
        _toolsZh = false;
        _menu = null;
        _context = null;
    }

    string Caption(Tool tool) =>
        _context?.Game.Input.Keybinds.GetBinding(tool.Binding) is { IsEmpty: false } chord
            ? $"{tool.Caption} · {chord}" : tool.Caption;

    void OnKey(KeyEventArgs e)
    {
        if (!e.IsDown || e.Handled || e.VirtualKey != 0x1B || _panel is not { IsOpen: true }) return;
        e.Handled = true;
        ClosePanel();
    }

    void OnHudChanged(HudChangedEventArgs args)
    {
        // LECE releases embedded windows before reporting a freed HUD. Do not call into its old controls.
        if (args.OldHud != 0) DetachPanel();
        _hudHandle = 0;
        _stableAfter = (_context?.Game.Lifecycle.FrameCount ?? 0) + 2;
    }

    void OnAreaEntered(AreaEventArgs area)
    {
        ResetArea();
        _enteredArea = area.Area?.AreaName is { Length: > 0 } name ? name : area.AreaId;
    }

    void OnAreaLeft(string _) => ResetArea();
    void OnDisconnected(string? _) => ResetArea();

    void ResetArea()
    {
        ClosePanel();
        _state = _incoming = null;
        _pass = null;
        _notification = null;
        _filterEvent = null;
        _reloadRequested = false;
        _filterProblem = _character = null;
        _enteredArea = null;
        _stableAfter = (_context?.Game.Lifecycle.FrameCount ?? 0) + 2;
        _nextRefresh = _nextSnapshotRequest = 0;
    }

    // This event can fire while the host is still constructing the HUD, including during a synchronous Reload.
    // Touch neither world nor UI here. The next stable frame consumes the result.
    void OnFilterLoaded(ItemFilterReloadedEventArgs args) => _filterEvent = args;

    void RegisterTools()
    {
        if (_context is not { } context) return;
        bool zh = IsZh();
        if (_tools.Length > 0 && _toolsZh == zh) return;
        foreach (IDisposable reg in _keyRegs) reg.Dispose();
        _keyRegs.Clear();
        _toolsZh = zh;
        _tools =
        [
            new("Magnet", L("Loot magnet", "战利品吸附"), MagnetKeybindId, 'M', TriggerLootMagnet),
            new("Pickup", L("Pick up loot", "拾取战利品"), AoePickupKeybindId, 'G', TriggerAoePickup),
            new("Merge", L("Merge stacks", "合并堆叠"), LootMergeKeybindId, 'R', TriggerLootMerge),
            new("Filter", L("Reload filter", "重新载入过滤器"), FilterReloadKeybindId, 'F', TriggerFilterReload),
            new("Settings", L("Loot Tools", "战利品工具"), TogglePanelKeybindId, 'K', TogglePanel),
        ];
        foreach (Tool tool in _tools)
            _keyRegs.Add(context.Game.Input.Keybinds.Register(tool.Binding, tool.Caption,
                KeyChord.FromKey(tool.Key, KeyModifiers.Alt), tool.Run, allowWhenTextInputFocused: false, suppressGameInput: true));
    }

    void OnFrame(float _)
    {
        if (_context is not { } ctx) return;
        var game = ctx.Game;
        RegisterTools();
        if (!game.Screens.IsInGame || game.Lifecycle.FrameCount < _stableAfter) return;
        if (game.Screens.GetPanelControl(GamePanel.Hud) is not { NativeHandle: not 0 } hud) return;
        if (_hudHandle != hud.NativeHandle)
        {
            _hudHandle = hud.NativeHandle;
            _stableAfter = game.Lifecycle.FrameCount + 1;
            return;
        }

        long now = Environment.TickCount64;
        EnsureRail(game);
        if (_incoming is { } incoming)
        {
            _incoming = null;
            if (MatchesArea(game, incoming))
            {
                if (_character is not null && incoming.CharacterName != _character) ResetArea();
                _character = incoming.CharacterName;
                _state = incoming;
                _nextRefresh = 0;
                SyncPanel();
            }
        }

        if (_state is null && ctx.Net.IsHandshakeComplete && now >= _nextSnapshotRequest)
        {
            _nextSnapshotRequest = now + 3000;
            ctx.Net.Send(new LootToolsStateRequest());
        }
        if (_filterEvent is { } result)
        {
            _filterEvent = null;
            _filterProblem = result.Succeeded ? null : L("Filter load failed", "过滤器载入失败");
            if (_reloadRequested)
                Show(L("Item Filter", "物品过滤器"), result.Succeeded ? L($"Loaded {FormatFilter(result.State)}.", $"已载入 {FormatFilter(result.State)}。") : L("Filter reload failed.", "过滤器重新载入失败。"),
                    result.Succeeded ? ToastSeverity.Success : ToastSeverity.Error);
            _reloadRequested = false;
        }
        if (_reloadRequested && now >= _reloadDeadline)
        {
            _reloadRequested = false;
            Show(L("Item Filter", "物品过滤器"), L("No reload confirmation received.", "未收到重新载入确认。"), ToastSeverity.Warning);
        }
        if (_notification is { } notice)
        {
            _notification = null;
            Show(notice.Title, notice.Message, notice.Severity switch
            {
                "Success" => ToastSeverity.Success,
                "Warning" => ToastSeverity.Warning,
                "Error" => ToastSeverity.Error,
                _ => ToastSeverity.Info,
            });
        }
        if (_pass is { } pass)
        {
            _pass = null;
            if (_state is { Preferences.ScopeMergeToFilter: true } state &&
                (!pass.Automatic || state.Preferences.AutoMergeEnabled))
                Merge(pass);
        }

        if (now >= _nextRefresh)
        {
            _nextRefresh = now + 1000;
            if (_menu is not null && _menu.Label != Caption(_tools[4])) _menu.Label = Caption(_tools[4]);
            if (_character is not null && game.Lifecycle.CurrentArea is not null
                && game.Player.GetIdentity()?.CharacterName is { Length: > 0 } name && name != _character)
            {
                ResetArea();
                return;
            }
            if (_panel is { IsOpen: true }) RefreshHeader(game);
        }
        if (_panel is { IsOpen: true }) UpdateButtonArt(game);
    }

    static bool MatchesArea(IGameServices game, LootToolsState state) =>
        string.IsNullOrEmpty(game.Lifecycle.CurrentAreaId)
        || string.Equals(game.Lifecycle.CurrentAreaId, state.AreaId, StringComparison.OrdinalIgnoreCase);

    bool Ready => _context is { } ctx && _hudHandle != 0 && ctx.Game.Screens.IsInGame
        && ctx.Game.Lifecycle.FrameCount >= _stableAfter && !ctx.Game.Screens.IsPanelOpen(GamePanel.EscapeMenu)
        && ctx.Game.Screens.GetPanelControl(GamePanel.Hud)?.NativeHandle == _hudHandle;

    string? BlockReason(IGameServices game, bool needsFilter)
    {
        if (_state is null) return L("Waiting for the Loot Tools server.", "正在等待战利品工具服务器。");
        if (game.Lifecycle.CurrentArea is not { } area || !MatchesArea(game, _state)) return L("Waiting for area information.", "正在等待区域信息。");
        if (!_state.CombatArea || area.IsTown || area.IsHideout || area.IsGuildHideout) return L("Enter a combat area.", "请进入战斗区域。");
        if (!needsFilter) return null;
        if (_reloadRequested) return L("Reloading item filter.", "正在重新载入物品过滤器。");
        if (_filterProblem is not null) return _filterProblem;
        return game.ItemFilter.GetState().IsLoaded ? null : L("Load an item filter first.", "请先载入物品过滤器。");
    }

    static string FormatFilter(ItemFilterState filter) =>
        !filter.IsLoaded ? L("No active filter", "无生效过滤器") : !string.IsNullOrWhiteSpace(filter.FilterName) ? filter.FilterName :
        !string.IsNullOrWhiteSpace(filter.FilterPath) ? Path.GetFileName(filter.FilterPath) : L("Default", "默认");

    static uint[]? VisibleIds(IGameServices game, int radius, bool magnet = false)
    {
        // The server checks allocations, progression and compatibility before counting a batch.
        // Do not truncate these hints to the batch limit, or ineligible items could hide valid ones.
        if (game.World.GetLocalPlayer() is not { } player) return null;
        var items = game.World.GetWorldItems(filterVisibleOnly: true, maxDistance: radius * WorldUnitsPerGridCell);
        return [.. items.Where(e => e.EntityId != 0 && e.IsWorldItem && !e.IsClientOnly && e.IsFilterVisible)
            .Where(e => !magnet || e.Position.Distance2DTo(player.Position) > MagnetDeadZone * WorldUnitsPerGridCell)
            .Select(e => e.EntityId).Distinct()];
    }

    uint[]? Query(int radius, bool magnet = false, bool automatic = false)
    {
        if (!Ready || _context is not { } ctx) return null;
        if (BlockReason(ctx.Game, needsFilter: true) is { } reason)
        {
            if (!automatic) Show(L("Loot Tools", "战利品工具"), reason, ToastSeverity.Warning);
            return null;
        }
        var ids = VisibleIds(ctx.Game, radius, magnet);
        if (ids is null)
        {
            if (!automatic) Show(L("Loot Tools", "战利品工具"), L("Waiting for your character.", "正在等待你的角色。"));
            return null;
        }
        if (ids.Length > MaxCandidateIds)
        {
            if (!automatic) Show(L("Loot Tools", "战利品工具"), L("Too many items. Reduce the radius.", "物品过多，请缩小半径。"), ToastSeverity.Warning);
            return null;
        }
        if (ids.Length == 0 && !automatic)
        {
            Show(L("Loot Tools", "战利品工具"), L("No filter-visible items in range.", "范围内没有过滤器可见的物品。"));
            return null;
        }
        return ids;
    }

    void TriggerLootMagnet()
    {
        int radius = _state?.Preferences.MagnetRadius ?? DefaultMagnetRadiusCells;
        if (Query(radius, magnet: true) is { } ids) _context!.Net.Send(new LootMagnetRequest(ids, radius));
    }

    void TriggerAoePickup()
    {
        int radius = _state?.Preferences.PickupRadius ?? DefaultPickupRadiusCells;
        if (Query(radius) is { } ids) _context!.Net.Send(new AoePickupRequest(ids, radius));
    }

    void TriggerLootMerge() => Merge(null);

    void Merge(LootToolsFilterPass? pass)
    {
        if (!Ready || _context is not { } ctx) return;
        if (BlockReason(ctx.Game, needsFilter: false) is { } reason)
        {
            if (pass?.Automatic != true) Show(L("Ground Merge", "地面合并"), reason, ToastSeverity.Warning);
            return;
        }
        int radius = pass?.RadiusCells ?? _state!.Preferences.MergeRadius;
        if (pass is null && !_state!.Preferences.ScopeMergeToFilter)
            ctx.Net.Send(new LootMergeRequest([], radius, AllNearby: true));
        else if (Query(radius, automatic: pass?.Automatic == true) is { } ids)
            ctx.Net.Send(new LootMergeRequest(ids, radius, PassId: pass?.PassId ?? 0));
    }

    void TriggerFilterReload()
    {
        if (!Ready || _context is not { } ctx || _reloadRequested) return;
        _reloadRequested = true;
        _reloadDeadline = Environment.TickCount64 + 10000;
        _filterEvent = null;
        if (!ctx.Game.ItemFilter.Reload())
        {
            _reloadRequested = false;
            Show(L("Item Filter", "物品过滤器"), L("Filter reload unavailable.", "无法重新载入过滤器。"), ToastSeverity.Warning);
        }
        else Status(L("Reloading item filter…", "正在重新载入物品过滤器…"));
    }

    void Show(string title, string text, ToastSeverity severity = ToastSeverity.Info)
    {
        Status(text);
        _context?.Game.Toasts.Show(title, text, severity);
    }
}
