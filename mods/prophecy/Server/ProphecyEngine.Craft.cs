using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Prophecy;

// The crafting prophecies and the two vendor recipes. Each crafting handler inspects the currency use that just
// happened (CurrencyCrafted: the item before and after the currency, and the currency's type hash), replaces the
// result with what the prophecy promises, and returns a line the caller logs and completes the prophecy with.
public sealed partial class ProphecyEngine
{
    static Random CraftRng(ProphecyDef def, Player player) =>
        new(unchecked((int)player.Seed ^ Environment.TickCount ^ def.Id.GetHashCode()));

    static bool PlainTier(string id, params string[] prefixes)
    {
        foreach (string prefix in prefixes)
        {
            if (!id.StartsWith(prefix, StringComparison.Ordinal) || id.Length <= prefix.Length) continue;
            bool digits = true;
            for (int i = prefix.Length; i < id.Length; i++) if (!char.IsDigit(id[i])) { digits = false; break; }
            if (digits) return true;
        }
        return false;
    }

    // The guaranteed modifier for a magic craft: a plain tier affix of the wanted kind that the base can roll at its
    // item level (taken from the item's own pool, so the result is a legal item). RollRequiredTag only works for rares,
    // so the magic crafts use Roll(..., guaranteed: mod) with shape (2, 1): the forced affix plus one random opposite.
    static ModCatalog.Mod? GuaranteedMod(ItemRolls rolls, ItemCatalog.BaseType type, Item before, params string[] prefixes)
    {
        try
        {
            foreach (var (mod, weight) in rolls.Pool(type, before))
                if (weight > 0 && mod.GenerationType is 1 or 2 && PlainTier(mod.Id, prefixes)) return mod;
        }
        catch { }
        return null;
    }

    static Item MagicWith(ItemRolls rolls, Item before, Random rng, ModCatalog.Mod? guaranteed)
    {
        var item = guaranteed is not null
            ? rolls.Roll(before, ItemRarity.Magic, rng, shape: (2, 1), guaranteed: guaranteed)
            : rolls.Roll(before, ItemRarity.Magic, rng);
        return item with { Identified = true };
    }

    string? RunCraftCraftedHandler(ProphecyDef def, CurrencyCraftedContext context, string area, string areaName)
    {
        string handler = (def.Handler ?? "").ToLowerInvariant();
        var player = context.Player;
        var catalog = Game.ItemsFor(player);
        var rolls = Game.RollsFor(player);
        var rng = CraftRng(def, player);
        var before = context.Before;
        var result = context.Result;
        if (catalog.ByHash(before.TypeHash) is not { } type) return null;

        bool IsCurrency(string id) => catalog.ById(id) is { } c && c.Hash == context.CurrencyTypeHash;
        bool Transmute() => IsCurrency(CurrencyEffects.OrbOfTransmutation) && before.Rarity == ItemRarity.Normal;
        bool IsFlaskOrWatchstone(string cls) => cls is "LifeFlask" or "ManaFlask" or "HybridFlask" or "UtilityFlask"
            or "UtilityFlaskCritical" or "Tincture" or "AtlasUpgradeItem";

        switch (handler)
        {
            case "goldentouch":
            {
                if (!Transmute() || IsFlaskOrWatchstone(type.Class)) return null;
                var rare = rolls.Roll(before, ItemRarity.Rare, rng, shape: (3, 3)) with { Identified = true };
                context.Result = rare;
                return $"transmutation became a rare item with {rare.Mods.Count} modifier(s)";
            }
            case "resistanttochange":
            {
                if (!Transmute() || type.Class is not ("Ring" or "Amulet" or "Shield")) return null;
                var guaranteed = GuaranteedMod(rolls, type, before, "FireResist", "ColdResist", "LightningResist");
                context.Result = MagicWith(rolls, before, rng, guaranteed);
                return guaranteed is not null
                    ? $"transmutation became a magic item with the resistance modifier {guaranteed.Name} ({guaranteed.Id})"
                    : "transmutation became a magic item; no resistance modifier was available at this item level";
            }
            case "touchedbythewind":
            {
                if (!Transmute() || type.Class != "Boots") return null;
                var guaranteed = GuaranteedMod(rolls, type, before, "MovementVelocity");
                context.Result = MagicWith(rolls, before, rng, guaranteed);
                return guaranteed is not null
                    ? $"transmutation became a magic pair of boots with the movement speed modifier {guaranteed.Name} ({guaranteed.Id})"
                    : "transmutation became a magic pair of boots; no movement speed modifier was available at this item level";
            }
            case "vitaltransformation":
            {
                if (!Transmute() || type.Class is not ("Ring" or "Amulet")) return null;
                var guaranteed = GuaranteedMod(rolls, type, before, "IncreasedLife");
                context.Result = MagicWith(rolls, before, rng, guaranteed);
                return guaranteed is not null
                    ? $"transmutation became a magic item with the life modifier {guaranteed.Name} ({guaranteed.Id})"
                    : "transmutation became a magic item; no life modifier was available at this item level";
            }
            case "smotheringtendrils":
            {
                if (!Transmute() || type.Class != "Map") return null;
                if (catalog.Mods.ById("MapPlayerReducedRegen1Map2Tier") is not { } mod) return null;
                var map = result ?? before;
                var added = rolls.AddExplicit(map, mod, rng);
                context.Result = added with { Identified = true };
                return "the map gained 'Players have reduced Life and Energy Shield Recovery Rate'";
            }
            case "hardenedarmour":
            {
                if (!IsCurrency(CurrencyEffects.ArmourersScrap) || before.Quality >= 20 || result is null) return null;
                context.Result = result with { Quality = (byte)Math.Max((int)result.Quality, 20) };
                return $"the armour's quality became 20% (was {before.Quality}%)";
            }
            case "sharpenedblade":
            {
                if (!IsCurrency(CurrencyEffects.BlacksmithsWhetstone) || before.Quality >= 20 || result is null) return null;
                context.Result = result with { Quality = (byte)Math.Max((int)result.Quality, 20) };
                return $"the weapon's quality became 20% (was {before.Quality}%)";
            }
            case "jewellerstouch":
            {
                if (!IsCurrency(CurrencyEffects.JewellersOrb) || before.Sockets.Count >= 5) return null;
                if (CurrencyEffects.MaximumSockets(before, type) < 5) return null;
                var requirements = catalog.Requirements(type);
                var sockets = new List<ItemSocket>(5);
                for (int i = 0; i < 5; i++)
                    sockets.Add(new ItemSocket(CurrencyEffects.AllowedColour(before, catalog.Mods, requirements, rng)));
                var target = result ?? before;
                context.Result = target with { Sockets = sockets, Links = new byte[] { 5 } };
                return "the item has 5 sockets and is 5-linked";
            }
            default:
                return null;
        }
    }

