using System.Text.Json;
using System.Globalization;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

using GameServer.Modding;

namespace LocalExile.Mods.Prophecy;

/// <summary>
/// The Prophecy league's mechanic as a mod (a past league is a mod: AGENTS.md, "What goes where").
///
/// Seven slots per character. Seeking costs one Silver Coin; sealing costs the prophecy's coins and makes the game's
/// own "Prophecy" item. The sealed item carries the prophecy in its <c>ItemLevel</c> (1-based index into
/// <see cref="All"/>), which the save keeps, so holding it and typing <c>/prophecy insert</c> restores that exact
/// prophecy. The roster (<c>roster.json</c>, read by <see cref="ProphecyRosterLoader"/>) drives the list, texts, seal
/// costs, marks and the common kill/enter effects; <see cref="ProphecyEngine"/> wires them to GameEvents. Fated
/// Connections stays a custom handler. Only objectives this server can honour are used: a kill, a loot drop, and
/// spawning a pack.
/// </summary>
public sealed class ProphecyMod : IMod, IDisposable
{
    const int MaxActive = 7;
    const int SeekCost = 1;
    const string CoinId = "Metadata/Items/Currency/CurrencySilverCoin";
    const string SealItemId = "Metadata/Items/Currency/CurrencyItemisedProphecy";
    const string StateKey = "active";
    const string EpochKey = "activeEpoch";

    // Bumped in the character's own saved data whenever the active slots actually change (activate, seal, complete,
    // chain step). The engine keys one-shot area setups (Day of Sacrifice II / The Plaguemaw IV strongboxes) to this,
    // so re-activating the same prophecy starts a fresh setup while removing/sealing it ends the old one. The world
    // wrapper and Player object handed to events are per-call, so this must live in CharacterData, not a weak table.
    internal static long StateEpoch(IPlayerWorld world) =>
        long.TryParse(world.CharacterData.Get(EpochKey), NumberStyles.Integer, CultureInfo.InvariantCulture, out long value) ? value : 0;

    // Roster order = marks (1-based). Load fills this from roster.json; the loader's hardcoded four is the last resort.
    internal static Prophecy[] All = [];

    readonly List<IDisposable> _events = [];
    IModContext? _mod;
    ProphecyEngine? _engine;
    ProphecyRoster? _roster;

    public void Dispose()
    {
        foreach (var e in _events) e.Dispose();
    }

    public void Load(IModContext mod)
    {
        _mod = mod;
        var roster = ProphecyRosterLoader.Load(mod.Log, UniqueExists, mod.Folder);
        _roster = roster;
        All = roster.All;
        _engine = new ProphecyEngine(this, roster);
        EnsureOverlays(Program.Items);
        _events.Add(GameEvents.Command(mod.Manifest.Id, "prophecy",
            "/prophecy | info <n> | seek | seal <1-7> | insert | coin <n> | activate <id|name> (dev) | quad [tab] (dev: all sealed prophecies into the Quad stash) (right-click a sealed prophecy to add it)", Run));
        _events.Add(GameEvents.ItemUse.Add(mod.Manifest.Id, OnItemUse));
        // The client's sealed-prophecy tooltip reads sealed.json by the hovered item's inventory id and item id, so a
        // sealed item must keep its entry wherever it is moved. Inventory changes update it at once; every packet that
        // can move an item (pick up, place, drop / destroy, quick move; stash move to tab, affinity tab, quick place,
        // take from tab, blight oil) a moment later, once the move is done: the map always lists the item where it is
        // now, whether it was Ctrl+clicked, dragged or dropped.
        _events.Add(GameEvents.InventoryChanged.Add(mod.Manifest.Id, OnInventoryChanged));
        foreach (ushort movePacket in (ushort[])[InstanceItems.PickUpItemId, InstanceItems.DropItemId,
                     InstanceItems.PlaceItemId, InstanceItems.InventoryQuickMoveId,
                     InstanceStash.MoveToTabId, InstanceStash.MoveToAffinityTabId,
                     InstanceStash.QuickPlaceInTabId, InstanceStash.TakeFromTabId, InstanceStash.TakeBlightOilId])
            _events.Add(GameEvents.Packet(movePacket).Add(mod.Manifest.Id, OnItemMovePacket));
        // PlayerEntered always: it refreshes the client's state file (safe area, coins, slots) and migrates old named
        // items. The enter definitions themselves only run when the roster has one; their packs are placed during area
        // generation (AreaPopulated, at one of the points the world's own packs spawned on) and the arrival pass only
        // completes them (a kept instance is placed by the arrival fallback).
        _events.Add(GameEvents.PlayerEntered.Add(mod.Manifest.Id, OnEntered));
        if (_engine.HasEnterDefs)
            _events.Add(GameEvents.AreaPopulated.Add(mod.Manifest.Id, _engine.OnAreaPopulated));
        // Kill events: MonsterKilled for static conditions and non-drop effects, Kill for the spawned-monster tags and
        // handlers, Drops for the loot effects.
        if (_engine.HasKillDefs)
        {
            _events.Add(GameEvents.MonsterKilled.Add(mod.Manifest.Id, _engine.OnMonsterKilled));
            _events.Add(GameEvents.Drops.Add(mod.Manifest.Id, _engine.OnDrops));
            _events.Add(GameEvents.Kill.Add(mod.Manifest.Id, _engine.OnKillContext));
        }
        if (_engine.NeedsCurrencyCrafted)
            _events.Add(GameEvents.CurrencyCrafted.Add(mod.Manifest.Id, _engine.OnCurrencyCrafted));
        if (_engine.NeedsCurrencyUse)
            _events.Add(GameEvents.CurrencyUse.Add(mod.Manifest.Id, _engine.OnCurrencyUse));
        if (_engine.NeedsVendor)
        {
            _events.Add(GameEvents.VendorRecipe.Add(mod.Manifest.Id, _engine.OnVendorRecipe));
            _events.Add(GameEvents.VendorSaleCompleted.Add(mod.Manifest.Id, _engine.OnVendorSaleCompleted));
        }
        // ChestDrops always: strongbox steps, the Vaal Vessel fragment and the Day of Sacrifice steps ride on it.
        _events.Add(GameEvents.ChestDrops.Add(mod.Manifest.Id, _engine.OnChestDrops));
        _events.Add(GameEvents.MapCompleted.Add(mod.Manifest.Id, _engine.OnMapCompleted));
        if (_engine.NeedsObject)
            _events.Add(GameEvents.ObjectUse.Add(mod.Manifest.Id, _engine.OnObjectUse));
        if (_engine.NeedsShrine)
            _events.Add(GameEvents.ShrineBuffGranted.Add(mod.Manifest.Id, _engine.OnShrineBuffGranted));
        if (_engine.NeedsGem)
            _events.Add(GameEvents.GroundItemPreparing.Add(mod.Manifest.Id, _engine.OnGroundItemPreparing));
        if (_engine.NeedsMapOpening)
            _events.Add(GameEvents.MapOpening.Add(mod.Manifest.Id, _engine.OnMapOpening));
        WriteCatalog();
        mod.Log($"prophecy: {All.Length} prophecies, {MaxActive} slots");
    }

