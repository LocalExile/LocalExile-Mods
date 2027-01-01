using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Crucible.Client;

/// <summary>
/// LECE client half of the crucible mod: the native Crucible Forge popup. LECE's Crucible Forge service reports what
/// the player picks in the popup and shows the server's answers in it; this half carries both over the mod's channel,
/// and tells the server whether the mouse button is still down while the player channels. It sends nothing until the
/// server half says it is there.
/// </summary>
public sealed class CrucibleClientMod : IClientMod
{
    public sealed record CruciblePopupState(bool Enabled);
    public sealed record CruciblePopupItemSync(uint InventoryId, uint ItemId);
    public sealed record CruciblePopupXpPreview(int Experience);
    public sealed record CruciblePopupCompleted(uint InventoryId, uint ItemId);
    public sealed record CruciblePopupSelectItem(uint InventoryId, uint ItemId);
    public sealed record CruciblePopupSelectNode(int Column, int Row);

    public sealed record CruciblePopupChannel(ushort Sequence);
    public sealed record CruciblePopupButton(ushort Sequence, bool Held);

    private IClientContext _context = null!;
    private volatile bool _serverEnabled, _unloading;
    private bool _leftDown;
    private ushort? _channelSequence;

    private bool CanSend => _serverEnabled && !_unloading;

    /// <inheritdoc/>
    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        ICrucibleForgeService forge = context.Game.CrucibleForge;
        if (!forge.IsAvailable)
        {
            // The server must not count on the popup, so the host must not report this half as loaded.
            throw new NotSupportedException("LECE has no Crucible Forge popup support for this client build.");
        }

        _context = context; // the host ends every subscription below when the mod unloads
        forge.Subscribe(OnItemPicked, OnNodePicked);
        On<CruciblePopupState>(OnPopupState);
        On<CruciblePopupItemSync>(sync =>
        {
            _serverEnabled = true; // the server repeats its state only per area, which a reload of this half misses
            forge.ShowItem(sync.InventoryId, sync.ItemId);
        });
        On<CruciblePopupXpPreview>(preview => forge.ShowExperience(preview.Experience));
        On<CruciblePopupCompleted>(item => forge.ShowCompleted(item.InventoryId, item.ItemId));
        On<CruciblePopupChannel>(OnChannel);
        context.Game.Input.OnMouse(OnMouse, allowWhenTextInputFocused: true);
        context.Game.Lifecycle.AreaLeft += _ => ForgetChannel();
        context.Game.Lifecycle.Disconnected += _ =>
        {
            _serverEnabled = false;
            ForgetChannel();
        };

        // LECE still runs a handler it queued for the game thread before the mod unloaded.
        void On<T>(Action<T> handler) =>
            context.Net.OnGameThread<T>(message =>
            {
                if (!_unloading) handler(message);
            });
    }

    /// <inheritdoc/>
    public void Unload() => _unloading = true;

    private void OnItemPicked(uint inventoryId, uint itemId)
    {
        if (CanSend) _context.Net.Send(new CruciblePopupSelectItem(inventoryId, itemId));
    }

    private void OnNodePicked(int column, int row)
    {
        if (CanSend) _context.Net.Send(new CruciblePopupSelectNode(column, row));
    }

    private void OnPopupState(CruciblePopupState state)
    {
        _serverEnabled = state.Enabled;
        if (!state.Enabled) ForgetChannel();
    }

    // Predictive skill repeats can pause for over a second with the button still down.
    // Reply once at channel start (including a tap already released), then only on mouse-up.
    private void OnChannel(CruciblePopupChannel channel)
    {
        if (!CanSend) return;
        _channelSequence = _leftDown ? channel.Sequence : null;
        _context.Net.Send(new CruciblePopupButton(channel.Sequence, _leftDown));
    }

    private void OnMouse(MouseEventArgs e)
    {
        if (e.Button != MouseButton.Left) return;
        if (e.Kind == InputEventKind.Down) _leftDown = true;
        if (e.Kind != InputEventKind.Up) return;
        _leftDown = false;
        if (_channelSequence is not ushort sequence) return;
        _channelSequence = null;
        if (CanSend) _context.Net.Send(new CruciblePopupButton(sequence, false));
    }

    private void ForgetChannel()
    {
        _channelSequence = null;
        _leftDown = false;
    }
}
