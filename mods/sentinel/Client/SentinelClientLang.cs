using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Sentinel.Client;

internal static class SentinelClientLang
{
    static IClientContext? _context;
    static long _generation;
    static int _state; // 0 = unknown, 1 = English/non-Chinese, 2 = Simplified Chinese

    internal static void Init(IClientContext context)
    {
        Interlocked.Increment(ref _generation);
        Volatile.Write(ref _context, context);
        Volatile.Write(ref _state, 0);
    }

    internal static void Reset()
    {
        Interlocked.Increment(ref _generation);
        Volatile.Write(ref _context, null);
        Volatile.Write(ref _state, 0);
    }

    internal static bool IsSimplifiedLanguage(string? lang) =>
        (lang ?? string.Empty).Trim() is var l
        && (string.Equals(l, "zh-Hans", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-SG", StringComparison.OrdinalIgnoreCase)
            || (l.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase) && l.Length > "zh-Hans-".Length));

    internal static bool IsZh()
    {
        long generation = Interlocked.Read(ref _generation);
        int state = Volatile.Read(ref _state);
        if (state != 0) return state == 2;
        try
        {
            var tables = Volatile.Read(ref _context)?.Game.DatTables;
            if (tables is null) return false;
            string lang = tables.ActiveLanguage ?? "";
            if (IsSimplifiedLanguage(lang)) { Volatile.Write(ref _state, 2); return true; }
            string trimmed = lang.Trim();
            if (!(trimmed.Length == 0 || trimmed.Equals("English", StringComparison.OrdinalIgnoreCase)
                || trimmed.Equals("Simplified Chinese", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("en-", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("en_", StringComparison.OrdinalIgnoreCase)))
            { Volatile.Write(ref _state, 1); return false; }
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return false;
            bool any = false, sawSimplified = false, sawTraditional = false;
            foreach (IDatRow row in baseTypes.Rows)
            {
                string? id = row.GetString("Id");
                if (id is null || !id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("Metadata/Items/Currency/Mods/", StringComparison.OrdinalIgnoreCase)) continue;
                string? name = row.GetString("Name");
                if (string.IsNullOrWhiteSpace(name)) continue;
                any = true;
                foreach (char ch in name)
                {
                    if (IsTraditionalOnly(ch)) sawTraditional = true;
                    else if (IsSimplifiedOnly(ch)) sawSimplified = true;
                }
            }
            if (!any) return false;
            bool result = sawSimplified && !sawTraditional;
            if (Interlocked.Read(ref _generation) == generation)
                Volatile.Write(ref _state, result ? 2 : 1);
            return result;
        }
        catch (Exception ex)
        {
            Volatile.Read(ref _context)?.Logger.Warn($"[sentinel] client language detection failed: {ex.Message}");
            return false;
        }
    }

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;

}
