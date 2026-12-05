using System.Text.Json.Nodes;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.AtlasExpansion;

/// <summary>
/// Curated pool of verified real <c>Mods.dat</c> modifiers for the 10-point <b>Crucible of Excitement</b> keystone
/// (available only when <c>excitingitems</c> is installed).
/// <para>
/// Design rules:
/// <list type="bullet">
///   <item>Vanilla Crucible modifiers (<c>WeaponPassiveSkills</c>) always stay the primary/most common pool (~80–85%).</item>
///   <item>Works on Magic, Rare, AND Unique weapons &amp; shields.</item>
///   <item><b>Columns 1–2 (Low Tier):</b> Generic, universally useful, punchy upgrades with no harsh downside.</item>
///   <item><b>Columns 3–4 (Mid–High Tier):</b> Specific, unique, build-defining mechanics (explosions, chains, projectiles, Tailwind, Elusive, Adrenaline, Culling, Double Damage, Fortify, Lucky, +2 Gems, Extra Curse).</item>
///   <item><b>Column 5 (Top / Capstone Tier):</b> Extraordinary, build-warping &amp; Keystone-level powers — the strongest carry a meaningful downside/tradeoff!</item>
/// </list>
/// Every mod ID below is a verified real <c>Mods.dat</c> row with a native <c>HASH16</c> so the game client renders the
/// node natively inside the weapon/shield Crucible Passive Tree UI with full tooltips, names, values, and stats.
/// </para>
/// </summary>
internal static class ExcitingCruciblePool
{
    public sealed record Entry(string ModId, string Label, int MinColumn, int MaxColumn, bool WeaponsOnly = false, bool ShieldsOnly = false);

