using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

namespace LocalExile.Mods.CombatStats;

/// <summary>Settings from settings.json (see README).</summary>
public sealed record CombatSettings(int IdleSeconds = 4, bool IncludeReflected = false);

/// <summary>
/// Tracks damage per player as encounters: an encounter starts at the first damage and ends after the idle timeout
/// with none. Totals are computed here; the client only displays them. Breakdowns are keyed by grouping name
/// (<c>source</c>, <c>kind</c>, <c>type</c>, <c>origin</c>, <c>target</c>), so a new grouping is one more Add.
/// </summary>
public sealed class CombatStatsMod : IMod, IDisposable
{
    const double RollingSeconds = 5;
    const double SendIntervalSeconds = 0.5;
    const int TimelineSeconds = 300;
    // Rows per group in the live snapshot; the rest are summed into one "Other" row. The live snapshot must stay
    // well under the 64 KB a client mod message can carry (a map's "target" group alone grows with every monster hit).
    const int LiveGroupRows = 15;
    // Hit inspector: detail rows for the top sources only, and a histogram of hit sizes with one bucket per doubling
    // (bucket i holds hits from 2^i to 2^(i+1) - 1; the last bucket takes everything above).
    const int InspectSources = 8;
    const int HistogramBuckets = 16;
    const string Usage = "/dps (alias /combat) [reset|export|window [toggle|on|off]|test 30|60] (DPS summary; reset starts over; export writes JSON; window shows or hides the client meter; test runs a fixed 30 or 60 s test from the next hit)";

    sealed class Bucket
    {
        public long Damage, Lost, MaxHit;
        public int Hits, Crits, Kills;
    }

    sealed class HitStats
    {
        public int Count;
        public long Sum, Max;
        public long Min = long.MaxValue;

        public void Add(long amount)
        {
            Count++;
            Sum += amount;
            Min = Math.Min(Min, amount);
            Max = Math.Max(Max, amount);
        }
    }

    // Hit inspector for one source: normal and crit hits apart, hit sizes in log2 buckets, and the seconds with a hit.
    sealed class Inspect
    {
        public readonly HitStats Normal = new(), Crit = new();
        public readonly long[] Histogram = new long[HistogramBuckets];
        public int ActiveSeconds, LastSecond = -1;

        public void Add(long damage, bool crit, int second)
        {
            (crit ? Crit : Normal).Add(damage);
            Histogram[Math.Min(HistogramBuckets - 1, System.Numerics.BitOperations.Log2((ulong)Math.Max(1, damage)))]++;
            if (second != LastSecond) { ActiveSeconds++; LastSecond = second; }
        }
    }

    // Damage over time per ailment (the source kind, or the damage type when the tick has no kind).
    sealed class Ailment
    {
        public long Damage, Lost;
        public int Ticks;
    }

    // Damage taken in an encounter: per damage type incoming (before avoidance), taken (after mitigation) and damage over
    // time, avoidance counts, and the attackers. Mitigated = incoming - taken (blocked and suppressed damage included).
    sealed class TakenStats
    {
        public int Hits, Evaded, Dodged, Blocked, Suppressed, DotTicks;
        public long Damage, Incoming, TakenTotal, BlockedDamage, SuppressedDamage, MaxHit, DotDamage;
        public readonly long[] IncomingBy = new long[TypeCount], TakenBy = new long[TypeCount], DotBy = new long[TypeCount];
        public readonly Dictionary<string, Bucket> Attackers = new(StringComparer.Ordinal);
    }

    const int TypeCount = 5; // GameServer.Core.World.DamageType: Physical, Lightning, Cold, Fire, Chaos

    // Recovery pools and sources (GameEvents.PlayerRecovered); the source list is fixed, so the stats are plain arrays.
    static readonly string[] RecoveryPools = ["life", "mana", "energyShield"];
    static readonly string[] RecoverySources = ["regen", "leech", "recoup", "onHit", "onKill", "onBlock", "flask", "esRecharge", "skill", "other"];

    sealed class Encounter
    {
        public double Start, Last, LastClock;
        public long Damage, Lost, HitDamage, HitLost, CritDamage, DotDamage, DotLost, MaxHit;
        public int Hits, Crits, Dots, Kills;
        public int TestSeconds;     // N for a fixed-length test encounter, else 0
        public bool TestEnded;      // the test has run its N seconds: duration is N and the encounter is frozen
        public readonly Dictionary<string, Dictionary<string, Bucket>> Groups = new(StringComparer.Ordinal);
        public readonly Dictionary<string, Dictionary<string, long>> SourceTypes = new(StringComparer.Ordinal);
        public readonly Dictionary<string, Inspect> Inspects = new(StringComparer.Ordinal);
        public readonly Dictionary<string, Ailment> Ailments = new(StringComparer.Ordinal);
        public readonly List<long> Seconds = [];   // damage per whole second of the encounter, index 0 = Start
        public readonly Queue<(double At, long Amount)> Window = new();
        public readonly TakenStats Taken = new();
        public readonly List<long> TakenSeconds = [];                   // damage taken per second, index as Seconds
        public readonly List<long>[] Recovered = [new(), new(), new()]; // per pool: amount recovered per second
        public readonly long[,] RecAmount = new long[3, 10], RecWasted = new long[3, 10];
        public readonly int[,] RecEvents = new int[3, 10];              // per [pool, source]

