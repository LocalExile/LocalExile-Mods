using GameServer.Core;
using GameServer.Modules.Idols;

namespace GameServer.Gateway.Tests;

[Collection("Gateway")]
public sealed class IdolExtraEncounterTests
{
    static IdolExtraEncounterTests()
    {
        if (!WorldLoader.Loaded)
        {
            ClientTables.LoadAll();
            WorldLoader.Load();
        }
        Game.MapDevices ??= MapDevice.Load("data", row => Program.Items.Row(row)?.Hash, Program.Items);
    }

    [Theory]
    [InlineData("MapWorldsCells", true)]
    [InlineData("MapWorldsShoreUnique", true)]
    [InlineData("MapWorldsPromenadeUnique", true)]
    [InlineData("MapWorldsShapersRealm", false)] // the Shaper
    [InlineData("MapAtlasShapersRealm", false)]
    [InlineData("Synthesis_MapBoss", false)] // Cortex
    [InlineData("MapWorldsUltimatumBossArena", false)] // the Trialmaster
    [InlineData("3_ClassicTreasury", false)] // Ancient Reliquary
    public void Extra_encounters_stay_in_regular_and_unique_maps(string area, bool kept)
    {
        CheckStats(Area(area), kept);
    }

    [Fact]
    public void A_map_that_does_not_take_the_Atlas_stats_gets_none()
    {
        CheckStats(Area("MapWorldsCells") with { UsesAtlas = false }, kept: false); // Blighted and Valdo maps
    }

    [Fact]
    public void Possessed_exiles_cannot_enable_spirits_around_the_Shaper()
    {
        var stats = new Dictionary<uint, int>
        {
            [Stat.MapRogueExilesPossessedPctChance] = 100,
            [Stat.MapBossChanceToBeSurroundedBySpiritsPct] = 8,
        };
        IdolRules.DropExtraEncounters(Area("MapWorldsShapersRealm"), stats);
        Assert.Empty(stats);
    }

    static void CheckStats(MapDevice.MapArea area, bool kept)
    {
        var stats = new Dictionary<uint, int>
        {
            [Stat.MapPackSizePlusPct] = 5,
            [Stat.MapNumExtraStrongboxes] = 2,
            [Stat.MapSpawnExtraTormentSpirits] = 1,
            [Stat.MapRogueExilesPossessedPctChance] = 75,
            [Stat.MapBossChanceToBeSurroundedBySpiritsPct] = 6,
            [Stat.MapNumExtraHarbingers] = 1,
        };
        Dictionary<uint, int> expected = kept ? new(stats) : new() { [Stat.MapPackSizePlusPct] = 5 };
        IdolRules.DropExtraEncounters(area, stats);
        Assert.Equal(expected, stats);
    }

    static MapDevice.MapArea Area(string id)
    {
        var row = ClientTables.Table("WorldAreas").Single(r => r.Text("Id") == id);
        return new((ushort)row.Int("HASH16"), id, row.Text("Name") ?? "", 0);
    }
}
