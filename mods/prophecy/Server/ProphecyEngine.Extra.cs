using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Prophecy;

// The extended half of the engine: kill tags and the Kill-event path, the area-entry extra effects (rogue exiles,
// warbands, Beyond, strongboxes, objects), the special event hooks (strongbox/chest open, object use, shrine buff,
// vendor, crafting, map opening, gem drops) and the named handler switch each roster entry may select.
sealed partial class ProphecyEngine
{
    // ---- static kill-tag tables and spawn pools ----------------------------------------------------------------

    sealed class TagSets
    {
        public readonly HashSet<string> RogueExiles = new(StringComparer.OrdinalIgnoreCase);
        public readonly HashSet<string> Warband = new(StringComparer.OrdinalIgnoreCase);
        public readonly HashSet<string> TormentSpirits = new(StringComparer.OrdinalIgnoreCase);
        public readonly HashSet<string> Invasion = new(StringComparer.OrdinalIgnoreCase);
        public readonly List<(string Id, string Name, int MinLevel)> ExilePool = [];
        public readonly List<string> InvasionBosses = [];
        public readonly Dictionary<string, string[]> WarbandTiers = new(StringComparer.OrdinalIgnoreCase); // "fire:1" .. "fire:4"
        // Beyond packs per damage type: a unique boss first, then followers.
        public readonly Dictionary<string, string[]> Beyond = new(StringComparer.OrdinalIgnoreCase);
    }

    static readonly Lazy<TagSets> TagData = new(LoadTagSets);

    static IEnumerable<int> ParseIntList(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) yield break;
        foreach (string part in text.Trim().TrimStart('[').TrimEnd(']').Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            if (int.TryParse(part, out int n)) yield return n;
    }

    static TagSets LoadTagSets()
    {
        var sets = new TagSets();
        try
        {
            var varieties = ClientTables.TableOrEmpty("MonsterVarieties");
            string? VarId(int row) => varieties.Row(row)?.TextOrNull("Id");
            string? VarName(int row) => varieties.Row(row)?.TextOrNull("Name");
            string? VarIdByPath(string? path)
            {
                if (string.IsNullOrEmpty(path)) return null;
                foreach (var r in varieties) if (r.TextOrNull("Id") == path) return path;
                return null;
            }

            // Rogue exiles: the wild rows (RogueExiles column 1 set: 31 rows), their gigantified varieties and the three
            // Faridun exiles. Other RogueExiles rows (map bosses, supporters, descent, arena) are not Rogue Exiles.
            foreach (var row in ClientTables.TableOrEmpty("RogueExiles"))
            {
                if (row.IntOrNull("MonsterVarietiesKey") is not int r || VarId(r) is not { } id) continue;
                bool wild = row.BoolOrNull("__col1") == true;
                if (!wild && !id.Contains("Faridun", StringComparison.OrdinalIgnoreCase)) continue;
                sets.RogueExiles.Add(id);
                if (wild) sets.ExilePool.Add((id, VarName(r) ?? id, row.IntOrNull("__col2") ?? 1));
            }
            foreach (var row in ClientTables.TableOrEmpty("RogueExileGiants"))
                if (row.IntOrNull("Id") is int r && VarId(r) is { } id) sets.RogueExiles.Add(id);
            if (sets.ExilePool.Count == 0)
                foreach (string id in sets.RogueExiles)
                    sets.ExilePool.Add((id, id, 1));

            // Warbands: WarbandsPackMonsters rows (WarbandsFire1/WarbandsCold1/WarbandsLightning1) and their four tiers.
            foreach (var row in ClientTables.TableOrEmpty("WarbandsPackMonsters"))
            {
                string? packId = row.TextOrNull("Id") ?? "";
                string band = packId.Contains("Fire", StringComparison.OrdinalIgnoreCase) ? "fire"
                    : packId.Contains("Cold", StringComparison.OrdinalIgnoreCase) ? "cold"
                    : packId.Contains("Lightning", StringComparison.OrdinalIgnoreCase) ? "lightning" : "";
                if (band.Length == 0) continue;
                string[] names = ["Tier1_MonsterVarietiesKeys", "Tier2_MonsterVarietiesKeys", "Tier3_MonsterVarietiesKeys", "Tier4_MonsterVarietiesKeys"];
                for (int t = 0; t < names.Length; t++)
                {
                    var ids = new List<string>();
                    // The tier lists are int-list columns: read them with the typed ClientRow accessor (TextOrNull throws).
                    foreach (int r in row.Has(names[t]) && !row.IsNull(names[t]) ? row.Ints(names[t]) : [])
                        if (VarId(r) is { } id) { ids.Add(id); sets.Warband.Add(id); }
                    sets.WarbandTiers[$"{band}:{t + 1}"] = [.. ids];
                }
            }

            // Tormented spirits: the TormentCatalog's varieties.
            try
            {
                foreach (var spirit in TormentCatalog.All)
                    if (!string.IsNullOrEmpty(spirit.Variety)) sets.TormentSpirits.Add(spirit.Variety);
            }
            catch { }

            // Invasion monsters: the MonsterVarieties rows the Invasion league brought (ids carrying "Invasion");
            // the bosses among them are the ones whose id carries "Boss" or a "SideAreaInvasion" suffix.
            foreach (var row in varieties)
            {
                string? id = row.TextOrNull("Id");
                if (id is null || !id.Contains("Invasion", StringComparison.OrdinalIgnoreCase)) continue;
                sets.Invasion.Add(id);
                if (id.Contains("Boss", StringComparison.OrdinalIgnoreCase) || id.Contains("SideAreaInvasion", StringComparison.OrdinalIgnoreCase))
                    sets.InvasionBosses.Add(id);
            }
            if (sets.InvasionBosses.Count == 0) sets.InvasionBosses.AddRange(sets.Invasion);

            // Beyond: the faction bosses and their followers, by the damage type the boss deals.
            sets.Beyond["fire"] = ["Metadata/Monsters/BeyondDemons/BeyondDemon3-1", "Metadata/Monsters/BeyondDemons/BeyondDemon2-3", "Metadata/Monsters/BeyondDemons/BeyondDemon2-8"];
            sets.Beyond["cold"] = ["Metadata/Monsters/BeyondDemons/BeyondDemon3-3", "Metadata/Monsters/BeyondDemons/BeyondDemon2-4", "Metadata/Monsters/BeyondDemons/BeyondDemon2-7"];
            sets.Beyond["lightning"] = ["Metadata/Monsters/BeyondDemons/BeyondDemon3-2", "Metadata/Monsters/BeyondDemons/BeyondDemon2-5", "Metadata/Monsters/BeyondDemons/BeyondDemon2-6"];
            sets.Beyond["chaos"] = ["Metadata/Monsters/BeyondDemons/BeyondDemon3-4", "Metadata/Monsters/BeyondDemons/BeyondDemon1-1", "Metadata/Monsters/BeyondDemons/BeyondDemon2-2"];
            sets.Beyond["physical"] = ["Metadata/Monsters/BeyondDemons/BeyondDemon3-5", "Metadata/Monsters/BeyondDemons/BeyondDemon2-1", "Metadata/Monsters/BeyondDemons/BeyondDemon1-2"];
            foreach (var key in sets.Beyond.Keys.ToList())
                sets.Beyond[key] = [.. sets.Beyond[key].Where(id => VarIdByPath(id) is not null)];
        }
        catch (Exception ex) { Console.WriteLine($"[prophecy] tag tables could not be read: {ex.GetType().Name}: {ex.Message}"); }
        return sets;
    }

    static int AreaLevel(Player player) =>
        Math.Clamp(Game.MapRunOf(player)?.Area.Level ?? (player.Pools.Level > 0 ? player.Pools.Level : 1), 1, 100);

    // ---- kill: Kill event (the spawned monster is at hand: possessed / Bloodline / Inner Treasure tags, handlers) ----

