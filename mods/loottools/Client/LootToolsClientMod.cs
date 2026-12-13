using System.Globalization;
using System.Text.Json;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.LootTools.Client;

/// <summary>
/// Client half of <c>loottools</c> targeting <c>LocalExile.Client.Sdk</c> (<c>&gt;=1.5.0 &lt;2.0.0</c>).
/// Implements filter-aware Loot Magnet (<c>Alt+M</c>), AoE Pickup (<c>Alt+G</c>),
/// Ground Loot Merger (<c>Alt+R</c> + optional auto-merge toggle), and quick Item Filter reload (<c>Alt+F</c>)
/// with HUD toolbar controls in <see cref="ScreenSlot.HudTopRight"/> and a LECE overlay window (<c>Alt+L</c>).
/// </summary>
public sealed class LootToolsClientMod : IClientMod
{
    private IClientContext? _context;
    private bool _panelOpen;
    private string _panelStatus = "Ready.";
    private int _draftMagnetRadius;
    private int _draftPickupRadius;
    private int _draftMergeRadius;
    private bool _draftAutoMerge;
    private bool _draftScopeMerge;
    private bool _unloading;

    private int _magnetRadiusCells = LootToolsProtocol.DefaultMagnetRadiusCells;
    private int _pickupRadiusCells = LootToolsProtocol.DefaultPickupRadiusCells;
    private int _mergeRadiusCells = LootToolsProtocol.DefaultMergeRadiusCells;
    private bool _autoMergeEnabled;
    private float _autoMergeIntervalSeconds = LootToolsProtocol.DefaultAutoMergeIntervalSeconds;
    private bool _scopeMergeToFilter;

    private float _autoMergeElapsed;
    private float _panelRefreshElapsed;
    private string _activeAreaId = string.Empty;
    private string _activeFilterName = "None";
    private int _lastVisibleItemCount;
    private int _areaResetCount;
    private int _filterReloadNotificationCount;
    private LootToolsToastNotification? _lastToast;

    public int MagnetRadiusCells => _magnetRadiusCells;
    public int PickupRadiusCells => _pickupRadiusCells;
    public int MergeRadiusCells => _mergeRadiusCells;
    public bool AutoMergeEnabled => _autoMergeEnabled;
    public bool ScopeMergeToFilter => _scopeMergeToFilter;
    public string ActiveAreaId => _activeAreaId;
    public string ActiveFilterName => _activeFilterName;
    public int LastVisibleItemCount => _lastVisibleItemCount;
    public int AreaResetCount => _areaResetCount;
    public int FilterReloadNotificationCount => _filterReloadNotificationCount;
    public LootToolsToastNotification? LastToast => _lastToast;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _unloading = false;
        _autoMergeElapsed = 0f;
        _panelRefreshElapsed = 0f;
        IGameServices game = context.Game;

        LoadInitialSettings(context.ModDirectory);
        context.TrackDisposable(game.Overlay.RegisterRenderer(
            "loottools.panel", DrawPanel, priority: 20, drawWhenHidden: true));

        // 1. Register compact HUD toolbar controls in conflict-free ScreenSlot.HudTopRight.
        context.TrackDisposable(game.Screens.RegisterSlotButton(
            ScreenSlot.HudTopRight,
            LootToolsProtocol.SlotMagnetId,
            "Magnet",
            TriggerLootMagnet,
            new SlotAttachmentOptions(Order: 10, Width: 76f, Height: 26f, Tooltip: "Pull filter-visible ground items nearby (Alt+M).")));

        context.TrackDisposable(game.Screens.RegisterSlotButton(
            ScreenSlot.HudTopRight,
            LootToolsProtocol.SlotAoePickupId,
            "Pickup",
            TriggerAoePickup,
            new SlotAttachmentOptions(Order: 20, Width: 74f, Height: 26f, Tooltip: "Pick up filter-visible ground items in range (Alt+G).")));

