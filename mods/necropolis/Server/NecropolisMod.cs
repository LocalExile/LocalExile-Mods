using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace Necropolis;

/// <summary>
/// Necropolis league mod entry point: catalog loading, <c>Filled Coffin</c> serialization,
/// monster coffin drops, and 2D Morgue &amp; Coffin Locker UI.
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
        NecropolisLang.Zh = (string.Equals(_settings.language, "zh-Hans", StringComparison.OrdinalIgnoreCase) || string.Equals(_settings.language, "zh-CN", StringComparison.OrdinalIgnoreCase));

        if (!Item.CanSerialize([Item.NecropolisCorpseContentKey]))
            mod.Log(NecropolisLang.T("Native NecropolisCorpse support unavailable. Filled Coffin drops will be skipped.", "原生 NecropolisCorpse 支持不可用，将跳过满灵柩掉落。"));

        var catalog = NecropolisCatalog.Load(msg => mod.Log(msg));

        if (_settings.debugLogging)
        {
            mod.Log(NecropolisLang.T($"Loaded {catalog.CraftingMods.Count} crafting mods, {catalog.CorpseTypes.Count} corpse types, ", $"已载入 {catalog.CraftingMods.Count} 条制作词缀、{catalog.CorpseTypes.Count} 种尸体类型、") +
                    NecropolisLang.T($"{catalog.CraftBases.Count} craft bases, {catalog.CraftItemTypes.Count} craft item types, ", $"{catalog.CraftBases.Count} 个制作基底、{catalog.CraftItemTypes.Count} 种制作物品类型、") +
                    NecropolisLang.T($"{catalog.UniqueCrafts.Count} unique crafts.", $"{catalog.UniqueCrafts.Count} 条传奇制作。"));
        }

        _morgueService = new NecropolisMorgueService(_settings);
        _morgueUi = new NecropolisMorgueUI(_morgueService);
        _morgueUi.Register(mod);

        mod.Lifetime.Own(GameEvents.HideoutReady.Add(id, async player =>
        {
            if (_morgueService.TryResolveOwner(player, out var owner) && _morgueService.GetPreferences(owner).AutoCollect)
            {
                int moved = await _morgueService.CollectCoffinsFromInventoryAsync(player);
                if (moved > 0)
                    await Program.PlayerOf(player).Tell(NecropolisLang.T($"Auto-collected {moved} Filled Coffin(s) into Necropolis Locker.", $"已自动收集 {moved} 个满灵柩到魔影墓场灵柩柜。"));
            }
        }));

        mod.Lifetime.Own(GameEvents.Drops.Add(id, OnDrops));
    }

    public void Dispose()
    {
        _morgueUi?.Dispose();
        _context = null;
    }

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
            double baseChance = s.coffinDropChancePct / 100.0;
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
        double highTierMult = roll.Monster.Rarity switch
        {
            MonsterRarity.Rare => 1.5,
            MonsterRarity.Unique => 3.0,
            _ => 1.0,
        };
        var mod = catalog.RollCraftingMod(corpseLevel, rng, highTierMult);
        if (mod is null)
            return;

        var itemsCatalog = global::Game.ItemsFor(roll.Player);
        if (NecropolisCoffin.ResolveBaseType(itemsCatalog) is not { Supported: true } coffinBase ||
            !coffinBase.Components.Contains(Item.NecropolisCorpseContentKey))
            return;

        string varietyId = roll.Monster.VarietyId;
        ushort varietyHash16 = catalog.ResolveMonsterHash16(varietyId);
        if (varietyHash16 == 0)
            (varietyId, varietyHash16) = catalog.SampleVarietyForCorpseType(corpseType);
        if (varietyHash16 == 0) return;
        var coffin = NecropolisCoffin.Create(itemsCatalog, corpseLevel, corpseType, varietyId, varietyHash16, mod);
        roll.Made.Add(coffin);

        if (s.debugLogging)
        {
            _context?.Log(NecropolisLang.T($"Dropped Filled Coffin: Lv.{corpseLevel} {corpseType.Name} ({roll.Monster.VarietyId}) -> {mod.Id}", $"掉落满灵柩：等级 {corpseLevel} {corpseType.Name}（{roll.Monster.VarietyId}）-> {mod.Id}"));
        }
    }
}
