using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

public enum PrestigeReward { Life, Mana, MovementSpeed, Gold }

public sealed record PrestigeSettings
{
    public int BaseLevel { get; init; } = 80;
    public int LevelsPerRank { get; init; } = 2;
    public int LevelCap { get; init; } = 100;
    public Dictionary<string, int> RankLevelOverrides { get; init; } = [];
    public bool RequireKitava { get; init; } = true;
    public bool AllowChatConfirmation { get; init; } = true;
    public bool RankShimmer { get; init; } = true;
    public int HeirloomRank { get; init; } = 5;
    public int MaxBonusPicks { get; init; } = 10;
    public int LifePerPick { get; init; } = 5;
    public int MaxLifePicks { get; init; } = 5;
    public int ManaPerPick { get; init; } = 5;
    public int MaxManaPicks { get; init; } = 5;
    public int MovementSpeedPerPick { get; init; } = 1;
    public int MaxMovementSpeedPicks { get; init; } = 5;
    public int BaseGold { get; init; } = 5000;
    public int GoldPerRank { get; init; } = 1000;
    public string Language { get; init; } = "en";
}

public sealed record PrestigeLife(int Rank, int ActualLevel, int RequiredLevel, string Ascendancy,
    PrestigeReward Reward, int Value, bool HeirloomMilestone, bool LevelHundredMilestone);

public sealed record PrestigeHistory
{
    public PrestigeLife[] Lives { get; init; } = [];
    public int Rank => Lives.Length;

    public int Total(PrestigeReward reward) => (int)Math.Min(int.MaxValue,
        Lives.Where(life => life.Reward == reward).Sum(life => (long)life.Value));
}

public static class PrestigeRules
{
    public const string Key = "prestige.history.v1";

