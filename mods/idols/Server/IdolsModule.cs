using System.Globalization;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace GameServer.Modules.Idols;

/// <summary>
/// Legacy of Phrecia's Idols: items with map modifiers that affect every map the character opens while they lie in
/// the Idol inventories. Vanilla 3.29.3 clients use the 4×5 Atlas side panel (<see cref="IdolRules.Row"/> = row 62),
/// while players with the optional LECE client half get the full 32-cell Phrecia Idol Board backed by
/// <c>MapRelics1</c> (<see cref="IdolRules.BoardRow"/> = row 89).
/// </summary>
public sealed class IdolsModule : IModule, IDisposable
{
    sealed record Choices(bool EnableAtlasTree, double DropRate, string Language = "en");

    readonly NativeBridgeProtocol _bridge = new();
    bool _disposed;

    public static void LoadData() => IdolRules.LoadGameData();

    /// <inheritdoc/>
    public void Load(IModuleContext module)
    {
        LoadData();
        var choices = module.Settings<Choices>();
        IdolsLang.Zh = IsSimplifiedChinese(choices.Language);
        string id = module.Manifest.Id;
        module.Lifetime.Own(new CleanupAction(_bridge.Clear));

        // Idols have the jewels' affix caps: two a side, three or four on a rare.
        ItemRolls.UseJewelAffixCaps(module.Lifetime, IdolRules.ItemClass);
        GameEvents.BeyondMergeRadiusFinal.Add(id, IdolRules.BeyondMergeRadiusFinal);
        GameEvents.AdditionalRogueExiles.Add(id, IdolRules.AdditionalRogueExiles);
        module.Log($"Atlas passive tree {(choices.EnableAtlasTree ? "kept beside Idols" : "replaced by Idols")}, drop rate ×{choices.DropRate:0.##} (row 62 fallback + row 89 32-cell board)");

        // The league's stat: with it the client hides the Atlas passive tree. Nothing else the Idols need depends on it.
        if (!choices.EnableAtlasTree)
            InstanceEvents.AreaStats.Add(id, _ =>
                Stats.Key(IdolRules.LeagueStat) is uint key ? new Dictionary<uint, int> { [key] = 1 } : null);

        GameEvents.InventorySlot.Add(id, (_, slot) =>
            slot.Row == IdolRules.Row ? slot with { Kind = IdolRules.PanelKind } : null);

        GameEvents.InventoryPlacementRefusal.Add(id, p =>
        {
            if (!IdolRules.IsIdolRow(p.Row)) return null;
            if (ItemsFor(p.Player).ByHash(p.Item.TypeHash) is not { } type || !IdolRules.IsIdol(type))
                return IdolsLang.T("Only Idols go in the Idol inventory.", "只有神像可以放入神像背包。");
            if (p.Row == IdolRules.BoardRow)
            {
                if (IdolBoardService.MutationRefusal(p.Player) is { } busy) return busy;
                // Native placement has already resolved overlaps and the possible swap.
                if (!IdolBoardGeometry.CanPlace(p.X, p.Y, type.Width, type.Height, [], out var reason, chinese: IdolsLang.Zh)) return reason;
            }
            return IdolRules.LimitRefusal(ItemsOf(p.Player), p.Item, p.Replaced);
        });

        GameEvents.MapOpening.Add(id, request =>
        {
            if (request.Campaign || request.Opening is not { } opening) return;
            var player = request.Player;
            var idols = IdolRules.Placed(ItemsOf(player), ItemsFor(player));
            if (idols.Count == 0) return;
            var stats = ItemModStats.Sum(idols, ItemsFor(player).Mods);
            request.Opening = opening with { Mods = IdolRules.With(opening.Mods, stats) };
            Console.WriteLine($"[gateway] {player.Connection.Remote} {CharacterName(player)}: {idols.Count} Idol(s) add {stats.Count} stat(s) to {opening.Area.Name}");
        });

        // Faustus's gamble window has an Idols tab.
        GameEvents.Gambles.Add(id, window =>
        {
            if (!IdolRules.GamblesIdols(window.Npc)) return;
            var player = window.Player;
            foreach (var (shown, idol, gold) in IdolRules.GambleOffers(ItemsFor(player), window.CharacterLevel, window.PriceLevel))
                window.Offers.Add(new(shown, gold,
                    random => IdolRules.Gamble(ItemsFor(player), RollsFor(player), UniquesFor(player), idol, window.CharacterLevel, random), "Idols"));
        });

        if (choices.DropRate > 0)
            GameEvents.Drops.Add(id, roll =>
            {
                var player = roll.Player;
                if (roll.Cancel || MapRunOf(player) is not { Atlas: true } || MapModsOf(player) is not { } mapMods) return;
                double rate = choices.DropRate * mapMods.QuantityFactor * Math.Max(0, roll.Quantity);
                if (rate > 0 && IdolRules.Drop(ItemsFor(player), RollsFor(player), UniquesFor(player), roll.Monster.Level, roll.Monster.Rarity, rate, AreaRng(player)) is { } idol)
                    roll.Made.Add(idol);
            });

        // Optional LECE 32-cell Idol Board bridge (0x02CA HostRuleset 0xA0) and /idols command.
        GameEvents.Packet(InstanceRulesets.ActionId).Add(id, HandleRulesetAction);
        GameEvents.PlayerLeaving.Add(id, OnPlayerLeaving);
        // AreaTick binds again for existing connections when the mod reloads. Replay only
        // a cached handshake for this league, without broadcasting another ServerHandshake.
        GameEvents.AreaTick.Add(id, player =>
        {
            if (!_bridge.IsPluginReady(player)) return null;
            bool sent = false;
            return (p, _) =>
            {
                if (sent) return Task.CompletedTask;
                sent = true;
                return OnPluginHandshakeAsync(p);
            };
        });
        GameEvents.Command(
            id,
            "idols",
            IdolsLang.T("/idols [status | migrate | unmigrate | clear] (open the 32-cell Idol Board or inspect/migrate placed Idols)", "/idols [status | migrate | unmigrate | clear]（打开 32 格神像板，或查看/迁移已放置的神像）"),
            HandleIdolsCommand);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _bridge.Clear();
        IdolsLang.Zh = false;
    }

