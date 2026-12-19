using GameServer.Core.World;
using GameServer.Modding;

namespace LocalExile.Mods.TargetDummy;

/// <summary>
/// Spawns the game's Target Dummy with fixed defences from a profile, keeps it from moving or attacking, and tracks what
/// each dummy took: the damage the hit and damage-over-time events report, against the life it actually lost.
/// </summary>
public sealed class TargetDummyMod : IMod, IDisposable
{
    const string DummyId = "Metadata/Monsters/Dummy/Dummy";
    const string Usage = "/dummy [profile] [immortal|mortal] [count] | /dummy list | /dummy info [verbose] | /dummy reset | /dummy clear";
    const int MaxPack = 20;

    readonly List<IDisposable> _subscriptions = [];
    readonly object _gate = new();
    readonly Dictionary<SpawnedMonster, Dummy> _dummies = new(ReferenceEqualityComparer.Instance);
    readonly Dictionary<Player, Dummy> _latest = new(ReferenceEqualityComparer.Instance);
    Dictionary<string, TargetDummySettings.Profile> _profiles = new(StringComparer.OrdinalIgnoreCase);
    int _maxDummies = 20;

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        var choices = mod.Settings<TargetDummySettings.Choices>();
        _profiles = new(choices.Profiles, StringComparer.OrdinalIgnoreCase);
        _maxDummies = Math.Max(1, choices.MaxDummies);
        _subscriptions.Add(GameEvents.MonsterHitDealt.Add(id, hit => Record(hit.Target, hit.Now, hit.Damage, hit.LifeLost, hit.ShieldLost, dot: false)));
        _subscriptions.Add(GameEvents.MonsterDamageOverTime.Add(id, tick => Record(tick.Target, tick.Now, tick.Damage, tick.LifeLost, tick.ShieldLost, dot: true)));
        // Leaving an area or the game removes the player's dummies: left standing, they would stay in the instance (a
        // hideout is kept) with nothing tracking them.
        _subscriptions.Add(GameEvents.PlayerLeaving.Add(id, (player, why) =>
        {
            foreach (var d in Forget(player)) Despawn(d);
            return Task.CompletedTask;
        }));
        _subscriptions.Add(GameEvents.Command(id, "dummy", Usage, Run));
    }

    /// <summary>Unloading removes every dummy the mod spawned, so a reload or disable leaves none behind.</summary>
    public void Dispose()
    {
        foreach (var s in _subscriptions) s.Dispose();
        _subscriptions.Clear();
        List<Dummy> all;
        lock (_gate)
        {
            all = [.. _dummies.Values];
            _dummies.Clear();
            _latest.Clear();
        }
        foreach (var d in all) Despawn(d);
    }

    static void Despawn(Dummy d)
    {
        try { DespawnMonster(d.Owner, d.Id); }
        catch (Exception) { /* the owner's area is gone: the dummy went with it */ }
    }

    async Task Run(Player player, string[] args)
    {
        string verb = args.Length == 0 ? "" : args[0].ToLowerInvariant();
        if (verb == "list")
        {
            if (Monsters.Error is { } listError) { await Reply(player, listError); return; }
            if (Monsters.Find(DummyId) is not { } listDummy) { await Reply(player, $"{DummyId} is not in the game data."); return; }
            foreach (var (listName, listProfile) in _profiles.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase))
            {
                try { await Reply(player, TargetDummySettings.Describe(listName, listProfile, Monsters, listDummy)); }
                catch (ArgumentException ex) { await Reply(player, $"{listName}: {ex.Message}"); }
            }
            return;
        }
        if (verb == "clear")
        {
            var removed = Forget(player);
            foreach (var d in removed) Despawn(d);
            // Dummies an earlier version or a restart left in this area: the game's Target Dummy held the way Hold holds one.
            var leftovers = player.Area.Monsters
                .Where(kv => kv.Value.Variety?.Id == DummyId && kv.Value.ScriptHeld && kv.Value.BusyUntil == double.MaxValue
                    && !removed.Any(d => d.Id == kv.Key))
                .Select(kv => kv.Key).ToList();
            foreach (uint leftover in leftovers) DespawnMonster(player, leftover);
            await Reply(player, $"Removed {removed.Count + leftovers.Count} target dummy(ies).");
            return;
        }
        if (verb == "info")
        {
            Dummy? d;
            lock (_gate) _latest.TryGetValue(player, out d);
            if (d is null) { await Reply(player, "No target dummy spawned by you."); return; }
            bool verbose = args.Length > 1 && args[1].Equals("verbose", StringComparison.OrdinalIgnoreCase);
            foreach (var line in Info(d, verbose)) await Reply(player, line);
            return;
        }
        if (verb == "reset")
        {
            List<Dummy> mine;
            lock (_gate) mine = _dummies.Values.Where(d => ReferenceEquals(d.Owner, player)).ToList();
            foreach (var d in mine) lock (d) d.Reset();
            await Reply(player, $"Reset the counters of {mine.Count} target dummy(ies).");
            return;
        }

        bool? immortal = null;
        string? name = null;
        int count = 1;
        foreach (string word in args)
        {
            string w = word.ToLowerInvariant();
            if (w is "immortal" or "mortal") immortal = w == "immortal";
            else if (int.TryParse(w, out int n) && n >= 1 && n <= MaxPack) count = n;
            else if (name is null && !int.TryParse(w, out _)) name = word;
            else { await Reply(player, $"Usage: {Usage} (count 1 to {MaxPack})"); return; }
        }
        name ??= "plain";
        if (!_profiles.TryGetValue(name, out var profile))
        {
            await Reply(player, $"No profile \"{name}\". Profiles: {string.Join(", ", _profiles.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase))}.");
            return;
        }
        if (Monsters.Error is { } error) { await Reply(player, error); return; }
        if (Monsters.Find(DummyId) is not { } dummy || !dummy.Supported)
        {
            await Reply(player, $"{DummyId} is not supported by this server.");
            return;
        }

        TargetDummySettings.Plan plan;
        try { plan = TargetDummySettings.Build(name, profile, Monsters, dummy); }
        catch (ArgumentException ex) { await Reply(player, ex.Message); return; }

        int have;
        lock (_gate) have = _dummies.Values.Count(d => ReferenceEquals(d.Owner, player));
        if (have + count > _maxDummies)
        {
            await Reply(player, $"You have {have} target dummy(ies); the limit is {_maxDummies}. /dummy clear removes them.");
            return;
        }
        double now = player.Clock.Elapsed.TotalSeconds;
        var (cx, cy) = SpawnSpot(player, now);
        float rotation = FaceTowards(player, now);
        int spawned = 0;
        uint firstId = 0;
        foreach (var (dx, dy) in PackOffsets(count))
        {
            var (x, y) = count == 1 ? (cx, cy) : player.SpawnNear((cx + dx, cy + dy));
            uint id = await SpawnMonster(player, dummy, plan.Level, plan.Rarity, x, y,
                extraStats: plan.Stats, ownedMaximumLife: plan.Life, rotation: rotation);
            if (!player.Area.Monsters.TryGetValue(id, out var monster)) continue;
            var tracker = new Dummy(player, id, monster, name, immortal ?? true, plan.Summary);
            monster.CannotDie = tracker.Immortal;
            lock (_gate)
            {
                _dummies[monster] = tracker;
                _latest[player] = tracker;
            }
            Hold(monster, player.Clock.Elapsed.TotalSeconds);
            if (spawned++ == 0) firstId = id;
        }
        if (spawned == 0) { await Reply(player, "The target dummy did not spawn."); return; }
        string what = spawned == 1 ? $"Target dummy (object 0x{firstId:x})" : $"{spawned} target dummies";
        await Reply(player, $"{what}, {((immortal ?? true) ? "immortal" : "mortal")}: {plan.Summary}");
    }

    /// <summary>Offsets of a pack in world cells, around its centre: rings of six at 4 cells apart, so an area skill
    /// catches several and a chain or pierce has the next target close.</summary>
    static IEnumerable<(int Dx, int Dy)> PackOffsets(int count)
    {
        yield return (0, 0);
        int placed = 1;
        for (int ring = 1; placed < count; ring++)
            for (int i = 0; i < 6 * ring && placed < count; i++, placed++)
            {
                double angle = 2 * Math.PI * i / (6 * ring);
                yield return ((int)Math.Round(4 * ring * Math.Cos(angle)), (int)Math.Round(4 * ring * Math.Sin(angle)));
            }
    }

    /// <summary>A hit or damage-over-time tick on a dummy: keeps the report sums, samples the life, restores it when immortal.</summary>
    void Record(SpawnedMonster target, double now, int damage, int lifeLost, int shieldLost, bool dot)
    {
        Dummy? d;
        lock (_gate) _dummies.TryGetValue(target, out d);
        if (d is null) return;
        lock (d)
        {
            d.Reported(damage, lifeLost, shieldLost, dot);
            d.Sample(now);
        }
    }

    List<Dummy> Forget(Player player)
    {
        lock (_gate)
        {
            var mine = _dummies.Values.Where(d => ReferenceEquals(d.Owner, player)).ToList();
            foreach (var d in mine) _dummies.Remove(d.Monster);
            _latest.Remove(player);
            return mine;
        }
    }

    /// <summary>Holds a dummy where it stands: no walk, no aggro, no AI turns (the script-held state a bestiary net uses).
    /// Hits do not clear it, and the dummy still takes damage.</summary>
    static void Hold(SpawnedMonster m, double now)
    {
        m.Aggro = false;
        m.ScriptHeld = true;
        // Busy for ever, but finite: minions and totems skip a script-held monster whose busy time is infinite
        // (a netted beast), and the dummy must stay a target for them.
        m.BusyUntil = double.MaxValue;
        m.LastTarget = null;
        var at = m.Walk.Position(now);
        m.Walk.Order(at.X, at.Y, now);
    }

    /// <summary>The monster's rotation to face the player: the native convention atan2(dx, -dy) of the direction to the player.</summary>
    static float FaceTowards(Player player, double now)
    {
        var (fx, fy) = player.Walk.Facing(now);
        return MathF.Atan2(-fx, fy);
    }

    static (int X, int Y) SpawnSpot(Player player, double now)
    {
        var (px, py) = player.Walk.Position(now);
        var (fx, fy) = player.Walk.Facing(now);
        double length = Math.Sqrt((double)fx * fx + (double)fy * fy);
        if (length == 0) (fx, fy, length) = (0, -1, 1);
        const double Distance = 12;
        int tx = px + (int)Math.Round(Distance * fx / length);
        int ty = py + (int)Math.Round(Distance * fy / length);
        return player.SpawnNear((tx, ty));
    }

    /// <summary>The latest dummy's lines; verbose adds the precision check (reported against actual life lost).</summary>
    static List<string> Info(Dummy d, bool verbose)
    {
        lock (d)
        {
            long reportedLost = d.LifeLostReported + d.ShieldLostReported;
            var lines = new List<string>
            {
                $"Target dummy 0x{d.Id:x} ({d.Profile}, {(d.Immortal ? "immortal" : "mortal")}): life {d.Monster.Life}/{d.Monster.MaxLife}" + (d.Died ? ", dead" : ""),
                $"Defences: {d.Summary}",
                $"Taken: {d.Hits} hits, {d.Dots} damage-over-time ticks, {d.ActualLost} life lost",
            };
            if (verbose)
            {
                lines.Add($"Reported: Damage {d.DamageReported}, LifeLost+ShieldLost {reportedLost}");
                lines.Add($"Actual: life lost {d.ActualLost}, healed {d.Healed}, immortal restores {d.Restores} (restored {d.Restored} life)");
                lines.Add($"Unreported damage: {d.ActualLost - reportedLost} (life lost that the reports do not explain)");
            }
            return lines;
        }
    }

    static Task Reply(Player player, string text) => player.Commands!.Reply(text);

    /// <summary>One dummy's tracking: what it was spawned with, what the events reported, and the life it actually lost.</summary>
    sealed class Dummy
    {
        public Dummy(Player owner, uint id, SpawnedMonster monster, string profile, bool immortal, string summary)
        {
            Owner = owner;
            Id = id;
            Monster = monster;
            Profile = profile;
            Immortal = immortal;
            Summary = summary;
            LastLife = monster.Life;
        }

        public Player Owner { get; }
        public uint Id { get; }
        public SpawnedMonster Monster { get; }
        public string Profile { get; }
        public bool Immortal { get; }
        public string Summary { get; }

        public uint LastLife;
        public int Hits, Dots, Restores;
        public long DamageReported, LifeLostReported, ShieldLostReported;
        public long ActualLost, Healed, Restored;
        public bool Died;

        /// <summary>Zeroes the counters for a new measurement; the dummy's life is taken as the new starting point.</summary>
        public void Reset()
        {
            Hits = Dots = Restores = 0;
            DamageReported = LifeLostReported = ShieldLostReported = ActualLost = Healed = Restored = 0;
            LastLife = Monster.Life;
        }

        public void Reported(int damage, int lifeLost, int shieldLost, bool dot)
        {
            if (dot) Dots++; else Hits++;
            DamageReported += damage;
            LifeLostReported += lifeLost;
            ShieldLostReported += shieldLost;
        }

        /// <summary>Compares the life with the last sample: a drop is life lost, a rise a heal. An immortal dummy below half
        /// its maximum life is restored to full; that restore is counted as restored, not as healed.</summary>
        public void Sample(double now)
        {
            uint life = Monster.Life;
            if (life < LastLife) ActualLost += LastLife - life;
            else if (life > LastLife) Healed += life - LastLife;
            if (Immortal && life > 0 && (ulong)life * 2 < Monster.MaxLife)
            {
                Restored += Monster.MaxLife - life;
                Monster.Life = Monster.MaxLife;
                Restores++;
                life = Monster.Life;
            }
            if (Monster.Dead) Died = true;
            Hold(Monster, now);
            LastLife = life;
        }
    }
}
