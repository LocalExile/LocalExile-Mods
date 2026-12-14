using System.Buffers.Binary;
using System.Runtime.InteropServices;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Addresses;
using LocalExile.Client.Sdk.Engine;
using LocalExile.Client.Sdk.Raw;

namespace LocalExile.Mods.Wasd.Client;

public sealed class WasdSettings
{
    public int Version { get; set; }
    public bool Enabled { get; set; } = true;
    public int StepCells { get; set; } = 7;
    public int UpdateIntervalMs { get; set; } = 30;

    /// <summary>PoE2-style: the idle character turns to face the cursor (client-side only).</summary>
    public bool FaceCursor { get; set; } = true;
    /// <summary>In WASD mode the game's W skill-bar key is rebound to F (W is movement); back to W in Click to Move.</summary>
    public bool SkillKeyOnF { get; set; }
    /// <summary>Actions this mod moved from W to F, so only those go back.</summary>
    public List<int> SkillKeyMovedActions { get; set; } = new();
    /// <summary>Actions that held F and were swapped onto W, so they go back to F.</summary>
    public List<int> SkillKeyDisplacedActions { get; set; } = new();
    /// <summary>Turn rate in radians per second (24 ≈ a half-turn in 0.13 s).</summary>
    public double FacingTurnSpeed { get; set; } = 24.0;
    /// <summary>Turner layout learned on a build other than 3.29.3c (set automatically).</summary>
    public string? FacingTurnerBuild { get; set; }
    public long FacingTurnerVtableRva { get; set; }
    public int FacingTurnerOffset { get; set; }
}

/// <summary>
/// Mouse-free WASD movement for Path of Exile 3.29 (Lockstep and Predictive).
/// Sends standard client Move packets along the camera-projected WASD direction,
/// leaving the mouse cursor completely free to aim skills, hover items, and interact.
/// </summary>
public sealed class WasdClientMod : IClientMod
{
    const int VkW = 0x57;
    const int VkA = 0x41;
    const int VkS = 0x53;
    const int VkD = 0x44;
    const int VkF7 = 0x76;

    const ushort MoveSkillId = 0x2909;
    const ushort MoveFlags = 0x0408; // InitialPressFlag (0x0400) | AutoEquip (0x0008)

    const ushort OpcodePredictiveUse = 0x0025;
    const ushort OpcodeLockstepStart = 0x018e;
    const ushort OpcodeLockstepUseObj = 0x018f;
    const ushort OpcodeLockstepUpdate = 0x0192;
    const ushort OpcodeLockstepStop = 0x0195;
    const ushort OpcodeLockstepSkillStop = 0x0196;

    const float JacobianWorldDelta = 100f;
    const int PredictiveStepCells = 16;
    const int PredictiveRefreshDistSq = 8 * 8; // refresh before arriving (adapts to any move speed)
    const double PredictiveHoldIntervalSec = 0.16;
    const double DirectionChangeMinInterval = 0.0;
    const double SkillTapPauseSec = 0.05;
    const double MaxSkillHoldSec = 0.18;

    static readonly GamePanel[] BlockingPanels =
    [
        GamePanel.EscapeMenu,
        GamePanel.PassiveTree,
        GamePanel.AtlasPassiveTree,
        GamePanel.DeathScreen,
        GamePanel.NpcDialogue,
        GamePanel.Vendor,
        GamePanel.VendorBuy,
        GamePanel.VendorSell,
        GamePanel.Stash,
        GamePanel.GuildStash,
        GamePanel.TradeStash,
        GamePanel.MapStash,
        GamePanel.BlightStash,
        GamePanel.PlayerTrade,
        GamePanel.TradeMarket,
        GamePanel.CurrencyExchange,
        GamePanel.CraftingBench,
        GamePanel.DynamicCraftingBench,
        GamePanel.MapDevice,
        GamePanel.Cosmetics,
    ];

    IClientContext? _ctx;
    NativePacketSender? _sender;
    WasdSettings _settings = new();

    bool _wDown, _aDown, _sDown, _dDown;
    SkillKeySwap? _skillKeys;
    bool? _skillKeysOnF;
    // Set when the Mod Configuration Menu (or anything else) changes the settings file; applied on the next frame.
    volatile bool _settingsChanged;
    bool _facingFailed;
    bool _wSuppressed, _aSuppressed, _sSuppressed, _dSuppressed;
    bool _lmbSuppressed;
    bool _canCancelDoubleClick;
    double _sinceSuppressedLmb = 10.0;

    bool _isMoving;
    bool _needFreshLockstepStart = true;
    bool? _observedClientLockstep;
    bool _sendingOwnPacket;
    bool _skillHeld;
    double _skillHeldElapsed;
    double _skillPauseRemaining;

    int _lastDirX, _lastDirY;
    int _lastGridDx, _lastGridDy;
    int _predTargetX, _predTargetY;
    bool _hasPredTarget;
    ushort _predictiveSeq;
    double _sinceLastSend;

    // Options > Input overlay dropdown (read-only observation of InputPanel* + LECE ImGui Overlay).
    // Never mutates native PoE UI controls, preventing 3.29.3c UI-control crashes while giving
    // crisp always-visible white text, PoE hover styling, and left icons on all 3 options.
    const OverlayWindowFlags DropdownWindowFlags =
        OverlayWindowFlags.NoNavInputs
        | OverlayWindowFlags.NoNavFocus
        | OverlayWindowFlags.NoFocusOnAppearing
        | OverlayWindowFlags.NoTitleBar
        | OverlayWindowFlags.NoResize
        | OverlayWindowFlags.NoMove
        | OverlayWindowFlags.NoCollapse
        | OverlayWindowFlags.NoScrollbar
        | OverlayWindowFlags.NoSavedSettings
        | OverlayWindowFlags.NoBackground;

    static readonly uint ColBg = OverlayColors.Rgba(8, 8, 8, 250);
    static readonly uint ColBorder = OverlayColors.Rgba(158, 124, 76, 255);
    static readonly uint ColHover = OverlayColors.Rgba(142, 98, 52, 245);
    static readonly uint ColWhite = OverlayColors.Rgba(242, 238, 230, 255);
    static readonly uint ColGold = OverlayColors.Rgba(236, 198, 134, 255);
    static readonly uint ColDim = OverlayColors.Rgba(175, 165, 150, 255);
    static readonly uint ColArrowBg = OverlayColors.Rgba(120, 56, 20, 255);
    static readonly uint ColArrowRim = OverlayColors.Rgba(204, 156, 98, 255);

    IntPtr _pendingInputPanelPtr;
    int _pendingInputMethod = -1;   // dropdown pick, applied on the next game frame
    int _stockRescanIn;             // frames until the next search for the stock Input Method combo
    IUiControl? _inputPanel;
    IUiControl? _stockControl;
    IComboBox? _stockCombo;
    string _controllerLabelText = "Controller";
    bool _dropdownOpen;
    bool _texturesTried;
    OverlayTextureHandle _kbTex;
    OverlayTextureHandle _mouseTex;
    OverlayTextureHandle _padTex;

    // Cached 2x2 screen-space Jacobian of (WorldX, WorldY) -> (ScreenX, ScreenY) at player elevation.
    bool _hasBasis;
    double _jacA, _jacB, _jacC, _jacD, _jacDet;
    double _playerScreenX, _playerScreenY;
    bool _hasPlayerScreen;
    long _basisFrame = -1;

    // Per-frame caches: blocking-panel checks, the player snapshot and actor state are read once per frame
    // instead of on every key, mouse event and packet (the game state cannot change mid-frame in a way that matters).
    long _frame;
    long _canMoveFrame = -1;
    bool _canMoveCached;
    long _playerFrame = -1;
    WorldEntitySnapshot? _playerCached;
    long _actorFrame = -1;
    bool _actorExecuting, _actorMoving, _actorSkill;

    CursorFacing? _facing;

