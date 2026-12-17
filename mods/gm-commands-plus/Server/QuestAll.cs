using GameServer.Core;
using GameServer.Core.Protocol.Instance;

/// <summary>
/// /quest_all: every story and side quest of Acts 1 to 10 and the epilogue completed at once, as a character that played
/// the whole campaign has them, then the league NPCs' quests (Strange Growths, Einhar's, Niko's, Kingsmarch's, ...: what
/// unlocks anointing, the Menagerie, the Mine and the other league areas) and the endgame's, and every waypoint
/// activated. The quest rewards that come from flags follow on their own: the passive, refund and ascendancy points of
/// the quest books, the bandit's reward and the resistance penalties. <c>campaign</c> leaves out the league and endgame
/// quests.
/// </summary>
static class QuestAll
{
    internal const string Usage = "/quest_all [kill|alira|oak|kraityn] [campaign] (dev: complete every story and side quest of Acts 1-10 and the " +
        "epilogue, with the bandit choice (default kill all three), the league NPCs' and the endgame's quests (campaign: not those), and " +
        "activate every waypoint; saved. Trials of Ascendancy: /trials on)";

    // Quest.Type: 0 story, 1 side quest, 4 the league NPCs' quests (Strange Growths, Einhar's Hunt, ...), 5 the hideout's
    // (2 the Labyrinth's trials and 3 the masters' missions and Heist contracts are left out).
    static readonly int[] CampaignTypes = [0, 1];
    static readonly int[] LeagueTypes = [4, 5];
    const int LastAct = 11;

    // The bandits' own quests: a2q1 Kraityn, a2q2 Alira, a2q3 Oak (each completes with its reward when that lord is helped)
    // and a2q7 Eramir's (completes with his reward when all three are killed). Only the chosen one is completed.
    static readonly string[] BanditQuests = ["a2q1", "a2q2", "a2q3", "a2q7"];
    const string EramirReward = "a2q7-QuestRewardTaken";

    internal static async Task Run(Player player, string[] args)
    {
        bool campaignOnly = args.Any(a => a.Equals("campaign", StringComparison.OrdinalIgnoreCase));
        args = [.. args.Where(a => !a.Equals("campaign", StringComparison.OrdinalIgnoreCase))];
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
        var league = campaignOnly ? [] : LeagueQuests();
        var flags = CompletionFlags(quests.Concat(league)).Where(f => !conflicting.Contains(f)).Concat(bandit).Distinct().ToList();
        // The World panel's league pins (SpecialMapPins: the Mine Encampment, the Forbidden Sanctum, the Rogue Harbour, the
        // Monastery of the Keepers, ...) each show with a league quest flag (__col2), the Synthesis pin with a quest flag too.
        if (!campaignOnly) flags = [.. flags.Concat(PinQuestFlags()).Distinct()];

        int before = player.Character.QuestFlagsSnapshot().Count;
        await SetQuestFlags(player, flags);
        int added = player.Character.QuestFlagsSnapshot().Count - before;
        // Most league quests complete with league quest flags (the account's, in the character's league), not quest flags.
        // (The Spirit Flame, Act 1's Deepwater quest, is a story quest that completes with one too.)
        // The hideout's NPCs that come with a league quest flag (Niko, Kirac, Lilly, Einhar, Faustus, Eagon).
        var hideoutFlags = campaignOnly ? [] : NpcCatalog.HideoutNpcs.Select(n => n.RequiredLeagueFlag).OfType<int>();
        // A flag the character has only in memory (the Atlas module puts some there) is saved too: the account's saved
        // flags are what the next login reads, and the map device's locked cells are worked out from them.
        var savedLeagueFlags = PersonalStashOf(player).LeagueQuestFlags.ToHashSet();
        // The map device's 5th and 6th slots (the last two scarab slots), red until these are set.
        int[] deviceFlags = campaignOnly ? [] : [Quests.League.Unlocked5thMapDeviceSlot, Quests.League.Unlocked6thMapDeviceSlot];
        var leagueFlags = LeagueCompletionFlags(quests.Concat(league)).Concat(campaignOnly ? [] : PinLeagueFlags()).Concat(hideoutFlags).Concat(deviceFlags).Distinct()
            .Where(f => !player.Character.LeagueQuestFlags.Contains(f) || !savedLeagueFlags.Contains(f)).ToList();
        if (leagueFlags.Count > 0) await SetLeagueQuestFlags(player, leagueFlags);
        int invited = campaignOnly ? 0 : InviteHideoutNpcs(player);
        int waypoints = await ActivateAllWaypoints(player);
        // The Atlas: every map completed with its bonus (the Atlas module's /atlas_complete all, which also gives the
        // passive points), and the Voidstones not yet socketed into the inventory, to click into the Atlas's sockets.
        string atlas = campaignOnly ? "" : await CompleteAtlas(player);
        bool Done(string q) => states.Complete(q, player.Character.HasQuestFlag, player.Character.LeagueQuestFlags.Contains);
        int done = quests.Count(Done);
        int leagueDone = league.Count(Done);
        // What still does not count as complete, for the log: quests whose "complete" row the flags cannot meet (one that
        // needs another bandit's reward, or a flag the visit to a town clears).
        if (quests.Concat(league).Where(q => !Done(q)).ToList() is { Count: > 0 } open)
            Console.WriteLine($"[gm-commands-plus] /quest_all not complete: {string.Join(", ", open.Select(q => $"{q} ({states.Name(q)})"))}");
        await player.Commands!.Reply($"/quest_all ({choice}): {added} quest flag(s) added; {done} of {quests.Count} campaign quests complete " +
            $"besides the bandits" + (campaignOnly ? "" : $", {leagueDone} of {league.Count} league and endgame quests ({leagueFlags.Count} league flag(s) added)") +
            $"; {waypoints} waypoint(s) activated." + (campaignOnly ? "" : $" Hideout: every NPC invited ({invited} new).") + $"{atlas} Re-enter the area or relog to refresh NPCs and the quest log.");
    }

