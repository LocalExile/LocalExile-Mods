using System.Net.Sockets;
using System.Collections.Frozen;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.Protocol.Login;
using DamageType = GameServer.Core.World.DamageType;

static partial class GmCommandsRules
{
    // Dev commands (/item_mod, /rarity, /sockets): changes the held item and replaces it on the cursor (0xbf removing and adding
    // its id). The item needs the component the change is about.
    internal static async Task ChangeHeldItem(Player player, Func<Item, Item> change, string what,
        string component = "Mods", string? localizedReply = null)
    {
        var items = ItemsOf(player);
        if (items.Items(PlayerInventories.Cursor) is not [var held, ..]) { await player.Commands!.Reply(GmLang.T(() => "Hold an item first", () => "请先拿起一件物品")); return; }
        if (!held.Item.Components.Contains(component)) { await player.Commands!.Reply(GmLang.T(() => $"{ItemsFor(player).ByHash(held.Item.TypeHash)?.Name} has no {component} component", () => $"{ItemsFor(player).ByHash(held.Item.TypeHash)?.Name} 没有 {component} 组件")); return; }
        if (items.Change(PlayerInventories.Cursor, held.Id, change) is not { } changed) return;
        await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.Cursor),
            items.NextRevision(PlayerInventories.Cursor), [held.Id], [changed]), $"0x00bf cursor: item {held.Id} {what}");
        await player.Commands!.Reply(localizedReply ?? what);
    }

    /// <summary>The zh-Hans damage-type label for a /hit reply.</summary>
    internal static string DamageTypeZh(DamageType type) => type switch
    {
        DamageType.Physical => "物理",
        DamageType.Fire => "火焰",
        DamageType.Cold => "冰霜",
        DamageType.Lightning => "闪电",
        DamageType.Chaos => "混沌",
        _ => type.ToString(),
    };

    /// <summary>The zh-Hans mitigation label for a /hit reply; the Gateway's SyntheticEnemyHit.Mitigation is English.</summary>
    internal static string MitigationZh(string mitigation) => mitigation
        .Replace("Physical: ", "物理：")
        .Replace("Fire: ", "火焰：")
        .Replace("Cold: ", "冰霜：")
        .Replace("Lightning: ", "闪电：")
        .Replace("Chaos: ", "混沌：")
        .Replace("physical damage reduction", "物理伤害减免")
        .Replace("elemental damage reduction", "元素伤害减免")
        .Replace("resistance", "抗性")
        .Replace("armour", "护甲")
        .Replace("avoidance", "避免")
        .Replace("immunity", "免疫")
        .Replace("; ", "；");

    /// <summary>The held item's states for a zh-Hans reply: ItemStates.Describe is English-only in the Gateway.</summary>
    internal static string DescribeItemStates(Item item, bool zh)
    {
        var states = new List<string>();
        if (item.Corrupted) states.Add(zh ? "已腐化" : "corrupted");
        if (item.Mirrored) states.Add(zh ? "已镜像" : "mirrored");
        if (item.Split) states.Add(zh ? "已分裂" : "split");
        if (item.Synthesised) states.Add(zh ? "已合成" : "synthesised");
        foreach (ItemInfluence influence in Enum.GetValues<ItemInfluence>())
        {
            if (influence == ItemInfluence.None || !item.Influences.HasFlag(influence)) continue;
            states.Add(zh ? influence switch
            {
                ItemInfluence.Shaper => "塑界者",
                ItemInfluence.Elder => "裂界者",
                ItemInfluence.Crusader => "圣战者",
                ItemInfluence.Redeemer => "救赎者",
                ItemInfluence.Hunter => "狩猎者",
                ItemInfluence.Warlord => "督军",
                _ => influence.ToString().ToLowerInvariant(),
            } : influence.ToString().ToLowerInvariant());
        }
        return states.Count == 0 ? (zh ? "没有物品状态" : "No item states") : (zh ? "物品状态：" : "Item states: ") + string.Join(zh ? "、" : ", ", states);
    }

    internal static ModSection? ParseSection(string text) => text.ToLowerInvariant() switch
    {
        "implicit" or "imp" => ModSection.Implicit,
        "explicit" or "exp" => ModSection.Explicit,
        "enchant" or "ench" => ModSection.Enchant,
        "scourge" or "s10" => ModSection.Scourge,
        "hidden" or "s11" => ModSection.Hidden,
        _ => null,
    };
}
