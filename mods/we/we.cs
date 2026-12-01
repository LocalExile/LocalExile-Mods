using GameServer.Core.Protocol.Instance;
using System.Globalization;

/// <summary>A Watcher's Eye or a Sublime Vision with the aura mods you name, max rolled or at values you pick.
/// The game's own item crafter cannot do this: it drops a unique's art and its chosen mods, so the jewel came out a
/// plain Prismatic Jewel with no unique name, no unique icon, and random aura mods. Here the item is built directly,
/// the way the unique catalogue builds it: the base, the unique art, the unique name, the three implicits, then the
/// aura mods asked for, each at the top of its range unless a value is given as mod=value.</summary>
public sealed class WatchfulEyes : IMod
{
    const string JewelBase = "Metadata/Items/Jewels/JewelPrismatic";
    const uint EyeName = 2892701768;
    const uint VisionName = 2272458560;
    static readonly string[] EyeImplicits =
        ["IncreasedEnergyShieldPercentUnique__2_", "MaximumLifeUnique__9", "MaximumManaUnique__4"];

    static readonly string[] EyeAuraMods =
    [
        "AngerFireDamageLifeLeech_", "AngerFirePenetration", "AngerIncreasedCriticalStrikeMultiplier", "AngerIncreasedFireDamage",
        "AngerPhysicalAddedAsFire", "AngerPhysicalConvertedToFire", "ClarityDamageTakenFromManaBeforeLife", "ClarityDamageTakenGainedAsMana",
        "ClarityManaAddedAsEnergyShield", "ClarityManaRecoveryRate", "ClarityRecoverManaOnSkillUse", "ClarityReducedManaCostNonChannelled",
        "DeterminationAdditionalArmour", "DeterminationAdditionalBlock", "DeterminationPhysicalDamageReduction", "DeterminationReducedExtraDamageFromCrits",
        "DeterminationReducedReflectedPhysicalDamage", "DeterminationUnaffectedByVulnerability", "DisciplineAdditionalSpellBlock", "DisciplineEnergyShieldPerHit",
        "DisciplineEnergyShieldRecoveryRate", "DisciplineEnergyShieldRegen", "DisciplineFasterStartOfRecharge", "GraceAdditionalChanceToEvade",
        "GraceBlindEnemiesWhenHit", "GraceChanceToDodge", "GraceIncreasedMovementSpeed", "GraceUnaffectedByEnfeeble",
        "HasteCooldownRecoveryForMovementSkills", "HasteDebuffsExpireFaster", "HasteGainOnslaughtOnKill", "HasteGainPhasing",
        "HasteUnaffectedByTemporalChains", "HatredAddedColdDamage", "HatredAdditionalCriticalStrikeChance", "HatredColdPenetration",
        "HatredIncreasedColdDamage", "HatredPhysicalConvertedToCold", "MalevolenceDamageOverTimeMultiplier", "MalevolenceLifeAndEnergyShieldRecoveryRate",
        "MalevolenceUnaffectedByBleeding_", "MalevolenceUnaffectedByPoison", "MalevolenceYourAilmentsDealDamageFaster__", "PrecisionCannotBeBlinded",
        "PrecisionFlaskChargeOnCrit_", "PrecisionIncreasedAttackDamage", "PrecisionIncreasedAttackSpeed", "PrecisionIncreasedCriticalStrikeMultiplier",
        "PrideChanceForDoubleDamage", "PrideChanceToImpale", "PrideImpaleAdditionalHits", "PrideIncreasedPhysicalDamage_",
        "PrideIntimidateOnHit", "PurityOfElementsChaosResistance", "PurityOfElementsMaximumElementalResistances", "PurityOfElementsReducedReflectedElementalDamage",
        "PurityOfElementsUnaffectedByElementalWeakness", "PurityOfFireColdAndLightningTakenAsFire", "PurityOfFireImmuneToIgnite", "PurityOfFireUnaffectedByBurningGround",
        "PurityOfFireUnaffectedByFlammability__", "PurityOfIceFireAndLightningTakenAsCold", "PurityOfIceImmuneToFreeze", "PurityOfIceUnaffectedByChilledGround",
        "PurityOfIceUnaffectedByFrostbite", "PurityOfLightningFireAndColdTakenAsLightning", "PurityOfLightningImmuneToShock_", "PurityOfLightningUnaffectedByConductivity_____",
        "PurityOfLightningUnaffectedByShockedGround", "VitalityDamageLifeLeech", "VitalityLifeGainPerHit", "VitalityLifeRecoveryFromFlasks_",
        "VitalityLifeRecoveryRate", "VitalityPercentLifeRegen", "WrathIncreasedCriticalStrikeChance", "WrathIncreasedLightningDamage",
        "WrathLightningDamageESLeech", "WrathLightningPenetration", "WrathPhysicalAddedAsLightning_", "WrathPhysicalConvertedToLightning",
        "ZealotryCastSpeed", "ZealotryConsecratedGroundEffectLingersForMsAfterLeavingTheArea", "ZealotryConsecratedGroundEnemyDamageTaken", "ZealotryCriticalStrikeChanceAgainstEnemiesOnConsecratedGround",
        "ZealotryCriticalStrikesPenetratesElementalResistances", "ZealotryGainArcaneSurgeFor4SecondsWhenYouCreateConsecratedGround", "ZealotryMaximumEnergyShieldPerSecondToMaximumEnergyShieldLeechRateNew",
    ];
    static readonly string[] VisionMods =
    [
        "SublimeVisionAnger", "SublimeVisionClarity", "SublimeVisionDetermination", "SublimeVisionDiscipline",
        "SublimeVisionGrace", "SublimeVisionHaste", "SublimeVisionHatred", "SublimeVisionMalevolence",
        "SublimeVisionPrecision", "SublimeVisionPride", "SublimeVisionPurityOfElements", "SublimeVisionPurityOfFire",
        "SublimeVisionPurityOfIce", "SublimeVisionPurityOfLightning", "SublimeVisionVitality", "SublimeVisionWrath",
        "SublimeVisionZealotry",
    ];

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        GameEvents.Command(id, "we",
            "/we <mod>[=value] <mod>[=value] [mod[=value]] | /we list (a Watcher's Eye with those aura mods; no value = max roll)",
            (conn, args) => Eye(conn, args));
        GameEvents.Command(id, "sv", "/sv <aura>[=value] | /sv list (a Sublime Vision for that aura, max rolled)",
            (conn, args) => Vision(conn, args));
    }

    static Task Eye(Player player, string[] args)
    {
        if (args.Length == 0 || (args.Length == 1 && args[0].Equals("list", StringComparison.OrdinalIgnoreCase)))
        {
            if (args.Length == 1) return Reply(player, EyeAuraMods, "Watcher's Eye aura mod");
            return player.Commands!.Reply("/we <mod>[=value] <mod>[=value] [mod[=value]]: mods are Mods.dat ids, /we list shows them");
        }
        if (args.Length is < 2 or > 3) return player.Commands!.Reply("A Watcher's Eye takes two aura mods, or three at item level 86");

        if (!Split(player, args, out var ids, out var values)) return Task.CompletedTask;
        var mods = Resolve(player, ids, EyeAuraMods);
        if (mods is null) return Task.CompletedTask;
        var item = Build(mods, values, true, out string? why, out var notes);
        if (item is null) return player.Commands!.Reply(why!);
        foreach (string note in notes) player.Commands!.Reply(note);
        return Give(player, item, "Watcher's Eye");
    }

    static Task Vision(Player player, string[] args)
    {
        if (args.Length == 0 || (args.Length == 1 && args[0].Equals("list", StringComparison.OrdinalIgnoreCase)))
        {
            if (args.Length == 1) return Reply(player, VisionMods, "Sublime Vision mod");
            return player.Commands!.Reply("/sv <aura>[=value]: /sv list shows the auras");
        }
        if (args.Length != 1) return player.Commands!.Reply("/sv takes one aura");

        if (!Split(player, ["SublimeVision" + args[0]], out var ids, out var values)) return Task.CompletedTask;
        var mods = Resolve(player, ids, VisionMods);
        if (mods is null) return Task.CompletedTask;
        var item = Build(mods, values, false, out string? why, out var notes);
        if (item is null) return player.Commands!.Reply(why!);
        foreach (string note in notes) player.Commands!.Reply(note);
        return Give(player, item, "Sublime Vision");
    }

    /// <summary>Splits "GraceIncreasedMovementSpeed=12" into the mod id and the numbers after the equals sign.</summary>
    static bool Split(Player player, string[] words, out List<string> ids, out Dictionary<string, int[]> values)
    {
        ids = new List<string>();
        values = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
        foreach (string raw in words)
        {
            int eq = raw.IndexOf('=');
            string id = eq < 0 ? raw : raw[..eq];
            if (id.Length == 0) { player.Commands!.Reply($"'{raw}' has no mod before the equals sign"); return false; }
            ids.Add(id);
            if (eq < 0) continue;

            string tail = raw[(eq + 1)..];
            if (tail.Length == 0) { player.Commands!.Reply($"{id}= needs a number"); return false; }
            var nums = new List<int>();
            foreach (string part in tail.Split(','))
            {
                string clean = part.Trim();
                if (!int.TryParse(clean, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int n))
                {
                    player.Commands!.Reply($"'{clean}' is not a whole number");
                    return false;
                }
                nums.Add(n);
            }
            values[id] = [.. nums];
        }
        return true;
    }

    static List<ModCatalog.Mod>? Resolve(Player player, List<string> words, string[] allowed)
    {
        var mods = new List<ModCatalog.Mod>();
        foreach (string word in words)
        {
            if (!allowed.Contains(word, StringComparer.OrdinalIgnoreCase))
            {
                player.Commands!.Reply($"{word} is not one of them: list shows the ids");
                return null;
            }
            if (Program.Items.Mods.ById(word) is not { Stats.Count: > 0 } found)
            {
                player.Commands!.Reply($"{word} is missing from the game data");
                return null;
            }
            if (!mods.Any(m => m.Hash == found.Hash)) mods.Add(found);
        }
        return mods;
    }

    /// <summary>The values to write into the item: the top of every range, or what the caller asked for, held to the range.</summary>
    static int[] Chosen(ModCatalog.Mod m, int[]? wanted, List<string> notes)
    {
        var max = m.MaxValues();
        if (wanted is null || wanted.Length == 0) return [.. max];

        var got = new int[max.Count];
        // one number for a mod with several stats goes to the stat that actually has a spread, because the others are
        // fixed flags (a Sublime Vision's "(20-40)% increased effect" sits behind two stats pinned at 1);
        // comma-separated numbers stay positional
        int lo = 0, hi = max.Count - 1;
        if (wanted.Length == 1 && max.Count > 1)
        {
            for (int i = 0; i < max.Count; i++)
            {
                var (a, b) = m.RangeAt(i);
                if (a != b) { lo = hi = i; break; }
            }
        }
        for (int i = 0; i < max.Count; i++)
        {
            int slot = (i >= wanted.Length) ? -1 : i;
            if (wanted.Length == 1) slot = (i >= lo && i <= hi) ? 0 : -1;
            if (slot < 0) { got[i] = max[i]; continue; }
            var (low, high) = m.RangeAt(i);
            int value = wanted[slot];
            if (value < low) { notes.Add($"{m.Id} value {value} is under {low}, using {low}"); value = low; }
            else if (value > high) { notes.Add($"{m.Id} value {value} is over {high}, using {high}"); value = high; }
            got[i] = value;
        }
        if (wanted.Length > max.Count) notes.Add($"{m.Id} takes {max.Count} value(s), the rest were ignored");
        else if (wanted.Length > 1 && wanted.Length < max.Count) notes.Add($"{m.Id} has {max.Count} values, the rest rolled max");
        return got;
    }

    static Item? Build(List<ModCatalog.Mod> mods, Dictionary<string, int[]> values, bool eye, out string? why, out List<string> notes)
    {
        notes = new List<string>();
        if (Program.Items.Find(JewelBase) is not { } baseType) { why = "The Prismatic Jewel base is missing"; return null; }
        if (UniqueJewelVisuals.Of(eye ? "Watcher's Eye" : "Sublime Vision") is not ushort art) { why = "The unique art is missing"; return null; }

        var rolled = new List<ItemMod>();
        if (eye)
            foreach (string implicitId in EyeImplicits)
                if (Program.Items.Mods.ById(implicitId) is { } implicitMod)
                    rolled.Add(new ItemMod(ModSection.Implicit, implicitMod.Hash, [.. implicitMod.MaxValues()]));
        foreach (var m in mods)
            rolled.Add(new ItemMod(ModSection.Explicit, m.Hash, Chosen(m, values.GetValueOrDefault(m.Id), notes)));

        why = null;
        return ItemCatalog.Create(baseType) with
        {
            Rarity = ItemRarity.Unique,
            ItemLevel = (byte)(eye ? 86 : 84),
            VisualIdentity = art,
            NameWords = [eye ? EyeName : VisionName],
            Identified = true,
            Mods = rolled,
        };
    }

    static async Task Give(Player player, Item item, string name)
    {
        if (player.Character.Name is not { Length: > 0 } charName || PlayerInventories.Current(charName) is not { } items) { await player.Commands!.Reply("No inventory"); return; }
        if (Program.Items.ByHash(item.TypeHash) is not { } type) { await player.Commands!.Reply("Unknown item type"); return; }
        if (FreeCell(items, type.Width, type.Height) is not var (x, y)) { await player.Commands!.Reply("No room in the inventory"); return; }

        const byte row = PlayerInventories.MainInventory;
        var placed = items.Add(row, x, y, item);
        await Program.Send(player,
            InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), items.NextRevision(row), new List<uint>(), [placed]),
            $"0x00bf inventory 1: {name}");
        await player.Commands!.Reply($"{name}: {string.Join("; ", item.Mods.Select(Program.Items.Mods.Describe))}");
    }

    /// <summary>The first free cell of the main sheet (12 by 5), by the sizes of what is already in it.</summary>
    static (byte X, byte Y)? FreeCell(PlayerInventories items, int width, int height)
    {
        var used = new bool[12, 5];
        foreach (var it in items.Items(PlayerInventories.MainInventory))
        {
            var baseType = Program.Items.ByHash(it.Item.TypeHash);
            int w = baseType?.Width ?? 1, h = baseType?.Height ?? 1;
            for (int dx = 0; dx < w; dx++)
                for (int dy = 0; dy < h; dy++)
                {
                    int cx = it.X + dx, cy = it.Y + dy;
                    if (cx < 12 && cy < 5) used[cx, cy] = true;
                }
        }
        for (int y = 0; y + height <= 5; y++)
            for (int x = 0; x + width <= 12; x++)
            {
                bool free = true;
                for (int dx = 0; dx < width && free; dx++)
                    for (int dy = 0; dy < height && free; dy++)
                        if (used[x + dx, y + dy]) free = false;
                if (free) return ((byte)x, (byte)y);
            }
        return null;
    }

    static Task Reply(Player player, string[] ids, string what) =>
        player.Commands!.Reply($"{ids.Length} {what}(s): {string.Join(", ", ids)}");
}
