using System.Runtime.CompilerServices;
using GameServer.Modding;

namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>
/// Serves the LECE client half: answers its requests through the same <see cref="AscService"/> the chat command uses, and
/// pushes the state to a client that has spoken when something changes (points earned, a chat command, the active Atlas
/// tree). Without the client half nothing here sends anything.
/// </summary>
internal sealed class AscClient(IModContext mod, AscService service)
{
    readonly AscBridge _bridge = new();
    readonly ConditionalWeakTable<Player, SemaphoreSlim> _gates = new();

    public bool HasClient(Player player) => _bridge.HasClient(player);

    /// <summary>C→S 0x2CA. True when the packet was this mod's (handled or dropped), false to leave it to others.</summary>
    public async Task<bool> OnPacket(Player player, byte[] message)
    {
        if (await _bridge.Read(player, message) is not { } request) return false;
        // One message at a time per player. A change while the last one runs (or too soon after it) is not done; it is
        // answered "busy" so the client stops waiting. A request then is dropped: the running one answers it.
        var gate = _gates.GetValue(player, _ => new SemaphoreSlim(1, 1));
        if (request.TooSoon || !gate.Wait(0))
        {
            if (request.IsChange) await TrySend(player, () => SendNoState(player, AscCode.Busy, "Too fast: wait for the last change, then try again."));
            return true;
        }
        try
        {
            await HandleAsync(player, request);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            mod.Log($"{AscService.Who(player)}: client request {request.Type} failed: {ex.Message}");
            await TrySend(player, () => SendNoState(player, AscCode.Internal, "Something went wrong. Try again."));
        }
        finally
        {
            gate.Release();
        }
        return true;
    }

    async Task HandleAsync(Player player, AscClientMessage request)
    {
        var defs = service.Definitions;
        if (!AscService.HasAtlas(player))
        {
            await _bridge.SendState(player, defs, AtlasAscProtocol.StatusNoAtlas, null, null, null);
            return;
        }
        await service.RefreshAsync(player, "client request");
        if (!_bridge.ClientHas(player, defs.Hash)) await _bridge.SendDefinitions(player, defs);

        if (request.Type == nameof(AtlasAscRequest))
        {
            await SendView(player, service.View(player), null, null);
            return;
        }

        var (kind, pay) = request.Type switch
        {
            nameof(AtlasAscChoose) => (AscRequestKind.Choose, AscPay.None),
            nameof(AtlasAscAllocate) => (AscRequestKind.Allocate, AscPay.None),
            nameof(AtlasAscRefund) => (AscRequestKind.Refund, request.Pay == AtlasAscProtocol.PayGold ? AscPay.Gold : AscPay.RespecPoints),
            _ => (AscRequestKind.Switch, request.Pay == AtlasAscProtocol.PayGold ? AscPay.Gold : AscPay.Orbs),
        };
        var outcome = await service.HandleAsync(player, new AscRequest(kind, request.Id, Preset: -1, request.Confirm, pay));
        string message = outcome.Code switch
        {
            AscCode.Ok => AscText.Success(kind, outcome.Decision!, outcome.View),
            AscCode.Noop => AscText.Noop(outcome.Decision!, kind),
            _ => AscText.Refusal(defs, outcome.Code, outcome.Decision, outcome.View),
        };
        await SendView(player, outcome.View, outcome.Code, message);
    }

    /// <summary>Sends the current state to a client that has spoken on this connection; nothing otherwise.</summary>
    public async Task PushAsync(Player player, string reason)
    {
        if (!_bridge.HasClient(player) || !AscService.CanSend(player) || !AscService.HasAtlas(player)) return;
        try
        {
            if (!_bridge.ClientHas(player, service.Definitions.Hash)) await _bridge.SendDefinitions(player, service.Definitions);
            await SendView(player, service.View(player), null, null);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            mod.Log($"{AscService.Who(player)}: client push ({reason}) failed: {ex.Message}");
        }
    }

    Task SendView(Player player, AscView view, string? code, string? message)
    {
        string status = view.ReadStatus switch
        {
            AscReadStatus.NewerVersion => AtlasAscProtocol.StatusReadOnly,
            AscReadStatus.Corrupt => AtlasAscProtocol.StatusUnreadable,
            _ when view.World is { HardcoreBlocked: true } => AtlasAscProtocol.StatusHardcoreDead,
            _ => AtlasAscProtocol.StatusOk,
        };
        return _bridge.SendState(player, service.Definitions, status, view, code, message);
    }

    /// <summary>An answer without a state (<see cref="AtlasAscProtocol.CodeInternal"/>, <see cref="AtlasAscProtocol.CodeBusy"/>):
    /// the client keeps the state it has and shows the message.</summary>
    Task SendNoState(Player player, string code, string message) =>
        _bridge.SendState(player, service.Definitions, AtlasAscProtocol.StatusOk, null, code, message);

    async Task TrySend(Player player, Func<Task> send)
    {
        try { await send(); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { mod.Log($"{AscService.Who(player)}: client send failed: {ex.Message}"); }
    }
}
