using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Globalization;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Prophecy;

/// <summary>
/// Runs the roster's definitions against GameEvents. Kill prophecies: a kill is matched on MonsterKilled (static
/// conditions) or on Kill (conditions that need the spawned monster: possessed / Bloodline / Inner Treasure); drop
/// effects are applied to the kill's loot in Drops, which also completes the prophecy. A multi-kill definition
/// (<c>kills</c>) counts matching kills in the current area: drop effects apply on every matching kill, other effects
/// and completion on the last one. A chain step (<c>next</c>) is replaced in its slot by the next step on completion.
/// Enter prophecies place their spawn packs during area generation (AreaPopulated) at the area's own monster spawn
/// points and complete on arrival (PlayerEntered); any active definition with <c>enterEffects</c> (kill/chain setup)
/// has those packs placed the same way and its other setup effects applied on arrival. Everything else is a named
/// handler dispatched by the engine (the handler methods live in ProphecyEngine.Extra.cs).
/// </summary>
sealed partial class ProphecyEngine
{
    readonly ProphecyMod _mod;
    readonly ProphecyRoster _roster;

    public ProphecyEngine(ProphecyMod mod, ProphecyRoster roster)
    {
        _mod = mod;
        _roster = roster;
    }

    internal ProphecyRoster Roster => _roster;
    internal ProphecyMod Mod => _mod;

    public bool NeedsMonsterKilled => _roster.NeedsMonsterKilled;
    public bool NeedsDrops => _roster.NeedsDrops;
    public bool NeedsKillContext => _roster.NeedsKillContext;
    public bool HasEnterDefs => _roster.HasEnterDefs;
    public bool HasKillDefs => _roster.HasKind(ProphecyKind.Kill);
    public bool NeedsCurrencyCrafted => _roster.FatedConnectionsId is not null || _roster.HasKind(ProphecyKind.Craft);
    public bool NeedsCurrencyUse => _roster.HasKind(ProphecyKind.Craft);
    public bool NeedsVendor => _roster.HasKind(ProphecyKind.Vendor);
    public bool NeedsStrongbox => _roster.HasKind(ProphecyKind.Strongbox);
    public bool NeedsObject => _roster.HasKind(ProphecyKind.Object);
    public bool NeedsShrine => _roster.HasKind(ProphecyKind.Shrine);
    public bool NeedsGem => _roster.HasKind(ProphecyKind.Gem);
    public bool NeedsLabyrinth => _roster.HasKind(ProphecyKind.Labyrinth);
    public bool NeedsMapOpening => _roster.Defs.Any(d => d.Kind == ProphecyKind.Enter && d.Handler is not null);

    static string RarityName(MonsterRarity rarity) => rarity.ToString().ToLowerInvariant();

    // ---- kill: tags, per-kill pending state and per-area kill counts ------------------------------------------------

    sealed class KillPending
    {
        public KillTags Tags;
        public readonly HashSet<string> Matched = new(StringComparer.Ordinal);
        public readonly HashSet<string> Final = new(StringComparer.Ordinal);
    }

    static readonly ConditionalWeakTable<Player, Dictionary<uint, KillPending>> KillPendings = new();
    static readonly ConditionalWeakTable<Player, Dictionary<string, (string Area, int Count)>> KillCounts = new();

    static uint KillKey(MonsterInfo m) => m.ObjectId != 0 ? m.ObjectId
        : (uint)((m.VarietyId.GetHashCode() * 397) ^ (m.X * 73856093) ^ (m.Y * 19349663));

    static KillPending PendingFor(Player player, uint key)
    {
        var map = KillPendings.GetOrCreateValue(player);
        lock (map)
        {
            if (map.Count > 32) map.Clear();
            if (!map.TryGetValue(key, out var pending)) map[key] = pending = new KillPending();
            return pending;
        }
    }

    static KillPending? PeekPending(Player player, uint key)
    {
        var map = KillPendings.GetOrCreateValue(player);
        lock (map) return map.TryGetValue(key, out var pending) ? pending : null;
    }

    static void DropPending(Player player, uint key)
    {
        var map = KillPendings.GetOrCreateValue(player);
        lock (map) map.Remove(key);
    }

    static int RequiredKills(ProphecyConditions conditions) => conditions.Kills > 0 ? conditions.Kills : 1;

    // Counts one matching kill for the definition in the current area; returns the new count and whether it is the
    // killing blow (the counter then resets). Area changes reset the count naturally, and arrival clears counters.
    (int Count, bool Final) CountKill(Player player, ProphecyDef def, string areaId)
    {
        int need = RequiredKills(def.Conditions);
        if (need <= 1) return (1, true);
        var map = KillCounts.GetOrCreateValue(player);
        lock (map)
        {
            if (!map.TryGetValue(def.Id, out var state) || !string.Equals(state.Area, areaId, StringComparison.Ordinal))
                state = (areaId, 0);
            int count = state.Count + 1;
            if (count >= need)
            {
                map.Remove(def.Id);
                return (count, true);
            }
            map[def.Id] = (areaId, count);
            return (count, false);
        }
    }

