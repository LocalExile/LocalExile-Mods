using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Mirage;

/// <summary>
/// The Mirage league (3.28) as content for every league: a captive djinn in maps, Varashta's Wishes, the Mirage
/// of the map with its Astral Chain, Zarokh's anomalies and the Djinn's caches.
/// </summary>
public sealed class MirageMod : IMod, IDisposable
{
    internal static MirageSettings Settings { get; private set; } = new();
    static Action<string>? _log;
    static volatile IModuleLifetime? _lifetime;
    Action<string>? _logSink;

    internal static void Log(string message) => _log?.Invoke(message);

    /// <summary>This load's generation; a continuation captured under an older generation is stale and stops.</summary>
    internal static long Generation => _lifetime?.Generation ?? 0;

    internal static bool IsCurrent(long generation) =>
        _lifetime is { IsActive: true } lifetime && lifetime.Generation == generation;

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        var lifetime = mod.Lifetime;
        long generation = lifetime.Generation;
        _lifetime = lifetime;
        Settings = MirageSettings.Clamp(mod.Settings<MirageSettings>());
        _logSink = mod.Log;
        _log = _logSink;

        mod.Lifetime.Own(GameEvents.AreaRuleset.Add(id, MirageSource.Ruleset));
        mod.Lifetime.Own(GameEvents.AreaPopulated.Add(id, area =>
        {
            MirageSource.Populated(area);
            MirageRealm.Populated(area);
            return Task.CompletedTask;
        }));
        mod.Lifetime.Own(GameEvents.AreaGenerated.Add(id, async player =>
        {
            await MirageSource.Generated(player);
            await MirageRealm.Generated(player);
        }));
        mod.Lifetime.Own(GameEvents.PlayerEntered.Add(id, async player =>
        {
            await MirageSource.Entered(player);
            await MirageRealm.Entered(player);
        }));
        mod.Lifetime.Own(GameEvents.MonsterKilled.Add(id, Killed));
        // Minion, totem, damage over time and party kills raise only Kill. A guard counts once by its object id, so a
        // kill heard on both events counts once. The handler runs inside the kill's commit: the work goes in Later.
        mod.Lifetime.Own(GameEvents.Kill.Add(id, kill =>
        {
            MirageWishes.Kill(kill);
            if (!MirageSource.IsGuard(kill.VarietyId)) return;
            var monster = ModMonster(kill.Monster, kill.At);
            kill.Later(() => Killed(new MonsterKill(kill.Player, monster)));
        }));
        mod.Lifetime.Own(GameEvents.RulesetEvent.Add(id, MirageSource.RulesetEvent));
        mod.Lifetime.Own(GameEvents.NpcQuestConversation.Add(id, MirageSource.Conversation));
        mod.Lifetime.Own(GameEvents.RulesetAction(MirageData.RulesetRow).Add(id, MirageSource.Action));
        mod.Lifetime.Own(GameEvents.ObjectUse.Add(id, async (player, use, requestedAt) =>
            await MirageSource.Use(player, use, requestedAt) || await MirageRealm.Use(player, use, requestedAt)
            || await MirageWishes.Use(player, use, requestedAt) || await MirageReflection.Use(player, use, requestedAt)));
        mod.Lifetime.Own(GameEvents.PortalBlocked.Add(id, MirageSource.IsMirage));
        mod.Lifetime.Own(GameEvents.TravelRefusal.Add(id, MirageRealm.Refusal));
        mod.Lifetime.Own(GameEvents.GrantedSkills.Add(id, player => MirageRealm.Skills(player, generation)));
        mod.Lifetime.Own(GameEvents.SkillBarBuilding.Add(id,
            (player, ids) => MirageRealm.OnSkillBarBuilding(player, ids, generation)));
        mod.Lifetime.Own(GameEvents.Drops.Add(id, MirageMaps.Drops));
        // The wishes' effects LocalExile does not apply itself (MirageWishes).
        mod.Lifetime.Own(MirageWishes.Overlay(id));
        mod.Lifetime.Own(GameEvents.Drops.Add(id, MirageWishes.Drops));
        mod.Lifetime.Own(GameEvents.ChestDrops.Add(id, MirageWishes.ChestDrops));
        mod.Lifetime.Own(GameEvents.CurrencyUse.Add(id, MirageCoins.Use));
        // The Wish for Providence: the Nameless Seer's gift window (MirageProvidence).
        mod.Lifetime.Own(GameEvents.NpcOption.Add(id, MirageProvidence.Option));
        mod.Lifetime.Own(GameEvents.NpcDialogueClosing.Add(id, MirageProvidence.Close));
        mod.Lifetime.Own(GameEvents.PlayerDied.Add(id, (player, _) => MirageProvidence.Close(player)));
        mod.Lifetime.Own(GameEvents.PlayerLeaving.Add(id, (player, _) => MirageProvidence.Close(player)));
        mod.Lifetime.Own(GameEvents.Packet(InstanceNpcs.BuyId).Add(id, MirageProvidence.Buy));
        mod.Lifetime.Own(GameEvents.Packet(InstanceNpcs.CtrlBuyId).Add(id, MirageProvidence.CtrlBuy));
        // The Wish for Reflection: the Reflecting Mist's window, in LakeRules (MirageReflection).
        mod.Lifetime.Own(GameEvents.AreaRuleset.Add(id, MirageReflection.Ruleset));
        mod.Lifetime.Own(GameEvents.RulesetAction(MirageReflection.LakeRules).Add(id, MirageReflection.Reflect));
        mod.Lifetime.Own(GameEvents.InventoryPick.Add(id, MirageReflection.Pick));
        mod.Lifetime.Own(GameEvents.Packet(0xfe).Add(id, MirageReflection.QuickPick));
        mod.Lifetime.Own(GameEvents.Packet(InstanceBench.CloseId).Add(id, MirageReflection.ClosePacket));
        mod.Lifetime.Own(GameEvents.PlayerDied.Add(id, async (player, _) => await MirageReflection.CloseWindow(player)));
        mod.Lifetime.Own(GameEvents.PlayerLeaving.Add(id, async (player, _) => await MirageReflection.CloseWindow(player, leaving: true)));

