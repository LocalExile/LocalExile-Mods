using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Necropolis;

public sealed partial class NecropolisMod
{
    const byte LeceRuleset = 0xA0;
    const string LeceChannel = "necropolis-league";

    readonly ConditionalWeakTable<Player, object> _leceClients = new();
    readonly ConditionalWeakTable<Player, object> _leceReady = new();
    /// <summary>Clients whose ClientReady says they show the Lantern before an area (<c>"lanternPreEntry": true</c>); only
    /// their moves are held for it, so an older client is never left without an ENTER button.</summary>
    readonly ConditionalWeakTable<Player, object> _preEntryClients = new();
    long _leceSeq = DateTime.UtcNow.Ticks;

    bool KnownLece(Player player) => _leceClients.TryGetValue(player, out _);

    void HookLece(string id)
    {
        GameEvents.Packet(InstanceRulesets.ActionId).Add(id, async (player, message) =>
        {
            byte row;
            byte[] payload;
            try { (row, payload) = InstanceRulesets.ReadAction(message); }
            catch (InvalidDataException) { return false; }

            if (row != LeceRuleset || !Unwrap(payload, out var channel, out var type, out var json))
                return false;

            if (channel == "__host" && type == "ClientHandshake")
            {
                bool has = HandshakeHasPlugin(json);
                if (has) _leceClients.AddOrUpdate(player, new object());
                else { _leceClients.Remove(player); _leceReady.Remove(player); }
                if (!has) return false;

                await Program.PlayerOf(player).Send(
                    InstanceRulesets.Data(LeceRuleset, Envelope("__host", "ServerHandshake",
                        "{\"serverVersion\":\"LocalExile-3.29.3d\",\"bridgeVersion\":\"1.2.3\",\"protocolVersion\":1,\"hostRulesetId\":160,\"preferredTransport\":1,\"requiredMods\":[],\"serverCapabilities\":[\"necropolis\"],\"expectedContentRowMapDigest\":null}",
                        Interlocked.Increment(ref _leceSeq))),
                    "0x02c9 LECE ServerHandshake (necropolis)");
                _leceReady.AddOrUpdate(player, new object());
                _mod.Log($"necropolis: LECE client connected for {player.Character.Name}");
                RunInBackground("first state push", async token =>
                {
                    await Task.Delay(500, token);
                    if (!player.Closed) await PushState(player);
                });
                return false;
            }

            if (!channel.Equals(LeceChannel, StringComparison.OrdinalIgnoreCase)) return false;
            if (!KnownLece(player) || player.Closed || player.LeavingArea || _stopping.IsCancellationRequested) return true;

            if (type == "ClientReady")
            {
                _leceReady.AddOrUpdate(player, new object());
                if (json.Contains("\"lanternPreEntry\":true", StringComparison.OrdinalIgnoreCase)) _preEntryClients.AddOrUpdate(player, new object());
                else _preEntryClients.Remove(player);
                await PushState(player);
                return true;
            }

            await HandleLeceActionAsync(player, type, json);
            return true;
        });
    }

