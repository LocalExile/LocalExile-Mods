using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Necropolis;

public sealed partial class NecropolisMod
{
    const string ArimorNpcId = "Metadata/NPC/League/Necropolis/GraveyardKeeperNecropolis";

    /// <summary>C→S 0x180: the World panel's Necropolis pin (SpecialMapPins Necropolis), 7 bytes: u32 BE the waypoint
    /// object, u8 1 when Ctrl is held (sender 0x140aa3880). The framework lists it as a plain 7-byte message.</summary>
    const ushort VisitNecropolisId = 0x180;

    /// <summary>Commands.dat row 63 (WarpToNecropolis, "/necropolis") + 1.</summary>
    const byte WarpToNecropolisCommand = 64;
    const string NecropolisGraveType = "Metadata/Terrain/Leagues/Necropolis/Objects/NecropolisGrave";
    const string NecropolisGraveModel = "Metadata/Terrain/Leagues/Necropolis/Objects/NecropolisGrave01.ao";
    const string NecropolisCraftBeamAo = "Metadata/Effects/Environment/League_Necropolis/grave_craft/beam.ao";

    // NecropolisMain.arm's "default" spawn point is (276, 83); room origin in the generated grid is (SpawnX - 276, SpawnY - 83).
    const int RoomSpawnX = 276;
    const int RoomSpawnY = 83;
    const int RoomArimorX = 265;
    const int RoomArimorY = 307;

    sealed class HubInstanceState
    {
        public bool Spawned;
        /// <summary>Set once every grave and the Locker exist: a player entering before then waits for it.</summary>
        public volatile bool Ready;
        public uint ArimorId;
        public uint LockerId;
        public (int X, int Y) LockerAt;
        public readonly Dictionary<uint, int> ObjectToSlot = [];
        public readonly Dictionary<int, (uint ObjectId, int X, int Y, StateMachineData? States)> SlotToGrave = [];
    }

    /// <summary>The Necropolis Locker cabinet (MorgueLocker01), at its NecropolisMain.arm line in the morgue room.</summary>
    const string LockerType = "Metadata/MiscellaneousObjects/Necropolis/NecropolisLocker";
    const string LockerModel = "Metadata/Terrain/Doodads/Leagues/Necropolis/MorgueLocker01_01.ao";
    const int RoomLockerX = 403, RoomLockerY = 276;
    const float RoomLockerAngle = -1.5708f;

    readonly ConditionalWeakTable<InstanceState, HubInstanceState> _hubInstances = new();
    /// <summary>Connections already told the "necropolis" mod overlaps (weak: a closed connection is not kept).</summary>
    readonly ConditionalWeakTable<Player, object> _overlapTold = new();
    static List<(int X, int Y, float Angle, float Scale, float? Z)>? _graveRoomSpots;

