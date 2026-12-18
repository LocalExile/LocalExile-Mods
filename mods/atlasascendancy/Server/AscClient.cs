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
        // One request at a time per player; a click while the last one runs is dropped (the client shows the answer).
        var gate = _gates.GetValue(player, _ => new SemaphoreSlim(1, 1));
        if (!gate.Wait(0)) return true;
        try
        {
            await HandleAsync(player, request);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            mod.Log($"{AscService.Who(player)}: client request {request.Type} failed: {ex.Message}");
            await TrySend(player, () => _bridge.SendState(player, service.Definitions, AtlasAscProtocol.StatusOk, null,
                AscCode.Internal, "Something went wrong. Try again."));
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

    async Task TrySend(Player player, Func<Task> send)
    {
        try { await send(); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { mod.Log($"{AscService.Who(player)}: client send failed: {ex.Message}"); }
    }
}
