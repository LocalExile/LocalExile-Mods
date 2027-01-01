using System.Runtime.InteropServices;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

internal enum Agreement : byte { Unknown, Stale, Same, Close, Settling, Differs }

/// <summary>
/// One value as the client and the server have it. The two are read at different moments, so a difference only counts
/// once both have stood still for a while; until then it is ordinary delay.
/// </summary>
internal sealed class ComparedValue
{
    public const long SettleMs = 1000;
    string? _client, _server;
    long _sinceMs;

    public string Client => _client ?? "-";
    public string Server => _server ?? "-";
    public Agreement Result { get; private set; }

    /// <param name="same">Equal, or near enough for how both sides round.</param>
    /// <param name="near">Near enough, but not equal.</param>
    public void Update(string? client, string? server, bool same, bool fresh, long nowMs, bool near = false)
    {
        if (client != _client || server != _server) (_client, _server, _sinceMs) = (client, server, nowMs);
        Result = client is null || server is null ? Agreement.Unknown
            : !fresh ? Agreement.Stale
            : same ? near ? Agreement.Close : Agreement.Same
            : nowMs - _sinceMs < SettleMs ? Agreement.Settling : Agreement.Differs;
    }
}

public sealed partial class OverlayClientMod
{
    // Overview, read ten times a second
    long _overviewBuiltMs;
    bool _overviewZh, _overviewHasPlayer;
    readonly InfoRows _identityRows = new(), _actionRows = new(), _inputRows = new();
    readonly record struct PoolBar(string Text, float Part, uint Color);
    readonly List<PoolBar> _pools = [];
    readonly ComparedValue _cmpPosition = new(), _cmpMoving = new(), _cmpFacing = new(), _cmpLife = new(),
        _cmpMana = new(), _cmpShield = new(),
        _cmpReserved = new(), _cmpLevel = new(), _cmpExperience = new(), _cmpClass = new(), _cmpId = new();
    string _compareAge = "";
    uint _compareAgeColor;

    // Stats and quest flags
    readonly Dictionary<int, (int Value, long ChangedAtMs)> _statMemory = [];
    readonly List<KeyValuePair<int, int>> _sortedStatsCache = [];
    readonly List<KeyValuePair<int, int>> _shownStats = [];
    long _lastStatsSnapMs;
    long _lastQuestSnapMs;
    IReadOnlyList<uint> _cachedCharFlags = [];
    IReadOnlyList<uint> _cachedLeagueFlags = [];
    string _cachedCharFlagsText = "";
    string _cachedCharFlagsPreview = "";
    string _cachedLeagueFlagsText = "";
    string _statFilter = "";
    bool _statChangedOnly;

