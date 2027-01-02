using System.Text;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.BugReporter.Client;

/// <summary>
/// LECE client half of <c>bug-reporter</c>. Provides a toggleable PoE HUD menu entry, a configurable
/// quick-open keybind (default <c>F10</c>), an independent Dear ImGui bug report modal, and optional
/// local-only screenshot capture.
/// </summary>
public sealed class BugReporterClientMod : IClientMod
{
    const int DefaultKeybindVk = 0x79; // VK_F10
    const long RequestTimeoutMs = 20_000;
    const int MaxScreenshotNameLength = 64;
    const string HudSpriteNormal = "Art/2DArt/UIImages/InGame/HUDOptionsPanelNormal";
    const string HudSpriteHover = "Art/2DArt/UIImages/InGame/HUDOptionsPanelHover";
    const string HudSpritePressed = "Art/2DArt/UIImages/InGame/HUDOptionsPanelDown";

    static readonly HashSet<string> ReservedDeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    IClientContext? _ctx;
    BugReporterSettings _settings = new();
    string _settingsPath = "";
    string _screenshotsDir = "";
    int _unloading;
    int _activeAsyncOps;
    int _unloadCtsDisposed;
    CancellationTokenSource? _unloadCts;

    bool IsUnloading => Volatile.Read(ref _unloading) != 0;

    IHudMenuEntry? _hudMenuEntry;
    IDisposable? _keybindRegistration;

    // Modal state
    bool _isOpen;
    bool _requestFocusSummary;
    int _categoryIndex;
    string _summary = "";
    string _description = "";
    bool _clearInputsNextFrame;

    // Keybind capture state (uses 2-frame watermark so native overlay receives clear on cancel/close)
    bool _capturingKeybind;
    bool _sentCapturing;
    bool _captureTrackedOnce;
    ulong _captureAckFrame = 2;
    string? _keybindNotice;
    uint _keybindNoticeColor = OverlayColors.Muted;

    // Request & status state
    bool _inFlight;
    bool _inFlightSubmitNow;
    long _inFlightStartedMs;
    int _requestSeq;
    int _activeRequestId;
    int _statusSeq;
    byte[]? _pendingScreenshotPng;

    bool _hasStatus;
    bool _statusOk;
    string _statusMessage = "";
    string? _statusIssueUrl;
    string? _statusIssueLabel;
    string? _statusScreenshotPath;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _ctx = context;
        Volatile.Write(ref _unloading, 0);
        Volatile.Write(ref _activeAsyncOps, 0);
        Volatile.Write(ref _unloadCtsDisposed, 0);
        _unloadCts = new CancellationTokenSource();

        string dir = !string.IsNullOrWhiteSpace(context.ModDataDirectory)
            ? context.ModDataDirectory
            : context.ModDirectory;
        _settingsPath = Path.Combine(dir, BugReporterSettings.FileName);
        _screenshotsDir = Path.Combine(dir, "screenshots");
        _settings = BugReporterSettings.Load(_settingsPath, msg => context.Logger.Warn(msg));

        ApplyHudMenuRegistration(context);
        ApplyKeybindRegistration(context);

        IOverlayService ov = context.Game.Overlay;
        ov.HotkeyCaptured += OnHotkeyCaptured;
        ov.ShortcutPressed += OnShortcutPressed;
        context.TrackDisposable(ov.RegisterRenderer(
            BugReporterProtocol.RendererId,
            DrawFrame,
            priority: 50,
            drawWhenHidden: true));

        context.TrackDisposable(context.Net.OnGameThread<BugReportSubmitResponse>(
            OnSubmitResponse,
            BugReporterProtocol.SubmitResponseType));

        context.Game.Lifecycle.Disconnected += OnDisconnected;

