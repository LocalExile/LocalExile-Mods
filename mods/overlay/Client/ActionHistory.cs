using System.Globalization;

namespace LocalExile.Mods.Overlay.Client;

internal enum ActionRowKind : byte { Started, Ended, Rejected, Note }

/// <summary>Why the client says an action ended or never ran. None of these is the server's verdict.</summary>
internal enum ActionEnd : byte
{
    None, Finished, Replaced, Stopped, HandedOver, MoveEnded, NotAdmitted, Discarded, NotExecuted,
    /// <summary>Ended early while another action was waiting, but that one did not start at once.</summary>
    Interrupted,
    /// <summary>Sampled only: the action was gone at the next look.</summary>
    Gone,
}

internal enum ActionSource : byte
{
    /// <summary>LECE reported it from the client's own action functions.</summary>
    ClientEvent,
    /// <summary>Seen by looking at the character once per frame.</summary>
    ClientSample,
    /// <summary>A line the overlay adds itself, such as an area change.</summary>
    Overlay,
    /// <summary>Only the server reported it. Instant skills never take one of the client's action slots.</summary>
    Server,
}

internal sealed record ActionRow(DateTime Utc, ActionRowKind Kind, ActionSource Source)
{
    public long Id { get; init; }
    /// <summary>Which stay in an area this belongs to. Ids and action numbers start over in the next one.</summary>
    public int Area { get; init; }
    /// <summary>The server was asked to report its side when this happened.</summary>
    public bool Watched { get; init; }
    public long Frame { get; init; }
    public bool Movement { get; init; }
    public ActionEnd End { get; set; }
    public uint Instance { get; init; }
    /// <summary>The first action of a walk that went on without a pause. Otherwise the action itself.</summary>
    public uint Walk { get; init; }
    /// <summary>The client counts its actions from 1 again in the next one.</summary>
    public int Recording { get; init; }
    /// <summary>
    /// 1 for the first action of a walk, and so on. A held button makes 20 to 30 a second, even against a wall.
    /// </summary>
    public int Step { get; init; }
    public uint EntityId { get; init; }
    public ushort SkillId { get; init; }
    public ushort TypeId { get; init; }
    public ushort Sequence { get; init; }
    public ushort Flags { get; init; }
    public byte Stage { get; init; }
    public ushort NextSkillId { get; init; }
    public uint TargetEntityId { get; init; }
    public int TargetX { get; init; }
    public int TargetY { get; init; }
    /// <summary>Since the start of the action, or of the whole walk.</summary>
    public TimeSpan? Duration { get; init; }
    /// <summary>The server's record when the row was made from it.</summary>
    public ServerAction? Server { get; init; }
    /// <summary>Readable action, or the text of a note.</summary>
    public string Name { get; init; } = "";
    /// <summary>Kept like the name, because skill ids can mean other gems later.</summary>
    public string NextName { get; init; } = "";

    // Text is made once per row, when it is first drawn.
    string? _time, _ids, _sequence, _frame, _lasted;
    public string TimeText => _time ??= Utc.ToLocalTime().ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
    public string IdsText =>
        _ids ??= Kind == ActionRowKind.Note ? "" : SkillId == 0 ? $"? / {TypeId:x4}" : $"{SkillId:x4} / {TypeId:x4}";
    public string SequenceText => _sequence ??= Sequence == 0 ? "" : Sequence.ToString(CultureInfo.InvariantCulture);
    public string FrameText => _frame ??= Frame.ToString(CultureInfo.InvariantCulture);
    public string LastedText =>
        _lasted ??= Duration is { } d ? string.Create(CultureInfo.InvariantCulture, $"{d.TotalMilliseconds:0} ms") : "";
}

/// <summary>
/// The newest action rows, up to a fixed number. Freezing holds what is shown while rows keep arriving; resuming shows
/// the ones that arrived meanwhile.
/// </summary>
internal sealed class ActionHistory(int capacity)
{
    readonly ActionRow[] _rows = new ActionRow[capacity];
    readonly Dictionary<uint, (DateTime Since, uint Walk, int Step)> _open = [];
    /// <summary>The walk that ended last. Another one right after it belongs to the same held button.</summary>
    (DateTime Utc, ushort SkillId, DateTime Since, uint Walk, int Step) _walked;
    static readonly TimeSpan NoPause = TimeSpan.FromMilliseconds(50);
    /// <summary>The last action that ended while another was waiting.</summary>
    ActionRow? _cutShort;
    static readonly TimeSpan AtOnce = TimeSpan.FromMilliseconds(5);
    readonly List<ActionRow> _shown = [];
    ActionRow[]? _frozen;
    long _added, _cleared, _frozenAt;
    int _recording;
    (long Added, string Text, bool Moves, bool Rejected, bool Steps, bool Frozen)? _shownFor;

