namespace LocalExile.Mods.Mercenaries326;

// A fresh client nonce binds replies to this HUD/connection. Generation orders snapshots across hot reloads.
// Wire payloads are language-invariant: ExileOffer.Refusal always carries the canonical English text from
// ExileRefusals so a localized server setting never leaks across languages, and each half renders player-facing
// text in its own language at display time (Text/Localize take an explicit flag; nothing here reads a global).
public sealed record ExileStateRequest(string Session);
public sealed record ExileRequest(string Session, long Generation, byte AttributeMask, uint WagerCost, byte? Replace);
public sealed record ExileStateSync(string Session, long Generation, bool Enabled, bool AllowUniqueBodyArmour,
    bool PermanentRoster, ExileOffer? Offer, ExileEntry[] Exiled);
// DisplayName is the raw game-provided mercenary name (English table data); it is shown as-is by both halves.
public sealed record ExileOffer(string DisplayName, byte AttributeMask, uint WagerCost, bool IsWarrantCall, string? Refusal);
public sealed record ExileEntry(byte AttributeMask, byte RemainingEncounters)
{
    public override string ToString() => Text(false);
    /// <summary>Player-facing line in the requested language. The caller's half decides the flag (server setting / client detection).</summary>
    public string Text(bool zh) => zh
        ? $"{ExileRules.NameZh(AttributeMask)}（剩余 {RemainingEncounters} 次）"
        : $"{ExileRules.Name(AttributeMask)} ({RemainingEncounters} left)";
}

public static class ExileRules
{
    public const byte Duration = 10;
    public const int Limit = 3;

    // The game encodes the all-attribute class as zero. Only null means no selection.
    // Name() is the canonical protocol/command key; the /merc326 exile replace parser accepts only these values.
    public static string Name(byte mask) => mask switch
    {
        0 => "Str/Dex/Int", 1 => "Str", 2 => "Dex", 3 => "Str/Dex",
        4 => "Int", 5 => "Str/Int", 6 => "Dex/Int", _ => "Unknown"
    };

    /// <summary>Simplified Chinese attribute names (official PoE zh-Hans terms) for display only; never a command or wire key.</summary>
    public static string NameZh(byte mask) => mask switch
    {
        0 => "力量/敏捷/智慧", 1 => "力量", 2 => "敏捷", 3 => "力量/敏捷",
        4 => "智慧", 5 => "力量/智慧", 6 => "敏捷/智慧", _ => "未知"
    };

    /// <summary>Display name in the requested language. Command hints must use Name() instead so they match the parser.</summary>
    public static string DisplayName(byte mask, bool zh) => zh ? NameZh(mask) : Name(mask);

    public static bool NeedsReplacement(ExileEntry[] entries, byte mask) =>
        entries.Length >= Limit && !entries.Any(e => e.AttributeMask == mask);
}

/// <summary>Canonical refusal texts. The server sends the English form over the wire; both halves localize for display.</summary>
public static class ExileRefusals
{
    public const string NoEncounterEn = "No mercenary encounter in this area.";
    public const string NoEncounterZh = "此区域没有佣兵遭遇。";
    public const string WrongStageEn = "Open the encounter before choosing a duel. A duel already underway cannot be changed.";
    public const string WrongStageZh = "请先开启遭遇再选择决斗。已开始的决斗无法更改。";
    public const string NotOwnerEn = "Only the owner of this encounter can choose the duel.";
    public const string NotOwnerZh = "只有该遭遇的发起者才能选择决斗。";
    public const string PlayerDeadEn = "You must be alive to start a duel.";
    public const string PlayerDeadZh = "你必须存活才能开始决斗。";
    public const string InsufficientGoldEn = "You do not have enough gold for the wager.";
    public const string InsufficientGoldZh = "你的金币不足以支付赌注。";
    public const string RosterFullEn = "Your permanent mercenary roster is full.";
    public const string RosterFullZh = "你的永久佣兵名册已满。";
    public const string UnavailableEn = "This offer is unavailable for this encounter.";
    public const string UnavailableZh = "该提议在此遭遇中不可用。";
    public const string BusyEn = "The mercenary is busy. Try again shortly.";
    public const string BusyZh = "该佣兵正忙，请稍后再试。";
    public const string FallbackEn = "Duel refused (";
    public const string FallbackZh = "决斗被拒绝（";

    /// <summary>Render a canonical wire refusal in the requested language. Unknown texts pass through unchanged (English), so a newer server that adds refusals never breaks an older client.</summary>
    public static string Localize(string refusal, bool zh)
    {
        if (!zh) return refusal;
        return refusal switch
        {
            NoEncounterEn => NoEncounterZh,
            WrongStageEn => WrongStageZh,
            NotOwnerEn => NotOwnerZh,
            PlayerDeadEn => PlayerDeadZh,
            InsufficientGoldEn => InsufficientGoldZh,
            RosterFullEn => RosterFullZh,
            UnavailableEn => UnavailableZh,
            BusyEn => BusyZh,
            _ when refusal.StartsWith(FallbackEn, StringComparison.Ordinal) && refusal.EndsWith(").", StringComparison.Ordinal)
                => FallbackZh + refusal[FallbackEn.Length..^2] + "）。",
            _ => refusal,
        };
    }
}
