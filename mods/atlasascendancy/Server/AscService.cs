using System.Numerics;
using GameServer.Modding;
using GameServer.Modules.Atlas;

namespace LocalExile.Mods.AtlasAscendancy;

/// <summary>The result of a request, for the chat (or later the client): the code and what changed.</summary>
public sealed record AscOutcome(string Code, AscDecision? Decision, AscState State, AscView View);

/// <summary>What a player's status shows, read in one transaction. <see cref="World"/> (the wallet and the tree) is null
/// when it could not be read.</summary>
public sealed record AscView(AscReadStatus ReadStatus, int MapsDone, int MapsTotal, int Voidstones, int Earned,
    int ActivePreset, bool PresetUnlocked, AscRules.Allocation? Allocation, AscState State, AscWorld? World = null);

/// <summary>
/// Game side of the rules: reads what they need in a save transaction, decides (<see cref="AscRules"/>), pays and
/// writes the state in that same transaction, then tells the client. Nothing awaits inside a transaction.
/// </summary>
internal sealed class AscService(IModContext mod, AscDefinitions defs, AscSettings settings)
{
    public static readonly uint OrbOfUnmaking = ItemCatalog.ComputeHash32(CurrencyEffects.OrbOfUnmaking);
    static readonly string EmptyJson = AscStore.Write(AscState.Empty);
    int _warnedNoMaps;

    public AscDefinitions Definitions => defs;
    public AscSettings Settings => settings;

    internal static string Who(Player player) => global::Program.CharacterName(player);

    public static bool HasAtlas(Player player) => global::Program.ModulesFor(player).Contains("Atlas");

    public static bool CanSend(Player player) => !player.Closed && !player.LeavingArea && player.Connection.PlayerSent;

    static ISavedData DataOf(Player player) => global::Program.WorldOf(player).AccountData;

    /// <summary>Regular Atlas maps (no unique, Nightmare or item-only nodes): how many there are and how many have their
    /// bonus objective done.</summary>
    static (int Done, int Total) MapProgress(ISavedData data)
    {
        var bonus = AtlasProgress.BonusCompleted(data);
        int total = 0, done = 0;
        foreach (var node in AtlasProgress.Maps)
        {
            if (!node.IsNormalMap || node.RequiresSpecificItem || node.IsNightmareMap || node.IsUniqueMap) continue;
            total++;
            if (bonus.Contains(node.Id)) done++;
        }
        return (done, total);
    }

    static int Voidstones(Player player) => BitOperations.PopCount((uint)global::Game.SocketedVoidstoneMask(player));

    AscWorld WorldOf(Player player, int preset)
    {
        var stash = global::Game.PersonalStashOf(player);
        int orbs = global::Game.ItemsOf(player).Count(PlayerInventories.MainInventory, OrbOfUnmaking) + stash.CountOf(OrbOfUnmaking);
        return new AscWorld(
            HardcoreBlocked: global::Game.HardcoreProgressBlocked(player),
            ActivePreset: global::Game.AtlasActivePreset(player),
            PresetUnlocked: preset >= 0 && preset < AscState.Presets && AtlasFeature.TreeUnlocked(player, preset),
            FreeRespec: settings.FreeRespec,
            RespecPoints: global::Game.AtlasRespecPoints(player),
            Gold: stash.Gold,
            Orbs: orbs);
    }

    /// <summary>Reads the state and latches the progress seen now (inside a transaction). Returns what was read, the
    /// recomputed state and which messages to send.</summary>
    (AscRead Read, string? Json, AscState State, int Announce, int Done, int Total, int Voidstones) Snapshot(Player player)
    {
        var data = DataOf(player);
        string? json = data.Get(AscStore.Key);
        var read = AscStore.Read(json);
        var (done, total) = MapProgress(data);
        int voidstones = Voidstones(player);
        if (!read.Writable || global::Game.HardcoreProgressBlocked(player)) return (read, json, read.State, 0, done, total, voidstones);

        if (total == 0 && Interlocked.Exchange(ref _warnedNoMaps, 1) == 0)
            mod.Log("no regular Atlas maps in the data: the Atlas can never be complete");
        var progress = new AscProgress(AtlasComplete: total > 0 && done >= total, Voidstones4: voidstones >= 4);
        var (state, announce) = AscRules.Recompute(defs, read.State, progress, DateTimeOffset.UtcNow);
        return (read, json, state, announce, done, total, voidstones);
    }

