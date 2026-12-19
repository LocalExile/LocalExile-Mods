using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>Server settings (<c>settings.json</c>).</summary>
public sealed record AscSettings(bool FreeRespec = false);

/// <summary>
/// Atlas Ascendancy (README.md, PLAN.md): a second, Atlas-wide ascendancy with its own points, earned by completing the
/// Atlas and socketing four voidstones, chosen and allocated per Atlas tree. The server half: the points, the choice,
/// allocations, refunds and changes, through <c>/atlasasc</c> and the client half's panel, and the effects on Maps.
/// </summary>
public sealed class AtlasAscendancyMod : IMod, IDisposable
{
    // Work for the player's own frame: recompute the points (mod load), or send the state to the client half.
    const int RefreshDue = 1, PushDue = 2;

    sealed class Due { public int Bits; }

    readonly ConditionalWeakTable<Player, Due> _due = new();
    readonly List<IDisposable> _subscriptions = [];
    IModContext _mod = null!;
    AscService _service = null!;
    AscClient _client = null!;
    volatile bool _disposed;

    public void Load(IModContext mod)
    {
        _mod = mod;
        var settings = mod.Settings<AscSettings>();
        var defs = AscDefinitions.Load(Path.Combine(mod.Folder, "definitions.json"));
        _service = new AscService(mod, defs, settings);
        _client = new AscClient(mod, _service);
        var effects = AscEffects.Create(mod, defs);
        string owner = mod.Manifest.Id;

        mod.Log($"{defs.Ascendancies.Count} ascendancies ({string.Join(", ", defs.Ascendancies.Select(a => a.Key))}), " +
            $"definitions {defs.Hash[..12]}, free respec {settings.FreeRespec}, Orb of Unmaking {AscService.OrbOfUnmaking}");

        // Players already online: their points are checked on their next frame.
        foreach (var player in global::Program.InGame.Keys.ToList())
            if (AscService.HasAtlas(player)) Mark(player, RefreshDue);

        _subscriptions.Add(GameEvents.ClientReady.Add(owner, player => Refresh(player, "entering an area")));
        _subscriptions.Add(GameEvents.MapCompleted.Add(owner, player => Refresh(player, "map completed")));
        _subscriptions.Add(GameEvents.MapDeviceOpened.Add(owner, player => Refresh(player, "map device")));
        // Raised inside the Atlas module's own work: only noted here, sent on the player's next frame.
        _subscriptions.Add(GameEvents.AtlasPresetChanged.Add(owner, (player, _) =>
        {
            if (Active && _client.HasClient(player)) Mark(player, PushDue);
        }));
        // Only in leagues with an Atlas: there every player gets a per-frame pass (one table lookup); the work runs only
        // for a marked player. Marks come from mod load and from Atlas tree changes, which can happen at any time.
        _subscriptions.Add(GameEvents.AreaTick.Add(owner, player =>
            AscService.HasAtlas(player) ? (ticking, _) => RunDue(ticking) : null));
        _subscriptions.Add(GameEvents.Command(owner, AscCommands.Name, AscCommands.Usage, async (player, args) =>
        {
            if (!Active) return;
            await AscCommands.RunAsync(_service, player, args);
            await _client.PushAsync(player, "chat command");
        }));
        // The client half's requests (LECE host ruleset on 0x2CA); other mods' packets are left alone.
        _subscriptions.Add(GameEvents.Packet(InstanceRulesets.ActionId).Add(owner, (player, message) =>
            Active ? _client.OnPacket(player, message) : Task.FromResult(false)));
        // The effects: fixed when a Map opens (the opener's nodes), added to that run's Atlas stats when it loads.
        _subscriptions.Add(GameEvents.MapOpening.Add(owner, request =>
        {
            if (!Active) return;
            try
            {
                effects.OnMapOpening(request);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // The Map still opens, without the Atlas Ascendancy's share.
                _mod.Log($"{Who(request.Player)}: map effects failed: {ex}");
            }
        }));
        _subscriptions.Add(GameHooks.MapAtlas.Add(owner, AscEffects.OnMapAtlas));
    }

    bool Active => !_disposed && _mod.Lifetime.IsActive;

    static string Who(Player player) => AscService.Who(player);

    void Mark(Player player, int bits) => Interlocked.Or(ref _due.GetOrCreateValue(player).Bits, bits);

    Task RunDue(Player player)
    {
        if (!_due.TryGetValue(player, out var due) || Volatile.Read(ref due.Bits) == 0 || !Active) return Task.CompletedTask;
        int bits = Interlocked.Exchange(ref due.Bits, 0);
        return (bits & RefreshDue) != 0 ? Refresh(player, "mod load")
            : (bits & PushDue) != 0 ? _client.PushAsync(player, "Atlas tree changed")
            : Task.CompletedTask;
    }

    /// <summary>Recomputes the points (announcing new ones), then updates an open client panel.</summary>
    async Task Refresh(Player player, string reason)
    {
        if (!Active || !AscService.CanSend(player)) return;
        try
        {
            await _service.RefreshAsync(player, reason);
            await _client.PushAsync(player, reason);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _mod.Log($"{Who(player)}: refresh ({reason}) failed: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var subscription in _subscriptions) subscription.Dispose();
        _subscriptions.Clear();
        _due.Clear();
    }
}