    void DrawOverviewPage(IOverlayDraw ui, IClientContext ctx, OverlayState st)
    {
        long now = Environment.TickCount64;
        bool zh = OverlayClientLang.IsZh();
        if (now - _overviewBuiltMs >= 100 || _overviewZh != zh)
        {
            _overviewBuiltMs = now;
            _overviewZh = zh;
            BuildOverview(ctx, st, now);
        }
        if (!_overviewHasPlayer)
        {
            ui.TextDisabled(T("Enter an area to see your character.", "进入一个区域以查看您的角色。"));
            return;
        }

        float width = ui.GetContentRegionAvail().X, s = ui.Scale;
        _identityRows.Draw(ui, "ov_id", width);
        ui.Spacing();
        ui.BeginTable("ov_pools", Math.Max(1, _pools.Count),
            OverlayTableFlags.SizingStretchSame | OverlayTableFlags.NoSavedSettings);
        ui.TableNextRow();
        foreach (PoolBar bar in _pools)
        {
            ui.TableNextColumn();
            ui.PushStyleColor(OverlayStyleColor.PlotHistogram, bar.Color);
            ui.ProgressBar(bar.Part, -1f, 22f * s, bar.Text);
            ui.PopStyleColor();
        }
        ui.EndTable();

        ui.SeparatorText(T("Client beside server", "客户端与服务器对照"));
        ui.TextColored(_compareAgeColor, _compareAge);
        ui.BeginTable("ov_cmp", 4,
            OverlayTableFlags.BordersInnerH | OverlayTableFlags.SizingStretchProp | OverlayTableFlags.NoSavedSettings);
        ui.TableSetupColumn(T("Value##cmp", "项目##cmp"), OverlayTableColumnFlags.WidthFixed, 130f * s);
        ui.TableSetupColumn(T("Client shows##cmp", "客户端##cmp"), OverlayTableColumnFlags.WidthStretch, 1f);
        ui.TableSetupColumn(T("Server has##cmp", "服务器##cmp"), OverlayTableColumnFlags.WidthStretch, 1f);
        ui.TableSetupColumn(T("Compared##cmp", "比较##cmp"), OverlayTableColumnFlags.WidthFixed, 130f * s);
        ui.TableHeadersRow();
        CompareRow(ui, T("Position (grid)", "位置（网格）"), _cmpPosition);
        CompareRow(ui, T("Walking", "移动"), _cmpMoving);
        CompareRow(ui, T("Facing", "朝向"), _cmpFacing, T("The server only knows a direction once you have turned or "
            + "walked, and rounds it to its own steps. Only a difference above 45 degrees counts.",
                "服务器只有在您转身或移动后才知道朝向，并会取整。仅当差异超过 45 度时才算不同。"));
        CompareRow(ui, T("Life", "生命"), _cmpLife);
        CompareRow(ui, T("Mana", "魔力"), _cmpMana);
        CompareRow(ui, T("Energy shield", "能量护盾"), _cmpShield);
        CompareRow(ui, T("Reserved", "保留"), _cmpReserved);
        CompareRow(ui, T("Class", "职业"), _cmpClass);
        CompareRow(ui, T("Level", "等级"), _cmpLevel);
        CompareRow(ui, T("Experience", "经验"), _cmpExperience);
        CompareRow(ui, T("Object id", "对象 ID"), _cmpId, T("The server's actions are matched to yours by this id and "
            + "the action number.", "通过此 ID 与动作编号将服务器动作与您的动作匹配。"));
        ui.EndTable();
        ui.TextWrapped(T("\"Differs\" means both values stood still for a second and are still not equal. It can still "
            + "have a harmless cause.", "“不同”表示两个值都已静止一秒且仍不相等。其原因仍可能是无害的。"), OverlayColors.Muted);

        ui.SeparatorText(T("Action (client)", "动作（客户端）"));
        _actionRows.Draw(ui, "ov_act", width);
        ui.SeparatorText(T("Input (client)", "输入（客户端）"));
        _inputRows.Draw(ui, "ov_in", width);
    }

    static void CompareRow(IOverlayDraw ui, string name, ComparedValue v, string? tip = null)
    {
        ui.TableNextRow();
        ui.TableNextColumn();
        ui.TextDisabled(name);
        if (tip is not null && ui.IsItemHovered()) OverlayUi.Tip(ui, tip);
        ui.TableNextColumn(); ui.Text(v.Client);
        ui.TableNextColumn(); ui.Text(v.Server);
        ui.TableNextColumn();
        (string text, uint color) = v.Result switch
        {
            Agreement.Same => (T("same", "相同"), OverlayColors.Ok),
            Agreement.Close => (T("close", "接近"), OverlayColors.Ok),
            Agreement.Settling => (T("changing", "变化中"), OverlayColors.Muted),
            Agreement.Differs => (T("differs", "不同"), OverlayColors.Warn),
            Agreement.Stale => (T("too old", "已过期"), OverlayColors.Warn),
            _ => (T("no server value", "无服务器数据"), OverlayUi.Faint),
        };
        ui.TextColored(color, text);
    }

