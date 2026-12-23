using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DeathRecap.Client;

internal static class DeathRecapClientLang
{
    static IClientContext? _context;
    static int _state; // 0 = unknown, 1 = English/non-Chinese, 2 = Simplified Chinese

    internal static void Init(IClientContext context)
    {
        _context = context;
        _state = 0;
        ResetCaches();
    }

    internal static void Reset()
    {
        _context = null;
        _state = 0;
        ResetCaches();
    }

    static void ResetCaches()
    {
        _monsterNames = null;
        _monsterNamesUnavailable = false;
    }

    internal static bool IsSimplifiedLanguage(string? lang) =>
        (lang ?? string.Empty).Trim() is var l
        && (string.Equals(l, "zh-Hans", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-SG", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "Simplified Chinese", StringComparison.OrdinalIgnoreCase)
            || l.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase));

    internal static bool Decided => Volatile.Read(ref _state) != 0;

    internal static bool IsZh()
    {
        int state = Volatile.Read(ref _state);
        if (state != 0) return state == 2;
        try
        {
            var tables = _context?.Game.DatTables;
            if (tables is null) return false;
            string lang = tables.ActiveLanguage ?? "";
            if (IsSimplifiedLanguage(lang)) { Volatile.Write(ref _state, 2); return true; }
            if (!(lang.Length == 0 || lang.Equals("English", StringComparison.OrdinalIgnoreCase) || lang.StartsWith("en", StringComparison.OrdinalIgnoreCase)))
            { Volatile.Write(ref _state, 1); return false; }
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return false;
            bool any = false, sawSimplified = false, sawTraditional = false;
            foreach (IDatRow row in baseTypes.Rows)
            {
                string? id = row.GetString("Id");
                if (id is null || !id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("Metadata/Items/Currency/Mods/", StringComparison.OrdinalIgnoreCase)) continue;
                any = true;
                string? name = row.GetString("Name");
                if (name is null) continue;
                foreach (char ch in name)
                {
                    if (IsTraditionalOnly(ch)) sawTraditional = true;
                    else if (IsSimplifiedOnly(ch)) sawSimplified = true;
                }
            }
            if (!any) return false;
            bool result = sawSimplified && !sawTraditional;
            Volatile.Write(ref _state, result ? 2 : 1);
            return result;
        }
        catch { return false; }
    }

    internal static string T(string en, string zh) => IsZh() ? zh : en;

    /// <summary>Localized display text.</summary>
    internal static string TypeName(int index) => IsZh() && (uint)index < (uint)DeathRecapProtocol.ChineseTypes.Length
        ? DeathRecapProtocol.ChineseTypes[index]
        : DeathRecapProtocol.Types[index];

    static volatile Dictionary<string, string>? _monsterNames;
    static volatile bool _monsterNamesUnavailable;
    static readonly object MonsterGate = new();

    /// <summary>Localized display text.</summary>
    internal static string MonsterName(string? englishName)
    {
        if (!IsZh() || string.IsNullOrWhiteSpace(englishName)) return englishName ?? "";
        try
        {
            if (_monsterNames is null)
            {
                if (_monsterNamesUnavailable) return englishName;
                lock (MonsterGate)
                {
                    if (_monsterNames is { } cached)
                        return cached.TryGetValue(englishName.Trim(), out string? hit) ? hit : englishName;
                    if (_monsterNamesUnavailable) return englishName;
                    var tables = _context?.Game.DatTables;
                    IDatTable? simplified = tables?.GetTable("MonsterVarieties", "Simplified Chinese");
                    IDatTable? zh = simplified ?? tables?.GetTable("MonsterVarieties", "Traditional Chinese");
                    IDatTable? en = tables?.GetTable("MonsterVarieties", "English");
                    if (zh is null || en is null) { _monsterNamesUnavailable = true; return englishName; }
                    var zhById = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (IDatRow row in zh.Rows)
                    {
                        string? id = row.GetString("Id");
                        string? name = row.GetString("Name");
                        if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(name)) zhById[id] = name;
                    }
                    var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (IDatRow row in en.Rows)
                    {
                        string? id = row.GetString("Id");
                        string? name = row.GetString("Name");
                        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name)) continue;
                        if (zhById.TryGetValue(id, out string? localized) && !string.IsNullOrWhiteSpace(localized))
                            map.TryAdd(name.Trim(), simplified is not null ? localized.Trim() : DeathRecapT2S.Convert(localized.Trim()));
                    }
                    if (map.Count == 0) { _monsterNamesUnavailable = true; return englishName; }
                    _monsterNames = map;
                    _context?.Logger.Info($"[deathrecap] Chinese monster display names mapped: {map.Count}");
                    return map.TryGetValue(englishName.Trim(), out string? localizedName) ? localizedName : englishName;
                }
            }
            if (_monsterNames is null) return englishName;
            return _monsterNames.TryGetValue(englishName.Trim(), out string? translated) ? translated : englishName;
        }
        catch { _monsterNamesUnavailable = true; return englishName; }
    }

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;
}
