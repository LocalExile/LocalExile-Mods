using GameServer.Modding;

namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>
/// Placeholder entry point. The mod is a design plan for now (PLAN.md): it loads, says so, and changes nothing until the
/// LocalExile and LECE hooks it needs exist.
/// </summary>
public sealed class AtlasAscendancyMod : IMod
{
    public void Load(IModContext mod) => mod.Log("design plan only (PLAN.md); no gameplay yet");
}
