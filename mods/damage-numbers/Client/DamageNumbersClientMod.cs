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
/// LECE client plugin for <c>damage-numbers</c>: the glue. It takes each batch from the server, keeps the numbers in the
/// style the batch asks for (<see cref="RollingLayout"/> or <see cref="SimpleLayout"/>) and draws them every frame, also
/// while the overlay is hidden. The parts (<see cref="NumberStyle"/>, <see cref="Stamps"/>, <see cref="KillBursts"/>) are
/// switched by the display options.
/// </summary>
public sealed class DamageNumbersClientMod : IClientMod
{
    const float FontPx = 18f;             // pixel size of the pushed font: a normal total is about 18 px high on screen
    const float DefaultFontPx = 13f;     // assumed pixel size of the default font (no PushFont), for the fallback
    const float FallbackScale = FontPx / DefaultFontPx;
    const float FontLoadPx = 48f;
    const string FrizPath = "Art/2DArt/Fonts/FrizQuadrataITC.ttf";
    const string FontinPath = "Art/2DArt/Fonts/Fontin-SmallCaps.ttf";

    readonly object _gate = new();
    readonly List<RollingLayout.Entry> _entries = [];
    readonly List<SimpleLayout.Floater> _floaters = [];
    readonly Dictionary<uint, WorldPosition3D> _anchors = [];   // last known world position of each monster
    readonly Random _rng = new();
    IClientContext? _context;
    float _scale = 1f;                   // from the last batch; the local setting until one arrives
    DisplayOptions _options = DisplayOptions.Defaults;   // from the last batch
    string _wantedFont = "friz";         // from the last batch; the local setting until one arrives
    string _requestedFont = "friz";
    OverlayFontHandle _font;
    string _fontName = "default";
    bool _unloading;
    long _drawMs;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _unloading = false;
        DamageNumbersClientSettings settings = context.Settings.Load<DamageNumbersClientSettings>();
        _scale = (float)Math.Clamp(settings.Scale, 0.25, 3.0);
        _wantedFont = settings.Font;
        _requestedFont = settings.Font;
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
        lock (_gate)
        {
            _entries.Clear();
            _floaters.Clear();
            _anchors.Clear();
        }
        _context = null;
    }

    void OnAreaLeft(string _)
    {
        lock (_gate)
        {
            _entries.Clear();
            _floaters.Clear();
            _anchors.Clear();
        }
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

    // Network thread: only folds the numbers into the monsters' totals or number lists. Positions are read in Draw.
    void OnBatch(DamageNumbersBatch batch)
    {
        if (_unloading || batch?.Numbers is null) return;
        long now = Environment.TickCount64;
        lock (_gate)
        {
            _scale = (float)Math.Clamp(batch.Scale, 0.25, 3.0);
            _options = batch.Display ?? DisplayOptions.Defaults;
            if (!string.IsNullOrEmpty(batch.Font)) _wantedFont = batch.Font;
            bool simple = SimpleLayout.IsSimple(_options);
            foreach (DamageNumber n in batch.Numbers)
            {
                if (simple) SimpleLayout.Add(_floaters, _options, n, now, _rng);
                else RollingLayout.Fold(_entries, _options, n, now, _rng);
            }
            while (_entries.Count > RollingLayout.MaxEntries) _entries.RemoveAt(0);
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
        float countK = 1f - MathF.Exp(-dt / 0.05f);
        var world = ctx.Game.World;
        var camera = ctx.Game.Camera;

        // Screen position of a monster: its world position now, or the last one seen (the monster may have died).
        (bool Ok, float X, float Y) Locate(uint target)
        {
            WorldPosition3D? pos = world.GetEntityPosition(target);
            WorldPosition3D p;
            if (pos.HasValue)
            {
                p = pos.Value;
                _anchors[target] = p;
            }
            else if (!_anchors.TryGetValue(target, out p))
            {
                return (false, 0f, 0f);
            }
            return camera.TryWorldToScreen(p, out float sx, out float sy) ? (true, sx, sy) : (false, 0f, 0f);
        }

        lock (_gate)
        {
            if (_entries.Count == 0 && _floaters.Count == 0) return;
            DisplayOptions o = _options;
            float unit = baseScale * _scale;
            foreach (RollingLayout.Entry e in _entries) RollingLayout.Advance(e, o, now, countK);
            _entries.RemoveAll(e => e.Finished && now - e.FinishMs >= RollingLayout.LingerMs && e.Stamped.Count == 0 && e.Shards.Count == 0);
            SimpleLayout.Expire(_floaters, now);

            ui.BeginScreenDraw(OverlayDrawLayer.Foreground);
            try
            {
                if (custom) ui.PushFont(_font, FontPx);
                try
                {
                    foreach (RollingLayout.Entry e in _entries)
                    {
                        var p = Locate(e.Target);
                        if (p.Ok) RollingLayout.Draw(ui, o, e, p.X, p.Y, now, unit);
                    }
                    SimpleLayout.Draw(ui, o, _floaters, now, unit, countK, Locate);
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
}
