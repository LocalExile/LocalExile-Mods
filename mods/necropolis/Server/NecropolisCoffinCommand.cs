using System.Globalization;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace Necropolis;

/// <summary>
/// Smart <c>/necro_coffin</c> command parser and coffin spawner with separated Tag vs. Special
/// modifier validation, intermediate parameter skipping, and English help/error messages.
/// </summary>
internal static class NecropolisCoffinCommand
{
    enum TagModKind { More, Rarer, Tier, Condensing }

    static readonly Dictionary<string, string> CategoryAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["demon"] = "Demon", ["demons"] = "Demon",
        ["construct"] = "Construct", ["constructs"] = "Construct",
        ["undead"] = "Undead",
        ["beast"] = "Beast", ["beasts"] = "Beast",
        ["humanoid"] = "Humanoid", ["humanoids"] = "Humanoid",
        ["eldritch"] = "Eldritch",
    };

    static readonly Dictionary<string, string> TagAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["life"] = "Life",
        ["mana"] = "Mana",
        ["speed"] = "Speed",
        ["crit"] = "Critical", ["critical"] = "Critical",
        ["fire"] = "Fire",
        ["cold"] = "Cold",
        ["lightning"] = "Lightning", ["light"] = "Lightning",
        ["chaos"] = "Chaos",
        ["physical"] = "Physical", ["phys"] = "Physical",
        ["defence"] = "Defences", ["defences"] = "Defences", ["defense"] = "Defences", ["defenses"] = "Defences", ["def"] = "Defences",
        ["attribute"] = "Attribute", ["attributes"] = "Attribute", ["attr"] = "Attribute",
        ["resistance"] = "Resistance", ["resistances"] = "Resistance", ["res"] = "Resistance", ["resist"] = "Resistance",
        ["gem"] = "Gem", ["gems"] = "Gem",
        ["caster"] = "Caster",
        ["attack"] = "Attack",
        ["minion"] = "Minion", ["minions"] = "Minion",
        ["elemental"] = "Elemental", ["ele"] = "Elemental",
    };

    static readonly Dictionary<string, TagModKind> TagModAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["more"] = TagModKind.More, ["increased"] = TagModKind.More, ["inc"] = TagModKind.More,
        ["rarer"] = TagModKind.Rarer, ["scarcer"] = TagModKind.Condensing,
        ["tier"] = TagModKind.Tier,
        ["cond"] = TagModKind.Condensing, ["condensing"] = TagModKind.Condensing,
    };

    static readonly Dictionary<string, string[]> SpecialAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["fracture"] = ["Fracture"], ["frac"] = ["Fracture"], ["fractured"] = ["Fracture"],
        ["split"] = ["Split"],
        ["mirror"] = ["Mirror"], ["mirrored"] = ["Mirror"],
        ["copy"] = ["AdditionalItemChance"], ["additionalcopy"] = ["AdditionalItemChance"], ["additionalitem"] = ["AdditionalItemChance"],
        ["explicit"] = ["AdditionalExplicitMod"], ["addexplicit"] = ["AdditionalExplicitMod"], ["explicitmod"] = ["AdditionalExplicitMod"],
        ["quality"] = ["Quality"], ["qual"] = ["Quality"],
        ["links"] = ["MinSocketsUpTo6", "MinSocketsUpTo5", "RerollLinks2", "RerollLinks1"],
        ["sockets"] = ["MinSocketsUpTo6", "MinSocketsUpTo5", "RerollSockets2", "RerollSockets1"],
        ["link"] = ["RerollLinks2", "MinSocketsUpTo6"],
        ["socket"] = ["MinSocketsUpTo6", "RerollSockets2"],
        ["influence"] = ["ShaperElderInfluence", "ConquerorInfluence"], ["inf"] = ["ShaperElderInfluence", "ConquerorInfluence"],
        ["shaper"] = ["ShaperElderInfluence"], ["elder"] = ["ShaperElderInfluence"], ["conqueror"] = ["ConquerorInfluence"],
        ["unique"] = ["Perandus1", "Veruso1", "Phrecia1", "Nevalius1", "Grattus1"],
        ["adj"] = ["BeastCorpseEffect", "UndeadCorpseEffect", "HumanoidCorpseEffect", "ConstructCorpseEffect", "DemonCorpseEffect"],
        ["adjacent"] = ["BeastCorpseEffect", "UndeadCorpseEffect", "HumanoidCorpseEffect", "ConstructCorpseEffect", "DemonCorpseEffect"],
        ["row"] = ["RowEffect"], ["roweffect"] = ["RowEffect"],
        ["col"] = ["ColumnEffect"], ["column"] = ["ColumnEffect"], ["columneffect"] = ["ColumnEffect"],
        ["base"] = ["RollBaseTypeHigherLevel", "BreachRing", "StygianVise", "Talisman", "BoneRing", "MinionWand", "RitualArmour", "WardArmour", "HeistWeapon", "GraspingMail", "SacrificialGarb"],
        ["breachring"] = ["BreachRing"], ["stygianvise"] = ["StygianVise"], ["talisman"] = ["Talisman"],
        ["bonering"] = ["BoneRing"], ["minionwand"] = ["MinionWand"], ["ritualarmour"] = ["RitualArmour"],
        ["wardarmour"] = ["WardArmour"], ["heistweapon"] = ["HeistWeapon"], ["graspingmail"] = ["GraspingMail"],
        ["sacrificialgarb"] = ["SacrificialGarb"], ["higherlevel"] = ["RollBaseTypeHigherLevel"],
    };

    static readonly string[] AllTags =
    [
        "Life", "Mana", "Speed", "Critical", "Fire", "Cold", "Lightning", "Chaos",
        "Physical", "Defences", "Attribute", "Resistance", "Gem", "Caster", "Attack", "Minion", "Elemental",
    ];

    public static async Task ExecuteAsync(Player player, string[] args, NecropolisMorgueUI? morgueUi)
    {
        if (player.Commands is null)
            return;

        if (args.Length == 0 || (args.Length == 1 && args[0].Equals("help", StringComparison.OrdinalIgnoreCase)))
        {
            await SendHelpAsync(player);
            return;
        }

        var catalog = NecropolisCatalog.Current;
        var rng = Random.Shared;

        int? parsedLevel = null;
        int? parsedAmount = null;
        string? categoryName = null;
        string? tagName = null;
        string? tagToken = null;
        TagModKind? tagMod = null;
        string? tagModToken = null;
        string? specialKey = null;
        string? specialToken = null;
        NecropolisCraftingModEntry? exactMod = null;

        for (int i = 0; i < args.Length; i++)
        {
            string token = args[i].Trim();
            if (string.IsNullOrEmpty(token))
                continue;

            if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int num))
            {
                bool anyKeywordSeen = categoryName is not null || tagName is not null || tagMod is not null || specialKey is not null || exactMod is not null;
                if (i == 0 && !anyKeywordSeen && parsedLevel is null)
                {
                    parsedLevel = Math.Clamp(num, 1, 100);
                }
                else if (parsedAmount is null)
                {
                    parsedAmount = Math.Clamp(num, 1, 50);
                }
                else
                {
                    await player.Commands.Reply($"Unexpected extra number '{token}'. Type '/necro_coffin help' for usage.");
                    return;
                }
                continue;
            }

            if (CategoryAliases.TryGetValue(token, out string? cat))
            {
                categoryName = cat;
                continue;
            }

            if (TagAliases.TryGetValue(token, out string? tag))
            {
                tagName = tag;
                tagToken = token;
                continue;
            }

            if (TagModAliases.TryGetValue(token, out var tm))
            {
                tagMod = tm;
                tagModToken = token;
                continue;
            }

            if (SpecialAliases.ContainsKey(token))
            {
                specialKey = token.ToLowerInvariant();
                specialToken = token;
                continue;
            }

            if (catalog.CraftingModById.TryGetValue(token, out var foundById))
            {
                exactMod = foundById;
                continue;
            }

            await player.Commands.Reply(
                $"Unknown parameter '{token}'. Type '/necro_coffin help' to see valid categories, tags, and modifiers.");
            return;
        }

        // Validation: Tag/TagMod cannot be combined with Special
        if ((tagName is not null || tagMod is not null) && (specialKey is not null || exactMod is not null))
        {
            string tagDesc = tagToken ?? tagModToken ?? "tag";
            string specDesc = specialToken ?? exactMod?.Id ?? "special";
            int lvlExample = parsedLevel ?? 84;
            string catExample = categoryName ?? "Demon";
            await player.Commands.Reply(
                $"Invalid combination: '{specDesc}' is a global special modifier and cannot be combined with tag '{tagDesc}'. " +
                $"Use '/necro_coffin {lvlExample} {catExample} {specDesc}' or combine '{tagDesc}' with: More, Rarer, Tier, Cond.");
            return;
        }

        int areaLevel = ServerLevels.AreaLevel(player.Layout.Id);
        int corpseLevel = parsedLevel ?? Math.Clamp(areaLevel > 0 ? areaLevel : rng.Next(68, 85), 1, 100);
        int amount = parsedAmount ?? 1;

        CorpseTypeTagEntry corpseType;
        if (categoryName is not null && catalog.CorpseTypeByName.TryGetValue(categoryName, out var resolvedCat))
        {
            corpseType = resolvedCat;
        }
        else if (catalog.CorpseTypes.Count > 0)
        {
            corpseType = catalog.CorpseTypes[rng.Next(catalog.CorpseTypes.Count)];
        }
        else
        {
            corpseType = catalog.ResolveCorpseType(null);
        }

        NecropolisCraftingModEntry? mod = null;
        if (exactMod is not null)
        {
            mod = exactMod;
        }
        else if (specialKey is not null)
        {
            string[] candidates = SpecialAliases[specialKey];
            var validMods = candidates
                .Select(id => catalog.CraftingModById.GetValueOrDefault(id))
                .Where(m => m is not null)
                .ToList();
            if (validMods.Count > 0)
                mod = validMods[rng.Next(validMods.Count)];
        }
        else if (tagName is not null || tagMod is not null)
        {
            if (tagName is not null && tagMod is not null)
            {
                mod = ResolveTagMod(catalog, tagName, tagMod.Value, rng);
                if (mod is null)
                {
                    var available = Enum.GetValues<TagModKind>()
                        .Where(k => ResolveTagMod(catalog, tagName, k, rng) is not null)
                        .Select(k => k.ToString());
                    await player.Commands.Reply(
                        $"No modifier found for tag '{tagName}' with '{tagModToken}'. Available for '{tagName}': {string.Join(", ", available)}.");
                    return;
                }
            }
            else if (tagName is not null)
            {
                TagModKind[] kinds = [TagModKind.More, TagModKind.Rarer, TagModKind.Condensing];
                var valid = kinds
                    .Select(k => ResolveTagMod(catalog, tagName, k, rng))
                    .Where(m => m is not null)
                    .ToList();
                if (valid.Count > 0)
                    mod = valid[rng.Next(valid.Count)];
            }
            else if (tagMod is not null)
            {
                if (tagMod.Value == TagModKind.Tier)
                {
                    mod = catalog.CraftingModById.GetValueOrDefault("ModCondensing");
                }
                else
                {
                    var valid = AllTags
                        .Select(t => ResolveTagMod(catalog, t, tagMod.Value, rng))
                        .Where(m => m is not null)
                        .ToList();
                    if (valid.Count > 0)
                        mod = valid[rng.Next(valid.Count)];
                }
            }
        }
        else
        {
            mod = catalog.RollCraftingMod(corpseLevel, rng);
        }

        if (mod is null)
        {
            await player.Commands.Reply("No matching Necropolis crafting modifier is available.");
            return;
        }

        var (sampleVarietyId, sampleHash16) = catalog.SampleVarietyForCorpseType(corpseType);
        var itemsCatalog = global::Game.ItemsFor(player);
        var modPlayer = Program.PlayerOf(player);
        var inv = global::Game.ItemsOf(player);
        byte targetRow = PlayerInventories.MainInventory;

        int inInv = 0;
        int onGround = 0;
        for (int n = 0; n < amount; n++)
        {
            var coffin = NecropolisCoffin.Create(itemsCatalog, corpseLevel, corpseType, sampleVarietyId, sampleHash16, mod);
            if (inv.Fits(targetRow, coffin, global::Game.ShapeOf))
            {
                var placed = inv.AddStacked(targetRow, coffin, global::Game.ShapeOf);
                List<uint> removed = [.. placed.Changed.Select(i => i.Id)];
                List<InventoryItem> added = [.. placed.Changed, .. placed.Added];
                await modPlayer.Send(
                    InstanceItems.InventoryChange(PlayerInventories.InventoryId(targetRow), inv.NextRevision(targetRow), removed, added),
                    $"0x00bf /necro_coffin {mod.Id}");
                inInv++;
            }
            else if (player.Instance is { } instance)
            {
                var at = modPlayer.Position;
                var (x, y) = player.Layout.Walkable is { } walks && !walks(at.X, at.Y) ? player.Layout.Near(at) : at;
                var ground = new WorldItemObject(x, y, coffin);
                uint id = instance.Ground.Add(ground, player, shared: false);
                await global::Game.SendWorldCreate(player, id,
                    () => InstanceEntities.CreateObject(id, InstanceEntities.ObjectTypeHash(WorldItemObject.MetadataPath), ground.Blob(justDropped: true)),
                    $"0x02bb /necro_coffin 0x{id:x} at ({x}, {y})", wake: true, awaitBirth: false);
                onGround++;
            }
        }

        if (morgueUi is not null && inInv > 0)
            await morgueUi.PushMorgueStateAsync(player);

        string summary = NecropolisCoffin.FormatNote(corpseLevel, corpseType.Name, mod.Id, NecropolisCoffin.BuildStats(mod));
        string locInfo = onGround > 0 ? $" ({inInv} in inventory, {onGround} dropped on ground)" : "";
        await player.Commands.Reply($"Spawned {amount}x Filled Coffin{locInfo}: {summary}");
    }

    static NecropolisCraftingModEntry? ResolveTagMod(NecropolisCatalogSnapshot catalog, string tag, TagModKind kind, Random rng)
    {
        string[] candidateIds = kind switch
        {
            TagModKind.More => [$"More{tag}ModWeighting2", $"More{tag}ModWeighting1"],
            TagModKind.Rarer or TagModKind.Tier => [$"Rarer{tag}ModWeighting2", $"Rarer{tag}ModWeighting1"],
            TagModKind.Condensing => [$"{tag}ModCondensing2", $"{tag}ModCondensing1"],
            _ => [],
        };

        var matches = candidateIds
            .Select(id => catalog.CraftingModById.GetValueOrDefault(id))
            .Where(m => m is not null)
            .ToList();

        return matches.Count > 0 ? matches[rng.Next(matches.Count)] : null;
    }

    static async Task SendHelpAsync(Player player)
    {
        if (player.Commands is null)
            return;

        await player.Commands.Reply("=== /necro_coffin Smart Constructor ===");
        await player.Commands.Reply("  Tag syntax:     /necro_coffin [iLVL] [Category] [Tag] [TagMod] [Amount]");
        await player.Commands.Reply("  Special syntax: /necro_coffin [iLVL] [Category] [Special] [Amount]");
        await player.Commands.Reply("  Examples: /necro_coffin 84 Demon Speed More 3 | /necro_coffin 84 Rarer | /necro_coffin 84 Mirror 2");
        await player.Commands.Reply("  Categories: Demon, Construct, Undead, Beast, Humanoid, Eldritch");
        await player.Commands.Reply("  Tags: Life, Mana, Speed, Crit, Fire, Cold, Lightning, Chaos, Physical, Defences, Attribute, Resistance, Gem, Caster, Attack, Minion, Elemental");
        await player.Commands.Reply("  Tag Modifiers (tag only): More (Increased), Rarer (Scarcer), Tier, Cond (Condensing)");
        await player.Commands.Reply("  Special Modifiers (no tag): Fracture, Split, Mirror, Copy, Explicit, Quality, Links, Sockets, Influence, Unique, Adj, Row, Col, Base");
    }
}
