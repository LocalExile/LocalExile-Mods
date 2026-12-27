using System.Net.Sockets;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.Protocol.Login;
using GameServer.Core.World;
using GameServer.Core.Accounts;
using Progression = GameServer.Core.World.Progression;
using DamageModel = GameServer.Core.World.DamageModel;
using DamageType = GameServer.Core.World.DamageType;
using static Program;
using GameServer.Core;

static class GmCommands
{
    /// <summary>The most /item_tab adds of one item type at a time.</summary>
    internal const int ItemTabMax = 1000;

    /// <summary>The most tabs /stash_add leaves in all: the visible roots (a map tab's hidden pages do not count), so 40
    /// by default; Game_STASH_TAB_CAP overrides it without a rebuild, and one call adds at most 10.</summary>
    internal static readonly int StashTabCap =
        int.TryParse(Environment.GetEnvironmentVariable("Game_STASH_TAB_CAP"), out int cap) && cap > 0 ? cap : 40;

    internal const int StashAddMax = 10;

    /// <summary>The tab types /stash_add makes: the word that picks one, the StashType row, the new tabs' name and colour
    /// (the starter tabs').</summary>
    internal static readonly (string Word, byte Type, string Name, byte R, byte G, byte B)[] StashAddTypes =
    [
        ("normal", 0, "Normal", 0x7c, 0x54, 0x36), ("premium", 1, "Premium", 0x2c, 0x6e, 0xc8), ("quad", 7, "Quad", 0x8a, 0x2b, 0xe2),
        ("merchant", StashRules.Trade, "Merchant", 0xc8, 0x8c, 0x1e),
        ("currency", StashRules.Currency, "Currency", 0xd2, 0xb4, 0x28), ("essence", StashRules.Essence, "Essence", 0x3c, 0xb4, 0x50),
        ("fragment", StashRules.Fragment, "Fragment", 0xa0, 0x3c, 0x3c), ("divination", StashRules.Divination, "Divination", 0x3c, 0x78, 0xc8),
        ("delve", StashRules.Delve, "Delve", 0x8c, 0x64, 0x3c), ("blight", StashRules.Blight, "Blight", 0x5a, 0xa0, 0x3c),
        ("ultimatum", StashRules.Ultimatum, "Ultimatum", 0xb4, 0x8c, 0x3c), ("delirium", StashRules.Delirium, "Delirium", 0x78, 0x78, 0x78),
        ("flask", StashRules.Flask, "Flask", 0xb4, 0x28, 0x28), ("gem", StashRules.Gem, "Gem", 0x28, 0xa0, 0x78),
        ("breach", StashRules.Breach, "Breach", 0x8c, 0x3c, 0xb4),
        ("map", StashRules.Map, "Map", 0x50, 0x82, 0xb4), ("unique", StashRules.Unique, "Unique", 0xaf, 0x60, 0x25),
    ];

    /// <summary>A /stash_add tab type by its word, a few common other names (frag, div, trade...) or its StashType row number.</summary>
    internal static (string Word, byte Type, string Name, byte R, byte G, byte B)? StashAddType(string text)
    {
        string word = text.ToLowerInvariant() switch
        {
            "frag" or "fragments" => "fragment",
            "div" or "divcard" or "cards" => "divination",
            "trade" => "merchant",
            "flasks" => "flask",
            "gems" => "gem",
            "maps" => "map",
            "uniques" => "unique",
            "essences" => "essence",
            var w => w,
        };
        bool numeric = byte.TryParse(word, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out byte row);
        foreach (var t in StashAddTypes)
            if (t.Word == word || numeric && row == t.Type) return t;
        return null;
    }

    // Keep the cap, duplicate check and map pages in the same save as the root, even for two
    // characters on the same account issuing the command in different areas.
    /// <summary>The chat reply a result deserves, paired with the English line the Gateway log gets. A diagnostic
    /// must never depend on the reply language: the README and the settings promise English log output.</summary>
    static (string Reply, string Diagnostic) Both(string en, string zh) => (GmLang.T(en, zh), en);

    static (string Reply, string Diagnostic) AddStashTabs(Player player, string[] args)
    {
        if (args.Length is < 1 or > 2) throw new ArgumentException(GmLang.T(() => "a tab type and optional count", () => "需要页签类型与可选数量"));
        var tab = StashAddType(args[0]) ?? throw new ArgumentException(GmLang.T(() => $"unknown tab type \"{args[0]}\"", () => $"未知的页签类型 \"{args[0]}\""));
        int count = 1;
        if (args.Length == 2 && (!int.TryParse(args[1], System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out count) || count is < 1 or > StashAddMax))
            throw new ArgumentException(GmLang.T(() => $"count is 1-{StashAddMax}", () => $"数量为 1-{StashAddMax}"));
        bool merchant = tab.Type == StashRules.Trade;
        if (merchant && player.Character.Ssf) return Both("Refused: Solo Self-Found has no merchant stash.", "已拒绝：独狼模式没有商人仓库。");
        bool paged = tab.Type is StashRules.Map or StashRules.Unique or StashRules.Breach;
        if (paged && count != 1) throw new ArgumentException(GmLang.T(() => $"one {tab.Word} tab at a time", () => $"每次只能添加一个 {tab.Word} 页签"));

        return Saves.Atomically(() =>
        {
            var stash = merchant ? TradeStashOf(player) : PersonalStashOf(player);
            var indices = Enumerable.Range(0, stash.Count);
            if (paged && indices.Any(t => stash.IsShownTab(t) && stash.TabType(t) == tab.Type))
                return Both($"Refused: the stash already has a {ItemNamesZh.Name(tab.Name)} tab.", $"已拒绝：仓库中已有 {ItemNamesZh.Name(tab.Name)} 页签。");
            if (stash.VisibleCount + count > StashTabCap)
                return Both($"Refused: the stash has {stash.VisibleCount} visible tab(s) and at most {StashTabCap} are allowed (asked for {count}).", $"已拒绝：仓库已有 {stash.VisibleCount} 个可见页签，最多允许 {StashTabCap} 个（请求 {count} 个）。");

            // Through 0.7.3 the Breach starter is an empty 1x1 placeholder. Only restore a removed tab when the
            // server recognises its retained children as Wombgift grids. Newer builds populate them on load.
            if (tab.Type == StashRules.Breach && !indices.Any(t => stash.TabType(t) == StashRules.Breach
                && stash.UniqueParent(t) != t && stash.Inventory(t).Slot.Width > 1))
                return Both("Refused: this stash has no usable Breach pages on this server.", "已拒绝：此仓库在本服务器上没有可用的裂隙页。");

            var rules = ItemsFor(player).Stash;
            int pages = tab.Type switch
            {
                StashRules.Map => (rules.MapBases.Count + 2 * AccountStash.SpecialGroups) * AccountStash.MapPages + rules.LegendaryMaps.Count,
                StashRules.Unique => rules.Uniques.Categories.Count,
                StashRules.Breach => 24,
                _ => 0,
            };
            if (paged && pages == 0) return Both($"Refused: missing layout for {ItemNamesZh.Name(tab.Name)}.", $"已拒绝：缺少 {ItemNamesZh.Name(tab.Name)} 的布局。");
            uint limit = merchant ? 0x10000u : AccountStash.GuildFirstInventoryId;
            if (stash.InventoryOf(stash.Count) + count + pages > limit)
                return Both("Refused: not enough inventory IDs for the tabs and their pages.", "已拒绝：背包 ID 不足以容纳这些页签及其页面。");

            var added = stash.AddTabs(tab.Type, count, tab.Name, tab.R, tab.G, tab.B);
            if (tab.Type == StashRules.Map) stash.EnsureMapChildren();
            // Both languages are built here: the English one feeds the Gateway log, so it must not carry a
            // localized tail.
            bool restart = tab.Type is StashRules.Unique or StashRules.Breach;
            string nextEn = restart ? "Restart LocalExile before using this tab so its pages can load."
                : merchant ? "Reopen the merchant shop to see them." : "Re-enter the area or relog to see them.";
            string nextZh = restart ? "使用此页签前请先重启 LocalExile，以便其页面载入。"
                : merchant ? "请重新打开商人商店以查看它们。" : "请重新进入区域或重新登录以查看它们。";
            return Both($"Added {added.Count} {stash.TypeOf(added[0])} tab(s) {string.Join(", ", added)}. {stash.VisibleCount}/{StashTabCap} visible tabs. {nextEn}",
                $"已添加 {added.Count} 个 {stash.TypeOf(added[0])} 页签：{string.Join("、", added)}。可见页签 {stash.VisibleCount}/{StashTabCap}。{nextZh}");
        });
    }

    /// <summary>The /stash command: Game_STASH_PROBE=0 turns it off without a rebuild (the map case is unverified).</summary>
    internal static readonly bool StashProbe = Environment.GetEnvironmentVariable("Game_STASH_PROBE") != "0";

    /// <summary>The /item_tab tab: the one with that name (case ignored), else the only tab of a type whose name starts with
    /// it (e.g. "divination" → DivinationStash); null when none or several match.</summary>
    internal static int? ItemTabOf(AccountStash stash, string name)
    {
        var tabs = Enumerable.Range(0, stash.Count).Where(stash.IsShownTab).ToList();
        var named = tabs.Where(t => string.Equals(stash.NameOf(t), name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (named.Count > 0) return named[0];
        var typed = tabs.Where(t => stash.TypeOf(t).StartsWith(name, StringComparison.OrdinalIgnoreCase)).ToList();
        return typed.Count == 1 ? typed[0] : null;
    }

    /// <summary>The chat commands' names and usages without a connection: building them only captures it in their
    /// handlers, none of which runs.</summary>

    // /stash_place and the like: <x> <y> <degrees>.
    internal static (int X, int Y, float Degrees) PlaceArgs(string[] args, string usage) =>
        args.Length == 3 && int.TryParse(args[0], out int x) && int.TryParse(args[1], out int y) && float.TryParse(args[2],
            System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float degrees) && float.IsFinite(degrees)
            ? (x, y, degrees % 360) : throw new ArgumentException(GmLang.T(() => $"{usage} <x> <y> <degrees>", () => $"{usage} <x> <y> <角度>"));

    /// <summary>Why /npc can't spawn an NPC (NpcCatalog.Npc.Supported is false): only the components the server can't
    /// write, never an empty list.</summary>
    internal static string NpcUnsupported(NpcCatalog.Npc npc)
    {
        // The catalogue reads components only for object types under Metadata/NPC/: a row on a monster's type, or on a
        // type it can't find, has none.
        if (npc.Components is not { } components)
            return GmLang.T(() => $"{npc} has no object type under Metadata/NPC/ in the game data, so the server has no components for it and can't spawn it.", () => $"{npc} 在游戏数据的 Metadata/NPC/ 下没有对象类型，服务器没有它的组件，无法生成。");
        // NpcObject.CanSerialize needs the NPC component; with it, a component alone is writable when this is true.
        // Every reason is listed: fixing one must not reveal the next only on the following try.
        var unwritable = components.Where(c => !NpcObject.CanSerialize(["NPC", c], haveStateMachine: true))
            .Select(c => string.IsNullOrWhiteSpace(c) ? "(unnamed)" : c).Distinct(StringComparer.Ordinal).ToList();
        var reasons = new List<string>();
        if (unwritable.Count > 0) reasons.Add((GmLang.Zh ? $"包含服务器无法写入的组件：{string.Join("、", unwritable)}" : $"has components the server cannot write: {string.Join(", ", unwritable)}"));
        if (!components.Contains("NPC")) reasons.Add(GmLang.T(() => "has no NPC component", () => "没有 NPC 组件"));
        if (components.Contains("StateMachine") && npc.StateMachine is null) reasons.Add(GmLang.T(() => "has a StateMachine component but no state machine data", () => "有 StateMachine 组件但没有状态机数据"));
        return reasons.Count > 0 ? (GmLang.Zh ? $"{npc} 无法由服务器生成：{string.Join("；", reasons)}。" : $"{npc} can't be spawned by the server: it {string.Join("; it ", reasons)}.")
            : GmLang.T(() => $"{npc} can't be spawned by the server.", () => $"{npc} 无法由服务器生成。");
    }

    /// <summary>The item specs of an /item_give line: one JSON object, or every element of a JSON array in order.</summary>
    internal static List<string> GiftSpecs(string json)
    {
        var text = json.TrimStart();
        if (!text.StartsWith('[')) return [json];
        using var document = System.Text.Json.JsonDocument.Parse(text);
        return [.. document.RootElement.EnumerateArray().Select(element => element.GetRawText())];
    }

    internal static string RarityName(ItemRarity rarity, bool zh) => !zh ? rarity.ToString() : rarity switch
    {
        ItemRarity.Normal => "普通",
        ItemRarity.Magic => "魔法",
        ItemRarity.Rare => "稀有",
        ItemRarity.Unique => "传奇",
        _ => rarity.ToString(),
    };

    // A stationary object moved and turned in place (S→C 0x1b7 and the Positioned rotation update, as the hideout editor
    // does), with its path blocker; until the player leaves the area.
    internal static async Task MoveStationary(Player player, uint id,
        int x, int y, float degrees, int blockerSize, string what, string? whatZh = null)
    {
        bool zh = GmLang.Zh;
        player.SetBlocker(id, x, y, blockerSize);
        await Send(player, TeleportPacket(id, x, y), $"{what} 0x{id:x} to ({x}, {y})");
        await Send(player, InstanceHideoutEditing.Rotation(id, degrees * MathF.PI / 180), $"{what} turned {degrees}°");
        await player.Commands!.Reply(zh
            ? $"{whatZh ?? what} 位于（{x}，{y}），{degrees}°"
            : $"{what} at ({x}, {y}), {degrees}°");
    }

    // The stat commands' values: a stat buff on the player's entity in its area (AreaStatBuffs), added like any other
    // source and gone with the area. One owner per command, so /set_speed and /set_aoe never undo /set_stat's stats.
    static readonly object StatBuff = new(), SpeedBuff = new(), AoeBuff = new();

    // Through 0.7.3-beta Supported allows a Transformed item without its original, which crashes the inventory.
    internal static bool CanCreateStandalone(ItemCatalog.BaseType type) =>
        type.Supported && !type.Components.Contains("Transformed");

    /// <summary>Why /item or /gem cannot create this type on its own.</summary>
    internal static string Unsupported(string name, ItemCatalog.BaseType type)
    {
        // List unknown components first, even if the item also requires an original.
        var unwritable = type.Components.Where(c => !Item.Supported.Contains(c)).Distinct(StringComparer.Ordinal).ToList();
        if (unwritable.Count > 0)
            return (GmLang.Zh ? $"{name} 包含服务器目前无法写入的组件：{string.Join("、", unwritable)}。" : $"{name} has components the server cannot write yet: {string.Join(", ", unwritable)}.");
        // A Transformed type is only an item together with the item it was made from (in the game data today: the Energy
        // Blades).
        if (type.Components.Contains("Transformed"))
            return GmLang.T(() => $"{name} only exists as another item transformed by a skill (e.g. Energy Blade), not on its own.", () => $"{name} 只作为被技能转化的其他物品存在（例如 Energy Blade），不能单独存在。");
        if (type.Components.Count == 0)
            return GmLang.T(() => $"{name} has no item components in the game data, so the server can't make it.", () => $"{name} 在游戏数据中没有物品组件，服务器无法创建它。");
        // The fallback covers any rule BaseType.Supported gains later without naming a wrong reason.
        return (GmLang.Zh ? $"{name} 不受服务器支持（{string.Join("、", type.Components)}）。" : $"{name} isn't supported by the server ({string.Join(", ", type.Components)}).");
    }

    static void SetBuffStat(Player player, object owner, uint stat, int? value)
    {
        if (player.Frames.Area is not { } area) throw new InvalidOperationException(GmLang.T(() => "not in an area", () => "不在任何区域中"));
        area.ChangeStatBuff(new EntityId(player.Id), owner, stats =>
        {
            if (value is int v && v != 0) stats[stat] = v;
            else stats.Remove(stat);
        });
    }

    static float FiniteNumber(string text) =>
        float.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float n)
            && float.IsFinite(n) ? n : throw new ArgumentException(GmLang.T(() => "expected a finite number", () => "需要一个有限数值"));

    static double TrialValue(string text, double max, bool allowZero = true) =>
        double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double value)
            && value <= max && (allowZero ? value >= 0 : value > 0) ? value : throw new ArgumentException(GmLang.T(() => $"invalid trial value {text}", () => $"无效的试炼值 {text}"));

