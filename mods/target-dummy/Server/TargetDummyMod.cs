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
    const string Usage = "/dummy [profile] [immortal|mortal] | /dummy list | /dummy info | /dummy clear";

    readonly List<IDisposable> _subscriptions = [];
    readonly object _gate = new();
    readonly Dictionary<SpawnedMonster, Dummy> _dummies = new(ReferenceEqualityComparer.Instance);
    readonly Dictionary<Player, Dummy> _latest = new(ReferenceEqualityComparer.Instance);
    Dictionary<string, TargetDummySettings.Profile> _profiles = new(StringComparer.OrdinalIgnoreCase);

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        _profiles = new(mod.Settings<TargetDummySettings.Choices>().Profiles, StringComparer.OrdinalIgnoreCase);
        _subscriptions.Add(GameEvents.MonsterHitDealt.Add(id, hit => Record(hit.Target, hit.Now, hit.Damage, hit.LifeLost, hit.ShieldLost, dot: false)));
        _subscriptions.Add(GameEvents.MonsterDamageOverTime.Add(id, tick => Record(tick.Target, tick.Now, tick.Damage, tick.LifeLost, tick.ShieldLost, dot: true)));
        _subscriptions.Add(GameEvents.PlayerLeaving.Add(id, (player, why) =>
        {
            lock (_gate)
            {
                foreach (var d in _dummies.Values.Where(d => ReferenceEquals(d.Owner, player)).ToList()) _dummies.Remove(d.Monster);
                _latest.Remove(player);
            }
            return Task.CompletedTask;
        }));
        _subscriptions.Add(GameEvents.Command(id, "dummy", Usage, Run));
    }

    public void Dispose()
    {
        foreach (var s in _subscriptions) s.Dispose();
        _subscriptions.Clear();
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
            foreach (var m in removed) Kill(m);
            await Reply(player, $"Removed {removed.Count} target dummy(ies); their bodies stay until the game clears them.");
            return;
        }
        if (verb == "info")
        {
            Dummy? d;
            lock (_gate) _latest.TryGetValue(player, out d);
            if (d is null) { await Reply(player, "No target dummy spawned by you."); return; }
            foreach (var line in Info(d)) await Reply(player, line);
            return;
        }

        bool? immortal = null;
        string? name = null;
        foreach (string word in args)
        {
            string w = word.ToLowerInvariant();
            if (w is "immortal" or "mortal") immortal = w == "immortal";
            else if (name is null) name = word;
            else { await Reply(player, $"Usage: {Usage}"); return; }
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

        var (x, y) = SpawnSpot(player, player.Clock.Elapsed.TotalSeconds);
        uint id = await SpawnMonster(player, dummy, plan.Level, plan.Rarity, x, y,
            extraStats: plan.Stats, ownedMaximumLife: plan.Life,
            rotation: FaceTowards(player, player.Clock.Elapsed.TotalSeconds));
        if (!player.Area.Monsters.TryGetValue(id, out var monster))
        {
            await Reply(player, "The target dummy did not spawn.");
            return;
        }
        var tracker = new Dummy(player, id, monster, name, immortal ?? true, plan.Summary);
        lock (_gate)
        {
            _dummies[monster] = tracker;
            _latest[player] = tracker;
        }
        Hold(monster, player.Clock.Elapsed.TotalSeconds);
        await Reply(player, $"Target dummy {(tracker.Immortal ? "immortal" : "mortal")} (object 0x{id:x}): {plan.Summary}");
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

    List<SpawnedMonster> Forget(Player player)
    {
        lock (_gate)
        {
            var mine = _dummies.Values.Where(d => ReferenceEquals(d.Owner, player)).ToList();
            foreach (var d in mine) _dummies.Remove(d.Monster);
            _latest.Remove(player);
            return mine.Select(d => d.Monster).ToList();
        }
    }

    /// <summary>Takes a dummy out of play: dead, no rewards, no hold. There is no public despawn for a monster yet (the
    /// retire helper is internal), so its body stays in the area until the game clears it.</summary>
    static void Kill(SpawnedMonster m)
    {
        m.NoRewards = true;
        m.ScriptHeld = false;
        m.Aggro = false;
        m.Life = 0;
        m.Dead = true;
    }

    /// <summary>Holds a dummy where it stands: no walk, no aggro, no AI turns (the script-held state a bestiary net uses).
    /// Hits do not clear it, and the dummy still takes damage.</summary>
    static void Hold(SpawnedMonster m, double now)
    {
        m.Aggro = false;
        m.ScriptHeld = true;
        m.BusyUntil = double.PositiveInfinity;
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

    static List<string> Info(Dummy d)
    {
        lock (d)
        {
            long reportedLost = d.LifeLostReported + d.ShieldLostReported;
            return
            [
                $"Target dummy 0x{d.Id:x} ({d.Profile}, {(d.Immortal ? "immortal" : "mortal")}): life {d.Monster.Life}/{d.Monster.MaxLife}" + (d.Died ? ", dead" : ""),
                $"Applied: {d.Summary}",
                $"Reported: {d.Hits} hits, {d.Dots} damage-over-time ticks, Damage {d.DamageReported}, LifeLost+ShieldLost {reportedLost}",
                $"Actual: life lost {d.ActualLost}, healed {d.Healed}, immortal restores {d.Restores} (restored {d.Restored} life)",
                $"Unreported damage: {d.ActualLost - reportedLost} (life lost that the reports do not explain)",
            ];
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
