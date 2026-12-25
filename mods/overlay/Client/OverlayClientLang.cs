using System.Threading;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

internal static class OverlayClientLang
{
    static readonly object Gate = new();
    static IClientContext? _context;
    static int _state; // 0 = unknown, 1 = English/non-Chinese, 2 = Simplified Chinese
    static long _nextScanAtMs;
    static int _retries;
    const long ScanRetryMs = 1000;
    const int MaxRetries = 120;
    [ThreadStatic] static int _frameState; // 0 = no frame scope, 1 = English, 2 = Simplified Chinese

    internal static void Init(IClientContext context)
    {
        lock (Gate)
        {
            _context = context;
            Volatile.Write(ref _state, 0);
            Volatile.Write(ref _nextScanAtMs, 0);
            Volatile.Write(ref _retries, 0);
        }
    }

    internal static void Reset()
    {
        lock (Gate)
        {
            _context = null;
            Volatile.Write(ref _state, 0);
            Volatile.Write(ref _nextScanAtMs, 0);
            Volatile.Write(ref _retries, 0);
        }
    }

    internal static bool IsSimplifiedLanguage(string? lang)
    {
        string l = (lang ?? string.Empty).Trim();
        return string.Equals(l, "zh-Hans", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "Simplified Chinese", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-SG", StringComparison.OrdinalIgnoreCase)
            || (l.Length > "zh-Hans-".Length && l.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase) && l["zh-Hans-".Length] != '-');
    }

    static bool IsEnglishTag(string lang) =>
        string.Equals(lang, "English", StringComparison.OrdinalIgnoreCase)
        || string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase)
        || (lang.Length > 3 && (lang.StartsWith("en-", StringComparison.OrdinalIgnoreCase) || lang.StartsWith("en_", StringComparison.OrdinalIgnoreCase))
            && lang[3] is not ('-' or '_'));

    internal static int BeginFrame()
    {
        int prior = _frameState;
        _frameState = IsZhCore() ? 2 : 1;
        return prior;
    }

    internal static void EndFrame(int prior) => _frameState = prior;

    internal static bool IsZh() => _frameState != 0 ? _frameState == 2 : IsZhCore();

    static bool IsZhCore()
    {
        int state = Volatile.Read(ref _state);
        if (state != 0) return state == 2;
        lock (Gate)
        {
            state = Volatile.Read(ref _state);
            if (state != 0) return state == 2;
            long now = Environment.TickCount64;
            try
            {
                var tables = _context?.Game.DatTables;
                if (tables is null) return Retry();
                // The fallback scan is expensive; throttle any attempt that cannot resolve yet, including failures.
                long next = Volatile.Read(ref _nextScanAtMs);
                if (now < next) return false;
                Volatile.Write(ref _nextScanAtMs, now + ScanRetryMs);
                string lang = (tables.ActiveLanguage ?? string.Empty).Trim();
                if (IsSimplifiedLanguage(lang)) { Volatile.Write(ref _state, 2); return true; }
                if (!(lang.Length == 0 || IsEnglishTag(lang)))
                { Volatile.Write(ref _state, 1); return false; }

                // The fallback row scan is expensive; throttle retries and latch English after the cap.
                var baseTypes = tables.GetTable("BaseItemTypes");
                if (baseTypes is null) return Retry();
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
                if (!any) return Retry();
                bool result = sawSimplified && !sawTraditional && !sawOtherScript;
                Volatile.Write(ref _state, result ? 2 : 1);
                return result;
            }
            catch
            {
                return Retry();
            }
        }
    }

    static bool Retry()
    {
        if (++_retries > MaxRetries) Volatile.Write(ref _state, 1);
        return false;
    }

    // Fallback for localized data loaded while ActiveLanguage still reports English/empty.
    // Shared Han glyphs alone are not enough to distinguish Simplified from Traditional Chinese.
    // Kana/Hangul veto Japanese and Korean data because some Japanese Shinjitai glyphs match Simplified forms.
    static bool IsKanaOrHangul(char ch) =>
        (ch >= '\u3040' && ch <= '\u30FF')
        || (ch >= '\u31F0' && ch <= '\u31FF')
        || (ch >= '\uAC00' && ch <= '\uD7AF')
        || (ch >= '\u1100' && ch <= '\u11FF')
        || (ch >= '\u3130' && ch <= '\u318F')
        || (ch >= '\uFF65' && ch <= '\uFFDC');

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;

    internal static string T(bool zh, string en, string zhText) => zh ? zhText : en;
    internal static string T(string en, string zh) => IsZh() ? zh : en;
}