    // Every Atlas map completed (the Atlas module's own command), and each Voidstone that is neither socketed nor in the
    // inventory put into the inventory: socketing one (a click with the Atlas open) is the Atlas module's, which sets its
    // quest and league flags as for a Voidstone a pinnacle boss dropped.
    static async Task<string> CompleteAtlas(Player player)
    {
        bool maps = await Commands(player).RunAsync("/atlas_complete all");
        int socketed = SocketedVoidstoneMask(player);
        var catalog = ItemsFor(player);
        var inventory = ItemsOf(player);
        byte main = PlayerInventories.MainInventory;
        var held = inventory.Items(main).Select(i => catalog.ByHash(i.Item.TypeHash)?.Id).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var added = new List<InventoryItem>();
        int already = 0, noRoom = 0;
        foreach (var stone in MapBossFights.Current.Stones.OrderBy(s => s.Slot))
        {
            if (stone.Slot is >= 0 and < 4 && (socketed & (1 << stone.Slot)) != 0) { already++; continue; }
            if (held.Contains(stone.ItemId) || catalog.Find(stone.ItemId) is not { } type) continue;
            if (inventory.FreeCell(main, type.Width, type.Height, ShapeOf) is not { } cell) { noRoom++; continue; }
            added.Add(inventory.Put(main, new InventoryItem(inventory.NewItemId(), cell.X, cell.Y, ItemCatalog.Create(type))));
        }
        if (added.Count > 0)
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(main), inventory.NextRevision(main), [], added),
                $"0x00bf inventory: /quest_all, {added.Count} Voidstone(s)");
        return (maps ? " Atlas: every map completed." : " Atlas: /atlas_complete is not loaded, so the maps were left.")
            + (added.Count > 0 ? $" {added.Count} Voidstone(s) in your inventory: open the Atlas and click each to socket it." : "")
            + (already > 0 && added.Count == 0 && noRoom == 0 ? $" {already} Voidstone(s) already socketed." : "")
            + (noRoom > 0 ? $" {noRoom} Voidstone(s) found no room in the inventory." : "");
    }

    // The quests of Acts 1 to 10 and the epilogue (Quest.Act 1-11) that are story or side quests.
    static List<string> CampaignQuests() =>
        [.. ClientTables.Table("Quest")
            .Where(r => r.Int("Act") is >= 1 and <= LastAct && CampaignTypes.Contains(r.Int("Type")))
            .Select(r => r.Text("Id") ?? "").Where(id => id.Length > 0)];

    // The league NPCs' and the hideout's quests (Quest.Type 4 and 5, any act) and the endgame's story (Type 0 after the
    // epilogue: the Atlas, the Maven, the Elder, the Searing Exarch, the Eater of Worlds, ...).
    static List<string> LeagueQuests() =>
        [.. ClientTables.Table("Quest")
            .Where(r => LeagueTypes.Contains(r.Int("Type")) || r.Int("Type") == 0 && r.Int("Act") > LastAct)
            .Select(r => r.Text("Id") ?? "").Where(id => id.Length > 0)];

    /// <summary>The flags that make these quests complete: each quest's QuestStates "complete" row (Order 0) FlagsPresent,
    /// and for a <c>Visited-&lt;area&gt;</c> among them that area's WorldAreas EndQuestFlags (the gate the visit needed), as
    /// GM Commands' /quest_preset does.</summary>
    static List<string> CompletionFlags(IEnumerable<string> quests)
    {
        var states = QuestStates.Default;
        var flags = new List<string>();
        foreach (string quest in quests)
            if (CompleteState(quest) is { } done)
                foreach (string flag in done.Present)
                {
                    flags.Add(flag);
                    if (AreaGates.Value.TryGetValue(flag, out var gate)) flags.AddRange(gate);
                }
        return [.. flags.Distinct()];
    }

    // Every NPC the hideout can hold invited (the league stash's "Invite to Hideout" list), as when each was met and invited:
    // the masters and league NPCs (Alva, Jun, Tujen, Gwennen, Rog, Dannig, Cassia, Tane, ...) and the flagged ones, which
    // an invitation shows as well. Returns how many were new.
    static int InviteHideoutNpcs(Player player)
    {
        var stash = PersonalStashOf(player);
        return NpcCatalog.HideoutNpcs.Count(n => stash.InviteHideoutNpc(n.Id));
    }

    // The league quest flags the World panel's league pins show with (SpecialMapPins __col2, 1-based as the account's).
    static IEnumerable<int> PinLeagueFlags() =>
        ClientTables.TableOrEmpty("SpecialMapPins").Select(r => r.Has("__col2") ? r.IntOrNull("__col2") ?? 0 : 0).Where(f => f > 0).Distinct();

    // The quest flags a pin also needs (SpecialMapPins QuestFlag, a QuestFlags row: the Synthesis pin's).
    static IEnumerable<string> PinQuestFlags()
    {
        if (!ClientTables.Has("QuestFlags")) return [];
        string[] names = [.. ClientTables.Table("QuestFlags").Select(r => r.TextOrNull("Id") ?? "")];
        return ClientTables.TableOrEmpty("SpecialMapPins").Select(r => r.Has("QuestFlag") ? r.IntOrNull("QuestFlag") : null)
            .OfType<int>().Where(i => i >= 0 && i < names.Length && names[i].Length > 0).Select(i => names[i]).Distinct();
    }

    // A quest's "complete" row (Order 0) needing the fewest flags.
    static QuestStates.State? CompleteState(string quest) =>
        QuestStates.Default.Of(quest).Where(s => s.Order == 0).OrderBy(s => s.Present.Count + s.LeaguePresent.Count).FirstOrDefault();

    // The league quest flags (1-based, QuestStates.__col13) that make these quests complete.
    static List<int> LeagueCompletionFlags(IEnumerable<string> quests) =>
        [.. quests.Select(CompleteState).OfType<QuestStates.State>().SelectMany(s => s.LeaguePresent).Where(f => f > 0).Distinct()];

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
