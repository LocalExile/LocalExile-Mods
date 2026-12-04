using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.CharEditor;

/// <summary>
/// An item as the editor edits it, and back. The edit is <see cref="ItemCrafter.Spec"/> (what Waypoint's item crafter
/// sends to /item_give), with the gems of its sockets and, for a new unique, the unique's name. Normal, magic and rare
/// items are built by <see cref="ItemCrafter.Build"/>; a unique keeps what makes it that unique (its name word and art)
/// from the item it edits or from the unique catalog, and takes the edit's level, quality, states, mods and sockets.
/// Pure: catalogs in, item out, nothing sent and nothing saved.
/// </summary>
public static class ItemCodec
{
    /// <summary>The gem of one socket of the new item: <paramref name="Keep"/> moves the old item's gem from socket
    /// <paramref name="From"/> (its own index when -1), else <paramref name="Base"/> makes a new gem.</summary>
    public sealed record GemSpec(int Socket, bool Keep = false, int From = -1, string? Base = null, int Level = 1, int Quality = 0,
        int Variant = 0);

    /// <summary>An edit. <paramref name="Gems"/> null keeps every old gem in the socket of the same index. <paramref name="Gem"/>
    /// makes the item a gem itself (one lying in the inventory): its base is the spec's, unless the gem spec names one.
    /// <paramref name="QualityType"/> is an AlternateQualityTypes row (a map chisel's, a catalyst's), -1 for ordinary quality,
    /// null to keep the old item's.</summary>
    public sealed record EditSpec(ItemCrafter.Spec Item, IReadOnlyList<GemSpec>? Gems = null, string? Unique = null, GemSpec? Gem = null,
        int? QualityType = null);

    static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    static readonly ItemInfluence[] Influences =
        [.. Enum.GetValues<ItemInfluence>().Where(i => i != ItemInfluence.None)];

    /// <summary>The spec that builds this item again: its base, rarity, level, quality, states, influences, fractured count,
    /// a rare's name, sockets and every mod the catalog knows.</summary>
    public static ItemCrafter.Spec ToSpec(ItemCatalog items, Item item)
    {
        var type = items.ByHash(item.TypeHash) ?? throw new InvalidOperationException($"no item type 0x{item.TypeHash:x8}");
        var states = new List<string>();
        if (item.Corrupted) states.Add("corrupted");
        if (item.Mirrored) states.Add("mirrored");
        if (item.Split) states.Add("split");
        if (item.Synthesised) states.Add("synthesised");
        states.AddRange(Influences.Where(i => item.Influences.HasFlag(i)).Select(i => i.ToString().ToLowerInvariant()));
        var mods = item.Mods
            .Select(m => items.Mods.ByHash(m.Hash) is { } mod ? new ItemCrafter.SpecMod(mod.Id, m.Section.ToString().ToLowerInvariant(), m.Values) : null)
            .OfType<ItemCrafter.SpecMod>().ToList();
        return new ItemCrafter.Spec(type.Id, item.Rarity.ToString().ToLowerInvariant(), item.ItemLevel, item.Quality, item.Identified,
            states, item.FracturedCount, item.Rarity == ItemRarity.Rare ? item.NameWords : null, SocketsText(item), mods);
    }

    /// <summary>The sockets the way <see cref="SocketLayout.Parse"/> takes them ("RRG B"), "" for none; null when the item
    /// has an abyss or delve socket, which that layout cannot say (the editor keeps those sockets as they are).</summary>
    public static string? SocketsText(Item item) =>
        item.Sockets.Count == 0 ? ""
        : item.Sockets.Any(s => s.Colour is not (SocketColour.Red or SocketColour.Green or SocketColour.Blue or SocketColour.White)) ? null
        : SocketLayout.Describe(item);

    /// <summary>A skill or support gem at this level (clamped to its levels), quality and variant (alternate quality,
    /// transfigured); null with why when the base is not a gem.</summary>
    public static Item? MakeGem(ItemCatalog items, string baseId, int level, int quality, int variant, out string? error)
    {
        if (items.Find(baseId) is not { } type || items.Gem(type) is not { } gem) { error = $"No gem \"{baseId}\""; return null; }
        error = null;
        return ItemCatalog.Create(type) with
        {
            GemExperience = gem.ExperienceFor(Math.Clamp(level, 1, Math.Max(1, gem.MaxLevel))),
            GemVariant = gem.Variant(variant).Index,
            Quality = (byte)Math.Clamp(quality, 0, 23),
        };
    }

