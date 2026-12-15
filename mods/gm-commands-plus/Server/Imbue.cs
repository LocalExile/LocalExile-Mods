using GameServer.Core;
using GameServer.Core.Protocol.Instance;

/// <summary>
/// /imbue: imbues a support into the skill gem on the cursor, as Mirage did (the gem's SupportGemIndex, an
/// IndexableSupportGems index), or takes it out. The server saves it with the gem and the skill is supported by it as if
/// linked, at level 1. Only the supports the client lists in IndexableSupportGems can be imbued.
/// </summary>
static class Imbue
{
    internal const string Usage = "/imbue <support | none | list [text]> (dev: imbue a support into the skill gem on the cursor, " +
        "e.g. /imbue Lifetap, /imbue none, /imbue list charge)";

    // The supports the client can imbue: IndexableSupportGems Index (1-based) and name.
    static IReadOnlyList<(ushort Index, string Name)> Supports() =>
        [.. ClientTables.TableOrEmpty("IndexableSupportGems")
            .Where(r => r.IntOrNull("Index") is > 0 and <= ushort.MaxValue && r.TextOrNull("Name") is { Length: > 0 })
            .Select(r => ((ushort)r.Int("Index"), r.TextOrNull("Name")!))];

    static string Plain(string name) =>
        name.EndsWith(" Support", StringComparison.OrdinalIgnoreCase) ? name[..^" Support".Length] : name;

    internal static async Task Run(Player player, string[] args)
    {
        if (args.Length == 0) throw new ArgumentException(Usage);
        var supports = Supports();
        if (supports.Count == 0) { await player.Commands!.Reply("This client has no IndexableSupportGems table: nothing can be imbued."); return; }

        if (args[0].Equals("list", StringComparison.OrdinalIgnoreCase))
        {
            string filter = string.Join(' ', args.Skip(1));
            var names = supports.Select(s => s.Name).Where(n => n.Contains(filter, StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.OrdinalIgnoreCase).ToList();
            await player.Commands!.Reply(names.Count == 0 ? $"No imbuable support matches \"{filter}\"."
                : $"{names.Count} imbuable support(s): {string.Join(", ", names.Take(40))}" + (names.Count > 40 ? ", ..." : ""));
            return;
        }

        var items = ItemsOf(player);
        if (items.Items(PlayerInventories.Cursor) is not [var held, ..]) { await player.Commands!.Reply("Hold a skill gem first."); return; }
        var catalog = ItemsFor(player);
        if (catalog.ByHash(held.Item.TypeHash) is not { } type || catalog.Gem(type) is not { } gem)
        { await player.Commands!.Reply("Hold a skill gem first."); return; }
        if (gem.IsSupport) { await player.Commands!.Reply($"{type.Name} is a support gem: imbue into a skill gem."); return; }

        ushort index;
        string what;
        string wanted = string.Join(' ', args);
        if (wanted.Equals("none", StringComparison.OrdinalIgnoreCase) || wanted.Equals("clear", StringComparison.OrdinalIgnoreCase))
        {
            if (held.Item.SupportGemIndex == 0) { await player.Commands!.Reply($"{type.Name} has no imbued support."); return; }
            index = 0;
            what = $"{type.Name}: imbued support taken out.";
        }
        else
        {
            // The exact name (with or without " Support") first, then the one name that contains the text.
            var match = supports.Where(s => Plain(s.Name).Equals(Plain(wanted), StringComparison.OrdinalIgnoreCase)).ToList();
            if (match.Count == 0) match = [.. supports.Where(s => s.Name.Contains(wanted, StringComparison.OrdinalIgnoreCase))];
            if (match.Count == 0) { await player.Commands!.Reply($"No imbuable support matches \"{wanted}\" (see /imbue list)."); return; }
            if (match.Count > 1)
            {
                await player.Commands!.Reply($"\"{wanted}\" matches {match.Count} supports: {string.Join(", ", match.Take(10).Select(m => m.Name))}" +
                    (match.Count > 10 ? ", ..." : "") + ".");
                return;
            }
            index = match[0].Index;
            what = $"{type.Name}: imbued with {match[0].Name}.";
        }

        if (items.Change(PlayerInventories.Cursor, held.Id, it => it with { SupportGemIndex = index }) is not { } changed) return;
        await Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.Cursor),
            items.NextRevision(PlayerInventories.Cursor), [held.Id], [changed]), $"0x00bf cursor: item {held.Id} imbued {index}");
        await player.Commands!.Reply(what);
    }
}
