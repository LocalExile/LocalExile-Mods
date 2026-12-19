using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Necropolis;

/// <summary>
/// Retail flow of the Lantern of Arimor: each way into a combat area carries the Lantern, which shows that area's monster
/// packs ahead of time; the player rearranges them, slots Allflame Embers, and ENTER takes them in. One Lantern is kept per
/// destination area, so the preview from the door and the Lantern shown when walking through it are the same, and the
/// instance created behind the door keeps it.
/// Walking through a door into an area whose Lantern was not accepted yet holds the move
/// (<see cref="GameEvents.TravelRefusal"/>) and replays it with <see cref="Game.ChangeArea"/> on ENTER.
/// Also tells the client this is the Necropolis league (league category 52): the World panel shows its Necropolis pin
/// only in that category, and the league card shows the retail Necropolis banner by it.
/// </summary>
public sealed partial class NecropolisMod
{
    /// <summary>LeagueCategoryToDisplayName "Necropolis" (the client's banner table maps 52 to it).</summary>
    public const int NecropolisLeagueCategory = 52;

    /// <summary>An accepted Lantern is kept this long, so going back into the area's instance does not ask again.</summary>
    static readonly TimeSpan LanternMemory = TimeSpan.FromMinutes(15);

    sealed class DestinationLantern
    {
        public required AreaLanternState Lantern { get; init; }
        public DateTime Made { get; init; } = DateTime.UtcNow;
        public bool Accepted { get; set; }
        public bool Entered { get; set; }
    }

    sealed class PlayerLanterns
    {
        public readonly Dictionary<ushort, DestinationLantern> ByArea = [];
        /// <summary>The destination whose Lantern is open (from a door's medallion or a held move).</summary>
        public ushort? Showing;
        /// <summary>The move held for the Lantern, replayed on ENTER.</summary>
        public PendingTransfer? Held;
        public bool HeldConfirmed;
        /// <summary>A Map Device activation held for the Lantern (the map's area, the Activate's target and boss option),
        /// replayed on ENTER; MapConfirmed lets that replay through.</summary>
        public (ushort Area, ushort Target, byte Boss)? HeldMap;
        public ushort? MapConfirmed;
    }

    // By character, not by Player: each area change is a new connection and Player, and the new area must still find the
    // Lantern accepted at the door before it.
    readonly ConcurrentDictionary<string, PlayerLanterns> _destLanterns = new(StringComparer.OrdinalIgnoreCase);
    static readonly ConcurrentDictionary<ushort, (string Id, string Name, int Level, bool Town, bool Hideout)> AreaInfoCache = new();

    void HookPreEntry(string id)
    {
        InstanceEvents.LeagueCategory.Add(id, _ => NecropolisLeagueCategory);

        // Retail: Activate on the Map Device opens the map's Lantern before any portal; the map and its fragments are only
        // used once ENTER finalises it. Not for unique maps, Atlas Memories (memory line), Maven invitations or the
        // campaign device, as retail. The activation is refused here (nothing is consumed) and replayed on ENTER.
        GameEvents.MapOpening.Add(id, request =>
        {
            var player = request.Player;
            if (request.Opening is not { } op) return;
            bool maven = request.Slots.Any(sl => MapDevice.IsMavenInvitation(sl.TypeHash));
            bool lece = KnownLece(player) && _leceReady.TryGetValue(player, out _);
            _mod.Log($"necropolis: map device {op.Area.Id} (target 0x{request.Target:x4}): campaign={request.Campaign} mapArea={op.Area.IsMapArea} "
                + $"unique={op.Area.IsUniqueMapArea} maven={maven} lanternUi={lece}");
            if (request.Campaign || op.Area.IsUniqueMapArea || request.Target == MemoryLineTarget || maven || !lece) return;
            ushort area = op.Area.Hash16;
            var pl = _destLanterns.GetOrAdd(CharacterKey(player), _ => new PlayerLanterns());
            lock (pl)
            {
                if (pl.MapConfirmed == area) { pl.MapConfirmed = null; return; }     // the ENTER replay
                pl.ByArea.Remove(area);                                                // a new map run: a fresh Lantern
                int level = op.Area.Level > 0 ? op.Area.Level : AreaInfo(area)?.Level ?? 0;
                DestinationFor(player, pl, area, (op.Area.Id, op.Area.Name, level, false, false));
                pl.Showing = area;
                pl.Held = null;
                pl.HeldMap = (area, request.Target, op.BossOption);
            }
            request.Opening = null;
            request.Reason = $"The Lantern of Arimor reveals the spirits haunting {op.Area.Name}.";
            RunInBackground("opening the Lantern before an area", async _ =>
            {
                await PushState(player);
                await Lece(player, "OpenLantern", "{\"preEntry\":true}");
            });
        });

        GameEvents.TravelRefusal.Add(id, (player, t) =>
        {
            var pl = _destLanterns.GetOrAdd(CharacterKey(player), _ => new PlayerLanterns());
            lock (pl)
            {
                if (pl.Held is not null && ReferenceEquals(pl.Held, t) && pl.HeldConfirmed) return null;  // the ENTER replay
                if (!ShouldShowLantern(player, t, out var info)) return null;
                var dl = DestinationFor(player, pl, t.Area, info);
                if (dl.Accepted) return null;                                   // accepted from the door: go straight in
                pl.Held = t;
                pl.HeldConfirmed = false;
                pl.Showing = t.Area;
            }
            RunInBackground("opening the Lantern before an area", async _ =>
            {
                await PushState(player);
                await Lece(player, "OpenLantern", "{\"preEntry\":true}");
            });
            return $"The Lantern of Arimor reveals the spirits haunting {AreaInfo(t.Area)?.Name}.";
        });

        // The instance entered keeps the Lantern accepted for it. PlayerEntered, not AreaGenerated: an instance still open
        // from an earlier visit is resumed without being generated again, and must take the Lantern too.
        GameEvents.PlayerEntered.Add(id, async player =>
        {
            if (!_destLanterns.TryGetValue(CharacterKey(player), out var pl)) return;
            DestinationLantern? dl;
            lock (pl)
            {
                pl.Held = null;
                pl.HeldConfirmed = false;
                pl.HeldMap = null;
                pl.Showing = null;
                if (!pl.ByArea.TryGetValue(player.Layout.Hash, out dl) || !dl.Accepted || dl.Entered) dl = null;
                if (dl is not null) dl.Entered = true;
            }
            if (dl is null || !IsCombatArea(player)) return;
            dl.Lantern.AreaId = player.Layout.Id;
            _lanterns.AddOrUpdate(player.Instance, dl.Lantern);
            await PushState(player);
            // A resumed instance kept its monsters, and a pack can fail to place: an Ember none of whose monsters are
            // in the area brings its pack in now.
            await SpawnMissingEmberPacksAsync(player, dl.Lantern);
        });
    }

