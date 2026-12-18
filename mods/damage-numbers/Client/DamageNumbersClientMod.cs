using System.Globalization;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DamageNumbers.Client;

/// <summary>Client settings (settings.json: scale and font; the rest is the server's).</summary>
public sealed class DamageNumbersClientSettings
{
    public double Scale { get; set; } = 1.0;
    public string Font { get; set; } = "friz";
}

/// <summary>
/// LECE client plugin for <c>damage-numbers</c>: draws the server's damage numbers above the monsters they hit. Numbers
/// on one monster stack (older ones are pushed up), size follows the hit relative to the recent biggest hit, and each
/// damage type moves a little differently. Drawn every frame, also while the overlay is hidden.
/// </summary>
public sealed class DamageNumbersClientMod : IClientMod
{
    const int MaxLive = 60;
    const long LifeMs = 1100;
    const long CritLifeMs = 1400;
    const float RisePx = 40f;
    const float BasePx = 60f;          // above the monster's world position
    const float StackGapPx = 4f;
    const float StackEaseRate = 12f;   // exponential smoothing towards the stack target, per second
    const double RecentMaxTauS = 5.0;  // the recent biggest hit decays with this time constant
    const float PopMs = 120f;
    const float PopFrom = 1.25f;
    const float FadeStart = 0.65f;     // the fade covers the last 35% of the life
    const float ShadowPx = 1.5f;       // screen pixels
    const float OutlinePx = 1.5f;      // screen pixels
    const float FontPx = 18f;          // pixel size of the pushed font: a normal hit is about 18 px high on screen
    const float DefaultFontPx = 13f;   // assumed pixel size of the default font (no PushFont), for the fallback
    const float FallbackScale = FontPx / DefaultFontPx;
    const float FontLoadPx = 48f;
    const string FrizPath = "Art/2DArt/Fonts/FrizQuadrataITC.ttf";
    const string FontinPath = "Art/2DArt/Fonts/Fontin-SmallCaps.ttf";

    // Packed by type index: Physical, Fire, Cold, Lightning, Chaos.
    static readonly (byte R, byte G, byte B)[] TypeColors =
    [
        (240, 240, 240), // physical: white-ish
        (255, 70, 60),   // fire: red
        (90, 160, 255),  // cold: blue
        (255, 225, 70),  // lightning: yellow
        (185, 95, 255),  // chaos: purple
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
        public float Scale;           // the setting, times the monster-independent base size
        public float Mul;             // crit 1.6x, DoT 0.75x, and the size by amount
        public (byte R, byte G, byte B) Color;
        public float Alpha;           // 1, or 0.8 for minions
        public long BornMs;
        public long LifeMs;
        public bool Crit;
        public bool Dot;
        public int Type;
        public float Sway;            // fire: phase of the sideways sway
        public float ThrowX, ThrowY;  // physical: the random throw, settles to 0
        public bool Laid;             // height measured and the older numbers of this monster pushed
        public float Height;
        public float TargetOffset;    // px above the base point this number should sit at
        public float DrawnOffset;     // eased towards TargetOffset
        public bool HasPos;
        public WorldPosition3D Pos;
    }

    readonly object _gate = new();
    readonly List<Live> _live = new();
    readonly Random _rng = new();
    IClientContext? _context;
    DamageNumbersClientSettings _settings = new();
    float _scale = 1f;            // from the last batch; the local setting until one arrives
    string _wantedFont = "friz";  // from the last batch; the local setting until one arrives
    string _requestedFont = "friz";
    OverlayFontHandle _font;
    string _fontName = "default";
    bool _unloading;
    double _recentMax;   // decaying max of the player's direct hits
    long _maxAtMs;
    long _drawMs;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _unloading = false;
        _settings = context.Settings.Load<DamageNumbersClientSettings>();
        _scale = (float)Math.Clamp(_settings.Scale, 0.25, 3.0);
        _wantedFont = _settings.Font;
        _requestedFont = _settings.Font;
        IGameServices game = context.Game;
        _font = LoadFont(game.Overlay, _wantedFont, out _fontName);
        context.TrackDisposable(context.Net.On<DamageNumbersBatch>(OnBatch));
        game.Lifecycle.AreaLeft += OnAreaLeft;
        context.TrackDisposable(game.Overlay.RegisterRenderer(DamageNumbersProtocol.ModId, Draw, priority: 20, drawWhenHidden: true));
        context.Logger.Info($"DamageNumbers client plugin loaded (font {_fontName}).");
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