    /// <summary>Columns 1–2: Generic, strong upgrades useful on almost any build (50 curated mods).</summary>
    static readonly Entry[] LowTier =
    [
        // Life, Recovery & Survivability
        new("SynthesisImplicitPercentLife3", "Increased Maximum Life", 1, 2),
        new("SynthesisImplicitLifeRecoveryRate1", "Increased Life Recovery Rate", 1, 2),
        new("SynthesisImplicitPercentLifeOnKill1_", "Recover % Maximum Life on Kill", 1, 2),
        new("SynthesisImplicitLifeOnHit3", "Life Gained per Enemy Hit", 1, 2),
        new("SynthesisImplicitHighLifeRegen1", "Flat Life Regeneration", 1, 2),
        new("SynthesisImplicitMaximumLifeLeechRate1", "Maximum Total Life Leech Rate", 1, 2),
        new("SynthesisImplicitReducedDamageFromCrits1", "Reduced Extra Damage from Critical Strikes", 1, 2),
        new("SynthesisImplicitReducedDamageTaken2", "Reduced Damage Taken", 1, 2),
        new("V2ReducedDamageFromAreaOfEffectCorrupted", "Reduced Area Damage Taken from Hits", 1, 2),
        new("SynthesisImplicitSelfAilmentDuration1", "Reduced Elemental Ailment Duration on You", 1, 2),
        new("AllResistancesImplicitRing1", "All Elemental Resistances", 1, 2),
        new("ChaosResistImplicitRing1", "Chaos Resistance", 1, 2),
        new("V2IncreasedEnergyShieldCorrupted", "Increased Maximum Energy Shield", 1, 2),
        new("SynthesisImplicitGlobalArmour1", "Increased Global Armour", 1, 2),
        new("SynthesisImplicitGlobalEvasion1", "Increased Global Evasion", 1, 2),
        new("V2AddedArmourWhileStationaryCorrupted1", "Armour while Stationary", 1, 2),
        new("V2AddedEvasionWhileMovingCorrupted1_", "Evasion Rating while Moving", 1, 2),
        new("SynthesisImplicitChanceForDoubleArmour1", "Chance to Double Armour Effect on Hit", 1, 2),
        new("V2DualWieldBlockCorrupted", "Block Attack Damage while Dual Wielding", 1, 2, WeaponsOnly: true),
        new("V2LocalBlockChanceCorrupted", "Additional Chance to Block", 1, 2, ShieldsOnly: true),
        new("V2LocalInreasedBlockChanceCorrupted", "Increased Local Block Chance", 1, 2, ShieldsOnly: true),
        new("V2SpellBlockPercentageCorrupted", "Chance to Block Spell Damage", 1, 2),
        // Speed, Crit, Cost & Utility
        new("V2AttackSpeedCorrupted", "Increased Attack Speed", 1, 2),
        new("IncreasedCastSpeedImplicitRing1", "Increased Cast Speed", 1, 2),
        new("V2CastSpeedCorrupted", "High Increased Cast Speed", 1, 2),
        new("SynthesisImplicitCriticalMultiplier5", "Global Critical Strike Multiplier", 1, 2),
        new("SynthesisImplicitSpellCriticalStrikeChance5_", "Spell Critical Strike Chance", 1, 2),
        new("SynthesisImplicitAdditionalCriticalStrikeChanceWithAttacks1_", "Base Attack Critical Strike Chance", 1, 2, WeaponsOnly: true),
        new("SynthesisImplicitReducedManaCost3", "Reduced Mana Cost of Skills", 1, 2),
        new("V2IncreasedAreaOfEffect1hCorrupted", "Increased Area of Effect", 1, 2),
        new("V2IncreasedDurationCorrupted", "Increased Skill Effect Duration", 1, 2),
        new("V2IncreasedAllAttributesCorrupted", "Increased All Attributes", 1, 2),
        new("V2ChanceToGainOnslaughtOnKillCorrupted_", "Chance to Gain Onslaught on Kill", 1, 2),
        new("SynthesisImplicitPhasingOnKill1__", "Chance to Gain Phasing on Kill", 1, 2),
        new("SynthesisImplicitWeaponRange1", "+1 to Melee Strike Range", 1, 2, WeaponsOnly: true),
        new("V2SocketedDurationGemCorrupted", "+2 to Level of Socketed Duration Gems", 1, 2),
        // Elemental, Penetration, DoT & Trigger Scaling
        new("ElementalDamagePercentImplicitRingRoyale", "Increased Elemental Damage", 1, 2),
        new("V2ElementalDamagePenetrationCorrupted", "Elemental Resistance Penetration", 1, 2),
        new("SynthesisImplicitFirePenetration1", "Fire Resistance Penetration", 1, 2),
        new("SynthesisImplicitColdPenetration1", "Cold Resistance Penetration", 1, 2),
        new("SynthesisImplicitLightningPenetration1", "Lightning Resistance Penetration", 1, 2),
        new("SynthesisImplicitDoubleDamageChanceTwoHand2_", "Chance to Deal Double Damage", 1, 2),
        new("SynthesisImplicitSpellsDoubleDamageChance1__", "Spell Chance to Deal Double Damage", 1, 2),
        new("V2DamageOverTimeMultiplierCorrupted", "Damage over Time Multiplier", 1, 2),
        new("V2IncreasedDamageOverTimeCorrupted_", "Increased Damage over Time", 1, 2),
        new("SynthesisImplicitColdDamageOverTimeMultiplier1", "Cold Damage over Time Multiplier", 1, 2),
        new("SynthesisImplicitChaosDamageOverTimeMultiplier1_", "Chaos Damage over Time Multiplier", 1, 2),
        new("SynthesisImplicitFasterBleedWeapon1", "Bleeding Deals Damage Faster", 1, 2, WeaponsOnly: true),
        new("SynthesisImplicitFasterPoisonWeapon1_", "Poisons Deal Damage Faster", 1, 2, WeaponsOnly: true),
        new("SynthesisImplicitDamageWithTriggeredSpellsWeapon1_", "Increased Triggered Spell Damage", 1, 2),
    ];

