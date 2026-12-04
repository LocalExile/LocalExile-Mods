using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace LocalExile.Mods.HeadhunterQoL;

/// <summary>
/// Periodic active skills, visual bursts, and friendly summons (e.g. Karui Spirits, Spectral Skulls, Spiders,
/// elemental pulses, meteors, storms, and traps) granted to the player while holding stolen Essence, Tormented Grip,
/// or Delirium modifiers.
/// </summary>
internal sealed class HeadhunterStolenSkills
{
    // Verified 3.29.3c/d .ao effect paths from Modules/Core/Game/Monster/Mods/Essence*.cs
    const string FirePulseAo = "Metadata/Effects/Spells/pulses/firepulse.ao";
    const string IcePulseAo = "Metadata/Effects/Spells/pulses/icepulse.ao";
    const string LightningPulseAo = "Metadata/Effects/Spells/pulses/lightningpulse.ao";
    const string ChaosPulseAo = "Metadata/Effects/Spells/pulses/chaospulse.ao";
    const string MeteorExplosionAo = "Metadata/Effects/Spells/monsters_effects/fire_elemental/meteor/meteorexplosion.ao";
    const string RuneExplosionAo = "Metadata/Effects/Spells/monsters_effects/act4/Malachai/rune_circle/explosion.ao";
    const string FrostBombExplosionAo = "Metadata/Effects/Spells/frost_bomb/ice_discharge.ao";
    const string SorrowVortexAo = "Metadata/Effects/Spells/frost_bolt/sml_maelstrom.ao";
    const string SpiteShockedAo = "Metadata/Effects/Spells/ground_effects/lightning/lightning_ground_01.ao";
    const string GrabHandAo = "Metadata/Effects/Spells/monsters_effects/essence/demon_grasp/demon_grasp.ao";
    const string BloodOrbAo = "Metadata/Effects/Spells/monsters_effects/essence/bloodball/rig.ao";
    const string ChaosImpactAo = "Metadata/Effects/Spells/monsters_effects/League_Incursion/diversefx/projectiles/chaos/chaosimpact.ao";
    const string SpiderMortarAo = "Metadata/Effects/Spells/monsters_effects/essence/spidermortar/spidermortarimpact.ao";
    const string StormCallImpactAo = "Metadata/Effects/Spells/monsters_effects/storm_call/stormcall_impact.ao";
    const string ColdStormImpactAo = "Metadata/Effects/Spells/monsters_effects/coldstorm_call/coldstormcall_impact.ao";
    const string FlameblastExplodeAo = "Metadata/Effects/Spells/monsters_effects/flameblast/flameblast_explode_large.ao";
    const string CausticGroundAo = "Metadata/Effects/Spells/ground_effects/caustic/caustic_02.ao";
    const string FleshBoulderExplodeAo = "Metadata/Effects/Spells/monsters_effects/League_Faridun/FleshHulk/fleshboulder_explode.ao";
    const string HeraldLightningAo = "Metadata/Effects/Spells/herald/lightning/lightning_strike_herald.ao";

    // Verified friendly summon varieties
    const string KaruiSpiritVariety = "Metadata/Monsters/Ancestor/EssenceKaruiSpiritMovingAxe";
    const string SpectralSkullVariety = "Metadata/Monsters/SummonedSkull/SpectralSummonedSkull";
    const string DoubtSpiderVariety = "Metadata/Monsters/Spiders/EssenceSpiderThornViperStrike";

    const double TickInterval = 0.5;
    const double TargetSearchRadius = 55.0;
    const int MaxActiveSummons = 3;
    const double SummonLifetimeSeconds = 8.0;
    const int MaxProcsPerTick = 2;

    sealed class FriendlySummon
    {
        public uint Id;
        public required SpawnedMonster Monster;
        public double ExpiresAt;
        public double NextAttackAt;
        public double NextMoveAt;
    }

    sealed class SkillState
    {
        public double LastTickAt = double.NegativeInfinity;
        public readonly Dictionary<string, double> NextReady = new(StringComparer.Ordinal);
        public readonly List<FriendlySummon> Summons = [];
        public readonly List<string> ScratchMods = [];
        public readonly List<FriendlySummon> ScratchSummons = [];
    }

    readonly ConditionalWeakTable<Player, SkillState> _states = new();

    public void Clear(Player player)
    {
        if (!_states.TryGetValue(player, out var state)) return;
        state.NextReady.Clear();
        DespawnAllSummons(player, state);
    }

