using System.Diagnostics;
using System.Text;
using GameServer.Data.Ggpk;
using Microsoft.Data.Sqlite;

namespace IconExtractor;

/// <summary>
/// The character editor's item art: every ItemVisualIdentity row whose DDSFile is 2D item art, read from the client
/// (standalone Content.ggpk or Steam Bundles2/), decoded and written as &lt;output&gt;/&lt;HASH16&gt;.png, the number an
/// item carries as its VisualIdentity. Read only: the client is never written. An icon already there is skipped, so a
/// second run only fills what is missing. Shared by tools/IconExtractor and the editor's "Extract icons" button; the
/// counters are read while it runs.
/// </summary>
public sealed class IconExtraction
{
    public volatile int Total, Written, Existing, Missing, Undecoded;
    public volatile bool Done;
    public volatile string? Error;
    public readonly Dictionary<string, int> Formats = [];
    public readonly Stopwatch Clock = new();

    /// <param name="client">The client folder (Client/ by default).</param>
    /// <param name="database">data/client.db, for ItemVisualIdentity.</param>
    /// <param name="output">Where the PNGs go.</param>
    /// <param name="oozWorker">The checkout's Tools/ooz/ooz_worker.mjs: the bundles' Oodle decoder through Node.</param>
    /// <param name="node">The Node executable ("node" on the PATH).</param>
    public void Run(string client, string database, string output, string oozWorker, string node, CancellationToken stop = default)
    {
        Clock.Restart();
        try
        {
            if (!File.Exists(database)) throw new FileNotFoundException($"no {database}");
            if (!File.Exists(oozWorker)) throw new FileNotFoundException($"no {oozWorker}: install Node and run npm install in Tools/ooz");
            var rows = new List<(int Hash, string Path)>();
            using (var db = new SqliteConnection($"Data Source={database};Mode=ReadOnly;Pooling=False"))
            {
                db.Open();
                using var query = db.CreateCommand();
                query.CommandText = "SELECT HASH16, DDSFile FROM ItemVisualIdentity WHERE DDSFile LIKE 'Art/2DItems/%'";
                using var reader = query.ExecuteReader();
                while (reader.Read()) rows.Add((reader.GetInt32(0), reader.GetString(1)));
            }
            Total = rows.Count;
            Directory.CreateDirectory(output);
            using var oodle = new PoEDataExtractor.NodeOodleDecoder(node, Path.GetFullPath(oozWorker));
            using var files = GameFileSystem.Open(client, oodle);
            foreach (var (hash, path) in rows.OrderBy(r => r.Path, StringComparer.OrdinalIgnoreCase))
            {
                stop.ThrowIfCancellationRequested();
                string target = Path.Combine(output, $"{hash}.png");
                if (File.Exists(target)) { Existing++; continue; }
                if (Read(files, path, 0) is not { } dds) { Missing++; continue; }
                if (Dds.Decode(dds) is not { } image)
                {
                    Undecoded++;
                    string format = dds.Length >= 132 ? $"{Encoding.ASCII.GetString(dds, 84, 4)}/{BitConverter.ToInt32(dds, 128)}" : "short";
                    lock (Formats) Formats[format] = Formats.GetValueOrDefault(format) + 1;
                    continue;
                }
                // Written beside and renamed: a stop half-way never leaves a broken PNG that a later run would skip.
                File.WriteAllBytes(target + ".tmp", Png.Encode(image));
                File.Move(target + ".tmp", target, overwrite: true);
                Written++;
            }
        }
        catch (Exception e) { Error = e.Message; }
        finally { Clock.Stop(); Done = true; }
    }

    // A file, following the client's "*<path>" redirections (a file that is another file's copy).
    static byte[]? Read(GameFileSystem files, string path, int depth)
    {
        if (depth > 4 || !files.TryReadFile(path, out var data)) return null;
        if (data.Length > 1 && data[0] == (byte)'*')
            return Read(files, Encoding.UTF8.GetString(data, 1, data.Length - 1).Trim('\0', '\r', '\n', ' '), depth + 1);
        return data;
    }
}
