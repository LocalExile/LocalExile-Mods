using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using GameServer.Modding;

namespace LocalExile.Mods.CharEditor;

/// <summary>
/// The editor's loopback web server (the plumbing of gm-web): one request per connection, a Host that is not our own
/// address is refused (DNS rebinding), and so is a write whose Origin is another site, so a page the player visits cannot
/// edit the character.
/// </summary>
sealed class WebServer : IDisposable
{
    readonly IModContext _mod;
    readonly int _port;
    readonly TcpListener _listener;
    readonly CancellationTokenSource _stopping = new();

    WebServer(IModContext mod, int port, TcpListener listener)
    {
        _mod = mod;
        _port = port;
        _listener = listener;
    }

    public static WebServer? Start(IModContext mod, int port)
    {
        var listener = new TcpListener(IPAddress.Loopback, port);
        try { listener.Start(); }
        catch (SocketException e)
        {
            mod.Log($"cannot listen on 127.0.0.1:{port}: {e.Message}");
            return null;
        }
        var server = new WebServer(mod, port, listener);
        _ = Task.Run(server.Serve);
        return server;
    }

    public void Dispose()
    {
        _stopping.Cancel();
        // Freed now, not when the accept loop next wakes: a reload's new instance binds the same port right away.
        _listener.Stop();
    }

