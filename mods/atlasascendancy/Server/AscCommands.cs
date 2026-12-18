namespace LocalExile.Mods.AtlasAscendancy;

/// <summary><c>/atlasasc</c>: the chat way to use the Atlas ascendancy until the client shows it. Every change acts on the
/// active Atlas tree.</summary>
internal static class AscCommands
{
    public const string Name = "atlasasc";
    public const string Usage = "/atlasasc [status|info [name]|choose <name>|alloc <passive>|refund <passive> [respec|gold]|switch <name> [confirm] [orbs|gold]]";

    public static async Task RunAsync(AscService service, Player player, string[] args)
    {
        var defs = service.Definitions;
        if (!AscService.HasAtlas(player))
        {
            await AscText.Tell(player, "This league has no Atlas.");
            return;
        }

        string verb = args.Length == 0 ? "status" : args[0].Trim().ToLowerInvariant();
        // Points first, so a newly earned unlock is announced before the reply.
        await service.RefreshAsync(player, "chat command", statusFollows: verb is "status" or "s");

        var rest = args.Skip(1).Select(a => a.Trim()).Where(a => a.Length > 0).ToList();
        switch (verb)
        {
            case "status" or "s":
                foreach (var line in AscText.Status(defs, service.View(player)))
                    await AscText.Tell(player, line);
                return;

            case "info" or "list":
            {
                var asc = rest.Count == 0 ? null : defs.FindAscendancy(string.Join(' ', rest));
                if (rest.Count > 0 && asc is null)
                {
                    await AscText.Tell(player, $"Unknown Atlas Ascendancy. Choose one of: {AscText.Choices(defs)}.");
                    return;
                }
                foreach (var line in AscText.Info(defs, asc))
                    await AscText.Tell(player, line);
                return;
            }

            case "choose" or "alloc" or "allocate" or "refund" or "switch" when rest.Count > 0:
            {
                var (kind, pay, confirm) = Parse(defs, verb, rest);
                var request = new AscRequest(kind, string.Join(' ', rest), Preset: -1, confirm, pay);
                var outcome = await service.HandleAsync(player, request);
                string reply = outcome.Code switch
                {
                    AscCode.Ok => AscText.Success(kind, outcome.Decision!, outcome.View),
                    AscCode.Noop => AscText.Noop(outcome.Decision!, kind),
                    _ => AscText.Refusal(defs, outcome.Code, outcome.Decision, outcome.View),
                };
                await AscText.Tell(player, reply);
                return;
            }

            default:
                await AscText.Tell(player, $"Usage: {Usage}");
                return;
        }
    }

    /// <summary>Takes the trailing words that are options ("confirm", a way to pay) out of <paramref name="rest"/>; what is
    /// left names the ascendancy or passive. Words that end a name ("Fool's Gold") stay part of it.</summary>
    static (AscRequestKind Kind, AscPay Pay, bool Confirm) Parse(AscDefinitions defs, string verb, List<string> rest)
    {
        var kind = verb switch
        {
            "choose" => AscRequestKind.Choose,
            "refund" => AscRequestKind.Refund,
            "switch" => AscRequestKind.Switch,
            _ => AscRequestKind.Allocate,
        };
        AscPay pay = AscPay.None;
        bool confirm = false;
        while (rest.Count > 1 && !Names(defs, string.Join(' ', rest)))
        {
            string last = rest[^1].ToLowerInvariant();
            if (last == "confirm" && kind == AscRequestKind.Switch && !confirm) confirm = true;
            else if (pay == AscPay.None && kind == AscRequestKind.Refund && last is "respec" or "points")
                pay = AscPay.RespecPoints;
            else if (pay == AscPay.None && kind is AscRequestKind.Refund or AscRequestKind.Switch && last == "gold") pay = AscPay.Gold;
            else if (pay == AscPay.None && kind == AscRequestKind.Switch && last is "orbs" or "orb" or "unmaking") pay = AscPay.Orbs;
            else break;
            rest.RemoveAt(rest.Count - 1);
        }
        return (kind, pay, confirm);
    }

    /// <summary>Whether <paramref name="text"/> names an ascendancy or a passive as it is.</summary>
    static bool Names(AscDefinitions defs, string text) =>
        defs.FindAscendancy(text) is not null || defs.Ascendancies.Any(a => AscDefinitions.FindNode(a, text) is not null);
}