    public int Capacity => capacity;
    /// <summary>Stamped on every new row.</summary>
    public int Area { get; set; }
    /// <summary>Stamped on every new row.</summary>
    public bool Watched { get; set; }
    public bool Frozen => _frozen is not null;
    /// <summary>Rows held, whether shown or not.</summary>
    public int Count => (int)Math.Min(_added - _cleared, capacity);
    /// <summary>Rows that arrived since the view was frozen, including any that no longer fit.</summary>
    public long NewWhileFrozen => Frozen ? _added - Math.Max(_frozenAt, _cleared) : 0;

    public ActionRow Add(ActionRow row)
    {
        if (row.Kind is ActionRowKind.Started)
        {
            bool on = row.Movement && _walked.Step > 0 && _walked.SkillId == row.SkillId
                && row.Utc - _walked.Utc < NoPause;
            (DateTime since, uint walk, int step) = on ? (_walked.Since, _walked.Walk, _walked.Step + 1)
                : (row.Utc, _open.TryGetValue(row.Instance, out var approach) ? approach.Walk : row.Instance, 1);
            _open[row.Instance] = (since, walk, step);
            row = row with { Walk = walk, Step = step };
            if (_cutShort is { } cut && row.Source != ActionSource.Server && row.Utc - cut.Utc < AtOnce
                && cut.NextSkillId != 0 && cut.NextSkillId == row.SkillId)
                cut.End = ActionEnd.Replaced;
        }
        else if (row.Kind is ActionRowKind.Ended && _open.TryGetValue(row.Instance, out var started))
        {
            row = row with { Duration = row.Utc - started.Since, Walk = started.Walk, Step = started.Step };
            // After its approach the same action goes on in the main slot.
            if (row.End != ActionEnd.HandedOver) _open.Remove(row.Instance);
        }
        if (row.Movement) _walked = row is { Kind: ActionRowKind.Ended, End: not ActionEnd.HandedOver, Duration: { } d }
            ? (row.Utc, row.SkillId, row.Utc - d, row.Walk, row.Step) : default;
        // Ends can be missed; at most one action per slot is open, so anything beyond that is left over.
        if (_open.Count > 16) _open.Clear();

        row = row with { Id = ++_added, Area = Area, Watched = Watched, Recording = _recording };
        // LECE only knows that something was waiting. A stun ends the action too, and then nothing takes over yet.
        if (row.End == ActionEnd.Replaced) (_cutShort = row).End = ActionEnd.Interrupted;
        long at = _added;
        // The server's rows arrive late. Put them where they belong among the newest.
        for (; row.Source == ActionSource.Server && at - 1 > Math.Max(_cleared, _added - Math.Min(256, capacity))
            && _rows[(at - 1) % capacity].Utc > row.Utc; at--)
            _rows[at % capacity] = _rows[(at - 1) % capacity];
        _rows[at % capacity] = row;
        return row;
    }

    /// <summary>
    /// Adds a line that is not an action. Open actions are forgotten: what follows cannot be their end.
    /// </summary>
    public void Break(DateTime utc, string text)
    {
        _open.Clear();
        _walked = default;
        _cutShort = null;
        _recording++;
        Note(utc, text);
    }

    public void Note(DateTime utc, string text) =>
        Add(new(utc, ActionRowKind.Note, ActionSource.Overlay) { Name = text });

    public void Clear()
    {
        _cleared = _added;
        if (Frozen) _frozen = [];
        Array.Clear(_rows);
        _shownFor = null;
    }

    public void Freeze()
    {
        if (Frozen) return;
        _frozen = NewestFirst().ToArray();
        _frozenAt = _added;
    }

    public void Resume() => _frozen = null;

    public IEnumerable<ActionRow> NewestFirst()
    {
        for (int i = 0; i < Count; i++) yield return _rows[(_added - i) % capacity];
    }

