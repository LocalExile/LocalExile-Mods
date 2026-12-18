using System.Globalization;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DamageNumbers.Client;

/// <summary>Client settings (settings.json, scale only; the rest is the server's).</summary>
public sealed class DamageNumbersClientSettings
{
    public double Scale { get; set; } = 1.0;
}

/// <summary>
/// LECE client plugin for <c>damage-numbers</c>: draws the server's damage numbers above the monsters they hit, rising
/// and fading over about a second. Drawn every frame, also while the overlay is hidden.
/// </summary>
public sealed class DamageNumbersClientMod : IClientMod
{
    const int MaxLive = 60;
    const long LifeMs = 1000;
    const long CritPopMs = 150;
    const float RisePx = 40f;
    const float BasePx = 60f;   // above the monster's world position
    const float JitterPx = 12f;
    const float FontPx = 26f;   // pixel size of the game's font; twice the old default text
    const float FallbackScale = 2f; // the default font is about half that size, so draw it at 2x
    const string FontPath = "Art/2DArt/Fonts/Fontin-SmallCaps.ttf";

    // Packed by type index: Physical, Fire, Cold, Lightning, Chaos.
    static readonly (byte R, byte G, byte B)[] TypeColors =
    [
        (240, 240, 240), // physical: white-ish
        (255, 70, 60),   // fire: red
        (90, 160, 255),  // cold: blue
        (255, 225, 70),  // lightning: yellow
        (185, 95, 255),  // chaos: purple
    ];
    static readonly string[] IconPaths =
    [
        "Art/2DArt/SkillIcons/passives/IncreasedPhysicalDamage.dds",
        "Art/2DArt/SkillIcons/passives/IncreasedFireDamage.dds",
        "Art/2DArt/SkillIcons/passives/IncreasedColdDamage.dds",
        "Art/2DArt/SkillIcons/passives/IncreasedLightningDamage.dds",
        "Art/2DArt/SkillIcons/passives/IncreasedChaosDamage.dds",
    ];
    static readonly (byte R, byte G, byte B) DotGrey = (150, 150, 150);
    static readonly (byte R, byte G, byte B) OutlineWhite = (255, 255, 255);
    static readonly (byte R, byte G, byte B) OutlineCrit = (255, 190, 40);
    static readonly (float X, float Y)[] Ring =
    [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (0.707f, 0.707f), (-0.707f, 0.707f), (0.707f, -0.707f), (-0.707f, -0.707f),
    ];

    sealed class Live
    {
        public uint Target;
        public string Text = string.Empty;
        public float Scale;
        public (byte R, byte G, byte B) Color;
        public float Alpha;   // 0..1 before the fade
        public float JitterX;
        public long BornMs;
        public bool Crit;
        public bool Dot;
        public int Type;
        public bool HasPos;
        public WorldPosition3D Pos;
    }

