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
            .Add("quest_all", QuestAll.Usage, Saving(player, "quest_all", QuestAll.Run))
            .Add("item_all", ItemAll.Usage, Saving(player, "item_all", ItemAll.Run))
            .Add("imbue", Imbue.Usage, Saving(player, "imbue", Imbue.Run))
            .Add("kingsmarch_all", Kingsmarch.Usage, Saving(player, "kingsmarch_all", Kingsmarch.Run))
            .Add("portal", Portal.Usage, args => Portal.Run(player, args))
            .Add("discard", Discard.Usage, Saving(player, "discard", Discard.Run))
            .Add("item_fill", ItemFill.Usage, Saving(player, "item_fill", ItemFill.Run))
            .Add("stash_remove", StashRemove.Usage, Saving(player, "stash_remove", StashRemove.Run))));
        // /item_fill's temporary tabs go once emptied: checked after every read of client messages and on entering an area.
        _events.Add(GameEvents.MessagesHandled.Add(mod.Manifest.Id, (player, _) => ItemFill.Sweep(player)));
        _events.Add(GameEvents.PlayerEntered.Add(mod.Manifest.Id, ItemFill.Sweep));
    }

    // A command that saves: a save that fails (the database locked or the disk full) is answered and logged here rather
    // than left to the command dispatcher. What the command changed before it stays as it was in memory.
    static Func<string[], Task> Saving(Player player, string name, Func<Player, string[], Task> run) => async args =>
    {
        try { await run(player, args); }
        catch (IOException e)
        {
            Console.WriteLine($"[gm-commands-plus] /{name}: save failed for {CharacterName(player)}: {e.Message}");
            await player.Commands!.Reply($"/{name}: could not save (see the Gateway log).");
        }
    };
}
