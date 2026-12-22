namespace LocalExile.Mods.Overlay;

internal static class OverlayLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}