    public void Step(Player player, double now, FieldInfo? stacksField, FieldInfo? lockField)
    {
        if (player.Closed || player.LeavingArea || player.Paused || player.PlayerLife == 0)
            return;

        bool hasState = _states.TryGetValue(player, out var state);
        if (player.StolenMods.Count == 0 && (!hasState || state!.Summons.Count == 0))
            return;

        state ??= _states.GetOrCreateValue(player);
        if (now - state.LastTickAt < TickInterval)
            return;
        state.LastTickAt = now;

        // Always step active friendly summons (movement, attacks, expiry).
        if (state.Summons.Count > 0)
            StepSummons(player, state, now);

        if (player.StolenMods.Count == 0)
            return;

        if (stacksField?.GetValue(player.StolenMods) is not IDictionary stacks
            || lockField?.GetValue(player.StolenMods) is not Lock gate)
            return;

        // Snapshot active mod IDs that have skill behaviours (reused buffer -> 0 allocations per tick).
        var catalog = global::Game.ItemsFor(player).Mods;
        var activeSkillMods = state.ScratchMods;
        activeSkillMods.Clear();
        lock (gate)
        {
            foreach (DictionaryEntry e in stacks)
            {
                if (e.Key is not ushort hash || catalog.ByHash(hash) is not { } row) continue;
                string id = row.Id;
                if (HasActiveSkillBehaviour(id))
                    activeSkillMods.Add(id);
            }
        }

        if (activeSkillMods.Count == 0)
            return;

        // Find nearest hostile target within range; skip firing when no enemies are around.
        var playerPos = player.Walk.Position(now);
        var nearest = FindNearestHostile(player, playerPos, TargetSearchRadius, now);
        if (nearest is null)
            return;

        var targetPos = nearest.Value.Pos;
        double baseDmg = (global::Game.Monsters.BaseDamage(player.Pools.Level) ?? 12) * 3.2;
        int procs = 0;

        for (int i = 0; i < activeSkillMods.Count && procs < MaxProcsPerTick; i++)
        {
            string modId = activeSkillMods[i];
            if (TryTriggerSkill(player, state, modId, playerPos, targetPos, baseDmg, now))
                procs++;
        }
    }

    static bool HasActiveSkillBehaviour(string id) =>
        id.StartsWith("EssenceDaemon", StringComparison.Ordinal)
        || id.StartsWith("EssenceBallLightningDaemon", StringComparison.Ordinal)
        || id.StartsWith("EssenceElementalSummonedOnDeath", StringComparison.Ordinal)
        || id.StartsWith("EssenceHorrorCharges", StringComparison.Ordinal)
        || id.StartsWith("DecayOnHitEssenceMonster", StringComparison.Ordinal)
        || id.Equals("EssenceFaridunDaemon", StringComparison.Ordinal)
        || id.Equals("TormentHauntedMonsterArsonistSpirit", StringComparison.Ordinal)
        || id.Equals("TormentHauntedMonsterExperimenter", StringComparison.Ordinal)
        || id.Equals("TormentHauntedMonsterPoisoner", StringComparison.Ordinal)
        || id.Equals("TormentHauntedMonsterFreezer", StringComparison.Ordinal)
        || id.StartsWith("MonsterAffliction", StringComparison.Ordinal);

