// The picker messages follow Orb of Siphoning (siphon-orb 1.1.1) by mrnamwen, LocalExile-Mods commit cd5366c,
// mods/siphon-orb/SiphonContract.cs. Licensed under the Apache License, Version 2.0. Modified by Gerden for
// Forbidden Crafting. See docs/SIPHON_ORIGIN.md.
namespace LocalExile.Mods.ForbiddenCrafting;

/// <summary>
/// The messages between the server and client halves of Forbidden Crafting (LECE HostRuleset 0xA0, channel
/// "forbiddencrafting": the mod's id), compiled into both. The picker window and its messages follow Siphon Orb
/// 1.1.1's own; the chat (/fc pick, /fc cancel) stays the fallback whenever the window is missing.
/// </summary>
public static class FcProtocol
{
    public const string ModId = "forbiddencrafting";
    public const string ChannelName = "forbiddencrafting";
    public const string PickerUiPath = "Metadata/UI/Mods/forbiddencrafting/ImplicitPicker.ui";
    public const string PickerWindowId = "fc_implicit_picker_window";
    /// <summary>Rows the window has.</summary>
    public const int MaxPickerRows = 6;
}

/// <summary>What the picker's choice does.</summary>
public enum FcPickerMode
{
    /// <summary>Orb of Implicit Siphoning: the chosen implicit goes into a Charged Orb.</summary>
    Siphon = 0,

    /// <summary>Charged Orb of Implicit Siphoning at the item's limit: the chosen implicit is replaced.</summary>
    Replace = 1,

    /// <summary>Orb of Unique Siphoning: the chosen explicit of a unique goes into a Charged Orb (0.5.10).</summary>
    UniqueSiphon = 2,

    /// <summary>Charged Orb of Unique Siphoning at the item's limit: the chosen unique modifier is replaced (0.5.10).</summary>
    UniqueReplace = 3,

    /// <summary>Orb of Siphoning: the chosen explicit of a magic or rare item goes into a Charged Orb (0.5.13).</summary>
    StandardSiphon = 4,

    /// <summary>Charged Orb of Siphoning: the chosen explicit is replaced by the stored one (0.5.13).</summary>
    StandardReplace = 5,
}

/// <summary>One row of the picker: a modifier on the item; a locked one is shown with the reason and cannot be chosen.</summary>
public sealed record FcPickerOption(int Index, string Text, bool Selectable = true, string? DisabledReason = null);

/// <summary>Server -&gt; client: open the picker.</summary>
public sealed record FcOpenPicker(
    string SessionToken,
    FcPickerMode Mode,
    string TargetItemName,
    string TargetBaseType,
    string TargetRarity,
    string? StoredText,
    IReadOnlyList<FcPickerOption> Options,
    string PromptText);

/// <summary>Client -&gt; server: the player confirmed row <paramref name="Index"/> (0-based, as listed).</summary>
public sealed record FcSelectRequest(string SessionToken, int Index);

/// <summary>Client -&gt; server: the player closed the picker; nothing is spent.</summary>
public sealed record FcCancelPicker(string SessionToken);

/// <summary>Server -&gt; client: how the choice ended.</summary>
public sealed record FcPickerResult(string SessionToken, bool Success, string Message, bool ClosePicker = true);

/// <summary>Optional Simplified Chinese text for Forbidden Crafting's own currency items. The static datpatch stays
/// English (the mandatory default); the client half overrides only the display fields at runtime in Chinese mode, and
/// the server half uses the same Chinese display names in its catalog overlay and chat replies. Ids, patch keys,
/// hashes, icons, stats and item behaviour are never localized.</summary>
public sealed record FcItemLocalization(string Id, string BasePatchKey, string EnglishName, string ChineseName,
    string ChineseDirections, string ChineseDescription);

