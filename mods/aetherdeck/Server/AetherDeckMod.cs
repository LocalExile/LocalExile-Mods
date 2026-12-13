using System.Collections.Concurrent;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.AetherDeck;

/// <summary>
/// Aether Deck: collect Arcane Cards from monsters in maps, build an active deck of 15-20 cards, draw a hand of 5,
/// and play up to 3 cards into the next map within an Aether budget. Played cards leaving the hand go to the discard
/// pile (Exhaust cards are destroyed instead); when the draw pile runs out, the discard shuffles back in.
///
/// Effects resolve when the map opens (<c>GameHooks.AreaStatsComposed</c>): each played card's map stats are added in
/// slot order, Glass Cannon doubles the next card, Echoing Mirror retriggers the previous card, and three cards of a
/// suit grant a resonance bonus. The map item itself is unchanged; the run plays with the cards' stats composed in.
///
/// V1 is server-only and chat-driven (<c>/deck</c>): there are no physical card items, no Deck Box stash tab and no
/// LECE panel yet, so the collection is virtual and kept per character in the save's module data.
/// </summary>
public sealed class AetherDeckMod : IMod
{
    sealed record Choices(int AetherPerMap, double CardDropChance, bool ResonanceEnabled);

    // ---- cards ----

    enum Suit { Crimson, Azure, Verdant, Obsidian }

    [Flags]
    enum Special { None = 0, GlassCannon = 1, EchoMirror = 2, VoidBargain = 4, Alchemist = 8, Fortune = 16, MythicUnique = 32, Exhaust = 64 }

    sealed record CardDef(string Id, string Name, Suit Suit, int Cost, string Text, Special Kind, (uint Stat, int Value)[] Stats);

    static (uint Stat, int Value)[] S(params (uint, int)[] stats) => stats;

    static readonly CardDef[] Cards =
    [
        new("bloodfrenzy", "Blood Frenzy", Suit.Crimson, 1,
            "Monsters gain +30% attack and cast speed. +40% item rarity.",
            Special.None, S((Stat.MapMonstersAttackSpeedPlusPct, 30), (Stat.MapMonstersCastSpeedPlusPct, 30), (Stat.MapItemDropRarityPlusPct, 40))),
        new("overwhelminghorde", "Overwhelming Horde", Suit.Crimson, 2,
            "+25% pack size, +20% item quantity. Monsters deal +15% damage.",
            Special.None, S((Stat.MapPackSizePlusPct, 25), (Stat.MapItemDropQuantityPlusPct, 20), (Stat.MapMonstersDamagePlusPct, 15))),
        new("apexhunt", "Apex Hunt", Suit.Crimson, 1,
            "Area contains 1 additional rare pack. +15% item quantity.",
            Special.None, S((Stat.MapContainsXAdditionalRarePacks, 1), (Stat.MapItemDropQuantityPlusPct, 15))),
        new("tectonicshift", "Tectonic Shift", Suit.Azure, 2,
            "Area contains 2 additional rare packs and +10% pack size. Monsters deal +10% damage; the boss has +20% life.",
            Special.None, S((Stat.MapContainsXAdditionalRarePacks, 2), (Stat.MapPackSizePlusPct, 10), (Stat.MapMonstersDamagePlusPct, 10), (Stat.MapBossMaximumLifePlusPct, 20))),
        new("shiftingsands", "Shifting Sands", Suit.Azure, 1,
            "+30% pack size. Area contains 2 additional magic packs.",
            Special.None, S((Stat.MapPackSizePlusPct, 30), (Stat.MapContainsXAdditionalMagicPacks, 2))),
        new("stormcalling", "Storm Calling", Suit.Azure, 1,
            "Monsters gain +20% cast speed. +20% item rarity. Area contains 1 additional magic pack.",
            Special.None, S((Stat.MapMonstersCastSpeedPlusPct, 20), (Stat.MapItemDropRarityPlusPct, 20), (Stat.MapContainsXAdditionalMagicPacks, 1))),
        new("alchemiststransmutation", "Alchemist's Transmutation", Suit.Verdant, 1,
            "Rare and unique monsters convert all their drops into basic currency stacks. +10% item quantity.",
            Special.Alchemist, S((Stat.MapItemDropQuantityPlusPct, 10))),
        new("midastouch", "Midas Touch", Suit.Verdant, 2,
            "+30% item quantity, +20% item rarity.",
            Special.None, S((Stat.MapItemDropQuantityPlusPct, 30), (Stat.MapItemDropRarityPlusPct, 20))),
        new("cartographersfortune", "Cartographer's Fortune", Suit.Verdant, 1,
            "Map drops are twice as likely. +5% pack size.",
            Special.Fortune, S((Stat.MapPackSizePlusPct, 5))),
        new("glasscannon", "Glass Cannon", Suit.Obsidian, 0,
            "Generate +1 Aether. You have -15% maximum resistances. The card played next has 100% increased effect.",
            Special.GlassCannon, S((Stat.MapAdditionalPlayerMaximumResistancesPct, -15))),
        new("echoingmirror", "Echoing Mirror", Suit.Obsidian, 1,
            "Trigger the previous card a second time.",
            Special.EchoMirror, []),
        new("voidbargain", "Void Bargain", Suit.Obsidian, 0,
            "Generate +2 Aether. Monsters deal +25% damage. +40% item quantity.",
            Special.VoidBargain, S((Stat.MapMonstersDamagePlusPct, 25), (Stat.MapItemDropQuantityPlusPct, 40))),
        // Mythic: only ever found as a drop, hunted by high-end players; destroyed when played (Exhaust).
        new("filigreefortune", "Filigree Fortune", Suit.Verdant, 3,
            "Exhaust: destroyed after the map. The map boss has +50% life and drops an additional unique item.",
            Special.MythicUnique | Special.Exhaust, S((Stat.MapBossMaximumLifePlusPct, 50))),
    ];