    public async void OnKillContext(KillContext kill)
    {
        try { await HandleKillContext(kill); }
        catch (Exception ex) { _mod.Log($"kill-context handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    async Task HandleKillContext(KillContext kill)
    {
        var player = kill.Player;
        var world = Program.WorldOf(player);
        var active = ProphecyMod.Read(world);
        string area = player.Layout.Id;
        string areaName = ProphecyMod.AreaName(area);
        var m = kill.Monster;
        var tags = StaticTags(player, kill.VarietyId, m.Rarity, area);
        bool possessed = false, bloodline = false, inner = false;
        try { possessed = TormentCatalog.Has(m.Mods, grip: true) || m.Effects[Stat.MonsterIsPossessed] > 0; } catch { }
        try
        {
            var catalog = Game.ItemsFor(player).Mods;
            foreach (var mod in m.Mods.Mods)
            {
                if (catalog.ByHash(mod.Hash) is not { } def) continue;
                string mid = def.Id;
                if (mid == "TormentPossessedEffectFaridun") possessed = true;
                if (mid.StartsWith("MonsterBloodlines", StringComparison.Ordinal)) bloodline = true;
                if (mid is "MonsterNemesisUniqueDrop" or "MonsterImplicitNemesisUniqueDrop") inner = true;
            }
            if (m.Effects[Stat.MonsterDropAdditionalUniqueItems] > 0) inner = true;
            if (m.Effects[Stat.MonsterCanHaveBloodline] > 0) bloodline = true;
            if (m.Effects[Stat.IsWarbandMonster] > 0) tags = tags with { Warband = true };
            if (m.Effects[Stat.IsRogueExile] > 0) tags = tags with { RogueExile = true };
            if (m.Effects[Stat.MonsterIsInvasionBoss] > 0) tags = tags with { InvasionBoss = true };
        }
        catch { }
        try { if (TormentCatalog.ByVariety(kill.VarietyId) is not null) tags = tags with { TormentedSpirit = true }; } catch { }
        tags = tags with { Possessed = possessed, Bloodline = bloodline, InnerTreasure = inner };
        var info = new MonsterInfo(kill.VarietyId, m.Variety?.Name ?? kill.VarietyId, m.Level, m.Rarity, kill.At.X, kill.At.Y) { ObjectId = m.ObjectId };
        uint key = KillKey(info);
        var pending = PendingFor(player, key);
        pending.Tags = tags;
        if (ProphecyMod.Count(active) == 0 || !_roster.NeedsKillContext) return;

        foreach (string id in active)
        {
            if (string.IsNullOrEmpty(id)) continue;
            var def = _roster.Find(id);
            if (def is null || def.Kind != ProphecyKind.Kill) continue;
            bool needsContext = def.Conditions.NeedsKillContext;
            bool handler = def.Handler is not null && def.Phase != "drops";
            if (!needsContext && !handler && def.EnterEffects.Length == 0) continue;
            if (needsContext || handler || def.EnterEffects.Length > 0)
            {
                // Only definitions whose kill matching needs the spawned monster are matched here; the static ones are
                // matched in MonsterKilled (which has run already for this kill). A handler-only / setup-only static
                // definition is skipped here so it is not handled twice.
                if (!needsContext) continue;
            }
            if (!def.Conditions.MatchesKill(player, info.VarietyId, info.Name, info.Rarity, area, areaName, tags)) continue;
            pending.Matched.Add(def.Id);
            var (count, final) = CountKill(player, def, area);
            int need = RequiredKills(def.Conditions);
            if (final) pending.Final.Add(def.Id);
            if (!final)
            {
                _mod.Log($"{def.Name}: kill {count}/{need} ({RarityName(info.Rarity)} {info.Name} in {area})");
                continue;
            }
            var parts = await ApplyKillNonDropAsync(def, player, world, info, area, areaName, m);
            string effectsText = parts.Count > 0 ? string.Join(", ", parts) : "no effects";
            string where = $"{RarityName(info.Rarity)} {info.Name} in {area}";
            if (def.HasDropEffects)
            {
                _mod.Log($"{def.Name}: kill {(need > 1 ? $"{count}/{need} " : "")}match ({where}) -> {effectsText}; drops in Drops");
                continue;
            }
            _mod.Log($"{def.Name}: kill match ({where}) -> {effectsText}; completed");
            _ = _mod.Complete(player, def.Id);
        }
    }

    // ---- area-entry extra effects (arrival) ---------------------------------------------------------------------

    /// <summary>Runs the non-spawn, non-currency area-entry effects of a definition at arrival: rogue exiles, warband
    /// packs, Beyond packs, strongboxes and world objects. Spawns and currency grants are handled by the caller.
    /// Returns the number of monsters/objects actually placed (through <paramref name="parts"/>).</summary>
    async Task RunAreaExtrasAsync(ProphecyDef def, List<ProphecyEffect> extras, Player player, IPlayerWorld world,
        string area, (int X, int Y) anchor, List<(int X, int Y)> avoid, List<string> parts)
    {
        var rng = new Random(unchecked((int)player.Seed ^ Environment.TickCount ^ def.Id.GetHashCode()));
        foreach (var effect in extras)
        {
            try
            {
                switch (effect)
                {
                    case SpawnRogueExilesEffect rogues:
                    {
                        int n = await SpawnRogueExilesAsync(player, world, rogues.Count, rogues.Mod, anchor, avoid, rng);
                        parts.Add($"spawn_rogue_exiles x{rogues.Count}{(rogues.Mod is { } md ? $" ({md})" : "")}: {n} spawned");
                        break;
                    }
                    case SpawnWarbandEffect warband:
                    {
                        var (n, packs) = await SpawnWarbandAsync(player, world, warband, anchor, avoid, rng);
                        parts.Add($"spawn_warband{(warband.Band is { } wb ? $" {wb}" : "")} tier {warband.Tier} x{warband.Count}: {n} spawned ({packs} pack(s))");
                        break;
                    }
                    case SpawnBeyondEffect beyond:
                    {
                        int n = await SpawnBeyondAsync(player, world, beyond, anchor, avoid, rng);
                        parts.Add($"spawn_beyond {beyond.Damage} x{beyond.Count}: {n} spawned");
                        break;
                    }
                    case SpawnStrongboxesEffect boxes:
                    {
                        string text = await SpawnStrongboxesAsync(player, world, boxes, rng);
                        parts.Add(text);
                        break;
                    }
                    case SpawnObjectsEffect objects:
                    {
                        // Objects (lore, tomes, chests) stand beside the player, where they can be seen and clicked.
                        var me = player.Walk.Position(player.Area?.Time ?? 0);
                        int n = await SpawnObjectsAsync(player, world, objects, me, avoid, rng);
                        parts.Add($"spawn_object {objects.Object} x{objects.Count}: {n} spawned");
                        break;
                    }
                    default:
                        break;
                }
            }
            catch (Exception ex) { _mod.Log($"{def.Name}: area effect {effect.GetType().Name} failed: {ex.GetType().Name}: {ex.Message}"); }
        }
    }

    (string Id, string Name, int MinLevel) PickExile(Player player, Random rng)
    {
        var sets = TagData.Value;
        int level = AreaLevel(player);
        var pool = sets.ExilePool.Where(e => e.MinLevel <= level).ToList();
        if (pool.Count == 0) pool = sets.ExilePool.ToList();
        return pool[rng.Next(pool.Count)];
    }

    // Spawns one rogue exile near anchor, with the requested modifier approximated with stats:
    // "nemesis" (more life and damage), "onslaught" (+20% attack/cast/move speed), "possessed" (the possessed tag),
    // "shrine" (a temporary buff-like stat boost), "any" (one of the four), null (plain).
    async Task<uint> SpawnRogueExileAsync(Player player, IPlayerWorld world, string? mod, (int X, int Y) anchor,
        List<(int X, int Y)> avoid, Random rng)
    {
        var pick = PickExile(player, rng);
        if (mod == "any") mod = new[] { "nemesis", "onslaught", "possessed", "shrine" }[rng.Next(4)];
        var effects = new Dictionary<uint, int>();
        switch (mod)
        {
            case "nemesis":
                effects[Stat.MaximumLifePlusPct] = 60;
                effects[Stat.DamagePlusPct] = 40;
                break;
            case "onslaught":
                effects[Stat.AttackSpeedPlusPct] = 20;
                effects[Stat.CastSpeedPlusPct] = 20;
                effects[Stat.BaseMovementVelocityPlusPct] = 20;
                break;
            case "possessed":
                effects[Stat.MonsterIsPossessed] = 1;
                effects[Stat.MaximumLifePlusPct] = 40;
                effects[Stat.DamagePlusPct] = 30;
                break;
            case "shrine":
                effects[Stat.AttackSpeedPlusPct] = 25;
                effects[Stat.CastSpeedPlusPct] = 25;
                effects[Stat.DamagePlusPct] = 25;
                break;
        }
        var extraMods = effects.Count > 0 ? new MonsterModSet([], [], new MonsterModEffects(effects)) : null;
        var options = new MonsterSpawnOptions(Rarity: MonsterRarity.Unique, Name: pick.Name, ExtraMods: extraMods);
        for (int attempt = 0; attempt < 8; attempt++)
        {
            if (world.FindOpenSpot(near: anchor, minRadius: 2, maxRadius: 16 + attempt * 4, avoid: avoid, minAvoidDistance: 3) is not { } at) continue;
            avoid.Add(at);
            if (await world.SpawnMonsterAsync(pick.Id, at.X, at.Y, options) is { } id && id != 0) return id;
        }
        return 0;
    }

    async Task<int> SpawnRogueExilesAsync(Player player, IPlayerWorld world, int count, string? mod, (int X, int Y) anchor,
        List<(int X, int Y)> avoid, Random rng)
    {
        int n = 0;
        var used = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < count; i++)
        {
            uint id = await SpawnRogueExileAsync(player, world, mod, anchor, avoid, rng);
            if (id != 0) n++;
        }
        return n;
    }

    // Spawns `count` warband packs. A pack of tier T has two members of every lower tier, two of tier T (three for
    // tier 1) and, for tier 4, every leader. Leaders are unique, tier-3 elites rare, the rest normal.
    async Task<(int Spawned, int Packs)> SpawnWarbandAsync(Player player, IPlayerWorld world, SpawnWarbandEffect fx,
        (int X, int Y) anchor, List<(int X, int Y)> avoid, Random rng)
    {
        var sets = TagData.Value;
        int level = AreaLevel(player);
        var bands = fx.Band is { } b && sets.WarbandTiers.ContainsKey($"{b}:1")
            ? new[] { b } : new[] { "fire", "cold", "lightning" };
        int spawned = 0, packs = 0;
        for (int p = 0; p < Math.Max(1, fx.Count); p++)
        {
            string band = bands[rng.Next(bands.Length)];
            var members = new List<(string Variety, MonsterRarity Rarity)>();
            for (int t = 1; t <= fx.Tier; t++)
            {
                if (!sets.WarbandTiers.TryGetValue($"{band}:{t}", out var list) || list.Length == 0) continue;
                int take = t == fx.Tier ? (fx.Tier >= 4 ? list.Length : Math.Min(3, list.Length)) : Math.Min(2, list.Length);
                if (fx.Tier >= 4 && t < 4) take = Math.Min(2, list.Length);
                var pool = list.OrderBy(_ => rng.Next()).Take(take).ToList();
                foreach (string variety in pool)
                {
                    var rarity = t == 4 ? MonsterRarity.Unique : t == 3 ? MonsterRarity.Rare : MonsterRarity.Normal;
                    members.Add((variety, rarity));
                }
            }
            if (members.Count == 0) continue;
            packs++;
            foreach (var (variety, rarity) in members)
            {
                var effects = new Dictionary<uint, int> { [Stat.IsWarbandMonster] = 1 };
                if (rarity == MonsterRarity.Unique) effects[Stat.IsWarbandLeader] = 1;
                var options = new MonsterSpawnOptions(Level: (byte)Math.Clamp(level, 1, 100), Rarity: rarity,
                    ExtraMods: new MonsterModSet([], [], new MonsterModEffects(effects)));
                if (world.FindOpenSpot(near: anchor, minRadius: 2, maxRadius: 18, avoid: avoid, minAvoidDistance: 3) is not { } at) break;
                avoid.Add(at);
                if (await world.SpawnMonsterAsync(variety, at.X, at.Y, options) is { } id && id != 0) spawned++;
            }
        }
        return (spawned, packs);
    }

    async Task<int> SpawnBeyondAsync(Player player, IPlayerWorld world, SpawnBeyondEffect fx, (int X, int Y) anchor,
        List<(int X, int Y)> avoid, Random rng)
    {
        var sets = TagData.Value;
        string key = fx.Damage is "fire" or "cold" or "lightning" or "chaos" or "physical" ? fx.Damage
            : new[] { "fire", "cold", "lightning", "chaos", "physical" }[rng.Next(5)];
        if (!sets.Beyond.TryGetValue(key, out var list) || list.Length == 0) return 0;
        int n = 0;
        for (int pack = 0; pack < Math.Max(1, fx.Count); pack++)
        {
            for (int i = 0; i < list.Length; i++)
            {
                var options = new MonsterSpawnOptions(Rarity: i == 0 ? MonsterRarity.Unique : MonsterRarity.Normal);
                if (world.FindOpenSpot(near: anchor, minRadius: 2, maxRadius: 22, avoid: avoid, minAvoidDistance: 3) is not { } at) break;
                avoid.Add(at);
                if (await world.SpawnMonsterAsync(list[i], at.X, at.Y, options) is { } id && id != 0) n++;
            }
        }
        return n;
    }

    static StrongboxCatalog.Contents? StrongboxKind(string? kind) => kind switch
    {
        "currency" => StrongboxCatalog.Contents.Currency,
        "quality" or "quality-currency" => StrongboxCatalog.Contents.QualityCurrency,
        "armour" or "armor" => StrongboxCatalog.Contents.Armour,
        "weapon" => StrongboxCatalog.Contents.Weapon,
        "jewellery" or "jewelry" => StrongboxCatalog.Contents.Jewellery,
        "gem" => StrongboxCatalog.Contents.Gem,
        "map" => StrongboxCatalog.Contents.Map,
        "card" or "divination" => StrongboxCatalog.Contents.Card,
        "scarab" => StrongboxCatalog.Contents.Scarab,
        "jewel" => StrongboxCatalog.Contents.Jewel,
        "flask" => StrongboxCatalog.Contents.Flask,
        "general" => StrongboxCatalog.Contents.General,
        _ => null,
    };

    async Task<string> SpawnStrongboxesAsync(Player player, IPlayerWorld world, SpawnStrongboxesEffect fx, Random rng)
    {
        int count = Math.Clamp(fx.Count, 1, 40);
        var positions = MapStrongboxes.Positions(player.Layout, player.Seed, count);
        if (positions.Count == 0) return $"spawn_strongboxes x{count}: no positions";
        int level = AreaLevel(player);
        var mods = Game.MapModsOf(player) ?? MapMods.None;
        if (fx.Corrupted)
        {
            var stats = new Dictionary<uint, int>(mods.Stats) { [Stat.MapStrongboxesAreCorrupted] = 1 };
            mods = new MapMods(stats, mods.Quality)
            {
                MapRarity = mods.MapRarity, Corrupted = mods.Corrupted, ContentFlags = mods.ContentFlags,
                ExplicitMods = mods.ExplicitMods, ExplicitModKinds = mods.ExplicitModKinds,
            };
        }
        byte? rarity = fx.Rarity switch { "normal" => 0, "magic" => 1, "rare" => 2, "unique" => 3, _ => null };
        var kind = StrongboxKind(fx.Kind);
        var requests = new List<MapStrongboxes.SpawnRequest>(positions.Count);
        foreach (var (x, y) in positions)
            requests.Add(new MapStrongboxes.SpawnRequest(x, y, kind, level, mods) { Rarity = rarity });
        int added = await MapStrongboxes.SpawnAt(player, requests, rng);
        return $"spawn_strongboxes x{count}{(fx.Corrupted ? " corrupted" : "")}{(fx.Rarity is { } r ? " " + r : "")}: {added} placed";
    }

    async Task<int> SpawnObjectsAsync(Player player, IPlayerWorld world, SpawnObjectsEffect fx, (int X, int Y) anchor,
        List<(int X, int Y)> avoid, Random rng)
    {
        int n = 0;
        for (int i = 0; i < Math.Max(1, fx.Count); i++)
        {
            (int X, int Y)? at = world.FindOpenSpot(near: anchor, minRadius: 2, maxRadius: 14 + i * 4, avoid: avoid, minAvoidDistance: 3);
            if (at is not { } spot) continue;
            avoid.Add(spot);
            try
            {
                if (await world.SpawnWorldObjectAsync(fx.Object, spot.X, spot.Y) is { } id && id != 0)
                {
                    TrackObject(player, id, fx.Name ?? fx.Object);
                    n++;
                }
            }
            catch (Exception ex) { _mod.Log($"spawn_object {fx.Object} failed: {ex.GetType().Name}: {ex.Message}"); }
        }
        return n;
    }

    // Objects this engine spawned (their ids and labels): object-use handlers know what the player interacted with.
    static readonly ConditionalWeakTable<Player, Dictionary<uint, string>> SpawnedObjects = new();

    static void TrackObject(Player player, uint id, string label)
    {
        var map = SpawnedObjects.GetOrCreateValue(player);
        lock (map) map[id] = label;
    }

    static string? TrackedObject(Player player, uint id)
    {
        if (!SpawnedObjects.TryGetValue(player, out var map)) return null;
        lock (map) return map.TryGetValue(id, out var label) ? label : null;
    }

    // Resolves a world object's object_types metadata path from its runtime id (for object-use handlers that care
    // about real world objects such as environmental lore).
    static readonly Lazy<Dictionary<uint, string>> ObjectPathsByHash = new(() =>
    {
        var map = new Dictionary<uint, string>();
        try
        {
            foreach (var row in ClientTables.TableOrEmpty("object_types"))
            {
                if (row.TextOrNull("type") is not { Length: > 0 } type) continue;
                try { map[InstanceEntities.ObjectTypeHash(type)] = type; } catch { }
            }
        }
        catch { }
        return map;
    });

    static string? ObjectPathOf(Player player, uint objectId)
    {
        try
        {
            if (player.Area is not { } area) return null;
            foreach (var obj in area.Objects.SnapshotCreates())
                if (obj.Id == objectId && ObjectPathsByHash.Value.TryGetValue(obj.TypeHash, out var path)) return path;
        }
        catch { }
        return null;
    }

    async Task<uint> SpawnNearAnchor(Player player, IPlayerWorld world, string varietyQuery, (int X, int Y) anchor,
        List<(int X, int Y)> avoid, MonsterSpawnOptions? options = null, int radius = 16)
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            if (world.FindOpenSpot(near: anchor, minRadius: 2, maxRadius: radius + attempt * 4, avoid: avoid, minAvoidDistance: 3) is not { } at) continue;
            avoid.Add(at);
            if (await world.SpawnMonsterAsync(varietyQuery, at.X, at.Y, options) is { } id && id != 0) return id;
        }
        return 0;
    }