    /// <summary>Columns 3–4: Specific, unique, build-defining mechanics (80 curated mods).</summary>
    static readonly Entry[] MidHighTier =
    [
        // Speed, Momentum & Combat Buffs
        new("TailwindOnCriticalStrikeInfluence1", "Tailwind on Critical Strike", 3, 4),
        new("TailwindOnCriticalStrikeInfluenceMaven_", "Elevated Tailwind on Crit", 4, 4),
        new("ElusiveOnCriticalStrikeUnique__1", "Elusive on Critical Strike", 3, 4),
        new("ElusiveOnCriticalStrikeInfluenceMaven", "Elevated Elusive on Crit", 3, 4),
        new("AdrenalineOnKillUnique__1", "Adrenaline on Kill", 3, 4),
        new("AdrenalineOnWardBreakUnique__1", "Gain Adrenaline for 3s when Ward Breaks", 3, 4),
        new("MutatedUniqueGlovesStrDex4AdrenalineOnVaalSkillUse", "Gain Adrenaline for 3s on Vaal Skill Use", 3, 4),
        new("OnslaughtEffectUnique__1", "100% Increased Onslaught Effect", 3, 4),
        new("StrikeSkillsFortifyOnHitUnique__1", "Melee Hits Fortify", 3, 4, WeaponsOnly: true),
        new("CullingStrikeCorrupted", "Culling Strike", 3, 4),
        new("SpellsHaveCullingStrikeUniqueDagger4", "Spells Have Culling Strike", 3, 4),
        // Explosions & Ailment Proliferation
        new("V2PhysicalExplodeCorrupted2H", "Physical Explosion on Kill", 3, 4),
        new("ExplodeOnKillChaosUnique__1", "Chaos Explosion on Kill", 3, 4),
        new("EnemiesExplodeOnDeathUniqueTwoHandMace7", "Fire Explosion on Kill", 3, 4),
        new("ShockedEnemiesExplodeUnique__1_", "Shocked Enemies Explode", 3, 4),
        new("BleedingEnemiesExplodeUnique__1", "Bleeding Enemies Explode", 3, 4),
        new("WarcryCorpseExplosionUnique__1", "Nearby Corpses Explode on Warcry", 3, 4),
        new("WarcryTauntChaosExplosionUnique__1_", "Enemies Taunted by Warcry Explode as Chaos", 3, 4),
        new("EnemiesNearCursesBlindAndExplodeUnique__1", "Cursed Corpses Blind Nearby & Explode on Death", 3, 4),
        new("ZombiesExplodeEnemiesOnHitUniqueSceptre3", "Zombies Explode Enemies on Kill (50% Fire)", 3, 4),
        new("GlobalIgniteProlifUnique__1", "Ignites Proliferate to Nearby Enemies", 3, 4),
        new("ShockProliferationUnique__1", "Shocks Proliferate to Nearby Enemies", 3, 4),
        new("FreezeProliferationUnique__1", "Freezes Proliferate to Nearby Enemies", 3, 4),
        new("MutatedUniqueGlovesDexInt7PoisonSpread", "Poisons Spread to Nearby Enemies on Kill", 3, 4),
        // Projectiles, Chains, Fork & Curses
        new("UniqueSpecialCorruptionAdditionalProjectile", "+1 Additional Projectile", 3, 4),
        new("AdditionalChainUniqueOneHandMace3", "Skills Chain +1 Times", 3, 4),
        new("AttackProjectilesForkUnique__1", "Attack Projectiles Fork", 3, 4, WeaponsOnly: true),
        new("ArrowsAlwaysPierceAfterForkingUnique__1__", "Arrows Always Pierce After Forking", 3, 4, WeaponsOnly: true),
        new("AdditionalCurseOnEnemiesUnique__1", "+1 Additional Curse", 3, 4),
        new("UniqueSpecialCorruptionSocketedGemLevel", "+2 to Level of Socketed Gems", 3, 4),
        // Chance-Based Double/Triple Damage & Lucky Rolls
        new("DoubleDamageChanceDelve", "10% Chance to Deal Double Damage", 3, 4),
        new("SpellsDoubleDamageChanceUnique__1", "20% Spell Double Damage Chance", 4, 4),
        new("SynthesisImplicitSpellsDoubleDamageChance2_", "Spell Double Damage Chance", 3, 4),
        new("DoubleDamageWith200StrengthUnique__1", "10% Chance for Double Damage (200+ Str)", 3, 4),
        new("TripleDamageWith400StrengthUnique__1", "5% Chance for Triple Damage (400+ Str)", 4, 4),
        new("BlockIsLuckyUnique__1", "Chance to Block is Lucky", 3, 4, ShieldsOnly: true),
        new("LightningNonCriticalStrikesLuckyUnique__1", "Non-Crit Lightning Damage is Lucky", 3, 4),
        new("LuckyCriticalsOnLowLifeUnique__1___", "Lucky Critical Strikes on Low Life", 3, 4),
        new("ElementalDamageLuckyWhileShockedUnique__1__", "Elemental Damage is Lucky while Shocked", 3, 4),
        // Charges, Stealing & Unholy Might
        new("FrenzyChargeOnKillChanceUniqueBootsDex4", "Frenzy Charge on Kill", 3, 4),
        new("PowerChargeOnKillChanceUnique__1", "Power Charge on Kill", 3, 4),
        new("EnduranceChargeOnKillUniqueBodyStrDex3", "Endurance Charge on Kill", 3, 4),
        new("MaximumFrenzyChargesUniqueBootsStrDex2_", "+1 to Maximum Frenzy Charges", 4, 4),
        new("IncreasedMaximumPowerChargesUniqueWand3", "+1 to Maximum Power Charges", 4, 4),
        new("MaximumEnduranceChargesCorruption_", "+1 to Maximum Endurance Charges", 4, 4),
        new("StealChargesOnHitPercentUniqueGlovesStrDex6", "10% Chance to Steal Charges on Hit", 3, 4),
        new("UnholyMightOnCritUniqueSceptre10", "Gain Unholy Might for 4s on Crit", 3, 4),
        new("UnholyMightOnBlockChanceUnique__1", "Gain Unholy Might for 10s on Block", 3, 4, ShieldsOnly: true),
        new("MutatedUniqueBodyInt9MinionHasUnholyMight", "Minions Have Unholy Might", 3, 4),
        new("ElementalPenetrationPerFrenzyChargeUniqueGlovesStrDex6", "1% Elemental Penetration per Frenzy Charge", 3, 4),
        new("IncreasedSpellDamagePerPowerChargeUniqueWand3", "10–15% Spell Damage per Power Charge", 3, 4),
        // Rampage & Damage-to-Aura-Effect Conversions
        new("SimulatedRampageStrDex5", "Gain Rampage", 3, 4),
        new("HealOnRampageUniqueGlovesStrDex5", "Recover 20% Max Life on Rampage Threshold", 3, 4),
        new("DispelStatusAilmentsOnRampageUniqueGlovesStrInt2", "Dispel Ailments on Rampage Threshold", 3, 4),
        new("VaalSoulsOnRampageUniqueGlovesStrDex5", "+5 Vaal Souls on Kill if Rampaged Recently", 3, 4),
        new("FireDamageModsApplyToFireAuraEffectAtPercentUnique_1", "Fire Damage Mods Apply to Fire Aura Effect", 3, 4),
        new("ColdDamageModsApplyToColdAuraEffectAtPercentUnique_1", "Cold Damage Mods Apply to Cold Aura Effect", 3, 4),
        new("LightningDamageModsApplyToLightningAuraEffectAtPercentUnique_1", "Lightning Damage Mods Apply to Lightning Aura Effect", 3, 4),
        new("PhysicalDamageModsApplyToPhysicalAuraEffectAtPercentUnique_1", "Phys Damage Mods Apply to Phys Aura Effect", 3, 4),
        new("ChaosDamageModsApplyToChaosAuraEffectAtPercentUnique_1", "Chaos Damage Mods Apply to Chaos Aura Effect", 3, 4),
        // Nearby Enemy Debuff Auras & Ground Effects
        new("UniqueSpecialCorruptionNearbyEnemiesCrushed", "Nearby Enemies are Crushed", 3, 4),
        new("MutatedUniqueBelt13NearbyEnemiesAreUnnerved", "Nearby Enemies are Unnerved", 3, 4),
        new("MutatedUniqueAmulet37NearbyEnemiesDebilitated", "Nearby Enemies are Debilitated", 3, 4),
        new("NearbyEnemiesCoveredInAshUnique__1", "Nearby Enemies are Covered in Ash", 3, 4),
        new("NearbyEnemiesAreScorchedUnique__1", "Nearby Enemies are Scorched", 3, 4),
        new("UniqueSpecialCorruptionNearbyEnemiesMalediction", "Nearby Enemies Have Malediction", 3, 4),
        new("MaledictionOnBlindWhileBlindedUnique__1", "Enemies Blinded by You Have Malediction", 3, 4),
        new("ScorchedGroundWhileMovingUnique__1", "Drop Scorched Ground while Moving", 3, 4),
        new("ConsecratedGroundOnBlockUniqueBodyInt8", "Create Consecrated Ground on Block", 3, 4, ShieldsOnly: true),
        // Totems, Traps, Minions, Warcries, Rage & Defences
        new("AdditionalTotemsUnique__1", "+1 to Maximum Summoned Totems", 4, 4),
        new("NumberOfAdditionalTrapsUnique_1", "+3–5 Maximum Traps Allowed", 3, 4),
        new("ChanceToThrowFourAdditionalTrapsUnique__1", "Chance to Throw 4 Additional Traps", 3, 4),
        new("TalismanAdditionalZombie", "+1 to Maximum Raised Zombies", 3, 4),
        new("WarcriesExertAnAdditionalAttackImplicitE2", "Warcries Exert 2 Additional Attacks", 3, 4),
        new("RageOnMeleeHitE3", "Gain 5 Rage on Melee Hit", 3, 4, WeaponsOnly: true),
        new("MaximumRageImplicitE3", "+20 to Maximum Rage", 3, 4),
        new("TalismanEnchantWitheredEffect", "35% Increased Withered Effect", 3, 4),
        new("V2PhysicalDamageTakenAsColdCorrupted", "6–8% of Physical Damage Taken as Cold", 3, 4),
        new("V2PhysicalDamageTakenAsChaosCorrupted_", "6–8% of Physical Damage Taken as Chaos", 3, 4),
        new("SuppressedDamageRecoupedAsEnergyShield_1", "50–100% Suppressed Spell Damage Recouped as ES", 3, 4),
    ];

