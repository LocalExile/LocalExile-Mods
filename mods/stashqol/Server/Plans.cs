using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace LocalExile.Mods.StashQol;

internal sealed record PobPlan(ushort[] Nodes, Dictionary<ushort, ushort> Masteries, int? ClassId,
    int? AscendClassId, bool AutoApply, int ManualNodes = 0);

internal sealed partial class StashQolEngine
{
    private const string AffinityKey = "stashqol.affinities.v1";
    private static string PlanKey(Player player) => player.Character.Id is Guid id
        ? $"stashqol.plan.{id:N}" : throw new Refusal(StashQolLang.T("Character unavailable.", "角色不可用。"));

    private static PobPlan? Plan(Player player) =>
        Program.WorldOf(player).CharacterData.Get(PlanKey(player)) is string saved
            ? JsonSerializer.Deserialize(saved, QolJson.Default.PobPlan) : null;

    private static void SavePlan(Player player, PobPlan plan)
    {
        string saved = JsonSerializer.Serialize(plan, QolJson.Default.PobPlan);
        Require(Program.WorldOf(player).CharacterData.Change(PlanKey(player), _ => saved), StashQolLang.T("Could not save the passive plan.", "无法保存被动天赋方案。"));
    }

    private IReadOnlyList<CustomAffinityRouteRule> ReadRoutes(string? value) => value is null
        ? settings.CustomAffinityRoutes ?? []
        : JsonSerializer.Deserialize(value, QolJson.Default.CustomAffinityRouteRuleArray) ?? [];

    public IReadOnlyList<CustomAffinityRouteRule> Routes(Player player) =>
        ReadRoutes(Program.WorldOf(player).AccountData.Get(AffinityKey));