    void BuildOverview(IClientContext ctx, OverlayState st, long now)
    {
        bool zh = OverlayClientLang.IsZh();
        PlayerIdentityInfo? me = ctx.Game.Player.GetIdentity();
        ActorStateInfo? actor = ctx.Game.Player.GetActorState();
        WorldEntitySnapshot? local = ctx.Game.World.GetLocalPlayer();
        _overviewHasPlayer = local is not null;
        WorldEntityExtraInfo? extra = ctx.Game.World.GetEntityExtra(0);
        EntityLifePoolsSnapshot? pools = ctx.Game.World.GetEntityLifePools(0);
        OverlaySyncTick? sync = _lastSync;
        OverlaySyncDetails? d = sync?.Details;
        long age = sync is null ? -1 : now - _lastSyncAtMs;
        bool fresh = age >= 0 && age < SyncStaleMs;

        InfoRows id = _identityRows;
        id.Clear();
        id.Add(T("Name", "名称"), me?.CharacterName ?? sync?.CharacterName ?? Unknown);
        id.Add(T("Class", "职业"), me is null ? Unknown : ClassText(me));
        id.Add(T("Level", "等级"), me is null ? Unknown : zh
            ? $"{me.Level}，经验 {me.Experience:N0}" : $"{me.Level}, {me.Experience:N0} experience");
        void FromServer(string key, string? value) => id.Add(key,
            value is null ? Unknown : fresh ? value : zh
                ? $"{value}（{age / 1000} 秒前）" : $"{value} ({age / 1000} s old)",
            value is null || fresh ? null : OverlayColors.Warn, T("Reported by the server.", "由服务器报告。"));
        FromServer(T("League", "联盟"), sync?.League);
        FromServer(T("Gold", "金币"), sync?.Gold.ToString("N0", Inv));
        FromServer(T("Passives", "天赋"), sync is null ? null
            : zh ? $"已分配 {sync.PassiveCount}，重置点 {sync.RefundPoints}"
            : $"{sync.PassiveCount} allocated, {sync.RefundPoints} refund point(s)");
        FromServer(T("Waypoints", "传送点"), sync is null ? null
            : zh ? $"{sync.WaypointCount} 个，任务旗标 {sync.QuestFlagCount}"
            : $"{sync.WaypointCount}, with {sync.QuestFlagCount} quest flag(s)");
        id.Add(T("World position", "世界坐标"),
            local is null ? Unknown : $"{local.Position.X:0}, {local.Position.Y:0}, {local.Position.Z:0}");

        _pools.Clear();
        void Pool(string en, string zhName, LifePoolSnapshot p, uint color, bool always)
        {
            if (!always && p.Maximum <= 0) return;
            string reserved = p.TotalReserved > 0
                ? zh ? $"（保留 {p.TotalReserved:N0}）" : $" ({p.TotalReserved:N0} reserved)" : "";
            _pools.Add(new($"{T(en, zhName)} {p.Current:N0} / {p.Maximum:N0}{reserved}",
                p.Maximum > 0 ? Math.Clamp((float)p.Current / p.Maximum, 0f, 1f) : 0f, color));
        }
        if (pools is not null)
        {
            Pool("Life", "生命", pools.Life, OverlayColors.Rgba(150, 40, 40), true);
            Pool("Mana", "魔力", pools.Mana, OverlayColors.Rgba(44, 82, 160), true);
            Pool("Energy shield", "能量护盾", pools.EnergyShield, OverlayColors.Rgba(70, 120, 140), false);
        }

        (_compareAge, _compareAgeColor) = sync is null
            ? (Check(Need.Server) is { Ok: false } no ? no.Reason
                : T("Waiting for the first server value.", "正在等待首个服务器数值。"), OverlayColors.Warn)
            : fresh ? (zh ? $"客户端：现在。服务器：{age} 毫秒前收到。" : $"Client: now. Server: received {age} ms ago.",
                OverlayColors.Muted)
            : (zh ? $"服务器数值已过期（{age / 1000} 秒前）。" : $"The server values are {age / 1000} s old.", OverlayColors.Warn);

        double dx = 0, dy = 0;
        if (local is not null && sync is not null)
            (dx, dy) = ((double)local.GridX - sync.GridX, (double)local.GridY - sync.GridY);
        double apart = Math.Sqrt(dx * dx + dy * dy);
        // Both sides round to whole cells, so one cell apart is still the same place.
        _cmpPosition.Update(local is null ? null : $"{local.GridX}, {local.GridY}",
            sync is null ? null : $"{sync.GridX}, {sync.GridY}"
                + (apart > 0 && local is not null ? zh ? $"（相距 {apart:0.0} 格）" : $"  ({apart:0.0} cells apart)" : ""),
                apart < 1.5, fresh, now, near: apart > 0);
        static string YesNo(bool yes) => yes ? T("yes", "是") : T("no", "否");
        _cmpMoving.Update(actor is null ? null : YesNo(actor.IsMoving),
            d is null ? null : d.Moving ? $"{YesNo(true)}, {T("to", "目标")} {d.DestinationX}, {d.DestinationY}"
                : YesNo(false), actor?.IsMoving == d?.Moving, fresh, now);
        // The model's rotation is a quarter turn ahead of the direction it faces.
        double? clientFacing = extra is { Rotation: var r } && float.IsFinite(r) ? Degrees(MathF.Sin(r), -MathF.Cos(r))
            : null;
        double? serverFacing = d is { FacingKnown: true } ? Degrees(d.FacingX, d.FacingY) : null;
        double turned = clientFacing is { } a && serverFacing is { } b ? Math.Abs(((a - b + 540) % 360) - 180) : 0;
        _cmpFacing.Update(clientFacing is { } cf ? $"{cf:0}°" : null, serverFacing is { } sf ? $"{sf:0}°" : null,
            turned <= 45, fresh, now, near: turned >= 1);

        static string Of(long now, long max) => $"{now:N0} / {max:N0}";
        _cmpLife.Update(pools is null ? null : Of(pools.Life.Current, pools.Life.Maximum),
            sync is null ? null : Of(sync.Life, sync.MaxLife),
            pools is not null && sync is not null && pools.Life.Current == sync.Life
                && pools.Life.Maximum == sync.MaxLife, fresh, now);
        _cmpMana.Update(pools is null ? null : Of(pools.Mana.Current, pools.Mana.Maximum),
            sync is null ? null : Of(sync.Mana, sync.MaxMana),
            pools is not null && sync is not null && pools.Mana.Current == sync.Mana
                && pools.Mana.Maximum == sync.MaxMana, fresh, now);
        _cmpShield.Update(pools is null ? null : Of(pools.EnergyShield.Current, pools.EnergyShield.Maximum),
            d is null ? null : Of(d.EnergyShield, d.MaxEnergyShield),
            pools is not null && d is not null && pools.EnergyShield.Current == d.EnergyShield
                && pools.EnergyShield.Maximum == d.MaxEnergyShield, fresh, now);
        string Reserved(long life, long mana) => zh ? $"生命 {life:N0}，魔力 {mana:N0}" : $"{life:N0} life, {mana:N0} mana";
        _cmpReserved.Update(pools is null ? null : Reserved(pools.Life.TotalReserved, pools.Mana.TotalReserved),
            d is null ? null : Reserved(d.ReservedLife, d.ReservedMana),
            pools is not null && d is not null && pools.Life.TotalReserved == d.ReservedLife
                && pools.Mana.TotalReserved == d.ReservedMana, fresh, now);
        string? serverClass = d is null ? null : ServerClass(d.ClassRow);
        _cmpClass.Update(me?.ClassName, d is null ? null : d.Ascendancy is { Length: > 0 } asc
            ? $"{serverClass} ({asc})" : serverClass, me?.ClassName == serverClass, fresh, now);
        _cmpLevel.Update(me?.Level.ToString(Inv), sync?.Level.ToString(Inv), me?.Level == sync?.Level, fresh, now);
        _cmpExperience.Update(me?.Experience.ToString("N0", Inv), sync?.Experience.ToString("N0", Inv),
            me?.Experience == sync?.Experience, fresh, now);
        _cmpId.Update(local?.EntityId.ToString(Inv), d?.ObjectId.ToString(Inv), local?.EntityId == d?.ObjectId, fresh,
            now);

        BuildActionRows(ctx, actor, now);
        BuildInputRows(ctx, st);
    }

