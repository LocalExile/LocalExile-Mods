namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>What a request asks for.</summary>
public enum AscRequestKind { Choose, Allocate, Refund, Switch }

/// <summary>How a paid request pays.</summary>
public enum AscPay { None, RespecPoints, Gold, Orbs }

/// <summary>A player's request, before any check. <see cref="Target"/> is what they typed (or an Id from the client).</summary>
public sealed record AscRequest(AscRequestKind Kind, string? Target, int Preset, bool Confirm = false, AscPay Pay = AscPay.None);

/// <summary>What the rules need to know about the game for one decision, read in the same transaction.</summary>
/// <param name="HardcoreBlocked">A dead hardcore character: no progress at all.</param>
/// <param name="ActivePreset">The Atlas tree the client shows (-1 when none).</param>
/// <param name="PresetUnlocked">Whether the request's tree is unlocked (tree I always is).</param>
/// <param name="FreeRespec">The server owner made refunds and switches free.</param>
/// <param name="RespecPoints">Atlas Refund Points held.</param>
/// <param name="Gold">Gold held in the league.</param>
/// <param name="Orbs">Orbs of Unmaking held (inventory and stash).</param>
public sealed record AscWorld(bool HardcoreBlocked, int ActivePreset, bool PresetUnlocked, bool FreeRespec,
    int RespecPoints, long Gold, int Orbs);

/// <summary>The progress conditions seen now.</summary>
public readonly record struct AscProgress(bool AtlasComplete, bool Voidstones4);

/// <summary>Error and result codes (PLAN.md §6.5). <see cref="Ok"/> changes the state; <see cref="Noop"/> changes nothing
/// and is not an error.</summary>
public static class AscCode
{
    public const string Ok = "ok", Noop = "noop";
    public const string HardcoreDead = "hardcore_dead", Locked = "locked", AlreadyChosen = "already_chosen",
        UnknownChoice = "unknown_choice", NoChoice = "no_choice", UnknownNode = "unknown_node",
        WrongAscendancy = "wrong_ascendancy", IsStart = "is_start", PresetLocked = "preset_locked",
        NotActivePreset = "not_active_preset", NotAdjacent = "not_adjacent", NoPoints = "no_points",
        WouldDisconnect = "would_disconnect", NoRespec = "no_respec", NotEnoughGold = "not_enough_gold",
        NotEnoughCurrency = "not_enough_currency", ConfirmRequired = "confirm_required", BadVersion = "bad_version",
        Internal = "internal", Busy = "busy";
}

/// <summary>The rules' answer: a code, the new state when it is <see cref="AscCode.Ok"/>, and what to pay for it.</summary>
public sealed record AscDecision(string Code, AscState? State = null, AscPay Pay = AscPay.None, int Price = 0,
    AscNode? Node = null, AscAscendancy? Ascendancy = null)
{
    public bool Changes => Code == AscCode.Ok && State is not null;
}

/// <summary>Points and requests, without the game: every input is a value, so the rules can be tested alone.</summary>
public static class AscRules
{
    /// <summary>Latches the conditions seen now and raises the points earned (never lowers them). Returns the new state
    /// and which messages are due (<see cref="AscState.Announced"/> bits not yet set). The bits are left unset: only the
    /// caller that really sends the messages marks them (<see cref="MarkAnnounced"/>).</summary>
    public static (AscState State, int Announce) Recompute(AscDefinitions defs, AscState state, AscProgress progress,
        DateTimeOffset now)
    {
        var next = state;
        if (progress.AtlasComplete && next.AtlasCompleteAt is null) next = next with { AtlasCompleteAt = now.ToUniversalTime() };
        if (progress.Voidstones4 && next.Voidstones4At is null) next = next with { Voidstones4At = now.ToUniversalTime() };

        int derived = (next.AtlasCompleteAt is null ? 0 : defs.Points.AtlasComplete)
            + (next.Voidstones4At is null ? 0 : defs.Points.Voidstones);
        int earned = Math.Min(defs.Points.Max, Math.Max(next.EarnedHigh, derived));
        if (earned > next.EarnedHigh) next = next with { EarnedHigh = earned };
        // Every change of the saved state raises the revision, a latch as much as a request.
        if (!ReferenceEquals(next, state)) next = next with { Rev = state.Rev + 1 };

        int announce = 0;
        if (next.AtlasCompleteAt is not null && (next.Announced & AscState.AnnouncedUnlock) == 0) announce |= AscState.AnnouncedUnlock;
        if (next.Voidstones4At is not null && defs.Points.Voidstones > 0 && (next.Announced & AscState.AnnouncedVoidstones) == 0)
            announce |= AscState.AnnouncedVoidstones;
        return (next, announce);
    }