        // A reload while players are in a map with the encounter (or in a mirage): the objects were removed by the old
        // load's cleanup, so each such player builds them again from the instance's ContentState on its next frame.
        // Only the players already in an area now: later arrivals build through AreaGenerated / PlayerEntered.
        var present = new System.Collections.Concurrent.ConcurrentDictionary<Player, byte>(
            global::Program.Instances.Snapshot().SelectMany(i => i.InGamePlayers()).Select(p => KeyValuePair.Create(p, (byte)0)));
        foreach (var player in present.Keys)
            if (!player.Closed && !player.LeavingArea && MirageSource.IsMirage(player))
                _ = MirageSource.Settle(RefreshSkills(player, generation));
        // In a mirage, each frame also watches for a player near one of Zarokh's anomalies and renews the wishes' buffs.
        mod.Lifetime.Own(GameEvents.PlayerLeaving.Add(id, (player, reason) =>
        {
            present.TryRemove(player, out _);
            return Task.CompletedTask;
        }));
        mod.Lifetime.Own(GameEvents.AreaTick.Add(id, player =>
        {
            var rebuild = present.TryRemove(player, out _)
                && (MirageSource.NeedsBuild(player) || MirageRealm.NeedsBuild(player))
                ? Rebuild(player.Instance) : null;
            Func<Player, double, Task>?[] work = [rebuild, MirageRealm.Watch(player), MirageWishes.Watch(player), MirageVolatiles.Watch(player)];
            var all = work.OfType<Func<Player, double, Task>>().ToArray();
            if (all.Length <= 1) return all.FirstOrDefault();
            return async (p, seconds) =>
            {
                foreach (var step in all) await step(p, seconds);
            };
        }));
        mod.Lifetime.Own(new Cleanup(() =>
        {
            if (ReferenceEquals(_lifetime, lifetime)) _lifetime = null;
            var inMirage = global::Program.Instances.Snapshot()
                .SelectMany(i => i.InGamePlayers())
                .Where(p => !p.Closed && !p.LeavingArea && MirageSource.IsMirage(p))
                .Distinct()
                .ToList();
            MirageSource.Clear();
            MirageRealm.Clear();
            MirageRegion.Clear();
            MirageWishes.Clear();
            MirageShockwave.Clear();
            MirageProvidence.Clear();
            MirageReflection.Clear();
            MirageVolatiles.Clear();
            foreach (var player in inMirage) _ = MirageSource.Settle(RefreshSkills(player, unloadModId: id));
        }));