    public void Load(IClientContext context)
    {
        _ctx = context;
        _settings = LoadSettings(context);

        _sender = NativePacketSender.TryCreate(context.Addresses, context.Logger);
        if (_sender is null)
        {
            context.Logger.Warn("WASD Movement could not resolve network symbols for this client build; mod stays idle.");
            return;
        }

        var game = context.Game;
        _skillKeys = SkillKeySwap.TryCreate(context.Logger, context.Addresses.ImageBase);
        _facing = new CursorFacing(context.Logger, _settings, SaveSettings, context.Addresses.ImageBase, context.Addresses.BuildVersion);

        // The two toggles in settings.json show in the client's Mod Configuration Menu and apply live.
        Action onSettingsChanged = () => _settingsChanged = true;
        context.Settings.Changed += onSettingsChanged;
        context.TrackDisposable(new CallbackDisposable(() => context.Settings.Changed -= onSettingsChanged));

        // Register rebindable toggle keybind (default F7) in Options > Input.
        context.TrackDisposable(game.Input.Keybinds.Register(
            "wasd.toggle",
            "Toggle WASD Movement",
            KeyChord.FromKey(VkF7),
            ToggleEnabled,
            allowWhenTextInputFocused: false,
            suppressGameInput: true));

        // Low-level suppressible keyboard & mouse hooks on the game thread.
        context.TrackDisposable(game.Input.OnKey(OnKey, priority: -10, allowWhenTextInputFocused: false));
        context.TrackDisposable(game.Input.OnMouse(OnMouse, priority: -10, allowWhenTextInputFocused: false));

        // Observe player skill/move packets so:
        // 1) we confirm the client's own network mode (Lockstep vs Predictive) without relying on server 0x02b7, and
        // 2) kiting (casting a skill while holding WASD) pauses briefly for the cast then resumes smoothly.
        context.TrackDisposable(game.PacketObserver.ObserveClientPackets(OpcodeLockstepStart, OnClientSkillPacket));
        context.TrackDisposable(game.PacketObserver.ObserveClientPackets(OpcodeLockstepUseObj, OnClientSkillPacket));
        context.TrackDisposable(game.PacketObserver.ObserveClientPackets(OpcodeLockstepSkillStop, OnClientSkillStop));
        context.TrackDisposable(game.PacketObserver.ObserveClientPackets(OpcodePredictiveUse, OnClientPredictivePacket));

        game.Lifecycle.Frame += OnFrame;
        game.Lifecycle.AreaEntered += OnAreaEntered;
        game.Lifecycle.AreaLeft += OnAreaLeft;
        game.Lifecycle.Disconnected += OnDisconnected;

        context.TrackDisposable(new CallbackDisposable(() =>
        {
            game.Lifecycle.Frame -= OnFrame;
            game.Lifecycle.AreaEntered -= OnAreaEntered;
            game.Lifecycle.AreaLeft -= OnAreaLeft;
            game.Lifecycle.Disconnected -= OnDisconnected;
        }));

        // Register Overlay renderer for the Options > Input dropdown (zero native UI mutation).
        context.TrackDisposable(game.Overlay.RegisterRenderer(
            "wasd.input_dropdown",
            DrawInputDropdown,
            priority: 30,
            drawWhenHidden: true));

        // Capture Options > Input panel pointer directly when PoE builds the Input tab rows.
        try
        {
            context.TrackDisposable(context.Raw.InstallHookChain(
                "ui.input_panel_build_rows",
                HookPhase.Post,
                hc =>
                {
                    if (hc.Args.Length > 0 && hc.Args[0] != 0)
                        _pendingInputPanelPtr = unchecked((IntPtr)hc.Args[0]);
                }));
        }
        catch (Exception ex)
        {
            context.Logger.Warn($"Could not hook ui.input_panel_build_rows for Options > Input dropdown: {ex.Message}");
        }

        context.Logger.Info($"WASD Movement loaded (enabled={_settings.Enabled}, stepCells={_settings.StepCells}, toggle=F7).");
    }

    public void Unload()
    {
        DetachOptionsDropdown();
        StopMovementIfActive();
        ClearKeyStates();
        _facing?.Release();

        // Turning the mod off gives the skill-bar key back to W; the next load moves it to F again in WASD mode.
        if (_skillKeys is not null && _skillKeysOnF == true)
        {
            try
            {
                _skillKeys.Apply(false, _settings.SkillKeyMovedActions, _settings.SkillKeyDisplacedActions);
                SaveSettings();
            }
            catch (Exception ex)
            {
                _ctx?.Logger.Warn($"WASD: could not restore the skill key on unload: {ex.Message}");
            }
        }
        _skillKeys = null;
    }

    static WasdSettings LoadSettings(IClientContext context)
    {
        try
        {
            var loaded = context.Settings.Load<WasdSettings>();
            if (loaded is not null)
            {
                // Auto-migrate older configs (v0/v1/v2 with 24-cell lookahead) to snappy v3 tuning (7 cells / 30ms).
                if (loaded.Version < 3)
                {
                    loaded.Version = 3;
                    loaded.StepCells = 7;
                    loaded.UpdateIntervalMs = 30;
                    try { context.Settings.Save(loaded); } catch { }
                }
                loaded.StepCells = Math.Clamp(loaded.StepCells, 5, 30);
                loaded.UpdateIntervalMs = Math.Clamp(loaded.UpdateIntervalMs, 16, 120);
                return loaded;
            }
        }
        catch
        {
            // Fall back to defaults if settings file does not exist yet.
        }
        return new WasdSettings { Version = 3, Enabled = true, StepCells = 7, UpdateIntervalMs = 30 };
    }

