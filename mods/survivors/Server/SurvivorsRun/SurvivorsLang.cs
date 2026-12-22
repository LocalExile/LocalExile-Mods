using GameServer.Modding;

namespace GameServer.Modules.Survivors;

internal static class SurvivorsLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;

    internal static void Load(IModuleContext module)
    {
        try { Zh = (string.Equals(module.Settings<SurvivorsChoices>().Language ?? "en", "zh-Hans", StringComparison.OrdinalIgnoreCase) || string.Equals(module.Settings<SurvivorsChoices>().Language ?? "en", "zh-CN", StringComparison.OrdinalIgnoreCase)); }
        catch { Zh = false; }
    }
}

sealed record SurvivorsChoices(string Language = "en");