    async Task Serve()
    {
        Console.WriteLine($"[char-editor] the character editor is at http://127.0.0.1:{_port}/");
        var cancelled = _stopping.Token;
        while (!cancelled.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await _listener.AcceptTcpClientAsync(cancelled); }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (SocketException) when (!cancelled.IsCancellationRequested) { continue; }
            catch (SocketException) { break; }
            _ = Task.Run(() => Answer(client), cancelled);
        }
    }

    async Task Answer(TcpClient client)
    {
        try
        {
            client.ReceiveTimeout = 5000;
            client.SendTimeout = 30000;
            var stream = client.GetStream();
            string? request = await ReadRequest(stream);
            if (request is null) return;
            string[] head = request.Split("\r\n");
            string[] requestLine = head[0].Split(' ');
            if (requestLine.Length < 2) { await Write(stream, 400, "text/plain", "bad request"u8.ToArray()); return; }
            string method = requestLine[0], path = requestLine[1].Split('?')[0];
            string? host = Header(head, "Host"), origin = Header(head, "Origin");
            string own = $"127.0.0.1:{_port}", alias = $"localhost:{_port}";
            if (host is null || host != own && host != alias
                || method != "GET" && origin is not null && origin != "http://" + own && origin != "http://" + alias)
            { await Write(stream, 403, "text/plain", "forbidden"u8.ToArray()); return; }
            string body = BodyAfter(request);
            var (status, type, bytes) = await Route(method, path, body);
            await Write(stream, status, type, bytes);
        }
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException) { }
        catch (Exception e) { _mod.Log("request failed: " + e); }
        finally { try { client.Close(); } catch (SocketException) { } }
    }

    const string JsonType = "application/json; charset=utf-8";

    async Task<(int Status, string Type, byte[] Body)> Route(string method, string path, string body)
    {
        switch (method, path)
        {
            case ("GET", "/" or "/index.html"):
                string page = Path.Combine(_mod.Folder, "editor.html");
                return File.Exists(page)
                    ? (200, "text/html; charset=utf-8", await File.ReadAllBytesAsync(page))
                    : (404, "text/plain; charset=utf-8", "editor.html is missing"u8.ToArray());
            case ("GET", "/ping"):
                return (200, JsonType, Json(new { ok = true, character = OnlinePlayer()?.Character.Name,
                    icons = Directory.Exists(IconFolder) && Directory.EnumerateFiles(IconFolder, "*.png").Any() }));
            case ("GET", "/character"):
                return OnlinePlayer() is { } player
                    ? (200, JsonType, JsonSerializer.SerializeToUtf8Bytes(CharacterView.Of(player)))
                    : (200, JsonType, Json(new { online = false }));
            case ("GET", "/catalog"):
                return (200, JsonType, await CatalogView.For(OnlinePlayer() is { } p && LeagueFor(p).HardMode));
            case ("GET", _) when path.StartsWith("/icon/", StringComparison.Ordinal):
                return await Icon(path["/icon/".Length..]);
            case ("POST", "/icons/extract"):
                return (200, JsonType, Json(StartIconExtraction()));
            case ("GET", "/icons/status"):
                return (200, JsonType, Json(IconStatus()));
            case ("POST", "/item"):
                return await Edit<CharacterEdits.PutRequest>(body, CharacterEdits.Put);
            case ("DELETE", "/item"):
                return await Edit<CharacterEdits.DeleteRequest>(body, CharacterEdits.Delete);
            default:
                return (404, "text/plain", "not found"u8.ToArray());
        }
    }

    internal static byte[] Json(object value) => JsonSerializer.SerializeToUtf8Bytes(value);

    /// <summary>Where tools/IconExtractor writes the item art: data/char-editor/icons/&lt;HASH16&gt;.png.</summary>
    internal static string IconFolder => Path.Combine(Environment.CurrentDirectory, "data", "char-editor", "icons");

    static async Task<(int Status, string Type, byte[] Body)> Icon(string name)
    {
        // Only "<number>.png": nothing else of the disk is served.
        if (!name.EndsWith(".png", StringComparison.Ordinal) || !ushort.TryParse(name[..^4], out ushort art))
            return (404, "text/plain", "not found"u8.ToArray());
        string file = Path.Combine(IconFolder, $"{art}.png");
        return File.Exists(file) ? (200, PngType, await File.ReadAllBytesAsync(file)) : (404, "text/plain", "no icon"u8.ToArray());
    }

    const string PngType = "image/png";

    // The "Extract icons" button: the item art read from the player's own client into data/char-editor/icons, in the
    // background, one run at a time (tools/IconExtractor runs the same code). Read only: the client is never written.
    static IconExtractor.IconExtraction? _extraction;
    static readonly Lock ExtractionLock = new();

    static object StartIconExtraction()
    {
        lock (ExtractionLock)
        {
            if (_extraction is { Done: false }) return IconStatus();
            var run = _extraction = new IconExtractor.IconExtraction();
            string client = Environment.GetEnvironmentVariable("Game_CLIENT_FOLDER") is { Length: > 0 } folder ? folder : "Client";
            _ = Task.Run(() => run.Run(client, Path.Combine("data", "client.db"), IconFolder,
                Path.Combine("Tools", "ooz", "ooz_worker.mjs"), Environment.GetEnvironmentVariable("POE_NODE") ?? "node"));
            return IconStatus();
        }
    }

    static object IconStatus()
    {
        var run = _extraction;
        bool any = Directory.Exists(IconFolder) && Directory.EnumerateFiles(IconFolder, "*.png").Any();
        return run is null
            ? new { running = false, icons = any }
            : new
            {
                running = !run.Done, icons = any, total = run.Total, done = run.Written + run.Existing + run.Missing + run.Undecoded,
                written = run.Written, error = run.Error, seconds = Math.Round(run.Clock.Elapsed.TotalSeconds),
            };
    }

    /// <summary>A write: the request body as <typeparamref name="T"/>, run on the player in game.</summary>
    static async Task<(int Status, string Type, byte[] Body)> Edit<T>(string body, Func<Player, T, Task<CharacterEdits.Result>> run)
    {
        T? request;
        try { request = JsonSerializer.Deserialize<T>(body, CharacterView.WebJson); }
        catch (JsonException e) { return (400, JsonType, Json(new CharacterEdits.Result(false, "Not a request: " + e.Message))); }
        if (request is null) return (400, JsonType, Json(new CharacterEdits.Result(false, "Empty request")));
        if (OnlinePlayer() is not { } player) return (503, JsonType, Json(new CharacterEdits.Result(false, "No character in game")));
        var result = await run(player, request);
        return (result.Ok ? 200 : 409, JsonType, JsonSerializer.SerializeToUtf8Bytes(result, CharacterView.WebJson));
    }

    /// <summary>The player in game: the first connection that is in an area and not leaving it.</summary>
    internal static Player? OnlinePlayer()
    {
        foreach (var player in Program.InGame.Keys)
            if (!player.Closed && !player.LeavingArea && player.Commands is not null)
                return player;
        return null;
    }

    // ---- plumbing (gm-web) ---------------------------------------------------------------------------------------

    static async Task<string?> ReadRequest(NetworkStream stream)
    {
        var received = new List<byte>(4096);
        var buffer = new byte[8192];
        int headerEnd;
        while ((headerEnd = IndexOf(received, "\r\n\r\n"u8)) < 0)
        {
            int read = await stream.ReadAsync(buffer);
            if (read == 0) return null;
            received.AddRange(buffer.AsSpan(0, read));
            if (received.Count > 1 << 20) return null;
        }
        int contentLength = 0;
        string head = Encoding.UTF8.GetString(received.Take(headerEnd).ToArray());
        foreach (string line in head.Split("\r\n"))
            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(line["Content-Length:".Length..].Trim(), out int length))
                contentLength = length;
        if (contentLength > 4 << 20) return null;
        while (received.Count < headerEnd + 4 + contentLength)
        {
            int read = await stream.ReadAsync(buffer);
            if (read == 0) return null;
            received.AddRange(buffer.AsSpan(0, read));
        }
        return Encoding.UTF8.GetString(received.Take(headerEnd + 4 + contentLength).ToArray());
    }

    static string? Header(string[] head, string name)
    {
        foreach (string line in head.Skip(1))
        {
            if (line.Length == 0) break;
            int colon = line.IndexOf(':');
            if (colon > 0 && line[..colon].Trim().Equals(name, StringComparison.OrdinalIgnoreCase)) return line[(colon + 1)..].Trim();
        }
        return null;
    }

    static string BodyAfter(string request)
    {
        int start = request.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        return start < 0 ? "" : request[(start + 4)..];
    }

    static int IndexOf(List<byte> haystack, ReadOnlySpan<byte> needle)
    {
        for (int i = 0; i <= haystack.Count - needle.Length; i++)
        {
            bool match = true;
            for (int j = 0; j < needle.Length && match; j++) match = haystack[i + j] == needle[j];
            if (match) return i;
        }
        return -1;
    }

    static async Task Write(NetworkStream stream, int status, string type, byte[] body)
    {
        string reason = status switch { 200 => "OK", 400 => "Bad Request", 403 => "Forbidden", 404 => "Not Found", 409 => "Conflict", 503 => "Service Unavailable", _ => "Error" };
        string head = $"HTTP/1.1 {status} {reason}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\n" +
            (type == PngType ? "Cache-Control: max-age=86400\r\n" : "Cache-Control: no-store\r\n") + "Connection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head));
        await stream.WriteAsync(body);
        await stream.FlushAsync();
    }
}