    void SaveSettings()
    {
        try
        {
            _ctx?.Settings.Save(_settings);
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"Failed to save WASD settings: {ex.Message}");
        }
    }

    void ToggleEnabled()
    {
        _settings.Enabled = !_settings.Enabled;
        SaveSettings();

        if (!_settings.Enabled)
        {
            StopMovementIfActive();
            ClearKeyStates();
        }

        var stateText = _settings.Enabled ? "Enabled" : "Disabled";
        _ctx?.Game.Toasts.Show(
            "WASD Movement",
            _settings.Enabled ? "Enabled (press F7 to toggle)" : "Disabled (press F7 to toggle)",
            _settings.Enabled ? ToastSeverity.Success : ToastSeverity.Info,
            TimeSpan.FromSeconds(2));
        _ctx?.Logger.Info($"WASD Movement toggled: {stateText}");
    }

    void OnAreaEntered(AreaEventArgs _) => ResetAreaState();

    void OnAreaLeft(string _) => ResetAreaState();

    void ResetAreaState()
    {
        _isMoving = false;
        _needFreshLockstepStart = true;
        _observedClientLockstep = null;
        _skillHeld = false;
        _skillPauseRemaining = 0;
        _lastDirX = 0;
        _lastDirY = 0;
        _hasBasis = false;
        _hasPredTarget = false;
        InvalidateFrameCaches();
        _facing?.Reset();
        DetachOptionsDropdown();
        ClearKeyStates();
    }

    void InvalidateFrameCaches()
    {
        _canMoveFrame = _playerFrame = _actorFrame = _basisFrame = -1;
        _playerCached = null;
        _hasPlayerScreen = false;
    }

    void OnDisconnected(string? _)
    {
        _isMoving = false;
        _needFreshLockstepStart = true;
        _observedClientLockstep = null;
        _skillHeld = false;
        _skillPauseRemaining = 0;
        _hasPredTarget = false;
        InvalidateFrameCaches();
        _facing?.Reset();
        DetachOptionsDropdown();
        ClearKeyStates();
    }

    void OnClientSkillPacket(ObservedPacketEventArgs e)
    {
        if (_sendingOwnPacket) return;
        _observedClientLockstep = true;
        if (!_settings.Enabled) return;
        var span = e.Payload.Span;
        // 0x018e: [0..1] op, [2..5] dx, [6..9] dy, [10..11] skillId
        // 0x018f: [0..1] op, [2..5] objId, [6..7] skillId
        ushort skillId = 0;
        if (e.Opcode == OpcodeLockstepStart && span.Length >= 12)
            skillId = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(10, 2));
        else if (e.Opcode == OpcodeLockstepUseObj && span.Length >= 8)
            skillId = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(6, 2));

        if (skillId == MoveSkillId && _settings.Enabled && !_isMoving && _canCancelDoubleClick && _sinceSuppressedLmb < 0.5)
        {
            // A double-click (WM_LBUTTONDBLCLK) slipped past OnMouse and triggered click-to-move: cancel it once.
            _canCancelDoubleClick = false;
            SendLockstepStop();
            return;
        }

        if (skillId != 0 && skillId != MoveSkillId)
        {
            _needFreshLockstepStart = true;
            _skillHeld = true;
            _skillHeldElapsed = 0;
            _skillPauseRemaining = SkillTapPauseSec;
        }
    }

    void OnClientSkillStop(ObservedPacketEventArgs _)
    {
        if (_sendingOwnPacket || !_settings.Enabled) return;
        _skillHeld = false;
        _skillHeldElapsed = 0;
    }

    void OnClientPredictivePacket(ObservedPacketEventArgs e)
    {
        if (_sendingOwnPacket) return;
        _observedClientLockstep = false;
        if (!_settings.Enabled) return;
        var span = e.Payload.Span;
        if (span.Length >= 12)
        {
            ushort skillId = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(10, 2));
            if (skillId == MoveSkillId && _settings.Enabled && !_isMoving && _canCancelDoubleClick && _sinceSuppressedLmb < 0.5
                && _ctx?.Game.World.GetLocalPlayer() is { } p)
            {
                // Cancel a double-click ground move in Predictive mode ONCE (never loop on our own packet).
                _canCancelDoubleClick = false;
                SendPredictiveMove(Math.Max(0, p.GridX), Math.Max(0, p.GridY));
                return;
            }
            if (skillId != 0 && skillId != MoveSkillId)
                _skillPauseRemaining = SkillTapPauseSec;
        }
    }

    void OnKey(KeyEventArgs e)
    {
        if (!_settings.Enabled || _ctx is null) return;

        int vk = e.VirtualKey;
        if (vk is not (VkW or VkA or VkS or VkD)) return;

        if (!e.IsDown)
        {
            bool wasDown = IsWasdKeyDown(vk);
            SetKeyDown(vk, false);
            if (TakeSuppressed(vk))
                e.Handled = true;
            if (wasDown)
                StepMovement(_ctx.Game);
            return;
        }

        // Never hijack Ctrl+* or Alt+* shortcuts (e.g. Alt+D for Death Recap, Ctrl+W, etc.).
        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt)) != 0)
            return;

        if (!CanMoveNow(_ctx.Game))
            return;

        bool changed = !IsWasdKeyDown(vk);
        SetKeyDown(vk, true);
        SetSuppressed(vk, true);
        e.Handled = true;

        // Dispatch immediately on key press instead of waiting for the next frame (~16ms snappier).
        if (changed)
            StepMovement(_ctx.Game);
    }

    void OnMouse(MouseEventArgs e)
    {
        // When Click to Move is selected, never touch or suppress any mouse events.
        if (!_settings.Enabled || _ctx is null)
        {
            _lmbSuppressed = false;
            _canCancelDoubleClick = false;
            return;
        }

        // On RMB release, immediately resume WASD if keys are held (no waiting for next frame).
        if (e.Button == MouseButton.Right)
        {
            if (e.Kind == InputEventKind.Up)
                StepMovement(_ctx.Game);
            return;
        }

        if (e.Button != MouseButton.Left) return;

        if (e.Kind == InputEventKind.Up)
        {
            if (_lmbSuppressed)
            {
                _lmbSuppressed = false;
                e.Handled = true;
            }
            StepMovement(_ctx.Game);
            return;
        }

        if (e.Kind != InputEventKind.Down) return;

        var game = _ctx.Game;
        if (!CanMoveNow(game)) return;

        // Allow LMB clicks when holding/hovering an item, hovering any world object (loot, portal, NPC, chest, shrine, monster),
        // or hovering a UI widget (anything smaller than the full-screen HUD root).
        if (game.Hover.CursorItem is not null || game.Hover.HoveredItem is not null)
            return;

        if (game.World.GetHoveredWorldEntity() is not null)
            return;

        if (game.Hover.HoveredControl is { } hc && hc.NativeHandle != IntPtr.Zero)
        {
            var r = hc.Rect;
            bool isBackdrop = r.Width >= 1400f && r.Height >= 1100f;
            if (!isBackdrop && r.Width > 1f && r.Height > 1f)
                return;
        }

        // Empty ground click while in WASD mode: suppress click-to-move!
        _lmbSuppressed = true;
        _canCancelDoubleClick = true;
        _sinceSuppressedLmb = 0;
        e.Handled = true;
    }

    void OnFrame(float dt)
    {
        if (_ctx is null || _sender is null) return;
        var game = _ctx.Game;

        // Clamp delta in case of loading-screen stalls.
        double delta = dt is < 0 or > 0.25f ? 0.016 : dt;
        _frame++;
        _sinceLastSend += delta;
        _sinceSuppressedLmb += delta;
        if (_settingsChanged)
        {
            _settingsChanged = false;
            ApplyMenuSettings();
        }
        SyncSkillKey();

        if (_pendingInputPanelPtr != IntPtr.Zero)
        {
            IntPtr panelPtr = _pendingInputPanelPtr;
            _pendingInputPanelPtr = IntPtr.Zero;
            AttachToInputPanel(game, panelPtr);
        }
        else if (_stockControl is null)
            RescanForStockCombo(game);

        if (_pendingInputMethod >= 0)
        {
            int pick = _pendingInputMethod;
            _pendingInputMethod = -1;
            OnOptionsInputMethodChanged(pick);
        }

        // Completely dormant when Click to Move (or Controller) is active: zero polling, zero packets, zero interference.
        if (!_settings.Enabled)
        {
            if (_isMoving)
                StopMovementIfActive();
            return;
        }

        if (_skillPauseRemaining > 0)
            _skillPauseRemaining = Math.Max(0, _skillPauseRemaining - delta);

        if (_skillHeld)
        {
            _skillHeldElapsed += delta;
            if (_skillHeldElapsed >= MaxSkillHoldSec)
            {
                _skillHeld = false;
                _skillHeldElapsed = 0;
            }
        }

        // Cross-check physical key state so Alt+Tab or lost focus can never leave a key stuck.
        if (_wDown && !game.Input.IsKeyDown(VkW)) { _wDown = false; _wSuppressed = false; }
        if (_aDown && !game.Input.IsKeyDown(VkA)) { _aDown = false; _aSuppressed = false; }
        if (_sDown && !game.Input.IsKeyDown(VkS)) { _sDown = false; _sSuppressed = false; }
        if (_dDown && !game.Input.IsKeyDown(VkD)) { _dDown = false; _dSuppressed = false; }
        if (_lmbSuppressed && !game.Input.IsMouseButtonDown(MouseButton.Left)) _lmbSuppressed = false;

        StepMovement(game);
        UpdateFacing(game, delta);
    }

    void UpdateFacing(IGameServices game, double dt)
    {
        if (_facing is null || !_settings.FaceCursor || _facingFailed) return;
        if (!game.Screens.IsInGame || LocalPlayer(game) is not { } player) return;

        ReadActor(game, out bool executing, out bool actorMoving);
        bool walking = _isMoving || actorMoving || HasWasdInput();

        // The character faces the cursor standing and walking. Skills keep the facing the game gives them (they turn
        // the character toward their target as they fire), and so do clicks on loot, NPCs and portals.
        bool skill = IsExecutingNonMoveSkill(game) || _skillHeld || _skillPauseRemaining > 0
            || game.Input.IsMouseButtonDown(MouseButton.Right)
            || (game.Input.IsMouseButtonDown(MouseButton.Left) && !_lmbSuppressed);
        if (skill || !CanMoveNow(game) || !TryUpdateBasis(game, player) || !_hasPlayerScreen)
        {
            _facing.Release();
            return;
        }

        var mouse = game.Input.MousePosition;
        try
        {
            _facing.Apply(player, dt, walking, mouse.X, mouse.Y, _playerScreenX, _playerScreenY,
                _jacA, _jacB, _jacC, _jacD, _jacDet);
        }
        catch (Exception ex)
        {
            // Never let a cosmetic feature take the mod down: switch it off for this session.
            _facingFailed = true;
            _facing.Release();
            _ctx?.Logger.Warn($"Cursor facing disabled after an error: {ex.Message}");
        }
    }

    bool HasWasdInput() => _wDown || _aDown || _sDown || _dDown;

    WorldEntitySnapshot? LocalPlayer(IGameServices game)
    {
        if (_playerFrame != _frame)
        {
            _playerFrame = _frame;
            _playerCached = game.World.GetLocalPlayer();
        }
        return _playerCached;
    }

    void ReadActor(IGameServices game, out bool executing, out bool moving)
    {
        if (_actorFrame != _frame)
        {
            _actorFrame = _frame;
            _actorExecuting = _actorMoving = _actorSkill = false;
            try
            {
                if (LocalPlayer(game) is { } player
                    && game.Player.GetActorState(player.EntityId) is { } actor)
                {
                    _actorExecuting = actor.IsExecutingAction;
                    _actorMoving = actor.IsMoving;
                    // A real skill (not the walk) running or queued. Travel skills (dashes, leaps, charges) move the
                    // actor too, so "executing and not moving" alone misses them.
                    _actorSkill = (actor.IsExecutingAction && actor.CurrentSkillId is not (0 or MoveSkillId))
                        || actor.QueuedSkillId is not (0 or MoveSkillId);
                }
            }
            catch
            {
                // Actor state unavailable (area transition): treat as idle.
            }
        }
        executing = _actorExecuting;
        moving = _actorMoving;
    }

    void StepMovement(IGameServices game)
    {
        if (!_settings.Enabled || !CanMoveNow(game))
        {
            StopMovementIfActive();
            if (!_settings.Enabled || !game.Screens.IsInGame)
                ClearKeyStates();
            return;
        }

        int dirX = (_dDown ? 1 : 0) - (_aDown ? 1 : 0);
        int dirY = (_sDown ? 1 : 0) - (_wDown ? 1 : 0);

        // No WASD keys held (or opposing keys cancel out): stop cleanly once.
        if (dirX == 0 && dirY == 0)
        {
            StopMovementIfActive();
            return;
        }

        // Yield while the player is clicking/holding LMB (loot/portals/NPCs, unless suppressed) or RMB (aimed skills),
        // or while any non-Move skill (Leap Slam, attacks, spells, channels) is actively executing on the actor.
        // Once the skill finishes/lands, WASD immediately resumes from the new position.
        if ((game.Input.IsMouseButtonDown(MouseButton.Left) && !_lmbSuppressed)
            || game.Input.IsMouseButtonDown(MouseButton.Right)
            || _skillHeld
            || _skillPauseRemaining > 0
            || IsExecutingNonMoveSkill(game))
        {
            _needFreshLockstepStart = true;
            return;
        }

        bool isLockstep = IsLockstepActive();
        bool directionChanged = dirX != _lastDirX || dirY != _lastDirY;

        // In Predictive mode, also refresh early if the player is getting close to the current target
        // (adapts automatically to high movement speed / Quicksilver flasks without brief pauses).
        bool predNearTarget = false;
        if (!isLockstep && _isMoving && _hasPredTarget && _sinceLastSend >= 0.08
            && LocalPlayer(game) is { } lp)
        {
            long rdx = _predTargetX - lp.GridX;
            long rdy = _predTargetY - lp.GridY;
            predNearTarget = (rdx * rdx + rdy * rdy) <= PredictiveRefreshDistSq;
        }

        double holdInterval = isLockstep
            ? _settings.UpdateIntervalMs / 1000.0
            : PredictiveHoldIntervalSec;
        double minInterval = (directionChanged || predNearTarget)
            ? DirectionChangeMinInterval
            : holdInterval;

        if (_isMoving && !_needFreshLockstepStart && _sinceLastSend < minInterval)
            return;

        int stepCells = isLockstep ? Math.Clamp(_settings.StepCells, 5, 30) : PredictiveStepCells;
        if (!TryComputeGridOffset(game, dirX, dirY, stepCells, out int playerGridX, out int playerGridY, out int dx, out int dy))
            return;

        bool sent;
        if (isLockstep)
        {
            // On direction change, send a fresh 0x018e Start so Lockstep immediately re-orders the new heading
            // on the very next 33ms tick instead of waiting for the previous walk to finish.
            if (!_isMoving || _needFreshLockstepStart || directionChanged)
            {
                sent = SendLockstepStart(dx, dy);
                if (sent) _needFreshLockstepStart = false;
            }
            else
            {
                sent = SendLockstepUpdate(dx, dy);
            }
        }
        else
        {
            int targetX = Math.Max(0, playerGridX + dx);
            int targetY = Math.Max(0, playerGridY + dy);
            sent = SendPredictiveMove(targetX, targetY);
            if (sent)
            {
                _predTargetX = targetX;
                _predTargetY = targetY;
                _hasPredTarget = true;
            }
        }

        if (sent)
        {
            _isMoving = true;
            _needFreshLockstepStart = false;
            _lastDirX = dirX;
            _lastDirY = dirY;
            _lastGridDx = dx;
            _lastGridDy = dy;
            _sinceLastSend = 0;
        }
    }

    void StopMovementIfActive()
    {
        if (!_isMoving) return;
        int prevDx = _lastGridDx;
        int prevDy = _lastGridDy;
        _isMoving = false;
        _needFreshLockstepStart = true;
        _lastDirX = 0;
        _lastDirY = 0;
        _lastGridDx = 0;
        _lastGridDy = 0;
        _sinceLastSend = 0;

        if (_ctx is null || _sender is null) return;
        var game = _ctx.Game;
        if (!game.Lifecycle.IsConnected || !game.Screens.IsInGame) return;

        // Compute the exact minimum accepted Move brake vector (dx^2 + dy^2 >= 9 is the client's
        // Move admission threshold in 0x141949a20; a 0-cell target is rejected and lets the old walk coast).
        int stopDx = 0, stopDy = 0;
        double prevLen = Math.Sqrt(prevDx * prevDx + prevDy * prevDy);
        if (prevLen > 0.001)
        {
            // Prefer exact 3-cell cardinal or 3.16-cell (3,1) vector along travel direction.
            stopDx = (int)Math.Round(prevDx / prevLen * 3.0);
            stopDy = (int)Math.Round(prevDy / prevLen * 3.0);
            if (stopDx * stopDx + stopDy * stopDy < 9)
            {
                if (Math.Abs(prevDx) >= Math.Abs(prevDy))
                    stopDx = prevDx >= 0 ? 3 : -3;
                else
                    stopDy = prevDy >= 0 ? 3 : -3;
            }
        }

        if (IsLockstepActive())
        {
            // Send a fresh 3-cell 0x018e Start + immediate 0x0195 Stop so Lockstep replaces the in-flight walk
            // on the very next 33ms tick and stops right at your feet.
            if (stopDx != 0 || stopDy != 0)
                SendLockstepStart(stopDx, stopDy);
            SendLockstepStop();
        }
        else if (game.World.GetLocalPlayer() is { } player)
        {
            // In Predictive mode, client GridX can lag the server's Walk.Position by ~1 cell during fast movement.
            // Use 4 cells from client GridX (~3 cells from server Walk.Position) so dx^2 + dy^2 >= 9 is ALWAYS
            // satisfied and never rejected by the client's Move admission check.
            int predStopDx = 0, predStopDy = 0;
            if (prevLen > 0.001)
            {
                predStopDx = (int)Math.Round(prevDx / prevLen * 4.0);
                predStopDy = (int)Math.Round(prevDy / prevLen * 4.0);
            }
            _hasPredTarget = false;
            SendPredictiveMove(Math.Max(0, player.GridX + predStopDx), Math.Max(0, player.GridY + predStopDy));
        }
    }

    bool IsExecutingNonMoveSkill(IGameServices game)
    {
        ReadActor(game, out bool executing, out bool moving);
        return _actorSkill || (executing && !moving);
    }

    bool CanMoveNow(IGameServices game)
    {
        // Connection, screen and text focus can flip between frames, so they are checked every call (cheap reads);
        // the 20 blocking-panel lookups are the expensive part and are cached once per frame.
        if (!game.Lifecycle.IsConnected || !game.Screens.IsInGame) return false;
        if (game.Input.IsTextInputFocused) return false;

        if (_canMoveFrame != _frame)
        {
            _canMoveFrame = _frame;
            _canMoveCached = true;
            foreach (var panel in BlockingPanels)
            {
                if (game.Screens.IsPanelOpen(panel))
                {
                    _canMoveCached = false;
                    break;
                }
            }
        }

        return _canMoveCached;
    }

    bool IsLockstepActive()
    {
        if (_observedClientLockstep is bool observed)
            return observed;
        if (_sender is not null && _sender.TryReadNetworkMode(out byte mode))
            return mode == 2;
        return false;
    }

    bool TryComputeGridOffset(
        IGameServices game,
        int screenDirX,
        int screenDirY,
        int step,
        out int playerGridX,
        out int playerGridY,
        out int dx,
        out int dy)
    {
        playerGridX = 0;
        playerGridY = 0;
        dx = 0;
        dy = 0;

        // Movement reads a fresh snapshot: a key press between frames must start from where the player is now.
        var player = game.World.GetLocalPlayer();
        if (player is null) return false;

        playerGridX = player.GridX;
        playerGridY = player.GridY;

        double len = Math.Sqrt(screenDirX * screenDirX + screenDirY * screenDirY);
        if (len < 0.001) return false;
        double ux = screenDirX / len;
        double uy = screenDirY / len;

        if (!TryUpdateBasis(game, player)) return false;

        // Invert J: [a b; c d] * [wX; wY] = [ux; uy]
        double worldDx = (_jacD * ux - _jacB * uy) / _jacDet;
        double worldDy = (-_jacC * ux + _jacA * uy) / _jacDet;

        double rawLen = Math.Sqrt(worldDx * worldDx + worldDy * worldDy);
        if (rawLen < 1e-6) return false;

        dx = (int)Math.Round(worldDx / rawLen * step);
        dy = (int)Math.Round(worldDy / rawLen * step);
        return dx * dx + dy * dy >= 9;
    }

    // The exact 2x2 Jacobian of World (X, Y) -> Screen (sx, sy) at the player's own Z elevation, once per frame.
    // Unlike TryScreenToWorld (which raycasts against Z=0 and can jitter or flip on hills/stairs),
    // projecting 3 points at player.Position.Z is immune to terrain elevation and integer grid rounding.
    // The last good basis is kept when the camera cannot project (loading, off-screen).
    bool TryUpdateBasis(IGameServices game, WorldEntitySnapshot player)
    {
        if (_basisFrame == _frame) return _hasBasis;
        _basisFrame = _frame;
        _hasPlayerScreen = false;

        var pos = player.Position;
        if (game.Camera.TryWorldToScreen(pos.X, pos.Y, pos.Z, out float sx0, out float sy0)
            && game.Camera.TryWorldToScreen(pos.X + JacobianWorldDelta, pos.Y, pos.Z, out float sxX, out float syX)
            && game.Camera.TryWorldToScreen(pos.X, pos.Y + JacobianWorldDelta, pos.Z, out float sxY, out float syY))
        {
            _playerScreenX = sx0;
            _playerScreenY = sy0;
            _hasPlayerScreen = true;

            double a = sxX - sx0;
            double c = syX - sy0;
            double b = sxY - sx0;
            double d = syY - sy0;
            double det = a * d - b * c;
            if (Math.Abs(det) > 1e-2)
            {
                _jacA = a;
                _jacB = b;
                _jacC = c;
                _jacD = d;
                _jacDet = det;
                _hasBasis = true;
            }
        }

        return _hasBasis;
    }

    bool SendLockstepStart(int dx, int dy)
    {
        Span<byte> buf = stackalloc byte[15];
        BinaryPrimitives.WriteUInt16BigEndian(buf.Slice(0, 2), OpcodeLockstepStart);
        BinaryPrimitives.WriteInt32BigEndian(buf.Slice(2, 4), dx);
        BinaryPrimitives.WriteInt32BigEndian(buf.Slice(6, 4), dy);
        BinaryPrimitives.WriteUInt16BigEndian(buf.Slice(10, 2), MoveSkillId);
        BinaryPrimitives.WriteUInt16BigEndian(buf.Slice(12, 2), MoveFlags);
        buf[14] = 0;
        return SendRaw(buf);
    }

    bool SendLockstepUpdate(int dx, int dy)
    {
        Span<byte> buf = stackalloc byte[10];
        BinaryPrimitives.WriteUInt16BigEndian(buf.Slice(0, 2), OpcodeLockstepUpdate);
        BinaryPrimitives.WriteInt32BigEndian(buf.Slice(2, 4), dx);
        BinaryPrimitives.WriteInt32BigEndian(buf.Slice(6, 4), dy);
        return SendRaw(buf);
    }

    bool SendLockstepStop()
    {
        Span<byte> buf = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(buf.Slice(0, 2), OpcodeLockstepStop);
        return SendRaw(buf);
    }

    bool SendPredictiveMove(int targetX, int targetY)
    {
        // Use a negative i16 sequence (0x8000..0xFFFF) so when the Gateway echoes S->C 0x01ab,
        // the Predictive client's Actor handler (0x14219aa10) actually starts the Move action locally
        // instead of assuming the client already predicted it (sequence >= 0).
        _predictiveSeq = (ushort)((_predictiveSeq + 1) & 0x7FFF);
        ushort seq = (ushort)(0x8000 | (_predictiveSeq == 0 ? 1 : _predictiveSeq));

        Span<byte> buf = stackalloc byte[16];
        BinaryPrimitives.WriteUInt16BigEndian(buf.Slice(0, 2), OpcodePredictiveUse);
        BinaryPrimitives.WriteInt32BigEndian(buf.Slice(2, 4), targetX);
        BinaryPrimitives.WriteInt32BigEndian(buf.Slice(6, 4), targetY);
        BinaryPrimitives.WriteUInt16BigEndian(buf.Slice(10, 2), MoveSkillId);
        BinaryPrimitives.WriteUInt16BigEndian(buf.Slice(12, 2), seq);
        BinaryPrimitives.WriteUInt16BigEndian(buf.Slice(14, 2), MoveFlags);
        return SendRaw(buf);
    }

    bool SendRaw(ReadOnlySpan<byte> packet)
    {
        if (_sender is null) return false;
        _sendingOwnPacket = true;
        try
        {
            return _sender.TrySendInstancePacket(packet);
        }
        finally
        {
            _sendingOwnPacket = false;
        }
    }

    bool IsWasdKeyDown(int vk) => vk switch
    {
        VkW => _wDown,
        VkA => _aDown,
        VkS => _sDown,
        VkD => _dDown,
        _ => false,
    };

    void SetKeyDown(int vk, bool down)
    {
        switch (vk)
        {
            case VkW: _wDown = down; break;
            case VkA: _aDown = down; break;
            case VkS: _sDown = down; break;
            case VkD: _dDown = down; break;
        }
    }

    void SetSuppressed(int vk, bool value)
    {
        switch (vk)
        {
            case VkW: _wSuppressed = value; break;
            case VkA: _aSuppressed = value; break;
            case VkS: _sSuppressed = value; break;
            case VkD: _dSuppressed = value; break;
        }
    }

    bool TakeSuppressed(int vk)
    {
        bool was;
        switch (vk)
        {
            case VkW: was = _wSuppressed; _wSuppressed = false; return was;
            case VkA: was = _aSuppressed; _aSuppressed = false; return was;
            case VkS: was = _sSuppressed; _sSuppressed = false; return was;
            case VkD: was = _dSuppressed; _dSuppressed = false; return was;
            default: return false;
        }
    }

    /// <summary>
    /// Picks up the menu toggles from the settings file (game thread). Only the toggles are taken: the swap
    /// bookkeeping stays the in-memory copy, so a "Reset to defaults" in the menu can't lose which actions to put back.
    /// </summary>
    void ApplyMenuSettings()
    {
        if (_ctx is null) return;
        WasdSettings file;
        try { file = _ctx.Settings.Load<WasdSettings>(); }
        catch (Exception ex)
        {
            _ctx.Logger.Warn($"WASD: could not read changed settings: {ex.Message}");
            return;
        }

        if (file.FaceCursor != _settings.FaceCursor)
        {
            _settings.FaceCursor = file.FaceCursor;
            if (!file.FaceCursor) _facing?.Release();
            _ctx.Logger.Info($"WASD: cursor facing {(file.FaceCursor ? "on" : "off")}.");
        }
        if (file.SkillKeyOnF != _settings.SkillKeyOnF)
        {
            _settings.SkillKeyOnF = file.SkillKeyOnF;
            _ctx.Logger.Info($"WASD: skill key on F {(file.SkillKeyOnF ? "on" : "off")}.");
        }

        // A reset wipes the bookkeeping from the file; write the in-memory copy back (this raises Changed once more,
        // which then finds nothing to do).
        if (!file.SkillKeyMovedActions.SequenceEqual(_settings.SkillKeyMovedActions)
            || !file.SkillKeyDisplacedActions.SequenceEqual(_settings.SkillKeyDisplacedActions)
            || file.Enabled != _settings.Enabled)
            SaveSettings();
    }

    /// <summary>Keeps the game's skill-bar key off W while WASD is on (game thread).</summary>
    void SyncSkillKey()
    {
        if (_skillKeys is null) return;
        bool wantF = _settings.Enabled && _settings.SkillKeyOnF;
        if (_skillKeysOnF == wantF) return;
        _skillKeysOnF = wantF;
        try
        {
            string before = string.Join(",", _settings.SkillKeyMovedActions) + "|" + string.Join(",", _settings.SkillKeyDisplacedActions);
            string? problem = _skillKeys.Apply(wantF, _settings.SkillKeyMovedActions, _settings.SkillKeyDisplacedActions);
            if (before != string.Join(",", _settings.SkillKeyMovedActions) + "|" + string.Join(",", _settings.SkillKeyDisplacedActions))
                SaveSettings();
            if (problem is not null)
            {
                _ctx?.Logger.Warn("WASD: " + problem);
                _ctx?.Game.Toasts.Show("WASD Movement", problem, ToastSeverity.Warning, TimeSpan.FromSeconds(4));
            }
        }
        catch (Exception ex)
        {
            _skillKeys = null;
            _ctx?.Logger.Warn($"WASD: skill key swap failed and is off for this session: {ex.Message}");
        }
    }

    void ClearKeyStates()
    {
        _wDown = _aDown = _sDown = _dDown = false;
        _wSuppressed = _aSuppressed = _sSuppressed = _dSuppressed = false;
        _lmbSuppressed = false;
    }

    void AttachToInputPanel(IGameServices game, IntPtr panelPtr)
    {
        try
        {
            var panel = game.Ui.WrapControl(panelPtr);
            if (panel is null) return;

            var searchRoots = new List<IUiControl> { panel };
            if (panel.Parent is { } panelParent)
                searchRoots.Add(panelParent);

            IUiControl? stock = null;
            foreach (var root in searchRoots)
            {
                stock = FindInputMethodInSubtree(root);
                if (stock is not null) break;
            }

            if (stock is null) return;
            BindStockCombo(panel, stock);
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"AttachToInputPanel failed: {ex.Message}");
        }
    }

    /// <summary>
    /// The row-build hook only fires when the game (re)builds the Input tab; returning to a tab it already built
    /// fires nothing. So while Options can be open and nothing is bound, look for the visible stock combo directly
    /// (visible branches only, every 6 frames).
    /// </summary>
    void RescanForStockCombo(IGameServices game)
    {
        if (--_stockRescanIn > 0) return;
        _stockRescanIn = 6;
        try
        {
            if (game.Screens.IsInGame && !game.Screens.IsPanelOpen(GamePanel.EscapeMenu)) return;
            if (game.Ui.GetRootControl() is not { } root) return;
            if (FindVisibleInputMethodCombo(root) is { } stock)
                BindStockCombo(stock.Parent ?? stock, stock);
        }
        catch
        {
            // UI tree mid-rebuild: try again shortly.
        }
    }

    static IUiControl? FindVisibleInputMethodCombo(IUiControl root)
    {
        var stack = new Stack<IUiControl>(128);
        stack.Push(root);
        int visited = 0;
        while (stack.Count > 0 && visited < 4000)
        {
            var ctrl = stack.Pop();
            visited++;
            if (!ctrl.Visible) continue;
            if (ctrl is IComboBox cb)
            {
                foreach (var t in cb.Items)
                {
                    if (t is not null && (t.Contains("Keyboard", StringComparison.OrdinalIgnoreCase)
                        || t.Contains("Controller", StringComparison.OrdinalIgnoreCase)))
                        return cb;
                }
            }
            var children = ctrl.Children;
            for (int i = children.Count - 1; i >= 0; i--)
                stack.Push(children[i]);
        }
        return null;
    }

    void BindStockCombo(IUiControl panel, IUiControl stock)
    {
        try
        {
            _inputPanel = panel;
            _stockControl = stock;
            _stockCombo = stock as IComboBox;
            _dropdownOpen = false;

            string controllerLabel = "Controller";
            if (_stockCombo is not null)
            {
                foreach (var item in _stockCombo.Items)
                {
                    if (item.Contains("Controller", StringComparison.OrdinalIgnoreCase))
                    {
                        controllerLabel = item;
                        break;
                    }
                }
            }
            _controllerLabelText = controllerLabel;

            var r = stock.Rect;
            _ctx?.Logger.Info($"Bound Overlay Input Method dropdown to stock rect=({r.X:0},{r.Y:0},{r.Width:0}x{r.Height:0}).");
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"AttachToInputPanel failed: {ex.Message}");
        }
    }

    static IUiControl? FindInputMethodInSubtree(IUiControl root)
    {
        var stack = new Stack<IUiControl>(64);
        stack.Push(root);
        int visited = 0;
        IUiControl? firstCombo = null;
        IUiControl? mouseKbLabel = null;

        while (stack.Count > 0 && visited < 600)
        {
            var ctrl = stack.Pop();
            visited++;

            if (ctrl is IComboBox cb)
            {
                if (firstCombo is null) firstCombo = cb;
                var items = cb.Items;
                for (int i = 0; i < items.Count; i++)
                {
                    var t = items[i] ?? "";
                    if (t.Contains("Keyboard", StringComparison.OrdinalIgnoreCase)
                        || t.Contains("Controller", StringComparison.OrdinalIgnoreCase))
                        return cb;
                }
            }

            var txt = ctrl.Text;
            if (mouseKbLabel is null && !string.IsNullOrEmpty(txt)
                && (txt.Contains("Mouse & Keyboard", StringComparison.OrdinalIgnoreCase)
                    || txt.Contains("Keyboard & Mouse", StringComparison.OrdinalIgnoreCase)
                    || txt.Contains("Controller", StringComparison.OrdinalIgnoreCase)))
            {
                mouseKbLabel = ctrl;
            }

            var children = ctrl.Children;
            for (int i = children.Count - 1; i >= 0; i--)
                stack.Push(children[i]);
        }

        if (firstCombo is not null)
            return firstCombo;

        if (mouseKbLabel is not null)
        {
            IUiControl? cur = mouseKbLabel;
            IUiControl? best = mouseKbLabel.Parent ?? mouseKbLabel;
            for (int depth = 0; depth < 5 && cur is not null; depth++)
            {
                if (cur is IComboBox) return cur;
                var r = cur.Rect;
                if (r.Width >= 150f && r.Width <= 800f && r.Height >= 24f && r.Height <= 110f)
                    best = cur;
                cur = cur.Parent;
            }
            return best;
        }

        return null;
    }

    void EnsureOverlayTextures(IGameServices game)
    {
        if (_texturesTried) return;
        _texturesTried = true;

        OverlayTextureHandle TryLoad(params string[] paths)
        {
            foreach (var p in paths)
            {
                try
                {
                    var tex = game.Overlay.LoadGameTexture(p);
                    if (tex.IsValid) return tex;
                }
                catch { }
            }
            return default;
        }

        _kbTex = TryLoad("Art/2DArt/UIImages/Common/KeyboardIcon.dds", "Art/2DArt/UIImages/Common/KeyboardIcon");
        _mouseTex = TryLoad("Art/2DItems/Effects/Cursors/HighContrastCursor.dds", "Art/2DArt/Cursors/Default.bmp");
        _padTex = TryLoad("Art/2DArt/UIImages/Common/GamepadIcon.dds", "Art/2DArt/UIImages/Common/GamepadIcon");
    }

    bool IsControlTreeVisible(IUiControl? ctrl)
    {
        if (ctrl is null) return false;
        try
        {
            var cur = ctrl;
            for (int i = 0; i < 12 && cur is not null; i++)
            {
                if (!cur.Visible) return false;
                cur = cur.Parent;
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    void DrawInputDropdown(IOverlayDraw ui)
    {
        if (_ctx is null || _stockControl is null || _inputPanel is null) return;
        var game = _ctx.Game;
        var st = ui.State;
        if (st.DisplayWidth <= 0 || st.DisplayHeight <= 0) return;

        // Only draw while the Options > Input tab and stock dropdown are actually visible on screen.
        // The moment Options closes or the user switches tabs, drop the native control references immediately
        // so we NEVER poll a freed Control* on subsequent frames (which causes VEH guard exceptions & stutter).
        if (!IsControlTreeVisible(_stockControl) || !IsControlTreeVisible(_inputPanel))
        {
            DetachOptionsDropdown();
            return;
        }

        UiRect stockRect;
        try
        {
            stockRect = _stockControl.Rect;
        }
        catch
        {
            DetachOptionsDropdown();
            return;
        }

        if (stockRect.Width < 50f || stockRect.Height < 16f)
            return;

        EnsureOverlayTextures(game);

        // Convert stockRect (1600-high virtual UI units) to overlay display pixels.
        float k = st.DisplayHeight / 1600f;
        float x = stockRect.X * k;
        float y = stockRect.Y * k;
        float w = stockRect.Width * k;
        float h = stockRect.Height * k;
        if (game.Camera.TryVirtualUiToClientPixels(stockRect.X, stockRect.Y, out float cx0, out float cy0)
            && game.Camera.TryVirtualUiToClientPixels(stockRect.X + stockRect.Width, stockRect.Y + stockRect.Height, out float cx1, out float cy1)
            && cx1 > cx0 + 20f && cy1 > cy0 + 10f)
        {
            x = cx0;
            y = cy0;
            w = cx1 - cx0;
            h = cy1 - cy0;
        }

        bool locked = game.Screens.IsInGame;
        if (locked)
            _dropdownOpen = false;

        float rowH = MathF.Max(34f * k, h * 0.78f);
        float totalH = _dropdownOpen ? h + rowH * 3f + 2f : h;
        float fontScale = Math.Clamp(st.DisplayHeight / 1080f, 0.85f, 2.2f) * 1.15f;

        int selectedIndex = _stockCombo is { SelectedIndex: 1 }
            ? 2
            : (_settings.Enabled ? 0 : 1);

        ui.SetNextWindowPos(x, y, OverlayCond.Always, 0f, 0f);
        ui.SetNextWindowSize(w, totalH, OverlayCond.Always);
        ui.PushStyleVar(OverlayStyleVar.WindowPadding, 0f, 0f);
        ui.PushStyleVar(OverlayStyleVar.WindowBorderSize, 0f);
        ui.PushStyleVar(OverlayStyleVar.ItemSpacing, 0f, 0f);
        ui.PushStyleColor(OverlayStyleColor.Button, 0x00000000u);
        ui.PushStyleColor(OverlayStyleColor.ButtonHovered, 0x00000000u);
        ui.PushStyleColor(OverlayStyleColor.ButtonActive, 0x00000000u);

        ui.BeginWindow("WASD Input Method###wasd_input_dropdown_win", DropdownWindowFlags);
        try
        {
            // Invisible hitboxes inside the window capture clicks so the underlying stock dropdown doesn't open.
            bool headerClicked = ui.Button("###wasd_hdr_btn", w, h);
            bool headerHovered = ui.IsItemHovered(OverlayHoveredFlags.None);

            int clickedRow = -1;
            int hoveredRow = -1;
            if (_dropdownOpen && !locked)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (ui.Button($"###wasd_row_btn_{i}", w, rowH))
                        clickedRow = i;
                    if (ui.IsItemHovered(OverlayHoveredFlags.None))
                        hoveredRow = i;
                }
            }

            // Draw the crisp PoE-styled dropdown visuals on top in the foreground layer.
            ui.BeginScreenDraw(OverlayDrawLayer.Foreground);
            try
            {
                uint hdrBg = locked
                    ? OverlayColors.Rgba(16, 16, 16, 245)
                    : (headerHovered ? OverlayColors.Rgba(26, 20, 14, 255) : ColBg);
                uint hdrBorder = locked ? OverlayColors.Rgba(96, 92, 86, 255) : ColBorder;
                uint hdrTextCol = locked ? ColDim : ColWhite;

                // Header box
                ui.DrawRect(x, y, x + w, y + h, hdrBg, true, 1f, 0f);
                ui.DrawRect(x, y, x + w, y + h, hdrBorder, false, 1.5f, 0f);

                string headerText = selectedIndex switch
                {
                    1 => "Click to Move",
                    2 => _controllerLabelText,
                    _ => "WASD",
                };
                DrawOptionIcon(ui, selectedIndex, x + 12f * k, y + (h - 28f * k) * 0.5f, 38f * k, 28f * k, dimmed: locked);
                ui.DrawText(x + 62f * k, y + (h - 22f * k) * 0.5f, hdrTextCol, headerText, fontScale);

                float badgeSize = MathF.Min(h - 14f * k, 32f * k);
                float ax = x + w - badgeSize - 10f * k;
                float ay = y + (h - badgeSize) * 0.5f;

                if (locked)
                {
                    // Locked in-game: dimmed padlock badge on the right (matches retail PoE locked Input Method).
                    ui.DrawRect(ax, ay, ax + badgeSize, ay + badgeSize, OverlayColors.Rgba(36, 36, 36, 255), true, 1f, 2f);
                    ui.DrawRect(ax, ay, ax + badgeSize, ay + badgeSize, OverlayColors.Rgba(104, 100, 94, 255), false, 1.2f, 2f);
                    float bw = badgeSize * 0.46f, bh = badgeSize * 0.36f;
                    float bx = ax + (badgeSize - bw) * 0.5f;
                    float by = ay + badgeSize * 0.46f;
                    ui.DrawRect(bx, by, bx + bw, by + bh, ColDim, true, 1f, 1.5f);
                    ui.DrawCircle(ax + badgeSize * 0.5f, by, bw * 0.34f, ColDim, false, 1.8f, 12);
                }
                else
                {
                    // Active dropdown arrow button on the right
                    ui.DrawRect(ax, ay, ax + badgeSize, ay + badgeSize, ColArrowBg, true, 1f, 2f);
                    ui.DrawRect(ax, ay, ax + badgeSize, ay + badgeSize, ColArrowRim, false, 1.5f, 2f);
                    float padA = badgeSize * 0.28f;
                    ui.DrawTriangle(
                        ax + padA, ay + badgeSize * 0.36f,
                        ax + badgeSize - padA, ay + badgeSize * 0.36f,
                        ax + badgeSize * 0.5f, ay + badgeSize * 0.72f,
                        ColGold, true, 1f);
                }

                // 3-row dropdown list (all 3 rows always visible before hovering)
                if (_dropdownOpen && !locked)
                {
                    float listTop = y + h;
                    float listBottom = listTop + rowH * 3f;
                    ui.DrawRect(x, listTop, x + w, listBottom, ColBg, true, 1f, 0f);

                    string[] labels = ["WASD", "Click to Move", _controllerLabelText];
                    for (int i = 0; i < 3; i++)
                    {
                        float ry = listTop + i * rowH;
                        bool isHovered = hoveredRow == i;
                        bool isSelected = selectedIndex == i;

                        if (isHovered)
                            ui.DrawRect(x + 1f, ry, x + w - 1f, ry + rowH, ColHover, true, 1f, 0f);
                        else if (isSelected)
                            ui.DrawRect(x + 1f, ry, x + w - 1f, ry + rowH, OverlayColors.Rgba(44, 32, 20, 235), true, 1f, 0f);

                        DrawOptionIcon(ui, i, x + 12f * k, ry + (rowH - 24f * k) * 0.5f, 34f * k, 24f * k, dimmed: false);
                        uint textCol = isHovered ? ColGold : ColWhite;
                        ui.DrawText(x + 58f * k, ry + (rowH - 20f * k) * 0.5f, textCol, labels[i], fontScale * 0.95f);
                    }

                    ui.DrawRect(x, listTop, x + w, listBottom, ColBorder, false, 1.5f, 0f);
                }
            }
            finally
            {
                ui.EndScreenDraw();
            }

            if (headerClicked)
            {
                if (locked)
                    game.Toasts.Show("Input Method", "Locked while in-game (change on Character Select)", ToastSeverity.Info, TimeSpan.FromSeconds(2.5));
                else
                    _dropdownOpen = !_dropdownOpen;
            }

            if (clickedRow >= 0)
            {
                _dropdownOpen = false;
                _pendingInputMethod = clickedRow;
            }
        }
        finally
        {
            ui.EndWindow();
            ui.PopStyleColor(3);
            ui.PopStyleVar(3);
        }
    }

    void DrawOptionIcon(IOverlayDraw ui, int optionIndex, float x, float y, float w, float h, bool dimmed)
    {
        var tex = optionIndex switch
        {
            1 => _mouseTex,
            2 => _padTex,
            _ => _kbTex,
        };

        if (tex.IsValid)
        {
            float drawW = optionIndex == 1 ? h : w;
            float drawX = optionIndex == 1 ? x + (w - drawW) * 0.5f : x;
            uint tint = dimmed ? OverlayColors.Rgba(160, 160, 160, 200) : 0xFFFFFFFFu;
            ui.DrawImage(tex, drawX, y, drawX + drawW, y + h, tint, 0f, 0f, 1f, 1f);
            return;
        }

        uint gold = dimmed ? ColDim : ColGold;
        uint white = dimmed ? ColDim : ColWhite;

        // Crisp native-styled vector icons when a texture isn't a standalone DDS.
        if (optionIndex == 0)
        {
            // Keyboard + tiny mouse silhouette (gold PoE style)
            float kbW = w * 0.68f;
            float kbH = h * 0.68f;
            float kbY = y + h * 0.24f;
            ui.DrawRect(x, kbY, x + kbW, kbY + kbH, OverlayColors.Rgba(48, 28, 16, 255), true, 1f, 2f);
            ui.DrawRect(x, kbY, x + kbW, kbY + kbH, gold, false, 1.5f, 2f);
            for (int r = 0; r < 2; r++)
            {
                float ky = kbY + kbH * (0.28f + r * 0.34f);
                for (int c = 0; c < 4; c++)
                {
                    float kx = x + kbW * (0.12f + c * 0.21f);
                    ui.DrawRect(kx, ky, kx + kbW * 0.14f, ky + kbH * 0.18f, gold, true, 1f, 0f);
                }
            }
            float mx = x + kbW + w * 0.08f;
            float mw = w * 0.24f;
            float mh = kbH * 0.95f;
            ui.DrawRect(mx, kbY, mx + mw, kbY + mh, OverlayColors.Rgba(48, 28, 16, 255), true, 1f, mw * 0.45f);
            ui.DrawRect(mx, kbY, mx + mw, kbY + mh, gold, false, 1.5f, mw * 0.45f);
            ui.DrawLine(mx + mw * 0.5f, kbY + 2f, mx + mw * 0.5f, kbY + mh * 0.42f, gold, 1.2f);
        }
        else if (optionIndex == 1)
        {
            // Computer mouse icon (white/gold PoE style)
            float mw = h * 0.72f;
            float mh = h * 0.92f;
            float mx = x + (w - mw) * 0.5f;
            float my = y + (h - mh) * 0.5f;
            ui.DrawRect(mx, my, mx + mw, my + mh, OverlayColors.Rgba(36, 30, 26, 255), true, 1f, mw * 0.46f);
            ui.DrawRect(mx, my, mx + mw, my + mh, white, false, 1.6f, mw * 0.46f);
            ui.DrawLine(mx + 1f, my + mh * 0.42f, mx + mw - 1f, my + mh * 0.42f, white, 1.2f);
            ui.DrawLine(mx + mw * 0.5f, my + 1f, mx + mw * 0.5f, my + mh * 0.42f, white, 1.2f);
            ui.DrawRect(mx + mw * 0.42f, my + mh * 0.14f, mx + mw * 0.58f, my + mh * 0.34f, gold, true, 1f, 1f);
        }
        else
        {
            // Gamepad / Controller icon (silver/white PoE style)
            float gw = w * 0.88f;
            float gh = h * 0.76f;
            float gx = x + (w - gw) * 0.5f;
            float gy = y + (h - gh) * 0.5f;
            uint padBody = dimmed ? OverlayColors.Rgba(130, 130, 134, 255) : OverlayColors.Rgba(215, 215, 220, 255);
            ui.DrawRect(gx, gy, gx + gw, gy + gh, padBody, true, 1f, gh * 0.42f);
            float dcx = gx + gw * 0.28f;
            float dcy = gy + gh * 0.5f;
            float arm = gh * 0.22f;
            ui.DrawLine(dcx - arm, dcy, dcx + arm, dcy, ColBg, 2f);
            ui.DrawLine(dcx, dcy - arm, dcx, dcy + arm, ColBg, 2f);
            float bcx = gx + gw * 0.72f;
            float r = MathF.Max(1.6f, gh * 0.09f);
            ui.DrawCircle(bcx - r * 1.8f, dcy, r, ColBg, true, 1f, 8);
            ui.DrawCircle(bcx + r * 1.8f, dcy, r, ColBg, true, 1f, 8);
            ui.DrawCircle(bcx, dcy - r * 1.8f, r, ColBg, true, 1f, 8);
            ui.DrawCircle(bcx, dcy + r * 1.8f, r, ColBg, true, 1f, 8);
        }
    }

    void OnOptionsInputMethodChanged(int index)
    {
        if (_ctx is not null && _ctx.Game.Screens.IsInGame)
        {
            _ctx.Game.Toasts.Show("Input Method", "Locked while in-game (change on Character Select)", ToastSeverity.Info, TimeSpan.FromSeconds(2.5));
            return;
        }

        switch (index)
        {
            case 0: // WASD
                _settings.Enabled = true;
                SaveSettings();
                TrySetStockComboIndex(0);
                _ctx?.Logger.Info("Input Method set to WASD.");
                _ctx?.Game.Toasts.Show("Input Method", "WASD enabled (click-to-move disabled)", ToastSeverity.Success, TimeSpan.FromSeconds(2));
                break;

            case 1: // Click to Move
                _settings.Enabled = false;
                SaveSettings();
                StopMovementIfActive();
                ClearKeyStates();
                TrySetStockComboIndex(0);
                _ctx?.Logger.Info("Input Method set to Click to Move.");
                _ctx?.Game.Toasts.Show("Input Method", "Click to Move enabled (WASD disabled)", ToastSeverity.Info, TimeSpan.FromSeconds(2));
                break;

            case 2: // Controller
                _settings.Enabled = false;
                SaveSettings();
                StopMovementIfActive();
                ClearKeyStates();
                if (!TrySetStockComboIndex(1))
                    _ctx?.Game.Toasts.Show("Input Method", "No controller detected (connect a controller first)", ToastSeverity.Warning, TimeSpan.FromSeconds(2.5));
                break;
        }
    }

    bool TrySetStockComboIndex(int targetIndex)
    {
        if (_stockCombo is null) return false;
        try
        {
            if (_stockCombo.SelectedIndex == targetIndex) return true;
            _stockCombo.SelectedIndex = targetIndex;
            bool ok = _stockCombo.SelectedIndex == targetIndex;
            // SetSelectedIndex (0x1418fc260) only stores the index and redraws the text; a real click also runs
            // OnSelectionChanged, which is what the game's Options code listens to (e.g. switching to Controller).
            if (ok) ok = FireStockSelectionChanged();
            _ctx?.Logger.Info($"Stock Input Method ComboBox -> {targetIndex} (result={_stockCombo.SelectedIndex}, ok={ok}).");
            return ok;
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"Failed to set stock Input Method ComboBox to {targetIndex}: {ex.Message}");
            return false;
        }
    }

    // 3.29.3c ComboBox::OnSelectionChanged (vtable slot 120, 0x1418fcc00) is
    //   FireSelectionEvent(cb + 0x425, &cb, cb + 0x4f8); then a tail call that pops the item list open.
    // Only the first part is wanted: the game's Options code listens to that event.
    const long ComboOnSelectionChangedRva = 0x18FCC00;
    const int ComboOnSelectionChangedSlot = 120;
    const long ComboFireSelectionEventRva = 0x1908FF0;
    static readonly byte[] ComboFireSelectionEventBytes = { 0x48, 0x89, 0x5C, 0x24, 0x10, 0x55, 0x56, 0x57, 0x41, 0x54, 0x41, 0x55 };

    unsafe bool FireStockSelectionChanged()
    {
        if (_stockControl is null || _ctx is null) return false;
        IntPtr cb = _stockControl.NativeHandle;
        if (cb == IntPtr.Zero) return false;
        IntPtr fn = ((IntPtr*)*(IntPtr*)cb)[ComboOnSelectionChangedSlot];
        IntPtr fire = _ctx.Addresses.ImageBase + (nint)ComboFireSelectionEventRva;
        if (fn != _ctx.Addresses.ImageBase + (nint)ComboOnSelectionChangedRva
            || !new ReadOnlySpan<byte>((void*)fire, ComboFireSelectionEventBytes.Length).SequenceEqual(ComboFireSelectionEventBytes))
        {
            _ctx.Logger.Warn($"Stock Input Method combo: unexpected selection handler 0x{fn.ToInt64():X}; not firing it.");
            return false;
        }
        IntPtr self = cb;
        ((delegate* unmanaged<IntPtr, IntPtr*, IntPtr, void>)fire)(cb + 0x425, &self, cb + 0x4F8);
        return true;
    }

    void DetachOptionsDropdown()
    {
        _dropdownOpen = false;
        _inputPanel = null;
        _stockCombo = null;
        _stockControl = null;
    }

    sealed class CallbackDisposable(Action onDispose) : IDisposable
    {
        Action? _onDispose = onDispose;
        public void Dispose() => Interlocked.Exchange(ref _onDispose, null)?.Invoke();
    }
}

