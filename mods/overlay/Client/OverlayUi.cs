using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Overlay.Client;

/// <summary>
/// Colours, spacing and small widgets shared by the overlay's pages. Meaning comes from <see cref="OverlayColors"/>.
/// </summary>
internal static class OverlayUi
{
    /// <summary>Readable, but clearly not usable now.</summary>
    public static readonly uint Faint = OverlayColors.Rgba(122, 126, 136);
    public static readonly uint StripeBg = OverlayColors.Rgba(255, 255, 255, 9);
    public static readonly uint SelectedBg = OverlayColors.Rgba(54, 88, 128);
    static readonly uint TabBg = OverlayColors.Rgba(32, 37, 46);

    static readonly (OverlayStyleColor Color, uint Value)[] Theme =
    [
        (OverlayStyleColor.WindowBg, OverlayColors.Rgba(16, 18, 22)),
        (OverlayStyleColor.PopupBg, OverlayColors.Rgba(22, 25, 31)),
        (OverlayStyleColor.Border, OverlayColors.Rgba(56, 62, 74)),
        (OverlayStyleColor.Separator, OverlayColors.Rgba(56, 62, 74)),
        (OverlayStyleColor.FrameBg, OverlayColors.Rgba(36, 41, 51)),
        (OverlayStyleColor.FrameBgHovered, OverlayColors.Rgba(48, 56, 70)),
        (OverlayStyleColor.FrameBgActive, OverlayColors.Rgba(58, 70, 90)),
        (OverlayStyleColor.TitleBg, OverlayColors.Rgba(20, 23, 28)),
        (OverlayStyleColor.TitleBgActive, OverlayColors.Rgba(28, 38, 54)),
        (OverlayStyleColor.Header, OverlayColors.Rgba(44, 74, 110)),
        (OverlayStyleColor.HeaderHovered, OverlayColors.Rgba(54, 88, 128)),
        (OverlayStyleColor.HeaderActive, OverlayColors.Rgba(62, 100, 146)),
        (OverlayStyleColor.Button, OverlayColors.Rgba(46, 58, 76)),
        (OverlayStyleColor.ButtonHovered, OverlayColors.Rgba(62, 82, 110)),
        (OverlayStyleColor.ButtonActive, OverlayColors.Rgba(72, 98, 132)),
        (OverlayStyleColor.TableHeaderBg, OverlayColors.Rgba(30, 35, 44)),
        (OverlayStyleColor.TableBorderStrong, OverlayColors.Rgba(56, 62, 74)),
        (OverlayStyleColor.TableBorderLight, OverlayColors.Rgba(40, 45, 55)),
    ];

    public static void PushTheme(IOverlayDraw ui)
    {
        foreach (var (color, value) in Theme) ui.PushStyleColor(color, value);
        float s = Math.Max(0.5f, ui.Scale);
        ui.PushStyleVar(OverlayStyleVar.WindowPadding, 12f * s, 10f * s);
        ui.PushStyleVar(OverlayStyleVar.FramePadding, 8f * s, 4f * s);
        ui.PushStyleVar(OverlayStyleVar.ItemSpacing, 8f * s, 6f * s);
        ui.PushStyleVar(OverlayStyleVar.CellPadding, 6f * s, CellPadY * s);
        ui.PushStyleVar(OverlayStyleVar.FrameRounding, 3f * s);
        ui.PushStyleVar(OverlayStyleVar.ChildRounding, 3f * s);
    }

    public static void PopTheme(IOverlayDraw ui)
    {
        ui.PopStyleVar(6);
        ui.PopStyleColor(Theme.Length);
    }

    const float CellPadY = 3f;

    /// <summary>Height of a one-line table row, which the row clipper needs to know exactly.</summary>
    public static float RowHeight(IOverlayDraw ui) =>
        MathF.Ceiling((13f + 2f * CellPadY) * Math.Max(0.5f, ui.Scale)) + 1f;

    public static bool TabButton(IOverlayDraw ui, string label, bool selected, bool muted)
    {
        ui.PushStyleColor(OverlayStyleColor.Button, selected ? SelectedBg : TabBg);
        if (muted) ui.PushStyleColor(OverlayStyleColor.Text, Faint);
        bool clicked = ui.Button(label);
        ui.PopStyleColor(muted ? 2 : 1);
        return clicked;
    }

