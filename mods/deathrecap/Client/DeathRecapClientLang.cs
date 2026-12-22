using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DeathRecap.Client;

internal static class DeathRecapClientLang
{
    static IClientContext? _context;
    static volatile bool _decided, _zh;

    internal static void Init(IClientContext context)
    {
        _context = context;
        _decided = false;
        _zh = false;
        ResetCaches();
    }

    internal static void Reset()
    {
        _context = null;
        _decided = false;
        _zh = false;
        ResetCaches();
    }

    static void ResetCaches()
    {
        _baseNames = null;
        _monsterNames = null;
    }

    internal static bool IsSimplifiedLanguage(string? lang) =>
        string.Equals(lang, "zh-Hans", StringComparison.OrdinalIgnoreCase)
        || string.Equals(lang, "zh-CN", StringComparison.OrdinalIgnoreCase)
        || string.Equals(lang, "zh-SG", StringComparison.OrdinalIgnoreCase)
        || (lang?.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase) ?? false);

    internal static bool IsZh()
    {
        if (_decided) return _zh;
        try
        {
            var tables = _context?.Game.DatTables;
            if (tables is null) return false;
            string lang = tables.ActiveLanguage ?? "";
            if (IsSimplifiedLanguage(lang))
            { _decided = true; return _zh = true; }
            if (!(lang.Length == 0 || lang.Equals("English", StringComparison.OrdinalIgnoreCase) || lang.StartsWith("en", StringComparison.OrdinalIgnoreCase)))
            { _decided = true; return _zh = false; }
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return false;
            bool any = false, sawCjk = false;
            foreach (IDatRow row in baseTypes.Rows)
            {
                any = true;
                string? id = row.GetString("Id");
                if (id is null || !id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("Metadata/Items/Currency/Mods/", StringComparison.OrdinalIgnoreCase)) continue;
                string? name = row.GetString("Name");
                if (name is null) continue;
                foreach (char ch in name)
                {
                    if ((ch >= '\u3040' && ch <= '\u30FF') || (ch >= '\uAC00' && ch <= '\uD7AF') || (ch >= '\u1100' && ch <= '\u11FF'))
                    { _decided = true; return _zh = false; }
                }
                foreach (char ch in name) if (ch >= '\u4E00' && ch <= '\u9FFF') { sawCjk = true; break; }
            }
            if (!any) return false;
            _decided = true;
            return _zh = sawCjk;
        }
        catch { return false; }
    }

    internal static string T(string en, string zh) => IsZh() ? zh : en;

    /// Localized display text.</summary>
    internal static string TypeName(int index) => IsZh() && (uint)index < (uint)DeathRecapProtocol.ChineseTypes.Length
        ? DeathRecapProtocol.ChineseTypes[index]
        : DeathRecapProtocol.Types[index];

    static Dictionary<string, string>? _monsterNames;

    /// Localized display text.
    /// Localized display text.</summary>
    internal static string MonsterName(string? englishName)
    {
        if (!IsZh() || string.IsNullOrWhiteSpace(englishName)) return englishName ?? "";
        try
        {
            if (_monsterNames is null)
            {
                var tables = _context?.Game.DatTables;
                IDatTable? zh = tables?.GetTable("MonsterVarieties", "Traditional Chinese");
                IDatTable? en = tables?.GetTable("MonsterVarieties", "English");
                if (zh is null || en is null) return englishName;
                var zhById = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (IDatRow row in zh.Rows)
                {
                    string? id = row.GetString("Id");
                    string? name = row.GetString("Name");
                    if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(name)) zhById[id] = name;
                }
                var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (IDatRow row in en.Rows)
                {
                    string? id = row.GetString("Id");
                    string? name = row.GetString("Name");
                    if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name)) continue;
                    if (zhById.TryGetValue(id, out string? localized) && !string.IsNullOrWhiteSpace(localized))
                        map.TryAdd(name.Trim(), DeathRecapT2S.Convert(localized.Trim()));
                }
                if (map.Count == 0) return englishName;
                _monsterNames = map;
                _context?.Logger.Info($"[deathrecap] Chinese monster display names mapped: {map.Count}");
            }
            return _monsterNames.TryGetValue(englishName.Trim(), out string? translated) ? translated : englishName;
        }
        catch { return englishName; }
    }
}