    /// <summary>
    /// The item an edit makes, or null with why. <paramref name="old"/> is the item it replaces (null for a new one): its
    /// gems go into the new item's sockets as <see cref="EditSpec.Gems"/> says, and the ones left without a socket come
    /// back in <paramref name="displacedGems"/> for the caller to put somewhere.
    /// </summary>
    public static Item? Build(ItemCatalog items, ItemRolls rolls, UniqueCatalog uniques, EditSpec edit, Item? old, int level,
        Random random, out List<Item> displacedGems, out string? error)
    {
        displacedGems = [];
        var spec = edit.Item;
        if (edit.Gem is { } own) return MakeGem(items, own.Base ?? spec.Base, own.Level, own.Quality, own.Variant, out error);
        bool unique = string.Equals(spec.Rarity, "unique", StringComparison.OrdinalIgnoreCase);
        var type = items.Find(spec.Base);
        Item? built;
        if (unique) built = BuildUnique(items, uniques, edit, old, random, out error);
        else if (type is not null && !ItemCrafter.Craftable(items, type) && Modifiable(items, type))
        {
            // A base the crafter leaves out though it has mods (a Nightmare Map, which only some currency changes): built
            // from the item it edits or a new one of the base, as a unique is.
            var rarity = ItemRarity.Normal;
            if (spec.Rarity is { } r && (!Enum.TryParse(r, true, out rarity) || !Enum.IsDefined(rarity))) { error = $"no rarity {r}"; return null; }
            var template = old is not null && old.TypeHash == type.Hash ? old : ItemCatalog.Create(type);
            built = FromTemplate(items, type, template with { Rarity = rarity }, spec, random, out error);
        }
        else built = ItemCrafter.Build(items, rolls, JsonSerializer.Serialize(spec, Web), level, random, out error);
        if (built is null) return null;

        if (old is not null && old.TypeHash == built.TypeHash)
        {
            // What the spec does not say stays as the old item had it: a rebuilt rare would otherwise roll its base defence
            // again and lose its skin transfer, memory strands, alternate quality, flask charges and price note.
            if (!unique)
                built = built with
                {
                    DefenceBaseRoll = old.DefenceBaseRoll,
                    SkinTransferSource = old.SkinTransferSource,
                    MemoryStrands = old.MemoryStrands,
                    Intangibility = old.Intangibility,
                    RelicStyle = old.RelicStyle,
                    AlternateQualityType = old.AlternateQualityType,
                    Foulborn = old.Foulborn,
                    Vestigial = old.Vestigial,
                    Charges = old.Charges,
                    Note = old.Note,
                    CustomName = old.CustomName,
                    MapKey = old.MapKey,
                    ContentData = old.ContentData,
                };
            // Sockets the layout cannot say (abyss, delve) stay as the old item had them.
            if (spec.Sockets is null) built = built with { Sockets = old.Sockets, Links = old.Links };
        }
        if (edit.QualityType is { } quality)
            built = built with { AlternateQualityType = quality < 0 ? null : (byte)quality };

        var oldGems = old?.Sockets.Select(s => s.Gem).ToList() ?? [];
        var sockets = built.Sockets.Select(s => s with { Gem = null }).ToList();
        var moved = new HashSet<int>();
        if (edit.Gems is null)
        {
            for (int i = 0; i < sockets.Count && i < oldGems.Count; i++)
                if (oldGems[i] is { } gem) { sockets[i] = sockets[i] with { Gem = gem }; moved.Add(i); }
        }
        else
            foreach (var g in edit.Gems)
            {
                if (g.Socket < 0 || g.Socket >= sockets.Count) { error = $"The item has no socket {g.Socket + 1}"; return null; }
                if (g.Keep)
                {
                    int from = g.From < 0 ? g.Socket : g.From;
                    if (from >= oldGems.Count || oldGems[from] is not { } gem) { error = $"Socket {from + 1} had no gem to keep"; return null; }
                    if (!moved.Add(from)) { error = $"The gem of socket {from + 1} is kept twice"; return null; }
                    sockets[g.Socket] = sockets[g.Socket] with { Gem = gem };
                }
                else if (g.Base is { } baseId)
                {
                    if (MakeGem(items, baseId, g.Level, g.Quality, g.Variant, out error) is not { } gem) return null;
                    sockets[g.Socket] = sockets[g.Socket] with { Gem = gem };
                }
            }
        for (int i = 0; i < oldGems.Count; i++)
            if (oldGems[i] is { } gem && !moved.Contains(i)) displacedGems.Add(gem);
        error = null;
        return built with { Sockets = sockets };
    }