    // Roster drop_unique names are a unique's display name; validate them against the unique catalogue at load when it is
    // already built (the runtime ModDrop still reports anything the catalogue cannot make).
    static bool UniqueExists(string name)
    {
        try
        {
            var uniques = Game.Uniques;
            return uniques is null || uniques.Find(name) is not null;
        }
        catch { return true; }
    }

    internal void Log(string message) => _mod?.Log(message);

    // The client tooltip on an eye needs name, flavour, prediction and seal cost; the server owns the roster and writes
    // it where the client mod reads it (data/mods/prophecy/prophecies.json), so adding a prophecy only touches the roster.
    // id and mark (1-based roster position) let the client resolve a slot or a sealed item to its catalog entry.
    static void WriteCatalog()
    {
        try
        {
            string dir = Path.Combine("data", "mods", "prophecy");
            Directory.CreateDirectory(dir);
            var rows = new List<Dictionary<string, object>>();
            for (int i = 0; i < All.Length; i++)
            {
                var p = All[i];
                rows.Add(new Dictionary<string, object>
                {
                    ["id"] = p.Id,
                    ["name"] = p.Name,
                    ["flavour"] = p.Flavour,
                    ["prediction"] = p.Prediction,
                    ["sealCost"] = p.SealCost,
                    ["mark"] = i + 1,
                });
            }
            File.WriteAllText(Path.Combine(dir, "prophecies.json"), JsonSerializer.Serialize(new Dictionary<string, object> { ["prophecies"] = rows }));
        }
        catch { }
    }

    const string ProphecyItemPrefix = "Metadata/Items/Currency/Mods/prophecy/";

    /// <summary>A Mods row's HASH16 the client identifies it by: the upper 16 bits of its HASH32 XOR the lower 16.</summary>
    static ushort ModHash16(string modId)
    {
        uint hash = ItemCatalog.ComputeHash32(modId);
        return (ushort)((hash >> 16) ^ (hash & 0xFFFF));
    }
    static bool IsSealType(string id) => id == SealItemId || id.StartsWith(ProphecyItemPrefix, StringComparison.Ordinal);

    bool _overlays;
    readonly List<IDisposable> _handles = [];

    // The named bases come from the content pack (Client/Mods/.merged-cache) only when it has them; the server learns
    // them as runtime overlays at load, so a character save holding such an item loads: registering only when the first
    // item is made (the first version) ran after the save was read and the login failed with UnknownSavedItemException.
    void EnsureOverlays(ItemCatalog? catalog)
    {
        if (_overlays) return;
        catalog ??= Program.Items;
        if (catalog is null || catalog.ById(SealItemId) is not { } stock) return;
        string owner = _mod?.Manifest.Id ?? "prophecy";
        foreach (var p in All)
        {
            if (catalog.ById(p.MetaId) is not null) continue;
            var bt = stock with { Row = -1, Id = p.MetaId, Name = p.Name, Hash = ItemCatalog.ComputeHash32(p.MetaId) };
            _handles.Add(ItemCatalog.RegisterOverlay(owner, bt));
        }
        _overlays = true;
        _mod?.Log($"prophecy: {_handles.Count} named base item overlay(s) registered");
    }

    static ItemCatalog.BaseType? SealBase(ItemCatalog catalog, Prophecy p) => catalog.ById(p.MetaId);
    static Prophecy? Find(string id) => All.FirstOrDefault(p => p.Id == id);