    /// <summary>Tooltip for the item just drawn. Call it only while that item is hovered.</summary>
    public static void Tip(IOverlayDraw ui, string text, string warning = "")
    {
        if (text.Length == 0 && warning.Length == 0) return;
        ui.BeginItemTooltip();
        if (text.Length > 0) ui.Text(text);
        if (warning.Length > 0) ui.TextColored(OverlayColors.Warn, warning);
        ui.EndTooltip();
    }

    /// <summary>A button that says why it cannot be used instead of only greying out.</summary>
    public static bool Button(IOverlayDraw ui, string label, Access access, string tip = "", bool small = false)
    {
        // Greyed out by colour rather than BeginDisabled, which would also hide the reason: disabled items report no
        // hover.
        if (!access.Ok)
        {
            ui.PushStyleColor(OverlayStyleColor.Text, Faint);
            ui.PushStyleColor(OverlayStyleColor.Button, TabBg);
            ui.PushStyleColor(OverlayStyleColor.ButtonHovered, TabBg);
            ui.PushStyleColor(OverlayStyleColor.ButtonActive, TabBg);
        }
        bool clicked = small ? ui.SmallButton(label) : ui.Button(label);
        if (!access.Ok) ui.PopStyleColor(4);
        if ((tip.Length > 0 || !access.Ok) && ui.IsItemHovered()) Tip(ui, tip, access.Reason);
        return clicked && access.Ok;
    }
}

/// <summary>Puts items side by side, and on a new line when the next one would not fit.</summary>
internal struct FlowRow(IOverlayDraw ui)
{
    /// <summary>Width an item needs besides its text.</summary>
    public const float Button = 16f, Checkbox = 30f;
    const float Gap = 8f;
    readonly float _scale = Math.Max(0.5f, ui.Scale), _room = ui.GetContentRegionAvail().X;
    float _used;

    /// <summary>Call before drawing the item.</summary>
    public void Next(string label, float besides)
    {
        // The overlay's font has one width for Latin letters and one for Chinese. Close enough to decide on a line
        // break.
        int id = label.IndexOf("##", StringComparison.Ordinal);
        float width = besides;
        foreach (char ch in id < 0 ? label : label.AsSpan(0, id)) width += ch < 0x2e80 ? 7.1f : 13f;
        width *= _scale;
        if (_used > 0f && _used + Gap * _scale + width <= _room)
        {
            ui.SameLine();
            _used += Gap * _scale + width;
        }
        else _used = width;
    }
}

/// <summary>
/// Key and value lines, prepared a few times a second and drawn every frame without formatting anything.
/// </summary>
internal sealed class InfoRows
{
    readonly record struct Row(string Key, string Value, uint? Color, string? Tip);
    readonly List<Row> _rows = [];

    public void Clear() => _rows.Clear();
    public void Add(string key, string value, uint? color = null, string? tip = null) =>
        _rows.Add(new(key, value, color, tip));

    /// <summary>Two lines side by side when the page is wide enough.</summary>
    public void Draw(IOverlayDraw ui, string id, float width, float keyWidth = 130f)
    {
        float s = Math.Max(0.5f, ui.Scale);
        int pairs = width >= 700f * s ? 2 : 1;
        ui.BeginTable(id + pairs, pairs * 2,
            OverlayTableFlags.BordersInnerH | OverlayTableFlags.SizingStretchProp | OverlayTableFlags.NoSavedSettings);
        for (int i = 0; i < pairs; i++)
        {
            ui.TableSetupColumn(i == 0 ? "##k0" : "##k1", OverlayTableColumnFlags.WidthFixed, keyWidth * s);
            ui.TableSetupColumn(i == 0 ? "##v0" : "##v1", OverlayTableColumnFlags.WidthStretch, 1f);
        }
        for (int i = 0; i < _rows.Count; i++)
        {
            Row row = _rows[i];
            if (i % pairs == 0) ui.TableNextRow();
            ui.TableNextColumn();
            ui.PushId(i);
            ui.TextDisabled(row.Key);
            // On the name, as LECE tells texts apart by their content: a tip on a changing value would blink.
            if (row.Tip is { } tip && ui.IsItemHovered()) OverlayUi.Tip(ui, tip);
            ui.PopId();
            ui.TableNextColumn();
            ui.TextWrapped(row.Value, row.Color ?? OverlayColors.Text);
        }
        ui.EndTable();
    }
}
