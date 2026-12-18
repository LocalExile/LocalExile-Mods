using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DamageNumbers.Client;

/// <summary>Screen position of a monster this frame, when it is known and on screen.</summary>
public delegate (bool Ok, float X, float Y) ScreenLocator(uint target);

/// <summary>
/// The simple style: one number per hit (and one per damage over time tick), no totals. Each drifts up and fades over
/// about a second. Numbers on one monster stack: the newest sits lowest and newer ones push the older ones up, eased.
/// A crit is gold with a thicker outline and drawn 1.2x.
/// </summary>
public static class SimpleLayout
{
    public const int MaxFloaters = 300;
    const long FloatMs = 1000;
    const float RisePx = 40f;
    const float StackPx = 24f;          // height of one number in a stack, at unit 1

    public sealed class Floater
    {
        public uint Target;
        public long Amount;
        public long BornMs;
        public int Type;
        public double Share;
        public bool Dot;
        public bool Minion;
        public bool Crit;
        public float Lift;             // eased height in its monster's stack
    }

    public static bool IsSimple(DisplayOptions o) => string.Equals(o.Style, "simple", StringComparison.OrdinalIgnoreCase);

    /// <summary>Adds one hit or tick as a number of its own. Network thread, under the gate.</summary>
    public static void Add(List<Floater> floaters, DamageNumber n, long now)
    {
        int type = NumberStyle.ClampType(n.Type);
        double share = n.Pool > 0 ? Math.Min(1.0, n.Amount / (double)n.Pool) : 0;
        floaters.Add(new Floater
        {
            Target = n.TargetId,
            Amount = n.Amount,
            BornMs = now,
            Type = type,
            Share = share,
            Dot = n.Dot,
            Minion = n.Minion,
            Crit = n.Crit,
        });
        while (floaters.Count > MaxFloaters) floaters.RemoveAt(0);
    }

    public static void Expire(List<Floater> floaters, long now) => floaters.RemoveAll(f => now - f.BornMs >= FloatMs);

    public static void Draw(IOverlayDraw ui, DisplayOptions o, List<Floater> floaters, long now, float unit, float countK,
        ScreenLocator locate)
    {
        // Stacking: per monster, the newest number sits lowest; each older one is lifted by the heights of the newer ones.
        var byTarget = new Dictionary<uint, List<Floater>>();
        foreach (Floater f in floaters)
        {
            if (!byTarget.TryGetValue(f.Target, out var group)) byTarget[f.Target] = group = [];
            group.Add(f);
        }
        foreach (List<Floater> group in byTarget.Values)
        {
            group.Sort((a, b) => b.BornMs.CompareTo(a.BornMs));
            float stack = 0f;
            foreach (Floater f in group)
            {
                f.Lift = o.Animations ? f.Lift + (stack - f.Lift) * countK : stack;
                stack += StackPx * unit;
            }
        }

        foreach (Floater f in floaters)
        {
            var p = locate(f.Target);
            if (!p.Ok) continue;
            long age = now - f.BornMs;
            float rise = o.Animations ? RisePx * NumberStyle.EaseOut(age / (float)FloatMs) : 0f;
            float y = p.Y - NumberStyle.BasePx - f.Lift - rise;
            float size = unit * NumberStyle.Size(o, f.Share);
            var fill = NumberStyle.Fill(o, f.Share, f.Type);
            var outline = NumberStyle.Outline(f.Type);
            float outlinePx = NumberStyle.OutlinePx;
            if (f.Dot)
            {
                size *= NumberStyle.DotScale;
                fill = NumberStyle.DotFill;
            }
            else if (f.Crit)
            {
                size *= NumberStyle.CritScale;
                outline = NumberStyle.CritOutline;
                outlinePx = NumberStyle.CritOutlinePx;
            }
            float a = 1f - age / (float)FloatMs;
            if (f.Minion) a *= NumberStyle.MinionAlpha;
            NumberStyle.Label(ui, p.X, y, NumberStyle.Format(f.Amount), size, fill, outline, a, outlinePx);
        }
    }
}
