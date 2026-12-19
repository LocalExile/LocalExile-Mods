using System.Globalization;

namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>The chat text (PLAN.md Appendix A where it has one), in English, prefixed with the mod's name.</summary>
internal static class AscText
{
    public const string Prefix = "[Atlas Ascendancy] ";
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static Task Tell(Player player, string text) =>
        AscService.CanSend(player) ? Client.For(player).SendChat(Prefix + text) : Task.CompletedTask;

    static string N(int value) => value.ToString("N0", Inv);

    static string Points(int value) => value == 1 ? "1 point" : $"{N(value)} points";

    public static string Choices(AscDefinitions defs) => string.Join(", ", defs.Ascendancies.Select(a => a.Key));

    static string TreeName(int preset) => preset switch { 0 => "I", 1 => "II", 2 => "III", _ => (preset + 1).ToString(Inv) };

    /// <summary>The lines for newly earned points; without the points line when a status (which has it) follows.</summary>
    public static IEnumerable<string> Announcements(AscDefinitions defs, AscState state, int announce, bool statusFollows = false)
    {
        if ((announce & AscState.AnnouncedUnlock) != 0)
        {
            yield return state.Choice is null
                ? $"You have charted the whole Atlas. Choose an Atlas Ascendancy: /atlasasc choose <{string.Join("|", defs.Ascendancies.Select(a => a.Key))}> (see /atlasasc info)."
                : "You have charted the whole Atlas.";
        }
        if ((announce & AscState.AnnouncedVoidstones) != 0)
            yield return $"Four voidstones socketed: +{Points(defs.Points.Voidstones)}.";
        int earned = AscRules.Earned(defs, state);
        if (earned > 0 && !statusFollows)
            yield return state.Choice is null
                ? $"{Points(earned)} banked — choose an Atlas Ascendancy to use them."
                : $"You have {Points(earned)} to spend: /atlasasc status.";
    }

    public static IEnumerable<string> Status(AscDefinitions defs, AscView view)
    {
        if (view.ReadStatus == AscReadStatus.NewerVersion)
        {
            yield return Refusal(defs, AscCode.BadVersion, null, view);
            yield break;
        }
        if (view.ReadStatus == AscReadStatus.Corrupt)
        {
            yield return Unreadable;
            yield break;
        }

        var state = view.State;
        var p = defs.Points;
        // The unlock is a latch: after a GM reset the count can drop below the total while the unlock stays.
        string atlasMark = state.AtlasCompleteAt is null ? "" : view.MapsDone >= view.MapsTotal ? " (complete)" : " (unlocked)";
        yield return $"Atlas: {N(view.MapsDone)}/{N(view.MapsTotal)} map bonus objectives{atlasMark}; " +
            $"voidstones {view.Voidstones}/4{(state.Voidstones4At is null ? "" : " (done)")}.";
        string cap = p.Max < p.AtlasComplete + p.Voidstones ? $", at most {p.Max}" : "";
        yield return $"Points: {view.Earned}/{p.Max} (whole Atlas +{p.AtlasComplete}, four voidstones +{p.Voidstones}{cap}).";

        if (!AscRules.Unlocked(state))
        {
            yield return $"Locked: complete every map's bonus objective on the Atlas to unlock ({N(view.MapsDone)}/{N(view.MapsTotal)}).";
            yield break;
        }
        if (AscRules.Chosen(defs, state) is not { } asc)
        {
            if (view.Earned > 0) yield return $"{Points(view.Earned)} banked — choose an Atlas Ascendancy to use them.";
            yield return $"Choose one: /atlasasc choose <{string.Join("|", defs.Ascendancies.Select(a => a.Key))}> (/atlasasc info <name> lists its passives).";
            yield break;
        }

        string tree = view.ActivePreset < 0 ? "no Atlas tree"
            : view.PresetUnlocked ? $"Atlas tree {TreeName(view.ActivePreset)}"
            : $"Atlas tree {TreeName(view.ActivePreset)} (locked)";
        var alloc = view.Allocation!;
        yield return $"{asc.Name} on {tree}: {alloc.Spent}/{view.Earned} spent, {alloc.Available} available.";
        foreach (var node in asc.Nodes)
        {
            string mark = node.Start ? "always allocated" : alloc.Active.Contains(node.Id) ? "allocated"
                : alloc.Valid.Any(n => n.Id == node.Id) ? "INACTIVE" : "-";
            yield return $"  {node.Key} {node.Name} [{mark}]";
        }
        if (alloc.Dormant.Any())
            yield return "Inactive passives: you have fewer Atlas Ascendancy Points than you spent. Refunding them is free.";
        if (alloc.Stale.Count > 0)
            yield return $"Unknown saved passives (refund free with their id): {string.Join(", ", alloc.Stale)}.";
        yield return "Effects apply to Maps you open; changes take effect on your next Map.";
    }

    public static IEnumerable<string> Info(AscDefinitions defs, AscAscendancy? only)
    {
        foreach (var asc in only is null ? defs.Ascendancies : [only])
        {
            yield return $"{asc.Name} ({asc.Key}): {asc.Description}";
            foreach (var node in asc.Nodes)
            {
                string links = node.Start ? "start" : "after " + string.Join("/", node.Links.Select(id => asc.Nodes.First(n => n.Id == id).Key));
                yield return $"  {node.Key} {node.Name} ({links}): {string.Join("; ", node.Text)}";
            }
        }
    }

