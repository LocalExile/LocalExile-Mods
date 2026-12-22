using GameServer.Core.Protocol.Instance;

namespace LocalExile.Mods.AfflictionRelics;

/// <summary>Affliction Relics: That Which Was Taken and the Wildwood charms come back as natural drops.
/// <para>That Which Was Taken: the server already makes the jewel as the league did (four random Wildwood charm
/// modifiers, one per group, tiers up to its item level: UniqueCatalog.Create), but world.db keeps it encounter-only,
/// without a jewel limit: it comes only from the King in the Mists, together with The Light of Meaning. A runtime unique
/// overlay also puts it in the global unique pool (jewel uniques) with its own weight, limited to one socketed copy,
/// optionally from a minimum area level.</para>
/// <para>Charms: the three bases (Ursine, Lupine, Corvine) are independent-chance drop overlays on kills, chests and
/// strongboxes (a kill's chance scales with its item quantity). The drop engine rolls no rarity for the AnimalCharm class,
/// so each charm that drops plain is made magic here, from its base's attribute pool up to its item level: one modifier
/// as in Affliction, or, with this mod's own option charmTwoModifiers, one or two (one prefix and/or one suffix).</para>
/// The host removes the overlays and the hooks when the mod unloads: the game data's own state is back.</summary>
public sealed class AfflictionRelicsMod : IMod
{
    public const string TwwtName = "That Which Was Taken";
    public const string TwwtBase = "Metadata/Items/Jewels/JewelStr";
    /// <summary>The item level world.db gives it (the King in the Mists' drops).</summary>
    const byte TwwtItemLevel = 83;

    public const string CharmClass = "AnimalCharm";
    public static readonly string[] CharmBases =
    [
        "Metadata/Items/AnimalCharms/StrAnimalCharm", // Ursine Charm
        "Metadata/Items/AnimalCharms/DexAnimalCharm", // Lupine Charm
        "Metadata/Items/AnimalCharms/IntAnimalCharm", // Corvine Charm
    ];

    public sealed record Choices(bool EnableTWWT, double TwwtDropWeight, int TwwtMinAreaLevel, double TwwtDropChance,
        bool EnableCharms, double CharmDropRate, int CharmMinAreaLevel, bool ExcludeInertModifiers, bool CharmTwoModifiers = true, string Language = "en");

    string _status = "not loaded";
    static bool _zh;
    static string T(string en, string zh) => _zh ? zh : en;

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        var choices = mod.Settings<Choices>();
        _zh = (choices.Language ?? "en").StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        var lines = new List<string>();
        var linesEn = new List<string>();

        if (!choices.EnableTWWT)
        {
            lines.Add("霸占：关闭");
            linesEn.Add("That Which Was Taken: off");
        }
        else
        {
            var stock = GameDataCatalog.Uniques.FirstOrDefault(d =>
                d.Name.Equals(TwwtName, StringComparison.Ordinal) && d.BaseTypeId.Equals(TwwtBase, StringComparison.Ordinal));
            if (stock is null) mod.Log($"{TwwtName} is not in world.db: the mod's own definition is used");
            var definition = Twwt(stock, choices);
            int floor = definition.MinDropLevel ?? TwwtGameDataFloor;
            UniqueCatalog.RegisterOverlay(id, definition, choices.TwwtDropWeight, choices.TwwtDropWeight);
            lines.Add($"{TwwtName}：掉落权重 {choices.TwwtDropWeight:0.#####}，" +
                      $"区域等级 {floor} 起" +
                      "、限 1 件" +
                      (choices.TwwtDropChance > 0 ? $"，每次击杀、宝箱或保险箱另有 {choices.TwwtDropChance:0.####%} 几率" : ""));
            linesEn.Add($"{TwwtName}: drops with weight {choices.TwwtDropWeight:0.#####}, " +
                      $"from area level {floor}" +
                      ", limited to 1" +
                      (choices.TwwtDropChance > 0 ? $", and {choices.TwwtDropChance:0.####%} a kill, chest or strongbox" : ""));
            if (choices.TwwtDropChance > 0) DropPoolOverlays.Register(id, TwwtEntry(choices with { TwwtMinAreaLevel = floor }));
        }

