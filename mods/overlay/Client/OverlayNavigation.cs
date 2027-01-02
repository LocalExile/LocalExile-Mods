using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

/// <summary>A page, or an entry that only holds the subtabs naming it as their parent.</summary>
internal sealed record PageDef(string Id, string Label, string Group, Need Need = Need.None, string Summary = "",
    string Parent = "");

/// <summary>Which page an id means and which one comes next. Free of drawing and of the client.</summary>
internal static class PageNav
{
    public const string ModPrefix = "mod:";

    public static PageDef? Find(IReadOnlyList<PageDef> pages, string id)
    {
        foreach (PageDef p in pages) if (p.Id == id) return p;
        return null;
    }

    /// <summary>
    /// The page to show for an id from a click, saved settings or the control port. An entry with subtabs ("player")
    /// gives the one used last. Null when there is no such page.
    /// </summary>
    public static string? Resolve(IReadOnlyList<PageDef> pages, string requested,
        IReadOnlyDictionary<string, string> lastChild)
    {
        string id = requested.Trim();
        if (id.StartsWith(ModPrefix, StringComparison.OrdinalIgnoreCase))
            return id.Length > ModPrefix.Length ? ModPrefix + id[ModPrefix.Length..] : null;
        id = id.ToLowerInvariant();
        if (Find(pages, id) is null) return null;
        string? first = null;
        foreach (PageDef p in pages)
        {
            if (p.Parent != id) continue;
            if (lastChild.GetValueOrDefault(id) == p.Id) return p.Id;
            first ??= p.Id;
        }
        return first ?? id;
    }

    /// <summary>The sidebar entry that stands for a page.</summary>
    public static string SidebarId(IReadOnlyList<PageDef> pages, string page) =>
        Find(pages, page) is { Parent.Length: > 0 } p ? p.Parent : page;

    /// <summary>
    /// Next page for Ctrl+PageUp/PageDown: around the subtabs if the page has any beside it, otherwise down the
    /// sidebar.
    /// </summary>
    public static string Cycle(IReadOnlyList<PageDef> pages, IReadOnlyList<string> modTabs, string active, int delta,
        IReadOnlyDictionary<string, string> lastChild)
    {
        string parent = Find(pages, active)?.Parent ?? "";
        var order = new List<string>();
        if (parent.Length > 0)
        {
            foreach (PageDef p in pages) if (p.Parent == parent) order.Add(p.Id);
        }
        else
        {
            foreach (PageDef p in pages) if (p.Parent.Length == 0 && p.Group == "PLAY") order.Add(p.Id);
            order.AddRange(modTabs);
            foreach (PageDef p in pages) if (p.Parent.Length == 0 && p.Group != "PLAY") order.Add(p.Id);
        }
        int at = order.IndexOf(active);
        string next = at < 0 ? order[0] : order[((at + delta) % order.Count + order.Count) % order.Count];
        return Resolve(pages, next, lastChild) ?? next;
    }
}

