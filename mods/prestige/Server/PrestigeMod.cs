using System.Globalization;
using System.Runtime.CompilerServices;
using GameServer.Modding;

public sealed class PrestigeMod : IMod, IDisposable
{
    // A connection, not just a character id, owns its confirmation. Leaving the area cancels it.
    sealed class Selection
    {
        public int Rank;
        public PrestigeReward Reward;
        public bool Confirmed;
    }

    readonly ConditionalWeakTable<Player, Selection> selections = new();
    PrestigeSettings settings = new();
    sealed record LanguageState(object Owner, bool SimplifiedChinese);
    static LanguageState? _languageState;

    /// <summary>The server chat reply language of the loaded instance.</summary>
    internal static bool Zh => Volatile.Read(ref _languageState)?.SimplifiedChinese == true;

    /// <summary>Sets the reply language and records the owning instance so an overlapping reload cannot clear it.</summary>
    internal static void OwnLanguage(object token, bool simplifiedChinese) =>
        Volatile.Write(ref _languageState, new LanguageState(token, simplifiedChinese));

    /// <summary>Clears the reply language only while <paramref name="token"/> is still the owner.</summary>
    internal static void ReleaseLanguage(object token)
    {
        while (true)
        {
            var current = Volatile.Read(ref _languageState);
            if (current is null || !ReferenceEquals(current.Owner, token)) return;
            if (ReferenceEquals(Interlocked.CompareExchange(ref _languageState, null, current), current)) return;
        }
    }
    Action<string> log = _ => { };

    public void Load(IModContext mod)
    {
        settings = mod.Settings<PrestigeSettings>();
        PrestigeRules.ValidateSettings(settings);
        OwnLanguage(this, IsSimplifiedChinese(settings.Language));
        log = mod.Log;
        var owner = mod.Manifest.Id;
        PrestigePanel.Register(owner, settings.RankShimmer);
        PrestigeChronicler.Register(owner, Interact);
        GameEvents.Command(owner, "prestige", "/prestige [history [page] | choose life/mana/speed/gold | confirm | cancel]", Command);
        GameEvents.CharacterAtRest.Add(owner, AtRest);
        PrestigeBonuses.Register(owner);
    }

    public void Dispose() => ReleaseLanguage(this);

    Task Command(Player player, string[] args)
    {
        bool zh = Zh;
        var action = args.FirstOrDefault()?.ToLowerInvariant();
        if (action == "history") return History(player, args, zh);
        if (args.Length == 0 || action is "status" or "preview") return Preview(player, zh);
        if (action == "choose" && args.Length == 2 && ParseReward(args[1]) is { } reward)
            return Choose(player, reward, zh);
        if (action == "confirm" && args.Length == 1)
            return settings.AllowChatConfirmation ? Confirm(player, npc: false, zh)
                : Reply(player, zh ? "请到卡鲁海岸与娜瓦莉对话，确认你选择的奖励。" : "Speak to Navali in Karui Shores to confirm your chosen reward.");
        if (action == "cancel")
        {
            if (selections.TryGetValue(player, out var selected) && selected.Confirmed)
                return Reply(player, zh ? "你已确认的转生正在保存。" : "Your confirmed retirement is being saved.");
            selections.Remove(player);
            return Reply(player, zh ? "已取消转生选择。" : "Prestige choice cancelled.");
        }
        return Reply(player, zh ? "用法：/prestige、/prestige history、/prestige choose life|mana|speed|gold、/prestige confirm 或 /prestige cancel。" : "Use /prestige, /prestige history, /prestige choose life|mana|speed|gold, /prestige confirm, or /prestige cancel.");
    }

    Task Interact(Player player)
    {
        bool zh = Zh;
        return selections.TryGetValue(player, out _) ? Confirm(player, npc: true, zh) : Preview(player, zh);
    }

