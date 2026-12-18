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
/// <see cref="Dot"/> numbers are merged damage-over-time ticks; <see cref="Minion"/> hits came from a minion or proxy.
/// <see cref="Pool"/> is the target's maximum life plus maximum energy shield (0 when unknown); <see cref="Overkill"/> is
/// the damage beyond what was left on a killing blow (0 otherwise).</summary>
public sealed record DamageNumber(uint TargetId, int Amount, int Type, bool Crit, bool Dot, bool Minion, bool Killing,
    long Pool, int Overkill);

/// <summary>How the client draws the numbers, from the server's settings (settings.json). Each part has its own flag.
/// <see cref="Style"/> is <c>rolling</c> (one running total per monster) or <c>simple</c> (one number per hit).
/// <see cref="BigHitPercent"/> is 0 when big-hit stamps are off; <see cref="StampMinPercent"/> is the share of the
/// target's pool below which a hit gets no stamp.</summary>
public sealed record DisplayOptions(string Style, bool SizeByLife, bool ColourByLife, bool ColourByType, bool CritStamps,
    double BigHitPercent, double StampMinPercent, bool KillBursts, bool Overkill, bool Animations)
{
    /// <summary>The settings.json defaults, used until the first batch arrives.</summary>
    public static DisplayOptions Defaults { get; } = new("rolling", true, true, false, true, 15, 0, true, true, true);
}

/// <summary>Server-to-client: the numbers collected since the last flush, with the client settings the server holds
/// (<see cref="Scale"/>: size multiplier, <see cref="Font"/>: <c>friz</c> or <c>fontin</c>, <see cref="Display"/>: how
/// they are drawn). Wire: camelCase.</summary>
public sealed record DamageNumbersBatch(IReadOnlyList<DamageNumber> Numbers, double Scale, string Font, DisplayOptions Display);