    /// <summary>Writes the state when it changed; throws (rolling the transaction back) when someone wrote in between.</summary>
    static void Write(Player player, string? old, AscState state)
    {
        string json = AscStore.Write(state);
        // Unchanged, or still empty: no write (players without progress get no key).
        if (json == (old ?? EmptyJson)) return;
        if (!DataOf(player).Change(AscStore.Key, current => current == old ? json : null))
            throw new InvalidOperationException("Atlas Ascendancy state changed during the request");
    }

    /// <summary>Recomputes the points (area entry, map completed, mod load, before a chat command) and announces new ones.
    /// A message is marked sent only here, and only while it can be sent; otherwise it stays due for the next refresh.</summary>
    public async Task RefreshAsync(Player player, string reason, bool statusFollows = false)
    {
        if (!mod.Lifetime.IsActive || !HasAtlas(player)) return;
        int announce;
        AscState state;
        try
        {
            (announce, state) = Saves.Atomically(() =>
            {
                var snap = Snapshot(player);
                if (!snap.Read.Writable) return (0, snap.State);
                int send = mod.Lifetime.IsActive && CanSend(player) ? snap.Announce : 0;
                var next = AscRules.MarkAnnounced(snap.State, send);
                Write(player, snap.Json, next);
                return (send, next);
            });
        }
        catch (InvalidOperationException ex)
        {
            mod.Log($"{Who(player)}: refresh ({reason}) skipped: {ex.Message}");
            return;
        }
        if (announce == 0) return;
        mod.Log($"{Who(player)}: earned {AscRules.Earned(defs, state)} point(s) ({reason}), announced {announce}");
        foreach (var line in AscText.Announcements(defs, state, announce, statusFollows))
            await AscText.Tell(player, line);
    }

    /// <summary>The status after a request, or a bare one from <paramref name="state"/> when reading it fails (the request
    /// itself is done: its reply must still come).</summary>
    AscView ViewAfter(Player player, AscState state)
    {
        try
        {
            return View(player);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            mod.Log($"{Who(player)}: status after the request failed: {ex.Message}");
            return new AscView(AscReadStatus.Ok, 0, 0, 0, AscRules.Earned(defs, state), -1, false, null, state);
        }
    }

    /// <summary>The player's status, recomputing (and saving) the points first.</summary>
    public AscView View(Player player)
    {
        return Saves.Atomically(() =>
        {
            var snap = Snapshot(player);
            if (snap.Read.Writable) Write(player, snap.Json, snap.State);
            int active = global::Game.AtlasActivePreset(player);
            var world = WorldOf(player, active);
            return new AscView(snap.Read.Status, snap.Done, snap.Total, snap.Voidstones, AscRules.Earned(defs, snap.State),
                active, world.PresetUnlocked, AscRules.Chosen(defs, snap.State) is null ? null : AscRules.AllocationOf(defs, snap.State, active),
                snap.State, world);
        });
    }

