using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

internal static class OverlayClientLang
{
    static IClientContext? _context;
    static int _state; // 0 = unknown, 1 = English/non-Chinese, 2 = Simplified Chinese

    internal static void Init(IClientContext context)
    {
        _context = context;
        _state = 0;
    }

    internal static void Reset()
    {
        _context = null;
        _state = 0;
    }

    internal static bool Decided => Volatile.Read(ref _state) != 0;

    internal static bool IsSimplifiedLanguage(string? lang) =>
        (lang ?? string.Empty).Trim() is var l
        && (string.Equals(l, "zh-Hans", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-SG", StringComparison.OrdinalIgnoreCase)
            || l.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase));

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

    // Fallback for localized data loaded while ActiveLanguage still reports English/empty.
    // Shared Han glyphs alone are not enough to distinguish Simplified from Traditional Chinese.
    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;

    internal static string T(string en, string zh) => IsZh() ? zh : en;
}