    /// <summary>Kill tags that can be told from the killed monster's variety/rarity/area alone (the static tables:
    /// rogue exiles, warband members, tormented spirits, invasion monsters; map bosses are unique monsters in a map).
    /// The tags that need the spawned monster (possessed, Bloodline, Inner Treasure) are filled by OnKillContext.</summary>
    KillTags StaticTags(Player player, string varietyId, MonsterRarity rarity, string areaId)
    {
        var sets = TagData.Value;
        return new KillTags(
            RogueExile: sets.RogueExiles.Contains(varietyId),
            Warband: sets.Warband.Contains(varietyId),
            TormentedSpirit: sets.TormentSpirits.Contains(varietyId),
            Possessed: false,
            Bloodline: false,
            InnerTreasure: false,
            InvasionBoss: sets.Invasion.Contains(varietyId),
            MapBoss: rarity == MonsterRarity.Unique && ProphecyRoster.IsMap(player));
    }

    // ---- kill: MonsterKilled (static conditions; non-drop effects; counter) -----------------------------------------

    public async Task OnMonsterKilled(MonsterKill kill)
    {
        try { await HandleKilled(kill); }
        catch (Exception ex) { _mod.Log($"kill handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    async Task HandleKilled(MonsterKill kill)
    {
        var player = kill.Player;
        var world = Program.WorldOf(player);
        var active = ProphecyMod.Read(world);
        string area = player.Layout.Id;
        string areaName = ProphecyMod.AreaName(area);
        var monster = kill.Monster;
        var tags = StaticTags(player, monster.VarietyId, monster.Rarity, area);
        uint key = KillKey(monster);
        var pending = PendingFor(player, key);
        pending.Tags = tags;
        if (ProphecyMod.Count(active) == 0) return;
        foreach (string id in active)
        {
            if (string.IsNullOrEmpty(id)) continue;
        var def = _roster.Find(id);
        if (def is null || def.Kind != ProphecyKind.Kill || def.Conditions.NeedsKillContext) continue;
        if (!def.Conditions.MatchesKill(player, monster.VarietyId, monster.Name, monster.Rarity, area, areaName, tags)) continue;
        // Whisperer's Tome steps (II-IV): the first matching kill drops a tome and the step completes only when the
        // player destroys it; further matching kills in the same area wait while that tome is pending.
        if (IsWhispererTome(def) && TryReadPendingTome(world, area, out string pendingTomeDef, out _) && pendingTomeDef == def.Id)
        {
            _mod.Log($"{def.Name}: kill match ({RarityName(monster.Rarity)} {monster.Name} in {area}) ignored; Whisperer's Tome is still waiting");
            continue;
        }
        pending.Matched.Add(def.Id);
            var (count, final) = CountKill(player, def, area);
            int need = RequiredKills(def.Conditions);
            if (final) pending.Final.Add(def.Id);
            if (!final)
            {
                _mod.Log($"{def.Name}: kill {count}/{need} ({RarityName(monster.Rarity)} {monster.Name} in {area})");
                continue;
            }

            var parts = await ApplyKillNonDropAsync(def, player, world, monster, area, areaName);
            string effectsText = parts.Count > 0 ? string.Join(", ", parts) : "no effects";
            string where = $"{RarityName(monster.Rarity)} {monster.Name} in {area}";
        if (def.HasDropEffects)
        {
            _mod.Log($"{def.Name}: kill {(need > 1 ? $"{count}/{need} " : "")}match ({where}) -> {effectsText}; drops in Drops");
            continue;
        }
        if (IsWhispererTome(def) && TryReadPendingTome(world, area, out string tomeDef, out _) && tomeDef == def.Id)
        {
            _mod.Log($"{def.Name}: kill match ({where}) -> {effectsText}; tome pending");
            continue;
        }
        _mod.Log($"{def.Name}: kill match ({where}) -> {effectsText}; completed");
            await _mod.Complete(player, def.Id);
        }
    }

    // Applies a kill definition's non-drop effects and its kill-phase handler; drop effects are logged only (Drops
    // applies them). Shared by the MonsterKilled path and the Kill (tag-condition) path.
    async Task<List<string>> ApplyKillNonDropAsync(ProphecyDef def, Player player, IPlayerWorld world, MonsterInfo monster,
        string area, string areaName, SpawnedMonster? source = null)
    {
        var parts = new List<string>();
        foreach (var effect in def.Effects)
        {
            switch (effect)
            {
                case DropUniqueEffect drop:
                    parts.Add($"drop_unique {drop.Name}");
                    break;
                case DropItemEffect item:
                    parts.Add($"drop_item {item.Item} x{item.Count}");
                    break;
                case RandomCurrencyEffect currency:
                    parts.Add($"random_currency x{currency.Count}");
                    break;
                case ExtraRareEffect rare:
                    parts.Add($"extra_rare x{rare.Count}");
                    break;
                case SecondUniqueEffect second:
                    parts.Add($"second_unique x{second.Count}");
                    break;
                case MirrorLootEffect mirror:
                    parts.Add($"mirror_loot x{mirror.Copies}");
                    break;
                case GrantCurrencyEffect grant:
                {
                    int got = await GrantCurrency(world, def.Name, grant);
                    parts.Add($"grant_currency {grant.Item} x{grant.Count}" + (got >= 0 ? $": {got} received" : ": unavailable"));
                    break;
                }
                case SpawnEffect spawn:
                {
                    int spawned = await SpawnNearPlayer(player, world, spawn);
                    parts.Add($"spawn {spawn.Count}x {spawn.Name} ({RarityName(spawn.Rarity)}): {spawned} spawned around the player");
                    break;
                }
                default:
                    break; // area-entry effects are not run on a kill
            }
        }
        if (def.Handler is not null && def.Phase != "drops")
        {
            try
            {
                var text = await RunKillHandler(def, player, monster, source, area, areaName);
                if (!string.IsNullOrEmpty(text)) parts.Add(text);
            }
            catch (Exception ex) { _mod.Log($"{def.Name}: handler {def.Handler} failed: {ex.GetType().Name}: {ex.Message}"); }
        }
        return parts;
    }

    // ---- kill: Drops (drop effects; drops-phase handlers; completion) ------------------------------------------------

    public void OnDrops(DropRoll roll)
    {
        try { HandleDrops(roll); }
        catch (Exception ex) { _mod.Log($"drops handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    // Drops is synchronous, so Complete's task is not awaited here; its state writes and the Tell call run before its
    // first real await (as the old OnDrops/Complete pair relied on).
    void HandleDrops(DropRoll roll)
    {
        var player = roll.Player;
        var world = Program.WorldOf(player);
        var active = ProphecyMod.Read(world);
        string area = player.Layout.Id;
        string areaName = ProphecyMod.AreaName(area);
        var monster = roll.Monster;
        uint key = KillKey(monster);
        var pending = PeekPending(player, key);
        KillTags tags = pending?.Tags ?? StaticTags(player, monster.VarietyId, monster.Rarity, area);
        if (ProphecyMod.Count(active) == 0)
        {
            DropPending(player, key);
            return;
        }
        foreach (string id in active)
        {
            if (string.IsNullOrEmpty(id)) continue;
            var def = _roster.Find(id);
            if (def is null || def.Kind != ProphecyKind.Kill || !def.HasDropEffects) continue;
            bool matched;
            bool final;
            if (pending is not null)
            {
                matched = pending.Matched.Contains(def.Id);
                final = pending.Final.Contains(def.Id);
            }
            else
            {
                matched = def.Conditions.MatchesKill(player, monster.VarietyId, monster.Name, monster.Rarity, area, areaName, tags);
                final = true;
            }
            if (!matched) continue;

            var parts = new List<string>();
            foreach (var effect in def.Effects)
            {
                switch (effect)
                {
                    case DropUniqueEffect drop:
                        roll.Items.Add(drop.Name); // DropRoll.Items: a unique's name, as /item takes it
                        parts.Add($"drop_unique {drop.Name}");
                        break;
                    case DropItemEffect item:
                        AddDroppedItem(roll, player, item);
                        parts.Add($"drop_item {item.Item} x{item.Count}");
                        break;
                    case RandomCurrencyEffect currency:
                        AddRandomCurrency(roll, player, currency.Count);
                        parts.Add($"random_currency x{currency.Count}");
                        break;
                    case ExtraRareEffect rare:
                        AddExtraRare(roll, player, rare.Count);
                        parts.Add($"extra_rare x{rare.Count}");
                        break;
                    case SecondUniqueEffect second:
                        AddSecondUnique(roll, player, second.Count);
                        parts.Add($"second_unique x{second.Count}");
                        break;
                    case MirrorLootEffect mirror:
                        AddMirrorLoot(roll, mirror.Copies);
                        parts.Add($"mirror_loot x{mirror.Copies}");
                        break;
                    default:
                        break;
                }
            }
            if (def.Handler is not null && def.Phase == "drops")
            {
                try
                {
                    var text = RunDropsHandler(def, roll);
                    if (!string.IsNullOrEmpty(text)) parts.Add(text);
                }
                catch (Exception ex) { _mod.Log($"{def.Name}: handler {def.Handler} failed: {ex.GetType().Name}: {ex.Message}"); }
            }
            string effectsText = parts.Count > 0 ? string.Join(", ", parts) : "no drop effects";
            string where = $"{RarityName(monster.Rarity)} {monster.Name} in {area}";
            if (!final)
            {
                _mod.Log($"{def.Name}: drops match ({where}) -> {effectsText}; kill continues");
                continue;
            }
            _mod.Log($"{def.Name}: drops match ({where}) -> {effectsText}; completed");
            _ = _mod.Complete(player, def.Id);
        }
        DropPending(player, key);
        CheckMasterFlags(player);
    }

    // ---- drop-effect helpers -----------------------------------------------------------------------------------------

    static Random DropRng(DropRoll roll, int salt) =>
        new(unchecked((int)(roll.Player.Seed ^ (uint)(roll.Monster.Level * 73856093) ^ (uint)(roll.Monster.X * 19349663)
            ^ (uint)(roll.Monster.Y * 83492791) ^ (uint)salt)));

    // Adds a named item to a kill's loot: a unique name or base type id/name as /item takes it. A stackable base type
    // (currency, card, fragment) with a count goes through Stacks so the count is kept.
    static void AddDroppedItem(DropRoll roll, Player player, DropItemEffect effect)
    {
        bool unique = false;
        try { unique = Game.Uniques is { } uniques && uniques.Find(effect.Item) is not null; } catch { }
        if (unique)
        {
            for (int i = 0; i < effect.Count; i++) roll.Items.Add(effect.Item);
            return;
        }
        bool stackable = false;
        try { stackable = Game.ItemsFor(player).Find(effect.Item) is { Stackable: true }; } catch { }
        if (stackable)
        {
            roll.Stacks.Add((effect.Item, effect.Count));
            return;
        }
        for (int i = 0; i < effect.Count; i++) roll.Items.Add(effect.Item);
    }

    static void AddRandomCurrency(DropRoll roll, Player player, int count)
    {
        try
        {
            var drops = Game.DropsFor(player);
            var rng = DropRng(roll, count);
            for (int i = 0; i < count; i++)
                if (drops.CurrencyDrop(roll.Monster.Level, rng) is { } cur) roll.Items.Add(cur.Type.Id);
        }
        catch (Exception ex) { _ = ex; }
    }

    // Creates one unidentified rare equipment piece at the given level (for Gilded Within, Kalandra's Craft and the
    // like): a random droppable equipment base of the level, rolled rare with the player's item rules.
    static Item? MakeRareItem(Player player, Random rng, int level)
    {
        try
        {
            var catalog = Game.ItemsFor(player);
            var rolls = Game.RollsFor(player);
            level = Math.Clamp(level, 1, 100);
            var pool = catalog.All.Where(t => t.Supported && ItemDrops.Droppable(t) && ItemDrops.EquipmentClasses.Contains(t.Class)
                && t.DropLevel <= level + 4).ToList();
            if (pool.Count == 0) return null;
            var type = pool[rng.Next(pool.Count)];
            var (sockets, links) = catalog.DefaultSockets(type, level);
            var item = ItemCatalog.Create(type, sockets, links, random: rng) with { ItemLevel = (byte)level };
            return rolls.Roll(item, ItemRarity.Rare, rng) with { Identified = false };
        }
        catch { return null; }
    }

    static void AddExtraRare(DropRoll roll, Player player, int count)
    {
        try
        {
            var rng = DropRng(roll, 0x5241);
            int level = Math.Clamp(roll.Monster.Level, 1, 100);
            for (int i = 0; i < count; i++)
                if (MakeRareItem(player, rng, level) is { } rare) roll.Made.Add(rare);
        }
        catch (Exception ex) { _ = ex; }
    }

    // "A second unique item" (and the random unique rewards): `count` random uniques added to the kill's loot through
    // DropRoll.Items, each a unique's name as /item takes it.
    static void AddSecondUnique(DropRoll roll, Player player, int count)
    {
        try
        {
            var rng = DropRng(roll, 0x554E);
            for (int i = 0; i < count; i++)
                if (RandomUniqueName(player, rng) is { } name) roll.Items.Add(name);
        }
        catch (Exception ex) { _ = ex; }
    }

    static string? RandomUniqueName(Player player, Random rng)
    {
        try
        {
            var uniques = Game.UniquesFor(player);
            var candidates = new List<string>();
            foreach (var row in ClientTables.TableOrEmpty("UniqueStashLayout"))
            {
                if (row.IntOrNull("WordsKey") is not int wordsKey) continue;
                if (ClientTables.TableOrEmpty("Words").Row(wordsKey)?.TextOrNull("Text") is not { Length: > 0 } name) continue;
                if (uniques.Find(name) is null) continue;
                candidates.Add(name);
            }
            return candidates.Count == 0 ? null : candidates[rng.Next(candidates.Count)];
        }
        catch { return null; }
    }

    static Item? RandomUnique(Player player, Random rng, int level)
    {
        try
        {
            if (RandomUniqueName(player, rng) is not { } pick) return null;
            var uniques = Game.UniquesFor(player);
            return uniques.Find(pick) is { } def ? uniques.Create(def with { ItemLevel = (byte)Math.Clamp(level, 1, 100) }, rng) : null;
        }
        catch { return null; }
    }

    // Kalandra's Craft: the rare item the kill drops is copied, the copies mirrored. Every rare drop gets `copies`
    // mirrored copies (the server's own drops are copied by type, as Anarchy's duplication does).
    static void AddMirrorLoot(DropRoll roll, int copies)
    {
        roll.Changes.Add((d, _) =>
        {
            if (d.Item.Rarity != ItemRarity.Rare || d.Item.Mirrored || d.Type.Stackable) return [d];
            var list = new List<ItemDrops.Drop>(1 + copies) { d };
            for (int i = 0; i < copies; i++) list.Add(d with { Item = d.Item with { Mirrored = true } });
            return list;
        });
    }

    // ---- enter: packs placed at the area's own monster spawn points, then tell and completion --------------------------

    sealed record PendingEnter(string DefId, string AreaId, int Spawned, int AnchorX, int AnchorY);

    // Packs the area-generation pass already placed for a player: consumed at arrival so the prophecy completes without
    // spawning the pack a second time. The same Player entity reaches AreaPopulated and PlayerEntered for one area load.
    static readonly ConditionalWeakTable<Player, List<PendingEnter>> PendingEnters = new();

    // What area-entry setup was already applied for a definition in the current area: (areaId, defId) in the set means
    // the arrival pass must not run the same non-spawn setup again. Cleared at area generation.
    const string EnterPreparedKey = "enterPrepared";
    static HashSet<string> ReadEnterPrepared(IPlayerWorld world, long epoch)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        string raw = world.CharacterData.Get(EnterPreparedKey) ?? "";
        string[] lines = raw.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0 || !long.TryParse(lines[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out long saved) || saved != epoch) return ids;
        for (int i = 1; i < lines.Length; i++) ids.Add(lines[i]);
        return ids;
    }
    static void WriteEnterPrepared(IPlayerWorld world, long epoch, HashSet<string> ids) =>
        world.CharacterData.Change(EnterPreparedKey, _ => epoch.ToString(CultureInfo.InvariantCulture) + "\n" + string.Join("\n", ids));

    const string StrongboxSetupKey = "strongboxSetups";
    static HashSet<string> ReadStrongboxSetups(IPlayerWorld world, long epoch)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        string raw = world.CharacterData.Get(StrongboxSetupKey) ?? "";
        int bar = raw.IndexOf('|');
        if (bar <= 0 || !long.TryParse(raw.AsSpan(0, bar), out long savedEpoch) || savedEpoch != epoch) return ids;
        foreach (string id in raw[(bar + 1)..].Split('|', StringSplitOptions.RemoveEmptyEntries)) ids.Add(id);
        return ids;
    }
    static void MarkStrongboxSetup(IPlayerWorld world, long epoch, HashSet<string> ids, string id)
    {
        ids.Add(id);
        string raw = epoch.ToString() + "|" + string.Join("|", ids);
        world.CharacterData.Change(StrongboxSetupKey, _ => raw);
    }

    static IEnumerable<SpawnEffect> EnterSpawns(ProphecyDef def)
    {
        foreach (var e in def.EnterEffects) if (e is SpawnEffect s) yield return s;
        if (def.Kind == ProphecyKind.Enter)
            foreach (var e in def.Effects) if (e is SpawnEffect s) yield return s;
    }

    /// <summary>Area generation (<see cref="GameEvents.AreaPopulated"/>) has just placed the new instance's normal packs:
    /// put each active enter/spawn definition's pack down at one of the points those monsters spawned on (like another
    /// pack of the world), and remember the count so arrival does not spawn it again. A kept instance does not run this;
    /// its arrival is handled by the fallback in <see cref="HandleEntered"/>.</summary>
    public async Task OnAreaPopulated(AreaPopulated area)
    {
        try { await HandleAreaPopulated(area); }
        catch (Exception ex) { _mod.Log($"area populated handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    async Task HandleAreaPopulated(AreaPopulated area)
    {
        var player = area.Player;
        if (player.Closed || player.LeavingArea) return;
        var world = Program.WorldOf(player);
        var active = ProphecyMod.Read(world);
        if (ProphecyMod.Count(active) == 0) return;
        string areaId = player.Layout.Id;
        string areaName = ProphecyMod.AreaName(areaId);
        bool safe = ProphecyMod.IsSafeArea(areaId);
        // A newly generated area instance starts with no setup applied; a kept instance does not run AreaPopulated, so
        // the saved marker survives and re-entry does not spawn the same pack/setup again.
        world.CharacterData.Change(EnterPreparedKey, _ => "");
        if (area.Taken.Count == 0) return; // no normal spawn points to stand on: the arrival fallback places the pack
        var taken = area.Taken.ToList();
        var anchors = new List<(int X, int Y)>();
        var rng = new Random(unchecked(area.Seed ^ 0x50524F50)); // "PROP"
        var pending = new List<PendingEnter>();
        foreach (string id in active)
        {
            if (string.IsNullOrEmpty(id)) continue;
            var def = _roster.Find(id);
            if (def is null) continue;
            if (def.Kind != ProphecyKind.Enter && def.EnterEffects.Length == 0) continue;
            if (!def.Conditions.MatchesEnter(player, areaId, areaName, safe)) continue;
            var spawns = EnterSpawns(def).ToList();
            if (spawns.Count == 0) continue;
            if (PickAreaAnchor(player, taken, anchors, rng) is not { } anchor)
            {
                _mod.Log($"{def.Name}: no monster spawn point deep enough in {areaId}; will place the pack on arrival");
                continue;
            }
            anchors.Add(anchor);
            var avoid = new List<(int X, int Y)>(taken);
            var parts = new List<string>();
            int total = 0;
            foreach (var spawn in spawns)
            {
                int n = await SpawnAround(world, spawn, anchor, avoid);
                total += n;
                parts.Add($"spawn {spawn.Count}x {spawn.Name} ({RarityName(spawn.Rarity)}): {n} spawned");
            }
            string effectsText = string.Join(", ", parts);
            if (total <= 0)
            {
                _mod.Log($"{def.Name}: area spawn point ({anchor.X},{anchor.Y}) in {areaId} -> {effectsText}; nothing spawned, will place the pack on arrival");
                continue;
            }
            pending.Add(new PendingEnter(def.Id, areaId, total, anchor.X, anchor.Y));
            _mod.Log($"{def.Name}: area spawn point ({anchor.X},{anchor.Y}) among {taken.Count} monster point(s) in {areaId} -> {effectsText}; {total} spawned");
        }
        if (pending.Count == 0) return;
        var list = PendingEnters.GetOrCreateValue(player);
        lock (list) list.AddRange(pending);
    }

    // A point where the area's own monsters were just placed (AreaPopulated.Taken): pick one deep in the area, clear of the
    // arrival point and the transitions the way the world keeps its packs (SpawnClearance/TransitionClearance 120; monsters
    // aggro at ~105 cells, so 110/40 leaves ordinary packs and bosses in and the arrival's doorstep out). Falls back to the
    // deepest taken points when a small area has none that far out, then to any taken point.
    static (int X, int Y)? PickAreaAnchor(Player player, List<(int X, int Y)> taken, List<(int X, int Y)> used, Random rng)
    {
        if (taken.Count == 0) return null;
        var layout = player.Layout;
        int ax = layout.SpawnX, ay = layout.SpawnY;
        var transitions = layout.AreaTransitions;
        bool Deep((int X, int Y) p, long arrivalClearance)
        {
            long dx = p.X - ax, dy = p.Y - ay;
            if (dx * dx + dy * dy < arrivalClearance * arrivalClearance) return false;
            foreach (var t in transitions)
            {
                long tx = p.X - t.Transition.GridX, ty = p.Y - t.Transition.GridY;
                if (tx * tx + ty * ty < 40L * 40) return false;
            }
            return true;
        }
        var candidates = new List<(int X, int Y)>();
        foreach (long clearance in new long[] { 110, 60, 0 })
        {
            candidates = taken.Where(p => Deep(p, clearance)).ToList();
            if (candidates.Count > 0) break;
        }
        if (candidates.Count == 0) candidates = taken;
        var fresh = candidates.Where(p => !used.Contains(p)).ToList();
        if (fresh.Count > 0) candidates = fresh;
        return candidates[rng.Next(candidates.Count)];
    }

    /// <summary>Arrival pass (PlayerEntered): completes each active enter definition and runs the area-entry setup of
    /// every active definition with <c>enterEffects</c>. When area generation already placed its packs (the common
    /// case) this only runs the remaining effects and tells the player; otherwise — a kept instance, or an area that
    /// generated no packs — the packs are placed now, still at points where the area's own monsters stand (or, in an
    /// empty area, at an open spot well away from the player), never under the player.</summary>
    public async Task OnPlayerEntered(Player player)
    {
        try { await HandleEntered(player); }
        catch (Exception ex) { _mod.Log($"enter handler failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    async Task HandleEntered(Player player)
    {
        KillCounts.Remove(player);
        var world = Program.WorldOf(player);
        var active = ProphecyMod.Read(world);
        if (ProphecyMod.Count(active) == 0) return;
        long stateEpoch = ProphecyMod.StateEpoch(world);
        var spawnedStrongboxes = ReadStrongboxSetups(world, stateEpoch);
        string area = player.Layout.Id;
        string areaName = ProphecyMod.AreaName(area);
        bool safe = ProphecyMod.IsSafeArea(area);
        List<PendingEnter>? pendingList = PendingEnters.TryGetValue(player, out var list) ? list : null;
        var prepared = ReadEnterPrepared(world, stateEpoch);
        var rng = new Random(unchecked((int)player.Seed ^ Environment.TickCount));
        var avoid = new List<(int X, int Y)>();
        (int X, int Y)? anchor = null;
        (int X, int Y) Anchor() => anchor ??= PickArrivalAnchor(player, avoid, rng) ?? FarOpenSpot(world, player)
            ?? player.Walk.Position(player.Area?.Time ?? 0);

        foreach (string id in active)
        {
            if (string.IsNullOrEmpty(id)) continue;
            var def = _roster.Find(id);
            if (def is null) continue;
            bool isEnter = def.Kind == ProphecyKind.Enter;
            if (!isEnter && def.EnterEffects.Length == 0) continue;
            if (!def.Conditions.MatchesEnter(player, area, areaName, safe)) continue;
            // Area-entry setup for a non-enter definition runs once per area instance; a kept instance's re-entry
            // does not spawn the setup again (area generation clears the set on a new instance).
            bool firstSetup = isEnter || prepared.Add(area + "|" + def.Id);
            if (!firstSetup) continue;
            if (!isEnter) WriteEnterPrepared(world, stateEpoch, prepared);

            PendingEnter? placed = null;
            if (pendingList != null)
            {
                lock (pendingList)
                {
                    int at = pendingList.FindIndex(p => p.DefId == def.Id && p.AreaId == area);
                    if (at >= 0)
                    {
                        placed = pendingList[at];
                        pendingList.RemoveAt(at);
                    }
                }
            }

        var parts = new List<string>();
        var extras = new List<ProphecyEffect>();
        var effects = new List<ProphecyEffect>();
        bool wantsStrongbox = false;
            if (isEnter) effects.AddRange(def.Effects);
            effects.InsertRange(0, def.EnterEffects);

            foreach (var effect in effects)
            {
                switch (effect)
                {
                    case SpawnEffect spawn:
                    {
                        if (placed is not null) break; // pre-placed at area generation
                        var at = Anchor();
                        int spawned = await SpawnAround(world, spawn, at, avoid);
                        parts.Add($"spawn {spawn.Count}x {spawn.Name} ({RarityName(spawn.Rarity)}): {spawned} spawned");
                        break;
                    }
                    case GrantCurrencyEffect grant:
                    {
                        int got = await GrantCurrency(world, def.Name, grant);
                        parts.Add($"grant_currency {grant.Item} x{grant.Count}" + (got >= 0 ? $": {got} received" : ": unavailable"));
                        break;
                    }
                    case DropUniqueEffect:
                    case DropItemEffect:
                    case RandomCurrencyEffect:
                    case ExtraRareEffect:
                    case SecondUniqueEffect:
    case MirrorLootEffect:
    break; // a drop needs a kill's (or chest's) loot roll
    case SpawnStrongboxesEffect boxes:
    {
        // Strongbox-kind prophecies wait for the box to be opened, so without this guard every new area while
        // the prophecy is active would spawn another free strongbox. One setup per activation; a new activation
        // (new state epoch) or a new chain step starts fresh.
        if (!isEnter && spawnedStrongboxes.Contains(def.Id))
        {
            parts.Add($"strongbox setup already spawned this activation; waiting for the box");
            break;
        }
        wantsStrongbox = true;
        extras.Add(boxes);
        break;
    }
    default:
        extras.Add(effect);
        break;
    }
    }
    if (extras.Count > 0)
        await RunAreaExtrasAsync(def, extras, player, world, area, Anchor(), avoid, parts);
    if (wantsStrongbox && !isEnter && parts.Any(p => p.StartsWith("spawn_strongboxes", StringComparison.Ordinal)
        && !p.EndsWith(": 0 placed", StringComparison.Ordinal)))
    {
        MarkStrongboxSetup(world, stateEpoch, spawnedStrongboxes, def.Id);
    }

            if (isEnter && def.Handler is not null)
            {
                // A handler's own area setup/reward runs on arrival (it may itself spawn, give, or just complete).
                try
                {
                    var text = await RunEnterHandler(def, player, area, areaName);
                    if (!string.IsNullOrEmpty(text)) parts.Add(text);
                }
                catch (Exception ex) { _mod.Log($"{def.Name}: handler {def.Handler} failed: {ex.GetType().Name}: {ex.Message}"); }
            }
            string effectsText = parts.Count > 0 ? string.Join(", ", parts) : "no effects";

            if (isEnter)
            {
                if (IsDeferredEnter(def.Handler))
                {
                    // The encounter is set up on arrival; the mission itself must be finished before the prophecy counts.
                    _mod.Log($"{def.Name}: enter match ({area}) -> {effectsText}; mission pending");
                    continue;
                }
                if (placed is { } pre)
                {
                    _mod.Log($"{def.Name}: enter match ({area}) -> {pre.Spawned} monster(s) at area spawn point ({pre.AnchorX},{pre.AnchorY})"
                        + (parts.Count > 0 ? $"; {effectsText}" : "") + "; completed");
                    await _mod.Complete(player, def.Id);
                }
                else
                {
                    _mod.Log($"{def.Name}: enter match ({area}) -> {effectsText} at ({Anchor().X},{Anchor().Y}); completed");
                    await _mod.Complete(player, def.Id);
                }
                prepared.Remove(area + "|" + def.Id);
                continue;
            }

            // A kill (or other) definition with area-entry setup: the pack is placed, the trigger comes later.
            _mod.Log($"{def.Name}: enter setup ({area}) -> {effectsText}"
                + (placed is { } p2 ? $" (pack pre-placed: {p2.Spawned} at {p2.AnchorX},{p2.AnchorY})" : ""));
        }

        if (pendingList != null)
        {
            bool empty;
            lock (pendingList)
            {
                pendingList.RemoveAll(p => p.AreaId == area);
                empty = pendingList.Count == 0;
            }
            if (empty) PendingEnters.Remove(player);
        }
    }

    // Fallback anchor: a cell where the area's live monsters stand (where the world spawned them), far from the player;
    // every monster cell goes into avoid so the pack does not land on one of them.
    static (int X, int Y)? PickArrivalAnchor(Player player, List<(int X, int Y)> avoid, Random rng)
    {
        if (player.Area is not { } area) return null;
        double now = area.Time;
        var me = player.Walk.Position(now);
        var deep = new List<(int X, int Y)>();
        var all = new List<(int X, int Y)>();
        foreach (var m in area.Monsters.Values)
        {
            if (m.Dead || !m.Hostile) continue;
            var p = m.Walk.Position(now);
            all.Add(p);
            long dx = p.X - me.X, dy = p.Y - me.Y;
            if (dx * dx + dy * dy >= 110L * 110) deep.Add(p);
        }
        if (all.Count == 0) return null;
        avoid.AddRange(all);
        var pool = deep.Count > 0 ? deep : all;
        return pool[rng.Next(pool.Count)];
    }

    // Last resort for an area with no monsters to anchor on: an open cell well away from the player (still not under feet).
    static (int X, int Y)? FarOpenSpot(IPlayerWorld world, Player player)
    {
        var me = player.Walk.Position(player.Area?.Time ?? 0);
        return world.FindOpenSpot(near: me, minRadius: 40, maxRadius: 100)
            ?? world.FindOpenSpot(near: me, minRadius: 15, maxRadius: 40);
    }

    // ---- effects -------------------------------------------------------------------------------------------------------

    /// <summary>Spawns <c>count</c> members of one pack around <paramref name="anchor"/> — a cell where the area's own
    /// monsters stand/spawned (or an open spot well away from the player) — each on the first open cell within
    /// <c>radius</c> cells of it, keeping clear of <paramref name="avoid"/> (the area's other monsters and the members
    /// already placed). Normal rarity spawns with no options; the rest with a <see cref="MonsterSpawnOptions"/>. Returns
    /// how many were actually created (id non-null and non-zero).</summary>
    static async Task<int> SpawnAround(IPlayerWorld world, SpawnEffect spawn, (int X, int Y) anchor, List<(int X, int Y)> avoid)
    {
        var options = spawn.Rarity == MonsterRarity.Normal ? null : new MonsterSpawnOptions(Rarity: spawn.Rarity);
        int spawned = 0;
        for (int i = 0; i < spawn.Count; i++)
        {
            if (world.FindOpenSpot(near: anchor, minRadius: 0, maxRadius: Math.Max(1, spawn.Radius), avoid: avoid, minAvoidDistance: 3) is not { } at) break;
            avoid.Add(at);
            if (await world.SpawnMonsterAsync(spawn.VarietyId, at.X, at.Y, options) is { } id && id != 0) spawned++;
        }
        return spawned;
    }

    /// <summary>Spawns a kill-triggered ambush around the player (<c>Hidden Reinforcements</c>: "around your character"):
    /// members 2..<c>radius</c> cells out, never on the player's own cell and never on a member already there.</summary>
    static async Task<int> SpawnNearPlayer(Player player, IPlayerWorld world, SpawnEffect spawn)
    {
        var options = spawn.Rarity == MonsterRarity.Normal ? null : new MonsterSpawnOptions(Rarity: spawn.Rarity);
        var me = player.Walk.Position(player.Area?.Time ?? 0);
        var placed = new List<(int X, int Y)>();
        int spawned = 0;
        for (int i = 0; i < spawn.Count; i++)
        {
            if (world.FindOpenSpot(near: me, minRadius: 2, maxRadius: Math.Max(2, spawn.Radius), avoid: placed, minAvoidDistance: 2) is not { } at) break;
            placed.Add(at);
            if (await world.SpawnMonsterAsync(spawn.VarietyId, at.X, at.Y, options) is { } id && id != 0) spawned++;
        }
        return spawned;
    }

    /// <summary>Grants a currency through the player's inventory (like The Corrupt's Vaal Orb). Returns how much went in,
    /// or -1 when the resolved item id has no currency hash in this data set.</summary>
    async Task<int> GrantCurrency(IPlayerWorld world, string prophecyName, GrantCurrencyEffect effect)
    {
        if (world.Crafting.TypeHash(effect.ItemId) is not { } hash)
        {
            _mod.Log($"{prophecyName}: grant_currency {effect.Item}: {effect.ItemId} is not in this data set; skipped");
            return -1;
        }
        return await world.ReceiveCurrency(hash, effect.Count, _ => true, $"{prophecyName}: {effect.Item} x{effect.Count}");
    }

    // ---- custom handler: Fated Connections (the original code, dispatched by the roster's handler name) ----------------

    /// <summary>Fated Connections: the Jeweller's Orb roll that yields six sockets links all of them. The prophecy is spent
    /// only on that roll (every other result is left exactly as the game rolled it). Abyssal sockets cannot link, so
    /// with an abyssal socket the ordinary sockets are one group and the abyssal ones stay separate.</summary>
    public void OnFatedCrafted(CurrencyCraftedContext context)
    {
        try
        {
            if (context.Preview) return; // Hinekora's Lock foresight stays pure
            if (_roster.FatedConnectionsId is not { } fatedId) return;
            var player = context.Player;
            if (Game.ItemsFor(player).ById(CurrencyEffects.JewellersOrb) is not { } jewellers
                || context.CurrencyTypeHash != jewellers.Hash) return;
            var world = Program.WorldOf(player);
            var active = ProphecyMod.Read(world);
            int slot = Array.IndexOf(active, fatedId);
            if (slot < 0) return;
            var result = context.Result;
            if (result.Sockets.Count != 6) return;
            int abyss = result.Sockets.Count(s => s.Colour == SocketColour.Abyss);
            int ordinary = result.Sockets.Count - abyss;
            var links = new List<byte>(1 + abyss);
            if (ordinary > 0) links.Add((byte)ordinary);
            for (int i = 0; i < abyss; i++) links.Add(1);
            string beforeLinks = string.Join(",", result.Links ?? []);
            context.Result = result with { Links = links };
            _mod.Log($"{fatedId}: six sockets fully linked (slot {slot + 1}, links [{beforeLinks}] -> [{string.Join(",", links)}])");
            // Complete clears the slot, writes state.json, logs the standard completion and sends the 0x17
            // completion whisper so the client shows the Prophecy Complete plaque/voice (no silent clear).
            _ = _mod.Complete(player, fatedId);
        }
        catch (Exception ex)
        {
            _mod.Log($"{_roster.FatedConnectionsId ?? "fated-connections"} failed: {ex.GetType().Name}: {ex.Message}");
        }
    }
}
