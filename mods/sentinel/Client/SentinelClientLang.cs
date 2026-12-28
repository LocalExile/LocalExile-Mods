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
            Reported.Clear();
            ClearWordCache();
            Interlocked.Exchange(ref _languageProbeTicks, 0);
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
            Reported.Clear();
            ClearWordCache();
            Interlocked.Exchange(ref _languageProbeTicks, 0);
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

    static void ReportOnce(IClientContext? context, string message, long generation)
    {
        if (context?.Logger is not { } logger) return;
        lock (Gate)
        {
            // A reload may have reset the state since the caller read the tables; do not log old-context warnings.
            // `generation` is the caller's snapshot, not the current one, so a reload during the table read is caught.
            if (generation != Interlocked.Read(ref _generation)) return;
            if (!ReferenceEquals(Volatile.Read(ref _context), context)) return;
            if (!Reported.Add(message)) return;
        }
        logger.Warn($"[sentinel] {message}");
    }

    /// <summary>The language folder this client really has localized tables in. ActiveLanguage is the client's own
    /// name for it (<c>zh-Hans</c>), but the tables sit in <c>Data/Simplified Chinese/</c>, and a name without that
    /// folder silently falls back to the English root table.</summary>
    internal static string? ChineseLanguage(IClientContext context, long generation)
    {
        lock (Gate)
        {
            if (_language is not null) return _language;
        }
        var tables = context.Game.DatTables;
        if (tables is null) return null;
        // A missing Data/<language>/ folder makes DatTableService fall back to the English root table while still
        // stamping the requested language on it, so the folder name alone proves nothing. Re-probe at most once per
        // BackoffSeconds, and accept a folder only when its rows really carry Chinese.
        long now = Environment.TickCount64;
        long lastProbe = Interlocked.Read(ref _languageProbeTicks);
        if (lastProbe != 0 && now - lastProbe < BackoffSeconds * 1000) return null;
        // Claim the probe so concurrent callers do not repeat the disk work (same pattern as _nextScanTicks).
        if (Interlocked.CompareExchange(ref _languageProbeTicks, now, lastProbe) != lastProbe) return null;
        // Reading the tables touches disk and DAT parsing, and logging takes the logger's lock: both stay outside Gate so
        // a name lookup on the game thread never waits behind them.
        string? found = null;
        var silentFallback = new List<string>();
        var unreadable = new List<string>();
        string activeLanguage = string.Empty;
        try { activeLanguage = tables.ActiveLanguage ?? string.Empty; }
        catch (Exception ex) { unreadable.Add($"ActiveLanguage ({ex.GetType().Name}: {ex.Message})"); }
        foreach (string candidate in new[] { "Simplified Chinese", activeLanguage })
        {
            if (string.IsNullOrWhiteSpace(candidate)) continue;
            try
            {
                IDatTable? table = tables.GetTable("BaseItemTypes", candidate);
                if (table is not null && HasChineseContent(table))
                {
                    found = candidate;
                    break;
                }
                if (table is not null) silentFallback.Add(candidate);
            }
            catch (Exception ex)
            {
                unreadable.Add($"{candidate} ({ex.GetType().Name}: {ex.Message})");
            }
        }
        lock (Gate)
        {
            // A reload may have reset the state while the tables were being read; publishing then would cache the
            // previous context's answer into the new one.
            if (generation != Interlocked.Read(ref _generation)) return null;
            if (found is not null)
            {
                // A concurrent caller may have published first; keep what is already cached.
                _language ??= found;
            }
            // Nothing cached: the CAS claim above already moved the backoff window.
        }
        if (found is not null) return found;
        foreach (string candidate in silentFallback)
            ReportOnce(context, $"'{candidate}' BaseItemTypes carries no Chinese (silent English fallback)", generation);
        foreach (string failure in unreadable)
            ReportOnce(context, $"tables could not be opened: {failure}", generation);
        ReportOnce(context, $"this client has no Chinese BaseItemTypes folder (active language '{activeLanguage}')", generation);
        return null;
    }

    /// <summary>Seconds to wait before re-probing after no folder carried Chinese, so a Chinese-less client does not
    /// re-read tables on every name lookup.</summary>
    const int BackoffSeconds = 30;

    static long _languageProbeTicks;

    /// <summary>Whether a table really carries Chinese. Samples the first rows of <c>Name</c>, because a table loaded
    /// from the English root can still report the language that was asked for.</summary>
    static bool HasChineseContent(IDatTable table)
    {
        // Simplified Chinese needs a Simplified-only character and no Traditional-only one; a Traditional, Kanji or
        // Hanja table must not pass for it.
        int rows = Math.Min(table.RowCount, 256);
        bool simplified = false;
        for (int i = 0; i < rows; i++)
        {
            foreach (char c in table.GetRow(i).GetString("Name"))
            {
                if (c is >= '\u3040' and <= '\u30ff' or >= '\uac00' and <= '\ud7af') return false;
                if (IsTraditionalOnly(c)) return false;
                if (IsSimplifiedOnly(c)) simplified = true;
            }
        }
        return simplified;
    }

    static bool HasCjk(string text)
    {
        // A Chinese word: any CJK ideograph, but not kana, hangul or a Traditional-only character.
        foreach (char c in text)
        {
            if (c is >= '\u3040' and <= '\u30ff' or >= '\uac00' and <= '\ud7af') return false;
            if (IsTraditionalOnly(c)) return false;
            if (c >= '\u3400' && c <= '\u9fff') return true;
        }
        return false;
    }

    /// <summary>Indexes each currency core's description once, from the language folder the names come from.</summary>
    static void EnsureDescriptions(IClientContext context, string language, long generation)
    {
        lock (Gate)
        {
            if (_coreDescriptions is not null) return;
        }
        // Both tables are read outside Gate: this is disk I/O plus DAT parsing, and a name lookup on the game thread
        // must not wait for it.
        Dictionary<string, string>? descriptions = null;
        string? failure = null;
        try
        {
            var tables = context.Game.DatTables;
            if (tables?.GetTable("CurrencyItems", language) is { } currency
                && tables.GetTable("BaseItemTypes", language) is { } baseTypes)
            {
                descriptions = new Dictionary<string, string>(StringComparer.Ordinal);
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
            }
        }
        catch (Exception ex)
        {
            failure = $"{ex.GetType().Name}: {ex.Message}";
        }
        if (failure is not null)
        {
            ReportOnce(context, $"core descriptions could not be indexed: {failure}", generation);
            return;
        }
        if (descriptions is null) return;
        lock (Gate)
        {
            // Do not publish into a context that was replaced while the tables were read.
            if (generation != Interlocked.Read(ref _generation)) return;
            _coreDescriptions ??= descriptions;
        }
    }

    /// <summary>The base item's name in this client's language, or <paramref name="fallback"/> when it has none.</summary>
    internal static string ItemName(string baseId, string fallback)
    {
        if (!IsZh() || string.IsNullOrEmpty(baseId)) return fallback;
        long generation = Interlocked.Read(ref _generation);
        var context = Volatile.Read(ref _context);
        if (context is null || ChineseLanguage(context, generation) is not { } language) return fallback;
        try
        {
            if (context.Game.DatTables?.FindRowById("BaseItemTypes", baseId, language) is not { } row)
            {
                ReportOnce(context, $"BaseItemTypes has no row for '{baseId}' in '{language}'", generation);
                return fallback;
            }
            string name = row.GetString("Name");
            if (name.Length > 0) return name;
            ReportOnce(context, $"BaseItemTypes row '{baseId}' has no name in '{language}'", generation);
        }
        catch (Exception ex)
        {
            ReportOnce(context, $"the name of '{baseId}' could not be read: {ex.GetType().Name}: {ex.Message}", generation);
        }
        return fallback;
    }

    /// <summary>The core's description in this client's language, or <paramref name="fallback"/> when it has none.</summary>
    internal static string ItemDescription(string baseId, string fallback)
    {
        if (!IsZh() || string.IsNullOrEmpty(baseId)) return fallback;
        long generation = Interlocked.Read(ref _generation);
        var context = Volatile.Read(ref _context);
        if (context is null || ChineseLanguage(context, generation) is not { } language) return fallback;
        EnsureDescriptions(context, language, generation);
        Dictionary<string, string>? descriptions;
        lock (Gate) descriptions = _coreDescriptions;
        if (descriptions is not null && descriptions.TryGetValue(baseId, out string? text) && text.Length > 0) return text;
        ReportOnce(context, $"CurrencyItems has no description for '{baseId}' in '{language}'", generation);
        return fallback;
    }

    /// <summary>An affix's name in this client's language, or null when the Mods table has none.</summary>
    internal static string? ModName(string id)
    {
        if (!IsZh() || string.IsNullOrWhiteSpace(id)) return null;
        long generation = Interlocked.Read(ref _generation);
        var context = Volatile.Read(ref _context);
        if (context is null || ChineseLanguage(context, generation) is not { } language) return null;
        try
        {
            if (context.Game.DatTables?.FindRowById("Mods", id, language) is { } row)
            {
                string name = row.GetString("Name");
                if (name.Length > 0) return name;
            }
            ReportOnce(context, $"Mods has no name for '{id}' in '{language}'", generation);
        }
        catch (Exception ex)
        {
            ReportOnce(context, $"the name of '{id}' could not be read: {ex.GetType().Name}: {ex.Message}", generation);
        }
        return null;
    }

    /// <summary>A magic item's name in this client's language: the prefix, then the base with the suffix. An affix
    /// name that is an adjective ("奢侈的") reads better in front of the base; a noun-like one takes 之. Null when the
    /// client has no Chinese for either affix, so the caller keeps the server's name.</summary>
    internal static string? MagicName(string? prefixId, string? suffixId, string baseName)
    {
        // An older server half omits both ids, and the codec leaves them null; guard instead of dereferencing them.
        if (!IsZh() || (string.IsNullOrWhiteSpace(prefixId) && string.IsNullOrWhiteSpace(suffixId))) return null;
        string? prefix = ModName(prefixId ?? string.Empty);
        string? suffix = ModName(suffixId ?? string.Empty);
        // An id the server did send but this client cannot name must not be dropped: the resulting name would be
        // missing one of its components, which reads as a different item. Fall back to the server's name instead.
        if (!string.IsNullOrWhiteSpace(prefixId) && prefix is null) return null;
        if (!string.IsNullOrWhiteSpace(suffixId) && suffix is null) return null;
        string head = suffix is null ? baseName
           : suffix.EndsWith('的') ? suffix + baseName
            : $"{baseName}之{suffix}";
        return prefix is null ? head : $"{prefix} {head}";
    }

    /// <summary>A rare item's name words in this client's language. The server sends <c>Words.dat</c> <c>HASH32</c>
    /// values, not row numbers, so the table is indexed by that column; null when the localized copy has no Chinese for
    /// one of the words, so the caller keeps the server's name instead of mixing English in.</summary>
    internal static string? RareName(IReadOnlyList<uint> keys)
    {
        if (!IsZh() || keys is null || keys.Count == 0) return null;
        long generation = Interlocked.Read(ref _generation);
        var context = Volatile.Read(ref _context);
        if (context is null || ChineseLanguage(context, generation) is not { } language) return null;
        try
        {
            if (context.Game.DatTables?.GetTable("Words", language) is not { } words)
            {
                ReportOnce(context, $"this client has no Words table in '{language}'", generation);
                return null;
            }
            Dictionary<uint, IDatRow> byHash = WordsByHash(words, language, generation);
            var parts = new List<string>(keys.Count);
            foreach (uint key in keys)
            {
                if (!byHash.TryGetValue(key, out IDatRow? row)) continue;
                // The localized copy keeps the English word in Text and the translation in Text2. An empty Text2 means
                // this word has no Chinese in the client, so it must not fall back to the English word.
                string text = row.GetString("Text2");
                if (text.Length > 0 && HasCjk(text)) parts.Add(text);
            }
            if (generation != Interlocked.Read(ref _generation)) return null;
            if (parts.Count > 0 && parts.Count == keys.Count) return string.Join(' ', parts);
            ReportOnce(context, $"Words has no Chinese for one of {keys.Count} name word(s) in '{language}'", generation);
        }
        catch (Exception ex)
        {
            ReportOnce(context, $"the name words could not be read: {ex.GetType().Name}: {ex.Message}", generation);
        }
        return null;
    }

    static readonly object WordCacheGate = new();
    static Dictionary<uint, IDatRow>? _wordsByHash;
    static string? _wordsLanguage;
    static IDatTable? _wordsTable;
    static long _wordsGeneration;

    /// <summary>Drops the <c>Words</c> index so a reload rebuilds it from the next language's tables.</summary>
    static void ClearWordCache()
    {
        lock (WordCacheGate)
        {
            _wordsByHash = null;
            _wordsLanguage = null;
            _wordsTable = null;
            _wordsGeneration = 0;
        }
    }

    /// <summary>The <c>Words</c> table indexed by its <c>HASH32</c> column, rebuilt when the language changes.</summary>
    static Dictionary<uint, IDatRow> WordsByHash(IDatTable words, string language, long generation)
    {
        lock (WordCacheGate)
        {
            if (_wordsByHash is not null && _wordsGeneration == generation && ReferenceEquals(_wordsTable, words)
                && string.Equals(_wordsLanguage, language, StringComparison.Ordinal))
                return _wordsByHash;
            var map = new Dictionary<uint, IDatRow>(words.RowCount);
            for (int i = 0; i < words.RowCount; i++)
            {
                IDatRow row = words.GetRow(i);
                map.TryAdd(row.GetUInt32("HASH32"), row);
            }
            // A reload may have bumped the generation while the index was being built; never publish a stale map.
            if (generation != Interlocked.Read(ref _generation)) return map;
            _wordsByHash = map;
            _wordsLanguage = language;
            _wordsTable = words;
            _wordsGeneration = generation;
            return map;
        }
    }

}
