using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DamageNumbers.Client;

/// <summary>Screen position of a monster this frame, when it is known and on screen.</summary>
public delegate (bool Ok, float X, float Y) ScreenLocator(uint target);

/// <summary>
/// The simple style: one number per hit (and one per damage over time tick), no totals. Each drifts up and fades over
/// about a second. Numbers on one monster stack: the newest sits lowest and newer ones push the older ones up, eased.
/// </summary>
public static class SimpleLayout
{
    public const int MaxFloaters = 300;
    const long FloatMs = 1000;
    const float RisePx = 40f;
    const float StackPx = 24f;          // height of one number in a stack, at unit 1
    const float StampStackFactor = 1.6f;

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
        public bool Stamped;
        public bool Killing;
        public long Overkill;
        public float Lift;             // eased height in its monster's stack
        public List<KillBursts.Shard> Shards = [];
    }

    public static bool IsSimple(DisplayOptions o) => string.Equals(o.Style, "simple", StringComparison.OrdinalIgnoreCase);

    /// <summary>Adds one hit or tick as a number of its own. Network thread, under the gate.</summary>
    public static void Add(List<Floater> floaters, DisplayOptions o, DamageNumber n, long now, Random rng)
    {
        int type = NumberStyle.ClampType(n.Type);
        double share = n.Pool > 0 ? Math.Min(1.0, n.Amount / (double)n.Pool) : 0;
        var f = new Floater
        {
            Target = n.TargetId,
            Amount = n.Amount,
            BornMs = now,
            Type = type,
            Share = share,
            Dot = n.Dot,
            Minion = n.Minion,
            Crit = n.Crit,
            Stamped = !n.Dot && Stamps.Wanted(o, n.Crit, share),
            Killing = n.Killing && o.KillBursts,
            Overkill = n.Overkill,
        };
        if (f.Killing && o.Animations)
            f.Shards = KillBursts.Spawn(rng, NumberStyle.Format(n.Amount), share, type, now);
        floaters.Add(f);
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
                stack += StackPx * unit * (f.Stamped ? StampStackFactor : 1f);
            }
        }

        foreach (Floater f in floaters)
        {
            var p = locate(f.Target);
            if (!p.Ok) continue;
            long age = now - f.BornMs;
            float rise = o.Animations ? RisePx * NumberStyle.EaseOut(age / (float)FloatMs) : 0f;
            float y = p.Y - NumberStyle.BasePx - f.Lift - rise;
            if (f.Stamped)
            {
                Stamps.Draw(ui, o, p.X, y, f.Amount, age, unit);
            }
            else
            {
                float size = unit * NumberStyle.Size(o, f.Share);
                var fill = NumberStyle.Fill(o, f.Share, f.Type);
                if (f.Dot)
                {
                    size *= NumberStyle.DotScale;
                    fill = NumberStyle.DotFill;
                }
                else if (f.Crit && !o.CritStamps)
                {
                    size *= NumberStyle.CritScale;
                    fill = NumberStyle.Gold;
                }
                if (f.Killing && o.Animations && age < KillBursts.BurstMs)
                    size *= 1f + 0.5f * (age / (float)KillBursts.BurstMs);
                float a = 1f - age / (float)FloatMs;
                if (f.Minion) a *= NumberStyle.MinionAlpha;
                NumberStyle.Label(ui, p.X, y, NumberStyle.Format(f.Amount), size, fill, NumberStyle.Outline(f.Type), a);
            }
            if (f.Shards.Count > 0) KillBursts.DrawShards(ui, o, f.Shards, p.X, y, now, unit);
            if (f.Killing && f.Overkill > 0 && o.Overkill) KillBursts.DrawOverkill(ui, p.X, y, f.BornMs, now, unit);
        }
    }
}