    /// <summary>Loads the wanted font; keeps the current one if the new one is not valid. Game thread only.</summary>
    void ReloadFont(IOverlayService overlay, string choice)
    {
        OverlayFontHandle next = LoadFont(overlay, choice, out string name);
        if (!next.IsValid) return;
        OverlayFontHandle old = _font;
        _font = next;
        _fontName = name;
        if (old.IsValid) overlay.DestroyFont(old);
    }

    /// <summary>The chosen font, else the other of the two game fonts, else the game's default (null handle).</summary>
    static OverlayFontHandle LoadFont(IOverlayService overlay, string choice, out string name)
    {
        string[] order = string.Equals(choice, "fontin", StringComparison.OrdinalIgnoreCase)
            ? [FontinPath]
            : [FrizPath, FontinPath];
        foreach (string path in order)
        {
            OverlayFontHandle handle = overlay.LoadFontFromFile(path, FontLoadPx);
            if (handle.IsValid)
            {
                name = Path.GetFileNameWithoutExtension(path);
                return handle;
            }
        }
        name = "default";
        return default;
    }

    // Network thread: only queues. Position and text metrics are read on the game thread in Draw.
    void OnBatch(DamageNumbersBatch batch)
    {
        if (_unloading || batch?.Numbers is null) return;
        long now = Environment.TickCount64;
        lock (_gate)
        {
            _scale = (float)Math.Clamp(batch.Scale, 0.25, 3.0);
            if (!string.IsNullOrEmpty(batch.Font)) _wantedFont = batch.Font;
            float scale = _scale;
            DecayRecentMax(now);
            foreach (DamageNumber n in batch.Numbers)
            {
                if (!n.Dot) _recentMax = Math.Max(_recentMax, n.Amount);
                int type = ClampType(n.Type);
                var color = n.Dot ? Mix(TypeColors[type], DotGrey) : TypeColors[type];
                float mul = (n.Crit ? 1.6f : 1f) * (n.Dot ? 0.75f : 1f) * (0.85f + 0.4f * SizeRatio(n.Amount, _recentMax));
                double angle = _rng.NextDouble() * Math.PI * 2;
                _live.Add(new Live
                {
                    Target = n.TargetId,
                    Text = Format(n.Amount),
                    Scale = scale,
                    Mul = mul,
                    Color = color,
                    Alpha = n.Minion ? 0.8f : 1f,
                    BornMs = now,
                    LifeMs = n.Crit ? CritLifeMs : LifeMs,
                    Crit = n.Crit,
                    Dot = n.Dot,
                    Type = type,
                    Sway = (float)(_rng.NextDouble() * Math.PI * 2),
                    ThrowX = (float)Math.Cos(angle) * 12f,
                    ThrowY = (float)Math.Sin(angle) * 12f,
                });
            }
            while (_live.Count > MaxLive) _live.RemoveAt(0);
        }
    }

    /// <summary>Decays the recent biggest hit by its time constant. Call under the gate.</summary>
    void DecayRecentMax(long now)
    {
        double dt = (now - _maxAtMs) / 1000.0;
        if (dt > 0) _recentMax *= Math.Exp(-dt / RecentMaxTauS);
        _maxAtMs = now;
    }

    /// <summary>0 for the smallest hits, 1 for the recent biggest; log scale. With no recent hit to compare, 1.</summary>
    static float SizeRatio(long amount, double recentMax)
    {
        if (recentMax <= 1) return 1f;
        if (amount <= 1) return 0f;
        return (float)Math.Clamp(Math.Log(amount) / Math.Log(recentMax), 0, 1);
    }

