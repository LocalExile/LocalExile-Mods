namespace GameServer.Mods.Sentinel;

internal static class SentinelLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}