    static readonly Dictionary<string, CardDef> ById = Cards.ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);

    // A card key is a card id, with "+" appended for a gilded (upgraded) copy.
    static bool Gilded(string key) => key.EndsWith('+');
    static CardDef? DefOf(string key) => ById.TryGetValue(Gilded(key) ? key[..^1] : key, out var def) ? def : null;
    static string DisplayOf(string key) => DefOf(key) is { } def ? def.Name + (Gilded(key) ? " (Gilded)" : "") : key;
    static string KeyOf(CardDef def, bool gilded) => gilded ? def.Id + "+" : def.Id;

    // ---- per-character state, kept in the save's module data ----

    sealed class DeckState
    {
        public Dictionary<string, int> Collection { get; set; } = [];
        public List<string> Deck { get; set; } = [];
        public List<string> DrawPile { get; set; } = [];
        public List<string> Discard { get; set; } = [];
        public List<string> Hand { get; set; } = [];
        public List<string> Staged { get; set; } = [];
    }

    const string SaveKey = "aetherdeck.state.v1";
    const int MinDeck = 15, MaxDeck = 20, HandSize = 5, MaxStaged = 3;

    static readonly string[] StarterDeck =
    [
        "bloodfrenzy", "bloodfrenzy", "overwhelminghorde", "overwhelminghorde", "apexhunt",
        "tectonicshift", "tectonicshift", "shiftingsands", "stormcalling",
        "alchemiststransmutation", "alchemiststransmutation", "midastouch",
        "glasscannon", "echoingmirror", "voidbargain",
    ];

    static DeckState Starter()
    {
        var state = new DeckState();
        foreach (var card in Cards.Where(c => !c.Kind.HasFlag(Special.MythicUnique)))
            state.Collection[card.Id] = 2;
        state.Collection["filigreefortune"] = 0;
        state.Deck = [.. StarterDeck];
        state.DrawPile = [.. StarterDeck];
        Shuffle(state.DrawPile);
        return state;
    }

    static void Shuffle(List<string> cards)
    {
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
    }

    static DeckState Read(string? text) =>
        text is { Length: > 0 } && JsonSerializer.Deserialize<DeckState>(text) is { } state ? state : Starter();

    static string Write(DeckState state) => JsonSerializer.Serialize(state);

    static DeckState Load(string character) => Read(CharacterSaves.ModuleData(character, SaveKey));

    /// <summary>Changes a character's deck state atomically and returns what the change produced.</summary>
    static T Change<T>(string character, Func<DeckState, T> edit)
    {
        T result = default!;
        CharacterSaves.ChangeModuleData(character, SaveKey, text =>
        {
            var state = Read(text);
            result = edit(state);
            return Write(state);
        });
        return result;
    }

    // ---- playing a map ----

    /// <summary>What a resolved hand does for the rest of the run: its composed stat additions, the drop conversions
    /// switched on by its cards. Keyed by character name; cleared when the character next enters a non-map area.</summary>
    sealed record ActiveRun(Dictionary<uint, int> Stats, Special Kinds);

    readonly ConcurrentDictionary<string, ActiveRun> _active = new();
    Choices _choices = new(3, 1, true);
    Action<string> _log = _ => { };

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        _choices = mod.Settings<Choices>();
        _log = mod.Log;
        GameEvents.CommandsBuilding.Add(id, AddCommands);
        GameHooks.AreaStatsComposed.Add(id, ResolveStaged);
        GameEvents.MonsterKilled.Add(id, OnMonsterKilled);
        GameEvents.Drops.Add(id, OnDrops);
        GameEvents.PlayerEntered.Add(id, player =>
        {
            if (Game.MapRunOf(player) is null && CharacterNameOf(player) is { } name)
                _active.TryRemove(name, out _);
            return Task.CompletedTask;
        });
    }

    static string? CharacterNameOf(Player player) =>
        player.Character.Name is { Length: > 0 } name ? name : Program.CharacterName(player);

    // ---- resolution: staged cards -> map stats and run flags, in slot order ----

    static void AddScaled(Dictionary<uint, int> stats, CardDef def, double scale)
    {
        foreach (var (stat, value) in def.Stats)
        {
            int scaled = (int)Math.Round(value * scale);
            if (scaled != 0) stats[stat] = stats.GetValueOrDefault(stat) + scaled;
        }
    }

    /// <summary>Resolves staged card keys into composed stat additions and run flags. Position matters: Glass Cannon
    /// doubles the next card, Echoing Mirror retriggers the previous (non-Echo) card, gilded copies are 50% stronger.</summary>
    (Dictionary<uint, int> Stats, Special Kinds) Resolve(IReadOnlyList<string> staged)
    {
        var stats = new Dictionary<uint, int>();
        var kinds = Special.None;
        double nextScale = 1;
        CardDef? previous = null;
        bool previousGilded = false;
        var suits = new List<Suit>();
        foreach (var key in staged)
        {
            if (DefOf(key) is not { } def) continue;
            bool gilded = Gilded(key);
            double scale = nextScale * (gilded ? 1.5 : 1);
            nextScale = 1;
            if (def.Kind.HasFlag(Special.EchoMirror))
            {
                if (previous is not null)
                {
                    // Retrigger at the previous card's own strength; a gilded Echo amplifies it, as does a preceding Glass Cannon.
                    AddScaled(stats, previous, scale * (previousGilded ? 1.5 : 1));
                    // The retriggered card's own flags (conversion, fortune, mythic) stand already; nothing new switches on.
                }
                continue;
            }
            AddScaled(stats, def, scale);
            kinds |= def.Kind & (Special.Alchemist | Special.Fortune | Special.MythicUnique);
            if (def.Kind.HasFlag(Special.GlassCannon)) nextScale = 2;
            previous = def;
            previousGilded = gilded;
            suits.Add(def.Suit);
        }
        if (_choices.ResonanceEnabled && suits.Count == MaxStaged && suits.Distinct().Count() == 1)
        {
            switch (suits[0])
            {
                case Suit.Crimson:
                    stats[Stat.MapItemDropQuantityPlusPct] = stats.GetValueOrDefault(Stat.MapItemDropQuantityPlusPct) + 20;
                    stats[Stat.MapMonstersDamagePlusPct] = stats.GetValueOrDefault(Stat.MapMonstersDamagePlusPct) + 10;
                    break;
                case Suit.Azure:
                    stats[Stat.MapContainsXAdditionalMagicPacks] = stats.GetValueOrDefault(Stat.MapContainsXAdditionalMagicPacks) + 2;
                    stats[Stat.MapPackSizePlusPct] = stats.GetValueOrDefault(Stat.MapPackSizePlusPct) + 10;
                    break;
                case Suit.Verdant:
                    stats[Stat.MapItemDropQuantityPlusPct] = stats.GetValueOrDefault(Stat.MapItemDropQuantityPlusPct) + 25;
                    stats[Stat.MapItemDropRarityPlusPct] = stats.GetValueOrDefault(Stat.MapItemDropRarityPlusPct) + 20;
                    break;
                case Suit.Obsidian:
                    stats[Stat.MapItemDropQuantityPlusPct] = stats.GetValueOrDefault(Stat.MapItemDropQuantityPlusPct) + 15;
                    stats[Stat.MapItemDropRarityPlusPct] = stats.GetValueOrDefault(Stat.MapItemDropRarityPlusPct) + 10;
                    break;
            }
        }
        return (stats, kinds);
    }

    void ResolveStaged(AreaStatsRequest request, Dictionary<uint, int> stats)
    {
        if (request.Map is not { Area.Tier: >= 1 } || string.IsNullOrEmpty(request.Character)) return;
        string who = request.Character;
        ActiveRun? run = null;
        Change(who, state =>
        {
            if (state.Staged.Count > 0)
            {
                var (added, kinds) = Resolve(state.Staged);
                run = new ActiveRun(added, kinds);
                foreach (var key in state.Staged)
                {
                    state.Hand.Remove(key);
                    if (DefOf(key)?.Kind.HasFlag(Special.Exhaust) == true)
                    {
                        // Destroyed for good: out of the discard and out of the collection and deck.
                        if (state.Collection.TryGetValue(key, out int owned))
                        {
                            if (owned <= 1) state.Collection.Remove(key); else state.Collection[key] = owned - 1;
                        }
                        state.Deck.Remove(key);
                    }
                    else state.Discard.Add(key);
                }
                state.Staged.Clear();
                _active[who] = run;
            }
            else if (_active.TryGetValue(who, out var standing))
                run = standing; // the same map composing again (a later joiner): its cards already resolved stand
            return true;
        });
        if (run is null) return;
        foreach (var (stat, value) in run.Stats)
            stats[stat] = stats.GetValueOrDefault(stat) + value;
        if (run.Stats.Count > 0)
            _log($"{who}: Aether Deck played into a tier {request.Map.Area.Tier} map ({string.Join(", ", run.Stats.Select(kv => $"{Program.Stats.Name(kv.Key)} {kv.Value:+#;-#;0}"))})");
    }

    // Cards found in maps: a small chance per kill, better from rarer monsters, guaranteed-ish from uniques.
    async Task OnMonsterKilled(MonsterKill kill)
    {
        if (Game.MapRunOf(kill.Player) is null || CharacterNameOf(kill.Player) is not { } who) return;
        if (_choices.CardDropChance <= 0) return;
        double chance = kill.Monster.Rarity switch
        {
            MonsterRarity.Unique => 0.25,
            MonsterRarity.Rare => 0.05,
            MonsterRarity.Magic => 0.02,
            _ => 0.005,
        } * _choices.CardDropChance;
        if (Random.Shared.NextDouble() >= Math.Min(1, chance)) return;
        // Weighted grant: common cards weigh 3, the mythic 1.
        var pool = Cards.SelectMany(c => Enumerable.Repeat(c, c.Kind.HasFlag(Special.MythicUnique) ? 1 : 3)).ToList();
        var def = pool[Random.Shared.Next(pool.Count)];
        Change(who, state =>
        {
            state.Collection[def.Id] = state.Collection.GetValueOrDefault(def.Id) + 1;
            return true;
        });
        if (kill.Player.Commands is { } commands)
            await commands.Reply($"Aether Deck: {def.Name} ({def.Suit}) found! Your collection holds {Load(who).Collection.GetValueOrDefault(def.Id)} cop(ies). /deck add {def.Id} puts one in your deck; /deck lists everything.");
        _log($"{who}: found {def.Id} from a {kill.Monster.Rarity} monster");
    }

    void OnDrops(DropRoll drops)
    {
        if (Game.MapRunOf(drops.Player) is null || CharacterNameOf(drops.Player) is not { } who) return;
        if (!_active.TryGetValue(who, out var run)) return;
        if (run.Kinds.HasFlag(Special.Alchemist) && drops.Monster.Rarity is MonsterRarity.Rare or MonsterRarity.Unique)
        {
            // Alchemist's Transmutation: the kill's own drops are transmuted into basic currency stacks instead.
            drops.Cancel = true;
            int stacks = drops.Monster.Rarity == MonsterRarity.Unique ? 4 : 2;
            drops.Stacks.Add(("Orb of Transmutation", stacks));
            drops.Stacks.Add(("Orb of Augmentation", stacks));
            if (drops.Monster.Rarity == MonsterRarity.Unique) drops.Stacks.Add(("Orb of Alchemy", 1));
        }
        if (run.Kinds.HasFlag(Special.Fortune)) drops.MapRelated *= 2;
        if (run.Kinds.HasFlag(Special.MythicUnique) && drops.Monster.Rarity == MonsterRarity.Unique)
        {
            var unique = Game.DropsFor(drops.Player).UniqueDrop(drops.Monster.Level, Random.Shared,
                itemLevel: Math.Min(100, drops.Monster.Level + 2), inMap: true);
            if (unique?.Item is { } item) drops.Made.Add(item);
        }
    }

    // ---- commands ----

    static string CardList(IEnumerable<string> keys) => string.Join(", ", keys.Select(k => DisplayOf(k)));

    static string Describe(DeckState state) =>
        $"Collection: {string.Join(", ", state.Collection.Where(kv => kv.Value > 0).OrderBy(kv => kv.Key).Select(kv => $"{DisplayOf(kv.Key)} x{kv.Value}"))}"
        + $"\nDeck ({state.Deck.Count}/{MinDeck}-{MaxDeck}): {CardList(state.Deck)}"
        + $"\nDraw pile: {state.DrawPile.Count}, Discard: {state.Discard.Count}"
        + $"\nHand: {(state.Hand.Count > 0 ? CardList(state.Hand) : "(empty - /deck draw)")}"
        + $"\nStaged for next map: {(state.Staged.Count > 0 ? CardList(state.Staged) : "(none - /deck play <card>)")}";

    ChatCommands AddCommands(ChatCommands commands, Player player)
    {
        const string usage = "/deck [draw|play <card>|unplay <slot>|add <card>|remove <card>|upgrade <card>|purge <card>|destroy <card>|reset] (Aether Deck)";
        return commands.Add("deck", usage, async args =>
        {
            await player.Commands!.Reply(await RunDeck(player, args, usage));
        });
    }

    async Task<string> RunDeck(Player player, string[] args, string usage)
    {
        if (CharacterNameOf(player) is not { Length: > 0 } who)
            return "Aether Deck: this character has no name to keep a deck under.";
        string verb = args.Length > 0 ? args[0].ToLowerInvariant() : "";
        string what = string.Join(' ', args.Skip(1)).Trim();
        switch (verb)
        {
            case "":
                return "Aether Deck - " + Describe(Load(who)) + $"\nNext map's Aether budget: {_choices.AetherPerMap} (spent so far by staged cards is deducted when you play).";
            case "draw":
                return DrawCards(who);
            case "play":
                return PlayCard(who, what);
            case "unplay":
                return UnplayCard(who, what);
            case "add":
                return EditDeck(who, what, add: true);
            case "remove":
                return EditDeck(who, what, add: false);
            case "upgrade":
                return Upgrade(who, what);
            case "purge":
            case "destroy":
                return Purge(who, what);
            case "reset":
                return Change(who, state =>
                {
                    var fresh = Starter();
                    state.Collection = fresh.Collection; state.Deck = fresh.Deck; state.DrawPile = fresh.DrawPile;
                    state.Discard = []; state.Hand = []; state.Staged = [];
                    _active.TryRemove(who, out _);
                    return "Aether Deck: deck, collection and piles reset to the starter deck (2 copies of every common card).";
                });
            default:
                return $"Aether Deck: no command \"{verb}\". {usage}";
        }
    }

    static string DrawResult(DeckState state)
    {
        while (state.Hand.Count < HandSize && state.DrawPile.Count > 0)
        {
            var key = state.DrawPile[^1];
            state.DrawPile.RemoveAt(state.DrawPile.Count - 1);
            state.Hand.Add(key);
        }
        return $"Hand: {CardList(state.Hand)}. Draw pile: {state.DrawPile.Count}, Discard: {state.Discard.Count}.";
    }

    string DrawCards(string who)
    {
        return Change(who, state =>
        {
            if (state.Hand.Count > 0) return $"Aether Deck: your hand is not empty ({CardList(state.Hand)}). Play cards into a map and unplayed cards stay in hand for the next one.";
            if (state.DrawPile.Count == 0 && state.Discard.Count > 0)
            {
                state.DrawPile = [.. state.Discard];
                state.Discard = [];
                Shuffle(state.DrawPile);
            }
            if (state.DrawPile.Count == 0)
                return "Aether Deck: your deck is empty of cards to draw (check /deck - the deck may be short of the minimum, or every card is exhausted).";
            return "Aether Deck: " + DrawResult(state);
        });
    }

    static CardDef? Find(string what, out string error)
    {
        error = "";
        if (string.IsNullOrWhiteSpace(what)) { error = "name a card: /deck play <card> (see /deck)."; return null; }
        if (ById.TryGetValue(what.Trim(), out var exact)) return exact;
        var matches = Cards.Where(c => c.Name.Contains(what, StringComparison.OrdinalIgnoreCase) || c.Id.Contains(what, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count == 1) return matches[0];
        error = matches.Count == 0
            ? $"no card matching \"{what}\". Card ids: {string.Join(", ", Cards.Select(c => c.Id))}."
            : $"\"{what}\" matches several cards ({string.Join(", ", matches.Select(c => c.Id))}); be more specific.";
        return null;
    }

    string PlayCard(string who, string what)
    {
        if (Find(what, out string error) is not { } def) return "Aether Deck play: " + error;
        return Change(who, state =>
        {
            // Prefer a gilded copy in hand, else a plain one.
            string? key = state.Hand.Contains(KeyOf(def, true)) ? KeyOf(def, true)
                : state.Hand.Contains(def.Id) ? def.Id : null;
            if (key is null) return $"Aether Deck: {def.Name} is not in your hand ({(state.Hand.Count > 0 ? CardList(state.Hand) : "empty - /deck draw")}).";
            if (state.Staged.Count >= MaxStaged) return $"Aether Deck: only {MaxStaged} cards can be played into one map. /deck unplay <slot> first.";
            int spent = state.Staged.Sum(k => DefOf(k)?.Cost ?? 0) - GeneratedAether(state.Staged);
            int costNow = def.Cost - (def.Kind.HasFlag(Special.GlassCannon) ? 1 : def.Kind.HasFlag(Special.VoidBargain) ? 2 : 0);
            if (spent + costNow > _choices.AetherPerMap)
                return $"Aether Deck: {def.Name} costs {def.Cost} Aether but only {_choices.AetherPerMap - spent} of your {_choices.AetherPerMap} Aether budget is left. Glass Cannon and Void Bargain generate Aether when staged before it.";
            state.Hand.Remove(key);
            state.Staged.Add(key);
            return $"Aether Deck: {DisplayOf(key)} staged in slot {state.Staged.Count} for the next map. Staged: {CardList(state.Staged)}. It resolves when the map opens; unplayed hand cards stay in hand.";
        });
    }

    static int GeneratedAether(IEnumerable<string> staged) => staged.Sum(k =>
        DefOf(k)?.Kind.HasFlag(Special.GlassCannon) == true ? 1 :
        DefOf(k)?.Kind.HasFlag(Special.VoidBargain) == true ? 2 : 0);

    static string UnplayCard(string who, string what)
    {
        if (!int.TryParse(what, out int slot) || slot is < 1 or > MaxStaged)
            return "Aether Deck unplay: /deck unplay <1-3> (the slot to take back).";
        return Change(who, state =>
        {
            if (slot > state.Staged.Count) return $"Aether Deck: slot {slot} is empty (staged: {(state.Staged.Count > 0 ? CardList(state.Staged) : "none")}).";
            var key = state.Staged[slot - 1];
            state.Staged.RemoveAt(slot - 1);
            state.Hand.Add(key);
            return $"Aether Deck: {DisplayOf(key)} taken back into your hand. Staged: {(state.Staged.Count > 0 ? CardList(state.Staged) : "(none)")}.";
        });
    }

    static string EditDeck(string who, string what, bool add)
    {
        if (Find(what, out string error) is not { } def) return "Aether Deck " + (add ? "add" : "remove") + ": " + error;
        return Change(who, state =>
        {
            // Gilded copies are edited by their plain card's name too; prefer the gilded key when one is involved.
            string plainInDeck = def.Id;
            if (add)
            {
                string key = state.Collection.GetValueOrDefault(KeyOf(def, true)) > state.Deck.Count(k => k == KeyOf(def, true))
                    ? KeyOf(def, true) : def.Id;
                int owned = state.Collection.GetValueOrDefault(key);
                int inDeck = state.Deck.Count(k => k == key);
                if (state.Deck.Count >= MaxDeck) return $"Aether Deck: your deck already has {MaxDeck} cards (the maximum). /deck remove <card> first.";
                if (inDeck >= owned) return $"Aether Deck: you own {owned} cop(ies) of {DisplayOf(key)} and all are already in your deck. Find more in maps.";
                state.Deck.Add(key);
                state.DrawPile.Add(key);
                Shuffle(state.DrawPile);
                return $"Aether Deck: {DisplayOf(key)} added to your deck ({state.Deck.Count} cards). It joins the draw pile at once.";
            }
            string removeKey = state.Deck.Contains(KeyOf(def, true)) ? KeyOf(def, true) : plainInDeck;
            if (!state.Deck.Contains(removeKey)) return $"Aether Deck: {def.Name} is not in your deck.";
            if (state.Deck.Count <= MinDeck) return $"Aether Deck: your deck is at the {MinDeck}-card minimum. Find or buy more cards before removing one.";
            state.Deck.Remove(removeKey);
            RemoveEverywhere(state, removeKey);
            return $"Aether Deck: {DisplayOf(removeKey)} removed from your deck ({state.Deck.Count} cards). You still own it; /deck add {def.Id} puts it back.";
        });
    }

    static void RemoveEverywhere(DeckState state, string key)
    {
        state.DrawPile.RemoveAll(k => k == key);
        state.Discard.RemoveAll(k => k == key);
        state.Hand.RemoveAll(k => k == key);
        state.Staged.RemoveAll(k => k == key);
    }

    static string Upgrade(string who, string what)
    {
        if (Find(what, out string error) is not { } def) return "Aether Deck upgrade: " + error;
        return Change(who, state =>
        {
            string plain = def.Id, gilded = KeyOf(def, true);
            int owned = state.Collection.GetValueOrDefault(plain);
            if (owned < 3) return $"Aether Deck: upgrading {def.Name} needs 3 plain copies in your collection; you own {owned}.";
            state.Collection[plain] = owned - 3;
            if (state.Collection[plain] == 0) state.Collection.Remove(plain);
            state.Collection[gilded] = state.Collection.GetValueOrDefault(gilded) + 1;
            // Swap one plain deck copy for the gilded one when the plain one is in the deck.
            int at = state.Deck.IndexOf(plain);
            if (at >= 0)
            {
                state.Deck[at] = gilded;
                ReplaceEverywhere(state, plain, gilded);
            }
            return $"Aether Deck: 3 copies of {def.Name} combined into 1 Gilded copy (50% stronger effects).";
        });
    }

    static void ReplaceEverywhere(DeckState state, string from, string to)
    {
        for (int i = 0; i < state.DrawPile.Count; i++) if (state.DrawPile[i] == from) state.DrawPile[i] = to;
        for (int i = 0; i < state.Discard.Count; i++) if (state.Discard[i] == from) state.Discard[i] = to;
        for (int i = 0; i < state.Hand.Count; i++) if (state.Hand[i] == from) state.Hand[i] = to;
        for (int i = 0; i < state.Staged.Count; i++) if (state.Staged[i] == from) state.Staged[i] = to;
    }

    static string Purge(string who, string what)
    {
        if (Find(what, out string error) is not { } def) return "Aether Deck purge: " + error;
        return Change(who, state =>
        {
            string key = state.Collection.ContainsKey(KeyOf(def, true)) ? KeyOf(def, true) : def.Id;
            int owned = state.Collection.GetValueOrDefault(key);
            if (owned == 0) return $"Aether Deck: you own no copy of {def.Name} to purge.";
            if (owned == 1) state.Collection.Remove(key); else state.Collection[key] = owned - 1;
            int at = state.Deck.IndexOf(key);
            if (at >= 0 && state.Deck.Count > MinDeck)
            {
                state.Deck.RemoveAt(at);
                RemoveEverywhere(state, key);
            }
            return $"Aether Deck: 1 copy of {DisplayOf(key)} destroyed for good (deck thinning). You own {state.Collection.GetValueOrDefault(key)} now; your deck has {state.Deck.Count} cards.";
        });
    }
}
