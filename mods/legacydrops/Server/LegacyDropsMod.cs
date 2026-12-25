using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using GameServer.Modules.Blight;

namespace LocalExile.Mods.LegacyDrops;

/// <summary>
/// Opt-in legacy/owner-directed drop policies moved out of the stock world database. Every policy is
/// registered through GameEvents and released when the mod unloads.
/// </summary>
public sealed class LegacyDropsMod : IMod
{
    public readonly record struct BossDrop(string BossId, string Unique, double Chance, bool UberAtziriOnly);

    static readonly BossDrop[] BossDrops =
    [
        new("Metadata/Monsters/Atziri/Atziri2", "Atziri's Mirror", 0.020000, true),
        new("Metadata/Monsters/LeagueDelve/ProtoVaalCityBoss", "Primordial Might", 0.000605, false),
        new("Metadata/Monsters/LeagueDelve/ProtoVaalCityBoss", "Primordial Harmony", 0.000605, false),
        new("Metadata/Monsters/LeagueDelve/ProtoVaalCityBoss", "Primordial Eminence", 0.000605, false),
        new("Metadata/Monsters/FaridunLeague/FaridunWildBoss/FaridunWildBoss", "Fleshrender", 0.000605, false),
        new("Metadata/Monsters/FaridunLeague/FaridunWildBoss/FaridunWildBoss", "Skysunder", 0.000605, false),
        new("Metadata/Monsters/FaridunLeague/FaridunSareshBoss/Saresh_", "Solerai's Radiance", 0.004200, false),
        new("Metadata/Monsters/FaridunLeague/FaridunSareshBoss/Saresh_", "Khatal's Weeping", 0.003150, false),
        new("Metadata/Monsters/FaridunLeague/FaridunSareshBoss/Saresh_", "Khatal's Geyser", 0.003150, false),
        new("Metadata/Monsters/FaridunLeague/FaridunSareshBoss/Saresh_", "The Bane of Hope", 0.003150, false),
        new("Metadata/Monsters/FaridunLeague/FaridunSareshBoss/Saresh_", "The Flame of Hope", 0.003150, false),
        new("Metadata/Monsters/FaridunLeague/FaridunSareshBoss/Saresh_", "The Desecrated Chalice", 0.003150, false),
        new("Metadata/Monsters/FaridunLeague/FaridunSareshBoss/Saresh_", "The Sacred Chalice", 0.003150, false),
        new("Metadata/Monsters/LeagueIncursion/VaalSaucerBoss", "Ancient Waystones", 0.004200, false),
        new("Metadata/Monsters/LeagueUltimatum/TrialMaster/TrialMasterBoss", "Blood Sacrifice", 0.004200, false),
        new("Metadata/Monsters/LeagueUltimatum/TrialMaster/TrialMasterBossStandalone", "Blood Sacrifice", 0.004200, false),
        new("Metadata/Monsters/LeagueDelve/VaalCityBoss", "Brittle Barrier", 0.004200, false),
        new("Metadata/Monsters/AtlasInvaders/CleansingMonsters/CleansingBoss", "Combustibles", 0.004200, false),
        new("Metadata/Monsters/Malachai/MalachaiMapBossSimplified", "Corrupted Energy", 0.004200, false),
        new("Metadata/Monsters/Necromancer/NecromancerBossFetidPool", "From Dust", 0.004200, false),
        new("Metadata/Monsters/Labyrinth/LabyrinthBossDualWield", "Hair Trigger", 0.004200, false),
        new("Metadata/Monsters/Labyrinth/LabyrinthBossMaul", "Hair Trigger", 0.004200, false),
        new("Metadata/Monsters/Labyrinth/LabyrinthBossOneHandAndShield", "Hair Trigger", 0.004200, false),
        new("Metadata/Monsters/ReligiousTemplar/AbyssLichBoss3", "Hungry Abyss", 0.004200, false),
        new("Metadata/Monsters/Brute/BossBrute", "Martial Artistry", 0.004200, false),
        new("Metadata/Monsters/Maligaro/Maligaro2", "Mutated Growth", 0.004200, false),
        new("Metadata/Monsters/Atziri/Atziri", "Sacrificial Harvest", 0.004200, false),
        new("Metadata/Monsters/Atziri/Atziri2", "Sacrificial Harvest", 0.004200, false),
        new("Metadata/Monsters/Voll/VollBoss", "Spirited Response", 0.004200, false),
        new("Metadata/Monsters/Labyrinth/LabyrinthBossDualWield", "Unstable Payload", 0.004200, false),
        new("Metadata/Monsters/Labyrinth/LabyrinthBossMaul", "Unstable Payload", 0.004200, false),
        new("Metadata/Monsters/Labyrinth/LabyrinthBossOneHandAndShield", "Unstable Payload", 0.004200, false),
        new("Metadata/Monsters/Atziri/Atziri", "Vaal Sentencing", 0.004200, false),
        new("Metadata/Monsters/Atziri/Atziri2", "Vaal Sentencing", 0.004200, false),
        new("Metadata/Monsters/AtlasInvaders/DoomMonsters/DoomBoss_", "Weight of Sin", 0.004200, false),
        new("Metadata/Monsters/GuardianOfLunaris/GuardianOfLunaris", "Endless Misery", 0.003150, false),
        new("Metadata/Monsters/TemplarSlaveDriver/TemplarSlaveDriverBossMap", "Bisco's Collar", 0.000605, false),
        new("Metadata/Monsters/TemplarSlaveDriver/TemplarSlaveDriverBossMap2", "Bisco's Collar", 0.000605, false),
        new("Metadata/Monsters/TemplarSlaveDriver/TemplarSlaveDriverBossMap3", "Bisco's Collar", 0.000605, false),
        new("Metadata/Monsters/Axis/AxisGeneral", "Broadstroke", 0.004200, false),
        new("Metadata/Monsters/Wb/WbFireLeader2", "El'Abin's Visage", 0.004200, false),
        new("Metadata/Monsters/Labyrinth/LabyrinthBossDualWield", "Spine of the First Claimant", 0.004200, false),
        new("Metadata/Monsters/Labyrinth/LabyrinthBossMaul", "Spine of the First Claimant", 0.004200, false),
        new("Metadata/Monsters/Labyrinth/LabyrinthBossOneHandAndShield", "Spine of the First Claimant", 0.004200, false),
        new("Metadata/Monsters/LeagueKalguur/BanditArcher/BanditArcherBoss", "The Ascetic", 0.004200, false),
        new("Metadata/Monsters/MossMonster/MapMossMonsterBossOldFields", "The Geomantic Gyre", 0.004200, false),
        new("Metadata/Monsters/Garukhan/Garukhan", "The Peregrine", 0.004200, false),
        new("Metadata/Monsters/Vilenta/VilentaMap_", "The Redblade", 0.004200, false),
        new("Metadata/Monsters/Cannibal/CannibalFemaleBossWitch", "Hotfooted", 0.004200, false),
        new("Metadata/Monsters/GuardianOfSolaris/GuardianOfSolaris", "Bloodboil", 0.000605, false),
        new("Metadata/Monsters/BlacksmithGolem/BlacksmithGolem", "Iron Heart", 0.000109, false),
        new("Metadata/Monsters/LeagueBetrayal/BetrayalCatarina1", "Worldcarver", 0.004200, false),
        new("Metadata/Monsters/LeagueBetrayal/BetrayalCatarina2", "Worldcarver", 0.004200, false),
    ];

