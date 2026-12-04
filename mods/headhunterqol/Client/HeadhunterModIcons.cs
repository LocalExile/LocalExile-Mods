namespace LocalExile.Mods.HeadhunterQoL.Client;

/// <summary>
/// Maps stolen monster modifier Ids to a compact pool of native PoE 3.29 <c>Art/2DArt/UIImages/...</c> sprites.
/// Sharing slots by distinct sprite (instead of one nested pair of Frames per modifier) keeps the panel's
/// native UI control count ~6x smaller so opening Alt+H in a map has minimal frame-time impact.
/// </summary>
internal static class HeadhunterModIcons
{
    public const int IconSize = 29;

    const string FallbackSprite = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/LethalRareMonsters";

    const string EssenceSprite = "Art/2DArt/UIImages/InGame/Lake/LakeTileIconEssences";
    const string CorruptedEssenceSprite = "Art/2DArt/UIImages/InGame/EssenceCube";

    // Essence colour tints (multiplicative RGB tint on the native Essence UIImages sprite).
    const string TintFire = "rgb( 255, 110, 65 )";       // Anger, Rage, Anguish, Hysteria
    const string TintCold = "rgb( 90, 210, 255 )";       // Hatred, Sorrow, Suffering, Spite
    const string TintLightning = "rgb( 255, 225, 85 )";  // Wrath, Torment, Zeal, Insanity
    const string TintChaos = "rgb( 195, 115, 255 )";     // Woe, Envy, Misery, Dread, Delirium
    const string TintGreen = "rgb( 95, 235, 125 )";      // Greed, Fear, Doubt, Loathing
    const string TintSteel = "rgb( 245, 215, 165 )";     // Contempt, Scorn, Desolation
    const string TintCorrupt = "rgb( 255, 75, 115 )";    // Horror, Remnant of Corruption

    readonly record struct PoolKey(string Sprite, string? Tint);

    // Sprites shared by several common modifiers get 2+ pool slots so multiple visible rows can display them at once.
    static readonly Dictionary<string, int> MultiSlotSprites = new(StringComparer.Ordinal)
    {
        ["Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower"] = 2,
        ["Art/2DArt/UIImages/InGame/Ultimatum/Icons/FrostInfection"] = 2,
        ["Art/2DArt/UIImages/InGame/Ultimatum/Icons/StormcallerRunes"] = 2,
        ["Art/2DArt/UIImages/InGame/Ultimatum/Icons/ChokingMiasma"] = 2,
        ["Art/2DArt/UIImages/InGame/Ultimatum/Icons/EscalatingMonsterSpeed"] = 2,
        ["Art/2DArt/UIImages/InGame/Ultimatum/Icons/ShieldingMonsters"] = 2,
        ["Art/2DArt/UIImages/InGame/Ultimatum/Icons/Revenant"] = 2,
        ["Art/2DArt/UIImages/InGame/Ultimatum/Icons/RestlessDead"] = 2,
        ["Art/2DArt/UIImages/InGame/Lake/LakeTileIconTormentedSpirits"] = 3,
        ["Art/2DArt/UIImages/InGame/Lake/LakeTileIconDelirium"] = 3,
    };

