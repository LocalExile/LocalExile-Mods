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

    public bool ShowHudMenuButton { get; set; } = true;
    public bool KeybindEnabled { get; set; } = true;
    public bool SaveLocalScreenshot { get; set; } = false;

    public static BugReporterSettings Load(string path, Action<string>? warn = null)
    {
        var settings = new BugReporterSettings();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return settings;

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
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

        try
        {
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var buffer = new ArrayBufferWriter<byte>(256);
            using (var w = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
            {
                w.WriteStartObject();
                w.WriteBoolean("showHudMenuButton", ShowHudMenuButton);
                w.WriteBoolean("keybindEnabled", KeybindEnabled);
                w.WriteBoolean("saveLocalScreenshot", SaveLocalScreenshot);
                w.WriteEndObject();
            }

            string tmp = path + ".tmp";
            File.WriteAllText(tmp, Encoding.UTF8.GetString(buffer.WrittenSpan), new UTF8Encoding(false));
            File.Move(tmp, path, overwrite: true);
            return true;
        }
        catch (Exception ex)
        {
            warn?.Invoke($"Failed to save bug-reporter settings '{path}': {ex.Message}");
            return false;
        }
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
