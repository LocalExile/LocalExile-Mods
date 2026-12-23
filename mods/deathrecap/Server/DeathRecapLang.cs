namespace LocalExile.Mods.DeathRecap;

internal static class DeathRecapLang
{
    internal static volatile bool Zh;
    [ThreadStatic] static bool _canonical;
    internal static string T(string en, string zh) => _canonical || !Zh ? en : zh;

    internal sealed class CanonicalScope : IDisposable
    {
        readonly bool _previous;
        internal CanonicalScope() { _previous = _canonical; _canonical = true; }
        public void Dispose() => _canonical = _previous;
    }

    internal static CanonicalScope AsCanonical() => new();

    /// <summary>Localized display text.</summary>
    internal static string TypeName(int index) =>
        !_canonical && Zh && (uint)index < (uint)DeathRecapProtocol.ChineseTypes.Length
            ? DeathRecapProtocol.ChineseTypes[index]
            : DeathRecapProtocol.Types[index];
}
