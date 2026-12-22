using System.Globalization;
using System.Runtime.CompilerServices;
using GameServer.Modding;

namespace LocalExile.Mods.LootTools;

public sealed class LootToolsMod : IMod, IDisposable
{
    static readonly string Usage = LootToolsLang.T("/loottools magnet|pickup|merge [radius], automerge [on|off], status, help", "/loottools magnet|pickup|merge [半径], automerge [on|off], status, help（拾取工具：磁吸/拾取/合并/自动合并/状态/帮助）");

    // Timers and filter passes belong to one connection. Preferences belong to the character.
    sealed class AreaSession
    {
        public bool SnapshotSent;
        public double NextMerge;
        public LootToolsFilterPass? Pending;
        public double Expires;
    }

    readonly NativeBridgeProtocol _bridge = new();
    readonly ConditionalWeakTable<Player, AreaSession> _sessions = new();
    readonly List<IDisposable> _subscriptions = [];
    LootToolsService _service = null!;
    long _nextPass;

    public void Load(IModContext mod)
    {
        var settings = mod.Settings<LootToolsSettings>();
        LootToolsLang.Zh = (settings.Language ?? "en").StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        _service = new(settings);
        string id = mod.Manifest.Id;
        _subscriptions.Add(Client.OnRuleset(id, Client.DefaultRulesetId,
            (client, bytes) => _bridge.Receive(client, bytes, HandleRequest)));
        _subscriptions.Add(GameEvents.AreaGenerated.Add(id, PushState));
        _subscriptions.Add(GameEvents.PlayerLeaving.Add(id, (player, _) =>
        {
            _sessions.Remove(player);
            _bridge.Remove(player);
            return Task.CompletedTask;
        }));
        _subscriptions.Add(GameEvents.CharacterAtRest.Add(id, player =>
        {
            _service.ForgetCharacter(player);
            return Task.CompletedTask;
        }));
        _subscriptions.Add(GameEvents.AreaTick.Add(id, GameEvents.Always(OnAreaTick)));
        _subscriptions.Add(GameEvents.Command(id, "loottools", Usage, HandleCommand));
        mod.Log($"Loaded Loot Tools with a batch limit of {_service.Settings.MaxBatchSize} items.");
    }

    public void Dispose()
    {
        foreach (var sub in _subscriptions) sub.Dispose();
        _subscriptions.Clear();
        _bridge.Clear();
        _sessions.Clear();
        _service?.Clear();
    }

    async Task PushState(Player player)
    {
        if (player.Closed || player.LeavingArea || !player.Connection.PlayerSent || !_bridge.IsPluginReady(player)) return;
        var session = _sessions.GetOrCreateValue(player);
        await _bridge.Send(player, _service.Snapshot(player), LootJson.Default.LootToolsState);
        session.SnapshotSent = true;
    }

    async Task OnAreaTick(Player player, double _)
    {
        if (player.Closed || player.LeavingArea || !player.Connection.PlayerSent) return;
        var session = _sessions.GetOrCreateValue(player);
        // Also recovers clients already in the area when the mod or settings reload.
        if (!session.SnapshotSent) await PushState(player);

        var prefs = _service.Preferences(player);
        if (!prefs.AutoMergeEnabled || !LootToolsService.Eligible(player)) return;
        double now = Game.AreaTime(player);
        if (now < session.NextMerge) return;
        session.NextMerge = now + _service.Settings.AutoMergeIntervalSeconds;

        if (prefs.ScopeMergeToFilter)
        {
            if (_bridge.IsPluginReady(player) && (session.Pending is null || session.Expires < now)
                && LootToolsService.HasPartialStacks(player, prefs.MergeRadius))
                await RequestFilterPass(player, prefs.MergeRadius, automatic: true);
            return;
        }
        var result = await _service.Merge(player, null, prefs.MergeRadius);
        if (result.Severity == "Success" && _bridge.IsPluginReady(player)) await Notify(player, result);
    }

    Task RequestFilterPass(Player player, int radius, bool automatic)
    {
        var session = _sessions.GetOrCreateValue(player);
        var pass = new LootToolsFilterPass(Interlocked.Increment(ref _nextPass),
            Math.Clamp(radius, LootToolsProtocol.MinRadiusCells, _service.Settings.MaxMergeRadius), automatic);
        session.Pending = pass;
        session.Expires = Game.AreaTime(player) + 3;
        return _bridge.Send(player, pass, LootJson.Default.LootToolsFilterPass);
    }

    Task Notify(Player player, LootToolsToastNotification result) =>
        _bridge.Send(player, result, LootJson.Default.LootToolsToastNotification);

    Task Apply(Player player, LootToolsPreferences prefs)
    {
        _sessions.GetOrCreateValue(player).Pending = null;
        _service.Apply(player, prefs);
        return PushState(player);
    }

