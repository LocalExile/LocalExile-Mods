using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

public sealed partial class OverlayClientMod
{
    enum FeatureState : byte { Ready, Limited, Off }
    readonly record struct FeatureRow(string Name, FeatureState State, string Note);

    const string OwnId = OverlayProtocol.ModId;
    readonly InfoRows _connectionRows = new(), _sessionRows = new(), _versionRows = new(), _performanceRows = new();
    readonly List<FeatureRow> _features = [];
    readonly List<(string Text, uint Color)> _eventLines = [];
    IReadOnlyList<string> _modSummaries = [];
    (string Text, string Hint, uint Color) _headline = ("", "", OverlayColors.Text);
    long _statusBuiltMs, _modsReadMs;
    bool _statusZh;

    static string T(string en, string zh) => OverlayClientLang.T(en, zh);
    static string Unknown => T("not reported", "未报告");

    void DrawStatusPage(IOverlayDraw ui, IClientContext ctx, OverlayState st)
    {
        long now = Environment.TickCount64;
        bool zh = OverlayClientLang.IsZh();
        if (now - _statusBuiltMs >= 250 || _statusZh != zh)
        {
            _statusBuiltMs = now;
            _statusZh = zh;
            BuildStatus(ctx, st, now);
        }

        ui.TextColored(_headline.Color, _headline.Text);
        if (_headline.Hint.Length > 0) ui.TextWrapped(_headline.Hint, OverlayColors.Muted);
        ui.Spacing();
        DrawStatusActions(ui, ctx);

        float width = ui.GetContentRegionAvail().X;
        ui.SeparatorText(T("Connection", "连接"));
        _connectionRows.Draw(ui, "st_conn", width);
        ui.SeparatorText(T("Area and character", "区域与角色"));
        _sessionRows.Draw(ui, "st_sess", width);
        ui.SeparatorText(T("Performance", "性能"));
        _performanceRows.Draw(ui, "st_perf", width);
        ui.SeparatorText(T("Versions", "版本"));
        _versionRows.Draw(ui, "st_ver", width);
        DrawFeatures(ui);

        ui.SeparatorText(T("Recent connection events", "最近的连接事件"));
        if (_eventLines.Count == 0) ui.TextDisabled(T("None yet.", "暂无。"));
        foreach (var (text, color) in _eventLines) ui.TextColored(color, text);

        IReadOnlyList<OverlayRegisteredTab> tabs = ctx.Game.Overlay.RegisteredTabs;
        ui.SeparatorText(zh ? $"客户端模组（{_modSummaries.Count}），标签页（{tabs.Count}）"
            : $"Client mods ({_modSummaries.Count}), tabs ({tabs.Count})");
        if (_modSummaries.Count == 0) ui.TextDisabled(T("LECE reported no client mods.", "LECE 未报告任何客户端模组。"));
        foreach (string m in _modSummaries) ui.BulletText(m);
        if (tabs.Count == 0)
            ui.TextDisabled(T("Other LECE mods can add their own page here with context.Game.Overlay.RegisterTab(...).",
                "其他 LECE 模组可用 context.Game.Overlay.RegisterTab(...) 在此添加页面。"));
    }