    static TormentCatalog.Spirit? PickTormentedSpirit(Player player, Random rng)
    {
        try
        {
            var pool = TormentCatalog.Pool(AreaLevel(player), false);
            if (pool.Count == 0) pool = TormentCatalog.All;
            return pool.Count == 0 ? null : pool[rng.Next(pool.Count)];
        }
        catch { return null; }
    }

    static Dictionary<uint, int> StolenModStats(Player player, SpawnedMonster monster)
    {
        var stats = new Dictionary<uint, int>();
        try
        {
            var catalog = Game.ItemsFor(player).Mods;
            foreach (var mod in monster.Mods.Mods)
            {
                if (catalog.ByHash(mod.Hash) is not { } def) continue;
                for (int i = 0; i < def.Stats.Count && i < mod.Values.Count; i++)
                {
                    uint id = def.Stats[i].Id;
                    stats[id] = stats.GetValueOrDefault(id) + mod.Values[i];
                }
            }
        }
        catch { }
        return stats;
    }

    // ---- named handlers: kill phase ------------------------------------------------------------------------------

    async Task<string> RunKillHandler(ProphecyDef def, Player player, MonsterInfo monster, SpawnedMonster? source,
        string area, string areaName)
    {
        string handler = def.Handler ?? "";
        var world = Program.WorldOf(player);
        var rng = new Random(unchecked((int)player.Seed ^ Environment.TickCount ^ def.Id.GetHashCode()));
        var anchor = player.Walk.Position(player.Area?.Time ?? 0);
        var avoid = new List<(int X, int Y)>();
        switch (handler.ToLowerInvariant())
        {
            case "endingthetorment":
            case "forcefulexorcism":
            {
                int level = (byte)Math.Clamp(AreaLevel(player), 1, 100);
                var cell = player.Layout.Near((monster.X, monster.Y));
                int n = 0;
                try { n = await MapTorment.SpawnSpiritsAt(player, [cell], (byte)level); } catch { }
                return n > 0 ? $"tormented_spirit: {n} spirit(s) spawned at the kill" : "tormented_spirit: none could be spawned";
            }
            case "hunterslesson":
            {
                bool ok = false;
                try
                {
                    var now = Game.AreaTime(player);
                    player.StolenMods.Steal(source?.Mods ?? MonsterModSet.None, Game.ItemsFor(player).Mods, now, 60);
                    ok = true;
                }
                catch { }
                if (!ok && source is not null)
                {
                    var stats = StolenModStats(player, source);
                    if (stats.Count == 0) { stats[Stat.MaximumLifePlusPct] = 10; stats[Stat.DamagePlusPct] = 10; }
                    try { ok = await world.ApplyTimedBuffAsync(player.Id, 738, stats, 60, player.Id); } catch { }
                }
                return ok ? "Hunter's Lesson: the rare monster's mods were taken for 60 seconds" : "Hunter's Lesson: the mods could not be taken";
            }
            case "rebirth":
            {
                var options = new MonsterSpawnOptions(Level: (byte)Math.Clamp(monster.Level, 1, 100), Rarity: MonsterRarity.Rare,
                    Name: monster.Name, ExtraStats: [(Stat.MaximumLifePlusPct, 50), (Stat.DamagePlusPct, 30)]);
                uint id = await SpawnNearAnchor(player, world, monster.VarietyId, anchor, avoid, options);
                return $"revived {monster.Name} as a rare with a nemesis-like mod: {(id != 0 ? "spawned" : "could not be spawned")}";
            }
            case "risenblood":
            {
                var options = new MonsterSpawnOptions(Rarity: MonsterRarity.Unique);
                uint id = await SpawnNearAnchor(player, world, "Fated Coagulate", anchor, avoid, options);
                return $"Fated Coagulate: {(id != 0 ? "spawned" : "could not be spawned")}";
            }
        case "thescout":
        {
            var (n, packs) = await SpawnWarbandAsync(player, world, new SpawnWarbandEffect(null, 2, 1), anchor, avoid, rng);
            return $"warband group: {n} spawned ({packs} pack(s))";
        }
        case "whispererstome":
        {
            // The Whisperer's Tome drops where the target fell (or beside the player when that cell is blocked).
            // The kill stays pending until the player destroys the spawned object; HandleObjectUse completes it.
            string objectPath = ParamString(def, "tomeObject") ?? "Metadata/Chests/QuestChests/Siosa/GoldenBookStand1";
            string tomeName = ParamString(def, "tomeName") ?? "Whisperer's Tome";
            (int X, int Y) center = player.Layout.Near((monster.X, monster.Y));
            (int X, int Y) spot = world.FindOpenSpot(near: center, minRadius: 0, maxRadius: 8, avoid: avoid, minAvoidDistance: 2) ?? center;
            try
            {
                if (await world.SpawnWorldObjectAsync(objectPath, spot.X, spot.Y) is { } tomeId && tomeId != 0)
                {
                    TrackObject(player, tomeId, tomeName);
                    SetPendingTome(world, def.Id, area, tomeId);
                    _mod.Log($"{def.Name}: {tomeName} dropped at ({spot.X},{spot.Y}) object=0x{tomeId:x}; destroy it");
                    return $"{tomeName} dropped at ({spot.X},{spot.Y}); destroy it";
                }
            }
            catch (Exception ex)
            {
                _mod.Log($"{def.Name}: {tomeName} spawn failed: {ex.GetType().Name}: {ex.Message}");
            }
            return $"{tomeName} could not be spawned; completing on the kill";
        }
        default:
                _mod.Log($"{def.Name}: kill handler \"{handler}\" is not implemented; the prophecy completes without its special effect");
                return "";
        }
    }

