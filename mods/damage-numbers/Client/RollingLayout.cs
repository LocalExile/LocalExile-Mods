using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DamageNumbers.Client;

/// <summary>
/// The rolling style: one total per monster you hit (the sum of your hits on it), with its damage over time as a smaller
/// number under it. Pulses on each hit, counts up, pops when the hits stop, and bursts on a killing blow.
/// </summary>
public static class RollingLayout
{
    public const int MaxEntries = 60;
    public const long LingerMs = 600;   // a popped or killed monster's entry lives this long for its last animation
    const long IdleMs = 600;           // no hit or tick on a monster for this long: its total pops
    const long PulseMs = 120;
    const float PulseScale = 1.15f;
    const long PopMs = 120;            // the pop scales up 1.2x and back within this
    const float PopScale = 1.2f;
    const long PopFadeMs = 500;
    const float PopRisePx = 30f;
    const float CountTauS = 0.05f;     // the count-up reaches a new total in about 150 ms

    /// <summary>The rolling total of one monster.</summary>
    public sealed class Entry
    {
        public uint Target;
        public long Sum;              // hits so far
        public long MinionSum;        // of which by minions and proxies
        public float Shown;           // counts up to Sum
        public long Pool;             // target maximum life plus energy shield
        public int Type;              // damage type of the last hit
        public long PulseMs;          // last hit
        public long CritMs;           // last crit
        public long LastEventMs;      // last hit or tick
        public long Dot;
        public float DotShown;
        public int DotType;
        public bool Finished;         // no hits for IdleMs (popping), or killed
        public long FinishMs;
        public bool Killed;
        public long KillMs;
        public long Overkill;
        public readonly List<Stamps.Stamp> Stamped = [];
        public readonly List<KillBursts.Shard> Shards = [];
    }

    /// <summary>The monster's live total: the newest entry for it that has not popped or been killed.</summary>
    public static Entry? Active(List<Entry> entries, uint target)
    {
        for (int i = entries.Count - 1; i >= 0; i--)
            if (entries[i].Target == target && !entries[i].Finished) return entries[i];
        return null;
    }

    /// <summary>Folds one number into its monster's total. Network thread, under the gate.</summary>
    public static void Fold(List<Entry> entries, DisplayOptions o, DamageNumber n, long now, Random rng)
    {
        Entry? e = Active(entries, n.TargetId);
        if (e is null)
        {
            e = new Entry { Target = n.TargetId };
            entries.Add(e);
        }
        e.LastEventMs = now;
        e.Pool = Math.Max(e.Pool, n.Pool);
        if (n.Dot)
        {
            e.Dot += n.Amount;
            e.DotType = NumberStyle.ClampType(n.Type);
        }
        else
        {
            e.Sum += n.Amount;
            if (n.Minion) e.MinionSum += n.Amount;
            e.Type = NumberStyle.ClampType(n.Type);
            e.PulseMs = now;
            if (n.Crit) e.CritMs = now;
            double share = e.Pool > 0 ? (double)n.Amount / e.Pool : 0;
            if (Stamps.Wanted(o, n.Crit, share)) e.Stamped.Add(new Stamps.Stamp { Amount = n.Amount, BornMs = now });
        }
        if (n.Killing && !e.Killed) Kill(e, o, n.Overkill, now, rng);
    }

    /// <summary>A killing blow: with kill bursts on, the total bursts into shards (with animations) or fades; the total
    /// pops either way. Under the gate.</summary>
    static void Kill(Entry e, DisplayOptions o, long overkill, long now, Random rng)
    {
        e.Finished = true;
        e.FinishMs = now;
        if (!o.KillBursts) return;
        e.Killed = true;
        e.KillMs = now;
        e.Overkill += overkill;
        if (!o.Animations) return;
        double share = e.Pool > 0 ? Math.Min(1.0, e.Sum / (double)e.Pool) : 0;
        e.Shards.AddRange(KillBursts.Spawn(rng, NumberStyle.Format(e.Sum), share, e.Type, now));
    }

