using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DamageNumbers.Client;

/// <summary>
/// The rolling style, top to bottom on each monster: a feed of the latest single hits (newest at the bottom, each line
/// lives a second), the total of your hits on it, and its damage over time as a total under that. The hit total pulses on
/// each hit, counts up, and pops when the hits stop.
/// </summary>
public static class RollingLayout
{
    public const int MaxEntries = 60;
    public const long LingerMs = 600;   // a popped monster's entry lives this long for its last animation
    const long IdleMs = 600;           // no hit (or, with no hits, no tick) on a monster for this long: its totals pop
    const long PulseMs = 120;
    const float PulseScale = 1.15f;
    const long PopMs = 120;            // the pop scales up 1.2x and back within this
    const float PopScale = 1.2f;
    const long PopFadeMs = 500;
    const float PopRisePx = 30f;
    const long FeedLifeMs = 1000;      // a feed line lives this long ...
    const long FeedFadeFromMs = 700;   // ... and fades over the last 300 ms
    const long FeedDropFadeMs = 100;   // a line pushed out of the feed fades over this
    const long FeedMergeMs = 60;       // hits this close to the newest line on a monster merge into it
    const float FeedStepPx = 24f;      // screen pixels between feed lines, at unit 1
    const float FeedGapPx = 4f;        // from the newest feed line to the hit total
    const float FeedOutlinePx = 1.5f;
    const float DotTotalScale = 0.85f; // the damage over time total, relative to the hit total

    /// <summary>One single hit (or a few merged within 60 ms) in the feed above a monster.</summary>
    public sealed class FeedLine
    {
        public long Amount;
        public int Type;
        public bool Crit;
        public bool Minion;
        public long BornMs;
        public long DroppedMs = -1;   // when pushed out of the feed; -1 while shown
        public float Rise;            // eased position, in lines above the newest slot
    }

    /// <summary>The rolling totals of one monster.</summary>
    public sealed class Entry
    {
        public uint Target;
        public long Sum;              // hits so far
        public long MinionSum;        // of which by minions and proxies
        public float Shown;           // counts up to Sum
        public readonly long[] HitByType = new long[DamageNumbersProtocol.Types.Length];
        public long Pool;             // target maximum life plus energy shield
        public long PulseMs;          // last hit
        public long LastHitMs;
        public long LastEventMs;      // last hit or tick
        public long Dot;
        public float DotShown;
        public readonly long[] DotByType = new long[DamageNumbersProtocol.Types.Length];
        public long DotPulseMs;       // last tick
        public bool Finished;         // no hits for IdleMs (popping), or killed
        public long FinishMs;
        public readonly List<FeedLine> Feed = [];
    }

    /// <summary>The monster's live total: the newest entry for it that has not popped.</summary>
    public static Entry? Active(List<Entry> entries, uint target)
    {
        for (int i = entries.Count - 1; i >= 0; i--)
            if (entries[i].Target == target && !entries[i].Finished) return entries[i];
        return null;
    }

    /// <summary>Folds one number into its monster's totals and feed. Network thread, under the gate.</summary>
    public static void Fold(List<Entry> entries, DisplayOptions o, DamageNumber n, long now)
    {
        Entry? e = Active(entries, n.TargetId);
        if (e is null)
        {
            e = new Entry { Target = n.TargetId };
            entries.Add(e);
        }
        e.LastEventMs = now;
        e.Pool = Math.Max(e.Pool, n.Pool);
        int type = NumberStyle.ClampType(n.Type);
        if (n.Dot)
        {
            e.Dot += n.Amount;
            e.DotByType[type] += n.Amount;
            e.DotPulseMs = now;
        }
        else
        {
            e.Sum += n.Amount;
            e.HitByType[type] += n.Amount;
            if (n.Minion) e.MinionSum += n.Amount;
            e.LastHitMs = now;
            e.PulseMs = now;
            AddFeedLine(e, o, n, type, now);
        }
        // A killing blow ends the monster's totals: they pop now.
        if (n.Killing && !e.Finished)
        {
            e.Finished = true;
            e.FinishMs = now;
        }
    }

    /// <summary>Adds a hit to the feed: merged into the newest line when it is very fresh, else a new line at the bottom,
    /// pushing the oldest out once the feed is full.</summary>
    static void AddFeedLine(Entry e, DisplayOptions o, DamageNumber n, int type, long now)
    {
        FeedLine? newest = null;
        int visible = 0;
        foreach (FeedLine l in e.Feed)
        {
            if (l.DroppedMs >= 0) continue;
            visible++;
            newest = l;
        }
        if (newest is not null && now - newest.BornMs < FeedMergeMs)
        {
            newest.Amount += n.Amount;
            newest.Crit |= n.Crit;
            return;
        }
        int limit = Math.Clamp(o.FeedLines, 1, 8);
        while (visible >= limit)
        {
            FeedLine? oldest = e.Feed.FirstOrDefault(l => l.DroppedMs < 0);
            if (oldest is null) break;
            oldest.DroppedMs = now;
            visible--;
        }
        e.Feed.Add(new FeedLine { Amount = n.Amount, Type = type, Crit = n.Crit, Minion = n.Minion, BornMs = now });
    }

