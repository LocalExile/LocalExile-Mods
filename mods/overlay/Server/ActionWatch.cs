using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.Overlay;

/// <summary>
/// The server's view of a character's own actions: requests received and starts sent, with the server's clock. Records
/// only for characters whose overlay keeps asking, and stops <see cref="IdleMs"/> after the last question. Kept per
/// character rather than per <see cref="Player"/>, which is a new object after every area change.
/// </summary>
internal sealed class ActionWatch
{
    public const int Capacity = 512, MaxPerReply = 200;
    public const int Received = 1, Started = 2, ChannelEnded = 3, InstantReceived = 4, InstantUsed = 5;
    public const long IdleMs = 5000;

    internal sealed class Log(long session, long askedAtMs)
    {
        readonly OverlayServerAction[] _ring = new OverlayServerAction[Capacity];
        long _last;
        public readonly long Session = session;
        /// <summary>Set before others can see the log, or they would take a new one for abandoned.</summary>
        public long AskedAtMs = askedAtMs;

        public void Add(OverlayServerAction action)
        {
            lock (_ring)
            {
                long order = ++_last;
                _ring[order % Capacity] = action with { Order = order };
            }
        }

        /// <summary>
        /// Everything after <paramref name="after"/>, oldest first, at most <see cref="MaxPerReply"/>.
        /// </summary>
        public (long Lost, bool More, List<OverlayServerAction> Events) Read(long after)
        {
            var events = new List<OverlayServerAction>();
            lock (_ring)
            {
                after = Math.Clamp(after, 0, _last);
                long first = Math.Max(after + 1, _last - Capacity + 1);
                long end = Math.Min(_last, first + MaxPerReply - 1);
                for (long order = first; order <= end; order++) events.Add(_ring[order % Capacity]);
                return (first - after - 1, end < _last, events);
            }
        }
    }

    readonly ConcurrentDictionary<Guid, Log> _logs = new();
    readonly ConditionalWeakTable<Player, StrongBox<long>> _stays = new();
    long _sessions = Environment.TickCount64, _lastStay;

    static long UtcMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    long StayOf(Player player) => _stays.GetValue(player, _ => new(Interlocked.Increment(ref _lastStay))).Value;

    void Add(Log log, Player player, int kind, ushort skill, ushort sequence, uint target, int x, int y) =>
        log.Add(new(0, UtcMs, kind, player.Id, skill, sequence, target, x, y, StayOf(player)));

    Log? Of(Player player)
    {
        if (_logs.IsEmpty || player.Character.Id is not { } id || !_logs.TryGetValue(id, out Log? log)) return null;
        if (Environment.TickCount64 - Volatile.Read(ref log.AskedAtMs) <= IdleMs) return log;
        _logs.TryRemove(KeyValuePair.Create(id, log));
        return null;
    }

    public OverlayActionResp? Answer(Player player, long session, long after)
    {
        if (player.Character.Id is not { } id) return null;
        long now = Environment.TickCount64;
        // Characters that stopped asking and never act again would otherwise stay.
        foreach (var (key, old) in _logs)
            if (now - Volatile.Read(ref old.AskedAtMs) > IdleMs) _logs.TryRemove(KeyValuePair.Create(key, old));

        Log log = _logs.GetOrAdd(id, _ => new Log(Interlocked.Increment(ref _sessions), now));
        Volatile.Write(ref log.AskedAtMs, now);
        var (lost, more, events) = log.Read(log.Session == session ? after : 0);
        return new(log.Session, UtcMs, lost, more, events, StayOf(player));
    }

    public void Forget(Player player)
    {
        if (player.Character.Id is { } id) _logs.TryRemove(id, out _);
    }

    public void Clear() => _logs.Clear();