    bool TryTriggerSkill(
        Player player,
        SkillState state,
        string modId,
        (int X, int Y) playerPos,
        (int X, int Y) targetPos,
        double baseDmg,
        double now)
    {
        // --- Essence Summons (Karui Spirits, Spectral Skulls, Spiders) ---
        if (modId.StartsWith("EssenceDaemonSummonKaruiSpirit", StringComparison.Ordinal))
            return TryFireSummon(player, state, "karui", KaruiSpiritVariety, playerPos, now, cooldown: 4.5);

        if (modId.StartsWith("EssenceDaemonSummonGhost", StringComparison.Ordinal)
            || modId.Equals("EssenceDaemonInsanity1", StringComparison.Ordinal))
        {
            bool fired = TryFireSummon(player, state, "skull", SpectralSkullVariety, playerPos, now, cooldown: 4.5);
            if (modId.Equals("EssenceDaemonInsanity1", StringComparison.Ordinal) && Ready(state, "insanity_storm", now, 3.5))
            {
                FireBurst(player, targetPos, 20, DamageType.Lightning, baseDmg * 1.2, "Essence of Insanity Storm Call", StormCallImpactAo);
                return true;
            }
            return fired;
        }

        if (modId.StartsWith("EssenceDaemonSummonSpiders", StringComparison.Ordinal))
        {
            bool fired = TryFireSummon(player, state, "spider", DoubtSpiderVariety, playerPos, now, cooldown: 4.5);
            if (fired)
                FireBurst(player, targetPos, 18, DamageType.Chaos, baseDmg, "Essence of Doubt Mortar", SpiderMortarAo);
            return fired;
        }

        // --- Essence Pulses & Niche Attacks ---
        if (modId.StartsWith("EssenceDaemonPulseFire", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_fire_pulse", playerPos, 28, DamageType.Fire, baseDmg, "Essence of Anger Fire Nova", FirePulseAo, now, 3.5);

        if (modId.StartsWith("EssenceDaemonPulseCold", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_cold_pulse", playerPos, 28, DamageType.Cold, baseDmg, "Essence of Hatred Ice Nova", IcePulseAo, now, 3.5);

        if (modId.StartsWith("EssenceDaemonPulseLightning", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_light_pulse", playerPos, 28, DamageType.Lightning, baseDmg, "Essence of Wrath Lightning Nova", LightningPulseAo, now, 3.5);

        if (modId.StartsWith("EssenceDaemonPulseChaos", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_chaos_pulse", playerPos, 28, DamageType.Chaos, baseDmg, "Essence of Misery Chaos Nova", ChaosPulseAo, now, 3.5);

        if (modId.StartsWith("EssenceBallLightningDaemon", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_torment_ball", targetPos, 20, DamageType.Lightning, baseDmg * 1.1, "Essence of Torment Lightning", HeraldLightningAo, now, 3.5);

        if (modId.StartsWith("EssenceElementalSummonedOnDeath", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_anguish_meteor", targetPos, 22, DamageType.Fire, baseDmg * 1.35, "Essence of Anguish Meteor", MeteorExplosionAo, now, 4.0);

        if (modId.StartsWith("EssenceDaemonFireRuneTrap", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_rage_trap", targetPos, 22, DamageType.Fire, baseDmg * 1.25, "Essence of Rage Fire Rune", RuneExplosionAo, now, 4.0);

        if (modId.StartsWith("EssenceDaemonArcticGolemOnDeath", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_suffering_frost", targetPos, 22, DamageType.Cold, baseDmg * 1.25, "Essence of Suffering Frost Bomb", FrostBombExplosionAo, now, 4.0);

        if (modId.StartsWith("EssenceDaemonTotemGroundEffectVortex", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_sorrow_vortex", targetPos, 22, DamageType.Cold, baseDmg * 1.1, "Essence of Sorrow Vortex", SorrowVortexAo, now, 4.0);

        if (modId.StartsWith("EssenceDaemonSummonShockedGroundTotems", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_spite_shock", targetPos, 22, DamageType.Lightning, baseDmg * 1.1, "Essence of Spite Shocked Ground", SpiteShockedAo, now, 4.0);

        if (modId.StartsWith("EssenceDaemonGrab", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_envy_grab", targetPos, 20, DamageType.Chaos, baseDmg * 1.15, "Essence of Envy Grasp", GrabHandAo, now, 4.0);

        if (modId.StartsWith("EssenceDaemonSummonBloodProjectileDaemon", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_greed_blood", targetPos, 20, DamageType.Physical, baseDmg * 1.15, "Essence of Greed Blood Orb", BloodOrbAo, now, 3.5);

        if (modId.StartsWith("EssenceDaemonSummonLivingCrystal", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_woe_crystal", targetPos, 20, DamageType.Cold, baseDmg * 1.2, "Essence of Woe Living Crystal", FrostBombExplosionAo, now, 4.0);

        if (modId.StartsWith("EssenceDaemonSummonChaosGolem", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_dread_chaos", targetPos, 22, DamageType.Chaos, baseDmg * 1.25, "Essence of Dread Chaosstorm", ChaosImpactAo, now, 4.0);

        if (modId.Equals("EssenceDaemonHysteria1", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_hysteria_blast", targetPos, 24, DamageType.Fire, baseDmg * 1.4, "Essence of Hysteria Flameblast", FlameblastExplodeAo, now, 4.0);

        if (modId.Equals("EssenceDaemonHorror1", StringComparison.Ordinal)
            || modId.StartsWith("EssenceHorrorCharges", StringComparison.Ordinal))
        {
            if (!Ready(state, "e_horror_cascade", now, 4.0)) return false;
            FireBurst(player, targetPos, 22, DamageType.Cold, baseDmg * 1.35, "Essence of Horror Cold Cascade", ColdStormImpactAo);
            global::Game.ChargesOf(player).Enqueue(new ChargeEvent.Grant((ChargeType)global::Game.AreaRng(player).Next(3), 1, "Essence of Horror"));
            return true;
        }

        if (modId.Equals("EssenceDaemonDelirium1", StringComparison.Ordinal)
            || modId.StartsWith("DecayOnHitEssenceMonster", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_delirium_decay", targetPos, 22, DamageType.Chaos, baseDmg * 1.3, "Essence of Delirium Decay", CausticGroundAo, now, 3.5);

        if (modId.Equals("EssenceFaridunDaemon", StringComparison.Ordinal))
            return TryFireBurst(player, state, "e_desolation_boulder", targetPos, 22, DamageType.Physical, baseDmg * 1.3, "Essence of Desolation Boulder", FleshBoulderExplodeAo, now, 4.0);

        // --- Tormented Spirit Grip Skills ---
        if (modId.Equals("TormentHauntedMonsterArsonistSpirit", StringComparison.Ordinal))
            return TryFireBurst(player, state, "t_arsonist", targetPos, 22, DamageType.Fire, baseDmg * 1.25, "Arsonist's Grip Firestorm", MeteorExplosionAo, now, 3.5);

        if (modId.Equals("TormentHauntedMonsterExperimenter", StringComparison.Ordinal))
            return TryFireBurst(player, state, "t_storm", targetPos, 22, DamageType.Lightning, baseDmg * 1.25, "Storm Cultist's Grip", StormCallImpactAo, now, 3.5);

        if (modId.Equals("TormentHauntedMonsterPoisoner", StringComparison.Ordinal))
            return TryFireBurst(player, state, "t_poison", playerPos, 26, DamageType.Chaos, baseDmg * 1.2, "Alchemist's Grip Poison Nova", ChaosPulseAo, now, 3.5);

        if (modId.Equals("TormentHauntedMonsterFreezer", StringComparison.Ordinal))
            return TryFireBurst(player, state, "t_freezer", playerPos, 26, DamageType.Cold, baseDmg * 1.2, "Aurora Cultist's Grip Ice Nova", IcePulseAo, now, 3.5);

        // --- Delirium Niche Skills ---
        if (modId.StartsWith("MonsterAffliction", StringComparison.Ordinal))
        {
            if (modId.Contains("Cold", StringComparison.Ordinal) || modId.Contains("Frost", StringComparison.Ordinal))
                return TryFireBurst(player, state, "d_cold", targetPos, 22, DamageType.Cold, baseDmg * 1.25, "Delirium Cold Cascade", ColdStormImpactAo, now, 3.5);
            if (modId.Contains("Fire", StringComparison.Ordinal))
                return TryFireBurst(player, state, "d_fire", targetPos, 22, DamageType.Fire, baseDmg * 1.25, "Delirium Flameblast", FlameblastExplodeAo, now, 3.5);
            if (modId.Contains("Lightning", StringComparison.Ordinal))
                return TryFireBurst(player, state, "d_light", targetPos, 22, DamageType.Lightning, baseDmg * 1.25, "Delirium Storm", StormCallImpactAo, now, 3.5);
            if (modId.Contains("Physical", StringComparison.Ordinal) || modId.Contains("Slamma", StringComparison.Ordinal))
                return TryFireBurst(player, state, "d_phys", targetPos, 22, DamageType.Physical, baseDmg * 1.25, "Delirium Slam", FleshBoulderExplodeAo, now, 3.5);
        }

        return false;
    }

    static bool Ready(SkillState state, string key, double now, double cooldown)
    {
        if (state.NextReady.TryGetValue(key, out double readyAt) && now < readyAt)
            return false;
        state.NextReady[key] = now + cooldown;
        return true;
    }

    static bool TryFireBurst(
        Player player,
        SkillState state,
        string key,
        (int X, int Y) center,
        double radius,
        DamageType type,
        double rawDamage,
        string label,
        string effectAo,
        double now,
        double cooldown)
    {
        if (!Ready(state, key, now, cooldown))
            return false;
        FireBurst(player, center, radius, type, rawDamage, label, effectAo);
        return true;
    }

    static void FireBurst(
        Player player,
        (int X, int Y) center,
        double radius,
        DamageType type,
        double rawDamage,
        string label,
        string effectAo)
    {
        _ = AreaFrames.Start(() => ExecuteBurstAsync(player, center, radius, type, rawDamage, label, effectAo));
    }

    static async Task ExecuteBurstAsync(
        Player player,
        (int X, int Y) center,
        double radius,
        DamageType type,
        double rawDamage,
        string label,
        string effectAo)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return;
        double now = global::Game.AreaTime(player);

        uint fxId = player.TakeObjectId();
        var fx = new EffectObject(center.X, center.Y, effectAo);
        if (await global::Game.SendWorldCreate(player, fxId,
            InstanceEntities.CreateObject(fxId, InstanceEntities.ObjectTypeHash(EffectObject.TypePath), fx.Blob()),
            $"0x02bb {label}"))
        {
            await global::Game.SendWorldRecord(player, fxId, InstanceProtocol.EnterWakeZone(fxId), $"{label} wake");
            global::Game.RemoveAfterDelay(player, fxId, 1.6, $"remove {label}");
        }

        double r2 = radius * radius;
        var hits = new List<(uint Id, SpawnedMonster Monster, int Damage)>();
        using (global::Game.ProjectileMutation(player, advance: false))
        {
            foreach (var (id, m) in player.Area.Monsters)
            {
                if (!m.Hostile || m.Dead || m.Life == 0 || m.Invulnerable || m.EntranceGrace) continue;
                var pos = m.Walk.Position(now);
                double dx = pos.X - center.X, dy = pos.Y - center.Y;
                if (dx * dx + dy * dy > r2) continue;
                double mitigated = rawDamage * DamageModel.Mitigate(1.0, m.Effects.Resistance(type), MonsterModEffects.MaxResistance);
                int whole = (int)Math.Round(mitigated);
                if (whole > 0) hits.Add((id, m, whole));
            }
        }

        foreach (var (id, m, dmg) in hits)
        {
            if (!m.Dead && m.Life > 0 && !player.Closed && !player.LeavingArea)
                await global::Game.HitMonster(player, id, m, dmg, label, log: false);
        }
    }

    static bool TryFireSummon(
        Player player,
        SkillState state,
        string key,
        string varietyPath,
        (int X, int Y) origin,
        double now,
        double cooldown)
    {
        if (state.Summons.Count >= MaxActiveSummons) return false;
        if (!Ready(state, key, now, cooldown)) return false;

        var variety = global::Game.Monsters.Find(varietyPath);
        if (variety is not { Supported: true }) return false;

        byte level = (byte)Math.Clamp(player.Pools.Level, 1, 100);
        var rng = global::Game.AreaRng(player);
        double angle = rng.NextDouble() * Math.PI * 2;
        var at = player.Layout.Near((origin.X + (int)Math.Round(Math.Cos(angle) * 8),
            origin.Y + (int)Math.Round(Math.Sin(angle) * 8)));

        _ = AreaFrames.Start(async () =>
        {
            if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return;
            uint id = await global::Game.SpawnMonster(
                player, variety, level, MonsterRarity.Normal, at.X, at.Y,
                friendly: true, mods: null, unrisen: false, alone: true, scripted: true,
                extraStats: [(Stat.BaseCannotBeDamaged, 1)], log: false);
            if (id == 0 || !player.Area.Monsters.TryGetValue(id, out var monster)) return;

            monster.NoRewards = true;
            monster.Aggro = false;
            double spawnedAt = global::Game.AreaTime(player);
            lock (state.Summons)
            {
                state.Summons.Add(new FriendlySummon
                {
                    Id = id,
                    Monster = monster,
                    ExpiresAt = spawnedAt + SummonLifetimeSeconds,
                    NextAttackAt = spawnedAt + 0.6,
                    NextMoveAt = spawnedAt,
                });
            }
        });

        return true;
    }

    static void StepSummons(Player player, SkillState state, double now)
    {
        var snapshot = state.ScratchSummons;
        snapshot.Clear();
        lock (state.Summons)
        {
            if (state.Summons.Count == 0) return;
            snapshot.AddRange(state.Summons);
        }

        double baseHit = (global::Game.Monsters.BaseDamage(player.Pools.Level) ?? 12) * 2.5;
        var playerPos = player.Walk.Position(now);

        foreach (var s in snapshot)
        {
            if (now >= s.ExpiresAt || s.Monster.Dead || !player.Area.Monsters.ContainsKey(s.Id))
            {
                RemoveSummon(player, state, s);
                continue;
            }

            var pos = s.Monster.Walk.Position(now);
            var target = FindNearestHostile(player, pos, 60.0, now)
                ?? FindNearestHostile(player, playerPos, 60.0, now);
            if (target is null) continue;

            double dx = target.Value.Pos.X - pos.X;
            double dy = target.Value.Pos.Y - pos.Y;
            double dist2 = dx * dx + dy * dy;

            if (dist2 <= 18.0 * 18.0 && now >= s.NextAttackAt)
            {
                s.NextAttackAt = now + 1.1;
                var m = target.Value.Monster;
                uint mid = target.Value.Id;
                int dmg = Math.Max(1, (int)Math.Round(baseHit * DamageModel.Mitigate(1.0, m.Effects.Resistance(DamageType.Physical), MonsterModEffects.MaxResistance)));
                _ = AreaFrames.Start(async () =>
                {
                    if (!m.Dead && m.Life > 0 && !player.Closed && !player.LeavingArea)
                        await global::Game.HitMonster(player, mid, m, dmg, "Stolen Essence Summon", log: false);
                });
            }
            else if (dist2 > 12.0 * 12.0 && now >= s.NextMoveAt)
            {
                s.NextMoveAt = now + 0.65;
                var dest = target.Value.Pos;
                int gen = ++s.Monster.ActionGeneration;
                _ = AreaFrames.Start(async () =>
                {
                    if (player.Closed || player.LeavingArea || s.Monster.Dead) return;
                    double t = global::Game.AreaTime(player);
                    var here = s.Monster.Walk.Position(t);
                    s.Monster.Walk.Order(dest.X, dest.Y, t);
                    await global::Game.SendWorldRecord(player, s.Id,
                        InstanceProtocol.ActionStarted(s.Id, here.X, here.Y, dest.X, dest.Y, 0x2909, player.NextActionSequence(), player.MonsterOrderFlags),
                        "stolen summon move");
                });
            }
        }
    }

    static void RemoveSummon(Player player, SkillState state, FriendlySummon s)
    {
        lock (state.Summons)
            state.Summons.Remove(s);

        if (player.Area.Monsters.Remove(s.Id, out var m))
        {
            m.Dead = true;
            m.Life = 0;
            m.ActionGeneration++;
        }
        if (!player.Closed && !player.LeavingArea)
            _ = AreaFrames.Start(() => global::Game.SendWorldRemoval(player, s.Id, "stolen summon expired"));
    }

    static void DespawnAllSummons(Player player, SkillState state)
    {
        List<FriendlySummon> all;
        lock (state.Summons)
        {
            if (state.Summons.Count == 0) return;
            all = [.. state.Summons];
            state.Summons.Clear();
        }
        foreach (var s in all)
        {
            if (player.Area.Monsters.Remove(s.Id, out var m))
            {
                m.Dead = true;
                m.Life = 0;
                m.ActionGeneration++;
            }
            if (!player.Closed && !player.LeavingArea)
                _ = AreaFrames.Start(() => global::Game.SendWorldRemoval(player, s.Id, "stolen summon cleared"));
        }
    }

    static (uint Id, SpawnedMonster Monster, (int X, int Y) Pos)? FindNearestHostile(
        Player player, (int X, int Y) from, double maxRadius, double now)
    {
        double bestD2 = maxRadius * maxRadius;
        (uint Id, SpawnedMonster Monster, (int X, int Y) Pos)? best = null;
        using (global::Game.ProjectileMutation(player, advance: false))
        {
            foreach (var (id, m) in player.Area.Monsters)
            {
                if (!m.Hostile || m.Dead || m.Life == 0 || m.Invulnerable || m.EntranceGrace) continue;
                var pos = m.Walk.Position(now);
                double dx = pos.X - from.X, dy = pos.Y - from.Y;
                double d2 = dx * dx + dy * dy;
                if (d2 <= bestD2)
                {
                    bestD2 = d2;
                    best = (id, m, pos);
                }
            }
        }
        return best;
    }
}
