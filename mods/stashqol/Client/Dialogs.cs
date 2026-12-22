using System.Globalization;
using System.Text.RegularExpressions;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.StashQol.Client;

public sealed partial class StashQolClientMod
{
    private IUiWindow? dialog;
    private string? feature;
    private bool choosing;
    private CaptureRequest? capturedTarget;
    private CaptureNotification? approval;
    private string currency = StashQolProtocol.ChaosOrbMetadata;
    private string payload = "";
    private int previewOffset;
    private string? pending;
    private bool pasting;

    // 两份对话框 .ui 恢复上游英文默认；中文客户端在窗口挂载后按 id 覆写静态标签文字（动态文字随后由 ConfigureRegex/ConfigurePlan/Status 覆盖）。
    private static void ApplyStaticDialogText(IUiWindow w, bool regex)
    {
        void Set(string id, string en, string zh)
        {
            if (w.Find<IUiControl>(id) is { } control) control.Text = StashQolClientLang.T(en, zh);
        }
        if (regex)
        {
            Set("title", "Regex Roller", "正则重铸");
            Set("patternLabel", "Pattern", "模式");
            Set("limitLabel", "Roll limit", "重铸上限");
            Set("ignoreCase", "Ignore letter case", "忽略大小写");
            Set("fullCard", "Match the full item card", "匹配完整物品卡");
            Set("roll", "Roll until match", "重铸至匹配");
            Set("choose", "Choose item", "选择物品");
            Set("cancel", "Cancel", "取消");
            Set("target", "Choose an item to roll", "选择要重铸的物品");
            Set("currency", "Chaos Orb", "混沌石");
        }
        else
        {
            Set("prompt", "Import a passive tree", "导入天赋树");
            Set("hint", "PoB code, XML or comma-separated node IDs", "PoB 代码、XML 或逗号分隔的节点 ID");
            Set("paste", "Paste", "粘贴");
            Set("import", "Import plan", "导入方案");
            Set("clear", "Clear plan", "清除方案");
            Set("toggle", "Save setting", "保存设置");
            Set("autoApply", "Apply on level up", "升级时应用");
        }
    }

    private void PositionDialog(IUiWindow window, Layout layout)
    {
        Place(window, MathF.Round(layout.DialogX), 420f, 800f, 760f);
    }

    private void OpenDialog(Layout layout, bool regex)
    {
        string path = regex ? StashQolProtocol.RegexRollerUiPath : StashQolProtocol.PobImportUiPath;
        if (!layout.FitsDialog) { Warn(StashQolClientLang.T("Collapse the tab list to make room for the dialog.", "收起页签列表为对话框腾出空间。")); return; }
        if (failed.Contains(path)) { Warn(StashQolClientLang.T("Panel unavailable. Use /stashqol status.", "面板不可用。请使用 /stashqol status。")); return; }
        try
        {
            Invalidate();
            CloseRail();
            feature = regex ? "regex" : "pob";
            var win = Mount(layout, path, regex ? StashQolProtocol.RegexRollerWindowId : StashQolProtocol.PobImportWindowId);
            ApplyStaticDialogText(win, regex);
            dialog = win;
            win.Closed += () => { if (dialog == win) CloseDialog(); };
            win.Require<IButton>("close").Clicked += CloseDialog;
            if (regex) ConfigureRegex(win);
            else ConfigurePlan(win);
            PositionDialog(win, layout);
            measured = placed = layout;
        }
        catch (Exception ex) { FailUi(path, ex); }
    }

    private void CloseDialog()
    {
        var old = dialog;
        dialog = null;
        feature = pending = null;
        ClearCapture();
        payload = "";
        previewOffset = 0;
        if (old is { IsOpen: true }) old.Close();
        Invalidate();
    }

    private static string Fit(string value, int width) => value.Length <= width ? value : value[..(width - 1)] + "…";

    private void Status(string message)
    {
        if (dialog is not { IsOpen: true } w) return;
        int split = message.Length > 50 ? message.LastIndexOf(' ', 50) : message.Length;
        if (split <= 0) split = Math.Min(50, message.Length);
        w.Require<ILabel>("status").Text = message[..split];
        w.Require<ILabel>("detail").Text = Fit(message[split..].TrimStart(), 50);
    }

