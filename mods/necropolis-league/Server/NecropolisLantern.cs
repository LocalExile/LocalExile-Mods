using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Necropolis;

public sealed partial class NecropolisMod
{
    public sealed class LanternSlot
    {
        public int Index { get; set; }
        public string PackName { get; set; } = "";
        /// <summary>The retail Lantern portrait sprite (NecropolisPacks.Icon), or empty.</summary>
        public string Icon { get; set; } = "";
        public string PackDesc { get; set; } = "";
        public int PackDensityWeight { get; set; } = 100;
        public NecropolisData.PackModDef Mod { get; set; } = NecropolisData.LanternMods[0];
        public NecropolisData.AllflamePack? Allflame { get; set; }
        /// <summary>The MonsterPacks rows this Lantern pack stands for in the area: the ones an Ember on it replaces.</summary>
        public HashSet<int> PackRows { get; set; } = [];
        /// <summary>Whether the Ember's packs were built into an instance's monsters (HookAllflame): then the instance has
        /// them, wherever they stand, and none are spawned beside the player on entry.</summary>
        public bool EmberPlanned { get; set; }
        /// <summary>A map pack's size implicit (NecropolisPackImplicits): +50 "50% more Pack Size", -50 "50% less", 0 none.</summary>
        public int PackSizePct { get; set; }
        /// <summary>A map pack's tier implicit: +1 or -1 when its modifier was moved a tier up or down, 0 none.</summary>
        public int TierShift { get; set; }
    }

    public sealed class AreaLanternState
    {
        public string AreaId { get; set; } = "";
        public string AreaName { get; set; } = "";
        public int AreaLevel { get; set; }
        public List<LanternSlot> Slots { get; set; } = [];
    }

    static readonly string[] PackArchetypes =
    [
        "Vanguard Pack (High Density)",
        "Skirmisher Pack (Medium Density)",
        "Cabal Pack (Medium Density)",
        "Sentinel Pack (Low Density)",
        "Straggler Pack (Low Density)",
    ];

    static readonly int[] PackWeights = [34, 24, 20, 14, 8];

    readonly ConditionalWeakTable<InstanceState, AreaLanternState> _lanterns = new();

