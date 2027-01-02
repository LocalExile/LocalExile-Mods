using System.Runtime.CompilerServices;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

/// <summary>
/// Watches the local player's actions and adds them to a history. LECE's own action events are used where this LECE and
/// game build have them. Otherwise the character is looked at once per frame, which can miss short actions and never
/// knows why one ended.
/// </summary>
internal sealed class ActionCapture(IClientContext ctx, ActionHistory history)
{
    readonly ActionNames _names = new(ctx);
    IDisposable? _events;
    ActorStateInfo? _last;
    uint _sampled;
    (Slot Main, Slot Move) _open;

    /// <summary>What runs keeps the skill it started with: its gem can be gone before it ends.</summary>
    readonly record struct Slot(uint Instance, ushort Skill, string Name);

    public bool Running { get; private set; }
    public DateTime SinceUtc { get; private set; }
    /// <summary>LECE's events rather than samples. Only meaningful while running.</summary>
    public bool Exact => _events is not null;
    public ActionNames Names => _names;

    /// <summary>Whether LECE can report actions itself, without starting anything.</summary>
    public static bool ExactAvailable(IClientContext ctx)
    {
#if LECE_ACTION_EVENTS
        try { return LeceActionEvents.Available(ctx); }
        catch (Exception e) when (e is MissingMemberException or TypeLoadException) { }
#endif
        return false;
    }

    public void Start()
    {
        if (Running) return;
        // First, because this is called every frame: a start that fails must not be tried again and again.
        Running = true;
        SinceUtc = DateTime.UtcNow;
        _last = null;
        _open = default;
#if LECE_ACTION_EVENTS
        if (ExactAvailable(ctx)) _events = LeceActionEvents.Subscribe(ctx, history, _names);
#endif
        ctx.Game.Player.PlayerDied += OnDied;
        ctx.Game.Player.PlayerRespawned += OnRespawned;
        history.Break(SinceUtc, OverlayClientLang.T("Recording started", "开始记录"));
    }

    public void Stop()
    {
        if (!Running) return;
        Running = false;
        _events?.Dispose();
        _events = null;
        ctx.Game.Player.PlayerDied -= OnDied;
        ctx.Game.Player.PlayerRespawned -= OnRespawned;
        history.Break(DateTime.UtcNow, OverlayClientLang.T("Recording stopped", "停止记录"));
    }

    /// <summary>Adds a dividing line, for example at an area change.</summary>
    public void Break(string text)
    {
        // The Overview page uses the names too, recording or not.
        _names.Forget();
        if (!Running) return;
        _last = null;
        _open = default;
        history.Break(DateTime.UtcNow, text);
    }

    // LECE raises these for every player in the area.
    bool IsLocal(uint entityId) => ctx.Game.World.GetLocalPlayer() is not { } me || me.EntityId == entityId;

    void OnDied(PlayerDiedEventArgs e)
    {
        if (IsLocal(e.EntityId)) history.Note(DateTime.UtcNow, OverlayClientLang.T("You died", "您已死亡"));
    }

    void OnRespawned(PlayerRespawnedEventArgs e)
    {
        if (IsLocal(e.EntityId)) history.Note(DateTime.UtcNow, OverlayClientLang.T("You are alive again", "您已复活"));
    }

    /// <summary>Call once per frame. Does nothing when LECE reports the actions.</summary>
    public void Frame()
    {
        if (!Running || Exact || ctx.Game.Player.GetActorState() is not { } now) return;
        ActorStateInfo? last = _last;
        _last = now;
        // LECE's "current skill id" is the action's type; the skill is looked up from it.
        bool ran = last is { IsExecutingAction: true }, runs = now.IsExecutingAction;
        bool same = ran && runs && last!.CurrentActionSeq == now.CurrentActionSeq
            && last.CurrentSkillId == now.CurrentSkillId;
        ushort walked = last?.QueuedSkillId ?? 0, walks = now.QueuedSkillId;
        // Both ends come first: a walk is over before the skill it led to starts.
        if (ran && !same) Add(last!, ActionRowKind.Ended, movement: false, _open.Main);
        if (walked != 0 && walked != walks) Add(last!, ActionRowKind.Ended, movement: true, _open.Move);
        if (runs && !same) Add(now, ActionRowKind.Started, movement: false, _open.Main = Open(now.CurrentSkillId));
        if (walks != 0 && walks != walked) Add(now, ActionRowKind.Started, movement: true, _open.Move = Open(walks));
    }