    static bool IsSimplifiedChinese(string? language)
    {
        string lang = (language ?? string.Empty).Trim();
        return lang.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase)
            || lang.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase)
            || lang.Equals("zh-CN", StringComparison.OrdinalIgnoreCase)
            || lang.Equals("zh-SG", StringComparison.OrdinalIgnoreCase);
    }

    Task OnPlayerLeaving(Player player, string _)
    {
        _bridge.Remove(player);

        return Task.CompletedTask;
    }

    Task<bool> HandleRulesetAction(Player player, byte[] message) =>
        _bridge.TryHandleRulesetActionAsync(player, message, OnPluginHandshakeAsync, HandleBridgeMessageAsync);

    async Task OnPluginHandshakeAsync(Player player)
    {
        var sync = IdolBoardService.BuildSync(player, string.Empty, succeeded: true, openPanel: false);
        await _bridge.SendBoardSyncAsync(player, sync).ConfigureAwait(false);
    }

    async Task HandleBridgeMessageAsync(Player player, string messageType, string payloadJson)
    {
        switch (messageType)
        {
            case IdolBoardProtocol.SyncRequestType:
            {
                var sync = IdolBoardService.BuildSync(player, string.Empty, succeeded: true, openPanel: false);
                await _bridge.SendBoardSyncAsync(player, sync).ConfigureAwait(false);
                break;
            }

            case IdolBoardProtocol.PlaceRequestType:
            {
                if (!NativeBridgeProtocol.TryParsePlaceRequest(payloadJson, out var req))
                {
                    await _bridge.SendToastAsync(player, new IdolBoardToast(IdolsLang.T("Idol Board", "神像板"), IdolsLang.T("Invalid place request.", "无效的放置请求。"), "Warning")).ConfigureAwait(false);
                    return;
                }

                var (sync, toast) = await IdolBoardService.PlaceIdolAsync(player, req).ConfigureAwait(false);
                await _bridge.SendBoardSyncAsync(player, sync).ConfigureAwait(false);
                if (toast is not null)
                {
                    await _bridge.SendToastAsync(player, toast).ConfigureAwait(false);
                }
                break;
            }

            case IdolBoardProtocol.RepositionRequestType:
            {
                if (!NativeBridgeProtocol.TryParseRepositionRequest(payloadJson, out var req))
                {
                    await _bridge.SendToastAsync(player, new IdolBoardToast(IdolsLang.T("Idol Board", "神像板"), IdolsLang.T("Invalid move request.", "无效的移动请求。"), "Warning")).ConfigureAwait(false);
                    return;
                }

                var (sync, toast) = await IdolBoardService.RepositionIdolAsync(player, req).ConfigureAwait(false);
                await _bridge.SendBoardSyncAsync(player, sync).ConfigureAwait(false);
                if (toast is not null) await _bridge.SendToastAsync(player, toast).ConfigureAwait(false);
                break;
            }

            case IdolBoardProtocol.RemoveRequestType:
            {
                if (!NativeBridgeProtocol.TryParseRemoveRequest(payloadJson, out var req))
                {
                    await _bridge.SendToastAsync(player, new IdolBoardToast(IdolsLang.T("Idol Board", "神像板"), IdolsLang.T("Invalid remove request.", "无效的移除请求。"), "Warning")).ConfigureAwait(false);
                    return;
                }

                var (sync, toast) = await IdolBoardService.RemoveIdolAsync(player, req).ConfigureAwait(false);
                await _bridge.SendBoardSyncAsync(player, sync).ConfigureAwait(false);
                if (toast is not null)
                {
                    await _bridge.SendToastAsync(player, toast).ConfigureAwait(false);
                }
                break;
            }

            case IdolBoardProtocol.MigrateLegacyRequestType:
            {
                var (_, _, sync, toast) = await IdolBoardService.MigrateLegacyToBoardAsync(player).ConfigureAwait(false);
                await _bridge.SendBoardSyncAsync(player, sync).ConfigureAwait(false);
                await _bridge.SendToastAsync(player, toast).ConfigureAwait(false);
                break;
            }
        }
    }

    async Task HandleIdolsCommand(Player player, string[] args)
    {
        string sub = args.Length > 0 ? args[0].Trim() : string.Empty;

        if (string.Equals(sub, "migrate", StringComparison.OrdinalIgnoreCase))
        {
            var (_, _, sync, toast) = await IdolBoardService.MigrateLegacyToBoardAsync(player).ConfigureAwait(false);
            if (_bridge.IsPluginReady(player))
            {
                await _bridge.SendBoardSyncAsync(player, sync).ConfigureAwait(false);
                await _bridge.SendToastAsync(player, toast).ConfigureAwait(false);
            }
            await Client.For(player).SendChat((IdolsLang.Zh ? "[神像] " : "[Idols] ") + sync.StatusMessage).ConfigureAwait(false);
            return;
        }

        bool toLegacy = string.Equals(sub, "unmigrate", StringComparison.OrdinalIgnoreCase);
        if (toLegacy || string.Equals(sub, "clear", StringComparison.OrdinalIgnoreCase))
        {
            var sync = await IdolBoardService.ClearBoardAsync(player, toLegacy).ConfigureAwait(false);
            if (_bridge.IsPluginReady(player))
            {
                await _bridge.SendBoardSyncAsync(player, sync).ConfigureAwait(false);
            }
            await Client.For(player).SendChat((IdolsLang.Zh ? "[神像] " : "[Idols] ") + sync.StatusMessage).ConfigureAwait(false);
            return;
        }

        if (string.IsNullOrEmpty(sub) && _bridge.IsPluginReady(player))
        {
            var sync = IdolBoardService.BuildSync(player, string.Empty, succeeded: true, openPanel: true);
            await _bridge.SendBoardSyncAsync(player, sync).ConfigureAwait(false);
            return;
        }

        await SendStatusChatAsync(player, explainClient: string.IsNullOrEmpty(sub)).ConfigureAwait(false);
    }

    async Task SendStatusChatAsync(Player player, bool explainClient)
    {
        var items = ItemsOf(player);
        var catalog = ItemsFor(player);
        int boardCount = items.Items(IdolRules.BoardRow).Count(i => IdolRules.IsIdol(catalog.ByHash(i.Item.TypeHash)));
        int legacyCount = items.Items(IdolRules.Row).Count(i => IdolRules.IsIdol(catalog.ByHash(i.Item.TypeHash)));
        int boardCells = items.Items(IdolRules.BoardRow)
            .Select(i => catalog.ByHash(i.Item.TypeHash))
            .Where(IdolRules.IsIdol)
            .Sum(t => t!.Width * t.Height);

        var active = IdolRules.Placed(items, catalog);
        var stats = active.Count > 0 ? ItemModStats.Sum(active, catalog.Mods) : new Dictionary<uint, int>();
        string[] topLines = IdolRules.FormatStatLines(stats, maxLines: 5);

        var status = _bridge.StatusOf(player);
        string clientText = status is { HasIdolsPlugin: true }
            ? IdolsLang.T("LECE 32-cell board connected (Alt+I or /idols)", "LECE 32 格板已连接（Alt+I 或 /idols）")
            : IdolsLang.T("vanilla 4x5 Atlas side panel (install LECE + idols client half for 32-cell board)", "原版 4x5 异界图鉴侧栏（安装 LECE 与 idols 客户端组件即可使用 32 格板）");

        string summary = IdolsLang.Zh
            ? string.Create(CultureInfo.InvariantCulture, $"[神像] 32 格板：{boardCount} 个神像（{boardCells}/{IdolBoardGeometry.ActiveCellCount} 格） | 4x5 侧栏：{legacyCount} 个神像 | 生效：{active.Count} 个已鉴定神像，{stats.Count} 条地图属性 | {clientText}。")
            : string.Create(CultureInfo.InvariantCulture, $"[Idols] 32-cell board: {boardCount} Idol(s) ({boardCells}/{IdolBoardGeometry.ActiveCellCount} cells) | 4x5 side panel: {legacyCount} Idol(s) | Active: {active.Count} identified Idol(s), {stats.Count} map stat(s) | {clientText}.");
        await Client.For(player).SendChat(summary).ConfigureAwait(false);

        if (topLines.Length > 0)
        {
            string preview = string.Join("; ", topLines);
            if (stats.Count > topLines.Length) preview += IdolsLang.T($" (+{stats.Count - topLines.Length} more)", $"（另有 {stats.Count - topLines.Length} 条）");
            await Client.For(player).SendChat((IdolsLang.Zh ? $"[神像] 生效词缀：{preview}" : $"[Idols] Active mods: {preview}")).ConfigureAwait(false);
        }

        if (explainClient && !_bridge.IsPluginReady(player))
        {
            string hint = boardCount > 0
                ? IdolsLang.T("[Idols] Tip: place Idols in the Atlas screen's left side panel (4x5), use /idols unmigrate to move 32-cell board Idols back to 4x5, or enable LECE for the 32-cell Idol Board.", "[神像] 提示：把神像放在异界图鉴界面左侧栏（4x5），用 /idols unmigrate 把 32 格板上的神像移回 4x5，或启用 LECE 使用 32 格神像板。")
                : IdolsLang.T("[Idols] Tip: place Idols in the Atlas screen's left side panel (4x5), or enable the optional LECE client half for the full 32-cell Idol Board.", "[神像] 提示：把神像放在异界图鉴界面左侧栏（4x5），或启用可选的 LECE 客户端组件以使用完整的 32 格神像板。");
            await Client.For(player).SendChat(hint).ConfigureAwait(false);
        }
    }

    sealed class CleanupAction(Action onDispose) : IDisposable
    {
        Action? _onDispose = onDispose;
        public void Dispose() => Interlocked.Exchange(ref _onDispose, null)?.Invoke();
    }
}
