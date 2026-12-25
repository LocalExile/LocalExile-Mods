namespace LocalExile.Mods.PassiveLoadouts;

internal static class LoadoutLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}

/// <summary>A refusal in both languages: the English text goes to the server log, the other to the player.</summary>
internal readonly record struct LoadoutRefusal(string En, string Zh)
{
    public string For(bool zh) => zh ? Zh : En;
}