    async Task Preview(Player player, bool zh)
    {
        string? name = player.Character.Name;
        if (name is null) return;
        var history = PrestigeRetirement.History(name);
        int rank = history.Rank + 1;
        var save = CharacterSaves.Load(name);
        bool kitava = save is not null && PrestigeRetirement.HasEarnedKitava(save);
        int level = player.Pools.Level;
        int required = PrestigeRules.RequiredLevel(settings, rank);
        string header = zh
            ? $"编年史家娜瓦莉 —— 当前转生等级 {history.Rank}。下一阶：转生等级 {rank}，需要角色等级 {required}。你当前 {level} 级。"
              + (settings.RequireKitava ? $"本周目第十章奇塔弗：{(kitava ? "已完成" : "未完成")}。" : "")
            : $"Navali, the Chronicler — prestige rank {history.Rank}. Next: rank {rank} at level {required}. You are level {level}."
              + (settings.RequireKitava ? $" Act 10 Kitava this life: {(kitava ? "complete" : "required")}." : "");
        await Reply(player, header);
        var offers = Enum.GetValues<PrestigeReward>().Where(reward => PrestigeRules.RewardError(settings, history, reward) is null)
            .Select(reward => (Reward: reward, Text: Describe(reward, PrestigeRules.RewardValue(settings, rank, reward), zh))).ToArray();
        await Reply(player, zh ? "请选择一项：" + string.Join("、", offers.Select(offer => offer.Text)) + "。" : "Choose one: " + string.Join(", ", offers.Select(offer => offer.Text)) + ".");
        await Reply(player, zh ? "你将在绝望岩滩以 1 级重新开始，剧情任务、奖励、惩罚、天赋与升华全部重置；保留角色身份、外观、仓库、金币、异界图鉴、转生记录与已发现的传送点。" : "Restart at level 1 on the Twilight Strand with new campaign quests, rewards, penalties, passives and ascendancy. Keep your identity, cosmetics, stash, gold, Atlas, prestige history and discovered waypoints.");
        if (PrestigeRetirement.InventoryRefusal(player, zh) is { } why) await Reply(player, why);
        await Reply(player, zh ? "在城镇中使用 /prestige choose life|mana|speed|gold 选择奖励；/prestige history 查看前世记录。" : "Use /prestige choose life|mana|speed|gold in town. View past lives with /prestige history.");
    }

    async Task Choose(Player player, PrestigeReward reward, bool zh)
    {
        if (!Game.InTown(player)) { await Reply(player, zh ? "请在城镇中选择转生奖励。" : "Choose your prestige reward in town."); return; }
        if (player.Character.Name is not { } name) return;
        int rank = PrestigeRetirement.History(name).Rank;
        if (PrestigeRetirement.Check(player, settings, rank, reward, zh) is { } why) { await Reply(player, why); return; }
        var selection = selections.GetOrCreateValue(player);
        if (selection.Confirmed) return;
        selection.Rank = rank;
        selection.Reward = reward;
        string description = Describe(reward, PrestigeRules.RewardValue(settings, rank + 1, reward), zh);
        await Reply(player, zh
            ? $"转生等级 {rank + 1}：{description}。确认后将结束本次游戏，并重置你的等级、经验、剧情进度与构筑；重新选择同一角色即可再次开始。仓库、传送点与生命之书会保留。"
            : $"Rank {rank + 1}: {description}. Confirming ends this session and resets your level, XP, campaign and build. Select the same character to begin again. Your stash, waypoints and Book of Lives carry forward.");
        await Reply(player, settings.AllowChatConfirmation
            ? zh ? "到卡鲁海岸与娜瓦莉对话，或输入 /prestige confirm 完成转生。/prestige cancel 可保留本周目。" : "Speak to Navali in Karui Shores or type /prestige confirm to retire. /prestige cancel keeps this life."
            : zh ? "请到卡鲁海岸与娜瓦莉对话完成转生。/prestige cancel 可保留本周目。" : "Speak to Navali in Karui Shores to retire. /prestige cancel keeps this life.");
    }

    async Task Confirm(Player player, bool npc, bool zh)
    {
        if (!Game.InTown(player) || (npc && !PrestigeChronicler.IsNearby(player)))
        { await Reply(player, zh ? "请回到城镇，站到娜瓦莉身旁向她确认。" : "Return to town and stand beside Navali to confirm with her."); return; }
        if (!selections.TryGetValue(player, out var selection))
        { await Reply(player, zh ? "确认前请先用 /prestige choose 选择奖励。" : "Choose a reward with /prestige choose before confirming."); return; }
        if (selection.Confirmed) return;
        string? why = PrestigeRetirement.Check(player, settings, selection.Rank, selection.Reward, zh);
        if (why is not null) { selections.Remove(player); await Reply(player, why); return; }
        selection.Confirmed = true;
        // EndAsync waits for this command's connection loop. The final save invokes AtRest.
        _ = End(player, zh);
    }

