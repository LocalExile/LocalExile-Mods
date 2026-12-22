using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

// 双语助手（necropolis 客户端）：优先 ActiveLanguage；社区汉化覆盖英文表时回退扫货币名 CJK（排除假名/谚文）；表未就绪不缓存阴性。
// 放在 Necropolis 命名空间：Necropolis.Client.NecropolisClientMod 与共享的 Necropolis.NecropolisCoffinFilter 都可直接使用。
namespace Necropolis;

internal static class NecropolisClientLang
{
    static IClientContext? _context;
    static volatile bool _decided, _zh;

    internal static void Init(IClientContext context)
    {
        _context = context;
        _decided = false;
        _zh = false;
        ResetCaches();
    }

    internal static void Reset()
    {
        _context = null;
        _decided = false;
        _zh = false;
        ResetCaches();
    }

    static void ResetCaches()
    {
        _baseNames = null;
        _monsterNames.Clear();
    }

    internal static bool IsSimplifiedLanguage(string? lang) =>
        string.Equals(lang, "zh-Hans", StringComparison.OrdinalIgnoreCase)
        || string.Equals(lang, "zh-CN", StringComparison.OrdinalIgnoreCase)
        || string.Equals(lang, "zh-SG", StringComparison.OrdinalIgnoreCase)
        || (lang?.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase) ?? false);

    internal static bool IsZh()
    {
        if (_decided) return _zh;
        try
        {
            var tables = _context?.Game.DatTables;
            if (tables is null) return false;
            string lang = tables.ActiveLanguage ?? "";
            if (IsSimplifiedLanguage(lang))
            { _decided = true; return _zh = true; }
            if (!(lang.Length == 0 || lang.Equals("English", StringComparison.OrdinalIgnoreCase) || lang.StartsWith("en", StringComparison.OrdinalIgnoreCase)))
            { _decided = true; return _zh = false; }
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return false;
            bool any = false, sawCjk = false;
            foreach (IDatRow row in baseTypes.Rows)
            {
                any = true;
                string? id = row.GetString("Id");
                if (id is null || !id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("Metadata/Items/Currency/Mods/", StringComparison.OrdinalIgnoreCase)) continue;
                string? name = row.GetString("Name");
                if (name is null) continue;
                foreach (char ch in name)
                {
                    if ((ch >= '\u3040' && ch <= '\u30FF') || (ch >= '\uAC00' && ch <= '\uD7AF') || (ch >= '\u1100' && ch <= '\u11FF'))
                    { _decided = true; return _zh = false; }
                }
                foreach (char ch in name) if (ch >= '\u4E00' && ch <= '\u9FFF') { sawCjk = true; break; }
            }
            if (!any) return false;
            _decided = true;
            return _zh = sawCjk;
        }
        catch { return false; }
    }

    internal static string T(string en, string zh) => IsZh() ? zh : en;

    /// <summary>标签英文键/缩写的简体中文名（未收录的原样返回）。</summary>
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
            "scarcer" => "更稀有", "tier rating" => "词缀等阶", "adj" or "adjacent" => "相邻",
            "fracture" => "裂解", "split" => "分裂", "mirror" => "镜像", "copy" => "复制",
            "quality" => "品质", "explicit" => "词缀", "corrupt" => "腐化",
            _ => raw,
        };
    }

    /// <summary>尸体类型（Humanoid/Beast/Undead/Demon/Construct/Eldritch）的显示名。</summary>
    internal static string CorpseTypeName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return raw;
        return T(raw, raw.Trim().ToLowerInvariant() switch
        {
            "undead" => "不死", "beast" => "野兽", "demon" => "恶魔", "construct" => "构装",
            "humanoid" => "人形", "eldritch" => "异界", _ => raw,
        });
    }

    /// <summary>目标/物品类别下拉（NecropolisCraftItemTypes.Name）的显示名。</summary>
    internal static string ArchetypeName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return raw;
        string zh = raw.Trim().ToLowerInvariant() switch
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
        return T(raw, zh);
    }

    /// <summary>传奇制作家族键的简体显示名（未收录的原样返回）。</summary>
    internal static string UniqueFamilyName(string raw)
    {
        if (!IsZh() || string.IsNullOrWhiteSpace(raw)) return raw;
        return raw.Trim().ToLowerInvariant() switch
        {
            "perandus" => "佩兰杜斯", "phrecia" => "弗蕾西亚", "veruso" => "维鲁索",
            "nevalius" => "内瓦利乌斯", "grattus" => "格拉图斯",
            _ => raw,
        };
    }

    // 基底中文名按 Metadata/Items/... 从当前客户端 BaseItemTypes 表查（中文模式只建一次索引）。
    static Dictionary<string, string>? _baseNames;

    /// <summary>中文模式下把服务端英文 BaseType.Name 换成客户端当前语言的基底名；查不到回退原名。</summary>
    internal static string BaseName(string? id, string fallback)
    {
        if (!IsZh() || string.IsNullOrWhiteSpace(id)) return fallback;
        try
        {
            if (_baseNames is null)
            {
                // LECE_LANGUAGE=zh-Hans 只覆盖宿主界面语言，游戏数据里的中文表在 Traditional Chinese 目录。
                var table = _context?.Game.DatTables.GetTable("BaseItemTypes", "Traditional Chinese");
                if (table is null) return fallback;
                var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (IDatRow row in table.Rows)
                {
                    string rid = row.GetString("Id");
                    string rn = row.GetString("Name");
                    if (!string.IsNullOrWhiteSpace(rid) && !string.IsNullOrWhiteSpace(rn)) map[rid] = rn;
                }
                if (map.Count == 0) return fallback;
                _baseNames = map;
            }
            return _baseNames.TryGetValue(id, out string? name) && !string.IsNullOrWhiteSpace(name) ? NecropolisT2S.Convert(name) : fallback;
        }
        catch { return fallback; }
    }

    static readonly Dictionary<string, string?> _monsterNames = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>中文模式下按怪物种类 Metadata id 从客户端 MonsterVarieties 中文表取名；查不到回退服务端名。</summary>
    internal static string MonsterName(string? varietyId, string fallback)
    {
        if (!IsZh() || string.IsNullOrWhiteSpace(varietyId)) return fallback;
        if (_monsterNames.TryGetValue(varietyId, out string? cached)) return cached ?? fallback;
        try
        {
            var tables = _context?.Game.DatTables;
            IDatRow? row = tables?.FindRowById("MonsterVarieties", varietyId, "Traditional Chinese");
            string? name = row?.GetString("Name");
            if (!string.IsNullOrWhiteSpace(name))
            {
                string simplified = NecropolisT2S.Convert(name);
                _monsterNames[varietyId] = simplified;
                return simplified;
            }
        }
        catch { }
        _monsterNames[varietyId] = null;
        return fallback;
    }
}
