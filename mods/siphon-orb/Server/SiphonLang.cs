namespace LocalExile.Mods.SiphonOrb;

internal static class SiphonLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}
