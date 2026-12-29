using System.Reflection;
using GameServer.Modules.Idols;

namespace GameServer.Gateway.Tests;

[Collection("Gateway")]
public sealed class IdolExtraEncounterTests
{
    static readonly MapDevice Devices = LoadDevices();

    [Theory]
    [InlineData("MapWorldsCells", true)]
    [InlineData("MapWorldsShoreUnique", true)]
    [InlineData("MapWorldsPromenadeUnique", true)]
    [InlineData("MapWorldsShapersRealm", false)] // the Shaper
    [InlineData("MapAtlasShapersRealm", false)]
    [InlineData("Synthesis_MapBoss", false)] // Cortex
    [InlineData("MapWorldsUltimatumBossArena", false)] // the Trialmaster
    [InlineData("3_ClassicTreasury", false)] // Ancient Reliquary
    public void Extra_strongboxes_and_spirits_stay_in_maps(string area, bool kept)
    {
        Assert.Equal(kept ? 3 : 1, StatsLeft(Area(area)).Count);
    }

    [Fact]
    public void A_map_that_does_not_take_the_Atlas_stats_gets_none()
    {
        var left = StatsLeft(Area("MapWorldsCells") with { UsesAtlas = false }); // Blighted and Valdo maps
        Assert.Equal([Stat.MapPackSizePlusPct], left.Keys);
    }

    static MapDevice LoadDevices()
    {
        if (!WorldLoader.Loaded)
        {
            GameServer.Core.ClientTables.LoadAll();
            WorldLoader.Load();
        }
        return MapDevice.Load("data", row => Program.Items.Row(row)?.Hash, Program.Items);
    }

    static Dictionary<uint, int> StatsLeft(MapDevice.MapArea area)
    {
        Game.MapDevices ??= Devices;
        var stats = new Dictionary<uint, int>
        {
            [Stat.MapPackSizePlusPct] = 5,
            [Stat.MapNumExtraStrongboxes] = 2,
            [Stat.MapSpawnExtraTormentSpirits] = 1,
        };
        IdolRules.DropExtraEncounters(area, stats);
        return stats;
    }

    static MapDevice.MapArea Area(string id)
    {
        var field = typeof(MapDevice).GetField("_worldAreas", BindingFlags.NonPublic | BindingFlags.Instance)!;
        return ((List<MapDevice.MapArea?>)field.GetValue(Devices)!).First(area => area?.Id == id)!;
    }
}
