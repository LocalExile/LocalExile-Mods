using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Necropolis;

/// <summary>
/// /necro_sim: proves a corpse's effect on grave crafts by statistics. It rolls the same craft many times with one corpse
/// of the given kind and with a neutral one (Quality, which leaves the modifiers alone), through the real craft code
/// (<see cref="RollExorcisedItem"/> and <see cref="PickCraftBaseType"/>), and prints what changed.
/// </summary>
public sealed partial class NecropolisMod
{
    void HookCraftSim(string id)
    {
        GameEvents.Command(id, "necro_sim",
            "/necro_sim <corpse id|list> [item type] [count] — compare many grave crafts with and without one corpse", async (player, args) =>
        {
            if (!_settings.DevCommands) { await Tell(player, "/necro_sim is a developer command: turn on the mod's devCommands setting."); return; }
            if (args.Length == 0 || args[0] is "list")
            {
                var kinds = NecropolisData.CraftMods.GroupBy(m => m.EffectKind).Select(g => $"{g.Key}: {string.Join(", ", g.Take(3).Select(m => m.Id))}");
                foreach (string line in kinds) await Tell(player, line);
                return;
            }
            if (args[0] is "all")
            {
                if (Game.ItemsFor(player) is not ItemCatalog allCatalog || Game.RollsFor(player) is not { } allRolls) return;
                int each = args.Length > 1 && int.TryParse(args[1], out int en) ? Math.Clamp(en, 50, 2000) : 400;
                await Tell(player, $"Simulating one corpse of every kind, {each} crafts each; results go to the server log.");
                RunInBackground("necro_sim all", async token =>
                {
                    string[] grouped = ["row_effect", "col_effect", "adj_family_effect", "not_consumed", "unique_lineage",
                        "random_when_buried", "random_aoe_when_buried", "unsupported", "misc"];
                    var picks = NecropolisData.CraftMods.Where(m => !grouped.Contains(m.EffectKind))
                        .GroupBy(m => m.EffectKind + "|" + m.ModTag).Select(g => g.OrderByDescending(m => m.EffectValue).First()).ToList();
                    var neutral = new Dictionary<string, SimStats?>();
                    int done = 0;
                    foreach (var pick in picks)
                    {
                        token.ThrowIfCancellationRequested();
                        string type = pick.EffectKind is "attr_req" ? "BodyArmour" : pick.ModTag is "attack" or "physical" or "critical" or "speed" ? "OneHandSword"
                            : pick.ModTag is "caster" or "minion" or "gem" ? "Wand" : "BodyArmour";
                        if (!neutral.TryGetValue(type, out var baseline)) neutral[type] = baseline = Simulate(allCatalog, allRolls, type, "Quality", each);
                        if (baseline is null || Simulate(allCatalog, allRolls, type, pick.Id, each) is not { } result) continue;
                        var changed = Compare(baseline, result, pick.ModTag)
                            .Where(x => Math.Abs(x.A - x.B) > Math.Max(0.02, Math.Abs(x.A) * 0.05)).ToList();
                        _mod.Log($"necro_sim [{pick.EffectKind}] {pick.Id} ({pick.DisplayText}) on {type}: " +
                            (changed.Count == 0 ? "NO MEASURABLE CHANGE" : string.Join("; ", changed.Select(x => $"{x.Name} {x.A.ToString(x.Format)} -> {x.B.ToString(x.Format)}"))));
                        done++;
                    }
                    await Tell(player, $"Simulated {done} corpse kinds; see the server log (necro_sim).");
                });
                return;
            }
            if (!NecropolisData.CraftModsById.TryGetValue(args[0], out var mod))
            {
                await Tell(player, $"No corpse modifier \"{args[0]}\" (try /necro_sim list).");
                return;
            }
            string itemType = args.Length > 1 ? args[1] : "BodyArmour";
            int count = args.Length > 2 && int.TryParse(args[2], out int n) ? Math.Clamp(n, 50, 3000) : 600;
            if (Game.ItemsFor(player) is not ItemCatalog catalog || Game.RollsFor(player) is not { } rolls) return;

            var with = Simulate(catalog, rolls, itemType, mod.Id, count);
            var without = Simulate(catalog, rolls, itemType, "Quality", count);
            if (with is null || without is null) { await Tell(player, $"No base for item type {itemType}."); return; }

            await Tell(player, $"{mod.Id} ({mod.DisplayText}) on {itemType}, {count} crafts each — neutral vs with:");
            foreach (var (name, a, b, format) in Compare(without, with, mod.ModTag))
            {
                string line = $"  {name}: {a.ToString(format)} -> {b.ToString(format)}";
                await Tell(player, line);
                _mod.Log($"necro_sim {mod.Id} {itemType}: {name} {a.ToString(format)} -> {b.ToString(format)}");
            }
        });
    }