    /// <summary>The Map Device Activate target of the Atlas Memory line (PortalsFeature.MemoryLineActivateTarget).</summary>
    const ushort MemoryLineTarget = 0xFFFF;

    DestinationLantern DestinationFor(Player player, PlayerLanterns pl, ushort area, (string Id, string Name, int Level, bool Town, bool Hideout) info)
    {
        if (pl.ByArea.TryGetValue(area, out var dl) && DateTime.UtcNow - dl.Made < LanternMemory) return dl;
        dl = new DestinationLantern { Lantern = NewLantern(player, info.Id, info.Name, info.Level) };
        pl.ByArea[area] = dl;
        foreach (var old in pl.ByArea.Where(kv => DateTime.UtcNow - kv.Value.Made >= LanternMemory).Select(kv => kv.Key).ToList())
            pl.ByArea.Remove(old);
        return dl;
    }

    bool ShouldShowLantern(Player player, PendingTransfer t, out (string Id, string Name, int Level, bool Town, bool Hideout) info)
    {
        info = default;
        if (t.Instance != 0 || t.Done is not null) return false;       // a chosen instance or a map-device portal
        // Retail shows the Lantern at an area transition (a door), not for waypoint travel: a waypoint (or the instance list
        // it opens) goes straight in, and the area takes its default Lantern.
        if (t.AtWaypoint || t.TransitionType == InstanceTransfer.TransitionWaypoint) return false;
        if (!KnownLece(player) || !_leceReady.TryGetValue(player, out _)) return false;  // no client UI to show it in
        if (!_preEntryClients.TryGetValue(player, out _)) return false;                    // an older client: enter directly
        if (!IsLanternArea(t.Area, out info)) return false;
        return t.Area != player.Layout.Hash;
    }

    static bool IsLanternArea(ushort hash, out (string Id, string Name, int Level, bool Town, bool Hideout) info)
    {
        info = default;
        if (AreaInfo(hash) is not { } area) return false;
        info = area;
        return !area.Town && !area.Hideout && LanternAreas().Contains(hash);
    }

    static HashSet<ushort>? _lanternAreas;

    /// <summary>
    /// The areas the Lantern of Arimor covers, as retail: the campaign's zones (acts 1 to 10: ids 1_1 … 1_5 and 2_6 …
    /// 2_10) and the Atlas maps (MapWorlds…, IsMapArea, not unique). Not the Labyrinth, the Menagerie, the Mine, Heist,
    /// Sanctum, the Act 11 areas or other league areas, whose ids follow neither pattern.
    /// </summary>
    static HashSet<ushort> LanternAreas()
    {
        if (_lanternAreas is { } known) return known;
        var set = new HashSet<ushort>();
        var campaign = new System.Text.RegularExpressions.Regex(@"^(1_[1-5]|2_(6|7|8|9|10))_");
        foreach (var r in ClientTables.TableOrEmpty("WorldAreas"))
        {
            if (r.IntOrNull("HASH16") is not int hash) continue;
            string id = r.TextOrNull("Id") ?? "";
            if (r.IntOrNull("IsTown") == 1 || r.IntOrNull("IsHideout") == 1 || r.IntOrNull("IsLabyrinthArea") == 1) continue;
            bool map = r.IntOrNull("IsMapArea") == 1 && r.IntOrNull("IsUniqueMapArea") != 1 && id.StartsWith("MapWorlds", StringComparison.Ordinal);
            if (map || campaign.IsMatch(id)) set.Add((ushort)hash);
        }
        return _lanternAreas = set;
    }