    // A Valuable Combination: when a vendor sale already paid out a Chaos Orb (the 8-rare recipe) and the offered items
    // include at least eight rares, one of them item level 60-74, one more Chaos Orb is granted.
    async Task<string?> RunValuableCombination(ProphecyDef def, Player player, IReadOnlyList<InventoryItem> sold,
        IReadOnlyList<Item> rewards, string area, string areaName)
    {
        var catalog = Game.ItemsFor(player);
        if (catalog.ById(CurrencyEffects.ChaosOrb) is not { } chaos) return null;
        bool paidChaos = false;
        foreach (var item in rewards)
            if (item.TypeHash == chaos.Hash || catalog.ByHash(item.TypeHash)?.Id == CurrencyEffects.ChaosOrb) { paidChaos = true; break; }
        if (!paidChaos) return null;
        int rares = 0;
        bool inBand = false;
        foreach (var entry in sold)
        {
            if (entry.Item.Rarity != ItemRarity.Rare) continue;
            rares++;
            if (entry.Item.ItemLevel is >= 60 and <= 74) inBand = true;
        }
        if (rares < 8 || !inBand) return null;
        var world = Program.WorldOf(player);
        int got = await world.ReceiveCurrency(chaos.Hash, 1, _ => true, $"{def.Name}: one more Chaos Orb");
        return got > 0 ? $"the Chaos Orb recipe paid {got} extra Chaos Orb" : null;
    }

    // ---- The Mysterious Gift: the Mystery Box is offered, and only an accepted sale turns it into a unique ----------

    // The item shown as the vendor's reward while the five uniques are only offered: the game's own 2 wide x 4 tall
    // "Wrapped Gift" (GiftBox2x4, class GiftBox, components Base/Usable/Imprint/RenderItem - all the wire can carry)
    // with the client string "Mystery Box" as its imprint text. Its icon is the real Mystery Box art: the GiftBox2x4
    // visual uses Art/2DItems/Effects/WrappingPaper/2x4.dds, the same DDS as the Microtransaction Mystery Box 2x4 (the
    // 2x2 ones share 2x2.dds too). 2x4 is deliberate: the offer's room check then demands room for a 2x4 (so the
    // accepted reward always fits), and the box's own cell is big enough for ANY unique item (every unique is at most
    // 2x4), which the swap puts in its place. The exact MTX Mystery Box base (MicrotransactionMysteryBoxWrapper,
    // "Mystery Box", description "Contains an unknown item." from MtxTypes) has the Microtransaction component that
    // Item.Payload refuses, so it cannot appear in the sell window; Wrapped Gift + this imprint can.
    internal const string MysteryBoxBaseId = "Metadata/Items/MicrotransactionCurrency/GiftBox2x4";

