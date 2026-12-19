using System.Text.Json;
using GameServer.Core;

namespace LocalExile.Mods.Necropolis;

/// <summary>
/// Loads and indexes the 3.24 Necropolis game tables from <c>client.db</c>:
/// <c>NecropolisCraftingMods</c>, <c>NecropolisCraftItemTypes</c>, <c>NecropolisUniqueCrafts</c>,
/// <c>ItemisedNecropolisPacks</c>, <c>NecropolisPackMods</c>, and <c>BaseItemTypes</c>.
/// </summary>
public static class NecropolisData
{
    public sealed record CraftMod(
        int Row,
        string Id,
        int[] Stats,
        int[] StatValues,
        int? CraftingItemType,
        int Category, // 0 = item mod, 1 = graveyard meta (row/col/family/not-consumed), 2 = unique craft
        bool CorpsesNotConsumed,
        int MatchingMonsters,
        string DisplayText,
        string ModTag,
        string EffectKind,
        int EffectValue,
        string FamilyTarget);

    public sealed record CraftItemType(
        int Row,
        string Id,
        string Name,
        int Group, // 0 = Armour, 1 = Weapon/Unique, 2 = Jewellery
        int? ItemClassRow,
        string ExorciseIcon);

    public sealed record AllflamePack(
        int Row,
        int BaseItemRow,
        string ItemId,
        string ItemName,
        int PackRow,
        string Description);

    public sealed record PackModDef(
        string Id,
        string Name,
        string Description,
        bool Devoted,
        int Tier,
        int MonsterLifePct,
        int MonsterDamagePct,
        int QuantityPct,
        int RarityPct,
        int ExperiencePct,
        string? BonusDropKind)
    {
        /// <summary>The NecropolisPackMods row of a retail Lantern modifier (-1: a curated fallback one).</summary>
        public int PackRow { get; init; } = -1;
        /// <summary>The monster stats the modifier gives its pack (Mods row StatsKey/Min/Max), rolled per monster.</summary>
        public IReadOnlyList<(uint Stat, int Min, int Max)> Stats { get; init; } = [];
        /// <summary><c>monster_necropolis_mod_value_+%</c>: the tier's increase to corpse (Unresolved Anguish) and Ember chances.</summary>
        public int ModValuePct { get; init; }
        /// <summary>The BuffDefinitions row a buff modifier shows on its monsters (its stats are in <see cref="Stats"/>).</summary>
        public ushort? BuffRow { get; init; }
        /// <summary>The next and previous tier rows (NecropolisPackMods NextTier/PrevTier), for the tier implicits.</summary>
        public int? NextRow { get; init; }
        public int? PrevRow { get; init; }
        public int Weight { get; init; } = 1;
        public int Level { get; init; }
        /// <summary>The tier's name (NecropolisPackModTiers: Servant-Haunted … Imperator-Haunted, Devoted) and its numeral, 1-based
        /// within Haunted (1..8) or Devoted (1..3).</summary>
        public string TierName { get; init; } = "";
        public int TierNumber { get; init; } = 1;
    }

    public static readonly string[] CorpseFamilies = ["Beast", "Undead", "Humanoid", "Construct", "Demon"];

    public static IReadOnlyList<CraftMod> CraftMods { get; private set; } = [];
    public static IReadOnlyDictionary<string, CraftMod> CraftModsById { get; private set; } = new Dictionary<string, CraftMod>();
    public static IReadOnlyList<CraftItemType> ItemTypes { get; private set; } = [];
    public static IReadOnlyDictionary<string, CraftItemType> ItemTypesById { get; private set; } = new Dictionary<string, CraftItemType>();
    public static IReadOnlyList<AllflamePack> Allflames { get; private set; } = [];
    public static IReadOnlyDictionary<string, AllflamePack> AllflamesByItemId { get; private set; } = new Dictionary<string, AllflamePack>();

    /// <summary>The Lantern's modifiers: the retail ones (NecropolisPackMods, LanternModCatalog) when the tables are there, else
    /// the curated stand-ins below.</summary>
    public static IReadOnlyList<PackModDef> LanternMods => LanternModCatalog.Mods.Count > 0 ? LanternModCatalog.Mods : CuratedLanternMods;