    async Task HandleLeceActionAsync(Player player, string type, string json)
    {
        try
        {
            using var doc = string.IsNullOrWhiteSpace(json) ? null : JsonDocument.Parse(json);
            var root = doc?.RootElement;

            switch (type)
            {
                case "VisitNecropolis":
                    await WarpToNecropolisAsync(player, "Necropolis HUD Visit");
                    break;
                case "SelectItemType":
                    if (root?.TryGetProperty("itemType", out var itProp) == true && itProp.GetString() is { Length: > 0 } it)
                    {
                        var st = StateOf(player);
                        lock (st)
                        {
                            if (!string.Equals(st.SelectedItemType, it, StringComparison.OrdinalIgnoreCase)) st.SelectedBaseId = null;
                            st.SelectedItemType = it;
                            // The grave the Tome is open on (its connected corpses make the craft) and the chosen base.
                            if (root?.TryGetProperty("slot", out var tomeSlot) == true && tomeSlot.ValueKind == JsonValueKind.Number) st.TomeSlot = tomeSlot.GetInt32();
                            if (root?.TryGetProperty("baseId", out var baseProp) == true)
                                st.SelectedBaseId = baseProp.ValueKind == JsonValueKind.String && baseProp.GetString() is { Length: > 0 } b ? b : null;
                        }
                        SaveState(player);
                        await PushState(player);
                    }
                    break;
                case "BuryCorpse":
                    if (root?.TryGetProperty("corpseId", out var cid) == true && root?.TryGetProperty("slot", out var slot) == true)
                        await BuryCorpseAsync(player, cid.GetInt32(), slot.GetInt32());
                    break;
                case "ExhumeCorpse":
                    if (root?.TryGetProperty("slot", out var exSlot) == true)
                        await ExhumeCorpseAsync(player, exSlot.GetInt32());
                    break;
                case "ClearGraves":
                    await ClearGravesAsync(player);
                    break;
                case "CollectGroundCorpse":
                    if (root?.TryGetProperty("id", out var gcid) == true)
                        await CollectGroundCorpseAsync(player, gcid.GetInt32());
                    break;
                case "ItemiseGroundCorpse":
                    if (root?.TryGetProperty("id", out var giid) == true)
                        await ItemiseGroundCorpseAsync(player, giid.GetInt32());
                    break;
                case "ItemiseCorpse":
                    if (root?.TryGetProperty("corpseId", out var icid) == true)
                        await ItemiseCorpseAsync(player, icid.GetInt32());
                    break;
                case "CremateCorpse":
                    if (root?.TryGetProperty("corpseId", out var ccid) == true)
                        await CremateCorpseAsync(player, ccid.GetInt32());
                    break;
                case "ExorciseCraft":
                    string? itemType = root?.TryGetProperty("itemType", out var ov) == true ? ov.GetString() : null;
                    int craftSlot = root?.TryGetProperty("slot", out var cs) == true && cs.ValueKind == JsonValueKind.Number ? cs.GetInt32() : -1;
                    string? craftBase = root?.TryGetProperty("baseId", out var cb) == true && cb.ValueKind == JsonValueKind.String ? cb.GetString() : null;
                    await ExorciseCraftAsync(player, itemType, craftSlot, craftBase);
                    break;
                case "SwapLantern":
                    if (root?.TryGetProperty("a", out var aProp) == true && root?.TryGetProperty("b", out var bProp) == true)
                        await SwapLanternSlotsAsync(player, aProp.GetInt32(), bProp.GetInt32());
                    break;
                case "ApplyAllflame":
                    if (root?.TryGetProperty("slot", out var afSlot) == true)
                        await ApplyAllflameFromInventoryAsync(player, afSlot.GetInt32(),
                            root?.TryGetProperty("itemId", out var afItem) == true ? afItem.GetString() : null);
                    break;
                case "EnterArea":
                    await EnterHeldAreaAsync(player);
                    break;
                case "PreviewLantern":
                    if (root?.TryGetProperty("area", out var pvArea) == true && pvArea.TryGetInt32(out int pva) && pva is > 0 and <= ushort.MaxValue)
                        await PreviewLanternAsync(player, (ushort)pva);
                    break;
                case "CancelLantern":
                    await CancelHeldAreaAsync(player);
                    break;
            }
        }
        catch (Exception ex)
        {
            _mod.Log($"necropolis: LECE action {type} failed: {ex.Message}");
        }
    }

    async Task Lece(Player player, string type, string json)
    {
        try
        {
            if (_stopping.IsCancellationRequested || !KnownLece(player) || player.Closed) return;
            if (!_leceReady.TryGetValue(player, out _)) return;
            await Program.PlayerOf(player).Send(
                InstanceRulesets.Data(LeceRuleset, Envelope(LeceChannel, type, json, Interlocked.Increment(ref _leceSeq))),
                $"0x02c9 necropolis {type}");
        }
        catch (Exception ex)
        {
            _mod.Log($"necropolis: LECE send {type} failed: {ex.Message}");
        }
    }