    void HookHub(string id)
    {
        // C->S 0x180: World panel Necropolis special pin click
        GameEvents.Packet(VisitNecropolisId).Add(id, async (player, _) =>
        {
            _mod.Log($"necropolis: {player.Character.Name} clicked World Map Necropolis pin (0x0180)");
            await WarpToNecropolisAsync(player, "World panel Necropolis pin");
            return true;
        });

        // C->S 0x0016 command 64: /necropolis built-in client command
        GameEvents.Packet(InstanceItems.CommandId).Add(id, async (player, bytes) =>
        {
            var cmd = InstanceItems.ReadCommand(bytes);
            if (cmd.Id != WarpToNecropolisCommand) return false;
            await WarpToNecropolisAsync(player, "/necropolis");
            return true;
        });

        // Every player entering the hub (a party member, or anyone back in an instance still open: AreaGenerated fires only
        // for the instance's first entry, and the graves were created showing the first player's corpses) gets every grave
        // set to their own corpses, once the hub is ready, and their grave list.
        GameEvents.PlayerEntered.Add(id, player =>
        {
            if (!IsHub(player) || !_hubInstances.TryGetValue(player.Instance, out var hub))
                return Task.CompletedTask;
            RunInBackground("grave sync for a later player", async token =>
            {
                for (int waited = 0; !hub.Ready && waited < 100; waited++) await Task.Delay(100, token);
                if (!hub.Ready || player.Closed || player.LeavingArea || !IsHub(player)) return;
                await SyncGravesAsync(player, hub);
                await PushState(player);
            });
            return Task.CompletedTask;
        });

        // The "necropolis" mod (Necropolis Craft & Coffins) also handles Arimor, the Necropolis Locker and Filled Coffins, in
        // every league: when it runs beside this league, say so once per login, so its auto-collect and coffins are not a puzzle.
        GameEvents.PlayerEntered.Add(id, async player =>
        {
            if (global::ModHost.RankOf("necropolis") is null || !_overlapTold.TryAdd(player, new object())) return;
            await Tell(player, "The \"necropolis\" mod (Necropolis Craft & Coffins) is also on. It handles Arimor, the Necropolis Locker and Filled Coffins too, "
                + "so the two overlap in this league: turn it off while you play the Necropolis league.");
        });

        // Undertaker Arimor dialogue option ("Visit the Necropolis")
        GameEvents.NpcOption.Add(id, async talk =>
        {
            if (string.Equals(talk.Category, "VisitNecropolis", StringComparison.OrdinalIgnoreCase))
            {
                await Program.WorldOf(talk.Player).NpcClose("0x0084 close NPC dialogue for VisitNecropolis");
                await WarpToNecropolisAsync(talk.Player, "Arimor Visit the Necropolis");
                return true;
            }
            return false;
        });

        // Undertaker Arimor's "View Necropolis Morgue" (ViewNecropolisCorpses): Core's dialogue module (which runs before
        // mods) opens the Necropolis Locker for it, so the mod takes the option's C→S 0x0082 first and opens the Morgue's
        // corpse list instead. A client without the Necropolis client mod still gets the Locker.
        GameEvents.Packet(InstanceNpcs.OptionId).Add(id, async (player, bytes) =>
        {
            if (bytes.Length < 3 || !KnownLece(player)) return false;
            SpawnedNpc? npc;
            lock (player.Npcs) npc = player.Npcs.GetValueOrDefault(player.TalkingTo);
            if (npc?.Npc.Id != ArimorNpcId
                || Game.Npcs.TalkOf(npc.Npc, InstanceNpcs.ReadOption(bytes)) is not { Category: "ViewNecropolisCorpses" })
                return false;
            player.NpcListReturn = null;
            player.NpcWindowOpen = false;
            player.NpcOptionPicked = true;
            await Program.WorldOf(player).NpcClose("0x0084 close NPC dialogue for the Necropolis Morgue");
            await PushState(player);
            await Lece(player, "OpenMorgue", "{}");
            return true;
        });

        // Clicking any of the 88 in-world Necropolis Gravestones in The Necropolis
        GameEvents.ObjectUse.Add(id, async (player, use, at) =>
        {
            if (!IsHub(player)) return false;
            if (!_hubInstances.TryGetValue(player.Instance, out var hub)) return false;
            if (hub.LockerId != 0 && use.TargetId == hub.LockerId)
            {
                var world = Program.WorldOf(player);
                if (await world.WalkUpTo(hub.LockerAt.X, hub.LockerAt.Y, 8, at))
                    await world.OpenWindow(LeagueLockers.NecropolisWindow, InstanceWaypoints.NecropolisLockerUi, "0x007b open Necropolis Locker (0x51)");
                return true;
            }
            if (!hub.ObjectToSlot.TryGetValue(use.TargetId, out int slotIndex)) return false;

            if (KnownLece(player))
            {
                await PushState(player);
                await Lece(player, "OpenGraveyard", $"{{\"slot\":{slotIndex}}}");
            }
            else
            {
                var st = StateOf(player);
                CorpseEntry? existing;
                int total;
                lock (st)
                {
                    st.Graves.TryGetValue(slotIndex, out existing);
                    total = st.Graves.Count;
                }
                if (existing is not null)
                    await Tell(player, $"Grave #{slotIndex + 1} holds #{existing.Id} [{existing.Family} Lv{existing.Level}]: {existing.ModDisplay}. ({total}/88 filled)");
                else
                    await Tell(player, $"Grave #{slotIndex + 1} is empty ({total}/88 filled). Use /bury <corpseId> {slotIndex + 1} or open the Necropolis UI.");
            }
            return true;
        });

        // On entering any area: grant NecropolisAreaUnlocked (LQF 419), and populate The Necropolis hub
        GameEvents.AreaGenerated.Add(id, async player =>
        {
            // NecropolisAreaUnlocked (419: the World panel pin) and NecropolisLockerUnlocked (420: the Locker cabinet's Targetable)
            if (!player.Character.LeagueQuestFlags.Contains(NecropolisUnlockedLeagueFlag) || !player.Character.LeagueQuestFlags.Contains(NecropolisLockerLeagueFlag))
            {
                try { await Game.SetLeagueQuestFlags(player, [NecropolisUnlockedLeagueFlag, NecropolisLockerLeagueFlag]); }
                catch (Exception ex) { _mod.Log($"necropolis: failed setting LQF 419: {ex.Message}"); }
            }

            if (IsHub(player))
                await EnsureHubPopulatedAsync(player);
        });
    }

