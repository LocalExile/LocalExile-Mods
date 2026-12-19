using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Necropolis;

public sealed partial class NecropolisMod
{
    const string EmptyCoffinBaseId = "Metadata/Items/Currency/CurrencyItemiseNecropolisCorpse";
    const string FilledCoffinBaseId = "Metadata/Items/Currency/CurrencyItemisedNecropolisCorpse";

    void HookCorpses(string id)
    {
        // Haunted / combat kills can yield a Necropolis Corpse into the character's Morgue
        // A Filled Coffin used in the Necropolis goes back to the Morgue.
        GameEvents.ItemUse.Add(id, (player, row, item, type) =>
            type.Id == FilledCoffinBaseId ? UseFilledCoffinAsync(player, row, item) : Task.FromResult(false));

        GameEvents.AreaTick.Add(id, player => IsCombatArea(player) ? TickAnguish : null);

        GameEvents.MonsterKilled.Add(id, async kill =>
        {
            var player = kill.Player;
            if (!IsCombatArea(player)) return;
            var m = kill.Monster;

            var lantern = LanternFor(player) ?? GetOrCreateLantern(player);
            // Retail: only Haunted monsters can have Unresolved Anguish and leave a corpse for Arimor, more often the higher
            // their modifier's tier (monster_necropolis_mod_value_+%). Their kills also feed the Devoted chance.
            if (MappedSlot(lantern, m.VarietyId) is not { } hit || hit.Slot.Mod.Devoted) return;
            var (activePack, emberMonster) = hit;
            int tierValue = Math.Max(0, activePack.Mod.ModValuePct);
            var anguish = StateOf(player);
            lock (anguish) anguish.AnguishScore = (int)Math.Min(int.MaxValue, (long)anguish.AnguishScore + 10 + tierValue);

            // Only a monster marked with Unresolved Anguish at spawn leaves a corpse; one spawned before the Lantern knew
            // its pack (or already gone from the area) rolls the same odds now.
            var rng = Random.Shared;
            bool anguished = player.Area.Monsters.TryGetValue(m.ObjectId, out var spawned)
                ? spawned.Mods.Effects.Stats.GetValueOrDefault(AnguishStat) > 0
                : rng.NextDouble() < AnguishChance(hit, m.Rarity);
            if (!anguished) return;

            var corpse = RollCorpse(m, Math.Max(1, m.Level > 0 ? m.Level : player.Pools.Level), activePack, rng, Program.LeagueFor(player).HardMode);
            // Retail (3.24.0b): the corpse stays where the monster fell, to be collected by Arimor or itemised there.
            await DropGroundCorpseAsync(player, corpse, m.X, m.Y);
        });
    }

    /// <summary>The stat of retail's Unresolved Anguish monster modifier (MonsterNecropolisCollectable).</summary>
    static readonly uint AnguishStat = Stat.Of("monster_collectable_for_necropolis");

    /// <summary>BuffDefinitions necropolis_collectable_corpse (2421; BuffVisuals 2133, possessed_Entity.epk): the grey
    /// particles around a monster with Unresolved Anguish. Retail gives it through the modifier's BuffTemplate 632.</summary>
    const ushort AnguishBuffRow = 2421;

    /// <summary>The chance a Haunted pack monster carries Unresolved Anguish: the corpse chance, more for the modifier's
    /// tier (monster_necropolis_mod_value_+%), rarer monsters and corpse-themed Embers.</summary>
    double AnguishChance((LanternSlot Slot, bool Ember) hit, MonsterRarity rarity)
    {
        var slot = hit.Slot;
        double chance = _settings.CorpseDropChance * (1 + Math.Max(0, slot.Mod.ModValuePct) / 100.0);
        chance *= rarity switch { MonsterRarity.Magic => 1.35, MonsterRarity.Rare => 2.5, MonsterRarity.Unique => 4.0, _ => 1.0 };
        if (slot.Mod.BonusDropKind == "corpse_guaranteed") chance *= 2.0;
        if (hit.Ember && slot.Allflame is { Description: var d } && d.Contains("Special Craft", StringComparison.OrdinalIgnoreCase))
            chance *= 1.75;
        return Math.Min(0.95, chance);
    }