    static (string Id, string Name, int Level, bool Town, bool Hideout)? AreaInfo(ushort hash)
    {
        if (AreaInfoCache.TryGetValue(hash, out var hit)) return hit;
        if (ClientTables.TableOrNull("WorldAreas") is not { } areas) return null;
        foreach (var r in areas)
        {
            if (r.IntOrNull("HASH16") != hash) continue;
            var info = (r.TextOrNull("Id") ?? "", r.TextOrNull("Name") ?? "", r.IntOrNull("AreaLevel") ?? 0,
                r.BoolOrNull("IsTown") ?? false, r.BoolOrNull("IsHideout") ?? false);
            AreaInfoCache[hash] = info;
            return info;
        }
        return null;
    }

    /// <summary>The doors of the player's area into combat areas, for the Lantern medallions above them.</summary>
    IReadOnlyList<object> LanternDoors(Player player)
    {
        var list = new List<object>();
        if (IsHub(player)) return list;
        foreach (var (doorId, gate) in player.Layout.AreaTransitions)
        {
            if (gate.TeleportTo is not null || gate.DestinationHash16 == player.Layout.Hash) continue;
            if (!IsLanternArea(gate.DestinationHash16, out var info)) continue;
            list.Add(new { id = doorId, area = gate.DestinationHash16, name = info.Name });
        }
        return list;
    }

    /// <summary>A door's medallion: the Lantern of the area behind it, ahead of time.</summary>
    async Task PreviewLanternAsync(Player player, ushort area)
    {
        if (!IsLanternArea(area, out var info)) return;
        var pl = _destLanterns.GetOrAdd(CharacterKey(player), _ => new PlayerLanterns());
        lock (pl)
        {
            DestinationFor(player, pl, area, info);
            pl.Showing = area;
        }
        await PushState(player);
        await Lece(player, "OpenLantern", "{\"preEntry\":true}");
    }

    /// <summary>ENTER: accepts the Lantern; a held move then goes ahead, else the player walks through the door.</summary>
    async Task EnterHeldAreaAsync(Player player)
    {
        if (!_destLanterns.TryGetValue(CharacterKey(player), out var pl)) return;
        PendingTransfer? go;
        (ushort Area, ushort Target, byte Boss)? map = null;
        lock (pl)
        {
            if (pl.Showing is not { } area || !pl.ByArea.TryGetValue(area, out var dl)) return;
            dl.Accepted = true;
            pl.Showing = null;
            go = pl.Held is not null && pl.Held.Area == area ? pl.Held : null;
            pl.HeldConfirmed = go is not null;
            if (pl.HeldMap is { } hm && hm.Area == area)
            {
                map = hm;
                pl.HeldMap = null;
                pl.MapConfirmed = area;
            }
        }
        if (map is { } m)
        {
            // The Map Device's own Activate (C→S 0x00d8: target, boss option), now let through: the map is used and the
            // portals open; the accepted Lantern goes with the instance made behind them.
            try { await GameEvents.AnyPacket(player, 0x00d8, [0x00, 0xd8, (byte)(m.Target >> 8), (byte)m.Target, m.Boss]); }
            finally { lock (pl) if (pl.MapConfirmed == m.Area) pl.MapConfirmed = null; }
            await PushState(player);
        }
        else if (go is not null) await Game.ChangeArea(player, go, "Lantern of Arimor: Enter");
        else await PushState(player);
    }

    /// <summary>Closing the Lantern without ENTER: the held move is dropped, the Lantern stays for that area.</summary>
    async Task CancelHeldAreaAsync(Player player)
    {
        if (!_destLanterns.TryGetValue(CharacterKey(player), out var pl)) return;
        lock (pl)
        {
            pl.Showing = null;
            pl.Held = null;
            pl.HeldConfirmed = false;
            pl.HeldMap = null;
        }
        await PushState(player);
    }

    /// <summary>The Lantern the player is looking at: a door's (ahead of time), else this area's.</summary>
    AreaLanternState? ActiveLantern(Player player, out bool preEntry)
    {
        preEntry = false;
        if (_destLanterns.TryGetValue(CharacterKey(player), out var pl))
            lock (pl)
                if (pl.Showing is { } area && pl.ByArea.TryGetValue(area, out var dl))
                {
                    preEntry = true;
                    return dl.Lantern;
                }
        return IsCombatArea(player) ? GetOrCreateLantern(player) : null;
    }
}
