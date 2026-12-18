namespace LocalExile.Mods.DamageNumbers;

/// <summary>Shared constants and wire records for <c>damage-numbers</c>, compiled into both the server and the client DLL.</summary>
public static class DamageNumbersProtocol
{
    public const string ModId = "damage-numbers";
    public const string ChannelName = "damage-numbers";
    public const string BatchType = nameof(DamageNumbersBatch);
}

/// <summary>One hit or damage-over-time sum on a monster. <see cref="Type"/>: 0 physical, 1 fire, 2 cold, 3 lightning,
/// 4 chaos (the type that dealt most of the hit). <see cref="Dot"/>: damage over time. <see cref="Minion"/>: dealt by a
/// minion, totem or other proxy. <see cref="Killing"/>: the monster died from it. <see cref="At"/>: game time of the hit
/// (0 for damage over time sums).</summary>
public sealed record DamageNumber(uint TargetId, int Amount, int Type, bool Crit, bool Dot, bool Minion, bool Killing,
    double At = 0);

/// <summary>Server-to-client: the numbers since the last flush, with the client settings (<see cref="Mode"/>: "total" or
/// "lines", <see cref="HitLines"/>, <see cref="Font"/>: "friz" or "fontin", and the three sizes). Wire: camelCase.</summary>
public sealed record DamageNumbersBatch(IReadOnlyList<DamageNumber> Numbers, string Mode, int HitLines, string Font,
    double HitsSize, double DotSize, double MinionSize);
