using System.Text.RegularExpressions;
using GameServer.Core;

namespace LocalExile.Mods.Necropolis;

/// <summary>
/// The retail Lantern of Arimor modifiers (3.24), from the client tables: NecropolisPackMods (the Mods row, its tier and its
/// next/previous tier row), the Mods rows themselves (Domain 36: GenerationType 34 Haunted, 35 Devoted; their monster stats,
/// spawn weight and level) and NecropolisPackModTiers (the tier names: Servant-Haunted … Imperator-Haunted, Devoted).
/// The HardMode rows are Ruthless's and are left out; the Unresolved Anguish row (tier 11) is not a Lantern modifier.
/// Their text comes from the game's own stat descriptions, so the Lantern shows what the retail one did.
/// </summary>
public static class LanternModCatalog
{
    const int HauntedGeneration = 34, DevotedGeneration = 35;
    const string ModValueStat = "monster_necropolis_mod_value_+%";

    public static IReadOnlyList<NecropolisData.PackModDef> Mods { get; private set; } = [];
    /// <summary>Retail modifiers left out because one of their stats has no rule yet (NecropolisMod.UnsupportedLanternStats).</summary>
    public static int Excluded { get; private set; }
    public static IReadOnlyDictionary<int, NecropolisData.PackModDef> ByPackRow { get; private set; } = new Dictionary<int, NecropolisData.PackModDef>();

    public static void Load()
    {
        if (ClientTables.TableOrNull("NecropolisPackMods") is not { } packMods || ClientTables.TableOrNull("Mods") is not { } mods
            || ClientTables.TableOrNull("Stats") is not { } stats)
            return;
        var tierNames = ClientTables.TableOrNull("NecropolisPackModTiers")?.ToDictionary(r => r.Index, r => r.TextOrNull("Name") ?? "")
            ?? new Dictionary<int, string>();
        StatDescriptions? descriptions = null;
        try { descriptions = StatDescriptions.Load(); } catch { }

        var list = new List<NecropolisData.PackModDef>();
        Excluded = 0;
        foreach (var p in packMods)
        {
            if (p.IntOrNull("Mod") is not int modRow || mods.Row(modRow) is not { } m) continue;
            string id = m.TextOrNull("Id") ?? "";
            int generation = m.IntOrNull("GenerationType") ?? 0;
            if (generation is not (HauntedGeneration or DevotedGeneration) || id.EndsWith("HardMode", StringComparison.Ordinal)) continue;
            bool devoted = generation == DevotedGeneration;
            int tier = p.IntOrNull("Tier") ?? 0;

            var rolled = new List<(uint, int, int)>();
            var shown = new List<(string Stat, int Min, int Max)>();
            int modValue = 0;
            for (int i = 1; i <= 8; i++)
            {
                if (m.IntOrNull($"StatsKey{i}") is not int statRow || stats.Row(statRow)?.TextOrNull("Id") is not { Length: > 0 } statId) continue;
                int min = m.IntOrNull($"Stat{i}Min") ?? 0, max = m.IntOrNull($"Stat{i}Max") ?? min;
                if (statId == ModValueStat) { modValue = max; continue; }
                rolled.Add((Stat.Of(statId), min, max));
                shown.Add((statId, min, max));
            }
            if (shown.Any(s => NecropolisMod.UnsupportedLanternStats.Contains(s.Stat))) { Excluded++; continue; }
            int weight = m.Has("SpawnWeight_Values") && m.Ints("SpawnWeight_Values") is { Length: > 0 } w ? w.Max() : 0;
            if (weight <= 0) continue;

            // A modifier whose effect is a buff (BuffTemplate2: Adrenaline, Acceleration Shrine): its BuffDefinitions stats at
            // the template's values, and the buff row for its visual.
            var buffStats = new List<(uint, int, int)>();
            ushort? buffRow = null;
            if (m.Has("BuffTemplate2") && m.Ints("BuffTemplate2") is { Length: > 0 } templates
                && ClientTables.TableOrNull("BuffTemplates")?.Row(templates[0]) is { } template
                && template.IntOrNull("BuffDefinitionsKey") is int defRow
                && ClientTables.TableOrNull("BuffDefinitions")?.Row(defRow) is { } def)
            {
                int[] keys = def.Has("StatsKeys") ? def.Ints("StatsKeys") : [];
                int[] values = template.Has("Buff_StatValues") ? template.Ints("Buff_StatValues") : [];
                for (int i = 0; i < keys.Length && i < values.Length; i++)
                    if (stats.Row(keys[i])?.TextOrNull("Id") is { Length: > 0 } bid)
                        buffStats.Add((Stat.Of(bid), values[i], values[i]));
                buffRow = (ushort)defRow;
            }

            string tierName = tierNames.GetValueOrDefault(tier, "");
            string name = devoted ? m.TextOrNull("Name") is { Length: > 0 } n ? n : "Devoted" : tierName;
            string text = descriptions is null ? string.Join(" | ", shown.Select(s => $"{s.Stat} {Range(s.Min, s.Max)}")) : Describe(descriptions, shown);
            list.Add(new NecropolisData.PackModDef(id, name, text, devoted, tier, 0, 0, 0, 0, 0, null)
            {
                PackRow = p.Index,
                Stats = [.. rolled, .. buffStats],
                BuffRow = buffRow,
                ModValuePct = modValue,
                NextRow = p.IntOrNull("NextTier"),
                PrevRow = p.IntOrNull("PrevTier"),
                Weight = weight,
                Level = m.IntOrNull("Level") ?? 0,
                TierName = devoted ? "Devoted" : tierName,
                TierNumber = devoted ? Math.Clamp(tier - 7, 1, 3) : Math.Clamp(tier + 1, 1, 8),
            });
        }
        Mods = list;
        ByPackRow = list.ToDictionary(x => x.PackRow);
    }

