using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Necropolis;

/// <summary>
/// Embers of the Allflame as retail: an Ember placed on a Lantern pack replaces that pack in the area with the Ember's own
/// monsters (Meatsacks, Rogue Exiles, Wildwood beasts, Breach, Legion…), and the Ember's monsters carry its listed drops
/// ("can drop Omens", "Splinters of Xoph", "Gemling Pack Leader drops an additional Quality Gem"…). An Ember that "Adds
/// Monster Packs to Area" adds its packs beside the area's own instead.
/// The Ember's monster packs come from MonsterPacks.NecropolisPack (65 of the 79 Embers); the rest are matched by their
/// MonsterPacks ids, and Anarchy's is a single Rogue Exile.
/// </summary>
public sealed partial class NecropolisMod
{
    /// <summary>The Meatsack the Embers of Meatsacks and of Flesh bring (necropolis-meatsack's only monster).</summary>
    const string MeatsackVariety = "Metadata/Monsters/LeagueNecropolis/TankyZombie";

    void HookAllflame(string id)
    {
        // "Monster has greatly increased Life" (Embers of Meatsacks and of Flesh): more life, as an encounter's
        // (MonsterModCatalog.EncounterLifeStat, the stat Abyss's Liches use). Per spawn: one string compare.
        GameEvents.MonsterSpawnStats.Add(id, (_, variety, _) =>
            _settings.MeatsackMoreLifePct > 0 && string.Equals(variety, MeatsackVariety, StringComparison.Ordinal)
                ? new Dictionary<uint, int> { [MonsterModCatalog.EncounterLifeStat] = _settings.MeatsackMoreLifePct }
                : null);

        // The Lantern's modifier on each pack: its monsters get the modifier's stats (Haunted: accuracy, damage, area,
        // block …; Devoted: item quantity, rarity, experience …), rolled per monster within the Mods row's range, as retail
        // gives the pack's monsters the modifier. The kill rewards and combat read them from the monster's effects.
        GameEvents.MonsterSpawnStats.Add(id, (player, variety, rarity) =>
        {
            if (LanternFor(player) is not { } lantern || MappedSlot(lantern, variety) is not { } hit) return null;
            var mod = hit.Slot.Mod;
            var rng = Random.Shared;
            var stats = new Dictionary<uint, int>();
            foreach (var (stat, min, max) in mod.Stats)
                stats[stat] = stats.GetValueOrDefault(stat) + (max > min ? rng.Next(min, max + 1) : min);
            // Unresolved Anguish (retail MonsterNecropolisCollectable): a Haunted pack monster may carry a corpse for
            // Arimor, decided at spawn so it shows its grey particles (TickAnguish) before it dies.
            if (!mod.Devoted && rng.NextDouble() < AnguishChance(hit, rarity)) stats[AnguishStat] = 1;
            return stats.Count > 0 ? stats : null;
        });

        // Once per load, when the monster catalog is up: which Embers' monsters this server can spawn.
        if (Game.Monsters is not null && Game.Packs is not null && Interlocked.Exchange(ref _emberReport, 1) == 0) ReportEmberPacks();
        GameEvents.AreaGenerated.Add(id, _ =>
        {
            if (Interlocked.Exchange(ref _emberReport, 1) == 0) ReportEmberPacks();
            return Task.CompletedTask;
        });

        GameEvents.InstancePacks.Add(id, (player, area) =>
        {
            if (LanternForNewInstance(player) is not { } lantern) return area;
            var scattered = area.Scattered.ToList();
            var pool = area.Pool.ToList();
            int replaced = 0, added = 0;
            int resized = 0;
            lock (lantern)
            {
                // A map pack's size implicit: "50% more/less Pack Size" for the packs the slot stands for.
                foreach (var slot in lantern.Slots)
                {
                    int packSize = PackSizeOf(slot);
                    if (packSize == 0 || slot.PackRows.Count == 0) continue;
                    double f = Math.Max(0.1, 1 + packSize / 100.0);
                    PackCatalog.Pack Resize(PackCatalog.Pack p) => p with
                    {
                        MinCount = Math.Max(1, (int)Math.Round(p.MinCount * f)),
                        MaxCount = Math.Max(1, (int)Math.Round(p.MaxCount * f)),
                    };
                    for (int i = 0; i < scattered.Count; i++)
                        if (slot.PackRows.Contains(scattered[i].Pack.Row)) { scattered[i] = (Resize(scattered[i].Pack), scattered[i].Weight); resized++; }
                    for (int i = 0; i < pool.Count; i++)
                        if (slot.PackRows.Contains(pool[i].Pack.Row)) { pool[i] = (Resize(pool[i].Pack), pool[i].Weight); resized++; }
                }
                foreach (var slot in lantern.Slots)
                {
                    if (slot.Allflame is not { } af || EmberPacks(af) is not { Count: > 0 } ember) continue;
                    bool adds = af.Description.Contains("Adds Monster Packs", StringComparison.OrdinalIgnoreCase);
                    int r1 = adds ? 0 : Replace(scattered, slot, ember);
                    int r2 = adds ? 0 : Replace(pool, slot, ember);
                    replaced += r1 + r2;
                    // A map draws only a few of its pool packs, so a pack replaced there alone may never be drawn: the
                    // Ember's packs then stand with the scattered ones too.
                    if (adds || r1 == 0)
                    {
                        int weight = Math.Max(1, slot.PackDensityWeight);
                        foreach (var p in ember) scattered.Add((p, Math.Max(1, weight / ember.Count)));
                        added += ember.Count;
                    }
                    slot.EmberPlanned = true;
                }
            }
            if (replaced + added + resized == 0) return area;
            _mod.Log($"necropolis: {player.Character.Name}'s Lantern for {area.AreaId}: {replaced} pack(s) replaced, {added} Ember pack(s) added, {resized} resized");
            return area with { Scattered = scattered, Pool = pool };
        });
    }