        string kbState = _settings.KeybindEnabled ? CurrentKeybindLabel(context) : "disabled";
        context.Logger.Info(
            $"Advanced Bug Reporter client plugin loaded (HUD menu={_settings.ShowHudMenuButton}, keybind={kbState}).");
    }

    public void Unload()
    {
        if (Interlocked.Exchange(ref _unloading, 1) != 0)
            return;

        // IOverlayService exposes no out-of-frame SetHotkeyCapture(false) API (only IOverlayDraw during render);
        // clear local capture state so no further capture events are processed on unload.
        _capturingKeybind = false;
        _sentCapturing = false;
        _isOpen = false;
        _inFlight = false;
        _activeRequestId = 0;
        ++_requestSeq;
        _pendingScreenshotPng = null;

        if (_ctx is { } ctx)
        {
            ctx.Game.Overlay.HotkeyCaptured -= OnHotkeyCaptured;
            ctx.Game.Overlay.ShortcutPressed -= OnShortcutPressed;
            ctx.Game.Lifecycle.Disconnected -= OnDisconnected;
        }

        DisposeHudMenuEntry();
        DisposeKeybindRegistration();

        CancellationTokenSource? cts = Volatile.Read(ref _unloadCts);
        if (cts is not null)
        {
            try { cts.Cancel(); }
            catch (ObjectDisposedException) { }
        }

        TryDisposeUnloadCtsIfIdle();
        _ctx = null;
    }

    bool TryEnterAsyncOp(out CancellationToken ct)
    {
        Interlocked.Increment(ref _activeAsyncOps);
        if (IsUnloading || Volatile.Read(ref _unloadCts) is not { } cts)
        {
            ExitAsyncOp();
            ct = default;
            return false;
        }

        ct = cts.Token;
        return true;
    }

    void ExitAsyncOp()
    {
        if (Interlocked.Decrement(ref _activeAsyncOps) == 0 && IsUnloading)
            TryDisposeUnloadCtsIfIdle();
    }

    void TryDisposeUnloadCtsIfIdle()
    {
        if (IsUnloading
            && Volatile.Read(ref _activeAsyncOps) == 0
            && Interlocked.Exchange(ref _unloadCtsDisposed, 1) == 0)
        {
            CancellationTokenSource? cts = Interlocked.Exchange(ref _unloadCts, null);
            cts?.Dispose();
        }
    }

    void OnGameThread(Action action)
    {
        if (IsUnloading || _ctx is not { } ctx) return;
        if (ctx.Scheduler.IsOnGameThread) action();
        else ctx.Scheduler.RunOnGameThread(() => { if (!IsUnloading) action(); });
    }

    void OnDisconnected(string? _)
    {
        OnGameThread(() =>
        {
            _inFlight = false;
            _activeRequestId = 0;
            ++_requestSeq;
            _pendingScreenshotPng = null;
            _capturingKeybind = false;
        });
    }

    void ApplyHudMenuRegistration(IClientContext ctx)
    {
        if (_settings.ShowHudMenuButton)
        {
            if (_hudMenuEntry is not null) return;
            try
            {
                _hudMenuEntry = ctx.Game.Screens.RegisterHudMenuEntry(
                    BugReporterProtocol.HudMenuEntryId,
                    "Submit Bug",
                    HudSpriteNormal,
                    () => OnGameThread(() => OpenModal()),
                    hoverSprite: HudSpriteHover,
                    pressedSprite: HudSpritePressed);
            }
            catch (NotSupportedException ex)
            {
                ctx.Logger.Warn($"HUD menu entry registration is not supported by this host: {ex.Message}");
            }
            catch (Exception ex)
            {
                ctx.Logger.Warn($"Failed to register HUD menu entry: {ex.Message}");
            }
        }
        else
        {
            DisposeHudMenuEntry();
        }
    }

    void DisposeHudMenuEntry()
    {
        try { _hudMenuEntry?.Dispose(); }
        catch { /* best effort on unload/toggle */ }
        _hudMenuEntry = null;
    }

    void ApplyKeybindRegistration(IClientContext ctx)
    {
        if (_settings.KeybindEnabled)
        {
            if (_keybindRegistration is not null) return;
            _keybindRegistration = ctx.Game.Input.Keybinds.Register(
                BugReporterProtocol.OpenKeybindId,
                "Open Bug Reporter",
                KeyChord.FromKey(DefaultKeybindVk),
                OnKeybindTriggered,
                allowWhenTextInputFocused: false,
                suppressGameInput: true);
        }
        else
        {
            _capturingKeybind = false;
            DisposeKeybindRegistration();
        }
    }

    void DisposeKeybindRegistration()
    {
        try { _keybindRegistration?.Dispose(); }
        catch { /* best effort on unload/toggle */ }
        _keybindRegistration = null;
    }

    void OnKeybindTriggered()
    {
        if (IsUnloading || !_settings.KeybindEnabled || _capturingKeybind)
            return;

        OnGameThread(() =>
        {
            if (_isOpen)
                CloseModal();
            else
                OpenModal();
        });
    }

    void OpenModal()
    {
        if (IsUnloading) return;
        _isOpen = true;
        _requestFocusSummary = true;
    }

    void CloseModal()
    {
        _isOpen = false;
        _capturingKeybind = false;
    }

    void OnShortcutPressed(OverlayShortcut shortcut)
    {
        if (IsUnloading || !_isOpen) return;
        if (shortcut == OverlayShortcut.Escape)
        {
            if (_capturingKeybind)
            {
                _capturingKeybind = false;
                _keybindNotice = "Keybind capture canceled.";
                _keybindNoticeColor = OverlayColors.Muted;
            }
            else
            {
                CloseModal();
            }
        }
    }

    void OnHotkeyCaptured(ushort vk)
    {
        if (IsUnloading || !_capturingKeybind || _ctx is not { } ctx) return;

        if (vk == 0x1B) // VK_ESCAPE cancels capture
        {
            _capturingKeybind = false;
            _keybindNotice = "Keybind capture canceled.";
            _keybindNoticeColor = OverlayColors.Muted;
            return;
        }

        bool isBareModifier = vk is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C or (>= 0xA0 and <= 0xA5);
        if (isBareModifier || vk is 0x2D or 0x24) // ignore bare modifiers, Insert (overlay toggle), Home (snapshot)
            return;

        KeyModifiers modifiers = ctx.Game.Input.ActiveModifiers;
        KeyChord newChord = KeyChord.FromKey(vk, modifiers);

        if (_keybindRegistration is null && _settings.KeybindEnabled)
            ApplyKeybindRegistration(ctx);

        if (ctx.Game.Input.Keybinds.Rebind(
                BugReporterProtocol.OpenKeybindId,
                newChord,
                out IReadOnlyList<KeybindConflict> conflicts))
        {
            _capturingKeybind = false;
            if (conflicts.Count > 0)
            {
                _keybindNotice = $"Bound to {newChord} (conflicts with {conflicts[0].ConflictingKeybindId}).";
                _keybindNoticeColor = OverlayColors.Warn;
            }
            else
            {
                _keybindNotice = $"Bound quick-open keybind to {newChord}.";
                _keybindNoticeColor = OverlayColors.Ok;
            }
        }
        else
        {
            _capturingKeybind = false;
            _keybindNotice = "Failed to update keybind.";
            _keybindNoticeColor = OverlayColors.Bad;
        }
    }

    string CurrentKeybindLabel(IClientContext ctx)
    {
        KeyChord? chord = ctx.Game.Input.Keybinds.GetBinding(BugReporterProtocol.OpenKeybindId);
        if (chord is null || chord.Value.IsEmpty)
            return "None";
        return chord.Value.ToString();
    }

    void DrawFrame(IOverlayDraw ui)
    {
        if (IsUnloading || _ctx is not { } ctx) return;

        OverlayState st = ui.State;
        if (!_isOpen && _capturingKeybind)
            _capturingKeybind = false;

        // Track capture state across a 2-frame watermark so native overlay reliably clears SetHotkeyCapture(false).
        if (!_captureTrackedOnce || _sentCapturing != _capturingKeybind)
        {
            _captureTrackedOnce = true;
            _sentCapturing = _capturingKeybind;
            _captureAckFrame = st.RenderedFrames + 2;
        }

        if (_capturingKeybind || st.RenderedFrames < _captureAckFrame)
            ui.SetHotkeyCapture(_capturingKeybind);

        if (!_isOpen) return;

        // Guard against stalled requests so buttons never stay permanently disabled.
        if (_inFlight && Environment.TickCount64 - _inFlightStartedMs > RequestTimeoutMs)
        {
            _inFlight = false;
            _activeRequestId = 0;
            ++_requestSeq;
            _pendingScreenshotPng = null;
            SetErrorStatus(
                "Timed out waiting for server response. Make sure the server half of bug-reporter is loaded.");
        }

        DrawModal(ui, ctx, st);
    }

    void DrawModal(IOverlayDraw ui, IClientContext ctx, OverlayState st)
    {
        float scale = Math.Max(0.5f, ui.Scale);
        float dispW = st.DisplayWidth > 0 ? st.DisplayWidth : 1600f;
        float dispH = st.DisplayHeight > 0 ? st.DisplayHeight : 900f;
        float margin = 24f * scale;
        float maxW = Math.Max(420f, dispW - (margin * 2f));
        float maxH = Math.Max(360f, dispH - (margin * 2f));
        float initW = Math.Min(maxW, 560f * scale);
        float initH = Math.Min(maxH, 540f * scale);

        ui.SetNextWindowSizeConstraints(Math.Min(420f * scale, maxW), Math.Min(320f * scale, maxH), maxW, maxH);
        ui.SetNextWindowPos(dispW * 0.5f, dispH * 0.5f, OverlayCond.Appearing, pivotX: 0.5f, pivotY: 0.5f);
        ui.SetNextWindowSize(initW, initH, OverlayCond.FirstUseEver);
        ui.SetNextWindowBgAlpha(1.0f);

        bool open = _isOpen;
        bool visible = ui.BeginWindow(
            "Submit Bug Report###bug_reporter_modal",
            ref open,
            OverlayWindowFlags.NoCollapse);
        if (!open)
            CloseModal();

        if (visible && _isOpen)
        {
            bool forceSet = _clearInputsNextFrame;
            _clearInputsNextFrame = false;

            ui.TextDisabled("Captures your current server/area context into a draft or submits directly.");
            ui.Spacing();

            ui.BeginDisabled(_inFlight);

            // Category
            ui.Text("Category");
            ui.SetNextItemWidth(-1f);
            ui.Combo("##bug_category", ref _categoryIndex, BugReporterProtocol.Categories);
            _categoryIndex = Math.Clamp(_categoryIndex, 0, BugReporterProtocol.Categories.Length - 1);

            ui.Spacing();

            // Summary (required)
            ui.Text("Summary (required)");
            if (_requestFocusSummary)
            {
                ui.SetKeyboardFocusHere();
                _requestFocusSummary = false;
            }
            ui.SetNextItemWidth(-1f);
            ui.InputText(
                "##bug_summary",
                ref _summary,
                hint: "Short description of the issue...",
                maxLength: BugReporterProtocol.MaxSummaryLength,
                forceSetBuffer: forceSet);

            ui.Spacing();

            // Details / Steps to Reproduce (optional)
            ui.Text("Details / Steps to Reproduce (optional)");
            float detailsHeight = Math.Clamp(120f * scale, 80f, 220f * scale);
            ui.InputTextMultiline(
                "##bug_details",
                ref _description,
                width: -1f,
                height: detailsHeight,
                maxLength: BugReporterProtocol.MaxDescriptionLength,
                forceSetBuffer: forceSet);

            ui.Spacing();

            // Optional local-only screenshot toggle
            bool saveScreenshot = _settings.SaveLocalScreenshot;
            if (ui.Checkbox("Save local screenshot##bug_save_ss", ref saveScreenshot))
            {
                _settings.SaveLocalScreenshot = saveScreenshot;
                _settings.Save(_settingsPath, msg => ctx.Logger.Warn(msg));
            }
            ui.SameLine();
            ui.TextDisabled("(saved locally only, never uploaded)");

            ui.EndDisabled();

            ui.Spacing();
            ui.Separator();
            ui.Spacing();

            // Collapsible Mod Settings
            ui.BeginCollapsingHeader("Mod Settings##bug_mod_settings");
            DrawModSettings(ui, ctx);
            ui.EndCollapsingHeader();

            ui.Spacing();
            ui.Separator();
            ui.Spacing();

            // Action buttons
            ui.BeginDisabled(_inFlight);
            if (ui.Button("Save Draft##bug_save_draft", 130f * scale, 0f))
                BeginSubmit(ctx, submitNow: false);

            ui.SameLine();
            if (ui.Button("Submit Bug##bug_submit_now", 130f * scale, 0f))
                BeginSubmit(ctx, submitNow: true);

            ui.SameLine();
            if (ui.Button("Close##bug_close", 90f * scale, 0f))
                CloseModal();
            ui.EndDisabled();

            if (_inFlight)
            {
                ui.Spacing();
                string statusText = _inFlightSubmitNow
                    ? "Submitting bug report..."
                    : "Saving bug report draft...";
                ui.TextColored(OverlayColors.Accent, statusText);
            }
            else if (_hasStatus)
            {
                ui.Spacing();
                DrawStatusBanner(ui);
            }
        }

        ui.EndWindow();
    }

    void DrawModSettings(IOverlayDraw ui, IClientContext ctx)
    {
        bool showHud = _settings.ShowHudMenuButton;
        if (ui.Checkbox("Show \"Submit Bug\" in PoE HUD menu##bug_set_hud", ref showHud))
        {
            _settings.ShowHudMenuButton = showHud;
            _settings.Save(_settingsPath, msg => ctx.Logger.Warn(msg));
            ApplyHudMenuRegistration(ctx);
        }

        bool keybindEnabled = _settings.KeybindEnabled;
        if (ui.Checkbox("Enable quick-open keybind##bug_set_kb_en", ref keybindEnabled))
        {
            _settings.KeybindEnabled = keybindEnabled;
            _settings.Save(_settingsPath, msg => ctx.Logger.Warn(msg));
            ApplyKeybindRegistration(ctx);
        }

        ui.BeginDisabled(!_settings.KeybindEnabled);
        string kbLabel = _capturingKeybind
            ? "Press any key... (Esc to cancel)"
            : CurrentKeybindLabel(ctx);
        ui.Text("Quick-open keybind:");
        ui.SameLine();
        ui.TextColored(_capturingKeybind ? OverlayColors.Warn : OverlayColors.Gold, kbLabel);

        ui.SameLine();
        if (ui.SmallButton(_capturingKeybind ? "Cancel##bug_kb_cancel" : "Rebind##bug_kb_rebind"))
        {
            _capturingKeybind = !_capturingKeybind;
            if (_capturingKeybind)
            {
                _keybindNotice = "Press the desired key (with optional Ctrl/Shift/Alt). Esc cancels.";
                _keybindNoticeColor = OverlayColors.Warn;
            }
        }

        ui.SameLine();
        if (ui.SmallButton("Clear##bug_kb_clear"))
        {
            _capturingKeybind = false;
            ctx.Game.Input.Keybinds.Rebind(BugReporterProtocol.OpenKeybindId, KeyChord.None, out _);
            _keybindNotice = "Quick-open keybind cleared.";
            _keybindNoticeColor = OverlayColors.Muted;
        }

        ui.SameLine();
        if (ui.SmallButton("Reset##bug_kb_reset"))
        {
            _capturingKeybind = false;
            ctx.Game.Input.Keybinds.ResetBinding(BugReporterProtocol.OpenKeybindId);
            _keybindNotice = "Quick-open keybind reset to F10.";
            _keybindNoticeColor = OverlayColors.Muted;
        }
        ui.EndDisabled();

        if (!string.IsNullOrEmpty(_keybindNotice))
            ui.TextWrapped(_keybindNotice, _keybindNoticeColor);
    }

    void DrawStatusBanner(IOverlayDraw ui)
    {
        if (!_statusOk)
        {
            ui.TextWrapped(_statusMessage, OverlayColors.Bad);
            return;
        }

        ui.TextWrapped(_statusMessage, OverlayColors.Ok);

        if (!string.IsNullOrEmpty(_statusIssueUrl))
        {
            ui.TextColored(OverlayColors.Accent, _statusIssueLabel ?? _statusIssueUrl);
            ui.SameLine();
            ui.CopyButton("Copy URL##bug_copy_url", _statusIssueUrl);
        }

        if (!string.IsNullOrEmpty(_statusScreenshotPath))
            ui.TextWrapped($"Local screenshot saved: {_statusScreenshotPath}");
    }

    void BeginSubmit(IClientContext ctx, bool submitNow)
    {
        if (_inFlight) return;

        string summary = SanitizeSingleLine(_summary);
        if (summary.Length < BugReporterProtocol.MinSummaryLength)
        {
            SetErrorStatus($"Summary must be at least {BugReporterProtocol.MinSummaryLength} characters.");
            _requestFocusSummary = true;
            return;
        }

        summary = TruncateSafe(summary, BugReporterProtocol.MaxSummaryLength);

        string description = TruncateSafe(_description.Trim(), BugReporterProtocol.MaxDescriptionLength);

        int categoryIdx = Math.Clamp(_categoryIndex, 0, BugReporterProtocol.Categories.Length - 1);
        string category = BugReporterProtocol.Categories[categoryIdx];
        string action = submitNow ? "submit" : "capture";

        int seq = ++_requestSeq;
        _inFlight = true;
        _inFlightSubmitNow = submitNow;
        _inFlightStartedMs = Environment.TickCount64;
        _activeRequestId = seq;
        _hasStatus = false;
        _statusIssueUrl = null;
        _statusIssueLabel = null;
        _statusScreenshotPath = null;
        _pendingScreenshotPng = null;

        var request = new BugReportSubmitRequest(action, category, summary, description, submitNow, seq);

        if (_settings.SaveLocalScreenshot)
        {
            if (!TryEnterAsyncOp(out CancellationToken ct))
            {
                _inFlight = false;
                _activeRequestId = 0;
                return;
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    byte[]? png = null;
                    try
                    {
                        ct.ThrowIfCancellationRequested();
                        png = await ctx.Game.Overlay.CaptureScreenshotPngAsync(
                            includeOverlay: false,
                            timeoutMs: 3000,
                            cancellationToken: ct).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        return;
                    }
                    catch (Exception ex)
                    {
                        ctx.Logger.Warn($"Local screenshot capture failed: {ex.Message}");
                    }

                    if (ct.IsCancellationRequested || IsUnloading)
                        return;

                    OnGameThread(() =>
                    {
                        if (IsUnloading || !_inFlight || seq != _activeRequestId)
                            return;

                        _pendingScreenshotPng = png;
                        SendRequest(ctx, request);
                    });
                }
                finally
                {
                    ExitAsyncOp();
                }
            });
        }
        else
        {
            SendRequest(ctx, request);
        }
    }

    void SendRequest(IClientContext ctx, BugReportSubmitRequest request)
    {
        try
        {
            ctx.Net.Send(request, BugReporterProtocol.SubmitRequestType);
        }
        catch (Exception ex)
        {
            _inFlight = false;
            _activeRequestId = 0;
            ++_requestSeq;
            _pendingScreenshotPng = null;
            SetErrorStatus($"Failed to send bug report request: {ex.Message}");
        }
    }

    void OnSubmitResponse(BugReportSubmitResponse response)
    {
        if (IsUnloading || !_inFlight || response.RequestId != _activeRequestId)
            return;

        _inFlight = false;
        _activeRequestId = 0;
        byte[]? screenshotPng = _pendingScreenshotPng;
        _pendingScreenshotPng = null;

        if (!response.Ok)
        {
            SetErrorStatus(string.IsNullOrWhiteSpace(response.Error)
                ? "Bug report failed with an unknown server error."
                : response.Error.Trim());
            return;
        }

        int statusSeq = ++_statusSeq;
        _hasStatus = true;
        _statusOk = true;
        _statusScreenshotPath = null;

        if (!string.IsNullOrWhiteSpace(response.IssueUrl))
        {
            string url = response.IssueUrl.Trim();
            _statusIssueUrl = url;
            _statusIssueLabel = FormatIssueLabel(url);
            _statusMessage = $"Bug report submitted ({_statusIssueLabel}).";
        }
        else
        {
            string shortId = !string.IsNullOrWhiteSpace(response.ShortId)
                ? response.ShortId.Trim()
                : (!string.IsNullOrWhiteSpace(response.ReportId) ? response.ReportId.Trim() : "draft");
            _statusIssueUrl = null;
            _statusIssueLabel = null;
            if (!string.IsNullOrWhiteSpace(response.Error))
            {
                string err = response.Error.Trim();
                _statusMessage =
                    $"{err} (#{shortId}) - confirm via /bug confirm {shortId} or Waypoint Bug reports tab.";
            }
            else
            {
                _statusMessage =
                    $"Draft saved (#{shortId}) - confirm via /bug confirm {shortId} or Waypoint Bug reports tab.";
            }
        }

        if (screenshotPng is { Length: > 0 })
            SaveLocalScreenshotAsync(screenshotPng, response.ReportId, response.ShortId, statusSeq);

        // Clear inputs on success so the player can immediately file another report if needed.
        _summary = "";
        _description = "";
        _clearInputsNextFrame = true;
    }

    void SaveLocalScreenshotAsync(byte[] png, string? reportId, string? shortId, int statusSeq)
    {
        if (IsUnloading || _ctx is not { } ctx) return;
        string screenshotsDir = _screenshotsDir;
        if (!TryEnterAsyncOp(out CancellationToken ct)) return;

        string safeName = ChooseSafeScreenshotName(reportId, shortId);

        _ = Task.Run(async () =>
        {
            string? tmpPath = null;
            try
            {
                ct.ThrowIfCancellationRequested();
                string fullDir = Path.GetFullPath(screenshotsDir);
                string dirPrefix = fullDir.EndsWith(Path.DirectorySeparatorChar)
                    ? fullDir
                    : fullDir + Path.DirectorySeparatorChar;
                string destPath = Path.GetFullPath(Path.Combine(fullDir, safeName + ".png"));
                if (!destPath.StartsWith(dirPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    ctx.Logger.Warn("Rejected bug report screenshot path outside screenshots directory.");
                    return;
                }

                if (IsReparsePoint(fullDir))
                {
                    ctx.Logger.Warn($"Rejected bug report screenshots directory reparse point '{fullDir}'.");
                    return;
                }

                Directory.CreateDirectory(fullDir);
                if (IsReparsePoint(fullDir) || IsReparsePoint(destPath))
                {
                    ctx.Logger.Warn("Rejected bug report screenshot reparse point target.");
                    return;
                }

                tmpPath = Path.GetFullPath(Path.Combine(fullDir, $"{safeName}.{Guid.NewGuid():N}.tmp"));
                if (!tmpPath.StartsWith(dirPrefix, StringComparison.OrdinalIgnoreCase) || IsReparsePoint(tmpPath))
                {
                    tmpPath = null;
                    return;
                }

                await File.WriteAllBytesAsync(tmpPath, png, ct).ConfigureAwait(false);
                ct.ThrowIfCancellationRequested();
                if (IsReparsePoint(destPath))
                {
                    ctx.Logger.Warn("Rejected bug report screenshot reparse point target.");
                    return;
                }

                File.Move(tmpPath, destPath, overwrite: true);
                tmpPath = null;

                OnGameThread(() =>
                {
                    if (IsUnloading || _statusSeq != statusSeq) return;
                    _statusScreenshotPath = destPath;
                });
            }
            catch (OperationCanceledException)
            {
                // Unloading; best-effort cleanup in finally.
            }
            catch (Exception ex)
            {
                ctx.Logger.Warn($"Failed to write local bug report screenshot: {ex.Message}");
            }
            finally
            {
                if (tmpPath is not null)
                {
                    try { File.Delete(tmpPath); }
                    catch { /* best effort cleanup */ }
                }

                ExitAsyncOp();
            }
        });
    }

    void SetErrorStatus(string message)
    {
        ++_statusSeq;
        _hasStatus = true;
        _statusOk = false;
        _statusMessage = message;
        _statusIssueUrl = null;
        _statusIssueLabel = null;
        _statusScreenshotPath = null;
    }

    static bool IsReparsePoint(string path) =>
        Path.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;

    static string TruncateSafe(string value, int maxChars)
    {
        if (value.Length <= maxChars)
            return value;
        int len = maxChars;
        if (len > 0 && char.IsHighSurrogate(value[len - 1]))
            len--;
        return value[..len];
    }

    static string SanitizeSingleLine(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (c is '\r' or '\n' or '\t')
                sb.Append(' ');
            else if (!char.IsControl(c))
                sb.Append(c);
        }
        return sb.ToString().Trim();
    }

    static string FormatIssueLabel(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
        {
            string[] segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length >= 4 && string.Equals(segments[2], "issues", StringComparison.OrdinalIgnoreCase))
                return $"{segments[0]}/{segments[1]}#{segments[3]}";
        }
        return url;
    }

    static string ChooseSafeScreenshotName(string? reportId, string? shortId)
    {
        if (TryValidateScreenshotName(reportId, out string validReportId))
            return validReportId;
        if (TryValidateScreenshotName(shortId, out string validShortId))
            return validShortId;
        return $"br-screenshot-{DateTime.UtcNow.Ticks}";
    }

    static bool TryValidateScreenshotName(string? raw, out string valid)
    {
        valid = string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        string trimmed = raw.Trim();
        if (trimmed.Length == 0 || trimmed.Length > MaxScreenshotNameLength)
            return false;

        foreach (char c in trimmed)
        {
            bool isAsciiAlnum = (c >= 'a' && c <= 'z')
                || (c >= 'A' && c <= 'Z')
                || (c >= '0' && c <= '9');
            if (!isAsciiAlnum && c is not ('-' or '_'))
                return false;
        }

        if (ReservedDeviceNames.Contains(trimmed))
            return false;

        valid = trimmed;
        return true;
    }
}