public sealed partial class OverlayClientMod
{
    static PageDef[] BuildBuiltinPages(bool zh)
    {
        string T(string en, string zhText) => OverlayClientLang.T(zh, en, zhText);
        return
        [
            new("status", T("Status", "状态"), "PLAY",
                Summary: T("Connection, area, performance and what works right now", "连接、区域、性能，以及当前可用的功能")),
            new("player", T("Player", "玩家"), "PLAY",
                Summary: T("Your character: overview, stats, actions, quest flags", "您的角色：概览、属性、动作、任务旗标")),
            new("player.overview", T("Overview", "概览"), "PLAY", Summary: T("Character, position, action and input, "
                + "client beside server", "角色、位置、动作与输入，客户端与服务器对照"), Parent: "player"),
            new("player.stats", T("Stats", "属性"), "PLAY",
                Summary: T("Live client stats, changes highlighted for 3 s", "客户端实时属性，变化高亮 3 秒"), Parent: "player"),
            new("player.actions", T("Actions", "动作"), "PLAY",
                Summary: T("History of your actions with the server's times", "您的动作历史，附服务器时间"), Parent: "player"),
            new("player.quests", T("Quest Flags", "任务旗标"), "PLAY",
                Summary: T("Quest flags the client knows", "客户端已知的任务旗标"), Parent: "player"),
            new("entities", T("Entities", "实体"), "PLAY",
                Summary: T("Filterable live area entity table", "可筛选的区域实时实体表")),
            new("debug", T("Debug", "调试"), "DEBUG",
                Summary: T("Help, console, world and character tools", "帮助、控制台、世界与角色工具")),
            new("help", T("Help", "帮助"), "DEBUG", Need.Gm,
                T("Searchable command catalog with auto-generated forms", "可搜索的命令目录，自动生成表单"), "debug"),
            new("console", T("Console", "控制台"), "DEBUG", Need.Commands,
                T("Server slash commands with history and Tab completion", "服务器斜杠命令（含历史与 Tab 补全）"), "debug"),
            new("world", T("World", "世界"), "DEBUG", Need.Server, T("Live instances, quick travel, waypoints, quest "
                + "flags, Save now", "实时实例、快速传送、传送点、任务旗标、立即保存"), "debug"),
            new("character", T("Character", "角色"), "DEBUG", Need.CharacterEdits,
                T("Level, gold, passive refund points, stat refresh", "等级、金币、天赋重置点、属性刷新"), "debug"),
            new("minimap", T("Minimap", "小地图"), "DEBUG", Need.Server,
                T("Server walkable grid with pan, zoom, right-click teleport", "服务器可行走网格：平移、缩放、右键传送")),
            new("sync", T("Sync", "同步"), "DEBUG", Need.Server,
                T("Client vs server position drift chart", "客户端与服务器位置漂移图表")),
            new("packets", T("Packets", "数据包"), "RESEARCH", Need.Packets,
                T("S->C opcode counters and persistent notes", "S->C opcode 计数与持久备注")),
            new("checklist", T("Capture checklist", "采集检查清单"), "RESEARCH",
                Summary: T("Step tracker, pass-through hotkeys, click-through HUD strip", "步骤跟踪、穿透热键、点击穿透 HUD 条")),
            new("timing", T("Timing", "时序"), "RESEARCH",
                Summary: T("Frame ms, server frame work, and packet rate chart", "帧耗时、服务器帧耗时与数据包速率图表")),
            new("log", T("Log", "日志"), "FOOTER",
                Summary: T("Unified native and managed host log ring", "统一的原生与托管宿主日志环")),
            new("settings", T("Settings", "设置"), "FOOTER",
                Summary: T("UI scale, opaque background, hotkeys, and paths", "界面缩放、不透明背景、热键与路径")),
        ];
    }

    sealed class NavGroup(string id, bool open)
    {
        public readonly string Id = id;
        public bool Open = open;
    }

    readonly NavGroup[] _navGroups = [new("PLAY", true), new("MODS", true), new("DEBUG", true), new("RESEARCH", false)];
    readonly Dictionary<string, string> _lastChild = [];
    string _activePage = "status";
    string _navFilter = "";

    static string GroupLabel(string group) => group switch
    {
        "PLAY" => OverlayClientLang.T("PLAY", "游戏"),
        "MODS" => OverlayClientLang.T("MODS", "模组"),
        "DEBUG" => OverlayClientLang.T("DEBUG", "调试"),
        "RESEARCH" => OverlayClientLang.T("RESEARCH", "研究"),
        "FOOTER" => OverlayClientLang.T("FOOTER", "底栏"),
        _ => group,
    };