    static readonly Dictionary<string, string> SpriteByModId = new(StringComparer.Ordinal)
    {
        // God-touched / special
        ["MonsterModAbberathTouched"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModArakaaliTouched"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ChokingMiasma",
        ["MonsterModBrineKingTouched"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/FrostInfection",
        ["MonsterModInnocenceTouched"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/PrismaticMonsters",
        ["MonsterModKitavaTouched"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/BloodAltar",
        ["MonsterModLunarisTouched"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/FrostInfection",
        ["MonsterModShakariTouched"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ChokingMiasma",
        ["MonsterModSolarisTouched"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModTukohamaTouched"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/PhysicalTotem",
        ["MonsterModUberMapShaperTouched"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/EncounterDaemonEffect",

        // Auras & speed
        ["MonsterModSpeedAura"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseFiendishWingsIcon",
        ["MonsterModAttackCastMovementSpeed"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/EscalatingMonsterSpeed",
        ["MonsterModAccuracyAndCritAura"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/PreciseMonsters",
        ["MonsterModEnergyShieldAura"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ShieldingMonsters",
        ["MonsterModPhysicalDamageAura"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseHonedClawsIcon",
        ["MonsterModHealingAura"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonFountainOfYouthIcon",
        ["MonsterModHinderAura"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/HinderingFlasks",
        ["MonsterModManaSiphonAura"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/LightningDamageFromMana",
        ["MonsterModPreventRecoveryAura"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ReducedRecovery",
        ["MonsterModRemoveFlaskChargeAura"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/LimitedFlasks",
        ["MonsterModTemporalAura"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/BuffsExpireFaster",

        // Offensive, crit & projectiles
        ["MonsterModAlwaysCrit"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonAssassinsBladeIcon",
        ["MonsterModIncreasedCriticalStrikeChance"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/DeadlyMonsters",
        ["MonsterModIncreasedAccuracy"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonAllSeeingEyeIcon",
        ["MonsterModAdditionalChain"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseChainOfBindingIcon",
        ["MonsterModAdditionalProjectiles"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ScatteredProjectiles",
        ["MonsterModProjectilesGainDamage"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseSharpenedArrowheadIcon",
        ["MonsterModAreaOfEffect"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseAnomalyAttractorIcon",
        ["MonsterModSkillRepeat"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonMirrorOfFortuneIcon",
        ["MonsterModBerserker"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/EscalatingDamageTaken",
        ["MonsterModFrenzied"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/EscalatingDamageTaken",
        ["MonsterModOverwhelmPDR"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseShatteredShieldIcon",
        ["MonsterModDamagePerMissingLife"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseGhastlyScytheIcon",
        ["MonsterModDamageTypeCycling"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/PrismaticMonsters",
        ["MonsterModExtraFireDamage"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModExtraColdDamage"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/FrostInfection",
        ["MonsterModExtraLightningDamage"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/StormcallerRunes",
        ["MonsterModExtraChaosDamage"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ChaoticTouch",
        ["MonsterModExtraElementalDamage"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/PrismaticMonsters",

        // Ailments & on-hit
        ["MonsterModApplyIgnite"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModApplyFreeze"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/FrostInfection",
        ["MonsterModApplyShock"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/StormcallerRunes",
        ["MonsterModApplyBleed"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseHaemorrhageIcon",
        ["MonsterModApplyPoison"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CursePoisonedWaterIcon",
        ["MonsterModApplyBlind"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseTatteredBlindfoldIcon",
        ["MonsterModApplyStun"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseRustedMalletIcon",
        ["MonsterModApplyRandomMark"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseMarkOfTerrorIcon",
        ["MonsterModCorruptedBlood"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/BloodAltar",
        ["MonsterModGraspingVines"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/QuicksandDemonModifier",
        ["MonsterModRemoveChargesOnHit"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/SiphonedCharges",

        // Charges
        ["MonsterModEnduranceChargeGain"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonImperialSealIcon",
        ["MonsterModFrenzyChargeGain"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonAdrenalineVialIcon",
        ["MonsterModPowerChargeGain"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonGlowOrbIcon",
        ["MonsterModGainCharges"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/SiphoningMonsters",

        // Defences, resistances & recovery
        ["MonsterModResistantToFire"] = "Art/2DArt/UIImages/InGame/MonsterResistanceIconFire",
        ["MonsterModResistantToCold"] = "Art/2DArt/UIImages/InGame/MonsterResistanceIconCold",
        ["MonsterModResistantToLightning"] = "Art/2DArt/UIImages/InGame/MonsterResistanceIconLightning",
        ["MonsterModResistantToChaos"] = "Art/2DArt/UIImages/InGame/MonsterResistanceIconChaos",
        ["MonsterModSpellResistant"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ResistantMonsters",
        ["MonsterModPhysicalDamageReduction"] = "Art/2DArt/UIImages/InGame/MonsterResistanceIconHighArmour",
        ["MonsterModAttackBlock"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonArcaneAegisIcon",
        ["MonsterModIncreasedEvasionRating"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/DexterousMonsters",
        ["MonsterModIncreasedLife"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonSanguineVialIcon",
        ["MonsterModLifeRegeneration"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonFountainOfYouthIcon",
        ["MonsterModDamageLeechedAsLife"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseHungryFangsIcon",
        ["MonsterModCannotLeech"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ReducedRecovery",
        ["MonsterModFasterStartOfEnergyShield"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ShieldingMonsters",
        ["MonsterModEnergyShieldStunNova"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseAccursedPrismIcon",
        ["MonsterModCannotBeSlowed"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonHareFootIcon",
        ["MonsterModCannotBeStunned"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/UnstoppableMonsters",
        ["MonsterModNoExtraDamageFromCrits"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/UnluckyCrits",
        ["MonsterModHexproof"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseOrbOfNegationIcon",
        ["MonsterModReflectHexes"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/CurseAilmentReflection",
        ["MonsterModReflectNonDamagingAilments"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/CurseAilmentReflection",
        ["MonsterModMagmaBarrier"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModBenevolentGuardian"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ProtectMechanicIcon",

        // Ground effects
        ["MonsterModConsecratedGround"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonHolyWaterIcon",
        ["MonsterModBurningGroundOnDeath"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModBurningGroundOnDeathSanctum"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModBurningGroundTrail"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModChilledGroundOnDeath"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/FrostInfection",
        ["MonsterModChilledGroundTrail"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/FrostInfection",
        ["MonsterModShockedGroundOnDeath"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/StormcallerRunes",
        ["MonsterModShockedGroundTrail"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/StormcallerRunes",

        // Iconic nemesis / archnemesis mechanics
        ["MonsterModSoulEater"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Revenant",
        ["MonsterModShroudWalker"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseBlackSmokeIcon",
        ["MonsterModStormHerald"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/StormcallerRunes",
        ["MonsterModVolatileFlameblood"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModToxicVolatiles"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ChokingMiasma",
        ["MonsterModToxicVolatilesSanctum"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ChokingMiasma",
        ["MonsterModExplodingCrystals"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonCrystalShardIcon",
        ["MonsterModIcePrison"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/FrostInfection",
        ["MonsterModFireMortar"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModFlameBeacon"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModFrostBeacon"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/FrostInfection",
        ["MonsterModLightningBeacon"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/StormcallerRunes",
        ["MonsterModInfernoBolt"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        ["MonsterModSnowBolt"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/FrostInfection",
        ["MonsterModLightningMirage"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/StormcallerRunes",
        ["MonsterModMirrorImage"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/BoonSacredMirrorIcon",
        ["MonsterModDetonateCorpses"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/GraveyardDemonModifier",
        ["MonsterModFinalGasp"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseDemonicSkullIcon",
        ["MonsterModSoulConduit"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseUnholyUrnIcon",
        ["MonsterModUnionOfSouls"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Revenant",
        ["MonsterModSpiritWalkers"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/RestlessDead",
        ["MonsterModAstralDaemon"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/EncounterDaemonEffect",
        ["MonsterModFleeing"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseLiquidCowardiceIcon",

        // Minions, totems & effigies
        ["MonsterModSkeletonZombieSummons"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/RestlessDead",
        ["MonsterModRevivesMinions"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/RestlessDead",
        ["MonsterModStrongerMinions"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/SharedAuras",
        ["MonsterModEmpoweringMinions"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/SharedAuras",
        ["MonsterModHeraldingMinionTotems"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ElementalTotem",
        ["MonsterModHexingEffigy"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseGargoyleTotemIcon",
        ["MonsterModSummonEffigy"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseVoodooDollIcon",
        ["MonsterModTreantHorde"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/QuicksandDemonModifier",

        // Gauntlet & Divination MonsterMods (reusing existing pool sprites -> 0 extra UI controls)
        ["MonsterModArakaaliTouchedGauntlet"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ChokingMiasma",
        ["MonsterModLightningMirageGauntlet"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/StormcallerRunes",
        ["MonsterModManaSiphonAuraGauntlet"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/LightningDamageFromMana",
        ["MonsterModPreventRecoveryAuraGauntlet"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ReducedRecovery",
        ["MonsterModShroudWalkerGauntlet"] = "Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseBlackSmokeIcon",
        ["MonsterModTemporalAuraGauntlet"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/BuffsExpireFaster",
        ["MonsterModDivinationTouched1"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ChaoticTouch",
        ["MonsterModDivinationTouched2"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ChaoticTouch",
        ["MonsterModDivinationTouched3"] = "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ChaoticTouch",

        // Tormented Spirit Grip modifiers (official PoE Tormented Spirit ghost icon)
        ["TormentPossessed"] = "Art/2DArt/UIImages/InGame/Lake/LakeTileIconTormentedSpirits",
        ["TormentPossessedFairgravesMapBoss"] = "Art/2DArt/UIImages/InGame/Lake/LakeTileIconTormentedSpirits",
        ["TormentHauntedMonsterRogue2"] = "Art/2DArt/UIImages/InGame/Lake/LakeTileIconTormentedSpirits",
        ["TormentHauntedSmuggler"] = "Art/2DArt/UIImages/InGame/Lake/LakeTileIconTormentedSpirits",

        // Delirium monster modifiers (official PoE Delirium icon)
        ["MonsterAfflictionRareCold1_"] = "Art/2DArt/UIImages/InGame/Lake/LakeTileIconDelirium",

        // Wildwood Wisps (official PoE Yellow / Purple / Blue Azmeri Dust Wisp icons)
        ["AzmeriDustWarden"] = "Art/2DArt/UIImages/InGame/Azmeri/WardenDustSymbol",
        ["AzmeriDustWardenForest"] = "Art/2DArt/UIImages/InGame/Azmeri/WardenDustSymbol",
        ["AzmeriDustVoodooShaman"] = "Art/2DArt/UIImages/InGame/Azmeri/VoodooShamanDustSymbol",
        ["AzmeriDustVoodooShamanForest"] = "Art/2DArt/UIImages/InGame/Azmeri/VoodooShamanDustSymbol",
        ["AzmeriDustPrimalist"] = "Art/2DArt/UIImages/InGame/Azmeri/PrimalistDustSymbol",
        ["AzmeriDustPrimalistForest"] = "Art/2DArt/UIImages/InGame/Azmeri/PrimalistDustSymbol",
    };

    static readonly PoolKey[] PoolSlots;
    static readonly Dictionary<PoolKey, (int Start, int Count)> RangeByKey;
    static readonly (int Start, int Count) FallbackRange;

    static HeadhunterModIcons()
    {
        var list = new List<PoolKey>(96);
        var map = new Dictionary<PoolKey, (int Start, int Count)>();

        void Register(PoolKey key, int count)
        {
            if (map.ContainsKey(key)) return;
            map[key] = (list.Count, count);
            for (int c = 0; c < count; c++) list.Add(key);
        }

        foreach (string sprite in SpriteByModId.Values)
            Register(new PoolKey(sprite, null), MultiSlotSprites.GetValueOrDefault(sprite, 1));

        // 7 colour-coded Essence pool groups (2 slots each) so multiple Essences show their real colours simultaneously.
        Register(new PoolKey(EssenceSprite, TintFire), 2);
        Register(new PoolKey(EssenceSprite, TintCold), 2);
        Register(new PoolKey(EssenceSprite, TintLightning), 2);
        Register(new PoolKey(EssenceSprite, TintChaos), 2);
        Register(new PoolKey(EssenceSprite, TintGreen), 2);
        Register(new PoolKey(EssenceSprite, TintSteel), 2);
        Register(new PoolKey(CorruptedEssenceSprite, TintCorrupt), 2);
        Register(new PoolKey(CorruptedEssenceSprite, TintFire), 1);
        Register(new PoolKey(CorruptedEssenceSprite, TintLightning), 1);
        Register(new PoolKey(CorruptedEssenceSprite, TintChaos), 1);

        FallbackRange = (list.Count, 3);
        for (int c = 0; c < FallbackRange.Count; c++) list.Add(new PoolKey(FallbackSprite, null));

        PoolSlots = [.. list];
        RangeByKey = map;
    }

    public static int TotalSlots => PoolSlots.Length;

    public static string SpriteAt(int slot) =>
        slot >= 0 && slot < PoolSlots.Length ? PoolSlots[slot].Sprite : FallbackSprite;

    public static string? TintAt(int slot) =>
        slot >= 0 && slot < PoolSlots.Length ? PoolSlots[slot].Tint : null;

    /// <summary>Allocates a free pool slot for <paramref name="modId"/> not already in <paramref name="used"/>.</summary>
    public static int RentSlot(string modId, ReadOnlySpan<int> used)
    {
        PoolKey? key = SpriteByModId.TryGetValue(modId, out string? sprite)
            ? new PoolKey(sprite, null)
            : ResolveCategoryKey(modId);

        if (key is { } k && RangeByKey.TryGetValue(k, out var range))
        {
            for (int s = range.Start; s < range.Start + range.Count; s++)
            {
                if (!used.Contains(s)) return s;
            }
        }

        for (int s = FallbackRange.Start; s < FallbackRange.Start + FallbackRange.Count; s++)
        {
            if (!used.Contains(s)) return s;
        }

        return -1;
    }

    static PoolKey? ResolveCategoryKey(string modId)
    {
        if (modId.StartsWith("RemnantOfCorruption", StringComparison.Ordinal)
            || modId.Equals("EssenceFleshmonsterSummonedOnDeath", StringComparison.Ordinal))
            return new PoolKey(CorruptedEssenceSprite, TintCorrupt);

        if (modId.StartsWith("DecayOnHitEssenceMonster", StringComparison.Ordinal)
            || modId.Equals("EssenceDaemonDelirium1", StringComparison.Ordinal))
            return new PoolKey(CorruptedEssenceSprite, TintChaos);

        if (modId.StartsWith("EssenceHorrorCharges", StringComparison.Ordinal)
            || modId.Equals("EssenceDaemonHorror1", StringComparison.Ordinal))
            return new PoolKey(CorruptedEssenceSprite, TintCorrupt);

        if (modId.Equals("EssenceDaemonHysteria1", StringComparison.Ordinal))
            return new PoolKey(CorruptedEssenceSprite, TintFire);

        if (modId.Equals("EssenceDaemonInsanity1", StringComparison.Ordinal))
            return new PoolKey(CorruptedEssenceSprite, TintLightning);

        if (modId.StartsWith("Essence", StringComparison.Ordinal))
        {
            if (modId.Contains("Corrupt", StringComparison.Ordinal))
                return new PoolKey(CorruptedEssenceSprite, TintCorrupt);

            // Fire essences: Anger, Rage, Anguish, Enrage
            if (modId.Contains("Fire", StringComparison.Ordinal)
                || modId.Contains("Enrage", StringComparison.Ordinal)
                || modId.StartsWith("EssenceElementalSummonedOnDeath", StringComparison.Ordinal))
                return new PoolKey(EssenceSprite, TintFire);

            // Cold essences: Hatred, Sorrow, Suffering, Spite
            if (modId.Contains("Cold", StringComparison.Ordinal)
                || modId.Contains("Arctic", StringComparison.Ordinal)
                || modId.Contains("Vortex", StringComparison.Ordinal))
                return new PoolKey(EssenceSprite, TintCold);

            // Lightning essences: Wrath, Torment, Zeal, Spite (shocked ground)
            if (modId.Contains("Lightning", StringComparison.Ordinal)
                || modId.Contains("Shocked", StringComparison.Ordinal)
                || modId.Contains("SpeedDodge", StringComparison.Ordinal))
                return new PoolKey(EssenceSprite, TintLightning);

            // Purple/Chaos essences: Woe, Envy, Misery, Dread
            if (modId.Contains("Chaos", StringComparison.Ordinal)
                || modId.Contains("LivingCrystal", StringComparison.Ordinal)
                || modId.Contains("Grab", StringComparison.Ordinal))
                return new PoolKey(EssenceSprite, TintChaos);

            // Green essences: Greed, Fear, Doubt, Loathing
            if (modId.Contains("BloodProjectile", StringComparison.Ordinal)
                || modId.Contains("SummonGhost", StringComparison.Ordinal)
                || modId.Contains("Spiders", StringComparison.Ordinal)
                || modId.Contains("AlternatingBuffsDamage", StringComparison.Ordinal))
                return new PoolKey(EssenceSprite, TintGreen);

            // Steel/Warm gold essences: Contempt, Scorn, Desolation, Essence Power
            return new PoolKey(EssenceSprite, TintSteel);
        }

        if (modId.StartsWith("Torment", StringComparison.Ordinal))
            return new PoolKey("Art/2DArt/UIImages/InGame/Lake/LakeTileIconTormentedSpirits", null);

        if (modId.StartsWith("MonsterAffliction", StringComparison.Ordinal))
            return new PoolKey("Art/2DArt/UIImages/InGame/Lake/LakeTileIconDelirium", null);

        return null;
    }
}
