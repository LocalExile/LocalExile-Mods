using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DeathRecap.Client;

/// <summary>Client language detection for the <c>deathrecap</c> panel and for Chinese monster display names.</summary>
internal static class DeathRecapClientLang
{
    /// <summary>Retry interval while the dat tables are not loaded yet, so a missing table is retried instead of
    /// rescanning every frame.</summary>
    const long RetryIntervalMs = 2000;

    /// <summary>Fruitless monster-name scans before English names are latched for the rest of the session.</summary>
    const int MonsterScanAttempts = 5;

    static IClientContext? _context; // read and written only through Volatile, so a reload cannot publish a torn view
    static int _state;      // 0 = undecided, 1 = English/non-Chinese, 2 = Simplified Chinese
    static int _generation; // bumped by Init/Reset: an in-flight scan must not publish a decision they dropped
    static long _nextProbe; // TickCount64 gate for the next detection attempt
    /// <summary>Failed detection attempts that threw; after <see cref="MaxScanFailures"/> the client latches English.</summary>
    static int _probeFailures;
    const int MaxScanFailures = 5;

    // Serializes Init/Reset against Publish: the generation check and the state write happen in one critical section,
    // so a scan that started before a reload can never overwrite the reset state afterwards.
    static readonly object StateGate = new();

