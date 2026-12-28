using GameServer.Core;
using GameServer.Modding;

namespace GameServer.Mods.Sentinel;

/// <summary>
/// Sentinel league (3.18.0): Stalker, Pandemonium and Apex Sentinels that drop from monsters, sit in the Sentinel slots
/// and deploy from the league's HUD (ruleset SentinelRules) to empower enemies for more rewards.
/// </summary>
public sealed class SentinelModule : IModule
{
    sealed record Choices(double DropRate, bool UnlockAllSlots, double EmpowermentScale, double RewardChanceScale, string Language = "en");
    readonly object _languageOwner = new();

    sealed class Cleanup(Action clean) : IDisposable { public void Dispose() => clean(); }

    /// <summary>The league category the league's areas are played in: the client's "SentinelLake" (its name table maps
    /// Sentinel to 44 and SentinelLake to 51). The client takes a Sentinel into the Sentinel slots, and shows its
    /// inventory's Sentinel section, only in an instance of category 51. No Topologies row and only the Sentinel Locker's
    /// object type carry it, so the levels are the ones of category 60.</summary>
    const int SentinelLake = SentinelLeagueCategory.SentinelLake;

    /// <summary>51, also in a league whose own content has a category (Allflame's Deepwater, 59), except in the areas that
    /// have levels of that category: those are only built with it, and there the client keeps the Sentinel slots hidden.
    /// <paramref name="replaced"/> gets each other category that 51 takes the place of.</summary>
    static int? Category(AreaStatsRequest request, Action<int> replaced)
    {
        if (request.LeagueCategory is not { } other || other is SentinelLake or Core.World.LeagueCategory.None) return SentinelLake;
        if (HasLevelsOf(other, request.Area)) return null;
        replaced(other);
        return SentinelLake;
    }

    /// <summary>Whether the area lists Topologies rows of the league category (<c>__col6</c>, unnamed in the schema).
    /// Throws when a table is missing or empty, or lacks a column: the Gateway then logs it and keeps the other
    /// category.</summary>
    static bool HasLevelsOf(int category, ushort area)
    {
        var topologies = Filled("Topologies", "__col6");
        var areas = Filled("WorldAreas", "HASH16", "TopologiesKeys");
        foreach (var row in areas)
            if (row.Int("HASH16") == area)
                return row.Ints("TopologiesKeys").Any(t => t >= 0 && t < topologies.Count && topologies[t].Int("__col6") == category);
        return false;

        static ClientTable Filled(string name, params string[] columns)
        {
            var table = ClientTables.Table(name);
            if (table.Count == 0) throw new InvalidDataException($"the client table {name} is empty");
            foreach (string column in columns)
                if (!table.HasColumn(column)) throw new KeyNotFoundException($"the client table {name} has no column {column}");
            return table;
        }
    }

    static IModuleContext? host;

    /// <summary>The category the league's other content plays this player's area in, or 60 (for the LECE client
    /// half).</summary>
    internal static int OtherCategory(Player player)
    {
        var league = Program.LeagueFor(player);
        var request = new AreaStatsRequest(CharacterName(player), player.Character.League, player.Layout.Hash,
            player.Instance.Map)
        {
            Seed = player.Seed,
            HardMode = league.HardMode,
        };
        foreach (var (owner, compose) in InstanceEvents.LeagueCategory.Subscribers(league, request))
        {
            if (owner == SentinelAssemblyProtocol.ModId) continue;
            // A failing answer counts as none, as in InstanceEvents.ComposeLeagueCategory.
            try
            {
                if (compose(request) is { } value)
                    request = request with { LeagueCategory = Core.World.LeagueCategory.Clamp(value) };
            }
            catch (Exception e)
            {
                host?.Log($"Sentinel: {owner}'s league category for {CharacterName(player)} failed: {e.Message}");
            }
        }
        return request.LeagueCategory ?? SentinelLeagueCategory.None;
    }

    public void Load(IModuleContext module)
    {
        var choices = module.Settings<Choices>();
        string id = module.Manifest.Id;
        host = module;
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
            SentinelUniques.Clear();
            SentinelLang.Release(_languageOwner);
            SentinelModText.Clear();
            host = null;
        }));

        // settings.json offers exactly "en" and "zh-Hans"; ModSettings merges and validates the stored values inside
        // module.Settings<Choices>() during Load(), logs any rejected value and falls back to "en".
        SentinelLang.Own(_languageOwner, string.Equals(choices.Language, "zh-Hans", StringComparison.Ordinal));
        // Clear only after the language is set, so a concurrent read cannot cache the other language's tables.
        SentinelModText.Clear();

        var replaced = new System.Collections.Concurrent.ConcurrentDictionary<int, bool>();
        InstanceEvents.LeagueCategory.Add(id, request => Category(request, other =>
        {
            if (replaced.TryAdd(other, true))
                module.Log($"league category {SentinelLake} replaces {other} for the Sentinel slots; the client leaves out what it shows only for {other}");
        }));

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
