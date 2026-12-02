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

    // Sprites shared by several common modifiers get 2 pool slots so two visible rows can both display them.
    static readonly HashSet<string> DualSlotSprites = new(StringComparer.Ordinal)
    {
        "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Flamethrower",
        "Art/2DArt/UIImages/InGame/Ultimatum/Icons/FrostInfection",
        "Art/2DArt/UIImages/InGame/Ultimatum/Icons/StormcallerRunes",
        "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ChokingMiasma",
        "Art/2DArt/UIImages/InGame/Ultimatum/Icons/EscalatingMonsterSpeed",
        "Art/2DArt/UIImages/InGame/Ultimatum/Icons/ShieldingMonsters",
        "Art/2DArt/UIImages/InGame/Ultimatum/Icons/Revenant",
        "Art/2DArt/UIImages/InGame/Ultimatum/Icons/RestlessDead",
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
    };

    static readonly string[] PoolSprites;
    static readonly Dictionary<string, (int Start, int Count)> RangeBySprite;
    static readonly (int Start, int Count) FallbackRange;

    static HeadhunterModIcons()
    {
        var list = new List<string>(64);
        var map = new Dictionary<string, (int Start, int Count)>(StringComparer.Ordinal);

        foreach (string sprite in SpriteByModId.Values)
        {
            if (map.ContainsKey(sprite)) continue;
            int count = DualSlotSprites.Contains(sprite) ? 2 : 1;
            map[sprite] = (list.Count, count);
            for (int c = 0; c < count; c++) list.Add(sprite);
        }

        FallbackRange = (list.Count, 3);
        for (int c = 0; c < FallbackRange.Count; c++) list.Add(FallbackSprite);

        PoolSprites = [.. list];
        RangeBySprite = map;
    }

    public static int TotalSlots => PoolSprites.Length;

    public static string SpriteAt(int slot) =>
        slot >= 0 && slot < PoolSprites.Length ? PoolSprites[slot] : FallbackSprite;

    /// <summary>Allocates a free pool slot for <paramref name="modId"/> not already in <paramref name="used"/>.</summary>
    public static int RentSlot(string modId, ReadOnlySpan<int> used)
    {
        if (SpriteByModId.TryGetValue(modId, out string? sprite) && RangeBySprite.TryGetValue(sprite, out var range))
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
}
