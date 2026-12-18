using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.Necropolis;

public sealed partial class NecropolisMod
{
    void HookCommands(string id)
    {
        GameEvents.Command(id, "necropolis", "/necropolis — travel to The Necropolis graveyard hub",
            (player, _) => WarpToNecropolisAsync(player, "/necropolis"));

        GameEvents.Command(id, "morgue", "/morgue — list corpses in your Morgue", async (player, _) =>
        {
            var st = StateOf(player);
            List<CorpseEntry> list;
            lock (st) list = [.. st.Morgue];
            if (list.Count == 0) { await Tell(player, "Your Morgue is empty. Slay haunted monsters or use /necro_give."); return; }
            await Tell(player, $"Morgue ({list.Count}/{_settings.MaxMorgueCorpses}):");
            foreach (var c in list.Take(12))
                await Tell(player, $"  #{c.Id} [{c.Family} Lv{c.Level}] {c.ModDisplay}");
            if (list.Count > 12) await Tell(player, $"  ... and {list.Count - 12} more.");
        });

        GameEvents.Command(id, "graveyard", "/graveyard — show buried corpses and crafting summary", async (player, _) =>
        {
            var st = StateOf(player);
            GraveyardSummary s;
            string itemType;
            lock (st) { s = SummarizeGraves(st.Graves); itemType = st.SelectedItemType; }
            await Tell(player, $"Graveyard ({s.BuriedCount}/88 buried) | Target: {itemType} | iLvl {s.FinalItemLevel} | {s.ExplicitCount} mods | Tier+{s.TierRatingAll} | Frac {s.FractureChance}% | Split {s.SplitChance}% | Mirror {s.MirrorChance}%");
        });

        GameEvents.Command(id, "bury", "/bury <corpseId> [slot 1-88] — bury a corpse from your Morgue", async (player, args) =>
        {
            if (args.Length == 0 || !int.TryParse(args[0], out int cid))
            {
                await Tell(player, "Usage: /bury <corpseId> [slot 1-88]");
                return;
            }
            int slot = -1;
            if (args.Length >= 2 && int.TryParse(args[1], out int s)) slot = s - 1;
            else
            {
                var st = StateOf(player);
                lock (st)
                {
                    for (int i = 0; i < GraveCount; i++)
                        if (!st.Graves.ContainsKey(i)) { slot = i; break; }
                }
            }
            if (slot < 0 || !await BuryCorpseAsync(player, cid, slot))
                await Tell(player, "Could not bury that corpse (invalid id or slot occupied).");
        });

        GameEvents.Command(id, "exorcise", "/exorcise [ItemType] — perform Graveyard Exorcism craft (e.g. BodyArmour, Ring, Helmet, Bow)",
            (player, args) => ExorciseCraftAsync(player, args.Length > 0 ? args[0].Trim() : null));

        GameEvents.Command(id, "lantern", "/lantern — open the Lantern of Arimor", async (player, _args) =>
        {
            if (ActiveLantern(player, out _) is null) { await Tell(player, "Enter a combat area or map to use the Lantern of Arimor."); return; }
            if (!KnownLece(player)) { await Tell(player, "The Lantern of Arimor needs the Necropolis client mod."); return; }
            await PushState(player);
            await Lece(player, "OpenLantern", "{\"preEntry\":false}");
        });

        GameEvents.Command(id, "necro_give", "/necro_give [count] — grant sample Necropolis corpses and an Allflame Ember for testing", async (player, args) =>
        {
            if (!_settings.DevCommands) { await Tell(player, "/necro_give is a developer command: turn on the mod's devCommands setting."); return; }
            int count = args.Length > 0 && int.TryParse(args[0], out int n) ? Math.Clamp(n, 1, 20) : 6;
            var st = StateOf(player);
            var rng = Random.Shared;
            int areaLvl = Math.Max(68, player.Pools.Level);
            lock (st)
            {
                for (int i = 0; i < count && st.Morgue.Count < _settings.MaxMorgueCorpses; i++)
                {
                    var corpse = RollCorpse(null, areaLvl, null, rng);
                    corpse.Id = st.NextCorpseId++;
                    st.Morgue.Add(corpse);
                    st.TotalCorpsesCollected++;
                }
            }
            SaveState(player);

            // Also drop an Allflame Ember into inventory if space allows
            if (NecropolisData.Allflames.Count > 0 && Game.ItemsFor(player) is ItemCatalog catalog)
            {
                var ember = NecropolisData.Allflames[rng.Next(NecropolisData.Allflames.Count)];
                if (catalog.Find(ember.ItemId) is { Supported: true } bt)
                {
                    var item = ItemCatalog.Create(bt) with { ItemLevel = (byte)Math.Clamp(Math.Max(areaLvl, bt.DropLevel), 1, 100) };
                    var inv = Game.ItemsOf(player);
                    const byte row = PlayerInventories.MainInventory;
                    if (inv.Fits(row, item, Game.ShapeOf))
                    {
                        var added = Saves.Atomically(() => inv.AddStacked(row, item, Game.ShapeOf));
                        await Program.PlayerOf(player).Send(
                            InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), added.RemovedIds, added.AddedItems),
                            $"0x00bf necro_give {ember.ItemName}");
                    }
                }
            }
            await Tell(player, $"Added {count} corpse(s) to your Morgue and an Allflame Ember to your inventory.");
            await PushState(player);
        });
    }
}