    /// <summary>Records that the messages in <paramref name="announce"/> were sent.</summary>
    public static AscState MarkAnnounced(AscState state, int announce) =>
        (state.Announced | announce) == state.Announced ? state
            : state with { Announced = state.Announced | announce, Rev = state.Rev + 1 };

    /// <summary>Points to spend: the most earned, within the current cap.</summary>
    public static int Earned(AscDefinitions defs, AscState state) => Math.Clamp(state.EarnedHigh, 0, defs.Points.Max);

    /// <summary>The ascendancy can be chosen once the whole Atlas is complete.</summary>
    public static bool Unlocked(AscState state) => state.AtlasCompleteAt is not null;

    /// <summary>The chosen ascendancy, null when none (or when its Id is no longer in the data).</summary>
    public static AscAscendancy? Chosen(AscDefinitions defs, AscState state) => defs.ById(state.Choice);

    /// <summary>One tree's allocation as the rules see it.</summary>
    /// <param name="Valid">Allocated nodes of the chosen ascendancy (not the start), oldest first.</param>
    /// <param name="Active">The ones that take effect: reachable from the start, within the points earned.</param>
    /// <param name="Stale">Saved Ids no longer in the chosen ascendancy: no effect, refunded free.</param>
    public sealed record Allocation(IReadOnlyList<AscNode> Valid, IReadOnlySet<string> Active, IReadOnlyList<string> Stale, int Earned)
    {
        public int Spent => Valid.Count;
        public int Available => Math.Max(0, Earned - Spent);
        public IEnumerable<AscNode> Dormant => Valid.Where(n => !Active.Contains(n.Id));
        public bool IsAllocated(string id) => Valid.Any(n => n.Id == id) || Stale.Contains(id);
    }

    /// <summary>Which allocated nodes of a tree are active: in allocation order, each one connected to the start or to an
    /// active node, until the points run out. The rest are dormant (allocated, no effect, refunded free).</summary>
    public static Allocation AllocationOf(AscDefinitions defs, AscState state, int preset)
    {
        var asc = Chosen(defs, state);
        int earned = Earned(defs, state);
        List<AscNode> valid = [];
        List<string> stale = [];
        foreach (var id in state.AllocOf(preset))
        {
            if (asc is not null && defs.NodeById(id) is { Start: false } node && node.Ascendancy.Id == asc.Id) valid.Add(node);
            else stale.Add(id);
        }

        HashSet<string> active = new(StringComparer.Ordinal);
        if (asc is not null)
        {
            HashSet<string> reached = [asc.Start.Id];
            int budget = earned;
            bool grew = true;
            while (grew && budget > 0)
            {
                grew = false;
                foreach (var node in valid)
                {
                    if (budget == 0) break;
                    if (active.Contains(node.Id) || !node.Links.Any(reached.Contains)) continue;
                    active.Add(node.Id);
                    reached.Add(node.Id);
                    budget--;
                    grew = true;
                    break; // restart from the oldest: an earlier node that just became connected comes first
                }
            }
        }
        return new Allocation(valid, active, stale, earned);
    }

    /// <summary>The node Ids whose effects apply on a tree: the start of the chosen ascendancy and the active nodes.</summary>
    public static IReadOnlyList<AscNode> EffectiveNodes(AscDefinitions defs, AscState state, int preset)
    {
        if (Chosen(defs, state) is not { } asc) return [];
        var allocation = AllocationOf(defs, state, preset);
        return [asc.Start, .. allocation.Valid.Where(n => allocation.Active.Contains(n.Id))];
    }