    static int _emberReport;

    /// <summary>Whether an Ember transforms the pack it is slotted on (else it adds its packs beside the area's).</summary>
    static bool EmberTransforms(NecropolisData.AllflamePack af) =>
        !af.Description.Contains("Adds Monster Packs", StringComparison.OrdinalIgnoreCase);

    static readonly ConcurrentDictionary<int, (string Name, string Icon)> EmberPackInfos = new();

    /// <summary>The Ember's NecropolisPacks row: the pack name and Lantern portrait the retail Lantern shows for it.</summary>
    static (string Name, string Icon) EmberPackInfo(NecropolisData.AllflamePack af) => EmberPackInfos.GetOrAdd(af.PackRow, r =>
        ClientTables.TableOrNull("NecropolisPacks")?.Row(r) is { } row
            ? (row.TextOrNull("Name") ?? "", row.TextOrNull("Icon") ?? "") : ("", ""));

    void ReportEmberPacks()
    {
        if (Game.Monsters is null || Game.Packs is null) { Interlocked.Exchange(ref _emberReport, 0); return; }
        int ok = 0;
        foreach (var af in NecropolisData.Allflames.DistinctBy(a => a.ItemId))
        {
            var packs = EmberPacks(af);
            var rows = packs.SelectMany(p => p.Entries.Select(e => e.Variety).Concat(p.BossVarieties)).Distinct().ToList();
            var bad = rows.Where(r => Game.Monsters.Find(r.ToString()) is not { Supported: true }).Select(VarietyId).ToList();
            if (packs.Count > 0 && bad.Count < rows.Count) ok++;
            if (packs.Count == 0 || bad.Count > 0)
                _mod.Log($"necropolis: ember check {af.ItemName}: {packs.Count} pack(s), {rows.Count - bad.Count}/{rows.Count} monster type(s) spawnable"
                    + (bad.Count > 0 ? $"; cannot spawn {string.Join(", ", bad.Select(b => b[(b.LastIndexOf('/') + 1)..]))}" : ""));
        }
        _mod.Log($"necropolis: ember check: {ok}/{NecropolisData.Allflames.DistinctBy(a => a.ItemId).Count()} Embers can spawn monsters");

        // Drops: each Ember's listed drops rolled once for a level 83 rare, every chance taken.
        if (Game.Monsters is not null && AnyCatalog() is { } catalog)
        {
            int dropOk = 0, dropListed = 0;
            foreach (var af in NecropolisData.Allflames.DistinctBy(a => a.ItemId))
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(af.Description, "drop|reward|converted", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) continue;
                dropListed++;
                var roll = new DropRoll(null!, new MonsterInfo("", "", 83, MonsterRarity.Rare, 0, 0));
                try { EmberDrops(catalog, af, roll, new AlwaysRandom()); }
                catch (Exception ex) { _mod.Log($"necropolis: drop check {af.ItemName}: threw {ex.GetType().Name}: {ex.Message}"); continue; }
                bool cancels = af.Description.Contains("drop no Items", StringComparison.OrdinalIgnoreCase)
                    || af.Description.Contains("do not drop items", StringComparison.OrdinalIgnoreCase);
                int n = roll.Items.Count + roll.RolledItems.Count + roll.Changes.Count + (roll.Gold > 1 ? 1 : 0)
                    + (af.Description.Contains("Sulphite", StringComparison.OrdinalIgnoreCase) ? 1 : 0);
                if (n > 0 || cancels) dropOk++;
                else _mod.Log($"necropolis: drop check {af.ItemName}: nothing rolled for \"{af.Description}\"");
            }
            _mod.Log($"necropolis: drop check: {dropOk}/{dropListed} Embers with listed drops roll them");
        }
    }

    sealed class AlwaysRandom : Random
    {
        public override double NextDouble() => 0.0;
        public override int Next(int maxValue) => 0;
        public override int Next(int minValue, int maxValue) => minValue;
    }

    static ItemCatalog? AnyCatalog() => Program.Items;

    static int Replace(List<(PackCatalog.Pack Pack, int Weight)> list, LanternSlot slot, IReadOnlyList<PackCatalog.Pack> ember)
    {
        int n = 0;
        for (int i = 0; i < list.Count; i++)
            if (slot.PackRows.Contains(list[i].Pack.Row))
                list[i] = (ember[n++ % ember.Count], list[i].Weight);
        return n;
    }

    /// <summary>The Lantern accepted for the area the player's new instance is being made for.</summary>
    AreaLanternState? LanternForNewInstance(Player player)
    {
        if (!_destLanterns.TryGetValue(CharacterKey(player), out var pl)) return null;
        lock (pl)
            // Once entered, only that instance keeps it: a later new instance of the area does not get the Embers again.
            return pl.ByArea.TryGetValue(player.Layout.Hash, out var dl) && dl.Accepted
                && (!dl.Entered || _lanterns.TryGetValue(player.Instance, out var cur) && ReferenceEquals(cur, dl.Lantern))
                ? dl.Lantern : null;
    }

    // ---- an Ember's monster packs ------------------------------------------------------------------------------------
    static readonly ConcurrentDictionary<int, IReadOnlyList<PackCatalog.Pack>> EmberPackCache = new();

    /// <summary>MonsterPacks ids for the Embers MonsterPacks.NecropolisPack does not name, by NecropolisPacks id.</summary>
    static readonly Dictionary<string, string[]> EmberPackIdPrefixes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AllFlameAzmeriVoodoo"] = ["azmeri-voodoo-cannibals-"],
        ["AllFlameAzmeriTreant"] = ["azmeri-treant-fallen-", "azmeri-treant-twigs-"],
        ["AllFlameAzmeriGruthkul"] = ["azmeri-gruthkul-monkeys-", "azmeri-gruthkul-dropbear-", "azmeri-gruthkul-devourer-", "azmeri-gruthkul-bats-"],
        // Kulemak's Ember (NecropolisPacks 17) lists the four Syndicate Embers' own MonsterPacks by these ids.
        ["AllFlameBetrayalPackFortress"] = ["AllFlameBetrayalPackFortress"],
        ["AllFlameBetrayalPackCart"] = ["AllFlameBetrayalPackCart"],
        ["AllFlameBetrayalPackAssassin"] = ["AllFlameBetrayalPackAssassin"],
        ["AllFlameBetrayalPackLaboratory"] = ["AllFlameBetrayalPackLaboratory"],
        ["AllFlameToad"] = ["AllFlameToads"],
        ["AllFlameEthereal"] = ["AllFlameEthereal"],
        ["AllFlameWildwood"] = ["AllFlameWildwood"],
        ["AllFlamePropagation"] = ["AllFlamePropagation"],
        ["AllFlameResplendence"] = ["AllFlameResplendence"],
        ["AllFlameGilded"] = ["AllFlameGolden"],
    };

    IReadOnlyList<PackCatalog.Pack> EmberPacks(NecropolisData.AllflamePack af) => EmberPackCache.GetOrAdd(af.PackRow, _ =>
    {
        var result = new List<PackCatalog.Pack>();
        var packs = Game.Packs;
        if (packs is null) return result;
        string? necroId = ClientTables.TableOrNull("NecropolisPacks") is { } np
            ? np.Row(af.PackRow)?.TextOrNull("Id") : null;
        if (ClientTables.TableOrNull("MonsterPacks") is { } mp)
        {
            foreach (var r in mp)
                if (r.IntOrNull("NecropolisPack") == af.PackRow && r.TextOrNull("Id") is { } pid && packs.Find(pid) is { Entries.Count: > 0 } p
                    && Spawnable(p))
                    result.Add(p);
            if (result.Count == 0 && necroId is not null && EmberPackIdPrefixes.TryGetValue(necroId, out var prefixes))
                foreach (var r in mp)
                    if (r.TextOrNull("Id") is { } pid && prefixes.Any(x => pid.StartsWith(x, StringComparison.OrdinalIgnoreCase))
                        && packs.Find(pid) is { Entries.Count: > 0 } p && Spawnable(p))
                        result.Add(p);
        }
        if (result.Count == 0 && string.Equals(necroId, "AllFlameRogueExilesPack", StringComparison.OrdinalIgnoreCase)
            && RogueExilePack() is { } exile)
            result.Add(exile);
        _mod.Log($"necropolis: {af.ItemName} -> {(result.Count == 0 ? "no monster pack" : string.Join(", ", result.Select(p => p.Id)))}");
        return result;
    });

    /// <summary>Whether the server can spawn any of a pack's monsters (a pack of only FallenSplit, say, would place nothing).
    /// Unknown before the monster catalog loads: then every pack counts.</summary>
    static bool Spawnable(PackCatalog.Pack p) => Game.Monsters is null
        || p.Entries.Select(e => e.Variety).Concat(p.BossVarieties).Any(v => Game.Monsters.Find(v.ToString()) is { Supported: true });

    /// <summary>Anarchy's Ember: a pack of one Rogue Exile (MonsterVarieties Exiles/Exile&lt;Class&gt;N).</summary>
    static PackCatalog.Pack? RogueExilePack()
    {
        if (ClientTables.TableOrNull("MonsterVarieties") is not { } mv) return null;
        var rows = new List<(int Variety, int Weight)>();
        foreach (var r in mv)
            if (r.TextOrNull("Id") is { } vid && System.Text.RegularExpressions.Regex.IsMatch(vid,
                    @"^Metadata/Monsters/Exiles/Exile(Ranger|Duelist|Marauder|Witch|Shadow|Templar|Scion)\d+$"))
                rows.Add((r.Index, 1));
        if (rows.Count == 0) return null;
        return new PackCatalog.Pack(-1, "necropolis-allflame-rogue-exile", 1, 1, 0, 0, [], rows, new Dictionary<int, int>())
        { RandomEntries = rows };
    }

    // ---- which Lantern pack a monster belongs to ------------------------------------------------------------------------
    static readonly ConcurrentDictionary<int, string> VarietyIds = new();

    static string VarietyId(int row) => VarietyIds.GetOrAdd(row, r =>
        ClientTables.TableOrNull("MonsterVarieties")?.Row(r)?.TextOrNull("Id") ?? "");

    /// <summary>Per Lantern: monster variety id -> its slot, and whether it is that slot's Ember monster. Built on the first
    /// kill and dropped whenever an Ember is slotted or packs are swapped, so a kill looks up one dictionary.</summary>
    static readonly ConditionalWeakTable<AreaLanternState, Dictionary<string, (LanternSlot Slot, bool Ember)>> SlotMaps = new();

    static void ForgetSlotMap(AreaLanternState lantern) => SlotMaps.Remove(lantern);

    Dictionary<string, (LanternSlot Slot, bool Ember)> SlotMap(AreaLanternState lantern) => SlotMaps.GetValue(lantern, l =>
    {
        var map = new Dictionary<string, (LanternSlot, bool)>(StringComparer.OrdinalIgnoreCase);
        List<LanternSlot> slots;
        lock (l) slots = [.. l.Slots];
        foreach (var slot in slots)
            if (slot.Allflame is { } af)
                foreach (var p in EmberPacks(af))
                    foreach (int v in p.Entries.Select(e => e.Variety).Concat(p.BossVarieties))
                        map.TryAdd(VarietyId(v), (slot, true));
        if (Game.Packs?.For(l.AreaId) is { } area)
        {
            var byRow = area.Scattered.Concat(area.Pool).Select(s => s.Pack).DistinctBy(p => p.Row).ToDictionary(p => p.Row);
            foreach (var slot in slots)
                foreach (int row in slot.PackRows)
                    if (byRow.TryGetValue(row, out var p))
                        foreach (int v in p.Entries.Select(e => e.Variety).Concat(p.BossVarieties))
                            map.TryAdd(VarietyId(v), (slot, false));
            // The area's other packs: maps take theirs from the shared pool, most of which no NecropolisPacks row names, so
            // the Lantern lists only some of them. As every retail Lantern row covered the zone's monsters, each such pack
            // joins one Haunted slot (the same one for the whole pack), so its monsters carry a Lantern modifier too.
            var haunted = slots.Where(x => !x.Mod.Devoted && x.Allflame is null).ToList();
            if (haunted.Count == 0) haunted = slots;
            int named = 0, joined = 0;
            foreach (var p in byRow.Values.OrderBy(p => p.Row))
            {
                if (slots.Any(x => x.PackRows.Contains(p.Row))) { named++; continue; }
                var slot = haunted[(int)((uint)p.Row % (uint)haunted.Count)];
                foreach (int v in p.Entries.Select(e => e.Variety).Concat(p.BossVarieties))
                    map.TryAdd(VarietyId(v), (slot, false));
                joined++;
            }
            _mod.Log($"necropolis: Lantern for {l.AreaId} covers {byRow.Count} pack(s): {named} by name, {joined} joined to Haunted slots ({map.Count} monster type(s))");
        }
        return map;
    });

    /// <summary>The Lantern slot a slain monster came from, and whether it is one of the slot's Ember monsters: the slot
    /// whose Ember or area packs list its variety, else one picked by the monster.</summary>
    (LanternSlot? Slot, bool Ember) SlotOfMonster(AreaLanternState lantern, MonsterInfo monster)
    {
        if (lantern.Slots.Count == 0) return (null, false);
        if (SlotMap(lantern).TryGetValue(monster.VarietyId, out var hit)) return hit;
        lock (lantern)
            return (lantern.Slots[Math.Abs(HashCode.Combine(monster.VarietyId, monster.ObjectId / 6)) % lantern.Slots.Count], false);
    }

    /// <summary>Spawns the pack of each slotted Ember none of whose monsters stand in the player's area.</summary>
    async Task SpawnMissingEmberPacksAsync(Player player, AreaLanternState lantern)
    {
        List<LanternSlot> slots;
        lock (lantern) slots = [.. lantern.Slots.Where(s => s.Allflame is not null)];
        if (slots.Count == 0) return;
        HashSet<string> present;
        try
        {
            present = player.Area.Monsters.Values.Concat(player.Area.DormantMonsters.Values)
                .Select(m => m.Variety?.Id ?? "").ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        catch (InvalidOperationException) { return; }   // changed while read: leave the area as it is
        foreach (var slot in slots)
        {
            var af = slot.Allflame!;
            // Built into the instance's packs: they stand all over the area, most not yet revealed to the player, so the
            // area's revealed monsters are no test of them (a test that spawned such packs a second time).
            if (slot.EmberPlanned) continue;
            if (EmberPacks(af).SelectMany(p => p.Entries.Select(e => e.Variety).Concat(p.BossVarieties)).Any(v => present.Contains(VarietyId(v))))
                continue;
            try { await SpawnEmberPackNearAsync(player, slot, af); }
            catch (Exception ex) { _mod.Log($"necropolis: {af.ItemName} pack failed to spawn: {ex}"); }
        }
    }

    /// <summary>The slot whose Ember or area packs list this variety, and whether it is the Ember's: null for a monster no
    /// Lantern pack names (a boss, a league encounter's), which no Lantern modifier touches.</summary>
    (LanternSlot Slot, bool Ember)? MappedSlot(AreaLanternState lantern, string varietyId) =>
        lantern.Slots.Count > 0 && SlotMap(lantern).TryGetValue(varietyId, out var hit) ? hit : null;

    /// <summary>The Lantern of the instance the player is in or is being made for: the one accepted for it (a door's, the Map
    /// Device's), else the area's own.</summary>
    AreaLanternState? LanternFor(Player player)
    {
        if (player.Instance is not { } instance) return null;
        if (_lanterns.TryGetValue(instance, out var lantern)) return lantern;
        if (LanternForNewInstance(player) is { } accepted)
        {
            _lanterns.AddOrUpdate(instance, accepted);
            return accepted;
        }
        return IsCombatArea(player) ? GetOrCreateLantern(player) : null;
    }

    // ---- an Ember slotted inside the area ----------------------------------------------------------------------------
    /// <summary>One of the Ember's packs, some distance from the player, with a Rare pack leader: for an Ember slotted on the
    /// Lantern of the area the player is already in, whose monsters were placed before.</summary>
    async Task SpawnEmberPackNearAsync(Player player, LanternSlot slot, NecropolisData.AllflamePack af)
    {
        var ember = EmberPacks(af);
        if (ember.Count == 0 || player.Closed) return;
        var rng = Random.Shared;
        var pack = ember[rng.Next(ember.Count)];
        byte level = (byte)Math.Clamp(Game.InstancePacks(player)?.AreaLevel ?? player.Pools.Level, 1, 100);

        var members = new List<int>();
        foreach (var (variety, count) in pack.FixedEntries)
            for (int i = 0; i < count; i++) members.Add(variety);
        if (members.Count == 0)
        {
            int n = rng.Next(Math.Max(1, pack.MinCount), Math.Max(pack.MinCount, pack.MaxCount) + 1);
            for (int i = 0; i < n; i++) members.Add(pack.PickVariety(rng));
        }
        members = [.. members.Take(12)];
        int bosses = pack.BossVarieties.Count > 0 && rng.Next(100) < Math.Max(pack.BossChance, 50) ? Math.Max(1, pack.BossCount) : 0;

        var pos = player.Walk.Position(player.Frames.Now(player));
        double angle = rng.NextDouble() * Math.Tau;
        var center = player.Layout.Near(((int)Math.Round(pos.X + Math.Cos(angle) * 45), (int)Math.Round(pos.Y + Math.Sin(angle) * 45)));
        int spawned = 0;
        async Task One(int row, MonsterRarity rarity)
        {
            if (Game.Monsters?.Find(row.ToString()) is not { Supported: true } variety) return;
            double a = rng.NextDouble() * Math.Tau, r = 4 + rng.NextDouble() * 10;
            var at = player.Layout.Near(((int)Math.Round(center.X + Math.Cos(a) * r), (int)Math.Round(center.Y + Math.Sin(a) * r)));
            if (await Game.SpawnMonster(player, variety, level, rarity, at.X, at.Y, alone: false) != 0) spawned++;
        }
        for (int i = 0; i < bosses; i++)
            await One(pack.BossVarieties[rng.Next(pack.BossVarieties.Count)], pack.UniqueBossPack ? MonsterRarity.Unique : MonsterRarity.Rare);
        for (int i = 0; i < members.Count; i++)
            await One(members[i], i == 0 && bosses == 0 ? MonsterRarity.Rare : rng.NextDouble() < 0.2 ? MonsterRarity.Magic : MonsterRarity.Normal);
        _mod.Log($"necropolis: {player.Character.Name} slotted {af.ItemName} in {slot.PackName}: {spawned} monster(s) of {pack.Id} near ({center.X}, {center.Y})");
        if (spawned > 0) await Tell(player, $"{af.ItemName}: its pack has entered the area.");
    }

    // ---- an Ember's listed drops ----------------------------------------------------------------------------------------
    static readonly ConcurrentDictionary<string, string[]> DropPools = new();

    /// <summary>Item names a predicate picks from the league's catalogue, cached by key.</summary>
    static string[] Pool(ItemCatalog catalog, string key, Func<ItemCatalog.BaseType, bool> pick) =>
        DropPools.GetOrAdd(key, _ => [.. catalog.All.Where(b => b.Name.Length > 0 && pick(b)).Select(b => b.Name).Distinct()]);

    /// <summary>The drops an Ember's description lists, rolled for one of its monsters.</summary>
    static void EmberDrops(ItemCatalog catalog, NecropolisData.AllflamePack af, DropRoll drops, Random rng)
    {
        var monster = drops.Monster;
        var items = drops.Items;
        string d = af.Description;
        bool leader = monster.Rarity >= MonsterRarity.Rare;
        void Maybe(double chance, string[] pool) { if (pool.Length > 0 && rng.NextDouble() < chance) items.Add(pool[rng.Next(pool.Length)]); }
        bool Has(string s) => d.Contains(s, StringComparison.OrdinalIgnoreCase);

        foreach (var god in new[] { "Xoph", "Tul", "Esh", "Uul-Netol", "Chayula" })
            if (Has($"Splinters of {god.Replace("-", "'")}") || Has($"Splinters of {god}"))
                Maybe(0.35, Pool(catalog, "splinter-" + god, b => b.Name == $"Splinter of {god}"));
        if (Has("Breach Splinters")) Maybe(0.35, Pool(catalog, "splinters", b => b.Name.StartsWith("Splinter of ", StringComparison.Ordinal)));
        if (Has("Karui Tattoos")) Maybe(0.10, Pool(catalog, "tattoos", b => b.Name.StartsWith("Tattoo of ", StringComparison.Ordinal)));
        if (Has("Abyssal Jewels")) Maybe(0.12, Pool(catalog, "abyss-jewels", b => b.Name.EndsWith(" Eye Jewel", StringComparison.Ordinal)));
        if (Has("Tainted Currency")) Maybe(0.12, Pool(catalog, "tainted", b => b.Name.StartsWith("Tainted ", StringComparison.Ordinal) && b.Class == "StackableCurrency"));
        if (Has("Quality Gem") && leader) Maybe(1.0, Pool(catalog, "gems", b => b.Class is "Active Skill Gem" && !b.Name.StartsWith("Vaal ", StringComparison.Ordinal)));
        if (Has("Omens")) Maybe(0.06, Pool(catalog, "omens", b => b.Name.StartsWith("Omen of ", StringComparison.Ordinal)));
        if (Has("Catalysts")) Maybe(0.12, Pool(catalog, "catalysts", b => b.Name.EndsWith(" Catalyst", StringComparison.Ordinal)));
        if (Has("Scarabs")) Maybe(0.10, Pool(catalog, "scarabs", b => b.Name.EndsWith(" Scarab", StringComparison.Ordinal) || b.Name.Contains(" Scarab of ", StringComparison.Ordinal)));
        if (Has("Rogue's Markers")) Maybe(0.30, Pool(catalog, "markers", b => b.Name == "Rogue's Marker"));
        if (Has("Contracts")) Maybe(0.08, Pool(catalog, "contracts", b => b.Name.StartsWith("Contract: ", StringComparison.Ordinal)));
        if (Has("Currency Items")) Maybe(0.30, Pool(catalog, "basic-currency", b => b.Name is "Chaos Orb" or "Orb of Alchemy" or "Orb of Fusing"
            or "Chromatic Orb" or "Jeweller's Orb" or "Orb of Scouring" or "Regal Orb" or "Vaal Orb" or "Gemcutter's Prism" or "Orb of Regret"));
        foreach (var (word, artifact) in new[] { ("Broken Circle", "Broken Circle Artifact"), ("Order of the Chalice", "Order Artifact"),
                     ("Black Scythe", "Black Scythe Artifact"), ("Knights of the Sun", "Sun Artifact") })
            if (Has(word + " Artifacts") || Has("Expedition Artifacts"))
                Maybe(Has("Expedition Artifacts") ? 0.05 : 0.20, Pool(catalog, "artifact-" + word, b => b.Name.EndsWith(artifact, StringComparison.Ordinal)));
        foreach (var faction in new[] { "Karui", "Eternal Empire", "Maraketh", "Templar", "Vaal" })
            if (Has($"Timeless {faction} Splinters")) Maybe(0.25, Pool(catalog, "timeless-" + faction, b => b.Name == $"Timeless {faction} Splinter"));

        // ---- drops that change the items themselves --------------------------------------------------------------
        var equipment = Equipment(catalog, monster.Level);
        void ExtraEquipment(double chance) { if (equipment.Count > 0 && rng.NextDouble() < chance) drops.RolledItems.Add(equipment[rng.Next(equipment.Count)]); }

        // "Pack monsters can drop <Shaper|Elder|Crusader|Redeemer|Hunter|Warlord> Influenced items"
        foreach (var (word, influence) in new[] { ("Shaper", ItemInfluence.Shaper), ("Elder", ItemInfluence.Elder), ("Crusader", ItemInfluence.Crusader),
                     ("Redeemer", ItemInfluence.Redeemer), ("Hunter", ItemInfluence.Hunter), ("Warlord", ItemInfluence.Warlord) })
            if (Has(word + " Influenced items"))
            {
                ExtraEquipment(0.15);
                drops.Changes.Add((x, _) => [IsEquipment(x.Type) && x.Item.Rarity != ItemRarity.Unique
                    ? x with { Item = x.Item with { Influences = x.Item.Influences | influence } } : x]);
            }
        // "Pack monsters can drop Fractured Items"
        if (Has("Fractured Items"))
        {
            ExtraEquipment(0.12);
            drops.Changes.Add((x, r) => [IsEquipment(x.Type) && x.Item.Rarity is ItemRarity.Magic or ItemRarity.Rare && x.Item.FracturedCount == 0
                && ItemRolls.FractureDropped(x.Item, x.Type, r) is { } f ? x with { Item = f } : x]);
        }
        // "Extra Monster drops items with +1 to number of Sockets" / "Extra Monster drops fully Linked items"
        if (Has("+1 to number of Sockets") || Has("fully Linked"))
        {
            ExtraEquipment(0.5);
            bool socket = Has("+1 to number of Sockets"), link = Has("fully Linked");
            drops.Changes.Add((x, r) => [IsEquipment(x.Type) && x.Item.Sockets.Count > 0 ? x with { Item = Resocket(catalog, x, r, socket, link) } : x]);
        }
        // "Pack Monster Equipment Drops are converted to Gold"
        if (Has("converted to Gold"))
        {
            drops.Gold *= 3;
            drops.Changes.Add((x, _) => IsEquipment(x.Type) ? [] : [x]);
        }
        // "Pack monsters cannot not drop Equipment": always one piece of equipment
        if (Has("cannot not drop Equipment")) ExtraEquipment(1.0);
        // "Pack monsters reward Sulphite on death"
        // (the Delve module's own grant, where the player's league runs Delve; elsewhere the Ember rewards no Sulphite)
        if (Has("reward Sulphite") && drops.Player is { } player && Program.LeagueFor(player).Modules.Contains("Delve"))
        {
            int amount = 15 + rng.Next(26);
            drops.OnAward(() => _ = GameServer.Modules.Delve.DelveModule.GrantBonusSulphite(player, amount, "0x02a8 Allflame Ember of Sulphite: Sulphite on death"));
        }
    }

    static bool IsEquipment(ItemCatalog.BaseType t) =>
        t.Components.Contains("Sockets") || t.Class is "Ring" or "Amulet" or "Belt";

    /// <summary>Droppable equipment bases at or below a monster's level (by the general drop table's rule), cached per catalog.</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ItemCatalog, List<ItemCatalog.BaseType>> EquipmentBases = [];
    static List<string> Equipment(ItemCatalog catalog, int level) =>
        [.. EquipmentBases.GetValue(catalog, c => [.. c.All.Where(t => IsEquipment(t) && ItemDrops.Droppable(t) && t.Name.Length > 0)])
            .Where(t => t.DropLevel <= Math.Max(1, level)).Select(t => t.Id)];

    /// <summary>+1 socket (up to the base's most: 3 for a one-wide base, 4 for a 2x2, else 6) and/or all sockets linked.</summary>
    static Item Resocket(ItemCatalog catalog, ItemDrops.Drop x, Random r, bool addSocket, bool linkAll)
    {
        var item = x.Item;
        var sockets = item.Sockets.ToList();
        int most = x.Type.Width == 1 ? 3 : x.Type.Width * x.Type.Height == 4 ? 4 : 6;
        if (addSocket && sockets.Count < most)
            sockets.Add(new ItemSocket(SocketColours.Roll(catalog.Requirements(x.Type), item.ItemLevel, item.Quality, r)));
        var links = linkAll ? (IReadOnlyList<byte>)[(byte)sockets.Count] : item.Links is { } l && sockets.Count > item.Sockets.Count ? [.. l, 1] : item.Links;
        return item with { Sockets = sockets, Links = links };
    }
}
