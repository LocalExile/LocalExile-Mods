using System;
using System.Collections.Generic;

namespace Necropolis;

/// <summary>
/// Shared wire messages exchanged between <c>necropolis.dll</c> (Gateway) and
/// <c>necropolis.Client.dll</c> (LECE 1.6.0+) over channel <c>"necropolis"</c>.
/// Compiled into both assemblies with zero external dependencies.
/// </summary>
public static class NecropolisProtocol
{
    public const string Channel = "necropolis";

    // Carried by every MorgueStateSyncMsg from a server half that supports the
    // generation-bearing owner epoch protocol. 0 (a missing field on the wire) is an
    // older server. This is channel-local on purpose: LECE's ServerHandshake event is
    // not channel-scoped and another mod's reply must not gate this mod's state.
    public const int StateEpochProtocolVersion = 1;

    // Server -> Client message types
    public const string MsgOpenMorgue = "OpenMorgue";
    public const string MsgMorgueState = "MorgueState";
    public const string MsgCoffinToast = "CoffinToast";

    // Client -> Server message types
    public const string MsgRequestState = "RequestState";
    public const string MsgCollectFromInventory = "CollectFromInventory";
    public const string MsgWithdrawToInventory = "WithdrawToInventory";
    public const string MsgBuryCoffin = "BuryCoffin";
    public const string MsgUnburyCoffin = "UnburyCoffin";
    public const string MsgAutoBury = "AutoBury";
    public const string MsgExecuteCraft = "ExecuteCraft";
    public const string MsgClaimReward = "ClaimReward";
    public const string MsgSetAutoLoot = "SetAutoLoot";
    public const string MsgSetToastDuration = "SetToastDuration";
    public const string MsgSetAutoDeleteFilter = "SetAutoDeleteFilter";
    public const string MsgDeleteCoffins = "DeleteCoffins";
    public const string MsgEstimateCraftResult = "EstimateCraftResult";
}

// -------------------------------------------------------------------------
// Client -> Server requests
// -------------------------------------------------------------------------

public sealed record MorgueRequestStateMsg(
    string? ArchetypeOverride = null,
    bool? ClientCanRenderChinese = null,
    string? StateToken = null,
    long StateGeneration = 0);

public sealed record MorgueCollectMsg();

public sealed record MorgueWithdrawMsg(long LockerId, List<long>? LockerIds = null);

public sealed record MorgueBuryMsg(int SlotId, long LockerId);

public sealed record MorgueUnburyMsg(int SlotId);

public sealed record MorgueAutoBuryMsg(int MaxCount = 64);

public sealed record MorgueCraftMsg(string? ArchetypeOverride = null);

public sealed record MorgueClaimMsg(long TrayId);

public sealed record MorgueSetAutoLootMsg(bool Enabled);

public sealed record MorgueSetToastDurationMsg(float DurationSec);

public sealed record MorgueSetAutoDeleteFilterMsg(bool Enabled, List<string> Rules, int MinItemLevel = 0);

public sealed record MorgueDeleteCoffinsMsg(List<long>? LockerIds = null, List<string>? FilterRules = null);

public sealed record MorgueEstimateCraftResultMsg(
    string? ArchetypeOverride = null,
    string? RequestId = null);

// -------------------------------------------------------------------------
// Server -> Client state sync
// -------------------------------------------------------------------------

public sealed record MorgueOpenMsg(bool Open, string Mode = "craft");

public sealed record CoffinToastMsg(
    int ItemLevel,
    string Category,
    string Tag,
    string SummaryText,
    bool IsDeleted = false,
    int OwnedCount = 0,
    string? SummaryTextZh = null);

public sealed record MorgueLockerItemDto(
    long Id,
    int CorpseLevel,
    string CorpseType,
    string ModId,
    string ModText,
    string MonsterName,
    bool IsAdjacencyBuffer,
    string? ModTextZh = null);

public sealed record MorgueGraveDto(
    int SlotId,
    int CorpseLevel,
    string CorpseType,
    string ModId,
    string ModText,
    string MonsterName,
    double EffectMultiplier,
    string? ModTextZh = null);

public sealed record MorgueBasePreviewDto(
    string Name,
    double ProbabilityPct);

public sealed record MorgueTagEffectDto(
    string Tag,
    double WeightBonusPct,
    double TierRating,
    double CondensingPct,
    string? TierCutHint = null);

