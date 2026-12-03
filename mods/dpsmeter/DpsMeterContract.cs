using System.Globalization;
using System.Text;

namespace LocalExile.Mods.DpsMeter;

/// <summary>Shared constants and wire records for <c>dpsmeter</c>, compiled into both the server and the client DLL.</summary>
public static class DpsMeterProtocol
{
    public const string ModId = "dpsmeter";
    public const string ChannelName = "dpsmeter";

    public const string WindowUiPath = "Metadata/UI/Mods/DpsMeter/DpsMeter.ui";
    public const string WindowId = "dpsmeter_window";

    /// <summary>The snapshot's message type. Its payload is a JSON string holding <see cref="Encode"/>'s text: the client
    /// reads it as a plain string, so no mod type goes through System.Text.Json (in a collectible load context its
    /// metadata is never cached and is rebuilt for every message, which stalls the game).</summary>
    public const string SnapshotType = "DpsMeterText";

    /// <summary>Damage types in the order the taken view lists them.</summary>
    public static readonly string[] Types = ["Physical", "Fire", "Cold", "Lightning", "Chaos"];

    /// <summary>A fight ends after this many seconds without damage dealt or taken; the next damage starts a new one.</summary>
    public const double FightGapSeconds = 3;

    static string Field(string s) => s.Replace('\t', ' ').Replace('\n', ' ');

    public static string Encode(DpsMeterSnapshot s)
    {
        var c = CultureInfo.InvariantCulture;
        var sb = new StringBuilder(512);
        sb.Append(c, $"S\t{(s.Open ? 1 : 0)}\t{(s.InFight ? 1 : 0)}\t{s.Seconds:0.00}\t{s.DealtTotal}\t{s.TakenTotal}\t{s.HealedTotal}\n");
        sb.Append('T');
        foreach (long v in s.TakenHits) sb.Append(c, $"\t{v}");
        foreach (long v in s.TakenOverTime) sb.Append(c, $"\t{v}");
        foreach (long v in s.TakenMitigated) sb.Append(c, $"\t{v}");
        sb.Append('\n');
        foreach (var k in s.Skills)
        {
            sb.Append(c, $"K\t{Field(k.Name)}\t{k.Colour}\t{k.Damage}\t{k.Hits}\t{k.Crits}\t{k.Casts}\t{k.MaxHit}\t{k.Ticks}");
            foreach (long v in k.ByType) sb.Append(c, $"\t{v}");
            sb.Append('\n');
        }
        foreach (var h in s.Heals) sb.Append(c, $"H\t{Field(h.Name)}\t{h.Amount}\t{h.Count}\n");
        return sb.ToString();
    }

    /// <summary>The current fight, then everything since the last reset, separated by a "=" line.</summary>
    public static string EncodePair(DpsMeterSnapshot actual, DpsMeterSnapshot total) => Encode(actual) + "=\n" + Encode(total);

    public static (DpsMeterSnapshot Actual, DpsMeterSnapshot Total)? DecodePair(string text)
    {
        int split = text.IndexOf("\n=\n", StringComparison.Ordinal);
        if (split < 0) return null;
        return Decode(text[..(split + 1)]) is { } actual && Decode(text[(split + 3)..]) is { } total ? (actual, total) : null;
    }

    public static DpsMeterSnapshot? Decode(string text)
    {
        var c = CultureInfo.InvariantCulture;
        bool open = false, inFight = false;
        double seconds = 1;
        long dealt = 0, taken = 0, healed = 0;
        long[] hits = new long[5], dots = new long[5], mitigated = new long[5];
        var skills = new List<DpsMeterSkill>();
        var heals = new List<DpsMeterHeal>();
        long L(string[] f, int i) => i < f.Length && long.TryParse(f[i], NumberStyles.Integer, c, out long v) ? v : 0;
        bool any = false;
        foreach (string line in text.Split('\n'))
        {
            if (line.Length == 0) continue;
            string[] f = line.Split('\t');
            switch (f[0])
            {
                case "S":
                    any = true;
                    open = L(f, 1) == 1; inFight = L(f, 2) == 1;
                    seconds = f.Length > 3 && double.TryParse(f[3], NumberStyles.Float, c, out double sec) ? sec : 1;
                    dealt = L(f, 4); taken = L(f, 5); healed = L(f, 6);
                    break;
                case "T":
                    for (int i = 0; i < 5; i++) { hits[i] = L(f, 1 + i); dots[i] = L(f, 6 + i); mitigated[i] = L(f, 11 + i); }
                    break;
                case "K" when f.Length >= 9:
                    skills.Add(new DpsMeterSkill(f[1], (int)L(f, 2), L(f, 3), (int)L(f, 4), (int)L(f, 5), (int)L(f, 6),
                        L(f, 7), (int)L(f, 8), [L(f, 9), L(f, 10), L(f, 11), L(f, 12), L(f, 13)]));
                    break;
                case "H" when f.Length >= 4:
                    heals.Add(new DpsMeterHeal(f[1], L(f, 2), (int)L(f, 3)));
                    break;
            }
        }
        return any ? new DpsMeterSnapshot(open, inFight, Math.Max(1, seconds), dealt, skills, taken, hits, dots, healed, heals, mitigated) : null;
    }
}

/// <summary>One line of the dealt view: a skill (or a damage over time), its gem colour (1 red, 2 green, 3 blue, 4 white,
/// 0 none), the damage of the fight, its hits, critical hits, casts, biggest hit, damage-over-time ticks and its hit
/// damage by type (<see cref="DpsMeterProtocol.Types"/> order).</summary>
public sealed record DpsMeterSkill(string Name, int Colour, long Damage, int Hits, int Crits, int Casts, long MaxHit, int Ticks,
    IReadOnlyList<long> ByType);

/// <summary>One line of the healing view: the source, the life it gave back during the fight and how many times.</summary>
public sealed record DpsMeterHeal(string Name, long Amount, int Count);

/// <summary>The current (or last) fight. <see cref="Open"/>: show the window (after /dps). <see cref="TakenHits"/> and
/// <see cref="TakenOverTime"/> follow <see cref="DpsMeterProtocol.Types"/>.</summary>
public sealed record DpsMeterSnapshot(
    bool Open,
    bool InFight,
    double Seconds,
    long DealtTotal,
    IReadOnlyList<DpsMeterSkill> Skills,
    long TakenTotal,
    IReadOnlyList<long> TakenHits,
    IReadOnlyList<long> TakenOverTime,
    long HealedTotal,
    IReadOnlyList<DpsMeterHeal> Heals,
    IReadOnlyList<long> TakenMitigated);

/// <summary>Client-to-server (rare): <see cref="On"/> starts (true) or stops (false, the window's X) the collection;
/// <see cref="Reset"/> starts a new fight now.</summary>
public sealed record DpsMeterControl(bool On, bool Reset = false);
