using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;
using GameServer.Modules.CosmeticsAndPets;
using GameServer.Modding;

public sealed class PetLootMod : IMod
{
    public sealed record Profile(bool Enabled, bool Gold, int Range, bool CommonCurrency, Dictionary<string, int> Rules)
    {
        public double MovementSpeed { get; init; } = 2;
        public bool AllCurrency { get; init; }
        public bool DivinationCards { get; init; }
        public bool MapFragments { get; init; }
    }
    public sealed record Choices(bool Enabled, bool Gold, int Range, bool CommonCurrency,
        Dictionary<string, int> Rules, Dictionary<string, Profile> Profiles)
    {
        public string? Language { get; init; } = "en";
        public double MovementSpeed { get; init; } = 2;
        public bool AllCurrency { get; init; }
        public bool DivinationCards { get; init; }
        public bool MapFragments { get; init; }
    }

    static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
    {
        "Chaos Orb", "Divine Orb", "Exalted Orb", "Mirror of Kalandra", "Orb of Annulment",
        "Orb of Alteration", "Orb of Alchemy", "Orb of Augmentation", "Orb of Chance", "Orb of Transmutation",
        "Orb of Fusing", "Chromatic Orb", "Jeweller's Orb", "Orb of Regret", "Orb of Scouring",
        "Regal Orb", "Blessed Orb", "Vaal Orb", "Gemcutter's Prism", "Glassblower's Bauble"
    };
    readonly object choicesGate = new();
    readonly SemaphoreSlim saveGate = new(1, 1);
    readonly ConditionalWeakTable<Player, RunState> states = new();
    IModContext mod = null!;
    Choices choices = null!;
    volatile bool zh;

    sealed class RunState
    {
        internal readonly SemaphoreSlim Gate = new(1, 1);
        internal readonly Dictionary<uint, double> RetryAfter = [];
        internal uint? Item, Pet;
        internal int WalkVersion;
        internal double Seconds, Started;
    }

    public void Load(IModContext context)
    {
        mod = context;
        var loaded = mod.Settings<Choices>();
        bool isZh = IsSimplifiedChinese(loaded.Language);
        // A hand-edited settings file gets the same 0.25-10 range /petloot speed and Waypoint enforce.
        // SaveSettings writes this record back: normalize Language to the exact value the choice schema accepts.
        choices = loaded with { Language = isZh ? "zh-Hans" : "en", Rules = Normalize(loaded.Rules), MovementSpeed = Speed(loaded.MovementSpeed),
            Profiles = loaded.Profiles.ToDictionary(p => p.Key,
                p => p.Value with { Rules = Normalize(p.Value.Rules), MovementSpeed = Speed(p.Value.MovementSpeed) }) };
        zh = isZh;
        GameEvents.AreaTick.Add(mod.Manifest.Id, GameEvents.Always(Tick));
        GameEvents.MovementSpeed.Add(mod.Manifest.Id, (player, id, speed) =>
        {
            if (!mod.Lifetime.IsActive) return speed;
            lock (player.Pets)
                return player.Pets.ContainsKey(id) ? speed * ProfileOf(player).MovementSpeed : speed;
        });
        GameEvents.Command(mod.Manifest.Id, "petloot", "/petloot [on|off|toggle|list|nearby|gold|common|range|speed|allow|block|remove|reset]", Command);
        mod.Log("opt-in pet pickup; /petloot for this character's rules.");
    }

    static string Key(Player player) => string.Join("|", new[] { player.Character.Account ?? "", player.Character.League ?? "Standard", Program.CharacterName(player) }
        .Select(Uri.EscapeDataString));

    static double Speed(double value) => double.IsFinite(value) ? Math.Clamp(value, .25, 10) : 2;

    // settings.json offers exactly "en" and "zh-Hans"; ModSettings merges and validates the stored values inside
    // mod.Settings<Choices>() during Load(), logs any rejected value and falls back to "en".
    static bool IsSimplifiedChinese(string? language) => string.Equals(language, "zh-Hans", StringComparison.Ordinal);