    internal static ChatCommands Register(ChatCommands commands, Player player, GodMode god)
    {
        if (player is { Commands: null }) god.Restore(player);
        return new ScopedCommands(commands)
        .Add("raw","/raw <hex> (send one S→C message)", async args =>
        {
            byte[] m = ChatCommands.ParseHex(args);
            if (m.Length < 2) throw new ArgumentException(GmLang.T(() => "a message id and its bytes, in hex", () => "需要消息 id 及其十六进制字节"));
            await Send(player, m, $"0x{m[0] << 8 | m[1]:x4} raw ({m.Length} bytes)");
        })
        .Add("set_speed", "/set_speed <percent> | off (100 = normal: adds percent - 100 to movement_velocity_+% while in this area)", async args =>
        {
            if (args.Length == 0) throw new ArgumentException(GmLang.T(() => "percent or off", () => "百分比或 off"));
            int? percent = args[0].Equals("off", StringComparison.OrdinalIgnoreCase) ? null : int.Parse(args[0]);
            if (percent is < 10 or > 1000) throw new ArgumentException(GmLang.T(() => "10 to 1000", () => "10 到 1000"));
            SetBuffStat(player, SpeedBuff, Stat.MovementVelocityPlusPct, percent - 100);
            await player.Commands!.Reply(percent is int p ? GmLang.T(() => $"Movement speed {p - 100:+0;-0}% in this area.", () => $"本区域移动速度 {p - 100:+0;-0}%。") : GmLang.T(() => "Movement speed: the character's own.", () => "移动速度：角色自身数值。"));
        })
        .Add("blind", "/blind [seconds] (dev: incoming Blind through normal immunity)", async args =>
        {
            double seconds = args.Length == 0 ? 4 : double.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture);
            if (!double.IsFinite(seconds) || seconds <= 0 || seconds > 60) throw new ArgumentException(GmLang.T(() => "seconds in (0, 60]", () => "秒数需在 (0, 60] 范围内"));
            bool accepted = Game.InflictPlayerBlind(player, seconds);
            await Game.SendBlind(player);
            await player.Commands!.Reply(accepted ? GmLang.T(() => "Blind applied.", () => "已施加致盲。") : GmLang.T(() => "Blind refused (immune or unavailable).", () => "致盲被拒绝（免疫或不可用）。"));
        })
        .Add("set_stat", "/set_stat <stat name or client key> <value|off> (adds the value to the stat while in this area; off takes it away)", async args =>
        {
            if (args.Length != 2) throw new ArgumentException(GmLang.T(() => "a stat and a value, or off", () => "需要属性与数值，或 off"));
            uint stat = Stats.Key(args[0]) ?? throw new ArgumentException(GmLang.T(() => $"unknown stat {args[0]}", () => $"未知属性 {args[0]}"));
            bool off = args[1].Equals("off", StringComparison.OrdinalIgnoreCase);
            int? value = off ? null : int.Parse(args[1]);
            SetBuffStat(player, StatBuff, stat, value);
            await player.Commands!.Reply(value is int v ? GmLang.T(() => $"{Stats.Name(stat)} {v:+0;-0} in this area.", () => $"{Stats.Name(stat)} 在本区域 {v:+0;-0}。") : GmLang.T(() => $"{Stats.Name(stat)}: the character's own.", () => $"{Stats.Name(stat)}：角色自身数值。"));
        }, "stat")
        .Add("stat", "/stat <stat name or client key> (dev: current character stat value)", async args =>
        {
            if (args.Length != 1 || Stats.Key(args[0]) is not uint stat)
            {
                await player.Commands!.Reply(GmLang.T(() => "Usage: /stat <stat name or client key>", () => "用法：/stat <属性名或客户端键名>"));
                return;
            }
            int value = CharacterPlayerStats(player).GetValueOrDefault(stat);
            await player.Commands!.Reply(GmLang.T(() => $"{args[0]} (key {stat}) = {value}", () => $"{args[0]}（键 {stat}）= {value}"));
        }, "stat")
        .Add("spawn_mob", "/spawn_mob <MonsterVarieties row, Id or name>[@level] [friendly] [normal|magic|rare|unique] [name]", async args =>
        {
            // "friendly": on the player's team (Positioned team 0); monsters are hostile (team 1) otherwise.
            bool friendly = args.Any(a => a.Equals("friendly", StringComparison.OrdinalIgnoreCase));
            args = [.. args.Where(a => !a.Equals("friendly", StringComparison.OrdinalIgnoreCase))];
            if (args.Length == 0) throw new ArgumentException(GmLang.T(() => "which monster", () => "请指定怪物"));
            if (Monsters.Error is { } error) { await player.Commands!.Reply(error); return; }
            // Words up to a rarity keyword name the monster; words after it are a custom name. Only the four names count:
            // Enum.TryParse would also accept "100" as a rarity number and send a byte the client cannot read (Buffer Underflow).
            int r = Array.FindIndex(args, a => a.ToLowerInvariant() is "normal" or "magic" or "rare" or "unique");
            var rarity = r < 0 ? MonsterRarity.Normal : Enum.Parse<MonsterRarity>(args[r], ignoreCase: true);
            string? name = r < 0 || r == args.Length - 1 ? null : string.Join(' ', args[(r + 1)..]);
            if (r == 0) throw new ArgumentException(GmLang.T(() => "which monster", () => "请指定怪物"));
            string query = string.Join(' ', r < 0 ? args : args[..r]);
            byte level = 1;
            if (query.LastIndexOf('@') is int at and > 0)
            {
                level = byte.Parse(query[(at + 1)..]);
                if (level is < 1 or > 100) throw new ArgumentException(GmLang.T(() => "level 1 to 100", () => "等级 1 到 100"));
                query = query[..at];
            }
            else if (r < 0 && args.Length > 1 && int.TryParse(args[^1], out int bare) && bare is >= 1 and <= 100)
            {
                // A bare number after the monster is the level most people mean (the syntax itself wants @).
                level = (byte)bare;
                query = query[..query.LastIndexOf(' ')];
            }
            if (Monsters.Find(query) is not { } variety) { await player.Commands!.Reply(GmLang.T(() => $"No monster matches \"{query}\".", () => $"没有匹配 \"{query}\" 的怪物。")); return; }
            if (!variety.Supported)
            {
                await player.Commands!.Reply(GmLang.T(() => $"{variety} is not supported yet: its type has components ", () => $"{variety} 暂不支持：其类型包含组件 ") +
                    (GmLang.Zh ? $"{string.Join("、", variety.ComponentsOrBase.Except(MonsterObject.BaseComponents))} 未被序列化。" : $"{string.Join(", ", variety.ComponentsOrBase.Except(MonsterObject.BaseComponents))} that are not serialized."));
                return;
            }
            var (x, y) = player.SpawnNear(player.Walk.Position(player.Clock.Elapsed.TotalSeconds));
            await SpawnMonster(player, variety, level, rarity, x, y, name, friendly);
        }, "monster")
        .Add("statue", "/statue <MonsterVarieties row, Id or name> [variation] (dev: place that monster's stone statue at the player)", async args =>
        {
            if (args.Length == 0)
            {
                await player.Commands!.Reply(GmLang.T(() => "Usage: /statue <MonsterVarieties row, Id or name> [variation]", () => "用法：/statue <MonsterVarieties 行号、Id 或名称> [变体]"));
                return;
            }
            if (Monsters.Error is { } error) { await player.Commands!.Reply(error); return; }
            // 5 = the stone statue actor variation; 6 the dead pose, 7 another stance (the task reads this as its flag).
            byte variation = 5;
            if (args.Length > 1 && byte.TryParse(args[^1], out byte v)) { variation = v; args = args[..^1]; }
            string query = string.Join(' ', args);
            if (Monsters.Find(query) is not { } variety) { await player.Commands!.Reply(GmLang.T(() => $"No monster matches \"{query}\".", () => $"没有匹配 \"{query}\" 的怪物。")); return; }
            var (x, y) = player.Walk.Position(player.Clock.Elapsed.TotalSeconds);
            uint id = player.NextObjectId++;
            await Send(player, InstanceEntities.CreateObject(id,
                InstanceEntities.ObjectTypeHash(InstanceMonsterStatue.TypePath),
                InstanceMonsterStatue.Blob(x, y, variety.Hash16, 100, variation)),
                $"0x02bb monster statue of {variety} at ({x}, {y})");
            await Send(player, InstanceProtocol.EnterWakeZone(id),
                $"0x01a9 monster statue 0x{id:x} enters wake zone");
            await Send(player, InstanceProtocol.AnimationUpdate(id, 0, 0, 1),
                $"0x1b2 monster statue 0x{id:x} idle");
            if (HomeHideout(player)?.AreaHash16 == player.Layout.Hash && CharacterName(player) is { } character)
                CharacterSaves.AddMonsterStatue(character, player.Layout.Id,
                    new CharacterSaves.SavedMonsterStatue(x, y, 0, variety.Hash16, 100, variation));
            await player.Commands!.Reply(GmLang.T(() => $"Monster statue of {variety} at ({x}, {y}) (object 0x{id:x}).", () => $"已生成 {variety} 的怪物雕像，位于（{x}，{y}）（对象 0x{id:x}）。"));
        }, "monster")
        .Add("item", "/item <BaseItemTypes row, Id, name or unique> [count] [magic|rare] [max] (into the inventory, e.g. /item Small Life Flask 2, /item Iron Ring rare, /item Mageblood max; max: as well rolled as it can be, as /item_max)", async args =>
        {
            if (args.Length == 0) throw new ArgumentException(GmLang.T(() => "which item?", () => "请指定物品。"));
            ItemRarity rolled = ItemRarity.Normal;
            bool max = args.Length > 1 && args[^1].Equals("max", StringComparison.OrdinalIgnoreCase);
            if (max) args = args[..^1];
            if (args.Length > 1 && args[^1].ToLowerInvariant() is "magic" or "rare") { rolled = Enum.Parse<ItemRarity>(args[^1], true); args = args[..^1]; }
            int count = 1, requested = 1;
            if (args.Length > 1 && int.TryParse(args[^1], out int n)) { requested = n; count = Math.Clamp(n, 1, 60); args = args[..^1]; }
            if (ItemsFor(player).Error is { } error) { await player.Commands!.Reply(error); return; }
            string query = string.Join(' ', args);
            if (UniquesFor(player).Find(query) is { } unique)
            {
                var uniqueItems = ItemsOf(player);
                var uniqueAdded = new List<InventoryItem>();
                for (int i = 0; i < count; i++)
                {
                    if (UniquesFor(player).Create(unique, Random.Shared) is not { } createdUnique
                        || ItemsFor(player).ByHash(createdUnique.TypeHash) is not { } uniqueType
                        || uniqueItems.FreeCell(PlayerInventories.MainInventory, uniqueType.Width, uniqueType.Height, ShapeOf) is not { } uniqueCell) break;
                    uniqueAdded.Add(uniqueItems.Put(PlayerInventories.MainInventory,
                        new InventoryItem(uniqueItems.NewItemId(), uniqueCell.X, uniqueCell.Y, max ? MaxRolled(player, createdUnique) : createdUnique)));
                }
                if (uniqueAdded.Count == 0) { await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足")); return; }
                await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                    uniqueItems.NextRevision(PlayerInventories.MainInventory), [], uniqueAdded),
                    $"0x00bf inventory 1: /item {unique.Name} x {uniqueAdded.Count}");
                await player.Commands!.Reply(GmLang.T(() => $"Added {ItemNamesZh.Name(unique.Name)}{(max ? ", as well rolled as it can be" : "")}", () => $"已添加 {ItemNamesZh.Name(unique.Name)}{(max ? "，且词缀数值已取满" : "")}"));
                return;
            }
            if (UniquesFor(player).NamedMap(query) is { } legendary)
            {
                var mapItems = ItemsOf(player);
                if (ItemsFor(player).ByHash(legendary.TypeHash) is not { } mapType
                    || mapItems.FreeCell(PlayerInventories.MainInventory, mapType.Width, mapType.Height, ShapeOf) is not { } mapCell)
                { await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足")); return; }
                var placedMap = mapItems.Put(PlayerInventories.MainInventory,
                    new InventoryItem(mapItems.NewItemId(), mapCell.X, mapCell.Y, legendary));
                await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                    mapItems.NextRevision(PlayerInventories.MainInventory), [], [placedMap]),
                    "0x00bf inventory 1: /item legendary map");
                await player.Commands!.Reply(GmLang.T(() => "Added a legendary map", () => "已添加一张传奇地图"));
                return;
            }
            if (ItemsFor(player).Find(query) is not { } type) { await player.Commands!.Reply(GmLang.T(() => $"No item type \"{query}\"", () => $"没有物品类型 \"{query}\"")); return; }
            if (!CanCreateStandalone(type))
            {
                await player.Commands!.Reply(Unsupported($"{type}", type));
                return;
            }
            var items = ItemsOf(player);
            if (type.Stackable)
            {
                // A stackable type: [count] is how many, onto the stacks already there first, then into every free cell (at most
                // a full main inventory, 12 × 5 stacks); what doesn't fit is reported.
                int amount = Math.Clamp(requested, 1, type.MaxStack * 60);
                var stacked = items.AddStacked(PlayerInventories.MainInventory, ItemCatalog.Create(type) with { StackSize = (ushort)Math.Min(amount, ushort.MaxValue) }, ShapeOf);
                if (!stacked.Any) { await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足")); return; }
                await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                    items.NextRevision(PlayerInventories.MainInventory), stacked.RemovedIds, stacked.AddedItems),
                    $"0x00bf inventory 1: /item {type} × {amount - stacked.Left} ({stacked.Changed.Count} stack(s) grown, {stacked.Added.Count} new)");
                if (stacked.Left > 0) await player.Commands!.Reply(GmLang.T(() => $"No room for {stacked.Left} of them", () => $"背包放不下其中 {stacked.Left} 个"));
                return;
            }
            int itemLevel = Math.Clamp(player.Pools.Level, 1, 100);
            var added = new List<InventoryItem>();
            for (int i = 0; i < count; i++)
            {
                if (items.FreeCell(PlayerInventories.MainInventory, type.Width, type.Height, ShapeOf) is not { } cell) break;
                var (sockets, links) = ItemsFor(player).DefaultSockets(type, itemLevel);
                var created = ItemCatalog.Create(type, sockets, links) with { ItemLevel = (byte)itemLevel };
                if (rolled != ItemRarity.Normal) created = RollsFor(player).Roll(created, rolled, Random.Shared);
                if (max) created = MaxRolled(player, created);
                added.Add(items.Put(PlayerInventories.MainInventory, new InventoryItem(items.NewItemId(), cell.X, cell.Y, created)));
            }
            if (added.Count == 0) { await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足")); return; }
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                items.NextRevision(PlayerInventories.MainInventory), [], added), $"0x00bf inventory 1: /item {type} × {added.Count}");
        }, "item")
        .Add("item_give", "/item_give <item as JSON> (dev: an item the launcher's item crafter composed, with its mods, into the inventory; a JSON array gives each item in it; Agents/docs/dev/item-crafter.md)", async args =>
        {
            if (args.Length == 0) throw new ArgumentException(GmLang.T(() => "which item?", () => "请指定物品。"));
            if (ItemsFor(player).Error is { } error) { await player.Commands!.Reply(error); return; }
            var items = ItemsOf(player);
            var added = new List<InventoryItem>();
            string? failure = null, singleName = null;
            foreach (string spec in GiftSpecs(string.Join(' ', args)))
            {
                if (ItemCrafter.Build(ItemsFor(player), RollsFor(player), spec, player.Pools.Level, Random.Shared, out string? why) is not { } created
                    || ItemsFor(player).ByHash(created.TypeHash) is not { } type)
                { failure = why ?? GmLang.T(() => "Unknown item type", () => "未知的物品类型"); break; }
                if (items.FreeCell(PlayerInventories.MainInventory, type.Width, type.Height, ShapeOf) is not { } cell)
                { failure = GmLang.T(() => "No room in the inventory", () => "背包空间不足"); break; }
                added.Add(items.Put(PlayerInventories.MainInventory, new InventoryItem(items.NewItemId(), cell.X, cell.Y, created)));
                singleName = $"{(created.NameWords.Count > 0 ? RollsFor(player).NameOf(created.NameWords) + " " : "")}{type.Name}";
            }
            if (added.Count == 0) { await player.Commands!.Reply(failure ?? GmLang.T(() => "No room in the inventory", () => "背包空间不足")); return; }
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                items.NextRevision(PlayerInventories.MainInventory), [], added), $"0x00bf inventory 1: /item_give × {added.Count}");
            await player.Commands!.Reply(failure is null
                ? added.Count == 1 && singleName is not null ? GmLang.T(() => $"Added {singleName}", () => $"已添加 {singleName}") : GmLang.T(() => $"Added {added.Count} item(s)", () => $"已添加 {added.Count} 件物品")
                : GmLang.T(() => $"Added {added.Count} item(s), then stopped: {failure}", () => $"已添加 {added.Count} 件物品，随后停止：{failure}"));
        })
        .Add("stash_place", "/stash_place <x> <y> <degrees> (dev: move and turn the stash of this area until you leave it; it opens from its new cell)", async args =>
        {
            var (x, y, degrees) = PlaceArgs(args, "/stash_place");
            if (player.StashObject == 0) { await player.Commands!.Reply(GmLang.T(() => "No stash in this area", () => "此区域没有仓库")); return; }
            player.StashAt = (x, y);
            await MoveStationary(player, player.StashObject, x, y, degrees, Player.StashBlockerSize, "stash", "仓库");
        })
        .Add("guild_stash_place", "/guild_stash_place <x> <y> <degrees> (dev: move and turn the guild stash of this area until you leave it)", async args =>
        {
            var (x, y, degrees) = PlaceArgs(args, "/guild_stash_place");
            if (player.GuildStashObject == 0) { await player.Commands!.Reply(GmLang.T(() => "No guild stash in this area", () => "此区域没有公会仓库")); return; }
            player.GuildStashAt = (x, y);
            await MoveStationary(player, player.GuildStashObject, x, y, degrees, Player.StashBlockerSize, "guild stash", "公会仓库");
        })
        .Add("wp_place", "/wp_place [x y degrees] (dev: move and turn this area's waypoint; without arguments shows where it is)", async args =>
        {
            var placement = args.Length == 0 ? default : PlaceArgs(args, "/wp_place");
            if (player.Layout.Waypoint is not { } waypoint) { await player.Commands!.Reply(GmLang.T(() => "This area has no waypoint", () => "此区域没有传送点")); return; }
            if (args.Length == 0)
            {
                await player.Commands!.Reply(GmLang.T(() => $"Waypoint at ({waypoint.GridX}, {waypoint.GridY}), {waypoint.Rotation * 180 / MathF.PI:0.#}°", () => $"传送点位于（{waypoint.GridX}，{waypoint.GridY}），{waypoint.Rotation * 180 / MathF.PI:0.#}°"));
                return;
            }
            var (x, y, degrees) = placement;
            float radians = degrees * MathF.PI / 180;
            player.MoveWaypoint(waypoint with { GridX = x, GridY = y, Rotation = radians });
            await Send(player, TeleportPacket(WaypointCatalog.ObjectId, x, y), $"waypoint to ({x}, {y})");
            await Send(player, InstanceHideoutEditing.Rotation(WaypointCatalog.ObjectId, radians), $"waypoint turned {degrees}°");
            await player.Commands!.Reply(GmLang.T(() => $"Waypoint at ({x}, {y}), {degrees}°", () => $"传送点位于（{x}，{y}），{degrees}°"));
        })
        .Add("wp_state", "/wp_state active <n> | bits all|none|area|<bit> | model <.ao> (dev: recreate this area's waypoint with StateMachine \"active\" n or another model, or send 0x4c with all, no, this area's or one bit, to find what lights it)", async args =>
        {
            string usage = "/wp_state active <n> | bits all|none|area|<bit> | model <.ao>";
            if (args.Length != 2) throw new ArgumentException(usage);
            if (player.Layout.Waypoint is not { } waypoint) { await player.Commands!.Reply(GmLang.T(() => "This area has no waypoint", () => "此区域没有传送点")); return; }
            if (args[0] == "bits")
            {
                int count = WaypointCatalog.Areas.Entries.Count;
                List<int> bits = args[1] switch
                {
                    "all" => [.. Enumerable.Range(0, InstanceWaypoints.BitsetLength * 8)],
                    "none" => [],
                    "area" => WaypointCatalog.Areas.BitOf(player.Layout.Hash) is int own ? [own] : [],
                    var n when int.TryParse(n, out int bit) => [bit],
                    _ => throw new ArgumentException(usage),
                };
                await Send(player, InstanceWaypoints.Waypoints(bits), $"0x004c waypoints: {bits.Count} bits (/wp_state, {count} waypoint areas)");
                await player.Commands!.Reply(GmLang.T(() => $"0x4c sent with {bits.Count} bit(s)", () => $"已发送 0x4c，含 {bits.Count} 个位"));
                return;
            }
            var changed = args[0] switch
            {
                "active" when int.TryParse(args[1], out int active) => waypoint with { Active = active },
                "model" => waypoint with { Model = args[1] },
                _ => throw new ArgumentException(usage),
            };
            player.MoveWaypoint(changed);
            await Send(player, InstanceProtocol.RemoveObject(WaypointCatalog.ObjectId), "0x02bd remove the waypoint (/wp_state)");
            await Send(player, InstanceEntities.CreateObject(WaypointCatalog.ObjectId,
                InstanceEntities.ObjectTypeHash(WaypointObject.MetadataPath), changed.Blob()), $"0x02bb create waypoint {changed} (/wp_state)");
            await Send(player, InstanceProtocol.EnterWakeZone(WaypointCatalog.ObjectId), null);
            await player.Commands!.Reply(GmLang.T(() => $"Waypoint recreated: active {changed.Active}, model {changed.Model}", () => $"已重建传送点：active {changed.Active}，model {changed.Model}"));
        })
        .Add("item_tab", $"/item_tab <stash tab name> <count> (dev: slotted tabs add up to count, at most {ItemTabMax}; Gem, Flask and Unique add one of each available missing variant, e.g. /item_tab Unique 1)", async args =>
        {
            if (args.Length < 2 || !int.TryParse(args[^1], out int requested) || requested < 1)
                throw new ArgumentException(GmLang.T(() => "/item_tab <stash tab name> <count>, e.g. /item_tab Currency 1000", () => "/item_tab <仓库页名称> <数量>，例如 /item_tab Currency 1000"));
            if (Items.Error is { } error) { await player.Commands!.Reply(error); return; }
            int amount = Math.Min(requested, ItemTabMax);
            string name = string.Join(' ', args[..^1]);
            var stash = PersonalStashOf(player);
            if (ItemTabOf(stash, name) is not int tab)
            {
                await player.Commands!.Reply((GmLang.Zh ? $"没有名为 \"{name}\" 的仓库页签；现有页签：{string.Join("、", Enumerable.Range(0, stash.Count).Where(stash.IsShownTab).Select(stash.NameOf))}。" : $"No stash tab \"{name}\"; tabs: {string.Join(", ", Enumerable.Range(0, stash.Count).Where(stash.IsShownTab).Select(stash.NameOf))}"));
                return;
            }
            if (stash.TabType(tab) == StashRules.Flask)
            {
                var flasks = stash.FillFlasks(tab, ItemsFor(player), ShapeOf, out string flaskWhy);
                if (flasks is null) { await player.Commands!.Reply((GmLang.Zh ? $"页签 \"{stash.NameOf(tab)}\"：{flaskWhy}" : $"Tab \"{stash.NameOf(tab)}\": {flaskWhy}")); return; }
                if (flasks.Added.Count > 0)
                    await SendTabChange(player, stash, tab, [], flasks.Added,
                        $"0x00bf stash tab {tab}: /item_tab {stash.NameOf(tab)}, {flasks.Added.Count} flask(s)");
                await player.Commands!.Reply((GmLang.Zh ? $"页签 \"{stash.NameOf(tab)}\"（FlaskStash）：已添加 {flasks.Added.Count} 瓶药剂，{flasks.Full} 瓶已存在，{flasks.Skipped} 瓶不可用；每种药剂/酊剂基底与传奇各一瓶" : $"Tab \"{stash.NameOf(tab)}\" (FlaskStash): {flasks.Added.Count} flask(s) added, {flasks.Full} already present, {flasks.Skipped} unavailable; one of each flask/tincture base and unique"));
                return;
            }
            if (stash.TabType(tab) == StashRules.Unique)
            {
                if (stash.UniqueChildren(tab).Count == 0)
                {
                    await player.Commands!.Reply(GmLang.T(() => "No Unique pages loaded. Restart LocalExile before filling this tab.", () => "未加载传奇页。填充此页签前请先重启 LocalExile。"));
                    return;
                }
                var collection = stash.FillUniques(tab, UniquesFor(player), ShapeOf);
                await Game.RefreshUniqueCollection(player, stash, tab);
                await player.Commands!.Reply((GmLang.Zh ? $"页签 \"{stash.NameOf(tab)}\"：已添加 {collection.Added} 件传奇，{collection.Present} 件已存在，{collection.Skipped.Count} 件不可用。" : $"Tab \"{stash.NameOf(tab)}\": {collection.Added} unique(s) added, {collection.Present} already present, {collection.Skipped.Count} unavailable."));
                if (collection.Skipped.Count > 0) Console.WriteLine($"[gateway] /item_tab unique unavailable: {string.Join(", ", collection.Skipped)}");
                return;
            }
            if (stash.TabType(tab) == StashRules.Gem)
            {
                // The gem tab: one of every creatable gem variant (transfigured and Vaal too), red, green, blue then white,
                // actives before supports; one already there is not added again.
                var gems = new[] { 1, 2, 3, 4 }.SelectMany(colour => new[] { false, true }.SelectMany(support => Items.FullShopGems(colour, support)))
                    .Select(g => ItemCatalog.Create(g.Type) with { GemVariant = g.Variant.Index });
                var cells = stash.FillCells(tab, gems, i => $"{i.TypeHash:x8}:{i.GemVariant}", ShapeOf, out string gemWhy);
                if (cells is null) { await player.Commands!.Reply((GmLang.Zh ? $"页签 \"{stash.NameOf(tab)}\"：{gemWhy}" : $"Tab \"{stash.NameOf(tab)}\": {gemWhy}")); return; }
                if (cells.Added.Count > 0)
                    await SendTabChange(player, stash, tab, [], cells.Added,
                        $"0x00bf stash tab {tab}: /item_tab {stash.NameOf(tab)}, {cells.Added.Count} gem(s)");
                await player.Commands!.Reply((GmLang.Zh ? $"页签 \"{stash.NameOf(tab)}\"（GemStash）：已添加 {cells.Added.Count} 颗宝石，每种变体各一颗" : $"Tab \"{stash.NameOf(tab)}\" (GemStash): {cells.Added.Count} gem(s) added, one of each variant") +
                    (GmLang.Zh
                        ? (cells.Full > 0 ? $"，已有 {cells.Full} 个" : "") + (cells.Skipped > 0 ? $"，{cells.Skipped} 个没有空位" : "")
                        : (cells.Full > 0 ? $"; {cells.Full} already there" : "") + (cells.Skipped > 0 ? $"; {cells.Skipped} found no room" : "")));
                return;
            }
            Item? Create(uint hash) => Items.ByHash(hash) is { Supported: true } type ? ItemCatalog.Create(type) : null;
            if (stash.FillSlots(tab, amount, Create, ShapeOf, out string why) is not { } fill)
            {
                await player.Commands!.Reply((GmLang.Zh ? $"页签 \"{stash.NameOf(tab)}\"：{why}" : $"Tab \"{stash.NameOf(tab)}\": {why}"));
                return;
            }
            var now = fill.Changed.Concat(fill.Added).ToList();
            if (now.Count > 0)
                await SendTabChange(player, stash, tab,
                    [.. fill.Changed.Select(i => i.Id)], now, $"0x00bf stash tab {tab}: /item_tab {stash.NameOf(tab)} {amount}, {now.Count} slot(s)");
            await player.Commands!.Reply((GmLang.Zh ? $"页签 \"{stash.NameOf(tab)}\"（{stash.TypeOf(tab)}）：每种最多还能放入 {amount} 个（共 {now.Count} 种物品）" : $"Tab \"{stash.NameOf(tab)}\" ({stash.TypeOf(tab)}): up to {amount} more of {now.Count} item type(s)") +
                (requested > amount ? GmLang.T(() => $" (at most {ItemTabMax} at a time)", () => $"（每次最多 {ItemTabMax} 个）") : "") +
                (fill.Full > 0 ? GmLang.T(() => $"; {fill.Full} slot(s) already full", () => $"，已有 {fill.Full} 个栏位已满") : "") +
                (fill.Skipped > 0 ? GmLang.T(() => $"; {fill.Skipped} type(s) skipped (the server can't create them or has no cell for their slot)", () => $"，跳过 {fill.Skipped} 种（服务器无法创建或没有对应栏位）") : ""));
        })
        .Add("stash_add", $"/stash_add <{string.Join('|', StashAddTypes.Select(t => t.Word))}> [count] " +
            $"(dev: append 1-{StashAddMax} tabs, at most {StashTabCap} visible per stash. Map, Unique and Breach: one root each. Merchant uses the trade stash.)", async args =>
        {
            string reply;
            string diagnostic;
            try { (reply, diagnostic) = AddStashTabs(player, args); }
            catch (IOException e)
            {
                Console.WriteLine($"[gm-commands] /stash_add save failed: {e.Message}");
                reply = GmLang.T(() => "Could not save the stash. Check the Gateway log.", () => "无法保存仓库，请查看 Gateway 日志。");
                diagnostic = $"save failed: {e.Message}";
            }
            Console.WriteLine($"[gateway] {player.Connection.Remote} /stash_add {diagnostic}");
            await player.Commands!.Reply(reply);
        })
        .Add("stash", "/stash (open the stash panel where the character stands: S→C 0x7b kind 1 on the area's stash object)", async args =>
        {
            if (!StashProbe) { await player.Commands!.Reply(GmLang.T(() => "/stash is off (Game_STASH_PROBE=0)", () => "/stash 已关闭（Game_STASH_PROBE=0）")); return; }
            uint objectId = player.StashObject;
            await Send(player, InstanceWaypoints.OpenUi(InstanceStash.OpenStashUi, objectId, 0),
                $"0x007b open the stash on /stash (object 0x{objectId:x}, no walk)");
            Console.WriteLine($"[gateway] {player.Connection.Remote} /stash 0x7b kind {InstanceStash.OpenStashUi} object 0x{objectId:x} in {player.Layout.Id}");
            await player.Commands!.Reply(GmLang.T(() => $"Sent the stash panel request (object 0x{objectId:x}). No panel means the client wants a real stash object in this area.", () => $"已发送仓库面板请求（对象 0x{objectId:x}）。若面板未出现，说明客户端要求此区域存在真实的仓库对象。"));
        })
        .Add("adorned", "/adorned [0-1000] (dev: The Adorned unique jewel into the inventory, corrupted, for passive-jewel testing; the normal item range is 0-100)", async args =>
        {
            int percent = args.Length > 0 && int.TryParse(args[0], out int value) ? Math.Clamp(value, 0, 1000) : 100;
            if (Items.Find("Crimson Jewel") is not { } baseType) { await player.Commands!.Reply(GmLang.T(() => "The Crimson Jewel base type is missing", () => "缺少赤红珠宝基础类型")); return; }
            if (UniqueJewelVisuals.Of("The Adorned") is not ushort visual) { await player.Commands!.Reply(GmLang.T(() => "The Adorned visual identity is missing", () => "缺少 The Adorned 的外观标识")); return; }
            if (Items.Mods.ById("CorruptedMagicJewelModEffectUnique__1") is not { } mod) { await player.Commands!.Reply(GmLang.T(() => "The Adorned modifier is missing", () => "缺少 The Adorned 的词缀")); return; }
            var items = ItemsOf(player);
            if (items.FreeCell(PlayerInventories.MainInventory, 1, 1, ShapeOf) is not { } cell) { await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足")); return; }
            var jewel = ItemCatalog.Create(baseType) with
            {
                Rarity = ItemRarity.Unique, Corrupted = true, ItemLevel = 20, VisualIdentity = visual,
                NameWords = RadiusJewelCatalogue.WordHash("The Adorned", "data") is uint word ? [word] : [],
                Mods = [new ItemMod(ModSection.Explicit, mod.Hash, [percent])],
            };
            var added = items.Put(PlayerInventories.MainInventory, new InventoryItem(items.NewItemId(), cell.X, cell.Y, jewel));
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                items.NextRevision(PlayerInventories.MainInventory), [], [added]), $"0x00bf inventory 1: /adorned {percent}%");
            await player.Commands!.Reply(GmLang.T(() => $"The Adorned ({percent}%) added to the inventory", () => $"已将 {UniqueNamesZh.Name("The Adorned")}（{percent}%）加入背包"));
        })
        .Add("unique_jewel", "/unique_jewel [<name> | list] (dev: a global unique jewel, max-rolled, into the inventory)", async args =>
        {
            if (args.Length == 0 || args[0].Equals("list", StringComparison.OrdinalIgnoreCase))
            {
                await player.Commands!.Reply(string.Join(", ", UniqueJewelCatalogue.Names));
                return;
            }
            if (CreateUniqueJewel(string.Join(' ', args)) is not { } jewel)
            {
                await player.Commands!.Reply((GmLang.Zh ? $"没有名为 \"{string.Join(' ', args)}\" 的全局传奇珠宝" : $"No global unique jewel \"{string.Join(' ', args)}\""));
                return;
            }
            var items = ItemsOf(player);
            if (items.FreeCell(PlayerInventories.MainInventory, 1, 1, ShapeOf) is not { } cell)
            {
                await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足"));
                return;
            }
            var added = items.Put(PlayerInventories.MainInventory, new InventoryItem(items.NewItemId(), cell.X, cell.Y, jewel));
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                items.NextRevision(PlayerInventories.MainInventory), [], [added]), $"0x00bf inventory 1: /unique_jewel {string.Join(' ', args)}");
            await player.Commands!.Reply((GmLang.Zh ? $"已将 {UniqueNamesZh.Name(string.Join(' ', args))} 加入背包" : $"{string.Join(' ', args)} added to the inventory"));
        })
        .Add("radius_jewel", "/radius_jewel [<name> | list] (dev: a radius unique jewel, max-rolled, into the inventory; pilot: the six attribute-conversion jewels)", async args =>
        {
            if (args.Length == 0 || args[0].Equals("list", StringComparison.OrdinalIgnoreCase))
            {
                await player.Commands!.Reply(string.Join(", ", RadiusJewelCatalogue.Names));
                return;
            }
            if (RadiusJewelCatalogue.FindWithVariant(string.Join(' ', args)) is not { } found
                || RadiusJewelCatalogue.Create(ItemsFor(player), found.Entry, found.Variant) is not { } jewel)
            {
                await player.Commands!.Reply((GmLang.Zh ? $"没有名为 \"{string.Join(' ', args)}\" 的范围传奇珠宝" : $"No radius unique jewel \"{string.Join(' ', args)}\""));
                return;
            }
            var items = ItemsOf(player);
            if (items.FreeCell(PlayerInventories.MainInventory, 1, 1, ShapeOf) is not { } cell)
            {
                await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足"));
                return;
            }
            var added = items.Put(PlayerInventories.MainInventory, new InventoryItem(items.NewItemId(), cell.X, cell.Y, jewel));
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                items.NextRevision(PlayerInventories.MainInventory), [], [added]), $"0x00bf inventory 1: /radius_jewel {string.Join(' ', args)}");
            await player.Commands!.Reply((GmLang.Zh ? $"已将 {UniqueNamesZh.Name(string.Join(' ', args))} 加入背包" : $"{string.Join(' ', args)} added to the inventory"));
        })
        .Add("impossible_escape", "/impossible_escape [<keystone> | list] (dev: Impossible Escape for that keystone, into the inventory)", async args =>
        {
            if (args.Length == 0 || args[0].Equals("list", StringComparison.OrdinalIgnoreCase))
            {
                await player.Commands!.Reply(string.Join(", ", ImpossibleEscapeCatalogue.Names));
                return;
            }
            string query = string.Join(' ', args);
            if (ImpossibleEscapeCatalogue.Create(ItemsFor(player), query) is not { } jewel)
            {
                await player.Commands!.Reply(GmLang.T(() => $"No Impossible Escape keystone \"{query}\"", () => $"没有名为 \"{query}\" 的 Impossible Escape 核心天赋"));
                return;
            }
            var items = ItemsOf(player);
            if (items.FreeCell(PlayerInventories.MainInventory, 1, 1, ShapeOf) is not { } cell)
            {
                await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足"));
                return;
            }
            var added = items.Put(PlayerInventories.MainInventory, new InventoryItem(items.NewItemId(), cell.X, cell.Y, jewel));
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                items.NextRevision(PlayerInventories.MainInventory), [], [added]), $"0x00bf inventory 1: /impossible_escape {query}");
            bool keystoneAllocated = ImpossibleEscapeCatalogue.Find(query) is { } keystone
                && player.Character.Passives.Contains(keystone.GraphId);
            await player.Commands!.Reply(GmLang.T(() => $"Impossible Escape ({query}) added to the inventory", () => $"已将 {UniqueNamesZh.Name("Impossible Escape")}（{PassiveNamesZh.Name(query)}）加入背包") +
                (keystoneAllocated ? "" : GmLang.T(() => ". Allocate the chosen keystone first; the ring and bypass only apply around an allocated keystone.", () => "。请先点亮所选核心天赋；这圈天赋与旁边通路仅在已点亮核心天赋周围生效。")));
        })
        .Add("timeless", "/timeless [<name> [seed] [conqueror] | list] (dev: a Legion timeless jewel into the inventory; Elegant Hubris seeds are the displayed x20 values 2000-160000)", async args =>
        {
            if (args.Length == 0 || args[0].Equals("list", StringComparison.OrdinalIgnoreCase))
            {
                await player.Commands!.Reply(string.Join("; ", TimelessJewelCatalog.All.Select(e =>
                    $"{e.Name} {e.DisplayedMinSeed}-{e.DisplayedMaxSeed}: " +
                    string.Join(", ", e.Conquerors.Select(c => c.Name)))));
                return;
            }
            var tokens = args.ToList();
            string? conquerorText = null;
            if (tokens.Count > 1)
            {
                string last = tokens[^1];
                if ((int.TryParse(last, out int index) && index is >= 1 and <= 3)
                    || TimelessJewelCatalog.All.Any(e => e.Conquerors.Any(c => c.Name.Equals(last, StringComparison.OrdinalIgnoreCase))))
                {
                    conquerorText = last;
                    tokens.RemoveAt(tokens.Count - 1);
                }
            }
            int? seed = null;
            if (tokens.Count > 1 && int.TryParse(tokens[^1], out int parsedSeed))
            {
                seed = parsedSeed;
                tokens.RemoveAt(tokens.Count - 1);
            }
            if (TimelessJewelCatalog.Find(string.Join(' ', tokens)) is not { } entry)
            {
                await player.Commands!.Reply((GmLang.Zh ? $"没有名为 \"{string.Join(' ', tokens)}\" 的永恒珠宝" : $"No timeless jewel \"{string.Join(' ', tokens)}\""));
                return;
            }
            if (seed is int asked && (asked < entry.DisplayedMinSeed || asked > entry.DisplayedMaxSeed
                || entry.DisplayMultiplier > 1 && asked % entry.DisplayMultiplier != 0))
            {
                await player.Commands!.Reply(GmLang.T(() => $"{UniqueNamesZh.Name(entry.Name)} seed is {entry.DisplayedMinSeed}-{entry.DisplayedMaxSeed}", () => $"{UniqueNamesZh.Name(entry.Name)} 的种子范围为 {entry.DisplayedMinSeed}-{entry.DisplayedMaxSeed}") +
                    (entry.DisplayMultiplier > 1 ? GmLang.T(() => $" in steps of {entry.DisplayMultiplier}", () => $"（步长 {entry.DisplayMultiplier}）") : ""));
                return;
            }
            int? conqueror = null;
            if (conquerorText is not null)
            {
                if (TimelessJewelCatalog.FindConqueror(entry, conquerorText) is not { } chosen)
                {
                    await player.Commands!.Reply(GmLang.T(() => $"{UniqueNamesZh.Name(entry.Name)} conqueror is one of ", () => $"{UniqueNamesZh.Name(entry.Name)} 的征服者可选：") +
                        string.Join(GmLang.Zh ? "、" : ", ", entry.Conquerors.Select(c => c.Name)));
                    return;
                }
                conqueror = chosen.Index;
            }
            if (TimelessJewelCatalog.Create(ItemsFor(player), entry.Name, seed, conqueror) is not { } jewel)
            {
                await player.Commands!.Reply(GmLang.T(() => "The timeless jewel data is missing", () => "缺少永恒珠宝数据"));
                return;
            }
            var items = ItemsOf(player);
            if (items.FreeCell(PlayerInventories.MainInventory, 1, 1, ShapeOf) is not { } cell)
            {
                await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足"));
                return;
            }
            var added = items.Put(PlayerInventories.MainInventory, new InventoryItem(items.NewItemId(), cell.X, cell.Y, jewel));
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                items.NextRevision(PlayerInventories.MainInventory), [], [added]), $"0x00bf inventory 1: /timeless {entry.Name}");
            var spec = TimelessJewelCatalog.Read(jewel, ItemsFor(player).Mods);
            await player.Commands!.Reply(GmLang.T(() => $"{UniqueNamesZh.Name(entry.Name)} (seed {spec?.DisplayedSeed}, {spec?.ConquerorName}) added to the inventory", () => $"已将 {UniqueNamesZh.Name(entry.Name)}（种子 {spec?.DisplayedSeed}，{spec?.ConquerorName}）加入背包"));
        })
        .Add("voices", "/voices [1|3|5|7] (dev: the Voices unique Large Cluster Jewel with that many empty passives, into the inventory)", async args =>
        {
            int empty = args.Length > 0 && int.TryParse(args[0], out int value) ? value : 7;
            if (CreateVoices(empty) is not { } jewel)
            {
                await player.Commands!.Reply(GmLang.T(() => "Voices needs 1, 3, 5 or 7 empty passives", () => "Voices 需要 1、3、5 或 7 个空余天赋点"));
                return;
            }
            var items = ItemsOf(player);
            if (items.FreeCell(PlayerInventories.MainInventory, 1, 1, ShapeOf) is not { } cell)
            {
                await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足"));
                return;
            }
            var added = items.Put(PlayerInventories.MainInventory, new InventoryItem(items.NewItemId(), cell.X, cell.Y, jewel));
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                items.NextRevision(PlayerInventories.MainInventory), [], [added]), $"0x00bf inventory 1: /voices {empty}");
            await player.Commands!.Reply(GmLang.T(() => $"Voices ({empty} empty passive(s)) added to the inventory", () => $"已将 {UniqueNamesZh.Name("Voices")}（{empty} 个空余天赋点）加入背包"));
        })
        .Add("cluster_jewel", "/cluster_jewel <small|medium|large> [passives] [sockets] [theme] [mod ...] (dev: a non-unique cluster jewel into the inventory. theme: its name with underscores, e.g. fire_damage, or none; without one it gets one of its size's. mod: Mods Ids of its affixes, e.g. a notable's. Defaults: 3/4/8 passives and 0/1/2 sockets)", async args =>
        {
            int size = args.Length > 0 ? args[0].ToLowerInvariant() switch
            {
                "small" => 0,
                "medium" => 1,
                "large" => 2,
                _ => -1,
            } : -1;
            if (size < 0) throw new ArgumentException(GmLang.T(() => "small, medium or large", () => "small、medium 或 large"));
            int passives = args.Length > 1 && int.TryParse(args[1], out int p) ? p : size switch { 2 => 8, 1 => 4, _ => 3 };
            int sockets = args.Length > 2 && int.TryParse(args[1], out _) && int.TryParse(args[2], out int s) ? s : size switch { 2 => 2, 1 => 1, _ => 0 };
            // The numbers may be left out: every word that is not one is a theme or a mod.
            int numbers = args.Skip(1).TakeWhile(a => int.TryParse(a, out _)).Take(2).Count();
            if (CreateClusterJewel(size, passives, sockets, args.Skip(1 + numbers), out string? why) is not { } jewel)
            {
                await player.Commands!.Reply(why ?? GmLang.T(() => "The cluster jewel data is missing", () => "缺少星团珠宝数据"));
                return;
            }
            var items = ItemsOf(player);
            if (items.FreeCell(PlayerInventories.MainInventory, 1, 1, ShapeOf) is not { } cell)
            {
                await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足"));
                return;
            }
            var added = items.Put(PlayerInventories.MainInventory, new InventoryItem(items.NewItemId(), cell.X, cell.Y, jewel));
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                items.NextRevision(PlayerInventories.MainInventory), [], [added]), $"0x00bf inventory 1: /cluster_jewel {size} {passives} {sockets}");
            string themeName = ItemsFor(player).ByHash(jewel.TypeHash) is { } made && ClusterJewels.ThemeOf(made, jewel) is { } theme ? theme.Name : GmLang.T(() => "no theme", () => "没有主题");
            static string sizeName(string raw) => raw.ToLowerInvariant() switch { "small" => "小型", "medium" => "中型", "large" => "大型", _ => raw };
            await player.Commands!.Reply(GmLang.T(() => $"Cluster jewel ({args[0]}, {themeName}, {passives} passive(s), {sockets} socket(s)) added to the inventory", () => $"已将星团珠宝（{sizeName(args[0])}，{PassiveNamesZh.Name(themeName)}，{passives} 点天赋，{sockets} 个插槽）加入背包"));
        })
        .Add("corrupt", "/corrupt (dev: marks the held item corrupted, e.g. to make a corrupted magic jewel)", async _ =>
        {
            var items = ItemsOf(player);
            if (items.Items(PlayerInventories.Cursor) is not [var held, ..]) { await player.Commands!.Reply(GmLang.T(() => "Hold an item first", () => "请先拿起一件物品")); return; }
            if (items.Change(PlayerInventories.Cursor, held.Id, it => it with { Corrupted = true }) is not { } changed) return;
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.Cursor),
                items.NextRevision(PlayerInventories.Cursor), [held.Id], [changed]), "0x00bf cursor: corrupted");
            await player.Commands!.Reply(GmLang.T(() => "Corrupted", () => "已腐化"));
        })
        .Add("gem", "/gem <name> [level] [quality] (a gem into the inventory at that level and quality, e.g. /gem Fireball 20 20, /gem Ice Nova of Frostbolts, /gem Vaal Fireball 5)", async args =>        {
            // The trailing numbers: the level, then the quality.
            var numbers = new List<int>();
            while (args.Length > 1 && numbers.Count < 2 && int.TryParse(args[^1], out int n)) { numbers.Insert(0, n); args = args[..^1]; }
            if (args.Length == 0) throw new ArgumentException(GmLang.T(() => "which gem?", () => "请指定宝石。"));
            if (ItemsFor(player).Error is { } error) { await player.Commands!.Reply(error); return; }
            string query = string.Join(' ', args);
            if (ItemsFor(player).FindGem(query) is not var (type, variant) || ItemsFor(player).Gem(type) is not { } gem) { await player.Commands!.Reply(GmLang.T(() => $"No gem \"{query}\"", () => $"没有名为 \"{query}\" 的宝石")); return; }
            if (!CanCreateStandalone(type))
            {
                await player.Commands!.Reply(Unsupported(variant.Name, type));
                return;
            }
            int level = numbers.Count > 0 ? numbers[0] : 1, quality = numbers.Count > 1 ? numbers[1] : 0;
            // Corruption (one level over the cap, quality up to 23%) is not modelled yet: the uncorrupted limits.
            if (level < 1 || level > gem.MaxLevel) { await player.Commands!.Reply(GmLang.T(() => $"{ItemNamesZh.Name(variant.Name)} has levels 1 to {gem.MaxLevel}", () => $"{ItemNamesZh.Name(variant.Name)} 的等级范围为 1 到 {gem.MaxLevel}")); return; }
            if (quality is < 0 or > 20) { await player.Commands!.Reply(GmLang.T(() => "Quality is 0 to 20", () => "品质范围为 0 到 20")); return; }
            var items = ItemsOf(player);
            if (items.FreeCell(PlayerInventories.MainInventory, type.Width, type.Height, ShapeOf) is not { } cell) { await player.Commands!.Reply(GmLang.T(() => "No room in the inventory", () => "背包空间不足")); return; }
            var created = ItemCatalog.Create(type) with { GemExperience = gem.ExperienceFor(level), GemVariant = variant.Index, Quality = (byte)quality };
            var added = items.Put(PlayerInventories.MainInventory, new InventoryItem(items.NewItemId(), cell.X, cell.Y, created));
            await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                items.NextRevision(PlayerInventories.MainInventory), [], [added]),
                $"0x00bf inventory 1: /gem {variant.Name} (variant {variant.Index}) level {level}, {quality}% quality, experience {created.GemExperience}");
        }, "gem")
        .Add("gem_xp", "/gem_xp <amount|near> (dev: set the experience of every gem in the inventory and the sockets; near = one below the next level's threshold)", async args =>
        {
            if (args.Length != 1) throw new ArgumentException(GmLang.T(() => "an amount, or near", () => "需要数量，或 near"));
            bool near = args[0].Equals("near", StringComparison.OrdinalIgnoreCase);
            int amount = near ? 0 : int.Parse(args[0]);
            var items = ItemsOf(player);
            int Set(Item gem, ItemCatalog.GemType type)
            {
                int level = ItemsFor(player).GemLevel(gem);
                int max = Math.Min(SkillsFor(player).MaxLevelAt(type.Variant(gem.GemVariant).Effect, player.Pools.Level), type.MaxLevel);
                return near ? (level < max ? type.ExperienceFor(level + 1) - 1 : gem.GemExperience) : amount;
            }
            var changed = new List<(byte Row, InventoryItem Item)>();
            foreach (var held in items.Items(PlayerInventories.MainInventory))
                if (ItemsFor(player).ByHash(held.Item.TypeHash) is { } baseType && ItemsFor(player).Gem(baseType) is { } type)
                    if (items.Change(PlayerInventories.MainInventory, held.Id, it => it with { GemExperience = Set(it, type) }) is { } after)
                        changed.Add((PlayerInventories.MainInventory, after));
            foreach (var (row, item, _) in items.ChangeSocketedGems((_, gem) =>
                ItemsFor(player).ByHash(gem.TypeHash) is { } baseType && ItemsFor(player).Gem(baseType) is { } type ? gem with { GemExperience = Set(gem, type) } : null))
                changed.Add((row, item));
            if (changed.Count == 0) { await player.Commands!.Reply(GmLang.T(() => "No gem to change", () => "没有可更改的宝石")); return; }
            foreach (var row in changed.GroupBy(c => c.Row))
                await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(row.Key), items.NextRevision(row.Key),
                    [.. row.Select(c => c.Item.Id)], [.. row.Select(c => c.Item)]),
                    $"0x00bf inventory {row.Key}: /gem_xp {(near ? "near" : amount.ToString())} ({string.Join(", ", row.Select(c => $"{c.Item.Id:x} exp {c.Item.Item.GemExperience}"))})");
        })
        .Add("map_portal", "/map_portal [type 1-4] [created 0|1] [open after ms, -1 never] [model 0-2] (dev: one MultiplexPortal next to you, listed in the map device's 0x8f)", async args =>
        {
            if (args.Length > 3) player.MapPortalStyle = byte.Parse(args[3]);
            byte type = args.Length > 0 ? byte.Parse(args[0]) : MapPortalObject.MapDevicePortal;
            byte created = args.Length > 1 ? byte.Parse(args[1]) : (byte)1;
            int openMs = args.Length > 2 ? int.Parse(args[2]) : -1;
            var (x, y) = player.SpawnNear(player.Walk.Position(player.Clock.Elapsed.TotalSeconds));
            uint id = player.NextObjectId++;
            await Send(player, InstanceEntities.CreateObject(id, InstanceEntities.ObjectTypeHash(MapPortalObject.MetadataPath),
                new MapPortalObject(x, y, 0, type, created, Rotation: player.PortalRotationRadians).Blob()),
                $"0x02bb create test portal 0x{id:x} type {type}, transitionable {created}, at ({x}, {y})");
            await Send(player, InstanceProtocol.EnterWakeZone(id), null);
            lock (player.MapPortals) player.MapPortals[id] = (x, y, -1);
            if (openMs >= 0) OpenMapPortalLater(player, id, openMs);
            uint deviceId;
            lock (player.HideoutDoodads) deviceId = player.HideoutDoodads.Keys.FirstOrDefault();
            if (deviceId != 0) SendMapPortalsLater(player, deviceId, MapDevice.OpenOf(CharacterName(player))?.Area.Hash16 ?? player.Layout.Hash, MapPortalListMs);
            // "created" is a 0/1 flag, not a time: a flag label keeps the Chinese line from reading as a timestamp.
            await player.Commands!.Reply(GmLang.T(() => $"Portal 0x{id:x}: type {type}, created {created}, ", () => $"传送门 0x{id:x}：类型 {type}，创建标志={created}，") + (openMs >= 0 ? GmLang.T(() => $"opens after {openMs} ms", () => $"{openMs} 毫秒后开启") : GmLang.T(() => "not opened", () => "未开启")));
        })
        .Add("cosmetic", "/cosmetic [portal [name, number or part of a name] | list [filter] | off] (the portal cosmetic: the shop effect replaces the base portal visual)", async args =>
        {
            if (args.Length == 0)
            {
                await player.Commands!.Reply(GmLang.T(() => $"{Cosmetics.Portals.Count} portal effects. ", () => $"{Cosmetics.Portals.Count} 个传送门特效。") +
                    GmLang.T(() => "/cosmetic list <part of a name> lists the ones that have it, /cosmetic portal <number or name> applies one.", () => "/cosmetic list <名称片段> 列出包含该片段的特效，/cosmetic portal <编号或名称> 应用一个特效。"));
                return;
            }
            string what = args[0].ToLowerInvariant();
            if (what is not ("list" or "portal" or "off")) throw new ArgumentException(GmLang.T(() => "list, portal or off", () => "list、portal 或 off"));
            if (what == "off")
            {
                player.Character.CosmeticPortalVariation = 0;
                CharacterSaves.SetPortalCosmetic(CharacterName(player), 0);
                bool back = await ResendMapPortals(player);
                await player.Commands!.Reply(back
                    ? GmLang.T(() => "Portal cosmetic off: the open portals are back to the base effect.", () => "传送门外观已关闭：已开启的传送门恢复为基础特效。")
                    : GmLang.T(() => "Portal cosmetic off: the next portal uses the base effect.", () => "传送门外观已关闭：下一个传送门将使用基础特效。"));
                return;
            }
            string filter = string.Join(' ', args.Skip(1).Where(a => !a.Equals("portal", StringComparison.OrdinalIgnoreCase)));
            if (what == "list")
            {
                var shown = filter.Length == 0 ? Cosmetics.Portals : CosmeticCatalog.Matches(Cosmetics.Portals, filter);
                await player.Commands!.Reply(shown.Count == 0
                    ? Cosmetics.Portals.Count == 0 ? GmLang.T(() => "No portal effects: data/tables is missing.", () => "没有传送门特效：缺少 data/tables。") : GmLang.T(() => $"No portal effects match \"{filter}\".", () => $"没有匹配 \"{filter}\" 的传送门特效。")
                    : (GmLang.Zh
                        ? $"{shown.Count} 个传送门特效：" + string.Join("、", shown.Take(12).Select(c => c.ToString())) + (shown.Count > 12 ? " ……" : "")
                        : $"{shown.Count} portal effects: " + string.Join(", ", shown.Take(12).Select(c => c.ToString())) + (shown.Count > 12 ? ", ..." : "")));
                return;
            }
            if (filter.Length == 0)
            {
                // Nothing named: the first page of the list, so the numbers that pick one are right there.
                await player.Commands!.Reply((GmLang.Zh ? $"{Cosmetics.Portals.Count} 个传送门特效：" : $"{Cosmetics.Portals.Count} portal effects: ") + string.Join(GmLang.Zh ? "、" : ", ", Cosmetics.Portals.Take(12)) +
                    (Cosmetics.Portals.Count > 12 ? (GmLang.Zh ? "……" : ", ...") : "") + GmLang.T(() => " — use a number, a name or a piece of one.", () => " —— 可使用编号、名称或其一部分。"));
                return;
            }
            var matches = CosmeticCatalog.Matches(Cosmetics.Portals, filter);
            if (matches.Count == 0) throw new ArgumentException(GmLang.T(() => $"no portal effect matches \"{filter}\" (try /cosmetic list {filter})", () => $"没有匹配 \"{filter}\" 的传送门特效（试试 /cosmetic list {filter}）"));
            if (matches.Count > 1)
            {
                // Several contain what was typed: name them with the numbers that pick one, rather than guessing which was
                // meant. The next /cosmetic with one of the numbers (or a longer fragment) applies it.
                await player.Commands!.Reply(GmLang.T(() => $"{matches.Count} portal effects match \"{filter}\": ", () => $"{matches.Count} 个传送门特效匹配 \"{filter}\"：") +
                    string.Join(GmLang.Zh ? "、" : ", ", matches.Take(12).Select(c => c.ToString())) + (matches.Count > 12 ? (GmLang.Zh ? "……" : ", ...") : "") +
                    GmLang.T(() => ". Add more of the name, or use one of the numbers.", () => "。请补充更多名称，或使用其中一个编号。"));
                return;
            }
            var cosmetic = matches[0];
            // A portal cosmetic is the portal's own variation (+0x26 of its 0x008f entry), not a second object: the client
            // swaps the base portal effect for the shop one.
            player.Character.CosmeticPortalVariation = (ushort)cosmetic.Index;
            CharacterSaves.SetPortalCosmetic(CharacterName(player), player.Character.CosmeticPortalVariation);   // survives a relog
            bool applied = await ResendMapPortals(player);
            await player.Commands!.Reply(GmLang.T(() => $"portal: {ItemNamesZh.Name(cosmetic.Name)} (variation {cosmetic.Index})", () => $"传送门：{ItemNamesZh.Name(cosmetic.Name)}（变体 {cosmetic.Index}）") +
                (applied ? GmLang.T(() => ", applied to the open portals", () => "，已应用于当前传送门") : GmLang.T(() => ", the next portal uses it", () => "，下一个传送门将使用它")));
        })
        .Add("portal_rotation", "/portal_rotation <degrees> (dev: turn the map portals around the vertical axis; rebuilds the ones standing)", async args =>
        {
            if (args.Length != 1) throw new ArgumentException(GmLang.T(() => "degrees", () => "角度"));
            player.PortalRotationDegrees = FiniteNumber(args[0]) % 360;
            int rebuilt = await RebuildMapPortals(player);
            await player.Commands!.Reply(rebuilt == 0
                ? GmLang.T(() => $"Map portals will be created at {player.PortalRotationDegrees:0.#}°.", () => $"地图传送门将按 {player.PortalRotationDegrees:0.#}° 创建。")
                : GmLang.T(() => $"{rebuilt} map portal(s) rebuilt at {player.PortalRotationDegrees:0.#}°.", () => $"已按 {player.PortalRotationDegrees:0.#}° 重建 {rebuilt} 个地图传送门。"));
        })
        .Add("item_mod", "/item_mod [implicit|explicit|enchant|scourge|hidden] <Mods row, Id or part of it> [values…] | /item_mod set [section] <mod> [values…] | /item_mod remove [section] <mod> | /item_mod clear [section] (the held item; missing values are rolled)", async args =>
        {
            if (args.Length == 0 || args.Length == 1 && ParseSection(args[0]) != null) throw new ArgumentException(GmLang.T(() => "which mod?", () => "请指定词缀。"));
            ModSection? section = null;
            if (args[0].Equals("set", StringComparison.OrdinalIgnoreCase))
            {
                args = args[1..];
                if (args.Length == 0 || args.Length == 1 && ParseSection(args[0]) != null) throw new ArgumentException(GmLang.T(() => "which mod?", () => "请指定词缀。"));
                ModSection? setSection = null;
                if (args.Length > 1 && ParseSection(args[0]) is { } parsed) { setSection = parsed; args = args[1..]; }
                if (ItemsFor(player).Mods.Find(args[0]) is not { } setMod) { await player.Commands!.Reply(GmLang.T(() => $"No mod \"{args[0]}\" in Mods.dat", () => $"Mods.dat 中没有词缀 \"{args[0]}\"")); return; }
                if (ItemsOf(player).Items(PlayerInventories.Cursor) is not [var held, ..]) { await player.Commands!.Reply(GmLang.T(() => "Hold an item first", () => "请先拿起一件物品")); return; }
                var setValues = args[1..].Select(int.Parse).ToList();
                var replacement = setMod.With(setSection ?? setMod.DefaultSection, setValues, Random.Shared);
                int existing = held.Item.Mods.Select((m, index) => (m, index))
                    .Where(p => p.m.Hash == replacement.Hash && (setSection is null || p.m.Section == setSection))
                    .Select(p => p.index).DefaultIfEmpty(-1).First();
                if (existing < 0) { await player.Commands!.Reply(GmLang.T(() => $"The held item has no {setMod.Id}; use /item_mod to add it", () => $"手中的物品没有 {setMod.Id}；请先用 /item_mod 添加")); return; }
                var targetSection = held.Item.Mods[existing].Section;
                replacement = replacement with { Section = targetSection };
                string setEn = $"set {ItemsFor(player).Mods.Describe(replacement)}";
                await ChangeHeldItem(player, i =>
                {
                    var mods = i.Mods.ToList();
                    int index = mods.FindIndex(m => m.Hash == replacement.Hash && m.Section == targetSection);
                    if (index >= 0) mods[index] = replacement;
                    return i with { Mods = mods };
                }, setEn, localizedReply: GmLang.Zh ? $"已设置为 {ItemsFor(player).Mods.Describe(replacement)}" : null);
                return;
            }
            if (args[0].Equals("remove", StringComparison.OrdinalIgnoreCase))
            {
                args = args[1..];
                if (args.Length == 0 || args.Length == 1 && ParseSection(args[0]) != null) throw new ArgumentException(GmLang.T(() => "which mod?", () => "请指定词缀。"));
                ModSection? removeSection = null;
                if (args.Length > 1 && ParseSection(args[0]) is { } parsed) { removeSection = parsed; args = args[1..]; }
                if (ItemsFor(player).Mods.Find(args[0]) is not { } removeMod) { await player.Commands!.Reply(GmLang.T(() => $"No mod \"{args[0]}\" in Mods.dat", () => $"Mods.dat 中没有词缀 \"{args[0]}\"")); return; }
                if (ItemsOf(player).Items(PlayerInventories.Cursor) is not [var held, ..]) { await player.Commands!.Reply(GmLang.T(() => "Hold an item first", () => "请先拿起一件物品")); return; }
                if (!ItemModEdits.Contains(held.Item, removeMod.Hash, removeSection)) { await player.Commands!.Reply(GmLang.T(() => $"The held item has no {removeMod.Id}", () => $"手中的物品没有 {removeMod.Id}")); return; }
                var removed = held.Item.Mods.First(m => m.Hash == removeMod.Hash && (removeSection is null || m.Section == removeSection));
                await ChangeHeldItem(player,
                    i => ItemModEdits.Remove(i, removeMod.Hash, removeSection),
                    $"removed {ItemsFor(player).Mods.Describe(removed)}",
                    localizedReply: GmLang.Zh ? $"已移除 {ItemsFor(player).Mods.Describe(removed)}" : null);
                return;
            }
            if (args.Length > 1 && ParseSection(args[0]) is { } s) { section = s; args = args[1..]; }
            if (args[0].Equals("clear", StringComparison.OrdinalIgnoreCase))
            {
                if (args.Length > 2 || args.Length == 2 && (section != null || ParseSection(args[1]) == null))
                    throw new ArgumentException(GmLang.T(() => "expected one known mod section", () => "需要一个已知的词缀区段"));
                var only = args.Length > 1 ? ParseSection(args[1]) : section;
                await ChangeHeldItem(player, i => i with { Mods = [.. i.Mods.Where(m => only is { } o && m.Section != o)] },
                    $"mods cleared{(only is { } o ? $" ({o})" : "")}",
                    localizedReply: GmLang.Zh ? $"词缀已清除{(only is { } oz ? $"（{oz}）" : "")}" : null);
                return;
            }
            if (ItemsFor(player).Mods.Find(args[0]) is not { } mod) { await player.Commands!.Reply(GmLang.T(() => $"No mod \"{args[0]}\" in Mods.dat", () => $"Mods.dat 中没有词缀 \"{args[0]}\"")); return; }
            var values = args[1..].Select(int.Parse).ToList();
            var added = mod.With(section ?? mod.DefaultSection, values, Random.Shared);
            string addedText = ItemsFor(player).Mods.Describe(added);
            await ChangeHeldItem(player, i => i with { Mods = [.. i.Mods, added] }, $"+ {addedText}",
                localizedReply: GmLang.Zh ? $"已添加词缀 + {addedText}" : null);
        })
        .Add("roll", "/roll <magic|rare> [item level] (new affixes and name for the held item)", async args =>
        {
            if (args.Length == 0 || !Enum.TryParse<ItemRarity>(args[0], true, out var rarity) || rarity is not (ItemRarity.Magic or ItemRarity.Rare))
                throw new ArgumentException(GmLang.T(() => "magic or rare", () => "magic 或 rare"));
            byte? level = args.Length > 1 ? byte.Parse(args[1]) : null;
            await ChangeHeldItem(player, i => RollsFor(player).Roll(level is byte l ? i with { ItemLevel = l } : i, rarity, Random.Shared),
                $"rolled {rarity}",
                localizedReply: GmLang.Zh ? $"已重掷（{RarityName(rarity, true)}）" : null);
        })
        .Add("item_max", "/item_max (the held item as well rolled as it can be: every implicit and explicit value at the top of its range, a magic or rare item's affixes at their best tier for its item level, the top base defence roll on armour; a value that picks something, as a Timeless Jewel's seed, stays)", async _ =>
            await ChangeHeldItem(player, i => MaxRolled(player, i), "as well rolled as it can be", localizedReply: GmLang.Zh ? "词缀数值已取满" : null))
        .Add("item_mods", "/item_mods (the held item's rarity and mods)", async args =>
        {
            if (ItemsOf(player).Items(PlayerInventories.Cursor) is not [var held, ..]) { await player.Commands!.Reply(GmLang.T(() => "Hold an item first", () => "请先拿起一件物品")); return; }
            bool zh = GmLang.Zh;
            string rarityName = RarityName(held.Item.Rarity, zh);
            await player.Commands!.Reply($"{(held.Item.NameWords.Count > 0 ? RollsFor(player).NameOf(held.Item.NameWords) + (zh ? "，" : ", ") : "")}" +
                (zh
                    ? $"{ItemsFor(player).ByHash(held.Item.TypeHash)?.Name} 物品等级 {held.Item.ItemLevel}，{rarityName}"
                    : $"{ItemsFor(player).ByHash(held.Item.TypeHash)?.Name} ilvl {held.Item.ItemLevel}, {rarityName}") +
                (held.Item.Identified ? (zh ? "：" : ": ") : (zh ? "，未鉴定：" : ", unidentified: ")) +
                (held.Item.Mods.Count == 0 ? (zh ? "没有词缀" : "no mods") : string.Join(zh ? "；" : "; ", held.Item.Mods.Select(ItemsFor(player).Mods.Describe))));
        })
        .Add("base_defence", "/base_defence [0 to 31] (show or set the held armour's shared defence base roll)", async args =>
        {
            if (ItemsOf(player).Items(PlayerInventories.Cursor) is not [var held, ..])
            { await player.Commands!.Reply(GmLang.T(() => "Hold an armour item first", () => "请先拿起一件护甲")); return; }
            if (!held.Item.Components.Contains("Armour"))
            { await player.Commands!.Reply(GmLang.T(() => "The held item has no Armour component", () => "手中的物品没有护甲组件")); return; }
            if (args.Length == 0)
            { await player.Commands!.Reply(GmLang.T(() => $"Defence base roll: {held.Item.DefenceBaseRoll} (ordinary range 0 to 31)", () => $"防御基底掷值：{held.Item.DefenceBaseRoll}（普通范围 0 到 31）")); return; }
            if (args.Length != 1 || !byte.TryParse(args[0], out byte roll) || roll > Item.MaximumDefenceBaseRoll)
                throw new ArgumentException(GmLang.T(() => "defence base roll 0 to 31", () => "防御基底掷值 0 到 31"));
            await ChangeHeldItem(player, i => i with { DefenceBaseRoll = roll },
                $"defence base roll {roll} / {Item.MaximumDefenceBaseRoll}",
                "Armour", GmLang.Zh ? $"防御基底掷值 {roll} / {Item.MaximumDefenceBaseRoll}" : null);
        })
        .Add("item_state", "/item_state [corrupted|mirrored|split|synthesised|shaper|elder|crusader|redeemer|hunter|warlord|clear …] (switches them on the held item; without a state, shows them)", async args =>
        {
            if (ItemsOf(player).Items(PlayerInventories.Cursor) is not [var held, ..]) { await player.Commands!.Reply(GmLang.T(() => "Hold an item first", () => "请先拿起一件物品")); return; }
            if (args.Length == 0)
            {
                bool zhState = GmLang.Zh;
                await player.Commands!.Reply(zhState ? DescribeItemStates(held.Item, true) : ItemStates.Describe(held.Item));
                return;
            }
            var result = args.Aggregate(held.Item, (item, state) => ItemStates.Toggle(item, state) ?? throw new ArgumentException((GmLang.Zh ? $"没有状态 {state}" : $"no state {state}")));
            await ChangeHeldItem(player, i => args.Aggregate(i, (item, state) => ItemStates.Toggle(item, state)!),
                ItemStates.Describe(result), args.Any(ItemStates.NeedsMods) ? "Mods" : "Base",
                localizedReply: GmLang.Zh ? DescribeItemStates(result, true) : null);
        })
        .Add("rarity", "/rarity <normal|magic|rare|unique> [unid] (the held item)", async args =>
        {
            if (args.Length == 0 || !Enum.TryParse<ItemRarity>(args[0], true, out var rarity)) throw new ArgumentException(GmLang.T(() => "normal, magic, rare or unique", () => "normal、magic、rare 或 unique"));
            bool identified = !args.Skip(1).Any(a => a.StartsWith("unid", StringComparison.OrdinalIgnoreCase));
            await ChangeHeldItem(player, i => i with { Rarity = rarity, Identified = identified },
                $"{rarity}{(identified ? "" : ", unidentified")}",
                localizedReply: GmLang.Zh ? $"{RarityName(rarity, true)}{(identified ? "" : "（未鉴定）")}" : null);
        })
        .Add("sockets", "/sockets [colours] (the held item's sockets: R G B W, linked within a word, e.g. /sockets RRGBBB a 6-link, /sockets RRG B a 3-link and a single; without colours, shows them; Game_SOCKET_CAPACITY=1..6 lets any socketable base take that many, e.g. a 6-link wand)", async args =>
        {
            if (ItemsOf(player).Items(PlayerInventories.Cursor) is not [var held, ..]) { await player.Commands!.Reply(GmLang.T(() => "Hold an item first", () => "请先拿起一件物品")); return; }
            if (args.Length == 0) { await player.Commands!.Reply((GmLang.Zh ? $"插槽：{SocketLayout.Describe(held.Item)}" : $"sockets: {SocketLayout.Describe(held.Item)}")); return; }
            if (ItemsFor(player).ByHash(held.Item.TypeHash) is not { } type) { await player.Commands!.Reply(GmLang.T(() => "Unknown item type", () => "未知的物品类型")); return; }
            if (SocketLayout.Parse(args, out string? error) is not var (colours, links)) throw new ArgumentException(error);
            int capacity = SocketLayout.CapacityOverride;
            if (SocketLayout.Apply(held.Item, type, colours, links, out error, capacity) is not { } result) { await player.Commands!.Reply(error!); return; }
            await ChangeHeldItem(player, i => SocketLayout.Apply(i, type, colours, links, out _, capacity) ?? i,
                $"sockets: {SocketLayout.Describe(result)}",
                "Sockets", GmLang.Zh ? $"插槽：{SocketLayout.Describe(result)}" : null);
        })
        .Add("set_level", "/set_level <1 to 100> (saved to the account; the level's experience and stats are sent at once)", async args =>
        {
            if (args.Length == 0 || !int.TryParse(args[0], out int level) || level is < 1 or > 100) throw new ArgumentException(GmLang.T(() => "level 1 to 100", () => "等级 1 到 100"));
            await SetLevel(player, level);
            var r = await SynchronizeAccountLevel(player);
            if (!r.Ok) await player.Commands!.Reply(GmLang.T(() => $"Level saved locally; account update failed: {r.Error}", () => $"等级已在本地保存；账号更新失败：{r.Error}"));
        })
        .Add("add_xp", "/add_xp <amount> (experience as from a kill: levels up, saved)", async args =>
        {
            if (args.Length == 0 || !uint.TryParse(args[0], out uint xp) || xp == 0) throw new ArgumentException(GmLang.T(() => "an amount of experience", () => "需要经验数量"));
            await GainExperience(player, xp, "/add_xp");
        })
        .Add("ascendancy", "/ascendancy [normal|phrecia] [name] (list or choose an available ascendancy)", async args =>
        {
            byte baseClass = (byte)Skills.ClassFor(player.Character.ClassRow).IntegerId;
            var choices = Ascendancies.Choices(baseClass).Where(c => AscendancyPolicies.Available(player, c.Identity)).ToArray();
            if (choices.Length == 0) throw new ArgumentException(GmLang.T(() => "ascendancy data is missing; run scripts/dev/extract-data.ps1", () => "缺少升华数据；请运行 scripts/dev/extract-data.ps1"));
            if (args.Length == 0)
            {
                var current = Game.AscendancyRules.Validate(baseClass, player.Character.MainAscendancy);
                int spent = Game.AscendancyRules.SpentPoints(baseClass, player.Character.MainAscendancy);
                await player.Commands!.Reply(GmLang.T(() => $"Main ascendancy - {current?.Name ?? "none"}. Ascendancy points {spent}/{player.Character.MainAscendancy.EarnedPoints}.\n", () => $"主升华 - {current?.Name ?? "无"}。升华点 {spent}/{player.Character.MainAscendancy.EarnedPoints}。\n") +
                    string.Join("\n", choices.Select(c => $"/ascendancy {c.Identity.Family.Name().ToLowerInvariant()} {c.Name}")));
                return;
            }
            bool hasFamily = AscendancyFamilies.TryNamed(args[0], out var family);
            string name = string.Join(' ', hasFamily ? args[1..] : args);
            var matching = choices.Where(c => (!hasFamily || c.Identity.Family == family) &&
                (c.Name.Equals(name, StringComparison.OrdinalIgnoreCase) || c.Identity.Id.Equals(name, StringComparison.OrdinalIgnoreCase))).ToArray();
            if (matching.Length != 1) throw new ArgumentException(GmLang.T(() => "choose one name from /ascendancy, including its normal/phrecia family when needed", () => "请从 /ascendancy 中选择一个名称，必要时带上其 normal/phrecia 系列"));
            var chosen = matching[0];
            AscendancyClientCompatibility.RequirePlayable(player, chosen.Identity);
            if (player.Character.MainAscendancy.Selection == chosen.Identity)
            {
                await player.Commands!.Reply(GmLang.T(() => $"{ItemNamesZh.Name(chosen.Name)} is already your main ascendancy.", () => $"{ItemNamesZh.Name(chosen.Name)} 已是你的主升华。"));
                return;
            }
            Game.SelectMainAscendancy(player, chosen);
            await player.Commands!.Reply(GmLang.T(() => $"Main ascendancy selected - {ItemNamesZh.Name(chosen.Name)}. Reloading the area to show its tree.", () => $"已选择主升华 —— {ItemNamesZh.Name(chosen.Name)}。正在重新载入区域以显示其天赋树。"));
            await ChangeArea(player, new PendingTransfer(player.Layout.Hash, 0, false), $"ascendancy {chosen.Name}");
        })
        .Add("ascendancy_points", "/ascendancy_points <normal|cruel|merciless|eternal|all> (dev: grant each Labyrinth's two ascendancy points once)", async args =>
        {
            if (args.Length != 1) throw new ArgumentException(GmLang.T(() => "a Labyrinth tier or all", () => "迷宫层级或 all"));
            string tier = args[0].ToLowerInvariant();
            int earned = await Game.AwardAscendancyPoints(player, tier == "all" ? global::AscendancyRules.AwardKeys : [tier]);
            await player.Commands!.Reply(GmLang.T(() => $"Ascendancy points earned - {earned}; each tier can be earned once.", () => $"已获得升华点数 —— {earned}；每一阶只能获得一次。"));
        })
        .Add("reset_ascendancy", "/reset_ascendancy (refund all ascendancy nodes; five refund points per node/effect, choice shells are free)", async _ =>
        {
            if (player.Character.MainAscendancy.Allocated.Count == 0) { await player.Commands!.Reply(GmLang.T(() => "No ascendancy passives allocated.", () => "尚未分配任何升华天赋。")); return; }
            var error = await ChangePassives(player, player.Character.MainAscendancy.Allocated.ToArray(), false, "/reset_ascendancy", refundPoints: true);
            await player.Commands!.Reply(error ?? GmLang.T(() => "Ascendancy passives refunded; you can choose another main ascendancy.", () => "已退还升华天赋点；你可以选择另一个主升华。"));
        })
        .Add("descendancy", "/descendancy [name|none|open [row|name]|refund <node|all>] (dev: the second ascendancy layer 0x33's spare byte selects: Affliction's Wildwood specialisations and the 3.29 Bloodline classes; open shows the client's Descendancy class selector)", async args =>
        {
            if (Game.Descendancies.Rows.Count <= 1) throw new ArgumentException(GmLang.T(() => "Descendancy data is missing; run scripts/dev/extract-data.ps1", () => "缺少 Descendancy 数据；请运行 scripts/dev/extract-data.ps1"));
            // One Azmeri class at a time: a class flag left from an earlier selection keeps that Wildwood row unlocked
            // for the game's own selector after the character has moved on. The point flags stay, as earned progress.
            async Task ClearAzmeriClass(byte keep)
            {
                string[] stale = [.. new byte[] { 1, 2, 3 }.Where(r => r != keep)
                    .Select(r => DescendancyCatalog.UnlockFlag(r)).OfType<string>().Where(player.Character.HasQuestFlag)];
                if (stale.Length > 0) await SetQuestFlags(player, stale, on: false);
            }
            if (args.Length == 0)
            {
                var current = Game.Descendancies.Rows.FirstOrDefault(r => r.Index == player.Character.DescendancyRow);
                await player.Commands!.Reply(GmLang.T(() => $"Descendancy - {(current is { Index: > 0 } ? current.Name : "none")}.\n", () => $"Descendancy - {(current is { Index: > 0 } ? current.Name : "无")}。\n") +
                    string.Join("\n", Game.Descendancies.Rows.Where(r => r.Index != 0).Select(r => $"/descendancy {r.Id}")));
                return;
            }
            if (args[0].Equals("open", StringComparison.OrdinalIgnoreCase))
            {
                // 0x7b kind 0x4c: the client's Descendancy class selector, with the Descendancy.dat row as its first u32.
                byte descRow = args.Length > 1
                    ? Game.Descendancies.Find(args[1])?.Index ?? byte.Parse(args[1])
                    : player.Character.DescendancyRow;
                if (args.Length > 1 && Game.Descendancies.Rows.All(r => r.Index != descRow))
                    throw new ArgumentException(GmLang.T(() => "no such Descendancy row", () => "没有该 Descendancy 行"));
                if (descRow == 0)
                    throw new ArgumentException(GmLang.T(() => "no Descendancy chosen; pass a row name or number, for example /descendancy open 6", () => "尚未选择 Descendancy；请传入行名或编号，例如 /descendancy open 6"));
                string descName = Game.Descendancies.Rows.FirstOrDefault(r => r.Index == descRow)?.Name ?? "?";
                await player.Commands!.Reply(GmLang.T(() => $"0x7b kind 0x4c row {descRow} ({descName})", () => $"0x7b 类型 0x4c 行 {descRow}（{descName}）"));
                await Game.OpenDescendancySelector(player, descRow);
                return;
            }
            if (args[0].Equals("refund", StringComparison.OrdinalIgnoreCase))
            {
                if (args.Length != 2) throw new ArgumentException(GmLang.T(() => "a node or all", () => "节点或 all"));
                if (player.Character.DescendancyNodes.Count == 0) { await player.Commands!.Reply(GmLang.T(() => "No descendancy nodes are allocated.", () => "尚未分配任何 Descendancy 节点。")); return; }
                ushort[] nodes = !args[1].Equals("all", StringComparison.OrdinalIgnoreCase)
                    ? [ushort.Parse(args[1])]
                    : [.. player.Character.DescendancyNodes];
                foreach (ushort n in nodes)
                    if (!player.Character.DescendancyNodes.Contains(n)) throw new ArgumentException(GmLang.T(() => $"{n} is not an allocated descendancy node", () => $"{n} 不是已分配的 Descendancy 节点"));
                string? refundError = await ChangePassives(player, nodes, allocate: false,
                    "/descendancy refund", refundPoints: true);
                await player.Commands!.Reply(refundError ?? GmLang.T(() => $"Refunded {nodes.Length} descendancy node(s).", () => $"已退还 {nodes.Length} 个 Descendancy 节点。"));
                return;
            }
            if (args[0].Equals("none", StringComparison.OrdinalIgnoreCase))
            {
                Game.SelectDescendancyForDevelopment(player, 0);
                await ClearAzmeriClass(keep: 0);
                await player.Commands!.Reply(GmLang.T(() => "Descendancy cleared. Reloading the area to show the change.", () => "已清除 Descendancy。正在重新载入区域以显示变更。"));
                await ChangeArea(player, new PendingTransfer(player.Layout.Hash, 0, false), "descendancy none");
                return;
            }
            string name = string.Join(' ', args);
            var row = Game.Descendancies.Find(name) ?? throw new ArgumentException(GmLang.T(() => "choose one Id from /descendancy", () => "请从 /descendancy 中选择一个 Id"));
            // Affliction's Wildwood rows keep their own gate in the client: the Azmeri class flag and the four point flags
            // unlock the tree and its eight points (the 3.29 Bloodline rows use the 0x33 byte alone).
            string[] azmeri = row.Index switch
            {
                1 => ["AzmeriAreWarden", "WardenPassivePoints1", "WardenPassivePoints2", "WardenPassivePoints3", "WardenPassivePoints4"],
                2 => ["AzmeriAreVoodooShaman", "ShamanPassivePoints1", "ShamanPassivePoints2", "ShamanPassivePoints3", "ShamanPassivePoints4"],
                3 => ["AzmeriArePrimalist", "PrimalistPassivePoints1", "PrimalistPassivePoints2", "PrimalistPassivePoints3", "PrimalistPassivePoints4"],
                _ => [],
            };
            Game.SelectDescendancyForDevelopment(player, row.Index);
            await ClearAzmeriClass(keep: row.Index);
            if (azmeri.Length > 0) await SetQuestFlags(player, azmeri);
            await player.Commands!.Reply(GmLang.T(() => $"Descendancy selected - {ItemNamesZh.Name(row.Name)} (row {row.Index})", () => $"已选择 Descendancy —— {ItemNamesZh.Name(row.Name)}（行 {row.Index}）") +
                (azmeri.Length > 0 ? GmLang.T(() => " with its Azmeri flags", () => "，含其阿兹莫里旗标") : "") + GmLang.T(() => ". Reloading the area to show its tree.", () => "。正在重新载入区域以显示天赋树。"));
            await ChangeArea(player, new PendingTransfer(player.Layout.Hash, 0, false), $"descendancy {row.Name}");
        })
        .Add("gold", "/gold <amount> (dev: add gold, or take it with a negative amount; the account's, saved)", async args =>
        {
            if (args.Length == 0 || !long.TryParse(args[0], out long delta)) throw new ArgumentException(GmLang.T(() => "an amount of gold (negative takes gold)", () => "金币数量（负数为扣除金币）"));
            uint gold = PersonalStashOf(player).AddGold(delta);
            await Send(player, InstanceEntities.Gold(gold), $"0x02aa gold: {gold} (/gold {delta})");
            await player.Commands!.Reply(GmLang.T(() => $"Gold: {gold}", () => $"金币：{gold}"));
        })
        .Add("add_passive_points", "/add_passive_points <n> (dev: add n extra passive skill points, saved)", async args =>
        {
            if (args.Length == 0 || !int.TryParse(args[0], out int add) || add <= 0) throw new ArgumentException(GmLang.T(() => "a positive number", () => "一个正数"));
            ushort total = Saves.Atomically(() =>
            {
                ushort current = CharacterSaves.Load(CharacterName(player))?.ExtraPassivePoints ?? 0;
                ushort next = (ushort)Math.Min(ushort.MaxValue, (long)current + add);
                CharacterSaves.SetExtraPassivePoints(CharacterName(player), next);
                return next;
            });
            player.Character.ExtraPassivePoints = total;
            await SendPassives(player);
            await player.Commands!.Reply(GmLang.T(() => $"{add} extra passive point(s) added; {total} extra total.", () => $"已增加 {add} 点额外天赋点；额外天赋点总计 {total}。"));
        })
        .Add("add_refund_points", "/add_refund_points <n> (dev: add n refund points, saved)", async args =>
        {
            if (args.Length == 0 || !int.TryParse(args[0], out int add) || add <= 0) throw new ArgumentException(GmLang.T(() => "a positive number", () => "一个正数"));
            ushort total = Saves.Atomically(() =>
            {
                ushort next = (ushort)Math.Min(ushort.MaxValue, (CharacterSaves.Load(CharacterName(player))?.RefundPoints ?? 0) + add);
                CharacterSaves.SetRefundPoints(CharacterName(player), next);
                return next;
            });
            player.Character.RefundPoints = total;
            player.Character.SavedPassiveProgress = new(player.Character.MainAscendancy, player.Character.Passives, player.Character.MasteryEffects, total);
            await SendPassives(player);
            await player.Commands!.Reply(GmLang.T(() => $"{add} refund point(s) added; {total} total.", () => $"已增加 {add} 点天赋重置点；总计 {total}。"));
        })
        .Add("add_passive", "/add_passive <PassiveSkillGraphId> [...] (dev: allocate a connected set of passive nodes)", async args =>
        {
            if (args.Length == 0 || args.Any(a => !ushort.TryParse(a, out _))) throw new ArgumentException(GmLang.T(() => "PassiveSkillGraphId numbers", () => "PassiveSkillGraphId 编号"));
            ushort[] nodes = [.. args.Select(ushort.Parse)];
            string? error = await ChangePassives(player, nodes, allocate: true, "/add_passive");
            await player.Commands!.Reply(error ?? (GmLang.Zh ? $"已分配天赋 {string.Join("、", nodes)}。" : $"Passives {string.Join(", ", nodes)} allocated."));
        })
        .Add("reset_passives", "/reset_passives (refunds every passive, saved)", async _ =>
        {
            var (_, _, nodes, _) = PassiveState(player);
            await ChangePassives(player, nodes, allocate: false, "/reset_passives");
            await player.Commands!.Reply(GmLang.T(() => $"{nodes.Count} passive(s) refunded.", () => $"已退还 {nodes.Count} 点天赋。"));
        })
        .Add("resistances", "/resistances (your uncapped and capped fire/cold/lightning/chaos resistance)", async _ =>
        {
            var p = player.Pools;
            int penalty = ResistancePenalty(player);
            int fire = p.FireResistance + penalty, cold = p.ColdResistance + penalty;
            int lightning = p.LightningResistance + penalty, chaos = p.ChaosResistance + penalty;
            await player.Commands!.Reply(
                (GmLang.Zh ? $"奇塔弗惩罚 {penalty}%。" : $"Kitava penalty {penalty}%. ") +
                (GmLang.Zh ? $"火焰 {fire}%（天赋 {p.FireResistance}%，上限 {p.FireMaxResistance}%，封顶后 {DamageModel.Capped(fire, p.FireMaxResistance)}%），" : $"Fire {fire}% (passives {p.FireResistance}%, max {p.FireMaxResistance}%, capped {DamageModel.Capped(fire, p.FireMaxResistance)}%), ") +
                (GmLang.Zh ? $"冰霜 {cold}%（天赋 {p.ColdResistance}%，上限 {p.ColdMaxResistance}%，封顶后 {DamageModel.Capped(cold, p.ColdMaxResistance)}%），" : $"Cold {cold}% (passives {p.ColdResistance}%, max {p.ColdMaxResistance}%, capped {DamageModel.Capped(cold, p.ColdMaxResistance)}%), ") +
                (GmLang.Zh ? $"闪电 {lightning}%（天赋 {p.LightningResistance}%，上限 {p.LightningMaxResistance}%，封顶后 {DamageModel.Capped(lightning, p.LightningMaxResistance)}%），" : $"Lightning {lightning}% (passives {p.LightningResistance}%, max {p.LightningMaxResistance}%, capped {DamageModel.Capped(lightning, p.LightningMaxResistance)}%), ") +
                (GmLang.Zh ? $"混沌 {chaos}%（天赋 {p.ChaosResistance}%，上限 {p.ChaosMaxResistance}%，封顶后 {DamageModel.Capped(chaos, p.ChaosMaxResistance)}%）。" : $"Chaos {chaos}% (passives {p.ChaosResistance}%, max {p.ChaosMaxResistance}%, capped {DamageModel.Capped(chaos, p.ChaosMaxResistance)}%)."));
        })
        .Add("hit", "/hit <fire|cold|lightning|chaos|physical> <damage> [ranged] [freeze] (dev: incoming enemy test contact through resistances or armour)", async args =>
        {
            if (args.Length < 2) throw new ArgumentException(GmLang.T(() => "a damage type and an amount", () => "伤害类型与数量"));
            if (ParseDamageType(args[0]) is not { } type) throw new ArgumentException(GmLang.T(() => "fire, cold, lightning, chaos or physical", () => "fire、cold、lightning、chaos 或 physical"));
            if (!int.TryParse(args[1], out int amount) || amount <= 0) throw new ArgumentException(GmLang.T(() => "a positive amount", () => "一个正数"));
            if (!TrySyntheticEnemyHit(player, type, amount, false, false, false, out var hit,
                ranged: args.Length > 2 && args[2] == "ranged"))
            {
                await player.Commands!.Reply(player.PlayerLife == 0 ? GmLang.T(() => "You are already dead.", () => "你已经死亡。") : GmLang.T(() => "Enemy test hit rejected while paused or leaving.", () => "暂停或正在离开时，敌方测试命中被拒绝。"));
                return;
            }
            if (args.Contains("freeze"))
            {
                double now = player.Clock.Elapsed.TotalSeconds, before = player.ElementalAilments.ActionFactor(now);
                var stats = CharacterPlayerStats(player);
                player.ElementalAilments.Inflict(PlayerElementalAilments.Kind.Freeze, 100, 1, now,
                    key => stats.GetValueOrDefault(key), player.IncomingHitRandom);
                PlayerAilmentsChangedLocked(player, before, now);
            }
            int dealt = hit.Damage; string mitigation = hit.Mitigation; uint life = hit.Life;
            await SendPlayerEnergyShield(player);
            if (life == 0)
            {
                SetStats(player, player.Id, [(Stat.HideMiniLifeBar, 1)]);
                Note("0x01b3 player hide_mini_life_bar = 1 (dev hit)");
            }
            Note($"0x01b1 player dev {type} hit for {dealt} ({amount} before {mitigation}), life {life}/{player.PlayerMaxLife}");
            if (hit.Mana != hit.ManaBefore)
                await SendPlayerMana(player, $"0x01b1 player mana {hit.Mana} ({(long)hit.Mana - hit.ManaBefore:+0;-0})");
            if (life == 0)
                await PlayerDied(player, $"0x0055 death screen ({player.Character.League ?? "?"} league, dev hit)");
            bool zhHit = GmLang.Zh;
            string hitType = zhHit ? GmCommandsRules.DamageTypeZh(type) : type.ToString();
            string hitMit = zhHit ? GmCommandsRules.MitigationZh(mitigation) : mitigation;
            await player.Commands!.Reply((zhHit
                ? $"{hitType}：{amount} → {dealt}（经 {hitMit} 减免后）；生命 {life}/{player.PlayerMaxLife}"
                : $"{type}: {amount} → {dealt} after {mitigation}; life {life}/{player.PlayerMaxLife}") +
                (hit.Mana != hit.ManaBefore ? GmLang.T(() => $", mana {hit.Mana} ({(long)hit.Mana - hit.ManaBefore:+0;-0})", () => $"，魔力 {hit.Mana}（{(long)hit.Mana - hit.ManaBefore:+0;-0}）") : "") + (GmLang.Zh ? "。" : "."));
        })
        .Add("suppression", "/suppression (Spell Suppression chance, roll and damage reduction)", async _ =>
        {
            var (chance, effect, lucky, unlucky) = Suppression(player);
            double effective = DamageModel.EffectiveSuppressionChance(chance, lucky, unlucky);
            await player.Commands!.Reply((GmLang.Zh ? $"法术压制：{chance}% 几率（上限 {DamageModel.SpellSuppressionChanceCap}%，实际 {effective:0.#}%" : $"Spell Suppression: {chance}% chance (cap {DamageModel.SpellSuppressionChanceCap}%, effective {effective:0.#}%") +
                GmLang.T(() => $"{(lucky ? ", lucky" : "")}{(unlucky ? ", unlucky" : "")}), {effect}% less damage on a suppressed spell hit.", () => $"{(lucky ? "，幸运" : "")}{(unlucky ? "，不幸" : "")}），被压制的法术命中伤害更少 {effect}%。"));
        })
        .Add("suppression_luck", "/suppression_luck <lucky|unlucky|off> (dev: force a lucky/unlucky suppression roll)", async args =>
        {
            string mode = args.Length == 1 ? args[0].ToLowerInvariant() : "";
            bool lucky = mode == "lucky", unlucky = mode == "unlucky";
            if (mode is not ("lucky" or "unlucky" or "off")) throw new ArgumentException(GmLang.T(() => "lucky, unlucky or off", () => "lucky、unlucky 或 off"));
            player.ForceSpellSuppressionLucky = lucky;
            player.ForceSpellSuppressionUnlucky = unlucky;
            player.Pools = PoolsFor(player, player.Pools.Level);
            await SendCharacterStats(player, PlayerStatChange.Sources);
            await player.Commands!.Reply(GmLang.T(() => $"Spell Suppression roll: {(lucky ? "lucky" : unlucky ? "unlucky" : "normal")}.", () => $"法术压制掷骰：{(lucky ? "幸运" : unlucky ? "不幸" : "普通")}。"));
        })
        .Add("accuracy", "/accuracy [monster level] (accuracy rating and attack hit chance; default: your level)", async args =>
        {
            int level = player.Pools.Level;
            if (args.Length > 0)
            {
                if (!int.TryParse(args[0], out int requested) || requested < 1 || requested > Progression.MaxLevel)
                    throw new ArgumentException(GmLang.T(() => $"monster level 1 to {Progression.MaxLevel}", () => $"怪物等级 1 到 {Progression.MaxLevel}"));
                level = requested;
            }
            int evasion = Monsters.BaseEvasion(level) ?? 0;
            int evasiveEvasion = Monsters.BaseEvasiveEvasion(level) ?? 0;
            int chance = DamageModel.AccuracyHitChance(evasion, player.Pools.Accuracy);
            int evasiveChance = DamageModel.AccuracyHitChance(evasiveEvasion, player.Pools.Accuracy);
            var withMastery = player.Pools.AccuracyMoreVsUniquePct != 0 || player.Pools.AccuracyMoreInCloseRangePct != 0
                ? GmLang.T(() => $" Targets gain {player.Pools.AccuracyMoreVsUniquePct:0.#}% more accuracy against unique enemies and ", () => $" 对传奇敌人的命中值总增 {player.Pools.AccuracyMoreVsUniquePct:0.#}%，") +
                  GmLang.T(() => $"{player.Pools.AccuracyMoreInCloseRangePct:0.#}% more within the 20-unit close range, applied per attack roll.", () => $"在 20 单位近距离内总增 {player.Pools.AccuracyMoreInCloseRangePct:0.#}%，按每次攻击掷算。")
                : "";
            await player.Commands!.Reply(GmLang.T(() => $"Accuracy {player.Pools.Accuracy} ({player.Pools.AccuracyPct}% increased): ", () => $"命中值 {player.Pools.Accuracy}（提高 {player.Pools.AccuracyPct}%）：") +
                GmLang.T(() => $"{chance}% chance to hit a level {level} monster (evasion {evasion}), ", () => $"命中 {level} 级怪物的几率为 {chance}%（闪避 {evasion}），") +
                GmLang.T(() => $"{evasiveChance}% against evasive monsters (evasion {evasiveEvasion}). Spells always hit.", () => $"对高闪避怪物为 {evasiveChance}%（闪避 {evasiveEvasion}）。法术必定命中。") + withMastery);
        })
        .Add("defences", "/defences [monster level] (armour, evasion and avoidance; default: your level)", async args =>
        {
            int level = player.Pools.Level;
            if (args.Length > 0)
            {
                if (!int.TryParse(args[0], out int requested) || requested < 1 || requested > Progression.MaxLevel)
                    throw new ArgumentException(GmLang.T(() => $"monster level 1 to {Progression.MaxLevel}", () => $"怪物等级 1 到 {Progression.MaxLevel}"));
                level = requested;
            }
            int monsterAccuracy = Monsters.BaseAccuracy(level) ?? 0;
            int monsterDamage = Monsters.BaseDamage(level) ?? 0;
            int evasion = PlayerEvasion(player, player.Clock.Elapsed.TotalSeconds);
            int hitChance = DamageModel.AccuracyHitChance(evasion, monsterAccuracy);
            int reduction = DamageModel.ArmourReduction(player.Pools.Armour, monsterDamage);
            await player.Commands!.Reply(GmLang.T(() => $"Armour {player.Pools.Armour} ({player.Pools.ArmourPct}% increased): ", () => $"护甲 {player.Pools.Armour}（提高 {player.Pools.ArmourPct}%）：") +
                GmLang.T(() => $"{reduction}% physical reduction against a level {level} monster hit ({monsterDamage}), ", () => $"对 {level} 级怪物命中（{monsterDamage}）的物理减伤为 {reduction}%，") +
                GmLang.T(() => $"evasion {evasion} ({player.Pools.EvasionPct}% increased): {100 - hitChance}% chance to evade ", () => $"闪避值 {evasion}（提高 {player.Pools.EvasionPct}%）：闪避几率 {100 - hitChance}%") +
                GmLang.T(() => $"(monster accuracy {monsterAccuracy}, {hitChance}% chance to be hit).", () => $"（怪物命中值 {monsterAccuracy}，被命中几率 {hitChance}%）。"));
        })
        .Add("auras", "/auras [off <name|effectId|all>] (list reservations or disable one, including stances)", async args =>
        {
            if (args.Length > 0)
            {
                if (args.Length < 2 || !args[0].Equals("off", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException(GmLang.T(() => "/auras off <name|effectId|all>", () => "/auras off <名称|effectId|all>"));
                await DisableReservations(player, string.Join(' ', args.Skip(1)));
            }
            List<AuraCatalog.Aura> auras = [.. player.Auras.Values];
            int reserved = ReservedMana(player);
            int maxMana = (int)player.Pools.Mana;
            int efficiency = player.Pools.ManaReservationEfficiencyPct;
            int auraEffect = player.Pools.AuraEffectPct;
            bool zh = GmLang.Zh;
            string list = auras.Count == 0
                ? (zh ? "无" : "none")
                : string.Join(zh ? "、" : ", ", auras.Select(a => zh
                    ? $"{ItemNamesZh.Name(a.Name)}（固定保留 {a.ManaFlat}，{a.ManaPercent / 100.0:0.##}% {(a.ReservesLife ? "生命" : "魔力")}）"
                    : $"{a.Name} ({a.ManaFlat} flat, {a.ManaPercent / 100.0:0.##}% {(a.ReservesLife ? "life" : "mana")})"));
            await player.Commands!.Reply(GmLang.T(() => $"Auras: {list}. Mana {player.PlayerMana}/{maxMana}, {reserved} reserved ", () => $"光环：{list}。魔力 {player.PlayerMana}/{maxMana}，已保留 {reserved} ") +
                GmLang.T(() => $"({maxMana - reserved} unreserved); Life {player.PlayerLife}/{player.PlayerMaxLife}, {player.PlayerReservedLife} reserved. ", () => $"（未保留 {maxMana - reserved}）；生命 {player.PlayerLife}/{player.PlayerMaxLife}，已保留 {player.PlayerReservedLife}。") +
                GmLang.T(() => $"Reservation efficiency mana {efficiency}%, life {player.Pools.LifeReservationEfficiencyPct}%, aura effect {auraEffect}%.", () => $"保留效率：魔力 {efficiency}%，生命 {player.Pools.LifeReservationEfficiencyPct}%，光环效果 {auraEffect}%。"));
        })
        .Add("spellhit", "/spellhit <fire|cold|lightning|chaos|physical> <damage> (dev: spell hit through resistance and Spell Suppression)", async args =>
        {
            if (args.Length < 2) throw new ArgumentException(GmLang.T(() => "a damage type and an amount", () => "伤害类型与数量"));
            if (ParseDamageType(args[0]) is not { } type) throw new ArgumentException(GmLang.T(() => "fire, cold, lightning, chaos or physical", () => "fire、cold、lightning、chaos 或 physical"));
            if (!int.TryParse(args[1], out int amount) || amount <= 0) throw new ArgumentException(GmLang.T(() => "a positive amount", () => "一个正数"));
            if (!TrySyntheticEnemyHit(player, type, amount, false, true, true, out var hit))
            {
                await player.Commands!.Reply(player.PlayerLife == 0 ? GmLang.T(() => "You are already dead.", () => "你已经死亡。") : GmLang.T(() => "Enemy test hit rejected while paused or leaving.", () => "暂停或正在离开时，敌方测试命中被拒绝。"));
                return;
            }
            int dealt = hit.Damage; string mitigation = hit.Mitigation; uint life = hit.Life;
            bool suppressed = hit.Suppressed;
            var (chance, effect, lucky, unlucky) = hit.Suppression;
            await SendPlayerEnergyShield(player);
            if (life == 0)
            {
                SetStats(player, player.Id, [(Stat.HideMiniLifeBar, 1)]);
                Note("0x01b3 player hide_mini_life_bar = 1 (dev spell hit)");
            }
            Note($"0x01b1 player dev spell {type} hit for {dealt} ({amount} before {mitigation}, suppression {(suppressed ? "yes" : "no")}), life {life}/{player.PlayerMaxLife}");
            if (hit.Mana != hit.ManaBefore)
                await SendPlayerMana(player, $"0x01b1 player mana {hit.Mana} ({(long)hit.Mana - hit.ManaBefore:+0;-0})");
            if (life == 0)
                await PlayerDied(player, $"0x0055 death screen ({player.Character.League ?? "?"} league, dev spell hit)");
            double effective = DamageModel.EffectiveSuppressionChance(chance, lucky, unlucky);
            bool zhHit = GmLang.Zh;
            string hitType = zhHit ? GmCommandsRules.DamageTypeZh(type) : type.ToString();
            string hitMit = zhHit ? GmCommandsRules.MitigationZh(mitigation) : mitigation;
            await player.Commands!.Reply(GmLang.T(() => $"{hitType} spell hit: {amount} → {dealt} after {hitMit}; ", () => $"{hitType} 法术命中：{amount} → {dealt}（经 {hitMit} 减免后）；") +
                (zhHit
                    ? $"法术压制 {(suppressed ? "已触发" : "未触发")}（几率 {chance}%，实际 {effective:0.#}%{(lucky ? "，幸运" : "")}{(unlucky ? "，不幸" : "")}）；生命 {life}/{player.PlayerMaxLife}。"
                    : $"suppression {(suppressed ? "rolled" : "not rolled")} ({chance}% chance, effective {effective:0.#}%{(lucky ? ", lucky" : "")}{(unlucky ? ", unlucky" : "")}); life {life}/{player.PlayerMaxLife}."));
        })
        .Add("charges", ChargesUsage, args => ChargesCommand(player, args))
        .Add("crit", "/crit (attack and spell critical strike chance and multiplier)", async _ =>
        {
            var p = player.Pools;
            double critMultiplier = AttackCriticalMultiplier(player, CharacterPlayerStats(player));
            await player.Commands!.Reply(
                GmLang.T(() => $"Attack crit {p.AttackCriticalStrikeChance / 100.0:0.##}% ({p.CriticalStrikeChancePct}% increased), ", () => $"攻击暴击率 {p.AttackCriticalStrikeChance / 100.0:0.##}%（提高 {p.CriticalStrikeChancePct}%），") +
                GmLang.T(() => $"multiplier {critMultiplier}%. Spell crit reference (5% base) {p.SpellCriticalStrikeChance / 100.0:0.##}% ", () => $"暴击伤害倍率 {critMultiplier}%。法术暴击参考值（基础 5%）{p.SpellCriticalStrikeChance / 100.0:0.##}% ") +
                GmLang.T(() => $"({p.SpellCriticalStrikeChancePct}% increased), multiplier {p.SpellCriticalStrikeMultiplier}%.", () => $"（提高 {p.SpellCriticalStrikeChancePct}%），暴击伤害倍率 {p.SpellCriticalStrikeMultiplier}%。"));
        })
        .Add("block", "/block (attack and spell block chance and caps)", async _ =>
        {
            var p = player.Pools;
            await player.Commands!.Reply((GmLang.Zh ? $"格挡 {p.BlockChance}%（上限 {p.BlockChanceMax}%，未封顶 {p.BlockChanceUncapped}%，实际 {DamageModel.EffectiveBlockChance(p.BlockChance, p.AttackBlockLucky, p.AttackBlockUnlucky):0.#}%），" : $"Block {p.BlockChance}% (max {p.BlockChanceMax}%, uncapped {p.BlockChanceUncapped}%, effective {DamageModel.EffectiveBlockChance(p.BlockChance, p.AttackBlockLucky, p.AttackBlockUnlucky):0.#}%), ") +
                (GmLang.Zh ? $"法术格挡 {p.SpellBlockChance}%（上限 {p.SpellBlockChanceMax}%，未封顶 {p.SpellBlockChanceUncapped}%，实际 {DamageModel.EffectiveBlockChance(p.SpellBlockChance, p.SpellBlockLucky, p.SpellBlockUnlucky):0.#}%）" : $"spell block {p.SpellBlockChance}% (max {p.SpellBlockChanceMax}%, uncapped {p.SpellBlockChanceUncapped}%, effective {DamageModel.EffectiveBlockChance(p.SpellBlockChance, p.SpellBlockLucky, p.SpellBlockUnlucky):0.#}%)") +
                (GmLang.Zh
                    ? $"{(p.AttackBlockLucky ? "；攻击幸运" : "")}{(p.SpellBlockLucky ? "；法术幸运" : "")}{(p.AttackBlockUnlucky ? "；攻击不幸" : "")}{(p.SpellBlockUnlucky ? "；法术不幸" : "")}。"
                    : $"{(p.AttackBlockLucky ? "; attack lucky" : "")}{(p.SpellBlockLucky ? "; spell lucky" : "")}{(p.AttackBlockUnlucky ? "; attack unlucky" : "")}{(p.SpellBlockUnlucky ? "; spell unlucky" : "")}."));
        })
        .Add("block_luck", "/block_luck <attack|spell|both|off> (dev: force lucky block)", async args =>
        {
            string mode = args.Length == 1 ? args[0].ToLowerInvariant() : "";
            bool attack = mode is "attack" or "both", spell = mode is "spell" or "both";
            if (mode is not ("attack" or "spell" or "both" or "off")) throw new ArgumentException(GmLang.T(() => "attack, spell, both or off", () => "attack、spell、both 或 off"));
            player.ForceAttackBlockLucky = attack;
            player.ForceSpellBlockLucky = spell;
            player.Pools = PoolsFor(player, player.Pools.Level);
            await SendCharacterStats(player, PlayerStatChange.Sources);
            await player.Commands!.Reply(GmLang.T(() => $"Lucky block: attack {(attack ? "on" : "off")}, spell {(spell ? "on" : "off")}.", () => $"幸运格挡：攻击 {(attack ? "开" : "关")}，法术 {(spell ? "开" : "关")}。"));
        })
        .Add("blockhit", "/blockhit <attack|spell> <fire|cold|lightning|chaos|physical> <damage> (dev: hit through block and resistance)", async args =>
        {
            if (args.Length < 3) throw new ArgumentException(GmLang.T(() => "attack|spell, a damage type and an amount", () => "attack|spell、伤害类型与数量"));
            bool spell = args[0].Equals("spell", StringComparison.OrdinalIgnoreCase);
            if (!spell && !args[0].Equals("attack", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException(GmLang.T(() => "attack or spell", () => "attack 或 spell"));
            if (ParseDamageType(args[1]) is not { } type) throw new ArgumentException(GmLang.T(() => "fire, cold, lightning, chaos or physical", () => "fire、cold、lightning、chaos 或 physical"));
            if (!int.TryParse(args[2], out int amount) || amount <= 0) throw new ArgumentException(GmLang.T(() => "a positive amount", () => "一个正数"));
            if (!TrySyntheticEnemyHit(player, type, amount, true, spell, false, out var hit))
            {
                await player.Commands!.Reply(player.PlayerLife == 0 ? GmLang.T(() => "You are already dead.", () => "你已经死亡。") : GmLang.T(() => "Enemy test hit rejected while paused or leaving.", () => "暂停或正在离开时，敌方测试命中被拒绝。"));
                return;
            }
            int dealt = hit.Damage; string mitigation = hit.Mitigation; uint life = hit.Life;
            uint mana = hit.Mana, manaBefore = hit.ManaBefore;
            bool blocked = hit.Blocked; int chance = hit.BlockChance;
            await SendPlayerEnergyShield(player);
            if (life == 0)
            {
                SetStats(player, player.Id, [(Stat.HideMiniLifeBar, 1)]);
                Note("0x01b3 player hide_mini_life_bar = 1 (dev block hit)");
            }
            Note($"0x01b1 player dev {(spell ? "spell" : "attack")} hit for {dealt} ({(blocked ? "blocked" : mitigation)}), life {life}/{player.PlayerMaxLife}");
            if (mana != manaBefore)
                await SendPlayerMana(player,
                    $"0x01b1 player mana {mana} ({(long)mana - manaBefore:+0;-0}{(blocked ? ", blocked" : "")})");
            if (life == 0)
                await PlayerDied(player, $"0x0055 death screen ({player.Character.League ?? "?"} league, dev block hit)");
            await player.Commands!.Reply(GmLang.T(() => $"{(spell ? "Spell" : "Attack")} hit: {amount} → {dealt}; {(blocked ? "blocked" : "not blocked")} ({chance}% chance); life {life}/{player.PlayerMaxLife}.", () => $"{(spell ? "法术" : "攻击")}命中：{amount} → {dealt}；{(blocked ? "已格挡" : "未格挡")}（{chance}% 几率）；生命 {life}/{player.PlayerMaxLife}。"));
        })
        .Add("god", "/god [on | stats | immune | off] (toggles, or on/off: damage immunity (coverage depends on server version), 1000% increased attack and cast speed, 100% of life and 10 000 mana regenerated per second, 200% increased area of effect, +10 000 life, +1000 attributes; stats: the boosts alone, taking damage; immune is the same as on; kept across area changes)",
            args => god.Command(player, args))
        .Add("set_aoe", "/set_aoe <percent> | off (adds to the character's increased area of effect, base_skill_area_of_effect_+%, while in this area)", async args =>
        {
            if (args.Length == 0) throw new ArgumentException(GmLang.T(() => "percent or off", () => "百分比或 off"));
            int? value = args[0].Equals("off", StringComparison.OrdinalIgnoreCase) ? null : int.Parse(args[0]);
            SetBuffStat(player, AoeBuff, Stat.BaseSkillAreaOfEffectPlusPct, value);
            await player.Commands!.Reply(value is int v ? GmLang.T(() => $"Increased area of effect {v:+0;-0}% in this area.", () => $"本区域范围效果提高 {v:+0;-0}%。") : GmLang.T(() => "Increased area of effect: the character's own.", () => "范围效果：角色自身数值。"));
        })
        .Add("heal", "/heal (full life; also revives: 0x1b1 from 0 runs the client's revive)", async _ =>
        {
            (player.PlayerLife, player.PlayerMana) = (player.PlayerUnreservedLife, (uint)UnreservedMana(player));
            player.EnergyShield.SetMaximum(player.Pools.EnergyShield, true);
            Note($"0x01b1 player healed to {player.PlayerMaxLife}");
            await SendPlayerMana(player, $"0x01b1 player mana {player.PlayerMana}");
            SetStats(player, player.Id, [(Stat.HideMiniLifeBar, 0)]);
            Note("0x01b3 player hide_mini_life_bar = 0");
        })
        .Add("death_screen", "/death_screen [hex flags] (show the death screen; default: this league's; 2 hides it)", async args =>
        {
            byte flags = args.Length > 0 ? Convert.ToByte(args[0].Replace("0x", ""), 16) : DeathScreenFlags(player);
            await Send(player, InstanceProtocol.DeathScreen(flags), $"0x0055 death screen flags 0x{flags:x2}");
        })
        .Add("transition", "/transition [pos <here | x y | +dx +dy> | rot <degrees> | z <z | none> | model <path | none> | index <n>] " +
            "(dev: show or change the first area transition; it is re-created)", async args =>
        {
            string? what = args.FirstOrDefault()?.ToLowerInvariant();
            string[] rest = args.Skip(1).ToArray();
            if (what is not (null or "pos" or "rot" or "z" or "model" or "index")) throw new ArgumentException(GmLang.T(() => "pos, rot, z, model or index", () => "pos、rot、z、model 或 index"));
            if (what is not null && rest.Length == 0) throw new ArgumentException(GmLang.T(() => $"{what} needs a value", () => $"{what} 需要一个值"));
            if (what == "pos" && rest.Length != (rest[0] == "here" ? 1 : 2)) throw new ArgumentException(GmLang.T(() => "pos here | x y | +dx +dy", () => "pos 取值 here | x y | +dx +dy"));
            if (what is "rot" or "z" or "index" && rest.Length != 1) throw new ArgumentException(GmLang.T(() => $"{what} needs one value", () => $"{what} 需要一个值"));
            var (px, py) = player.Walk.Position(player.Clock.Elapsed.TotalSeconds);
            if (player.Layout.AreaTransitions.Length == 0) { await player.Commands!.Reply(GmLang.T(() => "This area has no area transition.", () => "此区域没有区域切换点。")); return; }
            var (id, at) = player.Layout.AreaTransitions[0];
            AreaTransitionObject? changed = what switch
            {
                "pos" => rest[0] == "here" ? at with { GridX = px, GridY = py }
                    : rest[0].StartsWith('+') || rest[0].StartsWith('-')
                        ? at with { GridX = checked(at.GridX + int.Parse(rest[0])), GridY = checked(at.GridY + int.Parse(rest[1])) }
                        : at with { GridX = int.Parse(rest[0]), GridY = int.Parse(rest[1]) },
                "rot" => at with { Rotation = FiniteNumber(rest[0]) % 360 * MathF.PI / 180f },
                "z" => at with { Height = rest[0] == "none" ? null : FiniteNumber(rest[0]) },
                "model" => at with { Model = rest[0] == "none" ? null : string.Join(' ', rest) },
                "index" => at with { Index = int.Parse(rest[0]) },
                _ => null,
            };
            if (changed is not null)
            {
                player.ReplaceAreaTransition(id, changed);
                at = changed;
                await Send(player, InstanceProtocol.RemoveObject(id), $"0x02bd remove area transition 0x{id:x}");
                await Send(player, InstanceEntities.CreateObject(id, InstanceEntities.ObjectTypeHash(at.Type), at.Blob()),
                    $"0x02bb create area transition {at}");
                await Send(player, InstanceProtocol.EnterWakeZone(id), $"0x01a9 area transition 0x{id:x} enters wake zone");
            }
            await player.Commands!.Reply(GmLang.T(() => $"Area transition 0x{id:x} at ({at.GridX}, {at.GridY}), {at.Rotation * 180 / MathF.PI:0.#} degrees, ", () => $"区域切换点 0x{id:x} 位于（{at.GridX}，{at.GridY}），{at.Rotation * 180 / MathF.PI:0.#} 度，") +
                GmLang.T(() => $"height {at.Height?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "terrain"}, model {at.Model ?? "none"}; you at ({px}, {py}).", () => $"高度 {at.Height?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "地形"}，模型 {at.Model ?? "无"}；你在（{px}，{py}）。"));
        })
        .Add("quest_flag", "/quest_flag [<QuestFlags Id> [off]] (dev: list, set or clear quest flags, e.g. /quest_flag a1q1-KilledHillock)", async args =>
        {
            if (args.Length < 1) { await player.Commands!.Reply(string.Join(", ", player.Character.QuestFlags.DefaultIfEmpty(GmLang.T(() => "no quest flags", () => "没有任务旗标")))); return; }
            bool off = args.Length > 1 && args[1].Equals("off", StringComparison.OrdinalIgnoreCase);
            await SetQuestFlags(player, [args[0]], on: !off);
            await player.Commands!.Reply(GmLang.T(() => $"{args[0]} {(off ? "cleared" : "set")}", () => $"{args[0]} 已{(off ? "清除" : "设置")}"));
        }, "quest_flag")
        .Add("trials", "/trials [on|off] [1|2|3|4] (dev: set or clear the Trials of Ascendancy's quest flags and league quest flags, saved, of one Labyrinth tier (1 Normal's six, 2 Cruel's three, 3 Merciless's three, 4 Eternal's six) or of all, then open the Trial Plaque window with the trials done)", async args =>
        {
            bool zh = GmLang.Zh;
            bool change = args.Length >= 1 && (args[0].Equals("on", StringComparison.OrdinalIgnoreCase) || args[0].Equals("off", StringComparison.OrdinalIgnoreCase));
            int tier = args.Length > (change ? 1 : 0) && int.TryParse(args[change ? 1 : 0], out int n) && n is >= 1 and <= 4 ? n : 0;
            List<LabyrinthTrials.Trial> trials = [.. LabyrinthTrials.Trials.Where(t => tier == 0 || LabyrinthTrials.Tier(t) == tier)];
            string which = zh ? (tier == 0 ? "所有层级" : $"层级 {tier}") : (tier == 0 ? "every tier" : $"tier {tier}");
            if (change)
            {
                bool on = args[0].Equals("on", StringComparison.OrdinalIgnoreCase);
                await SetQuestFlags(player, [.. trials.Select(t => t.Flag)], on);
                await SetLeagueQuestFlags(player, [.. trials.Select(t => t.LeagueFlag)], on);
                // Without the Normal trials the Sarn Encampment's statue closes again (its plaque opens it).
                if (!on && tier is 0 or 1)
                    await SetQuestFlags(player, [LabyrinthTrials.SarnStatueOpened, LabyrinthTrials.LabyrinthAccess], false);
                await player.Commands!.Reply(zh
                    ? $"{which}的 {trials.Count} 个试炼已{(on ? "标记为完成" : "清除")}：包括角色任务旗标与联盟任务旗标。"
                    : $"{trials.Count} trial(s) of {which} {(on ? "done" : "cleared")}: their quest flags and league quest flags.");
            }
            int own = trials.Count(t => player.Character.HasQuestFlag(t.Flag)), league = trials.Count(t => player.Character.LeagueQuestFlags.Contains(t.LeagueFlag));
            await player.Commands!.Reply(zh
                ? $"试炼完成情况（{which}）：按角色任务旗标 {own}/{trials.Count}，按联盟旗标 {league}/{trials.Count}。"
                : $"Trials done ({which}): {own} of {trials.Count} by the character's quest flag, {league} by the league's.");
            await Send(player, InstanceWaypoints.OpenUi(InstanceWaypoints.TrialPlaqueUi), "0x007b open the Trial Plaque window (/trials)");
        })
        .Add("lab_layout", "/lab_layout [1|2|3|4] [yyyy-mm-dd] (dev: today's Labyrinth layout of a tier, or another day's, 1 Normal by default: each room's area, section, connections and secrets; /goto a listed area to play today's room with its node)", async args =>
        {
            int tier = args.Length > 0 && int.TryParse(args[0], out int n) && n is >= 1 and <= 4 ? n : 1;
            string? date = args.FirstOrDefault(a => a.Contains('-'));
            uint seed = date is null ? LabyrinthDay.Seed : LabyrinthDay.SeedOf(DateOnly.ParseExact(date, "yyyy-MM-dd"));
            await player.Commands!.Reply(GmLang.T(() => $"Labyrinth day {seed}, tier {tier}:", () => $"迷宫日 {seed}，层级 {tier}："));
            foreach (var line in LabyrinthDay.Describe(seed, tier)) await player.Commands!.Reply(line);
        })
        .Add("trial_spike_hit", "/trial_spike_hit [<from ms> <to ms>] (dev: how long after firing the Trials of Ascendancy spike traps hit, up to 3000 ms, e.g. /trial_spike_hit 1000 1250)", async args =>
        {
            if (args.Length == 2 && int.TryParse(args[0], out int from) && int.TryParse(args[1], out int to) && from >= 0 && to > from && to <= 3000)
                LabyrinthTrials.SpikeHitWindow = (from / 1000.0, to / 1000.0);
            else if (args.Length != 0) throw new ArgumentException(GmLang.T(() => "two times, 0 <= from < to <= 3000", () => "两个时间，0 <= from < to <= 3000"));
            var (f, t) = LabyrinthTrials.SpikeHitWindow;
            await player.Commands!.Reply(GmLang.T(() => $"Trial spike traps hit from {f * 1000:0} to {t * 1000:0} ms after firing.", () => $"试炼地刺在发射后 {f * 1000:0} 至 {t * 1000:0} 毫秒命中。"));
        })
        .Add("trial_spike_step", "/trial_spike_step [<ms>] (dev: the time between two spike traps of a Trials of Ascendancy ring's wave, from its next wave, e.g. /trial_spike_step 250)", async args =>
        {
            if (args.Length >= 1 && int.TryParse(args[0], out int ms) && ms is >= 50 and <= 3000)
                LabyrinthTrials.SpikeStepSeconds = ms / 1000.0;
            await player.Commands!.Reply(GmLang.T(() => $"Trial spike rings step {LabyrinthTrials.SpikeStepSeconds * 1000:0} ms a trap.", () => $"试炼地刺环每 {LabyrinthTrials.SpikeStepSeconds * 1000:0} 毫秒触发一个陷阱。"));
        })
        .Add("trial_spike_anim", "/trial_spike_anim [<ms>] (dev: how long a Trials of Ascendancy spike trap's Emerge animation (0x1d1) is stretched over, e.g. /trial_spike_anim 2000)", async args =>
        {
            if (args.Length >= 1 && int.TryParse(args[0], out int ms) && ms is >= 100 and <= 6000)
                LabyrinthTrials.SpikeAnimationSeconds = ms / 1000.0;
            await player.Commands!.Reply(GmLang.T(() => $"Trial spike traps rise over a {LabyrinthTrials.SpikeAnimationSeconds * 1000:0} ms Emerge animation.", () => $"试炼地刺的冒出动画持续 {LabyrinthTrials.SpikeAnimationSeconds * 1000:0} 毫秒。"));
        })
        .Add("trial_roomba_damage", "/trial_roomba_damage [<life %> <energy shield %> [<radius>]] (dev: what a Trials of Ascendancy roomba deals a second of maximum life and energy shield while the player is in it, and how near its centre that is in cells, e.g. /trial_roomba_damage 40 25 10)", async args =>
        {
            if (args.Length != 0)
            {
                if (args.Length is < 2 or > 3) throw new ArgumentException(GmLang.T(() => "life and energy shield percentages", () => "生命与能量护盾百分比"));
                var damage = (TrialValue(args[0], 1000) / 100, TrialValue(args[1], 1000) / 100);
                double radius = args.Length > 2 ? TrialValue(args[2], 50, allowZero: false) : LabyrinthTrials.RoombaRadius;
                LabyrinthTrials.RoombaDamagePerSecond = damage;
                LabyrinthTrials.RoombaRadius = radius;
            }
            var (l, e) = LabyrinthTrials.RoombaDamagePerSecond;
            await player.Commands!.Reply(GmLang.T(() => $"Trial roombas deal {l * 100:0.#}% of maximum life and {e * 100:0.#}% of maximum energy shield a second within {LabyrinthTrials.RoombaRadius:0.#} cells.", () => $"试炼扫地机在 {LabyrinthTrials.RoombaRadius:0.#} 格范围内每秒造成最大生命 {l * 100:0.#}% 与最大能量护盾 {e * 100:0.#}% 的伤害。"));
        })
        .Add("trial_saw_damage", "/trial_saw_damage [<life %> <energy shield %> [<radius>]] (dev: what a Trials of Ascendancy sawblade deals a second of maximum life and energy shield while the player is in it, and how near its centre that is in cells, e.g. /trial_saw_damage 40 50 5)", async args =>
        {
            if (args.Length != 0)
            {
                if (args.Length is < 2 or > 3) throw new ArgumentException(GmLang.T(() => "life and energy shield percentages", () => "生命与能量护盾百分比"));
                var damage = (TrialValue(args[0], 1000) / 100, TrialValue(args[1], 1000) / 100);
                double radius = args.Length > 2 ? TrialValue(args[2], 50, allowZero: false) : LabyrinthTrials.SawRadius;
                LabyrinthTrials.SawDamagePerSecond = damage;
                LabyrinthTrials.SawRadius = radius;
            }
            var (l, e) = LabyrinthTrials.SawDamagePerSecond;
            await player.Commands!.Reply(GmLang.T(() => $"Trial sawblades deal {l * 100:0.#}% of maximum life and {e * 100:0.#}% of maximum energy shield a second within {LabyrinthTrials.SawRadius:0.#} cells.", () => $"试炼锯刃在 {LabyrinthTrials.SawRadius:0.#} 格范围内每秒造成最大生命 {l * 100:0.#}% 与最大能量护盾 {e * 100:0.#}% 的伤害。"));
        })
        .Add("trial_dart_poison", "/trial_dart_poison [<percent>] (dev: how much of a Trials of Ascendancy dart's hit, its life share, a poison stack deals a second, from the next hit, e.g. /trial_dart_poison 10)", async args =>
        {
            if (args.Length >= 1 && double.TryParse(args[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double pct) && pct is > 0 and <= 100)
                LabyrinthTrials.ArrowPoisonPerSecond = pct / 100;
            await player.Commands!.Reply(GmLang.T(() => $"Trial dart poison: {LabyrinthTrials.ArrowPoisonPerSecond * 100:0.#}% of the hit's life share a second, per stack.", () => $"试炼毒镖：每层每秒造成该次命中生命伤害占比的 {LabyrinthTrials.ArrowPoisonPerSecond * 100:0.#}%。"));
        })
        .Add("trial_lava", "/trial_lava [<life %> <energy shield %> [<peak s> [<cold s>]]] (dev: what a Trials of Ascendancy hot plate deals a second of maximum life and energy shield, before fire resistance, while its lava lies on it, and how long it stays at its peak and rests cold between its 6 s heating and 7 s cooling, from its next cycle, e.g. /trial_lava 40 50 5 6)", async args =>
        {
            if (args.Length != 0)
            {
                if (args.Length is < 2 or > 4) throw new ArgumentException(GmLang.T(() => "life and energy shield percentages", () => "生命与能量护盾百分比"));
                var damage = (TrialValue(args[0], 1000) / 100, TrialValue(args[1], 1000) / 100);
                double burn = args.Length > 2 ? TrialValue(args[2], 60, allowZero: false) : LabyrinthTrials.LavaBurnSeconds;
                double rest = args.Length > 3 ? TrialValue(args[3], 60) : LabyrinthTrials.LavaRestSeconds;
                LabyrinthTrials.LavaDamagePerSecond = damage;
                LabyrinthTrials.LavaBurnSeconds = burn;
                LabyrinthTrials.LavaRestSeconds = rest;
            }
            var (l, e) = LabyrinthTrials.LavaDamagePerSecond;
            await player.Commands!.Reply(GmLang.T(() => $"Trial hot plates deal {l * 100:0.#}% of maximum life and {e * 100:0.#}% of maximum energy shield a second (before fire resistance), ", () => $"试炼火焰踏板每秒造成最大生命 {l * 100:0.#}% 与最大能量护盾 {e * 100:0.#}% 的伤害（火焰抗性结算前），") +
                GmLang.T(() => $"at the peak {LabyrinthTrials.LavaBurnSeconds:0.#} s, cold {LabyrinthTrials.LavaRestSeconds:0.#} s.", () => $"峰值 {LabyrinthTrials.LavaBurnSeconds:0.#} 秒，冷却 {LabyrinthTrials.LavaRestSeconds:0.#} 秒。"));
        })
        .Add("atlas", "/atlas [layout] (dev: show or choose the fallback layout generic maps open)", async args =>
        {
            var atlas = MapDevices.Atlas;
            if (atlas is null || atlas.Layouts.Count == 0) { await player.Commands!.Reply(GmLang.T(() => "No Atlas layouts: extract AtlasNode.json and WorldAreas.json.", () => "没有异界图鉴布局：请提取 AtlasNode.json 与 WorldAreas.json。")); return; }
            if (args.Length == 0)
            {
                var current = atlas.Selected(CharacterName(player));
                await player.Commands!.Reply(GmLang.T(() => $"Atlas layout: {current?.Name} ({current?.Id}); {atlas.Layouts.Count} layouts available.", () => $"异界图鉴布局：{current?.Name}（{current?.Id}）；可用布局 {atlas.Layouts.Count} 个。"));
                return;
            }
            string query = string.Join(' ', args);
            if (atlas.Find(query) is not { } layout) { await player.Commands!.Reply(GmLang.T(() => $"No Atlas layout \"{query}\".", () => $"没有名为 \"{query}\" 的异界图鉴布局。")); return; }
            if (CharacterName(player) is { } character)
            {
                atlas.Select(character, layout);
                CharacterSaves.SetAtlasLayout(character, layout.Id);
            }
            await player.Commands!.Reply(GmLang.T(() => $"Atlas layout set to {ItemNamesZh.Name(layout.Name)} ({layout.Id}, tier {layout.Tier}).", () => $"异界图鉴布局已设为 {ItemNamesZh.Name(layout.Name)}（{layout.Id}，阶级 {layout.Tier}）。"));
        })
        .Add("atlas_tree", "/atlas_tree (dev: open the Atlas passive tree; S→C 0x7b kind 0x11)", async _ =>
        {
            await Send(player, InstanceWaypoints.OpenUi(InstanceWaypoints.AtlasUi),
                "0x007b open the Atlas passive tree");
        })
        .Add("atlas_points", "/atlas_points [<n>] (dev: show or set the Atlas passive point budget, saved)", async args =>
        {
            if (args.Length == 0)
            {
                await player.Commands!.Reply(GmLang.T(() => $"Atlas passive points: {player.Character.AtlasPassivePoints}; ", () => $"异界图鉴天赋点：{player.Character.AtlasPassivePoints}；") +
                    (GmLang.Zh ? $"预设分配：{string.Join("、", player.Character.AtlasPassives.Select((p, i) => $"{i}={p.Count}"))}。" : $"preset allocations: {string.Join(", ", player.Character.AtlasPassives.Select((p, i) => $"{i}={p.Count}"))}."));
                return;
            }
            if (!int.TryParse(args[0], out int points) || points is < 0 or > ushort.MaxValue)
                throw new ArgumentException(GmLang.T(() => "a number from 0 to 65535", () => "0 到 65535 之间的数字"));
            player.Character.AtlasPassivePoints = (ushort)points;
            if (CharacterName(player) is { } character)
                CharacterSaves.SetAtlasPassives(character, player.Character.AtlasPassives, player.Character.AtlasPassivePoints);
            await SendAtlasSlots(player, "/atlas_points");
            await player.Commands!.Reply(GmLang.T(() => $"Atlas passive points: {points}.", () => $"异界图鉴天赋点：{points}。"));
        })
        .Add("goto", "/goto <area id or name> [seed] (dev: change area as if through an area transition, e.g. /goto 1_1_3; with a seed, a new instance at that seed, e.g. /goto 1_1_5 1384217569)", async args =>
        {
            // A last number is the seed: a new instance at it, as the capture tour's stops (towns keep seed 1).
            // Nothing named: an empty target matched the atlas's nameless placeholder areas (InvasionBoss,
            // AnyCorruptedSideArea, AnyUberTabTrial), which have no level, and the client crashed entering one.
            if (args.Length == 0) throw new ArgumentException(GmLang.T(() => "which area?", () => "请指定区域。"));
            uint seed = args.Length > 1 && uint.TryParse(args[^1], out var s) && s != 0 ? s : 0;
            string target = string.Join(' ', seed != 0 ? args[..^1] : args);
            if (string.IsNullOrWhiteSpace(target)) throw new ArgumentException(GmLang.T(() => "which area?", () => "请指定区域。"));
            if (AreaTransitionCatalog.HashOf(target) is not { } hash) { await player.Commands!.Reply(GmLang.T(() => $"Unknown area \"{target}\" (needs data/area-transitions.json).", () => $"未知区域 \"{target}\"（需要 data/area-transitions.json）。")); return; }
            if (string.IsNullOrWhiteSpace(AreaTransitionCatalog.NameOf(hash)))
                throw new ArgumentException(GmLang.T(() => "a playable area, not an unnamed placeholder", () => "可游玩区域，而非未命名占位符"));
            await ChangeArea(player, new PendingTransfer(hash, 0, seed != 0) { Seed = seed },
                seed != 0 ? $"/goto {target} seed {seed}" : $"/goto {target}");
        }, "area")
        .Add("tour", "/tour [<list file> | stop | status] (dev, live.ps1 -Walkmaps: visit every \"<area id> <seed>\" of the file in a new instance and record it; levelgen tourlist writes one)", async args =>
        {
            string character = CharacterName(player);
            string what = args.Length > 0 ? args[0] : "status";
            if (what.Equals("stop", StringComparison.OrdinalIgnoreCase)) { await player.Commands!.Reply(CaptureTour.Stop(character)); return; }
            if (what.Equals("status", StringComparison.OrdinalIgnoreCase)) { await player.Commands!.Reply(CaptureTour.Status(character)); return; }
            string path = string.Join(' ', args);
            if (!AreaLayouts.Recording) { await player.Commands!.Reply(GmLang.T(() => "A tour needs the walk-map recorder: start the servers with live.ps1 -Walkmaps.", () => "自动巡游需要行走地图记录器：请用 live.ps1 -Walkmaps 启动服务器。")); return; }
            if (!File.Exists(path)) { await player.Commands!.Reply(GmLang.T(() => $"No file {path} (relative to the Gateway's directory, the repository root).", () => $"找不到文件 {path}（相对于 Gateway 目录，即仓库根目录）。")); return; }
            await player.Commands!.Reply(CaptureTour.Start(character, path));
            // Not awaited: a step waits for the client to arrive or to fail.
            _ = ContinueTour(player, starting: true);
        })
        .Add("league_flag", "/league_flag [<id> [off]] (dev: list, set or clear league quest flags by the client's id, saved for the league, e.g. /league_flag 350)", async args =>
        {
            if (args.Length < 1 || !int.TryParse(args[0], out int flag))
            {
                await Send(player, InstanceChat.ChatLine((GmLang.Zh ? $"联盟任务旗标：{string.Join("、", player.Character.LeagueQuestFlags.Order())}" : $"League quest flags: {string.Join(", ", player.Character.LeagueQuestFlags.Order())}")), "0x0017 chat line: league quest flags");
                return;
            }
            bool off = args.Length > 1 && args[1].Equals("off", StringComparison.OrdinalIgnoreCase);
            await SetLeagueQuestFlags(player, [flag], on: !off);
            await Send(player, InstanceChat.ChatLine(GmLang.T(() => $"League quest flag {flag} {(off ? "cleared" : "set")}.", () => $"联盟任务旗标 {flag} 已{(off ? "清除" : "设置")}。")), $"0x0017 chat line: league quest flag {flag}");
        })
        .Add("hideout_keys", "/hideout_keys <a> <b> (dev: the Player component's two Hideouts.dat keys, HASH16 hex or a hideout area id)", async args =>
        {
            // Both keys are needed: a missing or unreadable one used to be sent as 0, clearing the player's hideout key.
            if (args.Length != 2) throw new ArgumentException(GmLang.T(() => "two keys", () => "两个键"));
            ushort Key(string s) => HideoutCatalog.Hideouts.FirstOrDefault(h => h.AreaId.Equals(s, StringComparison.OrdinalIgnoreCase)) is { } h ? h.Hash16
                : ushort.TryParse(s.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? s[2..] : s,
                    System.Globalization.NumberStyles.AllowHexSpecifier, null, out var k) ? k
                : throw new ArgumentException(GmLang.T(() => $"\"{s}\" is neither a hideout area id nor a HASH16", () => $"\"{s}\" 既不是藏身处区域 id，也不是 HASH16"));
            ushort a = Key(args[0]), b = Key(args[1]);
            await Send(player, InstanceEntities.PlayerHideoutsUpdate(player.Id, a, b), $"0x02bc player hideout keys 0x{a:x4} 0x{b:x4}");
            await Send(player, InstanceChat.ChatLine(GmLang.T(() => $"Hideout keys 0x{a:x4} 0x{b:x4}.", () => $"藏身处键 0x{a:x4} 0x{b:x4}。")), "0x0017 chat line: hideout keys");
        })
        .Add("waypoints", "/waypoints [all | reset] (list the activated waypoints; dev: activate all and visit every pinned area, or keep only the towns')", async args =>
        {
            var entries = WaypointCatalog.Areas.Entries;
            if (entries.Count == 0) { await player.Commands!.Reply(GmLang.T(() => "No waypoints (needs data/tables/WorldAreas.json).", () => "没有传送点（需要 data/tables/WorldAreas.json）。")); return; }
            string what = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            if (what is "all" or "reset")
            {
                string[] all;
                string[] visited;
                lock (player.Character.Waypoints)
                {
                    player.Character.Waypoints.Clear();
                    player.Character.Waypoints.UnionWith(entries.Where(e => what == "all" || e.IsTown).Select(e => e.Id));
                    all = [.. player.Character.Waypoints];
                    // "all" also visits every area with a World panel pin, so every pin and line shows.
                    if (what == "all") player.Character.Visited.UnionWith(WaypointCatalog.Visits.PinnedAreas);
                    else { player.Character.Visited.Clear(); player.Character.Visited.Add(player.Layout.Id); }
                    visited = [.. player.Character.Visited];
                }
                CharacterSaves.SetWaypoints(CharacterName(player), all);
                CharacterSaves.SetVisited(CharacterName(player), visited);
                await SendWaypointList(player, $"/waypoints {what}");
            }
            string list;
            lock (player.Character.Waypoints) list = string.Join(", ", entries.Where(e => player.Character.Waypoints.Contains(e.Id)).Select(e => e.Name));
            await player.Commands!.Reply(list.Length == 0 ? GmLang.T(() => "No activated waypoints.", () => "没有已激活的传送点。") : GmLang.T(() => $"Activated waypoints: {list}.", () => $"已激活的传送点：{list}。"));
        })
        .Add("npc", "/npc <NPCs row, Id or name> [rotation°] (spawns an NPC next to you)", async args =>
        {
            if (args.Length == 0) throw new ArgumentException(GmLang.T(() => "which NPC", () => "请指定 NPC"));
            float? deg = args.Length > 1 && float.TryParse(args[^1], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float d) ? d : null;
            if (deg is float angle && !float.IsFinite(angle)) throw new ArgumentException(GmLang.T(() => "degrees: a finite number", () => "角度：有限数值"));
            if (Npcs.Error is { } error) { await player.Commands!.Reply(error); return; }
            string query = string.Join(' ', deg is null ? args : args[..^1]);
            if (Npcs.Find(query) is not { } npc) { await player.Commands!.Reply(GmLang.T(() => $"No NPC {query}.", () => $"没有 NPC {query}。")); return; }
            if (!npc.Supported) { await player.Commands!.Reply(NpcUnsupported(npc)); return; }
            var (x, y) = NextToPlayer(player);
            await SpawnNpc(player, npc, x, y, (deg ?? 0) % 360 * MathF.PI / 180);   // % 360: a huge finite angle (3e38) would overflow to Infinity
        }, "npc")
        // Turns an NPC: it is created again with the new facing (0x2bd, then 0x2bb).
        .Add("npc_place", "/npc_place <name> <x> <y> <degrees> (dev: move and turn an NPC here)", async args =>
        {
            if (args.Length < 4 || !int.TryParse(args[^3], out int x) || !int.TryParse(args[^2], out int y)) throw new ArgumentException(GmLang.T(() => "/npc_place <name> <x> <y> <degrees>", () => "/npc_place <名称> <x> <y> <角度>"));
            float deg = float.Parse(args[^1], System.Globalization.CultureInfo.InvariantCulture);
            if (!float.IsFinite(deg)) throw new ArgumentException(GmLang.T(() => "degrees: a finite number", () => "角度：有限数值"));
            string name = string.Join(' ', args[..^3]);
            KeyValuePair<uint, SpawnedNpc> found;
            lock (player.Npcs) found = player.Npcs.FirstOrDefault(n => n.Value.Npc.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
            if (found.Value is not { } npc) { await player.Commands!.Reply(GmLang.T(() => $"No NPC {name} here.", () => $"此处没有 NPC {name}。")); return; }
            lock (player.Npcs) player.Npcs.Remove(found.Key);
            player.RemoveBlocker(found.Key);
            await Send(player, InstanceProtocol.RemoveObject(found.Key), $"0x02bd remove npc 0x{found.Key:x} {npc.Npc.Name}");
            await SpawnNpc(player, npc.Npc, x, y, deg % 360 * MathF.PI / 180);
            await player.Commands!.Reply(GmLang.T(() => $"{ItemNamesZh.Name(npc.Npc.Name)} at ({x}, {y}), {deg}°", () => $"{ItemNamesZh.Name(npc.Npc.Name)} 位于（{x}，{y}），{deg}°"));
        })
        .Add("npc_face", "/npc_face <name> <degrees> (turn an NPC here)", async args =>
        {
            if (args.Length < 2) throw new ArgumentException(GmLang.T(() => "name and degrees", () => "名称与角度"));
            float deg = float.Parse(args[^1], System.Globalization.CultureInfo.InvariantCulture);
            if (!float.IsFinite(deg)) throw new ArgumentException(GmLang.T(() => "degrees: a finite number", () => "角度：有限数值"));
            string name = string.Join(' ', args[..^1]);
            KeyValuePair<uint, SpawnedNpc> found;
            lock (player.Npcs) found = player.Npcs.FirstOrDefault(n => n.Value.Npc.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
            if (found.Value is not { } npc) { await player.Commands!.Reply(GmLang.T(() => $"No NPC {name} here.", () => $"此处没有 NPC {name}。")); return; }
            lock (player.Npcs) player.Npcs.Remove(found.Key);
            player.RemoveBlocker(found.Key);
            await Send(player, InstanceProtocol.RemoveObject(found.Key), $"0x02bd remove npc 0x{found.Key:x} {npc.Npc.Name}");
            float rad = deg % 360 * MathF.PI / 180;
            await SpawnNpc(player, npc.Npc, npc.X, npc.Y, rad);
            await player.Commands!.Reply(GmLang.T(() => $"{ItemNamesZh.Name(npc.Npc.Name)} at ({npc.X}, {npc.Y}) faces {deg}° ({rad:0.###} rad).", () => $"{ItemNamesZh.Name(npc.Npc.Name)} 位于（{npc.X}，{npc.Y}），朝向 {deg}°（{rad:0.###} 弧度）。"));
        })
        // Probe: S→C 0x7b (open a UI) with any kind and its four u32s (16-waypoints.md §3; kind 0 = World panel).
        .Add("ui", "/ui <kind hex> [a] [b] [c] [d] (S→C 0x7b open a UI)", async args =>
        {
            if (args.Length == 0) throw new ArgumentException(GmLang.T(() => "which kind", () => "请指定类型"));
            byte kind = Convert.ToByte(args[0].Replace("0x", "", StringComparison.OrdinalIgnoreCase), 16);
            uint U(int i) => args.Length > i ? Convert.ToUInt32(args[i], args[i].StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? 16 : 10) : 0;
            await Send(player, InstanceWaypoints.OpenUi(kind, U(1), U(2), U(3), U(4)), $"0x007b open UI kind 0x{kind:x2} ({U(1)}, {U(2)}, {U(3)}, {U(4)})");
        })
        .Add("npcs", "/npcs (list NPCs here)", async _ =>
        {
            string list;
            lock (player.Npcs) list = string.Join(", ", player.Npcs.Select(n => $"0x{n.Key:x} {n.Value.Npc.Name} ({n.Value.X}, {n.Value.Y})"));
            await player.Commands!.Reply(list.Length == 0 ? GmLang.T(() => "No NPCs.", () => "没有 NPC。") : list);
        })
        .Add("pos", "/pos (your cell)", async _ =>
        {
            var (x, y) = player.Walk.Position(player.Clock.Elapsed.TotalSeconds);
            Console.WriteLine($"[gateway] {player.Connection.Remote} /pos ({x}, {y}) in {player.Layout.Id}");
            await player.Commands!.Reply(GmLang.T(() => $"({x}, {y}) in {player.Layout.Id}", () => $"（{x}，{y}），位于 {player.Layout.Id}"));
        })
        .Add("tp", "/tp <x> <y> | <+dx> <+dy> | <id> | <name> [n] | list [filter] (dev: teleport to a cell, a monster, NPC, transition, waypoint or captured object, e.g. /tp RhoaChest 2)",
            args => DevTeleport(player, args))
        .Add("mobs", "/mobs (list spawned monsters)", async _ =>
        {
            var buried = MonsterEmerge.Buried(player);
            var waiting = new HashSet<SpawnedMonster>(MonsterEmerge.Unrisen(player), ReferenceEqualityComparer.Instance);
            double now = player.Clock.Elapsed.TotalSeconds;
            List<string> listed = [.. player.Area.Monsters.Concat(buried).Select(m =>
                $"0x{m.Key:x} {m.Value.Label} {m.Value.Walk.Position(now)}" +
                (waiting.Contains(m.Value)
                    ? (buried.ContainsKey(m.Key) ? GmLang.T(() => " (buried)", () => "（埋地）") : GmLang.T(() => " (lurking)", () => "（潜伏）"))
                    : (m.Value.Aggro ? GmLang.T(() => " (chasing)", () => "（追击中）") : "")))];
            await player.Commands!.Reply(listed.Count == 0 ? GmLang.T(() => "No monsters.", () => "没有怪物。") : string.Join(GmLang.T(() => ", ", () => "，"), listed));
        })
        .Add("despawn", "/despawn [all | <id>] (default: the last one spawned)", async args =>
        {
            List<uint> ids = args.Length == 0 ? [.. player.Area.Monsters.Keys.Concat(MonsterEmerge.Buried(player).Keys).OrderBy(k => k).TakeLast(1)]
                : args[0].Equals("all", StringComparison.OrdinalIgnoreCase) ? [.. player.Area.Monsters.Keys, .. MonsterEmerge.Buried(player).Keys]
                : [Convert.ToUInt32(args[0], args[0].StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? 16 : 10)];
            if (ids.Count == 0) { await player.Commands!.Reply(GmLang.T(() => "No monsters.", () => "没有怪物。")); return; }
            foreach (uint id in ids)
            {
                bool removed = player.Area.Monsters.Remove(id) || MonsterEmerge.Buried(player).Remove(id);
                if (!removed) { await player.Commands!.Reply(GmLang.T(() => $"No monster 0x{id:x}.", () => $"没有怪物 0x{id:x}。")); continue; }
                await SendWorldRemoval(player, id, $"0x02bd remove monster 0x{id:x}");
            }
        })
        // Movement probes: walk (0x1ba, Positioned move with a speed) or teleport (0x1b7) a monster to a few cells from the player.
        .Add("mob_move", "/mob_move [id] [speed] (0x1ba toward you; default the last monster, speed 20)", async args =>
        {
            if (MonsterArg(player, args, 0) is not { } id) { await player.Commands!.Reply(GmLang.T(() => "No such monster.", () => "没有这只怪物。")); return; }
            string? sp = args.FirstOrDefault(a => !a.StartsWith("0x", StringComparison.OrdinalIgnoreCase));
            float speed = sp is null ? 20f : float.Parse(sp, System.Globalization.CultureInfo.InvariantCulture);
            var (x, y) = NextToPlayer(player);
            await Send(player, InstanceProtocol.MoveTo(id, x, y, speed), $"0x01ba move monster 0x{id:x} to ({x}, {y}) speed {speed}");
            player.Area.Monsters[id].Walk = player.NewMonsterWalk(id, x, y, player.Area.Monsters[id].Walk.Speed,
                LivingCollision.Size(player.Area.Monsters[id]), player.Area.Monsters[id].Rarity == MonsterRarity.Unique);
        })
        // Action probe: start the monster's Move action (0x1ab) toward the player, like the echo of a player's click. The skill
        // id is the player's Move (0x2909) unless given (hex); sequence 0xffff (the monster is not client-predicted).
        .Add("mob_walk", "/mob_walk [id] [skill hex] (0x1ab Move toward you)", async args =>
        {
            if (MonsterArg(player, args, 0) is not { } id) { await player.Commands!.Reply(GmLang.T(() => "No such monster.", () => "没有这只怪物。")); return; }
            string? sk = args.FirstOrDefault(a => !a.StartsWith("0x", StringComparison.OrdinalIgnoreCase));
            ushort skill = sk is null ? (ushort)0x2909 : Convert.ToUInt16(sk, 16);
            var (x, y) = NextToPlayer(player);
            (int X, int Y) from = player.Area.Monsters[id].Walk.Order(x, y, player.Clock.Elapsed.TotalSeconds);
            await Send(player, InstanceProtocol.ActionStarted(id, from.X, from.Y, x, y, skill, 0xffff, 0x0408),
                $"0x01ab monster 0x{id:x} action skill 0x{skill:x4} from {from} to ({x}, {y})");
        })
        // Animation probe: play animation index `id` on the nearest living monster (0x1b2 kind 0). The Animated handler
        // bounds-checks the index against the actor's animation count, so an out-of-range value is ignored.
        .Add("anim", "/anim <index> [speed] (0x1b2 kind 0: play an animation on the nearest monster)", async args =>
        {
            if (args.Length < 1 || !uint.TryParse(args[0], out uint index)) throw new ArgumentException(GmLang.T(() => "an animation index", () => "动画索引"));
            float speed = args.Length > 1 ? float.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 1f;
            var here = player.Walk.Position(player.Clock.Elapsed.TotalSeconds);
            uint? pick = player.Area.Monsters.Where(kv => kv.Value.Life > 0)
                .OrderBy(kv => Dist(here, kv.Value.Walk.Position(player.Clock.Elapsed.TotalSeconds)))
                .Select(kv => (uint?)kv.Key).FirstOrDefault();
            if (pick is not { } id) { await player.Commands!.Reply(GmLang.T(() => "No living monster nearby.", () => "附近没有存活的怪物。")); return; }
            await Send(player, InstanceProtocol.AnimationUpdate(id, 0, index, speed),
                $"0x01b2 monster 0x{id:x} play animation {index} at speed {speed}");
            await player.Commands!.Reply(GmLang.T(() => $"0x1b2 anim {index} (speed {speed}) -> monster 0x{id:x}", () => $"0x1b2 动画 {index}（速度 {speed}）-> 怪物 0x{id:x}"));
        })
        .Add("mob_mods", "/mob_mods [id] [mod …|pool] (a monster's mods; with mods: create it again with those affixes, e.g. /mob_mods Quick of_Flames)",
            args => MonsterModsCommand(player, args))
        .Add("mob_tp", "/mob_tp [id] (0x1b7 next to you; default the last monster)", async args =>
        {
            if (MonsterArg(player, args, 0) is not { } id) { await player.Commands!.Reply(GmLang.T(() => "No such monster.", () => "没有这只怪物。")); return; }
            var (x, y) = NextToPlayer(player);
            await Send(player, TeleportPacket(id, x, y), $"0x01b7 teleport monster 0x{id:x} to ({x}, {y})");
            player.Area.Monsters[id].Walk = player.NewMonsterWalk(id, x, y, player.Area.Monsters[id].Walk.Speed,
                LivingCollision.Size(player.Area.Monsters[id]), player.Area.Monsters[id].Rarity == MonsterRarity.Unique);
        })
        // One entity, any monster: its own actor skills (by the GrantedEffects Id the client shows), its life or its
        // animation, without its AI choosing them. The verb comes first so it reads as an action; the entity id (hex)
        // may lead or trail the verb, and without one the nearest living monster is used and named in the reply.
        .Add("entity", "/entity [id] <skills | skill <name or 0x skill id> | kill | life <pct> | anim <index> [speed] | list> (dev: one action of any monster; /entity skills names its own, /entity list shows what is near)",
            async args =>
        {
            string? prefix = args.Length > 0 && args[0].StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? args[0] : null;
            if (prefix is not null) args = args[1..];
            if (args.Length == 0) throw new ArgumentException(GmLang.T(() => "which action?", () => "请指定动作。"));
            string verb = args[0].ToLowerInvariant();
            if (verb is "skill" or "life" or "anim" && args.Length < 2) throw new ArgumentException(GmLang.T(() => $"{verb} needs a value", () => $"{verb} 需要一个值"));
            double now = player.Clock.Elapsed.TotalSeconds;
            var here = player.Walk.Position(now);
            uint? id = null;
            string? idText = verb switch
            {
                "skill" or "life" => args.Length > 2 && args[2].StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                    ? args[2] : null,
                "kill" => args.Length > 1 && args[1].StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                    ? args[1] : null,
                "anim" => args.Length > 2 && args[^1].StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                    ? args[^1] : null,
                _ => null,
            };
            idText = prefix ?? idText;
            if (idText is not null)
            {
                uint parsed = Convert.ToUInt32(idText, 16);
                if (player.Area.Monsters.ContainsKey(parsed)) id = parsed;
                if (id is null) { await player.Commands!.Reply(GmLang.T(() => $"No monster {idText}.", () => $"没有怪物 {idText}。")); return; }
            }
            if (verb == "list")
            {
                List<string> listed = [.. player.Area.Monsters.Where(kv => kv.Value.Life > 0)
                    .OrderBy(kv => Dist(here, kv.Value.Walk.Position(now))).Take(12)
                    .Select(kv => $"0x{kv.Key:x} {kv.Value.Label} {kv.Value.Walk.Position(now)} "
                        + $"{(ulong)kv.Value.Life * 100 / Math.Max(1u, kv.Value.MaxLife)}%")];
                await player.Commands!.Reply(listed.Count == 0 ? GmLang.T(() => "No living monsters.", () => "没有存活的怪物。") : string.Join(", ", listed));
                return;
            }
            if (id is null)
                id = player.Area.Monsters.Where(kv => kv.Value.Life > 0)
                    .OrderBy(kv => Dist(here, kv.Value.Walk.Position(now)))
                    .Select(kv => (uint?)kv.Key).FirstOrDefault();
            if (id is null) { await player.Commands!.Reply(GmLang.T(() => "No living monster here; give an id (/mobs lists them).", () => "此处没有存活的怪物；请提供 id（/mobs 可列出）。")); return; }
            SpawnedMonster m = player.Area.Monsters[id.Value];
            string who = $"0x{id:x} {m.Label}";
            switch (verb)
            {
                case "skills":
                    var actions = MonsterActions.Names(player, id.Value);
                    await player.Commands!.Reply(actions is { Count: > 0 }
                        ? (GmLang.Zh ? $"{who}：{string.Join("、", actions)}" : $"{who}: {string.Join(", ", actions)}")
                        : GmLang.T(() => $"{who}: the server knows no skill of its actor.", () => $"{who}：服务器不知道其行动者的任何技能。"));
                    return;
                case "skill":
                    if (!args[1].StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                    {
                        bool taken = await MonsterActions.Use(player, id.Value, args[1]);
                        await player.Commands!.Reply(taken ? GmLang.T(() => $"{who}: {args[1]}.", () => $"{who}：{args[1]}。")
                            : GmLang.T(() => $"{who}: it does not carry \"{args[1]}\" (see /entity skills).", () => $"{who}：它没有携带 \"{args[1]}\"（参见 /entity skills）。"));
                        return;
                    }
                    ushort skill = Convert.ToUInt16(args[1], 16);
                    var (x, y) = NextToPlayer(player);
                    (int X, int Y) from = m.Walk.Order(x, y, now);
                    await Send(player, InstanceProtocol.ActionStarted(id.Value, from.X, from.Y, x, y, skill, 0xffff, 0x0408),
                        $"0x01ab monster 0x{id:x} action skill 0x{skill:x4} from {from} to ({x}, {y})");
                    await player.Commands!.Reply(GmLang.T(() => $"{who}: action 0x{skill:x4} (the clip only; the server owes no hit).", () => $"{who}：动作 0x{skill:x4}（仅播放动画，服务器不结算命中）。"));
                    return;
                case "kill":
                    if (!m.Hostile) { await player.Commands!.Reply(GmLang.T(() => $"{who}: not a hostile monster.", () => $"{who}：不是敌对怪物。")); return; }
                    // The /kill command owns the normal death path (experience, drops and quests; a boss's stage skipped).
                    await player.Commands!.RunAsync($"/kill 0x{id:x}");
                    return;
                case "life":
                    if (args.Length < 2 || !int.TryParse(args[1], out int percent) || percent is < 1 or > 100)
                    { await player.Commands!.Reply(GmLang.T(() => "A life percentage, 1 to 100.", () => "生命百分比，1 到 100。")); return; }
                    uint life = (uint)Math.Max(1, (ulong)m.MaxLife * (ulong)percent / 100);
                    m.Life = life;
                    await Send(player, InstanceProtocol.LifeUpdate(id.Value, life), $"0x01b1 monster 0x{id:x} life {life}");
                    await player.Commands!.Reply(GmLang.T(() => $"{who}: life {percent}%.", () => $"{who}：生命 {percent}%。"));
                    return;
                case "anim":
                    if (args.Length < 2 || !uint.TryParse(args[1], out uint index))
                    { await player.Commands!.Reply(GmLang.T(() => "An animation index and, optionally, its speed.", () => "动画索引，可选附带速度。")); return; }
                    float speed = args.Length > 2 && args[2] != idText
                        ? float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : 1f;
                    await Send(player, InstanceProtocol.AnimationUpdate(id.Value, 0, index, speed),
                        $"0x01b2 monster 0x{id:x} play animation {index} at speed {speed}");
                    await player.Commands!.Reply(GmLang.T(() => $"{who}: animation {index} at speed {speed}.", () => $"{who}：动画 {index}，速度 {speed}。"));
                    return;
            }
            await player.Commands!.Reply(GmLang.T(() => $"{who}: verbs: skills, skill <name|0xskill> [id], kill [id], life <pct> [id], ", () => $"{who}：可用子命令：skills、skill <名称|0x技能> [id]、kill [id]、life <百分比> [id]、")
                + GmLang.T(() => "anim <index> [speed] [id], list.", () => "anim <索引> [速度] [id]、list。"));
        }, "entity")
        .Add("ai", "/ai [on|off] (monsters chase you when you come near; emerge monsters rise either way)", async args =>
        {
            if (args.Length > 0) player.AiEnabled = !args[0].Equals("off", StringComparison.OrdinalIgnoreCase);
            await player.Commands!.Reply(GmLang.T(() => $"Monster AI is {(player.AiEnabled ? "on" : "off")}.", () => $"怪物 AI 为{(player.AiEnabled ? "开" : "关")}。"));
        }).Build();
    }
}
