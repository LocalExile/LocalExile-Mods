using System.Globalization;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DamageNumbers.Client;

/// <summary>The client settings the batches carry: hits as lines or a total, and the three sizes (1.0 = 18 px).</summary>
public sealed record DrawOptions(bool Lines, int HitLines, double HitsSize, double DotSize, double MinionSize,
    int MaxMonsters = 20, long HideBelow = 0)
{
    public static DrawOptions Defaults { get; } = new(false, 4, 1.0, 1.0, 1.0);
    public const int MonstersLimit = 60;
}

/// <summary>
/// One entry per monster and its rows, drawn above the monster: your hits (a total, or lines), the damage over time total,
/// and the minion total, top to bottom. Empty rows take no space.
/// </summary>
public sealed class DamageNumbersDraw
{
    const long IdleMs = 1500;          // a total without damage of its kind for this long starts to fade ...
    const long FadeMs = 300;           // ... and is gone after this; the next damage starts it from zero
    const long LineLifeMs = 1000;      // a line lives this long ...
    const long LineFadeFromMs = 700;   // ... and fades over the last 300 ms
    const long MergeMs = 60;           // hits this close to the newest line on a monster merge into it
    const long KillFadeMs = 300;       // a killing blow fades all of the monster's numbers over this
    const float SlideSeconds = 0.05f;  // lines slide up to their place in about 0.1 s
    const float ShadowPx = 1.5f;
    const float OutlinePx = 1.5f;
    const float CritScale = 1.2f;
    const float AnchorPx = 70f;        // the bottom of the stack, above the monster's screen position
    const float RowGapPx = 2f;


    // Fill by damage type, DamageNumber.Type order. The outline is the dark side of the same colour.
    static readonly (byte R, byte G, byte B)[] TypeFills =
    [
        (230, 230, 230),
        (255, 120, 60),
        (110, 190, 255),
        (255, 230, 90),
        (220, 110, 255),
    ];

    static readonly (float X, float Y)[] Ring =
    [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (0.707f, 0.707f), (-0.707f, 0.707f), (0.707f, -0.707f), (-0.707f, -0.707f),
    ];

    sealed class Total
    {
        public long Sum;
        public readonly long[] ByType = new long[TypeFills.Length];
        public long LastMs;
    }

    sealed class Line
    {
        public long Amount;
        public int Type;
        public bool Crit;
        public long BornMs;
        public float Slot;            // eased position: 0 is the newest line, older lines count up
    }

    sealed class Monster
    {
        public uint Target;
        public readonly Total Hits = new();
        public readonly Total Dot = new();
        public readonly Total Minion = new();
        public readonly List<Line> Lines = [];   // oldest first
        public long KilledMs = -1;
    }

    readonly List<Monster> _monsters = [];

    /// <summary>The settings from the last batch.</summary>
    public DrawOptions Options { get; set; } = DrawOptions.Defaults;

    public void Clear() => _monsters.Clear();

    /// <summary>Adds one number to its monster. Called when its replay time has come.</summary>
    public void Add(DamageNumber n, long now)
    {
        // lines mode: a hit below HideBelow shows no line (a total still counts everything).
        if (Options.Lines && !n.Dot && !n.Minion && !n.Killing && n.Amount < Options.HideBelow) return;
        Monster? m = null;
        for (int i = _monsters.Count - 1; i >= 0; i--)
            if (_monsters[i].Target == n.TargetId && _monsters[i].KilledMs < 0)
            {
                // The most recently damaged monster goes last, so the cap drops the one hit longest ago.
                m = _monsters[i];
                if (i != _monsters.Count - 1) { _monsters.RemoveAt(i); _monsters.Add(m); }
                break;
            }
        if (m is null)
        {
            int cap = Math.Clamp(Options.MaxMonsters, 1, DrawOptions.MonstersLimit);
            while (_monsters.Count >= cap) _monsters.RemoveAt(0);
            m = new Monster { Target = n.TargetId };
            _monsters.Add(m);
        }

        int type = Math.Clamp(n.Type, 0, TypeFills.Length - 1);
        if (n.Dot) AddTotal(m.Dot, n.Amount, type, now);
        else if (n.Minion) AddTotal(m.Minion, n.Amount, type, now);
        else if (Options.Lines) AddLine(m, n, type, now);
        else AddTotal(m.Hits, n.Amount, type, now);

        if (n.Killing && m.KilledMs < 0) m.KilledMs = now;
    }

