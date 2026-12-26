using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Necropolis;

/// <summary>
/// The Devoted modifiers' reward stats the server has no rule for, applied to a Devoted pack's kills: "chance to drop an
/// additional &lt;currency&gt;", "chance to convert &lt;weapons|armour|jewellery&gt; into &lt;currency&gt;" and "dropped
/// items are converted to Divination Cards / Scarabs / Maps". The rest of a Devoted modifier (item quantity, rarity,
/// experience) are ordinary monster stats the kill rewards already read.
/// </summary>
public sealed partial class NecropolisMod
{
    /// <summary>The currencies the Devoted stats name, by the stat's suffix.</summary>
    static readonly Dictionary<string, string> DevotedCurrencies = new(StringComparer.Ordinal)
    {
        ["orb_of_annulment"] = "Orb of Annulment", ["vaal_orb"] = "Vaal Orb", ["enkindling_orb"] = "Enkindling Orb",
        ["instilling_orb"] = "Instilling Orb", ["orb_of_regret"] = "Orb of Regret", ["glassblowers_bauble"] = "Glassblower's Bauble",
        ["gemcutters_prism"] = "Gemcutter's Prism", ["chaos_orb"] = "Chaos Orb", ["divine_orb"] = "Divine Orb",
        ["orb_of_binding"] = "Orb of Binding", ["orb_of_unmaking"] = "Orb of Unmaking", ["cartographers_chisel"] = "Cartographer's Chisel",
        ["orb_of_alteration"] = "Orb of Alteration", ["blessed_orb"] = "Blessed Orb", ["orb_of_scouring"] = "Orb of Scouring",
        ["chromatic_orb"] = "Chromatic Orb", ["fusing_orb"] = "Orb of Fusing", ["jewellers_orb"] = "Jeweller's Orb",
        ["exalted_orb"] = "Exalted Orb", ["regal_orb"] = "Regal Orb",
    };

    /// <summary>Stats a Devoted modifier gives that this file applies (the stat key → what it does).</summary>
    static readonly Lazy<Dictionary<uint, (string Kind, string Arg)>> DevotedStats = new(() =>
    {
        var map = new Dictionary<uint, (string, string)>();
        foreach (var (suffix, _) in DevotedCurrencies)
        {
            map[Stat.Of($"chance_%_to_drop_additional_{suffix}")] = ("extra", suffix);
            foreach (string cls in (string[])["weapon", "armour", "jewellery"])
                map[Stat.Of($"chance_%_to_convert_{cls}_to_{suffix}")] = ("convert:" + cls, suffix);
        }
        map[Stat.Of("dropped_items_are_converted_to_divination_cards")] = ("all", "cards");
        map[Stat.Of("dropped_items_are_converted_to_scarabs_based_on_rarity")] = ("all", "scarabs");
        map[Stat.Of("dropped_items_are_converted_to_maps")] = ("all", "maps");
        return map;
    });

    /// <summary>The stat ids no rule implements yet: a Lantern modifier with any of them is not rolled, so the Lantern
    /// never shows an effect that does nothing.</summary>
    public static readonly HashSet<string> UnsupportedLanternStats = new(StringComparer.Ordinal)
    {
        "necropolis_meteor_shower_on_pack_death", "necropolis_pack_monster_level_+", "maximum_life_+%_per_alive_packmate",
        "attack_and_cast_speed_+%_per_alive_packmate", "damage_+%_final_to_grant_packmate_on_death",
        "maximum_life_+%_to_grant_packmate_on_death", "attack_and_cast_speed_+%_to_grant_packmate_on_death",
        "grant_other_packs_+%_final_multiplier_on_pack_killed", "final_pack_summons_nameless_seer", "pack_create_lesser_shrine_on_death",
        "necropolis_tormented_spirit_on_pack_death", "necropolis_corrupting_tempest_on_pack_death", "pack_is_tormented",
        "pack_upgrade_to_magic_chance_%", "pack_upgrade_to_rare_chance_%", "monster_converts_on_death",
        "pack_accompanied_by_a_map_boss", "pack_accompanied_by_a_harbinger", "pack_accompanied_by_a_rogue_exile",
    };

