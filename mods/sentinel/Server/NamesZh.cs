// Official Simplified Chinese item names, taken from the client's own Simplified Chinese
// BaseItemTypes table (3.29.3d layout) paired row by row with Data/client.db, read with the
// .datc64 layout the server's own DatFile uses. Only the base types the Sentinel can show.
// Keys are the Metadata path and the English name.

namespace GameServer.Mods.Sentinel;

/// <summary>Official Chinese item names, for replies that print one.</summary>
internal static class NamesZh
{
    const string Raw = @"
Amplifying Power Core	放大力量核心
Ancient Apex Sentinel	远古巅峰护卫
Ancient Pandemonium Sentinel	远古魔域护卫
Ancient Stalker Sentinel	远古追猎护卫
Armour Recombinator	护甲重组器
Augmenting Power Core	增强力量核心
Brimstone Apex Sentinel	硫石巅峰护卫
Brimstone Pandemonium Sentinel	硫石魔域护卫
Brimstone Stalker Sentinel	硫石追猎护卫
Bronze Apex Sentinel	青铜巅峰护卫
Bronze Pandemonium Sentinel	青铜魔域护卫
Bronze Stalker Sentinel	青铜追猎护卫
Cobalt Apex Sentinel	钴蓝巅峰护卫
Cobalt Pandemonium Sentinel	钴蓝魔域护卫
Cobalt Stalker Sentinel	钴蓝追猎护卫
Cosmic Apex Sentinel	宇宙巅峰近卫
Cryptic Apex Sentinel	神秘巅峰护卫
Cryptic Pandemonium Sentinel	神秘魔域护卫
Cryptic Stalker Sentinel	神秘追猎护卫
Emberstone Apex Sentinel	余烬巅峰护卫
Emberstone Pandemonium Sentinel	余烬魔域护卫
Emberstone Stalker Sentinel	余烬追猎护卫
Jewellery Recombinator	珠宝重组器
Metadata/Items/Currency/SentinelCurrencyAddMod	增强力量核心
Metadata/Items/Currency/SentinelCurrencyArmour	护甲重组器
Metadata/Items/Currency/SentinelCurrencyBasic	力量核心
Metadata/Items/Currency/SentinelCurrencyJewellery	珠宝重组器
Metadata/Items/Currency/SentinelCurrencyMutate	变换力量核心
Metadata/Items/Currency/SentinelCurrencyUpgradeMod	放大力量核心
Metadata/Items/Currency/SentinelCurrencyWeapon	武器重组器
Metadata/Items/Sentinel/SentinelA1	锈迹追猎护卫
Metadata/Items/Sentinel/SentinelA2	青铜追猎护卫
Metadata/Items/Sentinel/SentinelA3	钴蓝追猎护卫
Metadata/Items/Sentinel/SentinelA4	硫石追猎护卫
Metadata/Items/Sentinel/SentinelA5	余烬追猎护卫
Metadata/Items/Sentinel/SentinelA6	黑曜追猎护卫
Metadata/Items/Sentinel/SentinelB1	青铜魔域护卫
Metadata/Items/Sentinel/SentinelB2	钴蓝魔域护卫
Metadata/Items/Sentinel/SentinelB3	硫石魔域护卫
Metadata/Items/Sentinel/SentinelB4	余烬魔域护卫
Metadata/Items/Sentinel/SentinelB5	黑曜魔域护卫
Metadata/Items/Sentinel/SentinelC1	青铜巅峰护卫
Metadata/Items/Sentinel/SentinelC2	钴蓝巅峰护卫
Metadata/Items/Sentinel/SentinelC3	硫石巅峰护卫
Metadata/Items/Sentinel/SentinelC4	余烬巅峰护卫
Metadata/Items/Sentinel/SentinelC5	黑曜巅峰护卫
Metadata/Items/Sentinel/SentinelCraftedA1	神秘追猎护卫
Metadata/Items/Sentinel/SentinelCraftedA2	原始追猎护卫
Metadata/Items/Sentinel/SentinelCraftedA3	远古追猎护卫
Metadata/Items/Sentinel/SentinelCraftedB1	神秘魔域护卫
Metadata/Items/Sentinel/SentinelCraftedB2	原始魔域护卫
Metadata/Items/Sentinel/SentinelCraftedB3	远古魔域护卫
Metadata/Items/Sentinel/SentinelCraftedC1	神秘巅峰护卫
Metadata/Items/Sentinel/SentinelCraftedC2	原始巅峰护卫
Metadata/Items/Sentinel/SentinelCraftedC3	远古巅峰护卫
Metadata/Items/Sentinel/SentinelUniqueMapBossC1	宇宙巅峰近卫
Obsidian Apex Sentinel	黑曜巅峰护卫
Obsidian Pandemonium Sentinel	黑曜魔域护卫
Obsidian Stalker Sentinel	黑曜追猎护卫
Power Core	力量核心
Primeval Apex Sentinel	原始巅峰护卫
Primeval Pandemonium Sentinel	原始魔域护卫
Primeval Stalker Sentinel	原始追猎护卫
Rusted Stalker Sentinel	锈迹追猎护卫
Transforming Power Core	变换力量核心
Weapon Recombinator	武器重组器
";

    static Dictionary<string, string>? map;

    /// <summary>The name to print: the official Chinese one in Chinese mode, the original otherwise</summary>
    internal static string Name(string name)
    {
        if (!SentinelLang.Zh) return name;
        if (map is null)
        {
            var m = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in Raw.Split('\n'))
            {
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                m[line[..tab]] = line[(tab + 1)..];
            }
            map = m;
        }
        return map.TryGetValue(name, out string? zh) ? zh : name;
    }
}
