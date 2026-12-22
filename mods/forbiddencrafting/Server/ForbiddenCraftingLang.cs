namespace LocalExile.Mods.ForbiddenCrafting;

/// <summary>English-first text helper for Forbidden Crafting replies; Simplified Chinese is opt-in.</summary>
internal static class ForbiddenCraftingLang
{
    internal static bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}
