internal static class GmLang
{
    sealed record State(object Owner, bool SimplifiedChinese);
    static State? state;
    static readonly AsyncLocal<bool?> Scoped = new();

    internal static bool Zh => Scoped.Value ?? Volatile.Read(ref state)?.SimplifiedChinese == true;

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

    internal static async Task RunScoped(Func<Task> run)
    {
        bool? prior = Scoped.Value;
        Scoped.Value = Volatile.Read(ref state)?.SimplifiedChinese == true;
        try { await run(); }
        finally { Scoped.Value = prior; }
    }

    internal static string T(string en, string zh) => Zh ? zh : en;
    internal static string T(Func<string> en, Func<string> zh) => Zh ? zh() : en();
}

/// <summary>Wraps command registrations so every command runs with one reply-language snapshot.</summary>
internal sealed class ScopedCommands(ChatCommands inner)
{
    internal ScopedCommands Add(string name, string usage, Func<string[], Task> run, params string[] arguments)
    {
        inner.Add(name, usage, args => GmLang.RunScoped(() => run(args)), arguments);
        return this;
    }

    internal ChatCommands Build() => inner;
}
