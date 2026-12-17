using GameServer.Modules.Settlers.Town;

/// <summary>
/// /kingsmarch_all: every resource of the character's Kingsmarch (the account's village in its league) raised to an amount:
/// the ore to mine and the mined ore of each of the five ores, the smelted bars, the crops and Thaumaturgic Dust
/// (VillageResources rows 0-20). A resource already above the amount keeps it. Saved, and sent to the village panel.
/// </summary>
static class Kingsmarch
{
    internal const string Usage = "/kingsmarch_all [amount] (dev: every Kingsmarch resource, ore to mine, mined ore, smelted bars, " +
        "crops and Thaumaturgic Dust, raised to amount (default 1000000, at most 100000000); saved)";

    const uint DefaultAmount = 1_000_000, MaxAmount = 100_000_000;

    internal static async Task Run(Player player, string[] args)
    {
        if (args.Length > 1) throw new ArgumentException(Usage);
        uint amount = DefaultAmount;
        if (args.Length == 1 && (!uint.TryParse(args[0].Replace(",", "").Replace("_", ""), out amount) || amount == 0 || amount > MaxAmount))
            throw new ArgumentException($"amount must be 1 to {MaxAmount}: {Usage}");
        if (HardcoreProgressBlocked(player)) { await player.Commands!.Reply("Refused: this Hardcore character's death is being recorded."); return; }

        var state = VillageTownService.GetState(player);
        int raised = 0;
        lock (state.Gate)
        {
            for (int r = 0; r < VillageData.ResourceCount; r++)
                if (state.Resources[r] < amount) { state.Resources[r] = amount; raised++; }
            if (raised > 0) VillageTownService.SaveLocked(state);
        }
        await VillageTownService.SyncStateAsync(player, state);
        await player.Commands!.Reply($"/kingsmarch_all: {raised} of {VillageData.ResourceCount} Kingsmarch resource(s) raised to {amount:N0} " +
            "(ore to mine, mined ore, smelted bars, crops and Thaumaturgic Dust); the others were already higher.");
    }
}