        if (!choices.EnableCharms)
        {
            lines.Add("咒语：关闭");
            linesEn.Add("Charms: off");
        }
        else
        {
            DropPoolOverlays.RegisterRange(id, CharmEntries(choices));
            bool two = choices.CharmTwoModifiers;
            GameEvents.Drops.Add(id, roll => roll.AddTransform(list => MakeCharmsMagic(list, Game.RollsFor(roll.Player), Random.Shared, two)));
            GameEvents.ChestDrops.Add(id, (player, kind, chest, list) => MakeCharmsMagic(list, Game.RollsFor(player), Random.Shared, two));
            lines.Add($"咒语：{choices.CharmDropRate:0.####%} 几率由击杀、宝箱或保险箱掉落（击杀受物品数量加成），" +
                      (choices.CharmMinAreaLevel > 0 ? $"区域等级 {choices.CharmMinAreaLevel} 起" : "任意区域等级") +
                      (two ? "，魔法物品带 1-2 条词缀（本模组选项）" : "，魔法物品带 1 条词缀"));
            linesEn.Add($"Charms: {choices.CharmDropRate:0.####%} a kill, chest or strongbox (kills x item quantity), " +
                      (choices.CharmMinAreaLevel > 0 ? $"from area level {choices.CharmMinAreaLevel}" : "at any area level") +
                      (two ? ", magic with 1-2 modifiers (this mod's option)" : ", magic with 1 modifier"));
        }

        if (choices.ExcludeInertModifiers && (choices.EnableCharms || choices.EnableTWWT))
        {
            var inert = InertCharmMods(Program.Items.Mods);
            foreach (var m in inert) ModCatalog.RegisterOverlay(id, Retired(m));
            lines.Add($"{inert.Count} 条服务器未实现的咒语词缀不会出现在新的随机结果中");
            linesEn.Add($"{inert.Count} charm modifiers the server does not implement are left out of new rolls");
        }

        _status = _zh ? string.Join("; ", lines) : string.Join("; ", linesEn);
        mod.Log(_status);

        GameEvents.Command(id, "afflictionrelics", T("/afflictionrelics (Affliction Relics: what is on, and That Which Was Taken's drop weight here)", "/afflictionrelics（Affliction Relics：显示启用项与霸占在本区域的掉落权重）"),
            async (player, args) =>
            {
                var drops = Game.DropsFor(player);
                string here = "";
                if (choices.EnableTWWT && Game.UniquesFor(player).All.FirstOrDefault(d => d.Name == TwwtName) is { } def)
                {
                    int level = Game.MapRunOf(player) is { Area.Level: > 0 } map
                        ? map.Area.Level : ServerLevels.AreaLevel(player.Layout.Id);
                    here = T($"\nHere: weight {drops.UniqueWeight(TwwtName):0.#####}, can drop at area level {level}: " +
                           (drops.IsDropEligibleUnique(def, level) ? "yes" : "no"),
                           $"\n此处：权重 {drops.UniqueWeight(TwwtName):0.#####}，区域等级 {level} 时可掉落：" +
                           (drops.IsDropEligibleUnique(def, level) ? "是" : "否"));
                }
                await player.Commands!.Reply(T($"Affliction Relics: {_status.Replace("; ", "\n")}{here}", $"Affliction Relics：{_status.Replace("; ", "\n")}{here}"));
            });

