namespace LocalExile.Mods.HeadhunterQoL.Client;

/// <summary>
/// What each stolen monster modifier does, keyed by Mods.dat Id, shown as the hover tooltip of a panel row.
/// Static (no runtime parsing): game-worded entries were rendered once from the 3.29.3d client's
/// stat_descriptions with the mod's own values; entries marked "hand" have no stat description text in that
/// file (skill / aura / on-death mods) and are written by hand. " / " separates lines.
/// Regenerate with the scratch scripts render.py + gen.py if the game data changes.
/// </summary>
static class HeadhunterModDescriptions
{
    public static readonly IReadOnlyDictionary<string, string> ById = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["MonsterModAbberathTouched"] = "50% increased Damage / +30% to all Elemental Resistances / +20% to Chaos Resistance / 10% additional Physical Damage Reduction",
        ["MonsterModAccuracyAndCritAura"] = "100% increased Global Accuracy Rating / 300% increased Global Critical Strike Chance",
        ["MonsterModAdditionalChain"] = "Skills Chain +2 times / Projectiles have 25% chance to be able to Chain when colliding with terrain",
        ["MonsterModAdditionalProjectiles"] = "Skills fire 4 additional Projectiles",
        ["MonsterModAlwaysCrit"] = "All hits are Critical Strikes",
        ["MonsterModApplyBleed"] = "Attacks cause Bleeding",
        ["MonsterModApplyBlind"] = "100% Global chance to Blind Enemies on hit / 100% increased Blind Effect",
        ["MonsterModApplyFreeze"] = "25% chance to Freeze",
        ["MonsterModApplyPoison"] = "Poison on Hit",
        ["MonsterModApplyShock"] = "Hits always Shock",
        ["MonsterModApplyStun"] = "Always Stuns Enemies on Hit",
        ["MonsterModArakaaliTouched"] = "50% increased Damage / +30% to all Elemental Resistances / +20% to Chaos Resistance / 10% additional Physical Damage Reduction",
        ["MonsterModAreaOfEffect"] = "80% increased Area of Effect",
        ["MonsterModAttackBlock"] = "50% Chance to Block Attack Damage",
        ["MonsterModAttackCastMovementSpeed"] = "40% increased Movement Speed / 30% increased Attack Speed / 30% increased Cast Speed",
        ["MonsterModBerserker"] = "40% increased Damage / 40% increased Movement Speed / 30% reduced Damage taken / 50% increased Character Size / 75% increased Attack Speed / 75% increased Cast Speed",
        ["MonsterModBrineKingTouched"] = "50% increased Damage / +30% to all Elemental Resistances / +20% to Chaos Resistance / 10% additional Physical Damage Reduction",
        ["MonsterModCannotBeSlowed"] = "Action Speed cannot be modified to below Base Value / Movement Speed cannot be modified to below Base Value",
        ["MonsterModCannotBeStunned"] = "Cannot be Stunned",
        ["MonsterModCannotLeech"] = "Enemies Cannot Leech Life From you",
        ["MonsterModDamageLeechedAsLife"] = "100% of Damage Leeched as Life / 500% increased total Recovery per second from Life Leech",
        ["MonsterModEnduranceChargeGain"] = "Gain 1 Endurance Charge every second if you've been Hit Recently",
        ["MonsterModEnergyShieldAura"] = "Gain 40% of Maximum Life as Extra Maximum Energy Shield",
        ["MonsterModEnergyShieldStunNova"] = "Gain 40% of Maximum Life as Extra Maximum Energy Shield",
        ["MonsterModExtraChaosDamage"] = "Gain 15% of Non-Chaos Damage as extra Chaos Damage",
        ["MonsterModExtraColdDamage"] = "Gain 50% of Physical Damage as Extra Cold Damage / Inflict Cold Exposure on Hit, applying -25% to Cold Resistance",
        ["MonsterModExtraElementalDamage"] = "Gain 60% of Physical Damage as Extra Damage of a random Element / Elemental Equilibrium",
        ["MonsterModExtraFireDamage"] = "Gain 50% of Physical Damage as Extra Fire Damage / Inflict Fire Exposure on Hit, applying -25% to Fire Resistance",
        ["MonsterModExtraLightningDamage"] = "Gain 50% of Physical Damage as Extra Lightning Damage / Inflict Lightning Exposure on Hit, applying -25% to Lightning Resistance",
        ["MonsterModFasterStartOfEnergyShield"] = "Gain 40% of Maximum Life as Extra Maximum Energy Shield / 150% faster start of Energy Shield Recharge",
        ["MonsterModFrenzyChargeGain"] = "100% chance to gain a Frenzy Charge on Hit",
        ["MonsterModIncreasedAccuracy"] = "100% increased Global Accuracy Rating",
        ["MonsterModIncreasedCriticalStrikeChance"] = "300% increased Global Critical Strike Chance",
        ["MonsterModIncreasedEvasionRating"] = "100% increased Evasion Rating",
        ["MonsterModIncreasedLife"] = "40% increased maximum Life",
        ["MonsterModInnocenceTouched"] = "50% increased Damage / +40% to all Elemental Resistances / +25% to Chaos Resistance / 15% additional Physical Damage Reduction",
        ["MonsterModKitavaTouched"] = "50% increased Damage / +40% to all Elemental Resistances / +25% to Chaos Resistance / 15% additional Physical Damage Reduction",
        ["MonsterModLunarisTouched"] = "50% increased Damage / +30% to all Elemental Resistances / +20% to Chaos Resistance / 10% additional Physical Damage Reduction",
        ["MonsterModNoExtraDamageFromCrits"] = "Take no Extra Damage from Critical Strikes",
        ["MonsterModOverwhelmPDR"] = "Crush on Hit",
        ["MonsterModPhysicalDamageAura"] = "40% increased Global Physical Damage",
        ["MonsterModPhysicalDamageReduction"] = "50% additional Physical Damage Reduction",
        ["MonsterModPreventRecoveryAura"] = "Cannot Recover Life or Energy Shield to above 50%",
        ["MonsterModProjectilesGainDamage"] = "Projectiles gain Damage as they travel farther, dealing up / to 60% increased Damage with Hits to targets",
        ["MonsterModReflectHexes"] = "100% chance to Reflect Hexes",
        ["MonsterModReflectNonDamagingAilments"] = "Non-Damaging Ailments Reflection",
        ["MonsterModRemoveFlaskChargeAura"] = "Flasks gain -6 Charges every 3 seconds",
        ["MonsterModResistantToCold"] = "+75% to Cold Resistance / 80% reduced Effect of Chill on you / 80% increased Freeze Duration on you",
        ["MonsterModResistantToFire"] = "+75% to Fire Resistance / 80% reduced Ignite Duration on you",
        ["MonsterModResistantToLightning"] = "+75% to Lightning Resistance / 80% reduced Effect of Shock on you",
        ["MonsterModShakariTouched"] = "50% increased Damage / +30% to all Elemental Resistances / +20% to Chaos Resistance / 10% additional Physical Damage Reduction",
        ["MonsterModSolarisTouched"] = "50% increased Damage / +30% to all Elemental Resistances / +20% to Chaos Resistance / 10% additional Physical Damage Reduction",
        ["MonsterModSpeedAura"] = "40% increased Attack Speed / 40% increased Cast Speed / 30% increased Movement Speed",
        ["MonsterModTukohamaTouched"] = "50% increased Damage / +30% to all Elemental Resistances / +20% to Chaos Resistance / 10% additional Physical Damage Reduction",
        ["MonsterModApplyIgnite"] = "Hits always Ignite", // hand
        ["MonsterModApplyRandomMark"] = "Hits apply a random Mark", // hand
        ["MonsterModAstralDaemon"] = "Empowered by Astral energy", // hand
        ["MonsterModBenevolentGuardian"] = "Pulses to make nearby allies unable to take Damage", // hand
        ["MonsterModBurningGroundOnDeath"] = "Leaves Burning Ground on death", // hand
        ["MonsterModBurningGroundOnDeathSanctum"] = "Leaves Burning Ground on death", // hand
        ["MonsterModBurningGroundTrail"] = "Leaves a trail of Burning Ground", // hand
        ["MonsterModChilledGroundOnDeath"] = "Leaves Chilled Ground on death", // hand
        ["MonsterModChilledGroundTrail"] = "Leaves a trail of Chilled Ground", // hand
        ["MonsterModConsecratedGround"] = "Creates Consecrated Ground, regenerating the Life of allies standing on it", // hand
        ["MonsterModCorruptedBlood"] = "Hits inflict Corrupted Blood, stacking Physical Damage over Time for 4 seconds", // hand
        ["MonsterModDamagePerMissingLife"] = "20% increased Damage with Hits per 10% of the target's missing Life", // hand
        ["MonsterModDamageTypeCycling"] = "Cycles through Damage types, with +75% Resistance to the current one", // hand
        ["MonsterModDetonateCorpses"] = "Detonates nearby Corpses", // hand
        ["MonsterModEmpoweringMinions"] = "Empowers its nearby allies", // hand
        ["MonsterModExplodingCrystals"] = "When Hit, spawns Living Crystals that explode", // hand
        ["MonsterModFinalGasp"] = "On death, returns as an invulnerable ghost for 5 seconds", // hand
        ["MonsterModFireMortar"] = "Fires Mortars that explode on impact", // hand
        ["MonsterModFlameBeacon"] = "On death, leaves a Fire Beacon that explodes after a short delay", // hand
        ["MonsterModFleeing"] = "Flees from enemies", // hand
        ["MonsterModFrenzied"] = "Becomes Enraged, gaining increased Damage and Speed", // hand
        ["MonsterModFrostBeacon"] = "On death, leaves a Cold Beacon that explodes after a short delay", // hand
        ["MonsterModGainCharges"] = "Gains Endurance, Frenzy and Power Charges", // hand
        ["MonsterModGraspingVines"] = "Hits apply stacking Grasping Vines, slowing the target", // hand
        ["MonsterModHealingAura"] = "Aura that heals nearby allies", // hand
        ["MonsterModHeraldingMinionTotems"] = "Summons Totems that empower its Minions", // hand
        ["MonsterModHexingEffigy"] = "Summons an Effigy that Curses enemies", // hand
        ["MonsterModHexproof"] = "Hexproof: cannot be affected by Curses", // hand
        ["MonsterModHinderAura"] = "Aura that Hinders nearby enemies, reducing their Movement Speed", // hand
        ["MonsterModIcePrison"] = "Traps enemies in an Ice Prison", // hand
        ["MonsterModInfernoBolt"] = "When Hit, retaliates with Fire projectiles", // hand
        ["MonsterModLifeRegeneration"] = "Regenerate 3% of Life per second", // hand
        ["MonsterModLightningBeacon"] = "On death, leaves a Lightning Beacon that explodes after a short delay", // hand
        ["MonsterModLightningMirage"] = "When Hit, retaliates with Lightning clones", // hand
        ["MonsterModMagmaBarrier"] = "Protected by a Magma Barrier that absorbs Damage", // hand
        ["MonsterModManaSiphonAura"] = "Aura that siphons Mana from nearby enemies", // hand
        ["MonsterModMirrorImage"] = "Creates Mirror Images of itself", // hand
        ["MonsterModPowerChargeGain"] = "Gain 1 Power Charge when you Cast a Spell", // hand
        ["MonsterModRemoveChargesOnHit"] = "Hits remove all of the target's Charges", // hand
        ["MonsterModResistantToChaos"] = "+60% to Chaos Resistance / 80% reduced Withered Duration on you", // hand
        ["MonsterModRevivesMinions"] = "Revives its fallen Minions", // hand
        ["MonsterModShockedGroundOnDeath"] = "Leaves Shocked Ground on death", // hand
        ["MonsterModShockedGroundTrail"] = "Leaves a trail of Shocked Ground", // hand
        ["MonsterModShroudWalker"] = "Periodically vanishes and reappears nearby", // hand
        ["MonsterModSkeletonZombieSummons"] = "Summons Skeletons and Zombies", // hand
        ["MonsterModSkillRepeat"] = "Skills Repeat 2 additional times / 200% increased Attack and Cast Speed / Pauses 1.5 seconds after each Skill", // hand
        ["MonsterModSnowBolt"] = "When Hit, retaliates with Cold projectiles", // hand
        ["MonsterModSoulConduit"] = "Rises again after death / Corpse cannot be destroyed", // hand
        ["MonsterModSoulEater"] = "Consumes the souls of nearby dying monsters / Each soul grants Attack Speed, Cast Speed, Size and Damage Reduction", // hand
        ["MonsterModSpellResistant"] = "Takes 50% less Damage from Spells", // hand
        ["MonsterModSpiritWalkers"] = "Accompanied by spectral spirits", // hand
        ["MonsterModStormHerald"] = "Periodically calls Lightning strikes on nearby enemies", // hand
        ["MonsterModStrongerMinions"] = "Its Minions deal more Damage and have more Life", // hand
        ["MonsterModSummonEffigy"] = "Summons Effigies", // hand
        ["MonsterModTemporalAura"] = "Temporal Bubble: 25% reduced Action Speed inside it / Debuffs expire 40% slower / Cooldowns recover 60% slower / Cannot be Damaged from outside the bubble", // hand
        ["MonsterModToxicVolatiles"] = "Releases Caustic Orbs on death", // hand
        ["MonsterModToxicVolatilesSanctum"] = "Releases Caustic Orbs on death", // hand
        ["MonsterModTreantHorde"] = "Pack minions are replaced with Saplings / 50% of Damage taken is removed from Saplings first", // hand
        ["MonsterModUberMapShaperTouched"] = "Empowered by a Valdo's Puzzle Box map", // hand
        ["MonsterModUnionOfSouls"] = "When a pack member dies, the rest gain 10% increased Size and 40% increased maximum Life", // hand
        ["MonsterModVolatileFlameblood"] = "Releases Volatile Flameblood orbs when Hit", // hand

