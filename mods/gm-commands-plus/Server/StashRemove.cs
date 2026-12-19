using GameServer.Core.Protocol.Instance;

/// <summary>
/// /stash_remove: removes a personal stash tab and everything in it (a Map or Unique tab's pages too; a folder's tabs move
/// out of it). The tab is named by its name or by its #number from /stash_remove list. Two tabs that match are never
/// guessed between: the command lists them with their numbers instead. Without confirm it only says what would go.
/// </summary>
static class StashRemove
{
    internal const string Usage = "/stash_remove <tab name | #number | list> [confirm] (dev: remove a personal stash tab with " +
        "everything in it; list shows each tab's #number; without confirm it only says what would go; two tabs of the same " +
        "name are not guessed between, use the #number)";

    internal static async Task Run(Player player, string[] args)
    {
        var words = args.ToList();
        bool confirm = words.Count > 0 && words[^1].Equals("confirm", StringComparison.OrdinalIgnoreCase);
        if (confirm) words.RemoveAt(words.Count - 1);
        if (words.Count == 0) throw new ArgumentException(Usage);
        if (player.Closed || player.LeavingArea) return;
        var stash = PersonalStashOf(player);
        var records = stash.Records(null);
        var shown = records.Where(r => stash.IsShownTab(r.Index)).ToList();

        if (words.Count == 1 && words[0].Equals("list", StringComparison.OrdinalIgnoreCase))
        {
            await player.Commands!.Reply($"/stash_remove: {shown.Count} tab(s): "
                + string.Join(", ", shown.Select(r => Describe(stash, records, r.Index))) + ".");
            return;
        }

        string query = string.Join(' ', words);
        List<int> matches;
        if (query.StartsWith('#'))
        {
            if (!int.TryParse(query[1..], out int number) || number < 1 || !stash.IsShownTab(number - 1))
            {
                await player.Commands!.Reply($"/stash_remove: no tab {query} (/stash_remove list shows the numbers).");
                return;
            }
            matches = [number - 1];
        }
        else
        {
            matches = [.. shown.Where(r => r.Name.Equals(query, StringComparison.OrdinalIgnoreCase)).Select(r => (int)r.Index)];
            if (matches.Count == 0)
                matches = [.. shown.Where(r => r.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).Select(r => (int)r.Index)];
        }
        if (matches.Count == 0)
        {
            await player.Commands!.Reply($"/stash_remove: no tab called \"{query}\" (/stash_remove list shows them all).");
            return;
        }
        if (matches.Count > 1)
        {
            await player.Commands!.Reply($"/stash_remove: {matches.Count} tabs match \"{query}\": "
                + string.Join(", ", matches.Select(t => Describe(stash, records, t)))
                + ". Name the one to remove by its number, e.g. /stash_remove #" + (matches[0] + 1) + ".");
            return;
        }

        int tab = matches[0];
        string what = Describe(stash, records, tab);
        bool isFolder = IsFolder(stash, tab);
        if (!isFolder && shown.Count(r => !IsFolder(stash, r.Index)) <= 1)
        {
            await player.Commands!.Reply($"/stash_remove: {what} is your only tab; it stays.");
            return;
        }
        if (!confirm)
        {
            int items = ItemsIn(stash, records, tab);
            await player.Commands!.Reply($"/stash_remove: {what} would be removed"
                + (isFolder ? " (its tabs move out of it, nothing is deleted)" : items > 0 ? $" with its {items} item(s), which are deleted" : "")
                + $". Type /stash_remove #{tab + 1} confirm to remove it.");
            return;
        }
        if (stash.RemoveTab(tab) is not int removed)
        {
            await player.Commands!.Reply($"/stash_remove: {what} could not be removed.");
            return;
        }
        Console.WriteLine($"[gm-commands-plus] /stash_remove: {CharacterName(player)} removed tab {tab} \"{stash.NameOf(tab)}\" ({removed} item(s))");
        await SendTabListAgain(player, InstanceStash.Personal);
        await player.Commands!.Reply($"/stash_remove: {what} removed"
            + (removed > 0 ? $", {removed} item(s) deleted" : "") + ". Re-enter the area or relog if the tab list has not changed.");
    }

    // "#12 Nightmare Map (Quad, 576 items)".
    static string Describe(AccountStash stash, List<InstanceStash.Tab> records, int tab) =>
        $"#{tab + 1} {stash.NameOf(tab)} ({Kind(stash, tab)}, {ItemsIn(stash, records, tab)} item(s))";

    static bool IsFolder(AccountStash stash, int tab) => stash.TabType(tab) == StashRules.Folder;

    // "Quad" for QuadStash, "Folder" for a folder (not in AccountStash.Types).
    static string Kind(AccountStash stash, int tab) =>
        IsFolder(stash, tab) ? "Folder" : stash.TypeOf(tab) is var t && t.EndsWith("Stash") ? t[..^5] : stash.TypeOf(tab);

    // The tab's items with its pages' (a Map or Unique tab keeps its items in hidden child pages).
    static int ItemsIn(AccountStash stash, List<InstanceStash.Tab> records, int tab) =>
        stash.Inventory(tab).Items.Count
        + records.Where(r => r.HiddenKey != 0 && r.Parent == tab).Sum(r => stash.Inventory(r.Index).Items.Count);
}
