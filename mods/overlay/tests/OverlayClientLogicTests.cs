using System.Reflection;
using System.Text.Json;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using LocalExile.Mods.Overlay;
using LocalExile.Mods.Overlay.Client;
using Xunit;

namespace Overlay.Tests;

/// <summary>
/// The overlay's rules that need neither a game nor drawing: history, server matching, permissions, pages.
/// </summary>
public sealed class OverlayClientLogicTests
{
    static readonly DateTime Start = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    static ActionRow Row(ActionRowKind kind, uint instance, int ms = 0, bool movement = false,
        string name = "Fireball") =>
        new(Start.AddMilliseconds(ms), kind, ActionSource.ClientEvent) { Instance = instance, Movement = movement,
            Name = name, End = kind == ActionRowKind.Ended ? ActionEnd.Finished : ActionEnd.None };

    static long[] Ids(ActionHistory h) => [.. h.Shown("", moves: true, rejected: true).Select(r => r.Id)];

    [Fact]
    public void History_is_newest_first_and_keeps_only_its_capacity()
    {
        var h = new ActionHistory(3);
        for (uint i = 1; i <= 5; i++) h.Add(Row(ActionRowKind.Started, i));
        Assert.Equal([5, 4, 3], Ids(h));
        Assert.Equal(3, h.Count);
    }

    [Theory]
    [InlineData(-10, new long[] { 4, 3, 5 })]
    [InlineData(25, new long[] { 4, 5, 3 })]
    public void Late_server_row_goes_where_it_belongs_among_the_rows_still_held(int ms, long[] expected)
    {
        var h = new ActionHistory(3);
        for (uint i = 1; i <= 4; i++) h.Add(Row(ActionRowKind.Started, i, ms: (int)i * 10 - 10));
        h.Add(Row(ActionRowKind.Started, 0, ms) with { Source = ActionSource.Server });
        Assert.Equal(expected, Ids(h));
    }

    [Fact]
    public void End_gets_the_time_since_its_own_start_and_only_once()
    {
        var h = new ActionHistory(10);
        h.Add(Row(ActionRowKind.Started, 1, ms: 0));
        h.Add(Row(ActionRowKind.Started, 2, ms: 10));
        Assert.Equal(90, h.Add(Row(ActionRowKind.Ended, 1, ms: 90)).Duration!.Value.TotalMilliseconds);
        Assert.Null(h.Add(Row(ActionRowKind.Ended, 1, ms: 95)).Duration);
        h.Break(Start, "Entered another area");
        // An end after a break cannot belong to a start before it.
        Assert.Null(h.Add(Row(ActionRowKind.Ended, 2, ms: 100)).Duration);
    }

    [Fact]
    public void Freeze_holds_the_view_while_rows_arrive_and_resume_shows_them()
    {
        var h = new ActionHistory(3);
        h.Add(Row(ActionRowKind.Started, 1));
        h.Freeze();
        for (uint i = 2; i <= 6; i++) h.Add(Row(ActionRowKind.Started, i));
        Assert.Equal([1], Ids(h));
        Assert.Equal(5, h.NewWhileFrozen);
        h.Resume();
        Assert.Equal([6, 5, 4], Ids(h));
    }

    [Fact]
    public void Clear_empties_a_frozen_view_too_and_recording_goes_on()
    {
        var h = new ActionHistory(3);
        h.Add(Row(ActionRowKind.Started, 1));
        h.Freeze();
        h.Add(Row(ActionRowKind.Started, 2));
        h.Clear();
        Assert.Empty(Ids(h));
        Assert.Equal((0, 0L), (h.Count, h.NewWhileFrozen));
        h.Add(Row(ActionRowKind.Started, 3));
        Assert.Empty(Ids(h));
        Assert.Equal(1, h.NewWhileFrozen);
        h.Resume();
        Assert.Equal([3], Ids(h));
    }