        public void Add(string group, string key, long damage, long lost, bool hit, bool crit, bool kill)
        {
            if (!Groups.TryGetValue(group, out var map)) Groups[group] = map = new(StringComparer.Ordinal);
            if (!map.TryGetValue(key, out var b)) map[key] = b = new();
            b.Damage += damage;
            b.Lost += lost;
            if (hit) { b.Hits++; b.MaxHit = Math.Max(b.MaxHit, damage); }
            if (crit) b.Crits++;
            if (kill) b.Kills++;
        }

        // The damage type that adds up to the most damage for one source.
        public void AddSourceType(string source, string type, long amount)
        {
            if (amount <= 0) return;
            if (!SourceTypes.TryGetValue(source, out var types)) SourceTypes[source] = types = new(StringComparer.Ordinal);
            types[type] = types.GetValueOrDefault(type) + amount;
        }

        public int SecondOf(double now) => (int)Math.Max(0, Math.Floor(now - Start));

        public void AddSecond(double now, long amount) => Bump(Seconds, SecondOf(now), amount);
    }

    sealed class PlayerState
    {
        public Encounter? Current, Last;
        public double Clock;
        public double LastSent = double.NegativeInfinity;
        public int PendingTest;     // armed by /dps test: the next hit starts a test of this many seconds
        public int TestSeconds;     // > 0 while a test runs
        public double TestEnd;      // Clock value when the running test ends
        public string? Announce;    // chat line waiting for the next tick (a finished test)
    }

    readonly object _gate = new();
    readonly ConcurrentDictionary<Player, PlayerState> _states = new();
    readonly NativeBridgeProtocol _bridge = new();
    readonly List<IDisposable> _subscriptions = [];
    IModContext? _mod;
    CombatSettings _settings = new();

    public void Load(IModContext mod)
    {
        _mod = mod;
        string id = mod.Manifest.Id;
        _settings = mod.Settings<CombatSettings>();
        _subscriptions.Add(GameEvents.MonsterHitDealt.Add(id, OnHit));
        _subscriptions.Add(GameEvents.MonsterDamageOverTime.Add(id, OnDamageOverTime));
        _subscriptions.Add(GameEvents.MonsterHitTaken.Add(id, OnMonsterHitTaken));
        _subscriptions.Add(GameEvents.PlayerHitAvoided.Add(id, OnPlayerHitAvoided));
        _subscriptions.Add(GameEvents.PlayerDamageOverTime.Add(id, OnPlayerDamageOverTime));
        _subscriptions.Add(GameEvents.PlayerRecovered.Add(id, OnRecovered));
        _subscriptions.Add(GameEvents.AreaTick.Add(id, _ => (Func<Player, double, Task>)TickAsync));
        _subscriptions.Add(GameEvents.PlayerLeaving.Add(id, (player, reason) =>
        {
            _states.TryRemove(player, out _);
            _bridge.Remove(player);
            return Task.CompletedTask;
        }));
        _subscriptions.Add(GameEvents.Packet(InstanceRulesets.ActionId).Add(id,
            (player, message) => _bridge.TryHandleRulesetActionAsync(player, message,
                p => SnapshotJson(p, false), HandleClientCommandAsync)));
        _subscriptions.Add(GameEvents.Command(id, "dps", Usage, Run));
        _subscriptions.Add(GameEvents.Command(id, "combat", Usage, Run));
    }

    public void Dispose()
    {
        foreach (var sub in _subscriptions) sub.Dispose();
        _subscriptions.Clear();
        _bridge.Clear();
        _states.Clear();
    }

    PlayerState StateOf(Player player) => _states.GetOrAdd(player, static _ => new PlayerState());

    static void Bump(List<long> perSecond, int index, long amount)
    {
        while (perSecond.Count <= index) perSecond.Add(0);
        perSecond[index] += amount;
    }

    // Under the combat lock. Recovery only counts inside a running encounter, so idle regeneration never keeps one alive
    // and never extends its duration.
    void OnRecovered(PlayerRecovered r)
    {
        int pool = Array.IndexOf(RecoveryPools, r.Pool);
        if (pool < 0 || (r.Amount <= 0 && r.Wasted <= 0)) return;
        int source = Array.IndexOf(RecoverySources, r.Source);
        if (source < 0) source = RecoverySources.Length - 1;

        lock (_gate)
        {
            if (!_states.TryGetValue(r.Player, out var st) || st.Current is not { } e) return;
            if (st.TestSeconds == 0 && st.Clock - e.LastClock >= _settings.IdleSeconds) return;
            e.RecAmount[pool, source] += Math.Max(0, r.Amount);
            e.RecWasted[pool, source] += Math.Max(0, r.Wasted);
            e.RecEvents[pool, source]++;
            if (r.Amount > 0) Bump(e.Recovered[pool], e.SecondOf(r.Now), r.Amount);
        }
    }

