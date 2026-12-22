namespace GameServer.Modules.Crucible;

/// <summary>English-first text helper for Crucible replies and commands; Simplified Chinese is opt-in.</summary>
internal static class CrucibleLang
{
    internal static bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}