    [Fact]
    public void Filter_matches_name_and_ids_and_keeps_notes()
    {
        var h = new ActionHistory(10);
        h.Add(Row(ActionRowKind.Started, 1, name: "Fireball") with { SkillId = 0x4000 });
        h.Add(Row(ActionRowKind.Started, 2, movement: true, name: "Move"));
        h.Add(Row(ActionRowKind.Rejected, 3, name: "Leap Slam"));
        h.Break(Start, "You died");
        Assert.Equal(["You died", "Fireball"], h.Shown("fire", true, true).Select(r => r.Name));
        Assert.Equal(["You died", "Fireball"], h.Shown("4000", true, true).Select(r => r.Name));
        Assert.Equal(["You died", "Fireball"], h.Shown("", moves: false, rejected: false).Select(r => r.Name));
    }

    static OverlayActionResp Reply(long session, params OverlayServerAction[] events) =>
        new(session, 0, 0, false, events);
    const uint Me = 77;

    [Fact]
    public void Predictive_action_is_matched_by_the_shared_number()
    {
        var s = new ServerActions(10);
        s.Read(Reply(1, new(1, 1000, 1, Me, 0x4000, 5), new(2, 1003, 2, Me, 0x4000, 5)));
        ServerAction a = s.Find(0, Me, 5, 0x4000)!;
        Assert.Equal((3L, false), (a.ReplyMs!.Value, a.RequestInferred));
        Assert.Null(s.Find(0, Me, 5, 0x1234));
        Assert.Null(s.Find(0, Me, 6, 0x4000));
        Assert.Null(s.Find(0, Me + 1, 5, 0x4000));
    }

    [Fact]
    public void Lockstep_request_has_no_number_and_is_marked_as_inferred()
    {
        var s = new ServerActions(10);
        s.Read(Reply(1, new(1, 1000, 1, Me, 0x4000, 0), new(2, 1020, 2, Me, 0x4000, 0x8001),
            new(3, 1300, 2, Me, 0x4000, 0x8002)));
        Assert.True(s.Find(0, Me, 0x8001, 0x4000)!.RequestInferred);
        // One request explains one start only.
        Assert.Equal(0, s.Find(0, Me, 0x8002, 0x4000)!.ReceivedMs);
    }

    [Fact]
    public void An_approach_that_ends_at_once_is_left_out_and_a_real_one_is_not()
    {
        var h = new ActionHistory(10);
        h.Add(Row(ActionRowKind.Started, 1, ms: 0, movement: true));
        h.Add(Row(ActionRowKind.Ended, 1, ms: 0, movement: true) with { End = ActionEnd.HandedOver });
        h.Add(Row(ActionRowKind.Started, 1, ms: 0));
        Assert.Equal([3], Ids(h));
        h.Add(Row(ActionRowKind.Started, 2, ms: 10, movement: true));
        h.Add(Row(ActionRowKind.Ended, 2, ms: 300, movement: true) with { End = ActionEnd.HandedOver });
        Assert.Equal([5, 4, 3], Ids(h));
        Assert.Equal(5, h.Count);
        // LECE counts from one again when recording restarts. Only the one start belongs to the end that was left out.
        h.Clear();
        h.Add(Row(ActionRowKind.Started, 1, ms: 400, movement: true));
        h.Break(Start.AddMilliseconds(500), "Recording started");
        h.Add(Row(ActionRowKind.Started, 1, ms: 600, movement: true));
        h.Add(Row(ActionRowKind.Ended, 1, ms: 600, movement: true) with { End = ActionEnd.HandedOver });
        Assert.Equal([7, 6], Ids(h));
    }

