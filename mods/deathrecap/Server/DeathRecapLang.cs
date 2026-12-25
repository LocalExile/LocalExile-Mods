namespace LocalExile.Mods.DeathRecap;

/// <summary>The <c>deathrecap</c> chat language switch. Chat replies are the only server-side text this mod owns: the
/// wire payload is always canonical English and each receiver localizes it.</summary>
internal static class DeathRecapLang
{
    static volatile bool zh;
    static object? owner;

    /// <summary>Reply in Simplified Chinese while the mod instance that owns the setting is loaded.</summary>
    internal static bool Zh => zh;

    /// <summary>Sets the reply language and records which mod instance owns it, so an overlapping reload's
    /// <see cref="Release"/> cannot clear the newer instance's choice.</summary>
    internal static void Own(object token, bool simplifiedChinese)
    {
        owner = token;
        zh = simplifiedChinese;
    }

    /// <summary>Clears the reply language only when <paramref name="token"/> is still the owner.</summary>
    internal static void Release(object token)
    {
        if (!ReferenceEquals(owner, token)) return;
        zh = false;
        owner = null;
    }

    /// <summary>Picks one language for a cold path (command registration). Hot paths snapshot <see cref="Zh"/> once
    /// and pick between the two variants themselves, so only the chosen one is ever formatted.</summary>
    internal static string T(string en, string zh) => Zh ? zh : en;
}