    void Draw(IOverlayDraw ui)
    {
        if (_unloading || _context is not { } ctx) return;
        long now = Environment.TickCount64;
        float dt = _drawMs == 0 ? 0f : Math.Clamp((now - _drawMs) / 1000f, 0f, 0.1f);
        _drawMs = now;
        float ease = 1f - MathF.Exp(-StackEaseRate * dt);

        Live[] snapshot;
        lock (_gate)
        {
            _live.RemoveAll(n => now - n.BornMs >= n.LifeMs);
            if (_live.Count == 0) return;
            snapshot = [.. _live];
        }

        string wanted;
        lock (_gate) wanted = _wantedFont;
        if (!string.Equals(wanted, _requestedFont, StringComparison.OrdinalIgnoreCase))
        {
            _requestedFont = wanted;
            ReloadFont(ctx.Game.Overlay, wanted);
        }

        // The pushed font size is scaled by the overlay's UI scale; divide it out so sizes are in screen pixels.
        float uiUnit = ui.Scale > 1 ? 1f / ui.Scale : 1f;
        bool custom = _font.IsValid;
        float baseScale = (custom ? 1f : FallbackScale) * uiUnit;
        ui.BeginScreenDraw(OverlayDrawLayer.Foreground);
        try
        {
            if (custom) ui.PushFont(_font, FontPx);
            try
            {
                // Stacking: a new number on a monster pushes every older, already laid-out number of that monster up.
                foreach (Live n in snapshot)
                {
                    if (n.Laid) continue;
                    n.Height = ui.CalcTextSize(n.Text, baseScale * n.Scale * n.Mul).Y;
                    n.Laid = true;
                    foreach (Live o in snapshot)
                    {
                        if (o != n && o.Laid && o.Target == n.Target) o.TargetOffset += n.Height + StackGapPx;
                    }
                }

                var world = ctx.Game.World;
                var camera = ctx.Game.Camera;
                foreach (Live n in snapshot)
                {
                    n.DrawnOffset += (n.TargetOffset - n.DrawnOffset) * ease;

                    if (!n.HasPos)
                    {
                        WorldPosition3D? pos = world.GetEntityPosition(n.Target);
                        if (pos is null) { Forget(n); continue; } // the monster is gone and was never placed
                        n.Pos = pos.Value;
                        n.HasPos = true;
                    }
                    if (!camera.TryWorldToScreen(n.Pos, out float sx, out float sy)) continue;

                    long age = now - n.BornMs;
                    float t = Math.Clamp(age / (float)n.LifeMs, 0f, 1f);
                    float s = baseScale * n.Scale * n.Mul * PopOf(age);
                    byte a = (byte)Math.Clamp(255f * n.Alpha * Math.Clamp((1f - t) / (1f - FadeStart), 0f, 1f), 0f, 255f);
                    (float dx, float dy) = Motion(n, age, t);

                    float textW = ui.CalcTextSize(n.Text, s).X;
                    float x = sx + dx - textW / 2f;
                    float y = sy - BasePx - n.DrawnOffset + dy;

                    // Shadow, then the outline in 8 directions, then the fill.
                    byte shadowA = (byte)(a * 3 / 5);
                    ui.DrawText(x, y + ShadowPx, OverlayColors.Rgba(0, 0, 0, shadowA), n.Text, s);

                    var outline = n.Crit ? OutlineCrit : OutlineWhite;
                    uint outlineCol = OverlayColors.Rgba(outline.R, outline.G, outline.B, a);
                    float r = OutlinePx;
                    foreach (var (rx, ry) in Ring)
                        ui.DrawText(x + rx * r, y + ry * r, outlineCol, n.Text, s);

                    ui.DrawText(x, y, OverlayColors.Rgba(n.Color.R, n.Color.G, n.Color.B, a), n.Text, s);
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

    /// <summary>Spawn pop: 1.25x at birth, easing to 1x over 120 ms.</summary>
    static float PopOf(long ageMs)
    {
        float k = Math.Clamp(ageMs / PopMs, 0f, 1f);
        float e = 1f - (1f - k) * (1f - k) * (1f - k);
        return PopFrom - (PopFrom - 1f) * e;
    }

    /// <summary>Offset from the stack point by damage type. dy is down-positive; the rise is in here too.</summary>
    static (float Dx, float Dy) Motion(Live n, long age, float t)
    {
        float rise = -RisePx * t;
        switch (n.Type)
        {
            case 1: // fire: gentle sway while rising
                return (6f * MathF.Sin(age * 0.0094f + n.Sway), rise);
            case 2: // cold: rises slower
                return (0f, -RisePx * 0.5f * t);
            case 3: // lightning: quick zigzag in the first 300 ms
                if (age < 300)
                {
                    float dir = (age / 60) % 2 == 0 ? 1f : -1f;
                    return (dir * 8f * (1f - age / 300f), rise);
                }
                return (0f, rise);
            case 4: // chaos: drips downwards over the last 30% of its life
                float sink = t > 0.7f ? 18f * (t - 0.7f) / 0.3f : 0f;
                return (0f, rise + sink);
            default: // physical: a small throw in a random direction that settles
                float k = Math.Clamp(age / 250f, 0f, 1f);
                float left = (1f - k) * (1f - k);
                return (n.ThrowX * left, n.ThrowY * left + rise);
        }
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
