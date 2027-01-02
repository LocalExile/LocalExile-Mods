using System.Text.Json;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

public sealed partial class OverlayClientMod
{
    const int HistoryRows = 5000;
    /// <summary>
    /// The server stops recording 5 s after the last question, so what follows a longer pause is not covered.
    /// </summary>
    const long ActionPollGapMs = 4500;

    ActionCapture? _capture;
    readonly ActionHistory _history = new(HistoryRows);
    readonly ServerActions _serverActions = new(HistoryRows);
    /// <summary>Nothing is recorded or asked of the server until the page was opened once.</summary>
    bool _actionsWanted;
    bool _actionsOpen;
    /// <summary>What the control port asked for. It holds until the page is opened again.</summary>
    bool? _recordAsked;
    bool _recordInBackground = true;
    bool _showMoves = true, _showRejected = true, _showSteps;
    string _actionFilter = "";
    long _selectedAction;
    readonly InfoRows _detailRows = new();
    (long Id, bool Zh, string Server, DateTime Replied) _detailsFor;

    bool _serverRecords, _moreActions;
    long _actionsAskedMs;
    DateTime _serverRepliedUtc, _clearedUtc;

    void TickActions(IClientContext ctx, long now, bool visible)
    {
        if (_capture is not { } capture) return;
        NoticeActionsPage(visible);
        StartOrStopCapture();
        capture.Frame();

        if (!capture.Running || !ctx.Game.Screens.IsInGame || !Check(Need.ActionTiming).Ok
            || now - _actionsAskedMs > ActionPollGapMs) _serverRecords = false;
        _history.Watched = _serverRecords;
        if (!capture.Running || !ctx.Game.Screens.IsInGame || !Check(Need.ActionTiming).Ok) return;
        if (now - _actionsAskedMs < (_moreActions ? 50 : _actionsOpen ? 250 : 1500)) return;
        _actionsAskedMs = now;
        _moreActions = false;
        TrySend(new OverlayActionReq(_serverActions.Session, _serverActions.Last), OverlayProtocol.ActionReqType);
    }

    /// <summary>
    /// Opening the page records again. A control request can come before the first frame that shows it.
    /// </summary>
    void NoticeActionsPage(bool visible)
    {
        bool open = visible && _activePage == "player.actions";
        if (open && !_actionsOpen) (_actionsWanted, _recordAsked) = (true, null);
        _actionsOpen = open;
    }

    void StartOrStopCapture()
    {
        if (_recordAsked ?? (_actionsWanted && (_actionsOpen || _recordInBackground))) _capture?.Start();
        else _capture?.Stop();
    }

    void ClearActions()
    {
        _history.Clear();
        _serverActions.ForgetInstants();
        _selectedAction = 0;
        _clearedUtc = DateTime.UtcNow;
    }

    void OnActionTimes(OverlayActionResp reply)
    {
        DateTime now = DateTime.UtcNow, from = _capture is { } c && c.SinceUtc > _clearedUtc ? c.SinceUtc : _clearedUtc;
        // The server may still hold some from before this recording or the last Clear.
        long? lost = _serverActions.Read(reply, reply.ServerTimeMs - (long)(now - from).TotalMilliseconds);
        if (lost > 0)
            _history.Note(now, OverlayClientLang.IsZh() ? $"服务器有 {lost} 条记录未能送达"
                : $"{lost} server record(s) did not fit and are missing");
        // After a pause of its own the client already marks its rows as not watched.
        else if (lost is null && _serverRecords)
            _history.Note(now,
                T("The server started a new record. Some of its earlier answers are missing", "服务器开始了新的记录，之前的部分回答缺失"));
        _serverRecords = _history.Watched = true;
        _serverRepliedUtc = now;
        foreach ((OverlayServerAction asked, ServerAction action) in _serverActions.NewInstants)
        {
            if (_capture is not { Running: true } capture) break;
            _history.Add(new(now.AddMilliseconds(asked.TimeMs - reply.ServerTimeMs), ActionRowKind.Started,
                ActionSource.Server)
            {
                Server = action, EntityId = asked.ObjectId, SkillId = asked.SkillId, TargetEntityId = asked.TargetId,
                TargetX = asked.X, TargetY = asked.Y,
                Name = capture.Names.Of(asked.SkillId, 0),
            });
        }
        _moreActions = reply.More;
    }

