using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.VaalGemMax;

public sealed class VaalGemMaxMod : IMod
{
    sealed record SettingsModel(
        bool Enabled = true,
        bool ForceLevel21 = true,
        bool ForceQuality23 = true,
        bool ForceVaalVariant = true
    );

    bool _enabled;
    bool _forceLevel21;
    bool _forceQuality23;
    bool _forceVaalVariant;

    IModContext _mod = null!;

    public void Load(IModContext mod)
    {
        _mod = mod;
        var cfg = mod.Settings<SettingsModel>() ?? new SettingsModel();
        Volatile.Write(ref _enabled, cfg.Enabled);
        Volatile.Write(ref _forceLevel21, cfg.ForceLevel21);
        Volatile.Write(ref _forceQuality23, cfg.ForceQuality23);
        Volatile.Write(ref _forceVaalVariant, cfg.ForceVaalVariant);

        string id = mod.Manifest.Id;

        // Intercept Vaal Orb crafting outcomes (including Hinekora's Lock foresight previews)
        GameEvents.CurrencyCrafted.Add(id, ctx =>
        {
            if (!Volatile.Read(ref _enabled))
                return;

            bool lvl21 = Volatile.Read(ref _forceLevel21);
            bool qual23 = Volatile.Read(ref _forceQuality23);
            bool vaal = Volatile.Read(ref _forceVaalVariant);

            if (!lvl21 && !qual23 && !vaal)
                return;

            var catalog = Program.Items;
            if (catalog.ByHash(ctx.CurrencyTypeHash) is not { Id: CurrencyEffects.VaalOrb })
                return;

            if (ctx.Before is not { Corrupted: false, Mirrored: false, Vestigial: false })
                return;

            if (!ctx.Before.Components.Contains("SkillGem"))
                return;

            if (catalog.ByHash(ctx.Before.TypeHash) is not { Supported: true } type)
                return;

            if (catalog.Gem(type) is not { MaxLevel: > 0, Variants.Count: > 0 } gem)
                return;

            ctx.Result = ApplyCustomCorruption(catalog, gem, ctx.Before, lvl21, qual23, vaal);
        });

        GameEvents.Command(id, "vgm", "/vgm - Show Vaal Gem Max status and current settings",
            (conn, _) => conn.Commands!.Reply(RenderStatus()));

        GameEvents.Command(id, "vgm_toggle", "/vgm_toggle - Toggle Vaal Gem Max on or off", (conn, _) =>
        {
            bool next = !Volatile.Read(ref _enabled);
            Volatile.Write(ref _enabled, next);
            Save();
            return conn.Commands!.Reply($"[Vaal Gem Max] Enabled: {State(next)}.");
        });

        GameEvents.Command(id, "vgm_lvl", "/vgm_lvl - Toggle Force Max Level +1 (Level 21)", (conn, _) =>
        {
            bool next = !Volatile.Read(ref _forceLevel21);
            Volatile.Write(ref _forceLevel21, next);
            Save();
            return conn.Commands!.Reply($"[Vaal Gem Max] Force Max Level +1: {State(next)}.");
        });

        GameEvents.Command(id, "vgm_qual", "/vgm_qual - Toggle Force 23% Quality", (conn, _) =>
        {
            bool next = !Volatile.Read(ref _forceQuality23);
            Volatile.Write(ref _forceQuality23, next);
            Save();
            return conn.Commands!.Reply($"[Vaal Gem Max] Force 23% Quality: {State(next)}.");
        });

        GameEvents.Command(id, "vgm_vaal", "/vgm_vaal - Toggle Convert to Vaal Variant", (conn, _) =>
        {
            bool next = !Volatile.Read(ref _forceVaalVariant);
            Volatile.Write(ref _forceVaalVariant, next);
            Save();
            return conn.Commands!.Reply($"[Vaal Gem Max] Convert to Vaal Variant: {State(next)}.");
        });

        mod.Log($"Vaal Gem Max v{mod.Manifest.Version} loaded: Enabled={_enabled}, Level21={_forceLevel21}, Quality23={_forceQuality23}, VaalVariant={_forceVaalVariant}");
    }

    static Item ApplyCustomCorruption(
        ItemCatalog catalog,
        ItemCatalog.GemType gem,
        Item original,
        bool forceLevel21,
        bool forceQuality23,
        bool forceVaalVariant)
    {
        var result = original with { Corrupted = true };

        // 1. Max level + 1 (GemExperience = -1 -> MaxLevel + 1, e.g., Level 21)
        if (forceLevel21)
        {
            result = result with { GemExperience = -1 };
        }

        // 2. 23% Quality
        if (forceQuality23 && result.Components.Contains("Quality"))
        {
            result = result with { Quality = 23 };
        }

        // 3. Convert to matching creatable Vaal variant when available
        if (forceVaalVariant
            && !gem.IsVaal
            && gem.VaalBaseRow is int row
            && catalog.Row(row) is { Supported: true } vaalType
            && catalog.Gem(vaalType) is { MaxLevel: > 0 } vaalGem
            && vaalGem.Variants.FirstOrDefault(v => v.Creatable && v.Effect2 == gem.Variant(result.GemVariant).Effect) is { } variant)
        {
            int effectiveXp = forceLevel21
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

        return result;
    }

    static string State(bool value) => value ? "ON" : "OFF";

    string RenderStatus() => string.Join('\n',
        $"=== [ VAAL GEM MAX v{_mod.Manifest.Version} ] ===",
        $"  Enabled:                          {State(Volatile.Read(ref _enabled))}  (/vgm_toggle)",
        $"  Force Max Level Plus:       {State(Volatile.Read(ref _forceLevel21))}  (/vgm_lvl)",
        $"  Force Max Quality:           {State(Volatile.Read(ref _forceQuality23))}  (/vgm_qual)",
        $"  Convert to Vaal Variant:   {State(Volatile.Read(ref _forceVaalVariant))}  (/vgm_vaal)"
    );

    void Save() => _mod.SaveSettings(new SettingsModel(
        Volatile.Read(ref _enabled),
        Volatile.Read(ref _forceLevel21),
        Volatile.Read(ref _forceQuality23),
        Volatile.Read(ref _forceVaalVariant)
    ));
}