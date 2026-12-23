using GameServer.Modding;

namespace LocalExile.Mods.GmCommands;

/// <summary>The development and testing chat commands: teleport, items, monsters, character progress, test hits, protocol
/// probes and the campaign driver's /state (README.md). It hands its commands to every connection's chat commands, in every
/// league, as long as it is loaded.</summary>
public sealed class GmCommandsMod : IMod, IDisposable
{
    sealed record Choices(string Language = "en");

    readonly GodMode _god = new();
    readonly List<IDisposable> _events = [];

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var e in _events) e.Dispose();
        _god.Dispose();
        GmLang.Zh = false;
    }

    /// <inheritdoc/>
    public void Load(IModContext mod)
    {
        var choices = mod.Settings<Choices>();
        GmLang.Zh = IsSimplifiedChinese(choices.Language);
        _events.Add(GameEvents.CommandsBuilding.Add(mod.Manifest.Id, (commands, player) => global::GmCommands.Register(commands, player, _god)));
        // The campaign driver's /state, /kill and /quest_preset (Rules.Campaign.cs).
        _events.Add(GameEvents.CommandsBuilding.Add(mod.Manifest.Id, AddCampaignCommands));
    }

    static bool IsSimplifiedChinese(string? language) =>
        (language ?? string.Empty).Trim() is var l
        && (l.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase)
            || l.Equals("zh-CN", StringComparison.OrdinalIgnoreCase)
            || l.Equals("zh-SG", StringComparison.OrdinalIgnoreCase)
            || l.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase));
}