    Task PushState(Player player)
    {
        if (!KnownLece(player) || !_leceReady.TryGetValue(player, out _) || player.Closed)
            return Task.CompletedTask;

        var st = StateOf(player);
        // Grave slot -> in-world gravestone entity id, so the client can float the grave icons above each headstone.
        uint[] graveObjects = [];
        if (IsHub(player) && _hubInstances.TryGetValue(player.Instance, out var hub))
        {
            graveObjects = new uint[GraveCount];
            foreach (var (slot, grave) in hub.SlotToGrave)
                if ((uint)slot < (uint)graveObjects.Length) graveObjects[slot] = grave.ObjectId;
        }
        object payload;
        lock (st)
        {
            // The Tome shows the craft of the grave it is open on: that grave's connected corpses (retail).
            var craftGraves = st.TomeSlot >= 0 && st.Graves.ContainsKey(st.TomeSlot) ? ConnectedGraves(st.Graves, st.TomeSlot) : st.Graves;
            var summary = SummarizeGraves(craftGraves);
            string? uniqueFamily = CompleteUniqueFamily(craftGraves);
            var tomeBases = Game.ItemsFor(player) is { } craftCatalog
                ? CraftBasesFor(craftCatalog, st.SelectedItemType, summary.FinalItemLevel).Select(b => new { id = b.Id, name = b.Name, level = b.DropLevel }).ToArray()
                : [];
            var lantern = ActiveLantern(player, out bool preEntry);
            payload = new
            {
                inHub = IsHub(player),
                preEntry,
                lanternArea = lantern?.AreaName ?? "",
                lanternLevel = lantern?.AreaLevel ?? 0,
                embers = EmbersOf(player),
                doors = LanternDoors(player),
                inCombat = IsCombatArea(player),
                areaId = player.Layout.Id,
                selectedItemType = st.SelectedItemType,
                selectedBase = st.SelectedBaseId ?? "",
                tomeSlot = st.TomeSlot,
                tomeBases,
                // Four corpses of one family connected: the craft makes that family's unique.
                uniqueCraft = uniqueFamily is null ? "" : UniqueOfFamily.GetValueOrDefault(uniqueFamily, ""),
                maxMorgue = _settings.MaxMorgueCorpses,
                totalCrafted = st.TotalCrafted,
                groundCorpses = GroundCorpsesOf(player).Select(g => new { id = g.Id, entity = g.Marker, x = g.X, y = g.Y, name = g.Corpse.MonsterName, family = g.Corpse.Family, level = g.Corpse.Level, mod = g.Corpse.ModDisplay }).ToArray(),
                morgue = st.Morgue.Select(c => new { id = c.Id, name = c.MonsterName, family = c.Family, level = c.Level, mod = c.ModDisplay }).ToArray(),
                graveObjects,
                graves = st.Graves.Select(kv => new { slot = kv.Key, id = kv.Value.Id, name = kv.Value.MonsterName, family = kv.Value.Family, level = kv.Value.Level, mod = kv.Value.ModDisplay }).ToArray(),
                summary = new
                {
                    buried = summary.BuriedCount,
                    ilvl = summary.FinalItemLevel,
                    ilvlBonus = summary.ItemLevelBonus,
                    explicits = summary.ExplicitCount,
                    quality = summary.Quality,
                    tierAll = summary.TierRatingAll,
                    fracture = summary.FractureChance,
                    split = summary.SplitChance,
                    mirror = summary.MirrorChance,
                    extraItem = summary.ExtraItemChance,
                    minLinks = summary.MinLinks,
                    corrupt = summary.Corrupt,
                    specialBase = summary.SpecialBase ?? "",
                    influence = summary.InfluenceKind ?? "",
                    tagMore = summary.TagMore,
                    tagRarer = summary.TagRarer,
                },
                lantern = lantern?.Slots.Select(s => new
                {
                    index = s.Index,
                    // A pack an Ember transformed shows the Ember's pack: its name and its Lantern portrait.
                    pack = s.Allflame is { } t && EmberTransforms(t) && EmberPackInfo(t).Name.Length > 0 ? EmberPackInfo(t).Name : s.PackName,
                    packIcon = s.Icon,
                    allflameIcon = s.Allflame is { } a ? EmberPackInfo(a).Icon : "",
                    allflameArt = s.Allflame is { } b && Game.ItemsFor(player)?.Find(b.ItemId) is { } bt ? ArtOf(bt.VisualIdentity) : "",
                    packDesc = s.PackDesc,
                    modName = s.Mod.Name,
                    modDesc = s.Mod.Description,
                    devoted = s.Mod.Devoted,
                    tier = s.Mod.PackRow >= 0 ? s.Mod.TierNumber : s.Mod.Tier,
                    tierName = s.Mod.TierName,
                    // A map pack's implicits, in the retail wording (NecropolisPackImplicits).
                    implicits = new[]
                    {
                        s.PackSizePct > 0 ? "50% more Pack Size" : s.PackSizePct < 0 ? "50% less Pack Size" : null,
                        s.TierShift > 0 ? "+1 to Modifier Tier" : s.TierShift < 0 ? "-1 to Modifier Tier" : null,
                    }.Where(x => x is not null).ToArray(),
                    allflame = s.Allflame?.ItemName ?? "",
                    allflameDesc = s.Allflame?.Description ?? "",
                }).ToArray() ?? [],
            };
        }

        return Lece(player, "NecropolisState", JsonSerializer.Serialize(payload));
    }

