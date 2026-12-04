using System.Text.Json;
using System.Text.Json.Nodes;

namespace LocalExile.Mods.CharEditor;

/// <summary>
/// Everything the page picks from, as one JSON document: the item crafter's catalog (classes, bases with their pools,
/// mods, stat descriptions, rare name words; Agents/docs/dev/item-crafter.md), and what the editor adds to it: every other
/// Mods.dat mod and stat description (the "No rules" mode), an enchantment pool per base, the uniques, the gems and which
/// item classes each edited row takes. Built once per league kind and kept: it takes seconds and a few megabytes.
/// </summary>
static class CatalogView
{
    static readonly Dictionary<bool, Task<byte[]>> Cache = [];
    static readonly Lock CacheLock = new();

    public static Task<byte[]> For(bool hardMode)
    {
        lock (CacheLock)
        {
            if (!Cache.TryGetValue(hardMode, out var built) || built.IsFaulted)
                Cache[hardMode] = built = Task.Run(() => Build(hardMode));
            return built;
        }
    }

    static byte[] Build(bool hardMode)
    {
        var items = hardMode ? HardModeItems : Program.Items;
        var rolls = hardMode ? HardModeRolls : Program.Rolls;
        var uniques = hardMode ? HardModeUniques : Uniques;
        var descriptions = StatDescriptions.Load();
        var lines = ItemCrafter.Catalog(items, rolls, Program.Bench, descriptions).ToList();

        var modIds = lines.Where(l => (string?)l["type"] == "mod").Select(l => (string)l["id"]!).ToHashSet(StringComparer.Ordinal);
        int nextPool = lines.Where(l => (string?)l["type"] == "pool").Select(l => (int)l["id"]!).DefaultIfEmpty(-1).Max() + 1;
        var extra = new List<JsonObject>();

        // An enchantment pool per base: the enchant mods of its domain that spawn on its tags (the Labyrinth's helmet,
        // glove and boot enchantments, and the like).
        var enchantMods = items.Mods.All.Where(m => m.DefaultSection == GameServer.Core.Protocol.Instance.ModSection.Enchant).ToList();
        var pools = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var line in lines.Where(l => (string?)l["type"] == "base"))
        {
            if (items.Find((string)line["id"]!) is not { } type) continue;
            var ids = enchantMods.Where(m => m.Domain == type.ModDomain && m.WeightFor(type.Tags) > 0).Select(m => m.Id).ToList();
            string key = string.Join('\n', ids);
            if (!pools.TryGetValue(key, out int pool))
            {
                pools[key] = pool = nextPool++;
                extra.Add(new JsonObject { ["type"] = "pool", ["id"] = pool, ["mods"] = new JsonArray([.. ids.Select(i => JsonValue.Create(i))]) });
            }
            line["enchant"] = pool;
            line["art"] = type.VisualIdentity;
        }

        // Every other mod with stats, for "No rules".
        foreach (var m in items.Mods.All)
            if (m.Stats.Count > 0 && modIds.Add(m.Id))
                extra.Add(new JsonObject
                {
                    ["type"] = "mod",
                    ["id"] = m.Id,
                    ["name"] = m.Name,
                    ["generation"] = m.GenerationType,
                    ["domain"] = m.Domain,
                    ["level"] = m.Level,
                    ["families"] = new JsonArray([.. m.Families.Select(f => JsonValue.Create(f))]),
                    ["tags"] = new JsonArray([.. m.Tags.Order(StringComparer.Ordinal).Select(g => JsonValue.Create(g))]),
                    ["stats"] = new JsonArray([.. m.Stats.Select((s, i) => (JsonNode)new JsonObject
                    {
                        ["id"] = s.Name, ["min"] = m.RangeAt(i).Min, ["max"] = m.RangeAt(i).Max,
                    })]),
                    ["extra"] = true,
                });

        // Every stat description the crafter did not ship (its are those of its mods).
        var described = lines.Where(l => (string?)l["type"] == "desc")
            .Select(l => string.Join('\n', l["stats"]!.AsArray().Select(s => (string)s!))).ToHashSet(StringComparer.Ordinal);
        foreach (var d in descriptions.All)
            if (described.Add(string.Join('\n', d.Stats)))
                extra.Add(new JsonObject
                {
                    ["type"] = "desc",
                    ["stats"] = new JsonArray([.. d.Stats.Select(s => JsonValue.Create(s))]),
                    ["variants"] = new JsonArray([.. d.Variants.Select(v => (JsonNode)new JsonObject
                    {
                        ["when"] = new JsonArray([.. v.Conditions.Select(c => JsonValue.Create(c))]),
                        ["text"] = v.Text,
                        ["handlers"] = new JsonArray([.. v.Handlers.Select(h => (JsonNode)new JsonArray(h.Name, h.Stat))]),
                    })]),
                });