    void DrawStatusActions(IOverlayDraw ui, IClientContext ctx)
    {
        Access inGame = _link.State == LinkState.NotInGame ? Check(Need.Server) : Access.Yes;
        var row = new FlowRow(ui);
        string label;
        row.Next(label = T("Reconnect to server###st_reconnect", "重新连接服务器###st_reconnect"), FlowRow.Button);
        if (OverlayUi.Button(ui, label, inGame,
            T("Asks the server overlay for a new handshake: permissions, command list, area data. Nothing is reloaded.",
                "向服务器覆盖层请求新的握手：权限、命令列表、区域数据。不会重新加载任何内容。")))
            ReconnectBridge();
        row.Next(label = T("Snapshot (Home)###st_snap", "快照（Home）###st_snap"), FlowRow.Button);
        if (OverlayUi.Button(ui, label, Access.Yes,
            T("Saves a screenshot, state.txt and log.txt.", "保存截图、state.txt 和 log.txt。")))
            TriggerSnapshot();
        row.Next(label = T("Save server progress###st_save", "保存服务器进度###st_save"), FlowRow.Button);
        if (OverlayUi.Button(ui, label, Check(Need.Gm),
            T("Asks the server to save your character now.", "请求服务器立即保存您的角色。")))
            SendWorldAction("save_now");
        row.Next(label = T("Reload overlay window###st_reload", "重新加载覆盖层窗口###st_reload"), FlowRow.Button);
        if (OverlayUi.Button(ui, label, Access.Yes,
            T("Reloads this mod in the client. The action history is lost. LECE itself only reloads with the game.",
                "在客户端重新加载此模组。动作历史会丢失。LECE 本身只能随游戏重启。")))
            ReloadClientHalf(ctx);
        row.Next(label = T("Reload server overlay###st_reload_srv", "重新加载服务器覆盖层###st_reload_srv"), FlowRow.Button);
        Access server = Check(Need.Server);
        if (OverlayUi.Button(ui, label, server.Ok ? CheckCommand("mod_reload") : server,
            T("Runs /mod_reload overlay on the server. Other server mods are not touched.",
                "在服务器上运行 /mod_reload overlay。不影响其他服务器模组。")))
            SendCommand("/mod_reload " + OwnId);
        row.Next(label = T("Hide (Insert)###st_hide", "隐藏（Insert）###st_hide"), FlowRow.Button);
        if (ui.Button(label)) ctx.Game.Overlay.IsVisible = false;
    }

    static void ReloadClientHalf(IClientContext ctx)
    {
        ctx.Logger.Info("Overlay reload requested from the Status page.");
        // Unloading releases the window and font that are being drawn right now, so it waits for the next frame.
        ctx.Scheduler.NextFrame(async () =>
        {
            try
            {
                if (!await ctx.Mods.ReloadModAsync(OwnId)) ctx.Logger.Warn("LECE did not reload the overlay.");
            }
            catch (Exception e) { ctx.Logger.Error($"Overlay reload failed: {e.Message}"); }
        });
    }

    void DrawFeatures(IOverlayDraw ui)
    {
        float s = ui.Scale;
        ui.SeparatorText(T("What works now", "当前可用功能"));
        ui.BeginTable("st_features", 3,
            OverlayTableFlags.BordersInnerH | OverlayTableFlags.SizingStretchProp | OverlayTableFlags.NoSavedSettings);
        ui.TableSetupColumn("##f_name", OverlayTableColumnFlags.WidthFixed, 200f * s);
        ui.TableSetupColumn("##f_state", OverlayTableColumnFlags.WidthFixed, 90f * s);
        ui.TableSetupColumn("##f_note", OverlayTableColumnFlags.WidthStretch, 1f);
        foreach (FeatureRow f in _features)
        {
            ui.TableNextRow();
            ui.TableNextColumn(); ui.Text(f.Name);
            ui.TableNextColumn();
            (string label, uint color) = f.State switch
            {
                FeatureState.Ready => (T("Ready", "可用"), OverlayColors.Ok),
                FeatureState.Limited => (T("Limited", "受限"), OverlayColors.Warn),
                _ => (T("Off", "不可用"), OverlayColors.Muted),
            };
            ui.TextColored(color, label);
            ui.TableNextColumn(); ui.TextWrapped(f.Note, OverlayColors.Muted);
        }
        ui.EndTable();
    }

