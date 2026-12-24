namespace LocalExile.Mods.Overlay;

internal static class OverlayLang
{
    static int _ownerToken;
    static int _nextToken;
    static volatile bool _zh;

    internal static bool Zh => _zh;

    internal static int Claim(bool zh)
    {
        int token = Interlocked.Increment(ref _nextToken);
        Volatile.Write(ref _ownerToken, token);
        _zh = zh;
        return token;
    }

    internal static void Release(int token)
    {
        if (token != 0 && Interlocked.CompareExchange(ref _ownerToken, 0, token) == token)
            _zh = false;
    }

    internal static string T(string en, string zh) => _zh ? zh : en;
    internal static string T(bool zh, string en, string zhText) => zh ? zhText : en;
}
