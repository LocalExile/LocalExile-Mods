using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

namespace LocalExile.Mods.DpsMeter;

/// <summary>
/// A WoW-style damage meter. While it is on (/dps, or the client window open), it counts the damage the player deals by
/// skill (Game.PlayerDamageDealtEvent: hits by skill, damage over time by kind), the damage they take by type (hits,
/// damage over time, what mitigation kept out) and their healing by source (Game.PlayerHealedEvent), for the current
/// fight and in total since the last reset, and sends both to the client window once a second.
/// Off (the window's X, /dps off), the meter is unplugged: its combat hooks are removed, so the game does no work for it.
/// </summary>
public sealed class DpsMeterMod : IMod, IDisposable
{
    const string Usage = "/dps (open the DPS meter), /dps reset (clear everything), /dps off";
    const double SendEvery = 1.0;
    const double CastCarrySeconds = 2;

    static readonly DamageType[] Order = [DamageType.Physical, DamageType.Fire, DamageType.Cold, DamageType.Lightning, DamageType.Chaos];

    sealed class SkillAcc(string name, int colour)
    {
        public readonly string Name = name;
        public readonly int Colour = colour;
        public long Damage, MaxHit;
        public int Hits, Crits, Casts, Ticks;
        public readonly long[] ByType = new long[5];
    }

    sealed class HealAcc { public long Amount; public int Count; }

    /// <summary>One set of counts: the current fight, or everything since the last reset.</summary>
    sealed class Totals
    {
        public readonly Dictionary<string, SkillAcc> Skills = new(StringComparer.Ordinal);
        public readonly Dictionary<string, HealAcc> Heals = new(StringComparer.Ordinal);
        public long DealtTotal, TakenTotal, HealedTotal;
        public readonly long[] TakenHits = new long[5], TakenOverTime = new long[5], TakenMitigated = new long[5];
        public double EndedSeconds; // fights already over (Total only)

        public void Clear()
        {
            Skills.Clear(); Heals.Clear();
            DealtTotal = TakenTotal = HealedTotal = 0;
            Array.Clear(TakenHits); Array.Clear(TakenOverTime); Array.Clear(TakenMitigated);
            EndedSeconds = 0;
        }

        public SkillAcc Skill(string name, int colour)
        {
            if (!Skills.TryGetValue(name, out var acc)) Skills[name] = acc = new SkillAcc(name, colour);
            return acc;
        }
    }

    sealed class State
    {
        public readonly object Gate = new();
        public bool On;
        public bool OpenRequested;
        public long FightStart = -1, LastActivity = -1; // Stopwatch ticks
        public readonly Totals Fight = new(), All = new();
        // Casts just before a fight starts belong to it (the cast comes before its first hit).
        public readonly List<(long At, ushort Skill)> RecentCasts = [];
        public List<ushort> PendingCasts = [];
        public readonly Dictionary<ushort, (string Name, int Colour)> SkillNames = [];
        public double SinceSend;
        public bool Dirty;
    }

    readonly ConcurrentDictionary<Player, State> _states = new();
    readonly NativeBridgeProtocol _bridge = new();
    readonly List<IDisposable> _subscriptions = [];
    readonly List<IDisposable> _combatHooks = [];
    readonly object _hooksGate = new();
    string _id = DpsMeterProtocol.ModId;

    public void Load(IModContext mod)
    {
        _id = mod.Manifest.Id;
        // Always there, and cheap: the command, the window's messages, leaving.
        _subscriptions.Add(GameEvents.PlayerLeaving.Add(_id, (player, _) =>
        {
            _bridge.Remove(player);
            return Task.CompletedTask;
        }));
        _subscriptions.Add(GameEvents.Packet(InstanceRulesets.ActionId).Add(_id,
            (player, message) => _bridge.TryHandleRulesetActionAsync(player, message, OnControlAsync)));
        _subscriptions.Add(GameEvents.Command(_id, "dps", Usage, OnCommandAsync));
    }

    public void Dispose()
    {
        foreach (var sub in _subscriptions) sub.Dispose();
        _subscriptions.Clear();
        Unplug();
        _bridge.Clear();
        _states.Clear();
    }

    // ───────────────────────── on / off ─────────────────────────