    /// <summary>
    /// Newest first. The same list is returned until something changes. Unless every step is asked for, a walk without
    /// a pause is one start and one end, and the walk of no time at all before a skill that is already in range is left
    /// out.
    /// </summary>
    public IReadOnlyList<ActionRow> Shown(string text, bool moves, bool rejected, bool steps = false)
    {
        var key = (Frozen ? _frozenAt : _added, text, moves, rejected, steps, Frozen);
        if (_shownFor == key) return _shown;
        _shownFor = key;
        _shown.Clear();
        uint folded = 0;
        bool goesOn = false;
        foreach (ActionRow row in _frozen ?? NewestFirst())
        {
            if (row.Kind != ActionRowKind.Note)
            {
                if (row.Movement && !steps)
                {
                    bool ended = row.Kind == ActionRowKind.Ended;
                    if (ended && goesOn)
                    {
                        goesOn = false;
                        continue;
                    }
                    if (row is { End: ActionEnd.HandedOver, Step: 1, Duration.TotalMilliseconds: < 2 })
                    {
                        folded = row.Instance;
                        continue;
                    }
                    if (row.Kind == ActionRowKind.Started && row.Instance == folded)
                    {
                        folded = 0;
                        continue;
                    }
                    if (row.Kind == ActionRowKind.Started && (goesOn = row.Step > 1)) continue;
                }
                if (!moves && row.Movement || !rejected && row.Kind == ActionRowKind.Rejected) continue;
                if (text.Length > 0 && !Matches(row, text)) continue;
            }
            _shown.Add(row);
        }
        return _shown;
    }

    static bool Matches(ActionRow row, string text) =>
        row.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
        || row.IdsText.Contains(text, StringComparison.OrdinalIgnoreCase)
        || row.SequenceText.Contains(text, StringComparison.Ordinal);
}

/// <summary>What the server did with one action number. All times are the server's clock; 0 means not seen.</summary>
internal sealed class ServerAction
{
    public ushort SkillId;
    public long ReceivedMs, StartedMs, ChannelEndedMs;
    /// <summary>An instant skill. Its use is matched to the request by skill alone.</summary>
    public bool Instant;
    /// <summary>
    /// How often the client asked before the server answered. It repeats an instant skill while the key is down.
    /// </summary>
    public int Requests = 1;
    public long LastAskedMs;
    /// <summary>The request carried no number (Lockstep) and was matched by skill and order alone.</summary>
    public bool RequestInferred;
    /// <summary>The request and the start were paired by skill, not by a shared number.</summary>
    public bool Inferred => RequestInferred || Instant;
    /// <summary>Server time between receiving the request and sending the start.</summary>
    public long? ReplyMs => ReceivedMs != 0 && StartedMs != 0 ? StartedMs - ReceivedMs : null;

    (bool Zh, long Received, long Started, string Text) _label;

    public string Label(bool zh)
    {
        if (_label.Text is null || (_label.Zh, _label.Received, _label.Started) != (zh, ReceivedMs, StartedMs))
            _label = (zh, ReceivedMs, StartedMs, Instant
                ? ReplyMs is { } used ? zh ? $"约 {used} 毫秒后使用" : $"used in ~{used} ms" : zh
                    ? "已收到，未使用" : "got it, not used"
                : StartedMs == 0 ? zh ? "已收到，未见开始" : "got it, no start"
                : ReplyMs is not { } ms ? zh ? "已开始" : "started"
                : zh ? $"{(RequestInferred ? "约 " : "")}{ms} 毫秒后开始"
                    : $"started in {(RequestInferred ? "~" : "")}{ms} ms");
        return _label.Text!;
    }
}

/// <summary>
/// The server's action times by the number both sides share. In Predictive the client picks the number and the server
/// repeats it. In Lockstep the server picks it (0x8000 and up), so the request before it can only be inferred.
/// </summary>
internal sealed class ServerActions(int capacity)
{
    const long LongestGuessMs = 2000, SamePressMs = 250;
    /// <summary>
    /// At up to 30 actions a second the client's 32,767 numbers last 18 minutes. A channel's end can come any time.
    /// </summary>
    const long ReusedAfterMs = 600_000;
    readonly Dictionary<(int Area, uint Object, ushort Sequence), ServerAction> _actions = [];
    readonly Queue<(int, uint, ushort)> _order = [];
    readonly Dictionary<(int Area, uint Object, ushort Skill), long> _requests = [];
    readonly Dictionary<(int Area, uint Object, ushort Skill), ServerAction> _instants = [];
    /// <summary>The client's area number for each of the server's stays.</summary>
    readonly Dictionary<long, int> _areas = [];

    int _area;