    void HookLantern(string id)
    {
        // Generate Lantern of Arimor on entering any combat area
        GameEvents.AreaGenerated.Add(id, async player =>
        {
            await RaiseUnderLevelEmbersAsync(player);
            if (!IsCombatArea(player)) return;
            GetOrCreateLantern(player);
            await PushState(player);
        });

        // Apply Lantern & Allflame quantity, rarity, and bonus drops on kills
        GameEvents.Drops.Add(id, drops =>
        {
            var player = drops.Player;
            if (!IsCombatArea(player)) return;
            var lantern = LanternFor(player) ?? GetOrCreateLantern(player);
            var (slot, emberMonster) = SlotOfMonster(lantern, drops.Monster);
            if (slot is null) return;
            // Embers drop from Haunted monsters, more often the higher their tier (retail): a mapped, non-Devoted pack's.
            bool haunted = MappedSlot(lantern, drops.Monster.VarietyId) is { } mapped && !mapped.Slot.Mod.Devoted;
            double tierFactor = 1 + Math.Max(0, slot.Mod.ModValuePct) / 100.0;

            var mod = slot.Mod;
            if (mod.QuantityPct > 0) drops.Quantity *= 1.0 + mod.QuantityPct / 100.0;
            if (mod.RarityPct > 0) drops.Rarity *= 1.0 + mod.RarityPct / 100.0;

            var rng = Random.Shared;

            // Allflame Ember drops from rare/unique or haunted allflame packs
            double allflameChance = _settings.AllflameDropChance;
            if (drops.Monster.Rarity == MonsterRarity.Rare) allflameChance *= 2.0;
            else if (drops.Monster.Rarity == MonsterRarity.Unique) allflameChance *= 4.0;
            if (mod.BonusDropKind == "allflame") allflameChance *= 3.0;

            // Only Embers the monster's level allows (their BaseItemTypes drop level), as retail drops them: an Ember below
            // its drop level makes the client's tooltip throw "format specifier requires signed argument" and crash.
            if (haunted && NecropolisData.Allflames.Count > 0 && rng.NextDouble() < Math.Min(0.45, allflameChance * tierFactor)
                && Game.ItemsFor(player) is { } catalog)
            {
                var eligible = NecropolisData.Allflames
                    .Where(a => catalog.Find(a.ItemId) is { } bt && bt.DropLevel <= drops.Monster.Level).ToList();
                if (eligible.Count > 0)
                {
                    // Common Embers far outweigh the chase ones (retail: the 3.24.0b additions and the Flaring Embers were
                    // scarce); the drop table's weights are the server's, so these are ours.
                    int total = eligible.Sum(a => EmberWeight(a.ItemName));
                    int roll = rng.Next(total);
                    foreach (var a in eligible)
                        if ((roll -= EmberWeight(a.ItemName)) < 0) { drops.Items.Add(a.ItemName); break; }
                }
            }

            // Devoted modifier bonus drops
            switch (mod.BonusDropKind)
            {
                case "currency" when rng.NextDouble() < 0.16:
                    string[] cur = ["Orb of Alchemy", "Orb of Scouring", "Orb of Regret", "Vaal Orb", "Orb of Fusing", "Chromatic Orb", "Chaos Orb"];
                    drops.Items.Add(cur[rng.Next(cur.Length)]);
                    break;
                case "chaos" when rng.NextDouble() < 0.12:
                    drops.Items.Add("Chaos Orb");
                    break;
                case "divine" when drops.Monster.Rarity >= MonsterRarity.Rare && rng.NextDouble() < 0.08:
                    drops.Items.Add("Divine Orb");
                    break;
                case "scarab" when rng.NextDouble() < 0.10:
                    drops.Items.Add("Cartography Scarab");
                    break;
                case "allflame" when rng.NextDouble() < 0.10:
                    drops.Items.Add("Empty Coffin");
                    break;
            }

            // A Devoted pack's reward stats the kill rewards do not read (extra currency, conversions).
            if (MappedSlot(lantern, drops.Monster.VarietyId) is { } devotedHit && devotedHit.Slot.Mod.Devoted)
                DevotedDrops(player, devotedHit.Slot, drops, rng);

            // The slotted Ember's listed drops, for its own monsters only (as retail: "Pack monsters can drop ...").
            if (emberMonster && slot.Allflame is { } af)
            {
                string desc = af.Description;
                if (desc.Contains("drop no Items", StringComparison.OrdinalIgnoreCase)
                    || desc.Contains("do not drop items", StringComparison.OrdinalIgnoreCase))
                    drops.Cancel = true;
                else if (Game.ItemsFor(player) is { } items)
                    EmberDrops(items, af, drops, rng);
            }
        });

        // Apply Lantern & Allflame experience bonuses
        GameEvents.Experience.Add(id, exp =>
        {
            var player = exp.Player;
            if (!IsCombatArea(player)) return;
            var lantern = GetOrCreateLantern(player);
            var (slot, emberMonster) = SlotOfMonster(lantern, exp.Monster);
            if (slot is null) return;

            int xpPct = slot.Mod.ExperiencePct;
            if (emberMonster && slot.Allflame is { Description: var d } && d.Contains("Experience", StringComparison.OrdinalIgnoreCase))
                xpPct += 120;

            if (xpPct > 0)
                exp.Experience = (uint)Math.Clamp(Math.Round(exp.Experience * (1.0 + xpPct / 100.0)), 0, uint.MaxValue);
        });
    }

    AreaLanternState GetOrCreateLantern(Player player) =>
        _lanterns.GetValue(player.Instance, _ => NewLantern(player, player.Layout.Id, AreaInfo(player.Layout.Hash)?.Name ?? player.Layout.Id,
            AreaInfo(player.Layout.Hash)?.Level is > 0 and var level ? level : player.Pools.Level));

    const int MaxLanternPacks = 6;