    /// <summary>Adds the combat hooks while some player has the meter on, removes them when nobody has.</summary>
    void UpdateHooks()
    {
        bool anyOn = _states.Values.Any(s => s.On);
        lock (_hooksGate)
        {
            if (anyOn && _combatHooks.Count == 0)
            {
                _combatHooks.Add(Game.PlayerDamageDealtEvent.Add(_id, OnDealt));
                _combatHooks.Add(GameEvents.MonsterHitTaken.Add(_id, OnHitTaken));
                _combatHooks.Add(GameEvents.PlayerDamageOverTime.Add(_id, OnDamageOverTime));
                _combatHooks.Add(Game.PlayerHealedEvent.Add(_id, OnHealed));
                _combatHooks.Add(GameEvents.SkillCast.Add(_id, (player, _, skill, _, _) => { OnCast(player, skill); return null; }));
                _combatHooks.Add(GameEvents.AreaTick.Add(_id, GameEvents.Always(Tick)));
                _combatHooks.Add(GameEvents.PlayerEntered.Add(_id, player =>
                {
                    // Skill ids may change with the gems: look the names up again.
                    if (_states.TryGetValue(player, out var state)) lock (state.Gate) state.SkillNames.Clear();
                    return Task.CompletedTask;
                }));
            }
            else if (!anyOn) Unplug();
        }
    }

    void Unplug()
    {
        lock (_hooksGate)
        {
            foreach (var hook in _combatHooks) hook.Dispose();
            _combatHooks.Clear();
        }
    }

    State StateOf(Player player) => _states.GetOrAdd(player, static _ => new State());

    async Task OnCommandAsync(Player player, string[] args)
    {
        var state = StateOf(player);
        string arg = args.Length > 0 ? args[0].ToLowerInvariant() : "";
        if (arg is "off" or "stop")
        {
            lock (state.Gate) state.On = false;
            UpdateHooks();
            await player.Commands!.Reply("DPS meter: off.");
            return;
        }
        lock (state.Gate)
        {
            state.On = true;
            if (arg == "reset") ResetAll(state);
            state.OpenRequested = true;
            state.Dirty = true;
        }
        UpdateHooks();
        if (!_bridge.IsPluginReady(player))
        {
            foreach (string line in Describe(state)) await player.Commands!.Reply(line);
            return;
        }
        await SendAsync(player, state);
    }

    Task OnControlAsync(Player player, DpsMeterControl control)
    {
        var state = StateOf(player);
        lock (state.Gate)
        {
            state.On = control.On;
            if (control.Reset) ResetAll(state);
            state.Dirty = true;
        }
        UpdateHooks();
        return control.On ? SendAsync(player, state) : Task.CompletedTask;
    }

    static void ResetAll(State state)
    {
        state.FightStart = state.LastActivity = -1;
        state.Fight.Clear();
        state.All.Clear();
    }

    // ───────────────────────── counting (under the combat lock: count, nothing else) ─────────────────────────

    static bool Touch(State state)
    {
        if (!state.On) return false;
        long now = Stopwatch.GetTimestamp();
        if (state.LastActivity < 0 || Stopwatch.GetElapsedTime(state.LastActivity, now).TotalSeconds > DpsMeterProtocol.FightGapSeconds)
        {
            // A new fight: the last one's time goes to the total.
            if (state.FightStart >= 0) state.All.EndedSeconds += Math.Max(1, Stopwatch.GetElapsedTime(state.FightStart, state.LastActivity).TotalSeconds);
            state.Fight.Clear();
            state.FightStart = now;
            state.PendingCasts = [.. state.RecentCasts.Where(c => Stopwatch.GetElapsedTime(c.At, now).TotalSeconds <= CastCarrySeconds)
                .Select(c => c.Skill)];
        }
        state.LastActivity = now;
        state.Dirty = true;
        return true;
    }

    void OnDealt(PlayerDamageDealt dealt)
    {
        if (!dealt.Monster.Hostile || !_states.TryGetValue(dealt.Player, out var state)) return;
        lock (state.Gate)
        {
            if (!Touch(state)) return;
            var (name, colour) = dealt.Hit ? HitName(state, dealt.Player, dealt.SourceSkill, dealt.Owned) : DotName(dealt.Source);
            Add(state.Fight, dealt, name, colour);
            Add(state.All, dealt, name, colour);
            if (dealt.Hit && state.PendingCasts.Count > 0)
            {
                foreach (ushort skill in state.PendingCasts)
                {
                    var (castName, castColour) = HitName(state, dealt.Player, skill, true);
                    state.Fight.Skill(castName, castColour).Casts++;
                    state.All.Skill(castName, castColour).Casts++;
                }
                state.PendingCasts.Clear();
            }
        }
    }

