using GameServer.Modules.Mercenary;
using Result = MercenaryEncounterActionResult;

namespace LocalExile.Mods.Mercenaries326;

public sealed partial class Mercenaries326Mod
{
    const string OfferId = "exile";

    static ExileEntry[] ActiveExiles(Player player) =>
        [.. GameEvents.GetMercenaryExiledAttributes(player)
            .Where(e => e.RemainingEncounters > 0)
            .DistinctBy(e => e.AttributeMask)
            .Take(ExileRules.Limit)
            .Select(e => new ExileEntry(e.AttributeMask, e.RemainingEncounters))];

    static string Describe(ExileEntry[] entries) =>
        entries.Length == 0 ? "none" : string.Join(", ", entries.Select(e => e.ToString()));

    static string Refusal(Result result) => result switch
    {
        Result.NoEncounter => MercenaryLang.T("No mercenary encounter in this area.", "此区域没有佣兵遭遇。"),
        Result.WrongStage => MercenaryLang.T("Open the encounter before choosing a duel. A duel already underway cannot be changed.", "请先开启遭遇再选择决斗。已开始的决斗无法更改。"),
        Result.NotOwner => MercenaryLang.T("Only the owner of this encounter can choose the duel.", "只有该遭遇的发起者才能选择决斗。"),
        Result.PlayerDead => MercenaryLang.T("You must be alive to start a duel.", "你必须存活才能开始决斗。"),
        Result.InsufficientGold => MercenaryLang.T("You do not have enough gold for the wager.", "你的金币不足以支付赌注。"),
        Result.RosterFull => MercenaryLang.T("Your permanent mercenary roster is full.", "你的永久佣兵名册已满。"),
        Result.Unavailable => MercenaryLang.T("This offer is unavailable for this encounter.", "该提议在此遭遇中不可用。"),
        Result.Busy => MercenaryLang.T("The mercenary is busy. Try again shortly.", "该佣兵正忙，请稍后再试。"),
        _ => MercenaryLang.T($"Duel refused ({result}).", $"决斗被拒绝（{result}）。")
    };

    static Result CheckOffer(Player player, MercenaryEncounterInfo? info)
    {
        if (info is null) return Result.NoEncounter;
        if (info.Stage != MercenaryEncounterStage.Talk) return Result.WrongStage;
        if (player.PlayerLife <= 0) return Result.PlayerDead;
        if (!string.IsNullOrEmpty(info.OwnerName)
            && !string.Equals(info.OwnerName, Program.CharacterName(player), StringComparison.OrdinalIgnoreCase))
            return Result.NotOwner;
        if (info.WagerCost > 0 && Game.PersonalStashOf(player).Gold < info.WagerCost) return Result.InsufficientGold;
        return Result.Accepted;
    }

    Task RefreshState(Player player) => SyncState(player, enabled: true);

    Task SyncState(Player player, bool enabled)
    {
        if (player.Closed || player.LeavingArea || _bridge.StatusOf(player) != NativeBridgeProtocol.ClientStatus.Plugin)
            return Task.CompletedTask;
        var session = NativeBridgeProtocol.Session(player);
        string? nonce;
        long generation;
        lock (session)
        {
            if (_disposed && enabled) return Task.CompletedTask;
            nonce = session.Value.Nonce;
            generation = session.Value.Generation = NativeBridgeProtocol.NextGeneration();
        }
        if (nonce is null) return enabled ? _bridge.RequestSessionAsync(player) : Task.CompletedTask;

        ExileOffer? offer = null;
        if (enabled && GameEvents.InspectMercenaryEncounter(player) is { Stage: MercenaryEncounterStage.Talk } info)
        {
            var result = CheckOffer(player, info);
            offer = new(info.DisplayName, info.AttributeMask, info.WagerCost, info.IsWarrantCall,
                result == Result.Accepted ? null : Refusal(result));
        }

        // LECE has no selection API for the hired loadout. Only arm native placement when *all* possible
        // roster targets are permanent. A mixed roster can still use the explicit chat command.
        bool armour = enabled && _settings.AllowUniqueBodyArmour;
        bool permanent = armour && MercenaryModule.LoadRoster(player).Slots is { Count: > 0 } slots
            && slots.Keys.All(key => key <= 2);
        return _bridge.SendStateAsync(player, new(nonce, generation, enabled, armour, permanent, offer,
            enabled ? ActiveExiles(player) : []));
    }

    async Task OnEncounterSpawned(Player player, MercenaryEncounterInfo info)
    {
        if (!info.IsWarrantCall)
        {
            var entries = ActiveExiles(player);
            if (entries.Length > 0)
            {
                MercenaryExiledAttribute[] next = [.. entries.Where(e => e.RemainingEncounters > 1)
                    .Select(e => new MercenaryExiledAttribute(e.AttributeMask, (byte)(e.RemainingEncounters - 1)))];
                if (!await GameEvents.SetMercenaryExiledAttributes(player, next))
                    _log("Could not update the mercenary exile countdown.");
            }
        }
        await RefreshState(player);
    }