/// <summary>
/// Thread-safe, SRW-locked native socket writer for the active InstanceClient.
/// Mirrors the client's own InstanceClient::Send locking protocol (socket+0x240, +0x242, +0x248).
/// </summary>
internal sealed unsafe class NativePacketSender
{
    const uint InstanceStateOffset = 0xc3a0;
    const uint InstanceStateInArea = 3;
    const uint WorldNetworkModeOffset = 0x984;

    readonly IntPtr _appGlobalAddr;
    readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, ulong, IntPtr> _socketWrite;
    readonly delegate* unmanaged[Stdcall]<IntPtr, uint, byte, void> _socketFlush;

    readonly uint _appInstanceClientOffset;
    readonly uint _instanceSocketOffset;
    readonly uint _instanceWorldOffset;
    readonly uint _socketWriteInProgressOffset;
    readonly uint _socketThreadedFlagOffset;
    readonly uint _socketSrwLockOffset;

    NativePacketSender(
        IntPtr appGlobalAddr,
        IntPtr socketWriteAddr,
        IntPtr socketFlushAddr,
        uint appInstanceClientOffset,
        uint instanceSocketOffset,
        uint instanceWorldOffset,
        uint socketWriteInProgressOffset,
        uint socketThreadedFlagOffset,
        uint socketSrwLockOffset)
    {
        _appGlobalAddr = appGlobalAddr;
        _socketWrite = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, ulong, IntPtr>)socketWriteAddr;
        _socketFlush = (delegate* unmanaged[Stdcall]<IntPtr, uint, byte, void>)socketFlushAddr;
        _appInstanceClientOffset = appInstanceClientOffset;
        _instanceSocketOffset = instanceSocketOffset;
        _instanceWorldOffset = instanceWorldOffset;
        _socketWriteInProgressOffset = socketWriteInProgressOffset;
        _socketThreadedFlagOffset = socketThreadedFlagOffset;
        _socketSrwLockOffset = socketSrwLockOffset;
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    static extern void AcquireSRWLockExclusive(IntPtr srwLock);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    static extern void ReleaseSRWLockExclusive(IntPtr srwLock);