    /// <summary>
    /// Every way to a page ends here. Pages that need something missing still open, and say what it is.
    /// </summary>
    bool OpenPage(string requested)
    {
        if (PageNav.Resolve(BuiltinPages, requested, _lastChild) is not { } id) return false;
        if (id == _activePage) return true;
        _activePage = id;
        PageDef? page = PageNav.Find(BuiltinPages, id);
        if (page is { Parent.Length: > 0 }) _lastChild[page.Parent] = id;
        foreach (NavGroup g in _navGroups)
            if (g.Id == (page?.Group ?? "MODS")) g.Open = true;
        SaveClientSettings();
        return true;
    }

    /// <summary>Whether a page can show its content now. A mod tab only needs to be loaded.</summary>
    Access CheckPage(string id)
    {
        if (!id.StartsWith(PageNav.ModPrefix, StringComparison.Ordinal))
            return PageNav.Find(BuiltinPages, id) is { } page ? Check(page.Need)
                : new(false, OverlayClientLang.T("There is no such page.", "没有此页面。"));
        return FindModTab(id) is not null ? Access.Yes
            : new(false, OverlayClientLang.T("The mod that owns this tab is not loaded.", "拥有此标签页的模组未加载。"));
    }

    OverlayRegisteredTab? FindModTab(string page)
    {
        if (_ctx is not { } ctx) return null;
        ReadOnlySpan<char> id = page.AsSpan(PageNav.ModPrefix.Length);
        foreach (OverlayRegisteredTab t in ctx.Game.Overlay.RegisteredTabs)
            if (id.Equals(t.Descriptor.Id, StringComparison.OrdinalIgnoreCase)) return t;
        return null;
    }

    void CyclePage(int delta)
    {
        var tabs = new List<string>();
        if (_ctx is { } ctx)
            foreach (OverlayRegisteredTab t in ctx.Game.Overlay.RegisteredTabs)
                tabs.Add(PageNav.ModPrefix + t.Descriptor.Id);
        OpenPage(PageNav.Cycle(BuiltinPages, tabs, _activePage, delta, _lastChild));
    }

    void DrawSidebar(IOverlayDraw ui, IClientContext ctx)
    {
        // A page with a filter of its own takes the focus back when it is drawn after this.
        if (_focusPageFilterNext) ui.SetKeyboardFocusHere();
        ui.SetNextItemWidth(-1f);
        ui.InputText("##nav_filter", ref _navFilter, hint: OverlayClientLang.T("Filter pages...", "筛选页面…"),
            maxLength: 64);
        string filter = _navFilter.Trim();
        bool filtering = filter.Length > 0;
        ui.Spacing();

        float scale = Math.Max(0.75f, ui.Scale);
        ui.BeginChild("##nav_scroll", 0f, -58f * scale, OverlayChildFlags.None);
        string current = PageNav.SidebarId(BuiltinPages, _activePage);
        foreach (NavGroup group in _navGroups)
        {
            if (group.Id == "MODS") DrawModGroup(ui, ctx, group, filter, filtering);
            else DrawNavGroup(ui, group, current, filter, filtering);
        }
        ui.EndChild();

        ui.Separator();
        foreach (PageDef p in BuiltinPages)
            if (p.Group == "FOOTER") NavEntry(ui, p.Id, p.Label, p.Summary, current);
    }

    void DrawNavGroup(IOverlayDraw ui, NavGroup group, string current, string filter, bool filtering)
    {
        if (filtering && !AnyMatch(group.Id, filter)) return;
        if (!GroupHeader(ui, group, GroupLabel(group.Id), filtering)) return;
        ui.Indent(NavIndent * ui.Scale);
        foreach (PageDef p in BuiltinPages)
        {
            if (p.Group != group.Id) continue;
            // While filtering, subtabs are listed on their own, or "actions" would find only "Player".
            if (filtering ? !Matches(p, filter) || HasChildren(p.Id) && AnyChildMatches(p.Id, filter)
                : p.Parent.Length > 0) continue;
            NavEntry(ui, p.Id,
                p.Parent.Length > 0 ? $"{PageNav.Find(BuiltinPages, p.Parent)!.Label} / {p.Label}" : p.Label, p.Summary,
                filtering ? _activePage : current);
        }
        ui.Unindent(NavIndent * ui.Scale);
    }

