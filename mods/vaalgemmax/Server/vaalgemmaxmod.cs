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
        string? Language = "en"
    );

    readonly object _settingsLock = new();
    volatile SettingsModel _settings = new();

    public void Load(IModContext mod)
    {
        var loaded = mod.Settings<SettingsModel>();
        _settings = loaded;
        // The descriptions shown in /commands and chat are player-facing, so they follow the language the setting
        // names; the command names themselves (/vgm, /vgm_toggle) stay the same in both languages.
        bool loadZh = IsSimplifiedChinese(loaded.Language);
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

        GameEvents.Command(id, "vgm",
            loadZh ? "/vgm (显示[瓦尔宝石满配]设置)" : "/vgm (Show Vaal Gem Max settings)",
            (conn, _) => conn.Commands!.Reply(RenderStatus(_settings)));

        void Toggle(string command, string labelEn, string labelZh, Func<SettingsModel, bool> get, Func<SettingsModel, bool, SettingsModel> set)
        {
            GameEvents.Command(id, command,
                loadZh ? $"/{command} (切换{labelZh})" : $"/{command} (Toggle {labelEn})", (conn, args) =>
            {
                // One SettingsModel snapshot per call: language, current value and new value all come from it,
                // so a reload that changes the language cannot mix two snapshots in one reply.
                bool zh;
                string reply;
                lock (_settingsLock)
                {
                    if (!mod.Lifetime.IsActive) return Task.CompletedTask;
                    var snapshot = _settings;
                    zh = IsSimplifiedChinese(snapshot.Language);
                    if (args.Length != 0) reply = zh ? $"用法：/{command}" : $"Usage: /{command}";
                    else if (!IPEndPoint.TryParse(conn.Connection.Remote, out var remote) || !IPAddress.IsLoopback(remote.Address))
                        reply = zh ? "只有本机连接才能更改服务器设置。" : "Only a local connection can change server settings.";
                    else
                    {
                        bool next = !get(snapshot);
                        var updated = set(snapshot, next) with { Language = zh ? "zh-Hans" : "en" };
                        mod.SaveSettings(updated);
                        _settings = updated;
                        reply = zh
                            ? $"[瓦尔宝石满配] {labelZh}：{State(next, zh)}。"
                            : $"[Vaal Gem Max] {labelEn} {State(next, zh)}.";
                    }
                }
                return conn.Commands!.Reply(reply);
            });
        }

        Toggle("vgm_toggle", "Enabled", "启用状态", s => s.Enabled, (s, v) => s with { Enabled = v });
        Toggle("vgm_lvl", "Max level +1", "最高等级 +1", s => s.ForceLevel21, (s, v) => s with { ForceLevel21 = v });
        Toggle("vgm_qual", "23% quality", "23%品质", s => s.ForceQuality23, (s, v) => s with { ForceQuality23 = v });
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

    // settings.json offers exactly "en" and "zh-Hans"; ModSettings merges and validates the stored values inside
    // mod.Settings<SettingsModel>() during Load(), logs any rejected value and falls back to "en".
    static bool IsSimplifiedChinese(string? language) => string.Equals(language, "zh-Hans", StringComparison.Ordinal);

    static string State(bool value, bool zh) => zh ? (value ? "已开启" : "已关闭") : (value ? "ON" : "OFF");

    static string RenderStatus(SettingsModel s)
    {
        bool zh = IsSimplifiedChinese(s.Language);
        return zh ? string.Join('\n',
        "瓦尔宝石满配",
        $"启用状态：{State(s.Enabled, zh)} (/vgm_toggle)",
        $"最高等级 +1：{State(s.ForceLevel21, zh)} (/vgm_lvl)",
        $"23%品质：{State(s.ForceQuality23, zh)} (/vgm_qual)",
        $"瓦尔版本：{State(s.ForceVaalVariant, zh)} (/vgm_vaal)")
        : string.Join('\n',
        "Vaal Gem Max",
        $"Enabled {State(s.Enabled, zh)} (/vgm_toggle)",
        $"Max level +1 {State(s.ForceLevel21, zh)} (/vgm_lvl)",
        $"23% quality {State(s.ForceQuality23, zh)} (/vgm_qual)",
        $"Vaal variant {State(s.ForceVaalVariant, zh)} (/vgm_vaal)");
    }
}
