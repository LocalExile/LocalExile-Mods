using System.Globalization;
using System.Text.RegularExpressions;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace GameServer.Mods.Sentinel;

/// <summary>
/// A modifier's lines as the client's tooltip words them, for the Sentinel Assembly window and its chat fallback:
/// Sentinel stats from the 3.18.0 client's sentinel_stat_descriptions (<see cref="SentinelStatTexts318"/>), others
/// from client.db's stat_descriptions. A description's first variant whose conditions the values meet is used, after
/// its handlers ("negate 1", "milliseconds_to_seconds_2dp_if_required 1").
/// </summary>
internal static partial class SentinelModText
{
    sealed record lang_cache(bool Zh, StatDescriptions Descriptions);
    static volatile lang_cache? sentinel;
    static volatile StatDescriptions? other;
    static volatile StatDescriptions? clientZh;

    internal static void Clear() => (sentinel, other, clientZh) = (null, null, null);

    static StatDescriptions Sentinel
    {
        get
        {
            bool zh = SentinelLang.Zh;
            var cached = sentinel;
            if (cached is not null && cached.Zh == zh) return cached.Descriptions;
            var parsed = new lang_cache(zh, StatDescriptions.Parse((zh ? SentinelStatTexts318Zh.Text : SentinelStatTexts318.Text).Split('\n').Select(l => l.TrimEnd('\r'))));
            return Interlocked.CompareExchange(ref sentinel, parsed, cached)?.Descriptions ?? parsed.Descriptions;
        }
    }

    static StatDescriptions Other => other ??= StatDescriptions.Load();

    /// <summary>The 3.29.3d client's own Simplified Chinese wording of the stats the Sentinel assembly shows
    /// (<see cref="SentinelStatTextsZh"/>, from its stat_descriptions.txt and atlas_stat_descriptions.txt,
    /// trimmed to Sentinel items and Recombinator candidates); used in zh-Hans before the English client.db
    /// table.</summary>
    static StatDescriptions ClientZh => clientZh ??= StatDescriptions.Parse(SentinelStatTextsZh.Text.Split('\n').Select(l => l.TrimEnd('\r')));

    /// <summary>The item's lines: implicits first, then explicits, each mod's described stats in order.</summary>
    internal static List<string> Lines(Item item, ModCatalog mods, bool implicits = true)
    {
        var lines = new List<string>();
        ModSection[] sections = implicits ? [ModSection.Implicit, ModSection.Explicit] : [ModSection.Explicit];
        foreach (var section in sections)
            foreach (var itemMod in SentinelItems.ModsOf(item, mods))
                if (itemMod.Section == section) lines.AddRange(Of(itemMod, mods));
        return lines;
    }