    static void Add(Totals totals, PlayerDamageDealt dealt, string name, int colour)
    {
        var acc = totals.Skill(name, colour);
        acc.Damage += dealt.Amount;
        totals.DealtTotal += dealt.Amount;
        if (!dealt.Hit) { acc.Ticks++; return; }
        acc.Hits++;
        if (dealt.Critical) acc.Crits++;
        acc.MaxHit = Math.Max(acc.MaxHit, dealt.Amount);
        acc.ByType[0] += dealt.Physical; acc.ByType[1] += dealt.Fire; acc.ByType[2] += dealt.Cold;
        acc.ByType[3] += dealt.Lightning; acc.ByType[4] += dealt.Chaos;
    }

    void OnCast(Player player, ushort skill)
    {
        if (skill == 0 || !_states.TryGetValue(player, out var state)) return;
        lock (state.Gate)
        {
            if (!state.On) return;
            long now = Stopwatch.GetTimestamp();
            if (InFight(state))
            {
                var (name, colour) = HitName(state, player, skill, true);
                state.Fight.Skill(name, colour).Casts++;
                state.All.Skill(name, colour).Casts++;
                return;
            }
            state.RecentCasts.RemoveAll(c => Stopwatch.GetElapsedTime(c.At, now).TotalSeconds > CastCarrySeconds);
            state.RecentCasts.Add((now, skill));
        }
    }

    // Healing counts during a fight only (regeneration would never let one end).
    void OnHealed(PlayerHealed healed)
    {
        if (!_states.TryGetValue(healed.Player, out var state)) return;
        lock (state.Gate)
        {
            if (!state.On || !InFight(state)) return;
            foreach (var totals in (ReadOnlySpan<Totals>)[state.Fight, state.All])
            {
                if (!totals.Heals.TryGetValue(healed.Source, out var acc)) totals.Heals[healed.Source] = acc = new HealAcc();
                acc.Amount += healed.Amount;
                acc.Count++;
                totals.HealedTotal += healed.Amount;
            }
            state.Dirty = true;
        }
    }

    static (string Name, int Colour) HitName(State state, Player player, ushort skill, bool owned)
    {
        if (skill == 0) return (owned ? "Default attack" : "Minions / other", 0);
        if (!state.SkillNames.TryGetValue(skill, out var info))
            state.SkillNames[skill] = info = Game.PlayerSkillInfo(player, skill) ?? ($"Skill {skill}", 0);
        return info;
    }

    // Damage over time and other damage that is not a hit, by where the game applied it.
    static (string Name, int Colour) DotName(string source)
    {
        if (source.Contains("ignite", StringComparison.OrdinalIgnoreCase)) return ("Ignite", 1);
        if (source.Contains("bleed", StringComparison.OrdinalIgnoreCase)) return ("Bleeding", 1);
        return source switch
        {
            "MonsterPoisons" => ("Poison", 2),
            "CausticClouds" => ("Caustic ground", 2),
            "ToxicPods" => ("Toxic Rain pods", 2),
            "CorruptingFever" => ("Corrupting Fever", 1),
            "PlagueBearer" => ("Plague Bearer", 2),
            "ReflectAndThorns" => ("Thorns", 0),
            "DamageAuras" => ("Damage aura", 0),
            "MonsterContagions" => ("Contagion", 3),
            "MonsterEssenceDrains" => ("Essence Drain", 3),
            "MinionFire" => ("Minions (fire)", 0),
            "SentinelOfRadiance" => ("Sentinel", 0),
            "ItemElementalTriggers" => ("Item triggers", 0),
            _ => (source.Length > 0 ? source : "Other", 0),
        };
    }

