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
        _events.Clear();
        _god.Dispose();
        GmLang.Release(this);
    }

    /// <inheritdoc/>
    public void Load(IModContext mod)
    {
        var choices = mod.Settings<Choices>() ?? new Choices();
        GmLang.Own(this, IsSimplifiedChinese(choices.Language));
        _events.Add(GameEvents.CommandsBuilding.Add(mod.Manifest.Id, (commands, player) => global::GmCommands.Register(commands, player, _god)));
        // The campaign driver's /state, /kill and /quest_preset (Rules.Campaign.cs).
        _events.Add(GameEvents.CommandsBuilding.Add(mod.Manifest.Id, AddCampaignCommands));
    }

    // settings.json is a strict choice of ["en", "zh-Hans"]; ModSettings.Allowed() rejects other tags before Load().
    static bool IsSimplifiedChinese(string? language) =>
        string.Equals(language, "zh-Hans", StringComparison.Ordinal);
}
