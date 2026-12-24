using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace GameServer.Modules.Idols.Client;

internal static class IdolsClientLang
{
    static volatile IClientContext? _context;
    static int _state; // 0 = unknown, 1 = English/non-Chinese, 2 = Simplified Chinese
    static int _generation;
    static long _nextProbe; // TickCount64 gate: the fallback row scan runs at most once per 2 s
    const long RetryMs = 2000;

    internal static void Init(IClientContext context)
    {
        Interlocked.Increment(ref _generation);
        _context = context;
        Volatile.Write(ref _state, 0);
        Interlocked.Exchange(ref _nextProbe, 0);
    }

    internal static void Reset()
    {
        Interlocked.Increment(ref _generation);
        _context = null;
        Volatile.Write(ref _state, 0);
        Interlocked.Exchange(ref _nextProbe, 0);
    }

    internal static bool IsZh()
    {
        int state = Volatile.Read(ref _state);
        if (state != 0) return state == 2;
        long now = Environment.TickCount64;
        if (now < Interlocked.Read(ref _nextProbe)) return false;
        Interlocked.Exchange(ref _nextProbe, now + RetryMs);
        try
        {
            int generation = Volatile.Read(ref _generation);
            var tables = _context?.Game.DatTables;
            if (tables is null) return false;
            string lang = tables.ActiveLanguage ?? "";
            string trimmed = lang.Trim();
            if (trimmed.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("zh-CN", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("zh-SG", StringComparison.OrdinalIgnoreCase)
                || (trimmed.Length > "zh-Hans-".Length && trimmed.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase) && trimmed["zh-Hans-".Length] != '-')
                || trimmed.Equals("Simplified Chinese", StringComparison.OrdinalIgnoreCase))
            { Publish(generation, 2); return true; }
            bool english = trimmed.Length == 0 || trimmed.Equals("English", StringComparison.OrdinalIgnoreCase)
                || trimmed.Equals("en", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("en-", StringComparison.OrdinalIgnoreCase);
            if (!english)
            {
                // Another language (e.g. zh-Hant, ja, ko) is a firm non-Chinese answer; no need to scan rows.
                Publish(generation, 1); return false;
            }
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return false;
            bool any = false, sawSimplified = false, sawTraditional = false;
            foreach (IDatRow row in baseTypes.Rows)
            {
                string? id = row.GetString("Id");
                if (id is null || !id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("Metadata/Items/Currency/Mods/", StringComparison.OrdinalIgnoreCase)) continue;
                string? name = row.GetString("Name");
                if (string.IsNullOrEmpty(name)) continue;
                foreach (char ch in name)
                {
                    if (IsTraditionalOnly(ch)) sawTraditional = true;
                    else if (IsSimplifiedOnly(ch)) sawSimplified = true;
                }
                any = true;
                foreach (char ch in name)
                {
                    if (IsTraditionalOnly(ch)) sawTraditional = true;
                    else if (IsSimplifiedOnly(ch)) sawSimplified = true;
                }
            }
            if (!any) return false;
            bool result = sawSimplified && !sawTraditional;
            Publish(generation, result ? 2 : 1);
            return result;
        }
        catch { return false; }
    }

    static void Publish(int generation, int state)
    {
        if (Volatile.Read(ref _generation) == generation) Volatile.Write(ref _state, state);
    }

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;

    internal static string T(string en, string zh) => IsZh() ? zh : en;
}