        var uniqueList = new JsonArray([.. uniques.All
            .Where(u => items.Find(u.BaseTypeId) is { Supported: true })
            .OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
            .Select(u => (JsonNode)new JsonObject
            {
                ["name"] = u.Name,
                ["base"] = u.BaseTypeId,
                ["class"] = items.Find(u.BaseTypeId)!.Class,
                ["art"] = u.VisualIdentityHash ?? items.Find(u.BaseTypeId)!.VisualIdentity,
            })]);

        var gems = new JsonArray();
        foreach (var t in items.All)
            if (items.Gem(t) is { } gem && t.Supported)
                gems.Add(new JsonObject
                {
                    ["id"] = t.Id,
                    ["name"] = t.Name,
                    ["art"] = t.VisualIdentity,
                    ["support"] = gem.IsSupport,
                    ["maxLevel"] = gem.MaxLevel,
                    ["variants"] = new JsonArray([.. gem.Variants.Where(v => v.Creatable || v.Index == 0)
                        .Select(v => (JsonNode)new JsonObject { ["index"] = v.Index, ["name"] = v.Name })]),
                });

        // Map bases the crafter leaves out (the Nightmare Map: only some currency changes it) take the Tier 16 map's pools.
        if (lines.FirstOrDefault(l => (string?)l["type"] == "base" && (string?)l["id"] == "Metadata/Items/Maps/MapKeyTier16") is { } tier16)
            foreach (var t in items.All)
                if (t.Class == "MapKey" && ItemCodec.Editable(items, t) && !ItemCrafter.Craftable(items, t))
                {
                    var line = (JsonObject)tier16.DeepClone();
                    line["id"] = t.Id; line["name"] = t.Name; line["art"] = t.VisualIdentity; line["dropLevel"] = t.DropLevel;
                    extra.Add(line);
                }

        // Map chisels: the AlternateQualityTypes rows with map stats (Quality (Rarity), (Pack Size), (Scarabs) …).
        var mapQualities = new JsonArray();
        if (GameServer.Core.ClientTables.Has("AlternateQualityTypes"))
            foreach (var r in GameServer.Core.ClientTables.Table("AlternateQualityTypes"))
                if (r.Has("MapStats") && r.Ints("MapStats").Length > 0 && r.Text("Id") is { } id)
                    mapQualities.Add(new JsonObject { ["row"] = r.Index, ["id"] = id, ["description"] = r.Text("Description") });

        // Delirium Orbs, as the Delirium module applies them (DeliriumScarabs): one AfflictionMapDeliriumStacks enchantment of
        // 20% per orb, and per orb a reward slot (AfflictionRewardMapMods, in order) whose value is the reward type + 1.
        // The types are the orbs' (the same list as DeliriumScarabs.OrbRewards), named by AfflictionRewardTypeVisuals.
        var rewardSlots = new JsonArray();
        foreach (var r in GameServer.Core.ClientTables.TableOrEmpty("AfflictionRewardMapMods"))
            if (items.Mods.Row(r.Int("ModsKey")) is { } slot) rewardSlots.Add(slot.Id);
        var typeNames = new Dictionary<int, string>();
        foreach (var r in GameServer.Core.ClientTables.TableOrEmpty("AfflictionRewardTypeVisuals"))
            if (r.Text("Name") is { } typeName) typeNames.TryAdd(r.Int("AfflictionRewardTypes"), typeName);
        int[] orbTypes = [0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 11, 13, 14, 15, 17, 18, 19, 20, 22, 23, 24];
        var delirium = new JsonObject
        {
            ["stacks"] = "AfflictionMapDeliriumStacks",
            ["rewards"] = rewardSlots,
            ["types"] = new JsonArray([.. orbTypes.Select(t => (JsonNode)new JsonObject { ["value"] = t + 1, ["name"] = typeNames.GetValueOrDefault(t, $"Type {t}") })]),
            ["names"] = new JsonObject(typeNames.Select(kv => new KeyValuePair<string, JsonNode?>((kv.Key + 1).ToString(), kv.Value))),
            ["originator"] = "MapZanaInfluenced",
        };

        var classes = lines.Where(l => (string?)l["type"] == "class").Select(l => (string)l["id"]!)
            .Concat(uniqueList.Select(u => (string)u!["class"]!)).Distinct(StringComparer.Ordinal).ToList();
        var slots = new JsonObject();
        foreach (var (row, _) in CharacterView.EditedRows)
            if (row != PlayerInventories.MainInventory)
                slots[row.ToString()] = new JsonArray([.. classes.Where(c => PlayerInventories.Accepts(row, c)).Select(c => JsonValue.Create(c))]);

        var document = new JsonObject
        {
            ["lines"] = new JsonArray([.. lines.Concat(extra).Select(l => (JsonNode)l)]),
            ["uniques"] = uniqueList,
            ["gems"] = gems,
            ["slots"] = slots,
            ["mapQualities"] = mapQualities,
            ["delirium"] = delirium,
        };
        return JsonSerializer.SerializeToUtf8Bytes(document);
    }
}