    private void Key(KeyEventArgs e)
    {
        if (!loaded || dialog is not { IsOpen: true, Visible: true } || !e.IsDown || e.Handled) return;
        if (e.VirtualKey == 0x1B)
        {
            e.Handled = true;
            CloseDialog();
        }
        else if (feature == "pob" && e.VirtualKey == 'V' && e.Modifiers == KeyModifiers.Control &&
            !Game.Screens.IsPanelOpen(GamePanel.ChatBox))
        {
            e.Handled = true;
            if (!e.IsRepeat) Paste();
        }
    }

    private void Mouse(MouseEventArgs e)
    {
        if (!loaded || dialog is not { IsOpen: true, Visible: true } w || e.Handled || placed is not Layout l) return;
        float x = e.X / l.Scale - l.DialogX, y = e.Y / l.Scale - 420;
        if (feature == "pob" && e.Kind == InputEventKind.Wheel && x is >= 40 and <= 760 && y is >= 196 and <= 416)
        {
            e.Handled = true;
            Preview(previewOffset - Math.Sign(e.WheelDelta) * LineWidth);
            return;
        }
        if (!choosing || e.Button != MouseButton.Left || e.Kind != InputEventKind.Down ||
            x is >= 0 and <= 800 && y is >= 0 and <= 760 || tab is null || Selected() != tab ||
            Game.Hover.RefreshHoveredItem() is not { ItemId: > 0 } item) return;
        e.Handled = true;
        if (Game.Hover.RefreshCursorItem() is { Mode: CursorMode.HoldingItem })
        {
            Status(StashQolClientLang.T("Put the held item down first.", "请先放下手中的物品。"));
            return;
        }
        // A currency click selects the recipe only. It must never reach the game's use-item handler.
        if (RollingCurrency(item.MetadataPath))
        {
            currency = item.MetadataPath;
            w.Require<ILabel>("currency").Text = Fit(item.BaseName, 32);
            Status(StashQolClientLang.T("Now click the item you want to roll.", "现在点击你想重铸的物品。"));
            return;
        }
        choosing = false;
        capturedTarget = new(tab, Locate(item), currency, Guid.NewGuid());
        Status(StashQolClientLang.T("Checking the item and available currency…", "正在检查物品与可用通货…"));
        context.Net.Send(capturedTarget);
    }

    private static bool RollingCurrency(string path) => path is StashQolProtocol.ChaosOrbMetadata
        or "Metadata/Items/Currency/CurrencyRerollMagic" or "Metadata/Items/Currency/CurrencyUpgradeToRare"
        or "Metadata/Items/Currency/CurrencyUpgradeToMagic" or "Metadata/Items/Currency/CurrencyAddModToMagic"
        or "Metadata/Items/Currency/CurrencyConvertToNormal" or "Metadata/Items/Currency/CurrencyUpgradeMagicToRare"
        or "Metadata/Items/Currency/CurrencyAddModToRare" or "Metadata/Items/Currency/CurrencyRemoveMod"
        or "Metadata/Items/Currency/CurrencyRerollSocketColours" or "Metadata/Items/Currency/CurrencyRerollSocketNumbers"
        or "Metadata/Items/Currency/CurrencyRerollSocketLinks";

    private void ClearCapture()
    {
        approval = null;
        capturedTarget = null;
        choosing = false;
        currency = StashQolProtocol.ChaosOrbMetadata;
    }

    private void ConfigureRegex(IUiWindow w)
    {
        var pattern = w.Require<ITextBox>("pattern");
        var limit = w.Require<ITextBox>("limit");
        pattern.MaxLength = 257; // Keep one overflow character to reject a truncated pattern.
        limit.MaxLength = 4;
        pattern.Text = "";
        limit.Text = Math.Min(20, settings!.MaxRegexRolls).ToString(CultureInfo.InvariantCulture);
        SetChecked(w.Require<ICheckBox>("ignoreCase"), true);
        SetChecked(w.Require<ICheckBox>("fullCard"), false);
        w.Require<ILabel>("target").Text = StashQolClientLang.T("Choose an item to roll", "选择要重铸的物品");
        w.Require<ILabel>("currency").Text = StashQolClientLang.T("Chaos Orb", "混沌石");
        w.Require<IButton>("cancel").Clicked += CloseDialog;
        w.Require<IButton>("choose").Clicked += () =>
        {
            ClearCapture();
            choosing = true;
            w.Require<ILabel>("target").Text = StashQolClientLang.T("Waiting for your selection", "等待你的选择");
            w.Require<ILabel>("currency").Text = StashQolClientLang.T("Chaos Orb", "混沌石");
            RefreshBudget();
            Status(StashQolClientLang.T("Click an item to use Chaos Orbs. To change currency, click its stack before the target.", "点击物品以使用混沌石。要更换通货，请先点击其堆叠，再点击目标。"));
        };
        w.Require<IButton>("roll").Clicked += Roll;
        limit.TextChanged += _ => RefreshBudget();
        pattern.TextChanged += _ => RefreshBudget();
        RefreshBudget();
        Status(StashQolClientLang.T("Enter a regular expression above and choose an item.", "在上方输入正则表达式并选择一件物品。"));
    }