    readonly ConditionalWeakTable<SpawnedMonster, object> _anguishShown = new();
    readonly ConditionalWeakTable<SpawnedMonster, object> _lanternBuffShown = new();

    /// <summary>Each frame in a combat area: the living Anguish monsters that do not show it yet get its buff (once).</summary>
    Task TickAnguish(Player player, double seconds)
    {
        if (player.Closed || player.LeavingArea) return Task.CompletedTask;
        var lantern = LanternFor(player);
        foreach (var (id, monster) in player.Area.Monsters)
        {
            if (monster.Dead || monster.Life <= 0) continue;
            // A buff Lantern modifier's visual (Adrenaline, Acceleration Shrine) on its pack's monsters, once each.
            if (lantern is not null && monster.Variety is { } variety && MappedSlot(lantern, variety.Id) is { Slot.Mod.BuffRow: ushort buffRow }
                && !_lanternBuffShown.TryGetValue(monster, out _))
            {
                _lanternBuffShown.AddOrUpdate(monster, new object());
                player.Minions.OutputQueue.Add(new(InstanceEntities.AddBuff(id, player.NextBuff++, buffRow), "Necropolis Lantern buff", WorldId: id));
            }
            if (monster.Mods.Effects.Stats.GetValueOrDefault(AnguishStat) <= 0) continue;
            if (_anguishShown.TryGetValue(monster, out _)) continue;
            _anguishShown.AddOrUpdate(monster, new object());
            player.Minions.OutputQueue.Add(new(InstanceEntities.AddBuff(id, player.NextBuff++, AnguishBuffRow), "Necropolis Unresolved Anguish", WorldId: id));
        }
        return Task.CompletedTask;
    }

    static CorpseEntry RollCorpse(MonsterInfo? monster, int areaLevel, LanternSlot? pack, Random rng, bool hardMode = false, double rareChance = 0.14)
    {
        string family = InferFamily(monster?.VarietyId ?? "");
        string name = monster?.Name is { Length: > 0 } n ? n : $"Haunted {family}";
        int level = Math.Clamp(areaLevel, 1, 86);

        // Never rolled: a corpse whose effect this server cannot give, and the Ruthless-only bases outside Ruthless.
        var pool = NecropolisData.CraftMods.Where(c => c.EffectKind is not ("unsupported" or "misc") && (hardMode || c.EffectKind != "base_class")
            && (rareChance <= 0.14 || c.EffectKind is not ("random_when_buried" or "random_aoe_when_buried"))).ToList();
        NecropolisData.CraftMod? chosen = null;

        // Bias toward the Lantern slot's thematic corpse tag if applicable
        if (pack?.Mod.BonusDropKind is { } kind && kind.StartsWith("corpse_", StringComparison.Ordinal))
        {
            string tag = kind["corpse_".Length..];
            var themed = pool.Where(c =>
                (tag == "rare" && c.EffectKind is "fracture" or "mirror" or "split" or "extra_item" or "tier_all" or "row_effect" or "col_effect" or "adj_family_effect" or "not_consumed")
                || (!string.IsNullOrEmpty(c.ModTag) && c.ModTag.Equals(tag, StringComparison.OrdinalIgnoreCase))).ToList();
            if (themed.Count > 0 && rng.NextDouble() < 0.65)
                chosen = themed[rng.Next(themed.Count)];
        }

        // Special craft bias from Allflames
        if (chosen is null && pack?.Allflame is { Description: var d } && d.Contains("Special Craft", StringComparison.OrdinalIgnoreCase) && rng.NextDouble() < 0.45)
        {
            var specials = pool.Where(c => c.EffectKind is "fracture" or "mirror" or "split" or "extra_item" or "influence_se" or "influence_conq" or "base_special" or "unique_lineage").ToList();
            if (specials.Count > 0) chosen = specials[rng.Next(specials.Count)];
        }

        if (chosen is null && pool.Count > 0)
        {
            // Weighted pick: common weighting/condensing mods more frequent than mirror/fracture/unique
            var common = pool.Where(c => c.EffectKind is "more_tag" or "rarer_tag" or "tier_tag" or "tier_all" or "quality" or "ilvl" or "more_prefix" or "more_suffix" or "reroll_values" or "reroll_sockets" or "reroll_links"
                or "reroll_defences" or "reroll_implicits" or "attr_req" or "base_higher").ToList();
            var meta = pool.Where(c => c.EffectKind is "row_effect" or "col_effect" or "adj_family_effect" or "not_consumed" or "explicit_add" or "min_links"
                or "random_when_buried" or "random_aoe_when_buried" or "exclusive_mods").ToList();
            var rare = pool.Where(c => c.EffectKind is "fracture" or "split" or "mirror" or "extra_item" or "corrupt" or "influence_se" or "influence_conq" or "base_special" or "unique_lineage"
                or "base_group" or "base_class").ToList();

            double roll = rng.NextDouble();
            if (roll < rareChance && rare.Count > 0) chosen = rare[rng.Next(rare.Count)];
            else if (roll < rareChance + 0.22 && meta.Count > 0) chosen = meta[rng.Next(meta.Count)];
            else if (common.Count > 0) chosen = common[rng.Next(common.Count)];
            else chosen = pool[rng.Next(pool.Count)];
        }

        return new CorpseEntry
        {
            MonsterName = name,
            VarietyId = monster?.VarietyId,
            Family = family,
            Level = level,
            ModId = chosen?.Id ?? "ModCondensing",
            ModDisplay = chosen?.DisplayText ?? "+50 to Modifier Tier Rating",
        };
    }

