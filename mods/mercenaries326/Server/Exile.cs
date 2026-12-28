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

    // Player-facing list for status lines, in the caller's snapshot language.
    static string Describe(ExileEntry[] entries, bool zh) =>
        entries.Length == 0
            ? (zh ? "无" : "none")
            : string.Join(zh ? "、" : ", ", entries.Select(e => e.Text(zh)));

    // Replacement hints must name exactly what HandleExileFallback parses: the canonical English attribute names.
    static string ReplacementHint(ExileEntry[] entries) =>
        string.Join(", ", entries.Select(e => ExileRules.Name(e.AttributeMask)));

    // Canonical English refusal for the wire and as the localization source; the client renders it in its own language.
    static string WireRefusal(Result result) => result switch
    {
        Result.NoEncounter => ExileRefusals.NoEncounterEn,
        Result.WrongStage => ExileRefusals.WrongStageEn,
        Result.NotOwner => ExileRefusals.NotOwnerEn,
        Result.PlayerDead => ExileRefusals.PlayerDeadEn,
        Result.InsufficientGold => ExileRefusals.InsufficientGoldEn,
        Result.RosterFull => ExileRefusals.RosterFullEn,
        Result.Unavailable => ExileRefusals.UnavailableEn,
        Result.Busy => ExileRefusals.BusyEn,
        _ => ExileRefusals.FallbackEn + result + ").",
    };

    static string Refusal(Result result, bool zh) => ExileRefusals.Localize(WireRefusal(result), zh);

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
            if (Volatile.Read(ref _disposed) != 0 && enabled) return Task.CompletedTask;
            nonce = session.Value.Nonce;
            generation = session.Value.Generation = NativeBridgeProtocol.NextGeneration();
        }
        if (nonce is null) return enabled ? _bridge.RequestSessionAsync(player) : Task.CompletedTask;

        ExileOffer? offer = null;
        if (enabled && GameEvents.InspectMercenaryEncounter(player) is { Stage: MercenaryEncounterStage.Talk } info)
        {
            var result = CheckOffer(player, info);
            // The wire refusal stays canonical English regardless of the server language setting; only chat replies localize.
            offer = new(info.DisplayName, info.AttributeMask, info.WagerCost, info.IsWarrantCall,
                result == Result.Accepted ? null : WireRefusal(result));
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
        bool zh = MercenaryLang.Zh;
        return player.Commands!.Reply(zh
            ? "用法：/merc326 exile [replace <attr>]（属性只能填以下英文原名：Str、Dex、Int、Str/Dex、Str/Int、Dex/Int 或 Str/Dex/Int）。"
            : "Usage: /merc326 exile [replace <attr>] (Str, Dex, Int, Str/Dex, Str/Int, Dex/Int or Str/Dex/Int).");
    }

    Task RequestExile(Player player, ExileRequest request) => StartExile(player, request.Replace, request);

    async Task StartExile(Player player, byte? replace, ExileRequest? confirmed = null)
    {
        bool zh = MercenaryLang.Zh;
        var info = GameEvents.InspectMercenaryEncounter(player);
        var check = CheckOffer(player, info);
        if (info is null || check != Result.Accepted)
        {
            await player.Commands!.Reply(Refusal(check, zh));
        }
        else if (confirmed is not null && (confirmed.WagerCost != info.WagerCost || confirmed.AttributeMask != info.AttributeMask))
        {
            await player.Commands!.Reply(zh
                ? "佣兵提议已变化，请重新查看赌注并再次选择。"
                : "The mercenary offer changed. Review the wager and choose again.");
        }
        else
        {
            var entries = ActiveExiles(player);
            bool full = ExileRules.NeedsReplacement(entries, info.AttributeMask);
            if (full && !entries.Any(e => e.AttributeMask == replace))
            {
                // Hint lists canonical names so it matches the parser above.
                await player.Commands!.Reply(zh
                    ? $"放逐名额已满。请从 {ReplacementHint(entries)} 中选择一项，使用 /merc326 exile replace <attr>。"
                    : $"All exile slots are full. Choose /merc326 exile replace <attr> from {ReplacementHint(entries)}.");
            }
            else if (!full && replace.HasValue)
            {
                await player.Commands!.Reply(zh
                    ? "无需替换。使用 /merc326 exile 开始决斗。"
                    : "No replacement needed. Use /merc326 exile to start the duel.");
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
                    await player.Commands!.Reply(zh
                        ? $"已接受放逐决斗。获胜后可在接下来 {ExileRules.Duration} 次自然遭遇中排除 {ExileRules.NameZh(info.AttributeMask)}。"
                        : $"Exile duel accepted. Win to exclude {ExileRules.Name(info.AttributeMask)} for {ExileRules.Duration} natural encounters.");
                }
                else await player.Commands!.Reply(Refusal(result, zh));
            }
        }
        await RefreshState(player);
    }

    async Task OnDuelResolved(MercenaryDuelOutcome outcome)
    {
        bool zh = MercenaryLang.Zh;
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
            string message = zh
                ? "放逐决斗失败。你的放逐属性未改变。"
                : "Exile duel lost. Your exiled attributes are unchanged.";
            if (outcome.Won)
            {
                var next = ApplyVictory(ActiveExiles(player), outcome.AttributeMask, replace);
                message = await GameEvents.SetMercenaryExiledAttributes(player, next)
                    ? zh
                        ? $"已放逐 {ExileRules.NameZh(outcome.AttributeMask)}，持续接下来 {ExileRules.Duration} 次自然遭遇。"
                        : $"Exiled {ExileRules.Name(outcome.AttributeMask)} for the next {ExileRules.Duration} natural encounters."
                    : zh
                        ? "放逐决斗获胜，但名册保存失败。"
                        : "Exile duel won, but the roster could not be saved.";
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