    static string EndText(ActionRow row) => row.End switch
    {
        ActionEnd.Finished => T("finished", "完成"),
        ActionEnd.Replaced => T("replaced", "被替换"),
        ActionEnd.Interrupted => T("interrupted", "被打断"),
        ActionEnd.Stopped => T("stopped", "提前停止"),
        ActionEnd.HandedOver => T("arrived", "已到达"),
        ActionEnd.MoveEnded => T("ended", "已结束"),
        ActionEnd.NotAdmitted => T("refused", "被拒绝"),
        ActionEnd.Discarded => T("dropped", "移出队列"),
        ActionEnd.NotExecuted => T("not started", "未能启动"),
        ActionEnd.Gone => T("gone", "已不存在"),
        _ => "",
    };

    static string EndMeaning(ActionRow row) => row.End switch
    {
        ActionEnd.Finished => T("The client ran the action to its own end. This does not say that it hit or that the "
            + "server accepted it.", "客户端将动作执行到自身结尾。这并不表示命中或服务器已接受。"),
        ActionEnd.Replaced => T("Another action was waiting and took over. A hit before that moment still counts.",
            "另一个等待中的动作接替了它。在此之前的命中仍然有效。"),
        ActionEnd.Interrupted => T("Ended early while another action was waiting, but that one did not start at once. "
            + "A stun does this. A hit before that moment still counts.",
                "在另一个动作等待时提前结束，但该动作没有立即开始。眩晕会造成这种情况。在此之前的命中仍然有效。"),
        ActionEnd.Stopped => T("Ended before its own end with nothing waiting, for example by a stun, a released key "
            + "or death. A hit before that moment still counts.", "在没有等待动作的情况下提前结束，例如眩晕、松开按键或死亡。在此之前的命中仍然有效。"),
        ActionEnd.HandedOver =>
            T("The walk up to the target is over; the same action goes on in the main slot.", "走向目标已完成；同一动作在主槽继续。"),
        ActionEnd.MoveEnded => T("The client gives no reason when walking ends.", "移动结束时客户端不提供原因。"),
        ActionEnd.NotAdmitted => T("The client refused the request at once, usually because the running action cannot "
            + "be interrupted.", "客户端立即拒绝了请求，通常因为当前动作无法打断。"),
        ActionEnd.Discarded => T("It waited in the queue and never ran: another request took its place or it was "
            + "dropped.", "它在队列中等待但从未执行：被其他请求取代或被丢弃。"),
        ActionEnd.NotExecuted =>
            T("The client's checks before starting failed, such as cost or cooldown.", "客户端启动前的检查未通过，例如消耗或冷却。"),
        ActionEnd.Gone =>
            T("It was gone when the character was looked at again. Why is not known.", "再次检查角色时它已不存在。原因未知。"),
        _ => "",
    };

    static (string Text, uint Color) EventText(ActionRow row) => row.Kind switch
    {
        ActionRowKind.Started when row.Source == ActionSource.Server =>
            (T("Instant", "瞬发"), row.Server is { StartedMs: not 0 } ? OverlayColors.Ok : OverlayColors.Warn),
        ActionRowKind.Started => (T("Start", "开始"), OverlayColors.Ok),
        ActionRowKind.Ended => (EndText(row), OverlayColors.Muted),
        ActionRowKind.Rejected => (EndText(row), OverlayColors.Bad),
        _ => ("", OverlayColors.Accent),
    };

