namespace GameServer.Modules.Idols;

internal static class IdolsLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}