    /// <summary>A Devoted pack's <c>pack_size_+%</c> (applied with the map implicit, HookAllflame).</summary>
    static readonly Lazy<uint> PackSizeStat = new(() => Stat.Of("pack_size_+%"));

    static int PackSizeOf(LanternSlot slot) =>
        slot.PackSizePct + slot.Mod.Stats.Where(s => s.Stat == PackSizeStat.Value).Sum(s => s.Max);

    void DevotedDrops(Player player, LanternSlot slot, DropRoll drops, Random rng)
    {
        if (!slot.Mod.Devoted || Game.ItemsFor(player) is not { } catalog) return;
        foreach (var (stat, min, max) in slot.Mod.Stats)
        {
            if (!DevotedStats.Value.TryGetValue(stat, out var rule)) continue;
            int chance = max > min ? rng.Next(min, max + 1) : max;
            string currency = DevotedCurrencies.GetValueOrDefault(rule.Arg, "");
            switch (rule.Kind)
            {
                case "extra":
                    if (rng.Next(100) < chance && currency.Length > 0) drops.Items.Add(currency);
                    break;
                case var k when k.StartsWith("convert:", StringComparison.Ordinal):
                    if (catalog.All.FirstOrDefault(b => b.Name == currency && b.Supported) is not { } orb) break;
                    string cls = k["convert:".Length..];
                    drops.Changes.Add((x, r) => [IsClass(x.Type, cls) && r.Next(100) < chance ? new ItemDrops.Drop(ItemCatalog.Create(orb), orb) : x]);
                    break;
                case "all":
                    string kind = rule.Arg;
                    int level = Math.Max(1, drops.Monster.Level);
                    drops.Changes.Add((x, r) => x.Type.Class == ItemDrops.GoldClass || x.Type.Stackable && kind != "maps" ? [x]
                        : ConvertDrop(player, catalog, kind, level, r) is { } converted ? [converted] : [x]);
                    break;
            }
        }
    }

    static bool IsClass(ItemCatalog.BaseType t, string cls) => cls switch
    {
        "jewellery" => t.Class is "Ring" or "Amulet" or "Belt",
        "weapon" => t.Components.Contains("Weapon"),
        "armour" => t.Components.Contains("Armour") || t.Class is "Shield",
        _ => false,
    };

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ItemCatalog, Dictionary<string, List<ItemCatalog.BaseType>>> ConvertPools = [];

    /// <summary>A drop of a Devoted "dropped items are converted to …" pack: a Divination Card, a Scarab (the drop table's own
    /// pick) or a Map, at or below the monster's level.</summary>
    static ItemDrops.Drop? ConvertDrop(Player player, ItemCatalog catalog, string kind, int level, Random rng)
    {
        if (kind == "scarabs") return Game.DropsFor(player).Scarab(rng, level);
        var pools = ConvertPools.GetValue(catalog, c => new Dictionary<string, List<ItemCatalog.BaseType>>
        {
            ["cards"] = [.. c.All.Where(b => b.Class == "DivinationCard" && b.Supported && b.DropLevel >= 1 && b.Name.Length > 0)],
            ["maps"] = [.. c.All.Where(b => b.Class == "Map" && b.Supported && b.DropLevel >= 1 && b.Name.Length > 0 && !b.Id.Contains("Unique"))],
        });
        var pool = pools.GetValueOrDefault(kind)?.Where(b => b.DropLevel <= level).ToList();
        if (pool is not { Count: > 0 }) return null;
        var pick = pool[rng.Next(pool.Count)];
        return new ItemDrops.Drop(ItemCatalog.Create(pick) with { ItemLevel = (byte)Math.Clamp(level, 1, 100) }, pick);
    }
}