    // ---- named handlers: drops phase -----------------------------------------------------------------------------

    string RunDropsHandler(ProphecyDef def, DropRoll roll)
    {
        string handler = def.Handler ?? "";
        switch (handler.ToLowerInvariant())
        {
            case "wealthyexile":
            {
                var player = roll.Player;
                var rolls = Game.RollsFor(player);
                roll.Changes.Add((d, r) =>
                {
                    if (d.Type.Stackable || d.Item.Rarity == ItemRarity.Unique || d.Item.Rarity == ItemRarity.Rare) return [d];
                    if (!ItemDrops.EquipmentClasses.Contains(d.Type.Class) && d.Type.Class is not ("Jewel" or "AbyssJewel")) return [d];
                    try
                    {
                        var rare = rolls.Roll(d.Item, ItemRarity.Rare, r) with { Identified = false };
                        return [d with { Item = rare }];
                    }
                    catch { return [d]; }
                });
                return "wealthy_exile: dropped equipment made rare";
            }
            case "kalandracraft":
            {
                var rng = DropRng(roll, 0x4B41);
                if (MakeRareItem(roll.Player, rng, roll.Monster.Level) is not { } rare)
                    return "kalandra: no rare item could be created";
                roll.Made.Add(rare);
                for (int i = 0; i < 3; i++) roll.Made.Add(rare with { Mirrored = true });
                return "kalandra: 1 rare item + 3 mirrored copies";
            }
            case "nemesisofgreed":
            {
                // The base game never applies Inner Treasure's stat, so the rare monster drops the two uniques the
                // prophecy promises: the Inner Treasure unique and the second one.
                var rng = DropRng(roll, 0x4E47);
                int added = 0;
                for (int i = 0; i < 2; i++)
                    if (RandomUniqueName(roll.Player, rng) is { } name) { roll.Items.Add(name); added++; }
                return $"nemesis_of_greed: {added} unique item(s) added";
            }
            case "warmongers":
            {
                string vid = roll.Monster.VarietyId;
                int band = vid.Contains("WbFire", StringComparison.Ordinal) ? 0
                    : vid.Contains("WbCold", StringComparison.Ordinal) ? 1
                    : vid.Contains("WbLightning", StringComparison.Ordinal) ? 2 : -1;
                if (band < 0 || roll.Monster.Rarity != MonsterRarity.Unique) return "";
                string[][] uniques =
                [
                    ["Redblade Banner", "Redblade Band", "Redblade Tramplers"],
                    ["Mutewind Pennant", "Mutewind Seal", "Mutewind Whispersteps"],
                    ["Brinerot Flag", "Brinerot Whalers", "Brinerot Mark"],
                ];
                string pick = uniques[band][DropRng(roll, 0x574D).Next(3)];
                roll.Items.Add(pick);
                return $"warband leader drops {pick}";
            }
            case "randomunique":
            {
                var rng = DropRng(roll, 0x554E);
                if (RandomUnique(roll.Player, rng, roll.Monster.Level) is { } item && Game.ItemsFor(roll.Player).ByHash(item.TypeHash) is { } type)
                {
                    roll.AddPlacing(drops => drops.Add(new ItemDrops.Drop(item, type)));
                    return "random_unique: a unique item added";
                }
                return "random_unique: no unique could be created";
            }
            default:
                _mod.Log($"{def.Name}: drops handler \"{handler}\" is not implemented; the prophecy completes without its special effect");
                return "";
        }
    }