    /// <summary>
    /// A fresh, random Lantern for an area, as retail rolls one per area: up to six of the area's own monster packs (by
    /// weight, the ones the client's NecropolisPacks table knows first, with their retail name and portrait), each with its
    /// own modifier, none repeated.
    /// </summary>
    /// <summary>
    /// A new Lantern for an area, as retail: each of the area's packs gets a Haunted modifier, or now and then a Devoted one,
    /// each rolled by its spawn weight among those its level allows and no two of one family. Killing Haunted monsters of
    /// higher tiers raises the chance of Devoted ones (the character's Anguish score, spent as Lanterns are rolled). In a map a
    /// pack may also get a size implicit (50% more or less pack size) or a tier implicit (its modifier a tier up or down).
    /// </summary>
    AreaLanternState NewLantern(Player? player, string areaId, string areaName, int areaLevel)
    {
        var rng = Random.Shared;
        var all = NecropolisData.LanternMods;
        bool retail = all.Count > 0 && all[0].PackRow >= 0;
        int level = Math.Max(1, areaLevel);
        var haunted = all.Where(m => !m.Devoted && (!retail || m.Level <= level)).ToList();
        var devoted = all.Where(m => m.Devoted && (!retail || m.Level <= level)).ToList();
        if (haunted.Count == 0) haunted = [.. all.Where(m => !m.Devoted)];
        var state = new AreaLanternState { AreaId = areaId, AreaName = areaName, AreaLevel = areaLevel };

        double devotedChance = _settings.DevotedModChance;
        if (player is not null)
        {
            var st = StateOf(player);
            lock (st)
            {
                devotedChance *= 1.0 + Math.Min(st.AnguishScore, AnguishScoreCap) / (double)AnguishScoreCap * 2.0;   // up to 3x
                st.AnguishScore = (int)(st.AnguishScore * 0.7);
            }
        }
        bool map = ServerLevels.IsMapArea(areaId);
        var families = new HashSet<string>(StringComparer.Ordinal);

        NecropolisData.PackModDef? Pick(List<NecropolisData.PackModDef> pool)
        {
            var open = pool.Where(m => !families.Contains(LanternModCatalog.Family(m))).ToList();
            if (open.Count == 0) open = pool;
            if (open.Count == 0) return null;
            int roll = rng.Next(Math.Max(1, open.Sum(m => Math.Max(1, m.Weight))));
            foreach (var m in open)
                if ((roll -= Math.Max(1, m.Weight)) < 0) return m;
            return open[^1];
        }

        var packs = AreaLanternPacks(areaId, rng);
        for (int i = 0; i < packs.Count; i++)
        {
            bool isDevoted = devoted.Count > 0 && rng.NextDouble() < devotedChance;
            var mod = Pick(isDevoted ? devoted : haunted) ?? Pick(isDevoted ? haunted : devoted) ?? all[0];
            families.Add(LanternModCatalog.Family(mod));
            var slot = new LanternSlot { Index = i, PackName = packs[i].Name, Icon = packs[i].Icon, PackDesc = packs[i].Desc,
                PackDensityWeight = packs[i].Weight, Mod = mod, PackRows = packs[i].Rows };
            if (map && retail)
            {
                if (rng.NextDouble() < MapImplicitChance) slot.PackSizePct = rng.Next(2) == 0 ? 50 : -50;
                if (rng.NextDouble() < MapImplicitChance)
                {
                    bool up = rng.Next(2) == 0;
                    if ((up ? mod.NextRow : mod.PrevRow) is int row && LanternModCatalog.ByPackRow.TryGetValue(row, out var shifted))
                    {
                        slot.Mod = shifted;
                        slot.TierShift = up ? 1 : -1;
                    }
                }
            }
            state.Slots.Add(slot);
        }
        return state;
    }

    /// <summary>How often a map pack gets each implicit (pack size, tier): server calibration, the retail rate is unknown.</summary>
    const double MapImplicitChance = 0.25;

    /// <summary>The Anguish score at which the Devoted chance is tripled.</summary>
    const int AnguishScoreCap = 20000;

    sealed record LanternPack(string Name, string Icon, string Desc, int Weight, HashSet<int> Rows);
    /// <summary>MonsterPacks row -> its retail Lantern pack (MonsterPacks.NecropolisPack -> NecropolisPacks row).</summary>
    static Dictionary<int, (string Name, string Icon, string Desc)>? _necroPacks;

