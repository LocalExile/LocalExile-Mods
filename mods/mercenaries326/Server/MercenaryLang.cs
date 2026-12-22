namespace LocalExile.Mods.Mercenaries326;

internal static class MercenaryLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}

internal static class Mercenaries326ClientLang
{
    internal static string T(string en, string zh) => MercenaryLang.T(en, zh);
}
