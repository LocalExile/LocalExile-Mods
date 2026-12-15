using GameServer.Core;

/// <summary>
/// /quest_all: every story and side quest of Acts 1 to 10 and the epilogue completed at once, as a character that played
/// the whole campaign has them, and every waypoint activated. The quest rewards that come from flags follow on their own:
/// the passive, refund and ascendancy points of the quest books, the bandit's reward and the resistance penalties.
/// </summary>
static class QuestAll
{
    internal const string Usage = "/quest_all [kill|alira|oak|kraityn] (dev: complete every story and side quest of Acts 1-10 and the epilogue, " +
        "with the bandit choice (default kill all three), and activate every waypoint; saved. Trials of Ascendancy: /trials on)";

    // Quest.Type: 0 story, 1 side quest (2 the Labyrinth's trials, 3 missions, 4 league tutorials are left out).
    static readonly int[] CampaignTypes = [0, 1];
    const int LastAct = 11;

    // The bandits' own quests: a2q1 Kraityn, a2q2 Alira, a2q3 Oak (each completes with its reward when that lord is helped)
    // and a2q7 Eramir's (completes with his reward when all three are killed). Only the chosen one is completed.
    static readonly string[] BanditQuests = ["a2q1", "a2q2", "a2q3", "a2q7"];
    const string EramirReward = "a2q7-QuestRewardTaken";

    internal static async Task Run(Player player, string[] args)
    {
        if (args.Length > 1) throw new ArgumentException(Usage);
        string choice = args.Length == 0 ? "kill" : args[0].ToLowerInvariant();
        string preset = choice switch
        {
            "kill" or "eramir" or "all" => "Act2CompleteEramir",
            "alira" => "Act2CompleteAlira",
            "oak" => "Act2CompleteOak",
            "kraityn" => "Act2CompleteKraityn",
            _ => throw new ArgumentException($"unknown bandit choice \"{args[0]}\": kill, alira, oak or kraityn"),
        };
        if (HardcoreProgressBlocked(player)) { await player.Commands!.Reply("Refused: this Hardcore character's death is being recorded."); return; }
        if (!ClientTables.Has("Quest")) { await player.Commands!.Reply("No Quest table in data/client.db (run scripts/dev/extract-data.ps1)."); return; }

        var states = QuestStates.Default;
        var chosen = states.FindPreset(preset);
        if (chosen is null) { await player.Commands!.Reply($"No {preset} preset in data/client.db."); return; }

        // The bandit outcome: the preset's flags (which lords are dead) and its bandit quest completed (the reward taken).
        var bandit = new List<string>(chosen.Flags);
        bandit.AddRange(CompletionFlags(chosen.Quests.Intersect(BanditQuests)));
        var banditSet = bandit.ToHashSet(StringComparer.Ordinal);

        // Every other campaign quest. A completion row may name a helped lord's reward (a7q1's needs a2q1-QuestRewardTaken),
        // so every bandit flag the choice does not have is left out: one allegiance only.
        var conflicting = BanditChoices.All.SelectMany(b => new[] { b.Killed, b.Ally, b.Reward }).Append(EramirReward)
            .Where(f => !banditSet.Contains(f)).ToHashSet(StringComparer.Ordinal);
        var quests = CampaignQuests().Except(BanditQuests).ToList();
        var flags = CompletionFlags(quests).Where(f => !conflicting.Contains(f)).Concat(bandit).Distinct().ToList();

        int before = player.Character.QuestFlagsSnapshot().Count;
        await SetQuestFlags(player, flags);
        int added = player.Character.QuestFlagsSnapshot().Count - before;
        int waypoints = await ActivateAllWaypoints(player);
        int done = quests.Count(q => states.Complete(q, player.Character.HasQuestFlag));
        await player.Commands!.Reply($"/quest_all ({choice}): {added} quest flag(s) added; {done} of {quests.Count} campaign quests complete " +
            $"besides the bandits; {waypoints} waypoint(s) activated. Re-enter the area or relog to refresh NPCs and the quest log.");
    }

    // The quests of Acts 1 to 10 and the epilogue (Quest.Act 1-11) that are story or side quests.
    static List<string> CampaignQuests() =>
        [.. ClientTables.Table("Quest")
            .Where(r => r.Int("Act") is >= 1 and <= LastAct && CampaignTypes.Contains(r.Int("Type")))
            .Select(r => r.Text("Id") ?? "").Where(id => id.Length > 0)];

    /// <summary>The flags that make these quests complete: each quest's QuestStates "complete" row (Order 0) FlagsPresent,
    /// and for a <c>Visited-&lt;area&gt;</c> among them that area's WorldAreas EndQuestFlags (the gate the visit needed), as
    /// GM Commands' /quest_preset does.</summary>
    static List<string> CompletionFlags(IEnumerable<string> quests)
    {
        var states = QuestStates.Default;
        var flags = new List<string>();
        foreach (string quest in quests)
            if (states.Of(quest).Where(s => s.Order == 0).OrderBy(s => s.Present.Count).FirstOrDefault() is { } done)
                foreach (string flag in done.Present)
                {
                    flags.Add(flag);
                    if (AreaGates.Value.TryGetValue(flag, out var gate)) flags.AddRange(gate);
                }
        return [.. flags.Distinct()];
    }

    // WorldAreas: an area's visit flag (StartQuestFlags) → its EndQuestFlags.
    static readonly Lazy<Dictionary<string, string[]>> AreaGates = new(() =>
    {
        var gates = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (!ClientTables.Has("WorldAreas") || !ClientTables.Has("QuestFlags")) return gates;
        string[] names = [.. ClientTables.Table("QuestFlags").Select(r => r.TextOrNull("Id") ?? "")];
        string[] Names(ClientRow area, string column) => area.Has(column)
            ? [.. area.Ints(column).Where(i => i >= 0 && i < names.Length).Select(i => names[i])] : [];
        foreach (var area in ClientTables.Table("WorldAreas"))
            foreach (string visit in Names(area, "StartQuestFlags").Where(f => f.StartsWith("Visited-", StringComparison.Ordinal)))
                gates.TryAdd(visit, Names(area, "EndQuestFlags"));
        return gates;
    });

    // Every waypoint, kept with those already active, and every area with a World panel pin visited, as GM Commands'
    // /waypoints all (which also drops the ones a character had; nothing is dropped here).
    static async Task<int> ActivateAllWaypoints(Player player)
    {
        var entries = WaypointCatalog.Areas.Entries;
        if (entries.Count == 0) return 0;
        int added;
        string[] all, visited;
        lock (player.Character.Waypoints)
        {
            added = entries.Count(e => player.Character.Waypoints.Add(e.Id));
            player.Character.Visited.UnionWith(WaypointCatalog.Visits.PinnedAreas);
            all = [.. player.Character.Waypoints];
            visited = [.. player.Character.Visited];
        }
        CharacterSaves.SetWaypoints(CharacterName(player), all);
        CharacterSaves.SetVisited(CharacterName(player), visited);
        if (added > 0) await SendWaypointList(player, $"/quest_all: {added} waypoint(s)");
        return added;
    }
}