    Slot Open(ushort type)
    {
        ushort skill = _names.SkillOf(type);
        return new(++_sampled, skill, _names.Of(skill, type));
    }

    void Add(ActorStateInfo state, ActionRowKind kind, bool movement, Slot slot)
    {
        history.Add(new(DateTime.UtcNow, kind, ActionSource.ClientSample)
        {
            Frame = ctx.Game.Lifecycle.FrameCount,
            Movement = movement,
            End = kind == ActionRowKind.Ended ? ActionEnd.Gone : ActionEnd.None,
            Instance = slot.Instance,
            EntityId = state.EntityId,
            SkillId = slot.Skill,
            TypeId = movement ? state.QueuedSkillId : state.CurrentSkillId,
            // The walking slot's number and target are not in the snapshot.
            Sequence = movement ? (ushort)0 : state.CurrentActionSeq,
            Flags = movement ? (ushort)0 : state.CurrentActionFlags,
            TargetEntityId = movement ? 0 : state.TargetEntityId,
            TargetX = movement ? 0 : state.TargetGridX,
            TargetY = movement ? 0 : state.TargetGridY,
            Name = slot.Name,
        });
    }
}

/// <summary>Readable names for skill and action type ids, from the game's own tables.</summary>
internal sealed class ActionNames(IClientContext ctx)
{
    readonly Dictionary<ushort, (string Name, ushort Type)> _skills = [];
    Dictionary<ushort, string>? _types;
    long _readAgainAtMs, _typesAskedAtMs;

    /// <summary>
    /// Skill ids belong to the character's current gems, so none is carried into the next area.
    /// </summary>
    public void Forget()
    {
        _skills.Clear();
        _readAgainAtMs = 0;
    }

    public string Of(ushort skill, ushort type)
    {
        if (skill != 0 && Skill(skill) is { Length: > 0 } name) return name;
        return TypeName(type);
    }

    public string TypeName(ushort type)
    {
        if (type == 0) return "-";
        long now = Environment.TickCount64;
        // The game may not have loaded the table yet. Looking for a missing one is not free either.
        if (_types is null && now - _typesAskedAtMs >= 1000)
        {
            _typesAskedAtMs = now;
            _types = ReadTypes(ctx.Game.DatTables);
        }
        return _types is not null && _types.TryGetValue(type, out string? id) && id.Length > 0 ? id : $"0x{type:x4}";
    }

    /// <summary>
    /// Every action type, or null when the table is missing, empty or fails part-way, so that it is asked for again.
    /// </summary>
    internal static Dictionary<ushort, string>? ReadTypes(IDatTableService tables)
    {
        try
        {
            if (tables.GetTable("ActionTypes") is not { } table) return null;
            Dictionary<ushort, string> types = [];
            foreach (IDatRow row in table.Rows) types.TryAdd((ushort)row.GetInt32("HASH16"), row.GetString("Id"));
            return types.Count > 0 ? types : null;
        }
        // Another mod's table file can be unreadable. LECE switches a mod off after a few errors it did not catch.
        catch (Exception) { return null; }
    }

    /// <summary>The skill that uses this action type, or 0 when none or several do.</summary>
    public ushort SkillOf(ushort type)
    {
        if (type == 0) return 0;
        Refresh();
        ushort found = 0;
        foreach (var (id, skill) in _skills)
        {
            if (skill.Type != type) continue;
            if (found != 0) return 0;
            found = id;
        }
        return found;
    }

    string? Skill(ushort id)
    {
        Refresh();
        return _skills.TryGetValue(id, out var known) ? known.Name : null;
    }

