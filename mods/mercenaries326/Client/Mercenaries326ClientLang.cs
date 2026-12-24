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

    internal static void Init(IClientContext context)
    {
        Volatile.Write(ref _context, context);
        Volatile.Write(ref _state, 0);
        Volatile.Write(ref _retries, 0);
        Interlocked.Increment(ref _generation);
    }

    internal static void Reset()
    {
        Volatile.Write(ref _context, null);
        Volatile.Write(ref _state, 0);
        Volatile.Write(ref _retries, 0);
        Interlocked.Increment(ref _generation);
    }

    internal static bool IsSimplifiedLanguage(string? lang) =>
        (lang ?? string.Empty).Trim() is var l
        && (string.Equals(l, "zh-Hans", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-SG", StringComparison.OrdinalIgnoreCase)
            // Require a real region suffix; a bare "zh-Hans-" is malformed, not Simplified.
            || (l.Length > "zh-Hans-".Length && l.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase)));

    // Maximum table-scan attempts before the verdict is latched to "unknown falls back to English".
    const int MaxRetries = 120;

    internal static bool IsZh()
    {
        int state = Volatile.Read(ref _state);
        if (state != 0) return state == 2;
        try
        {
            var tables = Volatile.Read(ref _context)?.Game.DatTables;
            if (tables is null) return false;
            int generation = Volatile.Read(ref _generation);
            string lang = (tables.ActiveLanguage ?? "").Trim();
            if (IsSimplifiedLanguage(lang)) { Publish(generation, 2); return true; }
            if (!(lang.Length == 0 || lang.Equals("English", StringComparison.OrdinalIgnoreCase) || lang.StartsWith("en", StringComparison.OrdinalIgnoreCase)))
            { Publish(generation, 1); return false; }
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return RetryOrFallback(generation);
            bool any = false, sawSimplified = false, sawTraditional = false;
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
                    if (IsKanaOrHangul(ch)) { sawTraditional = true; break; }
                    if (IsTraditionalOnly(ch)) sawTraditional = true;
                    else if (IsSimplifiedOnly(ch)) sawSimplified = true;
                }
                if (sawTraditional) break;
            }
            if (!any) return RetryOrFallback(generation);
            bool result = sawSimplified && !sawTraditional;
            Publish(generation, result ? 2 : 1);
            return result;
        }
        catch { return false; }
    }

    // Publish only if no Init/Reset happened while this scan was in flight.
    static void Publish(int generation, int value)
    {
        if (Volatile.Read(ref _generation) == generation)
            Volatile.Write(ref _state, value);
    }

    // Tables are not loaded yet: retry a bounded number of frames, then fall back to English permanently.
    static bool RetryOrFallback(int generation)
    {
        if (Interlocked.Increment(ref _retries) > MaxRetries)
            Publish(generation, 1);
        return false;
    }

    static bool IsKanaOrHangul(char ch) =>
        (ch >= 0x3040 && ch <= 0x30FF)          // Hiragana + Katakana
        || (ch >= 0xAC00 && ch <= 0xD7AF)       // Hangul syllables
        || (ch >= 0x1100 && ch <= 0x11FF);      // Hangul Jamo

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;
}