    void BuildStatus(IClientContext ctx, OverlayState st, long now)
    {
        bool zh = OverlayClientLang.IsZh();
        OverlayHelloAck? hello = _hello;
        OverlaySyncTick? sync = _lastSync;
        OverlaySyncDetails? details = sync?.Details;
        AreaInfo? area = ctx.Game.Lifecycle.CurrentArea;
        long age = sync is null ? -1 : now - _lastSyncAtMs;
        bool fresh = age >= 0 && age < SyncStaleMs;
        uint ageColor = fresh ? OverlayColors.Text : OverlayColors.Warn;

        _headline = _link.State switch
        {
            LinkState.NotInGame => (T("Not in an area", "未进入区域"), T("Client pages work. Server data starts when you "
                + "enter an area.", "客户端页面可用。进入区域后开始接收服务器数据。"), OverlayColors.Muted),
            LinkState.Waiting => (T("Waiting for the server overlay", "正在等待服务器覆盖层"), "", OverlayColors.Warn),
            LinkState.NotResponding => (T("The server overlay stopped answering", "服务器覆盖层已停止响应"),
                T("Server values below are the last ones received. Commands are held back. Try Reconnect.",
                    "下方服务器数值为最后收到的值。命令已暂停发送。请尝试重新连接。"), OverlayColors.Bad),
            LinkState.NoServerHalf => (T("This server has no overlay mod", "此服务器没有覆盖层模组"),
                T("Everything the client knows still works. Commands are sent as chat.", "客户端已知的内容仍可使用。命令会作为聊天发送。"),
                    OverlayColors.Warn),
            _ when hello is { AccountAllowed: false } => (T("Connected without permissions", "已连接，但没有权限"),
                T("Your account is not in the server's overlay allowlist (allowedAccounts).",
                    "您的账号不在服务器覆盖层的允许列表中（allowedAccounts）。"), OverlayColors.Warn),
            _ => (T("Connected", "已连接"), "", OverlayColors.Ok),
        };

        InfoRows c = _connectionRows;
        c.Clear();
        c.Add(T("Server data", "服务器数据"), age < 0 ? T("none in this area yet", "此区域尚未收到")
            : fresh ? (zh ? $"实时（{age} 毫秒前）" : $"live ({age} ms ago)")
                : (zh ? $"已过期（{age / 1000} 秒前）" : $"stale ({age / 1000} s ago)"), ageColor);
        c.Add(T("Reply time", "响应时间"), _syncReplyMs < 0 ? Unknown : $"{_syncReplyMs:0} ms", ageColor,
            T("From asking the server overlay to its answer. Both wait for the next frame, so this is longer than the "
                + "network ping.", "从询问服务器覆盖层到收到回答的时间。双方都要等待下一帧，因此比网络延迟更长。"));
        c.Add(T("Network mode", "网络模式"), sync?.ObservedMode switch
        {
            "lockstep" => "Lockstep",
            "predictive" => "Predictive",
            "unconfirmed" => T("not known yet, move or use a skill", "尚未确定，请移动或使用技能"),
            { Length: > 0 } other => other,
            _ => Unknown,
        }, null, T("What the server sees on this connection, not the game's option.", "服务器在此连接上观察到的模式，而非游戏选项。"));
        c.Add(T("Account", "账号"),
            hello is null ? Unknown : hello.AccountName.Length == 0 ? T("no account name", "无账号名") : hello.AccountName);
        bool silent = _link.State == LinkState.NotResponding;
        c.Add(T("Permissions", "权限"), silent ? T("none until the server answers", "服务器响应前没有权限") : Permissions(hello),
            silent || hello is { AccountAllowed: false } ? OverlayColors.Warn : null,
            T("Set in the server's overlay settings. The server checks every request itself.",
                "由服务器覆盖层设置决定。服务器会自行检查每个请求。"));
        c.Add(T("Control port", "控制端口"),
            ctx.Game.Overlay.ControlPort > 0 ? $"127.0.0.1:{ctx.Game.Overlay.ControlPort}" : T("off", "关闭"));

        InfoRows s = _sessionRows;
        s.Clear();
        PlayerIdentityInfo? me = ctx.Game.Player.GetIdentity();
        s.Add(T("Character", "角色"), me is null ? sync?.CharacterName ?? Unknown
            : zh ? $"{me.CharacterName}，等级 {me.Level} {ClassText(me)}"
                : $"{me.CharacterName}, level {me.Level} {ClassText(me)}");
        s.Add(T("League", "联盟"), sync?.League ?? Unknown);
        string? areaId = area?.AreaId ?? sync?.AreaId ?? ctx.Game.Lifecycle.CurrentAreaId;
        s.Add(T("Area", "区域"),
            areaId is not { Length: > 0 } ? T("none", "无") : $"{area?.AreaName ?? sync?.AreaName} [{areaId}]");
        s.Add(T("Area level", "区域等级"), area is null ? Unknown : area.EffectiveLevel.ToString(Inv));
        s.Add(T("Seed / hash", "种子 / 哈希"), area is { } a ? $"{a.AreaSeed} / 0x{a.Hash16:x4}" : sync is null
            ? Unknown : $"{sync.AreaSeed} / 0x{sync.AreaHash:x4}",
            sync is not null && area is not null && fresh
                && (sync.AreaSeed != area.AreaSeed || sync.AreaHash != area.Hash16) ? OverlayColors.Bad : null,
            T("Read from the client. Red when the server's differ.", "读取自客户端。与服务器不同时显示为红色。"));
        s.Add(T("Layout", "布局"), sync is null ? Unknown : $"{sync.GridW} x {sync.GridH}, "
            + (sync.ServerGenerated ? T("generated by the server", "由服务器生成") : T("from a stored layout", "来自已存布局")));
        s.Add(T("Server instance", "服务器实例"), details is null ? Unknown : details.Instance.ToString(Inv));
        s.Add(T("On this server", "此服务器"), sync is null ? Unknown
            : zh ? $"{sync.OnlinePlayerCount} 名玩家，{sync.LiveInstanceCount} 个区域"
            : $"{sync.OnlinePlayerCount} player(s), {sync.LiveInstanceCount} area(s)");

        InfoRows p = _performanceRows;
        p.Clear();
        p.Add(T("Client frames", "客户端帧率"), $"{st.Fps:0} FPS, {(st.Fps > 0 ? 1000f / st.Fps : 0):0.0} ms");
        // Before 1.2.0 the server sent a constant here, not a measurement.
        p.Add(T("Server frames", "服务器帧"), details is null ? Unknown : zh
            ? $"计划每 {sync!.TickMs:0.0} 毫秒一帧" : $"one due every {sync!.TickMs:0.0} ms", ageColor,
            T("The pace the server aims for. It runs late when its work for a frame takes longer.",
                "服务器计划的节奏。每帧工作耗时更长时会延迟。"));
        p.Add(T("Server frame work", "服务器帧耗时"), details is not { MaxWorkMs: > 0f } ? Unknown
            : zh ? $"平均 {details.WorkMs:0.00} 毫秒，最高 {details.MaxWorkMs:0.00} 毫秒"
            : $"{details.WorkMs:0.00} ms average, {details.MaxWorkMs:0.00} ms highest", ageColor,
            T("Time the server spent on this area's recent frames.", "服务器在此区域最近几帧上花费的时间。"));
        Access packets = Check(Need.Packets);
        p.Add(T("Server packets", "服务器数据包"), !packets.Ok || sync is null ? Unknown : zh
            ? $"每秒 {sync.OutgoingPacketsPerSec:0} 个" : $"{sync.OutgoingPacketsPerSec:0} per second", ageColor,
            packets.Ok ? T("Sent by the server to all clients.", "服务器向所有客户端发送的数量。") : packets.Reason);
        p.Add(T("Lost overlay input", "丢失的覆盖层输入"), st.DroppedEvents.ToString(Inv),
            st.DroppedEvents > 0 ? OverlayColors.Warn : null,
            T("Clicks and keys LECE could not deliver to overlay windows since the game started.",
                "自游戏启动以来 LECE 未能传递给覆盖层窗口的点击与按键。"));
        p.Add(T("Action history", "动作历史"), _capture is not { Running: true } ? T("not recording", "未记录")
            : zh ? $"{_history.Count} / {_history.Capacity} 行" : $"{_history.Count} of {_history.Capacity} rows");

        InfoRows v = _versionRows;
        v.Clear();
        v.Add(T("Game client", "游戏客户端"), $"PoE {ctx.Addresses.BuildVersion}");
        v.Add("LECE", ActionCapture.ExactAvailable(ctx) ? $"SDK {ctx.SdkVersion}" + T(", with action events", "，支持动作事件")
            : $"SDK {ctx.SdkVersion}");
        v.Add(T("Overlay here", "本地覆盖层"), ctx.Manifest.Version);
        v.Add(T("Overlay on server", "服务器覆盖层"),
            hello is null ? Unknown : hello.OverlayVersion ?? T("older than 1.2.0", "早于 1.2.0"));
        v.Add(T("Server", "服务器"), hello?.ServerVersion ?? Unknown);
        v.Add(T("Server build", "服务器构建"),
            hello?.ServerBuild is { Length: > 0 } build ? build.Replace("  |  ", ", ") : Unknown);
        v.Add(T("Renderer", "渲染器"), $"{st.Backend}, {st.DisplayWidth}x{st.DisplayHeight}, "
            + (zh ? $"缩放 {st.EffectiveScale:0.00}" : $"scale {st.EffectiveScale:0.00}"));

        BuildFeatures(ctx);
        _eventLines.Clear();
        foreach (LinkEvent e in _linkEvents.Take(12))
            _eventLines.Add(($"{e.Utc.ToLocalTime():HH:mm:ss}  {(zh ? e.Zh : e.En)}", e.Color));
        if (now - _modsReadMs >= 1000)
        {
            _modsReadMs = now;
            _modSummaries = ctx.Game.Overlay.GetLoadedModSummaries();
        }
    }