    /// <summary>0 to 360, counted from the grid's x axis towards its y axis.</summary>
    static double Degrees(double x, double y) => (Math.Atan2(y, x) * 180 / Math.PI + 360) % 360;

    /// <summary>The server's class rows (its Characters table), which are not the client's class ids.</summary>
    static string ServerClass(int row) => row switch
    {
        0 => "Marauder", 1 => "Witch", 2 => "Scion", 3 => "Ranger", 4 => "Duelist", 5 => "Shadow", 6 => "Templar",
        _ => $"#{row}",
    };

    void BuildActionRows(IClientContext ctx, ActorStateInfo? actor, long now)
    {
        bool zh = OverlayClientLang.IsZh();
        InfoRows r = _actionRows;
        r.Clear();
        if (actor is null || _capture is null)
        {
            r.Add(T("State", "状态"), Unknown);
            return;
        }
        ActionNames names = _capture.Names;
        string state = actor.IsDead ? T("dead", "死亡")
            : actor.IsExecutingAction ? T("acting", "执行动作")
            : actor.CurrentSkillId != 0 ? T("action placed, not begun", "动作已放置，尚未开始")
            : actor.IsMoving ? T("walking", "移动中") : T("idle", "空闲");
        r.Add(T("State", "状态"), state);
        ushort skill = names.SkillOf(actor.CurrentSkillId);
        string skillText = skill == 0 ? T("not certain", "不确定") : $"0x{skill:x4}";
        r.Add(T("Current action", "当前动作"), actor.CurrentSkillId == 0 ? T("none", "无")
            : zh ? $"{names.Of(skill, actor.CurrentSkillId)}（类型 0x{actor.CurrentSkillId:x4}，技能 {skillText}）"
            : $"{names.Of(skill, actor.CurrentSkillId)} (type 0x{actor.CurrentSkillId:x4}, skill {skillText})");
        r.Add(T("Walk slot", "移动槽"), actor.QueuedSkillId == 0 ? T("empty", "空")
            : $"{names.TypeName(actor.QueuedSkillId)} (0x{actor.QueuedSkillId:x4})", null,
            T("Holds walking, and a skill that is still walking up to its target.", "保存移动，以及仍在走向目标的技能。"));
        r.Add(T("Action number", "动作编号"), actor.CurrentSkillId == 0 ? "-" : actor.CurrentActionSeq.ToString(Inv)
            + (actor.CurrentActionSeq >= 0x8000 ? T(" (given by the server)", "（由服务器分配）") : ""));
        r.Add(T("Target", "目标"), actor.CurrentSkillId == 0 ? "-"
            : (actor.TargetEntityId != 0 ? (zh ? $"对象 {actor.TargetEntityId}，" : $"object {actor.TargetEntityId}, ")
                : "") + $"{actor.TargetGridX}, {actor.TargetGridY}");
        r.Add(T("Flags", "标志"), $"0x{actor.Flags2:x2}{actor.Flags:x2}{FlagText(actor)}, "
            + $"{T("action", "动作")} 0x{actor.CurrentActionFlags:x4}", null,
            T("Only the bits with a known meaning are named.", "仅标注含义已知的位。"));
        ActionRow? last = null;
        foreach (ActionRow row in _history.NewestFirst())
            if (row.Kind is ActionRowKind.Ended or ActionRowKind.Rejected && !row.Movement) { last = row; break; }
        if (last is not null)
            r.Add(T("Last ended", "上次结束"),
                $"{last.Name}, {EndText(last)}, " + (zh ? $"{(DateTime.UtcNow - last.Utc).TotalSeconds:0.0} 秒前"
                    : $"{(DateTime.UtcNow - last.Utc).TotalSeconds:0.0} s ago"),
                null, T("From the Actions page.", "来自“动作”页面。"));
    }