    [Fact]
    public void Only_an_action_that_starts_at_once_took_over()
    {
        var h = new ActionHistory(10);
        ActionRow cut = h.Add(Row(ActionRowKind.Ended, 1, ms: 100) with { End = ActionEnd.Replaced });
        Assert.Equal(ActionEnd.Interrupted, cut.End);
        h.Add(Row(ActionRowKind.Started, 2, ms: 530));
        Assert.Equal(ActionEnd.Interrupted, cut.End);
        cut = h.Add(Row(ActionRowKind.Ended, 2, ms: 600) with { End = ActionEnd.Replaced, NextSkillId = 9 });
        h.Add(Row(ActionRowKind.Started, 3, ms: 600) with { SkillId = 9 });
        Assert.Equal(ActionEnd.Replaced, cut.End);
        // The next step of a held walk is not what was waiting.
        cut = h.Add(Row(ActionRowKind.Ended, 3, ms: 700) with { End = ActionEnd.Replaced, NextSkillId = 9 });
        h.Add(Row(ActionRowKind.Started, 4, ms: 702, movement: true) with { SkillId = 7 });
        Assert.Equal(ActionEnd.Interrupted, cut.End);
        h.Add(Row(ActionRowKind.Started, 5, ms: 703) with { SkillId = 9 });
        Assert.Equal(ActionEnd.Replaced, cut.End);
        // Without the name of what was waiting nothing can be said about who took over.
        cut = h.Add(Row(ActionRowKind.Ended, 5, ms: 800) with { End = ActionEnd.Replaced });
        h.Add(Row(ActionRowKind.Started, 6, ms: 800));
        Assert.Equal(ActionEnd.Interrupted, cut.End);
    }

    [Fact]
    public void A_walk_without_a_pause_is_one_start_and_one_end()
    {
        static ActionRow Walk(ActionRowKind kind, uint instance, int ms, ActionEnd end = ActionEnd.None) =>
            Row(kind, instance, ms, movement: true, "Move") with { End = end };
        var h = new ActionHistory(20);
        h.Add(Walk(ActionRowKind.Started, 1, 0));
        h.Add(Walk(ActionRowKind.Ended, 1, 50, ActionEnd.Replaced));
        h.Add(Walk(ActionRowKind.Started, 2, 50));
        Assert.Equal([1], Ids(h));
        // Against a wall each one ends by itself and the next follows a few frames later.
        h.Add(Walk(ActionRowKind.Ended, 2, 70, ActionEnd.MoveEnded));
        h.Add(Walk(ActionRowKind.Started, 3, 100));
        h.Add(Row(ActionRowKind.Started, 9, 150));
        ActionRow end = h.Add(Walk(ActionRowKind.Ended, 3, 400, ActionEnd.MoveEnded));
        Assert.Equal([7, 6, 1], Ids(h));
        Assert.Equal((400.0, 3, 1u), (end.Duration!.Value.TotalMilliseconds, end.Step, end.Walk));
        Assert.Equal(7, h.Shown("", true, true, steps: true).Count);
        // A walk that starts later is another walk, and so is the approach of another skill.
        h.Add(Walk(ActionRowKind.Started, 4, 500));
        h.Add(Walk(ActionRowKind.Ended, 4, 600, ActionEnd.Replaced));
        h.Add(Walk(ActionRowKind.Started, 5, 600) with { SkillId = 7 });
        Assert.Equal([10, 9, 8, 7, 6, 1], Ids(h));
        // The client counts from 1 again in a new recording. Those rows are not part of an earlier walk.
        h.Break(Start, "Recording started");
        ActionRow later = h.Add(Row(ActionRowKind.Started, 1, 700));
        Assert.Equal((end.Walk, end.Recording + 1), (later.Walk, later.Recording));
        // A held button repeats the walk up to a target too. The skill at its end belongs to it, but not its time.
        h.Add(Walk(ActionRowKind.Started, 7, 800));
        h.Add(Walk(ActionRowKind.Ended, 7, 850, ActionEnd.Replaced));
        h.Add(Walk(ActionRowKind.Started, 8, 850));
        h.Add(Walk(ActionRowKind.Ended, 8, 900, ActionEnd.HandedOver));
        Assert.Equal(7u, h.Add(Row(ActionRowKind.Started, 8, 900)).Walk);
        end = h.Add(Row(ActionRowKind.Ended, 8, 1500));
        Assert.Equal((600.0, 7u), (end.Duration!.Value.TotalMilliseconds, end.Walk));
    }

    [Fact]
    public void Late_server_rows_take_their_place_by_time()
    {
        var h = new ActionHistory(3);
        for (uint i = 1; i <= 4; i++) h.Add(Row(ActionRowKind.Started, i, ms: (int)i * 100));
        h.Add(new(Start.AddMilliseconds(350), ActionRowKind.Started, ActionSource.Server));
        Assert.Equal([4, 5, 3], Ids(h));
        h.Clear();
        h.Add(new(Start, ActionRowKind.Started, ActionSource.Server));
        Assert.Equal([6], Ids(h));
    }

