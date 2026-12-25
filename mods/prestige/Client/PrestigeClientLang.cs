using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Prestige.Client;

internal static class PrestigeClientLang
{
    const long ScanBackoffMs = 5000;
    static volatile IClientContext? _context;
    static int _state; // 0 = unknown, 1 = English/non-Chinese, 2 = Simplified Chinese
    static long _generation;
    static long _nextScanTicks;
    static long _lastWarnTicks;

    internal static void Init(IClientContext context)
    {
        Interlocked.Increment(ref _generation);
        _context = context;
        Volatile.Write(ref _state, 0);
        Volatile.Write(ref _nextScanTicks, 0);
    }

    internal static void Reset()
    {
        Interlocked.Increment(ref _generation);
        _context = null;
        Volatile.Write(ref _state, 0);
        Volatile.Write(ref _nextScanTicks, 0);
    }

    internal static bool IsSimplifiedLanguage(string? lang) =>
        (lang ?? string.Empty).Trim() is var l
        && (string.Equals(l, "zh-Hans", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-SG", StringComparison.OrdinalIgnoreCase)
            || (l.Length > "zh-Hans-".Length && l.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase) && l["zh-Hans-".Length] != '-')
            || string.Equals(l, "Simplified Chinese", StringComparison.OrdinalIgnoreCase));

    internal static bool IsZh()
    {
        int state = Volatile.Read(ref _state);
        if (state != 0) return state == 2;
        // Read the generation first: a Reset/Init between the two reads then invalidates this scan's Commit.
        long generation = Volatile.Read(ref _generation);
        IClientContext? context = _context;
        if (context is null) return false;
        try
        {
            var tables = context.Game.DatTables;
            if (tables is null) return false;
            string lang = (tables.ActiveLanguage ?? string.Empty).Trim();
            if (IsSimplifiedLanguage(lang))
            {
                Commit(generation, 2, context);
                return true;
            }
            if (lang.Length != 0 && !lang.Equals("English", StringComparison.OrdinalIgnoreCase)
                && !(lang.Equals("en", StringComparison.OrdinalIgnoreCase) || lang.StartsWith("en-", StringComparison.OrdinalIgnoreCase)))
            {
                Commit(generation, 1, context);
                return false;
            }
            // The BaseItemTypes scan is the expensive fallback while the language name stays inconclusive
            // (empty, or English by default even though localized tables may be mounted). Throttle it so a
            // frame-rate caller never turns it into a per-frame parse, and warn only as often as it retries.
            long now = Environment.TickCount64;
            long previous = Interlocked.Read(ref _nextScanTicks);
            if (now < previous || Interlocked.CompareExchange(ref _nextScanTicks, now + ScanBackoffMs, previous) != previous)
                return false;
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null)
            {
                WarnThrottled(context, "[prestige] BaseItemTypes is unavailable; keeping the English caption.", generation);
                return false;
            }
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
            if (!any)
            {
                WarnThrottled(context, "[prestige] BaseItemTypes has no currency rows to detect the language from.", generation);
                return false;
            }
            bool result = sawSimplified && !sawTraditional;
            Commit(generation, result ? 2 : 1, context);
            return result;
        }
        catch (Exception e)
        {
            WarnThrottled(context, $"[prestige] language detection failed: {e.Message}", generation);
            return false;
        }
    }

    // Only commit while this call's context is still the live one: a finished scan must never overwrite
    // the state a later Init or Reset installed.
    static void Commit(long generation, int state, IClientContext context)
    {
        if (Volatile.Read(ref _generation) != generation || !ReferenceEquals(_context, context)) return;
        Volatile.Write(ref _state, state);
    }

    static void WarnThrottled(IClientContext? context, string message, long generation)
    {
        if (Volatile.Read(ref _generation) != generation || context is null) return;
        long now = Environment.TickCount64;
        long previous = Interlocked.Read(ref _lastWarnTicks);
        if (now - previous < ScanBackoffMs) return;
        if (Interlocked.CompareExchange(ref _lastWarnTicks, now, previous) != previous) return;
        if (Volatile.Read(ref _generation) != generation) return;
        context.Logger.Warn(message);
    }

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;

    internal static string T(string en, string zh) => IsZh() ? zh : en;
}
