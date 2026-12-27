using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using LocalExile.Mods.Mercenaries326;

namespace Mercenaries326.Client;

internal sealed class ExilePanel : IDisposable
{
    const string Path = "Metadata/UI/Mods/Mercenaries326/";
    const float Width = 186, Height = 58;
    const float DialogWidth = 880, DialogHeight = 496;
    readonly IClientContext _context;
    readonly Action<ExileStateSync, byte?> _send;
    readonly IDisposable _escape;
    ISlotAttachment? _slot;
    IButton? _button;
    IUiControl? _caption;
    string? _captionText;
    IDisposable? _tooltip;
    IUiControl[] _faces = [];
    IUiWindow? _dialog;
    ExileStateSync? _snapshot;
    UiRect _lastPanel;
    int _face, _unresolved;
    bool _failed, _pending;

    public ExilePanel(IClientContext context, Action<ExileStateSync, byte?> send)
    {
        _context = context;
        _send = send;
        _escape = context.Game.Input.OnKey(key =>
        {
            if (key.VirtualKey != 0x1B || !key.IsDown || _dialog is null) return;
            key.Handled = true;
            CloseDialog();
        });
    }

    public void Update(ExileStateSync state)
    {
        if (_failed) return;
        if (!state.Enabled || state.Offer is null)
        {
            Hide();
            return;
        }
        if (_snapshot?.Offer != state.Offer || !_snapshot.Exiled.SequenceEqual(state.Exiled)) CloseDialog();
        _snapshot = state;
        _pending = false;
        try
        {
            if (_slot is null)
            {
                _slot = _context.Game.Screens.RegisterSlot(ScreenSlot.MercenaryEncounterActions, "mercenaries326.exile",
                    Path + "Exile.ui", new SlotAttachmentOptions(Width: Width, Height: Height, Spacing: 12));
                _slot.Mounted += Mount;
                _slot.Unmounted += Detach;
                if (_slot.Control is { } mounted) Mount(mounted);
            }
            if (_button is not null) _button.Enabled = state.Offer.Refusal is null;
        }
        catch (Exception ex) { Fail(ex); }
    }

    void Mount(IUiControl root)
    {
        try
        {
            bool zh = Mercenaries326ClientLang.IsZh();
            if (root is not IUiWindow { IsOpen: true } exileWindow || root.NativeHandle == 0)
                throw new InvalidOperationException("Missing native action frame.");
            _caption = exileWindow.Find<IUiControl>("caption") is { NativeHandle: not 0 } caption ? caption : null;
            _captionText = null;
            if (_caption is not null) { _captionText = zh ? "放逐" : "EXILE"; _caption.Text = _captionText; }
            _button = root.Require<IButton>("exile");
            if (_button.NativeHandle == 0) throw new InvalidOperationException("Missing native Exile button.");
            _button.SetSize(Width, Height);
            _faces = [root.Require<IUiControl>("faceNormal"), root.Require<IUiControl>("faceHover"), root.Require<IUiControl>("faceDown")];
            if (_faces.Any(f => f.NativeHandle == 0)) throw new InvalidOperationException("Missing native Exile face control.");
            _button.Clicked += OpenDialog;
            _tooltip = _context.Game.Tooltips.AttachTooltip(_button, Tooltip);
            _button.Enabled = _snapshot?.Offer is { Refusal: null };
            Tick();
        }
        catch (Exception ex) { Fail(ex); }
    }

