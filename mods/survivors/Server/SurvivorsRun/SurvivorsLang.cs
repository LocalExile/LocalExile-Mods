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
            string lang = (language ?? "en").Trim();
            Zh = lang.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase)
                || lang.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase)
                || lang.Equals("zh-CN", StringComparison.OrdinalIgnoreCase)
                || lang.Equals("zh-SG", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e)
        {
            Zh = false;
            module.Log($"language setting could not be read: {e.Message}");
        }
    }
}

sealed record SurvivorsChoices(string Language = "en");