    void OnHitTaken(MonsterHitTaken hit)
    {
        if (hit.Damage <= 0 || !_states.TryGetValue(hit.Player, out var state)) return;
        lock (state.Gate)
        {
            if (!Touch(state)) return;
            // As deathrecap: the life and energy shield the hit took, shared out by its types after mitigation, and what
            // landed before mitigation less what got through (overkill is not mitigation).
            double landedTotal = hit.Taken.MinTotal, cumulative = 0;
            int previous = 0;
            for (int i = 0; i < Order.Length; i++)
            {
                cumulative += hit.Taken[Order[i]].Min;
                int assigned = landedTotal > 0 ? (int)Math.Round(hit.Damage * (cumulative / landedTotal)) : (i == 0 ? hit.Damage : previous);
                int taken = assigned - previous;
                previous = assigned;
                double afterDefences = hit.Player.PlayerLife == 0 ? hit.Taken[Order[i]].Min : taken;
                long mitigated = (long)Math.Clamp(Math.Round(hit.Incoming[Order[i]].Min - afterDefences), 0, int.MaxValue);
                foreach (var totals in (ReadOnlySpan<Totals>)[state.Fight, state.All])
                {
                    totals.TakenHits[i] += taken;
                    totals.TakenMitigated[i] += mitigated;
                }
            }
            state.Fight.TakenTotal += hit.Damage;
            state.All.TakenTotal += hit.Damage;
        }
    }

    void OnDamageOverTime(Player player, DamageType type, int amount, double now)
    {
        int index = Array.IndexOf(Order, type);
        if (index < 0 || amount <= 0 || !_states.TryGetValue(player, out var state)) return;
        lock (state.Gate)
        {
            if (!Touch(state)) return;
            state.Fight.TakenOverTime[index] += amount; state.Fight.TakenTotal += amount;
            state.All.TakenOverTime[index] += amount; state.All.TakenTotal += amount;
        }
    }

    // ───────────────────────── sending ─────────────────────────

    async Task Tick(Player player, double seconds)
    {
        if (!_states.TryGetValue(player, out var state)) return;
        bool send;
        lock (state.Gate)
        {
            if (!state.On) return;
            state.SinceSend += seconds;
            send = state.SinceSend >= SendEvery && (state.Dirty || InFight(state) || state.OpenRequested);
        }
        if (send && _bridge.IsPluginReady(player)) await SendAsync(player, state);
    }

    static bool InFight(State state) => state.LastActivity >= 0
        && Stopwatch.GetElapsedTime(state.LastActivity).TotalSeconds <= DpsMeterProtocol.FightGapSeconds;

    Task SendAsync(Player player, State state)
    {
        string text;
        lock (state.Gate)
        {
            text = DpsMeterProtocol.EncodePair(SnapshotOf(state, state.Fight), SnapshotOf(state, state.All));
            state.OpenRequested = false;
            state.Dirty = false;
            state.SinceSend = 0;
        }
        return _bridge.SendTextAsync(player, text);
    }

    static double FightSeconds(State state, bool inFight) => state.FightStart < 0 ? 0
        : inFight ? Stopwatch.GetElapsedTime(state.FightStart).TotalSeconds
        : Stopwatch.GetElapsedTime(state.FightStart, state.LastActivity).TotalSeconds;

    static DpsMeterSnapshot SnapshotOf(State state, Totals totals)
    {
        bool inFight = InFight(state);
        double fight = FightSeconds(state, inFight);
        // The total's time: the fights already over, and this one (over or not, until the next one starts).
        double seconds = ReferenceEquals(totals, state.All) ? totals.EndedSeconds + fight : fight;
        var skills = totals.Skills.Values.OrderByDescending(s => s.Damage)
            .Select(s => new DpsMeterSkill(s.Name, s.Colour, s.Damage, s.Hits, s.Crits, s.Casts, s.MaxHit, s.Ticks, [.. s.ByType]))
            .ToList();
        var heals = totals.Heals.OrderByDescending(h => h.Value.Amount)
            .Select(h => new DpsMeterHeal(h.Key, h.Value.Amount, h.Value.Count)).ToList();
        return new DpsMeterSnapshot(state.OpenRequested, inFight, Math.Max(1, seconds), totals.DealtTotal, skills,
            totals.TakenTotal, [.. totals.TakenHits], [.. totals.TakenOverTime], totals.HealedTotal, heals, [.. totals.TakenMitigated]);
    }

    static IEnumerable<string> Describe(State state)
    {
        DpsMeterSnapshot s;
        lock (state.Gate) s = SnapshotOf(state, state.Fight);
        var c = CultureInfo.InvariantCulture;
        yield return string.Create(c, $"DPS meter (on, {s.Seconds:0.0} s): dealt {s.DealtTotal:N0} ({s.DealtTotal / s.Seconds:N0}/s), taken {s.TakenTotal:N0}.");
        foreach (var k in s.Skills.Take(6))
            yield return string.Create(c, $"  {k.Name}: {k.Damage:N0} ({k.Damage / s.Seconds:N0}/s)");
    }
}
