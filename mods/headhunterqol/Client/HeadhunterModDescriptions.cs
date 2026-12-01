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
    };
}
