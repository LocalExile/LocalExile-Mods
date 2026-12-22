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
        Mercenaries326ClientLang.Init(context);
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
        catch (Exception ex) { Fail(ex.Message); }
    }

    void Mount(IUiControl root)
    {
        try
        {
            if (root is not IUiWindow { IsOpen: true } || root.NativeHandle == 0)
                throw new InvalidOperationException(Mercenaries326ClientLang.T("Missing native action frame.", "缺少原生动作框架。"));
            if (root is IUiWindow exileWindow && exileWindow.Find<IUiControl>("caption") is { } caption)
                caption.Text = Mercenaries326ClientLang.T("EXILE", "放逐");
            _button = root.Require<IButton>("exile");
            if (_button.NativeHandle == 0) throw new InvalidOperationException(Mercenaries326ClientLang.T("Missing native Exile button.", "缺少原生放逐按钮。"));
            _button.SetSize(Width, Height);
            _faces = [root.Require<IUiControl>("faceNormal"), root.Require<IUiControl>("faceHover"), root.Require<IUiControl>("faceDown")];
            _button.Clicked += OpenDialog;
            _tooltip = _context.Game.Tooltips.AttachTooltip(_button, Tooltip);
            _button.Enabled = _snapshot?.Offer is { Refusal: null };
            Tick();
        }
        catch (Exception ex) { Fail(ex.Message); }
    }

    public void Tick()
    {
        if (_button is null || _slot?.Control is not { } root || _snapshot?.Offer is null) return;
        var game = _context.Game;
        if (!game.Screens.IsPanelOpen(GamePanel.MercenaryEncounter))
        {
            Hide();
            return;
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
                if (++_unresolved >= 3) Fail(Mercenaries326ClientLang.T("Could not measure the encounter footer.", "无法测量遭遇战页脚。"));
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
        string attr = ExileRules.Name(offer.AttributeMask);
        var lines = new List<TooltipLine>
        {
            new(offer.IsWarrantCall ? Mercenaries326ClientLang.T($"{offer.DisplayName} (Warrant)", $"{offer.DisplayName}（令状）") : offer.DisplayName),
            new(Mercenaries326ClientLang.T($"Wager {offer.WagerCost:N0} gold", $"赌注 {offer.WagerCost:N0} 金币"), "rgb(255, 213, 115)"),
            new(Mercenaries326ClientLang.T($"Win to exclude {attr} for {ExileRules.Duration} natural encounters.", $"获胜后可在接下来 {ExileRules.Duration} 次自然遭遇中排除 {attr}。")),
            new(Mercenaries326ClientLang.T("No hire, temporary recruit, item or Warrant.", "不会获得雇佣、临时招募、物品或令状。")),
            new(Mercenaries326ClientLang.T("Warrant calls bypass exclusions and do not count.", "令状召唤会绕过排除项，且不计入统计。")),
            new(Mercenaries326ClientLang.T($"Active exiles ({state.Exiled.Length}/{ExileRules.Limit})", $"生效中的放逐（{state.Exiled.Length}/{ExileRules.Limit}）"), "rgb(227, 194, 146)")
        };
        foreach (var entry in state.Exiled) lines.Add(new(entry.ToString()));
        if (offer.Refusal is { } reason) lines.Add(new(reason, "rgb(242, 121, 103)"));
        else if (ExileRules.NeedsReplacement(state.Exiled, offer.AttributeMask))
            lines.Add(new(Mercenaries326ClientLang.T("Choose an exile to replace before starting the duel.", "开始决斗前请选择要替换的放逐项。")));
        else if (state.Exiled.Any(e => e.AttributeMask == offer.AttributeMask))
            lines.Add(new(Mercenaries326ClientLang.T("Victory refreshes the existing exile.", "获胜会刷新现有放逐项。")));
        return TooltipContent.FromLines(Mercenaries326ClientLang.T($"Exile {attr}", $"放逐 {attr}"), lines, titleColor: "rgb(227, 194, 146)");
    }

    // 确认框 .ui 静态标签默认是上游英文；中文客户端在窗口创建后按 id 覆写（wager/prompt 等动态文字随后由 OpenDialog 覆盖）。
    static void ApplyStaticDialogText(IUiWindow dialog)
    {
        void Set(string id, string en, string zh)
        {
            if (dialog.Find<IUiControl>(id) is { } control) control.Text = Mercenaries326ClientLang.T(en, zh);
        }
        Set("title", "Exile Duel", "放逐决斗");
        Set("recruit", "This duel grants no recruit, item or Warrant.", "此决斗不会给予招募、物品或令状。");
        Set("slot0", "Choose", "选择");
        Set("slot1", "Choose", "选择");
        Set("slot2", "Choose", "选择");
        Set("cancel", "Cancel", "取消");
        Set("confirm", "Start Duel", "开始决斗");
    }

    void OpenDialog()
    {
        if (_pending || _dialog is not null || _snapshot is not { Offer: { Refusal: null } offer } state) return;
        var game = _context.Game;
        if (!game.Screens.IsPanelOpen(GamePanel.MercenaryEncounter)) return;
        try
        {
            var hud = game.Screens.GetPanelControl(GamePanel.Hud) ?? throw new InvalidOperationException(Mercenaries326ClientLang.T("HUD unavailable.", "HUD 不可用。"));
            var dialog = _dialog = game.Ui.CreateWindowInto(hud, Path + "ConfirmExile.ui", "mercenaries326.confirm");
            ApplyStaticDialogText(dialog);
            if (!dialog.IsOpen || dialog.NativeHandle == 0) throw new InvalidOperationException(Mercenaries326ClientLang.T("Missing confirmation frame.", "缺少确认框架。"));
            dialog.Closed += () => { if (_dialog == dialog) _dialog = null; };
            var confirm = dialog.Require<IButton>("confirm");
            var cancel = dialog.Require<IButton>("cancel");
            var slots = Enumerable.Range(0, ExileRules.Limit).Select(i => dialog.Require<IButton>($"slot{i}")).ToArray();
            bool full = ExileRules.NeedsReplacement(state.Exiled, offer.AttributeMask);
            bool refresh = state.Exiled.Any(e => e.AttributeMask == offer.AttributeMask);
            byte? replace = null;
            dialog.Require<ILabel>("name").Text = offer.DisplayName;
            dialog.Require<ILabel>("wager").Text = Mercenaries326ClientLang.T($"Wager {offer.WagerCost:N0} gold. Defeat forfeits the wager.", $"赌注 {offer.WagerCost:N0} 金币。失败将失去赌注。");
            dialog.Require<ILabel>("consequence").Text =
                Mercenaries326ClientLang.T($"Win to {(refresh ? "renew" : "exile")} {ExileRules.Name(offer.AttributeMask)} for {ExileRules.Duration} natural encounters.", $"获胜后{(refresh ? "刷新" : "放逐")} {ExileRules.Name(offer.AttributeMask)}，持续 {ExileRules.Duration} 次自然遭遇。");
            var prompt = dialog.Require<ILabel>("prompt");
            prompt.Text = full ? Mercenaries326ClientLang.T("Choose an exile to replace on victory", "选择获胜后要替换的放逐项") : Mercenaries326ClientLang.T($"Active exiles ({state.Exiled.Length}/{ExileRules.Limit})", $"生效中的放逐（{state.Exiled.Length}/{ExileRules.Limit}）");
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
                    ? $"{ExileRules.Name(state.Exiled[i].AttributeMask)} ({state.Exiled[i].RemainingEncounters})" : Mercenaries326ClientLang.T("Empty", "空");
                if (!full) continue;
                var entry = state.Exiled[i];
                slot.Clicked += () =>
                {
                    replace = entry.AttributeMask;
                    prompt.Text = Mercenaries326ClientLang.T($"Victory replaces {ExileRules.Name(entry.AttributeMask)}", $"获胜将替换 {ExileRules.Name(entry.AttributeMask)}");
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
            if (!CenterDialog(dialog))
                throw new InvalidOperationException(Mercenaries326ClientLang.T("Could not center the confirmation.", "无法将确认框居中。"));
            if (dialog.Rect is not { Width: > 0, Height: > 0 } || confirm.NativeHandle == 0 || cancel.NativeHandle == 0
                || slots.Any(s => s.NativeHandle == 0)) throw new InvalidOperationException(Mercenaries326ClientLang.T("Incomplete confirmation layout.", "确认布局不完整。"));
        }
        catch (Exception ex) { Fail(ex.Message); }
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

    void Fail(string reason)
    {
        _failed = true;
        _context.Logger.Warn(Mercenaries326ClientLang.T($"Exile controls unavailable. Use /merc326 exile. {reason}", $"放逐控件不可用。请使用 /merc326 exile。{reason}"));
        Hide();
    }

    public void Dispose()
    {
        Hide();
        _escape.Dispose();
    }
}