    void DrawModGroup(IOverlayDraw ui, IClientContext ctx, NavGroup group, string filter, bool filtering)
    {
        IReadOnlyList<OverlayRegisteredTab> tabs = ctx.Game.Overlay.RegisteredTabs;
        bool Shown(OverlayRegisteredTab t) =>
            !filtering || t.Descriptor.Label.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || (t.Descriptor.OwnerModId?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false);
        if (!tabs.Any(Shown)) return;
        if (!GroupHeader(ui, group, $"{GroupLabel("MODS")} ({tabs.Count})", filtering)) return;
        ui.Indent(NavIndent * ui.Scale);
        foreach (OverlayRegisteredTab t in tabs)
            if (Shown(t)) NavEntry(ui, PageNav.ModPrefix + t.Descriptor.Id, t.Descriptor.Label,
                t.Descriptor.Summary ?? t.Descriptor.OwnerModId ?? "", _activePage);
        ui.Unindent(NavIndent * ui.Scale);
    }

    const float NavIndent = 14f;

    /// <summary>Not a tree node: LECE forgets which of those are open every time the overlay is hidden.</summary>
    bool GroupHeader(IOverlayDraw ui, NavGroup group, string label, bool filtering)
    {
        bool open = filtering || group.Open;
        ui.PushStyleColor(OverlayStyleColor.Text, OverlayColors.Muted);
        ui.PushStyleColor(OverlayStyleColor.Button, 0x00000000u);
        bool toggled = ui.ArrowButton($"##arrow_{group.Id}", open ? OverlayDir.Down : OverlayDir.Right);
        ui.SameLine(0f, 2f * ui.Scale);
        toggled |= ui.Selectable($"{label}###grp_{group.Id}");
        ui.PopStyleColor(2);
        if (toggled && !filtering)
        {
            group.Open = !group.Open;
            SaveClientSettings();
        }
        return open;
    }

    void NavEntry(IOverlayDraw ui, string id, string label, string summary, string current)
    {
        Access access = NavAccess(id);
        if (!access.Ok) ui.PushStyleColor(OverlayStyleColor.Text, OverlayUi.Faint);
        if (ui.Selectable($"{label}##nav_{id}", current == id)) OpenPage(id);
        if (!access.Ok) ui.PopStyleColor();
        if (ui.IsItemHovered()) OverlayUi.Tip(ui, summary, access.Reason);
    }

    /// <summary>An entry with subtabs is usable when any of them is.</summary>
    Access NavAccess(string id)
    {
        Access first = CheckPage(id);
        bool any = false;
        foreach (PageDef p in BuiltinPages)
        {
            if (p.Parent != id) continue;
            Access child = Check(p.Need);
            if (child.Ok) return child;
            if (!any) (first, any) = (child, true);
        }
        return first;
    }

    static bool Matches(PageDef p, string filter) =>
        p.Id.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || p.Label.Contains(filter, StringComparison.OrdinalIgnoreCase)
        || p.Summary.Contains(filter, StringComparison.OrdinalIgnoreCase);

    static bool AnyMatch(string group, string filter)
    {
        foreach (PageDef p in BuiltinPages) if (p.Group == group && Matches(p, filter)) return true;
        return false;
    }

    static bool HasChildren(string id)
    {
        foreach (PageDef p in BuiltinPages) if (p.Parent == id) return true;
        return false;
    }

    static bool AnyChildMatches(string id, string filter)
    {
        foreach (PageDef p in BuiltinPages) if (p.Parent == id && Matches(p, filter)) return true;
        return false;
    }

