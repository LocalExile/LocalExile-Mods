using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.Mirage;

/// <summary>
/// Empowered Mirage maps (3.28): a map can drop with the enchantment MapEnchantmentFaridunOverrun, stat
/// map_is_overrun_by_faridun, "Area contains an Empowered Mirage which covers the entire Map" in the 3.29 client. Its
/// stat reaches the map's area stats and the Mirage copied from it: such a map always holds the captive djinn
/// (<see cref="MirageTuning"/>), and its Mirage takes the whole map (<see cref="MirageRegion"/>), where the client blocks
/// no ground outside the region (0x141eb0470 runs only with map_is_djinn_recreated_area set and this stat not).
/// A map with the enchantment comes only from an Astral-touched map boss duplicated in a Mirage (poewiki), never from
/// ordinary kills or chests and never from a Mirage that is already Empowered.
/// </summary>
static class MirageMaps
{
    const string AstralTouchedMod = "MonsterModAstralDaemon";
    const string BreachVruunVariety = "Metadata/Monsters/Breach/WildBreachBoss";

    sealed class AstralHashCache { public long Revision = -1; public uint Hash; }
    static readonly ConditionalWeakTable<ModCatalog, AstralHashCache> AstralModHashes = new();

    public static bool Empowered(IReadOnlyDictionary<uint, int>? stats) => stats?.GetValueOrDefault(MirageData.StatOverrun) > 0;

    static bool IsAstralTouched(MonsterModSet mods)
    {
        var catalog = MonsterModRolls.Mods;
        long revision = catalog.Revision;
        var cache = AstralModHashes.GetValue(catalog, static _ => new AstralHashCache());
        uint hash;
        lock (cache)
        {
            if (cache.Revision != revision)
            {
                cache.Hash = catalog.ById(AstralTouchedMod)?.Hash ?? 0;
                cache.Revision = revision;
            }
            hash = cache.Hash;
        }
        return hash != 0 && mods.Mods.Any(m => m.Hash == hash);
    }

    /// <summary>
    /// A kill in a Mirage: only its duplicated map boss (marked Astral-touched by core) can make one of its map drops
    /// carry the enchantment, by the setting's chance. Unique maps and maps with an implicit or enchantment of their own
    /// are left alone (guardian, Vaal Temple, blighted and the like). An already-Empowered Mirage cannot drop another.
    /// </summary>
    public static void Drops(DropRoll roll)
    {
        var player = roll.Player;
        int chance = MirageMod.Settings.empowered_chance;
        if (roll.Cancel || chance <= 0 || !MirageSource.IsMirage(player) || player.Instance is not { } instance
            || Empowered(instance.KeptAreaStats) || roll.Monster.Rarity != MonsterRarity.Unique
            || roll.Monster.VarietyId == BreachVruunVariety) return;   // Vruun is Astral-touched too, but is no map boss

        SpawnedMonster? monster = null;
        var area = player.Area;
        lock (area.Monsters) area.Monsters.TryGetValue(roll.Monster.ObjectId, out monster);
        if (monster is null)
            lock (area.DormantMonsters) area.DormantMonsters.TryGetValue(roll.Monster.ObjectId, out monster);
        if (monster is null || !IsAstralTouched(monster.Mods)
            || ItemsFor(player).Mods.ById(MirageData.EmpoweredEnchant) is not { } enchant) return;
        roll.Changes.Add((drop, rng) =>
        {
            var item = drop.Item;
            if (roll.Cancel || item.Rarity == ItemRarity.Unique || item.Corrupted || item.Mirrored
                || item.Mods.Any(m => m.Section is ModSection.Implicit or ModSection.Enchant)
                || drop.Type is not { Quest: null, Class: MapDevice.MapClass or MapDevice.MapKeyClass }
                || rng.Next(100) >= chance)
                return [drop];
            MirageMod.Log($"{CharacterName(player)}: {drop.Type.Id} dropped as an Empowered Mirage map from an Astral-touched map boss");
            return [drop with { Item = item with { Mods = [.. item.Mods, enchant.Roll(ModSection.Enchant, rng)] } }];
        });
    }

    /// <summary>The copy's stats keep the whole-map stat explicitly when its source is an Empowered Mirage map.</summary>
    public static Dictionary<uint, int> WithEmpowered(IReadOnlyDictionary<uint, int>? source, Dictionary<uint, int> copy)
    {
        if (Empowered(source)) copy[MirageData.StatOverrun] = Math.Max(1, copy.GetValueOrDefault(MirageData.StatOverrun));
        return copy;
    }
}