    [Fact]
    public void Instant_skill_shows_whether_the_server_used_it()
    {
        var a = new ServerActions(10);
        a.Read(Reply(7, new(1, 1000, 4, 77, 0x105, 0), new(2, 1025, 5, 77, 0x105, 0), new(3, 1600, 4, 77, 0x105, 0)));
        Assert.Equal(["used in ~25 ms", "got it, not used"], a.NewInstants.Select(i => i.Action.Label(zh: false)));
        // The use can come with the next reply, and is not a new row then.
        a.Read(Reply(7, new OverlayServerAction(4, 1620, 5, 77, 0x105, 0)));
        Assert.Empty(a.NewInstants);
        // The client repeats the request while the key is down. That is one use, timed from the first.
        a.Read(Reply(7, new(5, 5000, 4, 77, 0x105, 0), new(6, 5038, 4, 77, 0x105, 0), new(7, 5041, 5, 77, 0x105, 0)));
        ServerAction once = Assert.Single(a.NewInstants).Action;
        Assert.Equal((2, "used in ~41 ms"), (once.Requests, once.Label(zh: false)));
    }

    [Fact]
    public void A_held_instant_skill_gets_a_new_row_after_clearing()
    {
        var a = new ServerActions(10);
        a.Read(Reply(7, new OverlayServerAction(1, 1000, 4, Me, 0x105, 0)));
        // Cleared at 1050, while the key is still down and a request from before is on its way.
        a.Read(Reply(7, new(2, 1040, 4, Me, 0x105, 0), new(3, 1080, 4, Me, 0x105, 0), new(4, 1120, 4, Me, 0x105, 0),
            new(5, 1130, 5, Me, 0x105, 0)), instantsFromMs: 1050);
        ServerAction after = Assert.Single(a.NewInstants).Action;
        Assert.Equal((2, "used in ~50 ms"), (after.Requests, after.Label(zh: false)));
        // A use alone is no row: its request was cleared.
        a.Read(Reply(7, new OverlayServerAction(6, 2000, 4, Me, 0x105, 0)), 1050);
        a.Read(Reply(7, new OverlayServerAction(7, 2030, 5, Me, 0x105, 0)), 2010);
        Assert.Empty(a.NewInstants);
        // The time of the clearing is only known to within the connection's delay.
        a.Read(Reply(7, new OverlayServerAction(8, 3000, 4, Me, 0x105, 0)), 2010);
        a.ForgetInstants();
        a.Read(Reply(7, new OverlayServerAction(9, 3040, 4, Me, 0x105, 0)), 2990);
        Assert.Single(a.NewInstants);
    }

    [Fact]
    public void A_channel_held_for_minutes_keeps_its_start()
    {
        var s = new ServerActions(10);
        s.Read(Reply(1, new(1, 1000, 1, Me, 0x4000, 5), new(2, 1003, 2, Me, 0x4000, 5)));
        s.Read(Reply(1, new OverlayServerAction(3, 901_000, 3, Me, 0, 5)));
        ServerAction held = s.Find(0, Me, 5, 0x4000)!;
        Assert.Equal((3L, 901_000L), (held.ReplyMs!.Value, held.ChannelEndedMs));
        s.Read(Reply(1, new OverlayServerAction(4, 2_000_000, 2, Me, 0x4001, 5)));
        Assert.Equal(0, s.Find(0, Me, 5, 0x4001)!.ReceivedMs);
    }

    [Fact]
    public void Repeated_and_restarted_replies_are_told_apart()
    {
        var s = new ServerActions(10);
        Assert.Equal(0, s.Read(Reply(1, new OverlayServerAction(1, 1000, 1, Me, 1, 5))));
        Assert.Equal(0, s.Read(Reply(1, new OverlayServerAction(1, 9999, 1, Me, 1, 5))));
        Assert.Equal(1000, s.Find(0, Me, 5, 1)!.ReceivedMs);
        Assert.Null(s.Read(Reply(2, new OverlayServerAction(1, 2000, 1, Me, 1, 6))));
        Assert.NotNull(s.Find(0, Me, 6, 1));
    }