    async Task WarpToNecropolisAsync(Player player, string reason)
    {
        if (player.PlayerLife == 0 || player.Character.HardcoreDeathRecorded) return;
        if (AreaTransitionCatalog.HashOf(HubAreaId) is not { } hash)
        {
            await Tell(player, "The Necropolis area (NecropolisLeague) was not found in WorldAreas.");
            return;
        }
        if (player.Layout.Hash == hash)
        {
            await Tell(player, "You are already in The Necropolis.");
            return;
        }
        await Game.ChangeArea(player,
            new PendingTransfer(hash, 0, New: true, AtSpawn: true) { TransitionType = InstanceTransfer.TransitionWaypoint },
            reason);
    }

    static List<(int X, int Y, float Angle, float Scale, float? Z)> LoadGraveRoomSpots()
    {
        if (_graveRoomSpots is not null) return _graveRoomSpots;
        var list = new List<(int X, int Y, float Angle, float Scale, float? Z)>();
        if (ClientTables.TableOrNull("room_doodads") is { } doodads)
        {
            foreach (var r in doodads)
            {
                if (!string.Equals(r.TextOrNull("type"), NecropolisGraveType, StringComparison.Ordinal)) continue;
                int x = r.IntOrNull("x") ?? 0;
                int y = r.IntOrNull("y") ?? 0;
                float angle = (float)(r.RealOrNull("angle") ?? 0.0);
                float scale = (float)(r.RealOrNull("scale") ?? 0.8);
                float? z = r.RealOrNull("z") is double zv ? (float)zv : null;
                list.Add((x, y, angle, scale, z));
            }
        }
        // Order deterministically by Y then X (matching the 8x11 graveyard grid)
        list = [.. list.OrderBy(p => p.Y / 18).ThenBy(p => p.X)];
        _graveRoomSpots = list;
        return list;
    }

    async Task EnsureHubPopulatedAsync(Player player)
    {
        var hub = _hubInstances.GetOrCreateValue(player.Instance);
        lock (hub)
        {
            if (hub.Spawned) return;
            hub.Spawned = true;
        }

        int originX = player.Layout.SpawnX - RoomSpawnX;
        int originY = player.Layout.SpawnY - RoomSpawnY;

        // 1. Spawn Undertaker Arimor at his retail spot beside the waypoint & graveyard
        if (Game.Npcs.Find(ArimorNpcId) is { } arimor)
        {
            int ax = originX + RoomArimorX;
            int ay = originY + RoomArimorY;
            hub.ArimorId = await Game.SpawnNpc(player, arimor, ax, ay, 5.44f);
        }

        // 1b. The Necropolis Locker cabinet in the morgue room
        try { await SpawnLockerAsync(player, hub, originX, originY); }
        catch (Exception ex) { _mod.Log($"necropolis: Locker not placed: {ex.Message}"); }

        // 2. Spawn all 88 retail interactive Necropolis Gravestones at their exact NecropolisMain.arm positions
        var spots = LoadGraveRoomSpots();
        var info = QuestObjectTypes.Find(NecropolisGraveType);
        var types = ClientTables.TableOrNull("object_types");
        var shared = ObjectTypes.SharedStates();
        StateMachineData? baseSm = types is { Count: > 0 } && types.First("type", NecropolisGraveType) is { } row
            ? ObjectTypes.StateMachine(row, shared)
            : null;

        if (info is not null && QuestObject.CanSerialize(info.Components, baseSm is not null))
        {
            var st = StateOf(player);
            HashSet<int> filledSlots;
            lock (st) filledSlots = [.. st.Graves.Keys];

            int count = Math.Min(GraveCount, spots.Count);
            for (int i = 0; i < count; i++)
            {
                var (rx, ry, angle, scale, z) = spots[i];
                int gx = originX + rx;
                int gy = originY + ry;
                bool filled = filledSlots.Contains(i);
                var sm = baseSm;
                if (sm is not null)
                {
                    sm = sm.Set("has_corpse", filled ? 1 : 0);
                    sm = sm.Set("grave_full", filled ? 1 : 0);
                }

                uint gid = player.TakeObjectId();
                var obj = new QuestObject(gx, gy, info.Components, angle, Model: NecropolisGraveModel, Height: z ?? player.Layout.GroundHeight(gx, gy))
                {
                    StateMachine = sm,
                    Scale = scale,
                };
                byte[] blob = InstanceEntities.CreateObject(gid, InstanceEntities.ObjectTypeHash(NecropolisGraveType), obj.Blob());
                int interactIdx = info.Components.ToList().IndexOf("InteractionAction");
                // The interaction switch goes with the create (afterCreation), so a lockstep client reads it after the birth.
                if (!await Game.SendWorldCreate(player, gid, () => blob, $"0x02bb Necropolis Grave #{i + 1} at ({gx}, {gy})", wake: true, awaitBirth: false,
                    afterCreation: interactIdx < 0 ? null : () => [InstanceEntities.ComponentUpdate(gid, (byte)interactIdx, [0x01])]))
                    continue;   // not created: no grave to click
                hub.ObjectToSlot[gid] = i;
                hub.SlotToGrave[i] = (gid, gx, gy, sm);
            }
            _mod.Log($"necropolis: spawned {hub.SlotToGrave.Count} interactive gravestones in The Necropolis");
            await PushState(player); // hand the client the grave entity ids for the floating grave icons
        }
        hub.Ready = true;

        await Tell(player, "Welcome to The Necropolis! Click any Gravestone to bury a corpse, talk to Undertaker Arimor, or open the Necropolis HUD.");
    }

