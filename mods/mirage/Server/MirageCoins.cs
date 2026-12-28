using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Mirage;

/// <summary>
/// The Djinn coins of 3.28's Mirage league, which the 3.29 client still has (BaseItemTypes 5294-5298, CurrencyItems
/// 1913-1917): where they drop and what they do.
/// <list type="bullet">
/// <item>Coins of Power, Knowledge and Skill (poewiki Imbued gem: "Corrupts a level 20 Skill Gem, Imbuing it with a
/// random Strength/Intelligence/Dexterity Support effect"; "Monsters spawned by Astral Anomalies in Mirage Area have a
/// rare chance to drop a Coin of Power" for Ruzhan's sigil, Knowledge for Navira's, Skill for Kelari's).</item>
/// <item>Coin of Restoration ("Restores an Afarud Unique item to its past Maraketh form"; drops in a Mirage while a wish
/// is active) and Coin of Desecration ("Twists a Maraketh Unique item into its Afarud form, Corrupting it and adding an
/// Implicit Modifier"; drops from the Beyond's monsters and bosses in a Mirage).</item>
/// </list>
/// No drop rate was published: the settings' defaults are estimates (GGG: "you definitely could get one or more a day at
/// a reasonable rate if you're playing quite a bit").
/// </summary>
static class MirageCoins
{
    const string Power = "Metadata/Items/Currency/CurrencyWishSupportGemRed";
    const string Knowledge = "Metadata/Items/Currency/CurrencyWishSupportGemBlue";
    const string Skill = "Metadata/Items/Currency/CurrencyWishSupportGemGreen";
    const string Restoration = "Metadata/Items/Currency/CurrencyWishConvertUnique";
    const string Desecration = "Metadata/Items/Currency/CurrencyWishConvertUniqueCorrupt";

    /// <summary>The settings' chances are per this many kills.</summary>
    public const int Per = 100_000;

    /// <summary>A Beyond boss's (Ghorr, Beidat, K'tash) chance against its demons'.</summary>
    const int BeyondBossTimes = 25;

    // ClientStrings rows + 1: the client's item errors.
    const ushort ItemNotSkillGem = 1221, NotActiveSkillGem = 7079, GemNotLevel20 = 5209, GemAlreadyImbued = 8304;
    const ushort TargetNotUnique = 2427, WrongUnique = 2428, TargetVestigial = 4561, Unusable = 1203;

