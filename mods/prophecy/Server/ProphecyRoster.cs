using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.Prophecy;

/// <summary>One prophecy as the catalog and the commands show it. Its position in <see cref="ProphecyRoster.All"/> is its
/// mark: 1-based, in roster order (append only).</summary>
public sealed record Prophecy(string Id, string Name, string MetaId, string ModId, string Flavour, string Prediction, int SealCost);

/// <summary>What a roster entry is triggered by: a kill, an area entry, or one of the special trigger families (crafting,
/// vendor, strongbox/chest, object use, shrine buff, gem drop, Labyrinth completion). <c>Custom</c> handlers subscribe
/// their own event (FatedConnections) or are dispatched by the engine's handler table.</summary>
public enum ProphecyKind { Kill, Enter, Custom, Craft, Vendor, Strongbox, Object, Shrine, Gem, Labyrinth }

/// <summary>Monster tags read off a kill for the tag conditions: a rogue exile's variety, a warband member, a tormented
/// spirit, a possessed monster, a Bloodline pack, an Inner Treasure monster, an invasion boss or a map boss.</summary>
public readonly record struct KillTags(
    bool RogueExile = false, bool Warband = false, bool TormentedSpirit = false, bool Possessed = false,
    bool Bloodline = false, bool InnerTreasure = false, bool InvasionBoss = false, bool MapBoss = false);

/// <summary>One <c>monster</c> condition entry: a <c>MonsterVarieties.Name</c> resolved to every variety id with that name,
/// or a literal id (the entry contains '/'). With no resolved ids it falls back to the monster's name or an id containing
/// the entry.</summary>
public sealed record MonsterRule(string Raw, bool Literal, HashSet<string>? Ids)
{
    public bool Matches(string varietyId, string name)
    {
        if (Literal) return varietyId.Equals(Raw, StringComparison.Ordinal) || varietyId.StartsWith(Raw, StringComparison.Ordinal);
        if (Ids is not null && Ids.Contains(varietyId)) return true;
        return name.Equals(Raw, StringComparison.OrdinalIgnoreCase) || varietyId.Contains(Raw, StringComparison.Ordinal);
    }
}