    /// <summary>Gems can change at any moment, but reading every skill for each action is not free.</summary>
    void Refresh()
    {
        long now = Environment.TickCount64;
        if (now < _readAgainAtMs) return;
        IReadOnlyList<ActorSkillInfo> skills = ctx.Game.Player.GetSkills();
        string[]? names = ReadNames(ctx.Game.DatTables, skills);
        // A table that cannot be read is looked up in the game's files each time.
        _readAgainAtMs = now + (names is null ? 1000 : 250);
        _skills.Clear();
        for (int i = 0; i < skills.Count; i++)
        {
            ActorSkillInfo s = skills[i];
            // Until the table can be read, the internal names still tell the skills apart.
            _skills[s.SkillId] = (names?[i] is { Length: > 0 } name ? name : s.InternalId, s.ActionTypeId);
        }
    }

    /// <summary>
    /// The name the game shows for each skill, empty where it has none, or null under the same conditions as
    /// <see cref="ReadTypes"/>.
    /// </summary>
    static string[]? ReadNames(IDatTableService tables, IReadOnlyList<ActorSkillInfo> skills)
    {
        try
        {
            if (tables.GetTable("ActiveSkills") is not { RowCount: > 0 } table) return null;
            return [.. skills.Select(s => table.FindById(s.InternalId)?.GetString("DisplayedName") ?? "")];
        }
        catch (Exception) { return null; }
    }
}

#if LECE_ACTION_EVENTS
/// <summary>
/// The only code that names LECE's action events. On a LECE without them it does not load, and sampling takes over.
/// </summary>
static class LeceActionEvents
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Available(IClientContext ctx) => ctx.Game.Player.ActionEventsAvailable;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static IDisposable Subscribe(IClientContext ctx, ActionHistory history, ActionNames names)
    {
        IPlayerService player = ctx.Game.Player;
        long last = 0;
        void OnAction(PlayerActionEvent e)
        {
            if (last != 0 && e.Order > last + 1)
                history.Break(e.TimestampUtc, OverlayClientLang.IsZh() ? $"遗漏了 {e.Order - last - 1} 个事件"
                    : $"{e.Order - last - 1} event(s) missed");
            last = e.Order;
            history.Add(new(e.TimestampUtc, e.Kind switch
            {
                PlayerActionEventKind.Started => ActionRowKind.Started,
                PlayerActionEventKind.Ended => ActionRowKind.Ended,
                _ => ActionRowKind.Rejected,
            }, ActionSource.ClientEvent)
            {
                Frame = ctx.Game.Lifecycle.FrameCount,
                Movement = e.Slot == PlayerActionSlot.Movement,
                End = e.Outcome switch
                {
                    PlayerActionOutcome.Finished => ActionEnd.Finished,
                    PlayerActionOutcome.Replaced => ActionEnd.Replaced,
                    PlayerActionOutcome.Stopped => ActionEnd.Stopped,
                    PlayerActionOutcome.HandedOver => ActionEnd.HandedOver,
                    PlayerActionOutcome.Ended => ActionEnd.MoveEnded,
                    PlayerActionOutcome.NotAdmitted => ActionEnd.NotAdmitted,
                    PlayerActionOutcome.Discarded => ActionEnd.Discarded,
                    PlayerActionOutcome.NotExecuted => ActionEnd.NotExecuted,
                    _ => ActionEnd.None,
                },
                Instance = e.Instance,
                EntityId = e.EntityId,
                SkillId = e.SkillId,
                TypeId = e.ActionTypeId,
                Sequence = e.Sequence,
                Flags = e.Flags,
                Stage = e.Stage,
                NextSkillId = e.NextSkillId,
                TargetEntityId = e.TargetEntityId,
                TargetX = e.TargetGridX,
                TargetY = e.TargetGridY,
                Name = names.Of(e.SkillId, e.ActionTypeId),
                NextName = names.Of(e.NextSkillId, 0),
            });
        }
        player.ActionChanged += OnAction;
        return new Unsubscriber(() => player.ActionChanged -= OnAction);
    }

    sealed class Unsubscriber(Action undo) : IDisposable
    {
        public void Dispose() => undo();
    }
}
#endif