    async Task End(Player player, bool zh)
    {
        try { await Program.EndAsync(player, "prestige retirement", zh ? "娜瓦莉正在记录本周目。请重新选择你的角色。" : "Navali is recording this life. Select your character again."); }
        catch (Exception error) { selections.Remove(player); log($"Could not finish retiring {player.Character.Name}: {error.Message}"); }
    }

    Task AtRest(Player player)
    {
        if (!selections.TryGetValue(player, out var selection) || !selection.Confirmed) return Task.CompletedTask;
        selections.Remove(player);
        bool zh = Zh;
        string? why = PrestigeRetirement.Apply(player, settings, selection.Rank, selection.Reward, zh: false);
        log(why is null ? $"{player.Character.Name} earned prestige rank {selection.Rank + 1} ({selection.Reward})."
            : $"{player.Character.Name} kept the previous life at rank {selection.Rank + 1} ({selection.Reward}): {why}");
        return Task.CompletedTask;
    }

    async Task History(Player player, string[] args, bool zh)
    {
        if (player.Character.Name is not { } name) return;
        int page = 1;
        if (args.Length > 2 || (args.Length == 2 && !int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out page)))
        { await Reply(player, zh ? "用法：/prestige history [页码]。" : "Use /prestige history [page]."); return; }
        var history = PrestigeRetirement.History(name);
        if (history.Rank == 0) { await Reply(player, zh ? "生命之书：你的第一个周目仍在进行中。" : "Book of Lives: your first life is still in progress."); return; }
        int pages = 1 + (history.Rank - 1) / 5;
        if (page < 1 || page > pages) { await Reply(player, zh ? $"请选择页码，范围 1 到 {pages}。" : $"Choose a page from 1 to {pages}."); return; }
        await Reply(player, zh ? $"生命之书—— {name}，转生等级 {history.Rank}。第 {page}/{pages} 页。" : $"Book of Lives — {name}, rank {history.Rank}. Page {page}/{pages}.");
        foreach (var life in history.Lives.Reverse().Skip((page - 1) * 5).Take(5))
        {
            string description = Describe(life.Reward, life.Value, zh);
            string line = zh
                ? $"转生等级 {life.Rank}：角色等级 {life.ActualLevel} {life.Ascendancy}（要求 {life.RequiredLevel}），{description}。"
                  + (life.HeirloomMilestone ? "已记录传家宝里程碑。" : "")
                  + (life.LevelHundredMilestone ? "已记录首次 100 级转生。" : "")
                : $"Rank {life.Rank}: level {life.ActualLevel} {life.Ascendancy} (required {life.RequiredLevel}), {description}."
                  + (life.HeirloomMilestone ? " Heirloom milestone recorded." : "")
                  + (life.LevelHundredMilestone ? " First level-100 prestige recorded." : "");
            await Reply(player, line);
        }
    }

    static Task Reply(Player player, string line) => player.Commands!.Reply(line);
    static PrestigeReward? ParseReward(string word) => word.ToLowerInvariant() switch
    {
        "life" => PrestigeReward.Life, "mana" => PrestigeReward.Mana,
        "speed" => PrestigeReward.MovementSpeed, "gold" => PrestigeReward.Gold, _ => null
    };

    // settings.json is a strict choice of ["en", "zh-Hans"]; ModSettings.Allowed() rejects other tags before Load().
    static bool IsSimplifiedChinese(string? language) =>
        string.Equals(language, "zh-Hans", StringComparison.Ordinal);
    static string Describe(PrestigeReward reward, int value, bool zh) => reward switch
    {
        PrestigeReward.Life => zh ? $"+{value} 最大生命" : $"+{value} maximum life",
        PrestigeReward.Mana => zh ? $"+{value} 最大魔力" : $"+{value} maximum mana",
        PrestigeReward.MovementSpeed => zh ? $"+{value}% 移动速度" : $"+{value}% movement speed",
        _ => zh ? $"{value.ToString("N0", CultureInfo.InvariantCulture)} 联盟金币" : $"{value.ToString("N0", CultureInfo.InvariantCulture)} league gold",
    };
}