    /// <summary>Curated Haunted (difficulty + corpse/loot) and Devoted (beneficial reward) Lantern modifiers modeled after PoE 3.24,
    /// used only when the client tables lack the retail ones.</summary>
    public static readonly IReadOnlyList<PackModDef> CuratedLanternMods =
    [
        // Haunted modifiers (increase pack danger & corpse/item rewards)
        new("haunted_life", "Haunted by Unyielding Spirits", "Monsters have +40% maximum Life | +25% Item Quantity", false, 2, 40, 10, 25, 20, 15, null),
        new("haunted_dmg", "Haunted by Vengeful Spirits", "Monsters deal +30% increased Damage | +30% Item Rarity", false, 2, 15, 30, 20, 30, 15, null),
        new("haunted_fire", "Haunted by Arsonist Spirits", "Monsters deal extra Fire Damage | Higher chance for Fire Corpses", false, 3, 25, 25, 30, 25, 20, "corpse_fire"),
        new("haunted_cold", "Haunted by Frostbound Spirits", "Monsters deal extra Cold Damage | Higher chance for Cold Corpses", false, 3, 25, 25, 30, 25, 20, "corpse_cold"),
        new("haunted_light", "Haunted by Stormcaller Spirits", "Monsters deal extra Lightning Damage | Higher chance for Lightning Corpses", false, 3, 25, 25, 30, 25, 20, "corpse_lightning"),
        new("haunted_chaos", "Haunted by Blighted Spirits", "Monsters deal extra Chaos Damage | Higher chance for Chaos Corpses", false, 4, 35, 30, 35, 35, 25, "corpse_chaos"),
        new("haunted_phys", "Haunted by Brutal Spirits", "Monsters deal extra Physical Damage | Higher chance for Physical Corpses", false, 3, 30, 30, 30, 25, 20, "corpse_physical"),
        new("haunted_crit", "Haunted by Executioner Spirits", "Monsters have +100% Crit Chance | Higher chance for Critical Corpses", false, 4, 30, 35, 35, 40, 25, "corpse_critical"),
        new("haunted_speed", "Haunted by Restless Spirits", "Monsters have +20% Attack & Cast Speed | Higher chance for Speed Corpses", false, 4, 20, 25, 35, 35, 25, "corpse_speed"),
        new("haunted_allflame", "Haunted by Eternal Cinders", "Monsters are Empowered (+50% Life) | Pack can drop Allflame Embers", false, 5, 50, 30, 40, 40, 30, "allflame"),
        new("haunted_corpse", "Haunted by Gravebound Souls", "Monsters have +35% Life | +100% chance to leave a Necropolis Corpse", false, 4, 35, 20, 25, 25, 20, "corpse_guaranteed"),
        new("haunted_tier", "Haunted by Ancient Nobles", "Monsters are heavily empowered | Corpses drop with +1 Tier Rating", false, 5, 60, 40, 45, 50, 35, "corpse_rare"),

        // Devoted modifiers (purely beneficial rewards, iconic 3.24 Lantern hits!)
        new("devoted_currency", "Devoted to Wealth", "Pack has a chance to drop additional Currency Items", true, 3, 0, 0, 35, 20, 10, "currency"),
        new("devoted_chaos", "Devoted to Chaos", "Pack has a chance to convert drops into Chaos Orbs", true, 4, 0, 0, 30, 20, 10, "chaos"),
        new("devoted_divine", "Devoted to the Divine", "Pack Leader has a chance to drop a Divine Orb!", true, 6, 0, 0, 40, 40, 15, "divine"),
        new("devoted_scarab", "Devoted to the Order", "Pack monsters can drop additional Scarabs", true, 4, 0, 0, 30, 25, 10, "scarab"),
        new("devoted_unique", "Devoted to Legends", "+300% Item Rarity | Pack can drop Unique Items", true, 4, 0, 0, 20, 300, 10, "unique"),
        new("devoted_xp", "Devoted to Wisdom", "+150% Experience gained from Pack monsters", true, 3, 0, 0, 10, 10, 150, null),
        new("devoted_quant", "Devoted to Abundance", "+100% Item Quantity from Pack monsters", true, 3, 0, 0, 100, 50, 10, null),
        new("devoted_allflame", "Devoted to Arimor", "Pack monsters have high chance to drop Allflame Embers & Coffins", true, 5, 0, 0, 35, 35, 15, "allflame"),
        new("devoted_gems", "Devoted to Gemlings", "Pack monsters can drop Quality Skill Gems", true, 3, 0, 0, 20, 25, 10, "gem"),
    ];