    /// <summary>Checks a request against the state and the world, in the order PLAN.md §6.5 gives, and returns what to do.
    /// Pure: the caller pays <see cref="AscDecision.Price"/> and writes <see cref="AscDecision.State"/>.</summary>
    public static AscDecision Decide(AscDefinitions defs, AscState state, AscRequest request, AscWorld world)
    {
        if (world.HardcoreBlocked) return new(AscCode.HardcoreDead);
        if (!Unlocked(state)) return new(AscCode.Locked);
        return request.Kind switch
        {
            AscRequestKind.Choose => Choose(defs, state, request),
            AscRequestKind.Allocate => Allocate(defs, state, request, world),
            AscRequestKind.Refund => Refund(defs, state, request, world),
            AscRequestKind.Switch => Switch(defs, state, request, world),
            _ => new(AscCode.Internal),
        };
    }

    static AscDecision Choose(AscDefinitions defs, AscState state, AscRequest request)
    {
        if (Chosen(defs, state) is { } current) return new(AscCode.AlreadyChosen, Ascendancy: current);
        if (defs.FindAscendancy(request.Target) is not { } asc) return new(AscCode.UnknownChoice);
        return new(AscCode.Ok, state.WithoutAllocations() with { Choice = asc.Id, Rev = state.Rev + 1 }, Ascendancy: asc);
    }

    /// <summary>The node a request names: in the chosen ascendancy first, else anywhere (to say it is the wrong one).</summary>
    static (AscDecision? Refusal, AscNode? Node) ResolveNode(AscDefinitions defs, AscState state, AscRequest request,
        AscWorld world, bool allowStale)
    {
        if (Chosen(defs, state) is not { } asc) return (new(AscCode.NoChoice), null);
        var node = AscDefinitions.FindNode(asc, request.Target);
        // A saved Id the data no longer has (refund only): found by its exact text, with no node behind it.
        bool stale = node is null && allowStale && request.Target is { } raw
            && state.AllocOf(request.Preset).Contains(raw.Trim(), StringComparer.Ordinal);
        if (node is null && !stale)
        {
            var other = defs.NodeById(request.Target?.Trim())
                ?? defs.Ascendancies.Where(a => a.Id != asc.Id).Select(a => AscDefinitions.FindNode(a, request.Target)).FirstOrDefault(n => n is not null);
            return (other is null ? new(AscCode.UnknownNode) : new(AscCode.WrongAscendancy, Node: other), null);
        }
        if (node is { Start: true }) return (new(AscCode.IsStart, Node: node), null);
        if (request.Preset < 0 || request.Preset >= AscState.Presets || !world.PresetUnlocked) return (new(AscCode.PresetLocked, Node: node), null);
        if (request.Preset != world.ActivePreset) return (new(AscCode.NotActivePreset, Node: node), null);
        return (null, node);
    }

    static AscDecision Allocate(AscDefinitions defs, AscState state, AscRequest request, AscWorld world)
    {
        var (refusal, node) = ResolveNode(defs, state, request, world, allowStale: false);
        if (refusal is not null) return refusal;
        var allocation = AllocationOf(defs, state, request.Preset);
        if (allocation.IsAllocated(node!.Id)) return new(AscCode.Noop, Node: node);

        var asc = node.Ascendancy;
        bool adjacent = node.Links.Any(id => id == asc.Start.Id || allocation.Valid.Any(n => n.Id == id));
        if (!adjacent) return new(AscCode.NotAdjacent, Node: node);
        if (allocation.Available <= 0) return new(AscCode.NoPoints, Node: node);

        var next = state.WithAlloc(request.Preset, [.. state.AllocOf(request.Preset), node.Id]) with { Rev = state.Rev + 1 };
        // The new node must take effect, or the point would be spent for nothing.
        if (!AllocationOf(defs, next, request.Preset).Active.Contains(node.Id)) return new(AscCode.NoPoints, Node: node);
        return new(AscCode.Ok, next, Node: node);
    }