    /// <summary>A unique: the old item when it is a unique and no other one is named, else a new one from the catalog;
    /// then the edit's level, quality, states, mods and sockets.</summary>
    static Item? BuildUnique(ItemCatalog items, UniqueCatalog uniques, EditSpec edit, Item? old, Random random, out string? error)
    {
        var spec = edit.Item;
        Item template;
        if (old is { Rarity: ItemRarity.Unique } && edit.Unique is null) template = old;
        else if (edit.Unique is { } name && uniques.Find(name) is { } definition && uniques.Create(definition, random) is { } created) template = created;
        else { error = edit.Unique is null ? "Which unique?" : $"No unique \"{edit.Unique}\""; return null; }
        if (items.ByHash(template.TypeHash) is not { } type) { error = "The unique's base is not in the game data"; return null; }
        return FromTemplate(items, type, template, spec, random, out error);
    }

    /// <summary>Whether the editor edits items of a base: what the crafter makes, and bases with mods it leaves out.</summary>
    public static bool Editable(ItemCatalog items, ItemCatalog.BaseType type) => ItemCrafter.Craftable(items, type) || Modifiable(items, type);

    /// <summary>Whether a base has mods an edit can set, though the crafter leaves it out.</summary>
    static bool Modifiable(ItemCatalog items, ItemCatalog.BaseType type) =>
        type.Supported && type.Components.Contains("Mods") && !type.Stackable && items.Gem(type) is null && !type.Name.StartsWith('[');

    /// <summary>A template (a unique, or a base's new item) with the edit's level, quality, states, mods and sockets.</summary>
    static Item? FromTemplate(ItemCatalog items, ItemCatalog.BaseType type, Item template, ItemCrafter.Spec spec, Random random, out string? error)
    {
        var mods = template.Mods;
        if (spec.Mods is { } wanted)
        {
            var list = new List<ItemMod>();
            foreach (var m in wanted)
            {
                if (items.Mods.ById(m.Id) is not { } mod) { error = $"No mod \"{m.Id}\" in Mods.dat"; return null; }
                var section = mod.DefaultSection;
                if (m.Section is { } s && !Enum.TryParse(s, true, out section)) { error = $"No mod list {s}"; return null; }
                list.Add(mod.With(section, m.Values ?? [], random));
            }
            mods = list;
        }
        var states = (spec.States ?? []).Select(s => s.ToLowerInvariant()).ToHashSet();
        var influences = Influences.Where(i => states.Contains(i.ToString().ToLowerInvariant())).Aggregate(ItemInfluence.None, (a, i) => a | i);
        var item = template with
        {
            ItemLevel = (byte)Math.Clamp(spec.ItemLevel ?? template.ItemLevel, 1, 100),
            Quality = (byte)Math.Clamp(spec.Quality ?? template.Quality, 0, 100),
            Identified = spec.Identified,
            Corrupted = states.Contains("corrupted"),
            Mirrored = states.Contains("mirrored"),
            Split = states.Contains("split"),
            Synthesised = states.Contains("synthesised") || states.Contains("synthesized"),
            Influences = influences,
            Mods = mods,
            FracturedCount = (byte)Math.Clamp(spec.Fractured, 0, mods.Count(m => m.Section == ModSection.Explicit)),
            // The gems are placed by the caller: a layout must not refuse to drop a socket because of one.
            Sockets = [.. template.Sockets.Select(s => s with { Gem = null })],
        };
        if (spec.Sockets is { } layout)
        {
            if (string.IsNullOrWhiteSpace(layout)) item = item with { Sockets = [], Links = null };
            else if (SocketLayout.Parse(layout.Split(' ', StringSplitOptions.RemoveEmptyEntries), out error) is not var (colours, links)
                || SocketLayout.Apply(item, type, colours, links, out error, SocketLayout.CapacityOverride) is not { } socketed) return null;
            else item = socketed;
        }
        error = null;
        return item;
    }
}
