using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Prestige.Client;

public sealed class PrestigeClientMod : IClientMod
{
    public sealed record RankReply(long RequestId, int Rank, bool Shimmer = false);

    volatile IClientContext? context;
    volatile PrestigePanel? panel;
    long currentRequest;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (this.context is not null) Unload();
        this.context = context;
        PrestigeClientLang.Init(context);
        panel = new PrestigePanel(context);
        panel.Install();
        context.TrackDisposable(context.Net.On<RankReply>(reply =>
            context.Scheduler.RunOnGameThread(() =>
            {
                if (reply.RequestId > 0 && reply.RequestId == Volatile.Read(ref currentRequest) && reply.Rank >= 0)
                    panel?.SetRank(reply.Rank, reply.Shimmer);
            }), "RankReply"));
        var lifecycle = context.Game.Lifecycle;
        lifecycle.AreaEntered += Entered;
        lifecycle.AreaLeft += Leave;
        lifecycle.Disconnected += Leave;
        if (!string.IsNullOrEmpty(lifecycle.CurrentAreaId)) RequestRank();
    }

    void Entered(AreaEventArgs _) => RequestRank();

    void RequestRank()
    {
        if (context is not { } ctx || panel is null) return;
        // A late answer from the previous area or character must never relabel the current sheet.
        long request = Random.Shared.NextInt64(1, long.MaxValue);
        Volatile.Write(ref currentRequest, request);
        panel.SetRank(null, false);
        ctx.Net.Send(request, "RankRequest");
    }

    void Leave(string? _)
    {
        Interlocked.Exchange(ref currentRequest, 0);
        panel?.SetRank(null, false);
    }

    public void Unload()
    {
        if (context is { } current)
        {
            var lifecycle = current.Game.Lifecycle;
            lifecycle.AreaEntered -= Entered;
            lifecycle.AreaLeft -= Leave;
            lifecycle.Disconnected -= Leave;
        }
        Interlocked.Exchange(ref currentRequest, 0);
        panel?.Dispose();
        panel = null;
        context = null;
        PrestigeClientLang.Reset();
        PrestigePanel.ResetLocalization();
    }
}