    static AscDecision Refund(AscDefinitions defs, AscState state, AscRequest request, AscWorld world)
    {
        var (refusal, node) = ResolveNode(defs, state, request, world, allowStale: true);
        if (refusal is not null) return refusal;
        var allocation = AllocationOf(defs, state, request.Preset);
        var saved = state.AllocOf(request.Preset);

        // A saved Id the data no longer has: removing it is free and cannot disconnect anything.
        if (node is null)
        {
            string raw = request.Target!.Trim();
            return new(AscCode.Ok, state.WithAlloc(request.Preset, saved.Where(id => id != raw).ToArray()) with { Rev = state.Rev + 1 });
        }
        if (!allocation.IsAllocated(node.Id)) return new(AscCode.Noop, Node: node);

        // What hangs from the start must still hang from it. A passive already cut off (the definitions changed under a
        // saved allocation) does not block the refund: it is dormant either way.
        var asc = node.Ascendancy;
        var rest = allocation.Valid.Where(n => n.Id != node.Id).ToList();
        var connected = Reached(asc, allocation.Valid);
        var after = Reached(asc, rest);
        if (rest.Any(n => connected.Contains(n.Id) && !after.Contains(n.Id))) return new(AscCode.WouldDisconnect, Node: node);

        var next = state.WithAlloc(request.Preset, saved.Where(id => id != node.Id).ToArray()) with { Rev = state.Rev + 1 };
        bool free = world.FreeRespec || !allocation.Active.Contains(node.Id);
        if (free) return new(AscCode.Ok, next, Node: node);

        var pay = request.Pay == AscPay.None ? AscPay.RespecPoints : request.Pay;
        return pay switch
        {
            AscPay.RespecPoints when defs.Costs.RefundRespecPoints == 0 => new(AscCode.Ok, next, Node: node),
            AscPay.RespecPoints when world.RespecPoints < defs.Costs.RefundRespecPoints => new(AscCode.NoRespec, Node: node),
            AscPay.RespecPoints => new(AscCode.Ok, next, AscPay.RespecPoints, defs.Costs.RefundRespecPoints, node),
            AscPay.Gold when defs.Costs.RefundGold == 0 => new(AscCode.Ok, next, Node: node),
            AscPay.Gold when world.Gold < defs.Costs.RefundGold => new(AscCode.NotEnoughGold, Node: node),
            AscPay.Gold => new(AscCode.Ok, next, AscPay.Gold, defs.Costs.RefundGold, node),
            _ => new(AscCode.Internal, Node: node),
        };
    }

    /// <summary>The start and every one of <paramref name="nodes"/> connected to it through <paramref name="nodes"/>.</summary>
    static HashSet<string> Reached(AscAscendancy asc, IReadOnlyList<AscNode> nodes)
    {
        HashSet<string> reached = new(StringComparer.Ordinal) { asc.Start.Id };
        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach (var n in nodes)
                if (!reached.Contains(n.Id) && n.Links.Any(reached.Contains)) { reached.Add(n.Id); grew = true; }
        }
        return reached;
    }

    static AscDecision Switch(AscDefinitions defs, AscState state, AscRequest request, AscWorld world)
    {
        if (Chosen(defs, state) is not { } current) return Choose(defs, state, request);
        if (defs.FindAscendancy(request.Target) is not { } asc) return new(AscCode.UnknownChoice);
        if (asc.Id == current.Id) return new(AscCode.AlreadyChosen, Ascendancy: asc);
        if (!request.Confirm) return new(AscCode.ConfirmRequired, Ascendancy: asc);

        var next = state.WithoutAllocations() with { Choice = asc.Id, Switches = state.Switches + 1, Rev = state.Rev + 1 };
        if (world.FreeRespec || state.Switches == 0) return new(AscCode.Ok, next, Ascendancy: asc);

        var pay = request.Pay == AscPay.None ? AscPay.Orbs : request.Pay;
        return pay switch
        {
            AscPay.Orbs when defs.Costs.SwitchOrbs == 0 => new(AscCode.Ok, next, Ascendancy: asc),
            AscPay.Orbs when world.Orbs < defs.Costs.SwitchOrbs => new(AscCode.NotEnoughCurrency, Ascendancy: asc),
            AscPay.Orbs => new(AscCode.Ok, next, AscPay.Orbs, defs.Costs.SwitchOrbs, Ascendancy: asc),
            AscPay.Gold when defs.Costs.SwitchGold == 0 => new(AscCode.Ok, next, Ascendancy: asc),
            AscPay.Gold when world.Gold < defs.Costs.SwitchGold => new(AscCode.NotEnoughGold, Ascendancy: asc),
            AscPay.Gold => new(AscCode.Ok, next, AscPay.Gold, defs.Costs.SwitchGold, Ascendancy: asc),
            _ => new(AscCode.Internal, Ascendancy: asc),
        };
    }
}