    /// <summary>Column 5: Capstone &amp; Keystone-level unique powers — wildest mechanics &amp; real downsides on the strongest ones (80 curated mods).</summary>
    static readonly Entry[] CapstoneTier =
    [
        // Direct Upside + Downside Powerhouses
        new("SocketedActiveGemLevelSupportGemPenaltyImplicitR2", "+2 Active Gems / -2 Support Gems", 5, 5),
        new("SocketedGemsApplyExposureReducedResistsImplicitR3___", "Socketed Gems Apply Exposure / -10% All Res", 5, 5),
        new("ChanceToBlockAndDamageTakenFromBlockedHitsImplicitR1", "+Block / Take 20% Damage from Blocked Hits", 5, 5),
        new("AdditionalCurseOnEnemiesInfluenceMaven_", "+1 Curse / Reduced Curse Aura Reservation", 5, 5),
        new("IncreasedManaEnhancedModReservation", "High Mana / Reduced Reservation Efficiency", 5, 5),
        new("SacrificeMinionToFireAdditionalArrowsUnique__1", "Sacrifice a Minion to Fire 1–3 Additional Arrows", 5, 5),
        new("AlternateFireAilmentUnique__1", "25–50% Chance to Scorch / Never Ignite", 5, 5),
        new("AlternateLightningAilmentUnique__1__", "25–50% Chance to Sap / Never Shock", 5, 5),
        new("SublimeVisionPurityOfFire", "Sublime Vision: 30% Cold/Light Taken as Fire / Other Auras Disabled", 5, 5),
        new("SublimeVisionPurityOfIce", "Sublime Vision: 30% Fire/Light Taken as Cold / Other Auras Disabled", 5, 5),
        new("SublimeVisionPurityOfLightning", "Sublime Vision: 30% Fire/Cold Taken as Lightning / Other Auras Disabled", 5, 5),
        new("SublimeVisionPride", "Sublime Vision: 25% Phys Explode w/ Pride / Other Auras Disabled", 5, 5),
        // Soulcord Permanent Shrines (HUGE Tradeoff: ONLY While Affected by NO Flasks!)
        new("SoulcordAccelerationShrineUnique__1", "Permanent Acceleration Shrine (If Affected by No Flasks)", 5, 5),
        new("SoulcordEchoingShrineUnique__1", "Permanent Echoing Shrine (If Affected by No Flasks)", 5, 5),
        new("SoulcordDiamondShrineUnique_1", "Permanent Diamond Shrine (If Affected by No Flasks)", 5, 5),
        new("SoulcordGloomShrineUnique__1", "Permanent Gloom Shrine (If Affected by No Flasks)", 5, 5),
        new("SoulcordMassiveShrineUnique_1", "Permanent Massive Shrine (If Affected by No Flasks)", 5, 5),
        // Absolutely Wild, Build-Warping Unique Mechanics
        new("ReturningProjectilesUnique__1", "Projectiles Return to You", 5, 5),
        new("EffectOfChillIsReversedUnique__1", "Effect of Chill on You is Reversed (Self-Chill)", 5, 5),
        new("EnemyKnockbackDirectionReversedUniqueGlovesStr5_", "Enemy Knockback Direction is Reversed (Vacuum)", 5, 5),
        new("SpellDamageModifiersApplyToAttackDamageUniqueHelmetInt7", "Spell Damage Applies to Attack Damage at 150% Value", 5, 5),
        new("DoubleMinionLimitsUnique_1", "Maximum Number of a Minion Type is Doubled", 5, 5),
        new("SummonMaximumNumberOfSocketedTotemsUnique_1", "Socketed Skills Summon Max Totems in Formation", 5, 5),
        new("ExtremelyLuckyUnique", "Extremely Lucky", 5, 5),
        new("AdditionalChainUnique__1", "Skills Chain +2 Times", 5, 5),
        new("SocketedGemsAdditionalProjectilesUniqueStaff10_", "Socketed Gems Fire 4 Additional Projectiles", 5, 5),
        new("GainShrineOnRareOrUniqueKillUnique_1", "Gain a Random Shrine Buff for 30s on Rare/Unique Kill", 5, 5),
        new("GainSoulEaterOnVaalSkillUseUnique__1", "Gain Soul Eater for 20s on Vaal Skill Use", 5, 5),
        new("MutatedUniqueBelt7GainSoulEaterStackOnHit", "Gain Soul Eater Stack on Hit vs Unique Enemies (0.25s CD)", 5, 5),
        new("TriggerExplodingToadsOnKillUnique__1", "Trigger Exploding Toads on Kill", 5, 5),
        new("SummonVoidSphereOnKillUnique__1_", "20% Chance to Trigger Void Sphere on Kill", 5, 5),
        new("DeathWalk", "Trigger Level 20 Death Walk while Equipped", 5, 5),
        new("CorpseWalk", "Trigger Level 20 Corpse Walk while Equipped", 5, 5),
        new("TriggerSocketedSpellOnAttackUnique__1", "Trigger a Socketed Spell on Attack", 5, 5, WeaponsOnly: true),
        new("VillageExplosionConflux", "Every 10s, Gain 20% Chance for 100% Life Explosion for 4s", 5, 5),
        new("AllDamageCanFreezeUnique__1", "All Damage Can Freeze", 5, 5),
        new("MutatedUniqueBelt14AllDamageCanIgnite", "All Damage Can Ignite", 5, 5),
        new("LocalAllDamageCanPoisonImplicitE1_", "All Damage with this Weapon Can Poison", 5, 5, WeaponsOnly: true),
        new("BleedOnSelfDealChaosDamageUnique__1", "Bleeding Damage on You is Converted to Chaos", 5, 5),
        new("MutatedUniqueBodyStrDex2ChaosDamageTakenAsLightning", "50% of Chaos Hit & DoT Damage Taken as Lightning", 5, 5),
        new("MutatedUniqueAmulet43RecoupEnergyShieldInsteadOfLife", "Life Recoup Applies to Energy Shield Instead", 5, 5),
        new("CriticalStrikesLeechInstantlyUniqueGlovesStr3", "Leech from Critical Strikes is Instant", 5, 5),
        new("IgnoreHexproofUnique___1", "Your Curses Ignore Hexproof", 5, 5),
        new("CannotBeSlowedBelowBaseUnique__1", "Action Speed Cannot Be Reduced Below Base", 5, 5),
        // Build-Warping Keystones (36 distinct Keystones — each carries its signature PoE upside + real downside!)
        new("BattlemageKeystoneUnique__1", "Keystone: Battlemage", 5, 5),
        new("KeystoneDivineFleshUnique__1_", "Keystone: Divine Flesh (Bypass ES)", 5, 5),
        new("KeystoneCorruptedSoulUnique_1", "Keystone: Corrupted Soul (50% Bypass ES)", 5, 5),
        new("KeystoneInnerConvictionUnique__1", "Keystone: Inner Conviction (No Frenzy Charges)", 5, 5),
        new("KeystonePreciseTechniqueUnique__1", "Keystone: Precise Technique (No Crits)", 5, 5),
        new("KeystoneElementalOverloadUnique__1", "Keystone: Elemental Overload (No Crit Multi)", 5, 5),
        new("KeystonePerfectAgonyUnique__1", "Keystone: Perfect Agony (Non-Crits No Ailments)", 5, 5),
        new("HellscapeUpsideKeystonePainAttunement", "Keystone: Pain Attunement (Low Life)", 5, 5),
        new("KeystoneSupremeEgoUnique__1_", "Keystone: Supreme Ego (1 Aura Limit)", 5, 5),
        new("KeystoneGlancingBlowsUnique__1___", "Keystone: Glancing Blows (65% Blocked Damage)", 5, 5),
        new("KeystoneVaalPactUnique__2", "Keystone: Vaal Pact (Leech Only)", 5, 5),
        new("KeystoneMagebaneUnique_1", "Keystone: Magebane (No Dex Evasion)", 5, 5),
        new("KeystoneEldritchBatteryUnique__1", "Keystone: Eldritch Battery (ES Protects Mana)", 5, 5),
        new("KeystoneAvatarOfFireUnique__1", "Keystone: Avatar of Fire (Fire Only)", 5, 5),
        new("SecretsOfSufferingKeystoneSceptreImplicit1", "Keystone: Secrets of Suffering (Alt Ailments)", 5, 5),
        new("KeystoneTheAgnosticUnique__1_", "Keystone: The Agnostic (0 Max ES)", 5, 5),
        new("KeystoneDivineShieldUnique_1", "Keystone: Divine Shield (Armour ES Cap)", 5, 5),
        new("KeystoneGhostDanceUnique__1", "Keystone: Ghost Dance (Evasion ES Cap)", 5, 5),
        new("KeystoneWindDancerUnique__1_", "Keystone: Wind Dancer (+20% Attack Dmg Taken if Hit)", 5, 5),
        new("KeystoneSoulTetherUnique__1", "Keystone: Immortal Ambition (ES Degen)", 5, 5),
        new("NecromanticAegisUniqueHelmetStrDex5", "Keystone: Necromantic Aegis (Shield Applies to Minions)", 5, 5),
        new("KeystoneMindOverMatterUnique__1", "Keystone: Mind Over Matter (40% Taken from Mana)", 5, 5),
        new("KeystoneAncestralBondUnique__1", "Keystone: Ancestral Bond (+1 Totem / No Self Damage)", 5, 5),
        new("KeystoneRunebinderUnique__1", "Keystone: Runebinder (+1 Attached Brand / -1 Totem)", 5, 5),
        new("KeystoneCrimsonDanceUnique__1", "Keystone: Crimson Dance (8 Bleeds / No Move Bonus)", 5, 5),
        new("KeystoneElementalEquilibriumUnique__1", "Keystone: Elemental Equilibrium (Exposure Swap)", 5, 5),
        new("KeystoneResoluteTechniqueUnique__1", "Keystone: Resolute Technique (Never Miss / Never Crit)", 5, 5),
        new("IronReflexes", "Keystone: Iron Reflexes (All Evasion -> Armour)", 5, 5),
        new("V2UnwaveringStanceCorrupted", "Keystone: Unwavering Stance (No Stun / No Evade)", 5, 5),
        new("ZealotsOathUnique__1", "Keystone: Zealot's Oath (Life Regen -> ES)", 5, 5),
        new("KeystoneGhostReaverUnique__1", "Keystone: Ghost Reaver (2x ES Leech / No ES Recharge)", 5, 5),
        new("KeystoneWickedWardUnique__1", "Keystone: Wicked Ward (Uninterrupted ES Recharge / Less Recovery)", 5, 5),
        new("KeystoneEternalYouthUnique__1", "Keystone: Eternal Youth (ES Recharge -> Life / Less Regen)", 5, 5),
        new("KeystoneTheImpalerUnique__1_", "Keystone: The Impaler (Mega AoE Impale / 4s Cooldown)", 5, 5),
        new("KeystoneLetheShadeUnique_1", "Keystone: Lethe Shade (50% Less DoT 1s / 2x Ailment Duration)", 5, 5),
        new("KeystoneVersatileCombatantUnique___1", "Keystone: Versatile Combatant (Block -> Spell Block / Lower Cap)", 5, 5),
    ];

