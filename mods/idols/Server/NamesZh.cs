// Official Simplified Chinese item names, taken from the client's own Simplified Chinese
// BaseItemTypes table (3.29.3d layout) paired row by row with Data/client.db, read with the
// .datc64 layout the server's own DatFile uses. Only the base types the Idols can show.
// Keys are the Metadata path and the English name.

namespace GameServer.Modules.Idols;

/// <summary>Official Chinese item names, for replies that print one.</summary>
internal static class NamesZh
{
    const string Raw = @"
Burial Idol	埋葬雕像
Conqueror Idol	征服者雕像
Kamasan Idol	卡马萨雕像
Metadata/Items/Relics/AtlasRelic1x1	小型雕像
Metadata/Items/Relics/AtlasRelic1x2	卡马萨雕像
Metadata/Items/Relics/AtlasRelic1x3	图腾雕像
Metadata/Items/Relics/AtlasRelic2x1	权贵雕像
Metadata/Items/Relics/AtlasRelic2x2	征服者雕像
Metadata/Items/Relics/AtlasRelic3x1	埋葬雕像
Minor Idol	小型雕像
Noble Idol	权贵雕像
Totemic Idol	图腾雕像
";

    static Dictionary<string, string>? map;

    /// <summary>The name to print: the official Chinese one in Chinese mode, the original otherwise</summary>
    internal static string Name(string name)
    {
        if (!IdolsLang.Zh) return name;
        if (map is null)
        {
            var m = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in Raw.Split('\n'))
            {
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                m[line[..tab]] = line[(tab + 1)..];
            }
            map = m;
        }
        return map.TryGetValue(name, out string? zh) ? zh : name;
    }
}
