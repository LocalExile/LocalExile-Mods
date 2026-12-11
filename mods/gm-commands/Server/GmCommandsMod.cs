using GameServer.Modding;

namespace LocalExile.Mods.GmCommands;

/// <summary>The development and testing chat commands: teleport, items, monsters, character progress, test hits, protocol
/// probes and the campaign driver's /state (README.md). It hands its commands to every connection's chat commands, in every
/// league, as long as it is loaded.</summary>
public sealed class GmCommandsMod : IMod, IDisposable
{
    readonly List<IDisposable> _events = [];

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var e in _events) e.Dispose();
        // Unloading restores the game: no god or immune character stays one, here or after its next load (RestoreGod).
        GodCharacters.Clear();
        ImmuneCharacters.Clear();
        foreach (var player in Program.InGame.Keys)
        {
            player.Immune = false;
            if (!player.God) continue;
            if (player.Closed || player.LeavingArea) { player.God = false; continue; }
            _ = player.Frames.Run(async () =>
            {
                try
                {
                    // As /god off: a burning Righteous Fire takes its radius when lit, so light it again without the boosts.
                    RighteousFireState? burning = player.RighteousFire;
                    await GmCommandsRules.SetGod(player, false);
                    await RelightRighteousFire(player, "gm-commands unload", burning);
                }
                catch (Exception e) { Console.WriteLine($"[gm-commands] god off on unload: {e.GetType().Name}: {e.Message}"); }
            });
        }
    }

    /// <inheritdoc/>
    public void Load(IModContext mod)
    {
        _events.Add(GameEvents.CommandsBuilding.Add(mod.Manifest.Id, global::GmCommands.Register));
        // The campaign driver's /state, /kill and /quest_preset (Rules.Campaign.cs).
        _events.Add(GameEvents.CommandsBuilding.Add(mod.Manifest.Id, AddCampaignCommands));
    }
}