    public static NativePacketSender? TryCreate(IAddressLibrary addresses, IModLogger logger)
    {
        IntPtr appGlobal = IntPtr.Zero;
        if (addresses.TryResolveAddress("network.app_global_ref", out IntPtr appRef) && appRef != IntPtr.Zero)
        {
            // mov rax, [rip + disp32] (48 8b 05 xx xx xx xx)
            byte* p = (byte*)appRef;
            if (p[0] == 0x48 && p[1] == 0x8B && p[2] == 0x05)
            {
                int disp = *(int*)(p + 3);
                appGlobal = IntPtr.Add(appRef, 7 + disp);
            }
        }

        if (appGlobal == IntPtr.Zero && !addresses.TryResolveAddress("network.app_global", out appGlobal))
        {
            logger.Warn("Failed to resolve network.app_global.");
            return null;
        }

        if (!addresses.TryResolveAddress("network.socket_write", out IntPtr socketWrite) || socketWrite == IntPtr.Zero)
        {
            logger.Warn("Failed to resolve network.socket_write.");
            return null;
        }

        if (!addresses.TryResolveAddress("network.socket_flush", out IntPtr socketFlush) || socketFlush == IntPtr.Zero)
        {
            logger.Warn("Failed to resolve network.socket_flush.");
            return null;
        }

        uint GetOff(string key, uint fallback) =>
            addresses.TryGetOffset(key, out uint value) ? value : fallback;

        return new NativePacketSender(
            appGlobal,
            socketWrite,
            socketFlush,
            GetOff("network.app.instance_client", 0x348),
            GetOff("network.instance_client.socket", 0xc288),
            GetOff("network.instance_client.world", 0xc278),
            GetOff("network.socket.write_in_progress", 0x240),
            GetOff("network.socket.threaded_flag", 0x242),
            GetOff("network.socket.srw_lock", 0x248));
    }

