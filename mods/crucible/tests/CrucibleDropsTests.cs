using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;
using GameServer.Modules.Crucible;

namespace GameServer.Gateway.Tests;

/// <summary>Crucible's drops (<see cref="CrucibleDrops"/>): the calibration of the mod's own rates, where geodes drop,
/// the Remnant's drop modifiers, and that other kills get nothing.</summary>
public sealed class CrucibleDropsTests
{
    const int Encounters = 20_000;

    /// <summary>The monsters a full channel leaves to fight, as <see cref="CrucibleEncounter"/> forms and merges them.</summary>
    static List<MonsterRarity> FullChargeEncounter(Random random)
    {
        var held = new List<(int Tier, MonsterRarity Rarity)>();
        void Hold(int tier) => held.Add((tier, CrucibleEncounter.RarityFor(tier, random.Next(100))));
        for (int step = 0; step < CrucibleEncounter.ChargeSteps; step++)
        {
            int tier = CrucibleEncounter.SpawnTier(step);
            Hold(tier);
            for (; tier < CrucibleEncounter.MaxTier; tier++)
            {
                var same = held.Where(h => h.Tier == tier).Take(CrucibleEncounter.MergeCount).ToList();
                if (same.Count < CrucibleEncounter.MergeCount) break;
                foreach (var merged in same) held.Remove(merged);
                Hold(tier + 1);
            }
        }
        return [.. held.Select(h => h.Rarity)];
    }

    static (double Igneous, double Crystalline, double Uniques) Yield(int areaLevel, double quantity, int seed)
    {
        var random = new Random(seed);
        var stacks = new List<(string Item, int Count)>();
        var items = new List<string>();
        for (int e = 0; e < Encounters; e++)
            foreach (var rarity in FullChargeEncounter(random))
                CrucibleDrops.RollKill(new(rarity, areaLevel, 1f, false, quantity), 1, random, stacks, items);
        return (stacks.Count(s => s.Item == CrucibleTables.IgneousGeodeId) / (double)Encounters,
            stacks.Count(s => s.Item == CrucibleTables.CrystallineGeodeId) / (double)Encounters,
            items.Count / (double)Encounters);
    }

    [Fact]
    public void Full_charge_encounter_yields_match_the_calibration()
    {
        // B1: finisterre's ~60 Igneous from 300-400 encounters in yellow maps at 50-70% quantity.
        var yellow = Yield(73, 1.6, 1);
        Assert.InRange(yellow.Igneous, 0.15, 0.20);
        // B2: about 1 in 50 for a full T16 encounter at no quantity; none below area level 81.
        var t16 = Yield(83, 1, 2);
        Assert.InRange(t16.Crystalline, 0.015, 0.03);
        Assert.Equal(0, yellow.Crystalline);
        // B4: a full encounter at no quantity drops a Crucible unique about 1 in 15 to 1 in 25.
        Assert.InRange(t16.Uniques, 1 / 25.0, 1 / 15.0);
        // A1: higher-tier maps drop more.
        Assert.True(t16.Igneous > Yield(68, 1, 3).Igneous);
        // No geode below the maps, and none with the setting at 0.
        Assert.Equal(0, Yield(67, 10, 4).Igneous);
        Assert.Equal(0, CrucibleDrops.IgneousChanceOf(MonsterRarity.Rare, 83, 10, 0));
    }

    [Fact]
    public void Forge_of_the_Titans_drops_no_geodes_but_Crucible_uniques()
    {
        var random = new Random(5);
        var stacks = new List<(string Item, int Count)>();
        var items = new List<string>();
        for (int i = 0; i < 10_000; i++)
            CrucibleDrops.RollKill(new(MonsterRarity.Unique, 84, 1f, true, 1000), 100, random, stacks, items);
        Assert.Empty(stacks);
        Assert.Equal(10_000, items.Count);
        Assert.Equal(["El'Abin's Visage", "The Geomantic Gyre", "The Redblade"], items.Distinct().Order());

        // Below a unique's drop level it does not drop.
        items.Clear();
        for (int i = 0; i < 1_000; i++)
            CrucibleDrops.RollKill(new(MonsterRarity.Unique, 50, 0, true, 1000), 1, random, stacks, items);
        Assert.Equal(["El'Abin's Visage"], items.Distinct());
    }