        GameEvents.Command(id, "wildwood", T("/wildwood [remove] (Affliction Relics: become a Wildwood Primalist, whose tree has the three Charm Sockets; remove: leave it)", "/wildwood [remove]（Affliction Relics：成为荒野始者，其天赋树拥有三个咒语插槽；remove：退出）"),
            async (player, args) =>
            {
                if (player.Closed || player.LeavingArea || Game.HardcoreProgressBlocked(player)) return;
                if (args.Length == 0)
                    await OfferWildwood(player);
                else if (args.Length == 1 && args[0].Equals("remove", StringComparison.OrdinalIgnoreCase))
                    await LeaveWildwood(player);
                else
                    await player.Commands!.Reply(T("Usage: /wildwood [remove]", "用法：/wildwood [remove]"));
            });
    }

    /// <summary>The Azmeri flags the client reads for the Wildwood Primalist: its class flag (the row's unlock) and the four
    /// point flags that give its tree its eight points (as LocalExile-Mods' gm-commands sets them).</summary>
    public static readonly string[] PrimalistFlags =
        ["AzmeriArePrimalist", "PrimalistPassivePoints1", "PrimalistPassivePoints2", "PrimalistPassivePoints3", "PrimalistPassivePoints4"];

    /// <summary>The other Wildwood classes' class flags (gm-commands' /descendancy sets them). The mod only reads them:
    /// /wildwood refuses while one is on, as the client's handling of two Azmeri classes at once is unknown.</summary>
    static readonly string[] OtherWildwoodClassFlags = ["AzmeriAreWarden", "AzmeriAreVoodooShaman"];

    static byte PrimalistRow() =>
        Game.Descendancies.Rows.FirstOrDefault(r => DescendancyCatalog.UnlockFlag(r.Index) == PrimalistFlags[0])?.Index
        ?? throw new InvalidOperationException("the Descendancy data has no Wildwood Primalist row");

    /// <summary>Unlocks the Wildwood Primalist for this character and opens the game's own Descendancy class selector on
    /// it: the player confirms there, the area reloads, and the tree shows its eight points and Charm Sockets.</summary>
    static async Task OfferWildwood(Player player)
    {
        byte row = PrimalistRow();
        if (player.Character.DescendancyRow == row)
        {
            await player.Commands!.Reply(T("You are a Wildwood Primalist: allocate its Charm Sockets in the passive tree " +
                "(ascendancy view), then place charms in them. /wildwood remove leaves it.",
                "你已是荒野始者：请在天赋树（升华视图）中点亮它的咒语插槽，" +
                "然后把咒语放入其中。/wildwood remove 可退出。"));
            return;
        }
        if (player.Character.DescendancyNodes.Count > 0)
        {
            string current = Game.Descendancies.Rows.FirstOrDefault(r => r.Index == player.Character.DescendancyRow)?.Name ?? T("another class", "另一个职业");
            await player.Commands!.Reply(T($"Your second ascendancy layer is {current} with allocated passives: refund them first, " +
                "then /wildwood again (the Primalist takes its place).",
                $"你的第二升华层是 {current}，且已分配天赋点：请先退还这些点数，" +
                "再输入 /wildwood（荒野始者会取代它）。"));
            return;
        }
        if (OtherWildwoodClassFlags.Any(player.Character.HasQuestFlag))
        {
            await player.Commands!.Reply(T("This character has another Wildwood class (Warden or Voodoo Shaman). Clear it first " +
                "(gm-commands: /descendancy none), then /wildwood again. Nothing was changed.",
                "该角色已有另一个荒野职业（Warden 或 Voodoo Shaman）。请先清除它" +
                "（gm-commands：/descendancy none），再输入 /wildwood。本次未做任何更改。"));
            return;
        }
        // Only the Primalist's own flags: closing the selector, or /wildwood remove, leaves the character as it was apart
        // from the Primalist.
        await Game.SetQuestFlags(player, PrimalistFlags);
        if (player.Closed || player.LeavingArea || Game.HardcoreProgressBlocked(player)
            || !PrimalistFlags.All(player.Character.HasQuestFlag)) return;
        await Game.OpenDescendancySelector(player, row);
        await player.Commands!.Reply(T("Choose the Wildwood Primalist in the window that opened. The area reloads with its tree: " +
            "eight points of its own; the path to all three Charm Sockets takes all eight.",
            "请在打开的窗口中选择荒野始者。区域会带着它的天赋树重新载入：" +
            "它自带八点天赋点；点亮三个咒语插槽需要全部八点。"));
    }

    /// <summary>Leaves the Wildwood Primalist: no second ascendancy layer (its passives go, charms in its sockets go back to
    /// the inventory as the game does with unallocated sockets), the Primalist flags off, and the area reloads.</summary>
    static async Task LeaveWildwood(Player player)
    {
        byte row = PrimalistRow();
        if (player.Character.DescendancyRow != row)
        {
            // Closing the selector leaves the saved unlock in place. Revoke that offer without
            // touching the current layer, its passives, or any other selector.
            if (!PrimalistFlags.All(player.Character.HasQuestFlag))
            {
                await player.Commands!.Reply(T("You are not a Wildwood Primalist.", "你不是荒野始者。"));
                return;
            }
            if (player.Character.OfferedDescendancyRow == row)
            {
                player.Character.OfferedDescendancyRow = 0;
                player.Character.OfferedDescendancyArea = 0;
            }
            await Game.SetQuestFlags(player, PrimalistFlags, on: false);
            await player.Commands!.Reply(T("Removed the Wildwood Primalist unlock. Your current class is unchanged.", "已移除荒野始者解锁。你当前的职业保持不变。"));
            return;
        }
        // Row 0 (no second layer): Game.SelectDescendancy takes only an offered row, so clearing the layer goes through
        // SelectDescendancyForDevelopment, as gm-commands' /descendancy none does. Stopped after this line, the character
        // has no layer and keeps the Primalist flags: /wildwood offers it again.
        try { Game.SelectDescendancyForDevelopment(player, 0); }
        catch (PassiveProgressConflictException)
        {
            await player.Commands!.Reply(T("Your passive tree changed in another connection. Reconnect before trying again.", "你的天赋树已在另一连接中被更改。请重新连接后再试。"));
            return;
        }
        await Game.SetQuestFlags(player, PrimalistFlags, on: false);
        await player.Commands!.Reply(T("You left the Wildwood Primalist. Reloading the area.", "你已退出荒野始者。正在重新载入区域。"));
        await Game.ChangeArea(player, Game.AscendancyReload(player), "afflictionrelics: Wildwood Primalist left");
    }

    /// <summary>The definition the overlay publishes: world.db's own (or a new one), dropping, limited to 1, at least
    /// <see cref="Choices.TwwtMinAreaLevel"/> when set. No modifiers are listed: the server rolls them on creation.</summary>
    public static UniqueCatalog.Definition Twwt(UniqueCatalog.Definition? stock, Choices choices) =>
        (stock ?? new UniqueCatalog.Definition(TwwtName, TwwtBase, [], ItemLevel: TwwtItemLevel)) with
        {
            EncounterOnly = false,
            JewelLimit = 1,
            MinDropLevel = Math.Max(TwwtGameDataFloor, Math.Max(choices.TwwtMinAreaLevel, stock?.MinDropLevel ?? 0)),
        };

    /// <summary>Charm modifiers (Mods.dat domain 35) are the pool of both charms and That Which Was Taken.</summary>
    public const int CharmDomain = 35;

    /// <summary>A domain no base type rolls from: a retired modifier keeps its row, hash and stats, so items that have it
    /// keep it as it is, but no roll (drop, That Which Was Taken, currency) can pick it.</summary>
    public const int RetiredDomain = -CharmDomain;

    /// <summary>The charm stats no server code reads, in LocalExile 0.7.3-beta and in its main branch of 2026-12-11: a
    /// modifier with one of them does nothing. Four stats main implements are not listed (flask charges from enemies with
    /// ailments, Guardian's no charges, Link beam ailments, corpse life), so their modifiers roll.</summary>
    public static readonly HashSet<string> InertStats = new(StringComparer.Ordinal)
    {
        "attack_chance_to_maim_on_hit_%_vs_blinded_enemies",
        "banner_skills_reserve_no_mana",
        "berserker_warcry_grant_X_rage_per_5_power_while_less_than_25_rage",
        "critical_strike_multiplier_+_vs_burning_enemies",
        "guardian_with_5_nearby_allies_you_and_allies_have_onslaught",
        "hits_ignore_enemy_monster_physical_damage_reduction_if_blocked_in_past_20_seconds",
    };

    public static List<ModCatalog.Mod> InertCharmMods(ModCatalog mods) =>
        [.. mods.All.Where(m => m.Domain == CharmDomain && m.Stats.Any(s => InertStats.Contains(s.Name)))];

    public static ModCatalog.Mod Retired(ModCatalog.Mod mod) => mod with { Domain = RetiredDomain, SpawnWeights = [] };

    /// <summary>That Which Was Taken's own drop level in the game data (unique_drop_levels), the extra chance's floor.</summary>
    const int TwwtGameDataFloor = 20;

    /// <summary>The optional extra source: <see cref="Choices.TwwtDropChance"/> a kill (times its item quantity), chest or
    /// strongbox, besides the jewel unique pool, from its minimum area level. The drop engine makes it from the overlay
    /// definition, so it rolls its four modifiers at the drop's item level like any other copy.</summary>
    public static DropPoolEntry TwwtEntry(Choices choices) => new(DropPoolCategory.General, TwwtName, 0)
    {
        Chance = choices.TwwtDropChance,
        MinAreaLevel = Math.Max(TwwtGameDataFloor, choices.TwwtMinAreaLevel),
        Sources = DropSourceMask.MonsterKill | DropSourceMask.Container | DropSourceMask.Strongbox,
    };

    /// <summary>One independent-chance overlay per charm base: together <see cref="Choices.CharmDropRate"/> a kill (times its
    /// item quantity), chest or strongbox, from <see cref="Choices.CharmMinAreaLevel"/> when set.</summary>
    public static List<DropPoolEntry> CharmEntries(Choices choices) =>
        [.. CharmBases.Select(b => new DropPoolEntry(DropPoolCategory.General, b, 0)
        {
            Chance = choices.CharmDropRate / CharmBases.Length,
            MinAreaLevel = Math.Max(1, choices.CharmMinAreaLevel),
            Sources = DropSourceMask.MonsterKill | DropSourceMask.Container | DropSourceMask.Strongbox,
        })];

    /// <summary>Makes every plain charm in <paramref name="drops"/> magic, unidentified, from its base's pool up to its
    /// item level: one modifier, or with <paramref name="twoModifiers"/> one or two (one prefix and/or one suffix, groups
    /// exclusive). Other drops, and charms that already have modifiers, are left as they are.</summary>
    public static void MakeCharmsMagic(List<ItemDrops.Drop> drops, ItemRolls rolls, Random rng, bool twoModifiers = true)
    {
        for (int i = 0; i < drops.Count; i++)
        {
            var d = drops[i];
            if (d.Type.Class != CharmClass || d.Item.Rarity != ItemRarity.Normal || d.Item.Mirrored
                || d.Item.Corrupted || d.Item.Vestigial || d.Item.Mods.Any(m => m.Section == ModSection.Explicit)) continue;
            drops[i] = d with { Item = MagicCharm(d.Item, rolls, rng, twoModifiers) };
        }
    }

    /// <summary>A charm rolled magic: one modifier (the server's own charm rule, as in Affliction), or with
    /// <paramref name="twoModifiers"/> one or two, half each, as a magic item's affix count.</summary>
    /// <remarks>The shape (count, 1) is ItemRolls' fixed affix plan: that many modifiers, at most one prefix and one
    /// suffix. The hooks pass Random.Shared; tests pass their own seeded Random.</remarks>
    public static Item MagicCharm(Item charm, ItemRolls rolls, Random rng, bool twoModifiers = true) =>
        (twoModifiers ? rolls.Roll(charm, ItemRarity.Magic, rng, (rng.Next(1, 3), 1)) : rolls.Roll(charm, ItemRarity.Magic, rng))
            with { Identified = false };
}
