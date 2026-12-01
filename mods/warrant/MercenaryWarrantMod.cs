using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace LocalExile.Mods.MercenaryWarrant;

/// <summary>
/// Builds Mercenary Warrants to order, with a page to pick the build, the skills and their supports.
/// <para>
/// A warrant is a currency item carrying a <c>MercenaryContract</c>: the build's row, a level, two name-word hashes,
/// a flavour-text hash, and for each skill the hashes of the supports socketed into it. That is everything the server
/// reads off one, so a warrant holding any skills you like is a well-formed item rather than a faked one, and the
/// mercenary fights with exactly those skills and those supports.
/// </para>
/// <para>
/// <c>/warrant &lt;build&gt; &lt;level&gt; &lt;first&gt; &lt;second&gt; &lt;flavour&gt; [skill[:support,support]]...</c>
/// builds one from chat; <c>/warrant list build|skill|support|name</c> shows the rows. The page at
/// http://127.0.0.1:6120/ lays the same command out with dropdowns and sends it back here, so nothing has to be typed
/// in the client's chat. Loopback only, refusals for another <c>Host</c>, and a request body that is not a slash
/// command, as the GM Web Tool does.
/// </para>
/// </summary>
public sealed class MercenaryWarrantMod : IMod, IDisposable
{
    const string WarrantBase = "Metadata/Items/MapFragments/MercenaryWarrant";
    const string PageFile = "panel.html";

    /// <summary>The settings (settings.json). The port is one so a second page can run beside the GM Web Tool's 6111.</summary>
    sealed record Choices(int Port);

    Choices choices = new(6120);

    IModContext mod = null!;
    string folder = "";
    CancellationTokenSource? stopping;
    TcpListener? listener;

    public void Load(IModContext context)
    {
        mod = context;
        folder = context.Folder ?? "";
        try { choices = new Choices(Math.Clamp(context.Settings<Choices>().Port, 1024, 65535)); }
        catch { choices = new Choices(6120); }

        GameEvents.Command(context.Manifest.Id, "warrant",
            "/warrant <build> <level> <first> <second> <flavour> [skill[:support,support]]... | /warrant list build|skill|support|name",
            (player, args) => Run(player, args));

        var bound = new TcpListener(IPAddress.Loopback, choices.Port);
        try { bound.Start(); }
        catch (SocketException e)
        {
            context.Log($"warrant page: cannot listen on 127.0.0.1:{choices.Port}: {e.Message}");
            return;
        }
        listener = bound;
        stopping = new CancellationTokenSource();
        var token = stopping.Token;
        context.Log($"warrant page: http://127.0.0.1:{choices.Port}/");
        _ = Task.Run(() => Serve(bound, token));
    }

    public void Dispose()
    {
        stopping?.Cancel();
        stopping = null;
        listener?.Stop();
        listener = null;
    }

    // ---- the command -------------------------------------------------------------------------------------