    static string SourceText(ActionSource source) => source switch
    {
        ActionSource.ClientEvent => T("client event", "客户端事件"),
        ActionSource.ClientSample => T("client sample", "客户端采样"),
        ActionSource.Server => T("server only", "仅服务器"),
        _ => "",
    };

    ServerAction? ServerSide(ActionRow row) => row.Server ?? (row.Kind == ActionRowKind.Note || row.Sequence == 0 ? null
        : _serverActions.Find(row.Area, row.EntityId, row.Sequence, row.SkillId));

    /// <summary>
    /// What the server is known to have done with a row's action. Silence is reported as silence, never as a refusal.
    /// </summary>
    (string Text, uint Color) ServerText(ActionRow row, ServerAction? server, bool zh)
    {
        if (row.Kind == ActionRowKind.Note) return ("", OverlayColors.Muted);
        if (row.Kind == ActionRowKind.Ended)
            return server is { ChannelEndedMs: not 0 } ? (zh ? "引导结束" : "channel ended", OverlayColors.Text)
                : ("", OverlayColors.Muted);
        if (server is not null)
            return (server.Label(zh), server.StartedMs != 0 ? OverlayColors.Ok : OverlayColors.Text);
        if (!row.Watched) return (zh ? "未观察" : "not watched", OverlayUi.Faint);
        if (row.Sequence == 0) return (zh ? "无编号" : "no number", OverlayUi.Faint);
        if (_serverRepliedUtc < row.Utc.AddMilliseconds(500)) return ("...", OverlayColors.Muted);
        return (zh ? "未看到" : "not seen", OverlayColors.Muted);
    }

