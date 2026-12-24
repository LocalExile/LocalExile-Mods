using GameServer.Modding;

namespace GameServer.Modules.Survivors;

internal static class SurvivorsLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;

    internal static void Load(IModuleContext module)
    {
        try
        {
            string? language = module.Settings<SurvivorsChoices>().Language;
            // settings.json offers exactly "en" and "zh-Hans"; ModSettings rejects every other value before Load runs.
            Zh = string.Equals(language, "zh-Hans", StringComparison.Ordinal);
        }
        catch (Exception e)
        {
            Zh = false;
            module.Log($"language setting could not be read: {e.Message}");
        }
    }
}

sealed record SurvivorsChoices(string Language = "en");