    static string FlagText(ActorStateInfo a)
    {
        var on = new List<string>();
        if (a.IsExecutingAction) on.Add(T("acting", "执行"));
        if (a.IsMoving) on.Add(T("walking", "移动"));
        if (a.IsDead) on.Add(T("dead", "死亡"));
        if (a.CanDetonateMines) on.Add(T("mines", "地雷"));
        return on.Count == 0 ? "" : $" ({string.Join(", ", on)})";
    }

    // The game's default skill, flask and movement keys. LECE has no way to read the player's own bindings.
    static readonly (int Vk, string Name)[] GameKeys =
    [
        (0x51, "Q"), (0x57, "W"), (0x45, "E"), (0x52, "R"), (0x54, "T"), (0x41, "A"), (0x53, "S"), (0x44, "D"),
        (0x20, "Space"),
        (0x31, "1"), (0x32, "2"), (0x33, "3"), (0x34, "4"), (0x35, "5"),
    ];

    void BuildInputRows(IClientContext ctx, OverlayState st)
    {
        InfoRows r = _inputRows;
        r.Clear();
        IInputService input = ctx.Game.Input;
        var held = new List<string>();
        if (input.IsMouseButtonDown(MouseButton.Left)) held.Add(T("left", "左键"));
        if (input.IsMouseButtonDown(MouseButton.Middle)) held.Add(T("middle", "中键"));
        if (input.IsMouseButtonDown(MouseButton.Right)) held.Add(T("right", "右键"));
        r.Add(T("Mouse buttons", "鼠标按键"), held.Count == 0 ? T("none", "无") : string.Join(", ", held));
        // While someone types, keys are private text and mean nothing to the character.
        bool typing = input.IsTextInputFocused || st.WantTextInput;
        held.Clear();
        if (!typing)
        {
            foreach (var (vk, name) in GameKeys) if (input.IsKeyDown(vk)) held.Add(name);
            if (input.ActiveModifiers != KeyModifiers.None) held.Add(input.ActiveModifiers.ToString());
        }
        r.Add(T("Game keys", "游戏按键"), typing ? T("hidden while typing", "输入文字时隐藏") : held.Count == 0
            ? T("none", "无") : string.Join(" + ", held), null,
            T("Only the default skill, flask and movement keys are looked at, only while this page is open. Nothing is "
                + "stored.", "仅在此页面打开时查看默认的技能、药剂与移动键。不会保存任何内容。"));
        r.Add(T("Overlay takes", "覆盖层占用"), (st.WantCaptureMouse, st.WantCaptureKeyboard) switch
        {
            (true, true) => T("mouse and keyboard", "鼠标与键盘"),
            (true, false) => T("mouse", "鼠标"),
            (false, true) => T("keyboard", "键盘"),
            _ => T("nothing", "无"),
        }, null, T("Input the overlay takes does not reach the game.", "被覆盖层占用的输入不会传给游戏。"));
    }