    /// <summary>The family corpses' lines, from the game's Metadata/StatDescriptions/necropolis_stat_descriptions.txt, which the
    /// server's stat descriptions (the main file only) do not hold.</summary>
    static readonly Dictionary<string, string> FamilyMemberLines = new(StringComparer.Ordinal)
    {
        ["necropolis_unique_perandus_1"] = "Haunted by Drusia Perandus", ["necropolis_unique_perandus_2"] = "Haunted by Lucilius Perandus",
        ["necropolis_unique_perandus_3"] = "Haunted by Quintio Perandus", ["necropolis_unique_perandus_4"] = "Haunted by Kostian Perandus",
        ["necropolis_unique_phrecia_1"] = "Haunted by Albanus Phrecia", ["necropolis_unique_phrecia_2"] = "Haunted by Valerius Phrecia",
        ["necropolis_unique_phrecia_3"] = "Haunted by Fabricia Phrecia", ["necropolis_unique_phrecia_4"] = "Haunted by Iris Phrecia",
        ["necropolis_unique_veruso_1"] = "Haunted by Hadrius Veruso", ["necropolis_unique_veruso_2"] = "Haunted by Titiana Veruso",
        ["necropolis_unique_veruso_3"] = "Haunted by Claudia Veruso", ["necropolis_unique_veruso_4"] = "Haunted by Fausta Veruso",
        ["necropolis_unique_nevalius_1"] = "Haunted by Lilius Nevalius", ["necropolis_unique_nevalius_2"] = "Haunted by Octavius Nevalius",
        ["necropolis_unique_nevalius_3"] = "Haunted by Marius Nevalius", ["necropolis_unique_nevalius_4"] = "Haunted by Julianis Nevalius",
        ["necropolis_unique_grattus_1"] = "Haunted by Asinia Grattus", ["necropolis_unique_grattus_2"] = "Haunted by Legius Grattus",
        ["necropolis_unique_grattus_3"] = "Haunted by Tyche Grattus", ["necropolis_unique_grattus_4"] = "Haunted by Draven Grattus",
    };

    public static void Load()
    {
        var craftMods = new List<CraftMod>();
        if (ClientTables.TableOrNull("NecropolisCraftingMods") is { } cmTable)
        {
            foreach (var r in cmTable)
            {
                string id = r.TextOrNull("Id") ?? "";
                if (string.IsNullOrEmpty(id) || id is "NULL" or "DoesNothing") continue;
                int[] stats = r.Has("Stats") ? r.Ints("Stats") : [];
                int[] values = r.Has("StatsValues") ? r.Ints("StatsValues") : [];
                int? itemType = r.IntOrNull("CraftingItemType");
                int cat = r.IntOrNull("__col5") ?? 0;
                bool notConsumed = (r.IntOrNull("CorpsesNotConsumed") ?? 0) != 0;
                int matching = r.IntOrNull("MatchingMonsters") ?? 0;
                var (display, tag, kind, val, fam) = DescribeCraftMod(id, values, notConsumed);
                craftMods.Add(new CraftMod(r.Index, id, stats, values, itemType, cat, notConsumed, matching,
                    display, tag, kind, val, fam));
            }
        }
        // A family corpse's line names its member, as the retail corpse does ("Haunted by Drusia Perandus"): the stat
        // description of its necropolis_unique_<family>_<n> stat.
        if (ClientTables.TableOrNull("Stats") is { } statRows)
            for (int i = 0; i < craftMods.Count; i++)
                if (craftMods[i].EffectKind == "unique_lineage" && craftMods[i].Stats.Length > 0
                    && statRows.Row(craftMods[i].Stats[0])?.TextOrNull("Id") is { } sid
                    && (FamilyMemberLines.GetValueOrDefault(sid) ?? LanternModCatalog.DescribeStat(sid, 1)) is { } line)
                    craftMods[i] = craftMods[i] with { DisplayText = $"{line} (Unique Craft)" };
        CraftMods = craftMods;
        CraftModsById = craftMods.ToDictionary(m => m.Id, StringComparer.OrdinalIgnoreCase);

        var itemTypes = new List<CraftItemType>();
        if (ClientTables.TableOrNull("NecropolisCraftItemTypes") is { } itTable)
        {
            foreach (var r in itTable)
            {
                string id = r.TextOrNull("Id") ?? "";
                string name = r.TextOrNull("Name") ?? id;
                if (string.IsNullOrEmpty(id)) continue;
                int group = r.IntOrNull("__col3") ?? 0;
                int? itemClass = r.IntOrNull("ItemClass");
                string icon = r.TextOrNull("ExorciseIcon") ?? "";
                itemTypes.Add(new CraftItemType(r.Index, id, name, group, itemClass, icon));
            }
        }
        ItemTypes = itemTypes;
        ItemTypesById = itemTypes.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);

