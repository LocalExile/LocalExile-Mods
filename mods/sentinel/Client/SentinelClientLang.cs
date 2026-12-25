using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Sentinel.Client;

internal static class SentinelClientLang
{
    static IClientContext? _context;
    static long _generation;
    static int _state; // 0 = unknown, 1 = English/non-Chinese, 2 = Simplified Chinese
    static long _nextScanTicks;
    static long _lastWarnTicks;
    const long ScanBackoffMs = 5000;
    const long WarnIntervalMs = 30000;

    internal static void Init(IClientContext context)
    {
        Interlocked.Increment(ref _generation);
        Volatile.Write(ref _context, context);
        Volatile.Write(ref _state, 0);
        Interlocked.Exchange(ref _nextScanTicks, 0);
    }

    internal static void Reset()
    {
        Interlocked.Increment(ref _generation);
        Volatile.Write(ref _context, null);
        Volatile.Write(ref _state, 0);
        Interlocked.Exchange(ref _nextScanTicks, 0);
    }

    internal static bool IsSimplifiedLanguage(string? lang)
    {
        string l = (lang ?? string.Empty).Trim();
        if (string.Equals(l, "Simplified Chinese", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(l, "zh-Hans", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-SG", StringComparison.OrdinalIgnoreCase)) return true;
        // A bare "zh-Hans-" or a doubled hyphen is malformed, not Simplified Chinese.
        const string prefix = "zh-Hans-";
        return l.Length > prefix.Length && l.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && l[prefix.Length] != '-';
    }

    internal static bool IsZh()
    {
        int state = Volatile.Read(ref _state);
        if (state != 0) return state == 2;
        try
        {
            // Read the generation BEFORE a context snapshot; a Reset/Init between them then invalidates this scan.
            long generation = Interlocked.Read(ref _generation);
            var context = Volatile.Read(ref _context);
            if (context is null) return false;
            var tables = context.Game.DatTables;
            if (tables is null) return false;
            string lang = (tables.ActiveLanguage ?? string.Empty).Trim();
            if (IsSimplifiedLanguage(lang)) { Publish(generation, 2); return true; }
            if (!(lang.Length == 0 || lang.Equals("English", StringComparison.OrdinalIgnoreCase)
                || lang.Equals("en", StringComparison.OrdinalIgnoreCase)
                || lang.StartsWith("en-", StringComparison.OrdinalIgnoreCase)
                || lang.StartsWith("en_", StringComparison.OrdinalIgnoreCase)))
            { Publish(generation, 1); return false; }
            // The row scan is the expensive fallback: run it at most once per ScanBackoffMs while undecided.
            long now = Environment.TickCount64;
            long next = Interlocked.Read(ref _nextScanTicks);
            if (now < next || Interlocked.CompareExchange(ref _nextScanTicks, now + ScanBackoffMs, next) != next)
                return false;
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return false;
            bool any = false, sawSimplified = false, sawTraditional = false, otherScript = false;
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
                    if (ch is >= '\u3040' and <= '\u30ff' or >= '\uac00' and <= '\ud7af') otherScript = true;
                    else if (IsTraditionalOnly(ch)) sawTraditional = true;
                    else if (IsSimplifiedOnly(ch)) sawSimplified = true;
                }
                if (otherScript || sawTraditional) break;
            }
            if (!any) return false;
            bool result = sawSimplified && !sawTraditional && !otherScript;
            Publish(generation, result ? 2 : 1);
            return result;
        }
        catch (Exception ex)
        {
            WarnThrottled(ex.Message);
            return false;
        }
    }

    static void Publish(long generation, int state)
    {
        if (Interlocked.Read(ref _generation) == generation && Volatile.Read(ref _context) is not null)
            Volatile.Write(ref _state, state);
    }

    static void WarnThrottled(string message)
    {
        long now = Environment.TickCount64;
        long last = Interlocked.Read(ref _lastWarnTicks);
        if (now - last < WarnIntervalMs || Interlocked.CompareExchange(ref _lastWarnTicks, now, last) != last) return;
        Volatile.Read(ref _context)?.Logger.Warn($"[sentinel] client language detection failed: {message}");
    }

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;

}