        // Gauntlet & Divination monster modifiers
        ["MonsterModArakaaliTouchedGauntlet"] = "Empowered by Arakaali (Gauntlet)",
        ["MonsterModLightningMirageGauntlet"] = "When Hit, retaliates with Lightning clones",
        ["MonsterModManaSiphonAuraGauntlet"] = "Aura that siphons Mana from nearby enemies",
        ["MonsterModPreventRecoveryAuraGauntlet"] = "Cannot Recover Life or Energy Shield to above 50%",
        ["MonsterModShroudWalkerGauntlet"] = "Periodically vanishes and reappears nearby",
        ["MonsterModTemporalAuraGauntlet"] = "Temporal Bubble: 25% reduced Action Speed inside it / Debuffs expire 40% slower / Cooldowns recover 60% slower",
        ["MonsterModDivinationTouched1"] = "60% of Physical Damage Converted to Chaos Damage",
        ["MonsterModDivinationTouched2"] = "Gain 20% of Physical Damage as Extra Chaos Damage",
        ["MonsterModDivinationTouched3"] = "30% of Physical Damage Converted to Chaos Damage / Gain 10% of Physical Damage as Extra Chaos Damage",

        // Essence monster modifiers
        ["EssenceDaemonModLifeAndDamageLevel1"] = "11% increased Damage (Whispering Essence)",
        ["EssenceDaemonModLifeAndDamageLevel2"] = "13% increased Damage (Muttering Essence)",
        ["EssenceDaemonModLifeAndDamageLevel3"] = "15% increased Damage (Weeping Essence)",
        ["EssenceDaemonModLifeAndDamageLevel4"] = "19% increased Damage (Wailing Essence)",
        ["EssenceDaemonModLifeAndDamageLevel5"] = "21% increased Damage (Screaming Essence)",
        ["EssenceDaemonModLifeAndDamageLevel6"] = "25% increased Damage (Shrieking Essence)",
        ["EssenceDaemonModLifeAndDamageLevel7"] = "33% increased Damage (Deafening Essence)",
        ["EssenceDaemonModLifeAndDamageCorrupt"] = "23% increased Damage (Corrupted Essence)",
        ["EssenceDaemonPhysicalAddedAndConvertedToFire"] = "Gain 10% of Physical Damage as Extra Fire Damage / 20% of Physical Damage Converted to Fire Damage",
        ["EssenceDaemonPhysicalAddedAndConvertedToCold"] = "Gain 10% of Physical Damage as Extra Cold Damage / 20% of Physical Damage Converted to Cold Damage",
        ["EssenceDaemonPhysicalAddedAndConvertedToLightning"] = "Gain 10% of Physical Damage as Extra Lightning Damage / 20% of Physical Damage Converted to Lightning Damage",
        ["EssenceEnrageOnLowLife"] = "60% increased Attack, Cast and Movement Speed on Low Life / 27% increased Damage on Low Life",
        ["RemnantOfCorruptionMonsterBuff"] = "20% increased Attack Speed / 20% increased Cast Speed / 20% increased Movement Speed",
        ["RemnantOfCorruptionMonsterStats"] = "7% increased Damage / 30% reduced Damage taken / 8% increased Character Size",
        ["DecayOnHitEssenceMonster1"] = "Hits inflict Decay, dealing 250 Chaos Damage per second for 10 seconds",
        ["EssenceHorrorCharges1"] = "Empowered by Essence of Horror",
        ["EssenceHorrorChargesMaxAndDuration_"] = "+3 to Maximum Endurance, Frenzy and Power Charges / 500% increased Charge Duration",
        ["EssenceDaemonAlternatingBuffsCrit5"] = "All hits are Critical Strikes / 75% reduced Extra Damage taken from Critical Strikes",
        ["EssenceDaemonAlternatingBuffsCrit6"] = "All hits are Critical Strikes / 75% reduced Extra Damage taken from Critical Strikes",
        ["EssenceDaemonAlternatingBuffsCrit7_"] = "All hits are Critical Strikes / 75% reduced Extra Damage taken from Critical Strikes",
        ["EssenceDaemonAlternatingBuffsDamage4"] = "50% more Damage / 25% reduced Damage taken",
        ["EssenceDaemonAlternatingBuffsDamage5"] = "50% more Damage / 25% reduced Damage taken",
        ["EssenceDaemonAlternatingBuffsDamage6"] = "50% more Damage / 25% reduced Damage taken",
        ["EssenceDaemonAlternatingBuffsDamage7"] = "50% more Damage / 25% reduced Damage taken",
        ["EssenceDaemonAlternatingBuffsSpeedDodge4"] = "50% increased Attack, Cast and Movement Speed / 50% chance to Avoid Damage",
        ["EssenceDaemonAlternatingBuffsSpeedDodge5"] = "50% increased Attack, Cast and Movement Speed / 50% chance to Avoid Damage",
        ["EssenceDaemonAlternatingBuffsSpeedDodge6"] = "50% increased Attack, Cast and Movement Speed / 50% chance to Avoid Damage",
        ["EssenceDaemonAlternatingBuffsSpeedDodge7"] = "50% increased Attack, Cast and Movement Speed / 50% chance to Avoid Damage",