    // Fallback for sealed items made before the mark moved into the item id (see SealIdFor): the client reports ItemLevel
    // 0 for currency, so the pair "inventory id: item id -> mark" is written where the client mod can read it, for every
    // place the item can sit (cursor, expanded inventory, each personal / guild / trade stash tab). The id in a key is the
    // server's inventory id for that container - PlayerInventories.InventoryId(row) for a character row,
    // AccountStash.InventoryOf(tab) for a stash tab. New sealed items carry their mark in the item id and are not listed.
    static void WriteSealedMap(Player player)
    {
        try
        {
            var inv = Game.ItemsOf(player);
            var catalog = Game.ItemsFor(player);
            var map = new Dictionary<string, int>();
            void Scan(uint inventoryId, IEnumerable<InventoryItem> items)
            {
                foreach (var held in items)
                {
                    if (AccountStash.IsSealItemId(held.Id)) continue;
                    if (catalog.ByHash(held.Item.TypeHash) is { } type && IsSealType(type.Id)
                        && held.Item.ForeseeSeed is >= 1 and <= 255)
                        map[$"{inventoryId}:{held.Id}"] = (int)held.Item.ForeseeSeed;
                }
            }
            byte[] rows = [PlayerInventories.MainInventory, PlayerInventories.ExpandedInventory, PlayerInventories.Cursor];
            foreach (var row in rows) Scan(PlayerInventories.InventoryId(row), inv.Items(row));
            void ScanStash(AccountStash? stash)
            {
                if (stash is null) return;
                for (int tab = 0; tab < stash.Count; tab++)
                    Scan(stash.InventoryOf(tab), stash.Inventory(tab).Items);
            }
            try { ScanStash(Game.PersonalStashOf(player)); } catch { }
            if (!player.Character.Ssf)
            {
                try { ScanStash(Game.GuildStashOf(player)); } catch { }
                try { ScanStash(Game.TradeStashOf(player)); } catch { }
            }
            string dir = Path.Combine("data", "mods", "prophecy");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "sealed.json");
            string json = JsonSerializer.Serialize(map);
            if (File.Exists(path) && File.ReadAllText(path) == json) return;
            string temp = path + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, path, true);
        }
        catch { }
    }

    // A sealed item's id is 0x70000000 + (copy << 8) + mark (mark 1..255, copy 0..255; AccountStash.SealItemIdBase). The
    // id is an item id like any other: the inventory and the cursor keep it, and AccountStash keeps a seal id when the
    // item goes into any stash tab (personal, guild or trade). The client mod reads the mark from the hovered item's id,
    // so the prophecy card resolves from the item itself, wherever it is and however it was moved (Ctrl+click, drag &
    // drop, a stash tab, the cursor). sealed.json stays only as the fallback for items sealed before this.
    static uint SealIdFor(int mark, int copy) => AccountStash.SealItemIdBase + ((uint)copy << 8) + (uint)mark;

    // The stashes whose items can carry seal ids: the personal one, and outside Solo Self-Found the guild and trade ones.
    static List<AccountStash> SealStashes(Player player)
    {
        var stashes = new List<AccountStash>();
        void Add(Func<AccountStash> open)
        {
            try { var stash = open(); if (stash is not null && !stashes.Exists(s => ReferenceEquals(s, stash))) stashes.Add(stash); } catch { }
        }
        Add(() => Game.PersonalStashOf(player));
        if (!player.Character.Ssf)
        {
            Add(() => Game.GuildStashOf(player));
            Add(() => Game.TradeStashOf(player));
        }
        return stashes;
    }

    // Every item id in use (the character's rows and every tab of those stashes): a new seal id must not collide, and a
    // migrated item must take a free copy slot.
    static HashSet<uint> UsedSealIds(Player player)
    {
        var used = new HashSet<uint>();
        var inv = Game.ItemsOf(player);
        byte[] rows = [PlayerInventories.MainInventory, PlayerInventories.ExpandedInventory, PlayerInventories.Cursor];
        foreach (var row in rows) foreach (var held in inv.Items(row)) used.Add(held.Id);
        foreach (var stash in SealStashes(player))
            for (int tab = 0; tab < stash.Count; tab++)
                foreach (var held in stash.Inventory(tab).Items) used.Add(held.Id);
        return used;
    }

    static uint AllocateSealId(HashSet<uint> used, int mark)
    {
        for (int copy = 0; copy < 256; copy++)
        {
            uint id = SealIdFor(mark, copy);
            if (used.Add(id)) return id;
        }
        return 0;
    }

    // Items sealed before the id carried the mark (stock Prophecy items with the mark only in ForeseeSeed): give each a
    // seal id with the same mark, in the same slot, and send the change like any other move. Runs on entering an area (so
    // a reconnect or a restart converts them before they are hovered) and on /prophecy commands other than use/insert
    // (those consume the item they are given, old id or new).
    async Task MigrateSealIds(Player player)
    {
        try
        {
            var inv = Game.ItemsOf(player);
            var catalog = Game.ItemsFor(player);
            var who = Program.PlayerOf(player);
            bool IsOldSeal(InventoryItem held) => !AccountStash.IsSealItemId(held.Id)
                && held.Item.ForeseeSeed is >= 1 and <= 255
                && catalog.ByHash(held.Item.TypeHash) is { } type && IsSealType(type.Id);
            var used = UsedSealIds(player);
            byte[] rows = [PlayerInventories.MainInventory, PlayerInventories.ExpandedInventory, PlayerInventories.Cursor];
            foreach (var row in rows)
            {
                foreach (var held in inv.Items(row).ToArray())
                {
                    if (!IsOldSeal(held)) continue;
                    uint newId = AllocateSealId(used, (int)held.Item.ForeseeSeed);
                    if (newId == 0) continue;
                    if (inv.Remove(row, held.Id) is not { } taken) { used.Remove(newId); continue; }
                    var placed = inv.Put(row, taken with { Id = newId });
                    await who.Send(InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row),
                        [taken.Id], [placed]), $"0x00bf sealed prophecy id {taken.Id} -> {newId}");
                    _mod?.Log($"migrate: sealed prophecy id {taken.Id} -> 0x{newId:x8} (mark {held.Item.ForeseeSeed}) in row {row}");
                }
            }
            foreach (var stash in SealStashes(player))
            {
                for (int tab = 0; tab < stash.Count; tab++)
                {
                    foreach (var held in stash.Inventory(tab).Items.ToArray())
                    {
                        if (!IsOldSeal(held)) continue;
                        uint newId = AllocateSealId(used, (int)held.Item.ForeseeSeed);
                        if (newId == 0) continue;
                        if (stash.Take(tab, held.Id) is not { } taken) { used.Remove(newId); continue; }
                        var put = stash.Place(tab, taken.X, taken.Y, taken with { Id = newId }, Game.ShapeOf, out _);
                        if (put is null)
                        {
                            stash.Place(tab, taken.X, taken.Y, taken, Game.ShapeOf, out _);
                            used.Remove(newId);
                            continue;
                        }
                        await Game.SendTabChange(player, stash, tab, [taken.Id], [put.Value.Placed],
                            $"0x00bf stash tab {tab}: sealed prophecy id {taken.Id} -> {newId}");
                        _mod?.Log($"migrate: sealed prophecy id {taken.Id} -> 0x{newId:x8} (mark {held.Item.ForeseeSeed}) in stash tab {tab}");
                    }
                }
            }
            WriteSealedMap(player);
        }
        catch (Exception ex) { _mod?.Log("migrate sealed ids: " + ex.Message); }
    }

    // Inventory moves (pickup, place, swap, quick-move) are final by the time this runs, so the map is rewritten at once.
    Task OnInventoryChanged(Player player, byte row)
    {
        WriteSealedMap(player);
        return Task.CompletedTask;
    }

    // An item-move packet (C->S pick up, place, drop/destroy, quick move, stash move/take): handled by the Game module
    // after this subscriber returns false, so the map is written a moment later, once the item is already in its new
    // place (inventory row, cursor, stash tab or gone). Every write scans the current state, so overlapping timers are
    // harmless: the last one after the move leaves the correct map.
    Task<bool> OnItemMovePacket(Player player, byte[] bytes)
    {
        _ = Task.Run(async () =>
        {
            await Task.Delay(140);
            WriteSealedMap(player);
        });
        return Task.FromResult(false);
    }
    // Seven fixed slots. A prophecy stays in the slot it was put in: sealing another slot leaves a hole ("") and
    // nothing shifts. Older saves stored only the filled ids in a compact list; Read pads them into the first slots.
    internal static string[] Read(IPlayerWorld world)
    {
        var slots = new string[MaxActive];
        Array.Fill(slots, "");
        string? json = world.CharacterData.Get(StateKey);
        if (string.IsNullOrEmpty(json)) return slots;
        try
        {
            var list = JsonSerializer.Deserialize<List<string?>>(json) ?? [];
            for (int i = 0; i < MaxActive && i < list.Count; i++) slots[i] = list[i] ?? "";
            return slots;
        }
        catch { return slots; }
    }

    internal static bool Write(IPlayerWorld world, string[] slots)
    {
        var before = Read(world);
        bool changed = false;
        for (int i = 0; i < MaxActive; i++)
            if (!string.Equals(before[i], slots[i], StringComparison.Ordinal)) { changed = true; break; }
        bool written = world.CharacterData.Change(StateKey, _ => JsonSerializer.Serialize(slots));
        if (changed)
        {
            long next = StateEpoch(world) + 1;
            world.CharacterData.Change(EpochKey, _ => next.ToString(CultureInfo.InvariantCulture));
        }
        return written;
    }

    internal static int Count(string[] slots) => slots.Count(s => !string.IsNullOrEmpty(s));

    static bool Has(string[] slots, string id) => Array.IndexOf(slots, id) >= 0;

    // A chain's first step (and every non-chain prophecy) can be drawn by seek; a later chain step only appears in the
    // slot of the step before it when that step completes.
    bool IsSeekable(Prophecy p) => _roster?.Find(p.Id) is not { Chain: not null, Step: > 1 };

    // A new prophecy (seek / insert / use) takes the lowest-numbered empty slot, so every other prophecy keeps its slot.
    static int FirstFree(string[] slots) => Array.IndexOf(slots, "");

    static bool IsTown(string areaId) =>
        areaId.EndsWith("_town", StringComparison.OrdinalIgnoreCase) || areaId.Contains("hideout", StringComparison.OrdinalIgnoreCase);

    // ---- safe places (town / hideout) -------------------------------------------------------------------------

    // WorldAreas carries the authoritative flags: IsTown and IsHideout, plus the display Name the roster's area fallback
    // compares against. Loaded once from client.db.
    internal static readonly Dictionary<string, (bool Town, bool Hideout, string Name)> AreaFlags = LoadAreaFlags();

    static Dictionary<string, (bool Town, bool Hideout, string Name)> LoadAreaFlags()
    {
        var map = new Dictionary<string, (bool Town, bool Hideout, string Name)>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var row in ClientTables.TableOrEmpty("WorldAreas"))
            {
                string? id = row.TextOrNull("Id");
                if (string.IsNullOrEmpty(id) || id == "NULL") continue;
                bool town = row.Has("IsTown") && row.Bool("IsTown");
                bool hideout = row.Has("IsHideout") && row.Bool("IsHideout");
                string name = row.TextOrNull("Name") ?? "";
                map[id] = (town, hideout, name);
            }
        }
        catch { }
        return map;
    }

    internal static bool IsSafeArea(string areaId) =>
        AreaFlags.TryGetValue(areaId, out var flags)
            ? flags.Town || flags.Hideout
            : IsTown(areaId); // fallback to the name rule if the table could not be read

    internal static string AreaName(string areaId) => AreaFlags.TryGetValue(areaId, out var flags) ? flags.Name : "";

    // The client mod shows SEAL/SEEK only in safe places; it reads this file.
    internal static void WriteClientState(Player player)
    {
        try
        {
            string dir = Path.Combine("data", "mods", "prophecy");
            Directory.CreateDirectory(dir);
            var world = Program.WorldOf(player);
            var slots = Read(world);
            var names = new List<string>();
            var ids = new List<string>();
            foreach (string id in slots)
            {
                ids.Add(id);
                names.Add(string.IsNullOrEmpty(id) ? "" : (Find(id)?.Name ?? id));
            }
            var coins = Game.ItemsOf(player);
            var catalog = Game.ItemsFor(player);
            int coinCount = 0;
            byte row = PlayerInventories.MainInventory;
            foreach (var held in coins.Items(row))
            {
                if (catalog.ByHash(held.Item.TypeHash) is { } type && type.Id == CoinId) coinCount += (int)held.Item.StackSize;
            }
            var state = new Dictionary<string, object>
            {
                ["safe"] = IsSafeArea(player.Layout.Id),
                ["area"] = player.Layout.Id,
                ["active"] = names,
                ["activeIds"] = ids,
                ["coins"] = coinCount,
                ["max"] = MaxActive,
            };
            File.WriteAllText(Path.Combine(dir, "state.json"), JsonSerializer.Serialize(state));
        }
        catch { }
    }

    // One-shot signal for the client mod, written right before the 0x17 flavour line: the mod reads it fresh and knows
    // whether the line is a seek ("seek") or a completion ("complete"), even when a name is shared by several
    // prophecies with the same flavour ("Mysterious Invaders" x5). A missing/stale file only falls back to state.json.
    // "area" is the area the event belongs to (player.Layout.Id): an enter-completion arrives while the client still
    // reports the area it is leaving, so the mod uses this to keep the new area's plaque/audio across that transition.
    internal static void WriteLastEvent(string kind, string id, string? area = null)
    {
        try
        {
            string dir = Path.Combine("data", "mods", "prophecy");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "last-event.json"),
                JsonSerializer.Serialize(new Dictionary<string, object>
                {
                    ["kind"] = kind,
                    ["id"] = id,
                    ["area"] = area ?? "",
                }));
        }
        catch
        {
            // the client falls back to state.json when the marker cannot be written
        }
    }

    static async Task<bool> RequireSafeArea(Player player, string verb)
    {
        if (IsSafeArea(player.Layout.Id)) return true;
        await Program.PlayerOf(player).Tell($"/prophecy {verb} works only in a town or a hideout.");
        return false;
    }

    // Sends the completed prophecy's flavour as the single 0x17 whisper that tells the client mod a prophecy completed:
    // the mod hides it, spawns the flavour locally in purple and shows the "Prophecy Complete" plaque. A client without
    // the mod keeps seeing "@From <name>: <flavour>". Nothing else is printed to chat on completion (no white lines).
    private async Task NotifyCompleted(Player player, string id)
    {
        if (Find(id) is { Flavour.Length: > 0 } completed)
        {
            WriteLastEvent("complete", id, player.Layout.Id);
            await Program.PlayerOf(player).Send(
                InstanceChat.ChatLine(completed.Flavour, "@" + completed.Name),
                $"0x0017 completed: {completed.Name} (flavour; client mod hides it, spawns local purple + plaque)");
        }
    }

    // Clears the one slot the prophecy is in, saves, refreshes the client and signals completion. Does nothing when the
    // prophecy is no longer active (a slot it is not in is never touched). A chain step (Next set) is replaced in its
    // slot by the next step instead; the chain's last step clears the slot like any other prophecy.
    internal async Task Complete(Player player, string id)
    {
        var world = Program.WorldOf(player);
        var active = Read(world);
        int slot = Array.IndexOf(active, id);
        if (slot < 0) return;
        string name = Find(id)?.Name ?? id;
        string? nextId = _roster?.Find(id)?.Next;
        if (nextId is not null)
        {
            string nextName = Find(nextId)?.Name ?? nextId;
            if (_roster?.Find(nextId) is null)
            {
                _mod?.Log($"{name}: completed (slot {slot + 1}); next step {nextId} is not in the roster, chain ends");
                active[slot] = "";
                Write(world, active);
                WriteClientState(player);
                await NotifyCompleted(player, id);
                return;
            }
            if (Has(active, nextId))
            {
                // The next step is already in another slot: nothing to replace this one with.
                active[slot] = "";
                Write(world, active);
                WriteClientState(player);
                _mod?.Log($"{name}: completed (slot {slot + 1}) -> {nextName} is already active; slot cleared");
                await NotifyCompleted(player, id);
                return;
            }
            active[slot] = nextId;
            Write(world, active);
            WriteClientState(player);
            _mod?.Log($"{name}: completed (slot {slot + 1}) -> {nextName} is now active");
            await NotifyCompleted(player, id);
            return;
        }
        active[slot] = "";
        Write(world, active);
        WriteClientState(player);
        _mod?.Log($"{name}: completed (slot {slot + 1})");
        await NotifyCompleted(player, id);
    }

    // Sealed items made while the named content-pack bases existed are rewritten to the stock Prophecy item, so
    // the client no longer needs those appended rows. The mark (ItemLevel/ForeseeSeed) stays on the item.
    async Task MigrateNamedItemsAsync(Player player)
    {
        try
        {
            var catalog = Game.ItemsFor(player);
            if (catalog.ById(SealItemId) is not { } stock) return;
            var items = Game.ItemsOf(player);
            byte row = PlayerInventories.MainInventory;
            var who = Program.PlayerOf(player);
            int moved = 0;
            foreach (var held in items.Items(row).ToArray())
            {
                if (catalog.ByHash(held.Item.TypeHash) is not { } type) continue;
                if (!type.Id.StartsWith(ProphecyItemPrefix, StringComparison.Ordinal)) continue;
                var changed = items.Change(row, held.Id, i => i with
                {
                    TypeHash = stock.Hash,
                    Components = stock.Components,
                    VisualIdentity = stock.VisualIdentity,
                });
                if (changed is null) continue;
                moved++;
                await who.Send(InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), items.NextRevision(row), [held.Id], [changed]),
                    "0x00bf migrated a named prophecy item to the stock item");
            }
            if (moved > 0)
            {
                _mod?.Log($"migrated {moved} named prophecy item(s) to the stock Prophecy item");
                WriteSealedMap(player);
            }
        }
        catch (Exception ex) { _mod?.Log($"migration failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    // The player entered an area: refresh the client state/sealed map, migrate old named items, then let the engine run
    // the roster's enter definitions (spawn packs, complete).
    async Task OnEntered(Player player)
    {
        WriteClientState(player);
        await MigrateNamedItemsAsync(player);
        await MigrateSealIds(player);
        WriteSealedMap(player);
        if (_engine is { HasEnterDefs: true } engine)
            await engine.OnPlayerEntered(player);
    }

    // Right-click on the sealed item: the real game's way of adding a prophecy. The item's ItemLevel says which one;
    // the item is consumed and its prophecy takes a slot. True: handled, the Gateway does nothing more with the use.
    async Task<bool> OnItemUse(Player player, byte row, InventoryItem item, ItemCatalog.BaseType type)
    {
        if (!IsSealType(type.Id)) return false;
        var who = Program.PlayerOf(player);
        _mod?.Log($"itemuse: row={row} id={item.Id} ilvl={item.Item.ItemLevel} seed={item.Item.ForeseeSeed}");
        int mark = item.Item.ForeseeSeed is >= 1 and <= 255 ? (int)item.Item.ForeseeSeed : item.Item.ItemLevel;
        if (mark < 1 || mark > All.Length)
        {
            await who.Tell($"This prophecy item carries no known prophecy (mark {mark}).");
            return true;
        }
        var prophecy = All[mark - 1];
        var world = Program.WorldOf(player);
        var active = Read(world);
        if (Has(active, prophecy.Id)) { await who.Tell($"{prophecy.Name} is already active."); return true; }
        if (Count(active) >= MaxActive) { await who.Tell($"All {MaxActive} prophecy slots are full."); return true; }
        int freeSlot = FirstFree(active);
        if (freeSlot < 0) { await who.Tell($"All {MaxActive} prophecy slots are full."); return true; }

        var inv = Game.ItemsOf(player);
        if (inv.Remove(row, item.Id) is not { } removed) return true;
        await who.Send(InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), [removed.Id], []),
            "0x00bf used a sealed prophecy");
        WriteSealedMap(player);
        active[freeSlot] = prophecy.Id;
        Write(world, active);
        WriteClientState(player);
        // No white chat line: the sealed item's prophecy is revealed like a seek (Prophecy_2 plaque with the flavour,
        // accept sound -> Navali voice-over). The same 0x17 carrier lets the client mod handle it; a client without the
        // mod still sees the "@From <name>: <flavour>" whisper.
        _mod?.Log($"{prophecy.Name}: activated from a sealed item (slot {freeSlot + 1})");
        WriteLastEvent("seek", prophecy.Id, player.Layout.Id);
        await who.Send(InstanceChat.ChatLine(prophecy.Flavour, "@" + prophecy.Name),
            $"0x0017 reveal: {prophecy.Name} (sealed item used; flavour; client mod hides it and shows the Prophecy_2 plaque)");
        return true;
    }

    // The target of the dev helper: the exact id (case-insensitive), else the one prophecy whose name contains the text.
    static Prophecy? FindActivationTarget(string query, out bool ambiguous)
    {
        ambiguous = false;
        var exact = All.FirstOrDefault(p => p.Id.Equals(query, StringComparison.OrdinalIgnoreCase));
        if (exact is not null) return exact;
        var named = All.Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (named.Length == 1) return named[0];
        ambiguous = named.Length > 1;
        return null;
    }

    async Task Run(Player player, string[] args)
    {
        var who = Program.PlayerOf(player);
        var world = Program.WorldOf(player);
        var slots = Read(world);
        WriteClientState(player);
        string verb = args.Length > 0 ? args[0].ToLowerInvariant() : "list";
        if (verb is not ("use" or "insert")) await MigrateSealIds(player);

        try
        {
            switch (verb)
            {
                case "coin":
                {
                    int amount = args.Length > 1 && int.TryParse(args[1], out int parsed) ? Math.Clamp(parsed, 1, 60) : 1;
                    if (world.Crafting.TypeHash(CoinId) is not { } coin) { await who.Tell("Silver Coin is not in this data set."); return; }
                    int got = await world.ReceiveCurrency(coin, amount, _ => true, "dev: Silver Coins");
                    await who.Tell(got > 0 ? $"Received {got} Silver Coin(s)." : "No room in the inventory.");
                    return;
                }
                case "seek":
                {
                    if (!await RequireSafeArea(player, "seek")) return;
                    if (Count(slots) >= MaxActive) { await who.Tell($"All {MaxActive} slots are full; seal one first."); return; }
                    // A chain's later steps (II..) are not handed out by seek: a chain step is reached by completing
                    // the step before it (the same slot turns into the next step).
                    var pool = All.Where(p => !Has(slots, p.Id) && IsSeekable(p)).ToArray();
                    if (pool.Length == 0) { await who.Tell("Every prophecy is already active."); return; }
                    int freeSlot = FirstFree(slots);
                    if (freeSlot < 0) { await who.Tell($"All {MaxActive} slots are full; seal one first."); return; }
                    if (world.Crafting.TypeHash(CoinId) is not { } coin) { await who.Tell("Silver Coin is not in this data set."); return; }
                    var drawn = pool[Random.Shared.Next(pool.Length)];
                    bool paid = await world.PayCurrency(coin, SeekCost, 0, () =>
                    {
                        slots[freeSlot] = drawn.Id;
                        return Write(world, slots);
                    }, "seek a prophecy");
                    if (!paid) { await who.Tell($"Seeking costs {SeekCost} Silver Coin; you do not have one."); return; }
                    // The reveal is a 0x17 whisper from the prophecy itself: sender "@<name>", text = its flavour. The
                    // client mod (test-tab) intercepts exactly this line before PoE's chat panel, hides it and shows the
                    // flavour on the Prophecy_2 plaque instead (no chat text; audio accept -> Navali voice-over). A
                    // client without the mod keeps showing the server line ("@From <name>: <flavour>") as the fallback.
                    // The state is written BEFORE the send so the mod can tell seek (id now active) from completion, and
                    // the one-shot last-event marker (read fresh by the mod) names this exact event and prophecy id.
                    WriteClientState(player);
                    WriteLastEvent("seek", drawn.Id, player.Layout.Id);
                    await who.Send(InstanceChat.ChatLine(drawn.Flavour, "@" + drawn.Name),
                        $"0x0017 seek: {drawn.Name} (flavour; client mod hides it and shows the Prophecy_2 plaque)");
                    return;
                }
                case "info":
                {
                    if (args.Length < 2 || !int.TryParse(args[1], out int slot) || slot < 1 || slot > MaxActive)
                    { await who.Tell("Usage: /prophecy info <1-7>, the slot number /prophecy shows."); return; }
                    string infoId = slots[slot - 1];
                    if (string.IsNullOrEmpty(infoId)) { await who.Tell($"Slot {slot} is empty."); return; }
                    var p = Find(infoId);
                    if (p is null) { await who.Tell("That slot holds an unknown prophecy."); return; }
                    await who.Tell($"{p.Name}\n{p.Flavour}\n{p.Prediction}\nSeal cost: {p.SealCost} Silver Coin(s)");
                    return;
                }
                case "activate":
                {
                    // Dev helper for live tests: add a prophecy to the first free slot, no coin cost. Exact id first,
                    // else the one name containing the text. Not gated on a safe area (it is a test tool, not gameplay).
                    string query = string.Join(" ", args.Skip(1)).Trim();
                    if (query.Length == 0)
                    {
                        await who.Tell("Usage: /prophecy activate <id|name> (dev: add a prophecy to the first free slot, no coin cost).");
                        return;
                    }
                    var target = FindActivationTarget(query, out bool ambiguous);
                    if (target is null)
                    {
                        if (ambiguous)
                        {
                            string names = string.Join(", ", All.Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).Select(p => p.Name).Take(5));
                            await who.Tell($"More than one prophecy matches \"{query}\": {names}. Use the exact id (e.g. /prophecy activate {All.First(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).Id}).");
                        }
                        else await who.Tell($"No prophecy matches \"{query}\". Try /prophecy to list them.");
                        return;
                    }
                    if (Has(slots, target.Id)) { await who.Tell($"{target.Name} is already active."); return; }
                    if (Count(slots) >= MaxActive) { await who.Tell($"All {MaxActive} prophecy slots are full."); return; }
                    int activateFree = FirstFree(slots);
                    if (activateFree < 0) { await who.Tell($"All {MaxActive} prophecy slots are full."); return; }
                    slots[activateFree] = target.Id;
                    Write(world, slots);
                    WriteClientState(player);
                    _mod?.Log($"activate: {target.Name} ({target.Id}) -> slot {activateFree + 1}");
                    await who.Tell($"Prophecy activated (dev): {target.Name} -> slot {activateFree + 1}");
                    return;
                }
                case "use":
                {
                    if (args.Length < 3 || !uint.TryParse(args[1], out uint inventoryId) || !uint.TryParse(args[2], out uint itemId))
                    { await who.Tell("Usage: /prophecy use <inventoryId> <itemId> (right-click a sealed prophecy)."); return; }
                    var items = Game.ItemsOf(player);
                    var catalog = Game.ItemsFor(player);
                    byte row = 0;
                    AccountStash? stash = null;
                    int stashTab = -1;
                    InventoryItem? found = null;
                    if (PlayerInventories.Row(inventoryId) is { } characterRow)
                    {
                        row = characterRow;
                        found = items.Items(row).FirstOrDefault(i => i.Id == itemId);
                    }
                    else
                    {
                        // A stash tab: the client sends the tab's inventory id (AccountStash.InventoryOf(tab), from the
                        // hovered item) for a right-click in the personal / guild / trade stash. The item is consumed
                        // straight out of the tab, so a sealed prophecy works in the stash as it does in the inventory.
                        var candidates = new List<AccountStash?>();
                        try { candidates.Add(Game.StashOf(player)); } catch { }
                        try { candidates.Add(Game.PersonalStashOf(player)); } catch { }
                        if (!player.Character.Ssf)
                        {
                            try { candidates.Add(Game.GuildStashOf(player)); } catch { }
                            try { candidates.Add(Game.TradeStashOf(player)); } catch { }
                        }
                        foreach (var candidate in candidates)
                        {
                            if (candidate is null || candidate.TabOf(inventoryId) is not int tab || tab < 0 || tab >= candidate.Count) continue;
                            var hit = candidate.Inventory(tab).Items.FirstOrDefault(i => i.Id == itemId);
                            if (hit is null) continue;
                            found = hit;
                            stash = candidate;
                            stashTab = tab;
                            break;
                        }
                    }
                    if (found is null) { await who.Tell("That item is not in that inventory."); return; }
                    if (catalog.ByHash(found.Item.TypeHash) is not { } usedType || !IsSealType(usedType.Id))
                    { await who.Tell("That is not a sealed prophecy item."); return; }
                    int usedMark = found.Item.ForeseeSeed is >= 1 and <= 255 ? (int)found.Item.ForeseeSeed : found.Item.ItemLevel;
                    if (usedMark < 1 || usedMark > All.Length)
                    { await who.Tell($"This prophecy item carries no known prophecy (mark {usedMark})."); return; }
                    var usedProphecy = All[usedMark - 1];
                    if (Has(slots, usedProphecy.Id)) { await who.Tell($"{usedProphecy.Name} is already active."); return; }
                    if (Count(slots) >= MaxActive) { await who.Tell($"All {MaxActive} prophecy slots are full."); return; }
                    int useFree = FirstFree(slots);
                    if (useFree < 0) { await who.Tell($"All {MaxActive} prophecy slots are full."); return; }
                    if (stash is not null)
                    {
                        if (stash.Take(stashTab, itemId) is not { } takenStock) { await who.Tell("Could not take the item."); return; }
                        await Game.SendTabChange(player, stash, stashTab, [takenStock.Id], [],
                            "0x00bf used a sealed prophecy from stash");
                    }
                    else
                    {
                        if (items.Remove(row, itemId) is not { } taken) { await who.Tell("Could not take the item."); return; }
                        await who.Send(InstanceItems.InventoryChange(inventoryId, items.NextRevision(row), [taken.Id], []),
                            "0x00bf used a sealed prophecy");
                    }
                    slots[useFree] = usedProphecy.Id;
                    Write(world, slots);
                    WriteSealedMap(player);
                    // No white chat line (no name/flavour/prediction dump): reveal it like a seek (Prophecy_2 plaque with
                    // the flavour + audio); see OnItemUse.
                    _mod?.Log($"{usedProphecy.Name}: activated from a sealed item (slot {useFree + 1})");
                    WriteClientState(player);
                    WriteLastEvent("seek", usedProphecy.Id, player.Layout.Id);
                    await who.Send(InstanceChat.ChatLine(usedProphecy.Flavour, "@" + usedProphecy.Name),
                        $"0x0017 reveal: {usedProphecy.Name} (sealed prophecy used; flavour; client mod hides it and shows the Prophecy_2 plaque)");
                    return;
                }
                case "seal":
                {
                    if (!await RequireSafeArea(player, "seal")) return;
                    if (args.Length < 2 || !int.TryParse(args[1], out int index) || index < 1 || index > MaxActive)
                    { await who.Tell("Usage: /prophecy seal <1-7>, the slot number /prophecy shows."); return; }
                    string sealId = slots[index - 1];
                    if (string.IsNullOrEmpty(sealId)) { await who.Tell($"Slot {index} is empty."); return; }
                    var prophecy = Find(sealId);
                    if (prophecy is null) { await who.Tell("That slot holds an unknown prophecy."); return; }
                    if (world.Crafting.TypeHash(CoinId) is not { } coin) { await who.Tell("Silver Coin is not in this data set."); return; }

                    // Mark = 1-based index into All (the order of roster.json); it is written into the item's id (see
                    // SealIdFor) and kept in ForeseeSeed/ItemLevel for the server's own use (activation, migration).
                    byte mark = (byte)(Array.IndexOf(All, prophecy) + 1);
                    var inv = Game.ItemsOf(player);
                    var catalog = Game.ItemsFor(player);
                    EnsureOverlays(catalog); // keeps sealed items created earlier loadable; new ones use the stock item
                    if (world.Crafting.TypeHash(SealItemId) is not { } sealHash || catalog.ByHash(sealHash) is not { } sealType)
                    { await who.Tell("The prophecy item is not in this data set."); return; }
                    var created = ItemCatalog.Create(sealType) with { ItemLevel = mark, ForeseeSeed = (uint)mark };
                    // The id carries the mark (0x70000000 + copy << 8 + mark) and stays on the item through the inventory,
                    // the cursor and every stash tab, so the client resolves the prophecy card from the item itself.
                    uint sealItemId = AllocateSealId(UsedSealIds(player), mark);
                    if (sealItemId == 0) { await who.Tell("Too many sealed copies of this prophecy are held already."); return; }

                    if (inv.FreeCell(PlayerInventories.MainInventory, sealType.Width, sealType.Height, Game.ShapeOf) is not { } cell)
                    { await who.Tell("No room in the inventory for the sealed prophecy."); return; }

                    bool paid = await world.PayCurrency(coin, prophecy.SealCost, 0, () =>
                    {
                        slots[index - 1] = "";
                        return Write(world, slots);
                    }, $"seal {prophecy.Name}");
                    if (!paid) { await who.Tell($"Sealing {prophecy.Name} costs {prophecy.SealCost} Silver Coin(s)."); return; }

                    var placed = inv.Put(PlayerInventories.MainInventory, new InventoryItem(sealItemId, cell.X, cell.Y, created));
                    await who.Send(InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                        inv.NextRevision(PlayerInventories.MainInventory), [], [placed]), $"0x00bf sealed prophecy {prophecy.Name}");
                    WriteSealedMap(player);
                    // Sealing is silent in chat: the item appears in the inventory, the slot empties on the board, and the
                    // flavour was already whispered when the prophecy was revealed (seek) or is on the item's card.
                    return;
                }
                case "insert":
                {
                    var inv = Game.ItemsOf(player);
                    if (inv.Items(PlayerInventories.Cursor) is not [var held, ..])
                    { await who.Tell("Hold the Prophecy item in your hand first."); return; }
                    var catalog = Game.ItemsFor(player);
                    if (catalog.ByHash(held.Item.TypeHash) is not { } heldType || !IsSealType(heldType.Id))
                    { await who.Tell("That is not a sealed prophecy item."); return; }
                    int mark = held.Item.ForeseeSeed is >= 1 and <= 255 ? (int)held.Item.ForeseeSeed : held.Item.ItemLevel;
                    if (mark < 1 || mark > All.Length)
                    { await who.Tell($"This prophecy item carries no known prophecy (mark {mark})."); return; }
                    var prophecy = All[mark - 1];
                    if (Count(slots) >= MaxActive) { await who.Tell($"All {MaxActive} slots are full."); return; }
                    if (Has(slots, prophecy.Id)) { await who.Tell($"{prophecy.Name} is already active."); return; }
                    int insertFree = FirstFree(slots);
                    if (insertFree < 0) { await who.Tell($"All {MaxActive} slots are full."); return; }

                    if (inv.Remove(PlayerInventories.Cursor, held.Id) is not { } removed)
                    { await who.Tell("Could not take the item from your hand."); return; }
                    await who.Send(InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.Cursor),
                        inv.NextRevision(PlayerInventories.Cursor), [removed.Id], []), "0x00bf cursor: inserted prophecy");
                    WriteSealedMap(player);

                    slots[insertFree] = prophecy.Id;
                    Write(world, slots);
                    // No white chat line: reveal it like a seek (Prophecy_2 plaque with the flavour + audio); see OnItemUse.
                    _mod?.Log($"{prophecy.Name}: inserted from the cursor (slot {insertFree + 1})");
                    WriteClientState(player);
                    WriteLastEvent("seek", prophecy.Id, player.Layout.Id);
                    await who.Send(InstanceChat.ChatLine(prophecy.Flavour, "@" + prophecy.Name),
                        $"0x0017 reveal: {prophecy.Name} (inserted sealed prophecy; flavour; client mod hides it and shows the Prophecy_2 plaque)");
                    return;
                }
                case "quad":
                {
                    // Dev helper: one sealed prophecy for every roster entry (marks 1..All.Length) into the personal Quad
                    // stash tab named args[1] (default "quad"; falls back to the first QuadStash tab). No coin cost and no
                    // active slot needed. Marks already sealed in that tab are skipped, so it ends up with one of each; the
                    // items are ordinary sealed prophecies (id = seal id carrying the mark), so the card, right-click use
                    // and insert work on them like on any sealed item. Existing items in the tab are never moved or removed.
                    var stash = Game.PersonalStashOf(player);
                    if (stash is null) { await who.Tell("No personal stash is available."); return; }
                    string wanted = args.Length > 1 ? string.Join(" ", args.Skip(1)).Trim() : "quad";
                    if (wanted.Length == 0) wanted = "quad";
                    int tab = -1;
                    string note = "";
                    for (int t = 0; t < stash.Count; t++)
                    {
                        if (!string.Equals(stash.NameOf(t), wanted, StringComparison.OrdinalIgnoreCase)) continue;
                        if (stash.TabType(t) == 7) { tab = t; break; }
                        note = $"tab '{stash.NameOf(t)}' is {stash.TypeOf(t)}, not a Quad stash";
                    }
                    if (tab < 0)
                    {
                        for (int t = 0; t < stash.Count; t++) if (stash.TabType(t) == 7) { tab = t; break; }
                    }
                    if (tab < 0) { await who.Tell($"No Quad stash tab found{(note.Length > 0 ? " (" + note + ")" : "")}."); return; }

                    var catalog = Game.ItemsFor(player);
                    EnsureOverlays(catalog);
                    if (world.Crafting.TypeHash(SealItemId) is not { } sealHash || catalog.ByHash(sealHash) is not { } sealType)
                    { await who.Tell("The prophecy item is not in this data set."); return; }
                    var used = UsedSealIds(player);
                    var before = stash.Inventory(tab).Items;
                    var presentMarks = new HashSet<int>();
                    foreach (var it in before)
                    {
                        if (catalog.ByHash(it.Item.TypeHash) is not { } baseType || !IsSealType(baseType.Id)) continue;
                        int existingMark = AccountStash.IsSealItemId(it.Id) ? (int)((it.Id - AccountStash.SealItemIdBase) & 0xFF)
                            : (it.Item.ForeseeSeed is >= 1 and <= 255 ? (int)it.Item.ForeseeSeed : it.Item.ItemLevel);
                        if (existingMark >= 1 && existingMark <= All.Length) presentMarks.Add(existingMark);
                    }
                    var grid = AccountStash.Types[7];
                    var added = new List<InventoryItem>();
                    var addedMarks = new List<int>();
                    int skippedPresent = 0, skippedFailed = 0;
                    string lastWhy = "";
                    for (int mark = 1; mark <= All.Length; mark++)
                    {
                        if (presentMarks.Contains(mark)) { skippedPresent++; continue; }
                        uint id = AllocateSealId(used, mark);
                        if (id == 0) { skippedFailed++; lastWhy = "no free seal id copy"; continue; }
                        var created = ItemCatalog.Create(sealType) with { ItemLevel = (byte)mark, ForeseeSeed = (uint)mark };
                        (int X, int Y)? cell = null;
                        for (int y = 0; y < grid.Height && cell is null; y++)
                        {
                            for (int x = 0; x < grid.Width; x++)
                            {
                                if (stash.IsFree(tab, x, y, created, Game.ShapeOf)) { cell = (x, y); break; }
                            }
                        }
                        if (cell is not { } at) { used.Remove(id); skippedFailed++; lastWhy = "the tab is full"; continue; }
                        var put = stash.Place(tab, at.X, at.Y, new InventoryItem(id, 0, 0, created), Game.ShapeOf, out string placeWhy);
                        if (put is not (var placed, null))
                        {
                            used.Remove(id);
                            skippedFailed++;
                            lastWhy = "the tab refused the item: " + placeWhy;
                            continue;
                        }
                        added.Add(placed);
                        addedMarks.Add(mark);
                    }
                    if (added.Count > 0)
                    {
                        await Game.SendTabChange(player, stash, tab, [], added,
                            $"0x00bf quad: dev stocked {added.Count} sealed prophecies into stash tab {tab}");
                    }
                    string tabName = stash.NameOf(tab);
                    int sealedNow = presentMarks.Count + added.Count;
                    string summary = $"Quad stash '{tabName}' (tab {tab + 1}, {stash.TypeOf(tab)}): placed {added.Count} sealed prophecies; " +
                        $"already in the tab and skipped: {skippedPresent}; failed: {skippedFailed}{(lastWhy.Length > 0 ? " (" + lastWhy + ")" : "")}; " +
                        $"sealed prophecies in the tab: {sealedNow}/{All.Length}; items in the tab: {stash.Inventory(tab).Items.Count}.";
                    _mod?.Log("quad: " + summary + $" first mark {(addedMarks.Count > 0 ? addedMarks[0].ToString() : "-")}, last mark {(addedMarks.Count > 0 ? addedMarks[^1].ToString() : "-")}" + (note.Length > 0 ? " [" + note + "]" : ""));
                    try
                    {
                        var report = new Dictionary<string, object>
                        {
                            ["utc"] = DateTime.UtcNow.ToString("o"),
                            ["area"] = player.Layout.Id,
                            ["tabIndex"] = tab,
                            ["tabName"] = tabName,
                            ["tabType"] = stash.TypeOf(tab),
                            ["rosterCount"] = All.Length,
                            ["itemsInTabBefore"] = before.Count,
                            ["alreadySealedInTab"] = presentMarks.OrderBy(m => m).ToArray(),
                            ["placedCount"] = added.Count,
                            ["placedMarks"] = addedMarks,
                            ["placedIds"] = added.Select(a => a.Id.ToString("x8")).ToArray(),
                            ["skippedAlreadyPresent"] = skippedPresent,
                            ["skippedFailed"] = skippedFailed,
                            ["lastFailure"] = lastWhy,
                            ["sealedInTabAfter"] = sealedNow,
                            ["itemsInTabAfter"] = stash.Inventory(tab).Items.Count,
                        };
                        string dir = Path.Combine("data", "mods", "prophecy");
                        Directory.CreateDirectory(dir);
                        File.WriteAllText(Path.Combine(dir, "quad-stock-report.json"), JsonSerializer.Serialize(report));
                    }
                    catch
                    {
                        // the chat summary and the log line above still report the outcome
                    }
                    await who.Tell(summary);
                    return;
                }
                default:
                {
                    await who.Tell("[prophecy-ui]");
                    var lines = new List<string> { $"Prophecies: {Count(slots)}/{MaxActive}" };
                    for (int i = 0; i < MaxActive; i++)
                    {
                        var p = Find(slots[i]);
                        lines.Add(p is null ? $"  {i + 1}. (empty)" : $"  {i + 1}. {p.Name} — {p.Prediction} (seal {p.SealCost})");
                    }
                    lines.Add("  /prophecy seek — spend a Silver Coin; seal <n> — item out; insert — item back in");
                    lines.Add("  /prophecy activate <id|name> — dev: add a prophecy to the first free slot, no coin cost");
                    lines.Add("  /prophecy quad [tab] — dev: one sealed prophecy for each of the roster into the Quad stash ('quad')");
                    await who.Tell(string.Join("\n", lines));
                    return;
                }
            }
        }
        finally { WriteClientState(player); } // refresh the client after the command changes the slots
    }
}