    static void AddTotal(Total t, long amount, int type, long now)
    {
        if (t.Sum > 0 && now - t.LastMs >= IdleMs + FadeMs) { t.Sum = 0; Array.Clear(t.ByType); }
        t.Sum += amount;
        t.ByType[type] += amount;
        t.LastMs = now;
    }

    void AddLine(Monster m, DamageNumber n, int type, long now)
    {
        if (m.Lines.Count > 0)
        {
            Line newest = m.Lines[^1];
            if (now - newest.BornMs < MergeMs)
            {
                newest.Amount += n.Amount;
                newest.Crit |= n.Crit;
                return;
            }
        }
        int limit = Math.Clamp(Options.HitLines, 1, 8);
        while (m.Lines.Count >= limit) m.Lines.RemoveAt(0);
        m.Lines.Add(new Line { Amount = n.Amount, Type = type, Crit = n.Crit, BornMs = now });
    }

    static bool Live(Total t, long now) => t.Sum > 0 && now - t.LastMs < IdleMs + FadeMs;

    static float TotalAlpha(Total t, long now)
    {
        long age = now - t.LastMs;
        return age < IdleMs ? 1f : Math.Clamp(1f - (float)(age - IdleMs) / FadeMs, 0f, 1f);
    }

    static float LineAlpha(Line l, long now)
    {
        long age = now - l.BornMs;
        return age < LineFadeFromMs ? 1f : Math.Clamp(1f - (float)(age - LineFadeFromMs) / (LineLifeMs - LineFadeFromMs), 0f, 1f);
    }

    /// <summary>Draws every monster's rows. <paramref name="unit"/> is the screen pixel scale of the sizes;
    /// <paramref name="locate"/> gives a monster's screen position.</summary>
    public void Draw(IOverlayDraw ui, float unit, Func<uint, (bool Ok, float X, float Y)> locate, long now, float dt)
    {
        _monsters.RemoveAll(m => m.KilledMs >= 0
            ? now - m.KilledMs >= KillFadeMs
            : m.Lines.Count == 0 && !Live(m.Hits, now) && !Live(m.Dot, now) && !Live(m.Minion, now));

        DrawOptions o = Options;
        float hitsS = (float)Math.Clamp(o.HitsSize, 0.25, 3.0) * unit;
        float dotS = (float)Math.Clamp(o.DotSize, 0.25, 3.0) * unit;
        float minionS = (float)Math.Clamp(o.MinionSize, 0.25, 3.0) * unit;
        float gap = RowGapPx * unit;
        float slide = 1f - MathF.Exp(-dt / SlideSeconds);
        float lineStep = Measure(ui, "0", hitsS).Y + gap;

        foreach (Monster m in _monsters)
        {
            m.Lines.RemoveAll(l => now - l.BornMs >= LineLifeMs);
            for (int i = 0; i < m.Lines.Count; i++)
                m.Lines[i].Slot += (m.Lines.Count - 1 - i - m.Lines[i].Slot) * slide;

            float kill = m.KilledMs >= 0 ? Math.Clamp(1f - (float)(now - m.KilledMs) / KillFadeMs, 0f, 1f) : 1f;
            if (kill <= 0f) continue;
            (bool ok, float sx, float sy) = locate(m.Target);
            if (!ok) continue;

            // cursor: the bottom edge of the next row, moving up as rows are placed.
            float cursor = sy - AnchorPx * unit;
            cursor = DrawTotal(ui, m.Minion, minionS, sx, cursor, gap, now, kill);
            cursor = DrawTotal(ui, m.Dot, dotS, sx, cursor, gap, now, kill);

            if (o.Lines)
            {
                foreach (Line l in m.Lines)
                {
                    float a = LineAlpha(l, now) * kill;
                    if (a <= 0f) continue;
                    string text = l.Crit ? Format(l.Amount) + "!" : Format(l.Amount);
                    float s = l.Crit ? hitsS * CritScale : hitsS;
                    var outline = Dark(TypeFills[l.Type]);
                    float bottom = cursor - l.Slot * lineStep;
                    float h = Measure(ui, text, s).Y;
                    Label(ui, sx, bottom - h, text, s, TypeFills[l.Type], outline, a, OutlinePx);
                }
            }
            else
            {
                DrawTotal(ui, m.Hits, hitsS, sx, cursor, gap, now, kill);
            }
        }
    }

