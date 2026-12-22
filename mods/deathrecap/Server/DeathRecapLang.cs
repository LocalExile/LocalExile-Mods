namespace LocalExile.Mods.DeathRecap;

internal static class DeathRecapLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;

    /// Localized display text.</summary>
    internal static string TypeName(int index) =>
        Zh && (uint)index < (uint)DeathRecapProtocol.ChineseTypes.Length
            ? DeathRecapProtocol.ChineseTypes[index]
            : DeathRecapProtocol.Types[index];
}
