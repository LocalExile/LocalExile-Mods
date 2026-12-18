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
    const float RisePx = 40f;
    const float BasePx = 60f;   // above the monster's world position
    const float JitterPx = 12f;
    const float BaseFont = 1.0f;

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

    sealed class Live
    {
        public uint Target;
        public string Text = string.Empty;
        public float Scale;
        public (byte R, byte G, byte B) Color;
        public float Alpha;   // 0..1 before the fade
        public float JitterX;
        public long BornMs;
        public bool HasPos;
        public WorldPosition3D Pos;
    }

    readonly object _gate = new();
    readonly List<Live> _live = new();
    readonly Random _rng = new();
    IClientContext? _context;
    DamageNumbersClientSettings _settings = new();
    bool _unloading;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _unloading = false;
        _settings = context.Settings.Load<DamageNumbersClientSettings>();
        IGameServices game = context.Game;
        context.TrackDisposable(context.Net.On<DamageNumbersBatch>(OnBatch));
        game.Lifecycle.AreaLeft += OnAreaLeft;
        context.TrackDisposable(game.Overlay.RegisterRenderer(DamageNumbersProtocol.ModId, Draw, priority: 20, drawWhenHidden: true));
        context.Logger.Info("DamageNumbers client plugin loaded.");
    }

    public void Unload()
    {
        _unloading = true;
        if (_context is { } ctx) ctx.Game.Lifecycle.AreaLeft -= OnAreaLeft;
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
                float mul = n.Crit ? 1.5f : n.Dot ? 0.75f : 1f;
                var color = n.Dot ? Mix(TypeColors[ClampType(n.Type)], DotGrey) : TypeColors[ClampType(n.Type)];
                string text = Format(n.Amount) + (n.Crit ? "!" : string.Empty);
                _live.Add(new Live
                {
                    Target = n.TargetId,
                    Text = text,
                    Scale = BaseFont * scale * mul,
                    Color = color,
                    Alpha = n.Minion ? 0.8f : 1f,
                    JitterX = (float)(_rng.NextDouble() * 2 - 1) * JitterPx,
                    BornMs = now,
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

        ui.BeginScreenDraw(OverlayDrawLayer.Foreground);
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

                float t = (now - n.BornMs) / (float)LifeMs;
                float x = sx + n.JitterX - ui.CalcTextSize(n.Text, n.Scale).X / 2f;
                float y = sy - BasePx - RisePx * t;
                byte alpha = (byte)Math.Clamp(255f * n.Alpha * (1f - t), 0f, 255f);
                ui.DrawText(x, y, OverlayColors.Rgba(n.Color.R, n.Color.G, n.Color.B, alpha), n.Text, n.Scale);
            }
        }
        finally
        {
            ui.EndScreenDraw();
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