        context.TrackDisposable(game.Screens.RegisterSlotButton(
            ScreenSlot.HudTopRight,
            LootToolsProtocol.SlotMergeId,
            "Merge",
            TriggerLootMerge,
            new SlotAttachmentOptions(Order: 30, Width: 70f, Height: 26f, Tooltip: "Merge nearby partial ground stacks (Alt+R).")));

        context.TrackDisposable(game.Screens.RegisterSlotButton(
            ScreenSlot.HudTopRight,
            LootToolsProtocol.SlotFilterReloadId,
            "Filter",
            TriggerFilterReload,
            new SlotAttachmentOptions(Order: 40, Width: 68f, Height: 26f, Tooltip: "Reload active local .filter file (Alt+F).")));

        context.TrackDisposable(game.Screens.RegisterSlotButton(
            ScreenSlot.HudTopRight,
            LootToolsProtocol.SlotPanelId,
            "Loot Tools",
            TogglePanel,
            new SlotAttachmentOptions(Order: 50, Width: 92f, Height: 26f, Tooltip: "Open or close the Loot Tools settings & status panel (Alt+L).")));

        // 2. Register centralized keybinds respecting !IsTextInputFocused.
        context.TrackDisposable(game.Input.Keybinds.Register(
            LootToolsProtocol.MagnetKeybindId,
            "Loot Magnet (Filter-Aware)",
            KeyChord.FromKey('M', KeyModifiers.Alt),
            OnMagnetKeybind,
            allowWhenTextInputFocused: false,
            suppressGameInput: true));

        context.TrackDisposable(game.Input.Keybinds.Register(
            LootToolsProtocol.AoePickupKeybindId,
            "AoE Pickup (Filter-Aware)",
            KeyChord.FromKey('G', KeyModifiers.Alt),
            OnAoePickupKeybind,
            allowWhenTextInputFocused: false,
            suppressGameInput: true));

        context.TrackDisposable(game.Input.Keybinds.Register(
            LootToolsProtocol.LootMergeKeybindId,
            "Merge Ground Stacks",
            KeyChord.FromKey('R', KeyModifiers.Alt),
            OnMergeKeybind,
            allowWhenTextInputFocused: false,
            suppressGameInput: true));

        context.TrackDisposable(game.Input.Keybinds.Register(
            LootToolsProtocol.FilterReloadKeybindId,
            "Reload Item Filter",
            KeyChord.FromKey('F', KeyModifiers.Alt),
            OnFilterReloadKeybind,
            allowWhenTextInputFocused: false,
            suppressGameInput: true));

        context.TrackDisposable(game.Input.Keybinds.Register(
            LootToolsProtocol.TogglePanelKeybindId,
            "Toggle Loot Tools Panel",
            KeyChord.FromKey('L', KeyModifiers.Alt),
            OnTogglePanelKeybind,
            allowWhenTextInputFocused: false,
            suppressGameInput: true));

        // 3. Subscribe to ItemFilter, Lifecycle, Frame, and server bridge notifications.
        game.ItemFilter.FilterReloaded += OnItemFilterReloaded;
        game.Lifecycle.AreaEntered += OnAreaEntered;
        game.Lifecycle.AreaLeft += OnAreaLeft;
        game.Lifecycle.Disconnected += OnDisconnected;
        game.Lifecycle.Frame += OnFrame;

        context.TrackDisposable(context.Net.On<LootToolsToastNotification>(
            notification => DispatchOnGameThread(() => HandleServerToast(notification))));

        RefreshFilterAndAreaSnapshot(game);