    public void Tick()
    {
        // Bail out before touching any control: the caption write must not run against an
        // unmounted or destroyed button/slot, and it is skipped when the text already matches.
        if (_button is null || _slot?.Control is not { } root || _snapshot?.Offer is null) return;
        var game = _context.Game;
        if (!game.Screens.IsPanelOpen(GamePanel.MercenaryEncounter))
        {
            Hide();
            return;
        }
        bool zh = Mercenaries326ClientLang.IsZh();
        string captionText = zh ? "放逐" : "EXILE";
        // Only marshal a change; writing the same text every frame is pure overhead.
        if (_captionText != captionText && _caption is { NativeHandle: not 0 } caption)
        {
            caption.Text = captionText;
            _captionText = captionText;
        }

        // The 3.29 row has only ~129 units between Rematch and Hire, and its buttons overhang the
        // main panel's bottom edge by ~20 VU. Measure visible children so EXILE clears the whole
        // stock row cleanly with visible separation.
        var panelControl = game.Screens.GetPanelControl(GamePanel.MercenaryEncounter);
        UiRect panel = panelControl?.Rect ?? default;
        float footerBottom = panel.Y + panel.Height;
        if (panelControl is not null && panel.Width > 0 && panel.Height > 0)
        {
            foreach (var child in panelControl.GetChildren())
            {
                if (!child.Visible || child.NativeHandle == 0 || child.NativeHandle == root.NativeHandle) continue;
                var cr = child.Rect;
                if (cr.Height > 0 && cr.Width > 0 && cr.X >= panel.X - 40 && cr.X + cr.Width <= panel.X + panel.Width + 40
                    && cr.Y + cr.Height <= panel.Y + panel.Height + 120)
                    footerBottom = Math.Max(footerBottom, cr.Y + cr.Height);
            }
        }
        float x = MathF.Round(panel.X + (panel.Width - Width) / 2f);
        float y = MathF.Round(Math.Max(footerBottom + 14f, panel.Y + panel.Height + 30f));
        if (y + Height > 1588)
        {
            x = MathF.Round(panel.X + panel.Width + 12f);
            y = MathF.Round(panel.Y + panel.Height - Height - 12f);
        }
        var position = root.Rect;
        if (panel != _lastPanel || _lastPanel == default || Math.Abs(position.X - x) > 1 || Math.Abs(position.Y - y) > 1)
        {
            root.Visible = true;
            if (panel.Width < Width || panel.Height < Height || !root.MoveTo(x, y)
                || _button.Rect is not { Width: > 0, Height: > 0 })
            {
                root.Visible = false;
                if (++_unresolved >= 3) Fail("Could not measure the encounter footer.");
                return;
            }
            _lastPanel = panel;
            _unresolved = 0;
            if (_dialog is { IsOpen: true } dialog && !CenterDialog(dialog)) CloseDialog();
        }

        var hovered = game.Hover.HoveredControl;
        int face = hovered?.NativeHandle == _button.NativeHandle && _button.Enabled
            ? game.Input.IsMouseButtonDown(MouseButton.Left) ? 2 : 1
            : 0;
        if (face == _face) return;
        _faces[_face].Visible = false;
        _faces[face].Visible = true;
        _face = face;
    }

    TooltipContent? Tooltip()
    {
        if (_snapshot is not { Offer: { } offer } state || _dialog is not null) return null;
        bool zh = Mercenaries326ClientLang.IsZh();
        string attr = ExileRules.DisplayName(offer.AttributeMask, zh);
        var lines = new List<TooltipLine>
        {
            // The panel already shows the mercenary's name and the wager; the tooltip only explains the effect.
            new(zh ? $"获胜后遭遇战排除该类型佣兵 {ExileRules.Duration} 次"
                   : $"Win to exclude this mercenary type from encounters {ExileRules.Duration} times.", "rgb(227, 194, 146)"),
            new(zh ? "不获得雇佣、临时招募、物品或令状" : "No hire, temporary recruit, item or Warrant."),
            new(zh ? "令状召唤绕过排除，不消耗次数" : "Warrant calls bypass exclusions and do not count."),
            new(zh ? $"生效中的放逐（{state.Exiled.Length}/{ExileRules.Limit}）"
                   : $"Active exiles ({state.Exiled.Length}/{ExileRules.Limit})", "rgb(227, 194, 146)")
        };
        foreach (var entry in state.Exiled) lines.Add(new(entry.Text(zh)));
        // Refusal travels as canonical English on the wire; render it in the client language here.
        if (offer.Refusal is { } reason) lines.Add(new(ExileRefusals.Localize(reason, zh), "rgb(242, 121, 103)"));
        else if (ExileRules.NeedsReplacement(state.Exiled, offer.AttributeMask))
            lines.Add(new(zh ? "请先选择要替换的放逐对象" : "Choose an exile to replace before starting the duel."));
        else if (state.Exiled.Any(e => e.AttributeMask == offer.AttributeMask))
            lines.Add(new(zh ? "获胜会刷新现有放逐" : "Victory refreshes the existing exile."));
        return TooltipContent.FromLines(zh ? $"放逐 {attr}" : $"Exile {attr}", lines, titleColor: "rgb(227, 194, 146)");
    }