public sealed record MorguePreviewDto(
    int CorpseCount,
    int AverageCorpseLevel,
    int FinalItemLevel,
    string TargetCraftItemTypeName,
    List<MorgueBasePreviewDto> TopBases,
    List<MorgueTagEffectDto> TagEffects,
    double GlobalTierRating,
    int ExplicitModDelta,
    int QualityBonus,
    double FractureChancePct,
    double AdditionalCopyChancePct,
    double SplitChancePct,
    double MirrorChancePct,
    bool CorruptItem,
    double CorruptedImplicitChancePct,
    bool AddShaperOrElderInfluence,
    bool AddConquerorInfluence,
    double UniqueCraftChancePct,
    string? UniqueFamily,
    double PrefixWeightBonusPct = 0,
    double SuffixWeightBonusPct = 0,
    int ExplicitValueRerolls = 0,
    int BaseDefenceRerolls = 0,
    int ImplicitRerolls = 0,
    int SocketRerolls = 0,
    int LinkRerolls = 0,
    int MinLinkedSockets = 0,
    int RollBaseHigherLevelCount = 0,
    List<string>? SpecialEffects = null,
    string? GlobalTierCutHint = null,
    int MaxPossibleBaseSockets = 6,
    string? UniqueFamilyId = null);

public sealed record MorgueTagSimOddsDto(
    string Tag,
    double Chance1PlusPct,
    double Chance2PlusPct,
    double Chance3PlusPct,
    double BaselineChance1PlusPct = 0);

public sealed record MorgueSimulationDto(
    int Iterations,
    double AvgExplicitMods,
    List<MorgueTagSimOddsDto> TagOdds);

public sealed record MorgueTrayItemDto(
    long Id,
    string Name,
    string BaseName,
    string Rarity,
    int ItemLevel,
    int Quality,
    int FracturedCount,
    bool Split,
    bool Mirrored,
    bool Corrupted,
    List<string> Mods,
    string ItemClass = "");

public sealed record MorgueStateSyncMsg(
    List<MorgueLockerItemDto> LockerCoffins,
    List<MorgueGraveDto> BuriedGraves,
    MorguePreviewDto? Preview,
    List<MorgueTrayItemDto> RewardTray,
    string SelectedArchetype,
    List<string> AvailableArchetypes,
    string? StatusToast = null,
    int InventoryCoffinCount = 0,
    bool IsInHideout = false,
    bool AutoCollectEnabled = true,
    float ToastDurationSec = 3.5f,
    bool ShowHideoutWidget = true,
    bool AutoDeleteEnabled = false,
    IReadOnlyList<string>? AutoDeleteRules = null,
    double AdjacencyEffectMultiplier = 1.0,
    int AutoDeleteMinItemLevel = 0,
    MorgueSimulationDto? Simulation = null,
    string Language = "en",
    string? DisplayLanguage = null,
    string? StateToken = null,
    string? OwnerKey = null,
    string? SimulationRequestId = null,
    long StateGeneration = 0,
    int StateEpochProtocol = 0);

/// <summary>
/// One client owner epoch: the random token identifies one concrete client instance/rotation
/// and Generation orders rotations in a way that can survive a client-only mod reload.
///</summary>
public readonly record struct NecropolisStateEpoch(string Token, long Generation);

/// <summary>
/// Thread-safe per-player owner epoch storage. The compare-and-replace decision and the
/// accepted side effects run under one gate, so an older request that lost the race cannot
/// later mutate per-player state or emit a snapshot from the newer epoch.
///</summary>
public sealed class NecropolisStateEpochTable<TKey> where TKey : notnull
{
    readonly object _gate = new();
    readonly Dictionary<TKey, NecropolisStateEpoch> _epochs = new();

    public static string? NormalizeToken(string? token) =>
        !string.IsNullOrWhiteSpace(token) && token.Length <= 64
        && token.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')
            ? token : null;

    /// <summary>
    /// Admits <paramref name="generation"/> for <paramref name="key"/> and, when admitted,
    /// runs <paramref name="onAccepted"/> while the table gate is still held. The callback
    /// must be short, synchronous and local-memory only: no I/O, blocking, throwing, or
    /// calls that can re-enter the caller's bridge/handler code. It must not call back into
    /// this table; the compare/replace and the accepted side effects are one critical section.
    /// </summary>
    public bool TryAccept(TKey key, string? token, long generation, Action? onAccepted = null)
    {
        string? normalized = NormalizeToken(token);
        if (normalized is null || generation <= 0)
            return false;

        lock (_gate)
        {
            if (_epochs.TryGetValue(key, out NecropolisStateEpoch current))
            {
                if (generation < current.Generation)
                    return false;
                if (generation == current.Generation && !string.Equals(normalized, current.Token, StringComparison.Ordinal))
                    return false;
                if (generation == current.Generation)
                {
                    onAccepted?.Invoke();
                    return true;
                }
            }

            _epochs[key] = new NecropolisStateEpoch(normalized, generation);
            onAccepted?.Invoke();
            return true;
        }
    }

    public NecropolisStateEpoch Snapshot(TKey key)
    {
        lock (_gate)
            return _epochs.TryGetValue(key, out NecropolisStateEpoch epoch) ? epoch : default;
    }

    public bool Remove(TKey key)
    {
        lock (_gate)
            return _epochs.Remove(key);
    }

    public void Clear()
    {
        lock (_gate)
            _epochs.Clear();
    }

    public int Count
    {
        get { lock (_gate) return _epochs.Count; }
    }
}
