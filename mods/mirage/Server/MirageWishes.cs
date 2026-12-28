using System.Globalization;
using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;
using GameServer.Storage;

namespace LocalExile.Mods.Mirage;

/// <summary>
/// The wishes' effects LocalExile does not apply itself. A wish puts its stats on the mirage (the copy's area stats), and
/// LocalExile already reads the drop, rarity, soul, wisp and Allflame ones; these are the rest: what a mirage's kills and
/// caches drop, the players' buffs and ground, the monsters and objects a wish adds, and the caches at the broken chain.
/// Everything here reads the mirage's own stats, so it works without a map run, and only in a mirage.
/// </summary>
static class MirageWishes
{
    // FaridunWishes stats (client Stats rows + 1). Values are the wish's, scaled by the wishes' effect.
    const uint Rebirth = 22377;          // map_monster_chance_%_to_revive_on_death
    const uint Horizons = 22381;         // map_map_drop_chance_+%_final_from_faridun_wish
    const uint Fountain = 22387;         // map_contains_gold_fountain
    const uint Rust = 22391;             // map_contains_faridun_miniboss
    const uint Adrenaline = 22395;       // map_player_has_adrenaline
    const uint Onslaught = 22396;        // map_player_has_onslaught
    const uint Pursuit = 22468;          // map_monster_golden_volatile_on_death_chance_%
    const uint Oases = 22469;            // map_ground_oasis_base_magnitude
    const uint Wisdom = 22574;           // map_wisdom_scrolls_drop_as_currency_instead
    const uint PortalScrolls = 22575;    // map_portal_scrolls_drop_as_currency_instead
    const uint Trinkets = 22576;         // map_jewellery_drop_as_jewels_instead
    const uint Divine = 22730;           // map_player_has_divine_shrine
    const uint Echoing = 22731;          // map_player_has_echoing_shrine
    const uint Terror = 22733;           // map_boss_spawn_standalone_pinnacle
    const uint Croaks = 22772;           // map_contains_x_additional_toad_packs
    const uint UniqueJewel = 22804;      // faridun_grant_unique_jewel_on_breaking_chain
    const uint UniqueMap = 22805;        // faridun_grant_unique_map_on_breaking_chain
    const uint Elements = 22806;         // map_faridun_proliferation_buff
    const uint SkillQuality = 22807;     // map_active_skill_to_quality_active_skill
    const uint SupportQuality = 22808;   // map_support_to_quality_support
    const uint RedCoin = 22833, BlueCoin = 22834, GreenCoin = 22835;   // faridun_grant_*_coin_on_breaking_chain
    const uint Risk = 22836;             // map_mirage_contains_x_additional_atlas_packs
    const uint Titans = 22837;           // map_mirage_contains_additional_atlas_bosses
    const uint Uncertainty = 20314;      // map_num_additional_random_scarab_effects
    const uint FiveLink = 22642;         // faridun_grant_five_link_on_breaking_chain
    const uint CacheCurrency = 22724, CacheScarabs = 22725, CacheDecks = 22726, CacheMaps = 22727;   // faridun_grant_cache_*_on_breaking_chain
    const int FishesRow = 0;             // Wish for Fishes: no stat, the wish's row

    const int Salt = 0x67650020;

    // Monsters and items.
    const int Ridan = MirageAfarud.Ridan;
    const int Volatile = 10542;          // Metadata/Monsters/FaridunLeague/GoldenVolatile (Opulent Volatile)
    static readonly int[] Pinnacles = [5278, 6380, 7605, 8386, 10388];   // the *StandaloneMirage varieties

    // Their ordinary fights, in the same order: the bosses LocalExile's drop pools are kept under.
    static readonly string[] PinnaclePools =
    [
        "Metadata/Monsters/AtlasBosses/TheShaperBoss", "Metadata/Monsters/AtlasBosses/TheElder/TheElder",
        "Metadata/Monsters/LeagueSynthesis/SynthesisVenariusBoss", "Metadata/Monsters/AtlasExiles/AtlasExile5",
        "Metadata/Monsters/AtlasMemory/BenevolenceBoss",
    ];

    // The wiki: Terror's boss "has a chance to drop a unique item from their drop pool". The chance is an estimate, as
    // LocalExile's for the bosses of Maven's Invitation: The Feared.
    const double PinnacleUnique = 0.1;
    const string FrogPack = "FaridunFrogPack";
    const string FountainPack = "FaridunFountainPack";
    const string FountainObject = "Metadata/MiscellaneousObjects/Faridun/FaridunFountain";
    const string StackedDeck = "Metadata/Items/DivinationCards/DivinationCardDeck";
    const string FishingRod = "Metadata/Items/Weapons/TwoHandWeapon/FishingRods/FishingRod1";
    const string WisdomScroll = "Metadata/Items/Currency/CurrencyIdentification";
    const string PortalScroll = "Metadata/Items/Currency/CurrencyPortal";

    /// <summary>The Atlas's uber packs (MonsterPacks 3040-3083): the Wish for Risk's "difficult and rewarding monsters".</summary>
    static readonly string[] RiskPacks =
    [
        .. Enumerable.Range(1, 8).Select(i => $"AtlasUber-fire{i}"),
        .. Enumerable.Range(1, 5).Select(i => $"Atlasuber-cold{i}"),
        .. Enumerable.Range(1, 6).Select(i => $"AtlasUber-Lightning{i}"),
        .. Enumerable.Range(1, 6).Select(i => $"AtlasUber-Chaos{i}"),
        .. Enumerable.Range(1, 19).Select(i => $"AtlasUber-Physical{i}"),
    ];

    // Where the wishes' additions go in a new mirage: "kind:x,y;...", and how many of them are made already.
    const string KeySpawns = "mirage.wishspawns";
    const string KeySpawned = "mirage.wishspawned";
    const string KeyRidanSpawned = "mirage.ridanspawned";   // "1" once Ridan roams this mirage (kept apart from the plan's count)
    const string KeyFountainUsed = "mirage.fountain";
    // Rust's and Terror's bosses came to the broken chain (each kept once it stands).
    const string KeyRustBoss = "mirage.boss.rust", KeyTerrorBoss = "mirage.boss.terror";
    // The monsters a wish marks, kept with the instance so a reload of the mod knows them: "id,id,...".
    const string KeyAnomalous = "mirage.anomalous", KeyReborn = "mirage.reborn";

    const int OasisSpots = 6, MaxRisk = 12, MaxCroaks = 10, MaxTitans = 3, TitanBosses = 2;
    const double OasisRadius = 12, BuffSeconds = 6, BuffEverySeconds = 2;

