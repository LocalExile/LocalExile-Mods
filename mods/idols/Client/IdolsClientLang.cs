using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace GameServer.Modules.Idols.Client;

internal static class IdolsClientLang
{
    static IClientContext? _context; // accessed only through Volatile.Read/Write
    static int _state; // 0 = unknown, 1 = English/non-Chinese, 2 = Simplified Chinese
    static int _generation;
    static long _nextProbe; // TickCount64 gate: the fallback row scan runs at most once per 2 s
    const long RetryMs = 2000;
    static readonly object StateGate = new();

    internal static void Init(IClientContext context)
    {
        lock (StateGate)
        {
            Volatile.Write(ref _context, context);
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _state, 0);
            Interlocked.Exchange(ref _nextProbe, 0);
        }
    }

    internal static void Reset()
    {
        lock (StateGate)
        {
            Volatile.Write(ref _context, null);
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _state, 0);
            Interlocked.Exchange(ref _nextProbe, 0);
        }
    }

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
        try
        {
            int generation = Volatile.Read(ref _generation);
            var tables = Volatile.Read(ref _context)?.Game.DatTables;
            if (tables is null) return false;
            string lang = tables.ActiveLanguage ?? "";
            string trimmed = lang.Trim();
            if (trimmed.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("zh-CN", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("zh-SG", StringComparison.OrdinalIgnoreCase)
                || (trimmed.Length > "zh-Hans-".Length && trimmed.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase) && trimmed["zh-Hans-".Length] != '-')
                || trimmed.Equals("Simplified Chinese", StringComparison.OrdinalIgnoreCase))
            { Publish(generation, 2); return true; }
            bool english = trimmed.Length == 0 || trimmed.Equals("English", StringComparison.OrdinalIgnoreCase)
                || trimmed.Equals("en", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("en-", StringComparison.OrdinalIgnoreCase);
            if (!english)
            {
                // Another language (e.g. zh-Hant, ja, ko) is a firm non-Chinese answer; no need to scan rows.
                Publish(generation, 1); return false;
            }
            var baseTypes = tables.GetTable("BaseItemTypes");
            if (baseTypes is null) return false;
            bool any = false, sawSimplified = false;
            foreach (IDatRow row in baseTypes.Rows)
            {
                string? id = row.GetString("Id");
                if (id is null || !id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("Metadata/Items/Currency/Mods/", StringComparison.OrdinalIgnoreCase)) continue;
                string? name = row.GetString("Name");
                if (string.IsNullOrEmpty(name)) continue;
                foreach (char ch in name)
                {
                    if (IsSimplifiedOnly(ch)) { sawSimplified = true; break; }
                }
                any = true;
                if (sawSimplified) break;
            }
            if (!any) return false;
            // A Simplified-only glyph settles the question; no Traditional-only veto, matching deathrecap.
            bool result = sawSimplified;
            Publish(generation, result ? 2 : 1);
            return result;
        }
        catch { return false; }
    }

    static void Publish(int generation, int state)
    {
        lock (StateGate)
        {
            if (Volatile.Read(ref _generation) == generation) Volatile.Write(ref _state, state);
        }
    }

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    internal static string T(string en, string zh) => IsZh() ? zh : en;
}