    sealed class SimStats
    {
        public int Crafts, Items, Explicits, Prefixes, Fractured, MultiFractured, Sockets, Implicit, Haunted, Corrupted, Influenced;
        public double ExplicitLevel, ValueQuality, ImplicitQuality, DefenceRoll, BaseLevel, LargestLink;
        public readonly Dictionary<string, int> TagMods = new(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, double> TagLevels = new(StringComparer.OrdinalIgnoreCase);
        public readonly HashSet<string> Bases = new(StringComparer.Ordinal);
    }

    static SimStats? Simulate(ItemCatalog catalog, ItemRolls rolls, string itemType, string modId, int count)
    {
        var rng = new Random(1234);
        var stats = new SimStats();
        var graves = new Dictionary<int, CorpseEntry> { [0] = new() { Level = 83, ModId = modId, Family = "Humanoid" } };
        var summary = SummarizeGraves(graves);
        string type = summary.BaseClass ?? itemType;
        for (int c = 0; c < count; c++)
        {
            if (PickCraftBaseType(catalog, type, summary, rng) is not { } baseType) return null;
            stats.Crafts++;
            // As the Exorcism: extra items, then a split or mirrored copy of each.
            int items = 1 + summary.ExtraItemChance / 100 + (rng.Next(100) < summary.ExtraItemChance % 100 ? 1 : 0);
            items = Math.Clamp(items, 1, 4);
            for (int i = 0; i < items; i++)
            {
                var item = RollExorcisedItem(catalog, rolls, baseType, summary, rng);
                Count(stats, catalog, baseType, item);
                if (summary.SplitChance > 0 && rng.Next(100) < Math.Min(100, summary.SplitChance)) Count(stats, catalog, baseType, item);
                if (summary.MirrorChance > 0 && rng.Next(100) < Math.Min(100, summary.MirrorChance)) Count(stats, catalog, baseType, item);
            }
        }
        return stats;
    }

    static void Count(SimStats s, ItemCatalog catalog, ItemCatalog.BaseType baseType, Item item)
    {
        s.Items++;
        s.Bases.Add(baseType.Id);
        s.BaseLevel += baseType.DropLevel;
        s.DefenceRoll += item.DefenceBaseRoll;
        if (item.Corrupted) s.Corrupted++;
        if (item.Influences != ItemInfluence.None) s.Influenced++;
        s.Sockets += item.Sockets.Count;
        s.LargestLink += item.Links is { Count: > 0 } links ? links.Max() : item.Sockets.Count > 0 ? 1 : 0;
        s.Fractured += item.FracturedCount;
        if (item.FracturedCount >= 2) s.MultiFractured++;
        foreach (var m in item.Mods)
        {
            if (catalog.Mods.ByHash(m.Hash) is not { } mod) continue;
            double quality = ValueQuality(mod, m.Values);
            if (m.Section == ModSection.Implicit) { s.Implicit++; s.ImplicitQuality += quality; continue; }
            if (m.Section != ModSection.Explicit) continue;
            s.Explicits++;
            if (mod.GenerationType == ItemRolls.Prefix) s.Prefixes++;
            s.ExplicitLevel += mod.Level;
            s.ValueQuality += quality;
            if (mod.Id.StartsWith("NecropolisCrafting", StringComparison.Ordinal)) s.Haunted++;
            // The game's own modifier tags (ModType tags), not the craft's matching, so the check is independent.
            foreach (string tag in mod.Tags)
            {
                s.TagMods[tag] = s.TagMods.GetValueOrDefault(tag) + 1;
                s.TagLevels[tag] = s.TagLevels.GetValueOrDefault(tag) + mod.Level;
            }
        }
    }