    static async Task Run(Player player, string[] args)
    {
        if (args.Length >= 1 && args[0].Equals("list", StringComparison.OrdinalIgnoreCase))
        {
            await ListRows(player, args.Length > 1 ? args[1] : "");
            return;
        }

        if (args.Length < 5)
        {
            await player.Commands!.Reply("/warrant <build> <level> <first> <second> <flavour> [skill[:supports]]: /warrant list build shows the rows");
            return;
        }

        if (!int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int buildRow) || Builds() is not { } builds
            || buildRow < 0 || buildRow >= builds.Count)
        {
            await player.Commands!.Reply($"{args[0]} is not a build row: /warrant list build");
            return;
        }
        if (!int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int level) || level is < 1 or > 100)
        {
            await player.Commands!.Reply("the level is 1 to 100");
            return;
        }

        if (Names() is not { } names) { await player.Commands!.Reply("the name wordlists are missing from the game data"); return; }
        if (!int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int firstRow) || firstRow < 0 || firstRow >= names.First.Count)
        {
            await player.Commands!.Reply($"{args[2]} is not a first-name row: /warrant list name");
            return;
        }
        if (!int.TryParse(args[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int secondRow) || secondRow < 0 || secondRow >= names.Second.Count)
        {
            await player.Commands!.Reply($"{args[3]} is not an epithet row: /warrant list name");
            return;
        }
        if (!int.TryParse(args[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int flavourRow) || flavourRow < 0 || flavourRow >= names.Flavour.Count)
        {
            await player.Commands!.Reply($"{args[4]} is not a flavour row: /warrant list name");
            return;
        }

        if (Skills() is not { } skills) { await player.Commands!.Reply("the mercenary skill table is missing from the game data"); return; }
        if (Supports() is not { } supports) { await player.Commands!.Reply("the mercenary support table is missing from the game data"); return; }

        var build = builds[buildRow];
        var picked = new List<(int Skill, List<int> Supports)>();
        if (args.Length > 5)
        {
            for (int i = 5; i < args.Length; i++)
            {
                string raw = args[i];
                int colon = raw.IndexOf(':');
                string head = (colon < 0 ? raw : raw[..colon]).Trim();
                if (!int.TryParse(head, NumberStyles.Integer, CultureInfo.InvariantCulture, out int skillRow) || skillRow < 0 || skillRow >= skills.Count)
                {
                    await player.Commands!.Reply($"{head} is not a skill row: /warrant list skill");
                    return;
                }

                var socketed = new List<int>();
                if (colon >= 0)
                {
                    foreach (string part in raw[(colon + 1)..].Split(','))
                    {
                        string clean = part.Trim();
                        if (clean.Length == 0) continue;
                        if (!int.TryParse(clean, NumberStyles.Integer, CultureInfo.InvariantCulture, out int supportRow) || supportRow < 0 || supportRow >= supports.Count)
                        {
                            await player.Commands!.Reply($"{clean} is not a support row: /warrant list support");
                            return;
                        }
                        if (!socketed.Contains(supportRow)) socketed.Add(supportRow);
                    }
                }
                if (socketed.Count > 5)
                {
                    await player.Commands!.Reply($"{skills[skillRow].Name} takes at most five supports");
                    return;
                }
                picked.Add((skillRow, socketed));
            }
        }
        else
        {
            // nothing named: the build's own always-taken skills, bare, so the warrant still makes a mercenary
            foreach (int row in build.Skills1)
            {
                if (row >= 0 && row < skills.Count) picked.Add((row, new List<int>()));
            }
        }
        if (picked.Count == 0) { await player.Commands!.Reply("name a skill, for example /warrant 0 84 0 0 0 1"); return; }
        if (picked.Count > 12) { await player.Commands!.Reply("a warrant takes at most twelve skills"); return; }

        if (Program.Items.Find(WarrantBase) is not { Supported: true } baseType)
        {
            await player.Commands!.Reply("the Mercenary Warrant base item is missing");
            return;
        }

        var wires = new List<InstanceMercenaries.MercenarySkillWire>();
        foreach (var (skillRow, socketed) in picked)
        {
            wires.Add(new InstanceMercenaries.MercenarySkillWire(skills[skillRow].Hash16,
                [.. socketed.Select(row => supports[row].Hash16)]));
        }

        var record = new InstanceMercenaries.MercenaryBaseRecord(
            build.Hash16, (byte)level, names.First[firstRow].Hash32, names.Second[secondRow].Hash32,
            names.Flavour[flavourRow].Hash16, wires);

        var item = ItemCatalog.Create(baseType) with
        {
            ItemLevel = (byte)level,
            Identified = true,
            MercenaryContract = new MercenaryContractData(record),
        };

        // the game writes a mercenary's name as "Draxia, the Anxious": the epithet carries its own comma
        string who = names.First[firstRow].Text + ", " + names.Second[secondRow].Text;
        await Give(player, item, $"{who} - {build.Name}, level {level}, {picked.Count} skill(s)");
    }

    static async Task ListRows(Player player, string what)
    {
        what = what.Trim().ToLowerInvariant();
        if (what is "")
        {
            await player.Commands!.Reply("/warrant list build | skill | support | name");
            return;
        }

        if (what == "build" && Builds() is { } builds)
        {
            await player.Commands!.Reply(string.Join(" | ",
                builds.Select((b, i) => $"{i} {b.Name} (class {b.ClassRow}, {b.Skills1.Count}+{b.Skills2Count}+{b.Skills3Count} skills)")));
            return;
        }
        if (what == "skill" && Skills() is { } skills)
        {
            await player.Commands!.Reply(string.Join(" | ", skills.Select((s, i) => $"{i} {s.Name}")));
            return;
        }
        if (what == "support" && Supports() is { } supports)
        {
            await player.Commands!.Reply(string.Join(" | ", supports.Select((s, i) => $"{i} {s.Name}")));
            return;
        }
        if (what == "name" && Names() is { } names)
        {
            await player.Commands!.Reply("first: " + string.Join(", ", names.First.Select((n, i) => $"{i} {n.Text}"))
                + " | epithet: " + string.Join(", ", names.Second.Select((n, i) => $"{i} {n.Text}"))
                + " | flavour rows: 0 to " + (names.Flavour.Count - 1));
            return;
        }
        await player.Commands!.Reply("/warrant list build | skill | support | name");
    }

    // ---- the game's tables -------------------------------------------------------------------------------

    static List<BuildRow>? Builds()
    {
        if (ClientTables.TableOrNull("MercenaryBuilds") is not { } table || table.Count == 0) return null;
        var list = new List<BuildRow>(table.Count);
        foreach (var row in table)
        {
            list.Add(new BuildRow(row.Text("Name") ?? "", row.Int("Class"), (ushort)row.UInt("HASH16"),
                [.. row.Ints("Skills1")], row.Int("Skills2Count"), [.. row.Ints("Skills2")],
                row.Int("Skills3Count"), [.. row.Ints("Skills3")]));
        }
        return list;
    }

    static List<SkillRow>? Skills()
    {
        if (ClientTables.TableOrNull("MercenarySkills") is not { } table || table.Count == 0) return null;
        var list = new List<SkillRow>(table.Count);
        foreach (var row in table)
        {
            var possible = new List<int>(row.Ints("PossibleSupports"));
            list.Add(new SkillRow(row.Text("Name") ?? "", row.Int("RequiredLevel"), row.Int("SupportCount"), possible, (ushort)row.UInt("HASH16")));
        }
        return list;
    }

    static List<SupportRow>? Supports()
    {
        if (ClientTables.TableOrNull("MercenarySupports") is not { } table || table.Count == 0) return null;
        var list = new List<SupportRow>(table.Count);
        foreach (var row in table)
        {
            list.Add(new SupportRow(row.TextOrNull("Id") ?? row.Text("Name") ?? "", row.Text("Name") ?? "", (ushort)row.UInt("HASH16"),
                row.Int("Tier"), row.IntOrNull("SupportFamily")));
        }
        return list;
    }

    static NameTables? Names()
    {
        if (ClientTables.TableOrNull("Words") is not { } words) return null;
        if (ClientTables.TableOrNull("MercenaryFlavourText") is not { } flavourTable) return null;

        var first = new List<NameRow>();
        var second = new List<NameRow>();
        foreach (var row in words)
        {
            int wordlist = row.Int("Wordlist");
            if (wordlist is not (13 or 14)) continue;
            string text = (row.TextOrNull("Text") ?? "").Trim();
            if (text.Length == 0) continue;
            if (wordlist == 13) first.Add(new NameRow(text, row.UInt("HASH32")));
            else second.Add(new NameRow(text.TrimStart(',', ' ').Trim(), row.UInt("HASH32")));
        }
        var flavour = new List<NameRow>();
        foreach (var row in flavourTable)
        {
            string text = (row.TextOrNull("Description") ?? "").Trim();
            if (text.Length > 0) flavour.Add(new NameRow(text, 0, (ushort)row.UInt("HASH16")));
        }
        return new NameTables(first, second, flavour);
    }

    sealed record BuildRow(string Name, int ClassRow, ushort Hash16, List<int> Skills1, int Skills2Count,
        List<int> Skills2, int Skills3Count, List<int> Skills3);
    sealed record SkillRow(string Name, int Level, int SupportMode, List<int> PossibleSupports, ushort Hash16);
    sealed record SupportRow(string Id, string Name, ushort Hash16, int Tier, int? Family);
    sealed record NameRow(string Text, uint Hash32, ushort Hash16 = 0);
    sealed record NameTables(List<NameRow> First, List<NameRow> Second, List<NameRow> Flavour);

    // ---- handing it over ---------------------------------------------------------------------------------

    static async Task Give(Player player, Item item, string description)
    {
        if (PlayerInventories.Current(player.Character.Name ?? "") is not { } items)
        {
            await player.Commands!.Reply("no inventory to put it in");
            return;
        }
        if (Program.Items.ByHash(item.TypeHash) is not { } type)
        {
            await player.Commands!.Reply("unknown item type");
            return;
        }
        if (FreeCell(items, type.Width, type.Height) is not var (x, y))
        {
            await player.Commands!.Reply("no free space in the bag");
            return;
        }

        const byte row = PlayerInventories.MainInventory;
        var placed = items.Add(row, x, y, item);
        await Program.Send(player,
            InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), items.NextRevision(row), new List<uint>(), [placed]),
            "0x00bf inventory 1: Mercenary Warrant");
        await player.Commands!.Reply($"Mercenary Warrant: {description}");
    }

    /// <summary>The first free <paramref name="width"/> by <paramref name="height"/> corner of the 12 by 5 bag.</summary>
    static (byte X, byte Y)? FreeCell(PlayerInventories items, int width, int height)
    {
        var used = new bool[12, 5];
        foreach (var it in items.Items(PlayerInventories.MainInventory))
        {
            var baseType = Program.Items.ByHash(it.Item.TypeHash);
            int w = baseType?.Width ?? 1, h = baseType?.Height ?? 1;
            for (int dx = 0; dx < w; dx++)
            {
                for (int dy = 0; dy < h; dy++)
                {
                    int cx = it.X + dx, cy = it.Y + dy;
                    if (cx < 12 && cy < 5) used[cx, cy] = true;
                }
            }
        }
        for (int y = 0; y + height <= 5; y++)
        {
            for (int x = 0; x + width <= 12; x++)
            {
                bool free = true;
                for (int dx = 0; dx < width && free; dx++)
                {
                    for (int dy = 0; dy < height && free; dy++)
                    {
                        if (used[x + dx, y + dy]) free = false;
                    }
                }
                if (free) return ((byte)x, (byte)y);
            }
        }
        return null;
    }

    // ---- the page ----------------------------------------------------------------------------------------

    async Task Serve(TcpListener listening, CancellationToken cancelled)
    {
        while (!cancelled.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await listening.AcceptTcpClientAsync(cancelled); }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (SocketException) when (!cancelled.IsCancellationRequested) { continue; }
            catch (SocketException) { break; }
            _ = Task.Run(() => Answer(client), cancelled);
        }
        listening.Stop();
    }

    async Task Answer(TcpClient client)
    {
        try
        {
            client.ReceiveTimeout = 5000;
            client.SendTimeout = 15000;
            var stream = client.GetStream();
            string? request = await ReadRequest(stream);
            if (request is null) return;
            string[] head = request.Split("\r\n");
            string[] line = head[0].Split(' ');
            if (line.Length < 2)
            {
                await Write(stream, 400, "text/plain", "bad request"u8.ToArray());
                return;
            }
            string method = line[0];
            string target = line[1];
            string path = target.Split('?')[0];
            string query = target.Contains('?') ? target[(target.IndexOf('?') + 1)..] : "";

            // the page is this machine's own: another name resolving here (DNS rebinding) is refused
            string? host = Header(head, "Host");
            string ours1 = $"127.0.0.1:{choices.Port}", ours2 = $"localhost:{choices.Port}";
            if (host is not null && !host.Equals(ours1, StringComparison.OrdinalIgnoreCase)
                && !host.Equals(ours2, StringComparison.OrdinalIgnoreCase))
            {
                await Write(stream, 403, "text/plain", "forbidden"u8.ToArray());
                return;
            }

            if (method == "GET" && path is "/" or "/index.html" or "/panel.html")
            {
                string page = Path.Combine(folder, PageFile);
                if (!File.Exists(page))
                {
                    await Write(stream, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("panel.html is missing beside the mod"));
                    return;
                }
                // the tables go into the page, so opening it is one request and never a moment of empty dropdowns
                string html = await File.ReadAllTextAsync(page);
                int headAt = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
                string injected = "<script>window.__WARRANT__=" + Index() + ";</script>\n";
                html = headAt < 0 ? html + injected : html[..headAt] + injected + html[headAt..];
                await Write(stream, 200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(html));
            }
            else if (method == "GET" && path == "/data")
            {
                await Write(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(Index()));
            }
            else if (method == "GET" && path == "/ping")
            {
                await Write(stream, 200, "application/json; charset=utf-8",
                    Encoding.UTF8.GetBytes($"{{\"ok\":true,\"inGame\":{(Online() is null ? "false" : "true")}}}"));
            }
            else if (method == "GET" && path is "/send" or "/api/send")
            {
                await SendCommand(stream, Query(query, "cmd"));
            }
            else
            {
                await Write(stream, 404, "text/plain", "not found"u8.ToArray());
            }
        }
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException) { }
        catch (Exception e) { mod.Log("warrant page: " + e.Message); }
        finally
        {
            try { client.Close(); }
            catch (SocketException) { }
        }
    }

    static Player? Online()
    {
        foreach (var player in Program.InGame.Keys)
        {
            if (!player.Closed && !player.LeavingArea && player.Commands is not null) return player;
        }
        return null;
    }

    async Task SendCommand(NetworkStream stream, string command)
    {
        command = command.Trim();
        if (!command.StartsWith('/'))
        {
            await Write(stream, 400, "application/json; charset=utf-8",
                Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":\"not a command\"}"));
            return;
        }
        var player = Online();
        if (player is null)
        {
            await Write(stream, 503, "application/json; charset=utf-8",
                Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":\"nobody is in game\"}"));
            return;
        }
        await player.Frames.Run(async () =>
        {
            var commands = Program.Commands(player);
            player.Commands = commands;
            await commands.RunAsync(command);
        });
        await Write(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":true,\"ran\":true}"));
    }

    /// <summary>Everything the page needs that a browser cannot read out of client.db: the mercenary tables.</summary>
    static string Index()
    {
        var builds = Builds() ?? new List<BuildRow>();
        var skills = Skills() ?? new List<SkillRow>();
        var supports = Supports() ?? new List<SupportRow>();
        var names = Names();

        var json = new StringBuilder(140_000);
        json.Append("{\"builds\":[");
        for (int i = 0; i < builds.Count; i++)
        {
            if (i > 0) json.Append(',');
            var b = builds[i];
            json.Append(CultureInfo.InvariantCulture,
                $"{{\"r\":{i},\"n\":{Esc(b.Name)},\"c\":{b.ClassRow},\"h\":{b.Hash16},\"s1\":[{string.Join(",", b.Skills1)}],"
                + $"\"n2\":{b.Skills2Count},\"s2\":[{string.Join(",", b.Skills2)}],"
                + $"\"n3\":{b.Skills3Count},\"s3\":[{string.Join(",", b.Skills3)}]}}");
        }
        json.Append("],\"skills\":[");
        for (int i = 0; i < skills.Count; i++)
        {
            if (i > 0) json.Append(',');
            var s = skills[i];
            json.Append(CultureInfo.InvariantCulture,
                $"{{\"r\":{i},\"n\":{Esc(s.Name)},\"l\":{s.Level},\"m\":{s.SupportMode},\"p\":[{string.Join(",", s.PossibleSupports)}]}}");
        }
        json.Append("],\"supports\":[");
        for (int i = 0; i < supports.Count; i++)
        {
            if (i > 0) json.Append(',');
            json.Append(CultureInfo.InvariantCulture,
                $"{{\"r\":{i},\"n\":{Esc(supports[i].Name)},\"i\":{Esc(supports[i].Id)},\"t\":{supports[i].Tier},"
                + $"\"f\":{(supports[i].Family is null ? "null" : supports[i].Family.ToString())}}}");
        }
        json.Append("],\"first\":[");
        if (names is not null)
        {
            for (int i = 0; i < names.First.Count; i++)
            {
                if (i > 0) json.Append(',');
                json.Append(CultureInfo.InvariantCulture, $"{{\"r\":{i},\"t\":{Esc(names.First[i].Text)}}}");
            }
        }
        json.Append("],\"epithets\":[");
        if (names is not null)
        {
            for (int i = 0; i < names.Second.Count; i++)
            {
                if (i > 0) json.Append(',');
                json.Append(CultureInfo.InvariantCulture, $"{{\"r\":{i},\"t\":{Esc(names.Second[i].Text)}}}");
            }
        }
        json.Append("],\"flavour\":[");
        if (names is not null)
        {
            for (int i = 0; i < names.Flavour.Count; i++)
            {
                if (i > 0) json.Append(',');
                json.Append(CultureInfo.InvariantCulture, $"{{\"r\":{i},\"t\":{Esc(names.Flavour[i].Text)}}}");
            }
        }
        json.Append("]}");
        return json.ToString();
    }

    static string Esc(string text)
    {
        var sb = new StringBuilder(text.Length + 2);
        sb.Append('"');
        foreach (char ch in text)
        {
            switch (ch)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (ch < 0x20) sb.Append(CultureInfo.InvariantCulture, $"\\u{(int)ch:x4}");
                    else sb.Append(ch);
                    break;
            }
        }
        sb.Append('"');
        return sb.ToString();
    }

    // ---- plumbing ----------------------------------------------------------------------------------------

    static string Query(string query, string name)
    {
        foreach (string pair in query.Split('&'))
        {
            int eq = pair.IndexOf('=');
            if (eq <= 0) continue;
            if (!pair[..eq].Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
            return Uri.UnescapeDataString(pair[(eq + 1)..].Replace('+', ' '));
        }
        return "";
    }

    static string? Header(string[] head, string name)
    {
        foreach (string line in head.Skip(1))
        {
            if (line.Length == 0) break;
            int colon = line.IndexOf(':');
            if (colon > 0 && line[..colon].Trim().Equals(name, StringComparison.OrdinalIgnoreCase))
                return line[(colon + 1)..].Trim();
        }
        return null;
    }

    static async Task<string?> ReadRequest(NetworkStream stream)
    {
        var received = new List<byte>(4096);
        var buffer = new byte[8192];
        int headerEnd;
        while ((headerEnd = Find(received, "\r\n\r\n"u8)) < 0)
        {
            int read = await stream.ReadAsync(buffer);
            if (read == 0) return received.Count == 0 ? null : Encoding.UTF8.GetString(received.ToArray());
            for (int i = 0; i < read; i++) received.Add(buffer[i]);
            if (received.Count > 1_000_000) return null;
        }
        return Encoding.UTF8.GetString(received.ToArray());
    }

    static int Find(List<byte> haystack, ReadOnlySpan<byte> needle)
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
        string reason = status switch
        {
            200 => "OK",
            400 => "Bad Request",
            403 => "Forbidden",
            404 => "Not Found",
            500 => "Internal Server Error",
            503 => "Service Unavailable",
            _ => "Not Found",
        };
        string head = $"HTTP/1.1 {status} {reason}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\n"
            + "Cache-Control: no-store\r\nAccess-Control-Allow-Origin: *\r\nConnection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head));
        await stream.WriteAsync(body);
        await stream.FlushAsync();
    }
}
