using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Storage;
using AccountCharacter = GameServer.Core.Accounts.Character;

public static class PrestigeRetirement
{
    const string CampaignSkip = "skip-campaign:applied";
    const string SkipInPreviousLife = "prestige.previousCampaignSkip";

    public static PrestigeHistory History(string character) =>
        PrestigeRules.Read(CharacterSaves.ModuleData(character, PrestigeRules.Key));

    public static bool HasEarnedKitava(CharacterSaves.Save save) =>
        save.QuestFlags?.Contains(Quests.EndGameAvailable) == true &&
        (save.ModuleData?.ContainsKey(CampaignSkip) != true || save.ModuleData.ContainsKey(SkipInPreviousLife));

    public static string? InventoryRefusal(Player player)
    {
        if (player.Character.Name is not { } name || CharacterSaves.Load(name) is not { } save)
            return PrestigeMod.T("The character has no saved life to retire.", "该角色没有可转生的存档周目。");
        var catalog = Game.ItemsFor(player);
        return InventoryRefusal(save, StarterKit(catalog, player.Character.ClassRow), catalog);
    }

    public static string? Check(Player player, PrestigeSettings settings, int expectedRank, PrestigeReward choice) =>
        Evaluate(player, settings, expectedRank, choice, apply: false);

    // Only the final-save CharacterAtRest subscriber calls Apply. An area transfer never enters this path.
    public static string? Apply(Player player, PrestigeSettings settings, int expectedRank, PrestigeReward choice) =>
        Evaluate(player, settings, expectedRank, choice, apply: true);

    static string? Evaluate(Player player, PrestigeSettings settings, int expectedRank, PrestigeReward choice, bool apply)
    {
        var identity = player.Character;
        if (!player.HasClient || identity.Id is not Guid id || string.IsNullOrEmpty(identity.Account)
            || string.IsNullOrEmpty(identity.Name) || string.IsNullOrEmpty(identity.League))
            return PrestigeMod.T("Prestige needs a signed-in player character.", "转生需要一个已登录的玩家角色。");
        if (player.PlayerLife == 0 || player.TransferAccepted || player.PendingTransfer is not null ||
            player.BuildImport.HasPending || player.BuildImport.Confirmed is not null || player.BuildFinalized)
            return PrestigeMod.T("Finish any area transfer or build import and return alive.", "请先完成区域切换或构筑导入，并在存活状态下返回。");
        if (!apply && (player.Closed || player.LeavingArea)) return PrestigeMod.T("Wait for this area to finish loading.", "请等待该区域载入完成。");
        if (apply && (!player.Closed || Program.InGame.Keys.Any(other =>
                !ReferenceEquals(other, player) && !other.Closed && other.Character.Id == id)))
            return PrestigeMod.T("The previous life is still in use.", "上一个周目仍在使用中。");

        return Saves.Atomically(() =>
        {
            var accounts = new SqliteAccountStore(Saves.Db);
            var record = accounts.GetCharacter(id);
            if (record is null || record.Name != identity.Name || record.League != identity.League ||
                record.HardcoreDeath is not null || identity.HardcoreDeathRecorded ||
                !(Guid.TryParse(identity.Account, out var accountId) && record.AccountId == accountId ||
                  string.Equals(accounts.GetAccount(record.AccountId)?.Name, identity.Account, StringComparison.OrdinalIgnoreCase)))
                return PrestigeMod.T("The character, owner or league has changed.", "角色、所属账号或联盟已变更。");
            if (CharacterSaves.Load(record.Name) is not { } save) return PrestigeMod.T("The character has no saved life to retire.", "该角色没有可转生的存档周目。");

            var history = PrestigeRules.Read(save.ModuleData?.GetValueOrDefault(PrestigeRules.Key));
            if (history.Rank != expectedRank) return PrestigeMod.T("Your prestige rank changed. Open a new preview.", "你的转生等阶已变化，请重新打开预览。");
            int level = CharacterSaves.LevelOf(save, record.Level);
            bool kitava = HasEarnedKitava(save);
            string? refusal = PrestigeRules.Eligibility(settings, history, level, kitava) ??
                PrestigeRules.RewardError(settings, history, choice);
            if (refusal is not null) return refusal;
            var stash = Game.PersonalStashOf(player);
            long gold = (choice == PrestigeReward.Gold ? PrestigeRules.RewardValue(settings, history.Rank + 1, choice) : 0L) +
                (save.Gold ?? 0u);
            // AddGold saturates at uint.MaxValue and cannot distinguish an exact credit from a clipped one.
            // Keep one gold of headroom so a concurrent credit can never silently short-pay the reward.
            if (gold > 0 && gold + stash.Gold >= uint.MaxValue)
                return PrestigeMod.T("Spend some league gold before taking this reward.", "领取该奖励前请先花掉一部分联盟金币。");
            var catalog = Game.ItemsFor(player);
            int classRow = Game.SkillsFor(player).RowOfClass((int)record.Class);
            if (classRow != identity.ClassRow) return PrestigeMod.T("The character's class changed.", "角色职业已变更。");
            var starter = StarterKit(catalog, classRow);
            if (InventoryRefusal(save, starter, catalog) is { } items) return items;
            if (!apply) return null;

            string ascendancy = save.MainAscendancy?.Selection is { } selected
                ? Game.Ascendancies.Find(selected)?.Name ?? selected.Id : record.Class.ToString();
            var next = PrestigeRules.Retire(settings, history, level, kitava, ascendancy, choice);
            Reset(accounts, record, save, starter, next);
            if (gold > 0 && stash.AddGold(gold) == uint.MaxValue)
                throw new InvalidOperationException(PrestigeMod.T("Your league gold balance changed. Retirement was rolled back.", "你的联盟金币余额已变化，转生已回滚。"));
            // Another character may still pin this shared stash. Force the gold and the new life to disk together.
            Saves.FlushSession(record.Name, identity.Account, identity.League);
            return null;
        });
    }

