using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.Trade;

namespace LocalExile.Mods.GmWeb;

/// <summary>
/// The trade house's consignments, persisted to data/trade-listings.json so a restart or a hot reload loses nothing.
/// Sales settle lazily — every /trade request first pays out the listings whose buyer's time is up — so there are no
/// timers and an offline player's sales simply wait for the next visit. The listed item leaves the bag at listing time
/// and is never put back (the buyer is simulated), so the stored item is only what the page needs to show it.
/// </summary>
static class TradeState
{
    internal sealed record ModDto(string Id, string Section, List<int> Values);
    internal sealed record ItemDto(string Base, byte ItemLevel, string Rarity, byte Quality, byte DefenceBaseRoll,
        List<byte> Sockets, List<byte>? Links, List<uint> NameWords, bool Identified, List<ModDto> Mods,
        bool Synthesised = false, byte FracturedCount = 0);

    internal sealed class Listing
    {
        public int Id { get; set; }
        public string State { get; set; } = "listed"; // listed: waiting for the buyer; sold: paying out; returned: cancelled, hand-back in flight
        public int Price { get; set; }
        public int Paid { get; set; }
        public string Currency { get; set; } = "";    // the base id it asks for; empty = chaos
        public int Suggest { get; set; }              // the suggestion in chaos at listing time (0 from old files)
        public long CreatedAt { get; set; }
        public long SettleAt { get; set; }            // long.MaxValue: no buyer ever comes
        public string Character { get; set; } = "";
        public ItemDto? Item { get; set; }
    }

    sealed class Store
    {
        public int Version { get; set; } = 1;
        public int NextId { get; set; } = 1;
        public List<Listing> Listings { get; set; } = [];
    }

    static Store? _store;
    static readonly object Gate = new();
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    static string StoreFile => Path.Combine(Environment.CurrentDirectory, "data", "trade-listings.json");

    static Store Load()
    {
        if (_store is not null) return _store;
        lock (Gate)
        {
            _store ??= ReadFile();
            return _store;
        }
    }

    static Store ReadFile()
    {
        try
        {
            return JsonSerializer.Deserialize<Store>(File.ReadAllText(StoreFile), Json) ?? new Store();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            Console.WriteLine($"[trade] cannot read {StoreFile}: {e.Message}; starting with no listings");
            return new Store();
        }
    }

    internal static void Save()
    {
        lock (Gate)
        {
            var store = Load();
            Directory.CreateDirectory(Path.GetDirectoryName(StoreFile)!);
            string staging = StoreFile + ".new";
            File.WriteAllText(staging, JsonSerializer.Serialize(store, Json));
            File.Move(staging, StoreFile, overwrite: true);
        }
    }

    internal static List<Listing> List()
    {
        lock (Gate) return [.. Load().Listings];
    }

    internal static int Count()
    {
        lock (Gate) return Load().Listings.Count;
    }

    /// <summary>Consigns an item: gives it the next id, the currency it asks for and the buyer's arrival time
    /// (already the no-buyer <see cref="long.MaxValue"/> for a hopeless price).</summary>
    internal static Listing Add(int price, string currency, int suggest, long settleAt, string character, ItemDto item)
    {
        Listing listing;
        lock (Gate)
        {
            var store = Load();
            listing = new Listing
            {
                Id = store.NextId++,
                Price = price,
                Currency = currency,
                Suggest = suggest,
                CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                SettleAt = settleAt,
                Character = character,
                Item = item,
            };
            store.Listings.Add(listing);
        }
        Save();
        return listing;
    }

    internal static void Remove(int id)
    {
        lock (Gate) Load().Listings.RemoveAll(l => l.Id == id);
        Save();
    }

    internal static void MarkReturned(int id)
    {
        lock (Gate) Load().Listings.FirstOrDefault(l => l.Id == id)?.State = "returned";
        Save();
    }

