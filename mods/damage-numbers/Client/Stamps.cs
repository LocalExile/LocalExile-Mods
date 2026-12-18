using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DamageNumbers.Client;

/// <summary>
/// Stamps: a crit or big hit as a number that starts large, overshoots, settles and fades. Used by both styles.
/// Off (animations), it appears at its final size and only fades.
/// </summary>
public static class Stamps
{
    public const long LifeMs = 900;
    const long FadeFromMs = 600;
    const long FlashMs = 80;
    const float SettleMs = 220f;
    const float StartScale = 2.2f;
    const float Overshoot = 0.9f;
    const float Settle = 1.3f;
    static readonly (byte R, byte G, byte B) StampFill = (255, 245, 205);
    static readonly (byte R, byte G, byte B) StampOutline = (110, 70, 10);

    /// <summary>A stamped crit or big hit of this share of the pool, above the minimum share.</summary>
    public sealed class Stamp
    {
        public long Amount;
        public long BornMs;
    }

    public static bool Wanted(DisplayOptions o, bool crit, double share)
    {
        double percent = share * 100;
        if (percent < o.StampMinPercent) return false;
        return (crit && o.CritStamps) || (o.BigHitPercent > 0 && percent >= o.BigHitPercent);
    }

    public static bool Alive(long age) => age < LifeMs;

    /// <summary>Draws a stamp whose bottom sits above <paramref name="baseY"/>.</summary>
    public static void Draw(IOverlayDraw ui, DisplayOptions o, float cx, float baseY, long amount, long age, float unit)
    {
        float m = Settle;
        if (o.Animations)
        {
            float t = Math.Clamp(age / SettleMs, 0f, 1f);
            // Starts at 2.2x, overshoots down to 0.9x, then settles at 1.3x.
            m = t < 0.6f
                ? StartScale - (StartScale - Overshoot) * NumberStyle.EaseOut(t / 0.6f)
                : Overshoot + (Settle - Overshoot) * NumberStyle.EaseOut((t - 0.6f) / 0.4f);
        }
        float s = unit * m;
        float a = age < FadeFromMs ? 1f : 1f - (age - FadeFromMs) / (float)(LifeMs - FadeFromMs);
        string text = NumberStyle.Format(amount);
        var size = ui.CalcTextSize(text, s);
        float y = baseY - size.Y - 2f;
        NumberStyle.Label(ui, cx, y, text, s, StampFill, StampOutline, a);
        if (o.Animations && age < FlashMs)
            ui.DrawText(cx - size.X / 2f, y, OverlayColors.Rgba(255, 255, 255, NumberStyle.ToByte(a * (1f - age / (float)FlashMs))), text, s);
    }
}
