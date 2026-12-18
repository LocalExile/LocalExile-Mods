using System.Collections.Concurrent;
using System.Text.Json;
using GameServer.Modding;

namespace LocalExile.Mods.Necropolis;

public sealed record NecropolisSettings(
    double CorpseDropChance = 0.003,
    double AllflameDropChance = 0.0035,
    double DevotedModChance = 0.18,
    int MaxMorgueCorpses = 64,
    int MeatsackMoreLifePct = 500,
    bool DevCommands = false);

public sealed class CorpseEntry
{
    public int Id { get; set; }
    public string MonsterName { get; set; } = "Haunted Spirit";
    /// <summary>The monster's MonsterVarieties id (null for corpses kept before it was recorded).</summary>
    public string? VarietyId { get; set; }
    public string Family { get; set; } = "Undead";
    public int Level { get; set; } = 68;
    public string ModId { get; set; } = "";
    public string ModDisplay { get; set; } = "";
}

public sealed class CharacterNecropolisState
{
    public int NextCorpseId { get; set; } = 1;
    public List<CorpseEntry> Morgue { get; set; } = [];
    public Dictionary<int, CorpseEntry> Graves { get; set; } = [];
    public string SelectedItemType { get; set; } = "BodyArmour";
    /// <summary>The base chosen in the Tome for the selected item type (a BaseItemTypes id), or null for any.</summary>
    public string? SelectedBaseId { get; set; }
    /// <summary>The grave the Tome was opened on: the craft takes its connected corpses.</summary>
    public int TomeSlot { get; set; } = -1;
    public int TotalCrafted { get; set; }
    public int TotalCorpsesCollected { get; set; }
    /// <summary>Tier value (<c>monster_necropolis_mod_value_+%</c>) of the Haunted monsters killed since the last Lanterns:
    /// raises the chance of Devoted modifiers, as killing higher tiers did in retail.</summary>
    public int AnguishScore { get; set; }
}

public sealed partial class NecropolisMod : IMod, IDisposable
{
    public const string ModId = "necropolis-league";
    public const string HubAreaId = "NecropolisLeague";
    public const int NecropolisUnlockedLeagueFlag = 419; // SpecialMapPins row 8 __col2
    public const int NecropolisLockerLeagueFlag = 420;   // NecropolisLockerUnlocked: NecropolisLocker.ot Targetable.required_league_quest_flag

    static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    IModContext _mod = null!;
    NecropolisSettings _settings = new();
    readonly CancellationTokenSource _stopping = new();
    readonly ConcurrentDictionary<string, CharacterNecropolisState> _states = new(StringComparer.OrdinalIgnoreCase);
    string _saveDir = Path.Combine("data", "mods", ModId);

    public void Load(IModContext mod)
    {
        _mod = mod;
        _settings = mod.Settings<NecropolisSettings>();
        _saveDir = Path.Combine("data", "mods", mod.Manifest.Id);
        Directory.CreateDirectory(_saveDir);

        NecropolisData.Load();
        _mod.Log($"necropolis: loaded {NecropolisData.CraftMods.Count} craft mods, {NecropolisData.ItemTypes.Count} item types, {NecropolisData.Allflames.Count} allflames");
        var lanternMods = LanternModCatalog.Mods;
        _mod.Log(lanternMods.Count == 0
            ? "necropolis: no retail Lantern modifiers in the client tables; using the curated ones"
            : $"necropolis: Lantern modifiers: {lanternMods.Count(m => !m.Devoted)} Haunted, {lanternMods.Count(m => m.Devoted)} Devoted ({LanternModCatalog.Excluded} left out: an effect with no rule yet); e.g. "
              + string.Join(" / ", lanternMods.Where((m, i) => i % 61 == 0).Take(4).Select(m => $"{m.TierName} {m.Id}: {m.Description}")));

        string id = mod.Manifest.Id;
        HookHub(id);
        HookCorpses(id);
        HookLantern(id);
        HookAllflame(id);
        HookLece(id);
        HookPreEntry(id);
        HookCommands(id);
        HookCraftSim(id);
    }

    public void Dispose()
    {
        try { _stopping.Cancel(); } catch { }
        _stopping.Dispose();
    }