    // Under the combat lock: only counters and queue writes.
    void OnHit(MonsterHitDealt hit)
    {
        if (hit.Reflected && !_settings.IncludeReflected) return;
        long damage = hit.Damage;
        long lost = hit.LifeLost + hit.ShieldLost;
        if (damage <= 0 && lost <= 0) return;

        lock (_gate)
        {
            var st = StateOf(hit.Player);
            if (st.PendingTest > 0) StartTest(st, hit.Now);
            var e = Begin(st, hit.Now);
            bool crit = hit.Critical;
            bool kill = hit.KillingBlow;
            string source = SourceKey(hit.Source);

            e.Damage += damage;
            e.Lost += lost;
            e.Hits++;
            e.HitDamage += damage;
            e.HitLost += lost;
            e.MaxHit = Math.Max(e.MaxHit, damage);
            if (crit) { e.Crits++; e.CritDamage += damage; }
            if (kill) e.Kills++;
            e.Window.Enqueue((hit.Now, damage));
            e.AddSecond(hit.Now, damage);
            Prune(e);

            e.Add("kind", "Hit", damage, lost, true, crit, kill);
            long typed = 0;
            AddType(e, source, "Physical", hit.Physical, ref typed);
            AddType(e, source, "Fire", hit.Fire, ref typed);
            AddType(e, source, "Cold", hit.Cold, ref typed);
            AddType(e, source, "Lightning", hit.Lightning, ref typed);
            AddType(e, source, "Chaos", hit.Chaos, ref typed);
            if (damage - typed > 0)
            {
                e.Add("type", "Untyped", damage - typed, 0, false, false, false);
                e.AddSourceType(source, "Untyped", damage - typed);
            }
            e.Add("origin", hit.DirectPlayerHit ? "Self" : "Minion/Totem", damage, lost, true, crit, kill);
            e.Add("target", TargetKey(hit.Target, hit.TargetId), damage, lost, true, crit, kill);
            e.Add("source", source, damage, lost, true, crit, kill);
            if (damage > 0)
            {
                if (!e.Inspects.TryGetValue(source, out var inspect)) e.Inspects[source] = inspect = new Inspect();
                inspect.Add(damage, crit, (int)Math.Floor(hit.Now - e.Start));
            }
            e.LastClock = st.Clock;
        }
    }

    // A test starts at the next hit: the running encounter (if any) is closed and a fresh one begins with the test.
    void StartTest(PlayerState st, double now)
    {
        st.Clock = Math.Max(st.Clock, now);
        if (st.TestSeconds > 0) EndTest(st);
        Finish(st);
        st.TestSeconds = st.PendingTest;
        st.TestEnd = st.Clock + st.PendingTest;
        st.PendingTest = 0;
    }

    // Freezes the test encounter as Last with its duration fixed at N seconds, and queues the result for chat.
    void EndTest(PlayerState st)
    {
        if (st.Current is { } test) test.TestEnded = true;
        Finish(st);
        if (st.Last is { TestEnded: true } last) st.Announce = TestLine(last);
        st.TestSeconds = 0;
    }

    // "Fireball", "Fireball (ignite)", "minion", "unknown": the skill, with the kind when it is not a plain hit.
    static string SourceKey(DamageSource source)
    {
        string kind = string.IsNullOrEmpty(source.Kind) ? "unknown" : source.Kind;
        if (string.IsNullOrEmpty(source.Skill)) return kind;
        return kind == "hit" ? source.Skill : $"{source.Skill} ({kind})";
    }

    static void AddType(Encounter e, string source, string name, int amount, ref long typed)
    {
        if (amount <= 0) return;
        typed += amount;
        e.Add("type", name, amount, 0, false, false, false);
        e.AddSourceType(source, name, amount);
    }

    // Under the combat lock.
    void OnDamageOverTime(MonsterDamageOverTime tick)
    {
        long damage = tick.Damage;
        long lost = tick.LifeLost + tick.ShieldLost;
        if (damage <= 0 && lost <= 0) return;

        lock (_gate)
        {
            var st = StateOf(tick.Player);
            var e = Begin(st, tick.Now);
            string source = SourceKey(tick.Source);
            e.Damage += damage;
            e.Lost += lost;
            e.Dots++;
            e.DotDamage += damage;
            e.DotLost += lost;
            if (tick.KillingBlow) e.Kills++;
            e.Window.Enqueue((tick.Now, damage));
            e.AddSecond(tick.Now, damage);
            Prune(e);

            e.Add("kind", "DoT", damage, lost, false, false, tick.KillingBlow);
            e.Add("type", tick.Type.ToString(), damage, 0, false, false, false);
            e.AddSourceType(source, tick.Type.ToString(), damage);
            e.Add("origin", "DoT", damage, lost, false, false, false);
            e.Add("target", TargetKey(tick.Target, tick.TargetId), damage, lost, false, false, tick.KillingBlow);
            e.Add("source", source, damage, lost, false, false, tick.KillingBlow);
            string ailment = string.IsNullOrEmpty(tick.Source.Kind) ? tick.Type.ToString() : tick.Source.Kind;
            if (!e.Ailments.TryGetValue(ailment, out var a)) e.Ailments[ailment] = a = new Ailment();
            a.Damage += damage;
            a.Lost += lost;
            a.Ticks++;
            e.LastClock = st.Clock;
        }
    }

