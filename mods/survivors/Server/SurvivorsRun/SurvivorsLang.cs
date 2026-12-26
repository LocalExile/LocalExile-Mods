using GameServer.Modding;

namespace GameServer.Modules.Survivors;

internal static class SurvivorsLang
{
    sealed record State(object Owner, bool SimplifiedChinese);
    static State? state;
    static readonly AsyncLocal<bool?> Scoped = new();

    internal static bool Zh => Scoped.Value ?? Volatile.Read(ref state)?.SimplifiedChinese == true;
    internal static string T(string en, string zh) => Zh ? zh : en;
    internal static string T(Func<string> en, Func<string> zh) => Zh ? zh() : en();

    internal static void Own(object token, bool simplifiedChinese) =>
        Volatile.Write(ref state, new State(token, simplifiedChinese));

    internal static void Release(object token)
    {
        while (true)
        {
            var current = Volatile.Read(ref state);
            if (current is null || !ReferenceEquals(current.Owner, token)) return;
            if (ReferenceEquals(Interlocked.CompareExchange(ref state, null, current), current)) return;
        }
    }

    internal static ScopeToken Snapshot()
    {
        bool? prior = Scoped.Value;
        Scoped.Value = Zh;
        return new ScopeToken(prior);
    }

    internal readonly struct ScopeToken(bool? prior) : IDisposable
    {
        public void Dispose() => Scoped.Value = prior;
    }

    internal static void Load(IModuleContext module, object owner)
    {
        bool zh = false;
        try
        {
            string? language = module.Settings<SurvivorsChoices>().Language;
            // settings.json offers exactly "en" and "zh-Hans"; ModSettings rejects every other value before Load runs.
            zh = string.Equals(language, "zh-Hans", StringComparison.Ordinal);
        }
        catch (Exception e)
        {
            module.Log($"language setting could not be read: {e.Message}");
        }
        Own(owner, zh);
    }
}

sealed record SurvivorsChoices(string Language = "en");