    [Fact]
    public void Numbers_start_over_in_the_next_area()
    {
        var s = new ServerActions(10);
        s.Read(Reply(1, new OverlayServerAction(1, 1000, 2, Me, 1, 5)));
        s.NewArea(1);
        Assert.Null(s.Find(1, Me, 5, 1));
        Assert.NotNull(s.Find(0, Me, 5, 1));
    }

    [Fact]
    public void Answers_that_were_still_on_their_way_belong_to_the_area_before()
    {
        var s = new ServerActions(10);
        s.Read(Reply(1, new OverlayServerAction(1, 1000, 1, Me, 1, 0, Stay: 4)) with { Stay = 4 });
        s.NewArea(1);
        s.Read(Reply(1, new(2, 1030, 2, Me, 1, 0x8005, Stay: 4),
            new(3, 9000, 2, Me, 1, 0x8001, Stay: 5)) with { Stay = 5 });
        Assert.Equal(30, s.Find(0, Me, 0x8005, 1)!.ReplyMs);
        Assert.Null(s.Find(1, Me, 0x8005, 1));
        Assert.NotNull(s.Find(1, Me, 0x8001, 1));
        // A reply can overtake the client's own area change. The next one puts the stay right.
        s.Read(Reply(1) with { Stay = 8 });
        s.NewArea(2);
        s.Read(Reply(1, new OverlayServerAction(4, 9050, 2, Me, 1, 0x8002, Stay: 8)) with { Stay = 8 });
        Assert.NotNull(s.Find(2, Me, 0x8002, 1));
        // Nothing was recorded for a stay that never got an answer.
        s.Read(Reply(1, new OverlayServerAction(5, 9100, 2, Me, 1, 0x8009, Stay: 6)) with { Stay = 7 });
        Assert.Null(s.Find(2, Me, 0x8009, 1));
    }

    [Fact]
    public void Server_actions_stay_bounded()
    {
        var s = new ServerActions(10);
        for (int i = 1; i <= 50; i++) s.Read(Reply(1, new OverlayServerAction(i, i, 2, Me, 1, (ushort)i)));
        Assert.Null(s.Find(0, Me, 40, 1));
        Assert.NotNull(s.Find(0, Me, 41, 1));
    }

    static OverlayHelloAck Hello(bool gm = true, bool account = true, string? overlay = "1.2.0", bool timing = true) =>
        new("server", gm, true, true, true, true, 200, account, "tester", 1, null, overlay, timing);

    static LinkState After(BridgeLink link, long from, long until)
    {
        for (long t = from; t <= until; t += 100) link.WantsHello(t, inGame: true);
        return link.State;
    }

    [Fact]
    public void A_server_that_never_answers_counts_as_having_no_overlay_and_only_then_allows_chat()
    {
        var link = new BridgeLink();
        Assert.Equal(LinkState.NotInGame, link.State);
        Assert.Equal(LinkState.Waiting, After(link, 0, 5000));
        Assert.False(Access.For(Need.Commands, link.State, link.Hello).Ok);
        Assert.Equal(LinkState.NoServerHalf, After(link, 5100, 9000));
        Assert.True(Access.For(Need.Commands, link.State, link.Hello).Ok);
        Assert.False(Access.For(Need.Gm, link.State, link.Hello).Ok);
        Assert.False(Access.For(Need.Travel, link.State, link.Hello).Ok);
        // The next area of the same server needs no new wait. Another server does.
        link.AreaLeft();
        Assert.Equal(LinkState.NoServerHalf, After(link, 9100, 9200));
        link.Disconnected();
        Assert.Equal(LinkState.Waiting, After(link, 9300, 9400));
    }

    [Fact]
    public void Hellos_that_could_not_be_sent_say_nothing_about_the_server()
    {
        var link = new BridgeLink();
        for (long t = 0; t <= 60_000; t += 100)
            if (link.WantsHello(t, inGame: true)) link.HelloNotSent();
        Assert.Equal(LinkState.Waiting, link.State);
    }

