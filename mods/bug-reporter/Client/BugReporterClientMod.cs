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
    const string HudSpriteNormal = "Art/2DArt/UIImages/InGame/HUDOptionsPanelNormal";
    const string HudSpriteHover = "Art/2DArt/UIImages/InGame/HUDOptionsPanelHover";
    const string HudSpritePressed = "Art/2DArt/UIImages/InGame/HUDOptionsPanelDown";

    IClientContext? _ctx;
    BugReporterSettings _settings = new();
    string _settingsPath = "";
    string _screenshotsDir = "";
    volatile bool _unloading;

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
        _unloading = false;

        string dir = context.ModDirectory;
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

        context.Logger.Info(
            $"Advanced Bug Reporter client plugin loaded (HUD menu={_settings.ShowHudMenuButton}, keybind={(_settings.KeybindEnabled ? CurrentKeybindLabel(context) : "disabled")}).");
    }

    public void Unload()
    {
        _unloading = true;
        _capturingKeybind = false;
        _isOpen = false;
        _pendingScreenshotPng = null;

        if (_ctx is { } ctx)
        {
            ctx.Game.Overlay.HotkeyCaptured -= OnHotkeyCaptured;
            ctx.Game.Overlay.ShortcutPressed -= OnShortcutPressed;
            ctx.Game.Lifecycle.Disconnected -= OnDisconnected;
        }

        DisposeHudMenuEntry();
        DisposeKeybindRegistration();
        _ctx = null;
    }

    void OnGameThread(Action action)
    {
        if (_unloading || _ctx is not { } ctx) return;
        if (ctx.Scheduler.IsOnGameThread) action();
        else ctx.Scheduler.RunOnGameThread(() => { if (!_unloading) action(); });
    }

    void OnDisconnected(string? _)
    {
        OnGameThread(() =>
        {
            _inFlight = false;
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
        if (_unloading || !_settings.KeybindEnabled || _capturingKeybind)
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
        if (_unloading) return;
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
        if (_unloading || !_isOpen) return;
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
        if (_unloading || !_capturingKeybind || _ctx is not { } ctx) return;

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

        if (ctx.Game.Input.Keybinds.Rebind(BugReporterProtocol.OpenKeybindId, newChord, out IReadOnlyList<KeybindConflict> conflicts))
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
        if (_unloading || _ctx is not { } ctx) return;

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
            _pendingScreenshotPng = null;
            SetErrorStatus("Timed out waiting for server response. Make sure the server half of bug-reporter is loaded.");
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
        bool visible = ui.BeginWindow("Submit Bug Report###bug_reporter_modal", ref open, OverlayWindowFlags.NoCollapse);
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
                ui.TextColored(OverlayColors.Accent, _inFlightSubmitNow ? "Submitting bug report..." : "Saving bug report draft...");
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
            ui.TextDisabled($"Local screenshot saved: {_statusScreenshotPath}");
    }

    void BeginSubmit(IClientContext ctx, bool submitNow)
    {
        if (_inFlight) return;

        string summary = _summary.Trim();
        if (summary.Length == 0)
        {
            SetErrorStatus("Please enter a short summary before submitting.");
            _requestFocusSummary = true;
            return;
        }

        if (summary.Length > BugReporterProtocol.MaxSummaryLength)
            summary = summary[..BugReporterProtocol.MaxSummaryLength];

        string description = _description.Trim();
        if (description.Length > BugReporterProtocol.MaxDescriptionLength)
            description = description[..BugReporterProtocol.MaxDescriptionLength];

        string category = BugReporterProtocol.Categories[Math.Clamp(_categoryIndex, 0, BugReporterProtocol.Categories.Length - 1)];
        string action = submitNow ? "submit" : "capture";

        _inFlight = true;
        _inFlightSubmitNow = submitNow;
        _inFlightStartedMs = Environment.TickCount64;
        _hasStatus = false;
        _statusIssueUrl = null;
        _statusIssueLabel = null;
        _statusScreenshotPath = null;
        _pendingScreenshotPng = null;
        int seq = ++_requestSeq;

        var request = new BugReportSubmitRequest(action, category, summary, description, submitNow);

        if (_settings.SaveLocalScreenshot)
        {
            _ = Task.Run(async () =>
            {
                byte[]? png = null;
                try
                {
                    png = await ctx.Game.Overlay.CaptureScreenshotPngAsync(
                        includeOverlay: false,
                        timeoutMs: 3000).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    ctx.Logger.Warn($"Local screenshot capture failed: {ex.Message}");
                }

                OnGameThread(() =>
                {
                    if (_unloading || !_inFlight || seq != _requestSeq)
                        return;

                    _pendingScreenshotPng = png;
                    SendRequest(ctx, request);
                });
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
            _pendingScreenshotPng = null;
            SetErrorStatus($"Failed to send bug report request: {ex.Message}");
        }
    }

    void OnSubmitResponse(BugReportSubmitResponse response)
    {
        if (_unloading) return;

        _inFlight = false;
        byte[]? screenshotPng = _pendingScreenshotPng;
        _pendingScreenshotPng = null;

        if (!response.Ok)
        {
            SetErrorStatus(string.IsNullOrWhiteSpace(response.Error)
                ? "Bug report failed with an unknown server error."
                : response.Error.Trim());
            return;
        }

        string? savedScreenshotPath = null;
        if (screenshotPng is { Length: > 0 })
            savedScreenshotPath = TrySaveLocalScreenshot(screenshotPng, response.ReportId, response.ShortId);

        _hasStatus = true;
        _statusOk = true;
        _statusScreenshotPath = savedScreenshotPath;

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
            _statusMessage = $"Draft saved (#{shortId}) — confirm via /bug confirm {shortId} or Waypoint Bug reports tab.";
        }

        // Clear inputs on success so the player can immediately file another report if needed.
        _summary = "";
        _description = "";
        _clearInputsNextFrame = true;
    }

    string? TrySaveLocalScreenshot(byte[] png, string? reportId, string? shortId)
    {
        try
        {
            string rawName = !string.IsNullOrWhiteSpace(reportId)
                ? reportId.Trim()
                : (!string.IsNullOrWhiteSpace(shortId) ? shortId.Trim() : DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            string safeName = SanitizeFileName(rawName);
            Directory.CreateDirectory(_screenshotsDir);
            string path = Path.Combine(_screenshotsDir, safeName + ".png");
            File.WriteAllBytes(path, png);
            return path;
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"Failed to write local bug report screenshot: {ex.Message}");
            return null;
        }
    }

    void SetErrorStatus(string message)
    {
        _hasStatus = true;
        _statusOk = false;
        _statusMessage = message;
        _statusIssueUrl = null;
        _statusIssueLabel = null;
        _statusScreenshotPath = null;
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

    static string SanitizeFileName(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (char.IsLetterOrDigit(c) || c is '-' or '_' or '.')
                sb.Append(c);
            else
                sb.Append('_');
        }
        string result = sb.ToString().Trim('.');
        return result.Length > 0 ? result : "bug-report";
    }
}
