using System.Globalization;
using System.Text.Json;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.DpsTracker.Client;

/// <summary>
/// LECE client half of <c>dps-tracker</c>: shows the server's snapshot as a tab in the Overlay Mod-Tab hub ("DPS") and as an
/// always-visible HUD line. The numbers are computed by the server; this only displays them. Without the overlay mod the
/// hub is the SDK's null service, so nothing here fails.
/// </summary>
public sealed class DpsTrackerClientMod : IClientMod
{
    const string TabId = "dps-tracker.tab";
    const string HudId = "dps-tracker.hud";
    static readonly string[] Groups = ["source", "kind", "type", "origin", "target"];

    readonly object _gate = new();
    JsonDocument? _doc;

    public void Load(IClientContext context)
    {
        IOverlayService overlay = context.Game.Overlay;
        context.TrackDisposable(context.Net.On<DpsSnapshot>(s => Receive(s.Json), DpsProtocol.SnapshotType));
        context.TrackDisposable(overlay.RegisterTab(
            new OverlayTabDescriptor(Id: TabId, Label: "DPS", Group: "MODS", Order: 50,
                Summary: "Damage per second and breakdown of the current or last encounter (DPS Tracker).",
                OwnerModId: DpsProtocol.ModId),
            DrawTab));
        context.TrackDisposable(overlay.RegisterRenderer(HudId, DrawHud, priority: 30, drawWhenHidden: true));
        try { context.Net.Send(new DpsRequest(), DpsProtocol.RequestType); }
        catch (InvalidOperationException) { /* not connected yet; the server pushes snapshots once it sees damage */ }
        context.Logger.Info("DPS Tracker client plugin loaded (DPS tab and HUD line).");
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

    // The encounter to show: the current one, or the last finished one.
    static bool Pick(JsonElement root, out JsonElement encounter, out bool active)
    {
        active = root.TryGetProperty("active", out var a) && a.ValueKind == JsonValueKind.True;
        if (root.TryGetProperty("current", out var cur) && cur.ValueKind == JsonValueKind.Object) { encounter = cur; return true; }
        if (root.TryGetProperty("last", out var last) && last.ValueKind == JsonValueKind.Object) { encounter = last; return true; }
        encounter = default;
        return false;
    }

    static double Num(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;

    static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    static string Short(double value)
    {
        if (value >= 1_000_000) return (value / 1_000_000).ToString("0.0", CultureInfo.InvariantCulture) + "M";
        if (value >= 1_000) return (value / 1_000).ToString("0.0", CultureInfo.InvariantCulture) + "k";
        return Math.Round(value).ToString("0", CultureInfo.InvariantCulture);
    }

    void DrawHud(IOverlayDraw ui)
    {
        lock (_gate)
        {
            if (_doc is null || !Pick(_doc.RootElement, out var e, out _)) return;
            if (_doc.RootElement.TryGetProperty("showHud", out var show) && show.ValueKind == JsonValueKind.False) return;
            string line = $"DPS {Short(Num(e, "dps"))} (5s {Short(Num(e, "rollingDps"))})";
            ui.SetNextWindowPos(20f, 20f, OverlayCond.Always);
            ui.SetNextWindowBgAlpha(0.35f);
            ui.BeginWindow(HudId, OverlayWindowFlags.NoTitleBar | OverlayWindowFlags.NoResize | OverlayWindowFlags.NoMove
                | OverlayWindowFlags.NoScrollbar | OverlayWindowFlags.NoCollapse | OverlayWindowFlags.AlwaysAutoResize
                | OverlayWindowFlags.NoSavedSettings | OverlayWindowFlags.NoInputs | OverlayWindowFlags.NoNavInputs
                | OverlayWindowFlags.NoNavFocus | OverlayWindowFlags.NoFocusOnAppearing);
            ui.Text(line);
            ui.EndWindow();
        }
    }

    void DrawTab(IOverlayDraw ui)
    {
        lock (_gate)
        {
            if (_doc is null)
            {
                ui.Text("No damage yet. Hit something; the encounter appears here.");
                return;
            }
            if (!Pick(_doc.RootElement, out var e, out bool active))
            {
                ui.Text("No damage yet. Hit something; the encounter appears here.");
                return;
            }

            ui.Text(active ? "Encounter in progress" : "Last encounter");
            ui.Separator();
            ui.BeginTable("dps-totals", 2, OverlayTableFlags.Borders | OverlayTableFlags.RowBg, 0f, 0f);
            {
                ui.TableSetupColumn("Stat", OverlayTableColumnFlags.None, 0f);
                ui.TableSetupColumn("Value", OverlayTableColumnFlags.None, 0f);
                ui.TableHeadersRow();
                Row(ui, "DPS (damage)", Short(Num(e, "dps")));
                Row(ui, "Rolling 5s DPS", Short(Num(e, "rollingDps")));
                Row(ui, "DPS (life + ES lost)", Short(Num(e, "lostDps")));
                Row(ui, "Total damage", Short(Num(e, "damage")));
                Row(ui, "Total life + ES lost", Short(Num(e, "lost")));
                Row(ui, "Duration", Num(e, "duration").ToString("0.0", CultureInfo.InvariantCulture) + " s");
                Row(ui, "Hits / DoT ticks", $"{Num(e, "hits"):0} / {Num(e, "dotTicks"):0}");
                Row(ui, "Hit damage / DoT damage", $"{Short(Num(e, "hitDamage"))} / {Short(Num(e, "dotDamage"))}");
                Row(ui, "Crits (rate)", $"{Num(e, "crits"):0} ({Num(e, "critRate") * 100:0}%)");
                Row(ui, "Average hit / crit", $"{Short(Num(e, "avgHit"))} / {Short(Num(e, "avgCrit"))}");
                Row(ui, "Max hit", Short(Num(e, "maxHit")));
                Row(ui, "Kills", $"{Num(e, "kills"):0}");
                ui.EndTable();
            }

            foreach (string group in Groups)
            {
                if (!e.TryGetProperty("groups", out var groups) || !groups.TryGetProperty(group, out var rows)) continue;
                ui.Separator();
                ui.Text($"By {group}");
                ui.BeginTable("dps-" + group, 7, OverlayTableFlags.Borders | OverlayTableFlags.RowBg, 0f, 0f);
                ui.TableSetupColumn("Key", OverlayTableColumnFlags.None, 0f);
                ui.TableSetupColumn("Damage", OverlayTableColumnFlags.None, 0f);
                ui.TableSetupColumn("DPS", OverlayTableColumnFlags.None, 0f);
                ui.TableSetupColumn("Lost", OverlayTableColumnFlags.None, 0f);
                ui.TableSetupColumn("Hits", OverlayTableColumnFlags.None, 0f);
                ui.TableSetupColumn("Crits", OverlayTableColumnFlags.None, 0f);
                ui.TableSetupColumn("Max", OverlayTableColumnFlags.None, 0f);
                ui.TableHeadersRow();
                foreach (var r in rows.EnumerateArray())
                {
                    ui.TableNextRow(0u, 0f);
                    ui.TableNextColumn(); ui.Text(Str(r, "key"));
                    ui.TableNextColumn(); ui.Text(Short(Num(r, "damage")));
                    ui.TableNextColumn(); ui.Text(Short(Num(r, "dps")));
                    ui.TableNextColumn(); ui.Text(Short(Num(r, "lost")));
                    ui.TableNextColumn(); ui.Text($"{Num(r, "hits"):0}");
                    ui.TableNextColumn(); ui.Text($"{Num(r, "crits"):0}");
                    ui.TableNextColumn(); ui.Text(Short(Num(r, "maxHit")));
                }
                ui.EndTable();
            }
        }
    }

    static void Row(IOverlayDraw ui, string label, string value)
    {
        ui.TableNextRow(0u, 0f);
        ui.TableNextColumn(); ui.Text(label);
        ui.TableNextColumn(); ui.Text(value);
    }
}