    [Fact]
    public void Silence_after_an_answer_never_opens_the_chat_route()
    {
        var link = new BridgeLink();
        link.WantsHello(0, true);
        link.Answered(Hello(gm: false), 50);
        link.AreaEntered();
        Assert.False(Access.For(Need.Commands, link.State, link.Hello).Ok);
        link.WantsHello(500, true);
        for (int i = 0; i < BridgeLink.PollsBeforeSilent; i++) link.Polled();
        // One slow command must not look like a dead server.
        Assert.Equal(LinkState.Connected, After(link, 600, 500 + BridgeLink.SilentAfterMs - 100));
        Assert.Equal(LinkState.NotResponding, After(link, 4000, 4000));
        link.Retry();
        Assert.Equal(LinkState.NotResponding, After(link, 5000, 60_000));
        Assert.False(Access.For(Need.Commands, link.State, link.Hello).Ok);
        link.Heard();
        link.AreaLeft();
        Assert.Null(link.Hello);
        Assert.Equal(LinkState.NotResponding, After(link, 61_000, 120_000));
        // Another server may really have no overlay.
        link.Disconnected();
        Assert.Equal(LinkState.NoServerHalf, After(link, 121_000, 140_000));
    }

    [Fact]
    public void Any_message_from_the_overlay_closes_the_chat_route()
    {
        var link = new BridgeLink();
        Assert.Equal(LinkState.NoServerHalf, After(link, 0, 9000));
        link.AreaEntered();
        link.AreaLeft();
        link.Heard();
        Assert.Equal(LinkState.NotResponding, After(link, 9100, 60_000));
        Assert.False(Access.For(Need.Commands, link.State, link.Hello).Ok);
    }

    [Fact]
    public void Permissions_end_with_the_area_unless_the_next_one_already_answered()
    {
        var link = new BridgeLink();
        link.WantsHello(0, true);
        link.Answered(Hello(), 10);
        link.AreaEntered();
        link.AreaLeft();
        Assert.Null(link.Hello);

        link.WantsHello(100_000, true);
        link.Answered(Hello(), 100_010);
        link.AreaEntered();
        // Nobody asked for this one, so it is the next area greeting early.
        link.Answered(Hello(gm: false), 200_000);
        link.AreaLeft();
        Assert.False(link.Hello!.AllowGmActions);
    }

    [Fact]
    public void Denied_accounts_and_settings_close_every_need_with_a_reason()
    {
        foreach (Need need in Enum.GetValues<Need>())
        {
            Access denied = Access.For(need, LinkState.Connected, Hello(account: false));
            Assert.Equal(need is Need.None or Need.Server, denied.Ok);
            Assert.Equal(denied.Ok, denied.Reason.Length == 0);
        }
        Assert.Contains("allowGmActions", Access.For(Need.Commands, LinkState.Connected, Hello(gm: false)).Reason);
        Assert.True(Access.For(Need.Travel, LinkState.Connected, Hello(gm: false)).Ok);
    }

