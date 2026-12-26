using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Mercenaries326;

// Client-side language detection from the game's own data tables. Init/Reset may run on non-game threads,
// so all mutable state is read/written through Volatile and scan results are published through a generation
// counter: a scan that started before a Reset can never resurrect a stale verdict afterwards.
internal static class Mercenaries326ClientLang
{
    // Non-volatile field accessed only through Volatile.Read/Write (a ref to a volatile field is a CS0420 error).
    static IClientContext? _context;
    static int _state; // 0 = unknown, 1 = English/non-Chinese, 2 = Simplified Chinese
    static int _generation; // bumped by Init/Reset; stale scans must not publish
    static int _retries; // bounded table scans so a missing table cannot rescan every frame
    static long _nextProbe; // TickCount64 gate: at most one scan attempt per 2 s
    static readonly object Gate = new();
    const long RetryMs = 2000;

    internal static void Init(IClientContext context)
    {
        lock (Gate)
        {
            Volatile.Write(ref _context, context);
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _state, 0);
            Volatile.Write(ref _retries, 0);
            Interlocked.Exchange(ref _nextProbe, 0);
        }
    }

    internal static void Reset()
    {
        lock (Gate)
        {
            Volatile.Write(ref _context, null);
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _state, 0);
            Volatile.Write(ref _retries, 0);
            Interlocked.Exchange(ref _nextProbe, 0);
        }
    }

    internal static bool IsSimplifiedLanguage(string? lang)
    {
        string l = (lang ?? string.Empty).Trim();
        if (string.Equals(l, "Simplified Chinese", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(l, "zh-Hans", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-SG", StringComparison.OrdinalIgnoreCase)) return true;
        // Require a real region suffix; a bare "zh-Hans-" or a doubled hyphen is malformed, not Simplified.
        const string prefix = "zh-Hans-";
        return l.Length > prefix.Length && l.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && l[prefix.Length] != '-';
    }

    // Maximum table-scan attempts before the verdict is latched to "unknown falls back to English".
    const int MaxRetries = 120;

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
            // The generation was read BEFORE the context snapshot: a Reset/Init in between invalidates this scan.
            var tables = Volatile.Read(ref _context)?.Game.DatTables;
            if (tables is null) return RetryOrFallback(generation);
            string lang = (tables.ActiveLanguage ?? string.Empty).Trim();
            if (IsSimplifiedLanguage(lang)) { Publish(generation, 2); return true; }
            if (!IsEnglishLanguage(lang)) { Publish(generation, 1); return false; }
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return RetryOrFallback(generation);
            bool any = false, sawSimplified = false, sawTraditional = false, sawOtherScript = false;
            foreach (IDatRow row in baseTypes.Rows)
            {
                string? id = row.GetString("Id");
                if (id is null || !id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("Metadata/Items/Currency/Mods/", StringComparison.OrdinalIgnoreCase)) continue;
                string? name = row.GetString("Name");
                // A currency row without a name says nothing; do not count it before a real sample exists.
                if (string.IsNullOrEmpty(name)) continue;
                any = true;
                foreach (char ch in name)
                {
                    // Kana anywhere means the client is Japanese (some Shinjitai glyphs equal Simplified forms);
                    // Hangul means Korean. Neither is Simplified Chinese.
                    if (IsKanaOrHangul(ch)) { sawOtherScript = true; break; }
                    if (IsTraditionalOnly(ch)) sawTraditional = true;
                    else if (IsSimplifiedOnly(ch)) sawSimplified = true;
                }
                if (sawTraditional || sawOtherScript) break;
            }
            if (!any) return RetryOrFallback(generation);
            bool result = sawSimplified && !sawTraditional && !sawOtherScript;
            Publish(generation, result ? 2 : 1);
            return result;
        }
        catch { return RetryOrFallback(generation); }
    }

    static bool IsEnglishLanguage(string l) =>
        l.Length == 0
        || l.Equals("English", StringComparison.OrdinalIgnoreCase)
        || l.Equals("en", StringComparison.OrdinalIgnoreCase)
        || (l.Length > 3 && (l.StartsWith("en-", StringComparison.OrdinalIgnoreCase) || l.StartsWith("en_", StringComparison.OrdinalIgnoreCase))
            && l[3] is not ('-' or '_'));

    // Publish only if no Init/Reset happened while this scan was in flight.
    static void Publish(int generation, int value)
    {
        lock (Gate)
        {
            if (Volatile.Read(ref _generation) == generation && Volatile.Read(ref _context) is not null)
                Volatile.Write(ref _state, value);
        }
    }

    // Tables are not loaded yet: retry a bounded number of scans, then fall back to English permanently.
    static bool RetryOrFallback(int generation)
    {
        lock (Gate)
        {
            if (Volatile.Read(ref _generation) != generation || Volatile.Read(ref _context) is null) return false;
            if (++_retries > MaxRetries) Volatile.Write(ref _state, 1);
        }
        return false;
    }

    static bool IsKanaOrHangul(char ch) =>
        (ch >= 0x3040 && ch <= 0x30FF)          // Hiragana + Katakana
        || (ch >= 0x31F0 && ch <= 0x31FF)       // Katakana Phonetic Extensions
        || (ch >= 0xAC00 && ch <= 0xD7AF)       // Hangul syllables
        || (ch >= 0x1100 && ch <= 0x11FF)       // Hangul Jamo
        || (ch >= 0x3130 && ch <= 0x318F)       // Hangul Compatibility Jamo
        || (ch >= 0xFF65 && ch <= 0xFF9F)       // Halfwidth Katakana
        || (ch >= 0xFFA0 && ch <= 0xFFDC);      // Halfwidth Hangul Jamo

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;
}