    // Under the combat lock. A blocked hit is counted by OnPlayerHitAvoided only (it also fires here, and is skipped).
    void OnMonsterHitTaken(MonsterHitTaken hit)
    {
        if (hit.Blocked) return;
        long damage = hit.Damage;
        long incoming = 0, taken = 0;
        var inc = new long[TypeCount];
        var tk = new long[TypeCount];
        for (int i = 0; i < TypeCount; i++)
        {
            inc[i] = Amount(hit.Incoming, i);
            tk[i] = Amount(hit.Taken, i);
            incoming += inc[i];
            taken += tk[i];
        }
        if (damage <= 0 && incoming <= 0) return;

        lock (_gate)
        {
            var st = StateOf(hit.Player);
            var e = Begin(st, hit.Now);
            e.LastClock = st.Clock;
            var t = e.Taken;
            if (damage > 0) Bump(e.TakenSeconds, e.SecondOf(hit.Now), damage);
            for (int i = 0; i < TypeCount; i++)
            {
                t.IncomingBy[i] += inc[i];
                t.TakenBy[i] += tk[i];
            }
            t.Incoming += incoming;
            t.TakenTotal += taken;
            t.Hits++;
            t.Damage += damage;
            t.MaxHit = Math.Max(t.MaxHit, damage);
            AddAttacker(t, hit.Attacker, hit.AttackerId, damage, landed: true);
        }
    }

    // Under the combat lock. "evaded" and "dodged" carry no incoming damage; "suppressed" and "blocked" carry the damage
    // prevented, which counts as incoming (it was rolled) but not as taken.
    void OnPlayerHitAvoided(PlayerHitAvoided hit)
    {
        if (hit.How is not ("evaded" or "dodged" or "suppressed" or "blocked")) return;
        var inc = new long[TypeCount];
        long sum = 0;
        for (int i = 0; i < TypeCount; i++)
        {
            inc[i] = Amount(hit.Incoming, i);
            sum += inc[i];
        }

        lock (_gate)
        {
            var st = StateOf(hit.Player);
            var e = Begin(st, hit.Now);
            e.LastClock = st.Clock;
            var t = e.Taken;
            switch (hit.How)
            {
                case "evaded": t.Evaded++; break;
                case "dodged": t.Dodged++; break;
                case "suppressed": t.Suppressed++; t.SuppressedDamage += sum; break;
                case "blocked":
                    t.Blocked++;
                    t.BlockedDamage += sum;
                    AddAttacker(t, hit.Attacker, hit.AttackerId, 0, landed: false);
                    break;
            }
            for (int i = 0; i < TypeCount; i++) t.IncomingBy[i] += inc[i];
            t.Incoming += sum;
        }
    }

    // Under the combat lock: damage over time after mitigation, by type.
    void OnPlayerDamageOverTime(Player player, DamageType type, int amount, double now)
    {
        if (amount <= 0) return;
        lock (_gate)
        {
            var st = StateOf(player);
            var e = Begin(st, now);
            e.LastClock = st.Clock;
            var t = e.Taken;
            Bump(e.TakenSeconds, e.SecondOf(now), amount);
            int index = (int)type;
            t.DotBy[index] += amount;
            t.DotDamage += amount;
            t.DotTicks++;
        }
    }

    static long Amount(DamagePacket? packet, int index) =>
        packet is null ? 0 : Math.Max(0, (long)Math.Round(packet[(DamageType)index].Average));

    static void AddAttacker(TakenStats t, SpawnedMonster attacker, uint attackerId, long damage, bool landed)
    {
        string key = TargetKey(attacker, attackerId);
        if (!t.Attackers.TryGetValue(key, out var b)) t.Attackers[key] = b = new Bucket();
        b.Damage += damage;
        if (landed) { b.Hits++; b.MaxHit = Math.Max(b.MaxHit, damage); }
    }

    // Starts an encounter at the first damage, or ends the old one first when the idle time has passed.
    Encounter Begin(PlayerState st, double now)
    {
        st.Clock = Math.Max(st.Clock, now);
        if (st.TestSeconds > 0 && st.Clock >= st.TestEnd) EndTest(st);
        // A running test is a fixed window: idle time does not split it.
        if (st.TestSeconds == 0 && st.Current is { } old && st.Clock - old.LastClock >= _settings.IdleSeconds) Finish(st);
        var e = st.Current ??= new Encounter { Start = now, TestSeconds = st.TestSeconds };
        e.Last = Math.Max(e.Last, now);
        return e;
    }

    void Finish(PlayerState st)
    {
        if (st.Current is null) return;
        st.Last = st.Current;
        st.Current = null;
    }

    static void Prune(Encounter e)
    {
        while (e.Window.Count > 0 && e.Window.Peek().At < e.Last - RollingSeconds) e.Window.Dequeue();
    }