    sealed class State
    {
        public readonly SemaphoreSlim Gate = new(1, 1);
        public readonly HashSet<uint> Anomalous = [];   // Zarokh's monsters (a Kelari sigil's gold)
        public string? AnomalousRaw;
        public readonly HashSet<uint> Reborn = [];      // risen once already (Wish for Rebirth)
        public string? RebornRaw;
        public volatile MirageSource.WishSelection? Wishes;                      // cached chosen wishes + distinct djinn ids
        public volatile int AnomalyGold = int.MinValue;                          // cached Kelari/map anomaly gold +%
        public SharedObject? Fountain;
        public bool Bosses;   // the chain's bosses are being made
    }

    static HashSet<uint> ParseIds(string? raw, out bool clean)
    {
        clean = true;
        var ids = new HashSet<uint>();
        if (string.IsNullOrEmpty(raw)) return ids;
        foreach (string part in raw.Split(','))
        {
            if (part.Length > 0 && uint.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out uint id) && id != 0)
            {
                if (!ids.Add(id)) clean = false;
            }
            else
            {
                clean = false;
            }
        }
        return ids;
    }

    static HashSet<uint> ParseIds(string? raw) => ParseIds(raw, out _);

    static void Refresh(InstanceState instance, string key, HashSet<uint> set, ref string? cachedRaw)
    {
        instance.ContentState.TryGetValue(key, out string? raw);
        if (ReferenceEquals(raw, cachedRaw)) return;
        cachedRaw = raw;
        set.Clear();
        if (string.IsNullOrEmpty(raw)) return;
        foreach (uint id in ParseIds(raw)) set.Add(id);
    }

    static void MergeId(InstanceState instance, string key, uint id)
    {
        if (id == 0) return;
        string text = id.ToString(CultureInfo.InvariantCulture);
        instance.ContentState.AddOrUpdate(key, text, (_, existing) =>
        {
            if (string.IsNullOrEmpty(existing)) return text;
            var merged = ParseIds(existing, out bool clean);
            if (!merged.Add(id)) return clean ? existing : string.Join(',', merged);
            return clean ? existing + "," + text : string.Join(',', merged);
        });
    }

    static readonly ConditionalWeakTable<InstanceState, State> States = new();

    static State StateOf(InstanceState instance) => States.GetValue(instance, _ => new State());

    /// <summary>An instance's fountain object, if this load made it (for blocking each arrival).</summary>
    public static SharedObject? FountainOf(InstanceState instance) =>
        States.TryGetValue(instance, out var state) ? state.Fountain : null;

    static bool StillIn(Player player, InstanceState instance) =>
        !player.Closed && !player.LeavingArea && ReferenceEquals(player.Instance, instance);

    // A fixed owner for the Oasis grounds (not the per-connection Player.Id): every arrival expires the previous visit's
    // grounds, and unload can expire them too without knowing which connection placed them.
    const uint OasisOwner = 0x4F415349;   // "OASI"

    /// <summary>Removes the fountains and oasis ground and ends the wishes' timed buffs; the next load makes them again
    /// from the instances' ContentState.</summary>
    public static void Clear()
    {
        foreach (var (instance, state) in States)
            if (state.Fountain is { Removed: false } fountain) MirageObjects.Remove(instance, fountain);
        States.Clear();
        foreach (var instance in global::Program.Instances.Snapshot())
            foreach (var player in instance.InGamePlayers())
            {
                if (player.Closed) continue;
                ExpireHostileGrounds(player, OasisOwner);
                foreach (var (_, template) in BuffWishes)
                    if (Buff(template) is { } spec) RemoveTimedBuffLocked(player, spec.Id);
            }
        Buffs.Clear();
        Told.Clear();
    }

    /// <summary>A completed Mirage made again (its instance closed): its wishes gave their bosses already.</summary>
    public static void Spent(InstanceState instance)
    {
        instance.ContentState[KeyRustBoss] = "1";
        instance.ContentState[KeyTerrorBoss] = "1";
        MirageProvidence.Spent(instance);
        MirageReflection.Spent(instance);
    }

    static int Stat(InstanceState instance, uint stat) => instance.KeptAreaStats?.GetValueOrDefault(stat) ?? 0;

    static bool In(Player player, out InstanceState instance)
    {
        instance = player.Instance!;
        return instance is not null && MirageSource.IsMirage(player);
    }

    // ── Stat overlays (at load): what LocalExile's own stats do for a wish's map stat ─────────────────────────────

    /// <summary>
    /// Hindrance: the mirage's monsters are chilled and hindered; Power: the players' kills explode. The map stats name
    /// the stats LocalExile already applies (chill's action speed, hinder's movement speed, the explosion chance).
    /// </summary>
    public static IDisposable Overlay(string owner) => GameData.AddFxTableOverlay(owner,
        areaMonsterStats:
        [
            new GameDataStore.FxAreaStatRow("map_monsters_are_chilled", "action_speed_-%", 15),
            new GameDataStore.FxAreaStatRow("map_monsters_are_hindered", "base_movement_velocity_+%", -30),
        ],
        areaPlayerStats:
        [
            new GameDataStore.FxAreaStatRow("map_player_explode_enemies_for_10%_life_as_random_element_on_kill_chance_%",
                "explode_enemies_for_10%_life_as_random_element_on_kill_chance_%", 1),
        ]);

    // ── A new mirage: the wishes' additions get their spots ─────────────────────────────────────────────────────

    /// <summary>How many spots of the region the wishes' additions need (after the chain and the anomalies).</summary>
    /// <param name="ridan">Ridan roams this Mirage (<see cref="MirageSource.RidanInMirage"/>).</param>
    public static int SpotsWanted(InstanceState instance, bool ridan) =>
        (Stat(instance, Oases) > 0 ? OasisSpots : 0)
        + Math.Clamp(Stat(instance, Titans), 0, MaxTitans)
        + Math.Clamp(Stat(instance, Risk), 0, MaxRisk)
        + Math.Clamp(Stat(instance, Croaks), 0, MaxCroaks)
        + (Stat(instance, Fountain) > 0 ? 1 : 0)
        + (ridan ? 1 : 0)
        + MirageMod.Settings.afarud_packs;

    /// <summary>Keeps where each addition goes, in the order <see cref="SpotsWanted"/> counts them.</summary>
    public static void Plan(Player player, InstanceState instance, bool ridan, IReadOnlyList<(int X, int Y)> spots)
    {
        var plan = new List<string>();
        int next = 0;
        void Take(string kind, int count)
        {
            for (int i = 0; i < count && next < spots.Count; i++, next++) plan.Add($"{kind}:{spots[next].X},{spots[next].Y}");
        }
        Take("oasis", Stat(instance, Oases) > 0 ? OasisSpots : 0);
        Take("titans", Math.Clamp(Stat(instance, Titans), 0, MaxTitans));
        Take("risk", Math.Clamp(Stat(instance, Risk), 0, MaxRisk));
        Take("croaks", Math.Clamp(Stat(instance, Croaks), 0, MaxCroaks));
        Take("fountain", Stat(instance, Fountain) > 0 ? 1 : 0);
        // Not wishes: Ridan's rare visit, and every Mirage's Afarud packs.
        Take("ridan", ridan ? 1 : 0);
        Take("afarud", MirageMod.Settings.afarud_packs);
        instance.ContentState[KeySpawns] = string.Join(';', plan);
        if (plan.Count > 0) MirageMod.Log($"{CharacterName(player)}: the wishes add {string.Join(", ", plan)}");
    }

    static List<(string Kind, (int X, int Y) At)> Planned(InstanceState instance)
    {
        var result = new List<(string, (int, int))>();
        foreach (string entry in (instance.ContentState.GetValueOrDefault(KeySpawns) ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            int colon = entry.IndexOf(':');
            if (colon <= 0) continue;
            var xy = entry[(colon + 1)..].Split(',');
            if (xy.Length == 2 && int.TryParse(xy[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)
                && int.TryParse(xy[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y))
                result.Add((entry[..colon], (x, y)));
        }
        return result;
    }

    /// <summary>Merges one newly spawned Zarokh monster id into the instance's ContentState via CAS without calling
    /// StateOf(instance), and refreshes the current load's State if one exists, so a reload during SpawnPack neither
    /// loses ids, leaves a new load stale, clobbers new-load writes, nor leaks a State.</summary>
    public static void KeepAnomaly(InstanceState instance, uint id)
    {
        if (id == 0) return;
        MergeId(instance, KeyAnomalous, id);
        if (States.TryGetValue(instance, out var current))
            lock (current.Anomalous)
                Refresh(instance, KeyAnomalous, current.Anomalous, ref current.AnomalousRaw);
    }

    static void KeepReborn(InstanceState instance, uint id)
    {
        if (id == 0) return;
        MergeId(instance, KeyReborn, id);
        if (States.TryGetValue(instance, out var current))
            lock (current.Reborn)
                Refresh(instance, KeyReborn, current.Reborn, ref current.RebornRaw);
    }

    // ── Building: the wishes' monsters (once per instance) and the fountain (each load of the mod) ─────────────

    /// <param name="complete">The mirage's chain is broken: no more monsters come.</param>
    public static async Task Build(Player player, InstanceState instance, bool complete)
    {
        var plan = Planned(instance);
        if (plan.Count == 0) return;
        var state = StateOf(instance);
        long generation = MirageMod.Generation;
        await state.Gate.WaitAsync();
        try
        {
            if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance)) return;
            if (!complete) await SpawnAll(player, instance, plan, generation);
            if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance)) return;
            if (state.Fountain is null && instance.ContentState.GetValueOrDefault(KeyFountainUsed) != "1"
                && plan.FirstOrDefault(p => p.Kind == "fountain") is { Kind: not null } fountain)
            {
                var at = MirageObjects.Walkable(player, fountain.At);
                if (MirageObjects.Describe(FountainObject, at.X, at.Y, clickable: true) is { } obj)
                {
                    state.Fountain = obj;
                    if (!await MirageObjects.Create(player, obj, $"Mirage: the fountain of wealth at ({at.X}, {at.Y})")) state.Fountain = null;
                }
                else Once("fountain", $"the fountain object {FountainObject} could not be described");
            }
        }
        catch (Exception e) when (e is not (IOException or ObjectDisposedException or OperationCanceledException))
        {
            MirageMod.Log($"{CharacterName(player)}: the wishes' additions could not be made: {e}");
        }
        finally { state.Gate.Release(); }
    }

    /// <summary>
    /// The plan's monsters, from the first entry not made yet: each entry is kept made once it is spawned with the player
    /// still here, so a mirage left midway (everyone gone, a restart, a reload) makes the rest when it is built again.
    /// </summary>
    static async Task SpawnAll(Player player, InstanceState instance, List<(string Kind, (int X, int Y) At)> plan, long generation)
    {
        int start = int.TryParse(instance.ContentState.GetValueOrDefault(KeySpawned), NumberStyles.Integer, CultureInfo.InvariantCulture,
            out int made) ? Math.Max(0, made) : 0;
        byte level = MirageSource.Level(player);
        ulong mirage = player.InstanceNumber;   // read now: the player may leave while a pack spawns
        int seed = AreaPopulation.PopulationSeed(player.Layout.Hash, player.Seed);
        int risk = 0, croaks = 0, titans = 0, afarud = 0;
        for (int index = start; index < plan.Count; index++)
        {
            if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance)) break;
            var (kind, at) = plan[index];
            var rng = MirageRandom.Of(seed, Salt, index);
            switch (kind)
            {
                case "risk":
                    // Wish for Risk: packs of the Atlas's hardest monsters, at least magic.
                    risk += await MirageSource.SpawnPack(player, RiskPacks[rng.Next(RiskPacks.Length)], at, level, rng, generation, MonsterRarity.Magic);
                    break;
                case "croaks":
                    croaks += await MirageSource.SpawnPack(player, FrogPack, at, level, rng, generation);
                    break;
                case "afarud":
                    afarud += await MirageSource.SpawnPack(player, MirageAfarud.Packs[rng.Next(MirageAfarud.Packs.Length)], at, level, rng, generation);
                    break;
                case "titans":
                    // Wish for Titans: one or three additional packs of Atlas bosses.
                    var bosses = MapScarabBosses.Bosses;
                    if (bosses.Count == 0) break;
                    foreach (int pick in Enumerable.Range(0, bosses.Count).OrderBy(_ => rng.Next()).Take(TitanBosses))
                    {
                        if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance)) break;
                        var boss = bosses[pick];
                        var place = MirageObjects.Walkable(player, (at.X + rng.Next(-6, 7), at.Y + rng.Next(-6, 7)));
                        if (await SpawnMonster(player, boss, level, MonsterRarity.Unique, place.X, place.Y, log: false, alone: false,
                                placement: MonsterPlacement.Established, instanceOwned: true) != 0)
                            titans++;
                    }
                    break;
            }
            // Interrupted (the player left or the mod reloaded during the spawn): the entry comes again with the next build.
            if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance)) break;
            instance.ContentState[KeySpawned] = (index + 1).ToString(CultureInfo.InvariantCulture);
        }
        if (risk + croaks + titans > 0)
            MirageMod.Log($"{CharacterName(player)}: the wishes' monsters: {risk} of risk, {croaks} toads, {titans} Atlas bosses");
        if (afarud > 0) MirageMod.Log($"{CharacterName(player)}: the Mirage's Afarud: {afarud} monster(s)");

        // Ridan has his own mark and comes last: if he does not come, the next build tries again and the rest is not held back.
        int roaming = plan.FindIndex(p => p.Kind == "ridan");
        if (roaming < 0 || !MirageMod.IsCurrent(generation) || !StillIn(player, instance)
            || MirageSource.SourceOf(mirage) is not { } source || !MirageSource.RidanInMirage(source)) return;
        if (Monsters.Find(Ridan) is not { Supported: true })
        {
            Once("ridan", "Ridan is not supported");
            return;
        }
        string claim = $"pending:{Guid.NewGuid():N}";
        if (!instance.ContentState.TryAdd(KeyRidanSpawned, claim)) return;
        var cell = plan[roaming].At;
        var rows = new List<int>();
        var attempted = new List<int>();
        bool threw = false;
        try
        {
            await MirageSource.SpawnPack(player, MirageAfarud.RidanPack, cell, level, MirageRandom.Of(seed, Salt, roaming), generation,
                rows: rows, attempted: attempted);
        }
        catch { threw = true; throw; }
        finally
        {
            if (rows.Contains(Ridan)) MirageSource.RidanCame(mirage);
            if (rows.Count == 0 && (!attempted.Contains(Ridan) || (!threw && MirageMod.IsCurrent(generation))))
                instance.ContentState.TryRemove(new KeyValuePair<string, string>(KeyRidanSpawned, claim));
            else
                instance.ContentState.TryUpdate(KeyRidanSpawned, "1", claim);
        }
        if (!MirageMod.IsCurrent(generation)) return;
        if (rows.Contains(Ridan))
            MirageMod.Log($"{CharacterName(player)}: Ridan and {rows.Count - 1} of his guard roam the Mirage at ({cell.X}, {cell.Y})");
        else if (rows.Count > 0)
            MirageMod.Log($"{CharacterName(player)}: {rows.Count} of Ridan's guard roam the Mirage at ({cell.X}, {cell.Y}), but Ridan could not be spawned");
    }

    // ── Each arrival and the area's clock: the players' ground and buffs ───────────────────────────────────────

    /// <summary>Wish for Oases: patches of Oasis ground that regenerate the players' life and mana, for each arrival.</summary>
    public static void Arrived(Player player, InstanceState instance)
    {
        int magnitude = Stat(instance, Oases);
        if (magnitude <= 0) return;
        var spots = Planned(instance).Where(p => p.Kind == "oasis").Select(p => p.At).ToList();
        if (spots.Count == 0) return;
        if (GroundKindOf("Oasis") is not { } kind)
        {
            Once("oasis", "the Oasis ground is not known");
            return;
        }
        // The stat is the share of life and mana regenerated a second (poewiki Oasis ground: 10%); the buff's stats are per minute.
        if (Program.Stats.Key("life_regeneration_rate_per_minute_%") is not { } life
            || Program.Stats.Key("mana_regeneration_rate_per_minute_%") is not { } mana)
        {
            Once("oasis-stats", "the regeneration stats are not known");
            return;
        }
        var stats = new Dictionary<uint, int> { [life] = magnitude * 60, [mana] = magnitude * 60 };
        long generation = MirageMod.Generation;
        _ = MirageSource.Settle(AreaFrames.Start(async () =>
        {
            if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance)) return;
            ExpireHostileGrounds(player, OasisOwner);
            foreach (var at in spots)
            {
                if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance)) return;
                await PlaceHostileGround(player, OasisOwner, kind, stats, at, OasisRadius, 3600);
            }
        }));
    }

    static readonly (uint Stat, string Template)[] BuffWishes =
    [
        (Onslaught, "MapModPlayerOnslaught"),
        (Adrenaline, "MapModPlayerAdrenaline"),
        (Elements, "FaridunProliferationBuff"),        // Blessing of the Storm
        (Echoing, "shrine_echoing_player"),
        (Divine, "DivineShrineBuff"),
    ];

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, BuffSpec?> Buffs = new(StringComparer.Ordinal);

    static BuffSpec? Buff(string template) => Buffs.GetOrAdd(template, t =>
    {
        try { return BuffFromTemplate(t); }
        catch (Exception e) when (e is FormatException or KeyNotFoundException or ArgumentException or InvalidOperationException)
        {
            Once("buff:" + t, $"the buff {t} is not known: {e.Message}");
            return null;
        }
    });

    /// <summary>
    /// AreaTick in a mirage: the buffs of Momentum (Onslaught, Adrenaline), Elements (Blessing of the Storm) and Godhood
    /// (Echoing and Divine shrines) last while the player stays in it, renewed every few seconds.
    /// </summary>
    public static Func<Player, double, Task>? Watch(Player player)
    {
        if (!In(player, out var instance)) return null;
        long generation = MirageMod.Generation;
        var buffs = BuffWishes.Where(b => Stat(instance, b.Stat) > 0).Select(b => Buff(b.Template)).OfType<BuffSpec>().ToArray();
        if (buffs.Length == 0) return null;
        double wait = 0;
        return (p, seconds) =>
        {
            if (!MirageMod.IsCurrent(generation)) return Task.CompletedTask;
            if ((wait -= seconds) > 0) return Task.CompletedTask;
            wait = BuffEverySeconds;
            // The tick runs in the area's frame already.
            if (p.Closed || p.LeavingArea || p.PlayerLife == 0 || !ReferenceEquals(p.Instance, instance)) return Task.CompletedTask;
            foreach (var buff in buffs) GainTimedBuff(p, buff, BuffSeconds);
            return Task.CompletedTask;
        };
    }

    // ── Kills ──────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Rebirth: a monster may rise again once where it died. Pursuit: a monster may release an Opulent Volatile. Cheap
    /// for every kill: one dictionary lookup outside a mirage.
    /// </summary>
    public static void Kill(KillContext kill)
    {
        var player = kill.Player;
        if (!In(player, out var instance)) return;
        var monster = kill.Monster;
        if (monster.Variety is not { } variety || !monster.OriginallyHostile || monster.AlliedMinion || monster.TemporarilyAllied
            || monster.NoRewards) return;
        int rebirth = Stat(instance, Rebirth), pursuit = Stat(instance, Pursuit);
        if (rebirth <= 0 && pursuit <= 0) return;
        if (MirageSource.IsGuard(kill.VarietyId)) return;
        var state = StateOf(instance);
        var rng = AreaRng(player);
        bool rise;
        lock (state.Reborn)
        {
            Refresh(instance, KeyReborn, state.Reborn, ref state.RebornRaw);
            rise = rebirth > 0 && monster.Rarity != MonsterRarity.Unique && variety.Row != Volatile
                && !state.Reborn.Contains(monster.ObjectId) && rng.Next(100) < rebirth;
        }
        bool release = pursuit > 0 && variety.Row != Volatile && rng.Next(100) < pursuit;
        if (rise || release) After(kill, instance, state, monster, variety, rise, release);
    }

    /// <summary>A kill's rise or volatile, after the kill (its own method: the closure is made only when one comes).</summary>
    static void After(KillContext kill, InstanceState instance, State state, SpawnedMonster monster, MonsterCatalog.Variety variety,
        bool rise, bool release)
    {
        var player = kill.Player;
        var at = kill.At;
        byte level = monster.Level;
        var rarity = monster.Rarity;
        var mods = monster.Mods;
        long generation = MirageMod.Generation;
        kill.Later(() =>
        {
            // Not awaited: the kill's later work runs in order, and a spawn waits on the area's frame.
            _ = MirageSource.Settle(AreaFrames.Start(async () =>
            {
                if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance)) return;
                if (rise)
                {
                    // Kept as it is added (before post-add awaits or death), so a reload/exception never loses the id.
                    int kept = 0;
                    void Keep(uint id)
                    {
                        if (id == 0 || Interlocked.Exchange(ref kept, 1) != 0) return;
                        KeepReborn(instance, id);
                    }
                    uint risen = await SpawnMonster(player, variety, level, rarity, at.X, at.Y, log: false, alone: false, mods: mods,
                        placement: MonsterPlacement.Established, instanceOwned: true,
                        owned: (id, _) => Keep(id),
                        ownedCurrent: () => MirageMod.IsCurrent(generation));
                    Keep(risen);
                    if (!MirageMod.IsCurrent(generation)) return;
                }
                if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance)) return;
                if (release && Monsters.Find(Volatile) is { Supported: true } opulent)
                    await MirageVolatiles.Spawn(player, opulent, level, at,
                        ownedCurrent: () => MirageMod.IsCurrent(generation));
                else if (release) Once("volatile", "the Opulent Volatile is not supported");
            }));
            return Task.CompletedTask;
        });
    }

    // ── Drops ──────────────────────────────────────────────────────────────────────────────────────────────────

    static volatile string? volatileId;
    static readonly string?[] pinnacleIds = new string?[Pinnacles.Length];

    /// <summary>A mirage's kills: Horizons' maps, a Kelari sigil's gold, an Opulent Volatile's gold, the Afarud's and
    /// Ridan's own items, and the changes of Glittering, Glyphs and Trinkets.</summary>
    public static void Drops(DropRoll roll)
    {
        if (roll.Cancel) return;
        var player = roll.Player;
        if (!In(player, out var instance))
        {
            MirageAfarud.Drops(roll, mirage: false, astral: false);
            return;
        }
        int horizons = Stat(instance, Horizons);
        if (horizons != 0) roll.MapRelated *= Math.Max(0, 1 + horizons / 100.0);
        var state = StateOf(instance);
        bool anomalous;
        lock (state.Anomalous)
        {
            Refresh(instance, KeyAnomalous, state.Anomalous, ref state.AnomalousRaw);
            anomalous = roll.Monster.ObjectId != 0 && state.Anomalous.Contains(roll.Monster.ObjectId);
        }
        MirageAfarud.Drops(roll, mirage: true, astral: anomalous);
        PinnacleDrops(roll);
        var wishes = state.Wishes;
        if (wishes is null)
        {
            // Kept only once the map is found: a miss must not cost the whole Mirage its coins.
            if (MirageSource.SourceOf(player.InstanceNumber) is { } source) state.Wishes = wishes = MirageSource.SelectionOf(source);
        }
        // By this kill's own lookup, not state.Wishes: another kill may have found the map meanwhile.
        bool known = wishes is not null;
        wishes ??= MirageSource.WishSelection.Empty;
        MirageCoins.Drops(roll, wishes.Rows.Length > 0, wishes.Djinns, anomalous);
        if (anomalous)
        {
            int gold = state.AnomalyGold;
            if (gold == int.MinValue)
            {
                gold = MirageTuning.WithSigils(MirageTuning.For(instance.KeptAreaStats), wishes.Rows).AnomalyGoldIncreased;
                if (known) state.AnomalyGold = gold;
            }
            if (gold != 0) roll.Gold *= Math.Max(0, 1 + gold / 100.0);
        }
        volatileId ??= Monsters.Find(Volatile)?.Id;
        // A touched volatile's pile is placed by MirageVolatiles; one killed by a skill drops its gold here.
        if (MirageVolatiles.Cancels(player, roll.Monster.ObjectId)) roll.Cancel = true;
        else if (volatileId is not null && roll.Monster.VarietyId == volatileId) roll.Gold *= 10;
        if (Change(player, instance) is { } change) roll.Changes.Add(change);
    }

    /// <summary>Terror's boss may drop one unique of its ordinary fight's pool (never the Uber one's).</summary>
    static void PinnacleDrops(DropRoll roll)
    {
        if (roll.Cancel || roll.Monster.Rarity != MonsterRarity.Unique || string.IsNullOrEmpty(roll.Monster.VarietyId)) return;
        // Looked up again until found: the monster catalog may not be ready at the first kill.
        int index = -1;
        for (int i = 0; i < Pinnacles.Length; i++)
        {
            var id = System.Threading.Volatile.Read(ref pinnacleIds[i]);
            if (id is null && Monsters.Find(Pinnacles[i])?.Id is { } found)
            {
                id = found;
                System.Threading.Volatile.Write(ref pinnacleIds[i], id);
            }
            if (id == roll.Monster.VarietyId)
            {
                index = i;
                break;
            }
        }
        var rng = Random.Shared;
        if (index < 0 || rng.NextDouble() >= PinnacleUnique) return;
        var uniques = UniquesFor(roll.Player);
        var item = DropsFor(roll.Player).BossDrops(PinnaclePools[index], roll.Monster.Level, rng, isUber: false)
            .FirstOrDefault(d => d.Item.Rarity == ItemRarity.Unique)?.Item;
        // The Incarnation of Dread's are kept as shares of one unique, which BossDrops leaves to the boss's own handler.
        if (item is null && SharedUnique(DropDataProvider.Default.Current, PinnaclePools[index], rng) is { } name
            && uniques.Find(name) is { } definition && definition.Name == name)
        {
            int bonus = definition.EncounterItemLevelBonus ?? ItemDrops.ItemLevelBonus(MonsterRarity.Unique);
            byte level = (byte)Math.Clamp(roll.Monster.Level + bonus, 1, 100);
            item = uniques.Create(definition with { ItemLevel = level }, rng) is { } made ? made with { Identified = false } : null;
        }
        if (item is null)
        {
            Once("pinnacle" + index, $"{roll.Monster.Name} has no unique to drop in LocalExile's data");
            return;
        }
        roll.Made.Add(item);
        MirageMod.Log($"Mirage: {roll.Monster.Name} drops {uniques.NameOf(item) ?? "a unique"}");
    }

    /// <summary>One of a boss's drop_boss_items uniques noted "guaranteed unique", by their shares; null without any.</summary>
    static string? SharedUnique(DropDataProvider.Snapshot data, string bossId, Random rng)
    {
        if (data.Bosses.TryGetValue(bossId, out var boss) && !boss.Enabled) return null;   // as BossDrops
        var shares = data.BossItems.Values
            .Where(r => r.BossId == bossId && r.ItemKind == "unique" && (r.OverrideChance ?? r.Chance) > 0
                && r.Notes?.StartsWith("guaranteed unique", StringComparison.Ordinal) == true)
            .Select(r => (r.ItemId, Share: (r.OverrideChance ?? r.Chance)!.Value)).ToList();
        double pick = rng.NextDouble() * shares.Sum(s => s.Share);
        foreach (var (item, share) in shares)
        {
            if (pick < share) return item;
            pick -= share;
        }
        return shares.Count > 0 ? shares[^1].ItemId : null;
    }

    /// <summary>A mirage's chests (its caches and the map's own copied ones): the same changes as its kills.</summary>
    public static void ChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        if (!In(player, out var instance)) return;
        if (Change(player, instance) is { } change) Apply(change, AreaRng(player), drops);
    }

    static void Apply(Func<ItemDrops.Drop, Random, IEnumerable<ItemDrops.Drop>> change, Random rng, List<ItemDrops.Drop> drops)
    {
        var changed = drops.SelectMany(d => change(d, rng)).ToList();
        drops.Clear();
        drops.AddRange(changed);
    }

    /// <summary>
    /// Glittering: gems drop with random quality; Glyphs: scrolls of wisdom and portal drop as other currency; Trinkets:
    /// rings, amulets and belts drop as jewels. Null when the mirage has none of them.
    /// </summary>
    static Func<ItemDrops.Drop, Random, IEnumerable<ItemDrops.Drop>>? Change(Player player, InstanceState instance)
    {
        bool skills = Stat(instance, SkillQuality) > 0, supports = Stat(instance, SupportQuality) > 0;
        bool wisdom = Stat(instance, Wisdom) > 0, portals = Stat(instance, PortalScrolls) > 0, trinkets = Stat(instance, Trinkets) > 0;
        if (!(skills || supports || wisdom || portals || trinkets)) return null;
        return (drop, rng) =>
        {
            var type = drop.Type;
            if (type.Quest is not null) return [drop];
            if ((skills && type.Class == "Active Skill Gem" || supports && type.Class == "Support Skill Gem") && drop.Item.Quality == 0)
                return [drop with { Item = drop.Item with { Quality = (byte)rng.Next(1, 21) } }];
            if (wisdom && type.Id == WisdomScroll || portals && type.Id == PortalScroll)
                return DropsFor(player).CurrencyDrop(MirageSource.Level(player), rng, excludeScrolls: true) is { } currency ? [currency] : [drop];
            // Not uniques: the Mirage's own Afarud and Restored uniques are amulets and belts too.
            if (trinkets && type.Class is "Ring" or "Amulet" or "Belt" && drop.Item.Rarity != ItemRarity.Unique)
                return DropsFor(player).Container(MirageSource.Level(player), 1, 0, rng, t => t.Class is "Jewel" or "AbyssJewel") is { Count: > 0 } jewels
                    ? jewels : [drop];
            return [drop];
        };
    }

    // ── The chain breaks ───────────────────────────────────────────────────────────────────────────────────────

    static readonly (uint Stat, string Chest, string Kind)[] CacheWishes =
    [
        (CacheCurrency, "Metadata/Chests/Faridun/WishCacheCurrency", "Wish:Currency"),        // Fortune
        (CacheScarabs, "Metadata/Chests/Faridun/WishCacheScarabs", "Wish:Scarabs"),           // Skittering
        (CacheDecks, "Metadata/Chests/Faridun/WishCacheStackedDecks", "Wish:StackedDecks"),   // Augury
        (CacheMaps, "Metadata/Chests/Faridun/WishCacheMaps", "Wish:Maps"),                    // Distant Horizons
        (UniqueMap, "Metadata/Chests/Faridun/WishCacheUniqueMap", "Wish:UniqueMap"),          // Strange Horizons
        (RedCoin, "Metadata/Chests/Faridun/WishCacheRedCoin", "Wish:RedCoin"),                // Flame
        (BlueCoin, "Metadata/Chests/Faridun/WishCacheBlueCoin", "Wish:BlueCoin"),             // Tides
        (GreenCoin, "Metadata/Chests/Faridun/WishCacheGreenCoin", "Wish:GreenCoin"),          // Sands
        (UniqueJewel, "Metadata/Chests/Faridun/WishCacheUniqueJewel", "Wish:UniqueJewel"),    // Eminence
        (FiveLink, "Metadata/Chests/Faridun/WishCacheFiveLinkBody", "Wish:FiveLink"),         // Craftsmanship
    ];

    /// <summary>The wishes' Astral caches that come near the chain when it breaks (wiki: "Wishes that spawn an Astral
    /// Cache will do so near the Astral Chain's location after completing the mirage").</summary>
    public static List<(string Chest, string Kind)> ChainCaches(Player player, InstanceState instance)
    {
        var result = CacheWishes.Where(c => Stat(instance, c.Stat) > 0).Select(c => (c.Chest, c.Kind)).ToList();
        if (MirageSource.SourceOf(player.InstanceNumber) is { } source && MirageSource.Chosen(source).Contains(FishesRow))
            result.Add(("Metadata/Chests/Faridun/WishCacheUniqueWeapon", "Wish:Fishes"));
        return result;
    }

    /// <summary>
    /// Rust: Ridan and his guard come at the broken chain; Terror: a pinnacle boss. Each once per mirage, kept once it
    /// stands: a completed mirage whose boss never came (everyone left as the chain broke, a restart, a spawn cut short)
    /// brings it with the next arrival. A completed Mirage made again (<see cref="Spent"/>) brings none.
    /// </summary>
    public static async Task ChainBroken(Player player, InstanceState instance, (int X, int Y) at)
    {
        if (player.Closed || player.LeavingArea || !ReferenceEquals(player.Instance, instance)) return;
        long generation = MirageMod.Generation;
        if (!MirageMod.IsCurrent(generation)) return;
        try { await MirageProvidence.Show(player, instance, at); }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException or IOException or ObjectDisposedException)
        {
            Once("seer", $"Mirage: the Nameless Seer could not come: {e.Message}");
        }
        if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance)) return;
        try { await MirageReflection.Show(player, instance, at); }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException or IOException or ObjectDisposedException)
        {
            Once("mist", $"Mirage: the Reflecting Mist could not come: {e.Message}");
        }
        if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance)) return;
        bool rust = Stat(instance, Rust) > 0 && instance.ContentState.GetValueOrDefault(KeyRustBoss) != "1";
        bool terror = Stat(instance, Terror) > 0 && instance.ContentState.GetValueOrDefault(KeyTerrorBoss) != "1";
        if (!rust && !terror) return;
        var state = StateOf(instance);
        lock (state)
        {
            if (state.Bosses) return;
            state.Bosses = true;
        }
        try
        {
            byte level = MirageSource.Level(player);
            var rng = MirageRandom.Of(AreaPopulation.PopulationSeed(player.Layout.Hash, player.Seed), Salt ^ 0x100);
            if (rust && MirageMod.IsCurrent(generation) && StillIn(player, instance))
            {
                var cell = MirageObjects.Walkable(player, (at.X + 14, at.Y));
                if (Monsters.Find(Ridan) is { Supported: true })
                {
                    // Ridan is his pack's own boss (MonsterPacks 3145: always one, unique) and its first monster.
                    // Kept before he spawns, and given back if he did not come: a reload meanwhile must not bring him again.
                    string claim = $"pending:{Guid.NewGuid():N}";
                    if (instance.ContentState.TryAdd(KeyRustBoss, claim))
                    {
                        var came = new List<int>();
                        var attempted = new List<int>();
                        bool threw = false;
                        try { await MirageSource.SpawnPack(player, MirageAfarud.RidanPack, cell, level, rng, generation, rows: came, attempted: attempted); }
                        catch { threw = true; throw; }
                        finally
                        {
                            if (came.Count == 0 && (!attempted.Contains(Ridan) || (!threw && MirageMod.IsCurrent(generation))))
                                instance.ContentState.TryRemove(new KeyValuePair<string, string>(KeyRustBoss, claim));
                            else
                                instance.ContentState.TryUpdate(KeyRustBoss, "1", claim);
                        }
                        if (!MirageMod.IsCurrent(generation)) return;
                        if (came.Contains(Ridan))
                            MirageMod.Log($"{CharacterName(player)}: the Wish for Rust brings Ridan and {came.Count - 1} of his guard");
                        else if (came.Count > 0)
                            MirageMod.Log($"{CharacterName(player)}: the Wish for Rust spawned {came.Count} guard(s) but Ridan could not be spawned");
                    }
                }
                else
                {
                    Once("ridan", "Ridan is not supported");
                }
            }
            if (terror && MirageMod.IsCurrent(generation) && StillIn(player, instance))
            {
                var supported = Pinnacles.Select(p => Monsters.Find(p)).Where(v => v is { Supported: true }).ToList();
                if (supported.Count > 0)
                {
                    var boss = supported[rng.Next(supported.Count)]!;
                    var cell = MirageObjects.Walkable(player, (at.X - 14, at.Y));
                    string claim = $"pending:{Guid.NewGuid():N}";
                    if (instance.ContentState.TryAdd(KeyTerrorBoss, claim))
                    {
                        uint id = 0;
                        bool threw = false;
                        try
                        {
                            id = await SpawnMonster(player, boss, level, MonsterRarity.Unique, cell.X, cell.Y, log: false, alone: false,
                                placement: MonsterPlacement.Established, instanceOwned: true,
                                owned: (_, _) => { },
                                ownedCurrent: () => MirageMod.IsCurrent(generation));
                        }
                        catch { threw = true; throw; }
                        finally
                        {
                            if (id == 0 && !threw)
                                instance.ContentState.TryRemove(new KeyValuePair<string, string>(KeyTerrorBoss, claim));
                            else
                                instance.ContentState.TryUpdate(KeyTerrorBoss, "1", claim);
                        }
                        if (!MirageMod.IsCurrent(generation)) return;
                        if (id != 0) MirageMod.Log($"{CharacterName(player)}: the Wish for Terror brings {boss.Name}");
                    }
                }
                else
                {
                    Once("terror", "no pinnacle boss is supported");
                }
            }
        }
        finally
        {
            lock (state) state.Bosses = false;
        }
    }

    /// <summary>What a wish's Astral cache holds; null for any other cache.</summary>
    public static List<ItemDrops.Drop>? CacheDrops(Player player, string kind, Random rng)
    {
        if (!kind.StartsWith("Wish:", StringComparison.Ordinal)) return null;
        var drops = DropsFor(player);
        int level = MirageSource.Level(player);
        var list = new List<ItemDrops.Drop>();
        void Add(ItemDrops.Drop? drop)
        {
            if (drop is not null) list.Add(drop);
        }
        void Repeat(int count, Func<ItemDrops.Drop?> roll)
        {
            for (int i = 0; i < count; i++) Add(roll());
        }
        switch (kind[5..])
        {
            case "Currency": Repeat(8, () => drops.CurrencyDrop(level, rng, excludeScrolls: true)); break;
            case "Scarabs": Repeat(6, () => drops.Scarab(rng, level)); break;
            case "StackedDecks": Add(Stack(player, StackedDeck, 5)); break;
            case "Maps":
                int tier = MapRunOf(player)?.Area.Tier is > 0 and var t ? t : Math.Clamp(level - 67, 1, 16);
                Repeat(6, () => drops.MapAtTier(Math.Min(16, tier + rng.Next(0, 2)), level, MonsterRarity.Unique, rng, 0, false));
                break;
            case "UniqueMap": Add(drops.UniqueMapDrop(level, rng)); break;
            case "RedCoin": Add(Stack(player, "Metadata/Items/Currency/CurrencyWishSupportGemRed", 1)); break;
            case "BlueCoin": Add(Stack(player, "Metadata/Items/Currency/CurrencyWishSupportGemBlue", 1)); break;
            case "GreenCoin": Add(Stack(player, "Metadata/Items/Currency/CurrencyWishSupportGemGreen", 1)); break;
            case "UniqueJewel": Add(drops.UniqueDrop(level, rng, b => b.Class is "Jewel" or "AbyssJewel")); break;
            case "FiveLink": Add(FiveLinked(player, drops, level, rng)); break;
            case "Fishes":
                Add(drops.UniqueDrop(level, rng, b => b.Id == FishingRod)
                    ?? (ItemsFor(player).ById(FishingRod) is { } rod ? drops.RollBase(rod, level, MonsterRarity.Rare, rng) : null));
                break;
        }
        // Nothing of its kind to roll (no unique map, say): the cache holds random items instead of nothing.
        return list.Count > 0 ? list : null;
    }

    /// <summary>Wish for Craftsmanship: a body armour whose first five sockets are linked (a natural six-link stays one).</summary>
    static ItemDrops.Drop? FiveLinked(Player player, ItemDrops drops, int level, Random rng)
    {
        const int Linked = 5;
        // A unique may have sockets of its own: roll again.
        for (int i = 0; i < 20; i++)
        {
            var drop = drops.Container(level, 1, 0, rng, t => t.Class == "Body Armour")
                .FirstOrDefault(d => d.Type.Class == "Body Armour" && d.Item.Rarity != ItemRarity.Unique);
            if (drop is null) continue;
            if (drop.Item.Links?.Any(l => l >= Linked) == true) return drop;
            var needs = ItemsFor(player).Requirements(drop.Type);
            List<ItemSocket> sockets = [.. drop.Item.Sockets];
            while (sockets.Count < Linked)
                sockets.Add(new(SocketColours.Roll(needs, drop.Item.ItemLevel, drop.Item.Quality, rng)));
            byte[] links = [Linked, .. Enumerable.Repeat((byte)1, sockets.Count - Linked)];
            return drop with { Item = drop.Item with { Sockets = sockets, Links = links } };
        }
        return null;
    }

    static ItemDrops.Drop? Stack(Player player, string id, int count) =>
        ItemsFor(player).ById(id) is { } type
            ? new ItemDrops.Drop(ItemCatalog.Create(type) with { StackSize = (ushort)Math.Clamp(count, 1, Math.Max(1, (int)type.MaxStack)) }, type)
            : null;

    // ── The fountain of wealth (Wish for Prosperity) ───────────────────────────────────────────────────────────

    public static async Task<bool> Use(Player player, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if (player.Instance is not { } instance || !States.TryGetValue(instance, out var state)
            || state.Fountain is not { } fountain || fountain.Id != use.TargetId)
            return false;
        long generation = MirageMod.Generation;
        if (!await MirageCaches.WalkUp(player, use, requestedAt, fountain)) return true;
        if (!MirageMod.IsCurrent(generation) || !StillIn(player, instance) || fountain.Removed) return true;
        lock (fountain)
        {
            if (fountain.Opened) return true;
            fountain.Opened = true;
        }
        byte level = MirageSource.Level(player);
        var rng = AreaRng(player);
        // Its gold, and the volatiles it wakes.
        var placed = new List<(uint Id, WorldItemObject Item, string Log)>();
        try
        {
            if (Environment.GetEnvironmentVariable("Game_DROPS") != "0" && GameEvents.AllowsLoot(player))
                for (int i = 0; i < 8; i++)
                    if (DropsFor(player).Gold(level, MonsterRarity.Unique, rng, 3) is { } gold)
                    {
                        var at = player.Layout.Near((fountain.X + rng.Next(-4, 5), fountain.Y + rng.Next(-4, 5)));
                        var ground = new WorldItemObject(at.X, at.Y, gold.Item);
                        uint gid = instance.Ground.Add(ground, player, shared: true);
                        placed.Add((gid, ground, "Mirage: gold from the fountain of wealth"));
                    }
        }
        catch (Exception e) when (e is not (IOException or ObjectDisposedException or OperationCanceledException))
        {
            // Nothing given: the fountain stays to be used again.
            if (placed.Count == 0)
            {
                lock (fountain) fountain.Opened = false;
                MirageMod.Log($"{CharacterName(player)}: the fountain of wealth failed: {e}");
                return true;
            }
            MirageMod.Log($"{CharacterName(player)}: the fountain of wealth gave {placed.Count} pile(s) before it failed: {e}");
        }
        // Used once its gold is on the ground: from here on a failure only loses the show, not the reward.
        instance.ContentState[KeyFountainUsed] = "1";
        await MirageObjects.SetStates(player, fountain, ("activated", 1));
        await PresentDrops(player, placed, 0.3);
        if (!MirageMod.IsCurrent(generation)) return true;
        int volatiles = await MirageSource.SpawnPack(player, FountainPack, (fountain.X, fountain.Y), level, rng, generation);
        if (!MirageMod.IsCurrent(generation)) return true;
        MirageMod.Log($"{CharacterName(player)}: the fountain of wealth gives {placed.Count} gold pile(s) and {volatiles} volatile(s)");
        return true;
    }

    // ── Uncertainty: the mirage's random scarab effects ────────────────────────────────────────────────────────

    /// <summary>
    /// Wish for Uncertainty: the mirage gets the effects of random scarabs (their implicit stats, rolled), added to its
    /// stats as the copy is made.
    /// </summary>
    public static Dictionary<uint, int> WithScarabs(Player player, Dictionary<uint, int> stats, uint seed)
    {
        int count = Math.Clamp(stats.GetValueOrDefault(Uncertainty), 0, 20);
        if (count == 0) return stats;
        var scarabs = ItemsFor(player).All
            .Where(t => t.Id.StartsWith("Metadata/Items/Scarabs/", StringComparison.Ordinal) && t.Implicits is { Count: > 0 })
            .ToList();
        if (scarabs.Count == 0) return stats;
        var rng = MirageRandom.Of(unchecked((int)seed), Salt ^ 0x200);
        var names = new List<string>();
        int added = 0;
        for (int i = 0; i < count; i++)
        {
            var scarab = scarabs[rng.Next(scarabs.Count)];
            names.Add(scarab.Name);
            foreach (var mod in scarab.Implicits!)
                foreach (var stat in mod.Stats)
                {
                    // Only the area's own stats (map_…): what the map device alone reads has no place in the area.
                    if (!Program.Stats.Name(stat.Id).StartsWith("map_", StringComparison.Ordinal)) continue;
                    int value = stat.Min >= stat.Max ? stat.Min : rng.Next(stat.Min, stat.Max + 1);
                    stats[stat.Id] = stats.GetValueOrDefault(stat.Id) + value;
                    added++;
                }
        }
        MirageMod.Log($"{CharacterName(player)}: the Wish for Uncertainty adds {string.Join(", ", names)} ({added} stat(s))");
        return stats;
    }

    // ── Logging ────────────────────────────────────────────────────────────────────────────────────────────────

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> Told = new(StringComparer.Ordinal);

    static void Once(string key, string message)
    {
        if (Told.TryAdd(key, 0)) MirageMod.Log($"Mirage wishes: {message}");
    }
}
