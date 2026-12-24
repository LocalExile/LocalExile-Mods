namespace LocalExile.Mods.Mercenaries326;

// Server-side language switch driven by the `language` setting (strict "zh-Hans" only). Readers must snapshot
// Zh once per operation (handlers copy it into a local) and pick a branch with a ternary, so a hot reload
// flipping the global cannot mix languages within one reply and the unused language is never formatted.
internal static class MercenaryLang
{
    internal static volatile bool Zh;
}
