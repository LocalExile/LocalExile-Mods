using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.Mirage;

/// <summary>
/// The Afarud of a Mirage (poewiki Mirage: "Mirage areas also contain several Afarud monster packs that can drop Afarud
/// uniques or Restored Maraketh uniques"), and 3.30.0's "Restored Maraketh Unique items have a chance to drop from
/// Astral monsters or Ridan within a Mirage". Fleshrender and Skysunder are Ridan's alone (their item pages and his). The
/// chances are estimates: the wiki publishes none.
/// </summary>
static class MirageAfarud
{
    public const int MaxPacks = 12;

    /// <summary>MonsterPacks 3141 and 3142: Afarud Shieldbearers and Bladedancers.</summary>
    public static readonly string[] Packs = ["FaridunOverworldHumanShieldPack", "FaridunOverworldHumanDaggerPack"];

    const int Shieldbearer = 10548, Bladedancer = 10543, AstralWarden = 10507;
    public const int Ridan = 10489;      // Metadata/Monsters/FaridunLeague/FaridunWildBoss/FaridunWildBoss

    /// <summary>The tainted uniques the Afarud carry.</summary>
    public static readonly string[] Afarud = ["Fleshrender", "Khatal's Weeping", "Saresh's Darkness", "The Bane of Hope", "The Desecrated Chalice"];

    /// <summary>Their restored originals, from the Mirage's Astral monsters and Ridan, in the same order (the pairs of
    /// the Coins of Restoration and Desecration).</summary>
    public static readonly string[] Restored = ["Skysunder", "Khatal's Geyser", "Solerai's Radiance", "The Flame of Hope", "The Sacred Chalice"];

    /// <summary>MonsterPacks 3145: Ridan (the pack's own boss, always one) and 4 to 8 of his guard.</summary>
    public const string RidanPack = "FaridunOverworldMinibossPack";
    const string BlackBarya = "Metadata/Items/MapFragments/CurrencyFaridunBossKey";

    // The first pair (Fleshrender, Skysunder) drops from Ridan only, the other four from the rest.
    const int RidanPair = 0;
    const double RidanUnique = 0.5;

    static string? shieldId, bladeId, wardenId, ridanId;

    // Looked up again until found: the monster catalog may not be ready at the first kill.
    static void Know()
    {
        shieldId ??= Monsters.Find(Shieldbearer)?.Id;
        bladeId ??= Monsters.Find(Bladedancer)?.Id;
        wardenId ??= Monsters.Find(AstralWarden)?.Id;
        ridanId ??= Monsters.Find(Ridan)?.Id;
    }

    /// <summary>A kill's chance by its rarity (normal, magic, rare, unique).</summary>
    static double Chance(MonsterRarity rarity) => rarity switch
    {
        MonsterRarity.Magic => 0.006,
        MonsterRarity.Rare => 0.03,
        MonsterRarity.Unique => 0.25,
        _ => 0.002,
    };

    /// <summary>
    /// An Afarud's kill (anywhere: the mod brings them, around a captive djinn and in a Mirage) may drop an Afarud unique;
    /// in a Mirage, an Astral monster's (an anomaly's, an Astral Warden's) a Restored Maraketh unique. Ridan, in the map or
    /// its Mirage, always drops The Black Barya and may drop Fleshrender or, in a Mirage only, Skysunder.
    /// </summary>
    /// <param name="astral">The monster came from one of the Mirage's anomalies.</param>
    public static void Drops(DropRoll roll, bool mirage, bool astral)
    {
        if (roll.Cancel) return;
        Know();
        string variety = roll.Monster.VarietyId;
        var rng = Random.Shared;
        if (ridanId is not null && variety == ridanId)
        {
            roll.Items.Add(BlackBarya);
            if (rng.NextDouble() < RidanUnique) Add(roll, mirage && rng.Next(2) == 0 ? Restored[RidanPair] : Afarud[RidanPair]);
            return;
        }
        if (variety == shieldId || variety == bladeId)
        {
            if (rng.NextDouble() < Chance(roll.Monster.Rarity)) Add(roll, Afarud[rng.Next(RidanPair + 1, Afarud.Length)]);
            return;
        }
        if (!mirage) return;
        if ((astral || variety == wardenId) && rng.NextDouble() < Chance(roll.Monster.Rarity))
            Add(roll, Restored[rng.Next(RidanPair + 1, Restored.Length)]);
    }

    static void Add(DropRoll roll, string name)
    {
        roll.Items.Add(name);
        MirageMod.Log($"Mirage: {roll.Monster.Name} drops {name}");
    }
}