        // Load Allflame Embers from ItemisedNecropolisPacks + BaseItemTypes
        var allflames = new List<AllflamePack>();
        var baseTypesByRow = new Dictionary<int, (string Id, string Name)>();
        if (ClientTables.TableOrNull("BaseItemTypes") is { } bitTable)
        {
            foreach (var r in bitTable)
            {
                string id = r.TextOrNull("Id") ?? "";
                if (id.StartsWith("Metadata/Items/NecropolisPacks/", StringComparison.Ordinal))
                    baseTypesByRow[r.Index] = (id, r.TextOrNull("Name") ?? id);
            }
        }
        if (ClientTables.TableOrNull("ItemisedNecropolisPacks") is { } inpTable)
        {
            foreach (var r in inpTable)
            {
                int? itemRow = r.IntOrNull("Item");
                int? packRow = r.IntOrNull("Pack");
                if (itemRow is null || packRow is null) continue;
                if (!baseTypesByRow.TryGetValue(itemRow.Value, out var bt)) continue;
                string desc = (r.TextOrNull("Description") ?? "").Replace("\r\n", " | ").Replace("\n", " | ").Trim();
                allflames.Add(new AllflamePack(r.Index, itemRow.Value, bt.Id, bt.Name, packRow.Value, desc));
            }
        }
        Allflames = allflames;
        AllflamesByItemId = allflames
            .GroupBy(a => a.ItemId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        LanternModCatalog.Load();
    }