    void DrawActionsPage(IOverlayDraw ui, IClientContext ctx)
    {
        bool zh = OverlayClientLang.IsZh();
        float s = ui.Scale;
        var row = new FlowRow(ui);
        string label;
        row.Next("", 210f);
        if (_focusPageFilterNext) ui.SetKeyboardFocusHere();
        ui.SetNextItemWidth(210f * s);
        ui.InputText("##act_filter", ref _actionFilter, hint: T("Filter name, id or number...", "筛选名称、ID 或编号…"),
            maxLength: 64);
        row.Next(label = T("Walking##act_moves", "移动##act_moves"), FlowRow.Checkbox);
        ui.Checkbox(label, ref _showMoves);
        row.Next(label = T("Never ran##act_rejected", "未执行##act_rejected"), FlowRow.Checkbox);
        ui.Checkbox(label, ref _showRejected);
        if (ui.IsItemHovered()) OverlayUi.Tip(ui, T("Actions the client created and then dropped. When it refuses the "
            + "key press itself, for example without mana, it creates none, so nothing is listed.",
                "客户端已创建但随后放弃的动作。若它直接拒绝按键（例如魔力不足），则不会创建动作，因此没有记录。"));
        row.Next(label = T("Every step##act_steps", "每一步##act_steps"), FlowRow.Checkbox);
        ui.Checkbox(label, ref _showSteps);
        if (ui.IsItemHovered()) OverlayUi.Tip(ui, T("Holding the button starts a new walk 20 to 30 times a second. "
            + "They are shown as one walk unless this is on.", "按住按键时每秒会开始 20 到 30 次新的移动。未勾选时合并显示为一次移动。"));
        row.Next(label = !_history.Frozen ? T("Freeze###act_freeze", "冻结###act_freeze")
            : (zh ? $"继续（{_history.NewWhileFrozen} 条新记录）" : $"Resume ({_history.NewWhileFrozen} new)")
                + "###act_freeze", FlowRow.Button);
        if (ui.Button(label))
        {
            if (_history.Frozen) _history.Resume();
            else _history.Freeze();
        }
        if (ui.IsItemHovered()) OverlayUi.Tip(ui, T("Holds the list still. Recording goes on, and Resume shows what "
            + "was missed.", "保持列表不动。记录继续进行，点击“继续”会显示期间的内容。"));
        row.Next(label = T("Clear###act_clear", "清除###act_clear"), FlowRow.Button);
        if (ui.Button(label)) ClearActions();
        row.Next(label = T("Keep recording when closed##act_bg", "关闭后继续记录##act_bg"), FlowRow.Checkbox);
        if (ui.Checkbox(label, ref _recordInBackground))
        {
            // The newer wish: a start asked for by the control port no longer overrides it.
            if (_recordAsked is true) _recordAsked = null;
            SaveClientSettings();
        }
        if (ui.IsItemHovered()) OverlayUi.Tip(ui, T("Records while another page is open or the overlay is hidden, "
            + "until the game closes.", "在打开其他页面或隐藏覆盖层时继续记录，直到游戏关闭。"));

        IReadOnlyList<ActionRow> rows = _history.Shown(_actionFilter.Trim(), _showMoves, _showRejected, _showSteps);
        bool running = _capture is { Running: true }, exact = _capture is { Exact: true };
        ui.TextDisabled(zh ? $"显示 {rows.Count} / {_history.Count}（最多 {_history.Capacity}）"
            : $"{rows.Count} of {_history.Count} shown (keeps {_history.Capacity})");
        if (ui.IsItemHovered()) OverlayUi.Tip(ui, T("The total also counts the steps of a walk, and the walk of no "
            + "time at all before a skill that is already in range. Turn on Every step to see them.",
                "总数也包括移动的每一步，以及已在范围内的技能前的零时长移动。勾选“每一步”即可查看。"));
        ui.SameLine();
        ui.TextColored(running && exact ? OverlayColors.Ok : OverlayColors.Warn, !running
            ? T("|  Not recording", "|  未在记录") : exact
            ? T("|  Client: every event", "|  客户端：全部事件") : T("|  Client: looked at once per frame", "|  客户端：每帧检查一次"));
        if (!running && ui.IsItemHovered()) OverlayUi.Tip(ui, StoppedText);
        if (running && !exact && ui.IsItemHovered())
            OverlayUi.Tip(ui, T("This LECE or game build has no action events. Very short actions can be missed, and "
                + "why one ended is not known.", "此 LECE 或游戏版本没有动作事件。可能遗漏极短的动作，且结束原因未知。"));
        ui.SameLine();
        Access timing = Check(Need.ActionTiming);
        ui.TextColored(!timing.Ok ? OverlayColors.Warn : OverlayColors.Ok, !timing.Ok
            ? T("|  Server: no action times", "|  服务器：无动作时间") : T("|  Server: action times on", "|  服务器：动作时间已开启"));
        if (!timing.Ok && ui.IsItemHovered()) OverlayUi.Tip(ui, "", timing.Reason);

        ActionRow? selected = null;
        foreach (ActionRow r in rows)
            if (r.Id == _selectedAction) { selected = r; break; }
        DrawActionTable(ui, rows, selected, zh);
        DrawActionDetails(ui, selected, zh);
    }