    static void Reset(SqliteAccountStore accounts, AccountCharacter record, CharacterSaves.Save previous,
        CharacterSaves.Save starter, PrestigeHistory next)
    {
        string name = record.Name;
        var fresh = NewLife(previous, starter, next);
        CharacterSaves.Write(name, fresh);
        accounts.UpdateCharacter(record with { Level = 1, AreaId = AccountService.StartingArea, LastTown = null });
        CharacterSaves.ForgetExperience(name);
        PlayerInventories.Invalidate(name);
        CharacterEquipmentState.Replaced(name);
    }

    static bool PersonalInventory(byte row) => row == PlayerInventories.MainInventory ||
        row == PlayerInventories.Cursor || row == PlayerInventories.ExpandedInventory || CharacterBuildImports.Replaced.Contains(row);

    // PlayerInventories.StartKit is private and only runs for a missing save. Use its class rows and native
    // item construction, so retiring never needs to set aside a full character save to force a first login.
    static CharacterSaves.Save StarterKit(ItemCatalog catalog, int classRow)
    {
        if (Environment.GetEnvironmentVariable("Game_START_ITEMS") == "0") return new([]);
        var definition = ClientTables.Table("Characters")[classRow];
        var gems = ClientTables.Table("SkillGems");
        Item Make(ItemCatalog.BaseType? type) => type is { Supported: true } ? ItemCatalog.Create(type)
            : throw new InvalidDataException(PrestigeMod.T("An item in the class starter kit is unavailable.", "职业初始套装中有物品不可用。"));
        CharacterSaves.SavedItem Gem(string column) =>
            CharacterSaves.ToSaved(Make(catalog.Row(gems[definition.Int(column)].Int("BaseItemTypesKey"))));
        var weapon = catalog.Row(definition.Ints("StartWeapons").First());
        if (weapon is not { Supported: true }) throw new InvalidDataException(PrestigeMod.T("The class starter weapon is unavailable.", "职业初始武器不可用。"));
        var life = CharacterSaves.ToSaved(Make(catalog.Find("Metadata/Items/Flasks/FlaskLife1")), catalog.Mods);
        var mana = CharacterSaves.ToSaved(Make(catalog.Find("Metadata/Items/Flasks/FlaskMana1")), catalog.Mods);
        var wisdom = CharacterSaves.ToSaved(Make(catalog.Find("Metadata/Items/Currency/CurrencyIdentification")), catalog.Mods) with { StackSize = 3 };
        return new(new()
        {
            [PlayerInventories.Flask] = [new(1, 0, 0, life), new(2, 1, 0, life), new(3, 4, 0, mana)],
            [PlayerInventories.MainInventory] = [new(4, 0, 0, wisdom)]
        }, StartWeapon: CharacterSaves.ToSaved(ItemCatalog.Create(weapon, [new(SocketColour.White), new(SocketColour.White)], [2]), catalog.Mods),
            Tutorial: new(Gem("StartSkillGem"), Gem("StartSupportGem"), Id: Guid.NewGuid().ToString("N")));
    }

