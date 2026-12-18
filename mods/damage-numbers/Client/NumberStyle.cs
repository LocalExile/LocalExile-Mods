using System.Globalization;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DamageNumbers.Client;

/// <summary>
/// The look of a number from the display options: size, fill and outline, plus the shared label drawing (a drop shadow
/// and an outline in the dark side of the type's colour, so text stays legible whatever the options).
/// </summary>
public static class NumberStyle
{
    public const float BasePx = 60f;        // above the monster's world position
    public const float DotScale = 0.6f;     // damage over time numbers, relative to a total or hit
    public const float CritScale = 1.2f;    // a crit: a bit bigger, with a gold outline and a thicker one
    public const float MinionAlpha = 0.8f;  // minion and proxy hits are drawn a little fainter
    public const float ShadowPx = 1.5f;     // screen pixels
    public const float OutlinePx = 2f;      // screen pixels
    public const float CritOutlinePx = 2f;  // screen pixels, a crit's outline
    public static readonly (byte R, byte G, byte B) CritOutline = (255, 200, 60);

    public static readonly (byte R, byte G, byte B) White = (255, 255, 255);
    public static readonly (byte R, byte G, byte B) DotFill = (175, 175, 175);
    public static readonly (byte R, byte G, byte B) Black = (0, 0, 0);

    // Colour by share of the monster's maximum life (pool): white below 5%, then pale yellow, orange, red-orange.
    static readonly (double Share, (byte R, byte G, byte B) Col)[] Ramp =
    [
        (0.05, (255, 255, 255)),
        (0.10, (255, 240, 140)),
        (0.25, (255, 150, 40)),
        (0.50, (255, 80, 30)),
    ];

    // Fill when coloured by damage type, by DamageNumbersProtocol.Types index. The outline is the dark side of the same colour.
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

    /// <summary>Size multiplier: by the share of the monster's life when sized by life, else 1.</summary>
    public static float Size(DisplayOptions o, double share) => o.SizeByLife ? SizeOf(share) : 1f;

    /// <summary>Fill: the life ramp when coloured by life, else the type's colour when coloured by type, else white.</summary>
    public static (byte R, byte G, byte B) Fill(DisplayOptions o, double share, int type)
    {
        if (o.ColourByLife) return ShareColor(share);
        return o.ColourByType ? TypeFills[ClampType(type)] : White;
    }

    public static (byte R, byte G, byte B) Outline(int type) => Dark(TypeFills[ClampType(type)]);

    /// <summary>The fill of a damage type, as coloured by damage type.</summary>
    public static (byte R, byte G, byte B) TypeFill(int type) => TypeFills[ClampType(type)];

    public static int ClampType(int type) => type is >= 0 and <= 4 ? type : 0;

    /// <summary>Draws a number centred on <paramref name="cx"/> with its top at <paramref name="y"/>, with a drop shadow and
    /// an outline. Returns its height.</summary>
    public static float Label(IOverlayDraw ui, float cx, float y, string text, float s,
        (byte R, byte G, byte B) fill, (byte R, byte G, byte B) outline, float alpha, float outlinePx = OutlinePx)
    {
        var size = ui.CalcTextSize(text, s);
        float x = cx - size.X / 2f;
        byte a = ToByte(alpha);
        ui.DrawText(x + ShadowPx, y + ShadowPx, OverlayColors.Rgba(0, 0, 0, (byte)(a * 3 / 5)), text, s);
        foreach (var (rx, ry) in Ring)
            ui.DrawText(x + rx * outlinePx, y + ry * outlinePx, OverlayColors.Rgba(outline.R, outline.G, outline.B, a), text, s);
        ui.DrawText(x, y, OverlayColors.Rgba(fill.R, fill.G, fill.B, a), text, s);
        return size.Y;
    }

    public static float EaseOut(float u)
    {
        float v = 1f - Math.Clamp(u, 0f, 1f);
        return 1f - v * v * v;
    }

    public static byte ToByte(float alpha) => (byte)Math.Clamp(255f * alpha, 0f, 255f);

    /// <summary>Under 1000 as a whole number, then 12.4k, then 1.23M.</summary>
    public static string Format(long amount)
    {
        if (amount < 1000) return amount.ToString(CultureInfo.InvariantCulture);
        if (amount < 999_950) return (amount / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "k";
        return (amount / 1_000_000.0).ToString("0.00", CultureInfo.InvariantCulture) + "M";
    }

    /// <summary>Size of a total by its share of the monster's life: 1x below 5%, growing smoothly to 1.6x at 50%.</summary>
    static float SizeOf(double share)
    {
        double t = Math.Clamp((share - 0.05) / 0.45, 0, 1);
        return (float)(1 + 0.6 * t * t * (3 - 2 * t));
    }

    static (byte R, byte G, byte B) ShareColor(double share)
    {
        if (share <= Ramp[0].Share) return Ramp[0].Col;
        for (int i = 1; i < Ramp.Length; i++)
        {
            if (share <= Ramp[i].Share)
            {
                double t = (share - Ramp[i - 1].Share) / (Ramp[i].Share - Ramp[i - 1].Share);
                return Mix(Ramp[i - 1].Col, Ramp[i].Col, (float)t);
            }
        }
        return Ramp[^1].Col;
    }

    public static (byte R, byte G, byte B) Dark((byte R, byte G, byte B) c) =>
        ((byte)(c.R * 0.35f), (byte)(c.G * 0.35f), (byte)(c.B * 0.35f));

    static (byte R, byte G, byte B) Mix((byte R, byte G, byte B) a, (byte R, byte G, byte B) b, float t) =>
        ((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
}