    static bool HandshakeHasPlugin(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("installedMods", out var mods) || mods.ValueKind != JsonValueKind.Array)
                return false;
            foreach (var m in mods.EnumerateArray())
                if (m.TryGetProperty("id", out var id) && id.GetString()?.Equals(LeceChannel, StringComparison.OrdinalIgnoreCase) == true)
                    return true;
        }
        catch { }
        return false;
    }

    static byte[] Envelope(string channel, string type, string json, long seq)
    {
        byte[] c = Encoding.UTF8.GetBytes(channel), t = Encoding.UTF8.GetBytes(type), j = Encoding.UTF8.GetBytes(json);
        var buf = new byte[4 + 2 + 2 + c.Length + 2 + t.Length + 4 + j.Length + 8];
        var sp = buf.AsSpan();
        int o = 0;
        BinaryPrimitives.WriteUInt32BigEndian(sp[o..], 0x4E4D4F44); o += 4;
        BinaryPrimitives.WriteUInt16BigEndian(sp[o..], 1); o += 2;
        BinaryPrimitives.WriteUInt16BigEndian(sp[o..], (ushort)c.Length); o += 2; c.CopyTo(sp[o..]); o += c.Length;
        BinaryPrimitives.WriteUInt16BigEndian(sp[o..], (ushort)t.Length); o += 2; t.CopyTo(sp[o..]); o += t.Length;
        BinaryPrimitives.WriteUInt32BigEndian(sp[o..], (uint)j.Length); o += 4; j.CopyTo(sp[o..]); o += j.Length;
        BinaryPrimitives.WriteInt64BigEndian(sp[o..], seq);
        return buf;
    }

    static bool Unwrap(ReadOnlySpan<byte> f, out string channel, out string type, out string json)
    {
        channel = type = json = "";
        if (f.Length < 22 || BinaryPrimitives.ReadUInt32BigEndian(f) != 0x4E4D4F44) return false;
        if (BinaryPrimitives.ReadUInt16BigEndian(f[4..]) != 1) return false;
        int o = 6;
        int cl = BinaryPrimitives.ReadUInt16BigEndian(f[o..]); o += 2;
        if (o + cl + 2 > f.Length) return false;
        channel = Encoding.UTF8.GetString(f.Slice(o, cl)); o += cl;
        int tl = BinaryPrimitives.ReadUInt16BigEndian(f[o..]); o += 2;
        if (o + tl + 4 > f.Length) return false;
        type = Encoding.UTF8.GetString(f.Slice(o, tl)); o += tl;
        long jl = BinaryPrimitives.ReadUInt32BigEndian(f[o..]); o += 4;
        if (o + jl + 8 != f.Length) return false;
        json = Encoding.UTF8.GetString(f.Slice(o, (int)jl));
        return true;
    }
}