    static string? InventoryRefusal(CharacterSaves.Save save, CharacterSaves.Save starter, ItemCatalog catalog)
    {
        if (save.Inventories is null) return PrestigeMod.T("The character's saved inventories could not be read.", "无法读取该角色的存档背包。");
        if (save.StartWeapon is { } pendingWeapon &&
            (starter.StartWeapon is not { } expected || !SameStarter(pendingWeapon, expected, "")))
            return PrestigeMod.T("Collect the nonstandard weapon waiting on the Twilight Strand and bank it before retiring.", "转生前请先取回留在暮光海滩的非标准武器并存入仓库。");
        if (save.Tutorial is { } old && (!old.SkillClaimed && (starter.Tutorial is null ||
                !SameItem(old.SkillGem, starter.Tutorial.SkillGem)) || !old.SupportClaimed &&
                (starter.Tutorial is null || !SameItem(old.SupportGem, starter.Tutorial.SupportGem))))
            return PrestigeMod.T("Collect the nonstandard gems waiting in the Twilight Strand tutorial and bank them before retiring.", "转生前请先取回留在暮光海滩教学中的非标准宝石并存入仓库。");
        var allowance = starter.Inventories.Values.SelectMany(list => list).Select(p => p.Item).ToList();
        if (starter.StartWeapon is { } weapon) allowance.Add(weapon);
        if (starter.Tutorial is { } tutorial) { allowance.Add(tutorial.SkillGem); allowance.Add(tutorial.SupportGem); }
        foreach (var (row, entries) in save.Inventories)
        {
            if (!PersonalInventory(row)) continue;
            foreach (var entry in entries)
            {
                var item = entry.Item;
                var type = catalog.ByHash(item.Type);
                if (type is null) return PrestigeMod.T($"Store the unrecognized item in inventory {row} before retiring.", $"转生前请先将背包第 {row} 格中无法识别的物品存入仓库。");
                if (type.Class == "QuestItem" && type.Quest is { LeagueFlag: null } quest &&
                    type.Id.StartsWith("Metadata/Items/QuestItems/", StringComparison.Ordinal) &&
                    new[] { quest.Grant, quest.Extra, quest.Remove, quest.Use }.Any(flag =>
                        flag is { Length: > 2 } && flag[0] == 'a' && char.IsAsciiDigit(flag[1])) &&
                    SameItem(item, CharacterSaves.ToSaved(ItemCatalog.Create(type), catalog.Mods))) continue;
                int match = allowance.FindIndex(candidate => item.Type == candidate.Type &&
                    item.StackSize <= candidate.StackSize && SameStarter(item, candidate, type.Class));
                if (match < 0)
                    return PrestigeMod.T($"Store or remove {type.Name} (inventory {row}) before retiring. Check your gear, weapon swap, flasks, jewels, gems, bags and cursor.", $"转生前请先存放或移除 {type.Name}（背包第 {row} 格）。请检查装备、武器切换栏、药剂、珠宝、宝石、背包与鼠标光标。");
                int left = allowance[match].StackSize - item.StackSize;
                if (left == 0) allowance.RemoveAt(match);
                else allowance[match] = allowance[match] with { StackSize = (ushort)left };
            }
        }
        return null;
    }

