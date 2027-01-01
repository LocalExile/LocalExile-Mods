using System.Net.Sockets;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.Protocol.Login;
using DamageModel = GameServer.Core.World.DamageModel;
using DamagePacket = GameServer.Core.World.DamagePacket;
using DamageOverTime = GameServer.Core.World.DamageOverTime;
using DamageType = GameServer.Core.World.DamageType;

static partial class GmCommandsRules
{
    // The /mob_mods command: a monster's mods, or the monster created again with the given affixes.
    internal static async Task MonsterModsCommand(Player player, string[] args)
    {
        var rolls = MonsterModRolls;
        uint? target = MonsterArg(player, args, 0);
        string[] wanted = [.. args.Where(a => !a.StartsWith("0x", StringComparison.OrdinalIgnoreCase))];
        if (wanted is ["pool", ..])
        {
            // The pool a level-N rare monster of the last spawned variety rolls from.
            SpawnedMonster? last = target is { } t ? player.Area.Monsters[t] : null;
            if (last?.Variety is not { } v) { await player.Commands!.Reply(GmLang.T(() => "No monster.", () => "没有这只怪物。")); return; }
            var pool = rolls.Pool(rolls.TagsOf(v, last.Rarity, alone: true), last.Level, rolls.RollUnsupported);
            await player.Commands!.Reply(GmLang.T(() => $"{pool.Count} mods for {ItemNamesZh.Name(v.Name)}@{last.Level}: ", () => $"{ItemNamesZh.Name(v.Name)}@{last.Level} 的词缀池共 {pool.Count} 条：") +
                string.Join(GmLang.Zh ? "、" : ", ", pool.Select(p => $"{p.Mod.Name.Trim()} {p.Weight}")));
            return;
        }
        if (target is not { } id) { await player.Commands!.Reply(GmLang.T(() => "No such monster.", () => "没有这只怪物。")); return; }
        SpawnedMonster m = player.Area.Monsters[id];
        if (wanted.Length == 0)
        {
            string rarity = GmLang.Zh ? m.Rarity switch
            {
                MonsterRarity.Normal => "普通",
                MonsterRarity.Magic => "魔法",
                MonsterRarity.Rare => "稀有",
                MonsterRarity.Unique => "传奇",
                _ => m.Rarity.ToString(),
            } : m.Rarity.ToString();
            await player.Commands!.Reply($"0x{id:x} {m.Label} {rarity}" +
                (m.Mods.NameWords.Count > 0 ? $" \"{rolls.NameOf(m.Mods.NameWords)}\"" : "") +
                GmLang.T(() => $": {(m.Mods.Affixes.Any() ? rolls.Describe(m.Mods) : "no affixes")}; life {m.Life}/{m.MaxLife}", () => $"：{(m.Mods.Affixes.Any() ? rolls.Describe(m.Mods) : "没有词缀")}；生命 {m.Life}/{m.MaxLife}"));
            return;
        }
        if (m.Variety is not { } variety || m.Rarity is not (MonsterRarity.Magic or MonsterRarity.Rare))
        {
            await player.Commands!.Reply(GmLang.T(() => "Only a magic or rare monster takes affixes.", () => "只有魔法或稀有怪物才能附加词缀。"));
            return;
        }
        var forced = new List<ModCatalog.Mod>();
        foreach (string w in wanted)
        {
            var mod = rolls.Mods.All.FirstOrDefault(x => x.Domain == MonsterModCatalog.Domain && x.GenerationType is 1 or 2
                && (x.Id.Equals(w, StringComparison.OrdinalIgnoreCase) || x.Id.Equals("MonsterMod" + w, StringComparison.OrdinalIgnoreCase)
                    || x.Name.Trim().Equals(w.Replace('_', ' '), StringComparison.OrdinalIgnoreCase)));
            if (mod is null) { await player.Commands!.Reply(GmLang.T(() => $"No monster mod {w}.", () => $"没有怪物词缀 {w}。")); return; }
            forced.Add(mod);
        }
        var set = rolls.Roll(variety, m.Level, m.Rarity, Random.Shared, alone: true, count: forced.Count, forced: forced);
        var (x, y) = m.Walk.Position(player.Clock.Elapsed.TotalSeconds);
        player.Area.Monsters.Remove(id);
        await SendWorldRemoval(player, id, $"0x02bd remove monster 0x{id:x} (/mob_mods)");
        await SpawnMonster(player, variety, m.Level, m.Rarity, x, y, friendly: !m.Hostile, mods: set);
    }
}