    /// <summary>The chase Embers: the twelve added in 3.24.0b and the Flaring ones (poewiki "Allflame ember (Necropolis
    /// league)"), each a tenth as likely as a common Ember.</summary>
    static readonly HashSet<string> ChaseEmbers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Allflame Ember of Anarchy", "Allflame Ember of the False God", "Allflame Ember of Manifested Wealth",
        "Allflame Ember of Syndicate Researchers", "Allflame Ember of Syndicate Assassins", "Allflame Ember of Syndicate Escorts",
        "Allflame Ember of Syndicate Guards", "Allflame Ember of Synthetic Fury", "Allflame Ember of Trial Cores",
        "Allflame Ember of Trial Guards",
    };

    static int EmberWeight(string name) =>
        ChaseEmbers.Contains(name) || name.StartsWith("Flaring ", StringComparison.OrdinalIgnoreCase) ? 1 : 10;

    static Dictionary<int, (string Name, string Icon, string Desc)> NecroPacks()
    {
        if (_necroPacks is not null) return _necroPacks;
        var byRow = new Dictionary<int, (string, string, string)>();
        if (ClientTables.TableOrNull("NecropolisPacks") is { } table)
            foreach (var r in table)
                byRow[r.Index] = (r.TextOrNull("Name") ?? "", r.TextOrNull("Icon") ?? "", StripMarkup(r.TextOrNull("Description") ?? ""));
        var map = new Dictionary<int, (string, string, string)>();
        if (ClientTables.TableOrNull("MonsterPacks") is { } packs)
            foreach (var r in packs)
                if (r.IntOrNull("NecropolisPack") is int np && byRow.TryGetValue(np, out var info) && info.Item1.Length > 0)
                    map[r.Index] = info;
        return _necroPacks = map;
    }

    static string StripMarkup(string s)
    {
        // "<white>{Undead} monsters" -> "Undead monsters"
        var sb = new System.Text.StringBuilder(s.Length);
        int depth = 0;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '<') { depth++; continue; }
            if (c == '>' && depth > 0) { depth--; continue; }
            if (depth > 0 || c is '{' or '}') continue;
            sb.Append(c is '\r' or '\n' ? ' ' : c);
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    static List<LanternPack> AreaLanternPacks(string areaId, Random rng)
    {
        var known = NecroPacks();
        var result = new List<LanternPack>();
        var area = Game.Packs?.For(areaId);
        if (area is not null)
        {
            var candidates = area.Scattered.Concat(area.Pool).GroupBy(p => p.Pack.Id).Select(g => (Pack: g.First().Pack, Weight: g.Sum(x => x.Weight)))
                // weighted shuffle: heavier packs tend to come first
                .OrderBy(c => -Math.Log(1.0 - rng.NextDouble()) / Math.Max(1, c.Weight)).ToList();
            foreach (var (pack, weight) in candidates.Where(c => known.ContainsKey(c.Pack.Row)))
            {
                var k = known[pack.Row];
                if (result.Any(r => r.Name == k.Name)) continue;
                // Every pack of the area the retail Lantern shows under this name (its several MonsterPacks rows).
                var rows = candidates.Where(c => known.TryGetValue(c.Pack.Row, out var o) && o.Name == k.Name).Select(c => c.Pack.Row).ToHashSet();
                result.Add(new LanternPack(k.Name, k.Icon, k.Desc, weight, rows));
                if (result.Count == MaxLanternPacks) return result;
            }
            foreach (var (pack, weight) in candidates.Where(c => !known.ContainsKey(c.Pack.Row) && !c.Pack.Id.Contains("boss", StringComparison.OrdinalIgnoreCase)))
            {
                if (result.Count >= Math.Min(MaxLanternPacks, 4)) break;
                result.Add(new LanternPack(PrettyPackId(pack.Id), "", "", weight, [pack.Row]));
            }
        }
        // An area with no packs of its own (or unknown to the catalogue): the generic archetypes.
        for (int i = 0; result.Count < 3 && i < PackArchetypes.Length; i++)
            result.Add(new LanternPack(PackArchetypes[i].Split(" (")[0], "", "", PackWeights[i], []));
        return result;
    }

    static string PrettyPackId(string id)
    {
        string s = id.Contains('/') ? id[(id.LastIndexOf('/') + 1)..] : id;
        s = new string(s.Where(c => !char.IsDigit(c)).ToArray()).Replace('_', ' ');
        return System.Text.RegularExpressions.Regex.Replace(s, "(?<=[a-z])(?=[A-Z])", " ").Trim();
    }

    /// <summary>Swaps the Lantern modifiers (and any slotted Allflame) between two pack slots.</summary>
    async Task<bool> SwapLanternSlotsAsync(Player player, int a, int b)
    {
        if (ActiveLantern(player, out _) is not { } lantern)
        {
            await Tell(player, "Enter a combat area or map to rearrange the Lantern of Arimor.");
            return false;
        }
        lock (lantern)
        {
            if (a < 0 || b < 0 || a >= lantern.Slots.Count || b >= lantern.Slots.Count || a == b) return false;
            (lantern.Slots[a].Mod, lantern.Slots[b].Mod) = (lantern.Slots[b].Mod, lantern.Slots[a].Mod);
            (lantern.Slots[a].Allflame, lantern.Slots[b].Allflame) = (lantern.Slots[b].Allflame, lantern.Slots[a].Allflame);
            ForgetSlotMap(lantern);
        }
        await PushState(player);
        return true;
    }

    /// <summary>
    /// Slots an Allflame Ember onto a Lantern pack: the one of <paramref name="itemId"/> (a base type id) when given, else the
    /// first Ember found. Embers come from the main inventory, then the Necropolis Locker, as the retail Lantern's side
    /// cabinet shows them.
    /// </summary>
    async Task<bool> ApplyAllflameFromInventoryAsync(Player player, int slotIndex, string? itemId = null)
    {
        if (ActiveLantern(player, out bool preEntry) is not { } lantern)
        {
            await Tell(player, "Enter a combat area or map to slot an Allflame Ember.");
            return false;
        }
        var catalog = Game.ItemsFor(player);
        if (catalog is null) return false;

        var inv = Game.ItemsOf(player);
        byte row = 0;
        InventoryItem? found = null;
        NecropolisData.AllflamePack? allflame = null;
        foreach (byte r in (byte[])[PlayerInventories.MainInventory, LeagueLockers.NecropolisRow])
        {
            foreach (var entry in inv.Items(r))
            {
                var bt = catalog.ByHash(entry.Item.TypeHash);
                if (bt is null || !NecropolisData.AllflamesByItemId.TryGetValue(bt.Id, out var af)) continue;
                if (itemId is not null && !string.Equals(bt.Id, itemId, StringComparison.Ordinal)) continue;
                (found, allflame, row) = (entry, af, r);
                break;
            }
            if (found is not null) break;
        }

        if (found is null || allflame is null)
        {
            await Tell(player, "No Allflame Ember found in your inventory or Necropolis Locker.");
            return false;
        }

        LanternSlot slot;
        lock (lantern)
        {
            if (slotIndex < 0 || slotIndex >= lantern.Slots.Count) return false;
            slot = lantern.Slots[slotIndex];
            if (slot.Allflame is not null) return false;    // one Ember per pack, as retail; the held Ember is kept
            slot.Allflame = allflame;
            ForgetSlotMap(lantern);
        }

        // Consume 1 Allflame Ember. The slot is only reserved until then: an Ember already gone (another click, a move)
        // or a failed save releases it, so no Ember is slotted for free.
        (IReadOnlyList<uint> Removed, IReadOnlyList<InventoryItem> Added) removed;
        try
        {
            removed = Saves.Atomically(() =>
            {
                if (inv.Remove(row, found.Id) is null) throw new InvalidOperationException("the Ember is no longer there");
                if (found.Item.StackSize > 1)
                {
                    var updated = found.Item with { StackSize = (ushort)(found.Item.StackSize - 1) };
                    var readded = inv.AddStacked(row, updated, Game.ShapeOf);
                    return ((IReadOnlyList<uint>)[found.Id, .. readded.RemovedIds], readded.AddedItems);
                }
                return ((IReadOnlyList<uint>)[found.Id], (IReadOnlyList<InventoryItem>)[]);
            });
        }
        catch (Exception ex)
        {
            lock (lantern)
                if (ReferenceEquals(slot.Allflame, allflame)) { slot.Allflame = null; ForgetSlotMap(lantern); }
            _mod.Log($"necropolis: {allflame.ItemName} not slotted: {ex.Message}");
            await PushState(player);
            return false;
        }

        await Program.PlayerOf(player).Send(
            InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), removed.Removed, removed.Added),
            $"0x00bf consume Allflame Ember {allflame.ItemName}");
        await PushState(player);
        // Through a door's Lantern the Ember's packs are part of the area made behind it (HookAllflame). Inside the area
        // (a map opened from the device, whose portal shows no Lantern first) its monsters are already placed: the
        // Ember's pack comes in near the player instead.
        if (!preEntry)
            try { await SpawnEmberPackNearAsync(player, slot, allflame); }
            catch (Exception ex) { _mod.Log($"necropolis: {allflame.ItemName} pack failed to spawn: {ex}"); }
        return true;
    }

    /// <summary>
    /// An Allflame Ember below its base type's drop level makes the client's tooltip throw ("format specifier requires
    /// signed argument") and crash; earlier builds dropped such Embers. Each one held in the main inventory or the
    /// Necropolis Locker is replaced, in its cell, by the same Ember at its drop level.
    /// </summary>
    async Task RaiseUnderLevelEmbersAsync(Player player)
    {
        if (Game.ItemsFor(player) is not { } catalog) return;
        var inv = Game.ItemsOf(player);
        foreach (byte row in (byte[])[PlayerInventories.MainInventory, LeagueLockers.NecropolisRow])
        {
            var fixes = new List<(InventoryItem Old, Item New)>();
            foreach (var entry in inv.Items(row))
            {
                var bt = catalog.ByHash(entry.Item.TypeHash);
                if (bt is null || !NecropolisData.AllflamesByItemId.ContainsKey(bt.Id)) continue;
                if (entry.Item.ItemLevel >= bt.DropLevel) continue;
                fixes.Add((entry, entry.Item with { ItemLevel = (byte)Math.Clamp(bt.DropLevel, 1, 100) }));
            }
            if (fixes.Count == 0) continue;
            var (removed, added) = Saves.Atomically(() =>
            {
                var rem = new List<uint>();
                var add = new List<InventoryItem>();
                foreach (var (old, item) in fixes)
                {
                    if (inv.Remove(row, old.Id) is null) continue;
                    rem.Add(old.Id);
                    add.Add(inv.Add(row, old.X, old.Y, item));
                }
                return ((IReadOnlyList<uint>)rem, (IReadOnlyList<InventoryItem>)add);
            });
            if (removed.Count == 0) continue;
            await Program.PlayerOf(player).Send(
                InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), removed, added),
                $"0x00bf raise {removed.Count} under-level Allflame Ember(s) to their drop level");
            _mod.Log($"necropolis: raised {removed.Count} under-level Allflame Ember(s) of {player.Character.Name} in inventory row {row}");
        }
    }

    /// <summary>The Allflame Embers the player holds, for the Lantern's side cabinet: per base type, where they are, how many,
    /// the highest item level, and the item's art.</summary>
    IReadOnlyList<object> EmbersOf(Player player)
    {
        var list = new List<object>();
        if (Game.ItemsFor(player) is not { } catalog) return list;
        var inv = Game.ItemsOf(player);
        foreach (var (r, where) in new[] { (PlayerInventories.MainInventory, "inventory"), (LeagueLockers.NecropolisRow, "locker") })
        {
            var groups = new Dictionary<string, (NecropolisData.AllflamePack Af, int Count, int Level, string Art)>();
            foreach (var entry in inv.Items(r))
            {
                var bt = catalog.ByHash(entry.Item.TypeHash);
                if (bt is null || !NecropolisData.AllflamesByItemId.TryGetValue(bt.Id, out var af)) continue;
                int n = Math.Max(1, (int)entry.Item.StackSize);
                groups[bt.Id] = groups.TryGetValue(bt.Id, out var g)
                    ? (af, g.Count + n, Math.Max(g.Level, entry.Item.ItemLevel), g.Art)
                    : (af, n, entry.Item.ItemLevel, ArtOf(bt.VisualIdentity));
            }
            foreach (var (bid, g) in groups)
                list.Add(new { itemId = bid, name = g.Af.ItemName, desc = g.Af.Description, count = g.Count, level = g.Level, art = g.Art, where });
        }
        return list;
    }

    static readonly ConcurrentDictionary<ushort, string> ArtCache = new();

    static string ArtOf(ushort visualHash) => ArtCache.GetOrAdd(visualHash, h =>
    {
        if (ClientTables.TableOrNull("ItemVisualIdentity") is not { } visuals) return "";
        foreach (var v in visuals)
            if (v.IntOrNull("HASH16") == h) return v.TextOrNull("DDSFile") ?? "";
        return "";
    });
}