    static Dictionary<string, int> Normalize(Dictionary<string, int> rules)
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in rules) result[key] = value;
        return result;
    }

    Profile ProfileOf(Player player)
    {
        lock (choicesGate)
            return choices.Profiles.GetValueOrDefault(Key(player))
                ?? new(choices.Enabled, choices.Gold, choices.Range, choices.CommonCurrency, choices.Rules)
                    {
                        MovementSpeed = choices.MovementSpeed, AllCurrency = choices.AllCurrency,
                        DivinationCards = choices.DivinationCards, MapFragments = choices.MapFragments,
                    };
    }

    sealed record Candidate(uint Id, WorldItemObject Item, ItemCatalog.BaseType Type);

    bool Active(Player player) => mod.Lifetime.IsActive && Game.CurrentGameRules && !player.Closed
        && !player.LeavingArea && !player.Paused && player.Connection.PlayerSent && player.PlayerLife > 0 && !player.RageRetired
        && Program.ModulesFor(player).Contains("Game") && Program.ModulesFor(player).Contains("Cosmetics")
        && !Game.HardcoreProgressBlocked(player) && GameEvents.AllowsLoot(player);

    static bool Visible(Player player, uint id)
    {
        var origin = player.Instance.Ground.Origin(id);
        return origin.Shared || ReferenceEquals(origin.By, player);
    }

    static Candidate[] Nearby(Player player, Profile profile)
    {
        var pos = player.Walk.Position(player.Clock.Elapsed.TotalSeconds);
        var items = Game.ItemsFor(player);
        var nearby = new List<Candidate>();
        foreach (var (id, item) in player.Instance.Ground.Within(pos.X, pos.Y, Math.Clamp(profile.Range, 5, 100), _ => true))
            if (Visible(player, id) && items.ByHash(item.Item.TypeHash) is { } type)
                nearby.Add(new(id, item, type));
        return nearby.ToArray();
    }

    static bool Accept(Candidate drop, Profile profile)
    {
        bool gold = Game.IsGold(drop.Item);
        if (!profile.Enabled || drop.Item.PlayerDropped || drop.Type.Quest is not null
            || (gold ? !profile.Gold : drop.Type.MaxStack <= 1)) return false;
        if (!profile.Rules.TryGetValue(drop.Type.Id, out int minimum)
            && !profile.Rules.TryGetValue(drop.Type.Name, out minimum))
        {
            bool selected = gold || profile.CommonCurrency && Common.Contains(drop.Type.Name)
                || drop.Type.Class switch
                {
                    "StackableCurrency" => profile.AllCurrency,
                    "DivinationCard" => profile.DivinationCards,
                    "MapFragment" => profile.MapFragments,
                    _ => false,
                };
            minimum = selected ? 1 : 0;
        }
        return minimum > 0 && drop.Item.Item.StackSize >= minimum;
    }

    readonly record struct ReturnWalk(uint Pet, int Version);

    static ReturnWalk? ClearTarget(RunState state)
    {
        uint? pet = state.Pet;
        state.Item = state.Pet = null;
        return pet is uint id ? new ReturnWalk(id, state.WalkVersion) : null;
    }

    Task Release(Player player, RunState state) =>
        ClearTarget(state) is { } walk ? ReturnPet(player, state, walk) : Task.CompletedTask;

    // A command releases the gate before sending. A newer pickup walk takes priority at the send gate.
    Task ReturnPet(Player player, RunState state, ReturnWalk walk) =>
        Active(player) ? CosmeticsFeature.WalkPetTo(player, walk.Pet, player.Walk.Position(player.Clock.Elapsed.TotalSeconds),
            () => Active(player) && Volatile.Read(ref state.WalkVersion) == walk.Version) : Task.CompletedTask;

    static Candidate? FindTarget(Player player, RunState state, Profile profile)
    {
        double now = player.Clock.Elapsed.TotalSeconds;
        var from = player.Walk.Position(now);
        lock (player.Pets)
        {
            if (state.Pet is uint id && player.Pets.TryGetValue(id, out var pet))
                from = pet.Walk.Position(now);
            else
                state.Item = state.Pet = null;
        }

        Candidate? nearest = null;
        double nearestDistance = double.PositiveInfinity;
        foreach (var drop in Nearby(player, profile))
        {
            if (!Accept(drop, profile) || state.RetryAfter.ContainsKey(drop.Id)) continue;
            if (drop.Id == state.Item) return drop;
            double distance = Distance(from.X, from.Y, drop.Item.GridX, drop.Item.GridY);
            if (distance < nearestDistance) { nearestDistance = distance; nearest = drop; }
        }
        return nearest;
    }

    async Task<bool> StartWalk(Player player, RunState state, Candidate drop)
    {
        var to = (X: drop.Item.GridX, Y: drop.Item.GridY);
        double now = player.Clock.Elapsed.TotalSeconds;
        uint collector;
        lock (player.Pets)
        {
            if (player.Pets.Count == 0) { state.Item = state.Pet = null; return false; }
            collector = state.Pet is uint id && player.Pets.ContainsKey(id) ? id
                : player.Pets.MinBy(p => { var pos = p.Value.Walk.Position(now); return Distance(pos.X, pos.Y, to.X, to.Y); }).Key;
        }
        Interlocked.Increment(ref state.WalkVersion);
        state.Pet = collector;
        state.Item = drop.Id;
        state.Started = state.Seconds;
        if (await CosmeticsFeature.WalkPetTo(player, collector, to, () => Active(player))) return true;
        await Release(player, state);
        return false;
    }

    async Task Tick(Player player, double seconds)
    {
        var state = states.GetValue(player, _ => new());
        await state.Gate.WaitAsync();
        try
        {
            var profile = ProfileOf(player);
            if (!profile.Enabled || !Active(player)) { await Release(player, state); return; }
            state.Seconds += Math.Max(0, seconds);
            foreach (uint old in state.RetryAfter.Where(e => e.Value <= state.Seconds).Select(e => e.Key).ToArray())
                state.RetryAfter.Remove(old);
            var drop = FindTarget(player, state, profile);
            if (drop is null) { await Release(player, state); return; }
            if (drop.Id != state.Item && !await StartWalk(player, state, drop)) return;
            var to = (X: drop.Item.GridX, Y: drop.Item.GridY);
            Game.GroundPickup? pickup = null;
            lock (player.Pets)
            {
                if (Active(player) && state.Pet is uint id && player.Pets.TryGetValue(id, out var pet) && Visible(player, drop.Id)
                    && ReferenceEquals(player.Instance.Ground.Get(drop.Id), drop.Item))
                {
                    var current = ProfileOf(player);
                    double now = player.Clock.Elapsed.TotalSeconds;
                    var owner = player.Walk.Position(now); var collector = pet.Walk.Position(now);
                    if (Accept(drop, current) && Distance(owner.X, owner.Y, to.X, to.Y) <= Math.Clamp(current.Range, 5, 100))
                    {
                        if (Distance(collector.X, collector.Y, to.X, to.Y) <= 2)
                            pickup = Game.TakeGroundStack(player, drop.Id, drop.Item);
                        else if (state.Seconds - state.Started < 10) return;
                    }
                }
            }
            state.Item = null;
            if (pickup is not null)
                await Game.SendPickup(player, drop.Id, pickup);
            else state.RetryAfter[drop.Id] = state.Seconds + 2;

            // Start the next walk before the following tick can send the collector back to its owner.
            if (Active(player) && FindTarget(player, state, profile) is { } next)
                await StartWalk(player, state, next);
            else
                await Release(player, state);
        }
        finally { state.Gate.Release(); }
    }

    static double Distance(int x, int y, int toX, int toY) => Math.Sqrt(Math.Pow((double)x - toX, 2) + Math.Pow((double)y - toY, 2));

    async Task Command(Player player, string[] args)
    {
        var state = states.GetValue(player, _ => new());
        var (reply, walk) = await PrepareCommand(player, state, args);
        if (walk is { } pending)
        {
            // The settings are already saved. A failed walk must not invite a second toggle.
            try { await ReturnPet(player, state, pending); }
            catch (Exception e) { mod.Log($"/petloot settings saved but the pet could not return: {e.Message}"); }
        }
        // Saving can reload this mod during the walk. The command still belongs to the connected player.
        if (reply is not null && !player.Closed) await player.Commands!.Reply(reply);
    }

    async Task<(string? Reply, ReturnWalk? Walk)> PrepareCommand(Player player, RunState state, string[] args)
    {
        bool isZh = zh;
        string L(string en, string zhText) => isZh ? zhText : en;
        await state.Gate.WaitAsync();
        try
        {
            if (!mod.Lifetime.IsActive) return default;
            var profile = ProfileOf(player);
            string action = args.Length == 0 ? "status" : args[0].ToLowerInvariant();
            if (action is "status" or "list")
            {
                if (isZh)
                {
                    string rulesZh = string.Join("、", profile.Rules.OrderBy(r => r.Key, StringComparer.OrdinalIgnoreCase).Select(r => $"{r.Key}：{(r.Value == 0 ? "禁止" : "最低 " + r.Value)}"));
                    static string OnOff(bool value) => value ? "是" : "否";
                    return (
                        $"宠物拾取：{(profile.Enabled ? "已开启" : "已暂停")}；金币 {OnOff(profile.Gold)}；常用通货 {OnOff(profile.CommonCurrency)}；所有通货 {OnOff(profile.AllCurrency)}；命运卡 {OnOff(profile.DivinationCards)}；地图碎片 {OnOff(profile.MapFragments)}；半径 {profile.Range}；宠物速度 {profile.MovementSpeed.ToString(System.Globalization.CultureInfo.InvariantCulture)} 倍。\n"
                        + $"单项规则：{(rulesZh.Length == 0 ? "无" : rulesZh)}\n"
                        + "/petloot on|off|toggle|list; gold|common on|off; range 5-100; speed 0.25-10; allow <物品名> [最低数量]; block|remove <物品名>; nearby; reset", null);
                }
                else
                {
                    string rulesEn = string.Join(", ", profile.Rules.OrderBy(r => r.Key, StringComparer.OrdinalIgnoreCase).Select(r => $"{r.Key}: {(r.Value == 0 ? "blocked" : "min " + r.Value)}"));
                    return (
                        $"Pet Loot: {(profile.Enabled ? "on" : "paused")}; gold {profile.Gold}; common currency {profile.CommonCurrency}; all currency {profile.AllCurrency}; cards {profile.DivinationCards}; fragments {profile.MapFragments}; range {profile.Range}; pet speed {profile.MovementSpeed.ToString(System.Globalization.CultureInfo.InvariantCulture)}x.\n"
                        + $"Overrides: {(rulesEn.Length == 0 ? "none" : rulesEn)}\n"
                        + "/petloot on|off|toggle|list; gold|common on|off; range 5-100; speed 0.25-10; allow <item> [minimum]; block|remove <item>; nearby; reset", null);
                }
            }
            if (action == "nearby")
            {
                var nearby = Nearby(player, profile).Take(12).ToArray();
                return (nearby.Length == 0 ? L("No nearby items.", "附近没有物品。")
                    : string.Join("\n", nearby.Select(i => $"{i.Type.Name} x{i.Item.Item.StackSize}: {i.Type.Id}")), null);
            }
            // Serialize read-modify-save-commit across players so two concurrent commands cannot lose
            // each other's profile updates; choicesGate stays a fast in-memory gate for readers.
            await saveGate.WaitAsync();
            try
            {
                if (!mod.Lifetime.IsActive) return default;
                profile = ProfileOf(player);
                string? option = args.Length == 2 ? args[1].ToLowerInvariant() : null;
                if (action is "on" or "off" or "toggle")
                    profile = profile with { Enabled = action == "on" || action == "toggle" && !profile.Enabled };
                else if (action is "gold" or "common" && option is "on" or "off")
                    profile = action == "gold" ? profile with { Gold = option == "on" } : profile with { CommonCurrency = option == "on" };
                else if (action == "range" && args.Length == 2 && int.TryParse(args[1], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int range) && range is >= 5 and <= 100)
                    profile = profile with { Range = range };
                else if (action == "speed")
                {
                    if (args.Length != 2 || !double.TryParse(args[1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out double speed) || !double.IsFinite(speed) || speed is < .25 or > 10)
                        return (L("Use /petloot speed <0.25-10>; 1 is normal, 2 is double speed.", "用法：/petloot speed <0.25-10>；1 为正常速度，2 为两倍速。"), null);
                    profile = profile with { MovementSpeed = speed };
                }
                else if (action is "allow" or "block" or "remove" && args.Length > 1)
                {
                    int minimum = 1, end = args.Length;
                    if (action == "allow" && args.Length > 2 && int.TryParse(args[^1], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int parsed)) { minimum = parsed; end--; }
                    string name = string.Join(" ", args.Skip(1).Take(end - 1)).Trim().Trim('"');
                    if (name.Length == 0 || minimum is < 1 or > 65535)
                        return (L("Use /petloot allow <item name or metadata> [1-65535].", "用法：/petloot allow <物品名或元数据 ID> [1-65535]。"), null);
                    var rules = new Dictionary<string, int>(profile.Rules, StringComparer.OrdinalIgnoreCase);
                    if (action == "remove") rules.Remove(name);
                    else rules[name] = action == "block" ? 0 : minimum;
                    profile = profile with { Rules = rules };
                }
                else if (action != "reset")
                    return (L("Unknown option. /petloot lists commands and current rules.", "未知选项。/petloot 会列出命令与当前规则。"), null);

                Choices next;
                lock (choicesGate)
                {
                    if (!mod.Lifetime.IsActive) return default;
                    var profiles = new Dictionary<string, Profile>(choices.Profiles);
                    if (action == "reset") profiles.Remove(Key(player)); else profiles[Key(player)] = profile;
                    next = choices with { Profiles = profiles };
                }
                try { mod.SaveSettings(next); }
                catch (Exception e) when (e is ArgumentException or FormatException or System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
                {
                    mod.Log($"/petloot settings were not saved: {e.Message}");
                    return (L("Pet Loot: not saved; settings were left unchanged.", "宠物拾取：保存失败，未更改设置。"), null);
                }
                lock (choicesGate)
                {
                    if (mod.Lifetime.IsActive) choices = next;
                }
                var walk = ClearTarget(state);
                return (isZh
                    ? (action == "reset" ? "宠物拾取：该角色已恢复使用服务器默认设置。"
                        : $"宠物拾取已为 {Program.CharacterName(player)} 保存：{(profile.Enabled ? "已开启" : "已暂停")}。使用 /petloot list 查看。")
                    : (action == "reset" ? "Pet Loot: this character now uses the server defaults."
                        : $"Pet Loot saved for {Program.CharacterName(player)}: {(profile.Enabled ? "on" : "paused")}. /petloot list"), walk);
            }
            finally { saveGate.Release(); }
        }
        finally { state.Gate.Release(); }
    }
}