    public static string Success(AscRequestKind kind, AscDecision decision, AscView view)
    {
        string paid = decision.Pay switch
        {
            AscPay.RespecPoints => $" for {N(decision.Price)} Atlas Refund Points",
            AscPay.Gold => $" for {N(decision.Price)} gold",
            AscPay.Orbs => $" for {N(decision.Price)} Orbs of Unmaking",
            _ => " (free)",
        };
        var alloc = view.Allocation;
        string spent = alloc is null ? "" : $" ({alloc.Spent}/{view.Earned} spent)";
        string name = decision.Ascendancy?.Name ?? "the Atlas Ascendancy";
        bool switched = kind == AscRequestKind.Switch && decision.State?.Switches > 0;
        return kind switch
        {
            AscRequestKind.Allocate => $"Allocated {decision.Node?.Name}{spent}.",
            AscRequestKind.Refund when decision.Node is null => "Refunded an unknown saved passive (free).",
            AscRequestKind.Refund => $"Refunded {decision.Node.Name}{paid}{spent}.",
            _ when switched => $"You now follow {name}. All Atlas Ascendancy passives were refunded. " +
                (decision.Pay == AscPay.None ? "This change was free." : $"Paid{paid[4..]}."),
            _ => $"You now follow {name}. {Points(view.Earned)} to spend: /atlasasc alloc <passive> (/atlasasc info lists them).",
        };
    }

    public static string Noop(AscDecision decision, AscRequestKind kind) => kind switch
    {
        AscRequestKind.Allocate => $"{decision.Node?.Name ?? "That passive"} is already allocated.",
        _ => $"{decision.Node?.Name ?? "That passive"} is not allocated.",
    };

    const string Unreadable = "Your Atlas Ascendancy save cannot be read, so nothing can change it. The server owner can reset it (the mod's README: Saved data).";

    public static string Refusal(AscDefinitions defs, string code, AscDecision? d, AscView view)
    {
        var c = defs.Costs;
        string node = d?.Node?.Name ?? "That passive";
        if (code == AscCode.Internal && view.ReadStatus == AscReadStatus.Corrupt) return Unreadable;
        return code switch
        {
            AscCode.HardcoreDead => "A dead hardcore character cannot change the Atlas Ascendancy.",
            AscCode.Locked => view.Partial ? "Complete every map's bonus objective on the Atlas to unlock the Atlas Ascendancy."
                : $"Complete every map's bonus objective on the Atlas to unlock the Atlas Ascendancy ({N(view.MapsDone)}/{N(view.MapsTotal)}).",
            AscCode.AlreadyChosen => d?.Ascendancy is { } a && a.Id == view.State.Choice
                ? $"You already follow {a.Name}. To change, use /atlasasc switch <name> confirm."
                : "You already follow an Atlas Ascendancy. To change, use /atlasasc switch <name> confirm.",
            AscCode.UnknownChoice => $"Unknown Atlas Ascendancy. Choose one of: {Choices(defs)}.",
            AscCode.NoChoice => "Choose an Atlas Ascendancy first: /atlasasc choose <name>.",
            AscCode.UnknownNode => "Unknown passive. /atlasasc info lists them.",
            AscCode.WrongAscendancy => $"{node} belongs to {d?.Node?.Ascendancy.Name ?? "another Atlas Ascendancy"}, not yours.",
            AscCode.IsStart => $"{node} is the starting passive: it is always allocated.",
            AscCode.PresetLocked => "This Atlas tree is locked.",
            AscCode.NotActivePreset => "Switch to that Atlas tree first.",
            AscCode.NotAdjacent => $"{node} must connect to the start or to an allocated passive.",
            AscCode.NoPoints => view.Allocation is { } spentNow ? $"No Atlas Ascendancy Points left ({spentNow.Spent}/{view.Earned} spent)." : "No Atlas Ascendancy Points left.",
            AscCode.WouldDisconnect => $"Refund the passives that depend on {node} first.",
            AscCode.NoRespec => $"Not enough Atlas Refund Points (requires {N(c.RefundRespecPoints)}). Or pay gold: /atlasasc refund <passive> gold ({N(c.RefundGold)}).",
            AscCode.NotEnoughGold => $"Not enough gold (requires {N(d?.Ascendancy is null ? c.RefundGold : c.SwitchGold)}).",
            AscCode.NotEnoughCurrency => $"Not enough Orbs of Unmaking (requires {N(c.SwitchOrbs)}). Or pay gold: add 'gold' ({N(c.SwitchGold)}).",
            AscCode.ConfirmRequired => SwitchWarning(defs, d?.Ascendancy, view.State),
            AscCode.BadVersion => "Your Atlas Ascendancy save comes from a newer version of the mod; it is read-only here.",
            _ => "Something went wrong; nothing was changed. The server log has the details.",
        };
    }

    static string SwitchWarning(AscDefinitions defs, AscAscendancy? asc, AscState state)
    {
        string name = asc?.Name ?? "another Atlas Ascendancy";
        string key = asc?.Key ?? "<name>";
        string how = state.Switches == 0
            ? $"This first change is free. Type /atlasasc switch {key} confirm to proceed."
            : $"It costs {N(defs.Costs.SwitchOrbs)} Orbs of Unmaking: type /atlasasc switch {key} confirm. " +
              $"To pay {N(defs.Costs.SwitchGold)} gold instead: /atlasasc switch {key} confirm gold.";
        return $"Changing to {name} refunds every Atlas Ascendancy passive on all Atlas trees. {how}";
    }
}