        // Tormented Spirit (Touch & Grip) modifiers
        ["TormentTouched"] = "50% increased Movement Speed / 50% increased Attack and Cast Speed / 20% increased Damage",
        ["TormentPossessed"] = "35% increased Movement Speed / 35% increased Attack and Cast Speed / 21% increased Damage",
        ["TormentPossessedFairgravesMapBoss"] = "35% increased Attack and Cast Speed / 21% increased Damage",
        ["TormentTouchedMonsterExperimenter"] = "Gain 25% of Physical Damage as Extra Lightning Damage / 10% chance to Shock / +25% Lightning Resistance",
        ["TormentHauntedMonsterExperimenter"] = "Gain 60% of Physical Damage as Extra Lightning Damage / 25% chance to Shock / +40% Lightning Resistance",
        ["TormentTouchedMonsterBlasphemer"] = "Hits apply a random Curse",
        ["TormentHauntedMonsterBlasphemer"] = "Hits apply 2 random Curses / +1 Additional Curse / Reflects Curses / 50% increased Curse Effect",
        ["TormentTouchedMonsterArsonistSpirit"] = "Gain 25% of Physical Damage as Extra Fire Damage / 10% chance to Ignite / +25% Fire Resistance",
        ["TormentHauntedMonsterArsonistSpirit"] = "Gain 60% of Physical Damage as Extra Fire Damage / 25% chance to Ignite / +40% Fire Resistance",
        ["TormentTouchedMonsterPoisoner"] = "Poison on Hit / +15% Chaos Resistance",
        ["TormentHauntedMonsterPoisoner"] = "35% of Physical Damage Converted to Chaos / Poison on Hit / +30% Chaos Resistance",
        ["TormentTouchedMonsterCorrupter"] = "Gain 25% of Physical Damage as Extra Damage of a random Element / Always inflicts Elemental Ailments",
        ["TormentTouchedMonsterCharlatan"] = "15% increased Physical Damage / Attacks cause Bleeding",
        ["TormentHauntedMonsterCharlatan"] = "Attacks cause Bleeding",
        ["TormentTouchedMonsterThug"] = "25% increased maximum Life / 20% increased Character Size",
        ["TormentHauntedMonsterThug"] = "50% increased maximum Life / 125% increased Area of Effect / 20% increased Character Size",
        ["TormentTouchedMonsterRogue"] = "20% increased Movement Speed / 33% chance to Avoid Damage / 20% reduced Character Size",
        ["TormentHauntedMonsterRogue"] = "30% increased Movement Speed / 33% chance to Avoid Damage / 20% reduced Character Size",
        ["TormentHauntedMonsterRogue2"] = "30% increased Attack Speed / 30% increased Cast Speed",
        ["TormentTouchedMonsterLibrarian"] = "Curses attackers with Silence when Hit",
        ["TormentTouchedMonsterCutthroat"] = "23% increased Physical Damage",
        ["TormentHauntedMonsterCutthroat"] = "18% increased Physical Damage / 30% increased Attack Speed",
        ["TormentTouchedMonsterThief"] = "Removes 10% of target's Mana on Hit",
        ["TormentHauntedMonsterThief"] = "Steals Power, Frenzy and Endurance Charges on Hit / Removes 20% of target's Mana on Hit",
        ["TormentTouchedMonsterSpy"] = "25% Global chance to Blind Enemies on Hit",
        ["TormentTouchedMonsterCannibal"] = "Massive Life Leech from all Damage / 100% increased Life Leech Recovery Rate",
        ["TormentHauntedMonsterMartyr"] = "Gain a Frenzy Charge for each quarter of Life removed",
        ["TormentTouchedMonsterCounterfeiter"] = "Skills Repeat an additional time / 50% more Attack and Cast Speed",
        ["TormentTouchedMonsterWarlord"] = "30% reduced Physical Damage taken",
        ["TormentHauntedMonsterWarlord"] = "40% reduced Physical Damage taken / +50% to all Elemental Resistances",
        ["TormentTouchedMonsterFreezer"] = "Physical Damage can Chill / 50% increased Chill Duration / +25% Cold Resistance",
        ["TormentHauntedMonsterFreezer"] = "Gain 60% of Physical Damage as Extra Cold Damage / 20% chance to Freeze / +40% Cold Resistance",
        ["TormentTouchedMonsterSmuggler"] = "Gain 100% of Maximum Life as Extra Maximum Energy Shield",
        ["TormentHauntedSmuggler"] = "Gain 50% of Maximum Life as Extra Maximum Energy Shield",
        ["TormentHauntedMonsterSmuggler"] = "50% increased Energy Shield Recharge Rate / 90% faster start of Energy Shield Recharge",
        ["TormentTouchedMonsterShavronne"] = "Gain 50% of Maximum Life as Extra Maximum Energy Shield / Chaos Damage does not bypass Energy Shield",
        ["TormentHauntedMonsterShavronne"] = "Gain 100% of Maximum Life as Extra Maximum Energy Shield / Chaos Damage does not bypass Energy Shield",
        ["TormentTouchedMonsterBootlegger"] = "Gain a Power Charge for each quarter of Life removed",
        ["TormentHauntedMonsterBootlegger"] = "50% chance to gain a Power Charge on Skill Hit",
        ["TormentTouchedMonsterBuccaneer"] = "Gain a Frenzy Charge for each quarter of Life removed",
        ["TormentHauntedMonsterBuccaneer"] = "50% chance to gain a Frenzy Charge on Skill Hit",
        ["TormentTouchedMonsterMiner__"] = "Gain a Frenzy Charge for each quarter of Life removed",
        ["TormentTouchedMonsterSextantFelon_"] = "5% Global chance to Blind Enemies on Hit",
        ["TormentHauntedMonsterSextantFelon"] = "5% Global chance to Blind Enemies on Hit",
        ["TormentTouchedMonsterSextantTrespasser"] = "Elemental Damage can Shock / Physical Damage can Chill / 10% chance to Shock",
        ["TormentHauntedMonsterSextantTrespasser"] = "Elemental Damage can Shock / Physical Damage can Chill / 25% chance to Shock",
        ["TormentTouchedMonsterDeserter"] = "5% chance to Debilitate Enemies on Hit",
        ["TormentHauntedMonsterDeserter"] = "25% chance to Debilitate Enemies on Hit",

