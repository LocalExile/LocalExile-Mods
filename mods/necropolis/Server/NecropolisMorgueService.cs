using System.Collections.Concurrent;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using Microsoft.Data.Sqlite;

namespace Necropolis;

public sealed record LockerCoffinEntry(
    long Id,
    Item Item,
    NecropolisCoffinData Data,
    string CreatedAt);

public sealed record RewardTrayEntry(
    long Id,
    Item Item,
    string CreatedAt);

public sealed record MorgueCraftOutcome(
    bool Success,
    string? Error,
    NecropolisCraftResult? Result,
    IReadOnlyList<RewardTrayEntry> TrayItems);

/// <summary>
/// Persistent Morgue service backed by <c>world.db</c>:
/// <list type="bullet">
/// <item><c>necropolis_coffin_locker</c> — unlimited persistent coffin storage synced with <c>NecropolisStorage1</c> (row 85).</item>
/// <item><c>necropolis_morgue_slots</c> — 64-slot graveyard layout (<c>NecropolisGraveyardGraph</c>).</item>
/// <item><c>necropolis_reward_tray</c> — persistent output buffer for crafted items (including Split / Mirrored / Copy).</item>
/// </list>
/// </summary>
public sealed class NecropolisMorgueService
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    readonly Lock _dbLock = new();
    readonly Action<NecropolisSettings>? _saveToWaypoint;
    readonly ConcurrentDictionary<(string Account, string League), (bool Enabled, List<string> Rules, int MinItemLevel)> _autoDeleteCache = new();
    volatile NecropolisSettings _settings;
    bool _schemaEnsured;

    public NecropolisMorgueService(
        NecropolisSettings? initialSettings = null,
        Action<NecropolisSettings>? saveToWaypoint = null)
    {
        _settings = NecropolisSettings.Clamp(initialSettings ?? new NecropolisSettings());
        _saveToWaypoint = saveToWaypoint;
        SyncSettingsToDb(_settings);
    }

    public NecropolisSettings GetSettings() => _settings;

    static string WorldDbPath => GameData.DefaultPath;

    SqliteConnection OpenConnection()
    {
        var conn = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = WorldDbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
        }.ToString());
        conn.Open();
        EnsureSchemaLocked(conn);
        return conn;
    }

    void EnsureSchemaLocked(SqliteConnection conn)
    {
        if (_schemaEnsured)
            return;

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS "necropolis_morgue_slots" (
                "character_id" TEXT NOT NULL,
                "slot_id" INTEGER NOT NULL CHECK ("slot_id" >= 0 AND "slot_id" < 64),
                "item_json" TEXT NOT NULL,
                "updated_at" TEXT NOT NULL,
                PRIMARY KEY ("character_id", "slot_id")
            );
            CREATE TABLE IF NOT EXISTS "necropolis_reward_tray" (
                "id" INTEGER PRIMARY KEY AUTOINCREMENT,
                "character_id" TEXT NOT NULL,
                "item_json" TEXT NOT NULL,
                "created_at" TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS "idx_necropolis_reward_tray_char"
                ON "necropolis_reward_tray" ("character_id");
            CREATE TABLE IF NOT EXISTS "necropolis_coffin_locker" (
                "id" INTEGER PRIMARY KEY AUTOINCREMENT,
                "account_id" TEXT NOT NULL,
                "league" TEXT NOT NULL,
                "coffin_json" TEXT NOT NULL,
                "corpse_level" INTEGER NOT NULL,
                "mod_id" TEXT NOT NULL,
                "corpse_type" TEXT NOT NULL,
                "created_at" TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS "idx_necropolis_coffin_locker_owner"
                ON "necropolis_coffin_locker" ("account_id", "league");
            CREATE TABLE IF NOT EXISTS "necropolis_settings" (
                "key" TEXT PRIMARY KEY,
                "value" REAL NOT NULL,
                "description" TEXT
            );
            CREATE TABLE IF NOT EXISTS "necropolis_auto_delete_filter" (
                "account_id" TEXT NOT NULL,
                "league" TEXT NOT NULL,
                "enabled" INTEGER NOT NULL DEFAULT 0,
                "rules_json" TEXT NOT NULL DEFAULT '[]',
                "min_item_level" INTEGER NOT NULL DEFAULT 0,
                "updated_at" TEXT NOT NULL,
                PRIMARY KEY ("account_id", "league")
            );
            """;
        cmd.ExecuteNonQuery();

        using (var pragma = conn.CreateCommand())
        {
            pragma.CommandText = "PRAGMA table_info(\"necropolis_auto_delete_filter\");";
            bool hasMinIlvl = false;
            using (var r = pragma.ExecuteReader())
            {
                while (r.Read())
                {
                    if (string.Equals(r.GetString(1), "min_item_level", StringComparison.OrdinalIgnoreCase))
                    {
                        hasMinIlvl = true;
                        break;
                    }
                }
            }
            if (!hasMinIlvl)
            {
                using var alter = conn.CreateCommand();
                alter.CommandText = "ALTER TABLE \"necropolis_auto_delete_filter\" ADD COLUMN \"min_item_level\" INTEGER NOT NULL DEFAULT 0;";
                alter.ExecuteNonQuery();
            }
        }
        _schemaEnsured = true;
    }

    public static string GetCharacterKey(Player player)
    {
        if (player.Character.Id is { } guid && guid != Guid.Empty)
            return guid.ToString("N");
        return Program.PlayerOf(player).Character;
    }

    public static (string AccountId, string League) GetLockerOwner(Player player)
    {
        var mp = Program.PlayerOf(player);
        string account = !string.IsNullOrWhiteSpace(mp.Account) ? mp.Account : mp.Character;
        string league = !string.IsNullOrWhiteSpace(mp.LeagueId) ? mp.LeagueId : "Standard";
        return (account, league);
    }

    public static string SerializeItem(Item item) => JsonSerializer.Serialize(item, JsonOptions);

    public static Item? DeserializeItem(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        return JsonSerializer.Deserialize<Item>(json, JsonOptions);
    }

    // -------------------------------------------------------------------------
    // Settings (Single Source of Truth: Waypoint + Memory + necropolis_settings)
    // -------------------------------------------------------------------------

    const string AutoLootSettingKey = "auto_loot_radius_enabled";
    const string ToastDurationSettingKey = "toast_duration_sec";

    void SyncSettingsToDb(NecropolisSettings s)
    {
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            UpsertSettingLocked(conn, AutoLootSettingKey, s.auto_collect_coffins ? 1.0 : 0.0,
                "Magnetic auto-loot Filled Coffins in radius on maps (0 = off, 1 = on)");
            UpsertSettingLocked(conn, ToastDurationSettingKey, s.toast_duration_sec,
                "Coffin auto-loot toast duration in seconds (0.0 - 10.0)");
        }
    }

    static void UpsertSettingLocked(SqliteConnection conn, string key, double value, string description)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO necropolis_settings (key, value, description)
            VALUES ($k, $v, $d)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
            """;
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$v", value);
        cmd.Parameters.AddWithValue("$d", description);
        cmd.ExecuteNonQuery();
    }

    public double GetAutoCollectRadius() => _settings.auto_collect_radius;

    public double GetAdjacencyEffectMultiplier() => _settings.adjacency_effect_multiplier;

    public bool GetShowHideoutWidget() => _settings.show_hideout_widget;

    public float GetToastDurationSec() => (float)_settings.toast_duration_sec;

    public void SetToastDurationSec(float seconds)
    {
        var next = NecropolisSettings.Clamp(_settings with { toast_duration_sec = seconds });
        if (next == _settings)
            return;
        _settings = next;
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            UpsertSettingLocked(conn, ToastDurationSettingKey, next.toast_duration_sec,
                "Coffin auto-loot toast duration in seconds (0.0 - 10.0)");
        }
        _saveToWaypoint?.Invoke(next);
    }

    public bool GetAutoLootEnabled() => _settings.auto_collect_coffins;

    public (bool Enabled, IReadOnlyList<string> Rules, int MinItemLevel) GetAutoDeleteFilter(Player player)
    {
        var owner = GetLockerOwner(player);
        if (_autoDeleteCache.TryGetValue(owner, out var cached))
            return (cached.Enabled, cached.Rules, cached.MinItemLevel);

        bool enabled = false;
        int minItemLevel = 0;
        List<string> rules = [];
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT enabled, rules_json, min_item_level
                FROM necropolis_auto_delete_filter
                WHERE account_id = $acc AND league = $league
                LIMIT 1
                """;
            cmd.Parameters.AddWithValue("$acc", owner.AccountId);
            cmd.Parameters.AddWithValue("$league", owner.League);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                enabled = reader.GetInt32(0) != 0;
                string json = reader.GetString(1);
                minItemLevel = Math.Clamp(reader.GetInt32(2), 0, 100);
                if (!string.IsNullOrWhiteSpace(json))
                {
                    try { rules = JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? []; }
                    catch (JsonException) { rules = []; }
                }
            }
        }

        var normalized = rules
            .Select(NecropolisCoffinFilter.NormalizeRule)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        _autoDeleteCache[owner] = (enabled, normalized, minItemLevel);
        return (enabled, normalized, minItemLevel);
    }

    public void SetAutoDeleteFilter(Player player, bool enabled, IReadOnlyList<string>? rules, int minItemLevel = 0)
    {
        var owner = GetLockerOwner(player);
        int clampedMinIlvl = Math.Clamp(minItemLevel, 0, 100);
        var normalized = (rules ?? [])
            .Select(NecropolisCoffinFilter.NormalizeRule)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        string json = JsonSerializer.Serialize(normalized, JsonOptions);
        string now = DateTimeOffset.UtcNow.ToString("O");

        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO necropolis_auto_delete_filter (account_id, league, enabled, rules_json, min_item_level, updated_at)
                VALUES ($acc, $league, $en, $json, $minIlvl, $now)
                ON CONFLICT(account_id, league) DO UPDATE SET
                    enabled = excluded.enabled,
                    rules_json = excluded.rules_json,
                    min_item_level = excluded.min_item_level,
                    updated_at = excluded.updated_at
                """;
            cmd.Parameters.AddWithValue("$acc", owner.AccountId);
            cmd.Parameters.AddWithValue("$league", owner.League);
            cmd.Parameters.AddWithValue("$en", enabled ? 1 : 0);
            cmd.Parameters.AddWithValue("$json", json);
            cmd.Parameters.AddWithValue("$minIlvl", clampedMinIlvl);
            cmd.Parameters.AddWithValue("$now", now);
            cmd.ExecuteNonQuery();
        }

        _autoDeleteCache[owner] = (enabled, normalized, clampedMinIlvl);
    }

    public async Task<int> DeleteCoffinsBatchAsync(Player player, IReadOnlyList<long> lockerIds)
    {
        if (lockerIds.Count == 0)
            return 0;

        var owner = GetLockerOwner(player);
        var distinctIds = lockerIds.Where(id => id > 0).Distinct().ToList();
        if (distinctIds.Count == 0)
            return 0;

        int deleted = 0;
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = """
                DELETE FROM necropolis_coffin_locker
                WHERE id = $id AND account_id = $acc AND league = $league
                """;
            var pId = cmd.Parameters.Add("$id", SqliteType.Integer);
            cmd.Parameters.AddWithValue("$acc", owner.AccountId);
            cmd.Parameters.AddWithValue("$league", owner.League);

            foreach (long id in distinctIds)
            {
                pId.Value = id;
                deleted += cmd.ExecuteNonQuery();
            }
            tx.Commit();
        }

        if (deleted > 0)
            await SyncNativeLockerInventoryAsync(player);

        return deleted;
    }

    public async Task<int> DeleteCoffinsByFilterAsync(
        Player player,
        IReadOnlyList<string> rules,
        Func<NecropolisCoffinData, string> formatModText)
    {
        if (rules.Count == 0)
            return 0;

        var coffins = GetLockerCoffins(player);
        var matchingIds = new List<long>();
        foreach (var entry in coffins)
        {
            string modText = formatModText(entry.Data);
            if (NecropolisCoffinFilter.MatchesAnyRule(entry.Data.CraftingModId, modText, rules))
                matchingIds.Add(entry.Id);
        }

        if (matchingIds.Count == 0)
            return 0;

        return await DeleteCoffinsBatchAsync(player, matchingIds);
    }

    public void SetAutoLootEnabled(bool enabled)
    {
        var next = NecropolisSettings.Clamp(_settings with { auto_collect_coffins = enabled });
        if (next == _settings)
            return;
        _settings = next;
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            UpsertSettingLocked(conn, AutoLootSettingKey, enabled ? 1.0 : 0.0,
                "Magnetic auto-loot Filled Coffins in radius on maps (0 = off, 1 = on)");
        }
        _saveToWaypoint?.Invoke(next);
    }

    // -------------------------------------------------------------------------
    // Coffin Locker (necropolis_coffin_locker + NecropolisStorage1 row 85 sync)
    // -------------------------------------------------------------------------

    public List<LockerCoffinEntry> GetLockerCoffins(Player player)
    {
        var (account, league) = GetLockerOwner(player);
        var list = new List<LockerCoffinEntry>();
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT id, coffin_json, created_at
                FROM necropolis_coffin_locker
                WHERE account_id = $acc AND league = $league
                ORDER BY id ASC
                """;
            cmd.Parameters.AddWithValue("$acc", account);
            cmd.Parameters.AddWithValue("$league", league);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                long id = reader.GetInt64(0);
                string json = reader.GetString(1);
                string createdAt = reader.GetString(2);
                var item = DeserializeItem(json);
                if (item is not null && NecropolisCoffin.TryRead(item, out var data) && data is not null)
                    list.Add(new LockerCoffinEntry(id, item, data, createdAt));
            }
        }
        return list;
    }

    public long AddCoffinToLocker(Player player, Item coffin, NecropolisCoffinData data)
    {
        var (account, league) = GetLockerOwner(player);
        string json = SerializeItem(coffin);
        string now = DateTimeOffset.UtcNow.ToString("O");
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO necropolis_coffin_locker
                    (account_id, league, coffin_json, corpse_level, mod_id, corpse_type, created_at)
                VALUES
                    ($acc, $league, $json, $lvl, $mod, $type, $now);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("$acc", account);
            cmd.Parameters.AddWithValue("$league", league);
            cmd.Parameters.AddWithValue("$json", json);
            cmd.Parameters.AddWithValue("$lvl", data.CorpseLevel);
            cmd.Parameters.AddWithValue("$mod", data.CraftingModId);
            cmd.Parameters.AddWithValue("$type", data.CorpseType);
            cmd.Parameters.AddWithValue("$now", now);
            return Convert.ToInt64(cmd.ExecuteScalar());
        }
    }

    public void AddCoffinsToLockerBatch(Player player, IReadOnlyList<(Item Coffin, NecropolisCoffinData Data)> items)
    {
        if (items.Count == 0)
            return;
        if (items.Count == 1)
        {
            AddCoffinToLocker(player, items[0].Coffin, items[0].Data);
            return;
        }

        var (account, league) = GetLockerOwner(player);
        string now = DateTimeOffset.UtcNow.ToString("O");
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO necropolis_coffin_locker
                    (account_id, league, coffin_json, corpse_level, mod_id, corpse_type, created_at)
                VALUES
                    ($acc, $league, $json, $lvl, $mod, $type, $now)
                """;
            var pAcc = cmd.Parameters.Add("$acc", SqliteType.Text);
            var pLeague = cmd.Parameters.Add("$league", SqliteType.Text);
            var pJson = cmd.Parameters.Add("$json", SqliteType.Text);
            var pLvl = cmd.Parameters.Add("$lvl", SqliteType.Integer);
            var pMod = cmd.Parameters.Add("$mod", SqliteType.Text);
            var pType = cmd.Parameters.Add("$type", SqliteType.Text);
            var pNow = cmd.Parameters.Add("$now", SqliteType.Text);

            pAcc.Value = account;
            pLeague.Value = league;
            pNow.Value = now;

            foreach (var (coffin, data) in items)
            {
                pJson.Value = SerializeItem(coffin);
                pLvl.Value = data.CorpseLevel;
                pMod.Value = data.CraftingModId;
                pType.Value = data.CorpseType;
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
        }
    }

    LockerCoffinEntry? PopLockerCoffin(Player player, long? lockerId)
    {
        var (account, league) = GetLockerOwner(player);
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            using var sel = conn.CreateCommand();
            sel.Transaction = tx;
            sel.CommandText = lockerId is long targetId
                ? """
                  SELECT id, coffin_json, created_at
                  FROM necropolis_coffin_locker
                  WHERE id = $id AND account_id = $acc AND league = $league
                  LIMIT 1
                  """
                : """
                  SELECT id, coffin_json, created_at
                  FROM necropolis_coffin_locker
                  WHERE account_id = $acc AND league = $league
                  ORDER BY id ASC
                  LIMIT 1
                  """;
            if (lockerId is long idVal)
                sel.Parameters.AddWithValue("$id", idVal);
            sel.Parameters.AddWithValue("$acc", account);
            sel.Parameters.AddWithValue("$league", league);

            LockerCoffinEntry? entry = null;
            using (var reader = sel.ExecuteReader())
            {
                if (reader.Read())
                {
                    long id = reader.GetInt64(0);
                    string json = reader.GetString(1);
                    string created = reader.GetString(2);
                    var item = DeserializeItem(json);
                    if (item is not null && NecropolisCoffin.TryRead(item, out var data) && data is not null)
                        entry = new LockerCoffinEntry(id, item, data, created);
                }
            }

            if (entry is null)
                return null;

            using var del = conn.CreateCommand();
            del.Transaction = tx;
            del.CommandText = "DELETE FROM necropolis_coffin_locker WHERE id = $id";
            del.Parameters.AddWithValue("$id", entry.Id);
            del.ExecuteNonQuery();
            tx.Commit();
            return entry;
        }
    }

    public async Task<int> CollectCoffinsFromInventoryAsync(Player player) =>
        (await CollectCoffinsWithDetailsAsync(player)).Count;

    public async Task<List<NecropolisCoffinData>> CollectCoffinsWithDetailsAsync(
        Player player,
        Func<NecropolisCoffinData, bool>? shouldAutoDelete = null,
        List<NecropolisCoffinData>? deletedOut = null)
    {
        var inv = global::Game.ItemsOf(player);
        var modPlayer = Program.PlayerOf(player);
        byte[] rows = global::Game.ExpandedInventoryGranted(player)
            ? [PlayerInventories.MainInventory, PlayerInventories.ExpandedInventory]
            : [PlayerInventories.MainInventory];

        var collected = new List<NecropolisCoffinData>();
        foreach (byte row in rows)
        {
            var toMove = new List<(uint ItemId, Item Item, NecropolisCoffinData Data)>();
            foreach (var entry in inv.Items(row))
            {
                if (NecropolisCoffin.TryRead(entry.Item, out var data) && data is not null)
                    toMove.Add((entry.Id, entry.Item, data));
            }
            if (toMove.Count == 0)
                continue;

            var removedIds = new List<uint>(toMove.Count);
            var batchItems = new List<(Item Coffin, NecropolisCoffinData Data)>(toMove.Count);
            foreach (var (itemId, item, data) in toMove)
            {
                if (inv.Remove(row, itemId) is not null)
                {
                    removedIds.Add(itemId);
                    if (shouldAutoDelete is not null && shouldAutoDelete(data))
                    {
                        deletedOut?.Add(data);
                    }
                    else
                    {
                        batchItems.Add((item, data));
                        collected.Add(data);
                    }
                }
            }

            if (batchItems.Count > 0)
                AddCoffinsToLockerBatch(player, batchItems);

            if (removedIds.Count > 0)
            {
                await modPlayer.Send(
                    InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), removedIds, []),
                    $"0x00bf collect {removedIds.Count} coffins to Necropolis Locker");
            }
        }

        if (collected.Count > 0)
            await SyncNativeLockerInventoryAsync(player);

        return collected;
    }

    public async Task<(int Moved, bool InventoryFull)> WithdrawMultipleCoffinsToInventoryAsync(Player player, IReadOnlyList<long> lockerIds)
    {
        if (lockerIds.Count == 0)
            return (0, false);

        var inv = global::Game.ItemsOf(player);
        var modPlayer = Program.PlayerOf(player);
        bool expanded = global::Game.ExpandedInventoryGranted(player);

        var coffinsById = GetLockerCoffins(player).ToDictionary(c => c.Id);
        var toDelete = new List<long>(lockerIds.Count);
        var addedByRow = new Dictionary<byte, (List<uint> Removed, List<InventoryItem> Added)>();
        bool full = false;

        foreach (long id in lockerIds)
        {
            if (id <= 0 || !coffinsById.TryGetValue(id, out var target))
                continue;

            byte? destRow = inv.Fits(PlayerInventories.MainInventory, target.Item, global::Game.ShapeOf)
                ? PlayerInventories.MainInventory
                : (expanded && inv.Fits(PlayerInventories.ExpandedInventory, target.Item, global::Game.ShapeOf)
                    ? PlayerInventories.ExpandedInventory
                    : null);

            if (destRow is not byte row)
            {
                full = true;
                break;
            }

            coffinsById.Remove(id);
            toDelete.Add(id);

            var placed = inv.AddStacked(row, target.Item, global::Game.ShapeOf);
            if (!addedByRow.TryGetValue(row, out var list))
            {
                list = ([], []);
                addedByRow[row] = list;
            }
            foreach (var ch in placed.Changed)
            {
                list.Removed.Add(ch.Id);
                list.Added.Add(ch);
            }
            list.Added.AddRange(placed.Added);
        }

        if (toDelete.Count > 0)
        {
            lock (_dbLock)
            {
                using var conn = OpenConnection();
                using var tx = conn.BeginTransaction();
                using var del = conn.CreateCommand();
                del.Transaction = tx;
                del.CommandText = "DELETE FROM necropolis_coffin_locker WHERE id = $id";
                var pId = del.Parameters.Add("$id", SqliteType.Integer);
                foreach (long id in toDelete)
                {
                    pId.Value = id;
                    del.ExecuteNonQuery();
                }
                tx.Commit();
            }

            foreach (var (row, (removed, added)) in addedByRow)
            {
                await modPlayer.Send(
                    InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), removed, added),
                    $"0x00bf withdraw {toDelete.Count} coffins from Necropolis Locker");
            }

            await SyncNativeLockerInventoryAsync(player);
        }

        return (toDelete.Count, full);
    }

    public async Task<(int Moved, bool InventoryFull)> WithdrawCoffinsToInventoryAsync(Player player, long? lockerId)
    {
        var inv = global::Game.ItemsOf(player);
        var modPlayer = Program.PlayerOf(player);
        bool expanded = global::Game.ExpandedInventoryGranted(player);

        int moved = 0;
        bool full = false;
        while (true)
        {
            var coffins = GetLockerCoffins(player);
            var target = lockerId is long id
                ? coffins.FirstOrDefault(c => c.Id == id)
                : coffins.FirstOrDefault();
            if (target is null)
                break;

            byte? destRow = inv.Fits(PlayerInventories.MainInventory, target.Item, global::Game.ShapeOf)
                ? PlayerInventories.MainInventory
                : (expanded && inv.Fits(PlayerInventories.ExpandedInventory, target.Item, global::Game.ShapeOf)
                    ? PlayerInventories.ExpandedInventory
                    : null);

            if (destRow is not byte row)
            {
                full = true;
                break;
            }

            var popped = PopLockerCoffin(player, target.Id);
            if (popped is null)
                break;

            var placed = inv.AddStacked(row, popped.Item, global::Game.ShapeOf);
            var removed = placed.Changed.Select(i => i.Id).ToList();
            var added = placed.Changed.Concat(placed.Added).ToList();
            await modPlayer.Send(
                InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), removed, added),
                $"0x00bf withdraw coffin {popped.Id} from Necropolis Locker");
            moved++;

            if (lockerId is not null)
                break;
        }

        if (moved > 0)
            await SyncNativeLockerInventoryAsync(player);

        return (moved, full);
    }

    /// <summary>
    /// Mirrors up to 15 coffins from <c>necropolis_coffin_locker</c> into <c>NecropolisStorage1</c> (row 85, 6x5)
    /// so the native <c>0x7b</c> kind <c>0x51</c> locker window renders them with native tooltips.
    /// </summary>
    public async Task SyncNativeLockerInventoryAsync(Player player)
    {
        var inv = global::Game.ItemsOf(player);
        var modPlayer = Program.PlayerOf(player);
        const byte lockerRow = LeagueLockers.NecropolisRow;

        var existingIds = inv.Items(lockerRow).Select(i => i.Id).ToList();
        foreach (uint id in existingIds)
            inv.Remove(lockerRow, id);

        var coffins = GetLockerCoffins(player);
        var added = new List<InventoryItem>();
        foreach (var entry in coffins)
        {
            if (!inv.Fits(lockerRow, entry.Item, global::Game.ShapeOf))
                break;
            var placed = inv.AddStacked(lockerRow, entry.Item, global::Game.ShapeOf);
            added.AddRange(placed.Added);
        }

        if (existingIds.Count > 0 || added.Count > 0)
        {
            await modPlayer.Send(
                InstanceItems.InventoryChange(PlayerInventories.InventoryId(lockerRow), inv.NextRevision(lockerRow), existingIds, added),
                $"0x00bf sync NecropolisStorage1 ({added.Count} coffins)");
        }
    }

    // -------------------------------------------------------------------------
    // 64-Graveyard Layout (necropolis_morgue_slots)
    // -------------------------------------------------------------------------

    public Dictionary<int, (NecropolisCoffinData Data, Item Item)> GetGraves(Player player)
    {
        string charKey = GetCharacterKey(player);
        var result = new Dictionary<int, (NecropolisCoffinData, Item)>();
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT slot_id, item_json FROM necropolis_morgue_slots WHERE character_id = $cid ORDER BY slot_id ASC";
            cmd.Parameters.AddWithValue("$cid", charKey);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int slotId = reader.GetInt32(0);
                string json = reader.GetString(1);
                if (NecropolisGraveyardGraph.GetNode(slotId) is null)
                    continue;
                var item = DeserializeItem(json);
                if (item is not null && NecropolisCoffin.TryRead(item, out var data) && data is not null)
                    result[slotId] = (data, item);
            }
        }
        return result;
    }

    void SaveGraveSlot(string charKey, int slotId, Item item)
    {
        string json = SerializeItem(item);
        string now = DateTimeOffset.UtcNow.ToString("O");
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO necropolis_morgue_slots (character_id, slot_id, item_json, updated_at)
                VALUES ($cid, $slot, $json, $now)
                ON CONFLICT(character_id, slot_id) DO UPDATE SET
                    item_json = excluded.item_json,
                    updated_at = excluded.updated_at
                """;
            cmd.Parameters.AddWithValue("$cid", charKey);
            cmd.Parameters.AddWithValue("$slot", slotId);
            cmd.Parameters.AddWithValue("$json", json);
            cmd.Parameters.AddWithValue("$now", now);
            cmd.ExecuteNonQuery();
        }
    }

    Item? DeleteGraveSlot(string charKey, int slotId)
    {
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            using var sel = conn.CreateCommand();
            sel.Transaction = tx;
            sel.CommandText = "SELECT item_json FROM necropolis_morgue_slots WHERE character_id = $cid AND slot_id = $slot";
            sel.Parameters.AddWithValue("$cid", charKey);
            sel.Parameters.AddWithValue("$slot", slotId);
            string? json = sel.ExecuteScalar() as string;
            if (json is null)
                return null;

            using var del = conn.CreateCommand();
            del.Transaction = tx;
            del.CommandText = "DELETE FROM necropolis_morgue_slots WHERE character_id = $cid AND slot_id = $slot";
            del.Parameters.AddWithValue("$cid", charKey);
            del.Parameters.AddWithValue("$slot", slotId);
            del.ExecuteNonQuery();
            tx.Commit();
            return DeserializeItem(json);
        }
    }

    public async Task<(bool Ok, string Message)> BuryCoffinAsync(Player player, int slotId, long? lockerId = null)
    {
        if (NecropolisGraveyardGraph.GetNode(slotId) is not { } node)
            return (false, $"Invalid grave slot {slotId}. Valid slots are 0..{NecropolisGraveyardGraph.GraveCount - 1}.");

        var graves = GetGraves(player);
        if (graves.ContainsKey(slotId))
            return (false, $"Grave slot #{slotId} ({node.X},{node.Y}) is already occupied.");

        string charKey = GetCharacterKey(player);

        // 1. Try locker first (explicit lockerId or first available).
        var fromLocker = PopLockerCoffin(player, lockerId);
        if (fromLocker is not null)
        {
            SaveGraveSlot(charKey, slotId, fromLocker.Item);
            await SyncNativeLockerInventoryAsync(player);
            return (true, $"Buried Lv.{fromLocker.Data.CorpseLevel} {fromLocker.Data.CorpseType} ({fromLocker.Data.CraftingModId}) in slot #{slotId} ({node.X},{node.Y}).");
        }

        if (lockerId is not null)
            return (false, $"Coffin #{lockerId} was not found in your Necropolis Locker.");

        // 2. Fallback: take the first Filled Coffin from MainInventory / ExpandedInventory.
        var inv = global::Game.ItemsOf(player);
        var modPlayer = Program.PlayerOf(player);
        byte[] rows = global::Game.ExpandedInventoryGranted(player)
            ? [PlayerInventories.MainInventory, PlayerInventories.ExpandedInventory]
            : [PlayerInventories.MainInventory];

        foreach (byte row in rows)
        {
            foreach (var entry in inv.Items(row))
            {
                if (NecropolisCoffin.TryRead(entry.Item, out var data) && data is not null)
                {
                    if (inv.Remove(row, entry.Id) is not null)
                    {
                        SaveGraveSlot(charKey, slotId, entry.Item);
                        await modPlayer.Send(
                            InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), [entry.Id], []),
                            $"0x00bf bury coffin in grave #{slotId}");
                        return (true, $"Buried Lv.{data.CorpseLevel} {data.CorpseType} ({data.CraftingModId}) in slot #{slotId} ({node.X},{node.Y}).");
                    }
                }
            }
        }

        return (false, "No Filled Coffins found in your Locker or Inventory.");
    }

    public async Task<int> AutoBuryAsync(Player player, int maxCount = 64)
    {
        await CollectCoffinsFromInventoryAsync(player);
        var graves = GetGraves(player);
        var emptyNodes = NecropolisGraveyardGraph.Nodes
            .Where(n => !graves.ContainsKey(n.SlotId))
            .OrderByDescending(n => n.AdjacentSlotIds.Count)
            .ThenBy(n => Math.Abs(n.X - 6) + Math.Abs(n.Y - 3))
            .ToList();

        int buried = 0;
        foreach (var node in emptyNodes)
        {
            if (buried >= maxCount)
                break;
            var (ok, _) = await BuryCoffinAsync(player, node.SlotId, null);
            if (!ok)
                break;
            buried++;
        }
        return buried;
    }

    public async Task<(bool Ok, string Message)> UnburyCoffinAsync(Player player, int slotId)
    {
        if (NecropolisGraveyardGraph.GetNode(slotId) is null)
            return (false, $"Invalid grave slot {slotId}.");

        string charKey = GetCharacterKey(player);
        var item = DeleteGraveSlot(charKey, slotId);
        if (item is null)
            return (false, $"Grave slot #{slotId} is empty.");

        if (NecropolisCoffin.TryRead(item, out var data) && data is not null)
        {
            AddCoffinToLocker(player, item, data);
            await SyncNativeLockerInventoryAsync(player);
            return (true, $"Returned Lv.{data.CorpseLevel} {data.CorpseType} ({data.CraftingModId}) from slot #{slotId} to Locker.");
        }

        return (true, $"Cleared slot #{slotId}.");
    }

    public async Task<int> ClearAllGravesAsync(Player player)
    {
        var graves = GetGraves(player);
        if (graves.Count == 0)
            return 0;

        string charKey = GetCharacterKey(player);
        var (account, league) = GetLockerOwner(player);
        string now = DateTimeOffset.UtcNow.ToString("O");
        int returned = 0;

        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            using (var delCmd = conn.CreateCommand())
            {
                delCmd.Transaction = tx;
                delCmd.CommandText = "DELETE FROM necropolis_morgue_slots WHERE character_id = $cid";
                delCmd.Parameters.AddWithValue("$cid", charKey);
                delCmd.ExecuteNonQuery();
            }

            using (var insCmd = conn.CreateCommand())
            {
                insCmd.Transaction = tx;
                insCmd.CommandText = """
                    INSERT INTO necropolis_coffin_locker
                        (account_id, league, coffin_json, corpse_level, mod_id, corpse_type, created_at)
                    VALUES
                        ($acc, $league, $json, $lvl, $mod, $type, $now)
                    """;
                var pAcc = insCmd.Parameters.Add("$acc", SqliteType.Text);
                var pLeague = insCmd.Parameters.Add("$league", SqliteType.Text);
                var pJson = insCmd.Parameters.Add("$json", SqliteType.Text);
                var pLvl = insCmd.Parameters.Add("$lvl", SqliteType.Integer);
                var pMod = insCmd.Parameters.Add("$mod", SqliteType.Text);
                var pType = insCmd.Parameters.Add("$type", SqliteType.Text);
                var pNow = insCmd.Parameters.Add("$now", SqliteType.Text);

                pAcc.Value = account;
                pLeague.Value = league;
                pNow.Value = now;

                foreach (var (_, (data, item)) in graves.OrderBy(kv => kv.Key))
                {
                    pJson.Value = SerializeItem(item);
                    pLvl.Value = data.CorpseLevel;
                    pMod.Value = data.CraftingModId;
                    pType.Value = data.CorpseType;
                    insCmd.ExecuteNonQuery();
                    returned++;
                }
            }

            tx.Commit();
        }

        if (returned > 0)
            await SyncNativeLockerInventoryAsync(player);

        return returned;
    }

    public (CraftSummary? Summary, IReadOnlyList<BasePreviewEntry> TopBases) ComputePreview(
        Player player,
        string? overrideArchetype = null)
    {
        var graves = GetGraves(player);
        if (graves.Count == 0)
            return (null, []);

        var dataMap = graves.ToDictionary(kv => kv.Key, kv => kv.Value.Data);
        var catalog = NecropolisCatalog.Current;
        var itemCatalog = global::Game.ItemsFor(player);
        var summary = NecropolisCraftingEngine.ComputeSummary(
            dataMap, catalog, overrideArchetype, _settings.adjacency_effect_multiplier);
        var topBases = NecropolisCraftingEngine.PreviewTopBases(summary, catalog, itemCatalog, 5);
        return (summary, topBases);
    }

    // -------------------------------------------------------------------------
    // Craft Execution & Reward Tray (necropolis_reward_tray)
    // -------------------------------------------------------------------------

    public List<RewardTrayEntry> GetRewardTray(Player player)
    {
        string charKey = GetCharacterKey(player);
        var list = new List<RewardTrayEntry>();
        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT id, item_json, created_at FROM necropolis_reward_tray WHERE character_id = $cid ORDER BY id ASC";
            cmd.Parameters.AddWithValue("$cid", charKey);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                long id = reader.GetInt64(0);
                string json = reader.GetString(1);
                string created = reader.GetString(2);
                var item = DeserializeItem(json);
                if (item is not null)
                    list.Add(new RewardTrayEntry(id, item, created));
            }
        }
        return list;
    }

    public MorgueCraftOutcome ExecuteMorgueCraft(Player player, string? overrideArchetype = null)
    {
        var existingTray = GetRewardTray(player);
        if (existingTray.Count > 0)
        {
            return new MorgueCraftOutcome(
                false,
                $"Reward Tray has {existingTray.Count} unclaimed item(s). Claim them first (/necro_claim) before crafting again.",
                null,
                existingTray);
        }

        var graves = GetGraves(player);
        if (graves.Count == 0)
        {
            return new MorgueCraftOutcome(false, "No coffins are buried in the 64-slot Morgue.", null, []);
        }

        var dataMap = graves.ToDictionary(kv => kv.Key, kv => kv.Value.Data);
        var catalog = NecropolisCatalog.Current;
        var itemsCatalog = global::Game.ItemsFor(player);
        var itemRolls = global::Game.RollsFor(player);
        var uniqueCatalog = global::Game.UniquesFor(player);

        var craftResult = NecropolisCraftingEngine.ExecuteCraft(
            dataMap, catalog, itemsCatalog, itemRolls, uniqueCatalog, Random.Shared,
            overrideArchetype, _settings.adjacency_effect_multiplier);

        string charKey = GetCharacterKey(player);
        string now = DateTimeOffset.UtcNow.ToString("O");
        var inserted = new List<RewardTrayEntry>(craftResult.Items.Count);

        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            if (craftResult.PreservedSlotIds.Count == 0)
            {
                using var clearCmd = conn.CreateCommand();
                clearCmd.Transaction = tx;
                clearCmd.CommandText = "DELETE FROM necropolis_morgue_slots WHERE character_id = $cid";
                clearCmd.Parameters.AddWithValue("$cid", charKey);
                clearCmd.ExecuteNonQuery();
            }
            else
            {
                foreach (int slotId in dataMap.Keys)
                {
                    if (craftResult.PreservedSlotIds.Contains(slotId))
                        continue;
                    using var delSlot = conn.CreateCommand();
                    delSlot.Transaction = tx;
                    delSlot.CommandText = "DELETE FROM necropolis_morgue_slots WHERE character_id = $cid AND slot_id = $slot";
                    delSlot.Parameters.AddWithValue("$cid", charKey);
                    delSlot.Parameters.AddWithValue("$slot", slotId);
                    delSlot.ExecuteNonQuery();
                }
            }

            foreach (var craftedItem in craftResult.Items)
            {
                string json = SerializeItem(craftedItem);
                using var ins = conn.CreateCommand();
                ins.Transaction = tx;
                ins.CommandText = """
                    INSERT INTO necropolis_reward_tray (character_id, item_json, created_at)
                    VALUES ($cid, $json, $now);
                    SELECT last_insert_rowid();
                    """;
                ins.Parameters.AddWithValue("$cid", charKey);
                ins.Parameters.AddWithValue("$json", json);
                ins.Parameters.AddWithValue("$now", now);
                long trayId = Convert.ToInt64(ins.ExecuteScalar());
                inserted.Add(new RewardTrayEntry(trayId, craftedItem, now));
            }

            tx.Commit();
        }

        return new MorgueCraftOutcome(true, null, craftResult, inserted);
    }

    public async Task<(bool Claimed, string? Error)> ClaimRewardItemAsync(Player player, long trayId)
    {
        string charKey = GetCharacterKey(player);
        RewardTrayEntry? target = GetRewardTray(player).FirstOrDefault(e => e.Id == trayId);
        if (target is null)
            return (false, "That item is no longer in your Reward Tray.");

        var inv = global::Game.ItemsOf(player);
        var modPlayer = Program.PlayerOf(player);
        bool expanded = global::Game.ExpandedInventoryGranted(player);

        byte? destRow = inv.Fits(PlayerInventories.MainInventory, target.Item, global::Game.ShapeOf)
            ? PlayerInventories.MainInventory
            : (expanded && inv.Fits(PlayerInventories.ExpandedInventory, target.Item, global::Game.ShapeOf)
                ? PlayerInventories.ExpandedInventory
                : null);

        if (destRow is not byte row)
            return (false, "Inventory is full! Make room and try again.");

        lock (_dbLock)
        {
            using var conn = OpenConnection();
            using var del = conn.CreateCommand();
            del.CommandText = "DELETE FROM necropolis_reward_tray WHERE id = $id AND character_id = $cid";
            del.Parameters.AddWithValue("$id", trayId);
            del.Parameters.AddWithValue("$cid", charKey);
            if (del.ExecuteNonQuery() == 0)
                return (false, "That item was already claimed.");
        }

        var placed = inv.AddStacked(row, target.Item, global::Game.ShapeOf);
        var removed = placed.Changed.Select(i => i.Id).ToList();
        var added = placed.Changed.Concat(placed.Added).ToList();
        await modPlayer.Send(
            InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), removed, added),
            $"0x00bf claim Necropolis RewardTray item {trayId}");

        return (true, null);
    }

    public async Task<(int Claimed, int Remaining)> ClaimAllRewardsAsync(Player player)
    {
        var items = GetRewardTray(player);
        int claimed = 0;
        foreach (var entry in items)
        {
            var (ok, _) = await ClaimRewardItemAsync(player, entry.Id);
            if (!ok)
                break;
            claimed++;
        }
        int remaining = GetRewardTray(player).Count;
        return (claimed, remaining);
    }
}
