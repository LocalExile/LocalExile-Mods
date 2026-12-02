using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.HeadhunterQoL;

/// <summary>
/// Server half of <c>headhunterqol</c>.
/// Lists the player's active stolen monster modifiers: read live from the core's <c>player.StolenMods</c>
/// (Headhunter, Inspired Learning, Haemophilia) plus Replica Headhunter steals tracked here on kill. Streams
/// snapshots to the client panel only while it is open (Alt+H), keeps the Headhunter buff icon pinned with the
/// summed stack count, and provides a <c>/hh</c> chat fallback.
/// </summary>
public sealed class HeadhunterQoLMod : IMod, IDisposable
{
    const string CommandUsage = "/hh (lists active stolen Headhunter modifiers and timers)";

    sealed class TrackedBuff
    {
        public required string Name;
        public required string ModId;
        public required string Source;
        public double Until;
    }

    sealed class PlayerState
    {
        public readonly Lock Gate = new();
        // Only Replica (magic-monster) steals: the core keeps those in a private list. Everything else
        // (Headhunter, Inspired Learning, Haemophilia) is read live from player.StolenMods.
        public readonly Dictionary<ushort, TrackedBuff> Buffs = [];
        public bool TabOpen;
        public int LastPushedCount = -1;
        public double LastPushedAt;
    }

    // While the panel is open, push on any count change, and at least this often so refreshed timers show.
    const double PushIntervalSeconds = 2;

    readonly record struct CharacterOptions(bool BlockShroudWalker, bool HideVisualClutter, bool DisableGiantSize);

    // Visual-clutter buff rows published by UniqueBeltsFeature for stolen auras/domes/rings/crystals.
    // Clearing these hides the on-character visual clutter while keeping 100% of the stolen stats & combat effects.
    static readonly ushort[] VisualClutterBuffRows =
    [
        88,   // PhysicalDamageAura
        89,   // SpeedAura
        90,   // LifeRegenAura
        92,   // EnergyShieldAura
        93,   // EnergyShieldBubble (Arcane Buffer dome)
        94,   // AccuracyCritAura
        135,  // BenevolentAura dome
        1521, // HinderAura ring
        1995, // Executioner red ring
        2004, // LivingCrystals
        2006, // DroughtAura ring
        2007, // ManaDonut
        2008, // TemporalBubble giant dome
        2022, 2023, 2024, 2025, 2026, // CycleBuffRows (elemental/phys/chaos empowerment)
    ];

    readonly NativeBridgeProtocol _bridge = new();
    readonly ConditionalWeakTable<Player, PlayerState> _states = new();
    readonly ConcurrentDictionary<string, CharacterOptions> _optionsByChar = new(StringComparer.OrdinalIgnoreCase);
    readonly List<IDisposable> _subscriptions = [];
    bool _disposed;

    CharacterOptions OptionsFor(Player player) =>
        !string.IsNullOrEmpty(player.Character?.Name) && _optionsByChar.TryGetValue(player.Character.Name, out var opts)
            ? opts
            : default;

    bool IsShroudBlocked(Player player) => OptionsFor(player).BlockShroudWalker;

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        _subscriptions.Add(GameEvents.BeforeEnterMessages.Add(id, OnBeforeEnterMessages));
        _subscriptions.Add(GameEvents.AreaTick.Add(id, GameEvents.Always(OnAreaTick)));
        _subscriptions.Add(GameEvents.BuffCancel.Add(id, OnBuffCancel));
        _subscriptions.Add(GameEvents.Kill.Add(id, OnKill));
        _subscriptions.Add(GameEvents.PlayerDeath.Add(id, OnPlayerDeath));
        _subscriptions.Add(GameEvents.PlayerLeaving.Add(id, OnPlayerLeaving));
        _subscriptions.Add(GameEvents.Stats.Add(id, OnStats));
        _subscriptions.Add(GameEvents.Packet(InstanceRulesets.ActionId).Add(id, HandleRulesetAction));
        _subscriptions.Add(GameEvents.Packet(InstancePause.RequestId).Add(id, HandlePauseRequest));
        _subscriptions.Add(GameEvents.Command(id, "hh", CommandUsage, HandleCommand));