        // Delirium (Affliction) monster modifiers
        ["MonsterAfflictionRareCold1_"] = "Gain 25% of Physical Damage as Extra Cold Damage / +25% Cold Resistance / 25% chance to Freeze",
        ["MonsterAfflictionUniqueCold1"] = "Gain 25% of Physical Damage as Extra Cold Damage / +25% Cold Resistance / 25% chance to Freeze",
        ["MonsterAfflictionRareCold2"] = "Gain 20% of Physical Damage as Extra Cold Damage / 30% increased Area of Effect",
        ["MonsterAfflictionUniqueCold2_"] = "Gain 20% of Physical Damage as Extra Cold Damage / 30% increased Area of Effect",
        ["MonsterAfflictionRareCold3"] = "Skills fire 2 additional Projectiles / Gain 20% of Physical Damage as Extra Cold Damage",
        ["MonsterAfflictionUniqueCold3"] = "Skills fire 2 additional Projectiles / Gain 20% of Physical Damage as Extra Cold Damage",
        ["MonsterAfflictionRareFire1"] = "Gain 25% of Physical Damage as Extra Fire Damage / 25% increased Movement Speed",
        ["MonsterAfflictionUniqueFire1"] = "Gain 25% of Physical Damage as Extra Fire Damage / 25% increased Movement Speed",
        ["MonsterAfflictionRareFire2_"] = "Gain 25% of Physical Damage as Extra Fire Damage / +25% Fire Resistance / 25% chance to Ignite",
        ["MonsterAfflictionUniqueFire2"] = "Gain 25% of Physical Damage as Extra Fire Damage / +25% Fire Resistance / 25% chance to Ignite",
        ["MonsterAfflictionRareFire3"] = "Gain 25% of Physical Damage as Extra Fire Damage / 30% increased Area of Effect",
        ["MonsterAfflictionUniqueFire3"] = "Gain 25% of Physical Damage as Extra Fire Damage / 30% increased Area of Effect",
        ["MonsterAfflictionRareLightning1"] = "Gain 25% of Physical Damage as Extra Lightning Damage / 25% chance to Shock",
        ["MonsterAfflictionUniqueLightning1"] = "Gain 25% of Physical Damage as Extra Lightning Damage / 25% chance to Shock",
        ["MonsterAfflictionRareLightning2"] = "30% increased Attack and Cast Speed / +25% Lightning Resistance",
        ["MonsterAfflictionUniqueLightning2"] = "30% increased Attack and Cast Speed / +25% Lightning Resistance",
        ["MonsterAfflictionRareLightning3"] = "Skills fire 2 additional Projectiles / Gain 20% of Physical Damage as Extra Lightning Damage",
        ["MonsterAfflictionUniqueLightning3__"] = "Skills fire 2 additional Projectiles / Gain 20% of Physical Damage as Extra Lightning Damage",
        ["MonsterAfflictionRarePhysical1"] = "35% increased Physical Damage / 25% increased Area of Effect",
        ["MonsterAfflictionUniquePhysical1__"] = "35% increased Physical Damage / 25% increased Area of Effect",
        ["MonsterAfflictionRarePhysical2"] = "35% increased Physical Damage / 80% increased Global Critical Strike Chance",
        ["MonsterAfflictionUniquePhysical2"] = "35% increased Physical Damage / 80% increased Global Critical Strike Chance",
        ["MonsterAfflictionRarePhysical3"] = "35% increased Attack Speed / 25% increased Movement Speed",
        ["MonsterAfflictionUniquePhysical3"] = "35% increased Attack Speed / 25% increased Movement Speed",
        ["MonsterAfflictionMagicRewardDebuffActionSpeed"] = "20% increased Attack, Cast and Movement Speed (Delirium Touch)",
        ["MonsterAfflictionMagicRewardDebuffDamageTaken"] = "25% increased Damage (Delirium Touch)",
        ["MonsterAfflictionMagicRewardDebuffFlaskEffect_"] = "10% reduced Damage taken (Delirium Touch)",
        ["MonsterAfflictionMagicRewardDebuffRecoveryRate__"] = "20% increased maximum Life (Delirium Touch)",
        ["MonsterAfflictionMagicRewardFireSnap"] = "Gain 20% of Physical Damage as Extra Fire Damage (Delirium)",
        ["MonsterAfflictionMagicRewardFrostOrbs_"] = "Gain 20% of Physical Damage as Extra Cold Damage (Delirium)",
        ["MonsterAfflictionMagicRewardLightningBolt"] = "Gain 20% of Physical Damage as Extra Lightning Damage (Delirium)",
        ["MonsterAfflictionMagicRewardSlamma"] = "30% increased Physical Damage (Delirium)",
        ["MonsterAfflictionMagicRandomPackTeleport"] = "30% increased Movement Speed (Delirium)",