    // Per player, from the AreaTick (about 4 a second): advances the clock, ends tests and idle encounters, sends
    // snapshots and test results.
    async Task TickAsync(Player player, double seconds)
    {
        if (!_states.TryGetValue(player, out var st)) return;
        string? json = null;
        string? announce = null;
        lock (_gate)
        {
            st.Clock += seconds;
            if (st.TestSeconds > 0 && st.Clock >= st.TestEnd)
            {
                EndTest(st);
                json = SnapshotJsonLocked(st, false);
            }
            if (st.Announce is { } line) { announce = line; st.Announce = null; }
            if (json is null && st.Current is { } e)
            {
                if (st.TestSeconds == 0 && st.Clock - e.LastClock >= _settings.IdleSeconds)
                {
                    Finish(st);
                    json = SnapshotJsonLocked(st, false);
                }
                else if (st.Clock - st.LastSent >= SendIntervalSeconds)
                {
                    st.LastSent = st.Clock;
                    json = SnapshotJsonLocked(st, false);
                }
            }
        }
        if (announce is not null) await player.Commands!.Reply(announce);
        if (json is { } snapshot && _bridge.IsReady(player)) _ = _bridge.SendSnapshotAsync(player, snapshot);
    }

    static string TargetKey(SpawnedMonster target, uint targetId)
    {
        string name = string.IsNullOrWhiteSpace(target.Label) ? "Monster" : target.Label;
        return $"{name} ({targetId})";
    }

    string SnapshotJson(Player player, bool indented)
    {
        lock (_gate)
        {
            return _states.TryGetValue(player, out var st) ? SnapshotJsonLocked(st, indented) : "{}";
        }
    }

    // The bridge refuses snapshots near the 64 KB a client mod message can carry. A long fight with a long previous one can
    // pass that, so the live snapshot then leaves out the previous fight rather than not updating at all.
    const int LiveSnapshotBudget = 36 * 1024;

    string SnapshotJsonLocked(PlayerState st, bool indented)
    {
        string json = SnapshotJsonLocked(st, indented, includeLast: true);
        if (!indented && st.Current is not null && json.Length > LiveSnapshotBudget)
            json = SnapshotJsonLocked(st, indented, includeLast: false);
        return json;
    }

