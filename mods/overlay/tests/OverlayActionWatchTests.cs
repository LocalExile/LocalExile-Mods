using GameServer.Core.Protocol.Instance;
using LocalExile.Mods.Overlay;
using Xunit;

namespace GameServer.Gateway.Tests;

/// <summary>
/// The server half's action records. Compile with Server/ActionWatch.cs and OverlayContract.cs beside
/// GameServer.Gateway.
/// </summary>
public sealed class OverlayActionWatchTests
{
    [Theory]
    [InlineData(0, 0, 0, 0, null)]
    [InlineData(100, 190, 63, -64, null)]
    [InlineData(-8192, 8191, 8192, -8193, 0x1234u)]
    [InlineData(1 << 21, -(1 << 28), int.MaxValue, int.MinValue, 0xffffffffu)]
    public void Start_message_reads_back_as_the_server_wrote_it(int x, int y, int aimX, int aimY, uint? target)
    {
        byte[] start = InstanceProtocol.ActionStarted(77, x, y, aimX, aimY, 0x4000, 0x8001, 0x10, target);
        // The server can put the next message behind it in the same array.
        byte[] followed = [.. start, .. InstanceProtocol.ActionEnded(77)];
        foreach (byte[] message in new[] { start, followed })
        {
            Assert.True(ActionWatch.TryReadStart(message, out var read));
            Assert.Equal(((ushort)0x4000, (ushort)0x8001, target ?? 0, aimX, aimY), read);
        }
        for (int length = 0; length < start.Length; length++)
            Assert.False(ActionWatch.TryReadStart(start.AsSpan(0, length), out _));
    }

    [Fact]
    public void Reading_continues_after_the_last_order_and_counts_what_was_overwritten()
    {
        var log = new ActionWatch.Log(session: 1, askedAtMs: 0);
        void Add(int count) { for (int i = 0; i < count; i++) log.Add(new(0, i, ActionWatch.Started, 77, 0x4000, 1)); }

        Assert.Equal((0L, false, 0), Shape(log.Read(0)));
        Add(3);
        Assert.Equal([1L, 2L, 3L], log.Read(0).Events.Select(e => e.Order));
        Assert.Equal([3L], log.Read(2).Events.Select(e => e.Order));
        Assert.Empty(log.Read(3).Events);
        // The client sends the order, so it can be anything.
        Assert.Equal((0L, false, 0), Shape(log.Read(999)));
        Assert.Equal((0L, false, 0), Shape(log.Read(long.MaxValue)));
        Assert.Equal((0L, false, 3), Shape(log.Read(long.MinValue)));

        Add(ActionWatch.Capacity);
        var read = log.Read(1);
        Assert.Equal((2L, true, ActionWatch.MaxPerReply), Shape(read));
        long last = read.Events[^1].Order;
        Assert.Equal(last + 1, log.Read(last).Events[0].Order);
        Assert.Equal(0, log.Read(last).Lost);
    }

    [Fact]
    public void Only_the_asking_players_own_actions_are_recorded()
    {
        var me = new Player(new AreaLayout(1, "1_1_town", 64, 64, 32, 32, (_, _) => true, []), 1, 1);
        me.Character.Id = Guid.NewGuid();
        var watch = new ActionWatch();
        void Send(uint id, ushort sequence)
        {
            watch.OnOutgoing(me, InstanceProtocol.ActionStarted(id, 1, 2, 3, 4, 0x4000, sequence, 0));
            watch.OnOutgoing(me, InstanceProtocol.ChannelFinished(id, sequence));
            watch.OnOutgoing(me, InstanceProtocol.InstantAction(id, 0x4001, 3, 4));
        }

        Send(me.Id, 1);
        OverlayActionResp first = watch.Answer(me, 0, 0)!;
        Assert.Empty(first.Events);
        Send(me.Id + 1, 2);
        Send(me.Id, 3);
        Assert.Equal(
            [
                (ActionWatch.Started, 0x4000, 3), (ActionWatch.ChannelEnded, 0, 3),
                (ActionWatch.InstantUsed, 0x4001, 0),
            ],
            watch.Answer(me, first.Session, 0)!.Events.Select(e => (e.Kind, (int)e.SkillId, (int)e.Sequence)));
        watch.Forget(me);
        Send(me.Id, 4);
        Assert.Empty(watch.Answer(me, first.Session, 0)!.Events);
    }

    static (long, bool, int) Shape((long Lost, bool More, List<OverlayServerAction> Events) read) =>
        (read.Lost, read.More, read.Events.Count);
}