    public static void ValidateSettings(PrestigeSettings settings)
    {
        if (settings.LevelsPerRank < 1)
            throw new FormatException("levelsPerRank must be at least 1.");
        foreach (var (key, value) in settings.RankLevelOverrides)
        {
            if (!int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out int rank) || rank < 1 ||
                key != rank.ToString(CultureInfo.InvariantCulture))
                throw new FormatException($"rankLevelOverrides key '{key}' must be a positive rank such as '1' or '2'.");
            if (value is < 2 or > 100)
                throw new FormatException($"rankLevelOverrides rank {rank} must require a level between 2 and 100.");
            if (rank == 1) continue;
            int prior = RequiredLevel(settings, rank - 1);
            int minimum = Math.Min(settings.LevelCap, prior + 1);
            if (value < minimum)
                throw new FormatException($"rankLevelOverrides rank {rank} must require at least level {minimum}.");
        }
    }

    public static int RequiredLevel(PrestigeSettings settings, int nextRank)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(nextRank, 1);
        int level = Math.Min(settings.LevelCap, settings.RankLevelOverrides.GetValueOrDefault("1", settings.BaseLevel));
        // A valid curve increases by at least one each time, so even a very late rank takes at most 99 iterations.
        for (int rank = 2; rank <= nextRank && level < settings.LevelCap; rank++)
            level = Math.Min(settings.LevelCap, settings.RankLevelOverrides.GetValueOrDefault(
                rank.ToString(CultureInfo.InvariantCulture), level + settings.LevelsPerRank));
        return level;
    }

    /// <summary>Original four-argument eligibility check (English); kept binary-compatible for precompiled callers.</summary>
    public static string? Eligibility(PrestigeSettings settings, PrestigeHistory history, int actualLevel, bool earnedKitava) =>
        Eligibility(settings, history, actualLevel, earnedKitava, zh: false);

    /// <summary>Eligibility check with an explicit reply language; the original signature is kept as an overload.</summary>
    public static string? Eligibility(PrestigeSettings settings, PrestigeHistory history, int actualLevel, bool earnedKitava, bool zh)
    {
        if (actualLevel is < 1 or > 100) return (zh ? "角色存档等级无效。" : "The saved character level is invalid.");
        int level = RequiredLevel(settings, history.Rank + 1);
        if (actualLevel < level) return (zh ? $"达到 {level} 级即可获得转生等级 {history.Rank + 1}。" : $"Reach level {level} to earn prestige rank {history.Rank + 1}.");
        if (settings.RequireKitava && !earnedKitava) return (zh ? "请在本次周目中击败第十章的首领奇塔弗。" : "Defeat Act 10 Kitava in this life.");
        return null;
    }

    public static int RewardValue(PrestigeSettings settings, int nextRank, PrestigeReward reward) => reward switch
    {
        PrestigeReward.Life => settings.LifePerPick,
        PrestigeReward.Mana => settings.ManaPerPick,
        PrestigeReward.MovementSpeed => settings.MovementSpeedPerPick,
        PrestigeReward.Gold => (int)Math.Min(int.MaxValue, settings.BaseGold + (nextRank - 1L) * settings.GoldPerRank),
        _ => throw new ArgumentOutOfRangeException(nameof(reward))
    };

    /// <summary>Original four-argument reward check (English); kept binary-compatible for precompiled callers.</summary>
    public static string? RewardError(PrestigeSettings settings, PrestigeHistory history, PrestigeReward reward) =>
        RewardError(settings, history, reward, zh: false);

    /// <summary>Reward check with an explicit reply language; the original signature is kept as an overload.</summary>
    public static string? RewardError(PrestigeSettings settings, PrestigeHistory history, PrestigeReward reward, bool zh)
    {
        if (reward == PrestigeReward.Gold) return null;
        int cap = reward switch
        {
            PrestigeReward.Life => settings.MaxLifePicks,
            PrestigeReward.Mana => settings.MaxManaPicks,
            PrestigeReward.MovementSpeed => settings.MaxMovementSpeedPicks,
            _ => throw new ArgumentOutOfRangeException(nameof(reward))
        };
        if (history.Lives.Count(life => life.Reward != PrestigeReward.Gold) >= settings.MaxBonusPicks)
            return (zh ? "所有永久加成的选择次数已用完。" : "All permanent bonus choices have been used.");
        if (history.Lives.Count(life => life.Reward == reward) >= cap)
            return (zh ? "该永久加成已达上限。" : "This permanent bonus has reached its limit.");
        return null;
    }

    /// <summary>Original seven-argument retirement (English); kept binary-compatible for precompiled callers.</summary>
    public static PrestigeHistory Retire(PrestigeSettings settings, PrestigeHistory history, int actualLevel,
        bool earnedKitava, string ascendancy, PrestigeReward reward) =>
        Retire(settings, history, actualLevel, earnedKitava, ascendancy, reward, zh: false);

    /// <summary>Retirement with an explicit reply language; the original signature is kept as an overload.</summary>
    public static PrestigeHistory Retire(PrestigeSettings settings, PrestigeHistory history, int actualLevel,
        bool earnedKitava, string ascendancy, PrestigeReward reward, bool zh)
    {
        // Eligibility/RewardError text is user-facing and may be localized; the exception message is a diagnostic
        // that goes to the server log, so it always uses the English reason.
        string? reason = Eligibility(settings, history, actualLevel, earnedKitava) ?? RewardError(settings, history, reward);
        if (reason is not null) throw new InvalidOperationException("Prestige eligibility check failed: " + reason);
        int rank = history.Rank + 1, required = RequiredLevel(settings, rank);
        var life = new PrestigeLife(rank, actualLevel, required, string.IsNullOrWhiteSpace(ascendancy) ? "Unascended" : ascendancy,
            reward, RewardValue(settings, rank, reward),
            HeirloomMilestone: rank >= settings.HeirloomRank && !history.Lives.Any(previous => previous.HeirloomMilestone),
            LevelHundredMilestone: required == 100 && !history.Lives.Any(previous => previous.LevelHundredMilestone));
        return new PrestigeHistory { Lives = [.. history.Lives, life] };
    }

    // Use primitive JSON nodes so the default serializer never caches a type from a hot-reloaded mod.
    public static string Write(PrestigeHistory history)
    {
        var records = new JsonArray();
        foreach (var life in history.Lives)
            records.Add(new JsonObject
            {
                ["rank"] = life.Rank, ["actualLevel"] = life.ActualLevel, ["requiredLevel"] = life.RequiredLevel,
                ["ascendancy"] = life.Ascendancy, ["reward"] = life.Reward.ToString(), ["value"] = life.Value,
                ["heirloomMilestone"] = life.HeirloomMilestone, ["levelHundredMilestone"] = life.LevelHundredMilestone
            });
        return records.ToJsonString();
    }

    public static PrestigeHistory Read(string? json)
    {
        if (json is null) return new PrestigeHistory();
        try
        {
            using var document = JsonDocument.Parse(json);
            var lives = new List<PrestigeLife>();
            foreach (var row in document.RootElement.EnumerateArray())
            {
                int rank = row.GetProperty("rank").GetInt32();
                int actual = row.GetProperty("actualLevel").GetInt32();
                int required = row.GetProperty("requiredLevel").GetInt32();
                string? ascendancy = row.GetProperty("ascendancy").GetString();
                string? choice = row.GetProperty("reward").GetString();
                int value = row.GetProperty("value").GetInt32();
                if (rank != lives.Count + 1 || required is < 2 or > 100 || actual < required || actual > 100 ||
                    ascendancy is null || !Enum.TryParse<PrestigeReward>(choice, out var reward) ||
                    choice != reward.ToString() || !Enum.IsDefined(reward) || value < 0)
                    throw new InvalidDataException("The prestige history contains an invalid life.");
                lives.Add(new(rank, actual, required, ascendancy, reward, value,
                    row.GetProperty("heirloomMilestone").GetBoolean(), row.GetProperty("levelHundredMilestone").GetBoolean()));
            }
            return new PrestigeHistory { Lives = [.. lives] };
        }
        catch (Exception ex) when (ex is JsonException or FormatException or KeyNotFoundException or InvalidOperationException)
        {
            throw new InvalidDataException("The saved prestige history could not be read.", ex);
        }
    }
}
