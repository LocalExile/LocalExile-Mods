// Deposit All: /deposit at the personal stash sends every main-inventory item that a special stash tab holds (currency,
// fragments, divination cards, essences, gems, flasks ...) to the first shown such tab, as one Ctrl + click each, so a
// full tab stops only what doesn't fit. Gear, items no chosen special tab holds and the keep list stay.
public sealed class DepositMod : IMod
{
    public sealed record Choices(List<string> Keep, List<string> Tabs)
    {
        public string? Language { get; init; } = "en";
    }
    const int Reach = 30;    // cells from the stash
    const string Usage = "/deposit [keep|keep add <item>|keep remove <item>] (at your stash: currency, cards, essences ... go to their special tabs)";
    const string UsageZh = "/deposit [keep|keep add <物品>|keep remove <物品>] (站在仓库旁：通货、命运卡、精华等会自动存入对应的特殊仓库页)";

    // Settings' tab kinds → StashRules tab types.
    static readonly Dictionary<string, byte[]> Kinds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["currency"] = [StashRules.Currency], ["fragments"] = [StashRules.Fragment], ["cards"] = [StashRules.Divination],
        ["essences"] = [StashRules.Essence], ["gems"] = [StashRules.Gem], ["flasks"] = [StashRules.Flask],
        ["league"] = [StashRules.Delve, StashRules.Blight, StashRules.Delirium, StashRules.Ultimatum],
    };
    IModContext mod = null!;
    readonly SemaphoreSlim keepGate = new(1, 1);

    public void Load(IModContext context)
    {
        mod = context;
        var loaded = mod.Settings<Choices>();
        // The usage line is registered once at load; chat replies read the current language on every call.
        bool zh = IsSimplifiedChinese(loaded.Language);
        GameEvents.Command(mod.Manifest.Id, "deposit", zh ? UsageZh : Usage, Run);
    }

    // settings.json offers exactly "en" and "zh-Hans". Current() normalizes any other value to "en",
    // so ModSettings.Saved omits it as the default rather than writing the rejected tag back.
    static bool IsSimplifiedChinese(string? language) => string.Equals(language, "zh-Hans", StringComparison.Ordinal);

    Choices Current()
    {
        var c = mod.Settings<Choices>();
        // SaveSettings writes this record back: normalize Language to the exact value the choice schema accepts.
        return c with { Keep = c.Keep ?? [], Tabs = c.Tabs ?? [], Language = IsSimplifiedChinese(c.Language) ? "zh-Hans" : "en" };
    }

    async Task Run(Player player, string[] args)
    {
        if (args.Length > 0 && args[0].Equals("keep", StringComparison.OrdinalIgnoreCase))
        {
            string? reply = null;
            await keepGate.WaitAsync();
            try
            {
                if (!mod.Lifetime.IsActive) return;
                // Named apart from Run's own c/isZh below: C# forbids an inner block to reuse an
                // enclosing method-scope local name (CS0136), and the runtime compile failed on it.
                var keepSettings = Current(); // Current() has already normalized Language to "en" or "zh-Hans"
                bool keepZh = keepSettings.Language == "zh-Hans";
                if (args.Length > 2 && args[1].ToLowerInvariant() is "add" or "remove")
                {
                    string item = string.Join(" ", args.Skip(2)).Trim().Trim('"');
                    var kept = keepSettings.Keep.Where(s => !s.Equals(item, StringComparison.OrdinalIgnoreCase)).ToList();
                    if (args[1].Equals("add", StringComparison.OrdinalIgnoreCase) && item.Length > 0) kept.Add(item);
                    keepSettings = keepSettings with { Keep = kept };
                    if (!mod.Lifetime.IsActive) return;
                    try { mod.SaveSettings(keepSettings); }
                    catch (Exception e) when (e is ArgumentException or FormatException or System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
                    {
                        mod.Log($"/deposit keep was not saved: {e.Message}");
                        reply = keepZh ? "/deposit：保留清单保存失败，未更改设置。" : "/deposit: keep list not saved; settings were left unchanged.";
                    }
                    if (reply is null && !mod.Lifetime.IsActive) return;
                }
                if (reply is null)
                {
                    reply = keepZh
                        ? (keepSettings.Keep.Count == 0 ? "/deposit：保留清单为空。" : "/deposit：保留 " + string.Join("、", keepSettings.Keep) + "。")
                        : (keepSettings.Keep.Count == 0 ? "/deposit keeps nothing." : "/deposit keeps: " + string.Join(", ", keepSettings.Keep) + ".");
                }
            }
            finally { keepGate.Release(); }
            await player.Commands!.Reply(reply!);
            return;
        }
        var c = Current(); // Current() has already normalized Language to "en" or "zh-Hans"
        bool isZh = c.Language == "zh-Hans";
        if (args.Length > 0) { await player.Commands!.Reply(isZh ? "用法：" + UsageZh + "。" : "Use " + Usage + "."); return; }
        if (!mod.Lifetime.IsActive || player.Closed || player.LeavingArea || player.PlayerLife == 0) return;
        if (!Program.ModulesFor(player).Contains("Game")) { await player.Commands!.Reply(isZh ? "/deposit 需要 Game 模块。" : "/deposit needs the Game module."); return; }
        var (x, y) = player.Walk.Position(Game.AreaTime(player));
        if (player.StashObject == 0 || player.GuildStashOpen
            || Math.Abs(x - player.StashAt.X) > Reach || Math.Abs(y - player.StashAt.Y) > Reach)
        {
            await player.Commands!.Reply(isZh ? "请站在仓库旁使用 /deposit。" : "Stand at your stash to use /deposit.");
            return;
        }
        var catalog = Game.ItemsFor(player);
        var rules = catalog.Stash;
        if (!rules.Loaded) { await player.Commands!.Reply(isZh ? "/deposit：仓库规则尚未加载。" : "/deposit: the stash rules are not loaded."); return; }
        var types = c.Tabs.SelectMany(k => Kinds.GetValueOrDefault(k) ?? []).ToHashSet();
        var keepSet = c.Keep.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var stash = Game.PersonalStashOf(player);
        var items = Game.ItemsOf(player);
        // Only the chosen special tabs (a grid tab holds anything); hidden and collection tabs are not shown.
        var tabs = stash.Records(null).Where(t => types.Contains(t.Type) && stash.IsShownTab(t.Index)).ToList();
        var plan = items.Items(PlayerInventories.MainInventory)
            .Where(i => catalog.ByHash(i.Item.TypeHash) is not { } type || !keepSet.Contains(type.Name) && !keepSet.Contains(type.Id))
            .Select(i => (i.Id, Tab: tabs.FirstOrDefault(t => rules.Holds(t.Type, i.Item.TypeHash))))
            .Where(p => p.Tab is not null).ToList();
        int moved = 0, stayed = 0;
        foreach (var (id, tab) in plan)
        {
            var done = ItemMoves.InventoryToStash(stash, items, tab!.Index, id, Game.ShapeOf, out string refused);
            Console.WriteLine($"[gateway] {player.Connection.Remote} <= /deposit: move item {id} to stash tab {tab.Index} ({tab.Name})"
                + (done is null ? $": refused ({refused})" : ""));
            if (done is null) { stayed++; continue; }
            await Game.SendTransfer(player, items, stash, done, tabFirst: false);
            if (done.LeftInInventory is null) moved++; else stayed++;
        }
        Console.WriteLine($"[gateway] {player.Connection.Remote} /deposit: {moved} deposited, {stayed} didn't fit");
        await player.Commands!.Reply(isZh
            ? (moved + stayed == 0 ? "没有可存入的物品。"
                : $"已存入 {moved} 组" + (stayed > 0 ? $"，{stayed} 组放不下。" : "。"))
            : (moved + stayed == 0 ? "Nothing to deposit."
                : $"Deposited {moved} stack(s)" + (stayed > 0 ? $", {stayed} didn't fit." : ".")));
    }

}
