using GameServer.Core;
using GameServer.Modding;

namespace GameServer.Mods.Sentinel;

/// <summary>
/// Sentinel league (3.18.0): Stalker, Pandemonium and Apex Sentinels that drop from monsters, sit in the Sentinel slots
/// and deploy from the league's HUD (ruleset SentinelRules) to empower enemies for more rewards.
/// </summary>
public sealed class SentinelModule : IModule
{
    sealed record Choices(double DropRate, bool UnlockAllSlots, double EmpowermentScale, double RewardChanceScale);

    sealed class Cleanup(Action clean) : IDisposable { public void Dispose() => clean(); }

    /// <summary>The league category the league's areas are played in: the client's "SentinelLake" (its name table maps
    /// Sentinel to 44 and SentinelLake to 51). The client takes a Sentinel into the Sentinel slots, and shows its
    /// inventory's Sentinel section, only in an instance of category 51. No Topologies row and only the Sentinel Locker's
    /// object type carry it, so the levels are the ones of category 60.</summary>
    const int SentinelLake = 51;

    /// <summary>51, also in a league whose own content has a category (Allflame's Deepwater, 59), except in the areas that
    /// have levels of that category: those are only built with it, and there the Sentinel slots stay as they are.</summary>
    static int? Category(AreaStatsRequest request) =>
        request.LeagueCategory is { } other && HasLevelsOf(other, request.Area) ? null : SentinelLake;

    /// <summary>Whether the area lists Topologies rows of the league category (<c>__col6</c>, unnamed in the schema). 60 is
    /// every area's ordinary level.</summary>
    static bool HasLevelsOf(int category, ushort area)
    {
        if (category == Core.World.LeagueCategory.None) return false;
        var topologies = ClientTables.TableOrEmpty("Topologies");
        foreach (var row in ClientTables.TableOrEmpty("WorldAreas"))
            if (row.Int("HASH16") == area)
                return row.Ints("TopologiesKeys").Any(t => t >= 0 && t < topologies.Count && topologies[t].Int("__col6") == category);
        return false;
    }

    public void Load(IModuleContext module)
    {
        var choices = module.Settings<Choices>();
        string id = module.Manifest.Id;
        SentinelItems.DropRate = choices.DropRate;
        SentinelController.UnlockAllSlots = choices.UnlockAllSlots;
        SentinelDeploy.EmpowermentScale = choices.EmpowermentScale;
        SentinelDeploy.RewardChanceScale = choices.RewardChanceScale;
        module.Log($"Sentinel loaded (drop rate ×{choices.DropRate:0.##}, empowerment ×{choices.EmpowermentScale:0.##})");

        module.Lifetime.Own(new Cleanup(() =>
        {
            SentinelDeploy.Clear();
            SentinelCaches.Clear();
            SentinelController.Clear();
            SentinelItems.Clear();
            SentinelAssembly.Clear();
            SentinelModText.Clear();
        }));

        InstanceEvents.LeagueCategory.Add(id, Category);

        // Items: drops, and the Sentinel slots (inventory row 72) taking only Sentinels, each type in its own slot.
        GameEvents.InventoryRefusal.Add(id, SentinelItems.Refusal);
        GameEvents.CurrencyRefusal.Add(id, SentinelItems.CurrencyRefusal);
        GameEvents.InventoryPlacementRefusal.Add(id, SentinelItems.PlacementRefusal);
        GameEvents.InventoryPick.Add(id, SentinelItems.RefusedPick);
        GameEvents.RowHoldsItems.Add(id, (player, row) => row == SentinelItems.DroneRow && SentinelDeploy.Locked(player));
        SentinelUniques.Register(id, module);
        SentinelClientMods.Register(id, module);

        // Sentinel Caches in the league's areas; the first one a character opens holds the Controller.
        SentinelCaches.Register(id);

        // The Sentinel Controller: its power tree, Sentinel Power and the Sentinel slots it unlocks.
        SentinelController.Register(id, module);

        // Deploying: the SentinelRules HUD, the drones, empowerment and its rewards. Its Drops handler runs before
        // SentinelItems.Drops so the Megalomaniac's "no drops" cancellation suppresses the Sentinel drop too.
        SentinelDeploy.Register(id, module);
        GameEvents.Drops.Add(id, SentinelItems.Drops);

        // The Sentinel Assembly: Power Cores combine two Sentinels, Recombinators two items of one class.
        SentinelAssembly.Register(id);
    }
}
