/// <summary>
/// /portal: a town portal where the player stands, as a Portal Scroll opens one, without needing or spending a scroll.
/// It goes through the server's own portal request (GameEvents.RequestPortal), so the Portal Scroll's rules hold: from a
/// map it leads to the hideout, anywhere else to the area's town; it replaces the portal there was; and it does nothing
/// in a town, a hideout or an area that forbids portals.
/// </summary>
static class Portal
{
    internal const string Usage = "/portal (a town portal where you stand, as a Portal Scroll opens one, without a scroll)";

    internal static async Task Run(Player player, string[] args)
    {
        if (args.Length > 0) throw new ArgumentException(Usage);
        if (player.Closed || player.LeavingArea) return;
        if (player.PlayerLife == 0) { await player.Commands!.Reply("/portal: not while dead."); return; }
        var (x, y) = player.Walk.Position(AreaTime(player));
        if (!await GameEvents.RequestPortal(player, x, y, "/portal"))
            await player.Commands!.Reply("/portal: no portal here (a town, a hideout, or an area where portals can't be opened).");
    }
}
