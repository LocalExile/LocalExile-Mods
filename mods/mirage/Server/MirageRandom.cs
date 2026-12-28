namespace LocalExile.Mods.Mirage;

/// <summary>
/// The mod's rolls from an area's seed, the same for the same area. <see cref="Random"/> gives alike first rolls to alike
/// seeds, so a salt or an index is mixed in, not just added: otherwise rolls that should be apart go together (Ridan with
/// the wishes offered, one anomaly's cache with the next one's).
/// </summary>
static class MirageRandom
{
    public static Random Of(int seed, int salt, int index = 0) => new(Seed(seed, salt, index));

    /// <summary>A seed of its own for each salt and index (SplitMix64's mixing).</summary>
    public static int Seed(int seed, int salt, int index = 0) =>
        unchecked((int)Mix(Mix((ulong)(uint)seed << 32 | (uint)salt) + (uint)index));

    static ulong Mix(ulong value)
    {
        unchecked
        {
            value += 0x9E3779B97F4A7C15UL;
            value = (value ^ value >> 30) * 0xBF58476D1CE4E5B9UL;
            value = (value ^ value >> 27) * 0x94D049BB133111EBUL;
            return value ^ value >> 31;
        }
    }
}