    void DrawActionTable(IOverlayDraw ui, IReadOnlyList<ActionRow> rows, ActionRow? selected, bool zh)
    {
        float s = ui.Scale, rowHeight = OverlayUi.RowHeight(ui);
        ui.BeginTable("act_tbl", 9,
            (OverlayTableFlags.DataTable | OverlayTableFlags.Hideable) & ~OverlayTableFlags.RowBg, 0f,
            selected is null ? -44f * s : -178f * s);
        ui.TableSetupScrollFreeze(0, 1);
        void Column(string en, string zhText, float width,
            OverlayTableColumnFlags flags = OverlayTableColumnFlags.WidthFixed) =>
            ui.TableSetupColumn($"{(zh ? zhText : en)}###act_{en}", flags, width);
        Column("Time", "时间", 92f * s);
        Column("Slot", "槽位", 38f * s);
        Column("Event", "事件", 86f * s);
        Column("Action", "动作", 1f, OverlayTableColumnFlags.WidthStretch);
        Column("Lasted", "持续", 62f * s);
        Column("Skill / type", "技能 / 类型", 92f * s);
        Column("Number", "编号", 48f * s);
        Column("Server", "服务器", 130f * s);
        Column("Frame", "帧", 70f * s, OverlayTableColumnFlags.WidthFixed | OverlayTableColumnFlags.DefaultHide);
        ui.TableHeadersRow();

        OverlayListClipperRange range = ui.BeginListClipper("act_clip", rows.Count, rowHeight);
        for (int i = range.DisplayStart; i < range.DisplayEnd && i < rows.Count; i++)
        {
            ActionRow row = rows[i];
            ui.TableNextRow();
            bool note = row.Kind == ActionRowKind.Note;
            // The start and end of the selected action are marked together.
            if (selected is not null && row.Walk != 0
                && (row.Walk, row.Recording) == (selected.Walk, selected.Recording))
                ui.TableSetBgColor(OverlayTableBgTarget.RowBg0, OverlayColors.Rgba(54, 88, 128, 90));
            else if ((row.Id & 1) != 0) ui.TableSetBgColor(OverlayTableBgTarget.RowBg0, OverlayUi.StripeBg);
            ui.PushId((int)row.Id);
            ui.TableNextColumn();
            if (ui.Selectable(row.TimeText, row.Id == _selectedAction, OverlaySelectableFlags.SpanAllColumns) && !note)
                _selectedAction = row.Id == _selectedAction ? 0 : row.Id;
            ui.TableNextColumn();
            if (!note) ui.TextDisabled(row.Source == ActionSource.Server ? "-" : row.Movement
                ? (zh ? "移动" : "walk") : (zh ? "主" : "main"));
            (string text, uint color) = EventText(row);
            ui.TableNextColumn(); ui.TextColored(color, text);
            ui.TableNextColumn(); ui.TextColored(note ? OverlayColors.Accent : row.Kind == ActionRowKind.Started
                ? OverlayColors.Text : OverlayColors.Muted, row.Name);
            ui.TableNextColumn(); ui.TextDisabled(row.LastedText);
            ui.TableNextColumn(); ui.TextDisabled(row.IdsText);
            ui.TableNextColumn(); ui.TextDisabled(row.SequenceText);
            (text, color) = ServerText(row, ServerSide(row), zh);
            ui.TableNextColumn(); ui.TextColored(color, text);
            ui.TableNextColumn(); if (row.Frame != 0) ui.TextDisabled(row.FrameText);
            ui.PopId();
        }
        ui.EndListClipper();
        ui.EndTable();
    }

    static string StoppedText => T("Recording was stopped through the control port. Open this page again to record.",
        "记录已通过控制端口停止。重新打开此页面即可继续记录。");

    void DrawActionDetails(IOverlayDraw ui, ActionRow? row, bool zh)
    {
        if (row is null)
        {
            ui.TextWrapped(_capture is not { Running: true } ? StoppedText : _history.Count == 0
                ? T("Use a skill or walk, and it appears here.", "使用技能或移动，记录会显示在这里。")
                : T("Click a row for details. \"Finished\" is the client's view, not a hit. \"Not seen\" means no "
                    + "matching server record, not a refusal.", "点击一行查看详情。“完成”是客户端的判断，不代表命中。“未看到”表示没有匹配的服务器记录，不代表被拒绝。"),
                    OverlayColors.Muted);
            return;
        }
        ServerAction? server = ServerSide(row);
        string serverText = ServerText(row, server, zh).Text;
        // Any reply can add to what the server said about the action, for example that its channel ended.
        if (_detailsFor != (row.Id, zh, serverText, _serverRepliedUtc))
        {
            _detailsFor = (row.Id, zh, serverText, _serverRepliedUtc);
            BuildActionDetails(row, server, serverText, zh);
        }
        ui.BeginChild("##act_details", 0f, 0f, OverlayChildFlags.Borders);
        _detailRows.Draw(ui, "act_det", ui.GetContentRegionAvail().X);
        ui.EndChild();
    }