    /// <summary>Stands the Necropolis Locker at its NecropolisMain.arm spot and facing (as the gravestones are placed). Its
    /// Targetable needs league quest flag NecropolisLockerUnlocked (420), granted with NecropolisAreaUnlocked.</summary>
    async Task SpawnLockerAsync(Player player, HubInstanceState hub, int originX, int originY)
    {
        if (QuestObjectTypes.Find(LockerType) is not { } info) { _mod.Log("necropolis: Locker type not found"); return; }
        var types = ClientTables.TableOrNull("object_types");
        StateMachineData? sm = types is { Count: > 0 } && types.First("type", LockerType) is { } row
            ? ObjectTypes.StateMachine(row, ObjectTypes.SharedStates())
            : null;
        if (!QuestObject.CanSerialize(info.Components, sm is not null))
        {
            _mod.Log($"necropolis: Locker components not writable: {string.Join(",", info.Components)}");
            return;
        }
        var layout = player.Layout;
        int lx = originX + RoomLockerX, ly = originY + RoomLockerY;
        uint lid = player.TakeObjectId();
        var obj = new QuestObject(lx, ly, info.Components, RoomLockerAngle, Model: LockerModel, Height: layout.GroundHeight(lx, ly)) { StateMachine = sm };
        byte[] blob = InstanceEntities.CreateObject(lid, InstanceEntities.ObjectTypeHash(LockerType), obj.Blob());
        int interactIdx = info.Components.ToList().IndexOf("InteractionAction");
        if (!await Game.SendWorldCreate(player, lid, () => blob, $"0x02bb Necropolis Locker at ({lx}, {ly})", wake: true, awaitBirth: false,
            afterCreation: interactIdx < 0 ? null : () => [InstanceEntities.ComponentUpdate(lid, (byte)interactIdx, [0x01])]))
            return;   // not created: no Locker to click
        hub.LockerId = lid;
        hub.LockerAt = (lx, ly);
    }

    /// <summary>Sets every grave to this player's own state (has_corpse / grave_full), for them only.</summary>
    async Task SyncGravesAsync(Player player, HubInstanceState hub)
    {
        if (GraveStateMachineIndex() is not byte smIndex) return;
        HashSet<int> filled;
        var st = StateOf(player);
        lock (st) filled = [.. st.Graves.Keys];
        foreach (var (slot, entry) in hub.SlotToGrave.ToArray())
        {
            if (entry.States is not { } sm) continue;
            int on = filled.Contains(slot) ? 1 : 0;
            sm = sm.Set("has_corpse", on).Set("grave_full", on);
            // Each player's graves show their own corpses: the update goes to this player only.
            await Game.SendOwnWorldRecord(player, InstanceEntities.StateMachineUpdate(entry.ObjectId, smIndex, sm),
                $"0x02bc Necropolis Grave #{slot + 1} filled={on == 1} (sync)");
        }
    }

    static byte? GraveStateMachineIndex() =>
        QuestObjectTypes.Find(NecropolisGraveType)?.Components.ToList().IndexOf("StateMachine") is int i and >= 0 ? (byte)i : null;

    /// <summary>Updates the 3D gravestone's visual state in-world (and optionally plays the Necropolis spirit beam).</summary>
    async Task UpdateGraveVisualAsync(Player player, int slotIndex, bool filled, bool playBeam = false)
    {
        if (!IsHub(player)) return;
        if (!_hubInstances.TryGetValue(player.Instance, out var hub)) return;
        if (!hub.SlotToGrave.TryGetValue(slotIndex, out var entry)) return;

        // Each player's graves show their own corpses: the state goes to this player only (the shared entry keeps no
        // one player's state). The StateMachine index comes from NecropolisGrave's components.
        if (entry.States is { } sm && GraveStateMachineIndex() is byte smIndex)
        {
            sm = sm.Set("has_corpse", filled ? 1 : 0).Set("grave_full", filled ? 1 : 0);
            await Game.SendOwnWorldRecord(player, InstanceEntities.StateMachineUpdate(entry.ObjectId, smIndex, sm),
                $"0x02bc Necropolis Grave #{slotIndex + 1} filled={filled}");
        }

        if (playBeam)
        {
            try { await Game.PlayEffect(player, NecropolisCraftBeamAo, (entry.X, entry.Y), 2.5, 1.0f); }
            catch { }
        }
    }
}
