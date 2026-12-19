using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LocalExile.Mods.ForbiddenCrafting;

/// <summary>Display language for the optional Simplified Chinese mode. The default is English; item ids, stats,
/// protocol values, settings keys and stored data never pass through this class.</summary>
public static class FcText
{
    public const string English = "en";
    public const string Chinese = "zh-CN";
    public const string LanguageSetting = "language";

    public static bool IsChinese { get; private set; }

    // The 12 display names keyed by the English names used by Currencies and SiphonIdentity. Registry rows keep the English Name.
    static readonly Dictionary<string, string> CurrencyNames = new(StringComparer.Ordinal)
    {
        ["Orb of Empowerment"] = "赋能宝珠",
        ["Orb of Awakening"] = "觉醒宝珠",
        ["Orb of Implicit Siphoning"] = "基底抽取宝珠",
        ["Charged Orb of Implicit Siphoning"] = "充能的基底抽取宝珠",
        ["Necropolis Orb"] = "墓园宝珠",
        ["Rune Orb"] = "符文宝珠",
        ["Labyrinth Orb"] = "迷宫宝珠",
        ["Scourge Orb"] = "天灾宝珠",
        ["Orb of Unique Siphoning"] = "传奇抽取宝珠",
        ["Charged Orb of Unique Siphoning"] = "充能的传奇抽取宝珠",
        ["Forbidden Orb of Siphoning"] = "禁忌抽取宝珠",
        ["Charged Forbidden Orb of Siphoning"] = "充能的禁忌抽取宝珠",
    };

    static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, string> Stats = new(StringComparer.Ordinal);
    static readonly Regex StatToken = new(
        @"(?<![A-Za-z0-9_])[+-]?\d+(?:\.\d+)?(?:-\d+(?:\.\d+)?)?",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    static readonly Regex StatSlot = new(@"\{(\d+)(\+)?\}", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string Tr(string english, string chinese) => IsChinese ? chinese : english;

    public static string CurrencyName(string name) =>
        IsChinese && CurrencyNames.TryGetValue(name, out string? translated) ? translated : name;

    /// <summary>Selects the display language for this load. Simplified Chinese also needs the optional name and stat
    /// memories shipped beside the mod; when a file is missing or unreadable the game's English wording is kept.</summary>
    public static void Configure(string modFolder, string? language)
    {
        IsChinese = string.Equals(language, Chinese, StringComparison.OrdinalIgnoreCase);
        Names.Clear();
        Stats.Clear();
        if (!IsChinese) return;
        try
        {
            string names = Path.Combine(modFolder, "forbiddencrafting-zh-names.json");
            if (File.Exists(names))
            {
                var loaded = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(names));
                if (loaded is not null)
                    foreach (var pair in loaded)
                        if (!string.IsNullOrWhiteSpace(pair.Key) && !string.IsNullOrWhiteSpace(pair.Value)) Names[pair.Key] = pair.Value;
            }
            string stats = Path.Combine(modFolder, "forbiddencrafting-zh-stats.json");
            if (File.Exists(stats))
            {
                var loaded = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(stats));
                if (loaded is not null)
                    foreach (var pair in loaded)
                        if (!string.IsNullOrWhiteSpace(pair.Key) && !string.IsNullOrWhiteSpace(pair.Value)) Stats[pair.Key] = pair.Value;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            // Display text falls back to the game's English wording; it never changes an item or a choice.
        }
    }

    /// <summary>Localized item name, or the original name in English mode or when the memory has no entry.</summary>
    public static string Name(string? name)
    {
        if (!IsChinese || string.IsNullOrWhiteSpace(name)) return name ?? string.Empty;
        if (Names.TryGetValue(name, out string? translated)) return translated;
        string trimmed = name.Trim();
        return Names.TryGetValue(trimmed, out translated) ? translated : name;
    }

    /// <summary>Rewrites a formatted English modifier description with the official Simplified Chinese template.
    /// The method is a no-op in English mode or when no template matches.</summary>
    public static string Stat(string text)
    {
        if (!IsChinese || Stats.Count == 0 || string.IsNullOrWhiteSpace(text) || text.Contains('#')) return text;
        string input = text.Replace("\\n", "\n", StringComparison.Ordinal);
        var tokens = new List<string>();
        string key = StatToken.Replace(input, match =>
        {
            string value = match.Value.StartsWith("+", StringComparison.Ordinal) ? match.Value[1..] : match.Value;
            tokens.Add(value);
            return "#";
        });
        if (!Stats.TryGetValue(key, out string? template)) return text;
        return StatSlot.Replace(template, match =>
        {
            if (!int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int index)
                || index < 0 || index >= tokens.Count) return match.Value;
            string value = tokens[index];
            return match.Groups[2].Success && !value.StartsWith("-", StringComparison.Ordinal) ? "+" + value : value;
        });
    }

    public static string Rarity(string? rarity) => rarity?.Trim().ToLowerInvariant() switch
    {
        "normal" => "普通",
        "magic" => "魔法",
        "rare" => "稀有",
        "unique" => "传奇",
        _ => rarity ?? string.Empty,
    };

    public static string Rarities(IEnumerable<string> rarities) =>
        string.Join("、", rarities.OfType<string>().Select(Rarity));

    public static string Family(string family) => family switch
    {
        "weapon" => "武器",
        "Helmet" => "头盔",
        "Body Armour" => "胸甲",
        "Gloves" => "手套",
        "Boots" => "鞋子",
        "Shield" => "盾牌",
        "Quiver" => "箭袋",
        "Belt" => "腰带",
        "Ring" => "戒指",
        "Amulet" => "项链",
        _ => family,
    };

    public static string Families(IEnumerable<string> families) =>
        string.Join("、", families.Order().Select(Family));
}
