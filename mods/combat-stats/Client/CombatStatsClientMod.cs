using System.Globalization;
using System.Text.Json;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.CombatStats.Client;

/// <summary>Client prefs, saved through the mod's settings service (user-settings.json).</summary>
public sealed record MeterPrefs
{
    public bool ShowMeter { get; init; } = true;
    public bool Locked { get; init; }
    public bool Collapsed { get; init; }
    public bool ShowDetails { get; init; }

    // Path of Building numbers per source name, typed in the Dealt tab's comparison.
    public Dictionary<string, PobEntry> Pob { get; init; } = new();
}

/// <summary>The Path of Building numbers for one source: average hit, cast or attack rate, crit chance (%) and total DPS.</summary>
public sealed record PobEntry
{
    public float AvgHit { get; init; }
    public float Rate { get; init; }
    public float CritPct { get; init; }
    public float TotalDps { get; init; }
}

/// <summary>
/// LECE client half of <c>combat-stats</c>. Draws the movable DPS meter window (always on, hidden only by its prefs) and
/// the Overlay "DPS" tab. The numbers come from the server snapshot; this only shows them and sorts the tables.
/// Without the Overlay mod the tab is not shown; the meter still draws.
/// </summary>
public sealed class CombatStatsClientMod : IClientMod
{
    const string TabId = "combat-stats.tab";
    const string MeterId = "combat-stats.meter";
    const string MeterTitle = "DPS Meter";
    const string MeterIdSuffix = "###combat-stats.meter";
    const string DetailsId = "combat-stats.details";
    const int MeterSources = 6;

    // One row of a breakdown table, computed from the snapshot.
    readonly record struct Row(string Name, double Damage, double Dps, double Share, double Hits, double CritRate,
        double AvgHit, double MaxHit, string MainType);

    static readonly (string Title, string Group)[] Breakdowns =
    [
        ("By damage type", "type"), ("By kind", "kind"), ("By origin", "origin"), ("By target", "target"),
    ];

    readonly object _gate = new();
    IClientContext? _ctx;
    JsonDocument? _doc;
    MeterPrefs _prefs = new();
    bool _showLast;

    public void Load(IClientContext context)
    {
        _ctx = context;
        IOverlayService overlay = context.Game.Overlay;
        _prefs = context.Settings.Load<MeterPrefs>();
        context.TrackDisposable(context.Net.On<CombatSnapshot>(s => Receive(s.Json), CombatProtocol.SnapshotType));
        context.TrackDisposable(context.Net.On<CombatMeterCommand>(c => OnMeterCommand(c.Action), CombatProtocol.MeterCommandType));
        context.TrackDisposable(overlay.RegisterTab(
            new OverlayTabDescriptor(Id: TabId, Label: "Combat Stats", Group: "MODS", Order: 50,
                Summary: "Combat statistics: damage dealt, hit inspector, damage over time, Path of Building comparison and tests.",
                OwnerModId: CombatProtocol.ModId),
            DrawTab));
        context.TrackDisposable(overlay.RegisterRenderer(MeterId, DrawMeter, priority: 30, drawWhenHidden: true));
        // The Dealt / Taken / Recovery tabs in a window of their own, so they do not need the Overlay mod's tab hub.
        context.TrackDisposable(overlay.RegisterRenderer(DetailsId, DrawDetails, priority: 31, drawWhenHidden: true));
        try { context.Net.Send(new CombatRequest(), CombatProtocol.RequestType); }
        catch (InvalidOperationException) { /* not connected yet; the server pushes snapshots once it sees damage */ }
        context.Logger.Info("Combat Stats client plugin loaded (DPS meter and Combat Stats tab).");
    }

    public void Unload()
    {
        lock (_gate)
        {
            _doc?.Dispose();
            _doc = null;
        }
    }

    // Network thread: parse, then swap under the lock. Drawing holds the same lock while it reads the document.
    void Receive(string json)
    {
        JsonDocument next;
        try { next = JsonDocument.Parse(json); }
        catch (JsonException) { return; }
        JsonDocument? old;
        lock (_gate)
        {
            old = _doc;
            _doc = next;
        }
        old?.Dispose();
    }

    // Server "/dps window" or "/combat window": toggles or sets the meter, then saves the pref.
    void OnMeterCommand(string action)
    {
        lock (_gate)
        {
            bool show = action switch { "show" => true, "hide" => false, _ => !_prefs.ShowMeter };
            SetPrefs(_prefs with { ShowMeter = show });
        }
    }

    void SetPrefs(MeterPrefs next)
    {
        _prefs = next;
        _ctx?.Settings.Save(next);
    }

    void SendCommand(string action)
    {
        try { _ctx?.Net.Send(new CombatCommand(action), CombatProtocol.CommandType); }
        catch (InvalidOperationException) { /* not connected */ }
    }

    // The encounter to show: the current one, or the last finished one (preferLast picks the last when it exists).
    static bool Pick(JsonElement root, bool preferLast, out JsonElement encounter, out bool active)
    {
        active = root.TryGetProperty("active", out var a) && a.ValueKind == JsonValueKind.True;
        bool hasCurrent = root.TryGetProperty("current", out var cur) && cur.ValueKind == JsonValueKind.Object;
        bool hasLast = root.TryGetProperty("last", out var last) && last.ValueKind == JsonValueKind.Object;
        if (preferLast && hasLast) { encounter = last; active = false; return true; }
        if (hasCurrent) { encounter = cur; return true; }
        if (hasLast) { encounter = last; active = false; return true; }
        encounter = default;
        return false;
    }

