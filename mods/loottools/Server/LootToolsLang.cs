// 双语助手：英文默认，language 以 zh 开头时显示中文。
namespace LocalExile.Mods.LootTools;

internal static class LootToolsLang
{
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}