    // ---- named handlers: enter/area phase ------------------------------------------------------------------------

    static string? ParamString(ProphecyDef def, string name)
    {
        if (def.Params.ValueKind != JsonValueKind.Object) return null;
        if (!def.Params.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String) return null;
        return value.GetString();
    }

    static MapMods WithStats(MapMods mods, Dictionary<uint, int> stats)
    {
        // MapAreaStats composes the 0x1d area stats from ExplicitMods/Implicit/Fragments, not from the flat Stats
        // dictionary. Put each forced delta into Fragments (unscaled) as well, otherwise MapModsOf() reads the
        // composed stats and never sees it (e.g. map_spawn_two_bosses for Deadly Twins).
        var fragments = new Dictionary<uint, int>(mods.Fragments);
        foreach (var (id, value) in stats)
        {
            int delta = value - mods.Stats.GetValueOrDefault(id);
            if (delta != 0) fragments[id] = fragments.GetValueOrDefault(id) + delta;
        }
        return new MapMods(stats, mods.Quality)
        {
            ExplicitMods = mods.ExplicitMods, ExplicitModKinds = mods.ExplicitModKinds, Implicit = mods.Implicit,
            Fragments = fragments, FragmentCount = mods.FragmentCount, ScarabCount = mods.ScarabCount,
            ScarabKinds = mods.ScarabKinds, MapRarity = mods.MapRarity, Corrupted = mods.Corrupted,
            AtlasFamilies = mods.AtlasFamilies, ContentFlags = mods.ContentFlags,
        };
    }

    async Task<string> RunEnterHandler(ProphecyDef def, Player player, string area, string areaName)
    {
        string handler = def.Handler ?? "";
        switch (handler.ToLowerInvariant())
        {
            case "tempest":
            {
                string type = ParamString(def, "type") ?? "physical";
                return $"tempest ({type}): the map contains a Tempest and +30% increased item quantity and rarity";
            }
            case "mastermission":
            {
                string master = ParamString(def, "master") ?? "master";
                if (master == "zana") return "Zana's mission: complete the map to finish this prophecy";
                return $"mission from {master}: the master is forced into this map; finish the mission to complete the prophecy";
            }
            case "vaalvesseldusk":
                VaalDuskPending.AddOrUpdate(player, area);
                return "the Vaal Vessel in this side area will hold a Sacrifice at Dusk";
            case "doublebosses":
                return "the map's boss is doubled (two bosses)";
            case "dreamtrial":
                return "a Trial of Ascendancy is forced in the map";
            case "lostmaps":
                {
                    // "You will find maps near the centre of the Chamber of Sins": put six real Tier 1 maps on the
                    // ground around the player instead of only announcing them. GroundItemAllocation and the shared
                    // 0x2bb create go through Game.SendGroundItem so every client in the instance sees them.
                    var at = player.Walk.Position(player.Area?.Time ?? 0);
                    var rng = new Random(unchecked((int)player.Seed ^ Environment.TickCount ^ def.Id.GetHashCode()));
                    int dropped = 0;
                    for (int i = 0; i < 6; i++)
                    {
                        try
                        {
                            if (Game.ModDrop(player, "Metadata/Items/Maps/MapKeyTier1", AreaLevel(player)) is not { } drop) continue;
                            var cell = player.Layout.Near((at.X + rng.Next(-7, 8), at.Y + rng.Next(-7, 8)));
                            var ground = new WorldItemObject(cell.X, cell.Y, drop.Item);
                            uint id = player.Instance.Ground.Add(ground, player);
                            await Game.SendGroundItem(player, id, ground, $"prophecy: The Lost Maps dropped Tier 1 map 0x{id:x} at ({cell.X},{cell.Y})", justDropped: true);
                            dropped++;
                        }
                        catch (Exception ex)
                        {
                            _mod.Log($"The Lost Maps: could not drop map {i + 1}: {ex.GetType().Name}: {ex.Message}");
                        }
                    }
                    return dropped > 0
                        ? $"dropped {dropped}x Tier 1 map near ({at.X},{at.Y})"
                        : "no Tier 1 maps could be dropped";
                }
            case "hiddenvaalpathways":
                return "a Vaal side area is open from this area";
            case "twiceenchanted":
                return "the Labyrinth's Divine Font will grant an extra use";
            case "thetwins":
                return "every rare monster in this area is duplicated";
            default:
                _mod.Log($"{def.Name}: enter handler \"{handler}\" is not implemented; the prophecy completes without its special effect");
                await Task.CompletedTask;
                return "";
        }
    }

    // Enter handlers whose encounter is set up on arrival but must be played out before the prophecy counts.
    static bool IsDeferredEnter(string? handler) =>
        handler is not null && handler.Equals("MasterMission", StringComparison.OrdinalIgnoreCase);

    static readonly ConditionalWeakTable<Player, string> VaalDuskPending = new();
    const string WhispererTomeKey = "whispererTome";
    static bool IsWhispererTome(ProphecyDef def) =>
        def.Handler is not null && def.Handler.Equals("WhisperersTome", StringComparison.OrdinalIgnoreCase);
    // The tome object lives in an area instance: the pending step is its def id, area id and runtime object id.
    // Reading it back confines the pending tome to the area it dropped in; a kept CharacterData key survives the
    // per-event Player/World wrappers the engine receives.
    static bool TryReadPendingTome(IPlayerWorld world, string area, out string defId, out uint objectId)
    {
        defId = ""; objectId = 0;
        string raw = world.CharacterData.Get(WhispererTomeKey) ?? "";
        string[] parts = raw.Split('|');
        if (parts.Length != 3 || !string.Equals(parts[1], area, StringComparison.Ordinal) || !uint.TryParse(parts[2], out objectId)) return false;
        defId = parts[0];
        return defId.Length > 0 && objectId != 0;
    }
    static void SetPendingTome(IPlayerWorld world, string defId, string area, uint objectId) =>
        world.CharacterData.Change(WhispererTomeKey, _ => $"{defId}|{area}|{objectId}");
    static void ClearPendingTome(IPlayerWorld world) =>
        world.CharacterData.Change(WhispererTomeKey, _ => "");

