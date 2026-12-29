using System.Text.Json;
using LocalExile.Mods.DeathRecap;

namespace GameServer.Gateway.Tests;

public class DeathRecapTests
{
    // As the client reads the payload: camelCase names onto the records.
    static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web);

    static DeathRecapMod.Hit Physical(double at, uint attacker, string name, int damage, bool reflected = false,
        bool lethal = false) =>
        new(at, attacker, name, damage, lethal, damage, 0, 0, 0, 0, 0, 0, 0, 0, 0, reflected);

    static DeathRecapNotification Recap(params DeathRecapMod.Hit[] hits) => DeathRecapMod.Build(hits, [], []);

    [Fact]
    public void A_monsters_reflected_damage_is_listed_apart_from_its_own_hits()
    {
        var recap = Recap(Physical(1, 7, "Hillock", 100), Physical(2, 7, "Hillock", 300, reflected: true),
            Physical(3, 7, "Hillock", 50), Physical(4, 7, "Hillock", 200, reflected: true, lethal: true));

        Assert.Equal((650, 4), (recap.TotalDamage, recap.Hits));
        Assert.Equal([("Hillock", true, 2, 500), ("Hillock", false, 2, 150)],
            recap.Attackers.Select(a => (a.Name, a.Reflected, a.Hits, a.Damage)));
        Assert.Equal(new DeathRecapKillingBlow("hit", "Hillock", 200, Type: 0, Reflected: true), recap.KillingBlow);
    }

    [Fact]
    public void Two_monsters_of_one_name_stay_two_attackers()
    {
        var recap = Recap(Physical(1, 7, "Hillock", 100, reflected: true),
            Physical(2, 8, "Hillock", 90, reflected: true));

        Assert.Equal([100, 90], recap.Attackers.Select(a => a.Damage));
    }

    [Fact]
    public void The_players_own_damage_is_one_attacker_and_not_reflected()
    {
        var recap = Recap(Physical(1, 0, DeathRecapProtocol.SelfName, 40),
            Physical(2, 0, DeathRecapProtocol.SelfName, 60, lethal: true));

        var self = Assert.Single(recap.Attackers);
        Assert.Equal((DeathRecapProtocol.SelfName, false, 2, 100), (self.Name, self.Reflected, self.Hits, self.Damage));
        Assert.Equal("Killing blow: Yourself, 60 (Physical)",
            DeathRecapText.FormatKillingBlow(recap.KillingBlow, zh: false));
        Assert.Equal("致命一击：自己，60（物理）",
            DeathRecapText.FormatKillingBlow(recap.KillingBlow, zh: true, monsterName: _ => "怪物"));
    }

    [Theory]
    [InlineData("Hillock", false, false, "Hillock")]
    [InlineData("Hillock", true, false, "Hillock (reflected)")]
    [InlineData("Hillock", false, true, "西拉克")]
    [InlineData("Hillock", true, true, "西拉克（反射）")]
    [InlineData(DeathRecapProtocol.SelfName, false, false, "Yourself")]
    [InlineData(DeathRecapProtocol.SelfName, false, true, "自己")]
    public void An_attackers_name_is_translated_and_marked_when_reflected(string name, bool reflected, bool zh,
        string shown)
    {
        Func<string, string>? names = zh ? n => n == "Hillock" ? "西拉克" : n + "?" : null;

        Assert.Equal(shown, DeathRecapText.AttackerName(name, reflected, zh, names));
    }

    [Theory]
    [InlineData(false, "Killing blow: Hillock (reflected), 1,200 (Physical)")]
    [InlineData(true, "致命一击：Hillock（反射），1,200（物理）")]
    public void A_reflected_killing_blow_says_so(bool zh, string shown)
    {
        var recap = Recap(Physical(1, 7, "Hillock", 1200, reflected: true, lethal: true));

        Assert.Equal(shown, DeathRecapText.FormatKillingBlow(recap.KillingBlow, zh));
    }

    [Fact]
    public void The_client_reads_the_reflected_marks_from_the_payload()
    {
        var recap = Recap(Physical(1, 7, "Hillock", 100),
            Physical(2, 7, "Hillock", 300, reflected: true, lethal: true));

        var read = JsonSerializer.Deserialize<DeathRecapNotification>(NativeBridgeProtocol.Payload(recap), Wire)!;

        Assert.Equal(recap.Attackers, read.Attackers);
        Assert.Equal(recap.KillingBlow, read.KillingBlow);
        Assert.Equal("致命一击：西拉克（反射），300（物理）",
            DeathRecapText.FormatKillingBlow(read.KillingBlow, zh: true, monsterName: n => n == "Hillock" ? "西拉克" : n));
        Assert.Equal(recap.Types, read.Types);
        Assert.Equal((recap.TotalDamage, recap.Hits, recap.Seconds), (read.TotalDamage, read.Hits, read.Seconds));
    }

    [Fact]
    public void A_payload_without_the_reflected_fields_reads_as_not_reflected()
    {
        // The server half's payload before 1.4.0.
        const string old = """
            {"openPanel":false,"totalDamage":5,"seconds":0,"hits":1,"types":[],
             "attackers":[{"name":"Hillock","hits":1,"damage":5,"physical":5,
                           "fire":0,"cold":0,"lightning":0,"chaos":0}],
             "killingBlow":{"kind":"hit","attacker":"Hillock","damage":5,"type":0,"amount":0},"debuffs":[]}
            """;

        var read = JsonSerializer.Deserialize<DeathRecapNotification>(old, Wire)!;

        Assert.False(Assert.Single(read.Attackers).Reflected);
        Assert.False(read.KillingBlow.Reflected);
    }
}
