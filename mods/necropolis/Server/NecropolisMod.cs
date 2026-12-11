using System.Globalization;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace Necropolis;

/// <summary>
/// Necropolis league mod entry point (Stage 1: catalog loading, <c>Filled Coffin</c> serialization,
/// monster coffin drops, and <c>/necro_coffin</c> command).
/// </summary>
public sealed class NecropolisMod : IMod, IDisposable
{
    volatile NecropolisSettings _settings = new();
    IModContext? _context;
    NecropolisMorgueService? _morgueService;
    NecropolisMorgueUI? _morgueUi;

    public void Load(IModContext mod)
    {
        _context = mod;
        string id = mod.Manifest.Id;
        _settings = NecropolisSettings.Clamp(mod.Settings<NecropolisSettings>());

        NecropolisCoffin.RegisterItemSupport();
        var catalog = NecropolisCatalog.Load(msg => mod.Log(msg));

        if (_settings.debugLogging)
        {
            mod.Log($"Loaded {catalog.CraftingMods.Count} crafting mods, {catalog.CorpseTypes.Count} corpse types, " +
                    $"{catalog.CraftBases.Count} craft bases, {catalog.CraftItemTypes.Count} craft item types, " +
                    $"{catalog.UniqueCrafts.Count} unique crafts.");
        }

        _morgueService = new NecropolisMorgueService(_settings, next =>
        {
            _settings = next;
            try
            {
                mod.SaveSettings(next);
            }
            catch (Exception ex)
            {
                mod.Log($"Failed saving Waypoint settings: {ex.Message}");
            }
        });
        _morgueUi = new NecropolisMorgueUI(_morgueService);
        _morgueUi.Register(mod);

        mod.Lifetime.Own(GameEvents.HideoutReady.Add(id, async player =>
        {
            if (_settings.auto_collect_coffins && _morgueService is not null)
            {
                int moved = await _morgueService.CollectCoffinsFromInventoryAsync(player);
                if (moved > 0)
                    await Program.PlayerOf(player).Tell($"Auto-collected {moved} Filled Coffin(s) into Necropolis Locker.");
            }
        }));

        mod.Lifetime.Own(GameEvents.Drops.Add(id, OnDrops));
        mod.Lifetime.Own(GameEvents.ItemModsWire.Add(id, OnItemModsWire));
        mod.Lifetime.Own(GameEvents.ItemExtraMods.Add(id, OnItemExtraMods));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_coffin",
            "/necro_coffin [iLVL] [Category] [Tag|Special] [TagMod] [Amount] | help — smart coffin constructor",
            OnCoffinCommand));
        mod.Lifetime.Own(GameEvents.Command(id, "necro_craft_test",
            "/necro_craft_test [archetype] — craft an item using inventory coffins or a 12-coffin test set",
            (p, a) => OnCraftTestCommand(p, a, _settings.adjacency_effect_multiplier)));
    }

    public void Dispose() => _context = null;

    void OnDrops(DropRoll roll)
    {
        var s = _settings;
        if (!s.enableMonsterDrops || roll.Cancel)
            return;

        var catalog = NecropolisCatalog.Current;
        var ws = catalog.WorldSettings;
        var rng = Random.Shared;

        bool isBoss = roll.Monster.Rarity == MonsterRarity.Unique;
        if (!(isBoss && s.boss_guaranteed_coffin))
        {
            double baseChance = s.coffinDropChancePct > 0
                ? s.coffinDropChancePct / 100.0
                : ws.CoffinBaseDropChance;

            if (baseChance <= 0)
                return;

            double rarityMult = roll.Monster.Rarity switch
            {
                MonsterRarity.Magic => ws.MagicMultiplier,
                MonsterRarity.Rare => ws.RareMultiplier,
                MonsterRarity.Unique => ws.UniqueMultiplier,
                _ => 1.0,
            };

            double chance = Math.Clamp(baseChance * rarityMult * s.coffin_drop_rate_multiplier, 0.0, 1.0);
            if (rng.NextDouble() >= chance)
                return;
        }

        int levelBonus = roll.Monster.Rarity switch
        {
            MonsterRarity.Magic => ws.MagicLevelBonus,
            MonsterRarity.Rare => ws.RareLevelBonus,
            MonsterRarity.Unique => ws.UniqueLevelBonus,
            _ => 0,
        };

        int corpseLevel = Math.Clamp(roll.Monster.Level + levelBonus, 1, 100);
        var corpseType = catalog.ResolveCorpseType(roll.Monster.VarietyId);
        var mod = catalog.RollCraftingMod(corpseLevel, rng);
        if (mod is null)
            return;

        var itemsCatalog = global::Game.ItemsFor(roll.Player);
        if (NecropolisCoffin.ResolveBaseType(itemsCatalog) is null)
            return;

        ushort varietyHash16 = catalog.ResolveMonsterHash16(roll.Monster.VarietyId);
        if (varietyHash16 == 0)
            varietyHash16 = catalog.SampleVarietyForCorpseType(corpseType).Hash16;
        var coffin = NecropolisCoffin.Create(itemsCatalog, corpseLevel, corpseType, roll.Monster.VarietyId, varietyHash16, mod);
        roll.Made.Add(coffin);

        if (s.debugLogging)
        {
            _context?.Log($"Dropped Filled Coffin: Lv.{corpseLevel} {corpseType.Name} ({roll.Monster.VarietyId}) -> {mod.Id}");
        }
    }

    static ItemModsWireExtension OnItemModsWire(Item item)
    {
        if (item.TypeHash != NecropolisCoffin.FilledCoffinTypeHash)
            return default;
        return default;
    }

    static IReadOnlyList<ItemMod>? OnItemExtraMods(Item item)
    {
        if (item.TypeHash != NecropolisCoffin.FilledCoffinTypeHash)
            return null;
        return null;
    }

    Task OnCoffinCommand(Player player, string[] args) =>
        NecropolisCoffinCommand.ExecuteAsync(player, args, _morgueUi);

    static async Task OnCraftTestCommand(Player player, string[] args, double adjacencyEffectMultiplier)
    {
        if (player.Commands is null)
            return;

        var catalog = NecropolisCatalog.Current;
        string? archetype = args.Length >= 1 && !string.IsNullOrWhiteSpace(args[0]) ? args[0] : null;

        var inv = global::Game.ItemsOf(player);
        var coffins = new List<NecropolisCoffinData>();
        foreach (var entry in inv.Items(PlayerInventories.MainInventory))
        {
            if (NecropolisCoffin.TryRead(entry.Item, out var data) && data is not null)
                coffins.Add(data);
        }

        bool usedInventory = coffins.Count > 0;
        if (!usedInventory)
        {
            int areaLevel = ServerLevels.AreaLevel(player.Layout.Id);
            int level = Math.Clamp(Math.Max(areaLevel, player.Pools.Level), 68, 86);
            string[] sampleMods =
            [
                "MoreLifeModWeighting2",
                "RarerLifeModWeighting1",
                "MoreDefencesModWeighting2",
                "MoreSpeedModWeighting1",
                "MoreResistanceModWeighting1",
                "AdditionalExplicitMod",
                "Fracture",
                "Fracture",
                "Quality",
                "Quality",
                "RowEffect",
                "UndeadCorpseEffect",
            ];
            var rng = Random.Shared;
            foreach (string modId in sampleMods)
            {
                if (!catalog.CraftingModById.TryGetValue(modId, out var mod))
                    mod = catalog.RollCraftingMod(level, rng);
                if (mod is null) continue;
                var ct = modId == "UndeadCorpseEffect" || modId == "MoreLifeModWeighting2"
                    ? (catalog.CorpseTypeByName.GetValueOrDefault("Undead") ?? catalog.ResolveCorpseType(null))
                    : catalog.CorpseTypes[rng.Next(catalog.CorpseTypes.Count)];
                var (varId, _) = catalog.SampleVarietyForCorpseType(ct);
                coffins.Add(new NecropolisCoffinData(level, ct.Name, ct.Row, varId, mod.Row, mod.Id, NecropolisCoffin.BuildStats(mod)));
            }
        }

        if (coffins.Count == 0)
        {
            await player.Commands.Reply("No coffins available for crafting test.");
            return;
        }

        // Place coffins into central graveyard slots (cluster with rich adjacency/row overlap).
        var graves = new Dictionary<int, NecropolisCoffinData>();
        int startSlot = 10;
        for (int i = 0; i < coffins.Count && i < NecropolisGraveyardGraph.GraveCount; i++)
        {
            int slotId = (startSlot + i) % NecropolisGraveyardGraph.GraveCount;
            graves[slotId] = coffins[i];
        }

        var itemsCatalog = global::Game.ItemsFor(player);
        var itemRolls = global::Game.RollsFor(player);
        var uniqueCatalog = global::Game.UniquesFor(player);

        var result = NecropolisCraftingEngine.ExecuteCraft(
            graves, catalog, itemsCatalog, itemRolls, uniqueCatalog, Random.Shared, archetype, adjacencyEffectMultiplier);
        var topBases = NecropolisCraftingEngine.PreviewTopBases(result.Summary, catalog, itemsCatalog, 3);

        var modPlayer = Program.PlayerOf(player);
        byte targetRow = PlayerInventories.MainInventory;
        foreach (var crafted in result.Items)
        {
            if (inv.Fits(targetRow, crafted, global::Game.ShapeOf))
            {
                var placed = inv.AddStacked(targetRow, crafted, global::Game.ShapeOf);
                List<uint> removed = [.. placed.Changed.Select(i => i.Id)];
                List<InventoryItem> added = [.. placed.Changed, .. placed.Added];
                await modPlayer.Send(
                    InstanceItems.InventoryChange(PlayerInventories.InventoryId(targetRow), inv.NextRevision(targetRow), removed, added),
                    "0x00bf /necro_craft_test");
            }
            else if (player.Instance is { } instance)
            {
                var at = modPlayer.Position;
                var (x, y) = player.Layout.Walkable is { } walks && !walks(at.X, at.Y) ? player.Layout.Near(at) : at;
                var ground = new WorldItemObject(x, y, crafted);
                uint groundId = instance.Ground.Add(ground, player, shared: false);
                await global::Game.SendWorldCreate(player, groundId,
                    () => InstanceEntities.CreateObject(groundId, InstanceEntities.ObjectTypeHash(WorldItemObject.MetadataPath), ground.Blob(justDropped: true)),
                    $"0x02bb /necro_craft_test 0x{groundId:x}", wake: true, awaitBirth: false);
            }
        }

        string sourceLabel = usedInventory ? "inventory" : "test-set";
        string topText = topBases.Count > 0
            ? string.Join(", ", topBases.Select(b => $"{b.BaseType.Name} ({b.ProbabilityPct:0.#}%)"))
            : "none";
        string itemsText = string.Join(", ", result.Items.Select(it =>
        {
            string baseName = itemsCatalog.ByHash(it.TypeHash)?.Name ?? "Item";
            int expCount = it.Mods.Count(m => m.Section == ModSection.Explicit);
            return $"{it.Rarity} {baseName} ({expCount} mods, Q{it.Quality}%, Frac={it.FracturedCount}{(it.Split ? ", Split" : "")}{(it.Mirrored ? ", Mirrored" : "")})";
        }));

        await player.Commands.Reply(
            $"Necro Craft ({sourceLabel}, {result.Summary.CorpseCount} coffins, iLvl {result.Summary.FinalItemLevel}, {result.Summary.TargetCraftItemTypeName}): " +
            $"Top bases [{topText}] -> Crafted {result.Items.Count}: {itemsText}");
    }
}
