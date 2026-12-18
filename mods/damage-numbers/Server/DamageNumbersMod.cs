using System.Buffers;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

namespace LocalExile.Mods.DamageNumbers;

/// <summary>
/// Sends the damage a player deals to monsters (hits, and damage over time merged per target and type) to the
/// damage-numbers client half, which draws it above the monster. Cosmetic: the values are the event's own.
/// </summary>
public sealed class DamageNumbersMod : IMod, IDisposable
{
    const long DotIntervalMs = 500;
    const string Usage = "/dmgnumbers on|off (floating damage numbers over the monsters you hit; needs the damage-numbers client mod)";

    // DamageNumbersProtocol.Types order: Physical, Fire, Cold, Lightning, Chaos.
    static readonly DamageType[] Order = [DamageType.Physical, DamageType.Fire, DamageType.Cold, DamageType.Lightning, DamageType.Chaos];

    sealed class DotTotal
    {
        public long Amount;
        public int Type;
        public bool Killing;
        public long LastSentMs = -DotIntervalMs * 2;
        public long LastEventMs;
        public long Pool;
        public long Overkill;
    }

    sealed class State
    {
        public readonly object Gate = new();
        public readonly List<DamageNumber> Pending = new();
        public readonly Dictionary<(uint Target, int Type), DotTotal> Dots = new();
    }

    readonly ConcurrentDictionary<Player, State> _states = new();
    readonly ConcurrentDictionary<string, bool> _turnedOff = new(StringComparer.Ordinal);
    readonly NativeBridgeProtocol _bridge = new();
    readonly List<IDisposable> _subscriptions = [];
    Choices _choices = new(true, true, true, 1.0, "friz", "rolling", true, true, false, true, 15, 0, true, true, true);

    public sealed record Choices(bool Enabled, bool ShowDamageOverTime, bool ShowMinions, double Scale, string Font,
        string Style, bool SizeByLife, bool ColourByLife, bool ColourByType, bool CritStamps, double BigHitPercent,
        double StampMinPercent, bool KillBursts, bool Overkill, bool Animations);