    /// <summary>Time-based state: idle pop, count-up towards the sums, and expiry of stamps and shards.</summary>
    public static void Advance(Entry e, DisplayOptions o, long now, float countK)
    {
        if (!e.Finished && now - e.LastEventMs >= IdleMs)
        {
            e.Finished = true;
            e.FinishMs = now;
        }
        if (o.Animations)
        {
            e.Shown += ((float)e.Sum - e.Shown) * countK;
            if (MathF.Abs(e.Shown - e.Sum) < 0.5f) e.Shown = e.Sum;
            e.DotShown += ((float)e.Dot - e.DotShown) * countK;
            if (MathF.Abs(e.DotShown - e.Dot) < 0.5f) e.DotShown = e.Dot;
        }
        else
        {
            e.Shown = e.Sum;
            e.DotShown = e.Dot;
        }
        e.Stamped.RemoveAll(s => !Stamps.Alive(now - s.BornMs));
        e.Shards.RemoveAll(s => !KillBursts.Alive(s, now));
    }

    public static void Draw(IOverlayDraw ui, DisplayOptions o, Entry e, float sx, float sy, long now, float unit)
    {
        double share = e.Pool > 0 ? Math.Min(1.0, e.Shown / (double)e.Pool) : 0;
        float mainY = sy - NumberStyle.BasePx;
        float popUp = 0f, alpha = 1f, popScale = 1f;
        if (e.Finished && !e.Killed)
        {
            long since = now - e.FinishMs;
            float k = Math.Clamp(since / (float)PopFadeMs, 0f, 1f);
            alpha = 1f - k;
            if (o.Animations)
            {
                popUp = PopRisePx * (1f - (1f - k) * (1f - k));
                popScale = 1f + (PopScale - 1f) * MathF.Sin(MathF.PI * Math.Clamp(since / (float)PopMs, 0f, 1f));
            }
        }
        // Minion-only totals are drawn a little fainter.
        float minion = e.Sum > 0 ? 1f - (1f - NumberStyle.MinionAlpha) * e.MinionSum / (float)e.Sum : 1f;

        float mainH = 0f;
        if (e.Sum > 0)
        {
            float size = unit * NumberStyle.Size(o, share);
            var fill = NumberStyle.Fill(o, share, e.Type);
            if (!o.CritStamps && now - e.CritMs < Stamps.LifeMs)
            {
                size *= NumberStyle.CritScale;
                fill = NumberStyle.Gold;
            }
            var outline = NumberStyle.Outline(e.Type);
            if (e.Killed)
            {
                long age = now - e.KillMs;
                if (age < KillBursts.BurstMs)
                {
                    float k = age / (float)KillBursts.BurstMs;
                    float grow = o.Animations ? 1f + 0.5f * k : 1f;
                    mainH = NumberStyle.Label(ui, sx, mainY, NumberStyle.Format((long)Math.Round(e.Shown)), size * grow,
                        fill, outline, (1f - k) * minion);
                }
            }
            else
            {
                float pulse = 1f;
                long since = now - e.PulseMs;
                if (o.Animations && since < PulseMs) pulse = 1f + (PulseScale - 1f) * MathF.Pow(1f - since / (float)PulseMs, 2f);
                mainH = NumberStyle.Label(ui, sx, mainY - popUp, NumberStyle.Format((long)Math.Round(e.Shown)),
                    size * pulse * popScale, fill, outline, alpha * minion);
            }
        }

        if (e.Dot > 0 && !e.Killed)
        {
            NumberStyle.Label(ui, sx, mainY - popUp + mainH * 0.85f, NumberStyle.Format((long)Math.Round(e.DotShown)),
                unit * NumberStyle.DotScale * popScale, NumberStyle.DotFill, NumberStyle.Outline(e.DotType), alpha * minion);
        }

        if (e.Killed && e.Overkill > 0 && o.Overkill) KillBursts.DrawOverkill(ui, sx, mainY, e.KillMs, now, unit);
        KillBursts.DrawShards(ui, o, e.Shards, sx, mainY, now, unit);
        foreach (Stamps.Stamp st in e.Stamped)
            Stamps.Draw(ui, o, sx, mainY - popUp, st.Amount, now - st.BornMs, unit);
    }
}
