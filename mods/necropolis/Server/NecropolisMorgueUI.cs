using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using LocalExile.Client.ServerBridge.Lite;

namespace Necropolis;

/// <summary>
/// Necropolis Morgue UI, Undertaker Arimor hideout/dialogue integration,
/// native Reward Tray (<c>0xc0</c> + <c>0x87</c>), LECE 1.6.0 2D Morgue/Stash bridge, auto-loot, and chat commands.
/// </summary>
public sealed partial class NecropolisMorgueUI
{
    public const string ArimorHideoutId = "Metadata/NPC/League/Necropolis/GraveyardKeeperHideout";
    public const string NecropolisLockerHideoutType = "Metadata/MiscellaneousObjects/Necropolis/NecropolisLocker_Hideout";
    public const string NecropolisLockerWorldType = "Metadata/MiscellaneousObjects/Necropolis/NecropolisLocker";
    public const uint RewardTrayInventoryId = 0x700;

    readonly NecropolisMorgueService _service;
    readonly ConcurrentDictionary<Player, Dictionary<uint, RewardTrayEntry>> _activeTrayItems = new();
    readonly ConcurrentDictionary<Player, string> _selectedArchetype = new();
    readonly ConcurrentDictionary<Player, byte> _autoLootInFlight = new();
    readonly ConcurrentDictionary<Player, double> _nextAutoLootAt = new();
    readonly ConcurrentDictionary<Player, int> _lastInventoryCoffinCount = new();
    ServerBridgeLite<Player>? _bridge;
    IModContext? _mod;

    public NecropolisMorgueUI(NecropolisMorgueService service)
    {
        _service = service;
    }