    static string InferFamily(string varietyId)
    {
        if (string.IsNullOrEmpty(varietyId)) return NecropolisData.CorpseFamilies[Random.Shared.Next(NecropolisData.CorpseFamilies.Length)];
        string v = varietyId.ToLowerInvariant();
        if (v.Contains("skeleton") || v.Contains("zombie") || v.Contains("undead") || v.Contains("ghost") || v.Contains("necromancer") || v.Contains("wraith"))
            return "Undead";
        if (v.Contains("beast") || v.Contains("spider") || v.Contains("rhoa") || v.Contains("crab") || v.Contains("ape") || v.Contains("bear") || v.Contains("wolf") || v.Contains("frog") || v.Contains("rat"))
            return "Beast";
        if (v.Contains("demon") || v.Contains("hell") || v.Contains("abyss") || v.Contains("breach") || v.Contains("miscreation") || v.Contains("void"))
            return "Demon";
        if (v.Contains("golem") || v.Contains("construct") || v.Contains("statue") || v.Contains("automaton") || v.Contains("totem") || v.Contains("animated"))
            return "Construct";
        if (v.Contains("bandit") || v.Contains("guard") || v.Contains("templar") || v.Contains("karui") || v.Contains("exile") || v.Contains("cultist") || v.Contains("cannibal") || v.Contains("gemling"))
            return "Humanoid";
        return NecropolisData.CorpseFamilies[Math.Abs(varietyId.GetHashCode()) % NecropolisData.CorpseFamilies.Length];
    }

    /// <summary>Cremates (permanently destroys) a Morgue corpse: the Morgue's flame button.</summary>
    async Task<bool> CremateCorpseAsync(Player player, int corpseId)
    {
        var st = StateOf(player);
        CorpseEntry? corpse;
        lock (st)
        {
            corpse = st.Morgue.FirstOrDefault(c => c.Id == corpseId);
            if (corpse is null) return false;
            st.Morgue.Remove(corpse);
        }
        SaveState(player);
        await Tell(player, $"Cremated Corpse #{corpse.Id} ({corpse.ModDisplay}).");
        await PushState(player);
        return true;
    }