    internal static IEnumerable<string> Of(ItemMod itemMod, ModCatalog mods)
    {
        if (mods.ByHash(itemMod.Hash) is not { } mod) yield break;
        var values = new Dictionary<string, int>(StringComparer.Ordinal);
        var order = new List<string>();
        for (int i = 0; i < mod.Stats.Count; i++)
        {
            string name = Program.Stats.Name(mod.Stats[i].Id);
            if (values.TryAdd(name, i < itemMod.Values.Count ? itemMod.Values[i] : 0)) order.Add(name);
        }
        var described = new HashSet<StatDescriptions.Description>(ReferenceEqualityComparer.Instance);
        foreach (string name in order)
        {
            if ((Sentinel.For(name) ?? (SentinelLang.Zh ? ClientZh.For(name) : null) ?? Other.For(name)) is not { } description || !described.Add(description)) continue;
            if (Text(description, values) is { Length: > 0 } text)
                foreach (string line in text.Split("\\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    yield return line;
        }
    }

    static string? Text(StatDescriptions.Description description, IReadOnlyDictionary<string, int> values)
    {
        var raw = description.Stats.Select(s => values.GetValueOrDefault(s)).ToArray();
        if (raw.All(v => v == 0)) return null;
        foreach (var variant in description.Variants)
        {
            if (!variant.Conditions.Select((c, i) => Meets(c, i < raw.Length ? raw[i] : 0)).All(m => m)) continue;
            var shown = raw.Select(v => (double)v).ToArray();
            var decimals = new int[shown.Length];
            var named = new string?[shown.Length];
            foreach (var (handler, stat) in variant.Handlers)
                if (stat >= 1 && stat <= shown.Length) Apply(handler, ref shown[stat - 1], ref decimals[stat - 1], ref named[stat - 1]);
            int next = 0;
            return Placeholder().Replace(variant.Text, m =>
            {
                int index = m.Groups[1].Value is { Length: > 0 } n ? int.Parse(n, CultureInfo.InvariantCulture) : next++;
                if (index < 0 || index >= shown.Length) return m.Value;
                // passive_hash and weapon_tree_unique_base_type_name replace the number with a name.
                if (named[index] is { Length: > 0 } name) return name;
                // `+d` / `+` ask for the sign; the client keeps the handler's decimals (+0.1 metres, not +0).
                bool signed = m.Groups[2].Success && m.Groups[2].Value.Contains('+', StringComparison.Ordinal);
                string number = Format(shown[index], decimals[index]);
                return signed && shown[index] > 0 ? "+" + number : number;
            });
        }
        return null;
    }

    /// <summary>"#" any value, "5" exactly 5, "1|#" at least 1, "#|-1" at most -1, "!0" anything but 0.</summary>
    static bool Meets(string condition, int value)
    {
        if (condition == "#") return true;
        if (condition.StartsWith('!')) return !int.TryParse(condition[1..], out int not) || value != not;
        int bar = condition.IndexOf('|');
        if (bar < 0) return !int.TryParse(condition, out int exact) || value == exact;
        string low = condition[..bar], high = condition[(bar + 1)..];
        return (low == "#" || !int.TryParse(low, out int min) || value >= min)
            && (high == "#" || !int.TryParse(high, out int max) || value <= max);
    }

    static void Apply(string handler, ref double value, ref int decimals, ref string? name)
    {
        switch (handler)
        {
            case "negate": value = -value; break;
            case "double": value *= 2; break;
            case "negate_and_double": value *= -2; break;
            case "divide_by_two_0dp": value = Math.Floor(value / 2); break;
            case "divide_by_ten_0dp": value = Math.Round(value / 10); break;
            case "divide_by_ten_1dp" or "divide_by_ten_1dp_if_required": value /= 10; decimals = 1; break;
            case "divide_by_one_hundred" or "divide_by_one_hundred_2dp" or "divide_by_one_hundred_2dp_if_required": value /= 100; decimals = 2; break;
            case "divide_by_one_hundred_and_negate": value /= -100; decimals = 2; break;
            case "per_minute_to_per_second" or "per_minute_to_per_second_2dp" or "per_minute_to_per_second_2dp_if_required": value /= 60; decimals = 2; break;
            case "per_minute_to_per_second_0dp": value = Math.Round(value / 60); break;
            case "per_minute_to_per_second_1dp": value /= 60; decimals = 1; break;
            case "milliseconds_to_seconds" or "milliseconds_to_seconds_2dp" or "milliseconds_to_seconds_2dp_if_required": value /= 1000; decimals = 2; break;
            case "milliseconds_to_seconds_0dp": value = Math.Round(value / 1000); break;
            case "milliseconds_to_seconds_1dp": value /= 1000; decimals = 1; break;
            case "deciseconds_to_seconds": value /= 10; decimals = 1; break;
            case "60%_of_value": value *= .6; break;
            case "multiplicative_damage_modifier": value += 100; break;
            case "divide_by_one_thousand": value /= 1000; decimals = 2; break;
            case "divide_by_one_hundred_0dp": value = Math.Round(value / 100); break;
            case "divide_by_five": value /= 5; decimals = 2; break;
            case "divide_by_twenty": value /= 20; decimals = 2; break;
            case "old_leech_permyriad": value /= 100; decimals = 2; break;
            case "locations_to_metres": value /= 10; decimals = 1; break;
            // A wording flag on the stat's canonical line; it changes no number.
            case "canonical_stat": break;
            // The stat stores the PassiveSkillGraphId as a signed 16-bit value: -28849 is graph id 36687.
            case "passive_hash":
            {
                int rounded = (int)Math.Round(value);
                if (rounded is >= short.MinValue and <= ushort.MaxValue) name = PassiveName(unchecked((ushort)rounded));
                break;
            }
            case "weapon_tree_unique_base_type_name":
            {
                double rounded = Math.Round(value);
                if (rounded is >= int.MinValue and <= int.MaxValue) name = UniqueBaseName((int)rounded);
                break;
            }
        }
    }

    /// <summary>The passive's name for a <c>passive_hash</c> stat value (a PassiveSkillGraphId), or null when the
    /// table does not hold it.</summary>
    static string? PassiveName(int graphId)
    {
        if (ClientTables.TableOrNull("PassiveSkills") is not { } passives) return null;
        foreach (var row in passives)
            if (row.IntOrNull("PassiveSkillGraphId") == graphId && row.Text("Name") is { Length: > 0 } name)
                return PassiveNamesZh.Name(name);
        return null;
    }

    /// <summary>The base type's name for a <c>weapon_tree_unique_base_type_name</c> stat value (the 1-based id in
    /// WeaponPassiveTreeUniqueBaseTypes.__col1; 0 means "of this Base Type"), or null when the tables do not hold it.</summary>
    static string? UniqueBaseName(int id)
    {
        if (ClientTables.TableOrNull("WeaponPassiveTreeUniqueBaseTypes") is not { } bases) return null;
        foreach (var entry in bases)
        {
            if (entry.IntOrNull("__col1") != id) continue;
            if (entry.IntOrNull("UniqueBase") is not int baseRow) return null;
            if (Program.Items.Row(baseRow) is not { } baseType) return null;
            return NamesZh.Name(baseType.Id, baseType.Name, SentinelLang.Zh);
        }
        return null;
    }

    static string Format(double value, int decimals) =>
        Math.Round(value, Math.Max(0, decimals)).ToString(decimals == 0 ? "0" : "0." + new string('#', decimals), CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\{(\d*)(?::([^}]*))?\}")]
    private static partial Regex Placeholder();
}