    private static void SetChecked(ICheckBox box, bool value)
    {
        // Read native state first. LECE can reuse a hidden control from a previous mount.
        if (box.IsChecked != value) box.IsChecked = value;
    }

    private void Captured(CaptureNotification note)
    {
        if (feature != "regex" || dialog is not { IsOpen: true } w || capturedTarget?.RequestId != note.RequestId ||
            capturedTarget.Tab != Selected()) return;
        approval = note;
        w.Require<ILabel>("target").Text = Fit(note.Name, 31);
        w.Require<ILabel>("currency").Text = $"{note.Currency} · {note.Available} available";
        RefreshBudget();
        Status(StashQolClientLang.T("An existing match costs nothing.", "已匹配的结果不消耗通货。"));
    }

    private void RefreshBudget()
    {
        if (feature != "regex" || dialog is not { IsOpen: true } w || settings is null) return;
        int.TryParse(w.Require<ITextBox>("limit").Text, out int limit);
        int spend = Math.Clamp(limit, 0, Math.Min(settings.MaxRegexRolls, approval?.Available ?? 0));
        w.Require<ILabel>("cap").Text = $"Server limit · {settings.MaxRegexRolls}";
        w.Require<ILabel>("preview").Text = approval is null ? StashQolClientLang.T("Choose a target to check the cost.", "选择目标以查看消耗。")
            : $"Maximum spend · {spend} × {approval.Currency}";
        w.Require<IButton>("roll").Enabled = approval is not null && limit > 0 &&
            !string.IsNullOrWhiteSpace(w.Require<ITextBox>("pattern").Text);
    }

    private void Roll()
    {
        if (dialog is not { IsOpen: true } w || settings is null || capturedTarget is not { } captured ||
            approval is null || captured.Tab != Selected()) return;
        string pattern = w.Require<ITextBox>("pattern").Text;
        if (pattern.Length > 256) { Status(StashQolClientLang.T("Use a pattern of 256 characters or fewer.", "请使用不超过 256 个字符的模式。")); return; }
        if (string.IsNullOrWhiteSpace(pattern) || !int.TryParse(w.Require<ITextBox>("limit").Text, out int n) || n < 1)
        {
            Status(StashQolClientLang.T("Enter a pattern and a positive roll limit.", "请输入模式与正数重铸上限。"));
            return;
        }
        bool ignore = w.Require<ICheckBox>("ignoreCase").IsChecked;
        try { _ = new Regex(pattern, RegexOptions.CultureInvariant | (ignore ? RegexOptions.IgnoreCase : 0),
            TimeSpan.FromMilliseconds(StashQolProtocol.RegexTimeoutMilliseconds)); }
        catch (ArgumentException) { Status(StashQolClientLang.T("Invalid regular expression. Check the pattern.", "正则表达式无效，请检查模式。")); return; }
        var request = new RollUntilRegexRequest(captured.Tab, captured.Target, approval.Revision,
            captured.CurrencyMetadataPath, pattern, Math.Min(n, settings.MaxRegexRolls), ignore,
            w.Require<ICheckBox>("fullCard").IsChecked);
        ClearCapture();
        RefreshBudget();
        w.Require<ILabel>("target").Text = StashQolClientLang.T("Choose again to roll another item", "再次选择以重铸另一件物品");
        w.Require<ILabel>("currency").Text = "";
        Status(StashQolClientLang.T("Checking for a match…", "正在检查匹配…"));
        context.Net.Send(request);
    }

    // LECE TextBox is single-line. Keep the full pasted code outside the native edit buffer and
    // scroll a bounded four-line view. A typed edit replaces the pasted payload.
    private const int LineWidth = 42;

