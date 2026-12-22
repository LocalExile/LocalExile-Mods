namespace LocalExile.Mods.SiphonOrb;

/// <summary>
/// Shared constants, symbolic <c>.datpatch.json</c> keys, virtual asset paths, and HostRuleset 0xA0
/// wire DTOs compiled directly into both the server and client halves of <c>siphon-orb</c>.
/// </summary>
public static class SiphonProtocol
{
    public const string ModId = "siphon-orb";
    public const string ChannelName = "siphon-orb";

    public const string OpenPickerMessageType = nameof(OpenSiphonPicker);
    public const string SelectAffixMessageType = nameof(SelectSiphonAffixRequest);
    public const string CancelPickerMessageType = nameof(CancelSiphonPicker);
    public const string ResultNotificationMessageType = nameof(SiphonResultNotification);

    // Virtual UI and item metadata paths (under Mods/siphon-orb/ for clean Waypoint isolation).
    public const string PickerUiPath = "Metadata/UI/Mods/siphon-orb/SiphonPicker.ui";
    public const string PickerWindowId = "siphon_picker_window";

    public const string EmptyOrbBaseId = "Metadata/Items/Currency/Mods/siphon-orb/SiphonOrbEmpty";
    public const string EmptyOrbItPath = "Metadata/Items/Currency/Mods/siphon-orb/SiphonOrbEmpty.it";
    public const string EmptyOrbVisualId = "SiphonOrbEmpty";
    public const string EmptyOrbIconPath = "Art/2DItems/Currency/Mods/siphon-orb/SiphonOrbEmpty.dds";
    public const string EmptyOrbIconHeaderPath = "Art/2DItems/Currency/Mods/siphon-orb/SiphonOrbEmpty.dds.header";
    public const string EmptyOrbDisplayName = "Orb of Siphoning";
    /// <summary>中文物品名取本模组既有译名（与静态 datpatch 的 BaseItemTypes.Name 一致）；常量英文名仍供身份/日志使用。</summary>
    public const string EmptyOrbDisplayNameZh = "汲取石";
    /// <summary>双语开关：false 显示英文（默认），true 显示中文；由所在半边按语言设置写入。</summary>
    public static bool UseChinese { get; set; }

    private static string L(string en, string zh) => UseChinese ? zh : en;

    public static string EmptyOrbLocalizedName => L(EmptyOrbDisplayName, EmptyOrbDisplayNameZh);
    public static string EmptyOrbDirections => L("Right click this item then left click a magic or rare item to siphon one of its modifiers.", "右键点击此物品，再左键点击一件魔法或稀有物品，吸取其一条词缀。");
    public static string EmptyOrbDescription => L("Extracts a chosen explicit modifier from a magic or rare item into a Charged Orb of Siphoning", "从魔法或稀有物品中提取选定的显式词缀，存入一枚充能汲取石");

    public const string ChargedOrbBaseId = "Metadata/Items/Currency/Mods/siphon-orb/SiphonOrbCharged";
    public const string ChargedOrbItPath = "Metadata/Items/Currency/Mods/siphon-orb/SiphonOrbCharged.it";
    public const string ChargedOrbVisualId = "SiphonOrbCharged";
    public const string ChargedOrbIconPath = "Art/2DItems/Currency/Mods/siphon-orb/SiphonOrbCharged.dds";
    public const string ChargedOrbIconHeaderPath = "Art/2DItems/Currency/Mods/siphon-orb/SiphonOrbCharged.dds.header";
    public const string ChargedOrbDisplayName = "Charged Orb of Siphoning";
    public const string ChargedOrbDisplayNameZh = "充能汲取石";
    public static string ChargedOrbLocalizedName => L(ChargedOrbDisplayName, ChargedOrbDisplayNameZh);
    public static string ChargedOrbDirections => L("Right click this item then left click a magic or rare item to replace one of its modifiers with the stored modifier.", "右键点击此物品，再左键点击一件魔法或稀有物品，用已储存的词缀替换其一条词缀。");
    public static string ChargedOrbDescription => L("Contains a siphoned modifier. Replaces a chosen modifier on a magic or rare item", "含有一条已吸取的词缀。可替换魔法或稀有物品上的一条选定词缀");

    // Symbolic .datpatch.json keys resolved dynamically from IContentRegistry.RowMap at runtime.
    public const string EmptyOrbPatchKey = "siphon_orb_empty";
    public const string ChargedOrbPatchKey = "siphon_orb_charged";
    public const string EmptyOrbVisualPatchKey = "siphon_orb_empty_visual";
    public const string ChargedOrbVisualPatchKey = "siphon_orb_charged_visual";
    public const string EmptyOrbCurrencyPatchKey = "siphon_orb_empty_currency";
    public const string ChargedOrbCurrencyPatchKey = "siphon_orb_charged_currency";

