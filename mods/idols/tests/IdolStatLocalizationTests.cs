using GameServer.Modules.Idols;

namespace GameServer.Gateway.Tests;

public sealed class IdolStatLocalizationTests
{
    static uint StatId(string name)
    {
        if (!WorldLoader.Loaded)
        {
            GameServer.Core.ClientTables.LoadAll();
            WorldLoader.Load();
        }
        uint id = Program.Stats.Id(name);
        Assert.NotEqual(0u, id);
        return id;
    }

    [Fact]
    public void Bare_braces_in_zh_atlas_stat_descriptions_format_first_stat_value()
    {
        IdolRules.LoadGameData();
        object token = new();
        IdolsLang.Own(token, simplifiedChinese: true);
        try
        {
            // IdolsAtlasStatTextsZh.g.cs (`atlas_keystone_maven_spawns_extra_map_bosses_while_witnessing_chance_%`):
            // bare `{}` placeholder.
            uint mavenStat = StatId("atlas_keystone_maven_spawns_extra_map_bosses_while_witnessing_chance_%");
            string[] mavenLines = IdolRules.FormatStatLines(new Dictionary<uint, int> { [mavenStat] = 35 });
            Assert.NotEmpty(mavenLines);
            Assert.Contains("35%", mavenLines[0]);
            Assert.DoesNotContain(mavenLines, l => l.Contains("{}"));

            // IdolsAtlasStatTextsZh.g.cs
            // (`map_incursion_chance_for_additional_upgrade_when_killing_non_resident_architect_%`):
            // bare `{}` placeholder.
            uint incursionStat = StatId(
                "map_incursion_chance_for_additional_upgrade_when_killing_non_resident_architect_%");
            string[] incursionLines = IdolRules.FormatStatLines(new Dictionary<uint, int> { [incursionStat] = 40 });
            Assert.Single(incursionLines);
            Assert.Contains("40%", incursionLines[0]);
            Assert.DoesNotContain("{}", incursionLines[0]);
        }
        finally
        {
            IdolsLang.Release(token);
        }
    }

    [Fact]
    public void Upstream_zero_placeholder_typo_variant_renders_safely()
    {
        IdolRules.LoadGameData();
        object token = new();
        IdolsLang.Own(token, simplifiedChinese: true);
        try
        {
            // IdolsAtlasStatTextsZh.g.cs (`map_area_rogue_exiles_soul_eater_%_chance`):
            // upstream 2-stat variant `0 1|99` uses `{0}` instead of `{1}`.
            // Ensure IdolRules renders safely without throwing or leaving raw `{0}`/`{1}` tokens behind.
            uint soulEater = StatId("map_area_rogue_exiles_soul_eater_%_chance");
            string[] lines = IdolRules.FormatStatLines(new Dictionary<uint, int> { [soulEater] = 25 });
            Assert.Single(lines);
            Assert.Contains("噬魂者", lines[0]);
            // Upstream `{0}` typo on `map_area_rogue_exiles_soul_eater_%_chance` formats missing stat 0 as 0%
            // rather than soulEater (25).
            Assert.Contains("0%", lines[0]);
            Assert.DoesNotContain("{", lines[0]);
        }
        finally
        {
            IdolsLang.Release(token);
        }
    }

    [Fact]
    public void Missing_idol_stats_follow_intentional_suppression_and_fallback_rules()
    {
        IdolRules.LoadGameData();
        object token = new();
        IdolsLang.Own(token, simplifiedChinese: true);
        try
        {
            // Two Atlas keystone marker stats without descriptions in 3.29.3d / client.db:
            // intentionally render no line rather than leaking internal stat ids.
            uint eldritchGaze = StatId("atlas_keystone_eldritch_gaze");
            uint wrathOfTheCosmos = StatId("atlas_keystone_wrath_of_the_cosmos");
            Assert.Empty(IdolRules.FormatStatLines(new Dictionary<uint, int>
            {
                [eldritchGaze] = 1,
                [wrathOfTheCosmos] = 1,
            }));

            // Undescribed non-keystone map stats fall back deterministically via FallbackFormatStat
            // until upstream 3.29.3d / client.db adds descriptions for them.
            uint pumpDurability = StatId("map_inchor_pump_has_double_durability");
            uint modEffectQuality = StatId("map_mod_effect_+%_per_5%_quality");
            uint spireLevel = StatId("map_stygian_spire_dropped_item_level_+");
            string[] fallbackLines = IdolRules.FormatStatLines(new Dictionary<uint, int>
            {
                [pumpDurability] = 1,
                [modEffectQuality] = 2,
                [spireLevel] = 3,
            });
            Assert.Equal(3, fallbackLines.Length);
            Assert.All(fallbackLines, line => Assert.False(string.IsNullOrWhiteSpace(line)));
        }
        finally
        {
            IdolsLang.Release(token);
        }
    }
}