    public void EditRoutes(Player player, string? pattern, ushort? tab)
    {
        Require(Program.WorldOf(player).AccountData.Change(AffinityKey, value =>
        {
            var routes = ReadRoutes(value).ToList();
            if (pattern is null) routes.Clear();
            else
            {
                var name = CustomAffinityMatcher.NormalizePattern(pattern);
                Require(name.Length is > 0 and <= 256, StashQolLang.T("Invalid affinity pattern.", "无效的亲和模式。"));
                routes.RemoveAll(r => r.Pattern.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (tab.HasValue) routes.Add(new(name, tab.Value));
            }
            return JsonSerializer.Serialize(routes.ToArray(), QolJson.Default.CustomAffinityRouteRuleArray);
        }), StashQolLang.T("Could not save affinity routes.", "无法保存亲和路线。"));
    }

    public CustomAffinitySyncNotification Sync(Player player)
    {
        var plan = Plan(player);
        var routes = Routes(player);
        var classes = Game.ItemsFor(player).All.Where(t => t.ClassRow >= 0 && routes.Count > 0)
            .DistinctBy(t => t.ClassRow).ToDictionary(t => (uint)(t.ClassRow + 1), t => t.Class);
        return new(routes, classes, settings.MaxRegexRolls, settings.VendorAllRequiresConfirmation,
            settings.BulkUseMaxActions, settings.PobAutoApplyOnLevelUp, settings.UpgradeCorruptedMaps,
            plan?.Nodes.Length ?? 0, settings.PobAutoApplyOnLevelUp && (plan?.AutoApply ?? true));
    }

    public string Toggle(Player player, bool enabled)
    {
        Require(!enabled || settings.PobAutoApplyOnLevelUp, StashQolLang.T("Auto-apply is disabled by the server.", "服务器已禁用自动应用。"));
        var plan = Plan(player) ?? throw new Refusal(StashQolLang.T("Import a plan first.", "请先导入一个天赋方案。"));
        SavePlan(player, plan with { AutoApply = enabled });
        return enabled ? StashQolLang.T("Auto-apply enabled.", "已启用自动应用。") : StashQolLang.T("Auto-apply disabled.", "已关闭自动应用。");
    }

    public static string ClearPlan(Player player, PobClearPlanRequest request)
    {
        Require(request.Confirmed, StashQolLang.T("Confirm clearing the passive plan.", "请确认清除被动天赋方案。"));
        Require(Program.WorldOf(player).CharacterData.Remove(PlanKey(player)), StashQolLang.T("No saved plan.", "没有已保存的方案。"));
        return StashQolLang.T("Passive plan cleared. Allocated points are unchanged.", "被动天赋方案已清除，已分配的天赋点未改动。");
    }

    public async Task<string> Import(Player player, PobImportRequest request)
    {
        var plan = ParsePlan(request.Payload, settings.PobAutoApplyOnLevelUp && request.AutoApplyOnLevelUp);
        ValidateClass(player, plan);
        Require(plan.Nodes.Any(n => Game.PassivesFor(player).Find(n) is { IsStart: false }), StashQolLang.T("No known passive nodes.", "没有已知的被动天赋节点。"));
        SavePlan(player, plan);
        return request.ApplyImmediately ? await Apply(player, plan) : StashQolLang.T($"Saved {plan.Nodes.Length} planned nodes.", $"已保存 {plan.Nodes.Length} 个计划节点。");
    }

    public async Task<string?> LevelUp(Player player, int previous, int current)
    {
        if (current <= previous || !settings.PobAutoApplyOnLevelUp || Plan(player) is not { AutoApply: true } plan)
            return null;
        return await Apply(player, plan);
    }

    private static byte ValidateClass(Player player, PobPlan plan)
    {
        byte baseClass = (byte)Game.SkillsFor(player).ClassFor(player.Character.ClassRow).IntegerId;
        Require(plan.ClassId is null || plan.ClassId == baseClass, StashQolLang.T("This plan belongs to another class.", "该方案属于另一个职业。"));
        var selection = player.Character.MainAscendancy.Selection;
        if (plan.AscendClassId is > 0)
        {
            Require(Game.Ascendancies.Choices(baseClass).Any(d => d.ClassNo == plan.AscendClassId &&
                (selection is null || AscendancyCatalog.SameChoice(selection, d.Identity))),
                StashQolLang.T("This plan belongs to another ascendancy.", "该方案属于另一个升华职业。"));
        }
        return baseClass;
    }

    private async Task<string> Apply(Player player, PobPlan plan)
    {
        var character = player.Character;
        byte baseClass = ValidateClass(player, plan);
        var tree = Game.PassivesFor(player);
        var remaining = plan.Nodes.Where(n => tree.Find(n)?.IsStart != true && !character.Passives.Contains(n)
            && !character.MainAscendancy.Allocated.Contains(n) && !character.DescendancyNodes.Contains(n)).ToList();
        var refused = new HashSet<ushort>();
        string? error = null;
        int done = 0;
        while (remaining.Count > 0 && !stopping.IsCancellationRequested && !player.Closed && !player.LeavingArea)
        {
            var asc = character.MainAscendancy;
            var family = asc.Selection?.Family ?? AscendancyFamily.Normal;
            var frontier = Game.OrdinaryPassives.Frontier(baseClass, family, character.Passives).ToHashSet();
            int budget = GameServer.Core.World.Progression.PassivePoints(player.Pools.Level) +
                character.ExtraPassivePoints + Game.QuestPassivePoints(player) + tree.PointsGranted(character.Passives)
                + Game.AscendancyOrdinaryPoints(player) - character.Passives.Count - character.ClusterPassives.Count;
            bool advanced = false;
            foreach (ushort id in remaining)
            {
                if (refused.Contains(id) || tree.Find(id) is not { } node) continue;
                ushort? mastery = null;
                if (node.IsAscendancy)
                {
                    if (asc.Selection is null || node.DescendancyKey != 0) continue;
                    try { Game.AscendancyRules.Allocate(baseClass, asc, [id]); }
                    catch (AscendancyRuleException) { continue; }
                }
                else
                {
                    if (budget <= 0) continue;
                    if (node.IsMastery)
                    {
                        if (!plan.Masteries.TryGetValue(id, out ushort effect)) continue;
                        mastery = effect;
                        try { Game.ValidateOrdinaryPassives(player, character.Passives.Append(id), asc); }
                        catch (AscendancyRuleException) { continue; }
                    }
                    else if (!frontier.Contains(id)) continue;
                }
                string? reason = await Program.WorldOf(player).AllocatePassivesAsync([id], mastery, "Stash QoL plan");
                if (reason is not null)
                {
                    error ??= reason;
                    refused.Add(id);
                    continue;
                }
                remaining.Remove(id);
                done++;
                advanced = true;
                break;
            }
            if (!advanced) break;
        }
        string manual = plan.ManualNodes > 0 ? StashQolLang.T($" {plan.ManualNodes} cluster nodes need manual allocation.", $" 有 {plan.ManualNodes} 个集群节点需要手动分配。") : "";
        if (remaining.Count == 0) return StashQolLang.T($"Allocated {done} nodes.", $"已分配 {done} 个节点。") + (manual.Length == 0 ? StashQolLang.T(" Plan complete.", " 方案已完成。") : manual);
        string detail = error ?? StashQolLang.T("Check points, paths and ascendancy.", "请检查天赋点、路径与升华职业。");
        return StashQolLang.T($"Allocated {done}. {remaining.Count} pending ({string.Join(", ", remaining.Take(3))}). {detail}", $"已分配 {done} 个。{remaining.Count} 个待分配（{string.Join("、", remaining.Take(3))}）。{detail}") + manual;
    }

    internal static PobPlan ParsePlan(string payload, bool autoApply)
    {
        Require(!string.IsNullOrWhiteSpace(payload) && payload.Length <= StashQolProtocol.MaxPobCharacters,
            StashQolLang.T("Enter a PoB code, XML or a node list (up to 1 MiB).", "请输入 PoB 代码、XML 或节点列表（最大 1 MiB）。"));
        string input = payload.Trim();
        int? cls = null, asc = null;
        var masteries = new Dictionary<ushort, ushort>();
        try
        {
            if (!input.StartsWith('<') && input.Any(char.IsLetter))
            {
                var code = input.Replace('-', '+').Replace('_', '/');
                using var source = new MemoryStream(Convert.FromBase64String(code.PadRight((code.Length + 3) / 4 * 4, '=')));
                using var zlib = new ZLibStream(source, CompressionMode.Decompress);
                using var output = new MemoryStream();
                byte[] buffer = new byte[8192];
                int count;
                while ((count = zlib.Read(buffer)) > 0)
                {
                    Require(output.Length + count <= 4 * 1024 * 1024, StashQolLang.T("PoB export is too large.", "PoB 导出内容过大。"));
                    output.Write(buffer, 0, count);
                }
                input = Encoding.UTF8.GetString(output.ToArray()).Trim();
            }
            if (input.StartsWith('<'))
            {
                using var reader = XmlReader.Create(new StringReader(input), new XmlReaderSettings
                    { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 4 * 1024 * 1024 });
                var doc = XDocument.Load(reader);
                var tree = doc.Descendants("Tree").FirstOrDefault();
                int active = (int?)tree?.Attribute("activeSpec") ?? 1;
                var specs = (tree?.Elements("Spec") ?? doc.Descendants("Spec")).ToList();
                Require(active >= 1 && active <= specs.Count, StashQolLang.T("Invalid active PoB tree.", "无效的 PoB 天赋树。"));
                var spec = specs[active - 1];
                cls = (int?)spec.Attribute("classId");
                asc = (int?)spec.Attribute("ascendClassId");
                Require((cls is null or >= 0 and <= 6) && (asc is null or >= 0 and <= 3), StashQolLang.T("Invalid class or ascendancy.", "无效的职业或升华职业。"));
                input = (string?)spec.Attribute("nodes") ?? "";
                string effects = (string?)spec.Attribute("masteryEffects") ?? "";
                foreach (Match match in Regex.Matches(effects, @"\{(\d+),\s*(\d+)\}", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50)))
                    masteries.Add(ushort.Parse(match.Groups[1].Value), ushort.Parse(match.Groups[2].Value));
            }
            var nodes = new HashSet<ushort>();
            var manual = new HashSet<uint>();
            foreach (string token in input.Split([',', ';', ' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = token.Split(':');
                Require(uint.TryParse(parts[0], out uint raw) && raw > 0 && parts.Length <= 2, StashQolLang.T("Invalid passive node.", "无效的被动天赋节点。"));
                if (raw > ushort.MaxValue)
                {
                    manual.Add(raw); // Synthetic PoB cluster ids cannot be sent as ordinary passive ids.
                    continue;
                }
                nodes.Add((ushort)raw);
                if (parts.Length == 2) masteries.Add((ushort)raw, ushort.Parse(parts[1]));
            }
            Require(nodes.Count > 0 && nodes.Count + manual.Count <= 1024, StashQolLang.T("Expected 1 to 1024 passive nodes.", "被动天赋节点数量应为 1 到 1024 个。"));
            return new([.. nodes], masteries, cls, asc, autoApply, manual.Count);
        }
        catch (Exception ex) when (ex is XmlException or InvalidDataException or IOException or ArgumentException
            or FormatException or OverflowException or RegexMatchTimeoutException)
        {
            throw new Refusal(StashQolLang.T("Invalid PoB code, XML or mastery selection.", "无效的 PoB 代码、XML 或专精选择。"));
        }
    }
}