    // Deterministic MurmurHash2 (seed 0) hashes of the metadata paths (0 collisions against stock BaseItemTypes).
    public const uint EmptyOrbTypeHash = 0xF50607F2u;   // 4110813170
    public const uint ChargedOrbTypeHash = 0x0A19E557u; // 169469271

    // Collision-free 16-bit ItemVisualIdentity.HASH16 keys verified against stock 3.29 rows.
    public const ushort EmptyOrbVisualHash16 = 0xD501;   // 54529
    public const ushort ChargedOrbVisualHash16 = 0xD502; // 54530

    public const ushort EmptyOrbMaxStack = 20;
    public const ushort ChargedOrbMaxStack = 1;

    public const string StackableCurrencyClassName = "StackableCurrency";
    public const int StackableCurrencyClassRow = 30;
    public const int CurrencyModDomain = 43;
    public const string MagicOrRareTargetAction = "remove_random_mod";

    /// <summary>Number of explicit affix rows visible per page in <c>SiphonPicker.ui</c>.</summary>
    public const int MaxPickerAffixRows = 6;
    public const int MaxAffixes = 255;
    // Reserved for an unavailable native picker. Never a modifier selection.
    public const int PickerUnavailable = -1;

    public static bool ValidToken(string? token) =>
        token is { Length: 39 } && token.StartsWith("siphon-", StringComparison.Ordinal)
        && Guid.TryParseExact(token.AsSpan(7), "N", out _);
}

/// <summary>Operational mode of the Recombinator-style <c>SiphonPicker.ui</c> modal.</summary>
public enum SiphonPickerMode
{
    /// <summary>Empty Orb of Siphoning: choose an explicit modifier on the source item to steal into a Charged Orb.</summary>
    Steal = 0,

    /// <summary>Charged Orb of Siphoning: choose a compatible explicit modifier on the destination item to replace with the stored modifier.</summary>
    Imbue = 1,
}

/// <summary>Wire DTO describing a stored modifier carried by a Charged Orb of Siphoning.</summary>
public sealed record SiphonStoredAffixDto(
    string ModId,
    string DisplayName,
    string StatText,
    bool IsPrefix,
    bool IsSuffix,
    string Group,
    int Tier,
    IReadOnlyList<int> RolledValues)
{
    public string SlotTag => IsPrefix ? "Prefix" : IsSuffix ? "Suffix" : "Mod";
}

/// <summary>Wire DTO representing one selectable modifier row inside <c>SiphonPicker.ui</c>.</summary>
public sealed record SiphonAffixOption(
    int Index,
    string ModId,
    string DisplayName,
    string StatText,
    bool IsPrefix,
    bool IsSuffix,
    string Group,
    int Tier,
    IReadOnlyList<int> RolledValues,
    bool Selectable = true,
    string? DisabledReason = null)
{
    public string SlotTag => IsPrefix ? "Prefix" : IsSuffix ? "Suffix" : "Mod";
}

/// <summary>Server -&gt; Client: opens (or refreshes) the native <c>SiphonPicker.ui</c> modal.</summary>
public sealed record OpenSiphonPicker(
    string SessionToken,
    SiphonPickerMode Mode,
    uint CurrencyInventoryId,
    uint CurrencyItemId,
    uint TargetInventoryId,
    uint TargetItemId,
    string TargetItemName,
    string TargetBaseType,
    string TargetRarity,
    SiphonStoredAffixDto? StoredAffix,
    IReadOnlyList<SiphonAffixOption> Affixes,
    string PromptText);

/// <summary>Client -&gt; Server: a confirmed zero-based index or <see cref="SiphonProtocol.PickerUnavailable"/>.</summary>
public sealed record SelectSiphonAffixRequest(
    string SessionToken,
    int AffixIndex);

/// <summary>Client -&gt; Server: player cancelled the open Siphon Picker modal without consuming any orb.</summary>
public sealed record CancelSiphonPicker(
    string SessionToken);

/// <summary>Server -&gt; Client: outcome of a Steal, Imbue, or Cancel operation.</summary>
public sealed record SiphonResultNotification(
    string SessionToken,
    bool Success,
    SiphonPickerMode Mode,
    string Message,
    SiphonStoredAffixDto? ResultingStoredAffix = null,
    uint? CreatedChargedItemId = null,
    bool ClosePicker = true);