    internal static void Init(IClientContext context)
    {
        lock (StateGate)
        {
            Volatile.Write(ref _context, context);
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _state, 0);
            _probeFailures = 0;
            Interlocked.Exchange(ref _nextProbe, 0);
            ResetCaches();
        }
    }

    internal static void Reset()
    {
        lock (StateGate)
        {
            Volatile.Write(ref _context, null);
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _state, 0);
            _probeFailures = 0;
            Interlocked.Exchange(ref _nextProbe, 0);
            ResetCaches();
        }
    }

    internal static void ResetCaches()
    {
        lock (MonsterGate)
        {
            _monsterNames = null;
            _monsterNamesUnavailable = false;
            _monsterAttempts = 0;
        }
        Interlocked.Exchange(ref _monsterNextAttempt, 0);
    }

    internal static bool Decided => Volatile.Read(ref _state) != 0;

    /// <summary>True when the client language is Simplified Chinese. An undecided answer is <c>false</c> (English) and
    /// is retried at most once per <see cref="RetryIntervalMs"/>: the detection walks every <c>BaseItemTypes</c> row, so
    /// it must never run per frame while the tables are missing.</summary>
    internal static bool IsZh()
    {
        int state = Volatile.Read(ref _state);
        if (state != 0) return state == 2;

        long now = Environment.TickCount64;
        // Compare-exchange: only one thread may start a scan; concurrent callers keep seeing English until it finishes.
        long claimed = Interlocked.Read(ref _nextProbe);
        while (true)
        {
            if (now < claimed) return false;
            long prior = Interlocked.CompareExchange(ref _nextProbe, now + RetryIntervalMs, claimed);
            if (prior == claimed) break;
            claimed = prior;
        }
        int generation = Volatile.Read(ref _generation);
        try
        {
            var tables = Volatile.Read(ref _context)?.Game.DatTables;
            if (tables is null) return false;
            string lang = (tables.ActiveLanguage ?? string.Empty).Trim();
            if (IsSimplifiedClientTag(lang)) { Publish(generation, 2); return true; }
            if (!IsEnglishTag(lang)) { Publish(generation, 1); return false; }
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return false;
            bool any = false, sawSimplified = false;
            foreach (IDatRow row in baseTypes.Rows)
            {
                string? id = row.GetString("Id");
                if (id is null || !id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("Metadata/Items/Currency/Mods/", StringComparison.OrdinalIgnoreCase)) continue;
                string? name = row.GetString("Name");
                if (name is null) continue;
                any = true;
                foreach (char ch in name)
                    if (IsSimplifiedOnly(ch)) { sawSimplified = true; break; }
                // Simplified-only glyphs are disjoint from the traditional set: one hit settles the question,
                // no need to walk the remaining rows.
                if (sawSimplified) break;
            }
            if (!any) return false;
            // The simplified and traditional glyph sets are disjoint, so a simplified client reports at least one
            // simplified-only glyph and a traditional one reports none. No traditional veto: a single stray glyph in
            // one item name must not push the whole panel back to English.
            Publish(generation, sawSimplified ? 2 : 1);
            return sawSimplified;
        }
        catch
        {
            // A table that throws on every walk must not keep the scan hot (it is retried every RetryIntervalMs
            // until the failure cap latches English for this session).
            RecordProbeFailure(generation);
            return false;
        }
    }

    static void RecordProbeFailure(int generation)
    {
        lock (StateGate)
        {
            if (Volatile.Read(ref _generation) != generation) return;
            if (++_probeFailures >= MaxScanFailures) Volatile.Write(ref _state, 1);
        }
    }

    static void Publish(int generation, int state)
    {
        lock (StateGate)
        {
            if (Volatile.Read(ref _generation) == generation) Volatile.Write(ref _state, state);
        }
    }

    /// <summary>A Simplified Chinese client language: the mod's own <c>zh-Hans</c>, the client's name
    /// <c>Simplified Chinese</c>, or a zh-Hans/zh-CN/zh-SG tag with a real region suffix after the hyphen.</summary>
    static bool IsSimplifiedClientTag(string lang)
    {
        if (DeathRecapProtocol.IsSimplifiedChinese(lang)) return true;
        if (string.Equals(lang, "Simplified Chinese", StringComparison.OrdinalIgnoreCase)
            || string.Equals(lang, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(lang, "zh-SG", StringComparison.OrdinalIgnoreCase)) return true;
        const string prefix = "zh-Hans-";
        return lang.Length > prefix.Length && lang.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && lang[prefix.Length] != '-';
    }

    /// <summary>An English client language: empty, <c>English</c>, <c>en</c> or an <c>en-*</c> tag.</summary>
    static bool IsEnglishTag(string lang) =>
        lang.Length == 0
        || lang.Equals("English", StringComparison.OrdinalIgnoreCase)
        || lang.Equals("en", StringComparison.OrdinalIgnoreCase)
        || lang.StartsWith("en-", StringComparison.OrdinalIgnoreCase);

    /// <summary>The English or Simplified Chinese variant, for cold paths (chrome and layout). Hot paths snapshot
    /// <see cref="IsZh"/> once and pick between the two variants themselves.</summary>
    internal static string T(string en, string zh) => IsZh() ? zh : en;

    /// <summary>The display name of damage type <paramref name="index"/>; an out-of-range index renders as its number.</summary>
    internal static string TypeName(int index) => DeathRecapProtocol.TypeName(index, IsZh());

    static volatile Dictionary<string, string>? _monsterNames;
    static volatile bool _monsterNamesUnavailable;
    static int _monsterAttempts;
    static long _monsterNextAttempt;
    static readonly object MonsterGate = new();

    /// <summary>The client-language display name for a monster variety, mapped by its <c>MonsterVarieties</c> row Id.
    /// Falls back to <paramref name="englishName"/> until the tables are loaded.</summary>
    internal static string MonsterName(string? englishName)
    {
        if (string.IsNullOrWhiteSpace(englishName)) return englishName ?? string.Empty;
        if (!IsZh()) return englishName;
        var map = _monsterNames; // one local: ResetCaches can clear the field between two reads
        if (map is null)
        {
            if (_monsterNamesUnavailable) return englishName;
            if (Environment.TickCount64 < Interlocked.Read(ref _monsterNextAttempt)) return englishName;
            int generation = Volatile.Read(ref _generation);
            lock (MonsterGate)
            {
                if (_monsterNames is { } cached) return Lookup(cached, englishName);
                if (_monsterNamesUnavailable) return englishName;
                if (Volatile.Read(ref _generation) != generation) return englishName;
                int attempt = ++_monsterAttempts;
                try
                {
                    var tables = Volatile.Read(ref _context)?.Game.DatTables;
                    IDatTable? simplified = tables?.GetTable("MonsterVarieties", "Simplified Chinese");
                    IDatTable? zh = simplified ?? tables?.GetTable("MonsterVarieties", "Traditional Chinese");
                    IDatTable? en = tables?.GetTable("MonsterVarieties", "English");
                    if (zh is null || en is null) return Retry(generation, attempt, englishName);
                    var zhById = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (IDatRow row in zh.Rows)
                    {
                        string? id = row.GetString("Id");
                        string? name = row.GetString("Name");
                        if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(name)) zhById[id] = name;
                    }
                    var built = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (IDatRow row in en.Rows)
                    {
                        string? id = row.GetString("Id");
                        string? name = row.GetString("Name");
                        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name)) continue;
                        if (zhById.TryGetValue(id, out string? localized) && !string.IsNullOrWhiteSpace(localized))
                            built.TryAdd(name.Trim(), simplified is not null ? localized.Trim() : DeathRecapT2S.Convert(localized.Trim()));
                    }
                    if (built.Count == 0) return Retry(generation, attempt, englishName);
                    if (Volatile.Read(ref _generation) != generation) return englishName;
                    _monsterNames = built;
                    Volatile.Read(ref _context)?.Logger.Info($"[deathrecap] Chinese monster display names mapped: {built.Count}");
                    return Lookup(built, englishName);
                }
                catch (Exception)
                {
                    return Retry(generation, attempt, englishName);
                }
            }
        }
        return Lookup(map, englishName);
    }

    static string Lookup(Dictionary<string, string> map, string englishName) =>
        map.TryGetValue(englishName.Trim(), out string? translated) ? translated : englishName;

    /// <summary>An empty or missing table may still load later, so retry after a pause; only repeated fruitless scans
    /// latch English names for the session.</summary>
    static string Retry(int generation, int attempt, string englishName)
    {
        // Only the generation that started this scan may push the next-attempt timestamp forward: a Reset/Init
        // that happened meanwhile must not be delayed by a stale scan.
        if (Volatile.Read(ref _generation) != generation) return englishName;
        if (attempt >= MonsterScanAttempts) _monsterNamesUnavailable = true;
        else Interlocked.Exchange(ref _monsterNextAttempt, Environment.TickCount64 + RetryIntervalMs);
        return englishName;
    }

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
}