    /// <summary>Where a modifier's values sit in its ranges: 0 the worst roll, 1 the best (fixed values count as 1).</summary>
    static double ValueQuality(ModCatalog.Mod mod, IReadOnlyList<int> values)
    {
        double sum = 0; int n = 0;
        for (int i = 0; i < mod.Stats.Count && i < values.Count; i++)
        {
            int lo = Math.Min(mod.Stats[i].Min, mod.Stats[i].Max), hi = Math.Max(mod.Stats[i].Min, mod.Stats[i].Max);
            sum += hi == lo ? 1 : (Math.Abs(values[i]) - Math.Abs(lo)) / (double)(Math.Abs(hi) - Math.Abs(lo));
            n++;
        }
        return n == 0 ? 1 : Math.Clamp(sum / n, 0, 1);
    }

    static IEnumerable<(string Name, double A, double B, string Format)> Compare(SimStats a, SimStats b, string tag)
    {
        double Per(SimStats s, double v, int by) => by == 0 ? 0 : v / by;
        yield return ("items per craft", Per(a, a.Items, a.Crafts), Per(b, b.Items, b.Crafts), "0.00");
        yield return ("explicit mods per item", Per(a, a.Explicits, a.Items), Per(b, b.Explicits, b.Items), "0.00");
        yield return ("prefix share", Per(a, a.Prefixes, a.Explicits), Per(b, b.Prefixes, b.Explicits), "P1");
        yield return ("avg explicit mod level (tier)", Per(a, a.ExplicitLevel, a.Explicits), Per(b, b.ExplicitLevel, b.Explicits), "0.0");
        yield return ("explicit value rolls (0 worst, 1 best)", Per(a, a.ValueQuality, a.Explicits), Per(b, b.ValueQuality, b.Explicits), "0.000");
        yield return ("implicits per item", Per(a, a.Implicit, a.Items), Per(b, b.Implicit, b.Items), "0.00");
        yield return ("implicit value rolls", Per(a, a.ImplicitQuality, a.Implicit), Per(b, b.ImplicitQuality, b.Implicit), "0.000");
        yield return ("fractured mods per item", Per(a, a.Fractured, a.Items), Per(b, b.Fractured, b.Items), "0.00");
        yield return ("items with 2+ fractured", Per(a, a.MultiFractured, a.Items), Per(b, b.MultiFractured, b.Items), "P1");
        yield return ("sockets per item", Per(a, a.Sockets, a.Items), Per(b, b.Sockets, b.Items), "0.00");
        yield return ("largest link group", Per(a, a.LargestLink, a.Items), Per(b, b.LargestLink, b.Items), "0.00");
        yield return ("base defence roll (0-31)", Per(a, a.DefenceRoll, a.Items), Per(b, b.DefenceRoll, b.Items), "0.0");
        yield return ("base level", Per(a, a.BaseLevel, a.Items), Per(b, b.BaseLevel, b.Items), "0.0");
        yield return ("distinct bases", a.Bases.Count, b.Bases.Count, "0");
        yield return ("Haunted mods per item", Per(a, a.Haunted, a.Items), Per(b, b.Haunted, b.Items), "0.000");
        yield return ("corrupted", Per(a, a.Corrupted, a.Items), Per(b, b.Corrupted, b.Items), "P1");
        yield return ("influenced", Per(a, a.Influenced, a.Items), Per(b, b.Influenced, b.Items), "P1");
        if (!string.IsNullOrEmpty(tag))
            yield return ($"share of mods tagged \"{tag}\"", Per(a, a.TagMods.GetValueOrDefault(tag), a.Explicits),
                Per(b, b.TagMods.GetValueOrDefault(tag), b.Explicits), "P1");
        if (!string.IsNullOrEmpty(tag))
            yield return ($"avg level of mods tagged \"{tag}\"", Per(a, a.TagLevels.GetValueOrDefault(tag), a.TagMods.GetValueOrDefault(tag)),
                Per(b, b.TagLevels.GetValueOrDefault(tag), b.TagMods.GetValueOrDefault(tag)), "0.0");
    }
}
