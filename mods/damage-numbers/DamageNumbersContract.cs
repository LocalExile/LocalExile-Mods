namespace LocalExile.Mods.DamageNumbers;

/// <summary>Shared constants and wire records for <c>damage-numbers</c>, compiled into both the server and the client DLL.</summary>
public static class DamageNumbersProtocol
{
    public const string ModId = "damage-numbers";
    public const string ChannelName = "damage-numbers";
    public const string BatchType = nameof(DamageNumbersBatch);

    /// <summary>Damage type names by <see cref="DamageNumber.Type"/> index.</summary>
    public static readonly string[] Types = ["Physical", "Fire", "Cold", "Lightning", "Chaos"];
}

/// <summary>One number to show over a monster. <see cref="Type"/> indexes <see cref="DamageNumbersProtocol.Types"/>.
/// <see cref="Dot"/> numbers are merged damage-over-time ticks; <see cref="Minion"/> hits came from a minion or proxy.</summary>
public sealed record DamageNumber(uint TargetId, int Amount, int Type, bool Crit, bool Dot, bool Minion, bool Killing);

/// <summary>Server-to-client: the numbers collected since the last flush, with the client settings the server holds
/// (<see cref="Scale"/>: size multiplier, <see cref="Font"/>: <c>friz</c> or <c>fontin</c>). Wire: camelCase.</summary>
public sealed record DamageNumbersBatch(IReadOnlyList<DamageNumber> Numbers, double Scale, string Font);
