using System.Net;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.VaalGemMax;

public sealed class VaalGemMaxMod : IMod
{
    sealed record SettingsModel(
        bool Enabled = true,
        bool ForceLevel21 = true,
        bool ForceQuality23 = true,
        bool ForceVaalVariant = true,
        string Language = "en"
    );

    readonly object _settingsLock = new();
    volatile SettingsModel _settings = null!;
    volatile bool _zh;
    string T(string en, string zh) => _zh ? zh : en;

    public void Load(IModContext mod)
    {
        _settings = mod.Settings<SettingsModel>();
        _zh = IsSimplifiedChinese(_settings.Language);
        string id = mod.Manifest.Id;
        GameEvents.CurrencyCrafted.Add(id, ctx =>
        {
            var settings = _settings;
            if (!settings.Enabled || !(settings.ForceLevel21 || settings.ForceQuality23 || settings.ForceVaalVariant))
                return;

            var catalog = Game.ItemsFor(ctx.Player);
            var original = ctx.Before;
            if (catalog.ByHash(ctx.CurrencyTypeHash)?.Id != CurrencyEffects.VaalOrb
                || original.Corrupted || original.Mirrored || original.Vestigial
                || !original.Components.Contains("SkillGem")
                || ctx.Result is not { Corrupted: true, Mirrored: false, Vestigial: false } result
                || !result.Components.Contains("SkillGem")
                || catalog.ByHash(original.TypeHash) is not { Supported: true } type
                || catalog.Gem(type) is not { MaxLevel: > 0 } gem
                || (uint)original.GemVariant >= (uint)gem.Variants.Count)
                return;

            // A normal Vaal Orb can already have converted the gem. Leave unrelated replacements alone.
            if (result.TypeHash != original.TypeHash
                && (gem.VaalBaseRow is not int row || catalog.Row(row)?.Hash != result.TypeHash))
                return;

            ctx.Result = ApplyCustomCorruption(catalog, gem, original, result, settings);
        });

        GameEvents.Command(id, "vgm", _zh ? "/vgm - 显示[瓦尔宝石满配]设置" : "/vgm - Show Vaal Gem Max settings",
            (conn, _) => conn.Commands!.Reply(RenderStatus(_settings)));

        void Toggle(string command, string labelEn, string labelZh, Func<SettingsModel, bool> get, Func<SettingsModel, bool, SettingsModel> set)
        {
            GameEvents.Command(id, command, _zh ? $"/{command} - 切换{labelZh}" : $"/{command} - Toggle {labelEn}", (conn, args) =>
            {
                if (args.Length != 0) return conn.Commands!.Reply(_zh ? $"用法：/{command}" : $"Usage: /{command}");
                if (!IPEndPoint.TryParse(conn.Connection.Remote, out var remote) || !IPAddress.IsLoopback(remote.Address))
                    return conn.Commands!.Reply(T("Only a local connection can change server settings.", "只有本机连接才能更改服务器设置。"));

                bool next;
                lock (_settingsLock)
                {
                    if (!mod.Lifetime.IsActive) return Task.CompletedTask;
                    next = !get(_settings);
                    var updated = set(_settings, next);
                    mod.SaveSettings(updated);
                    _settings = updated;
                }
                return conn.Commands!.Reply(_zh
                    ? $"[瓦尔宝石满配] {labelZh} {State(next)}。"
                    : $"[Vaal Gem Max] {labelEn} {State(next)}.");
            });
        }

        Toggle("vgm_toggle", "Enabled", "启用状态", s => s.Enabled, (s, v) => s with { Enabled = v });
        Toggle("vgm_lvl", "Max level +1", "最高等级 +1", s => s.ForceLevel21, (s, v) => s with { ForceLevel21 = v });
        Toggle("vgm_qual", "23% quality", "23% 品质", s => s.ForceQuality23, (s, v) => s with { ForceQuality23 = v });
        Toggle("vgm_vaal", "Vaal variant", "瓦尔版本", s => s.ForceVaalVariant, (s, v) => s with { ForceVaalVariant = v });
    }

    static Item ApplyCustomCorruption(ItemCatalog catalog, ItemCatalog.GemType gem, Item original,
        Item rolled, SettingsModel settings)
    {
        // Restore only the fields controlled by the corruption roll. Keep other subscribers' metadata.
        var result = rolled with
        {
            TypeHash = original.TypeHash,
            Components = original.Components,
            VisualIdentity = original.VisualIdentity,
            GemVariant = original.GemVariant,
            GemExperience = settings.ForceLevel21 ? -1 : original.GemExperience,
            Quality = original.Quality,
        };

        if (settings.ForceVaalVariant
            && !gem.IsVaal
            && gem.VaalBaseRow is int row
            && catalog.Row(row) is { Supported: true } vaalType
            && vaalType.Components.Contains("SkillGem")
            && catalog.Gem(vaalType) is { IsVaal: true, MaxLevel: > 0 } vaalGem
            && gem.Variant(original.GemVariant).Effect >= 0
            && vaalGem.Variants.FirstOrDefault(v => v.Creatable
                && (uint)v.Index < (uint)vaalGem.Variants.Count && v.Effect2 == gem.Variant(original.GemVariant).Effect) is { } variant)
        {
            int effectiveXp = settings.ForceLevel21
                ? -1
                : (vaalGem.Level(result.GemExperience) == gem.Level(result.GemExperience)
                    ? result.GemExperience
                    : vaalGem.ExperienceFor(gem.Level(result.GemExperience)));

            result = result with
            {
                TypeHash = vaalType.Hash,
                Components = vaalType.Components,
                VisualIdentity = vaalType.VisualIdentity,
                GemVariant = variant.Index,
                GemExperience = effectiveXp,
            };
        }

        return settings.ForceQuality23 && result.Components.Contains("Quality")
            ? result with { Quality = 23 } : result;
    }

    static bool IsSimplifiedChinese(string? language)
    {
        string lang = (language ?? string.Empty).Trim();
        return lang.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase)
            || lang.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase)
            || lang.Equals("zh-CN", StringComparison.OrdinalIgnoreCase)
            || lang.Equals("zh-SG", StringComparison.OrdinalIgnoreCase);
    }

    string State(bool value) => _zh ? (value ? "已开启" : "已关闭") : (value ? "ON" : "OFF");

    string RenderStatus(SettingsModel s) => _zh ? string.Join('\n',
        "瓦尔宝石满配",
        $"启用状态 {State(s.Enabled)} (/vgm_toggle)",
        $"最高等级 +1 {State(s.ForceLevel21)} (/vgm_lvl)",
        $"23% 品质 {State(s.ForceQuality23)} (/vgm_qual)",
        $"瓦尔版本 {State(s.ForceVaalVariant)} (/vgm_vaal)")
        : string.Join('\n',
        "Vaal Gem Max",
        $"Enabled {State(s.Enabled)} (/vgm_toggle)",
        $"Max level +1 {State(s.ForceLevel21)} (/vgm_lvl)",
        $"23% quality {State(s.ForceQuality23)} (/vgm_qual)",
        $"Vaal variant {State(s.ForceVaalVariant)} (/vgm_vaal)");
}