    static int Dominant(long[] byType)
    {
        int best = 0;
        for (int i = 1; i < byType.Length; i++)
            if (byType[i] > byType[best]) best = i;
        return best;
    }

    /// <summary>Time-based state: idle pop, count-up, and the feed's lift and expiry.</summary>
    public static void Advance(Entry e, DisplayOptions o, long now, float countK, float liftK)
    {
        // The totals end together: after the last hit, or after the last tick when there were no hits.
        long last = e.Sum > 0 ? e.LastHitMs : e.LastEventMs;
        if (!e.Finished && now - last >= IdleMs)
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

        e.Feed.RemoveAll(l => l.DroppedMs >= 0 ? now - l.DroppedMs >= FeedDropFadeMs : now - l.BornMs >= FeedLifeMs);
        int slot = 0;
        for (int i = e.Feed.Count - 1; i >= 0; i--)
        {
            FeedLine l = e.Feed[i];
            if (l.DroppedMs >= 0) continue;
            float target = slot++;
            l.Rise = o.Animations ? l.Rise + (target - l.Rise) * liftK : target;
        }
    }

    public static void Draw(IOverlayDraw ui, DisplayOptions o, Entry e, float sx, float sy, long now, float unit)
    {
        double share = e.Pool > 0 ? Math.Min(1.0, e.Shown / (double)e.Pool) : 0;
        float mainY = sy - NumberStyle.BasePx;
        float popUp = 0f, alpha = 1f, popScale = 1f;
        if (e.Finished)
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

        // The feed: newest line at the bottom, just above the hit total, each line at its eased slot.
        float feedBottom = mainY - popUp - FeedGapPx * unit;
        foreach (FeedLine l in e.Feed)
        {
            float a = l.DroppedMs >= 0
                ? 1f - (now - l.DroppedMs) / (float)FeedDropFadeMs
                : now - l.BornMs < FeedFadeFromMs ? 1f : 1f - (now - l.BornMs - FeedFadeFromMs) / (float)(FeedLifeMs - FeedFadeFromMs);
            a = Math.Clamp(a, 0f, 1f) * (l.Minion ? NumberStyle.MinionAlpha : 1f);
            if (a <= 0f) continue;
            float s = unit * (l.Crit ? NumberStyle.CritScale : 1f);
            string text = NumberStyle.Format(l.Amount);
            float h = ui.CalcTextSize(text, s).Y;
            float top = feedBottom - l.Rise * FeedStepPx * unit - h;
            double lineShare = e.Pool > 0 ? Math.Min(1.0, l.Amount / (double)e.Pool) : 0;
            var fill = NumberStyle.Fill(o, lineShare, l.Type);
            if (l.Crit)
                NumberStyle.Label(ui, sx, top, text, s, fill, NumberStyle.CritOutline, a, NumberStyle.CritOutlinePx);
            else
                NumberStyle.Label(ui, sx, top, text, s, fill, NumberStyle.Outline(l.Type), a, FeedOutlinePx);
        }

        float mainH = 0f;
        if (e.Sum > 0)
        {
            float size = unit * NumberStyle.Size(o, share);
            int hitType = Dominant(e.HitByType);
            float pulse = 1f;
            long since = now - e.PulseMs;
            if (o.Animations && since < PulseMs) pulse = 1f + (PulseScale - 1f) * MathF.Pow(1f - since / (float)PulseMs, 2f);
            mainH = NumberStyle.Label(ui, sx, mainY - popUp, NumberStyle.Format((long)Math.Round(e.Shown)),
                size * pulse * popScale, NumberStyle.Fill(o, share, hitType), NumberStyle.Outline(hitType), alpha * minion);
        }

        // The damage over time total under the hit total, at 0.85x its size, with its own pulse and count-up.
        if (e.Dot > 0)
        {
            float pulse = 1f;
            long since = now - e.DotPulseMs;
            if (o.Animations && since < PulseMs) pulse = 1f + (PulseScale - 1f) * MathF.Pow(1f - since / (float)PulseMs, 2f);
            int dotType = Dominant(e.DotByType);
            float dotSize = unit * NumberStyle.Size(o, share) * DotTotalScale;
            NumberStyle.Label(ui, sx, mainY - popUp + mainH * 0.9f, NumberStyle.Format((long)Math.Round(e.DotShown)),
                dotSize * pulse * popScale, NumberStyle.Fill(o, share, dotType), NumberStyle.Outline(dotType), alpha * minion);
        }
    }
}
