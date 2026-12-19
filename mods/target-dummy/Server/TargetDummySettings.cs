using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace LocalExile.Mods.TargetDummy;

/// <summary>The settings declarations' values, and the profile-to-spawn rules: what a profile's defences become as stats.</summary>
public static class TargetDummySettings
{
    public sealed record Choices(Dictionary<string, Profile> Profiles, int MaxDummies = 20);

    /// <summary>One defence profile. A copyFrom id replaces the typed defences with that variety's game values at the level.</summary>
    public sealed record Profile(int Level, string Rarity, int Life, int FireResistance, int ColdResistance, int LightningResistance,
        int ChaosResistance, int Armour, int Evasion, int DamageTakenPct, string CopyFrom);

    /// <summary>What a profile spawns: the level, rarity, fixed maximum life (null: the game's), the stats that move the dummy's own
    /// values to the profile's, and a line describing the resulting defences.</summary>
    public sealed record Plan(byte Level, MonsterRarity Rarity, uint? Life, IReadOnlyList<(uint Key, int Value)> Stats, string Summary);

    /// <summary>
    /// The dummy's own resistance, armour and evasion (its variety's base at the level) are the starting point, so each
    /// target becomes a stat of the difference: the base is added by the game's own code, and the stat adds to it
    /// (HitMitigation.Resistance + MonsterDefenseDerived.ResFire; MonsterArmourAt's flat; EnemyEvasionAt's flat).
    /// </summary>
    public static Plan Build(string name, Profile p, MonsterCatalog monsters, MonsterCatalog.Variety dummy)
    {
        int level = Math.Clamp(p.Level, 1, 100);
        var source = p.CopyFrom is { Length: > 0 } copy
            ? monsters.Find(copy) ?? throw new ArgumentException($"{name}: copyFrom \"{copy}\" is not a monster in the game data.")
            : null;
        if (!Enum.TryParse(p.Rarity, ignoreCase: true, out MonsterRarity rarity)
            || rarity is not (MonsterRarity.Normal or MonsterRarity.Magic or MonsterRarity.Rare or MonsterRarity.Unique))
            throw new ArgumentException($"{name}: rarity \"{p.Rarity}\" is not normal, magic, rare or unique.");

        var stats = new List<(uint Key, int Value)>();
        int fire = Target(source, monsters, DamageType.Fire, level) ?? p.FireResistance;
        int cold = Target(source, monsters, DamageType.Cold, level) ?? p.ColdResistance;
        int lightning = Target(source, monsters, DamageType.Lightning, level) ?? p.LightningResistance;
        int chaos = Target(source, monsters, DamageType.Chaos, level) ?? p.ChaosResistance;
        Offset(stats, Stat.BaseFireDamageResistancePct, fire, monsters.BaseResistance(dummy, level, DamageType.Fire) ?? 0);
        Offset(stats, Stat.BaseColdDamageResistancePct, cold, monsters.BaseResistance(dummy, level, DamageType.Cold) ?? 0);
        Offset(stats, Stat.BaseLightningDamageResistancePct, lightning, monsters.BaseResistance(dummy, level, DamageType.Lightning) ?? 0);
        Offset(stats, Stat.BaseChaosDamageResistancePct, chaos, monsters.BaseResistance(dummy, level, DamageType.Chaos) ?? 0);

        int armour = source is null ? p.Armour : monsters.BaseArmour(source, level) ?? 0;
        int evasion = source is null ? p.Evasion : monsters.BaseEvasion(source, level) ?? 0;
        Offset(stats, Stat.BasePhysicalDamageReductionRating, armour, monsters.BaseArmour(dummy, level) ?? 0);
        Offset(stats, Stat.BaseEvasionRating, evasion, monsters.BaseEvasion(dummy, level) ?? 0);

        if (p.DamageTakenPct != 0) stats.Add((Stat.DamageTakenPlusPctFinal, p.DamageTakenPct));

        uint? life = p.Life > 0 ? (uint)p.Life
            : source is not null && monsters.BaseLife(source, (byte)level) is int baseLife and > 0 ? (uint)baseLife
            : null;
        string summary = $"level {level}, {rarity.ToString().ToLowerInvariant()}, life {(life is uint l ? l.ToString() : "game default")}, " +
            $"resistances fire {fire}% cold {cold}% lightning {lightning}% chaos {chaos}%, armour {armour}, evasion {evasion}, " +
            $"damage taken {p.DamageTakenPct:+0;-0;0}%" + (source is null ? "" : $", copied from {source.Id}");
        return new Plan((byte)level, rarity, life, stats, summary);
    }

    public static string Describe(string name, Profile p, MonsterCatalog monsters, MonsterCatalog.Variety dummy) =>
        $"{name}: {Build(name, p, monsters, dummy).Summary}";

    static int? Target(MonsterCatalog.Variety? source, MonsterCatalog monsters, DamageType type, int level) =>
        source is null ? null : monsters.BaseResistance(source, level, type) ?? 0;

    static void Offset(List<(uint Key, int Value)> stats, uint key, int target, int own)
    {
        int difference = target - own;
        if (difference != 0) stats.Add((key, difference));
    }
}