    static StatDescriptions? _descriptions;

    /// <summary>A stat's line in the game's own wording (its stat description at this value), or null.</summary>
    public static string? DescribeStat(string statId, int value)
    {
        try { _descriptions ??= StatDescriptions.Load(); } catch { return null; }
        string text = Describe(_descriptions, [(statId, value, value)]);
        return text.Length > 0 ? text : null;
    }

    /// <summary>The family a modifier's tiers share (its Id without the tier number): one per Lantern.</summary>
    public static string Family(NecropolisData.PackModDef mod) => Regex.Replace(mod.Id, @"\d+_*$", "");

    static string Range(int min, int max) => min == max ? min.ToString() : $"({min}-{max})";

    // ---- the game's stat descriptions, for the modifier's text ------------------------------------------------------------
    static string Describe(StatDescriptions descriptions, List<(string Stat, int Min, int Max)> stats)
    {
        var lines = new List<string>();
        var done = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (stat, _, _) in stats)
        {
            if (done.Contains(stat)) continue;
            if (descriptions.For(stat) is not { } d)
            {
                done.Add(stat);
                continue;   // a stat the game shows no line for (as on the retail Lantern)
            }
            foreach (string s in d.Stats) done.Add(s);
            var mins = d.Stats.Select(s => stats.FirstOrDefault(x => x.Stat == s) is var f && f.Stat is not null ? f.Min : 0).ToArray();
            var maxs = d.Stats.Select(s => stats.FirstOrDefault(x => x.Stat == s) is var f && f.Stat is not null ? f.Max : 0).ToArray();
            var variant = d.Variants.FirstOrDefault(v => v.Conditions.Select((c, i) => Matches(c, i < maxs.Length ? maxs[i] : 0)).All(ok => ok));
            if (variant is null) continue;
            string text = variant.Text;
            for (int i = 0; i < maxs.Length; i++)
            {
                int lo = mins[i], hi = maxs[i];
                foreach (var (handler, index) in variant.Handlers)
                    if (index == i + 1 && handler == "negate") { (lo, hi) = (-hi, -lo); }
                string value = lo == hi ? lo.ToString() : $"({lo}-{hi})";
                text = Regex.Replace(text, $@"\{{{i}(:\+?d)?\}}", mt => mt.Groups[1].Value == ":+d" && lo >= 0 ? "+" + value : value);
            }
            text = Regex.Replace(text, @"\{\d+(:[^}]*)?\}", "");
            text = Regex.Replace(text, @"\s+", " ").Replace("\\n", " ").Trim();
            if (text.Length > 0) lines.Add(text);
        }
        return string.Join(" | ", lines);
    }

    /// <summary>A stat description condition: "#" any, "a|b" a range (either end "#"), "!a" not a, "a" exactly a.</summary>
    static bool Matches(string condition, int value)
    {
        condition = condition.Trim();
        if (condition is "#" or "") return true;
        if (condition.StartsWith('!')) return !int.TryParse(condition[1..], out int not) || value != not;
        int bar = condition.IndexOf('|');
        if (bar >= 0)
        {
            string a = condition[..bar], b = condition[(bar + 1)..];
            bool lowOk = a == "#" || (int.TryParse(a, out int lo) && value >= lo);
            bool highOk = b == "#" || (int.TryParse(b, out int hi) && value <= hi);
            return lowOk && highOk;
        }
        return int.TryParse(condition, out int exact) ? value == exact : true;
    }
}