    /// <summary>The supports a coin never gives, by BaseItemTypes Id: the hybrid ones (poewiki Imbued gem) and Cast when
    /// Damage Taken.</summary>
    static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase)
    {
        "Metadata/Items/Gems/SupportGemFlamewood", "Metadata/Items/Gems/SupportGemShockwave",
        "Metadata/Items/Gems/SupportGemImpendingDoom", "Metadata/Items/Gems/SupportGemImpendingDoomRoyale",
        "Metadata/Items/Gems/SupportGemKineticInstability", "Metadata/Items/Gems/SupportGemLivingLightning",
        "Metadata/Items/Gems/SupportGemDeathmark",   // Predator
        "Metadata/Items/Gems/SupportGemPrismaticBurst", "Metadata/Items/Gems/SupportGemSacredWisps",
        "Metadata/Items/Gems/SupportGemWindburst", "Metadata/Items/Gems/SupportGemCastOnDamageTaken",
    };

    // ── Drops ──────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>A Mirage's kill: an anomaly's monster may drop the coin of each chosen wish's djinn, any monster a Coin of
    /// Restoration, a Beyond demon or boss a Coin of Desecration.</summary>
    /// <param name="hasWishes">Whether the mirage has at least one active chosen wish.</param>
    /// <param name="djinns">Distinct non-zero djinn ids of the mirage's chosen wishes.</param>
    /// <param name="anomalous">The monster came from one of the Mirage's anomalies.</param>
    public static void Drops(DropRoll roll, bool hasWishes, int[] djinns, bool anomalous)
    {
        if (roll.Cancel || !hasWishes) return;
        var settings = MirageMod.Settings;
        var rng = Random.Shared;
        if (anomalous && settings.coin_chance > 0)
            for (int i = 0; i < djinns.Length; i++)
                if (CoinOf(djinns[i]) is { } coin && rng.Next(Per) < settings.coin_chance) Add(roll, coin);
        if (settings.restoration_chance > 0 && rng.Next(Per) < settings.restoration_chance) Add(roll, Restoration);
        if (settings.desecration_chance > 0 && BeyondCatalog.IsBeyondVariety(roll.Monster.VarietyId)
            && rng.Next(Per) < (long)settings.desecration_chance * (BeyondCatalog.ByBossVariety(roll.Monster.VarietyId) is null ? 1 : BeyondBossTimes))
            Add(roll, Desecration);
    }

    static string? CoinOf(int djinn) => djinn switch
    {
        MirageData.Ruzhan => Power,
        MirageData.Navira => Knowledge,
        MirageData.Kelari => Skill,
        _ => null,
    };

    static void Add(DropRoll roll, string id)
    {
        roll.Items.Add(id);
        MirageMod.Log($"Mirage: {roll.Monster.Name} drops {id[(id.LastIndexOf('/') + 1)..]}");
    }

    // ── Use ────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary><see cref="GameEvents.CurrencyUse"/>: the five coins. Anything else is left to the game.</summary>
    public static Task Use(CurrencyUseContext context)
    {
        var items = ItemsFor(context.Player);
        switch (items.ByHash(context.Currency.TypeHash)?.Id)
        {
            case Power: Imbue(context, colour: 1, "Coin of Power"); break;
            case Skill: Imbue(context, colour: 2, "Coin of Skill"); break;
            case Knowledge: Imbue(context, colour: 3, "Coin of Knowledge"); break;
            case Restoration: Convert(context, desecrate: false); break;
            case Desecration: Convert(context, desecrate: true); break;
        }
        return Task.CompletedTask;
    }

    static void Refuse(CurrencyUseContext context, string why, ushort? error)
    {
        context.Refusal = why;
        context.ErrorCode = error;
    }

    /// <summary>A coin of Power (strength, 1), Skill (dexterity, 2) or Knowledge (intelligence, 3): a level 20 active
    /// skill gem, not corrupted nor imbued, is corrupted and imbued with a random support of that colour that can
    /// support it.</summary>
    static void Imbue(CurrencyUseContext context, int colour, string coin)
    {
        var player = context.Player;
        var target = context.Target;
        var items = ItemsFor(player);
        if (items.ByHash(target.TypeHash) is not { } type || items.Gem(type) is not { } gem)
        {
            Refuse(context, $"{coin} needs a skill gem", ItemNotSkillGem);
            return;
        }
        if (gem.IsSupport)
        {
            Refuse(context, $"{coin} needs an active skill gem", NotActiveSkillGem);
            return;
        }
        if (target.SupportGemIndex != 0)
        {
            Refuse(context, $"{coin}: the gem is already imbued", GemAlreadyImbued);
            return;
        }
        if (target.Vestigial)
        {
            Refuse(context, $"{coin} cannot change a Vestigial item", TargetVestigial);
            return;
        }
        if (target.Corrupted)
        {
            Refuse(context, $"{coin} cannot change a corrupted gem", InstanceItems.ItemErrorTargetCorrupted);
            return;
        }
        if (items.GemLevel(target) != 20)
        {
            Refuse(context, $"{coin} needs a level 20 gem", GemNotLevel20);
            return;
        }
        var pool = Pool(player, colour, gem.Variant(target.GemVariant).Effect);
        if (pool.Count == 0)
        {
            Refuse(context, $"{coin}: no support of its colour can support this gem", Unusable);
            return;
        }
        var (index, name) = pool[context.Random.Next(pool.Count)];
        context.Result = target with { Corrupted = true, SupportGemIndex = (ushort)index };
        if (!context.Preview)
            MirageMod.Log($"Mirage: {CharacterName(player)} imbues {type.Name} with {name} ({coin})");
    }

    /// <summary>The IndexableSupportGems rows a coin of the colour can give a skill: supports of that colour (not
    /// awakened, not the excluded hybrids) whose effects the league allows and of which one supports the skill.</summary>
    static List<(int Index, string Name)> Pool(Player player, int colour, int active)
    {
        var items = ItemsFor(player);
        var skills = SkillsFor(player);
        var rules = LeagueFor(player).Rules;
        var pool = new List<(int, string)>();
        foreach (var (id, index) in GemSources.ImbuedSupports(items))
        {
            if (items.ById(id) is not { } type || items.Gem(type) is not { IsSupport: true, IsVaalOrAwakened: false } gem
                || gem.Colour != colour || Excluded.Contains(type.Id) || !rules.AllowsGemBase(type.Id)) continue;
            var effects = Supports.RandomSupportEffects(index);
            // LocalExile applies an imbue only when all of its effects are supports (GemSupports, AddImbuedSupport).
            if (effects.Count == 0 || effects.Any(e => Supports.Of(e) is not { Support: true }
                    || !rules.AllowsGemEffect(skills.EffectId(e)))) continue;
            // The game's own rule for a linked support (skill types, weapons), at the imbue's level.
            if (Supports.Resolve(active, effects.Select(e => new GemSupports.Candidate(e, 1, 0, 0)), skills).Count > 0)
                pool.Add((index, type.Name));
        }
        return pool;
    }

    /// <summary>A Coin of Restoration turns an Afarud unique into its Restored Maraketh pair; a Coin of Desecration turns
    /// a Restored Maraketh unique into its Afarud pair, corrupted, with a corrupted implicit added. New rolls; the
    /// sockets, links, quality and its type, item level, enchantments, influences, split state, Memory Strands,
    /// Intangibility, identified state, skin transfer, note, content data and (up to) a Foulborn's number of mutations
    /// carry over; a foil's style (RelicStyle) does not.</summary>
    static void Convert(CurrencyUseContext context, bool desecrate)
    {
        string coin = desecrate ? "Coin of Desecration" : "Coin of Restoration";
        var player = context.Player;
        var target = context.Target;
        var items = ItemsFor(player);
        var uniques = UniquesFor(player);
        if (target.Vestigial)
        {
            Refuse(context, $"{coin} cannot change a Vestigial item", TargetVestigial);
            return;
        }
        if (target.Corrupted)
        {
            Refuse(context, $"{coin} cannot change a corrupted item", InstanceItems.ItemErrorTargetCorrupted);
            return;
        }
        if (target.Rarity != ItemRarity.Unique || uniques.NameOf(target) is not { } name)
        {
            Refuse(context, $"{coin} needs a unique", TargetNotUnique);
            return;
        }
        var (from, to) = desecrate ? (MirageAfarud.Restored, MirageAfarud.Afarud) : (MirageAfarud.Afarud, MirageAfarud.Restored);
        int pair = Array.FindIndex(from, n => UniqueCatalog.NameKey(n) == UniqueCatalog.NameKey(name));
        if (pair < 0)
        {
            Refuse(context, $"{coin} needs {(desecrate ? "a Restored Maraketh" : "an Afarud")} unique", WrongUnique);
            return;
        }
        string other = to[pair];
        if (uniques.Create(other, context.Random) is not { } created)
        {
            Refuse(context, $"{other} is not in the unique catalog", null);
            return;
        }
        if (target.Foulborn)
        {
            // The pair's Foulborn form: up to the same number of mutations (it may have fewer to give), or no conversion
            // (the coin is kept).
            int mutations = target.Mods.Count(m => items.Mods.ByHash(m.Hash)?.Id.StartsWith("MutatedUnique", StringComparison.Ordinal) == true);
            if (MutatedUniqueCatalog.Mutate(created, other, Math.Max(1, mutations), items.Mods, context.Random) is not { } foulborn)
            {
                Refuse(context, $"{other} has no Foulborn form", Unusable);
                return;
            }
            created = foulborn;
        }
        if (items.ByHash(target.TypeHash) is not { } oldBase || items.ByHash(created.TypeHash) is not { } newBase
            || newBase.Width != oldBase.Width || newBase.Height != oldBase.Height)
        {
            Refuse(context, $"{other} cannot take this item's size", null);
            return;
        }
        // The target's enchantments first, as an item lists them: a corrupted implicit goes after them and the implicits.
        var result = created with
        {
            ItemLevel = target.ItemLevel, Quality = target.Quality, AlternateQualityType = target.AlternateQualityType,
            Identified = target.Identified, SkinTransferSource = target.SkinTransferSource, Sockets = target.Sockets, Links = target.Links,
            Influences = target.Influences | created.Influences, Split = target.Split || created.Split,
            MemoryStrands = target.MemoryStrands, Intangibility = target.Intangibility,
            ContentData = MergeContentData(target.ContentData, created.ContentData), Note = target.Note,
            Mods = [.. target.Mods.Where(m => m.Section == ModSection.Enchant), .. created.Mods.Where(m => m.Section != ModSection.Enchant)],
        };
        // After the mutation and the target's enchantments, whose modifiers can change how many sockets the item takes.
        if (target.Sockets.Count > CurrencyEffects.LocalSocketCapacity(result, newBase, items.Mods))
        {
            Refuse(context, $"{other} cannot take this item's sockets", null);
            return;
        }
        if (desecrate)
        {
            if (RollCorruptedImplicit(player, newBase, result, context.Random) is not { } implicitMod)
            {
                Refuse(context, $"{coin}: no corrupted implicit for {other}", Unusable);
                return;
            }
            var mods = result.Mods.ToList();
            int last = mods.FindLastIndex(m => m.Section is ModSection.Implicit or ModSection.Enchant);
            mods.Insert(last + 1, implicitMod);
            result = result with { Mods = mods, Corrupted = true };
        }
        context.Result = result;
        if (!context.Preview)
            MirageMod.Log($"Mirage: {CharacterName(player)} turns {name} into {other} ({coin})");
    }

    static IReadOnlyDictionary<string, string>? MergeContentData(
        IReadOnlyDictionary<string, string>? targetData,
        IReadOnlyDictionary<string, string>? createdData)
    {
        if (createdData is null || createdData.Count == 0) return targetData;
        if (targetData is null || targetData.Count == 0) return createdData;
        var merged = new Dictionary<string, string>(targetData, StringComparer.Ordinal);
        foreach (var (key, value) in createdData) merged[key] = value;
        return merged;
    }

    static ItemMod? RollCorruptedImplicit(Player player, ItemCatalog.BaseType baseType, Item result, Random random)
    {
        var items = ItemsFor(player);
        var rolls = RollsFor(player);
        var existing = new List<ModCatalog.Mod>();
        foreach (var m in result.Mods)
            if (m.Section == ModSection.Implicit && items.Mods.ByHash(m.Hash) is { } row) existing.Add(row);
        if (existing.Count == 0)
            return rolls.RollCorruptedImplicit(baseType, result.ItemLevel, random, null, result);
        var pool = rolls.CorruptedImplicitPool(baseType, result.ItemLevel, null, result);
        long total = 0;
        var eligible = new List<(ModCatalog.Mod Mod, int Weight)>(pool.Count);
        foreach (var entry in pool)
        {
            bool conflicts = false;
            foreach (var cur in existing)
                if (cur.Hash == entry.Mod.Hash || SharesFamily(cur.Families, entry.Mod.Families))
                {
                    conflicts = true;
                    break;
                }
            if (conflicts) continue;
            eligible.Add(entry);
            total += entry.Weight;
        }
        if (total <= 0) return null;
        long pick = random.NextInt64(total);
        foreach (var (mod, weight) in eligible)
        {
            if (pick < weight) return mod.Roll(ModSection.Implicit, random);
            pick -= weight;
        }
        return null;
    }

    static bool SharesFamily(IReadOnlyList<int> a, IReadOnlyList<int> b)
    {
        for (int i = 0; i < a.Count; i++)
            for (int j = 0; j < b.Count; j++)
                if (a[i] == b[j]) return true;
        return false;
    }
}
