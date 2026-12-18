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
/// LECE client plugin for <c>damage-numbers</c>. Each monster you hit shows one rolling total of your hits, with its
/// damage over time as a smaller number under it. The total pulses on every hit, counts up, and grows and reddens with
/// its share of the monster's maximum life. Big or critical hits stamp in above it, a killing blow bursts it into
/// shards, and when the hits stop it pops and floats away. Drawn every frame, also while the overlay is hidden.
/// </summary>
public sealed class DamageNumbersClientMod : IClientMod
{
    const int MaxEntries = 60;
    const long IdleMs = 600;            // no hit or tick on a monster for this long: its totals pop
    const long LingerMs = 600;          // a popped or killed monster's entry lives this long for its last animation
    const long PulseMs = 120;
    const float PulseScale = 1.15f;
    const long PopMs = 120;             // the pop scales up 1.2x and back within this
    const float PopScale = 1.2f;
    const long PopFadeMs = 500;
    const float PopRisePx = 30f;
    const long BurstMs = 150;           // a killing blow grows the total, then it is gone into the shards
    const int ShardCount = 7;
    const long ShardMs = 500;
    const float Gravity = 420f;         // screen px per second squared
    const long OverkillMs = 600;
    const float CountTauS = 0.05f;      // the count-up reaches a new total in about 150 ms
    const double CritShare = 0.15;      // a single hit this share of the pool stamps in, like a crit
    const long StampMs = 900;
    const long StampFadeFromMs = 600;
    const long StampFlashMs = 80;
    const float StampSettleMs = 220f;
    const float StampStartScale = 2.2f;
    const float StampOvershoot = 0.9f;
    const float StampSettle = 1.3f;
    const float DotScale = 0.6f;        // the damage over time number, relative to the total
    const float BasePx = 60f;           // above the monster's world position
    const float ShadowPx = 1.5f;        // screen pixels
    const float OutlinePx = 2f;         // screen pixels: the outline is always the dark side of the colour
    const float FontPx = 18f;           // pixel size of the pushed font: a normal total is about 18 px high on screen
    const float DefaultFontPx = 13f;    // assumed pixel size of the default font (no PushFont), for the fallback
    const float FallbackScale = FontPx / DefaultFontPx;
    const float FontLoadPx = 48f;
    const string FrizPath = "Art/2DArt/Fonts/FrizQuadrataITC.ttf";
    const string FontinPath = "Art/2DArt/Fonts/Fontin-SmallCaps.ttf";

    // Colour by share of the monster's maximum life (pool): white below 5%, then pale yellow, orange, red-orange.
    static readonly (double Share, (byte R, byte G, byte B) Col)[] Ramp =
    [
        (0.05, (255, 255, 255)),
        (0.10, (255, 240, 140)),
        (0.25, (255, 150, 40)),
        (0.50, (255, 80, 30)),
    ];

    // Damage type tints, by DamageNumbersProtocol.Types index. The outline takes a dark version of it; physical has none.
    static readonly (byte R, byte G, byte B)[] TypeTints =
    [
        (0, 0, 0),
        (255, 60, 40),
        (80, 140, 255),
        (255, 220, 60),
        (170, 80, 255),
    ];
    static readonly (byte R, byte G, byte B) DotFill = (175, 175, 175);
    static readonly (byte R, byte G, byte B) StampFill = (255, 245, 205);
    static readonly (byte R, byte G, byte B) StampOutline = (110, 70, 10);
    static readonly (byte R, byte G, byte B) Black = (0, 0, 0);
    static readonly (float X, float Y)[] Ring =
    [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (0.707f, 0.707f), (-0.707f, 0.707f), (0.707f, -0.707f), (-0.707f, -0.707f),
    ];

    /// <summary>The rolling total of one monster, with its damage over time and its crit stamps and shards.</summary>
    sealed class Entry
    {
        public uint Target;
        public bool HasPos;
        public WorldPosition3D Pos;
        public bool Gone;
        public long Sum;              // hits so far
        public float Shown;           // counts up to Sum
        public long Pool;             // target maximum life plus energy shield
        public int Type;              // damage type of the last hit
        public long PulseMs;          // last hit
        public long LastEventMs;      // last hit or tick
        public long Dot;
        public float DotShown;
        public int DotType;
        public bool Finished;         // no hits for IdleMs (popping), or killed
        public long FinishMs;
        public bool Killed;
        public long KillMs;
        public long Overkill;
        public readonly List<Stamp> Stamps = [];
        public readonly List<Shard> Shards = [];
    }

