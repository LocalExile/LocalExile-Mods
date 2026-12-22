// 双语助手：英文默认，language 以 zh 开头时显示中文。
namespace LocalExile.Mods.DeathRecap;

internal static class DeathRecapLang
{
    internal static bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;

    /// <summary>按伤害类型下标取当前语言显示名；未知下标回退英文原值，不改协议键。</summary>
    internal static string TypeName(int index) =>
        Zh && (uint)index < (uint)DeathRecapProtocol.ChineseTypes.Length
            ? DeathRecapProtocol.ChineseTypes[index]
            : DeathRecapProtocol.Types[index];
}
