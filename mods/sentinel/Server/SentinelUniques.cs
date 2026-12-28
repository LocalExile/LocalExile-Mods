using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace GameServer.Mods.Sentinel;

/// <summary>
/// The 17 unique Sentinels of 3.18.0 (poewiki "List of unique sentinels"). The client has their names (Words wordlist 6),
/// their art (ItemVisualIdentity UniqueSentinel*) and their mods (Mods SentinelDrone*Unique*), but not which belong
/// together: that is listed here, the art from each item's icon (poedb). They are kept out of the general unique pool
/// (drop weight 0) and drop only as Sentinel rewards (<see cref="Roll"/>).
/// </summary>
internal static class SentinelUniques
{
    const string Cosmic = "Metadata/Items/Sentinel/SentinelUniqueMapBossC1";

    /// <summary>Ours: GGG did not publish how often a Sentinel reward is a unique one.</summary>
    internal const double RewardChance = 0.03;

    // The client resolves FlavourText from its own localized FlavourText.dat; the server never renders this field.
    static string Flavor(string en, string zh) => en;

    /// <summary>A Cosmic Apex Sentinel's reward: one of these, rolled when it drops.</summary>
    static readonly string[] TagDrops =
    [
        "SentinelDroneTagDropsCurrencyRewardsUnique1", "SentinelDroneTagDropsSentinelRewardsUnique1",
        "SentinelDroneTagDropsDivinationCardsRewardsUnique1", "SentinelDroneTagDropsScarabsRewardsUnique1",
        "SentinelDroneTagDropsUniquesRewardsUnique1", "SentinelDroneTagDropsMapsRewardsUnique1",
        "SentinelDroneTagDropsFragmentsRewardsUnique1",
    ];

    /// <summary>The Benefactor's auras: five of these.</summary>
    static readonly string[] Auras =
    [
        "SentinelDroneAngerAuraUnique1", "SentinelDroneDeterminationAuraUnique1", "SentinelDroneFireResistAuraUnique1",
        "SentinelDronePurityAuraUnique1", "SentinelDroneHatredAuraUnique1", "SentinelDroneGraceAuraUnique1",
        "SentinelDroneColdReistAuraUnique1", "SentinelDroneHasteAuraUnique1", "SentinelDroneWrathAuraUnique1",
        "SentinelDroneDisciplineAuraUnique1", "SentinelDroneLightningResistAuraUnique1",
        "SentinelDroneZealotryAuraUnique1", "SentinelDroneMalevolenceAuraUnique1",
    ];

    /// <summary>A unique and the area level it drops from (its base's drop level).</summary>
    internal sealed record Entry(UniqueCatalog.Definition Definition, int Level);

    static Entry Unique(string name, string baseId, int level, string visual, string flavour, params string[] mods) =>
        new(new(name, baseId, mods) { VisualIdentityId = visual, FlavourText = flavour, DropWeight = 0 }, level);

    /// <summary>A Cosmic Apex Sentinel: it empowers only one map boss, which drops a number of one reward type.</summary>
    static Entry Boss(string name, int target, string visual, string flavour) =>
        Unique(name, Cosmic, 75, visual, flavour, $"SentinelDroneTagSpecificUnique{target}", "SentinelDroneDestroyOnTag",
            "SentinelDroneTagMapQuantityAppliesToRewards") is var entry
            ? entry with { Definition = entry.Definition with { RollGroups = [new(1, TagDrops)] } }
            : entry;