    [Fact]
    public void Crystalline_drops_only_from_unique_kills_at_full_charge()
    {
        var random = new Random(6);
        int Crystalline(MonsterRarity rarity, float charge, int areaLevel)
        {
            var stacks = new List<(string Item, int Count)>();
            for (int i = 0; i < 2_000; i++)
                CrucibleDrops.RollKill(new(rarity, areaLevel, charge, false, 1000), 1, random, stacks, []);
            return stacks.Count(s => s.Item == CrucibleTables.CrystallineGeodeId);
        }
        Assert.Equal(2_000, Crystalline(MonsterRarity.Unique, 1f, 83));
        Assert.Equal(0, Crystalline(MonsterRarity.Unique, 0.99f, 83));
        Assert.Equal(0, Crystalline(MonsterRarity.Rare, 1f, 83));
        Assert.Equal(0, Crystalline(MonsterRarity.Magic, 1f, 83));
        Assert.Equal(0, Crystalline(MonsterRarity.Unique, 1f, 80));
    }

    [Fact]
    public void Remnant_stats_map_to_their_drops()
    {
        var all = CrucibleDrops.RemnantDropStats.ToDictionary(s => s.Stat, _ => 100);
        var mods = new MapMods(all, 0);
        var random = new Random(7);
        List<CrucibleDrops.RemnantDrop> Drops(MapMods with, MonsterRarity rarity)
        {
            var drops = new List<CrucibleDrops.RemnantDrop>();
            CrucibleDrops.RollRemnantDrops(with, rarity, random, drops);
            return drops;
        }

        Assert.Equal(Enum.GetValues<CrucibleDrops.RemnantDrop>(), Drops(mods, MonsterRarity.Unique));
        Assert.Equal([CrucibleDrops.RemnantDrop.WeaponCard, CrucibleDrops.RemnantDrop.MagmaticOre,
            CrucibleDrops.RemnantDrop.MeleeWithTree, CrucibleDrops.RemnantDrop.RangedWithTree,
            CrucibleDrops.RemnantDrop.ShieldWithTree], Drops(mods, MonsterRarity.Rare));
        Assert.Empty(Drops(mods, MonsterRarity.Magic));
        Assert.Empty(Drops(mods, MonsterRarity.Normal));
        Assert.Empty(Drops(MapMods.None, MonsterRarity.Unique));

        // Each stat on its own, at its value in percent: the Primeval card stat's 50.
        var half = new MapMods(new Dictionary<uint, int>
        {
            [Stat.MapCrucibleRareUniqueMonsterDropUniqueWeaponDivinationCardsPctChance] = 50,
        }, 0);
        int cards = Enumerable.Range(0, 10_000).Sum(_ => Drops(half, MonsterRarity.Rare).Count);
        Assert.InRange(cards, 4_700, 5_300);

        // B5: the ore's 40,000 or 100,000 experience, half and half.
        var ores = Enumerable.Range(0, 10_000).Select(_ => CrucibleDrops.RemnantOreExperience(random)).ToList();
        Assert.Equal([40_000, 100_000], ores.Distinct().Order());
        Assert.InRange(ores.Count(x => x == 40_000), 4_700, 5_300);

        // B7: every card is a divination card id, once.
        Assert.All(CrucibleDrops.UniqueWeaponCards, id => Assert.StartsWith("Metadata/Items/DivinationCards/DivinationCard", id));
        Assert.Equal(CrucibleDrops.UniqueWeaponCards.Length, CrucibleDrops.UniqueWeaponCards.Distinct().Count());
    }