    /// <summary>A client message that asks for an action, before the server decides anything about it.</summary>
    public void OnRequest(Player player, ushort opcode, byte[] bytes)
    {
        if (Of(player) is not { } log) return;
        switch (opcode)
        {
            // The server also makes 0x25 messages of its own; their sequences start at 0x8000.
            case InstanceProtocol.UseSkillAtLocationId when !player.Connection.LockstepConfirmed:
                var at = InstanceProtocol.ReadUseSkillAtLocation(bytes);
                if (at.Slot < 0x8000) Add(log, player, Received, at.SkillId, at.Slot, 0, at.X, at.Y);
                break;
            case InstanceTransfer.UseSkillOnObjectId when !player.Connection.LockstepConfirmed:
                var on = InstanceTransfer.ReadUseSkillOnObject(bytes);
                if (on.Sequence < 0x8000) Add(log, player, Received, on.SkillId, on.Sequence, on.TargetId, 0, 0);
                break;
            case InstanceProtocol.LockstepMoveStartId:
                var move = InstanceProtocol.ReadLockstepMoveStart(bytes);
                Add(log, player, Received, move.SkillId, 0, 0, move.Dx, move.Dy);
                break;
            case InstanceProtocol.LockstepUseOnObjectId:
                var use = InstanceProtocol.ReadLockstepUseOnObject(bytes);
                Add(log, player, Received, use.SkillId, 0, use.ObjectId, 0, 0);
                break;
            case InstanceProtocol.UseInstantSkillAtLocationId:
                var spot = InstanceProtocol.ReadUseInstantSkillAtLocation(bytes);
                Add(log, player, InstantReceived, spot.SkillId, 0, 0, (int)spot.X, (int)spot.Y);
                break;
            case InstanceProtocol.UseInstantSkillId:
                var self = InstanceProtocol.ReadUseInstantSkill(bytes);
                Add(log, player, InstantReceived, self.SkillId, 0, self.TargetId, 0, 0);
                break;
        }
    }

    /// <summary>
    /// A message on its way to <paramref name="player"/>. Runs inside the send path: read, never send.
    /// </summary>
    public void OnOutgoing(Player player, byte[] bytes)
    {
        if (_logs.IsEmpty || bytes.Length < 6 || bytes[0] != 0x01 || bytes[1] is not (0xab or 0xae or 0xce)) return;
        if (BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(2)) != player.Id || Of(player) is not { } log) return;
        if (bytes[1] == 0xae)
        {
            if (bytes.Length >= 14)
                Add(log, player, ChannelEnded, 0, BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(12)), 0, 0, 0);
        }
        else if (bytes[1] == 0xce)
        {
            // S→C 0x1ce: object, order, checkpoint, skill, sequence, flags. Flag 0x80 marks one the server triggered by
            // itself.
            if (bytes.Length >= 18 && (bytes[17] & 0x80) == 0)
                Add(log, player, InstantUsed, BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(12)), 0, 0, 0, 0);
        }
        else if (TryReadStart(bytes, out var start))
            Add(log, player, Started, start.Skill, start.Sequence, start.Target, start.X, start.Y);
    }

    /// <summary>
    /// S→C 0x1ab as <see cref="InstanceProtocol.ActionStarted"/> writes it. Other messages can follow in the same
    /// array, so it is read from the front: id, object, order, header and flags, a target id with flag 0x80, position,
    /// aim, skill, sequence.
    /// </summary>
    internal static bool TryReadStart(ReadOnlySpan<byte> m,
        out (ushort Skill, ushort Sequence, uint Target, int X, int Y) start)
    {
        start = default;
        if (m.Length < 14 || BinaryPrimitives.ReadUInt16BigEndian(m) != 0x01ab) return false;
        ushort flags = BinaryPrimitives.ReadUInt16BigEndian(m[12..]);
        int at = 14;
        uint target = 0;
        if ((flags & 0x80) != 0)
        {
            if (m.Length < at + 4) return false;
            target = BinaryPrimitives.ReadUInt32BigEndian(m[at..]);
            at += 4;
        }
        Span<int> cells = stackalloc int[4];
        foreach (ref int cell in cells)
            if (!TryReadCompact(m, ref at, out cell)) return false;
        if (at + 4 > m.Length) return false;
        start = (BinaryPrimitives.ReadUInt16BigEndian(m[at..]), BinaryPrimitives.ReadUInt16BigEndian(m[(at + 2)..]),
            target, cells[2], cells[3]);
        return true;
    }

    /// <summary>
    /// The signed number <see cref="InstanceProtocol.CompactInt"/> writes; the server has no public reader for it.
    /// </summary>
    static bool TryReadCompact(ReadOnlySpan<byte> m, ref int at, out int value)
    {
        value = 0;
        if (at >= m.Length) return false;
        byte first = m[at];
        int length = first switch { < 0x80 => 1, < 0xc0 => 2, < 0xe0 => 3, < 0xf0 => 4, _ => 5 };
        if (at + length > m.Length) return false;
        uint bits = length == 5 ? 0u : first;
        for (int i = 1; i < length; i++) bits = (bits << 8) | m[at + i];
        int unused = length == 5 ? 0 : 32 - (7 * length);
        value = (int)(bits << unused) >> unused;
        at += length;
        return true;
    }
}