    /// <summary>The subtabs beside the open page, if it has any.</summary>
    void DrawSubtabs(IOverlayDraw ui)
    {
        string parent = PageNav.Find(BuiltinPages, _activePage)?.Parent ?? "";
        if (parent.Length == 0) return;
        bool first = true;
        foreach (PageDef p in BuiltinPages)
        {
            if (p.Parent != parent) continue;
            if (!first) ui.SameLine();
            first = false;
            Access access = Check(p.Need);
            if (OverlayUi.TabButton(ui, $"{p.Label}###sub_{p.Id}", p.Id == _activePage, muted: !access.Ok))
                OpenPage(p.Id);
            if (ui.IsItemHovered()) OverlayUi.Tip(ui, p.Summary, access.Reason);
        }
        ui.Separator();
        ui.Spacing();
    }

    void DrawActivePage(IOverlayDraw ui, IClientContext ctx, OverlayState st, bool cjkPushed)
    {
        DrawSubtabs(ui);
        Access access = CheckPage(_activePage);
        if (!access.Ok)
        {
            DrawUnavailable(ui, access);
            return;
        }
        if (_activePage.StartsWith(PageNav.ModPrefix, StringComparison.Ordinal))
        {
            DrawModTab(ui, FindModTab(_activePage)!, cjkPushed);
            return;
        }
        switch (_activePage)
        {
            case "player.overview": DrawOverviewPage(ui, ctx, st); break;
            case "player.stats": DrawStatsPage(ui, ctx); break;
            case "player.actions": DrawActionsPage(ui, ctx); break;
            case "player.quests": DrawQuestsPage(ui, ctx); break;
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

    void DrawUnavailable(IOverlayDraw ui, Access access)
    {
        string label = PageNav.Find(BuiltinPages, _activePage)?.Label ?? _activePage[PageNav.ModPrefix.Length..];
        ui.SeparatorText(label);
        ui.TextColored(OverlayColors.Warn,
            OverlayClientLang.IsZh() ? $"{label}暂不可用" : $"{label} is not available right now");
        ui.TextWrapped(access.Reason);
        ui.Spacing();
        if (_link.State is LinkState.Waiting or LinkState.NotResponding or LinkState.NoServerHalf
            && ui.Button(OverlayClientLang.T("Reconnect###unavail_reconnect", "重新连接###unavail_reconnect")))
            ReconnectBridge();
        if (_link.State is LinkState.Waiting or LinkState.NotResponding or LinkState.NoServerHalf) ui.SameLine();
        if (ui.Button(OverlayClientLang.T("Open Status###unavail_status", "打开状态页###unavail_status")))
            OpenPage("status");
    }

    void DrawModTab(IOverlayDraw ui, OverlayRegisteredTab tab, bool cjkPushed)
    {
        ui.SeparatorText($"{tab.Descriptor.Label}  ({tab.Descriptor.OwnerModId ?? "mod"})");
        if (!string.IsNullOrEmpty(tab.Descriptor.Summary))
            ui.TextDisabled(tab.Descriptor.Summary);
        ui.Spacing();
        // Third-party mod tabs draw with their own fonts; keep our CJK push off their ImGui frame.
        Exception? drawError = null;
        if (cjkPushed) ui.PopFont();
        try
        {
            tab.OnDraw(ui);
        }
        catch (Exception ex)
        {
            drawError = ex;
        }
        finally
        {
            if (cjkPushed) ui.PushFont(_cjkFont, _cjkFontScale);
        }
        if (drawError is not null)
            ui.TextColored(OverlayColors.Bad, OverlayClientLang.IsZh()
                ? $"模组标签页“{tab.Descriptor.Id}”渲染失败：{drawError.GetType().Name}：{drawError.Message}"
                : $"Mod tab '{tab.Descriptor.Id}' failed: {drawError.GetType().Name}: {drawError.Message}");
    }

    void DrawCommandPalette(IOverlayDraw ui, IClientContext ctx, OverlayState st)
    {
        bool openNow = _openPaletteNow.Take(st.RenderedFrames);
        if (!_showPalette && !openNow) return;
        bool zh = OverlayClientLang.IsZh();

        ui.SetNextWindowBgAlpha(1.0f);
        ui.SetNextWindowSize(560f * ui.Scale, 420f * ui.Scale, OverlayCond.Always);
        bool closed = ui.BeginPopupModal(OverlayClientLang.T("Quick Palette (Ctrl+P)###lece_palette",
            "命令面板（Ctrl+P）###lece_palette"), openNow, OverlayWindowFlags.NoResize);
        if (closed) _showPalette = false;

        if (openNow) ui.SetKeyboardFocusHere();
        ui.SetNextItemWidth(-1f);
        var res = ui.InputText("##pal_in", ref _paletteFilter,
            hint: OverlayClientLang.T("Jump to page or run /command...", "跳转到页面或运行 /命令…"), maxLength: 128,
            flags: OverlayInputTextFlags.EnterReturnsTrue, forceSetBuffer: openNow);
        string q = _paletteFilter.Trim();
        void Close()
        {
            _showPalette = false;
            ui.CloseCurrentPopup();
        }

        if (res.Submitted && q.StartsWith('/'))
        {
            SendCommand(q);
            Close();
        }

        ui.Separator();
        ui.BeginChild("##pal_list", 0f, -(30f * ui.Scale), OverlayChildFlags.None);
        bool entered = res.Submitted && q.Length > 0 && !q.StartsWith('/');
        void PageEntry(string id, string text, Access access)
        {
            if (!access.Ok) ui.PushStyleColor(OverlayStyleColor.Text, OverlayUi.Faint);
            bool picked = ui.Selectable($"{text}##pal_{id}");
            if (!access.Ok) ui.PopStyleColor();
            if (!access.Ok && ui.IsItemHovered()) OverlayUi.Tip(ui, "", access.Reason);
            // Enter takes the first match.
            if (!picked && !entered) return;
            entered = false;
            OpenPage(id);
            Close();
        }
        foreach (PageDef p in BuiltinPages)
        {
            if (HasChildren(p.Id) || q.Length > 0 && !Matches(p, q)) continue;
            string label = p.Parent.Length > 0 ? $"{PageNav.Find(BuiltinPages, p.Parent)!.Label} / {p.Label}" : p.Label;
            PageEntry(p.Id, $"{label}  -  {p.Summary}", Check(p.Need));
        }
        foreach (OverlayRegisteredTab t in ctx.Game.Overlay.RegisteredTabs)
        {
            if (q.Length > 0 && !t.Descriptor.Label.Contains(q, StringComparison.OrdinalIgnoreCase)) continue;
            PageEntry(PageNav.ModPrefix + t.Descriptor.Id, $"{GroupLabel("MODS")} / {t.Descriptor.Label}", Access.Yes);
        }
        if (q.Length > 0)
        {
            string cmdQ = q.TrimStart('/');
            Access commands = Check(Need.Commands);
            int shown = 0;
            for (int i = 0; i < _commands.Count && shown < 20; i++)
            {
                OverlayCmdEntry c = _commands[i];
                if (!c.Name.Contains(cmdQ, StringComparison.OrdinalIgnoreCase)) continue;
                shown++;
                if (!commands.Ok)
                {
                    ui.TextDisabled(zh ? $"命令 /{c.Name}  -  {commands.Reason}"
                        : $"Command /{c.Name}  -  {commands.Reason}");
                    continue;
                }
                if (ui.Selectable(zh ? $"命令 /{c.Name}##pal_c_{i}" : $"Command /{c.Name}##pal_c_{i}"))
                {
                    _consoleInput = "/" + c.Name + " ";
                    _consoleForceSet.Arm();
                    _consoleRefocus.Arm();
                    OpenPage("console");
                    Close();
                }
            }
        }
        ui.EndChild();

        if (ui.Button(OverlayClientLang.T("Close (Esc)", "关闭（Esc）"))) Close();
        ui.EndPopup();
    }
}