    [Fact]
    public void Older_server_overlays_still_connect_but_offer_no_action_times()
    {
        // What overlay 1.1.4 sends: none of the fields added since.
        OverlayHelloAck old = JsonSerializer.Deserialize<OverlayHelloAck>("""
            {"serverVersion":"0.10.0-beta","allowGmActions":true,"allowWorldTravel":true,"allowCharacterEdits":true,
             "allowMinimapTeleport":true,"allowPacketCounters":true,"syncIntervalMs":200,"accountAllowed":true,
             "accountName":"","totalAreas":1}
            """, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Null(old.OverlayVersion);
        Assert.True(Access.For(Need.Commands, LinkState.Connected, old).Ok);
        Access timing = Access.For(Need.ActionTiming, LinkState.Connected, old);
        Assert.False(timing.Ok);
        Assert.Contains("1.2.0", timing.Reason);
    }

    static readonly PageDef[] Pages =
    [
        new("status", "Status", "PLAY"), new("player", "Player", "PLAY"),
        new("player.overview", "Overview", "PLAY", Parent: "player"),
        new("player.actions", "Actions", "PLAY", Parent: "player"),
        new("debug", "Debug", "DEBUG"), new("help", "Help", "DEBUG", Parent: "debug"),
        new("console", "Console", "DEBUG", Parent: "debug"),
        new("log", "Log", "FOOTER"),
    ];

    [Theory]
    [InlineData("player", "player.overview")]
    [InlineData(" CONSOLE ", "console")]
    [InlineData("status", "status")]
    [InlineData("MOD:Loot", "mod:Loot")]
    [InlineData("mod:", null)]
    [InlineData("nope", null)]
    public void Page_ids_from_automation_resolve(string asked, string? page) =>
        Assert.Equal(page, PageNav.Resolve(Pages, asked, new Dictionary<string, string>()));

    [Fact]
    public void An_entry_reopens_its_last_subtab_and_ignores_an_unknown_one()
    {
        Assert.Equal("player.actions",
            PageNav.Resolve(Pages, "player", new Dictionary<string, string> { ["player"] = "player.actions" }));
        Assert.Equal("player.overview",
            PageNav.Resolve(Pages, "player", new Dictionary<string, string> { ["player"] = "gone" }));
    }

    [Fact]
    public void Cycling_goes_round_the_subtabs_or_down_the_sidebar()
    {
        var last = new Dictionary<string, string>();
        Assert.Equal("console", PageNav.Cycle(Pages, [], "help", 1, last));
        Assert.Equal("help", PageNav.Cycle(Pages, [], "console", 1, last));
        Assert.Equal("log", PageNav.Cycle(Pages, [], "status", -1, last));
        Assert.Equal("player.overview", PageNav.Cycle(Pages, ["mod:x"], "status", 1, last));
        Assert.Equal("help", PageNav.Cycle(Pages, ["mod:x"], "mod:x", 1, last));
    }

    [Fact]
    public void A_difference_counts_only_after_both_values_stood_still()
    {
        var v = new ComparedValue();
        v.Update("10, 10", "9, 9", same: false, fresh: true, nowMs: 0);
        Assert.Equal(Agreement.Settling, v.Result);
        v.Update("11, 10", "9, 9", same: false, fresh: true, nowMs: 900);
        v.Update("11, 10", "9, 9", same: false, fresh: true, nowMs: 1500);
        Assert.Equal(Agreement.Settling, v.Result);
        v.Update("11, 10", "9, 9", same: false, fresh: true, nowMs: 1900);
        Assert.Equal(Agreement.Differs, v.Result);
        v.Update("11, 10", "9, 9", same: false, fresh: false, nowMs: 2000);
        Assert.Equal(Agreement.Stale, v.Result);
        v.Update("11, 10", null, same: false, fresh: true, nowMs: 2100);
        Assert.Equal(("-", Agreement.Unknown), (v.Server, v.Result));
    }

    /// <summary>Stands in for LECE's large interfaces: every call goes to the one function given.</summary>
    class Fake : DispatchProxy
    {
        Func<string, object?> _answer = _ => null;

        public static T Of<T>(Func<string, object?> answer) where T : class
        {
            T fake = Create<T, Fake>();
            ((Fake)(object)fake)._answer = answer;
            return fake;
        }

        protected override object? Invoke(MethodInfo? method, object?[]? args) => _answer(method!.Name);
    }

    [Fact]
    public void Action_names_are_kept_only_when_the_whole_table_was_read()
    {
        static IDatRow Row(int hash, string id) =>
            Fake.Of<IDatRow>(call => call == nameof(IDatRow.GetInt32) ? hash : id);
        static Dictionary<ushort, string>? Read(params IDatRow[] rows) =>
            ActionNames.ReadTypes(Fake.Of<IDatTableService>(_ => Fake.Of<IDatTable>(_ => rows)));

        Assert.Null(ActionNames.ReadTypes(NullDatTableService.Instance));
        Assert.Null(ActionNames.ReadTypes(Fake.Of<IDatTableService>(_ => throw new IOException())));
        Assert.Null(Read());
        Assert.Null(Read(Row(0xB188, "Melee"), Fake.Of<IDatRow>(_ => throw new IOException())));
        Assert.Equal("Melee", Read(Row(0xB188, "Melee"), Row(0xB188, "Other"))![0xB188]);
    }

    static ActorSkillInfo Skill(ushort id, string name, ushort type = 0) =>
        new(id, type, name, 0, 0, 0, 0, 0, 0, 0, 0, false, false);

    [Fact]
    public async Task Sampled_actions_follow_a_changed_gem_and_keep_their_order()
    {
        ActorSkillInfo[] skills = [Skill(0x4000, "Arc", 10), Skill(1, "Move", 20)];
        var state = new ActorStateInfo(77, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        IPlayerService player = Fake.Of<IPlayerService>(call => call == nameof(IPlayerService.GetSkills) ? skills
            : call == nameof(IPlayerService.GetActorState) ? state : call.StartsWith("get_") ? false : null);
        IGameLifecycle lifecycle = Fake.Of<IGameLifecycle>(_ => 1L);
        IGameServices game = Fake.Of<IGameServices>(call =>
            call == $"get_{nameof(IGameServices.Player)}" ? player
            : call == $"get_{nameof(IGameServices.DatTables)}" ? NullDatTableService.Instance
            : call == $"get_{nameof(IGameServices.Lifecycle)}" ? lifecycle : null);
        var h = new ActionHistory(20);
        var capture = new ActionCapture(Fake.Of<IClientContext>(_ => game), h);
        void Look(ushort main, ushort walk, ushort number)
        {
            state = state with { Flags = (byte)(main != 0 ? 2 : 0), CurrentSkillId = main, QueuedSkillId = walk,
                CurrentActionSeq = number };
            capture.Frame();
        }

        capture.Start();
        Look(0, 20, 0);
        Look(10, 0, 1);
        Look(10, 0, 2);
        skills = [Skill(0x4002, "Arc of Surging", 10)];
        await Task.Delay(1100); // The stand-in has no name table, so the skills are read once a second.
        Look(0, 0, 0);
        Look(10, 0, 3);
        Assert.Equal([(ActionRowKind.Started, "Move"), (ActionRowKind.Ended, "Move"), (ActionRowKind.Started, "Arc"),
            (ActionRowKind.Ended, "Arc"), (ActionRowKind.Started, "Arc"), (ActionRowKind.Ended, "Arc"),
            (ActionRowKind.Started, "Arc of Surging")],
            h.NewestFirst().Reverse().Where(r => r.Kind != ActionRowKind.Note).Select(r => (r.Kind, r.Name)));
    }

    [Fact]
    public async Task Skills_show_their_internal_name_only_until_every_name_can_be_read()
    {
        bool readable = false;
        ActorSkillInfo[] skills = [Skill(0x4000, "Melee"), Skill(0x4001, "Fireball")];

        // The given call works that many times before it fails, so that a read can also stop after the first skill.
        ActionNames NamesFailingAt(string failing, int works)
        {
            object? Answer(string call, object? answer) =>
                readable || call != failing || works-- > 0 ? answer : throw new IOException();
            IDatRow row = Fake.Of<IDatRow>(call => Answer(call, "Shown"));
            IDatTable table = Fake.Of<IDatTable>(call =>
                call == $"get_{nameof(IDatTable.RowCount)}" ? 1 : Answer(call, row));
            IDatTableService tables = Fake.Of<IDatTableService>(call => Answer(call, table));
            IPlayerService player = Fake.Of<IPlayerService>(_ => skills);
            IGameServices game = Fake.Of<IGameServices>(call =>
                call == $"get_{nameof(IGameServices.DatTables)}" ? tables : player);
            return new(Fake.Of<IClientContext>(_ => game));
        }

        ActionNames[] all =
        [
            NamesFailingAt(nameof(IDatTableService.GetTable), 0),
            NamesFailingAt(nameof(IDatTable.FindById), 1),
            NamesFailingAt(nameof(IDatRow.GetString), 1),
        ];
        Assert.All(all, names => Assert.Equal(("Melee", "Fireball"), (names.Of(0x4000, 0), names.Of(0x4001, 0))));
        readable = true;
        await Task.Delay(1100); // The table is asked for once a second at most.
        Assert.All(all, names => Assert.Equal(("Shown", "Shown"), (names.Of(0x4000, 0), names.Of(0x4001, 0))));
    }
}