        // Wildwood Wisp (Azmeri Dust) empowerment
        ["AzmeriDustWarden"] = "30% increased Attack Speed / 30% increased Cast Speed / 30% increased Movement Speed (Wildwood Wisp)",
        ["AzmeriDustWardenForest"] = "30% increased Attack Speed / 30% increased Cast Speed / 30% increased Movement Speed (Wildwood Wisp)",
        ["AzmeriDustVoodooShaman"] = "Skills fire 2 additional Projectiles / 30% increased Area of Effect (Vivid Wisp)",
        ["AzmeriDustVoodooShamanForest"] = "Skills fire 2 additional Projectiles / 30% increased Area of Effect (Vivid Wisp)",
        ["AzmeriDustPrimalist"] = "100% increased Global Critical Strike Chance / +40% to Critical Strike Multiplier (Primal Wisp)",
        ["AzmeriDustPrimalistForest"] = "100% increased Global Critical Strike Chance / +40% to Critical Strike Multiplier (Primal Wisp)",

        // Corrupted & special Essence display modifiers
        ["EssenceFleshmonsterSummonedOnDeath"] = "Enemies Cannot Leech Life From you / Empowered by a Remnant of Corruption",
        ["EssenceDaemonHysteria1"] = "Periodically leaves Fire trails / Corrupted Essence of Hysteria",
        ["EssenceDaemonInsanity1"] = "Summons Spectral Spirits / Corrupted Essence of Insanity",
        ["EssenceDaemonHorror1"] = "Gains Endurance, Frenzy and Power Charges / Corrupted Essence of Horror",
        ["EssenceDaemonDelirium1"] = "Hits inflict Decay, dealing 250 Chaos Damage per second for 10 seconds / Corrupted Essence of Delirium",
        ["EssenceFaridunDaemon"] = "Empowered by Essence of Desolation",
    };

    static readonly (string Prefix, string Description)[] EssencePrefixes =
    [
        ("EssenceDaemonPulseFire", "Gain 10% of Physical Damage as Extra Fire Damage / 20% of Physical Damage Converted to Fire / Periodically pulses Fire Novas"),
        ("EssenceDaemonPulseCold", "Gain 10% of Physical Damage as Extra Cold Damage / 20% of Physical Damage Converted to Cold / Periodically pulses Ice Novas"),
        ("EssenceDaemonPulseLightning", "Gain 10% of Physical Damage as Extra Lightning Damage / 20% of Physical Damage Converted to Lightning / Periodically pulses Shock Novas"),
        ("EssenceDaemonPulseChaos", "Periodically pulses Chaos Novas / Empowered by Essence of Misery"),
        ("EssenceBallLightningDaemon", "Gain 10% of Physical Damage as Extra Lightning Damage / 20% of Physical Damage Converted to Lightning / Fires Ball Lightning orbs"),
        ("EssenceDaemonSummonGhost", "Periodically summons Spectral Minions / Empowered by Essence of Fear"),
        ("EssenceDaemonArcticGolemOnDeath", "Gain 10% of Physical Damage as Extra Cold Damage / Summons Arctic Golems on death"),
        ("EssenceDaemonGrab", "Periodically grasps nearby enemies / Empowered by Essence of Envy"),
        ("EssenceDaemonTotemGroundEffectVortex", "Gain 10% of Physical Damage as Extra Cold Damage / Creates Cold Vortex Totems"),
        ("EssenceDaemonSummonKaruiSpirit", "Periodically summons Karui Spirits that slam nearby enemies / Empowered by Essence of Contempt"),
        ("EssenceElementalSummonedOnDeath1stStage", "Gain 10% of Physical Damage as Extra Fire Damage / Calls down Fire Meteors"),
        ("EssenceDaemonFireRuneTrap", "Gain 10% of Physical Damage as Extra Fire Damage / Places Fire Rune Traps / Enrages on Low Life"),
        ("EssenceDaemonSummonChaosGolem", "Periodically summons Chaos Golems / Empowered by Essence of Dread"),
        ("EssenceDaemonSummonBloodProjectileDaemon", "Periodically fires Blood Projectiles / Empowered by Essence of Greed"),
        ("EssenceDaemonSummonLivingCrystal", "Periodically spawns Living Crystals that explode / Empowered by Essence of Woe"),
        ("EssenceDaemonSummonSpiders", "Periodically summons Spiders / Empowered by Essence of Doubt"),
        ("EssenceDaemonSummonShockedGroundTotems", "Gain 10% of Physical Damage as Extra Lightning Damage / Creates Shocked Ground Totems"),
        ("EssenceDaemonModLifeAndDamage", "Increased Damage and Monster Tankiness (Essence)"),
        ("EssenceDaemonAlternatingBuffsCrit", "All hits are Critical Strikes / 75% reduced Extra Damage taken from Critical Strikes"),
        ("EssenceDaemonAlternatingBuffsDamage", "50% more Damage / 25% reduced Damage taken"),
        ("EssenceDaemonAlternatingBuffsSpeedDodge", "50% increased Attack, Cast and Movement Speed / 50% chance to Avoid Damage"),
    ];

    public static string Get(string modId)
    {
        if (ById.TryGetValue(modId, out string? exact))
            return exact;

        for (int i = 0; i < EssencePrefixes.Length; i++)
        {
            if (modId.StartsWith(EssencePrefixes[i].Prefix, StringComparison.Ordinal))
                return EssencePrefixes[i].Description;
        }

        return "No description available.";
    }
}