    internal static Entry[] BuildAll() =>
    [
        Unique("Escalation", "Metadata/Items/Sentinel/SentinelA4", 38, "UniqueSentinel7_",
            Flavor("A life without risk is no life at all.", "毫无风险的人生，根本算不上人生。"),
            "SentinelDroneAdditionalTagsUnique2", "SentinelDroneEmpowermentPerMonsterTaggedUnique1",
            "SentinelDroneRewardChancePerMonsterTaggedUnique1"),
        Unique("The Hollow-Eyed Skull", "Metadata/Items/Sentinel/SentinelA5", 58, "UniqueSentinel1",
            Flavor("Destruction incarnate leaves a bitter aftertaste\nas one soul is imbued with remnants of another,\nand the earth is salted by rivers of blood.", "毁灭的化身总会留下苦涩的余韵，\n当一个灵魂被注入另一个灵魂的残迹，\n大地便被条条血河浸染。"),
            "SentinelDroneAdditionalTagsUnique3", "SentinelDroneGrantModsToKillerUnique1"),
        Unique("The Megalomaniac", "Metadata/Items/Sentinel/SentinelA2", 5, "UniqueSentinel4",
            Flavor("In the wake of tyranny,\nThe battlefields have been left barren.", "暴政过后，\n战场只余一片荒芜。"),
            "SentinelDroneIncreasedDurationUnique1", "SentinelDroneAdditionalTagsUnique1", "SentinelDroneNoDropsUnique1",
            "SentinelDroneCannotAddRewardsUnique1", "SentinelDroneExperienceIncreaseUnique1"),
        Unique("The Infested", "Metadata/Items/Sentinel/SentinelA6", 67, "UniqueSentinel11",
            Flavor("Mechanisms gone awry, circuitry in flux.\nThis experiment became something truly perverse.", "机械失控，回路紊乱。\n这项实验最终化作了真正扭曲的造物。"),
            "SentinelDroneSpawnWormsUnique1"),
        Unique("The Benefactor", "Metadata/Items/Sentinel/SentinelA3", 59, "UniqueSentinel9",
            Flavor("Otherworldly incantations echo across the battlefield,\nAnd the warrior readies his blade.", "异界的咒语在战场上空回荡，\n战士握紧了手中的利刃。"),
            "SentinelDroneCannotTagEnemiesUnique1") is var benefactor
            ? benefactor with { Definition = benefactor.Definition with { RollGroups = [new(5, Auras)] } }
            : benefactor,
        Unique("The Arbiter", "Metadata/Items/Sentinel/SentinelB3", 54, "UniqueSentinel8",
            Flavor("On judgement day, only those who are worthy will survive.", "审判之日，唯有配得上活下去的人才能幸存。"),
            "SentinelDroneEmpowermentUnique1", "SentinelDroneLocalChargeUnique1", "SentinelDroneIncreasedTagsUnique1",
            "SentinelDroneRewardChanceUnique1"),
        Unique("The Basilisk", "Metadata/Items/Sentinel/SentinelB4", 80, "UniqueSentinel2",
            Flavor("Alone among the powers of artifice, there is one against\nwhich the horrors of Wraeclast have never adapted.", "在一切机巧造物之中，唯有这一种力量，\n是瓦尔克拉斯的种种恐怖从未能适应过的。"),
            "SentinelDronePetrifyTaggedMonstersUnique1"),
        Unique("The Torturer", "Metadata/Items/Sentinel/SentinelB5", 68, "UniqueSentinel12",
            Flavor("Torture something enough, and you just might force a reaction.", "只要折磨得够久，总能逼出一点反应。"),
            "SentinelDroneLocalChargeUnique2", "SentinelDroneUpgradeToRareChanceUnique1"),
        Unique("The Ancient Angler", "Metadata/Items/Sentinel/SentinelC4", 58, "UniqueSentinel6",
            Flavor("Under clouds of black beset by crimson lightning, we sailed stormy seas of poison and disease. Only one light shone in that darkness; only one Flame to keep hope alive.", "在赤红闪电撕裂的乌云之下，我们航行于充满毒与病的风暴之海。那片黑暗中唯有一道光亮，唯有一簇火焰，让希望得以延续。"),
            "SentinelDroneCleanseFishUnique1", "SentinelDronePurifyWaterUnique1"),
        Boss("The Angel of Vengeance", 1, "UniqueSentinel3_",
            Flavor("She stands grim, wreathed in flame, awaiting the crusader's call.", "她神色冷峻，周身缠绕烈焰，静候着十字军的召唤。")),
        Boss("The Narcissist", 2, "UniqueSentinel3b",
            Flavor("Knowing the human body to harbour infinite potential,\nshe endowed her subjects with the most potent forces at her disposal,\nstriving invariably for improvement.", "深知人体蕴藏无限潜能，\n她将手中最强的力量赋予自己的子民，\n一心只求更臻完善。")),
        Boss("The Epiphany", 3, "UniqueSentinel3c",
            Flavor("Some artists wait a lifetime for inspiration. He waited for five.", "有些艺术家为灵感苦等一生。而他，等了五次。")),
        Boss("The Depraved", 4, "UniqueSentinel3d",
            Flavor("Even after she harvested their tongues, they were still able to scream.", "即使她割下了他们的舌头，他们依然能够发出惨叫。")),
        Boss("The Twisted Trinity", 5, "UniqueSentinel3e",
            Flavor("This grotesque conglomerate is truly an abomination to behold.\nYou feel a strange sense of déjà vu when you gaze upon its hideous visage...", "这畸形的聚合体，看上去实在令人作呕。\n当你凝视它那丑陋的面容时，竟会生出一种莫名的既视感……")),
        Boss("The Raging Inferno", 6, "UniqueSentinel3f",
            Flavor("A fiery horror from a distant plane of existence,\nit feasts upon the charred corpses subsumed by lava pits.\nDon't fall in...", "来自遥远位面的烈火恐魔，\n以熔岩坑中吞噬的焦尸为食。\n千万别掉下去……")),
        Boss("The Unbridled Tempest", 7, "UniqueSentinel3g", Flavor("Lightning always strikes twice.", "闪电总会劈下两次。")),
        Boss("Insomnia", 8, "UniqueSentinel3h_",
            Flavor("He feeds on the nightmares of the Atlas' denizens.\nIf you fall asleep in the Atlas, he'll be waiting...", "他以异界图鉴居民们的噩梦为食。\n若你在异界图鉴中睡去，他会在那里等着你……")),
    ];