    // A Vaal side area's vessel: the Day of Sacrifice III step left a Sacrifice at Dusk waiting inside it.
    void HandleVaalVessel(Player player, List<ItemDrops.Drop> drops)
    {
        if (!VaalDuskPending.TryGetValue(player, out string? defId)) return;
        try
        {
            int level = (byte)Math.Clamp(AreaLevel(player), 1, 100);
            if (Game.ModDrop(player, "Metadata/Items/MapFragments/CurrencyVaalFragment1_4", level) is { } dusk)
            {
                drops.Add(dusk);
                VaalDuskPending.Remove(player);
                _mod.Log($"Vaal Vessel opened -> added Sacrifice at Dusk ({defId})");
            }
        }
        catch (Exception ex) { _mod.Log($"Vaal Vessel handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    // Master missions are tracked by the character's quest flags; a kill, a chest, an object or a map completion may
    // be what sets the flag, so the flags are polled around those events.
    static readonly (string Master, string Flag)[] MasterFlags =
    [
        ("alva", "AlvaMission-Complete"),
        ("einhar", "EinharMission-Complete"),
        ("jun", "BetrayalEncounterComplete"),
        ("niko", "NikoMission-Complete"),
    ];

    void CheckMasterFlags(Player player)
    {
        try
        {
            var world = Program.WorldOf(player);
            var active = ProphecyMod.Read(world);
            if (ProphecyMod.Count(active) == 0) return;
            foreach (string defId in active)
            {
                if (string.IsNullOrEmpty(defId)) continue;
                var def = _roster.Find(defId);
                if (def is null || def.Kind != ProphecyKind.Enter || def.Handler is null
                    || !def.Handler.Equals("MasterMission", StringComparison.OrdinalIgnoreCase)) continue;
                string master = ParamString(def, "master") ?? "";
                foreach (var (m, flag) in MasterFlags)
                {
                    if (!string.Equals(master, m, StringComparison.OrdinalIgnoreCase)) continue;
                    bool done = false;
                    try { done = world.HasQuestFlag(flag); } catch { }
                    if (!done) continue;
                    _mod.Log($"{def.Name}: master mission ({m}) complete -> flag {flag}; completed");
                    _ = _mod.Complete(player, def.Id);
                }
            }
        }
        catch (Exception ex) { _mod.Log($"master mission check failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    // MapCompleted: a finished map is Zana's "mission" (the base game has no Zana master mission), and a good moment to
    // look at the other masters' quest flags as well.
    public async Task OnMapCompleted(Player player)
    {
        try
        {
            var world = Program.WorldOf(player);
            var active = ProphecyMod.Read(world);
            if (ProphecyMod.Count(active) > 0)
            {
                foreach (string defId in active)
                {
                    if (string.IsNullOrEmpty(defId)) continue;
                    var def = _roster.Find(defId);
                    if (def is null || def.Kind != ProphecyKind.Enter || def.Handler is null
                        || !def.Handler.Equals("MasterMission", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!string.Equals(ParamString(def, "master"), "zana", StringComparison.OrdinalIgnoreCase)) continue;
                    _mod.Log($"{def.Name}: map completed with Zana's help; completed");
                    await _mod.Complete(player, def.Id);
                }
            }
            CheckMasterFlags(player);
        }
        catch (Exception ex) { _mod.Log($"map completed handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    // ---- event hooks: chest/strongbox, object, shrine, vendor, craft, map opening, gem, stats -----------------------

    public async void OnChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        try { await HandleChestDrops(player, kind, id, drops); }
        catch (Exception ex) { _mod.Log($"chest handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    async Task HandleChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        if (kind == "vaal_vessel")
        {
            HandleVaalVessel(player, drops);
            CheckMasterFlags(player);
            return;
        }
        bool strongbox = kind.Contains("strongbox", StringComparison.OrdinalIgnoreCase);
        if (!strongbox) return;
        var world = Program.WorldOf(player);
        var active = ProphecyMod.Read(world);
        if (ProphecyMod.Count(active) == 0) return;
        string area = player.Layout.Id, areaName = ProphecyMod.AreaName(area);
        foreach (string defId in active)
        {
            if (string.IsNullOrEmpty(defId)) continue;
        var def = _roster.Find(defId);
        if (def is null || def.Kind != ProphecyKind.Strongbox) continue;
        // Respect the definition's area conditions: The Plaguemaw IV only triggers in its three areas (not any
        // strongbox anywhere), and Day of Sacrifice II keeps excluding towns.
        if (!def.Conditions.MatchesEnter(player, area, areaName, ProphecyMod.IsSafeArea(area))) continue;
        bool corrupted = kind.Contains("corrupted", StringComparison.OrdinalIgnoreCase);
            try
            {
                string? text = await RunStrongboxHandler(def, player, kind, id, corrupted, drops, area, areaName, world);
                if (text is not { Length: > 0 }) continue;
                _mod.Log($"{def.Name}: strongbox {(corrupted ? "corrupted " : "")}open ({id}) -> {text}; completed");
                _ = _mod.Complete(player, def.Id);
            }
            catch (Exception ex) { _mod.Log($"{def.Name}: strongbox handler {def.Handler} failed: {ex.GetType().Name}: {ex.Message}"); }
        }
    }

    async Task<string?> RunStrongboxHandler(ProphecyDef def, Player player, string kind, string id, bool corrupted, List<ItemDrops.Drop> drops,
        string area, string areaName, IPlayerWorld world)
    {
        string handler = def.Handler ?? "";
        var rng = new Random(unchecked((int)player.Seed ^ Environment.TickCount ^ def.Id.GetHashCode()));
        var anchor = player.Walk.Position(player.Area?.Time ?? 0);
        var avoid = new List<(int X, int Y)>();
        switch (handler.ToLowerInvariant())
        {
            case "corruptedrare":
            {
                if (!corrupted) return null;
                int level = AreaLevel(player);
                // The roster's drop_item effect below is the single canonical source (CurrencyVaalFragment1_3);
                // adding the legacy name-resolved "Sacrifice at Noon" as well dropped a second, older fragment.
                foreach (var effect in def.Effects)
                    if (effect is DropItemEffect item && Game.ModDrop(player, item.Item, level) is { } extra) drops.Add(extra);
                return "added Sacrifice at Noon";
            }
            case "unseenperil":
            {
                // "All normal monsters spawned from strongboxes become magic": the box's own guards cannot be changed
                // from here, so the box releases a magic pack of the area's monsters beside the opener instead.
                var varieties = new List<string>();
                try
                {
                    if (player.Area is { } gameArea)
                        foreach (var m in gameArea.Monsters.Values)
                            if (!m.Dead && m.Hostile && m.Variety is { } v && !varieties.Contains(v.Id)) varieties.Add(v.Id);
                }
                catch { }
                if (varieties.Count == 0) varieties.Add("Miscreation");
                var options = new MonsterSpawnOptions(Rarity: MonsterRarity.Magic);
                int spawned = 0;
                for (int i = 0; i < 4; i++)
                {
                    string variety = varieties[i % varieties.Count];
                    if (await SpawnNearAnchor(player, world, variety, anchor, avoid, options, 10) != 0) spawned++;
                }
                return $"a magic pack of {spawned} monster(s) emerged";
            }
            case "ambushrogueexile":
            {
                uint id2 = await SpawnRogueExileAsync(player, world, null, anchor, avoid, rng);
                return id2 != 0 ? "a rogue exile emerged from the strongbox" : "the rogue exile could not be spawned";
            }
            case "plaguemawoffering":
                return $"the Plaguemaw's Offering opened in {areaName}";
            default:
                _mod.Log($"{def.Name}: strongbox handler \"{handler}\" is not implemented");
                return null;
        }
    }

    public async Task<bool> OnObjectUse(Player player, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        try { await HandleObjectUse(player, use, requestedAt); }
        catch (Exception ex) { _mod.Log($"object handler failed: {ex.GetType().Name}: {ex.Message}"); }
        return false;
    }

    async Task HandleObjectUse(Player player, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        var world = Program.WorldOf(player);
        var active = ProphecyMod.Read(world);
        if (ProphecyMod.Count(active) == 0) return;
        string area = player.Layout.Id, areaName = ProphecyMod.AreaName(area);
        // Destroying a dropped Whisperer's Tome completes the pending chain step (II-IV); the step itself stays
        // active from the target kill until this object is used.
        if (TryReadPendingTome(world, area, out string tomeDefId, out uint tomeObjectId))
        {
            if (!active.Contains(tomeDefId))
            {
                ClearPendingTome(world);
            }
            else if (use.TargetId == tomeObjectId)
            {
                var tomeDef = _roster.Find(tomeDefId);
                if (tomeDef is not null)
                {
                    try { await world.RemoveWorldObjectAsync(tomeObjectId, $"{tomeDef.Name}: Whisperer's Tome destroyed"); }
                    catch (Exception ex) { _mod.Log($"{tomeDef.Name}: could not remove Whisperer's Tome: {ex.GetType().Name}: {ex.Message}"); }
                    ClearPendingTome(world);
                    _mod.Log($"{tomeDef.Name}: Whisperer's Tome destroyed -> completed");
                    await _mod.Complete(player, tomeDef.Id);
                    return;
                }
            }
        }
        string? path = ObjectPathOf(player, use.TargetId);
        string? tracked = TrackedObject(player, use.TargetId);
        foreach (string defId in active)
        {
            if (string.IsNullOrEmpty(defId)) continue;
            var def = _roster.Find(defId);
            if (def is null || def.Kind != ProphecyKind.Object) continue;
            try
            {
                var text = await RunObjectHandler(def, player, use, path, tracked, area, areaName);
                if (text is { Length: > 0 })
                {
                    _mod.Log($"{def.Name}: object use (path={path ?? "?"}, tracked={tracked ?? "-"}) -> {text}; completed");
                    await _mod.Complete(player, def.Id);
                }
            }
            catch (Exception ex) { _mod.Log($"{def.Name}: object handler {def.Handler} failed: {ex.GetType().Name}: {ex.Message}"); }
        }
        CheckMasterFlags(player);
    }

    async Task<string?> RunObjectHandler(ProphecyDef def, Player player, InstanceTransfer.UseSkillOnObject use, string? path,
        string? tracked, string area, string areaName)
    {
        string handler = def.Handler ?? "";
        switch (handler.ToLowerInvariant())
        {
            case "environmentallore":
                if (tracked is not null || (path is not null && path.StartsWith("Metadata/NPC/Info/", StringComparison.OrdinalIgnoreCase)))
                    return await GrantScrollsAsync(def, player, 15);
                return null;
            default:
                // Object steps (lore journals, the Dark Tome, ...): reading the spawned object — or any environmental
                // lore object of the area — is the step's trigger.
                if (tracked is not null || (path is not null && path.StartsWith("Metadata/NPC/Info/", StringComparison.OrdinalIgnoreCase)))
                    return $"object read ({(path is not null ? path : "tracked " + tracked)})";
                return null;
        }
    }

    async Task<string> GrantScrollsAsync(ProphecyDef def, Player player, int count)
    {
        var world = Program.WorldOf(player);
        if (Game.ItemsFor(player).Find("Scroll of Wisdom") is not { } scroll || world.Crafting.TypeHash(scroll.Id) is not { } hash)
            return "Scroll of Wisdom is not in this data set";
        int got = await world.ReceiveCurrency(hash, count, _ => true, $"{def.Name}: Scroll of Wisdom x{count}");
        return $"grant_currency Scroll of Wisdom x{count}: {got} received";
    }

    public async Task OnShrineBuffGranted(Player player, ushort buffRow, IReadOnlyList<(uint Key, int Value)> stats, double duration)
    {
        try
        {
            var world = Program.WorldOf(player);
            var active = ProphecyMod.Read(world);
            if (ProphecyMod.Count(active) == 0) return;
            string area = player.Layout.Id, areaName = ProphecyMod.AreaName(area);
            foreach (string defId in active)
            {
                if (string.IsNullOrEmpty(defId)) continue;
                var def = _roster.Find(defId);
                if (def is null || def.Kind != ProphecyKind.Shrine) continue;
                try
                {
                    string? text = await RunShrineHandler(def, player, buffRow, stats, duration, area, areaName);
                    if (text is { Length: > 0 })
                    {
                        _mod.Log($"{def.Name}: shrine buff {buffRow} ({duration:0}s) -> {text}; completed");
                        await _mod.Complete(player, def.Id);
                    }
                }
                catch (Exception ex) { _mod.Log($"{def.Name}: shrine handler {def.Handler} failed: {ex.GetType().Name}: {ex.Message}"); }
            }
        }
        catch (Exception ex) { _mod.Log($"shrine handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    async Task<string?> RunShrineHandler(ProphecyDef def, Player player, ushort buffRow, IReadOnlyList<(uint Key, int Value)> stats,
        double duration, string area, string areaName)
    {
        _mod.Log($"{def.Name}: shrine handler \"{def.Handler}\" is not implemented");
        await Task.CompletedTask;
        return null;
    }

    public async Task OnVendorSaleCompleted(Player player, IReadOnlyList<InventoryItem> sold, IReadOnlyList<Item> rewards)
    {
        try
        {
            var world = Program.WorldOf(player);
            var active = ProphecyMod.Read(world);
            if (ProphecyMod.Count(active) == 0) return;
            string area = player.Layout.Id, areaName = ProphecyMod.AreaName(area);
            foreach (string defId in active)
            {
                if (string.IsNullOrEmpty(defId)) continue;
                var def = _roster.Find(defId);
                if (def is null || def.Kind != ProphecyKind.Vendor) continue;
                try
                {
                    string? text = await RunVendorHandler(def, player, sold, rewards, area, areaName);
                    if (text is { Length: > 0 })
                    {
                        _mod.Log($"{def.Name}: vendor sale ({sold.Count} sold) -> {text}; completed");
                        await _mod.Complete(player, def.Id);
                    }
                }
                catch (Exception ex) { _mod.Log($"{def.Name}: vendor handler {def.Handler} failed: {ex.GetType().Name}: {ex.Message}"); }
            }
        }
        catch (Exception ex) { _mod.Log($"vendor handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    async Task<string?> RunVendorHandler(ProphecyDef def, Player player, IReadOnlyList<InventoryItem> sold, IReadOnlyList<Item> rewards,
        string area, string areaName)
    {
        string handler = def.Handler ?? "";
        switch (handler.ToLowerInvariant())
        {
            case "fiveuniques":
                return await RunMysteriousGift(def, player, sold, rewards);
            case "valuablecombination":
                return await RunValuableCombination(def, player, sold, rewards, area, areaName);
            default:
                _mod.Log($"{def.Name}: vendor handler \"{handler}\" is not implemented");
                await Task.CompletedTask;
                return null;
        }
    }

    // Vendor recipe hook, the offer side of The Mysterious Gift: while five unique items are only offered, the vendor's
    // "you receive" shows the game's own Mystery Box ("Contains an unknown item."), NOT a random unique, and the
    // prophecy is NOT spent. The sale is not accepted yet; RunMysteriousGift (VendorSaleCompleted) turns the box into
    // the random unique once the player accepts. A cancelled offer therefore costs nothing and leaves the prophecy
    // active. A Valuable Combination (crafting) is handled in the crafting section with the Chaos Orb recipe.
    public void OnVendorRecipe(VendorRecipeContext context)
    {
        try { HandleVendorRecipe(context); }
        catch (Exception ex) { _mod.Log($"vendor recipe handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    void HandleVendorRecipe(VendorRecipeContext context)
    {
        var player = context.Player;
        var world = Program.WorldOf(player);
        var active = ProphecyMod.Read(world);
        if (ProphecyMod.Count(active) == 0) return;
        foreach (string defId in active)
        {
            if (string.IsNullOrEmpty(defId)) continue;
            var def = _roster.Find(defId);
            if (def is null || def.Kind != ProphecyKind.Vendor
                || !string.Equals(def.Handler, "FiveUniques", StringComparison.OrdinalIgnoreCase)) continue;
            int uniques = context.Offered.Count(i => i.Item.Rarity == ItemRarity.Unique);
            if (uniques < 5) continue;
            if (MysteryBoxItem(context.Catalog) is { } box)
            {
                context.AddReward(box, "The Mysterious Gift");
                _mod.Log($"{def.Name}: offer with {uniques} unique(s) -> Mystery Box offered (not yet accepted); the prophecy stays active");
            }
            else _mod.Log($"{def.Name}: offer with {uniques} unique(s) -> the Mystery Box item \"{MysteryBoxBaseId}\" is not in this data set");
        }
    }

    public async Task OnCurrencyUse(CurrencyUseContext context)
    {
        try
        {
            if (context.Preview) return;
            var world = Program.WorldOf(context.Player);
            var active = ProphecyMod.Read(world);
            if (ProphecyMod.Count(active) == 0) return;
            string area = context.Player.Layout.Id, areaName = ProphecyMod.AreaName(area);
            foreach (string defId in active)
            {
                if (string.IsNullOrEmpty(defId)) continue;
                var def = _roster.Find(defId);
                if (def is null || def.Kind != ProphecyKind.Craft || def.Handler is null) continue;
                try { await RunCraftUseHandler(def, context, area, areaName); }
                catch (Exception ex) { _mod.Log($"{def.Name}: craft handler {def.Handler} failed: {ex.GetType().Name}: {ex.Message}"); }
            }
        }
        catch (Exception ex) { _mod.Log($"currency use handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    async Task RunCraftUseHandler(ProphecyDef def, CurrencyUseContext context, string area, string areaName)
    {
        _mod.Log($"{def.Name}: craft handler \"{def.Handler}\" is not implemented");
        await Task.CompletedTask;
    }

    // CurrencyCrafted: runs Fated Connections and then the post-craft crafting handlers.
    public void OnCurrencyCrafted(CurrencyCraftedContext context)
    {
        OnFatedCrafted(context);
        try { HandleCrafted(context); }
        catch (Exception ex) { _mod.Log($"crafted handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    void HandleCrafted(CurrencyCraftedContext context)
    {
        if (context.Preview) return;
        var world = Program.WorldOf(context.Player);
        var active = ProphecyMod.Read(world);
        if (ProphecyMod.Count(active) == 0) return;
        string area = context.Player.Layout.Id, areaName = ProphecyMod.AreaName(area);
        foreach (string defId in active)
        {
            if (string.IsNullOrEmpty(defId)) continue;
            var def = _roster.Find(defId);
            if (def is null || def.Kind != ProphecyKind.Craft || def.Handler is null) continue;
            try
            {
                string? text = RunCraftCraftedHandler(def, context, area, areaName);
                if (text is { Length: > 0 })
                {
                    _mod.Log($"{def.Name}: craft ({def.Handler}) -> {text}; completed");
                    _ = _mod.Complete(context.Player, def.Id);
                }
            }
            catch (Exception ex) { _mod.Log($"{def.Name}: craft handler {def.Handler} failed: {ex.GetType().Name}: {ex.Message}"); }
        }
    }

    // Crafting (Golden Touch and the rest) lives in ProphecyEngine.Craft.cs.

    // MapOpening: enter handlers that must change what the map area will be (tempest, master mission, map mods) run
    // here, before the area is built.
    public void OnMapOpening(MapOpening opening)
    {
        try { HandleMapOpening(opening); }
        catch (Exception ex) { _mod.Log($"map opening handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    void HandleMapOpening(MapOpening opening)
    {
        var player = opening.Player;
        if (opening.Campaign || opening.Opening is null || opening.Player.Closed) return;
        var world = Program.WorldOf(player);
        var active = ProphecyMod.Read(world);
        if (ProphecyMod.Count(active) == 0) return;
        foreach (string defId in active)
        {
            if (string.IsNullOrEmpty(defId)) continue;
            var def = _roster.Find(defId);
            if (def is null || def.Kind != ProphecyKind.Enter || def.Handler is null) continue;
            try { RunMapOpeningHandler(def, opening); }
            catch (Exception ex) { _mod.Log($"{def.Name}: map opening handler {def.Handler} failed: {ex.GetType().Name}: {ex.Message}"); }
        }
    }

    void RunMapOpeningHandler(ProphecyDef def, MapOpening opening)
    {
        string handler = def.Handler ?? "";
        switch (handler.ToLowerInvariant())
        {
            case "tempest":
            {
                if (opening.Opening is not { } o) return;
                string type = ParamString(def, "type") ?? "physical";
                // The base tempest system selects a storm from the map's tempest-weight stats (ExplodingStormBuffs rows:
                // massive, tiny, crit, replenishing, status-immunity, corrupted-drops); it has no damage-typed tempests, so
                // the closest storm kind stands in for the prophecy's tempest and the map gets +30% IIQ/IIR.
                uint storm = type switch
                {
                    "fire" => Stat.MapTempestCritStormWeight,
                    "cold" => Stat.MapTempestTinyStormWeight,
                    "lightning" => Stat.MapTempestReplenishingStormWeight,
                    "morbid" => Stat.MapTempestCorruptedDropsWeight,
                    "corrupting" => Stat.MapTempestStatusImmunityStormWeight,
                    _ => Stat.MapTempestMassiveStormWeight,
                };
                var stats = new Dictionary<uint, int>(o.Mods.Stats)
                {
                    [storm] = o.Mods.Get(storm) + 10000,
                    [Stat.MapItemDropQuantityPlusPct] = o.Mods.Get(Stat.MapItemDropQuantityPlusPct) + 30,
                    [Stat.MapItemDropRarityPlusPct] = o.Mods.Get(Stat.MapItemDropRarityPlusPct) + 30,
                };
                opening.Opening = o with { Mods = WithStats(o.Mods, stats) };
                _mod.Log($"{def.Name}: map opening {o.Area.Id} -> tempest ({type}) forced via storm weight {storm}, +30% IIQ/IIR");
                break;
            }
            case "mastermission":
            {
                if (opening.Opening is not { } o) return;
                string master = ParamString(def, "master") ?? "";
                (uint chance, uint league) = master switch
                {
                    "alva" => (Stat.MapMasterMissionAlvaPctChance, Stat.MapIncursionLeague),
                    "einhar" => (Stat.MapMasterMissionEinharPctChance, Stat.MapBestiaryLeague),
                    "jun" => (Stat.MapMasterMissionJunPctChance, Stat.MapBetrayalLeague),
                    "niko" => (Stat.MapMasterMissionNikoPctChance, Stat.MapDelveLeague),
                    _ => (0u, 0u),
                };
                if (chance == 0) { _mod.Log($"{def.Name}: no master-mission support for \"{master}\"; map left unchanged"); return; }
                var stats = new Dictionary<uint, int>(o.Mods.Stats)
                {
                    [chance] = Math.Max(o.Mods.Get(chance), 100),
                    [league] = Math.Max(o.Mods.Get(league), 1),
                };
                opening.Opening = o with { Mods = WithStats(o.Mods, stats) };
                _mod.Log($"{def.Name}: map opening {o.Area.Id} -> {master} mission chance forced to {stats[chance]}%");
                break;
            }
            case "doublebosses":
            {
                if (opening.Opening is not { } o) return;
                var stats = new Dictionary<uint, int>(o.Mods.Stats) { [Stat.MapSpawnTwoBosses] = 1 };
                opening.Opening = o with { Mods = WithStats(o.Mods, stats) };
                _mod.Log($"{def.Name}: map opening {o.Area.Id} -> two bosses forced");
                break;
            }
            case "dreamtrial":
            {
                if (opening.Opening is not { } o) return;
                var stats = new Dictionary<uint, int>(o.Mods.Stats) { [Stat.MapForceLabyrinthTrial] = 1 };
                opening.Opening = o with { Mods = WithStats(o.Mods, stats) };
                _mod.Log($"{def.Name}: map opening {o.Area.Id} -> Trial of Ascendancy forced");
                break;
            }
            case "hiddenvaalpathways":
            {
                if (opening.Opening is not { } o) return;
                var stats = new Dictionary<uint, int>(o.Mods.Stats) { [Stat.MapForceSideArea] = 1 };
                opening.Opening = o with { Mods = WithStats(o.Mods, stats) };
                _mod.Log($"{def.Name}: map opening {o.Area.Id} -> Vaal side area forced");
                break;
            }
            default:
                _mod.Log($"{def.Name}: map opening handler \"{handler}\" is not implemented");
                break;
        }
    }

    // GroundItemPreparing: a gem dropping on the ground while a gem prophecy is active gets its quality set.
    public Item OnGroundItemPreparing(Player player, Item item)
    {
        try
        {
            if (Game.ItemsFor(player).ByHash(item.TypeHash) is not { } type || !type.Components.Contains("SkillGem")) return item;
            var world = Program.WorldOf(player);
            var active = ProphecyMod.Read(world);
            if (ProphecyMod.Count(active) == 0) return item;
            foreach (string defId in active)
            {
                if (string.IsNullOrEmpty(defId)) continue;
                var def = _roster.Find(defId);
                if (def is null || def.Kind != ProphecyKind.Gem) continue;
                int quality = 20;
                foreach (var effect in def.Effects) if (effect is GemQualityEffect q) quality = q.Quality;
                if (item.Quality >= quality) continue;
                var changed = item with { Quality = (byte)Math.Clamp(quality, 0, 100) };
                _mod.Log($"{def.Name}: gem {type.Name} drops with quality {changed.Quality}%; completed");
                _ = _mod.Complete(player, def.Id);
                return changed;
            }
        }
        catch (Exception ex) { _mod.Log($"gem handler failed: {ex.GetType().Name}: {ex.Message}"); }
        return item;
    }

    // Stats: a campaign area that got a tempest from an enter handler keeps its +30% item quantity/rarity through a
    // per-player area bonus while the player is in it.
    static readonly ConditionalWeakTable<Player, string> TempestArea = new();

    public void OnStats(StatSheet sheet)
    {
        try
        {
            var player = sheet.Player;
            if (!TempestArea.TryGetValue(player, out string? area) || !string.Equals(area, player.Layout.Id, StringComparison.Ordinal)) return;
            sheet.Add(Stat.KilledMonsterDroppedItemQuantityPlusPct, 30);
            sheet.Add(Stat.KilledMonsterDroppedItemRarityPlusPct, 30);
        }
        catch { }
    }
}
