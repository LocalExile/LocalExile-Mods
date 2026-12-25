using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.PassiveLoadouts.Client;

/// <summary>
/// LECE client half of <c>passiveloadouts</c>: a tab per loadout across the top of the passive skill tree window
/// (<see cref="ScreenSlot.PassiveTreeHeader"/>), the active one in brackets, and an inline rename control.
/// A click asks the server (the mod's channel); the server switches, saves, redraws the tree and answers with the
/// loadouts again. Without this half the server's /tree command does the same.
/// </summary>
public sealed class PassiveLoadoutsClientMod : IClientMod
{
    const int MaxTabs = PassiveLoadoutsProtocol.Count;
    const int MaxNameLength = PassiveLoadoutsProtocol.MaxNameLength;
    const float Spacing = 6f;
    const int RenameBoxWidth = 240;
    // SetPosition places each tab's centre relative to PassiveTitleBar's centre (1600-high virtual space; the title
    // bar is 163 tall and its stock controls end at Y = 123, so RowY = 61 puts the 34-high tabs at Y = 126..160,
    // inside the title bar's bounds and clear of every stock control).
    const float RowCentreX = 0f;
    const float RowY = 61f;
    // Inventory panel tabs: stacked vertically in the empty space between the helmet and offhand slots (above the amulet).
    const float InvTabWidth = 120f;
    const float InvTabHeight = 28f;
    const float InvSpacing = 4f;
    const float InvColumnX = 152f;
    const float InvTargetTopY = 166f;

    IClientContext? _context;
    readonly List<ISlotAttachment> _tabs = [];
    readonly List<ISlotAttachment> _invTabs = [];
    LoadoutsState? _state;
    int? _renaming;
    IDisposable? _renameOverlay;
    ITextBox? _renameBox;
    Action<string>? _onSubmitted;
    long _renameSeq;
    volatile bool _unloading;

    int _zhState; // 0 = unknown, 1 = English/non-Chinese, 2 = Simplified Chinese
    int _zhGeneration;
    long _zhNextAttempt;
    int _zhRetries;
    readonly object _zhGate = new();
    const long ZhRetryMs = 2000;
    const int MaxZhRetries = 120;