public static class FcItemLocalizations
{
    public static readonly FcItemLocalization[] All =
    [
        new("Metadata/Items/Currency/Mods/forbiddencrafting/OrbOfEmpowerment", "fc_empowerment", "Orb of Empowerment", "强化石",
            "右键点击此物品，再左键点击一件魔法、稀有或传奇物品，强化其一条词缀。",
            "随机强化物品上的一条词缀，倍增其数值"),
        new("Metadata/Items/Currency/Mods/forbiddencrafting/OrbOfAwakening", "fc_awakening", "Orb of Awakening", "觉醒石",
            "右键点击此物品，再左键点击一件魔法、稀有或传奇物品，唤醒其蕴含的传奇之力。",
            "使物品获得一条取自传奇物品的额外固定词缀"),
        new("Metadata/Items/Currency/Mods/forbiddencrafting/OrbOfImplicitSiphoning", "fc_siphoning", "Orb of Implicit Siphoning", "固定词缀汲取石",
            "右键点击此物品，再左键点击一件物品，吸取其一条额外固定词缀。",
            "将选定的额外固定词缀提取到一枚充能固定词缀汲取石中"),
        new("Metadata/Items/Currency/Mods/forbiddencrafting/ChargedOrbOfImplicitSiphoning", "fc_charged", "Charged Orb of Implicit Siphoning", "充能固定词缀汲取石",
            "右键点击此物品，再左键点击一件物品，将已储存的固定词缀注入其中。",
            "内含一条已吸取的固定词缀。将其作为额外固定词缀添加到物品上"),
        new("Metadata/Items/Currency/Mods/forbiddencrafting/NecropolisOrb", "fc_necropolis", "Necropolis Orb", "魔影墓场宝珠",
            "右键点击此物品，再左键点击一件魔法或稀有的头盔、胸甲、手套或鞋子，为其添加一条灵异词缀。",
            "为一件魔法或稀有物品添加一条新的随机灵异词缀"),
        new("Metadata/Items/Currency/Mods/forbiddencrafting/RuneOrb", "fc_rune", "Rune Orb", "符文石",
            "右键点击此物品，再左键点击一件魔法、稀有或传奇武器，为其刻印一条符文附魔。",
            "为武器附魔一条随机符文锻造附魔，替换原有的符文附魔"),
        new("Metadata/Items/Currency/Mods/forbiddencrafting/LabyrinthOrb", "fc_labyrinth", "Labyrinth Orb", "迷宫石",
            "右键点击此物品，再左键点击一件头盔、手套、鞋子或腰带，为其附上一条随机迷宫附魔。",
            "为一件头盔、手套、鞋子或腰带附上一条随机迷宫附魔，替换原有的迷宫附魔"),
        new("Metadata/Items/Currency/Mods/forbiddencrafting/ScourgeOrb", "fc_scourge", "Scourge Orb", "灾祸石",
            "右键点击此物品，再左键点击一件魔法、稀有或传奇物品，以一条有益的灾祸词缀侵蚀它。",
            "为物品添加一条随机有益灾祸词缀，达到上限时重掷其中一条"),
        new("Metadata/Items/Currency/Mods/forbiddencrafting/OrbOfUniqueSiphoning", "fc_unique", "Orb of Unique Siphoning", "传奇词缀汲取石",
            "右键点击此物品，再左键点击一件传奇物品，吸取其一条词缀。",
            "将选定的一条传奇物品显式词缀提取到一枚充能传奇词缀汲取石中。该词缀会从传奇物品上移除"),
        new("Metadata/Items/Currency/Mods/forbiddencrafting/ChargedOrbOfUniqueSiphoning", "fc_chargedunique", "Charged Orb of Unique Siphoning", "充能传奇词缀汲取石",
            "右键点击此物品，再左键点击一件魔法或稀有物品，将已储存的传奇词缀注入其中。",
            "内含一条已吸取的传奇词缀。将其作为一条既非前缀也非后缀的显式词缀，添加到一件魔法或稀有物品上"),
        new("Metadata/Items/Currency/Mods/forbiddencrafting/ForbiddenOrbOfSiphoning", "fc_forbidden_siphon_empty", "Forbidden Orb of Siphoning", "禁忌汲取石",
            "右键点击此物品，再左键点击一件魔法或稀有物品，吸取其一条词缀。",
            "从一件魔法或稀有物品中提取选定的显式词缀，存入一枚充能禁忌汲取石"),
        new("Metadata/Items/Currency/Mods/forbiddencrafting/ChargedForbiddenOrbOfSiphoning", "fc_forbidden_siphon_charged", "Charged Forbidden Orb of Siphoning", "充能禁忌汲取石",
            "右键点击此物品，再左键点击一件魔法或稀有物品，用已储存的词缀替换其一条词缀。",
            "内含一条已吸取的词缀。可替换一件魔法或稀有物品上的一条选定词缀"),
    ];

    /// <summary>The Simplified Chinese name for a currency Id, or null when the Id is not one of this mod's items.</summary>
    public static string? ChineseNameOf(string id)
    {
        foreach (FcItemLocalization item in All)
            if (string.Equals(item.Id, id, StringComparison.Ordinal)) return item.ChineseName;
        return null;
    }
}