    private void ConfigurePlan(IUiWindow w)
    {
        var box = w.Require<ITextBox>("payload");
        box.MaxLength = StashQolProtocol.MaxPobCharacters;
        box.Text = "";
        box.TextChanged += value =>
        {
            if (pasting) return;
            payload = value;
            pending = null;
            Preview(0);
        };
        w.Require<IButton>("paste").Clicked += Paste;
        w.Require<IButton>("import").Clicked += () => PlanAction("import");
        w.Require<IButton>("clear").Clicked += () => PlanAction("clear");
        w.Require<IButton>("toggle").Clicked += () => PlanAction("toggle");
        w.Require<ICheckBox>("autoApply").CheckedChanged += _ => pending = null;
        RefreshPlan();
        Preview(0);
        Status(StashQolClientLang.T("Paste with Ctrl+V or type a node list. Scroll the preview with the mouse wheel.", "用 Ctrl+V 粘贴或输入节点列表。用鼠标滚轮滚动预览。"));
    }

    private void RefreshPlan()
    {
        if (feature != "pob" || dialog is not { IsOpen: true } w || settings is null) return;
        pending = null;
        var auto = w.Require<ICheckBox>("autoApply");
        auto.IsEnabled = settings.PobAutoApplyOnLevelUp;
        SetChecked(auto, settings.PlanAutoApply && settings.PobAutoApplyOnLevelUp);
        w.Require<IButton>("toggle").Enabled = settings.PobAutoApplyOnLevelUp && settings.PlanNodes > 0;
        w.Require<IButton>("clear").Enabled = settings.PlanNodes > 0;
        w.Require<ILabel>("summary").Text = $"{settings.PlanNodes} planned nodes · " +
            (!settings.PobAutoApplyOnLevelUp ? StashQolClientLang.T("Auto-apply disabled by server", "服务器已禁用自动应用") : settings.PlanAutoApply ? StashQolClientLang.T("Auto-apply on", "自动应用开启") : StashQolClientLang.T("Auto-apply off", "自动应用关闭"));
    }

    private void Paste()
    {
        if (dialog is not { IsOpen: true } w) return;
        string value = Game.Clipboard.GetText()?.Trim() ?? "";
        if (value.Length is 0 or > StashQolProtocol.MaxPobCharacters)
        {
            pending = null;
            payload = "";
            w.Require<ITextBox>("payload").Text = "";
            Preview(0);
            Status(StashQolClientLang.T("Paste a non-empty plan of up to 1,048,576 characters.", "粘贴非空方案，最多 1,048,576 个字符。"));
            return;
        }
        pasting = true;
        try { w.Require<ITextBox>("payload").Text = ""; }
        finally { pasting = false; }
        payload = value;
        pending = null;
        Preview(0);
        Status($"Pasted {value.Length:N0} characters. Scroll to review.");
    }

    private void Preview(int offset)
    {
        if (dialog is not { IsOpen: true } w) return;
        previewOffset = Math.Clamp(offset, 0, Math.Max(payload.Length - 4 * LineWidth, 0));
        for (int i = 0; i < 4; i++)
        {
            int start = Math.Min(payload.Length, previewOffset + i * LineWidth);
            w.Require<ILabel>("line" + i).Text = payload.Substring(start, Math.Min(LineWidth, payload.Length - start))
                .Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
        }
        w.Require<IButton>("import").Enabled = !string.IsNullOrWhiteSpace(payload);
    }

    private void PlanAction(string action)
    {
        if (settings is null || dialog is not { IsOpen: true } w || Selected() != tab) return;
        if (action == "import" && string.IsNullOrWhiteSpace(payload)) { Status(StashQolClientLang.T("Enter a plan first.", "请先输入方案。")); return; }
        if (settings.PlanNodes > 0 && action != "toggle" && pending != action)
        {
            pending = action;
            Status(action == "clear" ? StashQolClientLang.T("Click Clear plan again to forget the saved plan. Allocated points stay spent.", "再次点击「清除方案」可忘记已保存方案。已分配的天赋点不会退还。")
                : StashQolClientLang.T("Click Import plan again to replace the saved plan and spend available points.", "再次点击「导入方案」可替换已保存方案并消耗可用天赋点。"));
            return;
        }
        pending = null;
        bool auto = settings.PobAutoApplyOnLevelUp && w.Require<ICheckBox>("autoApply").IsChecked;
        switch (action)
        {
            case "clear": context.Net.Send(new PobClearPlanRequest(true)); break;
            case "toggle": context.Net.Send(new PobToggleAutoApplyRequest(auto)); break;
            case "import": context.Net.Send(new PobImportRequest(payload, auto, true)); break;
        }
    }
}