        mod.Log("Loaded Headhunter QoL (pinned Headhunter buff, Alt+H panel, /hh).");
    }

    static Buff PersistentHeadhunterBuff(uint playerId) =>
        new(StolenMods.BuffRow, playerId, KeepInstance: true);

    IEnumerable<(string Log, byte[] Message)> OnBeforeEnterMessages(Player player)
    {
        if (!_disposed && !player.Closed && !player.LeavingArea)
            player.Area.Buffs.Set(player.Id, PersistentHeadhunterBuff(player.Id));
        return [];
    }

    Task OnAreaTick(Player player, double _)
    {
        if (_disposed || player.Closed || player.LeavingArea)
            return Task.CompletedTask;

        // Runs after UniqueBeltsFeature.StepUniqueBeltEffects and before AreaBuffs.Publish():
        // Maintains the mod's persistent leftmost Headhunter buff (adds no stats of its own, hidden from the
        // Headhunter Buffs panel list) and displays the live sum of all active stolen monster modifiers as its stack count.
        var opts = OptionsFor(player);
        if (opts.BlockShroudWalker)
            StripShroudWalker(player);
        if (opts.HideVisualClutter)
            ClearVisualClutterBuffs(player);

        PushIfOpen(player);

        (int trackedCount, double maxRemaining) = GetTrackedSummary(player);
        var current = player.Area.Buffs.Get(player.Id, StolenMods.BuffRow, player.Id);

        int coreStacks = current?.Stacks ?? 0;
        int sumStacks = Math.Max(coreStacks, trackedCount);

        if (sumStacks <= 0)
        {
            if (current is null || current.Stacks is not null || current.U68 is not null || !current.KeepInstance)
                player.Area.Buffs.Set(player.Id, PersistentHeadhunterBuff(player.Id));
            return Task.CompletedTask;
        }

        ushort desiredStacks = (ushort)Math.Min(sumStacks, ushort.MaxValue);
        uint? desiredU68 = current?.U68 ?? (maxRemaining > 0 ? Buff.Seconds(maxRemaining) : null);

        if (current is null || !current.KeepInstance || current.Stacks != desiredStacks || (current.U68 is null && desiredU68 is not null))
        {
            player.Area.Buffs.Set(player.Id, new Buff(
                StolenMods.BuffRow,
                player.Id,
                U68: desiredU68,
                Stacks: desiredStacks,
                KeepInstance: true));
        }

        return Task.CompletedTask;
    }

    (int Count, double MaxRemaining) GetTrackedSummary(Player player)
    {
        double now = global::Game.AreaTime(player);
        var active = ActiveStolen(player.StolenMods, now);
        int count = active.Count;
        double maxRem = 0;
        foreach (var a in active)
            maxRem = Math.Max(maxRem, a.Remaining);

        if (_states.TryGetValue(player, out var state))
        {
            lock (state.Gate)
            {
                PruneLocked(state, now);
                count += state.Buffs.Count;
                foreach (var entry in state.Buffs.Values)
                    maxRem = Math.Max(maxRem, entry.Until - now);
            }
        }
        return (count, maxRem);
    }

    /// <summary>Sends a fresh snapshot while the panel is open: on any change in count, else every few seconds.</summary>
    void PushIfOpen(Player player)
    {
        if (!_states.TryGetValue(player, out var state) || !_bridge.IsPluginReady(player)) return;
        double now = global::Game.AreaTime(player);
        HeadhunterSnapshotNotification snapshot;
        lock (state.Gate)
        {
            if (!state.TabOpen) return;
            snapshot = BuildSnapshotLocked(player, state, now);
            if (snapshot.TotalCount == state.LastPushedCount && now - state.LastPushedAt < PushIntervalSeconds) return;
            state.LastPushedCount = snapshot.TotalCount;
            state.LastPushedAt = now;
        }
        _ = _bridge.SendSnapshotAsync(player, snapshot);
    }

    Task<bool> OnBuffCancel(Player player, ushort buffInstance)
    {
        if (_disposed || buffInstance == 0 || player.Closed || player.LeavingArea)
            return Task.FromResult(false);

        var activeBuff = player.Area.Buffs.Find(player.Id, buffInstance);
        // Never allow right-clicking the Headhunter buff to remove the persistent icon.
        return Task.FromResult(activeBuff?.Row == StolenMods.BuffRow);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        foreach (var sub in _subscriptions)
            sub.Dispose();
        _subscriptions.Clear();
        _bridge.Clear();
    }

    void OnKill(KillContext kill)
    {
        if (_disposed) return;
        if (!global::Game.KilledByPlayerOrOwned(kill)) return;

        var player = kill.Player;
        var monster = kill.Monster;
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return;
        if (IsShroudBlocked(player))
            StripShroudWalker(player);

        // Rares (Headhunter / Inspired Learning) land in player.StolenMods via the core; only Replica's
        // magic-monster steals need tracking here.
        if (monster.Rarity != MonsterRarity.Magic) return;
        if (!monster.Mods.Affixes.Any()) return;

        var stats = global::Game.CharacterPlayerStats(player);
        if (stats.GetValueOrDefault(Stat.GainMagicMonsterModsOnKillPctChance) <= 0) return;
        var catalog = global::Game.ItemsFor(player).Mods;
        double now = global::Game.AreaTime(player);
        const double duration = StolenMods.Seconds;
        const string source = "Replica";

        var state = _states.GetOrCreateValue(player);
        double until = now + duration;

        lock (state.Gate)
        {
            PruneLocked(state, now);
            foreach (var affix in StolenMods.EligibleAffixes(monster.Mods, catalog))
            {
                if (catalog.ByHash(affix.Hash) is not { } row) continue;
                if (IsShroudBlocked(player) && string.Equals(row.Id, ShroudWalkerModId, StringComparison.Ordinal))
                    continue;
                if (state.Buffs.TryGetValue(affix.Hash, out var existing))
                {
                    existing.Until = Math.Max(existing.Until, until);
                }
                else
                {
                    state.Buffs[affix.Hash] = new TrackedBuff
                    {
                        Name = FormatModName(row.Name, row.Id),
                        ModId = row.Id,
                        Source = source,
                        Until = until,
                    };
                }
            }
        }
        // The next area tick pushes the change to an open panel.
    }

    Task OnPlayerDeath(PlayerDiedContext context)
    {
        ClearPlayer(context.Player, notifyClient: true);
        return Task.CompletedTask;
    }

    Task OnPlayerLeaving(Player player, string _)
    {
        ClearPlayer(player, notifyClient: false);
        _bridge.Remove(player);
        return Task.CompletedTask;
    }

    Task<bool> HandleRulesetAction(Player player, byte[] message)
    {
        if (_disposed) return Task.FromResult(false);
        return _bridge.TryHandleRulesetActionAsync(player, message, HandleTabStateAsync, HandleOptionsAsync, HandleClearBuffsAsync);
    }

    async Task HandleOptionsAsync(Player player, HeadhunterOptionsRequest req)
    {
        if (_disposed || player.Closed || player.LeavingArea) return;
        var prev = OptionsFor(player);
        var next = new CharacterOptions(req.BlockShroudWalker, req.HideVisualClutter, req.DisableGiantSize);
        if (!string.IsNullOrEmpty(player.Character?.Name))
            _optionsByChar[player.Character.Name] = next;

        if (next.BlockShroudWalker)
            StripShroudWalker(player);

        if (next.HideVisualClutter)
        {
            ClearVisualClutterBuffs(player);
        }
        else if (prev.HideVisualClutter)
        {
            // Light-switch OFF: reset UniqueBeltsFeature's Shown* timers so active visuals re-appear on next tick.
            ResetVisualShownTimers(player);
        }

        if (next.DisableGiantSize != prev.DisableGiantSize)
            player.MarkStatsDirty(StatInput.Items);

        if (_states.TryGetValue(player, out var state))
        {
            double now = global::Game.AreaTime(player);
            HeadhunterSnapshotNotification? snapshot = null;
            lock (state.Gate)
            {
                if (state.TabOpen)
                {
                    PruneLocked(state, now);
                    snapshot = BuildSnapshotLocked(player, state, now);
                    state.LastPushedCount = snapshot.TotalCount;
                    state.LastPushedAt = now;
                }
            }
            if (snapshot is not null)
                await _bridge.SendSnapshotAsync(player, snapshot).ConfigureAwait(false);
        }
    }

    void OnStats(StatSheet sheet)
    {
        if (_disposed || !OptionsFor(sheet.Player).DisableGiantSize) return;
        if (sheet.Player.StolenMods.Count == 0) return;

        // Cancel only the stolen character-size growth (zero-allocation scan over _stacks) while keeping
        // 100% of Berserker / Soul Eater / Union of Souls damage, speed, and damage reduction.
        (int baseScale, int scale, int capScale) = SumStolenScaleStats(sheet.Player.StolenMods);
        if (baseScale > 0) sheet.Add(Stat.BaseActorScalePlusPct, -baseScale);
        if (scale > 0) sheet.Add(Stat.ActorScalePlusPct, -scale);
        if (capScale > 0) sheet.Add(Stat.CappedActorScalePlusPct, -capScale);
    }

    static void ClearVisualClutterBuffs(Player player)
    {
        var buffs = player.Area.Buffs;
        uint id = player.Id;
        for (int i = 0; i < VisualClutterBuffRows.Length; i++)
        {
            ushort row = VisualClutterBuffRows[i];
            buffs.Clear(id, row, id, auraSource: true);
            buffs.Clear(id, row, id, auraSource: false);
        }
    }

    static void ResetVisualShownTimers(Player player)
    {
        EnsureBeltReflection();
        try
        {
            if (_specialsTable is null || _specialsTryGet is null) return;
            object?[] args = [player, null];
            if (_specialsTryGet.Invoke(_specialsTable, args) is not true || args[1] is not { } specialState) return;
            foreach (var f in specialState.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (f.Name.StartsWith("Shown", StringComparison.Ordinal))
                {
                    if (f.FieldType == typeof(double)) f.SetValue(specialState, 0.0);
                    else if (f.FieldType == typeof(int)) f.SetValue(specialState, -1);
                }
            }
        }
        catch (Exception) { }
    }

    async Task HandleClearBuffsAsync(Player player, HeadhunterClearBuffsRequest _)
    {
        if (_disposed || player.Closed || player.LeavingArea) return;
        ClearAllStolenBuffs(player);

        if (_states.TryGetValue(player, out var state))
        {
            double now = global::Game.AreaTime(player);
            HeadhunterSnapshotNotification? snapshot = null;
            lock (state.Gate)
            {
                state.Buffs.Clear();
                if (state.TabOpen)
                {
                    snapshot = BuildSnapshotLocked(player, state, now);
                    state.LastPushedCount = snapshot.TotalCount;
                    state.LastPushedAt = now;
                }
            }
            if (snapshot is not null)
                await _bridge.SendSnapshotAsync(player, snapshot).ConfigureAwait(false);
        }
    }

    Task<bool> HandlePauseRequest(Player player, byte[] message)
    {
        // Observe C->S 0x1d4 (Escape / pause menu) and push the new pause state to the client HUD immediately,
        // while always returning false so the Gateway's own pause handler runs normally.
        if (_disposed || player.Closed || player.LeavingArea || message.Length < 3)
            return Task.FromResult(false);

        bool paused = message[2] != 0;
        if (_bridge.IsPluginReady(player) && _states.TryGetValue(player, out var state))
        {
            double now = global::Game.AreaTime(player);
            HeadhunterSnapshotNotification? snapshot = null;
            lock (state.Gate)
            {
                if (state.TabOpen)
                {
                    PruneLocked(state, now);
                    snapshot = BuildSnapshotLocked(player, state, now, pausedOverride: paused);
                    state.LastPushedCount = snapshot.TotalCount;
                    state.LastPushedAt = now;
                }
            }
            if (snapshot is not null)
                _ = _bridge.SendSnapshotAsync(player, snapshot);
        }

        return Task.FromResult(false);
    }

    async Task HandleTabStateAsync(Player player, HeadhunterTabStateRequest req)
    {
        if (_disposed) return;

        var state = _states.GetOrCreateValue(player);
        double now = global::Game.AreaTime(player);
        HeadhunterSnapshotNotification? snapshot = null;

        lock (state.Gate)
        {
            state.TabOpen = req.Open;
            if (req.Open)
            {
                PruneLocked(state, now);
                snapshot = BuildSnapshotLocked(player, state, now);
            }
        }

        if (snapshot is not null)
            await _bridge.SendSnapshotAsync(player, snapshot).ConfigureAwait(false);
    }

    async Task HandleCommand(Player player, string[] _)
    {
        if (_disposed) return;

        var state = _states.GetOrCreateValue(player);
        double now = global::Game.AreaTime(player);
        HeadhunterSnapshotNotification snapshot;
        lock (state.Gate)
        {
            PruneLocked(state, now);
            snapshot = BuildSnapshotLocked(player, state, now);
        }

        if (snapshot.TotalCount == 0)
        {
            await Program.Send(player, InstanceChat.ChatLine("[Headhunter] No active stolen buffs."),
                "0x0017 headhunterqol empty").ConfigureAwait(false);
            return;
        }

        var sb = new StringBuilder();
        sb.Append($"[Headhunter] {snapshot.TotalCount} active: ");
        int shown = Math.Min(snapshot.Buffs.Count, 12);
        for (int i = 0; i < shown; i++)
        {
            if (i > 0) sb.Append(", ");
            var buff = snapshot.Buffs[i];
            sb.Append($"{buff.Name} ({FormatSeconds(buff.RemainingSeconds)})");
        }
        if (snapshot.TotalCount > shown)
            sb.Append($" (+{snapshot.TotalCount - shown} more)");

        await Program.Send(player, InstanceChat.ChatLine(sb.ToString()),
            "0x0017 headhunterqol list").ConfigureAwait(false);
    }

    void ClearPlayer(Player player, bool notifyClient)
    {
        if (!_states.TryGetValue(player, out var state)) return;
        bool wasOpen;
        lock (state.Gate)
        {
            wasOpen = state.TabOpen;
            state.Buffs.Clear();
        }

        if (notifyClient && wasOpen && _bridge.IsPluginReady(player))
            _ = _bridge.SendSnapshotAsync(player, new HeadhunterSnapshotNotification(0, []));
    }

    static void PruneLocked(PlayerState state, double now)
    {
        List<ushort>? expired = null;
        foreach (var (hash, entry) in state.Buffs)
        {
            if (entry.Until <= now)
                (expired ??= []).Add(hash);
        }
        if (expired is null) return;
        foreach (ushort hash in expired)
            state.Buffs.Remove(hash);
    }

    // StolenMods only exposes a count and summed stats, so its private stacks are read here: this keeps the mod
    // working on any released LocalExile without a core change. Takes the class's own lock, read-only.
    const string ShroudWalkerModId = "MonsterModShroudWalker";
    static readonly FieldInfo? StacksField = typeof(StolenMods).GetField("_stacks", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo? LockField = typeof(StolenMods).GetField("_lock", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo? ChangedField = typeof(StolenMods).GetField("_changed", BindingFlags.NonPublic | BindingFlags.Instance);
    static PropertyInfo? _beltEnd, _jewelEnd, _stackStats;
    static ushort _shroudWalkerHash;

    static (int BaseScale, int Scale, int CapScale) SumStolenScaleStats(StolenMods stolen)
    {
        if (StacksField?.GetValue(stolen) is not IDictionary stacks || LockField?.GetValue(stolen) is not Lock gate)
            return default;
        int baseScale = 0, scale = 0, capScale = 0;
        lock (gate)
        {
            foreach (DictionaryEntry e in stacks)
            {
                var val = e.Value!;
                _stackStats ??= val.GetType().GetProperty("Stats");
                if (_stackStats?.GetValue(val) is not IReadOnlyList<(uint Stat, int Value)> list) continue;
                for (int i = 0; i < list.Count; i++)
                {
                    var (stat, v) = list[i];
                    if (stat == Stat.BaseActorScalePlusPct) baseScale += v;
                    else if (stat == Stat.ActorScalePlusPct) scale += v;
                    else if (stat == Stat.CappedActorScalePlusPct) capScale += v;
                }
            }
        }
        return (baseScale, scale, capScale);
    }

    // Reflection hooks into UniqueBeltsFeature (private static Specials / Magic RuleTables) so "Remove Annoying Teleporting"
    // and "Clear All Stolen Buffs" work with zero main LocalExile file changes.
    static bool _beltReflectionResolved;
    static object? _specialsTable, _magicTable;
    static MethodInfo? _specialsTryGet, _magicTryGet, _clearAllTimersMethod;
    static FieldInfo? _shroudWalkerUntilField, _magicModsField;

    static void EnsureBeltReflection()
    {
        if (_beltReflectionResolved) return;
        _beltReflectionResolved = true;
        try
        {
            Type? beltType = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                beltType = asm.GetType("UniqueBeltsFeature") ?? asm.GetTypes().FirstOrDefault(t => t.Name == "UniqueBeltsFeature");
                if (beltType is not null) break;
            }
            if (beltType is null) return;

            var specialsField = beltType.GetField("Specials", BindingFlags.NonPublic | BindingFlags.Static);
            _specialsTable = specialsField?.GetValue(null);
            if (_specialsTable is not null)
            {
                _specialsTryGet = _specialsTable.GetType().GetMethod("TryGetValue", [typeof(Player), _specialsTable.GetType().GetGenericArguments()[1].MakeByRefType()]);
                var stateType = _specialsTable.GetType().GetGenericArguments()[1];
                _shroudWalkerUntilField = stateType.GetField("ShroudWalkerUntil", BindingFlags.Public | BindingFlags.Instance);
                _clearAllTimersMethod = stateType.GetMethod("ClearAllTimers", BindingFlags.Public | BindingFlags.Instance);
            }

            var magicField = beltType.GetField("Magic", BindingFlags.NonPublic | BindingFlags.Static);
            _magicTable = magicField?.GetValue(null);
            if (_magicTable is not null)
            {
                var magicStateType = _magicTable.GetType().GetGenericArguments()[1];
                _magicTryGet = _magicTable.GetType().GetMethod("TryGetValue", [typeof(Player), magicStateType.MakeByRefType()]);
                _magicModsField = magicStateType.GetField("Mods", BindingFlags.Public | BindingFlags.Instance);
            }
        }
        catch (Exception) { }
    }

    static bool RemoveModFromStolen(StolenMods stolen, ushort hash)
    {
        if (StacksField?.GetValue(stolen) is not IDictionary stacks || LockField?.GetValue(stolen) is not Lock gate)
            return false;
        lock (gate)
        {
            if (!stacks.Contains(hash)) return false;
            stacks.Remove(hash);
            ChangedField?.SetValue(stolen, true);
            return true;
        }
    }

    static void ClearStolen(StolenMods stolen)
    {
        if (StacksField?.GetValue(stolen) is not IDictionary stacks || LockField?.GetValue(stolen) is not Lock gate)
            return;
        lock (gate)
        {
            if (stacks.Count == 0) return;
            stacks.Clear();
            ChangedField?.SetValue(stolen, true);
        }
    }

    void StripShroudWalker(Player player)
    {
        ushort hash = _shroudWalkerHash;
        if (hash == 0)
        {
            var catalog = global::Game.ItemsFor(player).Mods;
            if (catalog.ById(ShroudWalkerModId) is { } shroudRow)
                _shroudWalkerHash = hash = shroudRow.Hash;
        }
        if (hash == 0) return;

        bool removed = RemoveModFromStolen(player.StolenMods, hash);
        if (_states.TryGetValue(player, out var state))
        {
            lock (state.Gate) removed |= state.Buffs.Remove(hash);
        }

        EnsureBeltReflection();
        try
        {
            if (_specialsTable is not null && _specialsTryGet is not null && _shroudWalkerUntilField is not null)
            {
                object?[] args = [player, null];
                if (_specialsTryGet.Invoke(_specialsTable, args) is true && args[1] is { } specialState
                    && _shroudWalkerUntilField.GetValue(specialState) is double until && until > 0.0)
                {
                    _shroudWalkerUntilField.SetValue(specialState, 0.0);
                }
            }
            if (removed && _magicTable is not null && _magicTryGet is not null && _magicModsField is not null)
            {
                object?[] args = [player, null];
                if (_magicTryGet.Invoke(_magicTable, args) is true && args[1] is { } magicState
                    && _magicModsField.GetValue(magicState) is StolenMods magicMods)
                {
                    RemoveModFromStolen(magicMods, hash);
                }
            }
        }
        catch (Exception) { }
    }

    void ClearAllStolenBuffs(Player player)
    {
        ClearStolen(player.StolenMods);
        EnsureBeltReflection();
        try
        {
            if (_specialsTable is not null && _specialsTryGet is not null && _clearAllTimersMethod is not null)
            {
                object?[] args = [player, null];
                if (_specialsTryGet.Invoke(_specialsTable, args) is true && args[1] is { } specialState)
                    _clearAllTimersMethod.Invoke(specialState, null);
            }
            if (_magicTable is not null && _magicTryGet is not null && _magicModsField is not null)
            {
                object?[] args = [player, null];
                if (_magicTryGet.Invoke(_magicTable, args) is true && args[1] is { } magicState
                    && _magicModsField.GetValue(magicState) is StolenMods magicMods)
                {
                    ClearStolen(magicMods);
                }
            }
        }
        catch (Exception) { }
    }

    /// <summary>Each live stolen affix: its Mods.dat hash, seconds left on its later timer, and whether the belt's runs.</summary>
    static List<(ushort Hash, double Remaining, bool Belt)> ActiveStolen(StolenMods stolen, double now)
    {
        var result = new List<(ushort, double, bool)>();
        if (StacksField?.GetValue(stolen) is not IDictionary stacks || LockField?.GetValue(stolen) is not Lock gate)
            return result; // the core's layout changed: show Replica steals only rather than fail
        lock (gate)
            foreach (DictionaryEntry e in stacks)
            {
                var type = e.Value!.GetType();
                _beltEnd ??= type.GetProperty("BeltEnd");
                _jewelEnd ??= type.GetProperty("JewelEnd");
                double belt = (double)_beltEnd!.GetValue(e.Value)!, jewel = (double)_jewelEnd!.GetValue(e.Value)!;
                double end = Math.Max(belt, jewel);
                if (end > now) result.Add(((ushort)e.Key, end - now, belt > now));
            }
        return result;
    }

    /// <summary>Everything stolen and active on the player: the core's live list plus Replica steals.</summary>
    static HeadhunterSnapshotNotification BuildSnapshotLocked(Player player, PlayerState state, double now, bool? pausedOverride = null)
    {
        var active = ActiveStolen(player.StolenMods, now);
        var list = new List<HeadhunterBuffEntry>(active.Count + state.Buffs.Count);

        var catalog = global::Game.ItemsFor(player).Mods;
        foreach (var (hash, remaining, belt) in active)
        {
            if (catalog.ByHash(hash) is not { } row) continue;
            list.Add(new HeadhunterBuffEntry(FormatModName(row.Name, row.Id), row.Id, remaining, belt ? "HH" : "IL"));
        }

        foreach (var entry in state.Buffs.Values)
        {
            double rem = Math.Max(0, entry.Until - now);
            if (rem <= 0) continue;
            list.Add(new HeadhunterBuffEntry(entry.Name, entry.ModId, rem, entry.Source));
        }

        list.Sort(static (a, b) =>
        {
            int cmp = b.RemainingSeconds.CompareTo(a.RemainingSeconds);
            return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
        });

        return new HeadhunterSnapshotNotification(list.Count, list, pausedOverride ?? player.Paused);
    }

    /// <summary>Plain-language labels for monster affixes whose Mods.dat name ("of Venom", "Fecund") says nothing
    /// about the effect. Ids not listed here are split from CamelCase ("ExtraFireDamage" → "Extra Fire Damage").</summary>
    static readonly Dictionary<string, string> Labels = new(StringComparer.Ordinal)
    {
        ["MonsterModOverwhelmPDR"] = "Overwhelms Physical Reduction",
        ["MonsterModResistantToFire"] = "Fire Resistant",
        ["MonsterModResistantToCold"] = "Cold Resistant",
        ["MonsterModResistantToLightning"] = "Lightning Resistant",
        ["MonsterModResistantToChaos"] = "Chaos Resistant",
        ["MonsterModIncreasedEvasionRating"] = "Increased Evasion",
        ["MonsterModFasterStartOfEnergyShield"] = "Faster Energy Shield Recharge",
        ["MonsterModIncreasedCriticalStrikeChance"] = "Increased Critical Chance",
        ["MonsterModApplyIgnite"] = "Ignites on Hit",
        ["MonsterModApplyShock"] = "Shocks on Hit",
        ["MonsterModApplyPoison"] = "Poisons on Hit",
        ["MonsterModApplyBleed"] = "Bleeds on Hit",
        ["MonsterModApplyFreeze"] = "Freezes on Hit",
        ["MonsterModApplyStun"] = "Stuns on Hit",
        ["MonsterModApplyBlind"] = "Blinds on Hit",
        ["MonsterModApplyRandomMark"] = "Marks on Hit",
        ["MonsterModAreaOfEffect"] = "Increased Area of Effect",
        ["MonsterModAttackCastMovementSpeed"] = "Increased Speed",
        ["MonsterModSkillRepeat"] = "Repeating Skills",
        ["MonsterModDamageLeechedAsLife"] = "Life Leech",
        ["MonsterModCannotLeech"] = "Cannot Be Leeched From",
        ["MonsterModEnduranceChargeGain"] = "Gains Endurance Charges",
        ["MonsterModFrenzyChargeGain"] = "Gains Frenzy Charges",
        ["MonsterModPowerChargeGain"] = "Gains Power Charges",
        ["MonsterModFrenzied"] = "Enrages",
        ["MonsterModAlwaysCrit"] = "Always Critically Strikes",
        ["MonsterModNoExtraDamageFromCrits"] = "Immune to Extra Crit Damage",
        ["MonsterModDamagePerMissingLife"] = "Damage per Missing Life",
        ["MonsterModRemoveChargesOnHit"] = "Removes Charges on Hit",
        ["MonsterModReflectNonDamagingAilments"] = "Reflects Ailments",
        ["MonsterModReflectHexes"] = "Reflects Curses",
        ["MonsterModSpeedAura"] = "Haste Aura",
        ["MonsterModEnergyShieldAura"] = "Energy Shield Aura",
        ["MonsterModAccuracyAndCritAura"] = "Precision Aura",
        ["MonsterModFlameBeacon"] = "Fire Beacon on Death",
        ["MonsterModFrostBeacon"] = "Cold Beacon on Death",
        ["MonsterModLightningBeacon"] = "Lightning Beacon on Death",
        ["MonsterModRevivesMinions"] = "Revives Minions",
        ["MonsterModSkeletonZombieSummons"] = "Summons Undead",
        ["MonsterModPreventRecoveryAura"] = "Prevents Recovery Aura",
        ["MonsterModManaSiphonAura"] = "Mana Siphon Aura",
        ["MonsterModRemoveFlaskChargeAura"] = "Drains Flask Charges",
        ["MonsterModEnergyShieldStunNova"] = "Energy Shield Nova",
        ["MonsterModInfernoBolt"] = "Fire Retaliation",
        ["MonsterModSnowBolt"] = "Ice Retaliation",
        ["MonsterModLightningMirage"] = "Lightning Retaliation",
        ["MonsterModMirrorImage"] = "Mirror Images",
        ["MonsterModFireMortar"] = "Fire Mortars",
        ["MonsterModFinalGasp"] = "Final Gasp",
        ["MonsterModSummonEffigy"] = "Summons Effigies",
        ["MonsterModFleeing"] = "Flees",
        ["MonsterModUberMapShaperTouched"] = "Valdo-touched",
        ["MonsterModUnionOfSouls"] = "Union of Souls",
        ["MonsterModShockedGroundOnDeath"] = "Shocked Ground on Death",
        ["MonsterModBurningGroundOnDeath"] = "Burning Ground on Death",
        ["MonsterModBurningGroundOnDeathSanctum"] = "Burning Ground on Death",
        ["MonsterModChilledGroundOnDeath"] = "Chilled Ground on Death",
        ["MonsterModGainCharges"] = "Gains Charges",
        ["MonsterModSpiritWalkers"] = "Spirit Walkers",
    };

    // Affix-style names ("of the Void", "Remora's", "Fecund") that don't describe the effect.
    static bool IsAffixStyleName(string name) =>
        name.StartsWith("of ", StringComparison.Ordinal) || name.EndsWith("'s", StringComparison.Ordinal)
        || (!name.Contains(' ') && !name.Contains('-'));

    static string FormatModName(string rowName, string rowId)
    {
        if (Labels.TryGetValue(rowId, out string? label))
            return label;

        // Old-style monster prefixes/suffixes: the Id says what it does; the Name is just an affix name.
        // Descriptive names (Soul Eater, Consecrated Ground, Lunaris-touched) are kept.
        bool monsterAffix = rowId.StartsWith("MonsterMod", StringComparison.Ordinal);
        if (!string.IsNullOrWhiteSpace(rowName) && !(monsterAffix && IsAffixStyleName(rowName.Trim())))
            return rowName.Trim();

        string id = rowId;
        if (id.StartsWith("MonsterMod", StringComparison.Ordinal))
            id = id["MonsterMod".Length..];
        else if (id.StartsWith("Monster", StringComparison.Ordinal))
            id = id["Monster".Length..];

        if (id.Length == 0) return rowId;

        var sb = new StringBuilder(id.Length + 8);
        for (int i = 0; i < id.Length; i++)
        {
            char c = id[i];
            if (c == '_')
            {
                if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
                continue;
            }
            if (i > 0 && char.IsUpper(c) && (char.IsLower(id[i - 1]) || (i + 1 < id.Length && char.IsLower(id[i + 1]))))
                sb.Append(' ');
            sb.Append(c);
        }
        return sb.ToString().Trim();
    }

    static string FormatSeconds(double seconds)
    {
        int total = Math.Max(0, (int)Math.Ceiling(seconds));
        return total >= 60
            ? string.Create(CultureInfo.InvariantCulture, $"{total / 60}:{total % 60:D2}")
            : string.Create(CultureInfo.InvariantCulture, $"{total}s");
    }
}