    readonly object _gate = new();
    readonly List<Live> _live = new();
    readonly Random _rng = new();
    IClientContext? _context;
    DamageNumbersClientSettings _settings = new();
    OverlayFontHandle _font;
    readonly OverlayTextureHandle[] _icons = new OverlayTextureHandle[IconPaths.Length];
    bool _unloading;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _unloading = false;
        _settings = context.Settings.Load<DamageNumbersClientSettings>();
        IGameServices game = context.Game;
        _font = game.Overlay.LoadFontFromFile(FontPath, 48f);
        for (int i = 0; i < IconPaths.Length; i++) _icons[i] = game.Overlay.LoadGameTexture(IconPaths[i]);
        context.TrackDisposable(context.Net.On<DamageNumbersBatch>(OnBatch));
        game.Lifecycle.AreaLeft += OnAreaLeft;
        context.TrackDisposable(game.Overlay.RegisterRenderer(DamageNumbersProtocol.ModId, Draw, priority: 20, drawWhenHidden: true));
        context.Logger.Info($"DamageNumbers client plugin loaded (font {(_font.IsValid ? "game" : "default")}).");
    }

    public void Unload()
    {
        _unloading = true;
        if (_context is { } ctx)
        {
            ctx.Game.Lifecycle.AreaLeft -= OnAreaLeft;
            if (_font.IsValid) ctx.Game.Overlay.DestroyFont(_font);
        }
        _font = default;
        lock (_gate) _live.Clear();
        _context = null;
    }

    void OnAreaLeft(string _)
    {
        lock (_gate) _live.Clear();
    }

    // Network thread: only queues. Position is read on the game thread in Draw.
    void OnBatch(DamageNumbersBatch batch)
    {
        if (_unloading || batch?.Numbers is null) return;
        long now = Environment.TickCount64;
        float scale = (float)Math.Clamp(_settings.Scale, 0.25, 3.0);
        lock (_gate)
        {
            foreach (DamageNumber n in batch.Numbers)
            {
                int type = ClampType(n.Type);
                var color = n.Dot ? Mix(TypeColors[type], DotGrey) : TypeColors[type];
                string text = Format(n.Amount) + (n.Crit ? "!" : string.Empty);
                _live.Add(new Live
                {
                    Target = n.TargetId,
                    Text = text,
                    Scale = scale,
                    Color = color,
                    Alpha = n.Minion ? 0.8f : 1f,
                    JitterX = (float)(_rng.NextDouble() * 2 - 1) * JitterPx,
                    BornMs = now,
                    Crit = n.Crit,
                    Dot = n.Dot,
                    Type = type,
                });
            }
            while (_live.Count > MaxLive) _live.RemoveAt(0);
        }
    }

    void Draw(IOverlayDraw ui)
    {
        if (_unloading || _context is not { } ctx) return;
        long now = Environment.TickCount64;
        Live[] snapshot;
        lock (_gate)
        {
            _live.RemoveAll(n => now - n.BornMs >= LifeMs);
            if (_live.Count == 0) return;
            snapshot = [.. _live];
        }

        bool custom = _font.IsValid;
        float baseScale = custom ? 1f : FallbackScale;
        ui.BeginScreenDraw(OverlayDrawLayer.Foreground);
        try
        {
            if (custom) ui.PushFont(_font, FontPx);
            try
            {
                var world = ctx.Game.World;
                var camera = ctx.Game.Camera;
                foreach (Live n in snapshot)
                {
                    if (!n.HasPos)
                    {
                        WorldPosition3D? pos = world.GetEntityPosition(n.Target);
                        if (pos is null) { Forget(n); continue; } // the monster is gone and was never placed
                        n.Pos = pos.Value;
                        n.HasPos = true;
                    }
                    if (!camera.TryWorldToScreen(n.Pos, out float sx, out float sy)) continue;

                    long age = now - n.BornMs;
                    float t = age / (float)LifeMs;
                    float mul = n.Crit ? CritMul(age) : n.Dot ? 0.75f : 1f;
                    float s = baseScale * n.Scale * mul;
                    float r = Math.Max(1f, 1.5f * s);   // outline offset, scaled with the text
                    byte a = (byte)Math.Clamp(255f * n.Alpha * (1f - t), 0f, 255f);

                    float lineH = ui.CalcTextSize("0", s).Y;
                    float textW = ui.CalcTextSize(n.Text, s).X;
                    OverlayTextureHandle icon = n.Dot ? default : _icons[n.Type];
                    bool hasIcon = icon.IsValid;
                    float side = lineH * 1.1f;
                    float gap = hasIcon ? 3f * s : 0f;
                    float total = (hasIcon ? side + gap : 0f) + textW;

                    float x = sx + n.JitterX - total / 2f;
                    float y = sy - BasePx - RisePx * t;

                    if (hasIcon)
                    {
                        float iy = y + (lineH - side) / 2f;
                        ui.DrawImage(icon, x, iy, x + side, iy + side, OverlayColors.Rgba(255, 255, 255, a), 0f, 0f, 1f, 1f);
                    }
                    float tx = x + (hasIcon ? side + gap : 0f);

                    var outline = n.Crit ? OutlineCrit : OutlineWhite;
                    uint outlineCol = OverlayColors.Rgba(outline.R, outline.G, outline.B, a);
                    foreach (var (dx, dy) in Ring)
                        ui.DrawText(tx + dx * r, y + dy * r, outlineCol, n.Text, s);
                    ui.DrawText(tx, y, OverlayColors.Rgba(n.Color.R, n.Color.G, n.Color.B, a), n.Text, s);
                }
            }
            finally
            {
                if (custom) ui.PopFont();
            }
        }
        finally
        {
            ui.EndScreenDraw();
        }
    }

    /// <summary>Crit pop: 2.6x at the start, settling to 2x over the first 150 ms.</summary>
    static float CritMul(long ageMs)
    {
        float k = Math.Clamp(1f - ageMs / (float)CritPopMs, 0f, 1f);
        return 2f + 0.6f * k;
    }

    void Forget(Live n)
    {
        lock (_gate) _live.Remove(n);
    }

    static int ClampType(int type) => type is >= 0 and <= 4 ? type : 0;

    static (byte R, byte G, byte B) Mix((byte R, byte G, byte B) a, (byte R, byte G, byte B) b) =>
        ((byte)((a.R + b.R) / 2), (byte)((a.G + b.G) / 2), (byte)((a.B + b.B) / 2));

    /// <summary>Under 1000 as a whole number, then 12.4k, then 1.23M.</summary>
    public static string Format(long amount)
    {
        if (amount < 1000) return amount.ToString(CultureInfo.InvariantCulture);
        if (amount < 999_950) return (amount / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "k";
        return (amount / 1_000_000.0).ToString("0.00", CultureInfo.InvariantCulture) + "M";
    }
}