    [Fact]
    public void Weapons_and_shields_found_fully_linked()
    {
        var sword = new ItemCatalog.BaseType(0, "Metadata/Test/Sword", "Sword", 1, 1, 3, 0, ["Sockets", "Mods"], 0, "One Hand Sword")
        {
            Tags = new HashSet<string> { "weapon", "sword" },
        };
        var ring = sword with { Class = "Ring", Tags = new HashSet<string> { "ring" } };
        var item = new Item(1, ["Sockets", "Mods"], 0)
        {
            ItemLevel = 84,
            Sockets = [new(SocketColour.Red), new(SocketColour.Green), new(SocketColour.Blue)],
            Links = [1, 2],
        };
        var linked = CrucibleDrops.WeaponsAndShieldsFound(item, sword, 100, 0, 0, null!, null!, new Random(8));
        Assert.Equal([(byte)3], linked.Links);
        Assert.Same(item, CrucibleDrops.WeaponsAndShieldsFound(item, ring, 100, 0, 0, null!, null!, new Random(8)));
        var corrupted = item with { Corrupted = true };
        Assert.Same(corrupted, CrucibleDrops.WeaponsAndShieldsFound(corrupted, sword, 100, 0, 0, null!, null!, new Random(8)));
        Assert.Equal(item.Links, CrucibleDrops.WeaponsAndShieldsFound(item, sword, 0, 0, 0, null!, null!, new Random(8)).Links);
    }

    static SpawnedMonster Body() => new("Forge monster", new PlayerWalk(0, 0, 0), 0, 0, 1);

    [Fact]
    public void Ordinary_kills_get_nothing_and_allocate_nothing()
    {
        // An instance whose Forge has a released monster's kill waiting: the lookup runs and finds nothing for this one.
        var layout = new AreaLayout(0x1111, "MapWorldsStrand", 64, 64, 32, 32, (_, _) => true, []);
        var player = new Player(layout, 1, 1) { Instance = new InstanceState() };
        CrucibleEncounter.RecordKill(player.Instance, 7, new(Body(), MonsterRarity.Rare, 80, 1f));
        var roll = new DropRoll(player, new MonsterInfo("Metadata/Monsters/Zombies/ZombieBoneStandard", "Zombie", 80,
            MonsterRarity.Rare, 10, 10) { ObjectId = 42 });
        CrucibleDrops.Drops(roll);
        long before = GC.GetAllocatedBytesForCurrentThread();
        CrucibleDrops.Drops(roll);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Empty(roll.Stacks);
        Assert.Empty(roll.Items);
        Assert.Empty(roll.Made);
        Assert.False(roll.HasTransforms);
        Assert.Empty(roll.Changes);
        Assert.False(roll.Cancel);
        Assert.True(CrucibleEncounter.TakeKill(player, 7, out _));
    }

    [Fact]
    public void A_recorded_kill_is_taken_once()
    {
        var layout = new AreaLayout(0x1111, "MapWorldsStrand", 64, 64, 32, 32, (_, _) => true, []);
        var player = new Player(layout, 1, 1) { Instance = new InstanceState() };
        var body = Body();
        CrucibleEncounter.RecordKill(player.Instance, 7, new(body, MonsterRarity.Unique, 83, 0.75f));

        CrucibleEncounter.TakeKill(player, 8, out _);
        long before = GC.GetAllocatedBytesForCurrentThread();
        Assert.False(CrucibleEncounter.TakeKill(player, 8, out _));
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        Assert.True(CrucibleEncounter.TakeKill(player, 7, out var kill));
        Assert.Same(body, kill.Body);
        Assert.Equal(MonsterRarity.Unique, kill.Rarity);
        Assert.Equal(83, kill.AreaLevel);
        Assert.Equal(0.75f, kill.Charge);
        Assert.False(CrucibleEncounter.TakeKill(player, 7, out _));
    }
}
