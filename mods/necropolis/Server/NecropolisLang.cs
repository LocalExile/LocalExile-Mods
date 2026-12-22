// 双语助手：英文默认，language 以 zh 开头时显示中文。
namespace Necropolis;

internal static class NecropolisLang
{
    internal static bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;

    /// <summary>标签英文键/缩写的简体中文名（词缀短语绑定用；未收录原样返回）。</summary>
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

// 供共享根文件 NecropolisCoffinFilter.cs（同时编译进服务端与客户端程序集）使用：
// 服务端侧转发到 NecropolisLang.T（服务端 language 设置）；客户端侧由 Client/NecropolisClientLang.cs 提供同名实现。
internal static class NecropolisClientLang
{
    internal static bool IsZh() => NecropolisLang.Zh;
    internal static string T(string en, string zh) => NecropolisLang.T(en, zh);
    internal static string TagZh(string raw) => NecropolisLang.TagZh(raw);
}