    void OpenDialog()
    {
        if (_pending || _dialog is not null || _snapshot is not { Offer: { Refusal: null } offer } state) return;
        var game = _context.Game;
        if (!game.Screens.IsPanelOpen(GamePanel.MercenaryEncounter)) return;
        bool zh = Mercenaries326ClientLang.IsZh();
        IUiWindow? created = null;
        try
        {
            var hud = game.Screens.GetPanelControl(GamePanel.Hud) ?? throw new InvalidOperationException("HUD unavailable.");
            var dialog = _dialog = created = game.Ui.CreateWindowInto(hud, Path + "ConfirmExile.ui", "mercenaries326.confirm");
            if (!dialog.IsOpen || dialog.NativeHandle == 0) throw new InvalidOperationException("Missing confirmation frame.");
            dialog.Closed += () => { if (_dialog == dialog) _dialog = null; };
            var confirm = dialog.Require<IButton>("confirm");
            var cancel = dialog.Require<IButton>("cancel");
            var slots = Enumerable.Range(0, ExileRules.Limit).Select(i => dialog.Require<IButton>($"slot{i}")).ToArray();
            var nameLabel = dialog.Require<ILabel>("name");
            var wagerLabel = dialog.Require<ILabel>("wager");
            var consequenceLabel = dialog.Require<ILabel>("consequence");
            var prompt = dialog.Require<ILabel>("prompt");
            // Validate every control this handler is about to mutate before mutating any of them.
            if (confirm.NativeHandle == 0 || cancel.NativeHandle == 0 || slots.Any(s => s.NativeHandle == 0)
                || nameLabel.NativeHandle == 0 || wagerLabel.NativeHandle == 0
                || consequenceLabel.NativeHandle == 0 || prompt.NativeHandle == 0)
                throw new InvalidOperationException("Incomplete confirmation layout.");
            bool full = ExileRules.NeedsReplacement(state.Exiled, offer.AttributeMask);
            bool refresh = state.Exiled.Any(e => e.AttributeMask == offer.AttributeMask);
            byte? replace = null;
            nameLabel.Text = offer.DisplayName;
            wagerLabel.Text = zh
                ? $"赌注 {offer.WagerCost:N0} 金币。失败将失去赌注。"
                : $"Wager {offer.WagerCost:N0} gold. Defeat forfeits the wager.";
            consequenceLabel.Text = zh
                ? $"获胜后{(refresh ? "刷新" : "放逐")} {ExileRules.NameZh(offer.AttributeMask)}，持续 {ExileRules.Duration} 次自然遭遇。"
                : $"Win to {(refresh ? "renew" : "exile")} {ExileRules.Name(offer.AttributeMask)} for {ExileRules.Duration} natural encounters.";
            prompt.Text = full
                ? (zh ? "选择获胜后要替换的放逐对象" : "Choose an exile to replace on victory")
                : (zh ? $"生效中的放逐（{state.Exiled.Length}/{ExileRules.Limit}）" : $"Active exiles ({state.Exiled.Length}/{ExileRules.Limit})");
            confirm.Enabled = !full;
            confirm.SetSize(252, 58);
            cancel.SetSize(252, 58);
            cancel.Clicked += CloseDialog;
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                slot.SetSize(254, 56);
                slot.Enabled = full;
                slot.Text = i < state.Exiled.Length
                    ? (zh ? $"{ExileRules.NameZh(state.Exiled[i].AttributeMask)}（剩余 {state.Exiled[i].RemainingEncounters} 次）"
                          : $"{ExileRules.Name(state.Exiled[i].AttributeMask)} ({state.Exiled[i].RemainingEncounters} left)")
                    : (zh ? "空" : "Empty");
                if (!full) continue;
                var entry = state.Exiled[i];
                slot.Clicked += () =>
                {
                    replace = entry.AttributeMask;
                    prompt.Text = zh
                        ? $"获胜将替换 {ExileRules.NameZh(entry.AttributeMask)}"
                        : $"Victory replaces {ExileRules.Name(entry.AttributeMask)}";
                    foreach (var choice in slots) choice.Enabled = choice != slot;
                    confirm.Enabled = true;
                };
            }
            confirm.Clicked += () =>
            {
                if (_dialog != dialog || _pending || _snapshot is not { } latest || (full && !replace.HasValue)) return;
                CloseDialog();
                _pending = true;
                if (_button is not null) _button.Enabled = false;
                _send(latest, replace);
            };
            dialog.SetSize(DialogWidth, DialogHeight);
            if (dialog.Rect is not { Width: > 0, Height: > 0 })
                throw new InvalidOperationException("The confirmation window has no measurable rect.");
            if (!CenterDialog(dialog))
                throw new InvalidOperationException("Could not center the confirmation.");
            ApplyStaticDialogText(dialog, zh);
        }
        catch (Exception ex)
        {
            // Never leave a half-configured dialog on screen.
            _dialog = null;
            try { if (created is { IsOpen: true } window) window.Dispose(); } catch { }
            Fail(ex);
        }
    }

    static void ApplyStaticDialogText(IUiWindow dialog, bool zh)
    {
        void Set(string id, string text)
        {
            if (dialog.Find<IUiControl>(id) is not { NativeHandle: not 0 } control)
                throw new InvalidOperationException($"Missing static dialog control {id}.");
            control.Text = text;
        }
        Set("title", zh ? "放逐决斗" : "Exile Duel");
        Set("recruit", zh ? "此决斗不会给予招募、物品或令状。" : "This duel grants no recruit, item or Warrant.");
        Set("cancel", zh ? "取消" : "Cancel");
        Set("confirm", zh ? "开始决斗" : "Start Duel");
    }

    bool CenterDialog(IUiWindow dialog) => dialog.MoveTo(
        MathF.Round(_lastPanel.X + (_lastPanel.Width - DialogWidth) / 2f),
        MathF.Round(_lastPanel.Y + (_lastPanel.Height - DialogHeight) / 2f));

    void CloseDialog()
    {
        var dialog = _dialog;
        _dialog = null;
        if (dialog is { IsOpen: true }) dialog.Dispose();
    }

    void Detach()
    {
        CloseDialog();
        _tooltip?.Dispose();
        _tooltip = null;
        if (_button is not null) _button.Clicked -= OpenDialog;
        _button = null;
        // The caption belongs to the detached window: drop the handle so Tick can never write it again.
        _caption = null;
        _captionText = null;
        _faces = [];
        _face = _unresolved = 0;
        _lastPanel = default;
    }

    public void Hide()
    {
        _snapshot = null;
        _pending = false;
        Detach();
        if (_slot is null) return;
        _slot.Mounted -= Mount;
        _slot.Unmounted -= Detach;
        _slot.Dispose();
        _slot = null;
    }

    // Diagnostic path only: keep the log English regardless of the client language, and name the exception type.
    void Fail(Exception ex) => Fail($"{ex.GetType().Name}: {ex.Message}");

    void Fail(string reason)
    {
        _failed = true;
        _context.Logger.Warn($"Exile controls unavailable. Use /merc326 exile. {reason}");
        Hide();
    }

    public void Dispose()
    {
        Hide();
        _escape.Dispose();
    }
}