    static Entry[]? all;
    internal static void Clear() => Volatile.Write(ref all, null);
    internal static Entry[] All
    {
        get
        {
            var current = Volatile.Read(ref all);
            if (current is not null) return current;
            var built = BuildAll();
            return Interlocked.CompareExchange(ref all, built, null) ?? built;
        }
    }

    /// <summary>Adds the uniques to the catalogue until the mod unloads, out of the general drop pool.</summary>
    internal static void Register(string owner, IModuleContext module)
    {
        foreach (var entry in All)
            module.Lifetime.Own(UniqueCatalog.RegisterOverlay(owner, entry.Definition, dropWeight: 0, ruthlessDropWeight: 0));
    }

    /// <summary>A unique Sentinel that drops in an area of this level, with full charge, or null when none does.</summary>
    internal static Item? Roll(Player player, int level, Random rng)
    {
        var candidates = All.Where(e => e.Level <= level).ToArray();
        if (candidates.Length == 0) return null;
        var definition = candidates[rng.Next(candidates.Length)].Definition with { ItemLevel = (byte)Math.Clamp(level, 1, 100) };
        return Create(player, definition, rng);
    }

    /// <summary>The unique's item with full charge, unidentified as Sentinels drop.</summary>
    internal static Item? Create(Player player, UniqueCatalog.Definition definition, Random rng)
    {
        if (UniquesFor(player).Create(definition, rng) is not { } item) return null;
        var catalog = ItemsFor(player);
        if (SentinelItems.DroneOf(catalog, item) is not { } drone) return null;
        int max = SentinelItems.MaxCharges(item, catalog.Mods, drone);
        return SentinelItems.WithCharges(item, max, max) with { Identified = false };
    }
}
