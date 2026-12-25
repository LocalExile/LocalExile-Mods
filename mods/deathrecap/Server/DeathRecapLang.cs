namespace LocalExile.Mods.DeathRecap;

/// <summary>The <c>deathrecap</c> chat language switch. Chat replies are the only server-side text this mod owns: the
/// wire payload is always canonical English and each receiver localizes it.</summary>
internal static class DeathRecapLang
{
    sealed record State(object Owner, bool SimplifiedChinese);
    static State? state;

    /// <summary>Reply in Simplified Chinese while the mod instance that owns the setting is loaded.</summary>
    internal static bool Zh => Volatile.Read(ref state)?.SimplifiedChinese == true;

    /// <summary>Sets the reply language and records which mod instance owns it, so an overlapping reload's
    /// <see cref="Release"/> cannot clear the newer instance's choice.</summary>
    internal static void Own(object token, bool simplifiedChinese) =>
        Volatile.Write(ref state, new State(token, simplifiedChinese));

    /// <summary>Clears the reply language only when <paramref name="token"/> is still the owner.</summary>
    internal static void Release(object token)
    {
        while (true)
        {
            var current = Volatile.Read(ref state);
            if (current is null || !ReferenceEquals(current.Owner, token)) return;
            if (ReferenceEquals(Interlocked.CompareExchange(ref state, null, current), current)) return;
        }
    }

    /// <summary>Picks one language for a cold path (command registration). Hot paths snapshot <see cref="Zh"/> once
    /// and pick between the two variants themselves, so only the chosen one is ever formatted.</summary>
    internal static string T(string en, string zh) => Zh ? zh : en;
}