    static readonly Dictionary<string, BossDrop[]> BossDropsByBoss = BuildBossDropsByBoss();

    static Dictionary<string, BossDrop[]> BuildBossDropsByBoss()
    {
        var grouped = new Dictionary<string, List<BossDrop>>(StringComparer.Ordinal);
        foreach (var rule in BossDrops)
        {
            if (!grouped.TryGetValue(rule.BossId, out var list)) grouped[rule.BossId] = list = [];
            list.Add(rule);
        }
        var byBoss = new Dictionary<string, BossDrop[]>(grouped.Count, StringComparer.Ordinal);
        foreach (var (boss, list) in grouped) byBoss[boss] = [.. list];
        return byBoss;
    }

    readonly record struct ShippingDrop(string Unique, double Chance, int MinLevel, bool QuotaOnly, string[] Ports);

    static readonly ShippingDrop[] ShippingDrops =
    [
        new("Honoured Alliance", 0.00315, 20, true, ["NgakanuIsland", "TeOnui", "MotiAro"]),
        new("Warrior's Tale", 0.000109, 20, true, ["NgakanuIsland", "TeOnui", "MotiAro"]),
        new("Serle's Masterwork", 0.00315, 53, false, ["Kalguuran"]),
    ];

    public const string ShippingPool = "settlers_shipping_special_uniques";
    const string ScrapId = "Metadata/Items/Currency/CurrencyArmourQuality";
    const string WhetstoneId = "Metadata/Items/Currency/CurrencyWeaponQuality";
    static readonly string[] QualityCurrencyIds = [ScrapId, WhetstoneId];
    sealed class QualityIdCache { public long Revision = -1; public string[] Ids = []; }
    static readonly ConditionalWeakTable<ItemCatalog, QualityIdCache> QualityIdsByCatalog = new();
    const double RottingLegionChance = 0.0042;   // 0.42%

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        mod.Lifetime.Own(GameEvents.Drops.Add(id, roll =>
        {
            if (roll.Cancel) return;
            OnDrops(roll);
            ApplyQualityWeights(global::Game.ItemsFor(roll.Player), roll.Weights);
        }));
        mod.Lifetime.Own(GameEvents.RewardPool.Add(id, roll => AddShippingRewards(roll, global::Game.AreaRng(roll.Player))));
        mod.Lifetime.Own(GameEvents.ChestDrops.Add(id, OnChestDrops));
        mod.Log($"Legacy Drops: {BossDrops.Length} boss rules, {ShippingDrops.Length} shipping rules, Rotting Legion Blighted chest rule, quality currency x0.5");
    }

    public static void ApplyQualityWeights(ItemCatalog catalog, DropWeights weights)
    {
        long revision = catalog.Revision;
        var cache = QualityIdsByCatalog.GetValue(catalog, static _ => new QualityIdCache());
        string[] ids;
        lock (cache)
        {
            if (cache.Revision != revision)
            {
                var found = new List<string>(QualityCurrencyIds.Length);
                foreach (string type in QualityCurrencyIds)
                    if (catalog.ById(type) is { Supported: true } item) found.Add(item.Id);
                cache.Ids = [.. found];
                cache.Revision = revision;
            }
            ids = cache.Ids;
        }
        foreach (string id in ids)
            weights.Items[id] = weights.Item(id) * 0.5;
    }

    public static void OnDrops(DropRoll roll)
    {
        if (roll.Cancel || roll.Monster.Rarity != MonsterRarity.Unique
            || roll.Monster.VarietyId is not { Length: > 0 } variety
            || !BossDropsByBoss.TryGetValue(variety, out var rules)) return;
        string area = roll.Player.Layout.Id;
        roll.AddTransform(items =>
        {
            if (roll.Cancel) return;
            // ApplyTransforms also runs on loot previews (award == false); don't advance the area's seeded RNG there.
            AddBossDrops(roll.Player, roll.Monster, area, rules, items, Random.Shared);
        });
    }

    public static void AddBossDrops(Player player, MonsterInfo monster, string area, List<ItemDrops.Drop> items, Random rng)
    {
        if (monster.Rarity != MonsterRarity.Unique
            || monster.VarietyId is not { Length: > 0 } variety
            || !BossDropsByBoss.TryGetValue(variety, out var rules)) return;
        AddBossDrops(player, monster, area, rules, items, rng);
    }

    static void AddBossDrops(Player player, MonsterInfo monster, string area, BossDrop[] rules, List<ItemDrops.Drop> items, Random rng)
    {
        var uniques = global::Game.UniquesFor(player);
        var catalog = global::Game.ItemsFor(player);
        int level = Math.Clamp(monster.Level, 1, 100);
        byte itemLevel = (byte)Math.Clamp(level + ItemDrops.ItemLevelBonus(MonsterRarity.Unique), 1, 100);
        foreach (var rule in rules)
        {
            if (rule.UberAtziriOnly && area != "MapAtziri2") continue;
            if (rng.NextDouble() >= rule.Chance || uniques.Find(rule.Unique) is not { } definition) continue;
            if (uniques.Create(definition with { ItemLevel = itemLevel }, rng) is not { } item
                || catalog.ByHash(item.TypeHash) is not { Supported: true } type) continue;
            items.Add(new ItemDrops.Drop(item with { ItemLevel = itemLevel, Identified = false }, type));
        }
    }

    public static void AddShippingRewards(RewardPoolRoll roll, Random rng)
    {
        if (roll.PoolId != ShippingPool) return;
        if (!roll.Details.TryGetValue("port", out string? port)) return;
        bool quota = roll.Details.TryGetValue("quota", out string? q) && q == "1";
        var uniques = global::Game.UniquesFor(roll.Player);
        var catalog = global::Game.ItemsFor(roll.Player);
        int level = Math.Clamp(Math.Max(75, (int)roll.Player.Pools.Level + 2), 68, 86);
        foreach (var rule in ShippingDrops)
        {
            if (roll.Player.Pools.Level < rule.MinLevel || (rule.QuotaOnly && !quota) || !rule.Ports.Contains(port, StringComparer.Ordinal))
                continue;
            if (rng.NextDouble() >= rule.Chance || uniques.Find(rule.Unique) is not { } definition) continue;
            if (uniques.Create(definition with { ItemLevel = (byte)level }, rng) is not { } item
                || catalog.ByHash(item.TypeHash) is not { Supported: true }) continue;
            roll.Rewards.Add(item with { ItemLevel = (byte)level, Identified = true });
        }
    }

    public static bool BlightedChestArea(Player player)
    {
        var stats = BlightEncounter.AreaStats(player);
        return stats.GetValueOrDefault(Stat.IsBlightedMap) > 0 || stats.GetValueOrDefault(Stat.IsUberBlightedMap) > 0;
    }

    static ItemDrops.Drop? RollRottingLegionDrop(Player player, Random rng)
    {
        if (!BlightedChestArea(player) || rng.NextDouble() >= RottingLegionChance) return null;
        var uniques = global::Game.UniquesFor(player);
        if (uniques.Find("Rotting Legion") is not { } definition) return null;
        int level = Math.Clamp((int)BlightEncounter.LevelOf(player), 1, 100);
        if (uniques.Create(definition with { ItemLevel = (byte)level }, rng) is not { } item
            || global::Game.ItemsFor(player).ByHash(item.TypeHash) is not { Supported: true } type) return null;
        return new ItemDrops.Drop(item with { ItemLevel = (byte)level, Identified = false }, type);
    }

    public static Item? RollRottingLegion(Player player, Random rng) => RollRottingLegionDrop(player, rng)?.Item;

    public static void OnChestDrops(Player player, string kind, string chestType, List<ItemDrops.Drop> drops)
    {
        if (kind != "chest" || !chestType.StartsWith("Metadata/Chests/Blight", StringComparison.OrdinalIgnoreCase)) return;
        if (RollRottingLegionDrop(player, global::Game.AreaRng(player)) is { } drop) drops.Add(drop);
    }
}