    static int[] ParseIntArray(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw == "[]") return [];
        try { return JsonSerializer.Deserialize<int[]>(raw) ?? []; }
        catch { return []; }
    }

    static (string Display, string Tag, string Kind, int Value, string Family) DescribeCraftMod(
        string id, int[] values, bool notConsumed)
    {
        int v = values.Length > 0 ? values[0] : 1;

        if (id == "AdditionalExplicitMod") return ("+1 Explicit Modifier", "", "explicit_add", 1, "");
        if (id == "MinusExplicitMod") return ("-1 Explicit Modifier", "", "explicit_add", -1, "");
        if (id == "Quality") return ($"+{v}% Quality (up to 30%)", "", "quality", v, "");
        if (id == "Fracture") return ($"+{v}% chance to Fracture an Explicit Modifier", "", "fracture", v, "");
        if (id == "Split") return ($"+{v}% chance to create a Split copy", "", "split", v, "");
        if (id == "Mirror") return ($"+{v}% chance to create a Mirrored copy", "", "mirror", v, "");
        if (id == "AdditionalItemChance") return ($"+{v}% chance to craft an Additional Item", "", "extra_item", v, "");
        if (id == "ItemLevelPlus") return ($"+{v} to Item Level", "", "ilvl", v, "");
        if (id == "RowEffect") return ($"{v}% increased Effect of Corpses in this Row", "", "row_effect", v, "");
        if (id == "ColumnEffect") return ($"{v}% increased Effect of Corpses in this Column", "", "col_effect", v, "");
        if (id == "ModCondensing") return ($"+{v} to Modifier Tier Rating", "", "tier_all", v, "");
        if (id == "CorruptWithImplicitOutcomeChance") return ("Corrupts Item (+50% chance for Corrupted Implicit)", "", "corrupt", 50, "");
        if (id == "ShaperElderInfluence") return ("Creates a Shaper or Elder Influenced Item", "", "influence_se", 1, "");
        if (id == "ConquerorInfluence") return ("Creates a Conqueror Influenced Item", "", "influence_conq", 1, "");
        if (id is "RerollExplicitValuesKeepBest1" or "RerollExplicitValuesKeepBest2")
            return ($"Reroll Explicit Modifier values {v} times, keeping best", "", "reroll_values", v, "");
        // necropolis_reroll_sockets_x_times / _links_x_times: the value is a count of rerolls, the best kept.
        if (id is "RerollSockets1" or "RerollSockets2")
            return ($"Sockets are rerolled {v} times, keeping the best", "", "reroll_sockets", v, "");
        if (id is "RerollLinks1" or "RerollLinks2")
            return ($"Links are rerolled {v} times, keeping the best", "", "reroll_links", v, "");
        if (id is "RerollBaseDefences1" or "RerollBaseDefences2")
            return ($"Base Defences are rerolled {v} times, keeping the best", "", "reroll_defences", v, "");
        if (id is "RerollImplicits1" or "RerollImplicits2")
            return ($"Implicit Modifier values are rerolled {v} times, keeping the best", "", "reroll_implicits", v, "");
        // ExclusiveMods: necropolis_can_roll_exclusive_mods 1 and necropolis_exclusive_mod_weight_+% (50 / 150).
        if (id is "ExclusiveMods1" or "ExclusiveMods2")
        {
            int weight = values.Length > 1 ? values[1] : 0;
            return ($"Can roll Haunted Modifiers ({weight}% increased chance)", "", "exclusive_mods", weight, "");
        }
        if (id is "RequiresStr" or "RequiresDex" or "RequiresInt" or "DoesntRequireStr" or "DoesntRequireDex" or "DoesntRequireInt")
        {
            bool not = id.StartsWith("Doesnt", StringComparison.Ordinal);
            string attr = id[^3..];
            string name = attr switch { "Str" => "Strength", "Dex" => "Dexterity", _ => "Intelligence" };
            return (not ? $"Base Type does not require {name}" : $"Base Type requires {name}", "", "attr_req", 1, (not ? "-" : "+") + attr);
        }
        if (id == "ReplaceWithRandomMod") return ("When buried, becomes a random Corpse (rarer crafts more common)", "", "random_when_buried", 1, "");
        if (id == "ReplaceWithRandomModAOE") return ("When buried, this and adjacent Corpses become random Corpses", "", "random_aoe_when_buried", 1, "");
        if (id == "Talisman") return ("Creates a Talisman", "", "base_group", 1, "Talisman");
        if (id == "MinionWand") return ("Creates a Minion Wand", "", "base_group", 1, "MinionWand");
        if (id == "RitualArmour") return ("Creates a Ritual Base Type", "", "base_group", 1, "Ritual");
        if (id == "WardArmour") return ("Creates a Ward Base Type", "", "base_group", 1, "Ward");
        if (id == "HeistWeapon") return ("Creates an Experimented Base Type", "", "base_group", 1, "Experimented");
        // Ruthless only (the *HardMode corpse set): a ring, amulet or belt.
        if (id is "RuthlessRing" or "RuthlessAmulet" or "RuthlessBelt") return ($"Creates a {id[8..]}", "", "base_class", 1, id[8..]);
        // The vendor sell-price implicit has no vendor rule on this server: never rolled.
        if (id == "SellPriceImplicitIf2MatchingMonsters") return ("Adds a Sell Price Implicit (not available)", "", "unsupported", 1, "");
        if (id == "MinSocketsUpTo4") return ("Minimum 4 Linked Sockets", "", "min_links", 4, "");
        if (id == "MinSocketsUpTo5") return ("Minimum 5 Linked Sockets", "", "min_links", 5, "");
        if (id == "MinSocketsUpTo6") return ("Minimum 6 Linked Sockets", "", "min_links", 6, "");
        if (id is "MorePrefixWeighting1" or "MorePrefixWeighting2") return ($"+{v}% chance for Prefix Modifiers", "prefix", "more_prefix", v, "");
        if (id is "MoreSuffixWeighting1" or "MoreSuffixWeighting2") return ($"+{v}% chance for Suffix Modifiers", "suffix", "more_suffix", v, "");

        // Family effect / not consumed
        foreach (string fam in CorpseFamilies)
        {
            if (id.Equals($"{fam}CorpseEffect", StringComparison.OrdinalIgnoreCase))
                return ($"{v}% increased Effect of Adjacent {fam} Corpses", "", "adj_family_effect", v, fam);
            if (id.Equals($"{fam}CorpsesNotConsumed", StringComparison.OrdinalIgnoreCase))
                return ($"{v}% chance for {fam} Corpses to not be Consumed", "", "not_consumed", v, fam);
        }

        // More / Rarer / Condensing by tag
        string[] tags = ["Physical", "Fire", "Cold", "Lightning", "Chaos", "Life", "Mana", "Attack", "Caster",
            "Elemental", "Defences", "Critical", "Speed", "Attribute", "Resistance", "Gem", "Minion"];
        foreach (string tag in tags)
        {
            if (id.StartsWith($"More{tag}ModWeighting", StringComparison.OrdinalIgnoreCase))
                return ($"{v}% increased chance of {tag} Modifiers", tag.ToLowerInvariant(), "more_tag", v, "");
            if (id.StartsWith($"Rarer{tag}ModWeighting", StringComparison.OrdinalIgnoreCase))
                return ($"{v}% scarcer {tag} Modifiers", tag.ToLowerInvariant(), "rarer_tag", v, "");
            if (id.StartsWith($"{tag}ModCondensing", StringComparison.OrdinalIgnoreCase))
                return ($"+{v} to {tag} Modifier Tier Rating", tag.ToLowerInvariant(), "tier_tag", v, "");
        }

        // Special bases
        if (id == "BreachRing") return ("Creates a Breach Ring", "", "base_special", 1, "Breach Ring");
        if (id == "StygianVise") return ("Creates a Stygian Vise", "", "base_special", 1, "Stygian Vise");
        if (id == "BoneRing") return ("Creates a Bone Ring", "", "base_special", 1, "Bone Ring");
        if (id == "GraspingMail") return ("Creates a Grasping Mail", "", "base_special", 1, "Grasping Mail");
        if (id == "SacrificialGarb") return ("Creates a Sacrificial Garb", "", "base_special", 1, "Sacrificial Garb");
        if (id.StartsWith("VermillionRing", StringComparison.Ordinal)) return ("Creates a Vermillion Ring", "", "base_special", 1, "Vermillion Ring");
        if (id.StartsWith("SteelRing", StringComparison.Ordinal)) return ("Creates a Steel Ring", "", "base_special", 1, "Steel Ring");
        if (id.StartsWith("OpalRing", StringComparison.Ordinal)) return ("Creates an Opal Ring", "", "base_special", 1, "Opal Ring");
        if (id.StartsWith("IoliteRing", StringComparison.Ordinal)) return ("Creates an Iolite Ring", "", "base_special", 1, "Iolite Ring");
        if (id.StartsWith("CeruleanRing", StringComparison.Ordinal)) return ("Creates a Cerulean Ring", "", "base_special", 1, "Cerulean Ring");

        // Unique crafts (Perandus, Phrecia, Veruso, Nevalius, Grattus)
        foreach (string family in new[] { "Perandus", "Phrecia", "Veruso", "Nevalius", "Grattus" })
        {
            if (id.StartsWith(family, StringComparison.OrdinalIgnoreCase))
                return ($"Haunted by {family} Lineage (Unique Craft)", "", "unique_lineage", 1, family);
        }

        // necropolis_roll_base_x_times_for_highest_level
        if (id == "RollBaseTypeHigherLevel") return ($"Base Type is rolled {v} times, keeping the highest level", "", "base_higher", v, "");
        return (id, "", "misc", v, "");
    }
}