    void BuildActionDetails(ActionRow row, ServerAction? server, string serverText, bool zh)
    {
        InfoRows d = _detailRows;
        d.Clear();
        d.Add(T("Action", "动作"), row.Name);
        d.Add(T("Event", "事件"), EventText(row).Text, EventText(row).Color,
            EndMeaning(row) is { Length: > 0 } why ? why : null);
        if (row.Source == ActionSource.Server) d.Add(T("Time", "时间"), row.TimeText, null,
            T("Worked out from the server's clock and when its answer arrived.", "根据服务器时钟与回答到达时间推算。"));
        else d.Add(T("Client time", "客户端时间"),
            zh ? $"{row.TimeText}，第 {row.Frame} 帧" : $"{row.TimeText}, frame {row.Frame}");
        d.Add(T("Seen by", "来源"), SourceText(row.Source), null, row.Source == ActionSource.Server
            ? T("Instant skills take none of the client's action slots, so the client reports no start or end. This is "
                + "the server's own record.", "瞬发技能不占用客户端的动作槽，因此客户端不会报告开始或结束。这是服务器自己的记录。")
            : row.Source == ActionSource.ClientEvent
                ? T("LECE reported it from the client's own action functions.", "由 LECE 从客户端自身的动作函数报告。")
            : T("Found by looking at the character once per frame.", "每帧检查角色一次时发现。"));
        d.Add(T("Skill / type", "技能 / 类型"),
            $"{(row.SkillId == 0 ? T("not certain", "不确定") : $"0x{row.SkillId:x4}")} / 0x{row.TypeId:x4}");
        d.Add(T("Action number", "动作编号"), row.Sequence == 0 ? T("none", "无") : row.Sequence + (row.Sequence >= 0x8000
            ? T(" (given by the server)", "（由服务器分配）") : T(" (given by the client)", "（由客户端分配）")));
        d.Add(T("Target", "目标"), (row.TargetEntityId != 0 ? (zh ? $"对象 {row.TargetEntityId}，"
            : $"object {row.TargetEntityId}, ") : "") + $"{row.TargetX}, {row.TargetY}");
        d.Add(T("Flags / stage", "标志 / 阶段"),
            $"0x{row.Flags:x4} / {row.Stage}, {(zh ? "动作实例" : "action instance")} {row.Instance}");
        if (row.Step > 1) d.Add(T("Walk", "移动"), zh ? $"共 {row.Step} 步，中间没有停顿" : $"{row.Step} steps without a pause");
        if (row.NextSkillId != 0) d.Add(T("Waiting next", "等待中的下一个"),
            $"{row.NextName} (0x{row.NextSkillId:x4})");
        if (EndMeaning(row) is { Length: > 0 } meaning) d.Add(T("Meaning", "含义"), meaning);
        static string Clock(long ms) =>
            DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().ToString("HH:mm:ss.fff", Inv);
        if (server is null)
            d.Add(T("Server", "服务器"), serverText.Length > 0 ? serverText : T("reports starts only", "仅报告开始"), null,
                T("The server is matched by object id, action number and skill. Some skills never announce a start.",
                    "通过对象 ID、动作编号与技能匹配服务器记录。部分技能从不通告开始。"));
        else
        {
            d.Add(T("Server got it", "服务器收到"),
                server.ReceivedMs == 0 ? T("not seen", "未看到") : Clock(server.ReceivedMs)
                    + (server.RequestInferred
                        ? T(" (inferred: Lockstep requests carry no number)", "（推断：Lockstep 请求不带编号）") : "")
                    + (server.Requests > 1
                        ? zh ? $"，共请求 {server.Requests} 次" : $", asked {server.Requests} times" : ""), null,
                T("Server clock. Compare it with other server times, not with the client time.",
                    "服务器时钟。请与其他服务器时间比较，不要与客户端时间比较。"));
            string about = server.Inferred ? zh ? "约 " : "~" : "";
            d.Add(server.Instant ? T("Server used it", "服务器使用") : T("Server started it", "服务器开始"),
                server.StartedMs == 0 ? server.Instant ? T("not seen", "未看到")
                    : T("not seen (some skills never announce a start)", "未看到（部分技能从不通告开始）") : Clock(server.StartedMs)
                    + (server.ReplyMs is { } ms ? zh ? $"，{about}{ms} 毫秒后" : $", {about}{ms} ms later" : "")
                    + (server.Instant ? T(" (matched by skill alone)", "（仅按技能匹配）") : ""));
            if (server.ChannelEndedMs != 0) d.Add(T("Server ended channel", "服务器结束引导"), Clock(server.ChannelEndedMs));
        }
    }