    // The offer's reward while five unique items are only offered: the Mystery Box, not a unique (the client previews
    // normal-rarity rewards as they are). Nothing is rolled or spent here.
    internal static Item? MysteryBoxItem(ItemCatalog catalog)
    {
        try
        {
            if (catalog.ById(MysteryBoxBaseId) is not { } type) return null;
            ushort text = 0;
            foreach (var row in ClientTables.TableOrEmpty("ClientStrings"))
                if (string.Equals(row.TextOrNull("Id"), "MysteryBoxTitle", StringComparison.Ordinal)) { text = (ushort)(row.Index + 1); break; }
            return ItemCatalog.Create(type) with { StackSize = 1, ImprintText = text };
        }
        catch { return null; }
    }

    // Runs on VendorSaleCompleted: the player accepted, the five uniques are sold and the paid Mystery Box is in the
    // inventory. The gateway sends the sale close and the reward inventory change just after this event returns, so the
    // box -> unique swap is posted a moment later: the client's last word on the inventory is the unique, never the
    // box. The box is 2x4 and the offer's room check demanded a free 2x4, so the box always fits; the unique is drawn
    // from every unique base that fits the box's 2x4 cell (all of them: 2x4 is the largest item in the game) and put
    // in the box's cell, so any unique fits. The prophecy completes only here, after the accepted sale has paid out.
    // A cancelled offer never gets here, so it costs nothing.
    async Task<string?> RunMysteriousGift(ProphecyDef def, Player player, IReadOnlyList<InventoryItem> sold, IReadOnlyList<Item> rewards)
    {
        var catalog = Game.ItemsFor(player);
        if (catalog.ById(MysteryBoxBaseId) is not { } boxType) return null;
        int uniques = 0;
        foreach (var entry in sold) if (entry.Item.Rarity == ItemRarity.Unique) uniques++;
        if (uniques < 5) return null;
        bool boxPaid = false;
        foreach (var item in rewards)
            if (item.TypeHash == boxType.Hash || catalog.ByHash(item.TypeHash)?.Id == MysteryBoxBaseId) { boxPaid = true; break; }
        if (!boxPaid) return null;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(180);
                string? text = await TurnBoxIntoUnique(def, player, boxType, uniques);
                if (text is not null)
                {
                    _mod.Log($"{def.Name}: vendor sale accepted ({uniques} unique(s)) -> {text}; completed");
                    await _mod.Complete(player, def.Id);
                }
                else _mod.Log($"{def.Name}: vendor sale accepted ({uniques} unique(s)) -> the Mystery Box was not found in the inventory; the prophecy stays active");
            }
            catch (Exception ex) { _mod.Log($"{def.Name}: Mystery Box turn failed: {ex.GetType().Name}: {ex.Message}"); }
        });
        return null;
    }

    // The paid Mystery Box (2x4), wherever it sits in the main inventory, becomes a random unique in the box's first
    // cell; the unique is chosen among bases no larger than 2x4 (every unique item) so it always fits. Null when the
    // box is gone or no fitting unique could be made (the box then stays and the prophecy stays active).
    async Task<string?> TurnBoxIntoUnique(ProphecyDef def, Player player, ItemCatalog.BaseType boxType, int uniques)
    {
        var catalog = Game.ItemsFor(player);
        var inv = Game.ItemsOf(player);
        var who = Program.PlayerOf(player);
        byte row = PlayerInventories.MainInventory;
        InventoryItem? box = null;
        foreach (var item in inv.Items(row))
            if (item.Item.TypeHash == boxType.Hash || catalog.ByHash(item.Item.TypeHash)?.Id == MysteryBoxBaseId) { box = item; break; }
        if (box is null) return null;
        var rng = new Random(unchecked((int)player.Seed ^ (uniques * 31) ^ Environment.TickCount ^ 0x475A));
        int level = Math.Clamp(player.Pools.Level, 1, 100);
        Item? unique = null;
        for (int i = 0; i < 60 && unique is null; i++)
        {
            if (RandomUnique(player, rng, level) is not { } pick) continue;
            if (catalog.ByHash(pick.TypeHash) is not { } type || type.Width > 2 || type.Height > 4) continue;
            unique = pick;
        }
        if (unique is null) return null;
        if (inv.Remove(row, box.Id) is not { } taken) return null;
        var placed = inv.Put(row, new InventoryItem(inv.NewItemId(), taken.X, taken.Y, unique with { StackSize = 1 }));
        string name = catalog.ByHash(unique.TypeHash)?.Name ?? "a random unique";
        await who.Send(InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), [taken.Id], [placed]),
            $"{def.Name}: Mystery Box -> {name}");
        return $"the Mystery Box turned into {name}";
    }
}