    async Task HandleRequest(Player player, object request)
    {
        switch (request)
        {
            case LootToolsStateRequest:
                await PushState(player);
                break;
            case LootToolsPreferences prefs:
                await Apply(player, prefs);
                break;
            case LootMagnetRequest magnet:
                await Notify(player, await _service.Magnet(player, magnet.EntityIds, magnet.RadiusCells));
                break;
            case AoePickupRequest pickup:
                await Notify(player, await _service.Pickup(player, pickup.EntityIds, pickup.RadiusCells));
                break;
            case LootMergeRequest merge:
                bool automatic = false;
                int radius = merge.RadiusCells;
                if (merge.PassId != 0)
                {
                    var session = _sessions.GetOrCreateValue(player);
                    if (session.Pending is not { } pass || pass.PassId != merge.PassId) return;
                    session.Pending = null;
                    automatic = pass.Automatic;
                    if (session.Expires < Game.AreaTime(player) || (automatic && !_service.Preferences(player).AutoMergeEnabled))
                        return;
                    radius = pass.RadiusCells;
                }
                var outcome = await _service.Merge(player, merge.AllNearby ? null : merge.EntityIds, radius);
                if (!automatic || outcome.Severity == "Success") await Notify(player, outcome);
                break;
        }
    }

    async Task HandleCommand(Player player, string[] args)
    {
        var prefs = _service.Preferences(player);
        var settings = _service.Settings;
        Task Reply(string text) => Client.For(player).SendChat(LootToolsLang.T($"[Loot Tools] {text}", $"[拾取工具] {text}"));
        int Radius(int fallback) => args.Length > 1 && int.TryParse(args[1], NumberStyles.Integer,
            CultureInfo.InvariantCulture, out int radius) ? radius : fallback;

        switch (args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "status")
        {
            case "magnet":
                await Reply((await _service.Magnet(player, null, Radius(prefs.MagnetRadius))).Message);
                break;
            case "pickup":
                await Reply((await _service.Pickup(player, null, Radius(prefs.PickupRadius))).Message);
                break;
            case "merge":
                int radius = Radius(prefs.MergeRadius);
                if (prefs.ScopeMergeToFilter && _bridge.IsPluginReady(player) && LootToolsService.Eligible(player))
                    await RequestFilterPass(player, radius, automatic: false);
                else
                    await Reply((await _service.Merge(player, null, radius)).Message);
                break;
            case "automerge":
                bool? enabled = args.Length < 2 ? !prefs.AutoMergeEnabled : args[1].Trim().ToLowerInvariant() switch
                {
                    "on" or "true" or "1" or "enable" => true,
                    "off" or "false" or "0" or "disable" => false,
                    _ => null,
                };
                if (enabled is null)
                {
                    await Reply(LootToolsLang.T("Usage: /loottools automerge [on|off]", "用法：/loottools automerge [on|off]"));
                    break;
                }
                await Apply(player, prefs with { AutoMergeEnabled = enabled.Value });
                await Reply(enabled.Value && prefs.ScopeMergeToFilter && !_bridge.IsPluginReady(player)
                    ? LootToolsLang.T("Auto-merge is waiting for the LECE Loot Tools filter.", "自动合并正在等待 LECE 的拾取工具过滤器。")
                    : LootToolsLang.T($"Auto-merge {(enabled.Value ? "enabled" : "disabled")} ({prefs.MergeRadius} cells).", $"自动合并已{(enabled.Value ? "启用" : "停用")}（{prefs.MergeRadius} 格）。"));
                break;
            case "status":
                await Reply(LootToolsLang.T($"Magnet {prefs.MagnetRadius}, pickup {prefs.PickupRadius}, merge {prefs.MergeRadius} cells. ", $"磁吸 {prefs.MagnetRadius}，拾取 {prefs.PickupRadius}，合并 {prefs.MergeRadius} 格。") +
                    LootToolsLang.T($"Batch {settings.MaxBatchSize}, auto-merge {(prefs.AutoMergeEnabled ? "on" : "off")} ", $"批量 {settings.MaxBatchSize}，自动合并 {(prefs.AutoMergeEnabled ? "开" : "关")} ") +
                    LootToolsLang.T($"({settings.AutoMergeIntervalSeconds:0.##}s), filter only {(prefs.ScopeMergeToFilter ? "on" : "off")}. ", $"（每 {settings.AutoMergeIntervalSeconds:0.##} 秒），仅合并过滤结果 {(prefs.ScopeMergeToFilter ? "开" : "关")}。") +
                    (_bridge.IsPluginReady(player) ? LootToolsLang.T("LECE connected.", "LECE 已连接。") : LootToolsLang.T("Chat only.", "仅聊天模式。")));
                break;
            default:
                await Reply(Usage);
                break;
        }
    }
}