    /// <summary>
    /// Control port: {"limit":50,"record":true,"clear":true}, all optional. Answers with the newest rows.
    /// </summary>
    string HandleActionsAction(string? body)
    {
        int limit = 50;
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            JsonElement r = doc.RootElement;
            if (r.ValueKind == JsonValueKind.Object)
            {
                if (r.TryGetProperty("limit", out var l) && l.ValueKind == JsonValueKind.Number
                    && l.TryGetInt32(out int n)) limit = Math.Clamp(n, 0, HistoryRows);
                if (r.TryGetProperty("clear", out var c) && c.ValueKind == JsonValueKind.True) ClearActions();
                if (r.TryGetProperty("record", out var rec)
                    && rec.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    NoticeActionsPage(_ctx is { } ctx && ctx.Game.Overlay.IsVisible);
                    _recordAsked = rec.GetBoolean();
                    StartOrStopCapture();
                }
            }
        }
        catch (JsonException) { return """{"ok":false,"error":"bad_json"}"""; }
        return WriteJson(w =>
        {
            w.WriteStartObject();
            w.WriteBoolean("ok", true);
            w.WriteBoolean("recording", _capture is { Running: true });
            w.WriteBoolean("exact", _capture is { Exact: true });
            w.WriteBoolean("serverRecords", _serverRecords);
            w.WriteNumber("count", _history.Count);
            w.WriteStartArray("rows");
            foreach (ActionRow row in _history.NewestFirst().Take(limit))
            {
                ServerAction? server = ServerSide(row);
                w.WriteStartObject();
                w.WriteNumber("id", row.Id);
                w.WriteString("utc", row.Utc.ToString("O", Inv));
                w.WriteString("kind", row.Kind.ToString());
                w.WriteString("source", row.Source.ToString());
                w.WriteString("name", row.Name);
                if (row.Kind != ActionRowKind.Note)
                {
                    w.WriteString("slot", row.Source == ActionSource.Server ? "none"
                        : row.Movement ? "movement" : "main");
                    w.WriteString("end", row.End.ToString());
                    w.WriteNumber("frame", row.Frame);
                    w.WriteNumber("instance", row.Instance);
                    w.WriteNumber("step", row.Step);
                    w.WriteNumber("entityId", row.EntityId);
                    w.WriteNumber("skillId", row.SkillId);
                    w.WriteNumber("typeId", row.TypeId);
                    w.WriteNumber("sequence", row.Sequence);
                    w.WriteNumber("flags", row.Flags);
                    w.WriteNumber("targetId", row.TargetEntityId);
                    w.WriteNumber("targetX", row.TargetX);
                    w.WriteNumber("targetY", row.TargetY);
                    if (row.Duration is { } lasted) w.WriteNumber("lastedMs", Math.Round(lasted.TotalMilliseconds, 1));
                    w.WriteString("server", ServerText(row, server, zh: false).Text);
                    if (server is not null)
                    {
                        w.WriteNumber("serverReceivedMs", server.ReceivedMs);
                        w.WriteNumber("serverStartedMs", server.StartedMs);
                        w.WriteBoolean("serverRequestInferred", server.Inferred);
                    }
                }
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        });
    }
}
