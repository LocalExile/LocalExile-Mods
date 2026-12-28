namespace LocalExile.Mods.Mercenaries326;

// Server-side language switch driven by the `language` setting (strict "zh-Hans" only). Readers must snapshot
// Zh once per operation (handlers copy it into a local) and pick a branch with a ternary, so a hot reload
// flipping the global cannot mix languages within one reply and the unused language is never formatted.
internal static class MercenaryLang
{
    sealed record State(object Owner, bool SimplifiedChinese);
    static State? state;
    internal static bool Zh => Volatile.Read(ref state)?.SimplifiedChinese == true;
    internal static void Own(object token, bool simplifiedChinese) =>
        Volatile.Write(ref state, new State(token, simplifiedChinese));
    internal static void Release(object token)
    {
        while (true)
        {
            var current = Volatile.Read(ref state);
            if (current is null || !ReferenceEquals(current.Owner, token)) return;
            if (ReferenceEquals(Interlocked.CompareExchange(ref state, null, current), current)) return;
        }
    }
}