    static bool IsSimplifiedClientLanguage(string? lang)
    {
        string l = (lang ?? string.Empty).Trim();
        if (string.Equals(l, "Simplified Chinese", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-Hans", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-CN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l, "zh-SG", StringComparison.OrdinalIgnoreCase)) return true;
        const string prefix = "zh-Hans-";
        return l.Length > prefix.Length && l.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && l[prefix.Length] != '-';
    }

    static bool HasKanaOrHangul(char ch)
    {
        return ch is >= '\u3040' and <= '\u30ff' or >= '\u3130' and <= '\u318f' or >= '\uac00' and <= '\ud7af'
            or >= '\u31f0' and <= '\u31ff' or >= '\uff65' and <= '\uffdc';
    }

    bool IsZh()
    {
        lock (_zhGate)
        {
            int state = Volatile.Read(ref _zhState);
            if (state != 0) return state == 2;
            long now = Environment.TickCount64;
            long claimed = Interlocked.Read(ref _zhNextAttempt);
            while (true)
            {
                if (now < claimed) return false;
                long prior = Interlocked.CompareExchange(ref _zhNextAttempt, now + ZhRetryMs, claimed);
                if (prior == claimed) break;
                claimed = prior;
            }
            int generation = Volatile.Read(ref _zhGeneration);
            try
            {
                var context = _context;
                var tables = context?.Game.DatTables;
                if (tables is null) return RetryZh(generation);
                string lang = (tables.ActiveLanguage ?? string.Empty).Trim();
                if (IsSimplifiedClientLanguage(lang)) { PublishZh(generation, 2); return true; }
                if (!IsEnglishLanguage(lang))
                {
                    PublishZh(generation, 1); return false;
                }
                // LECE's ActiveLanguage may still say "English" while a Chinese table set is mounted: scan the currency
                // rows in BaseItemTypes and only latch English once the scan actually saw rows and none were Simplified.
                var baseTypes = tables.GetTable("BaseItemTypes");
                if (baseTypes is null) return RetryZh(generation);
                bool any = false, sawSimplified = false, sawTraditional = false, otherScript = false;
                foreach (IDatRow row in baseTypes.Rows)
                {
                    string? id = row.GetString("Id");
                    if (id is null || !id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                        || id.StartsWith("Metadata/Items/Currency/Mods/", StringComparison.OrdinalIgnoreCase)) continue;
                    string? name = row.GetString("Name");
                    if (string.IsNullOrEmpty(name)) continue;
                    any = true;
                    foreach (char ch in name)
                    {
                        if (HasKanaOrHangul(ch)) otherScript = true;
                        else if (IsTraditionalOnly(ch)) sawTraditional = true;
                        else if (IsSimplifiedOnly(ch)) sawSimplified = true;
                    }
                    if (otherScript || sawTraditional) break;
                }
                if (!any) return RetryZh(generation);
                bool result = sawSimplified && !sawTraditional && !otherScript;
                PublishZh(generation, result ? 2 : 1);
                return result;
            }
            catch { return RetryZh(generation); }
        }
    }

    static bool IsEnglishLanguage(string l) =>
        l.Length == 0
        || l.Equals("English", StringComparison.OrdinalIgnoreCase)
        || l.Equals("en", StringComparison.OrdinalIgnoreCase)
        || (l.Length > 3 && (l.StartsWith("en-", StringComparison.OrdinalIgnoreCase) || l.StartsWith("en_", StringComparison.OrdinalIgnoreCase))
            && l[3] is not ('-' or '_'));

    bool RetryZh(int generation)
    {
        if (Volatile.Read(ref _zhGeneration) != generation || _context is null) return false;
        if (++_zhRetries > MaxZhRetries) Volatile.Write(ref _zhState, 1);
        return false;
    }

    void PublishZh(int generation, int state)
    {
        if (Volatile.Read(ref _zhGeneration) == generation && _context is not null)
            Volatile.Write(ref _zhState, state);
    }

    static bool IsSimplifiedOnly(char ch) => "货质变圣远剥锁贤园卫岛屿镜遗骤异图鉴轴赏强击驱发银铁宝钻册验试选择实装饰传统语简".IndexOf(ch) >= 0;
    static bool IsTraditionalOnly(char ch) => "貨質變聖遠剝鎖賢園衛島嶼鏡遺驟異圖鑑軸賞強擊驅發銀鐵寶鑽冊驗試選擇實裝飾傳統語簡".IndexOf(ch) >= 0;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (ReferenceEquals(Volatile.Read(ref _context), context)) return;
        Unload();
        lock (_zhGate)
        {
            Interlocked.Increment(ref _zhGeneration);
            _context = context;
            Volatile.Write(ref _zhState, 0);
            _zhRetries = 0;
            Interlocked.Exchange(ref _zhNextAttempt, 0);
        }
        _unloading = false;
        context.TrackDisposable(context.Net.On<LoadoutsState>(state => OnGameThread(() => Show(state))));
        context.Game.Screens.ScreenChanged += OnScreenChanged;
        // A reload while a panel is open: ask now.
        if (context.Game.Screens.IsInGame) context.Net.Send(new LoadoutsRequest());
        context.Logger.Info("Passive Loadouts client loaded (tabs on passive tree and inventory).");
    }

    public void Unload()
    {
        _unloading = true;
        IClientContext? ctx;
        lock (_zhGate)
        {
            ctx = _context;
            Interlocked.Increment(ref _zhGeneration);
            Volatile.Write(ref _zhState, 0);
            _zhRetries = 0;
            Interlocked.Exchange(ref _zhNextAttempt, 0);
            _context = null;
        }
        if (ctx is not null) ctx.Game.Screens.ScreenChanged -= OnScreenChanged;
        Clear();
        ClearInventoryTabs();
        _state = null;
        _renaming = null;
    }

    void OnScreenChanged(ScreenChangedEventArgs e)
    {
        if (e.Panel == GamePanel.Inventory)
        {
            if (e.IsOpen) _context?.Net.Send(new LoadoutsRequest());
            return;
        }
        if (e.Panel != GamePanel.PassiveTree) return;
        if (e.IsOpen)
        {
            _renaming = null;
            _context?.Net.Send(new LoadoutsRequest());
        }
        else if (_renaming is not null)
        {
            _renaming = null;
            OnGameThread(Render);
        }
    }

    void OnGameThread(Action action)
    {
        if (_unloading || _context is not { } ctx) return;
        if (ctx.Scheduler.IsOnGameThread) { action(); return; }
        ctx.Scheduler.RunOnGameThread(() => { if (!_unloading) action(); });
    }

    void UnbindBox()
    {
        if (_renameBox is not null && _onSubmitted is not null) _renameBox.Submitted -= _onSubmitted;
        _onSubmitted = null;
        _renameBox = null;
    }

    void Clear()
    {
        UnbindBox();
        foreach (var tab in _tabs) tab.Dispose();
        _tabs.Clear();
        _renameOverlay?.Dispose();
        _renameOverlay = null;
    }

    void ClearInventoryTabs()
    {
        foreach (var tab in _invTabs) tab.Dispose();
        _invTabs.Clear();
    }

    static float WidthOf(string text) => Math.Clamp(text.Length * 15f + 36f, 64f, 260f);

    /// <summary>The tabs again, from the server's loadouts: removed and registered anew, so names, order and the active
    /// mark always match it.</summary>
    void Show(LoadoutsState state)
    {
        if (_context is null || state?.Names is not { Count: MaxTabs } || (uint)state.Active >= MaxTabs
            || state.Names.Any(n => n is null || !PassiveLoadoutsProtocol.ValidName(n))) return;
        bool same = _state is { } old && old.Active == state.Active && old.Names.SequenceEqual(state.Names);
        if (same && _renameOverlay is null && _renaming is null && _tabs.Count > 0 && _invTabs.Count > 0) return;
        _state = state;
        _renaming = null;
        Render();
        RenderInventoryTabs();
    }

    void SubmitRename(int index, string? rawText)
    {
        if (_context is not { } ctx || _state is not { } state || _renaming != index) return;
        string trimmed = (rawText ?? "").Trim();
        _renaming = null;
        if (trimmed.Length == 0 || (index >= 0 && index < state.Names.Count && trimmed == state.Names[index]))
        {
            ctx.Scheduler.RunOnGameThread(() => { if (!_unloading) Render(); });
            return;
        }
        ctx.Net.Send(new LoadoutRename(index, trimmed));
        ctx.Scheduler.RunOnGameThread(() => { if (!_unloading && _renameOverlay is not null) Render(); });
    }

    void Render()
    {
        if (_context is not { } ctx || _state is not { } state) return;
        Clear();
        var screens = ctx.Game.Screens;

        if (_renaming is int ren && ren >= 0 && ren < state.Names.Count)
        {
            long seq = ++_renameSeq;
            string virtualPath = $"Metadata/UI/Mods/PassiveLoadouts/Rename_{seq}.ui";
            string uiSource =
                "// Passive Loadouts rename input\n" +
                "<DEFINITIONS>\n\n" +
                "begin Frame\n" +
                $"\tid = slot_passiveloadouts_rename_{seq};\n" +
                $"\tsize = {RenameBoxWidth}, 34;\n" +
                "\tvisible = true;\n" +
                "\tmouse_enabled = true;\n\n" +
                "\tbegin TextBox\n" +
                "\t\tid = name_box;\n" +
                "\t\tlocation = 0, 0;\n" +
                $"\t\tsize = {RenameBoxWidth}, 34;\n" +
                "\t\tfont = Fonts.Normal;\n" +
                "\t\tforeground_colour = rgb( 245, 245, 245 );\n" +
                "\t\tbackground_colour = argb( 230, 8, 9, 13 );\n" +
                "\t\tpixel_border_colour = rgb( 120, 96, 68 );\n" +
                "\t\tcaret_colour = Colours.White;\n" +
                "\tend\n" +
                "end\n";
            _renameOverlay = ctx.Game.Files.RegisterVirtualTextFile(virtualPath, uiSource, priority: 100);

            const float saveW = 88f, cancelW = 104f;
            float totalW = RenameBoxWidth + Spacing + saveW + Spacing + cancelW;
            float left = RowCentreX - totalW / 2f;

            void BindBox(IUiControl control)
            {
                control.SetPosition(left + RenameBoxWidth / 2f, RowY);
                if (control.Find<ITextBox>("name_box") is { } box)
                {
                    UnbindBox();
                    box.MaxLength = MaxNameLength;
                    box.Text = state.Names[ren];
                    _renameBox = box;
                    _onSubmitted = text => SubmitRename(ren, text);
                    box.Submitted += _onSubmitted;
                }
            }

            var boxSlot = screens.RegisterSlot(ScreenSlot.PassiveTreeHeader, "passiveloadouts.rename", virtualPath,
                new SlotAttachmentOptions(Order: 100, Width: RenameBoxWidth, Height: 34f, Spacing: Spacing));
            boxSlot.Mounted += BindBox;
            if (boxSlot.Control is { } mountedBox) BindBox(mountedBox);
            _tabs.Add(boxSlot);

            float saveCenter = left + RenameBoxWidth + Spacing + saveW / 2f;
            bool zh = IsZh();
            var saveSlot = screens.RegisterSlotButton(ScreenSlot.PassiveTreeHeader, "passiveloadouts.rename.save", zh ? "保存" : "Save",
                () => SubmitRename(ren, _renameBox?.Text),
                new SlotAttachmentOptions(Order: 101, Width: saveW, Height: 34f, Spacing: Spacing));
            saveSlot.Mounted += c => c.SetPosition(saveCenter, RowY);
            if (saveSlot.Control is { } mountedSave) mountedSave.SetPosition(saveCenter, RowY);
            _tabs.Add(saveSlot);

            float cancelCenter = left + RenameBoxWidth + Spacing + saveW + Spacing + cancelW / 2f;
            var cancelSlot = screens.RegisterSlotButton(ScreenSlot.PassiveTreeHeader, "passiveloadouts.rename.cancel", zh ? "取消" : "Cancel",
                () =>
                {
                    _renaming = null;
                    ctx.Scheduler.RunOnGameThread(() => { if (!_unloading) Render(); });
                },
                new SlotAttachmentOptions(Order: 102, Width: cancelW, Height: 34f, Spacing: Spacing));
            cancelSlot.Mounted += c => c.SetPosition(cancelCenter, RowY);
            if (cancelSlot.Control is { } mountedCancel) mountedCancel.SetPosition(cancelCenter, RowY);
            _tabs.Add(cancelSlot);
            return;
        }

        var items = new List<(string Id, string Text, float Width, Action Click)>();
        int shown = Math.Min(state.Names.Count, MaxTabs);
        for (int i = 0; i < shown; i++)
        {
            int index = i;
            bool active = i == state.Active;
            string text = active ? $"[ {state.Names[i]} ]" : state.Names[i];
            Action click = active
                ? () =>
                {
                    _renaming = index;
                    ctx.Scheduler.RunOnGameThread(() => { if (!_unloading) Render(); });
                }
                : () => { if (_state is { } s && index != s.Active) ctx.Net.Send(new LoadoutSwitch(index)); };
            items.Add(($"passiveloadouts.tab{i}", text, WidthOf(text), click));
        }

        if (items.Count == 0) return;
        float totalWidth = items.Sum(it => it.Width) + Spacing * (items.Count - 1);
        float x = RowCentreX - totalWidth / 2f;
        for (int i = 0; i < items.Count; i++)
        {
            var (id, text, width, click) = items[i];
            var tab = screens.RegisterSlotButton(ScreenSlot.PassiveTreeHeader, id, text, click,
                new SlotAttachmentOptions(Order: 100 + i, Width: width, Height: 34f, Spacing: Spacing));
            float centerX = x + width / 2f;
            tab.Mounted += control => control.SetPosition(centerX, RowY);
            if (tab.Control is { } mounted) mounted.SetPosition(centerX, RowY);
            _tabs.Add(tab);
            x += width + Spacing;
        }
    }

    void RenderInventoryTabs()
    {
        if (_context is not { } ctx || _state is not { } state) return;
        ClearInventoryTabs();
        int shown = Math.Min(state.Names.Count, MaxTabs);
        if (shown == 0) return;

        var screens = ctx.Game.Screens;

        static void PlaceInInventory(IUiControl control, float centerX, float targetTopY)
        {
            float cy = -440f;
            if (control.Parent is { Rect: var pr } && pr.Height > 0f)
            {
                float top = Math.Max(pr.Y + 4f, targetTopY);
                cy = top + InvTabHeight / 2f - (pr.Y + pr.Height / 2f);
            }
            control.SetPosition(centerX, cy);
        }

        for (int i = 0; i < shown; i++)
        {
            int index = i;
            bool active = i == state.Active;
            string name = state.Names[i];
            if (name.Length > 10) name = name[..9] + "..";
            string text = active ? $"[{name}]" : name;
            float topY = InvTargetTopY + i * (InvTabHeight + InvSpacing);

            var tab = screens.RegisterSlotButton(ScreenSlot.InventoryToolbar, $"passiveloadouts.inv.tab{i}", text,
                () => { if (_state is { } s && index != s.Active) ctx.Net.Send(new LoadoutSwitch(index)); },
                new SlotAttachmentOptions(Order: 100 + i, Width: InvTabWidth, Height: InvTabHeight, Spacing: InvSpacing));
            tab.Mounted += control => PlaceInInventory(control, InvColumnX, topY);
            if (tab.Control is { } mounted) PlaceInInventory(mounted, InvColumnX, topY);
            _invTabs.Add(tab);
        }
    }
}