    const string CoffinCorpseKey = "NecropolisCorpse";

    /// <summary>
    /// A Filled Coffin used (right click) in the Necropolis: its corpse goes back to the Morgue and the coffin is used up, as
    /// retail ("Right click on this item to use it while in the Necropolis to add it to the Necropolis Morgue"). A coffin
    /// without a stored corpse (from a drop) holds a new corpse of its item level.
    /// </summary>
    async Task<bool> UseFilledCoffinAsync(Player player, byte row, InventoryItem coffin)
    {
        if (!IsHub(player))
        {
            await Tell(player, "Use a Filled Coffin in the Necropolis to add its corpse to the Morgue.");
            return true;
        }
        var st = StateOf(player);
        lock (st)
            if (st.Morgue.Count >= _settings.MaxMorgueCorpses)
            {
                _ = Tell(player, $"Your Morgue is full ({st.Morgue.Count}/{_settings.MaxMorgueCorpses}).");
                return true;
            }
        CorpseEntry? corpse = null;
        if (coffin.Item.ContentData?.GetValueOrDefault(CoffinCorpseKey) is { } json)
            try { corpse = JsonSerializer.Deserialize<CorpseEntry>(json); } catch { }
        corpse ??= RollCorpse(null, Math.Max(1, (int)coffin.Item.ItemLevel), null, Random.Shared);

        var inv = Game.ItemsOf(player);
        var taken = Saves.Atomically(() => inv.ConsumeOne(row, coffin.Id));
        if (taken is null) return true;
        lock (st)
        {
            corpse.Id = st.NextCorpseId++;
            st.Morgue.Add(corpse);
        }
        SaveState(player);
        await Program.PlayerOf(player).Send(
            InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), [coffin.Id], taken.Left is { } left ? [left] : []),
            "0x00bf Necropolis Filled Coffin used");
        await Tell(player, $"Added Corpse #{corpse.Id} ({corpse.ModDisplay}) to the Morgue.");
        await PushState(player);
        return true;
    }

    /// <summary>Converts a Morgue corpse into a real Filled Coffin item in the player's inventory (or Necropolis Locker).</summary>
    async Task<bool> ItemiseCorpseAsync(Player player, int corpseId)
    {
        var st = StateOf(player);
        CorpseEntry? corpse;
        int at;
        // Taken out of the Morgue first, so a second click finds it gone; put back if no coffin could be given.
        lock (st)
        {
            at = st.Morgue.FindIndex(c => c.Id == corpseId);
            if (at < 0) return false;
            corpse = st.Morgue[at];
            st.Morgue.RemoveAt(at);
        }
        bool given = false;
        try { given = await GiveCoffinAsync(player, corpse); }
        finally
        {
            // Put back unless the coffin was given (also when giving it threw).
            if (!given) lock (st) st.Morgue.Insert(Math.Min(at, st.Morgue.Count), corpse);
        }
        if (!given) return false;
        SaveState(player);
        await Tell(player, $"Itemised Corpse #{corpse.Id} ({corpse.ModDisplay}) into a Filled Coffin.");
        await PushState(player);
        return true;
    }

    /// <summary>A Filled Coffin holding this corpse (ContentData, so using it in the Necropolis puts the same corpse back in
    /// the Morgue), into the main inventory. False, with a notice, when it does not fit.</summary>
    async Task<bool> GiveCoffinAsync(Player player, CorpseEntry corpse)
    {
        if (Game.ItemsFor(player) is not ItemCatalog catalog || catalog.Find(FilledCoffinBaseId) is not { Supported: true } coffinType)
        {
            await Tell(player, "Filled Coffin item base is not available.");
            return false;
        }
        var item = ItemCatalog.Create(coffinType) with
        {
            ItemLevel = (byte)Math.Clamp(corpse.Level, 1, 100),
            StackSize = 1,
            ContentData = CoffinData(corpse),
        };
        var inv = Game.ItemsOf(player);
        const byte row = PlayerInventories.MainInventory;
        if (!inv.Fits(row, item, Game.ShapeOf))
        {
            await Tell(player, "Your inventory is full; make space to itemise this corpse into a Filled Coffin.");
            return false;
        }
        var added = Saves.Atomically(() =>
        {
            var res = inv.AddStacked(row, item, Game.ShapeOf);
            if (res.Left != 0) throw new InvalidOperationException("Inventory changed while itemising corpse");
            return res;
        });
        await Program.PlayerOf(player).Send(
            InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), added.RemovedIds, added.AddedItems),
            "0x00bf Necropolis Filled Coffin");
        return true;
    }

    /// <summary>A Filled Coffin's ContentData: the corpse itself (to put it back in the Morgue) and the NecropolisCorpse
    /// component's fields the client shows (Monster, Corpse Level, the corpse's craft): the monster's MonsterVarieties
    /// HASH16, the level and the NecropolisCraftingMods row.</summary>
    static Dictionary<string, string> CoffinData(CorpseEntry corpse)
    {
        var data = new Dictionary<string, string>
        {
            [CoffinCorpseKey] = JsonSerializer.Serialize(corpse),
            [GameServer.Core.Protocol.Instance.Item.NecropolisCorpseLevelKey] = Math.Clamp(corpse.Level, 1, 100).ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        if (VarietyHashOf(corpse) is ushort hash)
            data[GameServer.Core.Protocol.Instance.Item.NecropolisMonsterVarietyHash16Key] = hash.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (NecropolisData.CraftModsById.TryGetValue(corpse.ModId, out var mod))
            data[GameServer.Core.Protocol.Instance.Item.NecropolisCraftingModRowKey] = mod.Row.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return data;
    }

    static Dictionary<string, ushort>? _varietyHashById, _varietyHashByName;

    /// <summary>The corpse's monster as MonsterVarieties HASH16: by its variety id, else (older corpses) by its name.</summary>
    static ushort? VarietyHashOf(CorpseEntry corpse)
    {
        if (_varietyHashById is null)
        {
            var byId = new Dictionary<string, ushort>(StringComparer.Ordinal);
            var byName = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in ClientTables.TableOrEmpty("MonsterVarieties"))
                if (r.IntOrNull("HASH16") is int h && h > 0)
                {
                    if (r.TextOrNull("Id") is { Length: > 0 } vid) byId.TryAdd(vid, (ushort)h);
                    if (r.TextOrNull("Name") is { Length: > 0 } vname) byName.TryAdd(vname, (ushort)h);
                }
            (_varietyHashById, _varietyHashByName) = (byId, byName);
        }
        if (corpse.VarietyId is { } id && _varietyHashById.TryGetValue(id, out ushort hash)) return hash;
        return _varietyHashByName!.TryGetValue(corpse.MonsterName, out hash) ? hash : null;
    }

    // ---- corpses on the ground ---------------------------------------------------------------------------------------

    const string CorpseMarkerType = "Metadata/Terrain/Leagues/Necropolis/Objects/NecropolisCorpseMarker";

    /// <summary>A collectable corpse lying where its monster fell: its own id in the instance, the marker object
    /// (NecropolisCorpseMarker, which the client mod labels with Collect / Itemise) and the corpse it holds.</summary>
    sealed class GroundCorpse
    {
        public int Id;
        public uint Marker;
        public int X, Y;
        public required CorpseEntry Corpse;
    }

    sealed class InstanceCorpses
    {
        public int NextId = 1;
        public readonly List<GroundCorpse> List = [];
    }

    readonly ConditionalWeakTable<InstanceState, InstanceCorpses> _groundCorpses = new();

    List<GroundCorpse> GroundCorpsesOf(Player player)
    {
        if (!_groundCorpses.TryGetValue(player.Instance, out var corpses)) return [];
        lock (corpses) return [.. corpses.List];
    }

    async Task DropGroundCorpseAsync(Player player, CorpseEntry corpse, int x, int y)
    {
        var corpses = _groundCorpses.GetOrCreateValue(player.Instance);
        var ground = new GroundCorpse { Corpse = corpse, X = x, Y = y };
        lock (corpses)
        {
            ground.Id = corpses.NextId++;
            corpses.List.Add(ground);
        }
        if (QuestObjectTypes.Find(CorpseMarkerType) is { } info && QuestObject.CanSerialize(info.Components))
        {
            uint id = player.TakeObjectId();
            var obj = new QuestObject(x, y, info.Components, Height: player.Layout.GroundHeight(x, y));
            byte[] blob = InstanceEntities.CreateObject(id, InstanceEntities.ObjectTypeHash(CorpseMarkerType), obj.Blob());
            if (await Game.SendWorldCreate(player, id, () => blob, $"0x02bb Necropolis corpse marker at ({x}, {y})", wake: true, awaitBirth: false))
                ground.Marker = id;
        }
        await Tell(player, $"A corpse with Unresolved Anguish fell: {corpse.ModDisplay}. Collect it or itemise it.");
        await PushState(player);
    }

    GroundCorpse? TakeGroundCorpse(Player player, int id, bool remove)
    {
        if (!_groundCorpses.TryGetValue(player.Instance, out var corpses)) return null;
        lock (corpses)
        {
            var ground = corpses.List.FirstOrDefault(c => c.Id == id);
            if (ground is not null && remove) corpses.List.Remove(ground);
            return ground;
        }
    }

    async Task ClearGroundCorpseAsync(Player player, GroundCorpse ground)
    {
        if (ground.Marker != 0) await Game.SendWorldDestroy(player, ground.Marker, "0x01a8 Necropolis corpse marker taken");
        await PushState(player);
    }

    /// <summary>Collect: Undertaker Arimor takes the corpse to the Morgue. A full Morgue leaves it on the ground.</summary>
    async Task CollectGroundCorpseAsync(Player player, int id)
    {
        if (TakeGroundCorpse(player, id, remove: false) is not { } ground) return;
        var st = StateOf(player);
        int count;
        lock (st)
        {
            if (st.Morgue.Count >= _settings.MaxMorgueCorpses)
            {
                _ = Tell(player, $"Your Morgue is full ({st.Morgue.Count}/{_settings.MaxMorgueCorpses}): itemise this corpse instead, or make room in the Morgue.");
                return;
            }
            if (TakeGroundCorpse(player, id, remove: true) is null) return;
            ground.Corpse.Id = st.NextCorpseId++;
            st.Morgue.Add(ground.Corpse);
            st.TotalCorpsesCollected++;
            count = st.Morgue.Count;
        }
        SaveState(player);
        await Tell(player, $"Undertaker Arimor collected Corpse #{ground.Corpse.Id}: {ground.Corpse.ModDisplay} ({count}/{_settings.MaxMorgueCorpses}).");
        await ClearGroundCorpseAsync(player, ground);
    }

    /// <summary>Itemise: the corpse goes into a Filled Coffin in the inventory. It is claimed from the ground first (so a
    /// second click or a party member finds it gone) and laid back if no coffin could be given.</summary>
    async Task ItemiseGroundCorpseAsync(Player player, int id)
    {
        if (TakeGroundCorpse(player, id, remove: true) is not { } ground) return;
        bool given = false;
        try { given = await GiveCoffinAsync(player, ground.Corpse); }
        finally
        {
            // Laid back unless the coffin was given (also when giving it threw).
            if (!given && _groundCorpses.TryGetValue(player.Instance, out var corpses)) lock (corpses) corpses.List.Add(ground);
        }
        if (!given) return;
        lock (StateOf(player)) StateOf(player).TotalCorpsesCollected++;
        SaveState(player);
        await Tell(player, $"Itemised the corpse ({ground.Corpse.ModDisplay}) into a Filled Coffin.");
        await ClearGroundCorpseAsync(player, ground);
    }
}