    public void Register(IModContext mod)
    {
        _mod = mod;
        string id = mod.Manifest.Id;

        _bridge = ServerBridgeLite.Create<Player>(
            channel: NecropolisProtocol.Channel,
            sendFullPacketAsync: (player, packet, log) => Program.Send(player, packet, log),
            clientModId: id,
            isClientClosed: p => p.Closed || p.LeavingArea,
            getConnectionKey: p => NecropolisMorgueService.GetCharacterKey(p),
            sendChatReplyAsync: (p, text) => Program.PlayerOf(p).Tell(text),
            onError: (ctx, ex) => mod.Log($"[bridge] {ctx}: {ex.Message}"));

        RegisterBridgeHandlers(_bridge, mod);

        mod.Lifetime.Own(_bridge);
        mod.Lifetime.Own(GameEvents.Packet(InstanceRulesets.ActionId).Add(id, (player, bytes) =>
            _bridge.TryHandleRulesetActionAsync(player, bytes)));
        mod.Lifetime.Own(GameEvents.Packet(InstanceTransfer.UseSkillOnObjectId).Add(id, OnUseObjectPacketAsync));
        mod.Lifetime.Own(GameEvents.ObjectUse.Add(id, OnObjectUseAsync));

        mod.Lifetime.Own(GameEvents.HideoutReady.Add(id, OnHideoutReadyAsync));
        mod.Lifetime.Own(GameEvents.ClientReady.Add(id, async player =>
        {
            await OnHideoutReadyAsync(player);
            await PushMorgueStateAsync(player);
        }));
        mod.Lifetime.Own(GameEvents.AreaTick.Add(id, GameEvents.Always(OnAreaTickAsync)));
        mod.Lifetime.Own(GameEvents.PlayerLeaving.Add(id, (player, reason) =>
        {
            _activeTrayItems.TryRemove(player, out _);
            _selectedArchetype.TryRemove(player, out _);
            _autoLootInFlight.TryRemove(player, out _);
            _nextAutoLootAt.TryRemove(player, out _);
            _lastInventoryCoffinCount.TryRemove(player, out _);
            _bridge?.Remove(player);
            return Task.CompletedTask;
        }));
        mod.Lifetime.Own(GameEvents.InventoryChanged.Add(id, OnInventoryChangedAsync));
        mod.Lifetime.Own(GameEvents.NpcTalk.Add(id, OnNpcTalkAsync));
        mod.Lifetime.Own(GameEvents.NpcOptionPicked.Add(id, OnNpcOptionPickedAsync));
        mod.Lifetime.Own(GameEvents.NpcOption.Add(id, OnNpcOptionAsync));
        mod.Lifetime.Own(GameEvents.Packet(InstanceNpcs.BuyId).Add(id, OnBuyPacketAsync));
        mod.Lifetime.Own(GameEvents.Packet(InstanceNpcs.CtrlBuyId).Add(id, OnCtrlBuyPacketAsync));
        mod.Lifetime.Own(GameEvents.Packet(InstanceNpcs.TakeAllRewardsId).Add(id, OnTakeAllPacketAsync));

        mod.Lifetime.Own(GameEvents.Command(id, "necro_morgue",
            "/necro_morgue — open Craft & Morgue 2D UI (or show 14x7 grid in chat)",
            (p, _) => SendMorgueOverviewAsync(p)));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_locker",
            "/necro_locker [open|collect|take <id|all>] — open Coffin Stash UI & manage Locker",
            OnLockerCommandAsync));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_stash",
            "/necro_stash [open|collect|take <id|all>] — alias for /necro_locker",
            OnLockerCommandAsync));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_autoloot",
            "/necro_autoloot [on|off] — toggle automatic Filled Coffin pickup into Locker on maps (default: on)",
            OnAutoLootCommandAsync));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_collect",
            "/necro_collect — move all Filled Coffins from inventory into your Necropolis Locker",
            OnCollectCommandAsync));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_bury",
            "/necro_bury <slotId 0..63> [lockerId] — bury a coffin from locker/inventory into a grave slot",
            OnBuryCommandAsync));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_bury_auto",
            "/necro_bury_auto [count] — auto-bury coffins into clustered central slots",
            OnAutoBuryCommandAsync));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_unbury",
            "/necro_unbury <slotId|all> — return buried coffin(s) back to your Necropolis Locker",
            OnUnburyCommandAsync));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_preview",
            "/necro_preview [archetype] — preview CraftSummary & Top-5 probable bases",
            OnPreviewCommandAsync));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_craft",
            "/necro_craft [archetype] — craft item from buried coffins into the Reward Tray",
            OnCraftCommandAsync));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_claim",
            "/necro_claim [all] — open Reward Tray window or claim all crafted items to inventory",
            OnClaimCommandAsync));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_arimor",
            "/necro_arimor — summon Undertaker Arimor near you and show Morgue status",
            OnArimorCommandAsync));
    }

    // -------------------------------------------------------------------------
    // Undertaker Arimor (NPCs 658..663)
    // -------------------------------------------------------------------------

    static bool IsArimor(SpawnedNpc npc) => npc.Npc.Row is >= 658 and <= 663;

    async Task OnHideoutReadyAsync(Player player)
    {
        if (HideoutCatalog.ByArea(player.Layout.Hash) is null)
            return;

        var world = Program.WorldOf(player);

        // 1. Spawn interactive Necropolis Locker hideout station (isolated try/catch).
        try
        {
            bool hasStation = false;
            foreach (var (_, entry) in player.HideoutEditor.All())
            {
                if (entry.Key == "necropolis-locker")
                {
                    hasStation = true;
                    break;
                }
            }
            if (!hasStation)
                await world.SpawnHideoutStation(HideoutSlot.Small4, NecropolisLockerHideoutType, "necropolis-locker", "Necropolis Locker");
        }
        catch (Exception ex)
        {
            _mod?.Log($"[warn] Failed to spawn Necropolis Locker station: {ex.Message}");
        }

        // 2. Spawn Undertaker Arimor NPC (verify entity actually exists in current world instance, not just stale player.Npcs).
        try
        {
            bool arimorPresent = false;
            lock (player.Npcs)
            {
                foreach (var (npcId, spawned) in player.Npcs)
                {
                    if (IsArimor(spawned) && player.Connection.WorldOutput.Has(npcId))
                    {
                        arimorPresent = true;
                        break;
                    }
                }
                if (!arimorPresent)
                {
                    var staleIds = player.Npcs.Where(kv => IsArimor(kv.Value)).Select(kv => kv.Key).ToList();
                    foreach (uint sid in staleIds)
                        player.Npcs.Remove(sid);
                }
            }

            if (arimorPresent)
                return;

            if (global::Game.Npcs.Find(ArimorHideoutId) is not { Supported: true } arimor)
            {
                _mod?.Log($"[warn] Undertaker Arimor NPC '{ArimorHideoutId}' not found or unsupported.");
                return;
            }

            const string arimorEditorKey = "npc:" + ArimorHideoutId;
            int x, y;
            float rotation;
            var scene = global::Game.HideoutFurniture(player);
            if (scene?.Saved?.TryGetValue(arimorEditorKey, out var savedPos) == true)
            {
                x = savedPos.X;
                y = savedPos.Y;
                rotation = savedPos.Rotation;
            }
            else
            {
                var anchor = scene is not null ? (scene.Stash.X, scene.Stash.Y) : world.Spawn;
                (x, y) = world.FindOpenSpot(anchor, minRadius: 8, maxRadius: 24)
                    ?? world.FindOpenSpot(world.Spawn, minRadius: 10, maxRadius: 28)
                    ?? player.Layout.Near(anchor);
                rotation = 4.0f;
            }

            await global::Game.SpawnNpc(player, arimor, x, y, rotation);
        }
        catch (Exception ex)
        {
            _mod?.Log($"[warn] Failed to spawn Undertaker Arimor: {ex.Message}");
        }
    }

    async Task OnArimorCommandAsync(Player player, string[] args)
    {
        if (player.Commands is null)
            return;

        if (global::Game.Npcs.Find(ArimorHideoutId) is not { Supported: true } arimor)
        {
            await player.Commands.Reply("Undertaker Arimor NPC data is unavailable.");
            return;
        }

        var world = Program.WorldOf(player);
        var pos = Program.PlayerOf(player).Position;
        var (x, y) = world.FindOpenSpot(pos, minRadius: 3, maxRadius: 14)
            ?? player.Layout.Near(pos);
        await global::Game.SpawnNpc(player, arimor, x, y, 4.0f);
        await player.Commands.Reply($"Summoned Undertaker Arimor at ({x}, {y}).");

        await SendArimorStatusAsync(player);
    }

    async Task<bool> OnNpcTalkAsync(Player player, uint npcId, SpawnedNpc npc)
    {
        if (!IsArimor(npc))
            return false;

        await _service.SyncNativeLockerInventoryAsync(player);
        await SendArimorStatusAsync(player);
        return false; // Let standard NPCDialogueWindow open normally.
    }

    async Task<bool> OnNpcOptionPickedAsync(Player player, NpcCatalog.Talk talk)
    {
        if (talk.Category is not ("ViewNecropolisCorpses" or "VisitNecropolis"))
            return true;

        SpawnedNpc? npc;
        lock (player.Npcs)
            npc = player.Npcs.GetValueOrDefault(player.TalkingTo);

        if (npc is null || !IsArimor(npc))
            return true;

        bool isStash = talk.Category == "ViewNecropolisCorpses";
        await Program.WorldOf(player).NpcClose(isStash
            ? "0x0084 close Arimor dialogue for Open Coffin Stash"
            : "0x0084 close Arimor dialogue for Open Craft Menu");

        if (_bridge?.IsPluginReady(player) == true)
        {
            await OpenClientMorgueAsync(player, isStash ? "stash" : "craft");
            return false; // Veto default NPCTalk / NpcDialogueModule (never open 0x7b 0x51).
        }

        if (isStash)
        {
            var coffins = _service.GetLockerCoffins(player);
            await Program.PlayerOf(player).Tell($"[Open Coffin Stash] Locker has {coffins.Count} coffin(s). Use /necro_locker take <id|all> or connect LECE UI.");
        }
        else
        {
            var tray = _service.GetRewardTray(player);
            if (tray.Count > 0)
                await OpenRewardTrayAsync(player);
            else
                await SendMorgueOverviewAsync(player);
        }
        return false;
    }

    async Task<bool> OnNpcOptionAsync(NpcOption option)
    {
        var player = option.Player;
        SpawnedNpc? npc;
        lock (player.Npcs)
            npc = player.Npcs.GetValueOrDefault(player.TalkingTo);

        if (npc is null || !IsArimor(npc))
            return false;

        if (option.Category == "VisitNecropolis")
        {
            await Program.WorldOf(player).NpcClose("0x0084 close Arimor dialogue for Open Craft Menu");
            if (_bridge?.IsPluginReady(player) == true)
            {
                await OpenClientMorgueAsync(player, "craft");
                return true;
            }

            var tray = _service.GetRewardTray(player);
            if (tray.Count > 0)
                await OpenRewardTrayAsync(player);
            else
                await SendMorgueOverviewAsync(player);
            return true;
        }

        return false;
    }

    async Task SendArimorStatusAsync(Player player)
    {
        var mp = Program.PlayerOf(player);
        var locker = _service.GetLockerCoffins(player);
        var graves = _service.GetGraves(player);
        var tray = _service.GetRewardTray(player);

        await mp.Tell($"[Necropolis Morgue] Locker: {locker.Count} coffin(s) | Buried: {graves.Count}/64 | Reward Tray: {tray.Count} item(s)");
        if (graves.Count > 0)
        {
            var (summary, topBases) = _service.ComputePreview(player);
            if (summary is not null)
            {
                string topBase = topBases.Count > 0 ? $"{topBases[0].BaseType.Name} ({topBases[0].ProbabilityPct:0.#}%)" : "none";
                await mp.Tell($"  Preview: iLvl {summary.FinalItemLevel}, {summary.TargetCraftItemTypeName}, Top Base: {topBase}");
            }
        }
        await mp.Tell("  Menu: Open Coffin Stash (/necro_locker) | Open Craft Menu (/necro_morgue) | /necro_autoloot on|off");
    }

    // -------------------------------------------------------------------------
    // Native Reward Tray (0xc0 manager 1 + 0x87 OpenQuestReward)
    // -------------------------------------------------------------------------

    public async Task OpenRewardTrayAsync(Player player)
    {
        var mp = Program.PlayerOf(player);
        var tray = _service.GetRewardTray(player);
        if (tray.Count == 0)
        {
            await mp.Tell("Your Necropolis Reward Tray is empty.");
            return;
        }

        var itemsCatalog = global::Game.ItemsFor(player);
        var pairs = new List<(uint Id, Item Item)>(tray.Count);
        var map = new Dictionary<uint, RewardTrayEntry>(tray.Count);
        uint nextId = 1;
        foreach (var entry in tray)
        {
            uint id = nextId++;
            pairs.Add((id, entry.Item));
            map[id] = entry;
        }

        _activeTrayItems[player] = map;

        var arranged = QuestRewardCatalog.Arrange(pairs, itemsCatalog);
        await mp.Send(
            InstanceInventories.AddInventory(RewardTrayInventoryId, NpcShops.Tab, NpcShops.Manager, arranged),
            $"0x00c0 Necropolis Reward Tray ({tray.Count} items)");
        await mp.Send(
            InstanceNpcs.OpenQuestReward(RewardTrayInventoryId, 0),
            $"0x0087 open Necropolis Reward Tray ({tray.Count} items)");

        await mp.Tell($"Opened Necropolis Reward Tray ({tray.Count} item(s)). Click items to claim, or use /necro_claim all.");
    }

    async Task<bool> OnBuyPacketAsync(Player player, byte[] bytes)
    {
        if (!_activeTrayItems.TryGetValue(player, out var map) || map.Count == 0)
            return false;

        var buy = InstanceNpcs.ReadBuy(bytes);
        if (!map.TryGetValue(buy.ItemId, out var entry))
            return false;

        await HandleTrayItemClaimAsync(player, buy.ItemId, entry, map);
        return true;
    }

    async Task<bool> OnCtrlBuyPacketAsync(Player player, byte[] bytes)
    {
        if (!_activeTrayItems.TryGetValue(player, out var map) || map.Count == 0)
            return false;

        var buy = InstanceNpcs.ReadCtrlBuy(bytes);
        if (!map.TryGetValue(buy.ItemId, out var entry))
            return false;

        await HandleTrayItemClaimAsync(player, buy.ItemId, entry, map);
        return true;
    }

    async Task<bool> OnTakeAllPacketAsync(Player player, byte[] bytes)
    {
        if (!_activeTrayItems.TryGetValue(player, out var map) || map.Count == 0)
            return false;

        var (claimed, remaining) = await _service.ClaimAllRewardsAsync(player);
        var mp = Program.PlayerOf(player);
        if (remaining == 0)
        {
            _activeTrayItems.TryRemove(player, out _);
            await mp.Send(
                InstanceInventories.RemoveInventory(RewardTrayInventoryId, NpcShops.Manager),
                "0x00c1 close empty Necropolis Reward Tray");
        }
        else
        {
            await OpenRewardTrayAsync(player);
        }

        await mp.Tell($"Claimed {claimed} item(s) from Reward Tray ({remaining} remaining).");
        return true;
    }

    async Task HandleTrayItemClaimAsync(Player player, uint wireItemId, RewardTrayEntry entry, Dictionary<uint, RewardTrayEntry> map)
    {
        var mp = Program.PlayerOf(player);
        var (claimed, error) = await _service.ClaimRewardItemAsync(player, entry.Id);
        if (!claimed)
        {
            await mp.Tell(error ?? "Unable to claim item.");
            return;
        }

        map.Remove(wireItemId);
        await mp.Send(
            InstanceItems.InventoryChange(RewardTrayInventoryId, 0, [wireItemId], [], NpcShops.Manager),
            $"0x00bf remove claimed RewardTray item {wireItemId}");

        if (map.Count == 0)
        {
            _activeTrayItems.TryRemove(player, out _);
            await mp.Send(
                InstanceInventories.RemoveInventory(RewardTrayInventoryId, NpcShops.Manager),
                "0x00c1 remove empty Necropolis Reward Tray");
            await mp.Tell("All Necropolis Reward Tray items claimed!");
        }
    }

    // -------------------------------------------------------------------------
    // Chat Commands & 14x7 Grid Renderer
    // -------------------------------------------------------------------------

    async Task OnCollectCommandAsync(Player player, string[] args)
    {
        if (player.Commands is null)
            return;

        int moved = await _service.CollectCoffinsFromInventoryAsync(player);
        int total = _service.GetLockerCoffins(player).Count;
        await player.Commands.Reply($"Collected {moved} Filled Coffin(s) into Necropolis Locker (total: {total}).");
    }

    async Task OnLockerCommandAsync(Player player, string[] args)
    {
        if (player.Commands is null)
            return;

        string sub = args.Length >= 1 ? args[0].ToLowerInvariant() : "";
        if ((sub == "" || sub == "open") && _bridge?.IsPluginReady(player) == true)
        {
            await OpenClientMorgueAsync(player, "stash");
            return;
        }

        if (sub == "collect")
        {
            await OnCollectCommandAsync(player, args);
            return;
        }

        if (sub == "take")
        {
            long? targetId = null;
            if (args.Length >= 2 && !args[1].Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                if (!long.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
                {
                    await player.Commands.Reply("Usage: /necro_locker take <id|all>");
                    return;
                }
                targetId = parsed;
            }

            var (moved, full) = await _service.WithdrawCoffinsToInventoryAsync(player, targetId);
            await player.Commands.Reply($"Withdrew {moved} coffin(s) to inventory{(full ? " (inventory full)" : "")}.");
            return;
        }

        if (sub == "open")
        {
            await player.Commands.Reply("Use /necro_locker or talk to Undertaker Arimor to open the Necropolis Coffin Stash.");
            return;
        }

        var coffins = _service.GetLockerCoffins(player);
        await player.Commands.Reply($"Necropolis Locker: {coffins.Count} coffin(s). Commands: /necro_locker open | collect | take <id|all>");
        foreach (var c in coffins.Take(12))
        {
            await player.Commands.Reply($"  #{c.Id}: Lv.{c.Data.CorpseLevel} {c.Data.CorpseType} — {c.Data.CraftingModId}");
        }
        if (coffins.Count > 12)
            await player.Commands.Reply($"  ... and {coffins.Count - 12} more.");
    }

    async Task OnAutoLootCommandAsync(Player player, string[] args)
    {
        if (player.Commands is null)
            return;

        if (args.Length == 0)
        {
            bool enabled = _service.GetAutoLootEnabled();
            await player.Commands.Reply($"Necropolis coffin auto-loot on maps is {(enabled ? "ON" : "OFF")}. Usage: /necro_autoloot on|off");
            return;
        }

        string arg = args[0].Trim().ToLowerInvariant();
        if (arg == "on")
        {
            _service.SetAutoLootEnabled(true);
            await PushMorgueStateAsync(player);
            await player.Commands.Reply("Necropolis coffin auto-loot is now ON (Filled Coffins in radius go straight to Locker).");
        }
        else if (arg == "off")
        {
            _service.SetAutoLootEnabled(false);
            await PushMorgueStateAsync(player);
            await player.Commands.Reply("Necropolis coffin auto-loot is now OFF.");
        }
        else
        {
            await player.Commands.Reply("Usage: /necro_autoloot on|off");
        }
    }

    async Task OnBuryCommandAsync(Player player, string[] args)
    {
        if (player.Commands is null)
            return;

        if (args.Length < 1 || !int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int slotId))
        {
            await player.Commands.Reply("Usage: /necro_bury <slotId 0..63> [lockerId]");
            return;
        }

        long? lockerId = null;
        if (args.Length >= 2 && long.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsedLocker))
            lockerId = parsedLocker;

        var (ok, msg) = await _service.BuryCoffinAsync(player, slotId, lockerId);
        await player.Commands.Reply(msg);
        if (ok)
            await SendPreviewSummaryLineAsync(player, null);
    }

    async Task OnAutoBuryCommandAsync(Player player, string[] args)
    {
        if (player.Commands is null)
            return;

        int maxCount = 64;
        if (args.Length >= 1 && int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            maxCount = Math.Clamp(parsed, 1, 64);

        int buried = await _service.AutoBuryAsync(player, maxCount);
        await player.Commands.Reply($"Auto-buried {buried} coffin(s) into central Morgue graves.");
        await SendPreviewSummaryLineAsync(player, null);
    }

    async Task OnUnburyCommandAsync(Player player, string[] args)
    {
        if (player.Commands is null)
            return;

        if (args.Length < 1)
        {
            await player.Commands.Reply("Usage: /necro_unbury <slotId|all>");
            return;
        }

        if (args[0].Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            int count = await _service.ClearAllGravesAsync(player);
            await player.Commands.Reply($"Cleared {count} coffin(s) from the Morgue back to your Necropolis Locker.");
            return;
        }

        if (!int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int slotId))
        {
            await player.Commands.Reply("Usage: /necro_unbury <slotId|all>");
            return;
        }

        var (_, msg) = await _service.UnburyCoffinAsync(player, slotId);
        await player.Commands.Reply(msg);
    }

    async Task OnPreviewCommandAsync(Player player, string[] args)
    {
        if (player.Commands is null)
            return;

        string? archetype = args.Length >= 1 && !string.IsNullOrWhiteSpace(args[0]) ? args[0] : null;
        var (summary, topBases) = _service.ComputePreview(player, archetype);
        if (summary is null)
        {
            await player.Commands.Reply("Morgue is empty. Bury coffins with /necro_bury <slotId> or /necro_bury_auto.");
            return;
        }

        await SendDetailedPreviewAsync(player, summary, topBases);
    }

    async Task OnCraftCommandAsync(Player player, string[] args)
    {
        if (player.Commands is null)
            return;

        string? archetype = args.Length >= 1 && !string.IsNullOrWhiteSpace(args[0]) ? args[0] : null;
        var outcome = _service.ExecuteMorgueCraft(player, archetype);
        if (!outcome.Success || outcome.Result is null)
        {
            await player.Commands.Reply(outcome.Error ?? "Craft failed.");
            return;
        }

        var itemsCatalog = global::Game.ItemsFor(player);
        string itemsText = string.Join(", ", outcome.Result.Items.Select(it =>
        {
            string baseName = itemsCatalog.ByHash(it.TypeHash)?.Name ?? "Item";
            return $"{it.Rarity} {baseName} (Q{it.Quality}%, Frac={it.FracturedCount}{(it.Split ? ", Split" : "")}{(it.Mirrored ? ", Mirrored" : "")})";
        }));

        await player.Commands.Reply(
            $"Crafted {outcome.Result.Items.Count} item(s) from {outcome.Result.Summary.CorpseCount} buried coffins: {itemsText}");
        await OpenRewardTrayAsync(player);
    }

    async Task OnClaimCommandAsync(Player player, string[] args)
    {
        if (player.Commands is null)
            return;

        if (args.Length >= 1 && args[0].Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var (claimed, remaining) = await _service.ClaimAllRewardsAsync(player);
            await player.Commands.Reply($"Claimed {claimed} item(s) from Reward Tray ({remaining} remaining).");
            return;
        }

        await OpenRewardTrayAsync(player);
    }

    public async Task SendMorgueOverviewAsync(Player player)
    {
        if (_bridge?.IsPluginReady(player) == true)
        {
            await OpenClientMorgueAsync(player);
            return;
        }

        var mp = Program.PlayerOf(player);
        var graves = _service.GetGraves(player);
        var locker = _service.GetLockerCoffins(player);
        var tray = _service.GetRewardTray(player);

        await mp.Tell($"=== Necropolis Morgue (14x7, {graves.Count}/64 buried | Locker: {locker.Count} | Tray: {tray.Count}) ===");
        for (int y = 0; y < NecropolisGraveyardGraph.GridHeight; y++)
        {
            var sb = new StringBuilder();
            sb.Append($"R{y}: ");
            for (int x = 0; x < NecropolisGraveyardGraph.GridWidth; x++)
            {
                if (NecropolisGraveyardGraph.TryGetSlotAt(x, y, out int slotId))
                {
                    sb.Append(graves.ContainsKey(slotId) ? $"[*{slotId:00}]" : $"[{slotId:00} ]");
                }
                else
                {
                    sb.Append(" ... ");
                }
            }
            await mp.Tell(sb.ToString());
        }

        var (summary, topBases) = _service.ComputePreview(player);
        if (summary is not null)
            await SendDetailedPreviewAsync(player, summary, topBases);
        else
            await mp.Tell("Tip: /necro_collect -> /necro_bury <0..63> (or /necro_bury_auto) -> /necro_craft");
    }

    async Task SendPreviewSummaryLineAsync(Player player, string? archetype)
    {
        var (summary, topBases) = _service.ComputePreview(player, archetype);
        if (summary is null)
            return;
        var mp = Program.PlayerOf(player);
        string topText = topBases.Count > 0
            ? string.Join(", ", topBases.Take(3).Select(b => $"{b.BaseType.Name} {b.ProbabilityPct:0.#}%"))
            : "none";
        await mp.Tell($"Preview: {summary.CorpseCount} coffins | iLvl {summary.FinalItemLevel} | {summary.TargetCraftItemTypeName} | Top: [{topText}]");
    }

    static async Task SendDetailedPreviewAsync(Player player, CraftSummary s, IReadOnlyList<BasePreviewEntry> topBases)
    {
        var mp = Program.PlayerOf(player);
        string topText = topBases.Count > 0
            ? string.Join(", ", topBases.Select(b => $"{b.BaseType.Name} ({b.ProbabilityPct:0.#}%)"))
            : "none";

        await mp.Tell($"--- Craft Preview ({s.CorpseCount} coffins, Avg Lv.{s.AverageCorpseLevel} -> iLvl {s.FinalItemLevel}, Type: {s.TargetCraftItemTypeName}) ---");
        await mp.Tell($"  Top-5 Bases: {topText}");

        var tagEffects = s.TagWeightBonusPct
            .Where(kv => Math.Abs(kv.Value) > 0.01)
            .OrderByDescending(kv => Math.Abs(kv.Value))
            .Take(8)
            .Select(kv => $"{kv.Key}: {(kv.Value > 0 ? "+" : "")}{kv.Value:0.#}%");
        string tagsStr = string.Join(", ", tagEffects);
        if (!string.IsNullOrEmpty(tagsStr))
            await mp.Tell($"  Tag Weights: {tagsStr}");

        await mp.Tell(
            $"  TierRating: +{s.GlobalTierRating:0.#} | ExplicitDelta: {s.ExplicitModDelta:+#;-#;0} | Q: +{s.QualityBonus}% | " +
            $"Frac: {s.FractureChancePct:0.#}% | Split: {s.SplitChancePct:0.#}% | Mirror: {s.MirrorChancePct:0.#}% | Copy: {s.AdditionalCopyChancePct:0.#}%");
    }
}