    void DrawStatsPage(IOverlayDraw ui, IClientContext ctx)
    {
        bool zh = OverlayClientLang.IsZh();
        if (_focusPageFilterNext) ui.SetKeyboardFocusHere();
        ui.SetNextItemWidth(240f * ui.Scale);
        ui.InputText("##stat_filter", ref _statFilter, hint: T("Filter stat id or value...", "筛选属性 ID 或数值…"),
            maxLength: 64);
        ui.SameLine();
        ui.Checkbox(T("Changed (3s) only##stat_changed", "仅显示 3 秒内变化##stat_changed"), ref _statChangedOnly);

        long now = Environment.TickCount64;
        if (now - _lastStatsSnapMs >= 150)
        {
            _lastStatsSnapMs = now;
            _sortedStatsCache.Clear();
            foreach (KeyValuePair<int, int> kv in ctx.Game.Stats.GetLocalPlayerStats())
            {
                _sortedStatsCache.Add(kv);
                ref var mem = ref CollectionsMarshal.GetValueRefOrAddDefault(_statMemory, kv.Key, out bool known);
                if (!known) mem = (kv.Value, 0);
                else if (mem.Value != kv.Value) mem = (kv.Value, now);
            }
            _sortedStatsCache.Sort(static (a, b) => a.Key.CompareTo(b.Key));
        }

        if (_sortedStatsCache.Count == 0)
        {
            ui.TextWrapped(T("LECE returned no stats for this character.", "LECE 未返回此角色的任何属性。"), OverlayColors.Warn);
            return;
        }

        string f = _statFilter.Trim();
        _shownStats.Clear();
        foreach (KeyValuePair<int, int> kv in _sortedStatsCache)
        {
            if (_statChangedOnly && !Recent(kv.Key, now)) continue;
            if (f.Length > 0 && !kv.Key.ToString(Inv).Contains(f, StringComparison.Ordinal)
                && !kv.Value.ToString(Inv).Contains(f, StringComparison.Ordinal)) continue;
            _shownStats.Add(kv);
        }
        ui.TextDisabled(zh ? $"显示 {_shownStats.Count} / {_sortedStatsCache.Count} 条客户端实时属性（黄色 = 最近 3 秒有变化）"
            : $"{_shownStats.Count} of {_sortedStatsCache.Count} live client stats (yellow = changed in last 3 s)");
        ui.BeginTable("stats_tbl", 3, OverlayTableFlags.DataTable & ~OverlayTableFlags.RowBg, 0f, 0f);
        ui.TableSetupScrollFreeze(0, 1);
        ui.TableSetupColumn(T("Stat ID##stat_id", "属性 ID##stat_id"), OverlayTableColumnFlags.WidthFixed,
            110f * ui.Scale);
        ui.TableSetupColumn(T("Value##stat_val", "值##stat_val"), OverlayTableColumnFlags.WidthFixed, 120f * ui.Scale);
        ui.TableSetupColumn(T("Changed##stat_age", "变化##stat_age"), OverlayTableColumnFlags.WidthStretch, 1f);
        ui.TableHeadersRow();
        OverlayListClipperRange range = ui.BeginListClipper("stats_clip", _shownStats.Count, OverlayUi.RowHeight(ui));
        for (int i = range.DisplayStart; i < range.DisplayEnd && i < _shownStats.Count; i++)
        {
            KeyValuePair<int, int> kv = _shownStats[i];
            bool recent = Recent(kv.Key, now);
            uint color = recent ? OverlayColors.Warn : OverlayColors.Text;
            ui.TableNextRow();
            if ((i & 1) != 0) ui.TableSetBgColor(OverlayTableBgTarget.RowBg0, OverlayUi.StripeBg);
            ui.PushId(kv.Key);
            ui.TableNextColumn(); ui.TextColored(color, kv.Key.ToString(Inv));
            ui.TableNextColumn(); ui.TextColored(color, kv.Value.ToString(Inv));
            ui.TableNextColumn();
            if (recent) ui.TextDisabled(zh ? $"{(now - _statMemory[kv.Key].ChangedAtMs) / 1000.0:0.0} 秒前"
                : $"{(now - _statMemory[kv.Key].ChangedAtMs) / 1000.0:0.0}s ago");
            ui.PopId();
        }
        ui.EndListClipper();
        ui.EndTable();
    }

