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
    static readonly object Gate = new();

    internal static void Init(IClientContext context)
    {
        lock (Gate)
        {
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _context, context);
            Volatile.Write(ref _state, 0);
            Interlocked.Exchange(ref _nextScanTicks, 0);
            Interlocked.Exchange(ref _lastWarnTicks, 0);
            _language = null;
            _coreDescriptions = null;
        }
    }

    internal static void Reset()
    {
        lock (Gate)
        {
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _context, null);
            Volatile.Write(ref _state, 0);
            Interlocked.Exchange(ref _nextScanTicks, 0);
            Interlocked.Exchange(ref _lastWarnTicks, 0);
            _language = null;
            _coreDescriptions = null;
        }
    }

    internal static bool IsSimplifiedLanguage(string? lang)
    {
        string l = (lang ?? string.Empty).Trim();
        if (string.Equals(l, "Simplified Chinese", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(l, "zh-Hans", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-SG", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh_CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh_SG", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh_Hans", StringComparison.OrdinalIgnoreCase)) return true;
        // A bare "zh-Hans-" or a doubled hyphen is malformed, not Simplified Chinese.
        const string prefix = "zh-Hans-";
        return l.Length > prefix.Length && l.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && l[prefix.Length] != '-';
    }

    internal static bool IsZh()
    {
        int state = Volatile.Read(ref _state);
        if (state != 0) return state == 2;
        long generation = Interlocked.Read(ref _generation);
        var context = Volatile.Read(ref _context);
        if (context is null) return false;
        try
        {
            // The generation was read BEFORE this context snapshot; a Reset/Init between them invalidates this scan.
            var tables = context.Game.DatTables;
            if (tables is null) return false;
            string lang = (tables.ActiveLanguage ?? string.Empty).Trim();
            if (IsSimplifiedLanguage(lang)) { Publish(generation, 2); return true; }
            if (!IsEnglishTag(lang))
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
            WarnThrottled(ex.Message, generation, context);
            return false;
        }
    }

    static bool IsEnglishTag(string l) =>
        l.Length == 0
        || l.Equals("English", StringComparison.OrdinalIgnoreCase)
        || l.Equals("en", StringComparison.OrdinalIgnoreCase)
        || (l.Length > 3 && (l.StartsWith("en-", StringComparison.OrdinalIgnoreCase) || l.StartsWith("en_", StringComparison.OrdinalIgnoreCase))
            && l[3] is not ('-' or '_'));

    static void Publish(long generation, int state)
    {
        lock (Gate)
        {
            if (Interlocked.Read(ref _generation) == generation && Volatile.Read(ref _context) is not null)
                Volatile.Write(ref _state, state);
        }
    }

    static void WarnThrottled(string message, long generation, IClientContext context)
    {
        long now = Environment.TickCount64;
        long last = Interlocked.Read(ref _lastWarnTicks);
        if (last != 0 && now - last < WarnIntervalMs) return;
        if (Interlocked.CompareExchange(ref _lastWarnTicks, now, last) != last) return;
        if (Interlocked.Read(ref _generation) != generation || !ReferenceEquals(Volatile.Read(ref _context), context)) return;
        context.Logger.Warn($"[sentinel] client language detection failed: {message}");
    }

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;

    static readonly HashSet<string> Reported = new(StringComparer.Ordinal);
    static string? _language;
    static Dictionary<string, string>? _coreDescriptions;

    static void ReportOnce(IClientContext? context, string message)
    {
        if (context?.Logger is not { } logger) return;
        lock (Gate)
        {
            if (!Reported.Add(message)) return;
        }
        logger.Warn($"[sentinel] {message}");
    }

    /// <summary>The language folder this client really has localized tables in. ActiveLanguage is the client's own
    /// name for it (<c>zh-Hans</c>), but the tables sit in <c>Data/Simplified Chinese/</c>, and a name without that
    /// folder silently falls back to the English root table.</summary>
    internal static string? ChineseLanguage()
    {
        lock (Gate)
        {
            if (_language is not null) return _language;
            var context = Volatile.Read(ref _context);
            var tables = context?.Game.DatTables;
            if (tables is null) return null;
            foreach (string candidate in new[] { "Simplified Chinese", "Traditional Chinese", tables.ActiveLanguage })
            {
                if (string.IsNullOrWhiteSpace(candidate)) continue;
                try
                {
                    IDatTable? table = tables.GetTable("BaseItemTypes", candidate);
                    if (table is not null && !table.Language.Equals("English", StringComparison.OrdinalIgnoreCase))
                    {
                        _language = candidate;
                        return _language;
                    }
                }
                catch (Exception ex)
                {
                    ReportOnce(context, $"'{candidate}' tables could not be opened: {ex.GetType().Name}: {ex.Message}");
                }
            }
            ReportOnce(context, $"this client has no Chinese BaseItemTypes folder (active language '{tables.ActiveLanguage}')");
            return null;
        }
    }

    /// <summary>Indexes each currency core's description once, from the language folder the names come from.</summary>
    static void EnsureDescriptions(IClientContext context, string language)
    {
        lock (Gate)
        {
            if (_coreDescriptions is not null) return;
            try
            {
                var tables = context.Game.DatTables;
                if (tables?.GetTable("CurrencyItems", language) is not { } currency) return;
                if (tables.GetTable("BaseItemTypes", language) is not { } baseTypes) return;
                var descriptions = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (IDatRow row in currency.Rows)
                {
                    if (row.GetForeignRow("BaseItemTypesKey") is not { } reference || reference > int.MaxValue) continue;
                    int index = (int)reference;
                    if (index >= baseTypes.RowCount) continue;
                    string id = baseTypes.GetRow(index).GetString("Id");
                    if (id.Length == 0) continue;
                    string text = row.GetString("Description");
                    if (text.Length > 0) descriptions[id] = text;
                }
                _coreDescriptions = descriptions;
            }
            catch (Exception ex)
            {
                ReportOnce(context, $"core descriptions could not be indexed: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    /// <summary>The base item's name in this client's language, or <paramref name="fallback"/> when it has none.</summary>
    internal static string ItemName(string baseId, string fallback)
    {
        if (!IsZh() || string.IsNullOrEmpty(baseId)) return fallback;
        var context = Volatile.Read(ref _context);
        if (context is null || ChineseLanguage() is not { } language) return fallback;
        try
        {
            if (context.Game.DatTables?.FindRowById("BaseItemTypes", baseId, language) is not { } row)
            {
                ReportOnce(context, $"BaseItemTypes has no row for '{baseId}' in '{language}'");
                return fallback;
            }
            string name = row.GetString("Name");
            if (name.Length > 0) return name;
            ReportOnce(context, $"BaseItemTypes row '{baseId}' has no name in '{language}'");
        }
        catch (Exception ex)
        {
            ReportOnce(context, $"the name of '{baseId}' could not be read: {ex.GetType().Name}: {ex.Message}");
        }
        return fallback;
    }

    /// <summary>The core's description in this client's language, or <paramref name="fallback"/> when it has none.</summary>
    internal static string ItemDescription(string baseId, string fallback)
    {
        if (!IsZh() || string.IsNullOrEmpty(baseId)) return fallback;
        var context = Volatile.Read(ref _context);
        if (context is null || ChineseLanguage() is not { } language) return fallback;
        EnsureDescriptions(context, language);
        Dictionary<string, string>? descriptions;
        lock (Gate) descriptions = _coreDescriptions;
        if (descriptions is not null && descriptions.TryGetValue(baseId, out string? text) && text.Length > 0) return text;
        ReportOnce(context, $"CurrencyItems has no description for '{baseId}' in '{language}'");
        return fallback;
    }

    /// <summary>An affix's name in this client's language, or null when the Mods table has none.</summary>
    internal static string? ModName(string id)
    {
        if (!IsZh() || string.IsNullOrEmpty(id)) return null;
        var context = Volatile.Read(ref _context);
        if (context is null || ChineseLanguage() is not { } language) return null;
        try
        {
            if (context.Game.DatTables?.FindRowById("Mods", id, language) is { } row)
            {
                string name = row.GetString("Name");
                if (name.Length > 0) return name;
            }
            ReportOnce(context, $"Mods has no name for '{id}' in '{language}'");
        }
        catch (Exception ex)
        {
            ReportOnce(context, $"the name of '{id}' could not be read: {ex.GetType().Name}: {ex.Message}");
        }
        return null;
    }

    /// <summary>A magic item's name in this client's language: the prefix, then the base with the suffix. An affix
    /// name that is an adjective ("奢侈的") reads better in front of the base; a noun-like one takes 之. Null when the
    /// client has no Chinese for either affix, so the caller keeps the server's name.</summary>
    internal static string? MagicName(string prefixId, string suffixId, string baseName)
    {
        if (!IsZh() || (prefixId.Length == 0 && suffixId.Length == 0)) return null;
        string? prefix = ModName(prefixId);
        string? suffix = ModName(suffixId);
        if (prefix is null && suffix is null) return null;
        string head = suffix is null ? baseName
           : suffix.EndsWith('的') ? suffix + baseName
            : $"{baseName}之{suffix}";
        return prefix is null ? head : $"{prefix} {head}";
    }

    /// <summary>A rare item's name words in this client's language. The Words table is indexed by row number, and a
    /// localized copy has to exist in <c>Data/&lt;language&gt;/</c>; null when it has no row for a word.</summary>
    internal static string? RareName(IReadOnlyList<uint> keys)
    {
        if (!IsZh() || keys is null || keys.Count == 0) return null;
        var context = Volatile.Read(ref _context);
        if (context is null || ChineseLanguage() is not { } language) return null;
        try
        {
            if (context.Game.DatTables?.GetTable("Words", language) is not { } words)
            {
                ReportOnce(context, $"this client has no Words table in '{language}'");
                return null;
            }
            var parts = new List<string>(keys.Count);
            foreach (uint key in keys)
            {
                if (key >= words.RowCount) continue;
                IDatRow row = words.GetRow((int)key);
                // The localized copy keeps the English word in Text and the translation in Text2.
                string text = row.GetString("Text2");
                if (text.Length == 0) text = row.GetString("Text");
                if (text.Length > 0) parts.Add(text);
            }
            if (parts.Count > 0 && parts.Count == keys.Count) return string.Join(' ', parts);
            ReportOnce(context, $"Words has no text for one of {keys.Count} name word(s) in '{language}'");
        }
        catch (Exception ex)
        {
            ReportOnce(context, $"the name words could not be read: {ex.GetType().Name}: {ex.Message}");
        }
        return null;
    }

}