    sealed class Stamp
    {
        public long Amount;
        public long BornMs;
    }

    sealed class Shard
    {
        public float Vx, Vy;
        public long BornMs;
        public string Text = string.Empty;
        public double Share;
        public int Type;
    }

    readonly object _gate = new();
    readonly List<Entry> _entries = [];
    readonly Random _rng = new();
    IClientContext? _context;
    DamageNumbersClientSettings _settings = new();
    float _scale = 1f;            // from the last batch; the local setting until one arrives
    string _wantedFont = "friz";  // from the last batch; the local setting until one arrives
    string _requestedFont = "friz";
    double _minPercent;           // from the last batch
    bool _showRolling = true;     // from the last batch
    OverlayFontHandle _font;
    string _fontName = "default";
    bool _unloading;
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
        lock (_gate) _entries.Clear();
        _context = null;
    }

    void OnAreaLeft(string _)
    {
        lock (_gate) _entries.Clear();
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

    // Network thread: only folds the numbers into the monsters' totals. Positions are read on the game thread in Draw.
    void OnBatch(DamageNumbersBatch batch)
    {
        if (_unloading || batch?.Numbers is null) return;
        long now = Environment.TickCount64;
        lock (_gate)
        {
            _scale = (float)Math.Clamp(batch.Scale, 0.25, 3.0);
            _minPercent = Math.Clamp(batch.MinPercent, 0, 100);
            _showRolling = batch.ShowRollingTotal;
            if (!string.IsNullOrEmpty(batch.Font)) _wantedFont = batch.Font;
            foreach (DamageNumber n in batch.Numbers)
            {
                Entry? e = Active(n.TargetId);
                if (e is null)
                {
                    e = new Entry { Target = n.TargetId };
                    _entries.Add(e);
                }
                e.LastEventMs = now;
                e.Pool = Math.Max(e.Pool, n.Pool);
                if (n.Dot)
                {
                    e.Dot += n.Amount;
                    e.DotType = ClampType(n.Type);
                }
                else
                {
                    e.Sum += n.Amount;
                    e.Type = ClampType(n.Type);
                    e.PulseMs = now;
                    double share = e.Pool > 0 ? (double)n.Amount / e.Pool : 0;
                    if ((n.Crit || share >= CritShare) && share * 100 >= _minPercent)
                        e.Stamps.Add(new Stamp { Amount = n.Amount, BornMs = now });
                }
                if (n.Killing && !e.Killed) Kill(e, n.Overkill, now);
            }
            while (_entries.Count > MaxEntries) _entries.RemoveAt(0);
        }
    }

    /// <summary>The monster's live total: the newest entry for it that has not popped or been killed. Under the gate.</summary>
    Entry? Active(uint target)
    {
        for (int i = _entries.Count - 1; i >= 0; i--)
            if (_entries[i].Target == target && !_entries[i].Finished) return _entries[i];
        return null;
    }

    /// <summary>A killing blow: the total bursts into shards. Under the gate.</summary>
    void Kill(Entry e, long overkill, long now)
    {
        e.Killed = true;
        e.Finished = true;
        e.FinishMs = now;
        e.KillMs = now;
        e.Overkill += overkill;
        double share = e.Pool > 0 ? Math.Min(1.0, e.Sum / (double)e.Pool) : 0;
        string text = Format(e.Sum);
        double start = _rng.NextDouble() * Math.PI * 2;
        for (int i = 0; i < ShardCount; i++)
        {
            double angle = start + i * Math.PI * 2 / ShardCount + (_rng.NextDouble() - 0.5) * 0.4;
            double speed = 80 + _rng.NextDouble() * 60;
            e.Shards.Add(new Shard
            {
                Vx = (float)(Math.Cos(angle) * speed),
                Vy = (float)(Math.Sin(angle) * speed - 60),
                BornMs = now,
                Text = text,
                Share = share,
                Type = e.Type,
            });
        }
    }

    void Draw(IOverlayDraw ui)
    {
        if (_unloading || _context is not { } ctx) return;
        long now = Environment.TickCount64;
        float dt = _drawMs == 0 ? 0f : Math.Clamp((now - _drawMs) / 1000f, 0f, 0.1f);
        _drawMs = now;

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
        float countK = 1f - MathF.Exp(-dt / CountTauS);
        var world = ctx.Game.World;
        var camera = ctx.Game.Camera;

        lock (_gate)
        {
            if (_entries.Count == 0) return;
            float unit = baseScale * _scale;
            foreach (Entry e in _entries) Advance(e, now, countK);
            _entries.RemoveAll(e => e.Gone || (e.Finished && now - e.FinishMs >= LingerMs && e.Stamps.Count == 0 && e.Shards.Count == 0));

            ui.BeginScreenDraw(OverlayDrawLayer.Foreground);
            try
            {
                if (custom) ui.PushFont(_font, FontPx);
                try
                {
                    foreach (Entry e in _entries)
                    {
                        if (!e.HasPos)
                        {
                            WorldPosition3D? pos = world.GetEntityPosition(e.Target);
                            if (pos is null) { e.Gone = true; continue; } // the monster is gone and was never placed
                            e.Pos = pos.Value;
                            e.HasPos = true;
                        }
                        if (!camera.TryWorldToScreen(e.Pos, out float sx, out float sy)) continue;
                        DrawEntry(ui, e, sx, sy, now, unit);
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
    }

    /// <summary>Time-based state of an entry: idle pop, count-up towards the sums, and expiry of stamps and shards.</summary>
    static void Advance(Entry e, long now, float countK)
    {
        if (!e.Finished && now - e.LastEventMs >= IdleMs)
        {
            e.Finished = true;
            e.FinishMs = now;
        }
        e.Shown += ((float)e.Sum - e.Shown) * countK;
        if (MathF.Abs(e.Shown - e.Sum) < 0.5f) e.Shown = e.Sum;
        e.DotShown += ((float)e.Dot - e.DotShown) * countK;
        if (MathF.Abs(e.DotShown - e.Dot) < 0.5f) e.DotShown = e.Dot;
        e.Stamps.RemoveAll(s => now - s.BornMs >= StampMs);
        e.Shards.RemoveAll(s => now - s.BornMs >= ShardMs);
    }

    void DrawEntry(IOverlayDraw ui, Entry e, float sx, float sy, long now, float unit)
    {
        double share = e.Pool > 0 ? Math.Min(1.0, e.Shown / (double)e.Pool) : 0;
        float mainY = sy - BasePx;
        float popUp = 0f, alpha = 1f, popScale = 1f;
        if (e.Finished && !e.Killed)
        {
            long since = now - e.FinishMs;
            float k = Math.Clamp(since / (float)PopFadeMs, 0f, 1f);
            popUp = PopRisePx * (1f - (1f - k) * (1f - k));
            alpha = 1f - k;
            popScale = 1f + (PopScale - 1f) * MathF.Sin(MathF.PI * Math.Clamp(since / (float)PopMs, 0f, 1f));
        }

        float mainH = 0f;
        if (_showRolling && e.Sum > 0)
        {
            float size = unit * SizeOf(share);
            if (e.Killed)
            {
                long age = now - e.KillMs;
                if (age < BurstMs)
                {
                    float k = age / (float)BurstMs;
                    mainH = DrawLabel(ui, sx, mainY, Format((long)Math.Round(e.Shown)), size * (1f + 0.5f * k),
                        ShareColor(share), Dark(TypeTints[ClampType(e.Type)]), 1f - k);
                }
            }
            else
            {
                long since = now - e.PulseMs;
                float pulse = since < PulseMs ? 1f + (PulseScale - 1f) * MathF.Pow(1f - since / (float)PulseMs, 2f) : 1f;
                mainH = DrawLabel(ui, sx, mainY - popUp, Format((long)Math.Round(e.Shown)), size * pulse * popScale,
                    ShareColor(share), Dark(TypeTints[ClampType(e.Type)]), alpha);
            }
        }

        if (_showRolling && e.Dot > 0 && !e.Killed)
        {
            DrawLabel(ui, sx, mainY - popUp + mainH * 0.85f, Format((long)Math.Round(e.DotShown)), unit * DotScale * popScale,
                DotFill, Dark(TypeTints[ClampType(e.DotType)]), alpha);
        }

        if (e.Killed && e.Overkill > 0 && now - e.KillMs < OverkillMs)
        {
            float a = 1f - (now - e.KillMs) / (float)OverkillMs;
            DrawLabel(ui, sx, mainY + 22f * unit, "OVERKILL", unit * 0.5f, (255, 210, 120), Black, a);
        }

        foreach (Shard sh in e.Shards)
        {
            long age = now - sh.BornMs;
            float t = age / 1000f;
            float x = sx + sh.Vx * t;
            float y = mainY + sh.Vy * t + 0.5f * Gravity * t * t;
            float a = 1f - age / (float)ShardMs;
            DrawLabel(ui, x, y, sh.Text, unit * 0.55f * SizeOf(sh.Share), ShareColor(sh.Share), Dark(TypeTints[ClampType(sh.Type)]), a);
        }

        foreach (Stamp st in e.Stamps)
        {
            long age = now - st.BornMs;
            float t = Math.Clamp(age / StampSettleMs, 0f, 1f);
            // Starts at 2.2x, overshoots down to 0.9x, then settles at 1.3x.
            float m = t < 0.6f
                ? StampStartScale - (StampStartScale - StampOvershoot) * EaseOut(t / 0.6f)
                : StampOvershoot + (StampSettle - StampOvershoot) * EaseOut((t - 0.6f) / 0.4f);
            float s = unit * m;
            float a = age < StampFadeFromMs ? 1f : 1f - (age - StampFadeFromMs) / (float)(StampMs - StampFadeFromMs);
            string text = Format(st.Amount);
            var size = ui.CalcTextSize(text, s);
            float y = mainY - popUp - size.Y - 2f;
            DrawLabel(ui, sx, y, text, s, StampFill, StampOutline, a);
            if (age < StampFlashMs)
            {
                byte flash = ToByte(a * (1f - age / (float)StampFlashMs));
                ui.DrawText(sx - size.X / 2f, y, OverlayColors.Rgba(255, 255, 255, flash), text, s);
            }
        }
    }

    /// <summary>Draws a number centred on <paramref name="cx"/>, with a drop shadow and a dark outline. Returns its height.</summary>
    static float DrawLabel(IOverlayDraw ui, float cx, float y, string text, float s,
        (byte R, byte G, byte B) fill, (byte R, byte G, byte B) outline, float alpha)
    {
        var size = ui.CalcTextSize(text, s);
        float x = cx - size.X / 2f;
        byte a = ToByte(alpha);
        ui.DrawText(x + ShadowPx, y + ShadowPx, OverlayColors.Rgba(0, 0, 0, (byte)(a * 3 / 5)), text, s);
        foreach (var (rx, ry) in Ring)
            ui.DrawText(x + rx * OutlinePx, y + ry * OutlinePx, OverlayColors.Rgba(outline.R, outline.G, outline.B, a), text, s);
        ui.DrawText(x, y, OverlayColors.Rgba(fill.R, fill.G, fill.B, a), text, s);
        return size.Y;
    }

    /// <summary>Size of a total by its share of the monster's life: 1x below 5%, growing smoothly to 1.6x at 50%.</summary>
    static float SizeOf(double share)
    {
        double t = Math.Clamp((share - 0.05) / 0.45, 0, 1);
        return (float)(1 + 0.6 * t * t * (3 - 2 * t));
    }

    /// <summary>The colour ramp by share of the monster's life, interpolated between its stops.</summary>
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

    static (byte R, byte G, byte B) Dark((byte R, byte G, byte B) c) =>
        ((byte)(c.R * 0.35f), (byte)(c.G * 0.35f), (byte)(c.B * 0.35f));

    static (byte R, byte G, byte B) Mix((byte R, byte G, byte B) a, (byte R, byte G, byte B) b, float t) =>
        ((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    static float EaseOut(float u)
    {
        float v = 1f - Math.Clamp(u, 0f, 1f);
        return 1f - v * v * v;
    }

    static byte ToByte(float alpha) => (byte)Math.Clamp(255f * alpha, 0f, 255f);

    static int ClampType(int type) => type is >= 0 and <= 4 ? type : 0;

    /// <summary>Under 1000 as a whole number, then 12.4k, then 1.23M.</summary>
    public static string Format(long amount)
    {
        if (amount < 1000) return amount.ToString(CultureInfo.InvariantCulture);
        if (amount < 999_950) return (amount / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "k";
        return (amount / 1_000_000.0).ToString("0.00", CultureInfo.InvariantCulture) + "M";
    }
}
