using GameServer.Modding;

namespace LocalExile.Mods.GmCommandsPlus;

/// <summary>Extra development chat commands beside GM Commands (README.md): /quest_all, /item_all, /imbue, /kingsmarch_all, /portal, /discard, /item_fill and /stash_remove. It hands them to every
/// connection's chat commands, in every league, as long as it is loaded.</summary>
public sealed class GmCommandsPlusMod : IMod, IDisposable
{
    readonly List<IDisposable> _events = [];

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var e in _events) e.Dispose();
    }

    /// <inheritdoc/>
    public void Load(IModContext mod)
    {
        _events.Add(GameEvents.CommandsBuilding.Add(mod.Manifest.Id, (commands, player) => commands
            .Add("quest_all", QuestAll.Usage, args => QuestAll.Run(player, args))
            .Add("item_all", ItemAll.Usage, args => ItemAll.Run(player, args))
            .Add("imbue", Imbue.Usage, args => Imbue.Run(player, args))
            .Add("kingsmarch_all", Kingsmarch.Usage, args => Kingsmarch.Run(player, args))
            .Add("portal", Portal.Usage, args => Portal.Run(player, args))
            .Add("discard", Discard.Usage, args => Discard.Run(player, args))
            .Add("item_fill", ItemFill.Usage, args => ItemFill.Run(player, args))
            .Add("stash_remove", StashRemove.Usage, args => StashRemove.Run(player, args))));
        // /item_fill's temporary tabs go once emptied: checked after every read of client messages and on entering an area.
        _events.Add(GameEvents.MessagesHandled.Add(mod.Manifest.Id, (player, _) => ItemFill.Sweep(player)));
        _events.Add(GameEvents.PlayerEntered.Add(mod.Manifest.Id, ItemFill.Sweep));
    }
}
