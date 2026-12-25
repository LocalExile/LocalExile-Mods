namespace GameServer.Modules.Crucible;

/// <summary>English-first text helper for Crucible replies and commands; Simplified Chinese is opt-in.</summary>
internal static class CrucibleLang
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

    internal static string T(string en, string zh) => Zh ? zh : en;
}
