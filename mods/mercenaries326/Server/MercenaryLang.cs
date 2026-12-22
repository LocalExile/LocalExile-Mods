// 双语助手：英文默认，language 以 zh 开头时显示中文。
namespace LocalExile.Mods.Mercenaries326;

internal static class MercenaryLang
{
    internal static bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
}

// 供共享根文件 Mercenaries326Messages.cs（同时编译进服务端与客户端程序集）使用：
// 服务端侧转发到 MercenaryLang.T（服务端 language 设置）；客户端侧由 Client/Mercenaries326ClientLang.cs 提供同名实现。
internal static class Mercenaries326ClientLang
{
    internal static string T(string en, string zh) => MercenaryLang.T(en, zh);
}