    /// <summary>Runs a request: checks, pays and saves together, or changes nothing. A request's preset below zero means
    /// the active Atlas tree.</summary>
    public async Task<AscOutcome> HandleAsync(Player player, AscRequest request)
    {
        AscDecision decision;
        AscState before;
        try
        {
            (decision, before) = Saves.Atomically(() => DecideAndCommit(player, request, payOrbs: false));
        }
        catch (InvalidOperationException ex)
        {
            mod.Log($"{Who(player)}: {request.Kind} '{request.Target}' failed: {ex.Message}");
            return new AscOutcome(AscCode.Internal, null, AscState.Empty, ViewAfter(player, AscState.Empty));
        }

        // Orbs are paid through the game's payment (inventory, then stash), which runs our check and write as its commit.
        if (decision is { Code: AscCode.Ok, Pay: AscPay.Orbs })
        {
            string? refusal = null;
            AscDecision? paid = null;
            bool ok;
            try
            {
                ok = await global::Program.WorldOf(player).PayCurrency(OrbOfUnmaking, decision.Price, 0, () =>
                {
                    var (again, _) = DecideAndCommit(player, request, payOrbs: true);
                    if (again is { Code: AscCode.Ok, Pay: AscPay.Orbs } && again.Price == decision.Price) { paid = again; return true; }
                    refusal = again.Code == AscCode.Ok ? AscCode.Internal : again.Code;
                    paid = null;
                    return false;
                }, $"atlasasc {request.Kind} {decision.Ascendancy?.Key}");
            }
            catch (InvalidOperationException ex)
            {
                // The commit refused (its code is kept) or failed to write; or the payment was saved and only telling the
                // client failed afterwards (ObjectDisposedException is one): then the new state is what is saved.
                ok = paid is not null && SavedIs(player, paid.State!);
                if (!ok)
                {
                    if (refusal is null) mod.Log($"{Who(player)}: orb payment failed: {ex.Message}");
                    refusal ??= AscCode.Internal;
                }
                else mod.Log($"{Who(player)}: orb payment saved, then: {ex.Message}");
            }
            if (!ok || paid is null)
                return new AscOutcome(refusal ?? AscCode.NotEnoughCurrency, decision, before, ViewAfter(player, before));
            decision = paid;
        }

        if (decision.Changes)
        {
            mod.Log($"{Who(player)}: {request.Kind} {decision.Ascendancy?.Id ?? decision.Node?.Id ?? request.Target}" +
                $"{(decision.Pay == AscPay.None ? "" : $" paid {decision.Price} {decision.Pay}")} rev {decision.State!.Rev}");
            if (CanSend(player))
            {
                try
                {
                    if (decision.Pay == AscPay.RespecPoints) await global::Game.SendAtlasSlots(player, "atlasasc refund");
                    else if (decision.Pay == AscPay.Gold) await global::Program.WorldOf(player).AddGoldAsync(0, "atlasasc");
                }
                catch (Exception ex)
                {
                    mod.Log($"{Who(player)}: sync after payment failed: {ex.Message}");
                }
            }
        }
        return new AscOutcome(decision.Code, decision, before, ViewAfter(player, decision.State ?? before));
    }

    /// <summary>Whether the saved state is <paramref name="state"/> (a request's result really was saved).</summary>
    static bool SavedIs(Player player, AscState state)
    {
        try
        {
            return DataOf(player).Get(AscStore.Key) == AscStore.Write(state);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return false;
        }
    }

    /// <summary>Inside a transaction: recompute, decide, pay respec points or gold, write. With <paramref name="payOrbs"/>
    /// the orbs are being paid by the caller; without it an orb decision only checks and writes nothing.</summary>
    (AscDecision Decision, AscState Before) DecideAndCommit(Player player, AscRequest request, bool payOrbs)
    {
        var snap = Snapshot(player);
        if (snap.Read.Status == AscReadStatus.NewerVersion) return (new AscDecision(AscCode.BadVersion), snap.State);
        if (snap.Read.Status == AscReadStatus.Corrupt)
        {
            mod.Log($"{Who(player)}: saved state unreadable ({snap.Read.Error}); not changed");
            return (new AscDecision(AscCode.Internal), snap.State);
        }

        int active = global::Game.AtlasActivePreset(player);
        var resolved = request.Preset < 0 ? request with { Preset = active } : request;
        var world = WorldOf(player, resolved.Preset);
        // Paying orbs: the game's payment checked and already took them before this commit runs, so count them as held.
        if (payOrbs) world = world with { Orbs = world.Orbs + defs.Costs.SwitchOrbs };
        var decision = AscRules.Decide(defs, snap.State, resolved, world);

        if (!decision.Changes)
        {
            Write(player, snap.Json, snap.State); // the points may still have changed
            return (decision, snap.State);
        }
        if (decision.Pay == AscPay.Orbs && !payOrbs)
            return (decision, snap.State); // checked only: the payment runs the commit

        switch (decision.Pay)
        {
            case AscPay.RespecPoints:
                int left = global::Game.AtlasRespecPoints(player) - decision.Price;
                if (left < 0) throw new InvalidOperationException("Atlas Refund Points changed during the request");
                global::Game.SetAtlasRespecPoints(player, (ushort)left);
                break;
            case AscPay.Gold:
                if (global::Game.PersonalStashOf(player).TrySpendGold(decision.Price) is null)
                    throw new InvalidOperationException("Gold changed during the request");
                break;
        }
        Write(player, snap.Json, decision.State!);
        return (decision, snap.State);
    }
}
