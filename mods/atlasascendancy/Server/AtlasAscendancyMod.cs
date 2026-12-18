using System.Runtime.CompilerServices;
using GameServer.Modding;

namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>Server settings (<c>settings.json</c>).</summary>
public sealed record AscSettings(bool FreeRespec = false);

/// <summary>
/// Atlas Ascendancy (README.md, PLAN.md): a second, Atlas-wide ascendancy with its own points, earned by completing the
/// Atlas and socketing four voidstones, chosen and allocated per Atlas tree. This is the server half: the points, the
/// choice, allocations, refunds and changes, through <c>/atlasasc</c> until the client shows the panel.
/// </summary>
public sealed class AtlasAscendancyMod : IMod, IDisposable
{
    sealed class RefreshFlag { public int Pending; }

    readonly ConditionalWeakTable<Player, RefreshFlag> _pending = new();
    readonly List<IDisposable> _subscriptions = [];
    IModContext _mod = null!;
    AscService _service = null!;
    volatile bool _disposed;

    public void Load(IModContext mod)
    {
        _mod = mod;
        var settings = mod.Settings<AscSettings>();
        var defs = AscDefinitions.Load(Path.Combine(mod.Folder, "definitions.json"));
        _service = new AscService(mod, defs, settings);
        var effects = AscEffects.Create(mod, defs);
        string owner = mod.Manifest.Id;

        mod.Log($"{defs.Ascendancies.Count} ascendancies ({string.Join(", ", defs.Ascendancies.Select(a => a.Key))}), " +
            $"definitions {defs.Hash[..12]}, free respec {settings.FreeRespec}, Orb of Unmaking {AscService.OrbOfUnmaking}");

        // Players already online: their points are checked on their next frame (flagged before the tick binds).
        foreach (var player in global::Program.InGame.Keys.ToList())
            Interlocked.Exchange(ref _pending.GetOrCreateValue(player).Pending, 1);

        _subscriptions.Add(GameEvents.ClientReady.Add(owner, player => Refresh(player, "entering an area")));
        _subscriptions.Add(GameEvents.MapCompleted.Add(owner, player => Refresh(player, "map completed")));
        _subscriptions.Add(GameEvents.MapDeviceOpened.Add(owner, player => Refresh(player, "map device")));
        // Bound per area entry: work only for a player still flagged; everyone else gets no per-frame call.
        _subscriptions.Add(GameEvents.AreaTick.Add(owner, entering =>
            _pending.TryGetValue(entering, out var flag) && Volatile.Read(ref flag.Pending) != 0
                ? (ticking, _) => ConsumePending(ticking) ? Refresh(ticking, "mod load") : Task.CompletedTask
                : null));
        _subscriptions.Add(GameEvents.Command(owner, AscCommands.Name, AscCommands.Usage, (player, args) =>
            Active ? AscCommands.RunAsync(_service, player, args) : Task.CompletedTask));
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

    bool ConsumePending(Player player) =>
        Active && _pending.TryGetValue(player, out var flag) && Interlocked.Exchange(ref flag.Pending, 0) != 0;

    async Task Refresh(Player player, string reason)
    {
        if (!Active || !AscService.CanSend(player)) return;
        try
        {
            await _service.RefreshAsync(player, reason);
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
        _pending.Clear();
    }
}
