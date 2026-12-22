namespace LocalExile.Mods.SpectreManager;

internal static class SpectreLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}