    // The client's part of the settings, as the batch carries them.
    static DisplayOptions DisplayOf(Choices c) => new(c.Style, c.SizeByLife, c.ColourByLife, c.ColourByType, c.CritStamps,
        c.BigHitPercent, c.StampMinPercent, c.KillBursts, c.Overkill, c.Animations);

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        _choices = mod.Settings<Choices>();
        _subscriptions.Add(GameEvents.MonsterHitDealt.Add(id, OnHit));
        _subscriptions.Add(GameEvents.MonsterDamageOverTime.Add(id, OnDamageOverTime));
        _subscriptions.Add(GameEvents.AreaTick.Add(id, GameEvents.Always(Tick)));
        _subscriptions.Add(GameEvents.Packet(InstanceRulesets.ActionId).Add(id,
            (player, message) => _bridge.TryHandleRulesetActionAsync(player, message)));
        _subscriptions.Add(GameEvents.PlayerLeaving.Add(id, (player, why) =>
        {
            _states.TryRemove(player, out _);
            _bridge.Remove(player);
            return Task.CompletedTask;
        }));
        _subscriptions.Add(GameEvents.Command(id, "dmgnumbers", Usage, async (player, args) =>
        {
            string name = Program.CharacterName(player);
            string arg = args.Length > 0 ? args[0].ToLowerInvariant() : string.Empty;
            if (arg is "on") _turnedOff.TryRemove(name, out _);
            else if (arg is "off") _turnedOff[name] = true;
            else if (arg.Length != 0) { await player.Commands!.Reply(Usage); return; }

            bool on = !_turnedOff.ContainsKey(name);
            string note = !_choices.Enabled ? " (off for everyone: the server setting enabled is false)"
                : !_bridge.IsPluginReady(player) ? " (no damage-numbers client mod detected: nothing is shown)"
                : string.Empty;
            await player.Commands!.Reply($"Damage numbers: {(on ? "on" : "off")}{note}.");
        }));
    }

    public void Dispose()
    {
        foreach (var sub in _subscriptions) sub.Dispose();
        _subscriptions.Clear();
        _bridge.Clear();
        _states.Clear();
        _turnedOff.Clear();
    }

    // Target maximum life plus maximum energy shield: the base the client sizes and colours a hit by.
    static long PoolOf(SpawnedMonster target) =>
        (long)target.MaxLife + Game.MonsterEnergyShieldOf(target).Max;

    // Damage past what was left of the target's life and energy shield, on a killing blow.
    static int OverkillOf(bool killing, int damage, int lifeLost, int shieldLost) =>
        killing ? (int)Math.Max(0L, (long)damage - lifeLost - shieldLost) : 0;

    static int TypeIndex(DamageType type) => type switch
    {
        DamageType.Physical => 0,
        DamageType.Fire => 1,
        DamageType.Cold => 2,
        DamageType.Lightning => 3,
        DamageType.Chaos => 4,
        _ => -1,
    };

    // Whether this player's client should get numbers at all; checked before any buffering.
    bool Wanted(Player player) =>
        _choices.Enabled
        && !_turnedOff.ContainsKey(Program.CharacterName(player))
        && _bridge.IsPluginReady(player);

    // Under the combat lock: a cheap append to the player's buffer. Sent on the next player tick.
    void OnHit(MonsterHitDealt hit)
    {
        if (hit.Reflected || hit.Damage <= 0) return;
        if (!Wanted(hit.Player)) return;
        bool minion = !hit.DirectPlayerHit;
        if (minion && !_choices.ShowMinions) return;

        int type = 0;
        int largest = hit.Physical;
        if (hit.Fire > largest) { largest = hit.Fire; type = 1; }
        if (hit.Cold > largest) { largest = hit.Cold; type = 2; }
        if (hit.Lightning > largest) { largest = hit.Lightning; type = 3; }
        if (hit.Chaos > largest) { type = 4; }

        var state = _states.GetOrAdd(hit.Player, static _ => new State());
        lock (state.Gate)
            state.Pending.Add(new DamageNumber(hit.TargetId, hit.Damage, type, hit.Critical, false, minion, hit.KillingBlow,
                PoolOf(hit.Target), OverkillOf(hit.KillingBlow, hit.Damage, hit.LifeLost, hit.ShieldLost)));
    }

    // Under the combat lock: sums ticks per (target, type); the sum is sent at most every DotIntervalMs, or at once on a killing tick.
    void OnDamageOverTime(MonsterDamageOverTime tick)
    {
        int index = TypeIndex(tick.Type);
        if (index < 0) index = 0;
        if (tick.Damage <= 0 || !_choices.ShowDamageOverTime) return;
        if (!Wanted(tick.Player)) return;

        var state = _states.GetOrAdd(tick.Player, static _ => new State());
        long now = Environment.TickCount64;
        lock (state.Gate)
        {
            if (!state.Dots.TryGetValue((tick.TargetId, index), out var total))
                state.Dots[(tick.TargetId, index)] = total = new DotTotal { Type = index };
            total.Amount += tick.Damage;
            total.Pool = PoolOf(tick.Target);
            total.Overkill += OverkillOf(tick.KillingBlow, tick.Damage, tick.LifeLost, tick.ShieldLost);
            total.Killing |= tick.KillingBlow;
            total.LastEventMs = now;
        }
    }

    // The player's tick (about four a second in an area): flushes the buffered hits and due DoT totals as one message.
    Task Tick(Player player, double seconds)
    {
        if (!_states.TryGetValue(player, out var state)) return Task.CompletedTask;
        long now = Environment.TickCount64;
        List<DamageNumber>? batch = null;
        lock (state.Gate)
        {
            foreach (var (key, total) in state.Dots)
            {
                if (total.Amount > 0 && (total.Killing || now - total.LastSentMs >= DotIntervalMs))
                {
                    state.Pending.Add(new DamageNumber(key.Target, (int)Math.Min(total.Amount, int.MaxValue), total.Type,
                        false, true, false, total.Killing, total.Pool, (int)Math.Min(total.Overkill, int.MaxValue)));
                    total.Overkill = 0;
                    total.Amount = 0;
                    total.Killing = false;
                    total.LastSentMs = now;
                }
            }
            // Drop totals of monsters with nothing left to send and no tick for a while.
            foreach (var key in state.Dots.Where(kv => kv.Value.Amount == 0 && now - kv.Value.LastEventMs > 10_000).Select(kv => kv.Key).ToList())
                state.Dots.Remove(key);

            if (state.Pending.Count == 0) return Task.CompletedTask;
            batch = [.. state.Pending];
            state.Pending.Clear();
        }
        return SendBatch(player, batch);
    }

    Task SendBatch(Player player, List<DamageNumber> numbers)
    {
        var buffer = new ArrayBufferWriter<byte>(64 + numbers.Count * 96);
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteStartArray("numbers");
            foreach (var n in numbers)
            {
                w.WriteStartObject();
                w.WriteNumber("targetId", n.TargetId);
                w.WriteNumber("amount", n.Amount);
                w.WriteNumber("type", n.Type);
                w.WriteBoolean("crit", n.Crit);
                w.WriteBoolean("dot", n.Dot);
                w.WriteBoolean("minion", n.Minion);
                w.WriteBoolean("killing", n.Killing);
                w.WriteNumber("pool", n.Pool);
                w.WriteNumber("overkill", n.Overkill);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteNumber("scale", _choices.Scale);
            w.WriteString("font", _choices.Font);
            DisplayOptions d = DisplayOf(_choices);
            w.WriteStartObject("display");
            w.WriteString("style", d.Style);
            w.WriteBoolean("sizeByLife", d.SizeByLife);
            w.WriteBoolean("colourByLife", d.ColourByLife);
            w.WriteBoolean("colourByType", d.ColourByType);
            w.WriteBoolean("critStamps", d.CritStamps);
            w.WriteNumber("bigHitPercent", d.BigHitPercent);
            w.WriteNumber("stampMinPercent", d.StampMinPercent);
            w.WriteBoolean("killBursts", d.KillBursts);
            w.WriteBoolean("overkill", d.Overkill);
            w.WriteBoolean("animations", d.Animations);
            w.WriteEndObject();
            w.WriteEndObject();
        }
        return _bridge.SendBatchAsync(player, Encoding.UTF8.GetString(buffer.WrittenSpan));
    }
}