    /// <summary>
    /// Applies tiered Exciting Crucible modifiers to a newly revealed or newly combined <c>crucible.tree</c> JSON object.
    /// Keeps vanilla Crucible modifiers as the majority (~80–85% of nodes), caps Exciting nodes at
    /// <paramref name="maxExcitingNodes"/>, and selects each Exciting modifier strictly from the tier matching that
    /// node's column (1–2 Low, 3–4 Mid-High, 5 Capstone). Works on Magic, Rare, AND Unique weapons &amp; shields.
    /// </summary>
    public static List<string> ApplyToTree(
        JsonObject treeObj,
        Item item,
        ItemCatalog.BaseType baseType,
        ItemCatalog catalog,
        Random rng,
        int chancePctPerNode,
        int maxExcitingNodes)
    {
        var forged = new List<string>();
        var nodes = (treeObj["Nodes"] ?? treeObj["nodes"]) as JsonArray;
        if (nodes is null || nodes.Count == 0) return forged;

        ushort layout = (treeObj["Layout"] ?? treeObj["layout"])?.GetValue<ushort>() ?? 0;
        var bits = CrucibleBranch.BitsInOrder(layout);
        if (bits.Count != nodes.Count) return forged;

        bool isShield = string.Equals(baseType.Class, "Shield", StringComparison.OrdinalIgnoreCase);
        // Never replace more than half the tree (and at most maxExcitingNodes) so vanilla Crucible mods stay primary!
        int cap = Math.Min(maxExcitingNodes, Math.Max(1, nodes.Count / 3));
        var usedMods = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var n in nodes)
        {
            if (n is JsonObject jo && (jo["Mod"] ?? jo["mod"])?.GetValue<string>() is { Length: > 0 } existing)
                usedMods.Add(existing);
        }