    static string ClassText(PlayerIdentityInfo me) =>
        me.AscendancyId != 0 ? $"{me.AscendancyName} ({me.ClassName})" : me.ClassName;

    static string Permissions(OverlayHelloAck? h)
    {
        if (h is null) return Unknown;
        var on = new List<string>();
        if (h.AllowGmActions) on.Add(T("commands", "命令"));
        if (h.AllowWorldTravel) on.Add(T("travel", "传送"));
        if (h.AllowCharacterEdits) on.Add(T("character edits", "角色编辑"));
        if (h.AllowMinimapTeleport) on.Add(T("teleport", "坐标传送"));
        if (h.AllowPacketCounters) on.Add(T("packet counters", "数据包计数"));
        if (h.AllowActionTiming) on.Add(T("action times", "动作时间"));
        return on.Count == 0 ? T("none", "无") : string.Join(T(", ", "、"), on);
    }

    void BuildFeatures(IClientContext ctx)
    {
        _features.Clear();
        void Add(string name, Need need, string note)
        {
            Access access = Check(need);
            _features.Add(new(name, access.Ok ? FeatureState.Ready : FeatureState.Off,
                access.Ok ? note : access.Reason));
        }
        _features.Add(ActionCapture.ExactAvailable(ctx)
            ? new(T("Action history", "动作历史"), FeatureState.Ready,
                T("LECE reports every start and end, with the reason.", "LECE 会报告每次开始与结束及其原因。"))
            : new(T("Action history", "动作历史"), FeatureState.Limited, T("This LECE or game build has no action events. "
                + "The character is checked once per frame, so very short actions can be missed and end reasons are "
                    + "unknown.", "此 LECE 或游戏版本没有动作事件。每帧检查一次角色，因此可能遗漏极短的动作，且结束原因未知。")));
        Add(T("Server action times", "服务器动作时间"), Need.ActionTiming, T("Shown beside your actions.", "显示在您的动作旁。"));
        Add(T("Position, minimap, sync", "位置、小地图、同步"), Need.Server, "");
        if (_link.State == LinkState.NoServerHalf)
            _features.Add(new(T("Commands", "命令"), FeatureState.Limited,
                T("Sent as chat, answered in chat.", "作为聊天发送，结果显示在聊天中。")));
        else Add(T("Commands", "命令"), Need.Commands, "");
        // item_give belongs to the GM Commands mod and to nothing else.
        _features.Add(Check(Need.Gm) is { Ok: false } refused
            ? new(T("GM Commands mod", "GM 命令模组"), FeatureState.Off, refused.Reason)
            : _commands.Count == 0 ? new(T("GM Commands mod", "GM 命令模组"), FeatureState.Off,
                T("Unknown until the server sends its command list.", "服务器发送命令列表前未知。"))
            : HasCommand("item_give") ? new(T("GM Commands mod", "GM 命令模组"), FeatureState.Ready, "")
            : new(T("GM Commands mod", "GM 命令模组"), FeatureState.Off, T("Not installed on this server. Its commands are "
                + "missing from Console and Help.", "此服务器未安装。控制台与帮助中没有其命令。")));
        Add(T("Travel, waypoints, quests", "传送、传送点、任务"), Need.Travel, "");
        Add(T("Teleport in the area", "区域内传送"), Need.Teleport, "");
        Add(T("Character edits", "角色编辑"), Need.CharacterEdits, "");
        Add(T("Packet counters", "数据包计数"), Need.Packets, "");
    }
}