        mod.Log($"Mirage: a captive djinn in {(Settings.mirage_chance == MirageTuning.GameChance
            ? "the game's share of maps (5% of the Atlas's, 8% of older ones)" : $"{Settings.mirage_chance}% of maps")}; {MirageTuning.For(null)}; "
            + $"{Settings.empowered_chance}% of maps dropped by Astral-touched Mirage map bosses are Empowered Mirage maps");
    }

    public void Dispose()
    {
        if (ReferenceEquals(_log, _logSink)) _log = null;
        _logSink = null;
    }

    /// <summary>Refreshes the actor skill list (0x2bc) and skill bar (0x0053) on the player's area frame, adding or
    /// removing the Mirage return skill after a reload or disable. A reload refresh is generation-gated, and an
    /// unload refresh checks the host's shared loaded-mod state, which survives the reload's new load context.</summary>
    static Task RefreshSkills(Player player, long? generation = null, string? unloadModId = null)
    {
        bool LocalValid() => !player.Closed && !player.LeavingArea;
        bool StillValid() => LocalValid() && (generation is long g
            ? IsCurrent(g)
            : unloadModId is { Length: > 0 } && !Program.ServerMods.IsLoaded(unloadModId));
        var area = player.Area;
        if (!StillValid() || !ReferenceEquals(player.Area, area)) return Task.CompletedTask;
        return player.Frames.Run(async () =>
        {
            if (!StillValid() || !ReferenceEquals(player.Area, area)) return;
            await SendSkills(player);
            if (!StillValid() || !ReferenceEquals(player.Area, area)) return;
            if (!HasEmptyBar(player)) return;
            // 0x02bc is queued into the current frame; wait past it before sending the unqueued 0x0053 clear.
            await AreaDelay(player, (2 * FrameMs + 16) / 1000.0);
            if (!StillValid() || !ReferenceEquals(player.Area, area)) return;
            await Send(player, [], "0x0053 skill bar clear after Mirage unload",
                still: () => LocalValid() && ReferenceEquals(player.Area, area)
                    && (generation is long g2 ? IsCurrent(g2) : true),
                atGate: () =>
                {
                    if (!LocalValid() || !ReferenceEquals(player.Area, area)) return null;
                    if (generation is long g3 && !IsCurrent(g3)) return null;
                    // Re-read bindings, weapon set and extra skills immediately before the packet is built: a reload or
                    // a player change during the delay must not be overwritten by a stale empty 0x0053. When
                    // WorldOutput.Started is true, Send(Player, ...) runs atGate synchronously on the frame thread
                    // (not under SendGate), matching Skills.SendSkillBar; the generation/ExtraSkills checks gate it.
                    return NeedsBarClear(player, out var ids, out ushort attackInPlace, out ushort mask52)
                        ? InstanceProtocol.SkillBar(ids, attackInPlace, mask52) : null;
                });
        });
    }

    static bool HasEmptyBar(Player player)
    {
        if (CharacterSaves.Load(CharacterName(player)) is not { } save) return false;
        byte weaponSet = ItemsOf(player).WeaponSet;
        return CharacterSaves.SkillBarForSet(save, weaponSet).Count == 0
            && GameEvents.ExtraSkills(player).Count == 0;
    }

    // SkillBarRecord is null for a character with no saved bar and no extra skills; still clear a bar the removed Mirage
    // return skill may have been sent on.
    static bool NeedsBarClear(Player player, out ushort[] ids, out ushort attackInPlace, out ushort mask52)
    {
        ids = [];
        attackInPlace = 0;
        mask52 = 0;
        if (CharacterSaves.Load(CharacterName(player)) is not { } save) return false;
        byte weaponSet = ItemsOf(player).WeaponSet;
        var saved = CharacterSaves.SkillBarForSet(save, weaponSet);
        if (saved.Count > 0 || GameEvents.ExtraSkills(player).Count > 0) return false;
        ids = SkillBarIds(player, saved);
        var (savedAip, savedMask) = CharacterSaves.SkillBarOptions(save, weaponSet);
        attackInPlace = savedAip ?? AttackInPlaceDefaults(player, ids);
        mask52 = savedMask ?? 0;
        return true;
    }

    static async Task Killed(MonsterKill kill)
    {
        await MirageSource.Killed(kill);
        await MirageRealm.Killed(kill);
    }

    /// <summary>Area work that builds the player's encounter once, in the area's frame after this tick.</summary>
    static Func<Player, double, Task> Rebuild(object? instance)
    {
        int started = 0;
        long generation = MirageMod.Generation;
        return (player, seconds) =>
        {
            if (Volatile.Read(ref started) != 0) return Task.CompletedTask;
            if (!MirageMod.IsCurrent(generation) || player.Closed || player.LeavingArea
                || instance is null || !ReferenceEquals(player.Instance, instance))
            {
                Volatile.Write(ref started, 1);
                return Task.CompletedTask;
            }
            if (!MirageSource.NeedsBuild(player) && !MirageRealm.NeedsBuild(player))
            {
                Volatile.Write(ref started, 1);
                return Task.CompletedTask;
            }
            if (MirageSource.HasPendingSpawn(player)) return Task.CompletedTask;
            if (Interlocked.CompareExchange(ref started, 1, 0) != 0) return Task.CompletedTask;
            _ = MirageSource.Settle(AreaFrames.Start(async () =>
            {
                bool retry = false;
                try
                {
                    if (!MirageMod.IsCurrent(generation) || player.Closed || player.LeavingArea
                        || !ReferenceEquals(player.Instance, instance)) return;
                    await MirageSource.Entered(player, arrival: false);
                    if (!MirageMod.IsCurrent(generation) || player.Closed || player.LeavingArea
                        || !ReferenceEquals(player.Instance, instance)) return;
                    retry = MirageSource.NeedsBuild(player) && MirageSource.WasSpawnPending(player);
                    await MirageRealm.Entered(player, arrival: false);
                }
                finally
                {
                    if (retry) Volatile.Write(ref started, 0);
                }
            }));
            return Task.CompletedTask;
        };
    }

    sealed class Cleanup(Action clean) : IDisposable
    {
        public void Dispose() => clean();
    }
}
