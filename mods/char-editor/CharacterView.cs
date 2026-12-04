using System.Text.Json.Nodes;
using GameServer.Core.Protocol.Instance;
using Rows = PlayerInventories;

namespace LocalExile.Mods.CharEditor;

/// <summary>The character in game as the page shows it: its equipment rows, flasks and main inventory, each item with
/// what the panel edits (<see cref="ItemCodec.ToSpec"/>) and what it draws (names, sockets, gems, value ranges).</summary>
static class CharacterView
{
    /// <summary>The rows the editor shows and edits, with the page's name for each.</summary>
    internal static readonly (byte Row, string Name)[] EditedRows =
    [
        (Rows.Weapon1, "Weapon"), (Rows.Offhand1, "Offhand"), (Rows.Weapon2, "Weapon (swap)"), (Rows.Offhand2, "Offhand (swap)"),
        (Rows.Helmet, "Helmet"), (Rows.BodyArmour, "Body Armour"), (Rows.Gloves, "Gloves"), (Rows.Boots, "Boots"),
        (Rows.Belt, "Belt"), (Rows.Amulet, "Amulet"), (Rows.Ring1, "Ring"), (Rows.Ring2, "Ring"), (Rows.Ring3, "Ring 3"),
        (Rows.Flask, "Flasks"), (Rows.MainInventory, "Inventory"),
    ];

    internal static bool Edited(byte row) => EditedRows.Any(r => r.Row == row);

    public static JsonObject Of(Player player)
    {
        var items = ItemsOf(player);
        var rows = new JsonArray();
        foreach (var (row, name) in EditedRows)
            rows.Add(new JsonObject
            {
                ["row"] = row,
                ["name"] = name,
                ["items"] = new JsonArray([.. items.Items(row).Select(it => (JsonNode)ItemJson(player, it))]),
            });
        return new JsonObject
        {
            ["online"] = true,
            ["name"] = player.Character.Name,
            ["level"] = player.Pools.Level,
            ["hardMode"] = LeagueFor(player).HardMode,
            ["rows"] = rows,
        };
    }

    public static JsonObject ItemJson(Player player, InventoryItem it)
    {
        var catalog = ItemsFor(player);
        var item = it.Item;
        var type = catalog.ByHash(item.TypeHash);
        var own = item.Rarity == ItemRarity.Unique ? UniquesFor(player).RollsOf(item) : null;
        string? name = item.CustomName
            ?? (item.Rarity is ItemRarity.Rare or ItemRarity.Unique && item.NameWords.Count > 0 ? RollsFor(player).NameOf(item.NameWords) : null);
        var mods = new JsonArray();
        foreach (var m in item.Mods)
        {
            var mod = catalog.Mods.ByHash(m.Hash);
            mods.Add(new JsonObject
            {
                ["id"] = mod?.Id ?? $"0x{m.Hash:x4}",
                ["section"] = m.Section.ToString().ToLowerInvariant(),
                ["values"] = new JsonArray([.. m.Values.Select(v => JsonValue.Create(v))]),
                ["generation"] = mod?.GenerationType,
                ["affix"] = mod?.Name,
                // The values a slider spans: a unique's own roll where it has one, else the mod's.
                ["ranges"] = mod is null ? null : new JsonArray([.. mod.Stats.Select((_, stat) =>
                {
                    var (min, max) = own?.Invoke(mod, m.Section, stat) ?? mod.RangeAt(stat);
                    return (JsonNode)new JsonArray(Math.Min(min, max), Math.Max(min, max));
                })]),
            });
        }
        var sockets = new JsonArray([.. item.Sockets.Select(s => (JsonNode)new JsonObject
        {
            ["colour"] = s.Colour.ToString(),
            ["gem"] = s.Gem is { } gem ? GemJson(catalog, gem) : null,
        })]);
        return new JsonObject
        {
            ["id"] = it.Id,
            ["x"] = it.X,
            ["y"] = it.Y,
            ["w"] = type?.Width ?? 1,
            ["h"] = type?.Height ?? 1,
            ["base"] = type?.Id,
            ["baseName"] = type?.Name ?? "Unknown item",
            // The art's ItemVisualIdentity HASH16, the name of its icon (GET /icon/<art>.png).
            ["art"] = item.VisualIdentity,
            ["class"] = type?.Class,
            ["rarity"] = item.Rarity.ToString().ToLowerInvariant(),
            ["name"] = name,
            ["itemLevel"] = item.ItemLevel,
            ["quality"] = item.Quality,
            ["qualityType"] = item.AlternateQualityType,
            ["stack"] = item.StackSize,
            ["gem"] = type is not null && catalog.Gem(type) is not null ? GemJson(catalog, item) : null,
            ["mods"] = mods,
            ["sockets"] = sockets,
            ["links"] = item.Links is null ? null : new JsonArray([.. item.Links.Select(l => JsonValue.Create(l))]),
            ["editable"] = type is not null && (ItemCodec.Editable(catalog, type) || item.Rarity == ItemRarity.Unique),
            ["spec"] = type is null ? null : System.Text.Json.JsonSerializer.SerializeToNode(ItemCodec.ToSpec(catalog, item), WebJson),
        };
    }

    static JsonObject GemJson(ItemCatalog catalog, Item gem)
    {
        var type = catalog.ByHash(gem.TypeHash);
        var info = type is null ? null : catalog.Gem(type);
        return new JsonObject
        {
            ["base"] = type?.Id,
            ["art"] = gem.VisualIdentity,
            ["name"] = info?.Variant(gem.GemVariant).Name ?? type?.Name,
            ["level"] = catalog.GemLevel(gem),
            ["quality"] = gem.Quality,
            ["variant"] = gem.GemVariant,
            ["support"] = info?.IsSupport ?? false,
        };
    }

    internal static readonly System.Text.Json.JsonSerializerOptions WebJson = new(System.Text.Json.JsonSerializerDefaults.Web);
}