        // Walk nodes in shuffled order (preferring deeper columns slightly so high-tier trees feel exciting!)
        var indices = Enumerable.Range(0, nodes.Count)
            .OrderByDescending(idx => bits[idx].Col >= 4 ? 1 : 0)
            .ThenBy(_ => rng.Next())
            .ToList();

        foreach (int idx in indices)
        {
            if (forged.Count >= cap) break;
            if (nodes[idx] is not JsonObject nodeObj) continue;

            int column1 = bits[idx].Col + 1; // 1..5
            // Require higher item level for Column 5 capstones (ilvl >= 68, i.e. Maps) and Column 3-4 (ilvl >= 45)
            if (column1 == 5 && item.ItemLevel < 68) continue;
            if (column1 >= 3 && item.ItemLevel < 45) continue;

            if (rng.Next(100) >= chancePctPerNode) continue;

            var pool = PoolForColumn(column1)
                .Where(e => column1 >= e.MinColumn && column1 <= e.MaxColumn)
                .Where(e => (!e.WeaponsOnly || !isShield) && (!e.ShieldsOnly || isShield))
                .Where(e => !usedMods.Contains(e.ModId))
                .Select(e => (Entry: e, Mod: catalog.Mods.Find(e.ModId)))
                .Where(p => p.Mod is not null)
                .ToList();

            if (pool.Count == 0) continue;
            var pick = pool[rng.Next(pool.Count)];
            var rolled = pick.Mod!.Roll(ModSection.Explicit, rng);
            CrucibleBranch.WriteStoredNode(nodeObj, pick.Mod.Id, rolled.Values);
            usedMods.Add(pick.Mod.Id);
            forged.Add($"T{column1} {pick.Entry.Label}");
        }

        return forged;
    }

    static Entry[] PoolForColumn(int column1) => column1 switch
    {
        <= 2 => LowTier,
        <= 4 => MidHighTier,
        _ => CapstoneTier,
    };

    /// <summary>Verifies all curated Mod IDs against a loaded <see cref="ModCatalog"/> (used by unit tests).</summary>
    public static IReadOnlyList<string> AllCuratedModIds() =>
        [.. LowTier.Concat(MidHighTier).Concat(CapstoneTier).Select(e => e.ModId)];
}
