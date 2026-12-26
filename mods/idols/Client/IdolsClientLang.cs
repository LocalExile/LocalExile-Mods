using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace GameServer.Modules.Idols.Client;

internal static class IdolsClientLang
{
    static IClientContext? _context; // accessed only through Volatile.Read/Write
    static int _state; // 0 = unknown, 1 = English/non-Chinese, 2 = Simplified Chinese
    static int _generation;
    static long _nextProbe; // TickCount64 gate: the fallback row scan runs at most once per 2 s
    static int _retries;
    const long RetryMs = 2000;
    const int MaxRetries = 120;
    static readonly object StateGate = new();

    internal static void Init(IClientContext context)
    {
        lock (StateGate)
        {
            Volatile.Write(ref _context, context);
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _state, 0);
            Interlocked.Exchange(ref _nextProbe, 0);
            Volatile.Write(ref _retries, 0);
        }
    }

    internal static void Reset()
    {
        lock (StateGate)
        {
            Volatile.Write(ref _context, null);
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _state, 0);
            Interlocked.Exchange(ref _nextProbe, 0);
            Volatile.Write(ref _retries, 0);
        }
    }

    internal static bool IsZh()
    {
        int state = Volatile.Read(ref _state);
        if (state != 0) return state == 2;
        long now = Environment.TickCount64;
        long claimed = Interlocked.Read(ref _nextProbe);
        while (true)
        {
            if (now < claimed) return false;
            long prior = Interlocked.CompareExchange(ref _nextProbe, now + RetryMs, claimed);
            if (prior == claimed) break;
            claimed = prior;
        }
        int generation = Volatile.Read(ref _generation);
        try
        {
            var tables = Volatile.Read(ref _context)?.Game.DatTables;
            if (tables is null) return RetryOrFallback(generation);
            string lang = tables.ActiveLanguage ?? "";
            string trimmed = lang.Trim();
            if (trimmed.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("zh-CN", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("zh-SG", StringComparison.OrdinalIgnoreCase)
                || (trimmed.Length > "zh-Hans-".Length && trimmed.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase) && trimmed["zh-Hans-".Length] != '-')
                || trimmed.Equals("Simplified Chinese", StringComparison.OrdinalIgnoreCase))
            { Publish(generation, 2); return true; }
            bool english = trimmed.Length == 0 || trimmed.Equals("English", StringComparison.OrdinalIgnoreCase)
                || trimmed.Equals("en", StringComparison.OrdinalIgnoreCase)
                || (trimmed.Length > 3 && (trimmed.StartsWith("en-", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("en_", StringComparison.OrdinalIgnoreCase)) && trimmed[3] is not ('-' or '_'));
            if (!english)
            {
                // Another language (e.g. zh-Hant, ja, ko) is a firm non-Chinese answer; no need to scan rows.
                Publish(generation, 1); return false;
            }
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return RetryOrFallback(generation);
            bool any = false, sawSimplified = false, sawTraditional = false, sawOtherScript = false;
            foreach (IDatRow row in baseTypes.Rows)
            {
                string? id = row.GetString("Id");
                if (id is null || !id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("Metadata/Items/Currency/Mods/", StringComparison.OrdinalIgnoreCase)) continue;
                string? name = row.GetString("Name");
                if (string.IsNullOrEmpty(name)) continue;
                any = true;
                foreach (char ch in name)
                {
                    if (IsKanaOrHangul(ch)) sawOtherScript = true;
                    else if (IsTraditionalOnly(ch)) sawTraditional = true;
                    else if (IsSimplifiedOnly(ch)) sawSimplified = true;
                }
                if (sawOtherScript || sawTraditional) break;
            }
            if (!any) return RetryOrFallback(generation);
            // Kana/Hangul and Traditional-only glyphs veto Japanese, Korean and Traditional Chinese clients:
            // some Japanese Shinjitai glyphs also appear in the Simplified-only list.
            bool result = sawSimplified && !sawTraditional && !sawOtherScript;
            Publish(generation, result ? 2 : 1);
            return result;
        }
        catch { return RetryOrFallback(generation); }
    }

    static bool RetryOrFallback(int generation)
    {
        lock (StateGate)
        {
            if (Volatile.Read(ref _generation) != generation) return false;
            if (++_retries > MaxRetries) Volatile.Write(ref _state, 1);
        }
        return false;
    }

    static void Publish(int generation, int state)
    {
        lock (StateGate)
        {
            if (Volatile.Read(ref _generation) == generation) Volatile.Write(ref _state, state);
        }
    }

    static bool IsKanaOrHangul(char ch) =>
        (ch >= '\u3040' && ch <= '\u30FF') || (ch >= '\u31F0' && ch <= '\u31FF')
        || (ch >= '\uAC00' && ch <= '\uD7AF') || (ch >= '\u1100' && ch <= '\u11FF')
        || (ch >= '\u3130' && ch <= '\u318F') || (ch >= '\uFFA0' && ch <= '\uFFDC');

    static bool IsTraditionalOnly(char ch) => "變質聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語繁".IndexOf(ch) >= 0;
    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    internal static string T(string en, string zh) => IsZh() ? zh : en;
}