    Task HandleExileFallback(Player player, string[] args)
    {
        if (args.Length == 1) return StartExile(player, null);
        if (args.Length == 3 && args[1].Equals("replace", StringComparison.OrdinalIgnoreCase))
        {
            string name = args[2].Replace("/", "");
            for (byte mask = 0; mask <= 6; mask++)
                if (ExileRules.Name(mask).Replace("/", "").Equals(name, StringComparison.OrdinalIgnoreCase))
                    return StartExile(player, mask);
        }
        return player.Commands!.Reply(MercenaryLang.T("Usage: /merc326 exile [replace <attr>] (Str, Dex, Int, Str/Dex, Str/Int, Dex/Int or Str/Dex/Int).", "用法：/merc326 exile [replace <attr>]（属性写法：Str、Dex、Int、Str/Dex、Str/Int、Dex/Int 或 Str/Dex/Int）。"));
    }

    Task RequestExile(Player player, ExileRequest request) => StartExile(player, request.Replace, request);

    async Task StartExile(Player player, byte? replace, ExileRequest? confirmed = null)
    {
        var info = GameEvents.InspectMercenaryEncounter(player);
        var check = CheckOffer(player, info);
        if (info is null || check != Result.Accepted)
        {
            await player.Commands!.Reply(Refusal(check));
        }
        else if (confirmed is not null && (confirmed.WagerCost != info.WagerCost || confirmed.AttributeMask != info.AttributeMask))
        {
            await player.Commands!.Reply(MercenaryLang.T("The mercenary offer changed. Review the wager and choose again.", "佣兵提议已变化，请重新查看赌注并再次选择。"));
        }
        else
        {
            var entries = ActiveExiles(player);
            bool full = ExileRules.NeedsReplacement(entries, info.AttributeMask);
            if (full && !entries.Any(e => e.AttributeMask == replace))
            {
                await player.Commands!.Reply(MercenaryLang.T($"All exile slots are full. Choose /merc326 exile replace <attr> from {Describe(entries)}.", $"放逐名额已满。请从 {Describe(entries)} 中选择一项，使用 /merc326 exile replace <attr>。"));
            }
            else if (!full && replace.HasValue)
            {
                await player.Commands!.Reply(MercenaryLang.T("No replacement needed. Use /merc326 exile to start the duel.", "无需替换。使用 /merc326 exile 开始决斗。"));
            }
            else
            {
                var result = await GameEvents.RequestMercenaryEncounterAction(
                    new MercenaryEncounterRequest(player, MercenaryEncounterOfferKind.Custom)
                    {
                        CustomOfferId = OfferId,
                        CustomWinVoiceEvent = "Banish"
                    });
                if (result == Result.Accepted)
                {
                    var session = NativeBridgeProtocol.Session(player);
                    lock (session) session.Value.Replacement = replace;
                    await player.Commands!.Reply(MercenaryLang.T($"Exile duel accepted. Win to exclude {ExileRules.Name(info.AttributeMask)} for {ExileRules.Duration} natural encounters.", $"已接受放逐决斗。获胜后可在接下来 {ExileRules.Duration} 次自然遭遇中排除 {ExileRules.Name(info.AttributeMask)}。"));
                }
                else await player.Commands!.Reply(Refusal(result));
            }
        }
        await RefreshState(player);
    }

    async Task OnDuelResolved(MercenaryDuelOutcome outcome)
    {
        var player = outcome.Player;
        if (outcome.OfferKind == MercenaryEncounterOfferKind.Custom && outcome.CustomOfferId == OfferId)
        {
            var session = NativeBridgeProtocol.Session(player);
            byte? replace;
            lock (session)
            {
                replace = session.Value.Replacement;
                session.Value.Replacement = null;
            }
            string message = MercenaryLang.T("Exile duel lost. Your exiled attributes are unchanged.", "放逐决斗失败。你的放逐属性未改变。");
            if (outcome.Won)
            {
                var next = ApplyVictory(ActiveExiles(player), outcome.AttributeMask, replace);
                message = await GameEvents.SetMercenaryExiledAttributes(player, next)
                    ? MercenaryLang.T($"Exiled {ExileRules.Name(outcome.AttributeMask)} for the next {ExileRules.Duration} natural encounters.", $"已放逐 {ExileRules.Name(outcome.AttributeMask)}，持续接下来 {ExileRules.Duration} 次自然遭遇。")
                    : MercenaryLang.T("Exile duel won, but the roster could not be saved.", "放逐决斗获胜，但名册保存失败。");
            }
            if (!player.Closed && !player.LeavingArea) await player.Commands!.Reply(message);
        }
        // Hiring or recruiting also changes native armour eligibility.
        await RefreshState(player);
    }

    internal static MercenaryExiledAttribute[] ApplyVictory(ExileEntry[] entries, byte mask, byte? replace)
    {
        // A refresh moves to the back. If a choice no longer exists, drop the oldest only when still full.
        var kept = entries.Where(e => e.AttributeMask != mask).ToList();
        if (kept.Count >= ExileRules.Limit)
        {
            int index = kept.FindIndex(e => e.AttributeMask == replace);
            kept.RemoveAt(Math.Max(0, index));
        }
        return [.. kept.Select(e => new MercenaryExiledAttribute(e.AttributeMask, e.RemainingEncounters)),
            new(mask, ExileRules.Duration)];
    }
}