    /// <summary>The character's own id (Character.Id): a deleted and recreated character, or names that sanitise alike,
    /// never share a save. A character without one (never expected) falls back to its account and name.</summary>
    static string CharacterKey(Player player) =>
        player.Character.Id is { } id ? "c_" + id.ToString("N") : NameKey(player);

    /// <summary>The key saves had before they were keyed by Character.Id: account and character name, sanitised.</summary>
    static string NameKey(Player player)
    {
        string raw = $"{Program.PlayerOf(player).Account}_{player.Character.Name}";
        var chars = raw.Select(c => char.IsLetterOrDigit(c) || c is '_' or '-' ? c : '_').ToArray();
        return new string(chars);
    }

    CharacterNecropolisState StateOf(Player player)
    {
        string key = CharacterKey(player);
        return _states.GetOrAdd(key, k => LoadState(k, NameKey(player)));
    }

    CharacterNecropolisState LoadState(string key, string? legacyKey = null)
    {
        string path = Path.Combine(_saveDir, key + ".json");
        // A save from before Character.Id keys: taken over once, its old file kept as .migrated.
        if (!File.Exists(path) && legacyKey is not null && legacyKey != key && File.Exists(Path.Combine(_saveDir, legacyKey + ".json")))
        {
            try
            {
                File.Copy(Path.Combine(_saveDir, legacyKey + ".json"), path);
                File.Move(Path.Combine(_saveDir, legacyKey + ".json"), Path.Combine(_saveDir, legacyKey + ".json.migrated"), overwrite: true);
                _mod.Log($"necropolis: save {legacyKey} moved to {key}");
            }
            catch (Exception ex) { _mod.Log($"necropolis: failed moving save {legacyKey} to {key}: {ex.Message}"); }
        }
        if (!File.Exists(path)) return new CharacterNecropolisState();
        try
        {
            return JsonSerializer.Deserialize<CharacterNecropolisState>(File.ReadAllText(path)) ?? new CharacterNecropolisState();
        }
        catch (Exception ex)
        {
            _mod.Log($"necropolis: failed loading state {key}: {ex.Message}");
            return new CharacterNecropolisState();
        }
    }

    /// <summary>Writes the character's state atomically (a temporary file moved over the save), one write at a time per
    /// character, so a crash never leaves a cut save and an older state never lands after a newer one.</summary>
    void SaveState(Player player)
    {
        string key = CharacterKey(player);
        if (!_states.TryGetValue(key, out var state)) return;
        string path = Path.Combine(_saveDir, key + ".json");
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            lock (state)
            {
                File.WriteAllText(temp, JsonSerializer.Serialize(state, JsonOpts));
                File.Move(temp, path, overwrite: true);
            }
        }
        catch (Exception ex)
        {
            _mod.Log($"necropolis: failed saving state {key}: {ex.Message}");
            try { File.Delete(temp); } catch { }
        }
    }

    /// <summary>Background work (no caller waits for it): skipped once the mod is unloading, given the unload token, and
    /// any failure logged instead of lost.</summary>
    void RunInBackground(string what, Func<CancellationToken, Task> work)
    {
        var token = _stopping.Token;
        _ = Task.Run(async () =>
        {
            if (token.IsCancellationRequested) return;
            try { await work(token); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception ex) { _mod.Log($"necropolis: {what} failed: {ex}"); }
        });
    }

    static bool IsHub(Player player) =>
        string.Equals(player.Layout.Id, HubAreaId, StringComparison.OrdinalIgnoreCase);

    /// <summary>An area the Lantern of Arimor covers (LanternAreas: the campaign's zones and the Atlas maps): its packs are
    /// Haunted or Devoted, its monsters can carry Unresolved Anguish and drop Embers, and its doors show the medallions.</summary>
    static bool IsCombatArea(Player player) =>
        !Game.InTown(player) && !Game.OwnHideout(player) && LanternAreas().Contains(player.Layout.Hash);

    static Task Tell(Player player, string text) =>
        Program.PlayerOf(player).Send(
            GameServer.Core.Protocol.Instance.InstanceChat.ChatLine($"[Necropolis] {text}"),
            "0x0017 necropolis notice");
}