    // Draws a total as a row whose bottom edge is at cursor; returns the cursor for the row above.
    static float DrawTotal(IOverlayDraw ui, Total t, float s, float cx, float cursor, float gap, long now, float kill)
    {
        if (t.Sum <= 0) return cursor;
        float a = TotalAlpha(t, now) * kill;
        if (a <= 0f) return cursor;
        string text = Format(t.Sum);
        int type = Dominant(t.ByType);
        float h = Measure(ui, text, s).Y;
        Label(ui, cx, cursor - h, text, s, TypeFills[type], Dark(TypeFills[type]), a, OutlinePx);
        return cursor - h - gap;
    }

    // CalcTextSize measures at the pushed font's size; its second argument is a wrap width, not a scale.
    static (float X, float Y) Measure(IOverlayDraw ui, string text, float scale)
    {
        OverlayVec2 size = ui.CalcTextSize(text);
        return (size.X * scale, size.Y * scale);
    }

    static int Dominant(long[] byType)
    {
        int best = 0;
        for (int i = 1; i < byType.Length; i++)
            if (byType[i] > byType[best]) best = i;
        return best;
    }

    static (byte R, byte G, byte B) Dark((byte R, byte G, byte B) c) =>
        ((byte)(c.R * 35 / 100), (byte)(c.G * 35 / 100), (byte)(c.B * 35 / 100));

    /// <summary>Whole under 1000, then 12.4k, 123k, 1.23M.</summary>
    public static string Format(long n)
    {
        var inv = CultureInfo.InvariantCulture;
        if (n < 1000) return n.ToString(inv);
        if (n < 10_000) return (n / 1000.0).ToString("0.0", inv) + "k";
        if (n < 1_000_000) return (n / 1000).ToString(inv) + "k";
        return (n / 1_000_000.0).ToString("0.00", inv) + "M";
    }

    /// <summary>Draws a number with its top at <paramref name="top"/>, centred on <paramref name="cx"/>, with a drop
    /// shadow and an outline in the dark side of its colour. Returns its height.</summary>
    static float Label(IOverlayDraw ui, float cx, float top, string text, float s,
        (byte R, byte G, byte B) fill, (byte R, byte G, byte B) outline, float alpha, float outlinePx)
    {
        var size = Measure(ui, text, s);
        float x = cx - size.X / 2f;
        byte a = (byte)Math.Clamp(255f * alpha, 0f, 255f);
        ui.DrawText(x + ShadowPx, top + ShadowPx, OverlayColors.Rgba(0, 0, 0, (byte)(a * 3 / 5)), text, s);
        foreach (var (rx, ry) in Ring)
            ui.DrawText(x + rx * outlinePx, top + ry * outlinePx, OverlayColors.Rgba(outline.R, outline.G, outline.B, a), text, s);
        ui.DrawText(x, top, OverlayColors.Rgba(fill.R, fill.G, fill.B, a), text, s);
        return size.Y;
    }
}
