namespace Necropolis;

internal static class NecropolisLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;

    /// Localized display text.</summary>
    internal static string ArchetypeName(string raw)
    {
        if (!Zh || string.IsNullOrWhiteSpace(raw)) return raw;
        return raw.Trim().ToLowerInvariant() switch
        {
            "auto" => "自动",
            "helmet" => "头盔", "body armour" => "胸甲", "gloves" => "手套", "boots" => "鞋子",
            "shield" => "盾牌", "belt" => "腰带", "amulet" => "护符", "ring" => "戒指",
            "dagger" => "匕首", "rune dagger" => "符文匕首", "bow" => "弓", "quiver" => "箭袋",
            "one-handed mace" => "单手锤", "sceptre" => "权杖", "two-handed mace" => "双手锤",
            "one-handed axe" => "单手斧", "two-handed axe" => "双手斧", "one-handed sword" => "单手剑",
            "two-handed sword" => "双手剑", "staff" => "长杖", "warstaff" => "战杖",
            "claw" => "爪", "wand" => "法杖", "talisman" => "护符",
            "perandus" => "佩兰杜斯", "phrecia" => "弗蕾西亚", "veruso" => "维鲁索",
            "nevalius" => "内瓦利乌斯", "grattus" => "格拉图斯",
            _ => raw,
        };
    }

    /// Localized display text.</summary>
    internal static string BaseName(string raw) => Zh ? NecropolisZhBaseNames.Lookup(raw) : raw;

    /// Localized display text.</summary>
    internal static string UniqueFamilyName(string raw)
    {
        if (!Zh || string.IsNullOrWhiteSpace(raw)) return raw;
        return raw.Trim().ToLowerInvariant() switch
        {
            "perandus" => "佩兰杜斯", "phrecia" => "弗蕾西亚", "veruso" => "维鲁索",
            "nevalius" => "内瓦利乌斯", "grattus" => "格拉图斯",
            _ => raw,
        };
    }

    /// Localized display text.</summary>
    internal static string TagZh(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return raw;
        return raw.Trim().ToLowerInvariant() switch
        {
            "fire" => "火焰", "cold" => "冰霜", "lightning" => "闪电", "chaos" => "混沌",
            "physical" => "物理", "life" => "生命", "mana" => "魔力", "speed" => "速度",
            "crit" or "critical" => "暴击",
            "def" or "defence" or "defences" => "防御",
            "res" or "resist" or "resistance" => "抗性",
            "attr" or "attribute" => "属性",
            "gem" or "gems" => "宝石", "caster" or "casters" => "施法", "attack" => "攻击",
            "minion" or "minions" => "召唤物", "elemental" => "元素",
            "exclusive" or "haunted" => "专属", "influence" => "势力", "special" => "特殊",
            _ => raw,
        };
    }
}

internal static class NecropolisClientLang
{
    internal static bool IsZh() => NecropolisLang.Zh;
    internal static string T(string en, string zh) => NecropolisLang.T(en, zh);
    internal static string TagZh(string raw) => NecropolisLang.TagZh(raw);
}