    string SnapshotJsonLocked(PlayerState st, bool indented, bool includeLast)
    {
        var buffer = new System.Buffers.ArrayBufferWriter<byte>(2048);
        using (var w = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = indented }))
        {
            w.WriteStartObject();
            w.WriteBoolean("active", st.Current is not null);
            w.WriteNumber("idleSeconds", _settings.IdleSeconds);
            w.WriteNumber("rollingSeconds", RollingSeconds);
            if (st.Current is { } cur) { w.WritePropertyName("current"); WriteEncounter(w, cur, full: indented); }
            else { w.WriteNull("current"); }
            if (includeLast && st.Last is { } last) { w.WritePropertyName("last"); WriteEncounter(w, last, full: indented); }
            else { w.WriteNull("last"); }
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    // A finished test lasts exactly its N seconds; any other encounter lasts from its first to its last damage.
    static double DurationOf(Encounter e) => e.TestEnded ? e.TestSeconds : Math.Max(1.0, e.Last - e.Start);

    static void WriteEncounter(Utf8JsonWriter w, Encounter e, bool full)
    {
        double duration = DurationOf(e);
        int windowDivisor = (int)Math.Min(RollingSeconds, duration);
        long windowSum = 0;
        foreach (var (_, amount) in e.Window) windowSum += amount;

        w.WriteStartObject();
        w.WriteNumber("start", Math.Round(e.Start, 2));
        w.WriteNumber("duration", Math.Round(duration, 2));
        w.WriteNumber("damage", e.Damage);
        w.WriteNumber("lost", e.Lost);
        w.WriteNumber("dps", Round(e.Damage / duration));
        w.WriteNumber("lostDps", Round(e.Lost / duration));
        w.WriteNumber("rollingDps", Round(windowSum / Math.Max(1.0, windowDivisor)));
        w.WriteNumber("hits", e.Hits);
        w.WriteNumber("crits", e.Crits);
        w.WriteNumber("critRate", e.Hits > 0 ? Round((double)e.Crits / e.Hits) : 0);
        w.WriteNumber("avgHit", e.Hits > 0 ? Round((double)e.HitDamage / e.Hits) : 0);
        w.WriteNumber("avgCrit", e.Crits > 0 ? Round((double)e.CritDamage / e.Crits) : 0);
        w.WriteNumber("maxHit", e.MaxHit);
        w.WriteNumber("hitDamage", e.HitDamage);
        w.WriteNumber("hitLost", e.HitLost);
        w.WriteNumber("dotTicks", e.Dots);
        w.WriteNumber("dotDamage", e.DotDamage);
        w.WriteNumber("dotLost", e.DotLost);
        w.WriteNumber("kills", e.Kills);
        w.WriteNumber("test", e.TestSeconds);
        w.WritePropertyName("taken");
        WriteTaken(w, e, duration, full);

        w.WriteStartArray("ailments");
        foreach (var (key, a) in e.Ailments.OrderByDescending(p => p.Value.Damage).ThenBy(p => p.Key, StringComparer.Ordinal))
        {
            w.WriteStartObject();
            w.WriteString("key", key);
            w.WriteNumber("damage", a.Damage);
            w.WriteNumber("lost", a.Lost);
            w.WriteNumber("dps", Round(a.Damage / duration));
            w.WriteNumber("ticks", a.Ticks);
            w.WriteEndObject();
        }
        w.WriteEndArray();

        // Hit inspector: the top sources that have direct hits (detail for these only, to keep the snapshot small).
        w.WriteStartArray("inspect");
        if (e.Groups.TryGetValue("source", out var sources))
        {
            var top = sources.OrderByDescending(p => p.Value.Damage).ThenBy(p => p.Key, StringComparer.Ordinal)
                .Where(p => e.Inspects.ContainsKey(p.Key)).Take(InspectSources);
            foreach (var (key, _) in top)
            {
                var ins = e.Inspects[key];
                w.WriteStartObject();
                w.WriteString("key", key);
                WriteHitStats(w, "normal", ins.Normal);
                WriteHitStats(w, "crit", ins.Crit);
                w.WriteNumber("activeSeconds", ins.ActiveSeconds);
                w.WriteNumber("hitsPerSecond", ins.ActiveSeconds > 0
                    ? Round((double)(ins.Normal.Count + ins.Crit.Count) / ins.ActiveSeconds) : 0);
                w.WriteStartArray("histogram");
                foreach (long count in ins.Histogram) w.WriteNumberValue(count);
                w.WriteEndArray();
                w.WriteEndObject();
            }
        }
        w.WriteEndArray();

        // Per-second series for the last TimelineSeconds seconds; timelineStart is the encounter second of the first value.
        int end = Math.Max(Math.Max(e.Seconds.Count, e.TakenSeconds.Count), e.Recovered.Max(l => l.Count));
        int first = Math.Max(0, end - TimelineSeconds);
        w.WriteNumber("timelineStart", first);
        w.WriteStartArray("timeline");
        for (int i = first; i < end; i++) w.WriteNumberValue(At(e.Seconds, i));
        w.WriteEndArray();
        WriteRecovery(w, e, first, end);

        w.WriteStartObject("groups");
        foreach (var (group, map) in e.Groups)
        {
            w.WriteStartArray(group);
            var rows = map.OrderByDescending(p => p.Value.Damage).ThenBy(p => p.Key, StringComparer.Ordinal).ToList();
            int shown = full || rows.Count <= LiveGroupRows ? rows.Count : LiveGroupRows - 1;
            for (int i = 0; i < shown; i++)
                WriteRow(w, e, group, rows[i].Key, rows[i].Value, duration);
            if (shown < rows.Count)
            {
                var rest = new Bucket();
                foreach (var (_, b) in rows.Skip(shown))
                {
                    rest.Damage += b.Damage; rest.Lost += b.Lost; rest.Hits += b.Hits; rest.Crits += b.Crits;
                    rest.Kills += b.Kills; rest.MaxHit = Math.Max(rest.MaxHit, b.MaxHit);
                }
                WriteRow(w, e, group, $"Other ({rows.Count - shown})", rest, duration);
            }
            w.WriteEndArray();
        }
        w.WriteEndObject();
        w.WriteEndObject();
    }

    static long At(List<long> perSecond, int index) => index < perSecond.Count ? perSecond[index] : 0;

    // Recovery per pool (with its non-empty sources), and per second for the window [first, end): recovered per pool and
    // damage taken (the sustain graph).
    static void WriteRecovery(Utf8JsonWriter w, Encounter e, int first, int end)
    {
        w.WriteStartObject("recovery");
        w.WriteStartArray("pools");
        for (int p = 0; p < RecoveryPools.Length; p++)
        {
            long amount = 0, wasted = 0;
            int events = 0;
            for (int s = 0; s < RecoverySources.Length; s++)
            {
                amount += e.RecAmount[p, s];
                wasted += e.RecWasted[p, s];
                events += e.RecEvents[p, s];
            }
            w.WriteStartObject();
            w.WriteString("key", RecoveryPools[p]);
            w.WriteNumber("amount", amount);
            w.WriteNumber("wasted", wasted);
            w.WriteNumber("events", events);
            w.WriteStartArray("sources");
            for (int s = 0; s < RecoverySources.Length; s++)
            {
                if (e.RecEvents[p, s] == 0) continue;
                w.WriteStartObject();
                w.WriteString("key", RecoverySources[s]);
                w.WriteNumber("amount", e.RecAmount[p, s]);
                w.WriteNumber("wasted", e.RecWasted[p, s]);
                w.WriteNumber("events", e.RecEvents[p, s]);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        w.WriteEndArray();
        w.WriteStartObject("timeline");
        for (int p = 0; p < RecoveryPools.Length; p++)
        {
            w.WriteStartArray(RecoveryPools[p]);
            for (int i = first; i < end; i++) w.WriteNumberValue(At(e.Recovered[p], i));
            w.WriteEndArray();
        }
        w.WriteEndObject();
        w.WriteStartArray("takenTimeline");
        for (int i = first; i < end; i++) w.WriteNumberValue(At(e.TakenSeconds, i));
        w.WriteEndArray();
        w.WriteEndObject();
    }

    static readonly string[] TypeNames = ["Physical", "Lightning", "Cold", "Fire", "Chaos"];

    static void WriteTaken(Utf8JsonWriter w, Encounter e, double duration, bool full)
    {
        var t = e.Taken;
        w.WriteStartObject();
        w.WriteNumber("hits", t.Hits);
        w.WriteNumber("evaded", t.Evaded);
        w.WriteNumber("dodged", t.Dodged);
        w.WriteNumber("blocked", t.Blocked);
        w.WriteNumber("suppressed", t.Suppressed);
        w.WriteNumber("damage", t.Damage);
        w.WriteNumber("dps", Round(t.Damage / duration));
        w.WriteNumber("maxHit", t.MaxHit);
        w.WriteNumber("incoming", t.Incoming);
        w.WriteNumber("taken", t.TakenTotal);
        w.WriteNumber("absorbed", Math.Max(0, t.TakenTotal - t.Damage));
        w.WriteNumber("blockedDamage", t.BlockedDamage);
        w.WriteNumber("suppressedDamage", t.SuppressedDamage);
        w.WriteNumber("dot", t.DotDamage);
        w.WriteNumber("dotTicks", t.DotTicks);

        w.WriteStartArray("types");
        for (int i = 0; i < TypeCount; i++)
        {
            w.WriteStartObject();
            w.WriteString("key", TypeNames[i]);
            w.WriteNumber("incoming", t.IncomingBy[i]);
            w.WriteNumber("taken", t.TakenBy[i]);
            w.WriteNumber("mitigated", Math.Max(0, t.IncomingBy[i] - t.TakenBy[i]));
            w.WriteNumber("dot", t.DotBy[i]);
            w.WriteEndObject();
        }
        w.WriteEndArray();

        // Attackers by damage taken, as the damage side's groups: LiveGroupRows rows, the rest in "Other".
        w.WriteStartArray("attackers");
        var rows = t.Attackers.OrderByDescending(p => p.Value.Damage).ThenByDescending(p => p.Value.Hits)
            .ThenBy(p => p.Key, StringComparer.Ordinal).ToList();
        int shown = full || rows.Count <= LiveGroupRows ? rows.Count : LiveGroupRows - 1;
        for (int i = 0; i < shown; i++) WriteTakenRow(w, rows[i].Key, rows[i].Value, duration);
        if (shown < rows.Count)
        {
            var rest = new Bucket();
            foreach (var (_, b) in rows.Skip(shown))
            {
                rest.Damage += b.Damage; rest.Hits += b.Hits; rest.MaxHit = Math.Max(rest.MaxHit, b.MaxHit);
            }
            WriteTakenRow(w, $"Other ({rows.Count - shown})", rest, duration);
        }
        w.WriteEndArray();
        w.WriteEndObject();
    }

    static void WriteTakenRow(Utf8JsonWriter w, string key, Bucket b, double duration)
    {
        w.WriteStartObject();
        w.WriteString("key", key);
        w.WriteNumber("damage", b.Damage);
        w.WriteNumber("dps", Round(b.Damage / duration));
        w.WriteNumber("hits", b.Hits);
        w.WriteNumber("maxHit", b.MaxHit);
        w.WriteEndObject();
    }

    static void WriteHitStats(Utf8JsonWriter w, string name, HitStats s)
    {
        w.WriteStartObject(name);
        w.WriteNumber("count", s.Count);
        w.WriteNumber("sum", s.Sum);
        w.WriteNumber("min", s.Count > 0 ? s.Min : 0);
        w.WriteNumber("max", s.Max);
        w.WriteNumber("avg", s.Count > 0 ? Round((double)s.Sum / s.Count) : 0);
        w.WriteEndObject();
    }

    static void WriteRow(Utf8JsonWriter w, Encounter e, string group, string key, Bucket b, double duration)
    {
        w.WriteStartObject();
        w.WriteString("key", key);
        if (group == "source") w.WriteString("mainType", MainType(e, key));
        w.WriteNumber("damage", b.Damage);
        w.WriteNumber("lost", b.Lost);
        w.WriteNumber("dps", Round(b.Damage / duration));
        w.WriteNumber("hits", b.Hits);
        w.WriteNumber("crits", b.Crits);
        w.WriteNumber("maxHit", b.MaxHit);
        w.WriteNumber("kills", b.Kills);
        w.WriteEndObject();
    }

    static string MainType(Encounter e, string source)
    {
        if (!e.SourceTypes.TryGetValue(source, out var types) || types.Count == 0) return "Untyped";
        return types.OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal).First().Key;
    }

    static double Round(double value) => Math.Round(value, 1);

    static string Short(double value)
    {
        if (value >= 1_000_000) return (value / 1_000_000).ToString("0.0", CultureInfo.InvariantCulture) + "M";
        if (value >= 1_000) return (value / 1_000).ToString("0.0", CultureInfo.InvariantCulture) + "k";
        return Math.Round(value).ToString("0", CultureInfo.InvariantCulture);
    }

    // Client requests from the LECE meter or Overlay tab (same actions as the chat commands).
    Task HandleClientCommandAsync(Player player, string action) => action switch
    {
        "reset" => ResetAsync(player),
        "export" => ExportAsync(player),
        "test30" => ArmTestAsync(player, 30),
        "test60" => ArmTestAsync(player, 60),
        _ => Task.CompletedTask,
    };

    Task ArmTestAsync(Player player, int seconds)
    {
        lock (_gate)
        {
            StateOf(player).PendingTest = seconds;
        }
        return player.Commands!.Reply($"Test armed: {seconds} s starts at your next hit.");
    }

    async Task ResetAsync(Player player)
    {
        string? json = null;
        lock (_gate)
        {
            if (_states.TryGetValue(player, out var st))
            {
                st.Current = null;
                st.Last = null;
                st.PendingTest = 0;
                st.TestSeconds = 0;
                st.Announce = null;
                json = SnapshotJsonLocked(st, false);
            }
        }
        // Snapshots go out only while an encounter runs: send the empty one now, or the meter shows the old numbers until
        // the next hit.
        if (json is not null && _bridge.IsReady(player)) await _bridge.SendSnapshotAsync(player, json);
        await player.Commands!.Reply("DPS tracker reset.");
    }

    async Task ExportAsync(Player player)
    {
        string? json = null;
        lock (_gate)
        {
            if (_states.TryGetValue(player, out var st) && (st.Current ?? st.Last) is not null)
                json = SnapshotJsonLocked(st, true);
        }
        if (json is null)
        {
            await player.Commands!.Reply("No encounter to export yet.");
            return;
        }
        // A mod keeps what it saves in data/mods/<id>/ (LocalExile), not in its own folder, which an update replaces.
        string dir = Path.GetFullPath(Path.Combine("data", "mods", _mod!.Manifest.Id, "exports"));
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, $"combat-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json");
        await File.WriteAllTextAsync(path, json);
        await player.Commands!.Reply($"DPS export written: {path}");
    }

    async Task Run(Player player, string[] args)
    {
        string sub = args.Length > 0 ? args[0].ToLowerInvariant() : "";
        if (sub == "reset")
        {
            await ResetAsync(player);
            return;
        }
        if (sub == "export")
        {
            await ExportAsync(player);
            return;
        }
        if (sub == "test")
        {
            string arg = args.Length > 1 ? args[1] : "";
            if (arg is not ("30" or "60"))
            {
                await player.Commands!.Reply("Usage: /dps test 30|60 (a fixed-length test that starts at your next hit)");
                return;
            }
            await ArmTestAsync(player, int.Parse(arg, CultureInfo.InvariantCulture));
            return;
        }
        if (sub == "window")
        {
            string action = args.Length > 1 ? args[1].ToLowerInvariant() : "toggle";
            if (action is not ("toggle" or "on" or "off"))
            {
                await player.Commands!.Reply("Usage: /dps window [toggle|on|off]");
                return;
            }
            if (!_bridge.IsReady(player))
            {
                await player.Commands!.Reply("The DPS meter needs the LocalExile client plugin (LECE) with combat-stats.");
                return;
            }
            await _bridge.SendMeterCommandAsync(player, action);
            return;
        }

        string line;
        lock (_gate)
        {
            line = _states.TryGetValue(player, out var st) && (st.Current ?? st.Last) is { } e
                ? Summary(e, st.Current is not null)
                : "No damage recorded yet.";
        }
        await player.Commands!.Reply(line);
    }

    static string TestLine(Encounter e)
    {
        string crit = e.Hits > 0 ? (100.0 * e.Crits / e.Hits).ToString("0", CultureInfo.InvariantCulture) : "0";
        return $"Test {e.TestSeconds} s done: DPS {Short(e.Damage / e.TestSeconds)} | hits {e.Hits} crit {crit}% | "
            + $"{Short(e.Damage)} total | max {Short(e.MaxHit)}";
    }

    static string Summary(Encounter e, bool active)
    {
        double duration = DurationOf(e);
        long windowSum = 0;
        foreach (var (_, amount) in e.Window) windowSum += amount;
        double rolling = windowSum / Math.Max(1.0, Math.Min(RollingSeconds, duration));
        string crit = e.Hits > 0 ? (100.0 * e.Crits / e.Hits).ToString("0", CultureInfo.InvariantCulture) : "0";
        return $"{(active ? "DPS" : "Last DPS")} {Short(e.Damage / duration)} (5s {Short(rolling)}) | "
            + $"{Short(e.Damage)} in {duration.ToString("0.0", CultureInfo.InvariantCulture)}s | "
            + $"lost {Short(e.Lost)} | hits {e.Hits} crit {crit}% max {Short(e.MaxHit)} | DoT {Short(e.DotDamage)} | kills {e.Kills}";
    }
}
