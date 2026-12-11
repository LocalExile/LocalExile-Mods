using System.Security.Cryptography;
using System.Text;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using LocalExile.Mods.SpectreManager.Client.Preview;

namespace LocalExile.Mods.SpectreManager.Client;

/// <summary>
/// Idle-loop previews for the cards. Each model is drawn once, on a background thread, from the player's own game
/// files, and kept on disk (cache/previews/&lt;key&gt;/f_NN.dds); a ready preview is served to the game as virtual
/// textures. The game only reads a texture named in the markup when the window is built, so the window rebuilds
/// when a preview of the page it shows becomes ready (<see cref="Ready"/>).
/// </summary>
sealed class PreviewCache : IDisposable
{
    public const int Size = 128, FrameCount = 16;
    const string Version = "1"; // bump when the drawing changes: old caches are then redrawn
    const string VirtualDir = "Art/2DArt/Mods/SpectreManager/Preview/";
    const string FailedMarker = "failed.txt";

    readonly IClientContext _ctx;
    readonly Action<Action> _onGameThread;
    readonly string _root;
    // Game thread only.
    readonly Dictionary<string, int> _ready = []; // key -> frames served (0: this model has no preview)
    readonly HashSet<string> _pending = [];
    readonly List<IDisposable> _files = [];
    // Worker queue.
    readonly object _gate = new();
    readonly Queue<(string Key, string Model)> _queue = new();
    bool _working;
    bool _noDecoderLogged; // worker only
    volatile bool _disposed;

    /// <summary>Raised on the game thread when a model's preview is ready (or known to be missing).</summary>
    public event Action<string>? Ready;

    public PreviewCache(IClientContext ctx, Action<Action> onGameThread)
    {
        _ctx = ctx;
        _onGameThread = onGameThread;
        _root = Path.Combine(ctx.ModDirectory, "cache", "previews");
    }

    public static string Key(string model) =>
        Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes($"{Version}|{Size}|{FrameCount}|{model.ToLowerInvariant()}")))[..16].ToLowerInvariant();

    public static string FramePath(string key, int frame) => $"{VirtualDir}{key}/f_{frame:D2}.dds";

    /// <summary>Game thread: the frames ready for this model (0 while drawing or when it has none); starts drawing it.</summary>
    public int Frames(string model)
    {
        if (_disposed || model.Length == 0) return 0;
        string key = Key(model);
        if (_ready.TryGetValue(key, out int n)) return n;
        if (_pending.Add(key))
        {
            lock (_gate)
            {
                _queue.Enqueue((key, model));
                if (!_working) { _working = true; _ = Task.Run(Work); }
            }
        }
        return 0;
    }

    void Work()
    {
        while (!_disposed)
        {
            (string Key, string Model) job;
            lock (_gate)
            {
                if (!_queue.TryDequeue(out job)) { _working = false; return; }
            }
            List<(byte[] Dds, byte[] Header)> frames;
            try { frames = Load(job.Key, job.Model); }
            catch (Exception e)
            {
                _ctx.Logger.Warn($"Preview of {job.Model} failed: {e.Message}");
                frames = [];
            }
            _onGameThread(() => Serve(job.Key, frames));
        }
    }

    /// <summary>Worker: the cached frames, drawing them first when this model has never been drawn.</summary>
    List<(byte[] Dds, byte[] Header)> Load(string key, string model)
    {
        string dir = Path.Combine(_root, key);
        if (File.Exists(Path.Combine(dir, FailedMarker))) return [];
        var frames = ReadCached(dir);
        if (frames.Count > 0) return frames;

        // Animation tracks are Oodle-packed: without the game's decoder nothing new is drawn (and nothing marked failed).
        IFileOverlayService gameFiles = _ctx.Game.Files;
        if (!gameFiles.CanDecompressOodle())
        {
            if (!_noDecoderLogged)
            {
                _noDecoderLogged = true;
                _ctx.Logger.Warn("Previews: the game's decompressor is unavailable through the client extender (missing, or turned off after an error); new cards show no picture.");
            }
            return [];
        }

        long start = Environment.TickCount64;
        var log = new List<string>();
        List<Image> images;
        try
        {
            var files = new GameFiles(gameFiles.ReadStockGameFile, (packed, output) =>
            {
                try { gameFiles.DecompressOodle(packed, output); }
                catch (Exception e) when (e is InvalidOperationException or NotSupportedException) { throw new DecoderUnavailable(e); }
            });
            images = MonsterRenderer.Render(files, model, Size, FrameCount, log);
        }
        catch (DecoderUnavailable e)
        {
            // The decoder faulted (LECE then turns it off) or had no memory: not this model's fault, try again next start.
            _ctx.Logger.Warn($"Preview of {model} could not be drawn: {e.Message}");
            return [];
        }
        catch (Exception e)
        {
            // Some models use parts the renderer does not read: remember it, a card without a picture is fine.
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, FailedMarker), $"{model}\n{e}\n{string.Join('\n', log)}\n");
            _ctx.Logger.Warn($"Preview of {model} could not be drawn: {e.Message}");
            return [];
        }

        string temp = dir + ".tmp";
        if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
        Directory.CreateDirectory(temp);
        for (int f = 0; f < images.Count; f++)
        {
            var (dds, header) = DdsWriter.Write(images[f]);
            File.WriteAllBytes(Path.Combine(temp, $"f_{f:D2}.dds"), dds);
            File.WriteAllBytes(Path.Combine(temp, $"f_{f:D2}.dds.header"), header);
        }
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        Directory.Move(temp, dir); // a half-written cache never looks complete
        _ctx.Logger.Info($"Preview of {model}: {images.Count} frame(s) in {Environment.TickCount64 - start} ms.");
        return ReadCached(dir);
    }

    static List<(byte[] Dds, byte[] Header)> ReadCached(string dir)
    {
        var frames = new List<(byte[], byte[])>();
        for (int f = 0; f < FrameCount; f++)
        {
            string dds = Path.Combine(dir, $"f_{f:D2}.dds");
            if (!File.Exists(dds) || !File.Exists(dds + ".header")) break;
            frames.Add((File.ReadAllBytes(dds), File.ReadAllBytes(dds + ".header")));
        }
        return frames;
    }

    void Serve(string key, List<(byte[] Dds, byte[] Header)> frames)
    {
        if (_disposed) return;
        _pending.Remove(key);
        for (int f = 0; f < frames.Count; f++)
        {
            string path = FramePath(key, f);
            _files.Add(_ctx.Game.Files.RegisterVirtualFile(path, frames[f].Dds, priority: 60));
            _files.Add(_ctx.Game.Files.RegisterVirtualFile(path + ".header", frames[f].Header, priority: 60));
        }
        _ready[key] = frames.Count;
        Ready?.Invoke(key);
    }

    public void Dispose()
    {
        _disposed = true;
        foreach (var file in _files) file.Dispose();
        _files.Clear();
        _ready.Clear();
        _pending.Clear();
    }
}

/// <summary>The game's decoder could not run (faulted or out of memory): the model itself is fine.</summary>
sealed class DecoderUnavailable(Exception inner) : Exception(inner.Message, inner);
