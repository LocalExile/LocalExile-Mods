namespace LocalExile.Mods.LootTools;

internal static class LootToolsLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}