    static bool SameItem(CharacterSaves.SavedItem first, CharacterSaves.SavedItem second) =>
        JsonSerializer.Serialize(first, CharacterSaves.Opts) == JsonSerializer.Serialize(second, CharacterSaves.Opts);

    static bool SameStarter(CharacterSaves.SavedItem item, CharacterSaves.SavedItem starter, string itemClass)
    {
        var expected = starter with { StackSize = item.StackSize,
            Charges = itemClass is "LifeFlask" or "ManaFlask" ? item.Charges : starter.Charges };
        // A class's starting weapon can naturally roll its implicit. Never surrender a modified or socketed weapon.
        if (expected.Mods is { Count: > 0 } implicitMods && item.Mods is { } actual && actual.Count == implicitMods.Count &&
            actual.Zip(implicitMods).All(pair => pair.First.Id == pair.Second.Id &&
                pair.First.Section == ModSection.Implicit && pair.Second.Section == ModSection.Implicit))
            expected = expected with { Mods = actual };
        return SameItem(item, expected);
    }

    internal static CharacterSaves.Save NewLife(CharacterSaves.Save previous, CharacterSaves.Save starter, PrestigeHistory history)
    {
        var moduleData = new Dictionary<string, string>(previous.ModuleData ?? []);
        // The skip mod keeps a once-per-character marker. A real Kitava kill in a later life can still qualify.
        if (moduleData.ContainsKey(CampaignSkip)) moduleData[SkipInPreviousLife] = "1";
        else moduleData.Remove(SkipInPreviousLife);
        // Import intentions otherwise replay the previous bandit choice and extra passive points on login.
        foreach (string key in new[] { ImportedProgress.BanditKey, ImportedProgress.PointsKey, "Game.Golems",
                     "Game.SummonedMinions", "Game.SkillBar.Unassigned" })
            moduleData.Remove(key);
        moduleData[PrestigeRules.Key] = PrestigeRules.Write(history);

        // A map device, harvest bench or another mod may be holding items for this character. Keep their ids.
        var inventories = previous.Inventories.Where(pair => !PersonalInventory(pair.Key)).ToDictionary();
        var used = inventories.Values.SelectMany(items => items).Select(item => item.Id).ToHashSet();
        uint nextId = 0;
        foreach (var (row, items) in starter.Inventories)
        {
            var placed = new List<CharacterSaves.SavedPlacement>();
            foreach (var item in items)
            {
                while (!used.Add(checked(++nextId))) { }
                placed.Add(item with { Id = nextId });
            }
            inventories.Add(row, placed);
        }
        return starter with
        {
            Experience = 0, Inventories = inventories, Waypoints = previous.Waypoints,
            PortalCosmetic = previous.PortalCosmetic, Cosmetics = previous.Cosmetics, SkillCosmetics = previous.SkillCosmetics,
            HideoutPlacements = previous.HideoutPlacements, MonsterStatues = previous.MonsterStatues,
            Sulphite = previous.Sulphite, AtlasPassivePresets = previous.AtlasPassivePresets,
            AtlasPassivePoints = previous.AtlasPassivePoints, SelectedAtlasLayout = previous.SelectedAtlasLayout,
            ModuleData = moduleData, Unknown = previous.Unknown
        };
    }
}
