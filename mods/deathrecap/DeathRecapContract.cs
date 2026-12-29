using System.Globalization;

namespace LocalExile.Mods.DeathRecap;

/// <summary>Shared constants and wire records for <c>deathrecap</c>, compiled into both the server and the client DLL.</summary>
public static class DeathRecapProtocol
{
    public const string ModId = "deathrecap";
    public const string ChannelName = "deathrecap";

    public const string PanelUiPath = "Metadata/UI/Mods/DeathRecap/DeathSummary.ui";
    public const string PanelWindowId = "deathrecap_panel";
    public const string ToggleKeybindId = "deathrecap.toggle_panel";
    public const string ButtonUiPath = "Metadata/UI/Mods/DeathRecap/DeathRecapButton.ui";
    public const string ButtonWindowId = "deathrecap_button";

    /// <summary>Damage types in the order the panel lists them (as PoE2's Death Summary does).</summary>
    public static readonly string[] Types = ["Physical", "Fire", "Cold", "Lightning", "Chaos"];

    /// <summary>Damage type names in Simplified Chinese, in the same order as <see cref="Types"/>.</summary>
    public static readonly string[] ChineseTypes = ["物理", "火焰", "冰霜", "闪电", "混沌"];

    public const int AttackerRows = 4;

    /// <summary>The canonical attacker name of a hit the player dealt to themselves.</summary>
    public const string SelfName = "Yourself";

    public const string RecapNotificationType = nameof(DeathRecapNotification);

    /// <summary>True for the canonical Simplified Chinese tag. The <c>language</c> setting is a strict
    /// <c>choice</c> of <c>en</c> and <c>zh-Hans</c>, so <c>ModSettings</c> rejects aliases before a mod sees them.</summary>
    public static bool IsSimplifiedChinese(string? language) =>
        string.Equals(language?.Trim(), "zh-Hans", StringComparison.OrdinalIgnoreCase);

    /// <summary>The display name of damage type <paramref name="index"/> (English or Simplified Chinese); an
    /// out-of-range index renders as its number instead of throwing.</summary>
    public static string TypeName(int index, bool zh) =>
        (uint)index < (uint)Types.Length
            ? (zh ? ChineseTypes[index] : Types[index])
            : index.ToString(CultureInfo.InvariantCulture);
}

/// <summary>One damage type: what reached the player after mitigation, and what mitigation (armour, resistance, block,
/// suppression, damage taken modifiers) kept out of what landed from hits. <see cref="OverTime"/> is the part of
/// <see cref="Taken"/> that came from damage over time.</summary>
public sealed record DeathRecapType(string Type, int Taken, int Mitigated, int OverTime = 0);

/// <summary>One attacker: its name, hits landed, total damage taken from it and the per-type split
/// (<see cref="DeathRecapProtocol.Types"/> order). <see cref="Reflected"/> marks the damage it dealt back to the player's
/// own hits (reflect, thorns, impale), which is listed apart from the hits it landed itself.</summary>
public sealed record DeathRecapAttacker(string Name, int Hits, int Damage, int Physical, int Fire, int Cold, int Lightning, int Chaos,
    bool Reflected = false);

/// <summary>Fetch the last recap on this connection, including after a mod reload.</summary>
public sealed record DeathRecapRequest;

/// <summary>Server-to-client: the recap of the player's last death. The payload is always the canonical English
/// form, so the receiver localizes it. <see cref="KillingBlow"/> is an object since 1.3.0: a 1.2.4 or older server
/// sends a string instead. <c>mod.json</c> requires the server half to be 1.3.4 or newer because 1.3.4 is the first
/// server half that skips its own on-death chat line when the client half posts the summary itself; an older server
/// half would post a duplicate English line.</summary>
public sealed record DeathRecapNotification(
    int TotalDamage,
    double Seconds,
    int Hits,
    IReadOnlyList<DeathRecapType> Types,
    IReadOnlyList<DeathRecapAttacker> Attackers,
    DeathRecapKillingBlow KillingBlow,
    IReadOnlyList<DeathRecapDebuff> Debuffs,
    bool OpenPanel = false);

/// <summary>An ailment the player had at the last hit: its <see cref="Kind"/> (an icon key: Ignited, Chilled, Frozen,
/// Shocked, Bleeding, Poisoned), a display name, and the tooltip's lines (damage, stacks, time left).</summary>
public sealed record DeathRecapDebuff(string Kind, string Name, IReadOnlyList<string> Lines);

/// <summary>Structured killing-blow data. Kind: none, hit, last_hit, dot. Attacker/Damage/Type/Reflected are set for hits;
/// Amount/Type are set for damage over time.</summary>
public sealed record DeathRecapKillingBlow(string Kind, string Attacker = "", int Damage = 0, int Type = -1, int Amount = 0,
    bool Reflected = false);