    IntPtr GetActiveInstanceClient()
    {
        if (_appGlobalAddr == IntPtr.Zero) return IntPtr.Zero;
        IntPtr app = *(IntPtr*)_appGlobalAddr;
        if (app == IntPtr.Zero) return IntPtr.Zero;

        IntPtr inst = *(IntPtr*)IntPtr.Add(app, (int)_appInstanceClientOffset);
        if (inst == IntPtr.Zero) return IntPtr.Zero;

        uint state = *(uint*)IntPtr.Add(inst, (int)InstanceStateOffset);
        return state == InstanceStateInArea ? inst : IntPtr.Zero;
    }

    public bool TryReadNetworkMode(out byte mode)
    {
        mode = 0;
        IntPtr inst = GetActiveInstanceClient();
        if (inst == IntPtr.Zero) return false;

        IntPtr world = *(IntPtr*)IntPtr.Add(inst, (int)_instanceWorldOffset);
        if (world == IntPtr.Zero) return false;

        mode = *(byte*)IntPtr.Add(world, (int)WorldNetworkModeOffset);
        return mode <= 2;
    }

    public bool TrySendInstancePacket(ReadOnlySpan<byte> packet)
    {
        if (packet.IsEmpty) return false;

        IntPtr inst = GetActiveInstanceClient();
        if (inst == IntPtr.Zero) return false;

        IntPtr socket = *(IntPtr*)IntPtr.Add(inst, (int)_instanceSocketOffset);
        if (socket == IntPtr.Zero) return false;

        byte* writeInProgress = (byte*)IntPtr.Add(socket, (int)_socketWriteInProgressOffset);
        bool threaded = *(byte*)IntPtr.Add(socket, (int)_socketThreadedFlagOffset) != 0;
        IntPtr srwLock = IntPtr.Add(socket, (int)_socketSrwLockOffset);

        fixed (byte* dataPtr = packet)
        {
            *writeInProgress = 1;
            if (threaded) AcquireSRWLockExclusive(srwLock);
            try
            {
                _socketWrite(socket, (IntPtr)dataPtr, (ulong)packet.Length);
            }
            finally
            {
                if (threaded) ReleaseSRWLockExclusive(srwLock);
                *writeInProgress = 0;
            }
        }

        // Flush outside the SRW lock (SocketStream::Flush acquires it internally).
        _socketFlush(socket, 0, 0);
        return true;
    }
}