    static double Num(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;

    static string Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    static JsonElement Child(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) ? v : default;

    // The inspector entry of one source in an encounter (the server sends it for the top sources with direct hits).
    static bool FindInspect(JsonElement e, string source, out JsonElement entry)
    {
        if (Child(e, "inspect") is { ValueKind: JsonValueKind.Array } list)
        {
            foreach (var item in list.EnumerateArray())
            {
                if (Str(item, "key") != source) continue;
                entry = item;
                return true;
            }
        }
        entry = default;
        return false;
    }

    static string Short(double value)
    {
        if (value >= 1_000_000) return (value / 1_000_000).ToString("0.0", CultureInfo.InvariantCulture) + "M";
        if (value >= 1_000) return (value / 1_000).ToString("0.0", CultureInfo.InvariantCulture) + "k";
        return Math.Round(value).ToString("0", CultureInfo.InvariantCulture);
    }

    static string Percent(double fraction) => (fraction * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    static uint TypeColor(string type) => type switch
    {
        "Physical" or "Bleed" => OverlayColors.Rgba(205, 205, 212, 255),
        "Fire" or "Ignite" => OverlayColors.Rgba(238, 112, 42, 255),
        "Cold" => OverlayColors.Rgba(112, 192, 242, 255),
        "Lightning" => OverlayColors.Rgba(246, 222, 84, 255),
        "Chaos" or "Poison" => OverlayColors.Rgba(172, 92, 214, 255),
        _ => OverlayColors.Rgba(128, 128, 138, 255),
    };

    // Rows of one breakdown group, in the order the server sent them (damage, descending).
    static List<Row> ReadRows(JsonElement e, string group, double total)
    {
        var rows = new List<Row>();
        if (!e.TryGetProperty("groups", out var groups) || !groups.TryGetProperty(group, out var items)) return rows;
        foreach (var r in items.EnumerateArray())
        {
            double damage = Num(r, "damage");
            double hits = Num(r, "hits");
            string mainType = Str(r, "mainType");
            rows.Add(new Row(
                Name: Str(r, "key"),
                Damage: damage,
                Dps: Num(r, "dps"),
                Share: total > 0 ? damage / total : 0,
                Hits: hits,
                CritRate: hits > 0 ? Num(r, "crits") / hits : 0,
                AvgHit: hits > 0 ? damage / hits : 0,
                MaxHit: Num(r, "maxHit"),
                MainType: mainType.Length > 0 ? mainType : "Untyped"));
        }
        return rows;
    }

    static double Column(in Row r, int index) => index switch
    {
        1 => r.Damage,
        2 => r.Dps,
        3 => r.Share,
        4 => r.Hits,
        5 => r.CritRate,
        6 => r.AvgHit,
        7 => r.MaxHit,
        _ => 0,
    };

    // Applies the table's sort specs (first column is the primary key); the default is damage, descending.
    static void SortRows(List<Row> rows, OverlayTableSortSpecs specs)
    {
        rows.Sort((a, b) =>
        {
            foreach (var c in specs.Specs)
            {
                int cmp = c.ColumnIndex == 0
                    ? string.CompareOrdinal(a.Name, b.Name)
                    : Column(a, c.ColumnIndex).CompareTo(Column(b, c.ColumnIndex));
                if (cmp != 0) return c.Direction == OverlaySortDirection.Descending ? -cmp : cmp;
            }
            if (specs.Specs.Count == 0 && a.Damage != b.Damage) return b.Damage.CompareTo(a.Damage);
            return string.CompareOrdinal(a.Name, b.Name);
        });
    }

    // One sortable table: Name, Damage, DPS, % share, Hits, Crit %, Avg hit, Max hit. Source names are coloured by main type.
    // The Sources table (selectable: clicking a name picks the source for the inspector and comparison).
    void DrawBreakdownTable(IOverlayDraw ui, string id, List<Row> rows, bool colourNames, bool selectable = false)
    {
        ui.BeginTable(id, 8, OverlayTableFlags.Sortable | OverlayTableFlags.RowBg | OverlayTableFlags.Borders, 0f, 0f);
        ui.TableSetupColumn("Name", OverlayTableColumnFlags.None, 0f);
        ui.TableSetupColumn("Damage", OverlayTableColumnFlags.DefaultSort | OverlayTableColumnFlags.PreferSortDescending, 0f);
        ui.TableSetupColumn("DPS", OverlayTableColumnFlags.PreferSortDescending, 0f);
        ui.TableSetupColumn("% share", OverlayTableColumnFlags.PreferSortDescending, 0f);
        ui.TableSetupColumn("Hits", OverlayTableColumnFlags.PreferSortDescending, 0f);
        ui.TableSetupColumn("Crit %", OverlayTableColumnFlags.PreferSortDescending, 0f);
        ui.TableSetupColumn("Avg hit", OverlayTableColumnFlags.PreferSortDescending, 0f);
        ui.TableSetupColumn("Max hit", OverlayTableColumnFlags.PreferSortDescending, 0f);
        ui.TableHeadersRow();
        SortRows(rows, ui.TableGetSortSpecs());
        foreach (var r in rows)
        {
            ui.TableNextRow(0u, 0f);
            ui.TableNextColumn();
            if (selectable)
            {
                if (ui.Selectable(r.Name + "##" + id, _selectedSource == r.Name, OverlaySelectableFlags.SpanAllColumns, 0f, 0f))
                    _selectedSource = r.Name;
            }
            else if (colourNames) ui.TextColored(TypeColor(r.MainType), r.Name);
            else ui.Text(r.Name);
            ui.TableNextColumn(); ui.Text(Short(r.Damage));
            ui.TableNextColumn(); ui.Text(Short(r.Dps));
            ui.TableNextColumn(); ui.Text(Percent(r.Share));
            ui.TableNextColumn(); ui.Text($"{r.Hits:0}");
            ui.TableNextColumn(); ui.Text($"{r.CritRate * 100:0}%");
            ui.TableNextColumn(); ui.Text(Short(r.AvgHit));
            ui.TableNextColumn(); ui.Text(Short(r.MaxHit));
        }
        ui.EndTable();
    }

    static void DrawSourceBar(IOverlayDraw ui, string id, Row r, float barW, float barH, float k)
    {
        uint fill = DarkenFill(TypeColor(r.MainType));
        ui.BeginCanvas(id, barW, barH, OverlayColors.ChipBg);
        ui.CanvasRect(0f, 0f, barW * (float)r.Share, barH, fill, true, 0f);
        OutlinedCanvasText(ui, 6f * k, (barH - 14f * k) / 2f, OverlayColors.Rgba(255, 255, 255, 255),
            $"{r.Name}  {Short(r.Dps)}  {Percent(r.Share)}");
        ui.EndCanvas();
    }

    // Bar fills at about 75% brightness so light labels read on top of them. Alpha is kept.
    static uint DarkenFill(uint abgr)
    {
        byte r = (byte)(abgr & 0xFF), g = (byte)((abgr >> 8) & 0xFF), b = (byte)((abgr >> 16) & 0xFF), a = (byte)(abgr >> 24);
        return OverlayColors.Rgba((byte)(r * 3 / 4), (byte)(g * 3 / 4), (byte)(b * 3 / 4), a);
    }

    // Draws text with an outline: 8 copies at +-1 px in the outline colour, then the text on top.
    // The outline is dark for light text and white for dark text, so the text stays legible on any fill.
    static void OutlinedCanvasText(IOverlayDraw ui, float x, float y, uint color, string text)
    {
        byte r = (byte)(color & 0xFF), g = (byte)((color >> 8) & 0xFF), b = (byte)((color >> 16) & 0xFF);
        double luminance = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
        uint outline = luminance > 0.5 ? OverlayColors.Rgba(0, 0, 0, 217) : OverlayColors.Rgba(255, 255, 255, 217);
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0) ui.CanvasText(x + dx, y + dy, outline, text);
        ui.CanvasText(x, y, color, text);
    }

    static void StatPair(IOverlayDraw ui, string label, string value)
    {
        ui.TableNextColumn(); ui.TextDisabled(label);
        ui.TableNextColumn(); ui.Text(value);
    }

    // Last expanded size of the meter, so expanding again after a collapse restores the user's size.
    float _expandedW, _expandedH;
    bool _wasCollapsed;

    void DrawMeter(IOverlayDraw ui)
    {
        lock (_gate)
        {
            if (!_prefs.ShowMeter) return;
            var st = ui.State;
            if (st.DisplayWidth == 0 || st.DisplayHeight == 0) return;

            float k = Math.Clamp((float)st.DisplayHeight / 1080f, 0.75f, 3f);
            float w = 340f * k;
            float h = 330f * k;
            bool collapsed = _prefs.Collapsed;
            // Default placement only: after the first use ImGui keeps the position and size the user chose (imgui.ini).
            ui.SetNextWindowPos((float)st.DisplayWidth - w - 24f * k, (float)st.DisplayHeight * 0.6f, OverlayCond.FirstUseEver);
            if (!collapsed && _wasCollapsed && _expandedW > 0f)
                ui.SetNextWindowSize(_expandedW, _expandedH, OverlayCond.Always);
            else
                ui.SetNextWindowSize(w, h, OverlayCond.FirstUseEver);
            // Collapsed: the window shrinks to the header row only (header height + top and bottom window padding).
            float headerH = Math.Max(ui.CalcTextSize("Lock", -1f).Y, ui.CalcTextSize("DPS", -1f).Y) + 8f * k;
            if (collapsed)
                ui.SetNextWindowSize(w, headerH + 16f * k, OverlayCond.Always);
            _wasCollapsed = collapsed;
            ui.SetNextWindowBgAlpha(0.55f);
            // No title bar: the header row below carries the collapse toggle, the title, Lock/Unlock and Clear.
            var flags = OverlayWindowFlags.NoTitleBar | OverlayWindowFlags.NoScrollbar | OverlayWindowFlags.NoFocusOnAppearing;
            if (_prefs.Locked)
                flags |= OverlayWindowFlags.NoMove | OverlayWindowFlags.NoResize;

            JsonElement e = default;
            bool active = false;
            bool hasDoc = _doc is not null && Pick(_doc.RootElement, false, out e, out active);
            // The stable ### suffix keeps the ImGui window id fixed while the header text changes.
            bool open = true;
            bool expanded = ui.BeginWindow(MeterTitle + MeterIdSuffix, ref open, flags);
            try
            {
                // Header row, always drawn first.
                if (ui.ArrowButton("##combat-collapse", collapsed ? OverlayDir.Right : OverlayDir.Down))
                    SetPrefs(_prefs with { Collapsed = !collapsed });
                ui.SameLine(0f, 6f * k);
                if (hasDoc) ui.TextColored(OverlayColors.Gold, $"DPS {Short(Num(e, "dps"))}");
                else ui.Text("DPS meter");

                string lockLabel = _prefs.Locked ? "Unlock" : "Lock";
                float btnPad = 8f * k;
                float lockW = ui.CalcTextSize(lockLabel, -1f).X + btnPad;
                float clearW = ui.CalcTextSize("Clear", -1f).X + btnPad;
                float detailsW = ui.CalcTextSize("Details", -1f).X + btnPad;
                float winW = ui.GetWindowSize().X;
                float rightX = winW - 8f * k - (detailsW + 6f * k + lockW + 6f * k + clearW);
                ui.SameLine(0f, 0f);
                ui.SetCursorPosX(rightX);
                if (ui.SmallButton("Details##combat-details"))
                    SetPrefs(_prefs with { ShowDetails = !_prefs.ShowDetails });
                ui.SameLine(0f, 6f * k);
                if (ui.SmallButton(lockLabel + "##combat-lock"))
                    SetPrefs(_prefs with { Locked = !_prefs.Locked });
                ui.SameLine(0f, 6f * k);
                if (ui.SmallButton("Clear##combat-clear")) SendCommand("reset");

                if (!expanded || collapsed) return;
                _expandedW = winW;
                _expandedH = ui.GetWindowSize().Y;

                ui.Separator();
                if (!hasDoc)
                {
                    ui.TextDisabled("Waiting for damage.");
                }
                else
                {
                    double total = Num(e, "damage");
                    ui.SetWindowFontScale(1.6f);
                    ui.TextColored(OverlayColors.Gold, $"{Short(Num(e, "dps"))} DPS");
                    ui.SetWindowFontScale(1f);
                    string time = TimeSpan.FromSeconds(Num(e, "duration")).ToString(@"mm\:ss", CultureInfo.InvariantCulture);
                    ui.Text($"5 s {Short(Num(e, "rollingDps"))} DPS   {time}   {(active ? "live" : "ended")}");
                    ui.Text($"Total {Short(total)}   Kills {Num(e, "kills"):0}");
                    var taken = Child(e, "taken");
                    double healed = HealedPerSecond(e);
                    if (Num(taken, "damage") > 0 || healed > 0)
                        ui.Text($"Taken {Short(Num(taken, "dps"))}/s · Healed {Short(healed)}/s");
                    ui.Separator();

                    var sources = ReadRows(e, "source", total);
                    float barW = w - 16f * k;
                    float barH = 20f * k;
                    int bar = 0;
                    foreach (var r in sources.Take(MeterSources))
                    {
                        DrawSourceBar(ui, "combat-src-" + bar++, r, barW, barH, k);
                    }
                    if (sources.Count > MeterSources) ui.TextDisabled($"+{sources.Count - MeterSources} more sources");
                }
            }
            finally
            {
                ui.EndWindow();
            }
        }
    }

    // Source picked in the Sources table: the inspector and the comparison show it. Null when none is picked.
    string? _selectedSource;
    // The comparison inputs belong to _pobSource; they are loaded from the prefs when the picked source changes.
    string? _pobSource;
    float _pobAvg, _pobRate, _pobCrit, _pobDps;

    void DrawDetails(IOverlayDraw ui)
    {
        lock (_gate)
        {
            if (!_prefs.ShowDetails) return;
            var st = ui.State;
            if (st.DisplayWidth == 0 || st.DisplayHeight == 0) return;
            float k = Math.Clamp((float)st.DisplayHeight / 1080f, 0.75f, 3f);
            ui.SetNextWindowSize(760f * k, 620f * k, OverlayCond.FirstUseEver);
            ui.SetNextWindowPos(80f * k, 120f * k, OverlayCond.FirstUseEver);
            bool open = true;
            bool expanded = ui.BeginWindow("Combat Stats###" + DetailsId, ref open, OverlayWindowFlags.NoFocusOnAppearing);
            try
            {
                if (expanded) DrawTab(ui);
            }
            finally
            {
                ui.EndWindow();
                if (!open) SetPrefs(_prefs with { ShowDetails = false });
            }
        }
    }

    int _tab;

    static bool TabButton(IOverlayDraw ui, string label, bool active)
    {
        ui.PushStyleColor(OverlayStyleColor.Button, active ? OverlayColors.Rgba(72, 52, 26, 255) : OverlayColors.Rgba(24, 21, 25, 240));
        ui.PushStyleColor(OverlayStyleColor.ButtonHovered, active ? OverlayColors.Rgba(96, 70, 36, 255) : OverlayColors.Rgba(44, 37, 32, 245));
        ui.PushStyleColor(OverlayStyleColor.Text, active ? OverlayColors.Gold : OverlayColors.Rgba(200, 180, 140, 255));
        bool clicked = ui.Button(label, 110f, 26f);
        ui.PopStyleColor(3);
        return clicked;
    }

    void DrawTab(IOverlayDraw ui)
    {
        lock (_gate)
        {
            // Our own tab buttons: the SDK's tab bar reports a tab as open only on the frame after it is clicked.
            if (TabButton(ui, "Dealt##combat-tab-dealt", _tab == 0)) _tab = 0;
            ui.SameLine(0f, 6f);
            if (TabButton(ui, "Taken##combat-tab-taken", _tab == 1)) _tab = 1;
            ui.SameLine(0f, 6f);
            if (TabButton(ui, "Recovery##combat-tab-recovery", _tab == 2)) _tab = 2;
            ui.Separator();
            if (_tab == 0) DrawDealt(ui);
            else if (_tab == 1) DrawTaken(ui);
            else DrawRecovery(ui);
        }
    }

    // Recovery sources as the server sends them (GameEvents.PlayerRecovered.Source), with a label and a bar colour.
    static readonly (string Key, string Label, uint Colour)[] RecoverySources =
    [
        ("regen", "Regeneration", OverlayColors.Rgba(90, 200, 120, 255)),
        ("leech", "Leech", OverlayColors.Rgba(200, 70, 110, 255)),
        ("recoup", "Recoup", OverlayColors.Rgba(190, 120, 230, 255)),
        ("onHit", "On hit", OverlayColors.Rgba(240, 170, 60, 255)),
        ("onKill", "On kill", OverlayColors.Rgba(230, 220, 80, 255)),
        ("onBlock", "On block", OverlayColors.Rgba(120, 160, 200, 255)),
        ("flask", "Flask", OverlayColors.Rgba(80, 200, 220, 255)),
        ("esRecharge", "ES recharge", OverlayColors.Rgba(110, 140, 255, 255)),
        ("skill", "Skill", OverlayColors.Rgba(240, 140, 200, 255)),
        ("other", "Other", OverlayColors.Rgba(128, 128, 138, 255)),
    ];

    static readonly (string Key, string Label)[] RecoveryPools = [("life", "Life"), ("mana", "Mana"), ("energyShield", "Energy shield")];

    readonly record struct RecoveryRow(string Label, uint Colour, double Amount, double Wasted);

    static (string Label, uint Colour) RecoverySourceMeta(string key)
    {
        foreach (var s in RecoverySources)
            if (s.Key == key) return (s.Label, s.Colour);
        return ("Other", OverlayColors.Rgba(128, 128, 138, 255));
    }

    // The recovery entry of one pool ("life", "mana", "energyShield") in an encounter, or default when absent.
    static JsonElement RecoveryPool(JsonElement e, string pool)
    {
        if (Child(Child(e, "recovery"), "pools") is { ValueKind: JsonValueKind.Array } pools)
        {
            foreach (var p in pools.EnumerateArray())
                if (Str(p, "key") == pool) return p;
        }
        return default;
    }

    static double PerSecond(double amount, double duration) => duration > 0 ? amount / duration : 0;

    static string WastedPercent(double amount, double wasted) => amount + wasted > 0 ? Percent(wasted / (amount + wasted)) : "0.0%";

    // Life and energy shield recovered per second: the meter's "Healed" figure.
    static double HealedPerSecond(JsonElement e) =>
        PerSecond(Num(RecoveryPool(e, "life"), "amount") + Num(RecoveryPool(e, "energyShield"), "amount"), Num(e, "duration"));

    static float[] Series(JsonElement array) =>
        array.ValueKind == JsonValueKind.Array ? array.EnumerateArray().Select(v => (float)v.GetDouble()).ToArray() : [];

    static float[] SumSeries(float[] a, float[] b)
    {
        var sum = new float[Math.Max(a.Length, b.Length)];
        for (int i = 0; i < sum.Length; i++) sum[i] = (i < a.Length ? a[i] : 0f) + (i < b.Length ? b[i] : 0f);
        return sum;
    }

    // Recovery tab: a summary per pool, then per pool a stacked bar of the sources, a legend and a table, and the sustain
    // graph (life + energy shield recovered against damage taken, per second). Same Current/Last choice as the Taken tab.
    void DrawRecovery(IOverlayDraw ui)
    {
        if (_doc is null || !Pick(_doc.RootElement, _showLast, out var e, out _))
        {
            ui.Text("No recovery yet. Regenerate, leech or recoup inside an encounter; it appears here.");
            return;
        }
        double duration = Num(e, "duration");
        float k = (float)ui.Scale;

        ui.SeparatorText("Summary");
        ui.BeginTable("combat-rec-totals", 4, OverlayTableFlags.Borders | OverlayTableFlags.RowBg, 0f, 0f);
        for (int i = 0; i < 4; i++) ui.TableSetupColumn(new[] { "Pool", "Per second", "Total", "Wasted %" }[i], OverlayTableColumnFlags.None, 0f);
        ui.TableHeadersRow();
        foreach (var (key, label) in RecoveryPools)
        {
            var p = RecoveryPool(e, key);
            double amount = Num(p, "amount"), wasted = Num(p, "wasted");
            ui.TableNextRow(0u, 0f);
            ui.TableNextColumn(); ui.Text(label);
            ui.TableNextColumn(); ui.Text(Short(PerSecond(amount, duration)));
            ui.TableNextColumn(); ui.Text(Short(amount));
            ui.TableNextColumn(); ui.Text(WastedPercent(amount, wasted));
        }
        ui.EndTable();

        foreach (var (key, label) in RecoveryPools)
        {
            var p = RecoveryPool(e, key);
            double amount = Num(p, "amount");
            ui.SeparatorText(label);
            if (amount + Num(p, "wasted") <= 0)
            {
                ui.TextDisabled($"No {label.ToLowerInvariant()} recovered in this encounter.");
                continue;
            }

            var rows = new List<RecoveryRow>();
            if (Child(p, "sources") is { ValueKind: JsonValueKind.Array } list)
            {
                foreach (var s in list.EnumerateArray())
                {
                    var meta = RecoverySourceMeta(Str(s, "key"));
                    rows.Add(new RecoveryRow(meta.Label, meta.Colour, Num(s, "amount"), Num(s, "wasted")));
                }
            }
            rows.Sort((a, b) => b.Amount.CompareTo(a.Amount));

            if (amount > 0)
            {
                float barW = 360f * k, barH = 18f * k;
                ui.BeginCanvas("combat-rec-bar-" + key, barW, barH, OverlayColors.ChipBg);
                float x = 0f;
                foreach (var r in rows)
                {
                    if (r.Amount <= 0) continue;
                    float segment = barW * (float)(r.Amount / amount);
                    ui.CanvasRect(x, 0f, segment, barH, r.Colour, true, 0f);
                    x += segment;
                }
                OutlinedCanvasText(ui, 6f * k, (barH - 14f * k) / 2f, OverlayColors.Rgba(255, 255, 255, 255),
                    $"{label}  {Short(PerSecond(amount, duration))}/s  {Short(amount)} total");
                ui.EndCanvas();
            }
            for (int i = 0; i < rows.Count; i++)
            {
                if (i > 0) ui.SameLine(0f, 8f);
                ui.TextColored(rows[i].Colour, rows[i].Label);
            }

            ui.BeginTable("combat-rec-" + key, 6, OverlayTableFlags.Borders | OverlayTableFlags.RowBg, 0f, 0f);
            for (int i = 0; i < 6; i++) ui.TableSetupColumn(new[] { "Source", "Amount", "Per second", "Share", "Wasted", "Wasted %" }[i], OverlayTableColumnFlags.None, 0f);
            ui.TableHeadersRow();
            foreach (var r in rows)
            {
                ui.TableNextRow(0u, 0f);
                ui.TableNextColumn(); ui.TextColored(r.Colour, r.Label);
                ui.TableNextColumn(); ui.Text(Short(r.Amount));
                ui.TableNextColumn(); ui.Text(Short(PerSecond(r.Amount, duration)));
                ui.TableNextColumn(); ui.Text(Percent(amount > 0 ? r.Amount / amount : 0));
                ui.TableNextColumn(); ui.Text(Short(r.Wasted));
                ui.TableNextColumn(); ui.Text(WastedPercent(r.Amount, r.Wasted));
            }
            ui.EndTable();
        }

        ui.SeparatorText("Sustain: recovered vs damage taken per second");
        var recovery = Child(e, "recovery");
        var timeline = Child(recovery, "timeline");
        float[] healed = SumSeries(Series(Child(timeline, "life")), Series(Child(timeline, "energyShield")));
        float[] taken = Series(Child(recovery, "takenTimeline"));
        ui.BeginPlot("Sustain##combat-sustain", -1f, 150f, xLabel: "Seconds (last 300)", yLabel: "Per second", autoFit: true);
        if (healed.Length > 0) ui.PlotLine("Recovered (life + ES)", healed.AsSpan(), OverlayColors.Rgba(90, 220, 120, 255), shaded: true);
        if (taken.Length > 0) ui.PlotLine("Damage taken", taken.AsSpan(), OverlayColors.Rgba(240, 90, 80, 255));
        ui.EndPlot();
    }

    static readonly string[] TakenTypes = ["Physical", "Lightning", "Cold", "Fire", "Chaos"];

    // Taken tab: summary, one stacked bar per damage type (prevented, absorbed, taken), and the attackers table. The
    // encounter is the one the Dealt tab's Current/Last choice picks.
    void DrawTaken(IOverlayDraw ui)
    {
        if (_doc is null || !Pick(_doc.RootElement, _showLast, out var e, out bool active))
        {
            ui.Text("No damage taken yet. Get hit; the encounter appears here.");
            return;
        }
        var t = Child(e, "taken");
        double damage = Num(t, "damage");
        double hits = Num(t, "hits");
        double evaded = Num(t, "evaded"), dodged = Num(t, "dodged"), blocked = Num(t, "blocked");
        double suppressed = Num(t, "suppressed");
        double avoided = evaded + dodged + blocked;
        double attempts = avoided + hits;
        if (damage <= 0 && attempts <= 0 && Num(t, "dot") <= 0)
        {
            ui.Text(active ? "Encounter in progress: no damage taken yet." : "No damage taken in the last encounter.");
            return;
        }

        double total = Num(e, "damage");
        double absorbed = Num(t, "absorbed");
        string Share(double part, double whole) => whole > 0 ? Percent(part / whole) : "0.0%";

        ui.SeparatorText("Summary");
        ui.BeginTable("combat-taken-totals", 4, OverlayTableFlags.Borders | OverlayTableFlags.RowBg, 0f, 0f);
        {
            for (int i = 0; i < 4; i++) ui.TableSetupColumn("", OverlayTableColumnFlags.None, 0f);
            ui.TableNextRow(0u, 0f);
            StatPair(ui, "Taken per second", Short(Num(t, "dps")));
            StatPair(ui, "Total taken", Short(damage));
            ui.TableNextRow(0u, 0f);
            StatPair(ui, "Hits taken", $"{hits:0}");
            StatPair(ui, "Max hit taken", Short(Num(t, "maxHit")));
            ui.TableNextRow(0u, 0f);
            StatPair(ui, "Avoidance", $"{avoided:0} of {attempts:0} ({Share(avoided, attempts)})");
            StatPair(ui, "Evaded", $"{evaded:0} ({Share(evaded, attempts)})");
            ui.TableNextRow(0u, 0f);
            StatPair(ui, "Dodged", $"{dodged:0} ({Share(dodged, attempts)})");
            StatPair(ui, "Blocked", $"{blocked:0} ({Share(blocked, attempts)}), {Short(Num(t, "blockedDamage"))} prevented");
            ui.TableNextRow(0u, 0f);
            StatPair(ui, "Suppressed", $"{suppressed:0} ({Share(suppressed, hits)} of landed), {Short(Num(t, "suppressedDamage"))} prevented");
            StatPair(ui, "Absorbed (MoM etc.)", Short(absorbed));
            ui.TableNextRow(0u, 0f);
            StatPair(ui, "Damage over time", $"{Short(Num(t, "dot"))} ({Num(t, "dotTicks"):0} ticks)");
            StatPair(ui, "Life + ES removed", Short(total));
            ui.EndTable();
        }

        ui.SeparatorText("Damage types");
        ui.TextColored(OverlayColors.Rgba(150, 150, 165, 255), "Prevented");
        ui.SameLine(0f, 8f);
        ui.TextColored(OverlayColors.Rgba(200, 200, 210, 255), "Absorbed");
        ui.SameLine(0f, 8f);
        ui.TextColored(OverlayColors.Gold, "Taken (type colour)");
        float barW = 360f * (float)ui.Scale;
        float barH = 18f * (float)ui.Scale;
        var types = t.ValueKind == JsonValueKind.Object && t.TryGetProperty("types", out var arr) ? arr : default;
        double sumIncoming = 0, sumTaken = 0;
        var dotParts = new List<string>();
        int bar = 0;
        if (types.ValueKind == JsonValueKind.Array)
        {
            foreach (var ty in types.EnumerateArray())
            {
                string name = Str(ty, "key");
                double incoming = Num(ty, "incoming"), tk = Num(ty, "taken");
                sumIncoming += incoming; sumTaken += tk;
                if (Num(ty, "dot") > 0) dotParts.Add($"{name} {Short(Num(ty, "dot"))}");
                if (incoming <= 0) continue;
                string label = $"{name}  {Short(tk)} of {Short(incoming)}  ({Share(tk, incoming)} taken)";
                DrawTakenBar(ui, "combat-taken-bar-" + bar++, name, label, incoming, tk, 0, barW, barH, (float)ui.Scale);
            }
        }
        if (sumIncoming > 0)
        {
            string label = $"Total  {Short(damage)} of {Short(sumIncoming)}  ({Share(damage, sumIncoming)} taken)";
            DrawTakenBar(ui, "combat-taken-bar-total", "Total", label, sumIncoming, damage, Math.Max(0, sumTaken - damage),
                barW, barH, (float)ui.Scale);
        }
        if (dotParts.Count > 0) ui.TextDisabled("Damage over time by type: " + string.Join(", ", dotParts));

        ui.SeparatorText("By attacker");
        var rows = new List<(string Name, double Damage, double Dps, double Hits, double MaxHit)>();
        if (Child(t, "attackers") is { ValueKind: JsonValueKind.Array } list)
        {
            foreach (var a in list.EnumerateArray())
                rows.Add((Str(a, "key"), Num(a, "damage"), Num(a, "dps"), Num(a, "hits"), Num(a, "maxHit")));
        }
        if (rows.Count == 0)
        {
            ui.TextDisabled("No attackers recorded.");
            return;
        }
        ui.BeginTable("combat-taken-attackers", 6, OverlayTableFlags.Borders | OverlayTableFlags.RowBg, 0f, 0f);
        for (int i = 0; i < 6; i++) ui.TableSetupColumn(new[] { "Attacker", "Damage", "DPS", "% share", "Hits", "Max hit" }[i], OverlayTableColumnFlags.None, 0f);
        ui.TableHeadersRow();
        foreach (var r in rows)
        {
            ui.TableNextRow(0u, 0f);
            ui.TableNextColumn(); ui.Text(r.Name);
            ui.TableNextColumn(); ui.Text(Short(r.Damage));
            ui.TableNextColumn(); ui.Text(Short(r.Dps));
            ui.TableNextColumn(); ui.Text(Share(r.Damage, damage));
            ui.TableNextColumn(); ui.Text($"{r.Hits:0}");
            ui.TableNextColumn(); ui.Text(Short(r.MaxHit));
        }
        ui.EndTable();
    }

    // One stacked bar: prevented (incoming - taken), absorbed, taken, as shares of incoming. Labels are outlined.
    static void DrawTakenBar(IOverlayDraw ui, string id, string type, string label, double incoming, double taken,
        double absorbed, float barW, float barH, float k)
    {
        ui.BeginCanvas(id, barW, barH, OverlayColors.ChipBg);
        float takenW = barW * (float)Math.Min(1.0, taken / incoming);
        float absorbedW = barW * (float)Math.Min(1.0 - taken / incoming, absorbed / incoming);
        float preventedW = Math.Max(0f, barW - takenW - absorbedW);
        float x = 0f;
        if (preventedW > 0f) { ui.CanvasRect(x, 0f, preventedW, barH, OverlayColors.Rgba(70, 70, 82, 255), true, 0f); x += preventedW; }
        if (absorbedW > 0f) { ui.CanvasRect(x, 0f, absorbedW, barH, OverlayColors.Rgba(150, 150, 160, 255), true, 0f); x += absorbedW; }
        if (takenW > 0f) ui.CanvasRect(x, 0f, takenW, barH, TypeColor(type), true, 0f);
        OutlinedCanvasText(ui, 6f * k, (barH - 14f * k) / 2f, OverlayColors.Rgba(255, 255, 255, 255), label);
        ui.EndCanvas();
    }

    void DrawDealt(IOverlayDraw ui)
    {
        if (ui.Button("Reset", 0f, 0f)) SendCommand("reset");
        ui.SameLine(0f, 6f);
        if (ui.Button("Export", 0f, 0f)) SendCommand("export");
        ui.SameLine(0f, 16f);
        if (ui.Button("Test 30 s", 0f, 0f)) SendCommand("test30");
        ui.SameLine(0f, 6f);
        if (ui.Button("Test 60 s", 0f, 0f)) SendCommand("test60");
        ui.SameLine(0f, 16f);
        if (ui.RadioButton("Current", !_showLast)) _showLast = false;
        ui.SameLine(0f, 6f);
        if (ui.RadioButton("Last", _showLast)) _showLast = true;

        bool show = _prefs.ShowMeter;
        if (ui.Checkbox("Show DPS meter", ref show)) SetPrefs(_prefs with { ShowMeter = show });
        ui.SameLine(0f, 16f);
        bool locked = _prefs.Locked;
        if (ui.Checkbox("Lock meter", ref locked)) SetPrefs(_prefs with { Locked = locked });

        if (_doc is null || !Pick(_doc.RootElement, _showLast, out var e, out bool active))
        {
            ui.Separator();
            ui.Text("No damage yet. Hit something; the encounter appears here.");
            return;
        }

        double total = Num(e, "damage");
        int test = (int)Num(e, "test");
        ui.Separator();
        if (test > 0) ui.Text(active ? $"Test running: {test} s" : $"Test finished: {test} s (fixed duration)");
        else ui.Text(active ? "Encounter in progress" : "Last encounter");

        ui.BeginTable("combat-totals", 4, OverlayTableFlags.Borders | OverlayTableFlags.RowBg, 0f, 0f);
        {
            for (int i = 0; i < 4; i++) ui.TableSetupColumn("", OverlayTableColumnFlags.None, 0f);
            ui.TableNextRow(0u, 0f);
            StatPair(ui, "DPS", Short(Num(e, "dps")));
            StatPair(ui, "5 s DPS", Short(Num(e, "rollingDps")));
            ui.TableNextRow(0u, 0f);
            StatPair(ui, "Total damage", Short(total));
            StatPair(ui, "Life + ES removed", Short(Num(e, "lost")));
            ui.TableNextRow(0u, 0f);
            StatPair(ui, "Duration", TimeSpan.FromSeconds(Num(e, "duration")).ToString(@"mm\:ss", CultureInfo.InvariantCulture));
            StatPair(ui, "Hits", $"{Num(e, "hits"):0} (DoT ticks {Num(e, "dotTicks"):0})");
            ui.TableNextRow(0u, 0f);
            StatPair(ui, "Crit rate", $"{Num(e, "critRate") * 100:0}% ({Num(e, "crits"):0})");
            StatPair(ui, "Max hit", Short(Num(e, "maxHit")));
            ui.TableNextRow(0u, 0f);
            StatPair(ui, "Kills", $"{Num(e, "kills"):0}");
            StatPair(ui, "Avg hit", Short(Num(e, "hitDamage") / Math.Max(1, Num(e, "hits"))));
            ui.EndTable();
        }

        ui.SeparatorText("Damage per second");
        float[] plot = [];
        if (e.TryGetProperty("timeline", out var timeline) && timeline.ValueKind == JsonValueKind.Array)
        {
            plot = timeline.EnumerateArray().Select(v => (float)v.GetDouble()).ToArray();
        }
        ui.BeginPlot("Damage per second##combat-plot", -1f, 150f, xLabel: "Seconds (last 300)", yLabel: "Damage", autoFit: true);
        if (plot.Length > 0) ui.PlotLine("Damage", plot.AsSpan(), OverlayColors.Accent, shaded: true);
        ui.EndPlot();

        ui.SeparatorText("Damage types");
        var types = ReadRows(e, "type", total);
        float barW = 360f * (float)ui.Scale;
        float barH = 16f * (float)ui.Scale;
        ui.BeginCanvas("combat-type-bar", barW, barH, OverlayColors.ChipBg);
        float x = 0f;
        foreach (var t in types)
        {
            float segment = barW * (float)t.Share;
            if (segment <= 0f) continue;
            ui.CanvasRect(x, 0f, segment, barH, TypeColor(t.Name), true, 0f);
            x += segment;
        }
        ui.EndCanvas();
        for (int i = 0; i < types.Count; i++)
        {
            if (i > 0) ui.SameLine(0f, 8f);
            ui.TextColored(TypeColor(types[i].Name), $"{types[i].Name} {Percent(types[i].Share)}");
        }

        ui.SeparatorText("Sources (click one to inspect)");
        var sources = ReadRows(e, "source", total);
        DrawBreakdownTable(ui, "combat-source", sources, colourNames: true, selectable: true);
        var picked = sources.FirstOrDefault(r => r.Name == _selectedSource);
        if (_selectedSource is not null && picked.Name == _selectedSource) DrawSourceDetail(ui, e, picked);

        ui.SeparatorText("Damage over time");
        DrawAilments(ui, e);

        // Own open/closed state: the SDK's collapsing header reopens or closes on its own between frames.
        foreach (var (title, group) in Breakdowns)
        {
            bool open = _openGroups.Contains(group);
            bool toggle = ui.ArrowButton("##combat-hdr-" + group, open ? OverlayDir.Down : OverlayDir.Right);
            ui.SameLine(0f, 6f);
            ui.Text(title);
            toggle |= ui.IsItemClicked(OverlayMouseButton.Left);
            if (toggle && !_openGroups.Remove(group)) _openGroups.Add(group);
            if (open) DrawBreakdownTable(ui, "combat-" + group, ReadRows(e, group, total), colourNames: false);
        }
    }

    readonly HashSet<string> _openGroups = new(StringComparer.Ordinal);

    // Hit inspector and Path of Building comparison for the picked source.
    void DrawSourceDetail(IOverlayDraw ui, JsonElement e, Row row)
    {
        bool hasHits = FindInspect(e, row.Name, out var ins);
        ui.SeparatorText("Hit inspector: " + row.Name);
        if (!hasHits)
        {
            ui.TextDisabled("No direct hits from this source (damage over time only, or not in the top sources).");
        }
        else
        {
            ui.BeginTable("combat-inspect", 5, OverlayTableFlags.Borders | OverlayTableFlags.RowBg, 0f, 0f);
            for (int i = 0; i < 5; i++) ui.TableSetupColumn(i == 0 ? "Hit" : "", OverlayTableColumnFlags.None, 0f);
            ui.TableHeadersRow();
            DrawHitStatsRow(ui, "Normal", Child(ins, "normal"));
            DrawHitStatsRow(ui, "Crit", Child(ins, "crit"));
            ui.EndTable();
            ui.Text($"Hits per second while active: {Num(ins, "hitsPerSecond"):0.0} over {Num(ins, "activeSeconds"):0} s with hits");
            DrawHistogram(ui, Child(ins, "histogram"));
        }

        ui.SeparatorText("Path of Building comparison");
        DrawComparison(ui, row, hasHits ? ins : default);
    }

    static void DrawHitStatsRow(IOverlayDraw ui, string label, JsonElement s)
    {
        ui.TableNextRow(0u, 0f);
        ui.TableNextColumn(); ui.Text(label);
        ui.TableNextColumn(); ui.Text($"{Num(s, "count"):0}");
        ui.TableNextColumn(); ui.Text(Short(Num(s, "avg")));
        ui.TableNextColumn(); ui.Text(Short(Num(s, "min")));
        ui.TableNextColumn(); ui.Text(Short(Num(s, "max")));
    }

    // Bars for the 16 hit-size buckets: bucket i holds hits from 2^i to 2^(i+1) - 1, the last bucket takes the rest.
    void DrawHistogram(IOverlayDraw ui, JsonElement histogram)
    {
        if (histogram.ValueKind != JsonValueKind.Array) return;
        var bins = histogram.EnumerateArray().Select(v => (float)v.GetDouble()).ToArray();
        float max = bins.Length > 0 ? bins.Max() : 0f;
        if (max <= 0f) return;
        float w = 360f * (float)ui.Scale;
        float h = 70f * (float)ui.Scale;
        ui.BeginCanvas("combat-hist", w, h, OverlayColors.ChipBg);
        float slot = w / bins.Length;
        for (int i = 0; i < bins.Length; i++)
        {
            float bh = h * bins[i] / max;
            if (bh <= 0f) continue;
            ui.CanvasRect(i * slot + 1f, h - bh, slot - 2f, bh, OverlayColors.Accent, true, 0f);
        }
        ui.EndCanvas();
        ui.TextDisabled("Hit size, one bar per doubling: 1, 2, 4 ... 32k and up (last bar)");
    }

    void DrawAilments(IOverlayDraw ui, JsonElement e)
    {
        var rows = new List<(string Key, double Damage, double Dps, double Ticks)>();
        if (Child(e, "ailments") is { ValueKind: JsonValueKind.Array } list)
        {
            foreach (var a in list.EnumerateArray())
                rows.Add((Str(a, "key"), Num(a, "damage"), Num(a, "dps"), Num(a, "ticks")));
        }
        if (rows.Count == 0)
        {
            ui.TextDisabled("No damage over time in this encounter (ignite, bleed, poison).");
            return;
        }
        ui.BeginTable("combat-dot", 4, OverlayTableFlags.Borders | OverlayTableFlags.RowBg, 0f, 0f);
        for (int i = 0; i < 4; i++) ui.TableSetupColumn(new[] { "Ailment", "Damage", "DPS", "Ticks" }[i], OverlayTableColumnFlags.None, 0f);
        ui.TableHeadersRow();
        foreach (var r in rows)
        {
            ui.TableNextRow(0u, 0f);
            ui.TableNextColumn(); ui.Text(r.Key);
            ui.TableNextColumn(); ui.Text(Short(r.Damage));
            ui.TableNextColumn(); ui.Text(Short(r.Dps));
            ui.TableNextColumn(); ui.Text($"{r.Ticks:0}");
        }
        ui.EndTable();
    }

    // Path of Building numbers (typed, saved per source) against the measured ones. Measured: average hit = hit sum
    // over hit count, rate = hits per second while active, crit chance = crits over hits, DPS = the source's DPS.
    void DrawComparison(IOverlayDraw ui, Row row, JsonElement ins)
    {
        if (_pobSource != row.Name)
        {
            _pobSource = row.Name;
            var saved = _prefs.Pob.TryGetValue(row.Name, out var entry) ? entry : new PobEntry();
            _pobAvg = saved.AvgHit; _pobRate = saved.Rate; _pobCrit = saved.CritPct; _pobDps = saved.TotalDps;
        }

        double normalCount = Num(Child(ins, "normal"), "count"), critCount = Num(Child(ins, "crit"), "count");
        double hits = normalCount + critCount;
        double sum = Num(Child(ins, "normal"), "sum") + Num(Child(ins, "crit"), "sum");
        double measuredAvg = hits > 0 ? sum / hits : 0;
        double measuredRate = Num(ins, "hitsPerSecond");
        double measuredCrit = hits > 0 ? 100.0 * critCount / hits : 0;
        double measuredDps = row.Dps;

        ui.BeginTable("combat-pob", 4, OverlayTableFlags.Borders | OverlayTableFlags.RowBg, 0f, 0f);
        for (int i = 0; i < 4; i++) ui.TableSetupColumn(new[] { "Stat", "PoB", "Measured", "Diff" }[i], OverlayTableColumnFlags.None, 0f);
        ui.TableHeadersRow();
        bool changed = false;
        changed |= CompareRow(ui, "Average hit", "avg", ref _pobAvg, measuredAvg, "0.0");
        changed |= CompareRow(ui, "Cast or attack rate /s", "rate", ref _pobRate, measuredRate, "0.00");
        changed |= CompareRow(ui, "Crit chance %", "crit", ref _pobCrit, measuredCrit, "0.0");
        changed |= CompareRow(ui, "Total DPS", "dps", ref _pobDps, measuredDps, "0.0");
        ui.EndTable();
        ui.TextDisabled("Green within 2%, yellow within 10%, red beyond. Type PoB's numbers; they are saved per source.");

        if (changed)
        {
            _prefs.Pob[row.Name] = new PobEntry
            {
                AvgHit = _pobAvg, Rate = _pobRate, CritPct = _pobCrit, TotalDps = _pobDps,
            };
            _ctx?.Settings.Save(_prefs);
        }
    }

    static bool CompareRow(IOverlayDraw ui, string label, string id, ref float pob, double measured, string format)
    {
        ui.TableNextRow(0u, 0f);
        ui.TableNextColumn(); ui.Text(label);
        ui.TableNextColumn();
        ui.SetNextItemWidth(90f);
        bool changed = ui.InputFloat("##pob-" + id, ref pob, 0f, 0f, "%.2f", OverlayInputTextFlags.None);
        ui.TableNextColumn(); ui.Text(measured.ToString(format, CultureInfo.InvariantCulture));
        ui.TableNextColumn();
        if (pob <= 0f)
        {
            ui.TextDisabled("-");
            return changed;
        }
        double diff = (measured - pob) / pob * 100.0;
        double size = Math.Abs(diff);
        uint colour = size <= 2 ? OverlayColors.Rgba(90, 220, 110, 255)
            : size <= 10 ? OverlayColors.Rgba(240, 210, 70, 255)
            : OverlayColors.Rgba(240, 90, 80, 255);
        ui.TextColored(colour, $"{diff:+0.0;-0.0;0.0}%");
        return changed;
    }
}