    /// <summary>Pays out every listing whose buyer's time is up. The state flips to sold and is saved before the payout,
    /// so a crash can only ever leave a retryable debt, never a double credit; a bag too full for the chaos keeps the
    /// remainder (Paid &lt; Price) for the next pass.</summary>
    internal static async Task SettleDue(Player player, IPlayerWorld world, ItemCatalog catalog, ItemRolls rolls,
        uint chaos, Func<ItemCatalog.BaseType, IReadOnlyList<uint>, string> nameOf)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        List<Listing> due;
        lock (Gate) due = Load().Listings.Where(l => l.State == "listed" && l.SettleAt <= now).ToList();
        foreach (var listing in due)
        {
            lock (Gate) listing.State = "sold";
            Save();
            if (listing.Item is null || catalog.Find(listing.Item.Base) is not { } type)
            {
                // Nothing to hand out (a base that no longer exists): the sale is over, drop the listing.
                lock (Gate) Load().Listings.RemoveAll(l => l.Id == listing.Id);
                Save();
                continue;
            }
            var payType = catalog.Find(string.IsNullOrEmpty(listing.Currency) ? ExchangeRates.Chaos : listing.Currency);
            uint payHash = payType?.Hash ?? chaos;
            string payCn = payType is null ? "混沌石" : TradeGen.Cn(payType.Name);
            string name = nameOf(type, listing.Item.NameWords);
            await Send(player, InstanceChat.ChatLine($"[交易行] 已售出 {name}，+{listing.Price - listing.Paid} {payCn}"),
                "0x0017 trade sale");
            await world.ReceiveCurrency(payHash, listing.Price - listing.Paid, placed =>
            {
                lock (Gate) listing.Paid += placed;
                Save();
                return true;
            }, $"trade sale #{listing.Id}");
            lock (Gate) Load().Listings.RemoveAll(l => l.Id == listing.Id && l.Paid >= l.Price);
            Save();
        }
    }

    /// <summary>The item as the listing file stores it: base id, looks and mods (hashes resolved back to stable mod ids,
    /// so a data update between listing and display cannot corrupt it).</summary>
    internal static ItemDto ToDto(Item item, ItemCatalog catalog) => new(
        catalog.ByHash(item.TypeHash)?.Id ?? "",
        item.ItemLevel, item.Rarity.ToString(), item.Quality, item.DefenceBaseRoll,
        [.. item.Sockets.Select(s => (byte)s.Colour)],
        item.Links is null ? null : [.. item.Links],
        [.. item.NameWords], item.Identified,
        [.. item.Mods.Select(m => new ModDto(
            catalog.Mods.ByHash(m.Hash)?.Id ?? m.Hash.ToString(),
            m.Section.ToString(), [.. m.Values]))],
        item.Synthesised, item.FracturedCount);

    /// <summary>An item back from its listing, for display only (sockets and the defence roll are exact; a random is
    /// still drawn for the parts the with-init below overrides).</summary>
    internal static Item FromDto(ItemDto dto, ItemCatalog catalog, Random rng)
    {
        var type = catalog.Find(dto.Base) ?? throw new InvalidOperationException($"unknown base {dto.Base}");
        var created = ItemCatalog.Create(type,
            dto.Sockets.Select(c => new ItemSocket((SocketColour)c)).ToList(), dto.Links, rng, dto.DefenceBaseRoll);
        return created with
        {
            ItemLevel = dto.ItemLevel,
            Quality = dto.Quality,
            Rarity = Enum.Parse<ItemRarity>(dto.Rarity),
            Identified = dto.Identified,
            NameWords = dto.NameWords,
            Synthesised = dto.Synthesised,
            FracturedCount = dto.FracturedCount,
            Mods = [.. dto.Mods.Select(m => new ItemMod(Enum.Parse<ModSection>(m.Section),
                catalog.Mods.ById(m.Id)?.Hash ?? ushort.Parse(m.Id), m.Values))],
        };
    }
}