/// <summary>One <c>areas</c> condition entry: a <c>WorldAreas.Name</c> resolved to every area id with that name. When a
/// name resolved to nothing the raw value is kept and also matched against the area id and display name.</summary>
public sealed record AreaRule(string Raw, HashSet<string>? Ids)
{
    public bool Matches(string areaId, string areaName)
    {
        if (Ids is not null && Ids.Contains(areaId)) return true;
        return areaId.Equals(Raw, StringComparison.OrdinalIgnoreCase)
            || (areaName.Length > 0 && areaName.Equals(Raw, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>A definition's conditions (absent = no restriction), resolved against the client tables at load.
///
/// Kill matching is: the static fields (monster/areas/rarity/vaalSideArea/area/map/map-mod/version fields), the monster
/// tag fields against the <see cref="KillTags"/> read off the kill, and then any <see cref="AnyOf"/> group (OR) that
/// matches instead of the base fields being the only way in. <c>kills</c> is not checked here: the engine keeps the
/// per-area kill count for a definition and completes it when the count reaches the required number.
/// Area-entry matching ignores the monster/tag fields (there is no kill) and checks the area/map fields.</summary>
public sealed class ProphecyConditions
{
    public MonsterRule[]? Monsters { get; init; }
    public AreaRule[]? Areas { get; init; }
    public MonsterRarity? Rarity { get; init; }
    public bool VaalSideArea { get; init; }
    public bool ExcludeTowns { get; init; }
    // Area/map fields.
    public bool MapOnly { get; init; }
    public bool Labyrinth { get; init; }
    public int? Act { get; init; }
    public string? MapRarity { get; init; }
    public bool? MapCorrupted { get; init; }
    public string[]? MapMods { get; init; }
    public string[]? MapModsNot { get; init; }
    // Kill-tag fields.
    public bool RogueExile { get; init; }
    public bool Warband { get; init; }
    public bool TormentedSpirit { get; init; }
    public bool Possessed { get; init; }
    public bool Bloodline { get; init; }
    public bool InnerTreasure { get; init; }
    public bool InvasionBoss { get; init; }
    public bool MapBoss { get; init; }
    /// <summary>Number of matching kills a kill definition needs in one area (0/1 = one kill is enough).</summary>
    public int Kills { get; init; }
    /// <summary>Force the kill to be matched on the Kill event (e.g. a handler needs the spawned monster's mods).</summary>
    public bool KillContext { get; init; }
    /// <summary>OR groups: each group is matched on its own fields against the same event; the base fields still
    /// apply. Empty when the entry has no <c>anyOf</c>.</summary>
    public ProphecyConditions[] AnyOf { get; init; } = [];

    /// <summary>True when matching this condition needs facts only the <c>Kill</c> event carries (the spawned monster's
    /// mods/effects): possessed, Bloodline or Inner Treasure.</summary>
    public bool NeedsKillContext => KillContext || Possessed || Bloodline || InnerTreasure || AnyOf.Any(g => g.NeedsKillContext);

    public bool MatchesKill(Player player, string varietyId, string monsterName, MonsterRarity rarity, string areaId,
        string areaName, KillTags tags)
    {
        if (!MatchKillFields(player, varietyId, monsterName, rarity, areaId, areaName, tags)) return false;
        if (AnyOf.Length == 0) return true;
        foreach (var group in AnyOf)
            if (group.MatchKillFields(player, varietyId, monsterName, rarity, areaId, areaName, tags)) return true;
        return false;
    }

    bool MatchKillFields(Player player, string varietyId, string monsterName, MonsterRarity rarity, string areaId,
        string areaName, KillTags tags)
    {
        if (Rarity is { } wanted && rarity != wanted) return false;
        if (VaalSideArea && !ProphecyRoster.IsVaalArea(areaId)) return false;
        if (Monsters is { Length: > 0 } monsters && !monsters.Any(m => m.Matches(varietyId, monsterName))) return false;
        if (Areas is { Length: > 0 } areas && !areas.Any(a => a.Matches(areaId, areaName))) return false;
        if (!MatchArea(player, areaId, areaName)) return false;
        if (RogueExile && !tags.RogueExile) return false;
        if (Warband && !tags.Warband) return false;
        if (TormentedSpirit && !tags.TormentedSpirit) return false;
        if (Possessed && !tags.Possessed) return false;
        if (Bloodline && !tags.Bloodline) return false;
        if (InnerTreasure && !tags.InnerTreasure) return false;
        if (InvasionBoss && !tags.InvasionBoss) return false;
        if (MapBoss && !tags.MapBoss) return false;
        return true;
    }

    public bool MatchesEnter(Player player, string areaId, string areaName, bool safeArea)
    {
        if (!MatchEnterFields(player, areaId, areaName, safeArea)) return false;
        if (AnyOf.Length == 0) return true;
        foreach (var group in AnyOf)
            if (group.MatchEnterFields(player, areaId, areaName, safeArea)) return true;
        return false;
    }

    bool MatchEnterFields(Player player, string areaId, string areaName, bool safeArea)
    {
        if (ExcludeTowns && safeArea) return false;
        if (VaalSideArea && !ProphecyRoster.IsVaalArea(areaId)) return false;
        if (Areas is { Length: > 0 } areas && !areas.Any(a => a.Matches(areaId, areaName))) return false;
        return MatchArea(player, areaId, areaName);
    }

    bool MatchArea(Player player, string areaId, string areaName)
    {
        if (ExcludeTowns && ProphecyMod.IsSafeArea(areaId)) return false;
        if (MapOnly && !ProphecyRoster.IsMap(player)) return false;
        if (Labyrinth && !ProphecyRoster.IsLabyrinth(areaId)) return false;
        if (Act is { } act && !ProphecyRoster.ActMatches(areaId, act)) return false;
        bool needsMap = MapRarity is not null || MapCorrupted is not null
            || MapMods is { Length: > 0 } || MapModsNot is { Length: > 0 };
        if (!needsMap) return true;
        var mods = Game.MapModsOf(player);
        // Map rarity/corruption live on the map run's own mods (MapModsOf replaces them with the composed area stats).
        var runMods = Game.MapRunOf(player)?.Mods;
        if (MapRarity is { } mapRarity)
        {
            if ((runMods ?? mods) is not { } mr || !string.Equals(mr.MapRarity.ToString(), mapRarity, StringComparison.OrdinalIgnoreCase)) return false;
        }
        if (MapCorrupted is { } corrupted)
        {
            if ((runMods ?? mods) is not { } mc || mc.Corrupted != corrupted) return false;
        }
        if (MapMods is { Length: > 0 } want)
        {
            if (mods is null) return false;
            foreach (string key in want) if (!ProphecyRoster.MapModPresent(mods, key)) return false;
        }
        // A "not" condition only excludes when the area's map mods are known: entering a map area without a map run
        // (a dev teleport) has no rolled map mods, so none of the forbidden mods are present.
        if (MapModsNot is { Length: > 0 } forbid && mods is not null)
            foreach (string key in forbid) if (ProphecyRoster.MapModPresent(mods, key)) return false;
        return true;
    }
}

// Effects. Drop-phase effects are applied to a kill's (or chest's) loot before it is placed; the rest act on the
// player/area. Everything that does not fit a generic effect is a named handler (+ params) dispatched by the engine.
public abstract record ProphecyEffect;
public sealed record DropUniqueEffect(string Name) : ProphecyEffect;
public sealed record DropItemEffect(string Item, int Count) : ProphecyEffect;
public sealed record GrantCurrencyEffect(string Item, string ItemId, int Count) : ProphecyEffect;
public sealed record SpawnEffect(string Monster, string Name, string VarietyId, int Count, MonsterRarity Rarity, int Radius) : ProphecyEffect;
public sealed record RandomCurrencyEffect(int Count) : ProphecyEffect;
public sealed record ExtraRareEffect(int Count) : ProphecyEffect;
public sealed record SecondUniqueEffect(int Count) : ProphecyEffect;
public sealed record MirrorLootEffect(int Copies) : ProphecyEffect;
public sealed record GemQualityEffect(int Quality) : ProphecyEffect;
public sealed record SpawnRogueExilesEffect(int Count, string? Mod) : ProphecyEffect;
public sealed record SpawnWarbandEffect(string? Band, int Tier, int Count) : ProphecyEffect;
public sealed record SpawnBeyondEffect(string Damage, int Count) : ProphecyEffect;
public sealed record SpawnStrongboxesEffect(int Count, string? Kind, bool Corrupted, string? Rarity) : ProphecyEffect;
public sealed record SpawnObjectsEffect(string Object, int Count, string? Name) : ProphecyEffect;

/// <summary>A roster entry compiled: the catalog record (mark = its 1-based position) and what it does.</summary>
public sealed class ProphecyDef
{
    public required int Mark { get; init; }
    public required Prophecy Prophecy { get; init; }
    public required ProphecyKind Kind { get; init; }
    /// <summary>The custom handler's name ("FatedConnections", "Strongboxes", ...); null for a plain definition.</summary>
    public string? Handler { get; init; }
    /// <summary>Free-form handler parameters, the entry's <c>params</c> object; <c>Undefined</c> when absent.</summary>
    public JsonElement Params { get; init; }
    /// <summary>For a <c>kill</c> definition with a handler: "drops" runs the handler in the drops phase (it may add
    /// or change the kill's loot), anything else in the kill phase. Ignored for the other kinds.</summary>
    public string? Phase { get; init; }
    public required ProphecyConditions Conditions { get; init; }
    public required ProphecyEffect[] Effects { get; init; }
    /// <summary>Area-entry setup effects (spawns, strongboxes, objects...), run for any active definition when it
    /// enters an area its conditions accept, before the main trigger. Used by kill/chain prophecies whose monsters or
    /// objects must exist in the area first.</summary>
    public ProphecyEffect[] EnterEffects { get; init; } = [];
    /// <summary>Chain membership: a chain id (e.g. "anarchys-end"), the 1-based step and the next step's roster id
    /// (null on the last implemented step). On completion a chain step replaces itself in the same slot with
    /// <see cref="Next"/> instead of clearing the slot.</summary>
    public string? Chain { get; init; }
    public int Step { get; init; }
    public string? Next { get; init; }

    public string Id => Prophecy.Id;
    public string Name => Prophecy.Name;
    public bool HasDropEffects => Effects.Any(IsDropEffect) || (Handler is not null && Phase == "drops");
    public bool HasNonDropEffects => Effects.Any(e => !IsDropEffect(e)) || (Handler is not null && Phase != "drops");
    public bool IsDropEffect(ProphecyEffect e) => e is DropUniqueEffect or DropItemEffect or RandomCurrencyEffect
        or ExtraRareEffect or SecondUniqueEffect or MirrorLootEffect;
    public string ParamsText => Params.ValueKind == JsonValueKind.Undefined ? "" : Params.GetRawText();
}

/// <summary>The loaded roster: <see cref="All"/> in roster order (mark = index + 1) and the compiled definitions.</summary>
public sealed class ProphecyRoster
{
    readonly Dictionary<string, ProphecyDef> _byId;

    public Prophecy[] All { get; }
    public ProphecyDef[] Defs { get; }
    /// <summary>The active slot id of the custom definition handled by <c>FatedConnections</c>, or null when the
    /// roster has none.</summary>
    public string? FatedConnectionsId { get; }

    public ProphecyRoster(Prophecy[] all, ProphecyDef[] defs)
    {
        All = all;
        Defs = defs;
        _byId = new Dictionary<string, ProphecyDef>(StringComparer.Ordinal);
        foreach (var def in defs) _byId.TryAdd(def.Id, def);
        FatedConnectionsId = defs.FirstOrDefault(d => d.Kind == ProphecyKind.Custom
            && string.Equals(d.Handler, "FatedConnections", StringComparison.OrdinalIgnoreCase))?.Id;
    }

    public ProphecyDef? Find(string id) => _byId.GetValueOrDefault(id);

    // Vaal side areas are the WorldAreas rows with IsVaalArea = 1; their ids all read "<act>_SideArea<n>_<m>" (the rule
    // the old hardcoded The Corrupt handler used).
    public static bool IsVaalArea(string areaId) => areaId.Contains("_SideArea", StringComparison.OrdinalIgnoreCase);

    // The Lord's Labyrinth's areas are the "<n>_Labyrinth_..." / "Labyrinth_..." WorldAreas rows.
    public static bool IsLabyrinth(string areaId) => areaId.Contains("Labyrinth", StringComparison.OrdinalIgnoreCase);

    /// <summary>MonsterKilled runs when a kill definition without tag conditions has a non-drop effect or completes
    /// without drops. Tag-condition definitions are handled on the later Kill event (which carries the spawned
    /// monster) and drop-only definitions on Drops.</summary>
    public bool NeedsMonsterKilled => Defs.Any(d => d.Kind == ProphecyKind.Kill && !d.Conditions.NeedsKillContext
        && (!d.HasDropEffects || d.HasNonDropEffects));
    /// <summary>Drops runs when a kill definition has drop effects (or a drops-phase handler).</summary>
    public bool NeedsDrops => Defs.Any(d => d.Kind == ProphecyKind.Kill && d.HasDropEffects);
    /// <summary>Kill runs when a kill definition needs the spawned monster (tag conditions), has area-entry setup
    /// effects, or has a handler.</summary>
    public bool NeedsKillContext => Defs.Any(d => d.Kind == ProphecyKind.Kill && (d.Conditions.NeedsKillContext
        || d.EnterEffects.Length > 0 || d.Handler is not null));
    public bool HasEnterDefs => Defs.Any(d => d.Kind == ProphecyKind.Enter || d.EnterEffects.Length > 0);
    public bool HasKind(ProphecyKind kind) => Defs.Any(d => d.Kind == kind);
    public bool HasHandler(string name) => Defs.Any(d => string.Equals(d.Handler, name, StringComparison.OrdinalIgnoreCase));
    public bool HasAnyHandler => Defs.Any(d => !string.IsNullOrEmpty(d.Handler));

    // ---- map helpers (conditions/effects) -------------------------------------------------------------------------

    /// <summary>A map instance: a map run (MapDevice.Run) or any area whose id is one of the map areas ("Map...").</summary>
    public static bool IsMap(Player player) => Game.MapRunOf(player) is not null
        || player.Layout.Id.StartsWith("Map", StringComparison.OrdinalIgnoreCase);

    public static bool ActMatches(string areaId, int act) => WorldAreaTable.ActOf(areaId) == act;

    // Readable map-mod condition keys. A key holds when the map's composed stats carry the stat non-zero.
    static readonly Dictionary<string, uint> MapModStats = new(StringComparer.OrdinalIgnoreCase)
    {
        ["abominations"] = Stat.MapPacksAreAbominationMonsters,
        ["twinned"] = Stat.MapTwinnedBossChancePct,
        ["beyond"] = Stat.MapBeyondRules,
        ["invasion"] = Stat.MapInvasionMonsterPacks,
        ["warbands"] = Stat.MapSpawnWarbands,
        ["torment"] = Stat.MapSpawnTormentedSpirits,
        ["nemesis"] = Stat.MapRareMonstersHaveNemesisMod,
        ["inner-treasure"] = Stat.MapRareMonstersHaveInnerTreasure,
        ["belly-totems"] = Stat.MapPacksHaveBellyTotems,
        ["rogue-exiles"] = Stat.MapRogueExilesAreDoubled,
    };

    public static IReadOnlyDictionary<string, uint> MapModKeys => MapModStats;

    // Stat ids by their Stats.dat Id ("map_packs_are_abomination_monsters" -> 5378): the map-mod keys in the roster may
    // name either a readable key from MapModStats or a stat id directly.
    static readonly Lazy<Dictionary<string, uint>> StatIdsByText = new(() =>
    {
        var map = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        try
        {
            uint index = 0;
            foreach (var row in ClientTables.TableOrEmpty("Stats"))
            {
                index++;
                if (row.TextOrNull("Id") is { Length: > 0 } id) map.TryAdd(id, index);
            }
        }
        catch { }
        return map;
    });

    public static bool IsKnownMapModKey(string key) => MapModStats.ContainsKey(key) || StatIdsByText.Value.ContainsKey(key);

    public static bool MapModPresent(MapMods mods, string key)
    {
        if (MapModStats.TryGetValue(key, out uint stat)) return mods.Get(stat) > 0;
        if (StatIdsByText.Value.TryGetValue(key, out uint resolved)) return mods.Get(resolved) > 0;
        return false;
    }
}

/// <summary><c>WorldAreas</c> as the roster resolves it: display name to every area id with that name, and the safe-area
/// flags/display name of an id (the fallback match when a name resolved to nothing).</summary>
public sealed class WorldAreaTable
{
    public Dictionary<string, (bool Town, bool Hideout, string Name)> ById { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<string>> IdsByName { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> ActById { get; } = new(StringComparer.OrdinalIgnoreCase);

    public static int? ActOf(string areaId) => Table?.ActById.TryGetValue(areaId, out int act) == true ? act : null;
    static WorldAreaTable? Table;

    public static WorldAreaTable Load()
    {
        var table = new WorldAreaTable();
        try
        {
            foreach (var row in ClientTables.TableOrEmpty("WorldAreas"))
            {
                string? id = row.TextOrNull("Id");
                if (string.IsNullOrEmpty(id) || id == "NULL") continue;
                bool town = row.Has("IsTown") && row.Bool("IsTown");
                bool hideout = row.Has("IsHideout") && row.Bool("IsHideout");
                string name = row.TextOrNull("Name") ?? "";
                int act = row.Has("Act") ? row.Int("Act") : 0;
                table.ById[id] = (town, hideout, name);
                if (act > 0) table.ActById[id] = act;
                if (name.Length == 0) continue;
                if (!table.IdsByName.TryGetValue(name, out var ids)) table.IdsByName[name] = ids = [];
                ids.Add(id);
            }
        }
        catch { }
        Table = table;
        return table;
    }

    /// <summary>Same rule as the mod's <c>IsSafeArea</c>: the table's IsTown/IsHideout flags, else the id's name.</summary>
    public bool IsSafe(string areaId) => ById.TryGetValue(areaId, out var area)
        ? area.Town || area.Hideout
        : areaId.EndsWith("_town", StringComparison.OrdinalIgnoreCase) || areaId.Contains("hideout", StringComparison.OrdinalIgnoreCase);

    public string NameOf(string areaId) => ById.TryGetValue(areaId, out var area) ? area.Name : "";
}

/// <summary>Reads <c>roster.json</c> into <see cref="ProphecyRoster"/>. Order is mark; names resolve against
/// WorldAreas/MonsterVarieties/BaseItemTypes at load. A bad entry, condition or effect is logged and skipped, never thrown:
/// the game must keep running on a broken roster, and the last resort is the hardcoded four.</summary>
public static class ProphecyRosterLoader
{
    const string SourcePath = "Mods/Source/prophecy/roster.json";
    const string DataPath = "data/mods/prophecy/roster.json";

    public static ProphecyRoster Load(Action<string>? log = null, Func<string, bool>? uniqueExists = null, string? modFolder = null)
    {
        log ??= static _ => { };
        var tables = RosterTables.Load();
        // Installed mods keep roster.json beside their assembly in Mods/Binaries/prophecy (copied from the mod root by
        // the project). The source and data paths stay as fallbacks for a project checked out under Mods/Source.
        var paths = new List<string>();
        if (!string.IsNullOrWhiteSpace(modFolder))
        {
            paths.Add(Path.Combine(modFolder, "roster.json"));
            paths.Add(Path.Combine(modFolder, "..", "roster.json"));
        }
        paths.Add(SourcePath);
        paths.Add(DataPath);
        foreach (string path in paths)
        {
            if (!File.Exists(path)) continue;
            try
            {
                string json = File.ReadAllText(path);
                if (Parse(json, tables, log, path, uniqueExists) is { } roster) return roster;
            }
            catch (Exception ex)
            {
                log($"prophecy: roster {path} could not be read ({ex.GetType().Name}: {ex.Message}); trying the next source");
            }
        }
        log($"prophecy: no usable roster.json ({string.Join(", ", paths)}); using the hardcoded 4");
        return Parse(FallbackRoster, tables, log, "hardcoded fallback", uniqueExists) ?? new ProphecyRoster([], []);
    }

    // The current four, embedded: the last resort when neither roster file can be read, so the game never breaks.
    // Firm Foothold's areas are literal ids (the old ShipGraveyardAreas) so it still matches with no WorldAreas table.
    const string FallbackRoster = """
        {
         "version": 1,
         "prophecies": [
          { "id": "the-corrupt", "name": "The Corrupt", "sealCost": 1,
            "metaId": "Metadata/Items/Currency/Mods/prophecy/TheCorrupt", "modId": "ProphecyTheCorruptMod",
            "flavour": "To plow a field, you need a tool. To harvest grain, you need a tool. To spread corruption, you need a tool.",
            "prediction": "You will slay a powerful enemy in a Vaal side area and it will drop a Vaal Orb.",
            "kind": "kill", "conditions": { "rarity": "unique", "vaalSideArea": true },
            "effects": [ { "type": "grant_currency", "item": "Vaal Orb", "count": 1 } ] },
          { "id": "firm-foothold", "name": "A Firm Foothold", "sealCost": 2,
            "metaId": "Metadata/Items/Currency/Mods/prophecy/AFirmFoothold", "modId": "ProphecyFirmFootholdMod",
            "flavour": "Water slicks the stone, a misstep chills the bone, the living pools hold the cure.",
            "prediction": "You will track down a powerful Seething Brine who will drop a unique item when slain.",
            "kind": "kill", "conditions": { "monster": [ "Seething Brine" ], "rarity": "rare", "areas": [ "1_1_9", "1_1_9a" ] },
            "effects": [ { "type": "drop_unique", "name": "Wanderlust" } ] },
          { "id": "hungering-swarm", "name": "The Hungering Swarm", "sealCost": 2,
            "metaId": "Metadata/Items/Currency/Mods/prophecy/TheHungeringSwarm", "modId": "ProphecyTheHungeringSwarmMod",
            "flavour": "Skittering across the ground, insects nest near unlikely allies.",
            "prediction": "You will discover an area with large packs of Insects.",
            "kind": "enter", "conditions": { "excludeTowns": true },
            "effects": [ { "type": "spawn", "monster": "Metadata/Monsters/InsectSpawner/InsectSpawner", "count": 3, "radius": 30 },
                         { "type": "spawn", "monster": "Metadata/Monsters/InsectMinion/InsectMinion", "count": 3, "radius": 30 } ] },
          { "id": "fated-connections", "name": "Fated Connections", "sealCost": 1,
            "metaId": "Metadata/Items/Currency/Mods/prophecy/FatedConnections", "modId": "ProphecyFatedConnectionsMod",
            "flavour": "Five and fewer stand alone, but six draws them together.",
            "prediction": "You will create a fully-linked six-socket item using only Jeweller's Orbs.",
            "kind": "custom", "handler": "FatedConnections" }
         ]
        }
        """;

    static bool Prop(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.ValueKind != JsonValueKind.Object)
        {
            value = default;
            return false;
        }
        return obj.TryGetProperty(name, out value);
    }

    static string? Str(JsonElement obj, string name) =>
        Prop(obj, name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    static int Int(JsonElement obj, string name, int fallback) =>
        Prop(obj, name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int n) ? n : fallback;

    static MonsterRarity? ParseRarity(string text) => text.Trim().ToLowerInvariant() switch
    {
        "normal" => MonsterRarity.Normal,
        "magic" => MonsterRarity.Magic,
        "rare" => MonsterRarity.Rare,
        "unique" => MonsterRarity.Unique,
        _ => null,
    };

    static ProphecyRoster? Parse(string json, RosterTables tables, Action<string> log, string source, Func<string, bool>? uniqueExists)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json); }
        catch (Exception ex)
        {
            log($"prophecy: roster {source}: invalid JSON ({ex.GetType().Name}: {ex.Message})");
            return null;
        }
        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("prophecies", out var listEl) || listEl.ValueKind != JsonValueKind.Array)
            {
                log($"prophecy: roster {source}: no \"prophecies\" array");
                return null;
            }
            var all = new List<Prophecy>();
            var defs = new List<ProphecyDef>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in listEl.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Object)
                {
                    log($"prophecy: roster {source}: a prophecy is not an object; skipped");
                    continue;
                }
                try
                {
                    string? id = Str(entry, "id")?.Trim();
                    string? name = Str(entry, "name")?.Trim();
                    string? metaId = Str(entry, "metaId")?.Trim();
                    string? modId = Str(entry, "modId")?.Trim();
                    if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(metaId) || string.IsNullOrEmpty(modId))
                    {
                        log($"prophecy: roster {source}: a prophecy is missing id/name/metaId/modId; skipped");
                        continue;
                    }
                    if (!seen.Add(id))
                    {
                        log($"prophecy: roster {source}: duplicate id \"{id}\"; entry skipped");
                        continue;
                    }
                    int sealCost = Int(entry, "sealCost", -1);
                    if (sealCost < 0)
                    {
                        log($"prophecy: roster {source}: {name}: sealCost missing or negative; using 0");
                        sealCost = 0;
                    }
                    string kindText = (Str(entry, "kind") ?? "").Trim().ToLowerInvariant();
                    ProphecyKind kind;
                    switch (kindText)
                    {
                        case "kill": kind = ProphecyKind.Kill; break;
                        case "enter": kind = ProphecyKind.Enter; break;
                        case "craft": kind = ProphecyKind.Craft; break;
                        case "vendor": kind = ProphecyKind.Vendor; break;
                        case "strongbox": kind = ProphecyKind.Strongbox; break;
                        case "object": kind = ProphecyKind.Object; break;
                        case "shrine": kind = ProphecyKind.Shrine; break;
                        case "gem": kind = ProphecyKind.Gem; break;
                        case "labyrinth": kind = ProphecyKind.Labyrinth; break;
                        case "custom": kind = ProphecyKind.Custom; break;
                        default:
                            log($"prophecy: roster {source}: {name}: kind \"{kindText}\" is unknown; kept inert");
                            kind = ProphecyKind.Custom;
                            break;
                    }
                    string? handler = Str(entry, "handler")?.Trim();
                    if (string.IsNullOrEmpty(handler)) handler = null;
                    if (kind == ProphecyKind.Custom && handler is null)
                    {
                        log($"prophecy: roster {source}: {name}: custom prophecy has no handler; kept inert");
                    }
                    JsonElement paramsEl = default;
                    if (entry.TryGetProperty("params", out var rawParams) && rawParams.ValueKind == JsonValueKind.Object)
                        paramsEl = rawParams.Clone();
                    string? phase = Str(entry, "phase")?.Trim().ToLowerInvariant();
                    if (string.IsNullOrEmpty(phase)) phase = null;
                    JsonElement conditionsEl = default;
                    bool hasConditions = entry.TryGetProperty("conditions", out conditionsEl);
                    if (hasConditions && conditionsEl.ValueKind == JsonValueKind.Null) hasConditions = false;
                    if (hasConditions && conditionsEl.ValueKind != JsonValueKind.Object)
                    {
                        log($"prophecy: roster {source}: {name}: conditions is not an object; ignored");
                        hasConditions = false;
                    }
                    var conditions = hasConditions
                        ? ParseConditions(conditionsEl, tables, name, log, 0)
                        : new ProphecyConditions();
                    var effects = ParseEffects(entry, "effects", tables, name, log, uniqueExists);
                    var enterEffects = ParseEffects(entry, "enterEffects", tables, name, log, uniqueExists);
                    string? chain = Str(entry, "chain")?.Trim();
                    if (string.IsNullOrEmpty(chain)) chain = null;
                    string? next = Str(entry, "next")?.Trim();
                    if (string.IsNullOrEmpty(next)) next = null;
                    int step = Int(entry, "step", 0);
                    var prophecy = new Prophecy(id, name, metaId, modId, Str(entry, "flavour") ?? "", Str(entry, "prediction") ?? "", sealCost);
                    all.Add(prophecy);
                    defs.Add(new ProphecyDef
                    {
                        Mark = all.Count,
                        Prophecy = prophecy,
                        Kind = kind,
                        Handler = handler,
                        Params = paramsEl,
                        Phase = phase,
                        Conditions = conditions,
                        Effects = [.. effects],
                        EnterEffects = [.. enterEffects],
                        Chain = chain,
                        Step = step,
                        Next = next,
                    });
                }
                catch (Exception ex)
                {
                    log($"prophecy: roster {source}: an entry could not be read ({ex.GetType().Name}: {ex.Message}); skipped");
                }
            }
            if (all.Count == 0)
            {
                log($"prophecy: roster {source}: no prophecies; not used");
                return null;
            }
            var roster = new ProphecyRoster([.. all], [.. defs]);
            int kill = defs.Count(d => d.Kind == ProphecyKind.Kill);
            int killDrops = defs.Count(d => d.Kind == ProphecyKind.Kill && d.HasDropEffects);
            int enter = defs.Count(d => d.Kind == ProphecyKind.Enter);
            int custom = defs.Count(d => d.Kind == ProphecyKind.Custom);
            int other = defs.Count(d => d.Kind is not (ProphecyKind.Kill or ProphecyKind.Enter or ProphecyKind.Custom));
            int handlers = defs.Count(d => !string.IsNullOrEmpty(d.Handler) && d.Kind != ProphecyKind.Custom
                && !string.Equals(d.Handler, "FatedConnections", StringComparison.OrdinalIgnoreCase));
            int chains = defs.Where(d => d.Chain is not null).Select(d => d.Chain).Distinct().Count();
            int enterFx = defs.Count(d => d.EnterEffects.Length > 0);
            int dropUnique = defs.Sum(d => d.Effects.Count(e => e is DropUniqueEffect));
            int grant = defs.Sum(d => d.Effects.Count(e => e is GrantCurrencyEffect));
            int spawn = defs.Sum(d => d.Effects.Count(e => e is SpawnEffect));
            int drops = defs.Sum(d => d.Effects.Count(e => e is DropItemEffect or RandomCurrencyEffect or ExtraRareEffect or SecondUniqueEffect or MirrorLootEffect));
            log($"prophecy: roster loaded ({all.Count}) from {source}: {kill} kill ({killDrops} with drops), {enter} enter, {custom} custom, {other} other kinds; " +
                $"{dropUnique} drop_unique, {drops} other drops, {grant} grant_currency, {spawn} spawn, {chains} chain(s), {enterFx} with enter effects, {handlers} handler(s)");
            return roster;
        }
    }

    static MonsterRule[]? ResolveMonsters(JsonElement conditions, RosterTables tables, string prophecyName, Action<string> log)
    {
        if (!Prop(conditions, "monster", out var el) || el.ValueKind == JsonValueKind.Null) return null;
        if (el.ValueKind != JsonValueKind.Array)
        {
            log($"prophecy: roster: {prophecyName}: conditions.monster is not an array; ignored");
            return null;
        }
        var rules = new List<MonsterRule>();
        foreach (var item in el.EnumerateArray())
        {
            string? raw = item.ValueKind == JsonValueKind.String ? item.GetString()?.Trim() : null;
            if (string.IsNullOrEmpty(raw))
            {
                log($"prophecy: roster: {prophecyName}: conditions.monster has an empty or non-string entry; skipped");
                continue;
            }
            if (raw.Contains('/'))
            {
                bool known = tables.MonsterIdSet.Contains(raw) || tables.MonsterIdSet.Any(id => id.StartsWith(raw, StringComparison.Ordinal));
                if (!known && tables.MonsterCount > 0)
                    log($"prophecy: roster: {prophecyName}: monster id \"{raw}\" resolves to no MonsterVarieties row; matching literally");
                rules.Add(new MonsterRule(raw, true, null));
                continue;
            }
            if (tables.MonsterIdsByName.TryGetValue(raw, out var ids) && ids.Count > 0)
            {
                rules.Add(new MonsterRule(raw, false, new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase)));
                continue;
            }
            log($"prophecy: roster: {prophecyName}: monster \"{raw}\" resolves to no MonsterVarieties row; matching by name/id only");
            rules.Add(new MonsterRule(raw, false, null));
        }
        return rules.Count > 0 ? [.. rules] : null;
    }

    static AreaRule[]? ResolveAreas(JsonElement conditions, RosterTables tables, string prophecyName, Action<string> log)
    {
        if (!Prop(conditions, "areas", out var el) || el.ValueKind == JsonValueKind.Null) return null;
        if (el.ValueKind != JsonValueKind.Array)
        {
            log($"prophecy: roster: {prophecyName}: conditions.areas is not an array; ignored");
            return null;
        }
        var rules = new List<AreaRule>();
        foreach (var item in el.EnumerateArray())
        {
            string? raw = item.ValueKind == JsonValueKind.String ? item.GetString()?.Trim() : null;
            if (string.IsNullOrEmpty(raw))
            {
                log($"prophecy: roster: {prophecyName}: conditions.areas has an empty or non-string entry; skipped");
                continue;
            }
            if (tables.Areas.IdsByName.TryGetValue(raw, out var ids) && ids.Count > 0)
            {
                rules.Add(new AreaRule(raw, new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase)));
                continue;
            }
            if (tables.Areas.ById.ContainsKey(raw))
            {
                // A literal area id: the spec lets the raw value match player.Layout.Id.
                rules.Add(new AreaRule(raw, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { raw }));
                continue;
            }
            log($"prophecy: roster: {prophecyName}: area \"{raw}\" resolves to no WorldAreas row; matching by area id/name only");
            rules.Add(new AreaRule(raw, null));
        }
        return rules.Count > 0 ? [.. rules] : null;
    }

    static MonsterRarity? ResolveRarity(JsonElement conditions, string prophecyName, Action<string> log)
    {
        if (!Prop(conditions, "rarity", out var el) || el.ValueKind == JsonValueKind.Null) return null;
        if (el.ValueKind != JsonValueKind.String)
        {
            log($"prophecy: roster: {prophecyName}: conditions.rarity is not a string; ignored");
            return null;
        }
        string text = (el.GetString() ?? "").Trim().ToLowerInvariant();
        if (text.Length == 0 || text == "any") return null;
        if (ParseRarity(text) is { } rarity) return rarity;
        log($"prophecy: roster: {prophecyName}: rarity \"{text}\" is unknown; condition ignored");
        return null;
    }

    static bool Flag(JsonElement conditions, string name, string prophecyName, Action<string> log)
    {
        if (!Prop(conditions, name, out var el) || el.ValueKind == JsonValueKind.Null) return false;
        if (el.ValueKind == JsonValueKind.True) return true;
        if (el.ValueKind == JsonValueKind.False) return false;
        log($"prophecy: roster: {prophecyName}: conditions.{name} is not a boolean; ignored");
        return false;
    }

    static int? NullableInt(JsonElement obj, string name, string prophecyName, Action<string> log)
    {
        if (!Prop(obj, name, out var el) || el.ValueKind == JsonValueKind.Null) return null;
        if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out int n)) return n;
        log($"prophecy: roster: {prophecyName}: conditions.{name} is not a number; ignored");
        return null;
    }

    static bool? NullableBool(JsonElement obj, string name, string prophecyName, Action<string> log)
    {
        if (!Prop(obj, name, out var el) || el.ValueKind == JsonValueKind.Null) return null;
        if (el.ValueKind == JsonValueKind.True) return true;
        if (el.ValueKind == JsonValueKind.False) return false;
        log($"prophecy: roster: {prophecyName}: conditions.{name} is not a boolean; ignored");
        return null;
    }

    static string[]? StringArray(JsonElement obj, string name, string prophecyName, Action<string> log)
    {
        if (!Prop(obj, name, out var el) || el.ValueKind == JsonValueKind.Null) return null;
        if (el.ValueKind == JsonValueKind.String)
        {
            string? single = el.GetString()?.Trim();
            return string.IsNullOrEmpty(single) ? null : [single];
        }
        if (el.ValueKind != JsonValueKind.Array)
        {
            log($"prophecy: roster: {prophecyName}: conditions.{name} is not an array; ignored");
            return null;
        }
        var list = new List<string>();
        foreach (var item in el.EnumerateArray())
        {
            string? text = item.ValueKind == JsonValueKind.String ? item.GetString()?.Trim() : null;
            if (!string.IsNullOrEmpty(text)) list.Add(text);
        }
        return list.Count > 0 ? [.. list] : null;
    }

    static string? ResolveMapRarity(JsonElement conditions, string prophecyName, Action<string> log)
    {
        string? text = Str(conditions, "mapRarity")?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(text)) return null;
        if (text is "normal" or "magic" or "rare" or "unique") return text;
        log($"prophecy: roster: {prophecyName}: conditions.mapRarity \"{text}\" is unknown; ignored");
        return null;
    }

    static ProphecyConditions ParseConditions(JsonElement el, RosterTables tables, string prophecyName, Action<string> log, int depth)
    {
        if (el.ValueKind != JsonValueKind.Object) return new ProphecyConditions();
        var anyGroups = new List<ProphecyConditions>();
        if (depth < 2 && Prop(el, "anyOf", out var anyEl) && anyEl.ValueKind == JsonValueKind.Array)
            foreach (var group in anyEl.EnumerateArray())
                if (group.ValueKind == JsonValueKind.Object)
                    anyGroups.Add(ParseConditions(group, tables, prophecyName, log, depth + 1));
        string[]? mapMods = StringArray(el, "mapMods", prophecyName, log);
        string[]? mapModsNot = StringArray(el, "mapModsNot", prophecyName, log);
        foreach (string key in (mapMods ?? []).Concat(mapModsNot ?? []))
            if (!ProphecyRoster.IsKnownMapModKey(key))
                log($"prophecy: roster: {prophecyName}: map-mod condition key \"{key}\" is not known to the engine; it will never match");
        return new ProphecyConditions
        {
            Monsters = ResolveMonsters(el, tables, prophecyName, log),
            Areas = ResolveAreas(el, tables, prophecyName, log),
            Rarity = ResolveRarity(el, prophecyName, log),
            VaalSideArea = Flag(el, "vaalSideArea", prophecyName, log),
            ExcludeTowns = Flag(el, "excludeTowns", prophecyName, log),
            MapOnly = Flag(el, "map", prophecyName, log),
            Labyrinth = Flag(el, "labyrinth", prophecyName, log),
            Act = NullableInt(el, "act", prophecyName, log),
            MapRarity = ResolveMapRarity(el, prophecyName, log),
            MapCorrupted = NullableBool(el, "mapCorrupted", prophecyName, log),
            MapMods = mapMods,
            MapModsNot = mapModsNot,
            RogueExile = Flag(el, "rogueExile", prophecyName, log),
            Warband = Flag(el, "warband", prophecyName, log),
            TormentedSpirit = Flag(el, "tormentedSpirit", prophecyName, log),
            Possessed = Flag(el, "possessed", prophecyName, log),
            Bloodline = Flag(el, "bloodline", prophecyName, log),
            InnerTreasure = Flag(el, "innerTreasure", prophecyName, log),
            InvasionBoss = Flag(el, "invasionBoss", prophecyName, log),
            MapBoss = Flag(el, "mapBoss", prophecyName, log),
            Kills = Math.Max(0, Int(el, "kills", 0)),
            KillContext = Flag(el, "killContext", prophecyName, log),
            AnyOf = [.. anyGroups],
        };
    }

    static List<ProphecyEffect> ParseEffects(JsonElement entry, string property, RosterTables tables, string prophecyName, Action<string> log, Func<string, bool>? uniqueExists)
    {
        var effects = new List<ProphecyEffect>();
        if (!Prop(entry, property, out var listEl) || listEl.ValueKind == JsonValueKind.Null) return effects;
        if (listEl.ValueKind != JsonValueKind.Array)
        {
            log($"prophecy: roster: {prophecyName}: {property} is not an array; ignored");
            return effects;
        }
        foreach (var item in listEl.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                log($"prophecy: roster: {prophecyName}: an effect is not an object; skipped");
                continue;
            }
            string type = (Str(item, "type") ?? "").Trim().ToLowerInvariant();
            switch (type)
            {
                case "drop_unique":
                {
                    string? unique = Str(item, "name")?.Trim();
                    if (string.IsNullOrEmpty(unique))
                    {
                        log($"prophecy: roster: {prophecyName}: drop_unique without a name; skipped");
                        break;
                    }
                    if (uniqueExists is not null)
                    {
                        bool known;
                        try { known = uniqueExists(unique); } catch { known = true; }
                        if (!known)
                        {
                            log($"prophecy: roster: {prophecyName}: drop_unique \"{unique}\" is not a known unique; effect skipped");
                            break;
                        }
                    }
                    effects.Add(new DropUniqueEffect(unique));
                    break;
                }
                case "grant_currency":
                {
                    string? currency = Str(item, "item")?.Trim();
                    if (string.IsNullOrEmpty(currency))
                    {
                        log($"prophecy: roster: {prophecyName}: grant_currency without an item; skipped");
                        break;
                    }
                    int count = Int(item, "count", 1);
                    if (count <= 0)
                    {
                        log($"prophecy: roster: {prophecyName}: grant_currency {currency} has a non-positive count; skipped");
                        break;
                    }
                    string? itemId = null;
                    if (tables.CurrencyIdsByName.TryGetValue(currency, out var ids) && ids.Count > 0) itemId = ids[0];
                    else if (tables.CurrencyIdSet.Contains(currency)) itemId = currency;
                    if (itemId is null)
                    {
                        log($"prophecy: roster: {prophecyName}: currency \"{currency}\" resolves to no BaseItemTypes row; effect skipped");
                        break;
                    }
                    effects.Add(new GrantCurrencyEffect(currency, itemId, count));
                    break;
                }
                case "spawn":
                {
                    string? monster = Str(item, "monster")?.Trim();
                    if (string.IsNullOrEmpty(monster))
                    {
                        log($"prophecy: roster: {prophecyName}: spawn without a monster; skipped");
                        break;
                    }
                    int count = Int(item, "count", 1);
                    if (count <= 0)
                    {
                        log($"prophecy: roster: {prophecyName}: spawn {monster} has a non-positive count; skipped");
                        break;
                    }
                    string rarityText = (Str(item, "rarity") ?? "").Trim().ToLowerInvariant();
                    MonsterRarity rarity;
                    if (rarityText.Length == 0 || rarityText == "normal") rarity = MonsterRarity.Normal;
                    else if (ParseRarity(rarityText) is { } parsed) rarity = parsed;
                    else
                    {
                        log($"prophecy: roster: {prophecyName}: spawn {monster} has an unknown rarity \"{rarityText}\"; skipped");
                        break;
                    }
                    int radius = Int(item, "radius", 30);
                    if (radius <= 0)
                    {
                        log($"prophecy: roster: {prophecyName}: spawn {monster} has a non-positive radius; using 30");
                        radius = 30;
                    }
                    radius = Math.Clamp(radius, 1, 100);
                    string varietyId;
                    string displayName;
                    if (monster.Contains('/'))
                    {
                        bool known = tables.MonsterIdSet.Contains(monster) || tables.MonsterIdSet.Any(id => id.StartsWith(monster, StringComparison.Ordinal));
                        if (!known && tables.MonsterCount > 0)
                        {
                            log($"prophecy: roster: {prophecyName}: spawn monster id \"{monster}\" resolves to no MonsterVarieties row; effect skipped");
                            break;
                        }
                        varietyId = monster;
                        displayName = tables.MonsterNameById.TryGetValue(monster, out var found) && found.Length > 0 ? found : monster;
                    }
                    else if (tables.MonsterIdsByName.TryGetValue(monster, out var ids) && ids.Count > 0)
                    {
                        varietyId = ids[0]; // first MonsterVarieties row with that Name
                        displayName = monster;
                    }
                    else
                    {
                        log($"prophecy: roster: {prophecyName}: spawn monster \"{monster}\" resolves to no MonsterVarieties row; effect skipped");
                        break;
                    }
                    effects.Add(new SpawnEffect(monster, displayName, varietyId, count, rarity, radius));
                    break;
                }
                case "drop_item":
                {
                    string? itemName = Str(item, "item")?.Trim();
                    if (string.IsNullOrEmpty(itemName))
                    {
                        log($"prophecy: roster: {prophecyName}: drop_item without an item; skipped");
                        break;
                    }
                    int count = Int(item, "count", 1);
                    if (count <= 0)
                    {
                        log($"prophecy: roster: {prophecyName}: drop_item {itemName} has a non-positive count; skipped");
                        break;
                    }
                    effects.Add(new DropItemEffect(itemName, count));
                    break;
                }
                case "random_currency":
                {
                    int count = Math.Clamp(Int(item, "count", 1), 1, 30);
                    effects.Add(new RandomCurrencyEffect(count));
                    break;
                }
                case "extra_rare":
                {
                    int count = Math.Clamp(Int(item, "count", 1), 1, 10);
                    effects.Add(new ExtraRareEffect(count));
                    break;
                }
                case "second_unique":
                    effects.Add(new SecondUniqueEffect(Math.Clamp(Int(item, "count", 1), 1, 10)));
                    break;
                case "mirror_loot":
                {
                    int copies = Math.Clamp(Int(item, "copies", 3), 1, 10);
                    effects.Add(new MirrorLootEffect(copies));
                    break;
                }
                case "gem_quality":
                {
                    int quality = Math.Clamp(Int(item, "quality", 20), 1, 30);
                    effects.Add(new GemQualityEffect(quality));
                    break;
                }
                case "spawn_rogue_exiles":
                {
                    int count = Math.Clamp(Int(item, "count", 1), 1, 10);
                    string? mod = Str(item, "mod")?.Trim().ToLowerInvariant();
                    effects.Add(new SpawnRogueExilesEffect(count, string.IsNullOrEmpty(mod) ? null : mod));
                    break;
                }
                case "spawn_warband":
                {
                    string? band = Str(item, "band")?.Trim().ToLowerInvariant();
                    int tier = Math.Clamp(Int(item, "tier", 1), 1, 4);
                    int count = Math.Clamp(Int(item, "count", 1), 1, 10);
                    effects.Add(new SpawnWarbandEffect(string.IsNullOrEmpty(band) ? null : band, tier, count));
                    break;
                }
                case "spawn_beyond":
                {
                    string damage = (Str(item, "damage") ?? "any").Trim().ToLowerInvariant();
                    int count = Math.Clamp(Int(item, "count", 1), 1, 12);
                    effects.Add(new SpawnBeyondEffect(damage, count));
                    break;
                }
                case "spawn_strongboxes":
                {
                    int count = Math.Clamp(Int(item, "count", 1), 1, 40);
                    string? kind = Str(item, "kind")?.Trim().ToLowerInvariant();
                    bool corrupted = Flag(item, "corrupted", prophecyName, log);
                    string? rarity = Str(item, "rarity")?.Trim().ToLowerInvariant();
                    if (rarity is not (null or "" or "normal" or "magic" or "rare" or "unique"))
                    {
                        log($"prophecy: roster: {prophecyName}: spawn_strongboxes rarity \"{rarity}\" is unknown; ignored");
                        rarity = null;
                    }
                    effects.Add(new SpawnStrongboxesEffect(count, string.IsNullOrEmpty(kind) ? null : kind, corrupted,
                        string.IsNullOrEmpty(rarity) ? null : rarity));
                    break;
                }
                case "spawn_object":
                {
                    string? obj = Str(item, "object")?.Trim();
                    if (string.IsNullOrEmpty(obj) || !obj.Contains('/'))
                    {
                        log($"prophecy: roster: {prophecyName}: spawn_object needs an object metadata path; skipped");
                        break;
                    }
                    int count = Math.Clamp(Int(item, "count", 1), 1, 10);
                    string? objName = Str(item, "name")?.Trim();
                    effects.Add(new SpawnObjectsEffect(obj, count, string.IsNullOrEmpty(objName) ? null : objName));
                    break;
                }
                default:
                    log($"prophecy: roster: {prophecyName}: effect type \"{type}\" is not supported; skipped");
                    break;
            }
        }
        return effects;
    }

    /// <summary>The client tables the roster resolves against: WorldAreas, MonsterVarieties and BaseItemTypes.</summary>
    sealed class RosterTables
    {
        public WorldAreaTable Areas { get; } = WorldAreaTable.Load();
        public Dictionary<string, List<string>> MonsterIdsByName { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> MonsterNameById { get; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> MonsterIdSet { get; } = new(StringComparer.OrdinalIgnoreCase);
        public int MonsterCount { get; private set; }
        public Dictionary<string, List<string>> CurrencyIdsByName { get; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> CurrencyIdSet { get; } = new(StringComparer.OrdinalIgnoreCase);

        public static RosterTables Load()
        {
            var tables = new RosterTables();
            try
            {
                foreach (var row in ClientTables.TableOrEmpty("MonsterVarieties"))
                {
                    string? id = row.TextOrNull("Id");
                    if (string.IsNullOrEmpty(id) || id == "NULL") continue;
                    string name = row.TextOrNull("Name") ?? "";
                    tables.MonsterCount++;
                    tables.MonsterIdSet.Add(id);
                    tables.MonsterNameById.TryAdd(id, name);
                    if (name.Length == 0) continue;
                    if (!tables.MonsterIdsByName.TryGetValue(name, out var ids)) tables.MonsterIdsByName[name] = ids = [];
                    ids.Add(id);
                }
            }
            catch { }
            try
            {
                foreach (var row in ClientTables.TableOrEmpty("BaseItemTypes"))
                {
                    string? id = row.TextOrNull("Id");
                    if (string.IsNullOrEmpty(id) || id == "NULL") continue;
                    string name = row.TextOrNull("Name") ?? "";
                    tables.CurrencyIdSet.Add(id);
                    if (name.Length == 0) continue;
                    if (!tables.CurrencyIdsByName.TryGetValue(name, out var ids)) tables.CurrencyIdsByName[name] = ids = [];
                    ids.Add(id);
                }
            }
            catch { }
            return tables;
        }
    }
}