    /// <summary>Instant skills reported by the last <see cref="Read"/>, oldest first.</summary>
    public List<(OverlayServerAction Request, ServerAction Action)> NewInstants { get; } = [];

    public long Session { get; private set; }
    public long Last { get; private set; }

    /// <summary>
    /// Takes in a reply. Returns how many actions the server had to drop, or null when it started over. Requests for
    /// instant skills from before <paramref name="instantsFromMs"/>, in server time, get no row.
    /// </summary>
    public long? Read(OverlayActionResp reply, long instantsFromMs = 0)
    {
        bool restarted = Session != 0 && Session != reply.Session;
        if (Session != reply.Session)
        {
            Last = 0;
            _areas.Clear();
        }
        Session = reply.Session;
        // Written on every reply: a reply that overtakes the client's own area change names the new stay too early, and
        // the next one corrects it.
        _areas[reply.Stay] = _area;
        NewInstants.Clear();
        foreach (OverlayServerAction e in reply.Events)
        {
            // Two requests can be under way at once; the second reply repeats the first.
            if (e.Order <= Last) continue;
            Last = e.Order;
            // The first reply after an area change still brings the last events of the one before. A stay that never
            // got a reply is unknown here, and none of its rows expect one.
            if (_areas.TryGetValue(e.Stay, out int area)) Add(e, area, instantsFromMs);
        }
        return restarted ? null : reply.Lost;
    }

    void Add(OverlayServerAction e, int area, long instantsFromMs)
    {
        var bySkill = (area, e.ObjectId, e.SkillId);
        if (e.Kind == 1 && e.Sequence == 0)
        {
            if (_requests.Count > 64) _requests.Clear();
            _requests[bySkill] = e.TimeMs;
            return;
        }
        if (e.Kind == 4)
        {
            if (e.TimeMs < instantsFromMs) return;
            if (_instants.TryGetValue(bySkill, out ServerAction? open) && open.ReceivedMs >= instantsFromMs
                && e.TimeMs - open.LastAskedMs <= SamePressMs)
            {
                open.Requests++;
                open.LastAskedMs = e.TimeMs;
                return;
            }
            if (_instants.Count > 64) _instants.Clear();
            var instant = new ServerAction { SkillId = e.SkillId, Instant = true, ReceivedMs = e.TimeMs,
                LastAskedMs = e.TimeMs };
            _instants[bySkill] = instant;
            NewInstants.Add((e, instant));
            return;
        }
        if (e.Kind == 5)
        {
            if (_instants.Remove(bySkill, out ServerAction? asked) && e.TimeMs - asked.LastAskedMs <= LongestGuessMs)
                asked.StartedMs = e.TimeMs;
            return;
        }
        var key = (area, e.ObjectId, e.Sequence);
        if (!_actions.TryGetValue(key, out ServerAction? action)
            || e.Kind != 3 && e.TimeMs - Math.Max(action.ReceivedMs, action.StartedMs) > ReusedAfterMs)
        {
            if (action is null)
            {
                _order.Enqueue(key);
                if (_order.Count > capacity) _actions.Remove(_order.Dequeue());
            }
            _actions[key] = action = new() { SkillId = e.SkillId };
        }
        // The first one counts: later ones with the same number are updates of the same action.
        switch (e.Kind)
        {
            case 1 when action.ReceivedMs == 0: action.ReceivedMs = e.TimeMs; break;
            case 2 when action.StartedMs == 0:
                action.StartedMs = e.TimeMs;
                if (action.ReceivedMs == 0 && e.Sequence >= 0x8000
                    && _requests.Remove(bySkill, out long askedMs) && e.TimeMs - askedMs <= LongestGuessMs)
                    (action.ReceivedMs, action.RequestInferred) = (askedMs, true);
                break;
            case 3 when action.ChannelEndedMs == 0: action.ChannelEndedMs = e.TimeMs; break;
        }
    }

    /// <summary>The same number used for another skill is another action.</summary>
    public ServerAction? Find(int area, uint objectId, ushort sequence, ushort skill) =>
        _actions.TryGetValue((area, objectId, sequence), out ServerAction? a)
            && (skill == 0 || a.SkillId == 0 || a.SkillId == skill) ? a : null;

    /// <summary>The rows are gone, so a key that is still held needs a new one.</summary>
    public void ForgetInstants() => _instants.Clear();

    /// <summary>
    /// Later actions belong to a new stay. Those of earlier ones stay available to the rows still listed.
    /// </summary>
    public void NewArea(int area) => _area = area;
}