        context.Logger.Info("Loot Tools client plugin initialized.");
    }

    public void Unload()
    {
        _unloading = true;
        if (_context is { } ctx)
        {
            ctx.Game.ItemFilter.FilterReloaded -= OnItemFilterReloaded;
            ctx.Game.Lifecycle.AreaEntered -= OnAreaEntered;
            ctx.Game.Lifecycle.AreaLeft -= OnAreaLeft;
            ctx.Game.Lifecycle.Disconnected -= OnDisconnected;
            ctx.Game.Lifecycle.Frame -= OnFrame;
        }

        ClosePanel();
        _autoMergeElapsed = 0f;
        _panelRefreshElapsed = 0f;
        _context = null;
    }

    public void TogglePanel() => DispatchOnGameThread(() =>
    {
        if (_panelOpen)
            ClosePanel();
        else
            OpenPanel();
    });

    private void OpenPanel()
    {
        if (_context is not { } ctx || _panelOpen)
            return;

        if (!ctx.Game.Overlay.IsAvailable)
        {
            ctx.Game.Toasts.Show("Loot Tools",
                "The settings panel needs DirectX 12 or Vulkan. Use /loottools help for chat controls.",
                ToastSeverity.Info);
            return;
        }

        _draftMagnetRadius = _magnetRadiusCells;
        _draftPickupRadius = _pickupRadiusCells;
        _draftMergeRadius = _mergeRadiusCells;
        _draftAutoMerge = _autoMergeEnabled;
        _draftScopeMerge = _scopeMergeToFilter;
        _panelRefreshElapsed = 0;
        RefreshFilterAndAreaSnapshot(ctx.Game);
        _panelOpen = true;
    }

    private void ClosePanel() => _panelOpen = false;

    private void DrawPanel(IOverlayDraw ui)
    {
        if (_unloading || !_panelOpen)
            return;

        ui.SetNextWindowSize(460 * ui.Scale, 365 * ui.Scale, OverlayCond.FirstUseEver);
        bool open = true;
        ui.BeginWindow("Loot Tools##loottools.settings", ref open, OverlayWindowFlags.NoCollapse);
        try
        {
            if (!open)
                return;

            ui.TextWrapped($"Area: {_activeAreaId}");
            ui.TextWrapped($"Filter: {_activeFilterName}");
            ui.Text($"Visible ground items: {_lastVisibleItemCount}");
            ui.Separator();

            DrawRadius(ui, "Magnet radius", ref _draftMagnetRadius);
            DrawRadius(ui, "Pickup radius", ref _draftPickupRadius);
            DrawRadius(ui, "Merge radius", ref _draftMergeRadius);
            ui.Checkbox("Auto-merge ground stacks", ref _draftAutoMerge);
            ui.Checkbox("Limit manual merge to filter-visible items", ref _draftScopeMerge);
            if (ui.Button("Apply Settings"))
                ApplySettingsFromPanel();
            ui.SameLine();
            if (ui.Button("Close"))
                open = false;

            ui.Separator();
            if (ui.Button("Magnet (Alt+M)"))
                TriggerLootMagnet();
            ui.SameLine();
            if (ui.Button("Pickup (Alt+G)"))
                TriggerAoePickup();
            if (ui.Button("Merge (Alt+R)"))
                TriggerLootMerge();
            ui.SameLine();
            if (ui.Button("Reload Filter (Alt+F)"))
                TriggerFilterReload();

            ui.TextWrapped(_panelStatus);
        }
        finally
        {
            ui.EndWindow();
            if (!open)
                ClosePanel();
        }
    }

    private static void DrawRadius(IOverlayDraw ui, string label, ref int radius)
    {
        ui.SetNextItemWidth(135 * ui.Scale);
        if (ui.InputInt(label, ref radius, 1))
            radius = Math.Clamp(radius, LootToolsProtocol.MinRadiusCells, LootToolsProtocol.MaxRadiusCells);
    }

    public void TriggerLootMagnet()
    {
        if (_unloading || _context is not { } ctx)
        {
            return;
        }

        DispatchOnGameThread(() =>
        {
            if (_unloading || _context is null)
            {
                return;
            }

            uint[] entityIds = QueryFilterVisibleGroundItemIds(ctx.Game, _magnetRadiusCells);
            _lastVisibleItemCount = entityIds.Length;

            if (entityIds.Length == 0)
            {
                ctx.Game.Toasts.Show("Loot Magnet", "No filter-visible ground items in range.", ToastSeverity.Info);
                SetPanelStatus("No filter-visible ground items within magnet radius.");
                return;
            }

            ctx.Net.Send(new LootMagnetRequest(entityIds, _magnetRadiusCells));
        });
    }

    public void TriggerAoePickup()
    {
        if (_unloading || _context is not { } ctx)
        {
            return;
        }

        DispatchOnGameThread(() =>
        {
            if (_unloading || _context is null)
            {
                return;
            }

            uint[] entityIds = QueryFilterVisibleGroundItemIds(ctx.Game, _pickupRadiusCells);
            _lastVisibleItemCount = entityIds.Length;

            if (entityIds.Length == 0)
            {
                ctx.Game.Toasts.Show("AoE Pickup", "No filter-visible ground items in pickup range.", ToastSeverity.Info);
                SetPanelStatus("No filter-visible ground items within pickup radius.");
                return;
            }

            ctx.Net.Send(new AoePickupRequest(entityIds, _pickupRadiusCells));
        });
    }

    public void TriggerLootMerge() => TriggerLootMergeInternal(isAutoMerge: false);

    public void TriggerFilterReload()
    {
        if (_unloading || _context is not { } ctx)
        {
            return;
        }

        DispatchOnGameThread(() =>
        {
            if (_unloading || _context is null)
            {
                return;
            }

            bool dispatched = ctx.Game.ItemFilter.Reload();
            if (!dispatched)
            {
                ctx.Game.Toasts.Show("Item Filter", "Could not dispatch item filter reload.", ToastSeverity.Warning);
                SetPanelStatus("Item filter reload unavailable.");
            }
            else
            {
                SetPanelStatus("Reloading active item filter...");
            }
        });
    }

    public void SetAutoMerge(bool enabled)
    {
        _autoMergeEnabled = enabled;
        _autoMergeElapsed = 0f;
        if (_unloading || _context is not { } ctx)
        {
            return;
        }

        DispatchOnGameThread(() =>
        {
            if (_unloading || _context is null)
            {
                return;
            }

            ctx.Net.Send(new LootToolsSetAutoMergeRequest(_autoMergeEnabled, _mergeRadiusCells));
            SetPanelStatus(_autoMergeEnabled ? "Auto-merge enabled." : "Auto-merge disabled.");
        });
    }

    private void OnMagnetKeybind()
    {
        if (_unloading || _context is not { } ctx || ctx.Game.Input.IsTextInputFocused)
        {
            return;
        }

        TriggerLootMagnet();
    }

    private void OnAoePickupKeybind()
    {
        if (_unloading || _context is not { } ctx || ctx.Game.Input.IsTextInputFocused)
        {
            return;
        }

        TriggerAoePickup();
    }

    private void OnMergeKeybind()
    {
        if (_unloading || _context is not { } ctx || ctx.Game.Input.IsTextInputFocused)
        {
            return;
        }

        TriggerLootMerge();
    }

    private void OnFilterReloadKeybind()
    {
        if (_unloading || _context is not { } ctx || ctx.Game.Input.IsTextInputFocused)
        {
            return;
        }

        TriggerFilterReload();
    }

    private void OnTogglePanelKeybind()
    {
        if (_unloading || _context is not { } ctx || ctx.Game.Input.IsTextInputFocused)
        {
            return;
        }

        TogglePanel();
    }

    private void TriggerLootMergeInternal(bool isAutoMerge)
    {
        if (_unloading || _context is not { } ctx)
        {
            return;
        }

        DispatchOnGameThread(() =>
        {
            if (_unloading || _context is null)
            {
                return;
            }

            uint[]? scopedIds = null;
            if (!isAutoMerge && _scopeMergeToFilter)
            {
                scopedIds = QueryFilterVisibleGroundItemIds(ctx.Game, _mergeRadiusCells);
                if (scopedIds.Length < 2)
                {
                    ctx.Game.Toasts.Show("Loot Merger", "Need at least 2 filter-visible ground items in range to merge.", ToastSeverity.Info);
                    return;
                }
            }

            ctx.Net.Send(new LootMergeRequest(scopedIds, _mergeRadiusCells, IsAutoMerge: isAutoMerge));
        });
    }

    private void ApplySettingsFromPanel()
    {
        if (_unloading || _context is not { } ctx || !_panelOpen)
            return;

        _magnetRadiusCells = _draftMagnetRadius;
        _pickupRadiusCells = _draftPickupRadius;
        _mergeRadiusCells = _draftMergeRadius;
        _autoMergeEnabled = _draftAutoMerge;
        _scopeMergeToFilter = _draftScopeMerge;
        _autoMergeElapsed = 0f;
        ctx.Net.Send(new LootToolsSetAutoMergeRequest(_autoMergeEnabled, _mergeRadiusCells));

        RefreshFilterAndAreaSnapshot(ctx.Game);
        string summary = string.Create(
            CultureInfo.InvariantCulture,
            $"Applied: Magnet {_magnetRadiusCells}, Pickup {_pickupRadiusCells}, Merge {_mergeRadiusCells}.");
        SetPanelStatus(summary);
        ctx.Game.Toasts.Show("Loot Tools", summary, ToastSeverity.Success);
    }

    private void OnItemFilterReloaded(ItemFilterReloadedEventArgs args)
    {
        DispatchOnGameThread(() =>
        {
            if (_unloading || _context is not { } ctx)
            {
                return;
            }

            _filterReloadNotificationCount++;
            _activeFilterName = FormatFilterName(args.State);
            _lastVisibleItemCount = ctx.Game.World.GetWorldItems(filterVisibleOnly: true, maxDistance: _magnetRadiusCells * LootToolsProtocol.WorldUnitsPerGridCell).Count;

            string message = string.IsNullOrWhiteSpace(args.StatusMessage)
                ? (args.Succeeded ? $"Loaded filter '{_activeFilterName}'." : "Item filter reload failed.")
                : args.StatusMessage;
            SetPanelStatus(message);
            ctx.Game.Toasts.Show(
                "Item Filter",
                message,
                args.Succeeded ? ToastSeverity.Success : ToastSeverity.Error);
        });
    }

    private void OnAreaEntered(AreaEventArgs args)
    {
        DispatchOnGameThread(() =>
        {
            if (_unloading || _context is not { } ctx)
            {
                return;
            }

            _areaResetCount++;
            _autoMergeElapsed = 0f;
            _panelRefreshElapsed = 0f;
            _activeAreaId = args.Area?.AreaName is { Length: > 0 } name ? $"{name} ({args.AreaId})" : args.AreaId;
            RefreshFilterAndAreaSnapshot(ctx.Game);

            SetPanelStatus($"Entered {_activeAreaId}. Ready.");
        });
    }

    private void OnAreaLeft(string areaId)
    {
        _ = areaId;
        DispatchOnGameThread(() =>
        {
            if (_unloading)
            {
                return;
            }

            _areaResetCount++;
            _autoMergeElapsed = 0f;
            _panelRefreshElapsed = 0f;
            _activeAreaId = string.Empty;
            _lastVisibleItemCount = 0;
            SetPanelStatus("Left area. Cooldowns reset.");
        });
    }

    private void OnDisconnected(string? _)
    {
        DispatchOnGameThread(() =>
        {
            if (_unloading)
            {
                return;
            }

            _autoMergeElapsed = 0f;
            _panelRefreshElapsed = 0f;
            _activeAreaId = string.Empty;
            _lastVisibleItemCount = 0;
            ClosePanel();
        });
    }

    private void OnFrame(float deltaSeconds)
    {
        if (_unloading || _context is not { } ctx || deltaSeconds <= 0f)
        {
            return;
        }

        if (_panelOpen)
        {
            _panelRefreshElapsed += deltaSeconds;
            if (_panelRefreshElapsed >= 0.25f)
            {
                _panelRefreshElapsed = 0f;
                RefreshFilterAndAreaSnapshot(ctx.Game);
            }
        }

        if (_autoMergeEnabled)
        {
            AreaInfo? area = ctx.Game.Lifecycle.CurrentArea;
            if (area is { IsTown: true } or { IsHideout: true } or { IsGuildHideout: true })
            {
                return;
            }

            _autoMergeElapsed += deltaSeconds;
            if (_autoMergeElapsed >= _autoMergeIntervalSeconds)
            {
                _autoMergeElapsed = 0f;
                float worldRadius = _mergeRadiusCells * LootToolsProtocol.WorldUnitsPerGridCell;
                IReadOnlyList<WorldEntitySnapshot> nearbyItems = ctx.Game.World.GetWorldItems(filterVisibleOnly: false, maxDistance: worldRadius);
                if (nearbyItems.Count >= 2)
                {
                    TriggerLootMergeInternal(isAutoMerge: true);
                }
            }
        }
    }

    private void HandleServerToast(LootToolsToastNotification notification)
    {
        if (_unloading || _context is not { } ctx)
        {
            return;
        }

        _lastToast = notification;
        ToastSeverity severity = ParseSeverity(notification.Severity);
        ctx.Game.Toasts.Show(notification.Title, notification.Message, severity);
        SetPanelStatus(notification.Message);
    }

    private static uint[] QueryFilterVisibleGroundItemIds(IGameServices game, int radiusCells)
    {
        int clampedRadius = Math.Clamp(radiusCells, LootToolsProtocol.MinRadiusCells, LootToolsProtocol.MaxRadiusCells);
        float maxWorldDistance = clampedRadius * LootToolsProtocol.WorldUnitsPerGridCell;

        // Backed by game.ItemFilter: never invents items, only collects server WorldItem IDs passing local .filter.
        IReadOnlyList<WorldEntitySnapshot> visible = game.World.GetWorldItems(
            filterVisibleOnly: true,
            maxDistance: maxWorldDistance);

        if (visible.Count == 0)
        {
            return [];
        }

        WorldEntitySnapshot? localPlayer = game.World.GetLocalPlayer();
        IEnumerable<WorldEntitySnapshot> candidates = visible
            .Where(e => e.IsWorldItem && !e.IsClientOnly && e.IsFilterVisible);

        candidates = localPlayer is not null
            ? candidates.OrderBy(e => e.Position.Distance2DTo(localPlayer.Position)).ThenBy(e => e.EntityId)
            : candidates.OrderBy(e => e.EntityId);

        return [.. candidates
            .Select(e => e.EntityId)
            .Distinct()
            .Take(LootToolsProtocol.MaxBatchEntityCount)];
    }

    private void RefreshFilterAndAreaSnapshot(IGameServices game)
    {
        ItemFilterState filterState = game.ItemFilter.GetState();
        _activeFilterName = FormatFilterName(filterState);

        AreaInfo? area = game.Lifecycle.CurrentArea;
        if (area is not null)
        {
            _activeAreaId = string.IsNullOrWhiteSpace(area.AreaName) ? area.AreaId : $"{area.AreaName} ({area.AreaId})";
        }
        else if (!string.IsNullOrWhiteSpace(game.Lifecycle.CurrentAreaId))
        {
            _activeAreaId = game.Lifecycle.CurrentAreaId!;
        }

        float maxWorldDist = _magnetRadiusCells * LootToolsProtocol.WorldUnitsPerGridCell;
        _lastVisibleItemCount = game.World.GetWorldItems(filterVisibleOnly: true, maxDistance: maxWorldDist).Count;
    }

    private void SetPanelStatus(string message) => _panelStatus = message;

    private void DispatchOnGameThread(Action action)
    {
        if (_unloading || _context is not { } ctx)
        {
            return;
        }

        if (ctx.Scheduler.IsOnGameThread)
        {
            action();
        }
        else
        {
            ctx.Scheduler.RunOnGameThread(() =>
            {
                if (!_unloading)
                {
                    action();
                }
            });
        }
    }

    private void LoadInitialSettings(string modDirectory)
    {
        try
        {
            string settingsPath = Path.Combine(modDirectory, "settings.json");
            if (!File.Exists(settingsPath))
            {
                return;
            }

            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(settingsPath));
            JsonElement root = doc.RootElement;
            JsonElement section = root.TryGetProperty("settings", out JsonElement s) && s.ValueKind == JsonValueKind.Object ? s : root;

            if (TryReadSettingInt(section, "magnetRadius", out int mag))
            {
                _magnetRadiusCells = Math.Clamp(mag, LootToolsProtocol.MinRadiusCells, LootToolsProtocol.MaxRadiusCells);
            }

            if (TryReadSettingInt(section, "pickupRadius", out int pick))
            {
                _pickupRadiusCells = Math.Clamp(pick, LootToolsProtocol.MinRadiusCells, LootToolsProtocol.MaxRadiusCells);
            }

            if (TryReadSettingInt(section, "mergeRadius", out int merge))
            {
                _mergeRadiusCells = Math.Clamp(merge, LootToolsProtocol.MinRadiusCells, LootToolsProtocol.MaxRadiusCells);
            }

            if (TryReadSettingBool(section, "autoMergeEnabled", out bool autoMerge))
            {
                _autoMergeEnabled = autoMerge;
            }

            if (TryReadSettingFloat(section, "autoMergeIntervalSeconds", out float interval))
            {
                _autoMergeIntervalSeconds = Math.Clamp(interval, LootToolsProtocol.MinAutoMergeIntervalSeconds, LootToolsProtocol.MaxAutoMergeIntervalSeconds);
            }

            if (TryReadSettingBool(section, "scopeMergeToFilter", out bool scopeFilter))
            {
                _scopeMergeToFilter = scopeFilter;
            }
        }
        catch
        {
            // Keep safe defaults if settings.json is absent or malformed.
        }
    }

    private static bool TryReadSettingInt(JsonElement section, string key, out int value)
    {
        value = 0;
        if (!TryGetSettingValueElement(section, key, out JsonElement elem))
        {
            return false;
        }

        return elem.ValueKind == JsonValueKind.Number && elem.TryGetInt32(out value);
    }

    private static bool TryReadSettingFloat(JsonElement section, string key, out float value)
    {
        value = 0f;
        if (!TryGetSettingValueElement(section, key, out JsonElement elem))
        {
            return false;
        }

        return elem.ValueKind == JsonValueKind.Number && elem.TryGetSingle(out value);
    }

    private static bool TryReadSettingBool(JsonElement section, string key, out bool value)
    {
        value = false;
        if (!TryGetSettingValueElement(section, key, out JsonElement elem))
        {
            return false;
        }

        if (elem.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            value = elem.GetBoolean();
            return true;
        }

        return false;
    }

    private static bool TryGetSettingValueElement(JsonElement section, string key, out JsonElement valueElem)
    {
        foreach (JsonProperty prop in section.EnumerateObject())
        {
            if (!string.Equals(prop.Name, key, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (prop.Value.ValueKind == JsonValueKind.Object &&
                prop.Value.TryGetProperty("default", out JsonElement def))
            {
                valueElem = def;
                return true;
            }

            valueElem = prop.Value;
            return true;
        }

        valueElem = default;
        return false;
    }

    private static string FormatFilterName(ItemFilterState state)
    {
        if (!state.IsLoaded)
        {
            return "None";
        }

        if (!string.IsNullOrWhiteSpace(state.FilterName))
        {
            return state.FilterName;
        }

        if (!string.IsNullOrWhiteSpace(state.FilterPath))
        {
            return Path.GetFileName(state.FilterPath);
        }

        return "Default";
    }

    private static ToastSeverity ParseSeverity(string severity) => severity.ToUpperInvariant() switch
    {
        "SUCCESS" => ToastSeverity.Success,
        "WARNING" or "WARN" => ToastSeverity.Warning,
        "ERROR" => ToastSeverity.Error,
        _ => ToastSeverity.Info,
    };
}
