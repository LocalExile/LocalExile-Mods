using System.Buffers;
using System.Text;
using System.Text.Json;

namespace LocalExile.Mods.BugReporter.Client;

/// <summary>
/// Persisted client-side settings for <c>bug-reporter</c>. Written with <see cref="Utf8JsonWriter"/> and read with
/// <see cref="JsonDocument"/> so <c>System.Text.Json</c> never caches mod types in a collectible ALC.
/// </summary>
internal sealed class BugReporterSettings
{
    public const string FileName = "bug-reporter-settings.json";
    const int MaxSettingsFileBytes = 64 * 1024;

    static readonly JsonDocumentOptions StrictJsonOptions = new()
    {
        AllowDuplicateProperties = false,
        MaxDepth = 8,
    };

    public bool ShowHudMenuButton { get; set; } = true;
    public bool KeybindEnabled { get; set; } = true;
    public bool SaveLocalScreenshot { get; set; } = false;

    public static BugReporterSettings Load(string path, Action<string>? warn = null)
    {
        var settings = new BugReporterSettings();
        if (string.IsNullOrWhiteSpace(path))
            return settings;

        try
        {
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && IsReparsePoint(dir))
            {
                warn?.Invoke($"Rejected bug-reporter settings directory reparse point '{dir}'.");
                return settings;
            }

            if (!File.Exists(path))
                return settings;

            if (IsReparsePoint(path))
            {
                warn?.Invoke($"Rejected bug-reporter settings file reparse point '{path}'.");
                return settings;
            }

            var info = new FileInfo(path);
            if (info.Length > MaxSettingsFileBytes)
            {
                warn?.Invoke($"Rejected oversized bug-reporter settings file '{path}' ({info.Length} bytes).");
                return settings;
            }

            byte[] bytes = ReadBoundedBytes(path, MaxSettingsFileBytes, out bool truncated);
            if (truncated)
            {
                warn?.Invoke(
                    $"Rejected oversized bug-reporter settings file '{path}' (> {MaxSettingsFileBytes} bytes).");
                return settings;
            }

            using var doc = JsonDocument.Parse(bytes, StrictJsonOptions);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return settings;

            JsonElement root = doc.RootElement;
            if (TryGetBool(root, "showHudMenuButton", out bool showHud))
                settings.ShowHudMenuButton = showHud;
            if (TryGetBool(root, "keybindEnabled", out bool keybindEnabled))
                settings.KeybindEnabled = keybindEnabled;
            if (TryGetBool(root, "saveLocalScreenshot", out bool saveScreenshot))
                settings.SaveLocalScreenshot = saveScreenshot;
        }
        catch (Exception ex)
        {
            warn?.Invoke($"Failed to load bug-reporter settings '{path}': {ex.Message}");
        }

        return settings;
    }

    public bool Save(string path, Action<string>? warn = null)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        string? tmp = null;
        try
        {
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                if (IsReparsePoint(dir))
                {
                    warn?.Invoke($"Rejected bug-reporter settings directory reparse point '{dir}'.");
                    return false;
                }
                Directory.CreateDirectory(dir);
                if (IsReparsePoint(dir))
                {
                    warn?.Invoke($"Rejected bug-reporter settings directory reparse point '{dir}'.");
                    return false;
                }
            }

            if (IsReparsePoint(path))
            {
                warn?.Invoke($"Rejected bug-reporter settings target reparse point '{path}'.");
                return false;
            }

            var buffer = new ArrayBufferWriter<byte>(256);
            using (var w = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
            {
                w.WriteStartObject();
                w.WriteBoolean("showHudMenuButton", ShowHudMenuButton);
                w.WriteBoolean("keybindEnabled", KeybindEnabled);
                w.WriteBoolean("saveLocalScreenshot", SaveLocalScreenshot);
                w.WriteEndObject();
            }

            tmp = $"{path}.{Guid.NewGuid():N}.tmp";
            if (IsReparsePoint(tmp))
            {
                warn?.Invoke($"Rejected bug-reporter settings temp reparse point '{tmp}'.");
                return false;
            }

            File.WriteAllText(tmp, Encoding.UTF8.GetString(buffer.WrittenSpan), new UTF8Encoding(false));
            File.Move(tmp, path, overwrite: true);
            tmp = null;
            return true;
        }
        catch (Exception ex)
        {
            warn?.Invoke($"Failed to save bug-reporter settings '{path}': {ex.Message}");
            return false;
        }
        finally
        {
            if (tmp is not null)
            {
                try { File.Delete(tmp); }
                catch { /* best effort cleanup */ }
            }
        }
    }

    static bool IsReparsePoint(string path) =>
        Path.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;

    static byte[] ReadBoundedBytes(string path, int maxBytes, out bool truncated)
    {
        truncated = false;
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var ms = new MemoryStream();
        byte[] chunk = new byte[4096];
        int total = 0;
        while (true)
        {
            int toRead = Math.Min(chunk.Length, (maxBytes + 1) - total);
            int read = fs.Read(chunk, 0, toRead);
            if (read <= 0)
                break;
            total += read;
            if (total > maxBytes)
            {
                truncated = true;
                return [];
            }
            ms.Write(chunk, 0, read);
        }
        return ms.ToArray();
    }

    static bool TryGetBool(JsonElement obj, string name, out bool value)
    {
        if (obj.TryGetProperty(name, out JsonElement prop)
            && prop.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            value = prop.GetBoolean();
            return true;
        }

        foreach (JsonProperty p in obj.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)
                && p.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                value = p.Value.GetBoolean();
                return true;
            }
        }

        value = false;
        return false;
    }
}
