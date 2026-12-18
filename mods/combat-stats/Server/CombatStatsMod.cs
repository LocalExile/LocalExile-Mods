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
    const string Usage = "/dps (alias /combat) [reset|export|window [toggle|on|off]] (DPS summary; reset starts over; export writes JSON; window shows or hides the client meter)";

    sealed class Bucket
    {
        public long Damage, Lost, MaxHit;
        public int Hits, Crits, Kills;
    }

    sealed class Encounter
    {
        public double Start, Last, LastClock;
        public long Damage, Lost, HitDamage, HitLost, CritDamage, DotDamage, DotLost, MaxHit;
        public int Hits, Crits, Dots, Kills;
        public readonly Dictionary<string, Dictionary<string, Bucket>> Groups = new(StringComparer.Ordinal);
        public readonly Dictionary<string, Dictionary<string, long>> SourceTypes = new(StringComparer.Ordinal);
        public readonly List<long> Seconds = [];   // damage per whole second of the encounter, index 0 = Start
        public readonly Queue<(double At, long Amount)> Window = new();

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

        public void AddSecond(double now, long amount)
        {
            int index = (int)Math.Max(0, Math.Floor(now - Start));
            while (Seconds.Count <= index) Seconds.Add(0);
            Seconds[index] += amount;
        }
    }

    sealed class PlayerState
    {
        public Encounter? Current, Last;
        public double Clock;
        public double LastSent = double.NegativeInfinity;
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
            e.LastClock = st.Clock;
        }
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
            e.LastClock = st.Clock;
        }
    }

    // Starts an encounter at the first damage, or ends the old one first when the idle time has passed.
    Encounter Begin(PlayerState st, double now)
    {
        st.Clock = Math.Max(st.Clock, now);
        if (st.Current is { } old && st.Clock - old.LastClock >= _settings.IdleSeconds) Finish(st);
        var e = st.Current ??= new Encounter { Start = now };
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

    // Per player, from the AreaTick (about 4 a second): advances the clock, ends idle encounters, sends snapshots.
    Task TickAsync(Player player, double seconds)
    {
        if (!_states.TryGetValue(player, out var st)) return Task.CompletedTask;
        string? json = null;
        lock (_gate)
        {
            st.Clock += seconds;
            if (st.Current is { } e)
            {
                if (st.Clock - e.LastClock >= _settings.IdleSeconds)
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
        if (json is { } snapshot && _bridge.IsReady(player)) _ = _bridge.SendSnapshotAsync(player, snapshot);
        return Task.CompletedTask;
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

    string SnapshotJsonLocked(PlayerState st, bool indented)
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
            if (st.Last is { } last) { w.WritePropertyName("last"); WriteEncounter(w, last, full: indented); }
            else { w.WriteNull("last"); }
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    static void WriteEncounter(Utf8JsonWriter w, Encounter e, bool full)
    {
        double duration = Math.Max(1.0, e.Last - e.Start);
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

        // Damage per second for the last TimelineSeconds seconds; timelineStart is the encounter second of the first value.
        int first = Math.Max(0, e.Seconds.Count - TimelineSeconds);
        w.WriteNumber("timelineStart", first);
        w.WriteStartArray("timeline");
        for (int i = first; i < e.Seconds.Count; i++) w.WriteNumberValue(e.Seconds[i]);
        w.WriteEndArray();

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
        _ => Task.CompletedTask,
    };

    Task ResetAsync(Player player)
    {
        lock (_gate)
        {
            if (_states.TryGetValue(player, out var st)) { st.Current = null; st.Last = null; }
        }
        return player.Commands!.Reply("DPS tracker reset.");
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
        string dir = Path.Combine(_mod!.Folder, "exports");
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

    static string Summary(Encounter e, bool active)
    {
        double duration = Math.Max(1.0, e.Last - e.Start);
        long windowSum = 0;
        foreach (var (_, amount) in e.Window) windowSum += amount;
        double rolling = windowSum / Math.Max(1.0, Math.Min(RollingSeconds, duration));
        string crit = e.Hits > 0 ? (100.0 * e.Crits / e.Hits).ToString("0", CultureInfo.InvariantCulture) : "0";
        return $"{(active ? "DPS" : "Last DPS")} {Short(e.Damage / duration)} (5s {Short(rolling)}) | "
            + $"{Short(e.Damage)} in {duration.ToString("0.0", CultureInfo.InvariantCulture)}s | "
            + $"lost {Short(e.Lost)} | hits {e.Hits} crit {crit}% max {Short(e.MaxHit)} | DoT {Short(e.DotDamage)} | kills {e.Kills}";
    }
}
