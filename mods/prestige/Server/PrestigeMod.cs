using System.Globalization;
using System.Runtime.CompilerServices;
using GameServer.Modding;

public sealed class PrestigeMod : IMod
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
    internal static volatile bool Zh;
    internal static string T(string en, string zh) => Zh ? zh : en;
    Action<string> log = _ => { };

    public void Load(IModContext mod)
    {
        settings = mod.Settings<PrestigeSettings>();
        Zh = IsSimplifiedChinese(settings.Language);
        PrestigeRules.ValidateSettings(settings);
        log = mod.Log;
        var owner = mod.Manifest.Id;
        PrestigePanel.Register(owner, settings.RankShimmer);
        PrestigeChronicler.Register(owner, Interact);
        GameEvents.Command(owner, "prestige", "/prestige [history [page] | choose life/mana/speed/gold | confirm | cancel]", Command);
        GameEvents.CharacterAtRest.Add(owner, AtRest);
        PrestigeBonuses.Register(owner);
    }

    Task Command(Player player, string[] args)
    {
        var action = args.FirstOrDefault()?.ToLowerInvariant();
        if (action == "history") return History(player, args);
        if (args.Length == 0 || action is "status" or "preview") return Preview(player);
        if (action == "choose" && args.Length == 2 && ParseReward(args[1]) is { } reward)
            return Choose(player, reward);
        if (action == "confirm" && args.Length == 1)
            return settings.AllowChatConfirmation ? Confirm(player, npc: false)
                : Reply(player, T("Speak to Navali in Karui Shores to confirm your chosen reward.", "请到卡鲁海岸与娜瓦莉对话，确认你选择的奖励。"));
        if (action == "cancel")
        {
            if (selections.TryGetValue(player, out var selected) && selected.Confirmed)
                return Reply(player, T("Your confirmed retirement is being saved.", "你已确认的转生正在保存。"));
            selections.Remove(player);
            return Reply(player, T("Prestige choice cancelled.", "已取消转生选择。"));
        }
        return Reply(player, T("Use /prestige, /prestige history, /prestige choose life|mana|speed|gold, /prestige confirm, or /prestige cancel.", "用法：/prestige、/prestige history、/prestige choose life|mana|speed|gold、/prestige confirm 或 /prestige cancel。"));
    }

    Task Interact(Player player) => selections.TryGetValue(player, out _)
        ? Confirm(player, npc: true) : Preview(player);

    async Task Preview(Player player)
    {
        string? name = player.Character.Name;
        if (name is null) return;
        var history = PrestigeRetirement.History(name);
        int rank = history.Rank + 1;
        var save = CharacterSaves.Load(name);
        bool kitava = save is not null && PrestigeRetirement.HasEarnedKitava(save);
        int level = player.Pools.Level;
        await Reply(player, T($"Navali, the Chronicler — prestige rank {history.Rank}. Next: rank {rank} at level {PrestigeRules.RequiredLevel(settings, rank)}. You are level {level}.", $"编年史家娜瓦莉 —— 当前转生等阶 {history.Rank}。下一阶：等阶 {rank}，需要等级 {PrestigeRules.RequiredLevel(settings, rank)}。你当前 {level} 级。")
            + (settings.RequireKitava ? T($" Act 10 Kitava this life: {(kitava ? "complete" : "required")}.", $" 本周目第十章奇塔弗：{(kitava ? "已完成" : "未完成")}。") : ""));
        var offers = Enum.GetValues<PrestigeReward>().Where(reward => PrestigeRules.RewardError(settings, history, reward) is null);
        await Reply(player, T("Choose one: " + string.Join(", ", offers.Select(reward => Describe(reward, PrestigeRules.RewardValue(settings, rank, reward)))) + ".", "请选择一项：" + string.Join("、", offers.Select(reward => Describe(reward, PrestigeRules.RewardValue(settings, rank, reward)))) + "。"));
        await Reply(player, T("Restart at level 1 on the Twilight Strand with new campaign quests, rewards, penalties, passives and ascendancy. Keep your identity, cosmetics, stash, gold, Atlas, prestige history and discovered waypoints.", "你将在暮光海滩以 1 级重新开始，剧情任务、奖励、惩罚、天赋与升华全部重置；保留角色身份、外观、仓库、金币、异界图鉴、转生记录与已发现的传送点。"));
        if (PrestigeRetirement.InventoryRefusal(player) is { } why) await Reply(player, why);
        await Reply(player, T("Use /prestige choose life|mana|speed|gold in town. View past lives with /prestige history.", "在城镇中使用 /prestige choose life|mana|speed|gold 选择奖励；/prestige history 查看前世记录。"));
    }

    async Task Choose(Player player, PrestigeReward reward)
    {
        if (!Game.InTown(player)) { await Reply(player, T("Choose your prestige reward in town.", "请在城镇中选择转生奖励。")); return; }
        if (player.Character.Name is not { } name) return;
        int rank = PrestigeRetirement.History(name).Rank;
        if (PrestigeRetirement.Check(player, settings, rank, reward) is { } why) { await Reply(player, why); return; }
        var selection = selections.GetOrCreateValue(player);
        if (selection.Confirmed) return;
        selection.Rank = rank;
        selection.Reward = reward;
        await Reply(player, T($"Rank {rank + 1}: {Describe(reward, PrestigeRules.RewardValue(settings, rank + 1, reward))}. Confirming ends this session and resets your level, XP, campaign and build. Select the same character to begin again. Your stash, waypoints and Book of Lives carry forward.", $"等阶 {rank + 1}：{Describe(reward, PrestigeRules.RewardValue(settings, rank + 1, reward))}。确认后将结束本次游戏，并重置你的等级、经验、剧情进度与构筑；重新选择同一角色即可再次开始。仓库、传送点与《生命之书》会保留。"));
        await Reply(player, settings.AllowChatConfirmation
            ? T("Speak to Navali in Karui Shores or type /prestige confirm to retire. /prestige cancel keeps this life.", "到卡鲁海岸与娜瓦莉对话，或输入 /prestige confirm 完成转生。/prestige cancel 可保留本周目。")
            : T("Speak to Navali in Karui Shores to retire. /prestige cancel keeps this life.", "请到卡鲁海岸与娜瓦莉对话完成转生。/prestige cancel 可保留本周目。"));
    }

    async Task Confirm(Player player, bool npc)
    {
        if (!Game.InTown(player) || (npc && !PrestigeChronicler.IsNearby(player)))
        { await Reply(player, T("Return to town and stand beside Navali to confirm with her.", "请回到城镇，站到娜瓦莉身旁向她确认。")); return; }
        if (!selections.TryGetValue(player, out var selection))
        { await Reply(player, T("Choose a reward with /prestige choose before confirming.", "确认前请先用 /prestige choose 选择奖励。")); return; }
        if (selection.Confirmed) return;
        string? why = PrestigeRetirement.Check(player, settings, selection.Rank, selection.Reward);
        if (why is not null) { selections.Remove(player); await Reply(player, why); return; }
        selection.Confirmed = true;
        // EndAsync waits for this command's connection loop. The final save invokes AtRest.
        _ = End(player);
    }

    async Task End(Player player)
    {
        try { await Program.EndAsync(player, "prestige retirement", T("Navali is recording this life. Select your character again.", "娜瓦莉正在记录本周目。请重新选择你的角色。")); }
        catch (Exception error) { selections.Remove(player); log($"Could not finish retiring {player.Character.Name}: {error.Message}"); }
    }

    Task AtRest(Player player)
    {
        if (!selections.TryGetValue(player, out var selection) || !selection.Confirmed) return Task.CompletedTask;
        selections.Remove(player);
        string? why = PrestigeRetirement.Apply(player, settings, selection.Rank, selection.Reward);
        log(why is null ? $"{player.Character.Name} earned prestige rank {selection.Rank + 1} ({selection.Reward})."
            : $"{player.Character.Name} kept the previous life: {why}");
        return Task.CompletedTask;
    }

    async Task History(Player player, string[] args)
    {
        if (player.Character.Name is not { } name) return;
        int page = 1;
        if (args.Length > 2 || (args.Length == 2 && !int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out page)))
        { await Reply(player, T("Use /prestige history [page].", "用法：/prestige history [页码]。")); return; }
        var history = PrestigeRetirement.History(name);
        if (history.Rank == 0) { await Reply(player, T("Book of Lives: your first life is still in progress.", "生命之书：你的第一个周目仍在进行中。")); return; }
        int pages = 1 + (history.Rank - 1) / 5;
        if (page < 1 || page > pages) { await Reply(player, T($"Choose a page from 1 to {pages}.", $"请选择页码，范围 1 到 {pages}。")); return; }
        await Reply(player, T($"Book of Lives — {name}, rank {history.Rank}. Page {page}/{pages}.", $"生命之书 —— {name}，等阶 {history.Rank}。第 {page}/{pages} 页。"));
        foreach (var life in history.Lives.Reverse().Skip((page - 1) * 5).Take(5))
            await Reply(player, T($"Rank {life.Rank}: level {life.ActualLevel} {life.Ascendancy} (required {life.RequiredLevel}), {Describe(life.Reward, life.Value)}.", $"等阶 {life.Rank}：等级 {life.ActualLevel} {life.Ascendancy}（要求 {life.RequiredLevel}），{Describe(life.Reward, life.Value)}。")
                + (life.HeirloomMilestone ? T(" Heirloom milestone recorded.", " 已记录传家宝里程碑。") : "")
                + (life.LevelHundredMilestone ? T(" First level-100 prestige recorded.", " 已记录首次 100 级转生。") : ""));
    }

    static Task Reply(Player player, string line) => player.Commands!.Reply(line);
    static PrestigeReward? ParseReward(string word) => word.ToLowerInvariant() switch
    {
        "life" => PrestigeReward.Life, "mana" => PrestigeReward.Mana,
        "speed" => PrestigeReward.MovementSpeed, "gold" => PrestigeReward.Gold, _ => null
    };

    static bool IsSimplifiedChinese(string? language) =>
        (language ?? string.Empty).Trim() is var l
        && (l.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase)
            || l.Equals("zh-CN", StringComparison.OrdinalIgnoreCase)
            || l.Equals("zh-SG", StringComparison.OrdinalIgnoreCase)
            || l.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase));
    static string Describe(PrestigeReward reward, int value) => reward switch
    {
        PrestigeReward.Life => T($"+{value} maximum life", $"+{value} 最大生命"), PrestigeReward.Mana => T($"+{value} maximum mana", $"+{value} 最大魔力"),
        PrestigeReward.MovementSpeed => T($"+{value}% movement speed", $"+{value}% 移动速度"), _ => T($"{value:N0} league gold", $"{value:N0} 联盟金币")
    };
}
