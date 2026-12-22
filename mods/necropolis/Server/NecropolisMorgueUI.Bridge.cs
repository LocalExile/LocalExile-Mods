using System.Globalization;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using LocalExile.Client.ServerBridge.Lite;

namespace Necropolis;

public sealed partial class NecropolisMorgueUI
{
    bool ValidateBridgeCaller(Player player) =>
        _bridge?.IsPluginReady(player) == true && _service.TryResolveOwner(player, out _);

    static bool TryNormalizeArchetype(string? raw, NecropolisCatalogSnapshot catalog, out string normalized)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            normalized = "Auto";
            return true;
        }

        string trimmed = raw.Trim();
        if (trimmed.Length > 64)
        {
            normalized = "Auto";
            return false;
        }

        foreach (var t in catalog.CraftItemTypes)
        {
            if (t.Row <= 22 && !string.IsNullOrWhiteSpace(t.Name) && t.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
            {
                normalized = t.Name;
                return true;
            }
        }

        normalized = "Auto";
        return false;
    }

    static readonly HashSet<string> AllowedRules = NecropolisCoffinFilter.Groups
        .SelectMany(group => group.Options.Select(option => option.RuleKey).Append(group.WholeTagKey))
        .OfType<string>().ToHashSet(StringComparer.Ordinal);

    static bool AreFilterRulesValid(IReadOnlyList<string>? rules)
    {
        if (rules is null)
            return true;
        if (rules.Count > NecropolisMorgueService.MaxFilterRules)
            return false;

        foreach (string? rule in rules)
        {
            if (rule is null || !AllowedRules.Contains(rule))
                return false;
        }
        return true;
    }

    static bool AreLockerIdsValid(IReadOnlyList<long> ids)
    {
        if (ids.Count == 0 || ids.Count > NecropolisMorgueService.MaxBatchLockerIds)
            return false;
        foreach (long id in ids)
        {
            if (id <= 0)
                return false;
        }
        return true;
    }

    void RegisterBridgeHandlers(ServerBridgeLite<Player> bridge, IModContext mod)
    {
        mod.Lifetime.Own(bridge.OnPluginReady(async (player, handshake) =>
        {
            if (!_service.TryResolveOwner(player, out _))
                return;
            mod.Log($"LECE ready for {Program.PlayerOf(player).Character} (necropolis client UI)");
            await PushMorgueStateAsync(player);
        }));

        mod.Lifetime.Own(bridge.On<MorgueRequestStateMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;

            if (req.ArchetypeOverride is not null)
            {
                if (!TryNormalizeArchetype(req.ArchetypeOverride, NecropolisCatalog.Current, out string validArch))
                {
                    await PushMorgueStateAsync(player, NecropolisLang.T("Invalid crafting item type.", "无效的制作物品类型。"));
                    return;
                }
                _selectedArchetype[player] = validArch;
            }
            await PushMorgueStateAsync(player);
        }, NecropolisProtocol.MsgRequestState));

        mod.Lifetime.Own(bridge.On<MorgueEstimateCraftResultMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;

            if (req.ArchetypeOverride is not null)
            {
                if (!TryNormalizeArchetype(req.ArchetypeOverride, NecropolisCatalog.Current, out string validArch))
                {
                    await PushMorgueStateAsync(player, NecropolisLang.T("Invalid crafting item type.", "无效的制作物品类型。"));
                    return;
                }
                _selectedArchetype[player] = validArch;
            }
            await PushMorgueStateAsync(player, includeSimulation: true);
        }, NecropolisProtocol.MsgEstimateCraftResult));

        mod.Lifetime.Own(bridge.On<MorgueCollectMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;

            var collected = await _service.CollectCoffinsWithDetailsAsync(player);
            int total = _service.GetLockerCoffins(player).Count;
            string toast = collected.Count > 0
                ? NecropolisLang.T($"Deposited {collected.Count} Filled Coffin(s) into Locker (total: {total}).", $"已存入 {collected.Count} 个装满的灵柩到储藏库（共 {total} 个）。")
                : NecropolisLang.T("No Filled Coffins found in inventory.", "背包中没有找到装满的灵柩。");
            await PushMorgueStateAsync(player, toast);
            await SendCoffinToastsAsync(player, collected);
        }, NecropolisProtocol.MsgCollectFromInventory));

        mod.Lifetime.Own(bridge.On<MorgueWithdrawMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;

            int moved;
            bool full;
            if (req.LockerIds is { } ids)
            {
                if (req.LockerId != 0 || !AreLockerIdsValid(ids))
                {
                    await PushMorgueStateAsync(player, NecropolisLang.T("Invalid coffin selection for withdraw.", "取出时选择的灵柩无效。"));
                    return;
                }
                (moved, full) = await _service.WithdrawMultipleCoffinsToInventoryAsync(player, ids);
            }
            else if (req.LockerId > 0)
            {
                (moved, full) = await _service.WithdrawMultipleCoffinsToInventoryAsync(player, [req.LockerId]);
            }
            else
            {
                await PushMorgueStateAsync(player, NecropolisLang.T("Invalid coffin id.", "灵柩编号无效。"));
                return;
            }

            string toast = moved > 0
                ? NecropolisLang.T($"Withdrew {moved} coffin(s) to inventory{(full ? " (inventory full)" : "")}.", $"已取出 {moved} 个灵柩到背包{(full ? "（背包已满）" : "")}。")
                : (full ? NecropolisLang.T("Inventory is full!", "背包已满！") : NecropolisLang.T("No coffin to withdraw.", "没有可取出的灵柩。"));
            await PushMorgueStateAsync(player, toast);
        }, NecropolisProtocol.MsgWithdrawToInventory));

        mod.Lifetime.Own(bridge.On<MorgueSetAutoLootMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;

            _service.SetPreferences(player, autoCollect: req.Enabled);
            await PushMorgueStateAsync(player, NecropolisLang.T($"Auto-Collect Coffins (Radius): {(req.Enabled ? "ON" : "OFF")}", $"自动拾取灵柩（半径）：{(req.Enabled ? "开" : "关")}"));
        }, NecropolisProtocol.MsgSetAutoLoot));

        mod.Lifetime.Own(bridge.On<MorgueSetToastDurationMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;
            if (!float.IsFinite(req.DurationSec) || req.DurationSec < 0f || req.DurationSec > 10f)
            {
                await PushMorgueStateAsync(player, NecropolisLang.T("Invalid toast duration (expected 0..10s).", "通知显示时长无效（应为 0..10 秒）。"));
                return;
            }

            _service.SetPreferences(player, duration: req.DurationSec);
            await PushMorgueStateAsync(player);
        }, NecropolisProtocol.MsgSetToastDuration));

        mod.Lifetime.Own(bridge.On<MorgueSetAutoDeleteFilterMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;
            if (req.MinItemLevel is < 0 or > 100 || !AreFilterRulesValid(req.Rules))
            {
                await PushMorgueStateAsync(player, NecropolisLang.T("Invalid auto-delete filter payload.", "自动删除过滤器数据无效。"));
                return;
            }

            _service.SetAutoDeleteFilter(player, req.Enabled, req.Rules, req.MinItemLevel);
            await PushMorgueStateAsync(player);
        }, NecropolisProtocol.MsgSetAutoDeleteFilter));

        mod.Lifetime.Own(bridge.On<MorgueDeleteCoffinsMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;

            bool hasIds = req.LockerIds is { Count: > 0 };
            bool hasRules = req.FilterRules is { Count: > 0 };
            if (hasIds == hasRules)
                return;
            if (hasIds && !AreLockerIdsValid(req.LockerIds!))
            {
                await PushMorgueStateAsync(player, NecropolisLang.T("Invalid coffin id list.", "灵柩编号列表无效。"));
                return;
            }
            if (hasRules && !AreFilterRulesValid(req.FilterRules))
            {
                await PushMorgueStateAsync(player, NecropolisLang.T("Invalid delete filter rules.", "删除过滤规则无效。"));
                return;
            }

            var catalog = NecropolisCatalog.Current;
            int deleted = 0;
            if (hasIds)
                deleted += _service.DeleteCoffinsBatch(player, req.LockerIds!);
            if (hasRules)
                deleted += _service.DeleteCoffinsByFilter(player, req.FilterRules!, d => FormatModText(d, catalog));

            if (deleted > 0)
                await PushMorgueStateAsync(player, NecropolisLang.T($"Deleted {deleted} coffin(s) from Coffin Locker.", $"已从灵柩储藏库删除 {deleted} 个灵柩。"));
        }, NecropolisProtocol.MsgDeleteCoffins));

        mod.Lifetime.Own(bridge.On<MorgueBuryMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;
            if (req.SlotId is < 0 or >= NecropolisGraveyardGraph.GraveCount)
            {
                await PushMorgueStateAsync(player, NecropolisLang.T($"Invalid grave slot {req.SlotId}.", $"墓穴槽位 {req.SlotId} 无效。"));
                return;
            }
            if (req.LockerId < 0)
            {
                await PushMorgueStateAsync(player, NecropolisLang.T($"Invalid coffin id {req.LockerId}.", $"灵柩编号 {req.LockerId} 无效。"));
                return;
            }

            var (_, msg) = await _service.BuryCoffinAsync(player, req.SlotId, req.LockerId > 0 ? req.LockerId : null);
            await PushMorgueStateAsync(player, msg);
        }, NecropolisProtocol.MsgBuryCoffin));

        mod.Lifetime.Own(bridge.On<MorgueUnburyMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;
            if (req.SlotId < -1 || req.SlotId >= NecropolisGraveyardGraph.GraveCount)
            {
                await PushMorgueStateAsync(player, NecropolisLang.T($"Invalid grave slot {req.SlotId}.", $"墓穴槽位 {req.SlotId} 无效。"));
                return;
            }

            string toast;
            if (req.SlotId == -1)
            {
                int cleared = _service.ReturnGraves(player);
                toast = NecropolisLang.T($"Returned {cleared} coffin(s) from Morgue back to Locker.", $"已将 {cleared} 个灵柩从停尸房退回储藏库。");
            }
            else
            {
                toast = _service.ReturnGraves(player, req.SlotId) == 1
                    ? NecropolisLang.T($"Returned coffin from slot #{req.SlotId} to Locker.", $"已将墓穴 #{req.SlotId} 的灵柩退回储藏库。")
                    : NecropolisLang.T($"Grave slot #{req.SlotId} is empty.", $"墓穴槽位 #{req.SlotId} 是空的。");
            }
            await PushMorgueStateAsync(player, toast);
        }, NecropolisProtocol.MsgUnburyCoffin));

        mod.Lifetime.Own(bridge.On<MorgueAutoBuryMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;
            if (req.MaxCount is <= 0 or > NecropolisGraveyardGraph.GraveCount)
            {
                await PushMorgueStateAsync(player, NecropolisLang.T($"Invalid auto-bury count {req.MaxCount}.", $"自动埋葬数量 {req.MaxCount} 无效。"));
                return;
            }

            int buried = await SmartAutoBuryAsync(player, req.MaxCount);
            await PushMorgueStateAsync(player, buried > 0
                ? NecropolisLang.T($"Smart Auto-Layout placed {buried} coffin(s) into cluster centers.", $"智能自动布局已将 {buried} 个灵柩放入聚集中心。")
                : NecropolisLang.T("No coffins or empty graves available for Smart Auto-Layout.", "没有可用于智能自动布局的灵柩或空墓穴。"));
        }, NecropolisProtocol.MsgAutoBury));

        mod.Lifetime.Own(bridge.On<MorgueCraftMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;

            var catalog = NecropolisCatalog.Current;
            string? rawArch = req.ArchetypeOverride ?? _selectedArchetype.GetValueOrDefault(player);
            if (!TryNormalizeArchetype(rawArch, catalog, out string validArch))
            {
                await PushMorgueStateAsync(player, NecropolisLang.T("Invalid crafting item type.", "无效的制作物品类型。"));
                return;
            }

            string? arch = NormalizeArchetypeOverride(validArch);
            var outcome = _service.ExecuteMorgueCraft(player, arch);
            string toast = outcome.Success && outcome.Result is not null
                ? NecropolisLang.T($"Crafted {outcome.Result.Items.Count} item(s) into Reward Tray!", $"已制作 {outcome.Result.Items.Count} 件物品并放入奖励托盘！") +
                  (outcome.Result.PreservedSlotIds.Count > 0 ? NecropolisLang.T($" ({outcome.Result.PreservedSlotIds.Count} corpse(s) preserved)", $"（保留了 {outcome.Result.PreservedSlotIds.Count} 具尸体）") : "")
                : (outcome.Error ?? NecropolisLang.T("Craft failed.", "制作失败。"));
            await PushMorgueStateAsync(player, toast);
        }, NecropolisProtocol.MsgExecuteCraft));

        mod.Lifetime.Own(bridge.On<MorgueClaimMsg>(async (player, req) =>
        {
            if (req is null || !ValidateBridgeCaller(player))
                return;
            if (req.TrayId < 0)
            {
                await PushMorgueStateAsync(player, NecropolisLang.T("Invalid reward item id.", "奖励物品编号无效。"));
                return;
            }

            string toast;
            if (req.TrayId == 0)
            {
                var (claimed, remaining) = await _service.ClaimAllRewardsAsync(player);
                toast = NecropolisLang.T($"Claimed {claimed} item(s) to inventory ({remaining} remaining).", $"已领取 {claimed} 件物品到背包（剩余 {remaining} 件）。");
            }
            else
            {
                var (claimed, err) = await _service.ClaimRewardItemAsync(player, req.TrayId);
                toast = claimed ? NecropolisLang.T("Item claimed into inventory.", "物品已领取到背包。") : (err ?? NecropolisLang.T("Unable to claim item.", "无法领取物品。"));
            }
            await PushMorgueStateAsync(player, toast);
        }, NecropolisProtocol.MsgClaimReward));
    }

    async Task<bool> OnObjectUseAsync(Player player, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if (!_spawned.ContainsKey((player, use.TargetId)) ||
            !player.HideoutEditor.TryGet(use.TargetId, out var station) || station.Key != "necropolis-locker" ||
            !_service.TryResolveOwner(player, out _))
            return false;

        var world = Program.WorldOf(player);
        if (!await world.WalkUpToStation(use.TargetId, requestedAt))
            return true;

        if (_bridge?.IsPluginReady(player) == true)
        {
            await OpenClientMorgueAsync(player, "stash");
        }
        else
        {
            await Program.PlayerOf(player).Tell(NecropolisLang.T("LECE client UI is not ready. Connect LECE to manage your Coffin Locker.", "LECE 客户端界面尚未就绪。请连接 LECE 以管理灵柩储藏库。"));
        }
        return true;
    }

    public async Task OpenClientMorgueAsync(Player player, string mode = "craft", string? toast = null)
    {
        if (!ValidateBridgeCaller(player))
            return;

        string normalizedMode = mode.Equals("stash", StringComparison.OrdinalIgnoreCase) ? "stash" : "craft";
        await PushMorgueStateAsync(player, toast);
        await _bridge!.TrySendAsync(player, new MorgueOpenMsg(true, normalizedMode), NecropolisProtocol.MsgOpenMorgue);
    }

    static bool IsFilledCoffinGroundItem(WorldItemObject ground) =>
        ground.Item.TypeHash == NecropolisCoffin.FilledCoffinTypeHash;

    async Task OnAreaTickAsync(Player player, double seconds)
    {
        if (player.Closed || player.LeavingArea || !player.HasClient || player.PlayerLife == 0 || player.Paused)
            return;

        if (HideoutCatalog.ByArea(player.Layout.Hash) is not null
            || WaypointCatalog.Areas.Find(player.Layout.Hash) is { IsTown: true })
            return;

        if (player.Instance is not { } instance || !GameEvents.AllowsLoot(player))
            return;

        double now = global::Game.AreaTime(player);
        if (_nextAutoLootAt.TryGetValue(player, out double nextAt) && now < nextAt)
            return;
        _nextAutoLootAt[player] = now + 0.15;

        if (!_autoLootInFlight.TryAdd(player, 0))
            return;

        try
        {
            var here = player.Walk.Position(now);
            double radius = _service.GetAutoCollectRadius();
            var nearby = instance.Ground.Within(here.X, here.Y, radius, IsFilledCoffinGroundItem);
            if (nearby.Count == 0 || !_service.TryResolveOwner(player, out var owner) || !_service.GetPreferences(owner).AutoCollect)
                return;

            var catalog = NecropolisCatalog.Current;
            var (autoDeleteEnabled, autoDeleteRules, autoDeleteMinLevel) = _service.GetAutoDeleteFilter(player);
            bool checkDelete = autoDeleteEnabled && (autoDeleteRules.Count > 0 || autoDeleteMinLevel > 1);

            var collected = new List<NecropolisCoffinData>(nearby.Count);
            var deleted = new List<NecropolisCoffinData>();
            var batchItems = new List<(Item Coffin, NecropolisCoffinData Data)>(nearby.Count);
            var taken = new List<(uint Id, WorldItemObject Item, (object? By, bool Shared) Origin, GroundAllocation? Held)>(nearby.Count);
            foreach (var (groundId, ground) in nearby)
            {
                var origin = instance.Ground.Origin(groundId);
                if (!origin.Shared && !ReferenceEquals(origin.By, player)) continue;
                if (instance.Ground.AllocatedToOther(groundId, player))
                    continue;
                if (!player.Connection.WorldOutput.Has(groundId))
                    continue;
                if (!NecropolisCoffin.TryRead(ground.Item, out var data) || data is null)
                    continue;
                var held = instance.Ground.AllocationOf(groundId);
                if (instance.Ground.Take(groundId, ground) is null)
                    continue;

                taken.Add((groundId, ground, origin, held));
                if (checkDelete && ShouldAutoDeleteCoffin(data, catalog, autoDeleteRules, autoDeleteMinLevel))
                {
                    deleted.Add(data);
                }
                else
                {
                    batchItems.Add((ground.Item, data));
                    collected.Add(data);
                }
            }

            if (taken.Count > 0)
            {
                try { _service.AddCoffinsToLockerBatch(owner, batchItems); }
                catch
                {
                    foreach (var entry in taken)
                        instance.Ground.Restore(entry.Id, entry.Item, entry.Origin.By, entry.Origin.Shared, entry.Held);
                    throw;
                }
                foreach (var entry in taken)
                    await global::Game.SendWorldRemoval(player, entry.Id, $"0x02bd magnetic auto-loot Filled Coffin 0x{entry.Id:x}");
                await PushMorgueStateAsync(player);
                if (collected.Count > 0)
                    await SendCoffinToastsAsync(player, collected, isDeleted: false);
                if (deleted.Count > 0)
                    await SendCoffinToastsAsync(player, deleted, isDeleted: true);
            }
        }
        finally
        {
            _autoLootInFlight.TryRemove(player, out _);
        }
    }

    async Task OnInventoryChangedAsync(Player player, byte row)
    {
        if (row is not (PlayerInventories.MainInventory or PlayerInventories.ExpandedInventory))
            return;
        if (player.Closed || player.LeavingArea || !player.HasClient) return;
        int inventoryCount = CountInventoryCoffins(player);
        if (inventoryCount == 0 && _lastInventoryCoffinCount.GetValueOrDefault(player) == 0)
            return;
        if (!_service.TryResolveOwner(player, out var owner))
            return;

        // In Hideout or when auto-collect is disabled, only push if InventoryCoffinCount actually changed
        // so moving flasks/currency/gear does not spam full MorgueStateSyncMsg snapshots.
        if (HideoutCatalog.ByArea(player.Layout.Hash) is not null || !_service.GetPreferences(owner).AutoCollect)
        {
            if (!_lastInventoryCoffinCount.TryGetValue(player, out int prev) || prev != inventoryCount)
                await PushMorgueStateAsync(player);
            return;
        }

        if (!_autoLootInFlight.TryAdd(player, 0))
            return;

        try
        {
            var catalog = NecropolisCatalog.Current;
            var (autoDeleteEnabled, autoDeleteRules, autoDeleteMinLevel) = _service.GetAutoDeleteFilter(player);
            bool checkDelete = autoDeleteEnabled && (autoDeleteRules.Count > 0 || autoDeleteMinLevel > 1);
            var deleted = checkDelete ? new List<NecropolisCoffinData>() : null;

            var collected = await _service.CollectCoffinsWithDetailsAsync(
                player,
                shouldAutoDelete: checkDelete
                    ? d => ShouldAutoDeleteCoffin(d, catalog, autoDeleteRules, autoDeleteMinLevel)
                    : null,
                deletedOut: deleted);

            if (collected.Count > 0 || (deleted is { Count: > 0 }))
            {
                await PushMorgueStateAsync(player);
                if (collected.Count > 0)
                    await SendCoffinToastsAsync(player, collected, isDeleted: false);
                if (deleted is { Count: > 0 })
                    await SendCoffinToastsAsync(player, deleted, isDeleted: true);
            }
            else
            {
                int count = CountInventoryCoffins(player);
                if (!_lastInventoryCoffinCount.TryGetValue(player, out int prev) || prev != count)
                    await PushMorgueStateAsync(player);
            }
        }
        finally
        {
            _autoLootInFlight.TryRemove(player, out _);
        }
    }

    async Task SendCoffinToastsAsync(Player player, IReadOnlyList<NecropolisCoffinData> collected, bool isDeleted = false)
    {
        if (collected.Count == 0 || !ValidateBridgeCaller(player))
            return;

        var catalog = NecropolisCatalog.Current;
        var locker = _service.GetLockerCoffins(player);
        var lockerCounts = new Dictionary<(int Level, string Type, string ModText), int>(locker.Count);
        foreach (var entry in locker)
        {
            var key = (entry.Data.CorpseLevel, entry.Data.CorpseType, FormatModText(entry.Data, catalog));
            lockerCounts[key] = lockerCounts.GetValueOrDefault(key) + 1;
        }

        Dictionary<(int Level, string Type, string ModText), int>? batchTotals = null;
        Dictionary<(int Level, string Type, string ModText), int>? seenInBatch = null;
        if (!isDeleted)
        {
            batchTotals = new Dictionary<(int Level, string Type, string ModText), int>(collected.Count);
            foreach (var c in collected)
            {
                var key = (c.CorpseLevel, c.CorpseType, FormatModText(c, catalog));
                batchTotals[key] = batchTotals.GetValueOrDefault(key) + 1;
            }
            seenInBatch = new Dictionary<(int Level, string Type, string ModText), int>(batchTotals.Count);
        }

        foreach (var c in collected.Take(4))
        {
            string rawMod = FormatModText(c, catalog);
            var key = (c.CorpseLevel, c.CorpseType, rawMod);
            int ownedCount;
            if (!isDeleted && batchTotals is not null && seenInBatch is not null)
            {
                int postCount = lockerCounts.GetValueOrDefault(key);
                int preCount = Math.Max(0, postCount - batchTotals.GetValueOrDefault(key));
                int nextSeen = seenInBatch.GetValueOrDefault(key) + 1;
                seenInBatch[key] = nextSeen;
                ownedCount = preCount + nextSeen;
            }
            else
            {
                ownedCount = lockerCounts.GetValueOrDefault(key);
            }

            string tag = ResolveShortTag(c.CraftingModId, rawMod);
            string summary = FormatCompactToastSummary(c, rawMod);
            await _bridge!.TrySendAsync(
                player,
                new CoffinToastMsg(c.CorpseLevel, c.CorpseType, tag, summary, isDeleted, ownedCount),
                NecropolisProtocol.MsgCoffinToast);
        }
    }

    static string ResolveShortTag(string modId, string modText)
    {
        string combined = $"{modId} {modText}";
        if (combined.Contains("Cold", StringComparison.OrdinalIgnoreCase)) return "Cold";
        if (combined.Contains("Fire", StringComparison.OrdinalIgnoreCase)) return "Fire";
        if (combined.Contains("Lightning", StringComparison.OrdinalIgnoreCase)) return "Lightning";
        if (combined.Contains("Chaos", StringComparison.OrdinalIgnoreCase)) return "Chaos";
        if (combined.Contains("Life", StringComparison.OrdinalIgnoreCase)) return "Life";
        if (combined.Contains("Mana", StringComparison.OrdinalIgnoreCase)) return "Mana";
        if (combined.Contains("Speed", StringComparison.OrdinalIgnoreCase)) return "Speed";
        if (combined.Contains("Crit", StringComparison.OrdinalIgnoreCase)) return "Crit";
        if (combined.Contains("Defenc", StringComparison.OrdinalIgnoreCase) || combined.Contains("Defens", StringComparison.OrdinalIgnoreCase)) return "Def";
        if (combined.Contains("Physical", StringComparison.OrdinalIgnoreCase)) return "Physical";
        if (combined.Contains("Resist", StringComparison.OrdinalIgnoreCase)) return "Res";
        if (combined.Contains("Attr", StringComparison.OrdinalIgnoreCase)) return "Attr";
        if (combined.Contains("Gem", StringComparison.OrdinalIgnoreCase)) return "Gem";
        if (combined.Contains("Caster", StringComparison.OrdinalIgnoreCase)) return "Caster";
        if (combined.Contains("Attack", StringComparison.OrdinalIgnoreCase)) return "Attack";
        if (combined.Contains("Minion", StringComparison.OrdinalIgnoreCase)) return "Minion";
        return "Special";
    }

    static string FormatCompactToastSummary(NecropolisCoffinData data, string rawMod)
    {
        string id = data.CraftingModId;
        if (id.Equals("ModCondensing", StringComparison.OrdinalIgnoreCase))
            return NecropolisLang.T("Modifier Tier Rating", "词缀等阶修正");
        if (id.StartsWith("More", StringComparison.OrdinalIgnoreCase) && id.Contains("ModWeighting", StringComparison.OrdinalIgnoreCase))
        {
            string shortTagM = ResolveShortTag(id, rawMod);
            return NecropolisLang.T($"{shortTagM} More", $"{NecropolisLang.T(shortTagM, NecropolisLang.TagZh(shortTagM))} 更多");
        }
        if (id.StartsWith("Rarer", StringComparison.OrdinalIgnoreCase) && id.Contains("ModWeighting", StringComparison.OrdinalIgnoreCase))
        {
            string shortTagT = ResolveShortTag(id, rawMod);
            return NecropolisLang.T($"{shortTagT} Tier Rating", $"{NecropolisLang.T(shortTagT, NecropolisLang.TagZh(shortTagT))} 词缀等阶");
        }
        if (id.Contains("Condensing", StringComparison.OrdinalIgnoreCase))
        {
            string shortTagS = ResolveShortTag(id, rawMod);
            return NecropolisLang.T($"{shortTagS} Scarcer", $"{NecropolisLang.T(shortTagS, NecropolisLang.TagZh(shortTagS))} 更稀有");
        }
        if (id.Contains("Mirror", StringComparison.OrdinalIgnoreCase))
            return NecropolisLang.T("Mirror", "镜像");
        if (id.Contains("Fracture", StringComparison.OrdinalIgnoreCase))
            return NecropolisLang.T("Fracture", "裂解");
        if (id.Contains("Split", StringComparison.OrdinalIgnoreCase))
            return NecropolisLang.T("Split", "分裂");
        if (id.Contains("Quality", StringComparison.OrdinalIgnoreCase))
            return NecropolisLang.T("Quality", "品质");
        if (id.Contains("AdditionalExplicit", StringComparison.OrdinalIgnoreCase))
            return NecropolisLang.T("Additional Explicit", "额外词缀");
        if (id.Contains("AdditionalItem", StringComparison.OrdinalIgnoreCase))
            return NecropolisLang.T("Additional Copy", "额外复制");
        if (id.Contains("RowEffect", StringComparison.OrdinalIgnoreCase))
            return NecropolisLang.T("Row Effect", "行效果");
        if (id.Contains("ColumnEffect", StringComparison.OrdinalIgnoreCase))
            return NecropolisLang.T("Column Effect", "列效果");
        if (id.Contains("Corrupt", StringComparison.OrdinalIgnoreCase))
            return NecropolisLang.T("Corrupt", "腐化");

        string clean = rawMod.Replace('—', '-').Replace('–', '-').Replace("?", "");
        return clean.Length > 40 ? clean[..37] + "..." : clean;
    }

    public async Task PushMorgueStateAsync(Player player, string? toast = null, bool includeSimulation = false)
    {
        if (_bridge?.IsPluginReady(player) != true || !_service.TryResolveOwner(player, out var owner))
            return;

        var catalog = NecropolisCatalog.Current;
        var itemsCatalog = global::Game.ItemsFor(player);
        string selectedArch = _selectedArchetype.GetValueOrDefault(player, "Auto");
        string? archOverride = NormalizeArchetypeOverride(selectedArch);

        var locker = _service.GetLockerCoffins(player);
        var lockerDtos = new List<MorgueLockerItemDto>(locker.Count);
        foreach (var entry in locker)
        {
            lockerDtos.Add(new MorgueLockerItemDto(
                Id: entry.Id,
                CorpseLevel: entry.Data.CorpseLevel,
                CorpseType: entry.Data.CorpseType,
                ModId: entry.Data.CraftingModId,
                ModText: FormatModText(entry.Data, catalog),
                MonsterName: FormatMonsterName(entry.Data.MonsterVarietyId),
                MonsterVarietyId: entry.Data.MonsterVarietyId,
                IsAdjacencyBuffer: IsAdjacencyBuffer(entry.Data, catalog)));
        }

        var graves = _service.GetGraves(player);
        var (summary, topBases) = _service.ComputePreview(player, archOverride);

        var multiplierBySlot = new Dictionary<int, double>();
        if (summary is not null)
        {
            foreach (var ge in summary.GraveEffects)
                multiplierBySlot[ge.SlotId] = ge.EffectMultiplier;
        }

        var graveDtos = new List<MorgueGraveDto>(graves.Count);
        foreach (var (slotId, (data, _)) in graves.OrderBy(kv => kv.Key))
        {
            graveDtos.Add(new MorgueGraveDto(
                SlotId: slotId,
                CorpseLevel: data.CorpseLevel,
                CorpseType: data.CorpseType,
                ModId: data.CraftingModId,
                ModText: FormatModText(data, catalog),
                MonsterName: FormatMonsterName(data.MonsterVarietyId),
                EffectMultiplier: multiplierBySlot.GetValueOrDefault(slotId, 1.0),
                MonsterVarietyId: data.MonsterVarietyId));
        }

        MorguePreviewDto? previewDto = null;
        if (summary is not null)
        {
            var topBaseDtos = topBases
                .Select(b => new MorgueBasePreviewDto(b.BaseType.Name, b.ProbabilityPct, b.BaseType.Id))
                .ToList();

            var allTags = new HashSet<string>(summary.TagWeightBonusPct.Keys, StringComparer.OrdinalIgnoreCase);
            allTags.UnionWith(summary.TagTierRating.Keys);
            allTags.UnionWith(summary.TagCondensingPct.Keys);

            var (globalTierCutHint, tagTierCutHints) = NecropolisCraftingEngine.ComputeTierCutHints(
                summary,
                topBases,
                itemsCatalog,
                global::Game.RollsFor(player));

            int maxBaseSockets = topBases.Count > 0
                ? NecropolisCraftingEngine.GetMaxPossibleSockets(topBases.Select(b => b.BaseType), summary.FinalItemLevel)
                : 6;
            int effectiveMinLinks = maxBaseSockets > 0
                ? Math.Min(summary.MinLinkedSockets, maxBaseSockets)
                : 0;

            var tagDtos = allTags
                .Select(t => new MorgueTagEffectDto(
                    Tag: t,
                    WeightBonusPct: summary.TagWeightBonusPct.GetValueOrDefault(t, 0.0),
                    TierRating: summary.TagTierRating.GetValueOrDefault(t, 0.0),
                    CondensingPct: summary.TagCondensingPct.GetValueOrDefault(t, 0.0),
                    TierCutHint: tagTierCutHints.GetValueOrDefault(t)))
                .Where(t => Math.Abs(t.WeightBonusPct) > 0.01 || Math.Abs(t.TierRating) > 0.01 || Math.Abs(t.CondensingPct) > 0.01)
                .OrderByDescending(t => t.WeightBonusPct)
                .ThenByDescending(t => t.TierRating)
                .ToList();

            var specialEffects = new List<string>();
            if (summary.ExclusiveModRating > 0)
                specialEffects.Add(NecropolisLang.T($"Haunted / Exclusive Mods (+{summary.ExclusiveModRating:0.#}%)", $"灵异 / 专属词缀（+{summary.ExclusiveModRating:0.#}%）"));
            if (summary.ReplaceWithRandomModChancePct > 0)
                specialEffects.Add(NecropolisLang.T($"{summary.ReplaceWithRandomModChancePct:0.#}% Replace Explicit with Random Mod", $"{summary.ReplaceWithRandomModChancePct:0.#}% 几率将一条词缀替换为随机词缀"));
            if (summary.AddSellPriceImplicit)
                specialEffects.Add(NecropolisLang.T("Adds High Vendor Sell Price Implicit", "添加高额商人售价固定词缀"));
            foreach (var (cType, pct) in summary.CorpseNotConsumedChancePct.OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase))
            {
                if (pct > 0)
                    specialEffects.Add(NecropolisLang.T($"{Math.Min(100.0, pct):0.#}% Chance {cType} Corpses Not Consumed", $"{Math.Min(100.0, pct):0.#}% 几率 {TypeZh(cType)} 尸体不被消耗"));
            }
            if (summary.SpecialBaseFlags.Count > 0)
                specialEffects.Add(NecropolisLang.T($"Special Base Pool Active ({summary.SpecialBaseFlags.Count})", $"特殊基底池生效（{summary.SpecialBaseFlags.Count}）"));

            previewDto = new MorguePreviewDto(
                CorpseCount: summary.CorpseCount,
                AverageCorpseLevel: summary.AverageCorpseLevel,
                FinalItemLevel: summary.FinalItemLevel,
                TargetCraftItemTypeName: summary.TargetCraftItemTypeName,
                TopBases: topBaseDtos,
                TagEffects: tagDtos,
                GlobalTierRating: summary.GlobalTierRating,
                ExplicitModDelta: summary.ExplicitModDelta,
                QualityBonus: summary.QualityBonus,
                FractureChancePct: summary.FractureChancePct,
                AdditionalCopyChancePct: summary.AdditionalCopyChancePct,
                SplitChancePct: summary.SplitChancePct,
                MirrorChancePct: summary.MirrorChancePct,
                CorruptItem: summary.CorruptItem,
                CorruptedImplicitChancePct: summary.CorruptedImplicitChancePct,
                AddShaperOrElderInfluence: summary.AddShaperOrElderInfluence,
                AddConquerorInfluence: summary.AddConquerorInfluence,
                UniqueCraftChancePct: summary.UniqueCraftChancePct,
                UniqueFamily: summary.UniqueFamily,
                PrefixWeightBonusPct: summary.PrefixWeightBonusPct,
                SuffixWeightBonusPct: summary.SuffixWeightBonusPct,
                ExplicitValueRerolls: summary.ExplicitValueRerolls,
                BaseDefenceRerolls: summary.BaseDefenceRerolls,
                ImplicitRerolls: summary.ImplicitRerolls,
                SocketRerolls: summary.SocketRerolls,
                LinkRerolls: summary.LinkRerolls,
                MinLinkedSockets: effectiveMinLinks,
                RollBaseHigherLevelCount: summary.RollBaseHigherLevelCount,
                SpecialEffects: specialEffects,
                GlobalTierCutHint: globalTierCutHint,
                MaxPossibleBaseSockets: maxBaseSockets);
        }

        var tray = _service.GetRewardTray(player);
        MorgueSimulationDto? simulationDto = null;
        if (includeSimulation && summary is not null && tray.Count == 0)
        {
            simulationDto = NecropolisCraftingEngine.SimulateCraft(
                summary,
                catalog,
                itemsCatalog,
                global::Game.RollsFor(player),
                iterations: 200);
        }
        var trayDtos = new List<MorgueTrayItemDto>(tray.Count);
        foreach (var entry in tray)
        {
            var bt = itemsCatalog.ByHash(entry.Item.TypeHash);
            string baseName = bt?.Name ?? "Item";
            string itemClass = FormatItemClass(bt?.Class ?? "");
            string itemName = !string.IsNullOrWhiteSpace(entry.Item.CustomName) ? entry.Item.CustomName : baseName;
            var mods = new List<string>(entry.Item.Mods.Count);
            int explicitIdx = 0;
            foreach (var m in entry.Item.Mods)
            {
                bool isFractured = m.Section == ModSection.Explicit && explicitIdx++ < entry.Item.FracturedCount;
                mods.Add(NecropolisModFormatter.FormatItemMod(m, itemsCatalog.Mods, isFractured));
            }

            trayDtos.Add(new MorgueTrayItemDto(
                Id: entry.Id,
                Name: itemName,
                BaseName: baseName,
                Rarity: entry.Item.Rarity.ToString(),
                ItemLevel: entry.Item.ItemLevel,
                Quality: entry.Item.Quality,
                FracturedCount: entry.Item.FracturedCount,
                Split: entry.Item.Split,
                Mirrored: entry.Item.Mirrored,
                Corrupted: entry.Item.Corrupted,
                Mods: mods,
                ItemClass: itemClass,
                BaseTypeId: bt?.Id ?? ""));
        }

        var archetypes = new List<string> { "Auto" };
        foreach (var t in catalog.CraftItemTypes)
        {
            if (t.Row <= 22 && !string.IsNullOrWhiteSpace(t.Name) && !archetypes.Contains(t.Name, StringComparer.OrdinalIgnoreCase))
                archetypes.Add(t.Name);
        }

        bool isInHideout = HideoutCatalog.ByArea(player.Layout.Hash) is not null;
        int invCount = CountInventoryCoffins(player);
        _lastInventoryCoffinCount[player] = invCount;
        var (autoDeleteEnabled, autoDeleteRules, autoDeleteMinLevel) = _service.GetAutoDeleteFilter(player);

        var preferences = _service.GetPreferences(owner);
        var msg = new MorgueStateSyncMsg(
            LockerCoffins: lockerDtos,
            BuriedGraves: graveDtos,
            Preview: previewDto,
            RewardTray: trayDtos,
            SelectedArchetype: selectedArch,
            AvailableArchetypes: archetypes,
            StatusToast: toast,
            InventoryCoffinCount: invCount,
            IsInHideout: isInHideout,
            AutoCollectEnabled: preferences.AutoCollect,
            ToastDurationSec: preferences.Duration,
            ShowHideoutWidget: _service.GetShowHideoutWidget(),
            AutoDeleteEnabled: autoDeleteEnabled,
            AutoDeleteRules: autoDeleteRules,
            AdjacencyEffectMultiplier: _service.GetAdjacencyEffectMultiplier(),
            AutoDeleteMinItemLevel: autoDeleteMinLevel,
            Simulation: simulationDto);

        await _bridge!.TrySendAsync(player, msg, NecropolisProtocol.MsgMorgueState);
    }

    static int CountInventoryCoffins(Player player)
    {
        var inv = global::Game.ItemsOf(player);
        byte[] rows = NecropolisMorgueService.GetAccessibleInventoryRows(player);
        int count = 0;
        foreach (byte row in rows)
        {
            foreach (var entry in inv.Items(row))
            {
                if (NecropolisCoffin.TryRead(entry.Item, out var data) && data is not null)
                    count++;
            }
        }
        return count;
    }

    async Task<int> SmartAutoBuryAsync(Player player, int maxCount)
    {
        if (!_service.TryResolveOwner(player, out _))
            return 0;

        int boundedCount = Math.Clamp(maxCount, 1, NecropolisGraveyardGraph.GraveCount);
        await _service.CollectCoffinsFromInventoryAsync(player);
        var catalog = NecropolisCatalog.Current;
        var locker = _service.GetLockerCoffins(player);
        if (locker.Count == 0)
            return 0;

        var occupied = _service.GetGraves(player).Keys.ToHashSet();
        var emptySlots = NecropolisGraveyardGraph.Nodes
            .Where(n => !occupied.Contains(n.SlotId))
            .ToList();
        if (emptySlots.Count == 0)
            return 0;

        var buffers = locker.Where(c => IsAdjacencyBuffer(c.Data, catalog)).ToList();
        var regular = locker.Where(c => !IsAdjacencyBuffer(c.Data, catalog)).ToList();

        int buried = 0;

        // 1. Place adjacency/row/column buffers into cluster centers (highest neighbor count, closest to center).
        foreach (var buf in buffers)
        {
            if (buried >= boundedCount || emptySlots.Count == 0)
                break;

            var targetNode = emptySlots
                .OrderByDescending(n => n.AdjacentSlotIds.Count)
                .ThenBy(n => Math.Abs(n.X - 6) + Math.Abs(n.Y - 3))
                .First();

            var (ok, _) = await _service.BuryCoffinAsync(player, targetNode.SlotId, buf.Id);
            if (ok)
            {
                occupied.Add(targetNode.SlotId);
                emptySlots.Remove(targetNode);
                buried++;
            }
        }

        // 2. Place remaining coffins into empty slots adjacent to already-occupied nodes first (cluster synergy).
        foreach (var entry in regular)
        {
            if (buried >= boundedCount || emptySlots.Count == 0)
                break;

            var targetNode = emptySlots
                .OrderByDescending(n => n.AdjacentSlotIds.Count(adj => occupied.Contains(adj)))
                .ThenByDescending(n => n.AdjacentSlotIds.Count)
                .ThenBy(n => Math.Abs(n.X - 6) + Math.Abs(n.Y - 3))
                .First();

            var (ok, _) = await _service.BuryCoffinAsync(player, targetNode.SlotId, entry.Id);
            if (ok)
            {
                occupied.Add(targetNode.SlotId);
                emptySlots.Remove(targetNode);
                buried++;
            }
        }

        return buried;
    }

    static string? NormalizeArchetypeOverride(string? arch) =>
        string.IsNullOrWhiteSpace(arch) || arch.Equals("Auto", StringComparison.OrdinalIgnoreCase)
            ? null
            : arch;

    static bool IsAdjacencyBuffer(NecropolisCoffinData data, NecropolisCatalogSnapshot catalog)
    {
        foreach (var s in data.Stats)
        {
            if (catalog.StatIdByRow.TryGetValue(s.Stat, out string? statId) &&
                (statId.Contains("adjacent", StringComparison.OrdinalIgnoreCase) ||
                 statId.Contains("row_effect", StringComparison.OrdinalIgnoreCase) ||
                 statId.Contains("column_effect", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }
        return data.CraftingModId.Contains("Adjacent", StringComparison.OrdinalIgnoreCase)
            || data.CraftingModId.Contains("RowEffect", StringComparison.OrdinalIgnoreCase)
            || data.CraftingModId.Contains("ColumnEffect", StringComparison.OrdinalIgnoreCase);
    }

    static string FormatItemClass(string rawClass)
    {
        if (string.IsNullOrWhiteSpace(rawClass))
            return "";
        return rawClass switch
        {
            "Body Armour" or "BodyArmour" => NecropolisLang.T("Body Armour", "胸甲"),
            "One Hand Sword" or "OneHandSword" => NecropolisLang.T("One Hand Sword", "单手剑"),
            "Two Hand Sword" or "TwoHandSword" => NecropolisLang.T("Two Hand Sword", "双手剑"),
            "One Hand Axe" or "OneHandAxe" => NecropolisLang.T("One Hand Axe", "单手斧"),
            "Two Hand Axe" or "TwoHandAxe" => NecropolisLang.T("Two Hand Axe", "双手斧"),
            "One Hand Mace" or "OneHandMace" => NecropolisLang.T("One Hand Mace", "单手锤"),
            "Two Hand Mace" or "TwoHandMace" => NecropolisLang.T("Two Hand Mace", "双手锤"),
            "Thrusting One Hand Sword" or "ThrustingOneHandSword" => NecropolisLang.T("Thrusting Sword", "刺剑"),
            _ => rawClass.Replace('_', ' '),
        };
    }

    static bool ShouldAutoDeleteCoffin(
        NecropolisCoffinData data,
        NecropolisCatalogSnapshot catalog,
        IReadOnlyList<string> rules,
        int minItemLevel) =>
        (minItemLevel > 1 && data.CorpseLevel < minItemLevel) ||
        (rules.Count > 0 && NecropolisCoffinFilter.MatchesAnyRule(data.CraftingModId, FormatModText(data, catalog), rules));

    static string FormatMonsterName(string varietyId)
    {
        if (string.IsNullOrWhiteSpace(varietyId))
            return NecropolisLang.T("Corpse", "尸体");
        int idx = varietyId.LastIndexOf('/');
        string tail = idx >= 0 ? varietyId[(idx + 1)..] : varietyId;
        return tail.Replace('_', ' ');
    }

    static string FormatModText(NecropolisCoffinData data, NecropolisCatalogSnapshot catalog) =>
        FormatStatsText(data.Stats, data.CraftingModId, catalog);

    internal static string FormatStatsText(IReadOnlyList<NecropolisStatValue> stats, string modId, NecropolisCatalogSnapshot catalog)
    {
        if (stats.Count == 0)
            return modId;

        var parts = new List<string>(stats.Count);
        foreach (var st in stats)
        {
            if (!catalog.StatIdByRow.TryGetValue(st.Stat, out string? statId))
            {
                parts.Add($"{modId}: {st.Value}");
                continue;
            }
            parts.Add(HumanizeStat(statId, st.Value));
        }
        return string.Join("; ", parts);
    }

    static string TitleTag(string tag) => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(tag.Replace('_', ' '));

    static string TypeZh(string type) => type.ToLowerInvariant() switch
    {
        "beast" => "野兽", "undead" => "不死", "demon" => "恶魔", "construct" => "构装", "humanoid" => "人形", "eldritch" => "异界", _ => type,
    };

    static string CraftIsZh(string baseKey) => baseKey switch
    {
        "amulet" => "制作结果为护符", "belt" => "制作结果为腰带", "ring" => "制作结果为戒指",
        "bone_ring" => "制作结果为骸骨戒指", "breach_ring" => "制作结果为裂隙戒指",
        "cerulean_ring" => "制作结果为蔚蓝戒指（需匹配怪物）", "iolite_ring" => "制作结果为堇青石戒指（需匹配怪物）",
        "opal_ring" => "制作结果为蛋白石戒指（需匹配怪物）", "steel_ring" => "制作结果为钢戒指（需匹配怪物）",
        "vermillion_ring" => "制作结果为朱砂戒指（需匹配怪物）",
        "grasping_mail" => "制作结果为攫取锁甲", "heist_weapon" => "制作结果为劫掠武器",
        "minion_wand" => "制作结果为召唤法杖", "ritual_armour" => "制作结果为仪式护甲",
        "sacrificial_garb" => "制作结果为献祭之袍", "ward_armour" => "制作结果为护盾护甲",
        "stygian_vise" => "制作结果为冥河腰带", "talisman" => "制作结果为护符",
        _ => "制作结果为" + baseKey.Replace('_', ' '),
    };

    static string HumanizeStat(string statId, int value)
    {
        if (statId.Equals("necropolis_mod_condensing_%", StringComparison.OrdinalIgnoreCase))
            return NecropolisLang.T($"+{value} to Modifier Tier Rating", $"+{value} 词缀等阶修正");

        if (statId.StartsWith("necropolis_rarer_", StringComparison.OrdinalIgnoreCase) &&
            statId.EndsWith("_mod_+%", StringComparison.OrdinalIgnoreCase))
        {
            string tag = statId["necropolis_rarer_".Length..^"_mod_+%".Length];
            return NecropolisLang.T($"+{value} to {TitleTag(tag)} Modifier Tier Rating", $"+{value} {NecropolisLang.TagZh(tag)}词缀等阶修正");
        }

        if (statId.StartsWith("necropolis_", StringComparison.OrdinalIgnoreCase) &&
            statId.EndsWith("_mod_condensing_%", StringComparison.OrdinalIgnoreCase))
        {
            string tag = statId["necropolis_".Length..^"_mod_condensing_%".Length];
            return NecropolisLang.T($"{value}% Scarcer {TitleTag(tag)} Modifiers", $"{value}% 更稀有的 {NecropolisLang.TagZh(tag)} 词缀");
        }

        string lower = statId.ToLowerInvariant();
        string body = lower.StartsWith("necropolis_", StringComparison.Ordinal) ? lower["necropolis_".Length..] : lower;
        string sg = value >= 0 ? "+" : "";

        // 标签权重/相邻/不消耗类（中文模式给出完整中文短语；英文保持原通用措辞）。
        if (body.EndsWith("_mod_weight_+%", StringComparison.Ordinal))
        {
            string tag = body[..^"_mod_weight_+%".Length];
            return NecropolisLang.T($"{sg}{value}% {TitleTag(tag)} Mod Weight", $"{sg}{value}% {NecropolisLang.TagZh(tag)}词缀权重");
        }
        if (body == "exclusive_mod_weight_+%")
            return NecropolisLang.T($"{sg}{value}% Exclusive Mod Weight", $"{sg}{value}% 专属词缀权重");
        if (body == "influence_mod_weight_+%")
            return NecropolisLang.T($"{sg}{value}% Influence Mod Weight", $"{sg}{value}% 势力词缀权重");
        if (body.StartsWith("adjacent_", StringComparison.Ordinal) && body.EndsWith("_corpse_effect_+%", StringComparison.Ordinal))
        {
            string type = body["adjacent_".Length..^"_corpse_effect_+%".Length];
            return NecropolisLang.T($"{sg}{value}% Adjacent {TitleTag(type)} Corpse Effect", $"{sg}{value}% 相邻{TypeZh(type)}尸体效果");
        }
        if (body.EndsWith("_corpses_not_consumed_chance_%", StringComparison.Ordinal))
        {
            string type = body[..^"_corpses_not_consumed_chance_%".Length];
            return NecropolisLang.T($"{sg}{value}% {TitleTag(type)} Corpses Not Consumed Chance", $"{sg}{value}% {TypeZh(type)}尸体不被消耗几率");
        }
        switch (body)
        {
            case "num_explicit_modifiers_+":
                return NecropolisLang.T($"{sg}{value} Num Explicit Modifiers +", $"{(value >= 0 ? "+" : "")}{value} 显式词缀数量");
            case "item_level_+":
                return NecropolisLang.T($"{sg}{value} Item Level +", $"{(value >= 0 ? "+" : "")}{value} 物品等级");
            case "quality_+":
                return NecropolisLang.T($"{sg}{value} Quality +", $"{sg}{value}% 品质");
            case "prefix_weighting_+%":
                return NecropolisLang.T($"{sg}{value}% Prefix Weighting", $"{sg}{value}% 前缀权重");
            case "suffix_weighting_+%":
                return NecropolisLang.T($"{sg}{value}% Suffix Weighting", $"{sg}{value}% 后缀权重");
            case "row_effect_+%":
                return NecropolisLang.T($"{sg}{value}% Row Effect", $"{sg}{value}% 行效果");
            case "column_effect_+%":
                return NecropolisLang.T($"{sg}{value}% Column Effect", $"{sg}{value}% 列效果");
            case "additional_item_chance_%":
                return NecropolisLang.T($"{sg}{value}% Additional Item Chance", $"{sg}{value}% 额外物品几率");
            case "fracture_chance_%":
                return NecropolisLang.T($"{sg}{value}% Fracture Chance", $"{sg}{value}% 裂解几率");
            case "split_crafted_items_chance_%":
                return NecropolisLang.T($"{sg}{value}% Split Crafted Items Chance", $"{sg}{value}% 分裂制作物品几率");
            case "mirror_crafted_items_chance_%":
                return NecropolisLang.T($"{sg}{value}% Mirror Crafted Items Chance", $"{sg}{value}% 镜像制作物品几率");
            case "corrupted_item_implicit_chance_+%":
                return NecropolisLang.T($"{sg}{value}% Corrupted Item Implicit Chance", $"{sg}{value}% 腐化物品固定词缀几率");
            case "corrupt_item":
                return NecropolisLang.T($"{sg}{value} Corrupt Item", "腐化物品");
            case "base_has_str_requirement":
                return NecropolisLang.T($"{sg}{value} Base Has Str Requirement", "基底需要力量");
            case "base_has_dex_requirement":
                return NecropolisLang.T($"{sg}{value} Base Has Dex Requirement", "基底需要敏捷");
            case "base_has_int_requirement":
                return NecropolisLang.T($"{sg}{value} Base Has Int Requirement", "基底需要智慧");
            case "base_has_no_str_requirement":
                return NecropolisLang.T($"{sg}{value} Base Has No Str Requirement", "基底无需力量");
            case "base_has_no_dex_requirement":
                return NecropolisLang.T($"{sg}{value} Base Has No Dex Requirement", "基底无需敏捷");
            case "base_has_no_int_requirement":
                return NecropolisLang.T($"{sg}{value} Base Has No Int Requirement", "基底无需智慧");
            case "can_roll_exclusive_mods":
                return NecropolisLang.T($"{sg}{value} Can Roll Exclusive Mods", "可掷出专属词缀");
            case "display_requires_matching_monster":
                return NecropolisLang.T($"{sg}{value} Display Requires Matching Monster", "仅在尸体类型匹配时生效");
            case "add_conqueror_influence":
                return NecropolisLang.T($"{sg}{value} Add Conqueror Influence", "添加征服者势力");
            case "add_elder_or_shaper_influence":
                return NecropolisLang.T($"{sg}{value} Add Elder Or Shaper Influence", "添加塑界者或裂界者势力");
            case "add_sell_price_implicit":
                return NecropolisLang.T($"{sg}{value} Add Sell Price Implicit", "添加高额商人售价固定词缀");
            case "meteor_shower_on_pack_death":
                return NecropolisLang.T($"{sg}{value} Meteor Shower On Pack Death", "击杀怪群时降下陨石雨");
            case "corrupting_tempest_on_pack_death":
                return NecropolisLang.T($"{sg}{value} Corrupting Tempest On Pack Death", "击杀怪群时出现腐化风暴");
            case "strongbox_on_pack_death":
                return NecropolisLang.T($"{sg}{value} Strongbox On Pack Death", "击杀怪群时出现保险箱");
            case "tormented_spirit_on_pack_death":
                return NecropolisLang.T($"{sg}{value} Tormented Spirit On Pack Death", "击杀怪群时释放苦难幽魂");
            case "force_lantern_mod_hash":
                return NecropolisLang.T($"{sg}{value} Force Lantern Mod", "强制灯笼词缀");
        }
        if (body.StartsWith("craft_is_", StringComparison.Ordinal))
        {
            string baseKey = body["craft_is_".Length..];
            return NecropolisLang.T($"{sg}{value} Craft Is {TitleTag(baseKey)}", CraftIsZh(baseKey));
        }
        if (body.StartsWith("unique_", StringComparison.Ordinal))
        {
            var um = System.Text.RegularExpressions.Regex.Match(body, @"^unique_([a-z]+)_(\d+)$");
            if (um.Success)
            {
                string enName = TitleTag(um.Groups[1].Value);
                string zhName = um.Groups[1].Value switch { "perandus" => "佩兰杜斯", "veruso" => "维鲁索", "phrecia" => "弗蕾西亚", "nevalius" => "内瓦利乌斯", "grattus" => "格拉图斯", _ => enName };
                string num = um.Groups[2].Value;
                return NecropolisLang.T($"{sg}{value} Unique {enName} {num}", $"传奇制作：{zhName} {num}");
            }
        }

        switch (statId)
        {
            case "necropolis_this_and_adjacent_graves_random_when_buried":
                return NecropolisLang.T("Randomizes the crafting effect of this and adjacent corpses when buried", "埋葬时随机化自身与相邻尸体的制作效果");
            case "necropolis_random_craft_rare_crafts_more_common":
                return NecropolisLang.T("Replaces a crafted explicit modifier with a random modifier", "将一条已制作的词缀替换为随机词缀");
            case "necropolis_minimum_linked_sockets_+_up_to_4":
                return NecropolisLang.T($"{(value >= 0 ? "+" : "")}{value} Minimum Linked Sockets (up to 4)", $"{(value >= 0 ? "+" : "")}{value} 最少已连接插槽（最多 4）");
            case "necropolis_minimum_linked_sockets_+_up_to_5":
                return NecropolisLang.T($"{(value >= 0 ? "+" : "")}{value} Minimum Linked Sockets (up to 5)", $"{(value >= 0 ? "+" : "")}{value} 最少已连接插槽（最多 5）");
            case "necropolis_minimum_linked_sockets_+_up_to_6":
                return NecropolisLang.T($"{(value >= 0 ? "+" : "")}{value} Minimum Linked Sockets (up to 6)", $"{(value >= 0 ? "+" : "")}{value} 最少已连接插槽（最多 6）");
            case "necropolis_reroll_links_x_times":
                return NecropolisLang.T($"Reroll Links {value} Times", $"重掷连接 {value} 次");
            case "necropolis_reroll_sockets_x_times":
                return NecropolisLang.T($"Reroll Sockets {value} Times", $"重掷插槽 {value} 次");
            case "necropolis_reroll_base_defences_x_times":
                return NecropolisLang.T($"Reroll Base Defences {value} Times", $"重掷基底防御 {value} 次");
            case "necropolis_reroll_implicits_x_times":
                return NecropolisLang.T($"Reroll Implicits {value} Times", $"重掷固定词缀 {value} 次");
            case "necropolis_roll_base_x_times_for_highest_level":
                return NecropolisLang.T($"Roll Base {value} Times for Highest Level", $"重掷基底 {value} 次以取最高等级");
            case "necropolis_num_lucky_explicit_values_rerolls":
                return NecropolisLang.T($"Reroll Explicit Values {value} Times (Keep Best)", $"重掷词缀数值 {value} 次（保留最佳）");
        }

        string clean = statId;
        if (clean.StartsWith("necropolis_", StringComparison.OrdinalIgnoreCase))
            clean = clean["necropolis_".Length..];

        bool isPct = clean.EndsWith("+%", StringComparison.Ordinal) || clean.EndsWith("_%");
        clean = clean.Replace("+%", "").Replace("_%", "").Replace('_', ' ').Trim();
        clean = clean.Replace(" x ", " ", StringComparison.OrdinalIgnoreCase).Trim();

        if (clean.Length > 0)
            clean = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(clean);

        string sign = value >= 0 ? "+" : "";
        return isPct ? $"{sign}{value}% {clean}" : $"{sign}{value} {clean}";
    }
}