    bool Recent(int stat, long now) =>
        _statMemory.TryGetValue(stat, out var mem) && mem.ChangedAtMs > 0 && now - mem.ChangedAtMs <= 3000;

    void DrawQuestsPage(IOverlayDraw ui, IClientContext ctx)
    {
        bool zh = OverlayClientLang.IsZh();
        long now = Environment.TickCount64;
        if (now - _lastQuestSnapMs >= 200)
        {
            _lastQuestSnapMs = now;
            _cachedCharFlags = ctx.Game.World.GetPlayerQuestFlags(isLeagueFlag: false, 0);
            _cachedLeagueFlags = ctx.Game.World.GetPlayerQuestFlags(isLeagueFlag: true, 0);
            _cachedCharFlagsText = string.Join(", ", _cachedCharFlags);
            _cachedCharFlagsPreview = string.Join(", ", _cachedCharFlags.Take(200));
            _cachedLeagueFlagsText = string.Join(", ", _cachedLeagueFlags);
        }
        ui.Text(zh ? $"角色当前任务旗标 ID：{_cachedCharFlags.Count}   |   联盟旗标 ID：{_cachedLeagueFlags.Count}"
            : $"Active character quest flag IDs: {_cachedCharFlags.Count}   |   "
                + $"League flag IDs: {_cachedLeagueFlags.Count}");
        ui.CopyButton(T("Copy Character Flags", "复制角色旗标"), _cachedCharFlagsText);
        ui.SameLine();
        ui.CopyButton(T("Copy League Flags", "复制联盟旗标"), _cachedLeagueFlagsText);
        ui.Separator();
        ui.TextWrapped(_cachedCharFlags.Count > 0 ? _cachedCharFlagsPreview : T("(none read on client)", "（客户端未读取到）"));
    }
}
