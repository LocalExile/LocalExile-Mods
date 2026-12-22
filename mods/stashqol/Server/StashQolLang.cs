namespace LocalExile.Mods.StashQol;

internal static class StashQolLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}
