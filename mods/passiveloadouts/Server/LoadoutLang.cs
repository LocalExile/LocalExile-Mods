namespace LocalExile.Mods.PassiveLoadouts;

internal static class LoadoutLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}
