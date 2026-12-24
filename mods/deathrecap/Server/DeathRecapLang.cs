namespace LocalExile.Mods.DeathRecap;

/// <summary>The <c>deathrecap</c> chat language switch. Chat replies are the only server-side text this mod owns: the
/// wire payload is always canonical English and each receiver localizes it.</summary>
internal static class DeathRecapLang
{
    /// <summary>Reply in Simplified Chinese; set from the <c>language</c> setting when the mod loads.</summary>
    internal static volatile bool Zh;

    /// <summary>Picks one language for a cold path (command registration). Hot paths snapshot <see cref="Zh"/> once
    /// and pick between the two variants themselves, so only the chosen one is ever formatted.</summary>
    internal static string T(string en, string zh) => Zh ? zh : en;
}
