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
    static int _retries;
    const int MaxRetries = 120;
    static readonly object Gate = new();

    internal static void Init(IClientContext context)
    {
        lock (Gate)
        {
            _context = context;
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _state, 0);
            Interlocked.Exchange(ref _nextScanTicks, 0);
            Interlocked.Exchange(ref _lastWarnTicks, 0);
            Volatile.Write(ref _retries, 0);
        }
    }

    internal static void Reset()
    {
        lock (Gate)
        {
            _context = null;
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _state, 0);
            Interlocked.Exchange(ref _nextScanTicks, 0);
            Interlocked.Exchange(ref _lastWarnTicks, 0);
            Volatile.Write(ref _retries, 0);
        }
    }

    internal static bool IsSimplifiedLanguage(string? lang) =>
        (lang ?? string.Empty).Trim() is var l
        && (string.Equals(l, "zh-Hans", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-SG", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh_CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh_SG", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh_Hans", StringComparison.OrdinalIgnoreCase)
            || (l.Length > "zh-Hans-".Length && l.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase) && l["zh-Hans-".Length] != '-')
            || string.Equals(l, "Simplified Chinese", StringComparison.OrdinalIgnoreCase));

    internal static bool IsZh()
    {
        int state = Volatile.Read(ref _state);
        if (state != 0) return state == 2;
        // Read the generation first: a Reset/Init between the two reads then invalidates this scan's Commit.
        long generation = Interlocked.Read(ref _generation);
        IClientContext? context = _context;
        if (context is null) return false;
        // Throttle every attempt, including a null DatTables or an exception: a frame-rate caller must not
        // exhaust MaxRetries in a couple of seconds. Retry() counts only attempts that passed this gate.
        long now = Environment.TickCount64;
        long previous = Interlocked.Read(ref _nextScanTicks);
        if (now < previous || Interlocked.CompareExchange(ref _nextScanTicks, now + ScanBackoffMs, previous) != previous)
            return false;
        try
        {
            var tables = context.Game.DatTables;
            if (tables is null) return Retry(generation, context);
            string lang = (tables.ActiveLanguage ?? string.Empty).Trim();
            if (IsSimplifiedLanguage(lang))
            {
                Commit(generation, 2, context);
                return true;
            }
            if (lang.Length != 0 && !IsEnglishTag(lang))
            {
                Commit(generation, 1, context);
                return false;
            }
            // The BaseItemTypes scan is the expensive fallback while the language name stays inconclusive
            // (empty, or English by default even though localized tables may be mounted). The gate above
            // limits it to one attempt per backoff window, and warns only as often as it retries.
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null)
            {
                WarnThrottled(context, "[prestige] BaseItemTypes is unavailable; keeping the English caption.", generation);
                return Retry(generation, context);
            }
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
                    if (IsKanaOrHangul(ch)) otherScript = true;
                    else if (IsTraditionalOnly(ch)) sawTraditional = true;
                    else if (IsSimplifiedOnly(ch)) sawSimplified = true;
                }
                if (otherScript || sawTraditional) break;
            }
            if (!any)
            {
                WarnThrottled(context, "[prestige] BaseItemTypes has no currency rows to detect the language from.", generation);
                return Retry(generation, context);
            }
            bool result = sawSimplified && !sawTraditional && !otherScript;
            Commit(generation, result ? 2 : 1, context);
            return result;
        }
        catch (Exception e)
        {
            WarnThrottled(context, $"[prestige] language detection failed: {e.Message}", generation);
            return Retry(generation, context);
        }
    }

    static bool IsEnglishTag(string l) =>
        l.Equals("English", StringComparison.OrdinalIgnoreCase)
        || l.Equals("en", StringComparison.OrdinalIgnoreCase)
        || (l.Length > 3 && (l.StartsWith("en-", StringComparison.OrdinalIgnoreCase) || l.StartsWith("en_", StringComparison.OrdinalIgnoreCase))
            && l[3] is not ('-' or '_'));

    static bool Retry(long generation, IClientContext context)
    {
        lock (Gate)
        {
            if (Interlocked.Read(ref _generation) != generation || !ReferenceEquals(_context, context)) return false;
            if (++_retries > MaxRetries) Volatile.Write(ref _state, 1);
        }
        return false;
    }

    // Only commit while this call's context is still the live one: a finished scan must never overwrite
    // the state a later Init or Reset installed.
    static void Commit(long generation, int state, IClientContext context)
    {
        lock (Gate)
        {
            if (Interlocked.Read(ref _generation) != generation || !ReferenceEquals(_context, context)) return;
            Volatile.Write(ref _state, state);
        }
    }

    static void WarnThrottled(IClientContext? context, string message, long generation)
    {
        if (Interlocked.Read(ref _generation) != generation || context is null || !ReferenceEquals(_context, context)) return;
        long now = Environment.TickCount64;
        long previous = Interlocked.Read(ref _lastWarnTicks);
        if (previous != 0 && now - previous < ScanBackoffMs) return;
        if (Interlocked.CompareExchange(ref _lastWarnTicks, now, previous) != previous) return;
        if (Interlocked.Read(ref _generation) != generation || !ReferenceEquals(_context, context)) return;
        context.Logger.Warn(message);
    }

    static bool IsKanaOrHangul(char ch) =>
        ch is >= '\u3040' and <= '\u30ff' or >= '\u31f0' and <= '\u31ff' or >= '\uac00' and <= '\ud7af'
            or >= '\u1100' and <= '\u11ff' or >= '\u3130' and <= '\u318f' or >= '\uff65' and <= '\uffdc';

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;


}
