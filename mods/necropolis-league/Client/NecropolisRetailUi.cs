using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Necropolis.Client;

/// <summary>
/// Retail Necropolis (3.24) look, drawn with the client's own Necropolis art and the Fontin SmallCaps font. The layouts
/// follow the official Necropolis trailer (grave labels, the Necropolis Grave window, the Tome of Arimor) and the
/// league-info screenshot of the Lantern of Arimor; the Morgue follows its retail description (a filterable corpse list
/// with itemise and cremate buttons).
/// </summary>
public sealed partial class NecropolisClientMod
{
    enum View { None, Grave, Tome, Lantern, Morgue }

    // ---- art -----------------------------------------------------------------------------------------------------
    const string FontPath = "Art/2DArt/Fonts/Fontin-SmallCaps.ttf";

    static readonly string[] Atlases =
    [
        "Art/Textures/Interface/2D/2DArt/UIImages/InGame/Necropolis/1.dds",                       // 0 grave label arch
        "Art/Textures/Interface/2D/2DArt/UIImages/InGame/Necropolis/2.dds",                       // 1 corpse buttons
        "Art/Textures/Interface/2D/2DArt/UIImages/InGame/Necropolis/GraveyardCrafting/1.dds",     // 2 book, slots, icons
        "Art/Textures/Interface/2D/2DArt/UIImages/InGame/Necropolis/GraveyardCrafting/2.dds",     // 3 bury window, tabs
        "Art/Textures/Interface/2D/2DArt/UIImages/InGame/Necropolis/Lantern/1.dds",               // 4 lantern top, slots
        "Art/Textures/Interface/2D/2DArt/UIImages/InGame/Necropolis/Lantern/2.dds",               // 5 lantern sides
        "Art/Textures/Interface/2D/2DArt/UIImages/Common/3.dds",                                  // 6 close, buttons
        "Art/Textures/Interface/2D/2DArt/UIImages/InGame/Necropolis/Lantern/3.dds",               // 7 lantern inventory
    ];

    readonly record struct Spr(int Atlas, int X0, int Y0, int X1, int Y1)
    {
        public float W => X1 - X0 + 1;
        public float H => Y1 - Y0 + 1;
    }

    // Grave label (CollectMonstersHover*): the arch with the name plate, its blue (selected) and orange (unique) forms, the base.
    static readonly Spr LabelTop = new(0, 0, 0, 503, 123);
    static readonly Spr LabelTopLeague = new(0, 0, 132, 503, 255);
    static readonly Spr LabelBottom = new(0, 0, 396, 503, 472);
    // Morgue corpse buttons.
    static readonly Spr BurnDefault = new(1, 405, 0, 450, 45), BurnHover = new(1, 350, 54, 395, 99), BurnClicked = new(1, 350, 0, 395, 45);
    static readonly Spr ItemiseDefault = new(1, 439, 162, 484, 207), ItemiseHover = new(1, 384, 216, 429, 261), ItemiseClicked = new(1, 384, 162, 429, 207);
    // Graveyard crafting.
    static readonly Spr BookBg = new(2, 0, 0, 1329, 1170);
    static readonly Spr BurySlot = new(2, 1340, 1743, 1974, 1837);
    static readonly Spr BurySlotHighlight = new(2, 1340, 1640, 1974, 1734);
    static readonly Spr BurySlotLeague = new(2, 1340, 1846, 1974, 1940);
    static readonly Spr GraveHeader = new(2, 1340, 1949, 1915, 2015);
    static readonly Spr PageDivider = new(2, 0, 1999, 315, 2004);
    static readonly Spr BuryWindow = new(3, 0, 0, 848, 1084);
    static readonly Spr BuryButton = new(3, 1005, 1452, 1298, 1526);
    static readonly Spr ContentsDefault = new(3, 1005, 1333, 1287, 1443), ContentsHighlight = new(3, 1589, 1349, 1871, 1459), ContentsClicked = new(3, 1649, 1230, 1931, 1340);
    // Lantern of Arimor.
    static readonly Spr LanternTop = new(4, 0, 736, 768, 947);
    static readonly Spr LanternSides = new(5, 0, 791, 768, 940);
    static readonly Spr LanternBottom = new(5, 0, 600, 768, 766);
    static readonly Spr LanternIconSlot = new(4, 594, 501, 736, 642);
    static readonly Spr LanternModsSlot = new(5, 538, 0, 1000, 141);
    static readonly Spr LanternModsSlotSelected = new(5, 538, 300, 997, 440);
    static readonly Spr LanternLockerDefault = new(4, 898, 551, 999, 744), LanternLockerHover = new(4, 908, 349, 1009, 542), LanternLockerClicked = new(4, 778, 651, 879, 844);
    static readonly Spr LanternButtonDefault = new(4, 780, 0, 956, 190), LanternButtonHover = new(4, 594, 199, 770, 389), LanternButtonClicked = new(4, 594, 0, 770, 190);
    static readonly Spr TierGreen = new(4, 780, 349, 835, 387), TierRed = new(4, 778, 853, 833, 891);
    static readonly Spr[] TierNumbers =
    [
        new(4, 966, 0, 1015, 34), new(4, 966, 43, 1015, 77), new(4, 966, 86, 1015, 120), new(4, 837, 923, 886, 957),
        new(4, 966, 129, 1015, 163), new(4, 845, 349, 894, 383), new(4, 716, 651, 765, 685), new(4, 778, 900, 827, 934),
    ];
    // Common.
    static readonly Spr CloseNormal = new(6, 300, 718, 340, 758), CloseHover = new(6, 629, 723, 669, 763), CloseDown = new(6, 96, 708, 136, 748);
    static readonly Spr BtnLeft = new(6, 499, 640, 530, 697), BtnMid = new(6, 432, 641, 463, 698), BtnRight = new(6, 326, 652, 356, 709);
    static readonly Spr BtnHoverLeft = new(6, 8, 642, 39, 699), BtnHoverMid = new(6, 8, 642, 39, 699), BtnHoverRight = new(6, 113, 642, 143, 699);
    static readonly Spr BtnDownLeft = new(6, 823, 625, 854, 682), BtnDownMid = new(6, 375, 641, 406, 698);

    static readonly Dictionary<string, Spr> FamilyIcons = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Undead"] = new(2, 997, 1999, 1029, 2031), ["Beast"] = new(2, 1039, 1999, 1071, 2031),
        ["Eldritch"] = new(2, 1081, 1999, 1113, 2031), ["Demon"] = new(2, 1123, 1999, 1155, 2031),
        ["Construct"] = new(2, 1165, 1999, 1197, 2031), ["Humanoid"] = new(2, 1207, 1999, 1239, 2031),
    };

    static readonly Dictionary<string, Spr> Illustrations = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BodyArmour"] = new(2, 1339, 0, 1664, 401), ["Boots"] = new(2, 1674, 0, 1999, 401),
        ["Bow"] = new(2, 1339, 410, 1664, 811), ["Claw"] = new(2, 1674, 410, 1999, 811),
        ["Dagger"] = new(2, 1339, 820, 1664, 1221), ["Gloves"] = new(2, 1674, 820, 1999, 1221),
        ["Helmet"] = new(2, 335, 1179, 660, 1580), ["OneHandAxe"] = new(2, 1005, 1179, 1330, 1580),
        ["OneHandMace"] = new(2, 1340, 1230, 1665, 1631), ["OneHandSword"] = new(2, 1675, 1230, 2000, 1631),
        ["Quiver"] = new(2, 670, 1589, 995, 1990), ["Ring"] = new(2, 1005, 1589, 1330, 1990),
        ["RuneDagger"] = new(3, 858, 0, 1183, 401), ["Sceptre"] = new(3, 1193, 0, 1518, 401),
        ["Shield"] = new(3, 1528, 0, 1853, 401), ["Staff"] = new(3, 858, 410, 1183, 811),
        ["TwoHandAxe"] = new(3, 1193, 410, 1518, 811), ["TwoHandMace"] = new(3, 1528, 410, 1853, 811),
        ["TwoHandSword"] = new(3, 858, 820, 1183, 1221), ["Wand"] = new(3, 1528, 820, 1853, 1221),
        ["Warstaff"] = new(3, 0, 1093, 325, 1494), ["Amulet"] = new(3, 335, 1093, 660, 1494),
        ["Belt"] = new(3, 670, 1230, 995, 1631),
    };

    static readonly (string Name, string[] Types)[] TomeCategories =
    [
        ("Armour", ["Helmet", "BodyArmour", "Gloves", "Boots", "Shield"]),
        ("Weapons", ["Bow", "Quiver", "Wand", "Claw", "Dagger", "RuneDagger", "OneHandSword", "TwoHandSword", "OneHandAxe",
                     "TwoHandAxe", "OneHandMace", "TwoHandMace", "Sceptre", "Staff", "Warstaff"]),
        ("Jewellery", ["Amulet", "Ring", "Belt"]),
    ];

    // Retail text colours.
    static readonly uint ColTitle = OverlayColors.Rgba(232, 222, 200);
    static readonly uint ColCaption = OverlayColors.Rgba(150, 145, 135);
    static readonly uint ColValue = OverlayColors.Rgba(235, 235, 235);
    static readonly uint ColMagic = OverlayColors.Rgba(136, 136, 255);
    static readonly uint ColDevoted = OverlayColors.Rgba(230, 196, 92);
    static readonly uint ColInk = OverlayColors.Rgba(48, 40, 32);
    /// <summary>Unique item brown (the game's unique name colour), for a family unique in the Tome.</summary>
    static readonly uint ColUnique = OverlayColors.Rgba(150, 80, 20);
    static readonly uint ColButton = OverlayColors.Rgba(222, 196, 150);

    readonly OverlayTextureHandle[] _atlasTex = new OverlayTextureHandle[Atlases.Length];
    readonly (uint W, uint H)[] _atlasSize = new (uint, uint)[Atlases.Length];
    bool _artTried;
    OverlayFontHandle _font;

    View _view;
    int _graveSlot = -1;
    string? _tomeCategory;
    string _filter = "";
    int _lanternPick = -1;
    int _cremateArmed = -1;
    readonly Dictionary<string, bool> _hov = [];
    readonly Dictionary<string, bool> _act = [];

    void EnsureArt(IClientContext ctx)
    {
        if (_artTried) return;
        _artTried = true;
        for (int i = 0; i < Atlases.Length; i++)
        {
            try
            {
                _atlasTex[i] = ctx.Game.Overlay.LoadGameTexture(Atlases[i]);
                if (_atlasTex[i].IsValid && ctx.Game.Overlay.TryGetTextureSize(_atlasTex[i], out uint w, out uint h)) _atlasSize[i] = (w, h);
            }
            catch (Exception ex) { ctx.Logger.Warn($"necropolis: loading {Atlases[i]} failed: {ex.Message}"); }
        }
        try
        {
            var bytes = ctx.Game.Files.ReadAllBytes(FontPath);
            if (bytes is not null && bytes.Length > 100) _font = ctx.Game.Overlay.LoadFontFromBytes(bytes.ToArray(), 32f);
        }
        catch (Exception ex) { ctx.Logger.Warn($"necropolis: loading {FontPath} failed: {ex.Message}"); }
        ctx.Logger.Info($"necropolis: retail art {_atlasTex.Count(t => t.IsValid)}/{Atlases.Length} atlases, font {(_font.IsValid ? "Fontin SmallCaps" : "default")}");
    }

    void Open(View view, int slot = -1)
    {
        _view = view;
        if (view == View.Grave) { _graveSlot = slot; _selectedCorpseId = -1; }
        if (view == View.Lantern) _lanternPick = -1;
    }

    // ---- drawing helpers ----------------------------------------------------------------------------------------
    bool ArtOk(Spr s) => _atlasTex[s.Atlas].IsValid && _atlasSize[s.Atlas].W > 0;

    void Img(IOverlayDraw ui, Spr s, float x, float y, float w, float h, uint tint = 0xFFFFFFFFu)
    {
        if (!ArtOk(s)) return;
        var (aw, ah) = _atlasSize[s.Atlas];
        ui.SetCursorPosX(x);
        ui.SetCursorPosY(y);
        ui.Image(_atlasTex[s.Atlas], w, h, tint, 0u, s.X0 / (float)aw, s.Y0 / (float)ah, (s.X1 + 1) / (float)aw, (s.Y1 + 1) / (float)ah);
    }

    bool Hit(IOverlayDraw ui, string id, float x, float y, float w, float h)
    {
        ui.SetCursorPosX(x);
        ui.SetCursorPosY(y);
        bool clicked = ui.Selectable(id, false, OverlaySelectableFlags.None, w, h);
        _hov[id] = ui.IsItemHovered();
        _act[id] = ui.IsItemActive();
        return clicked;
    }

    bool Hov(string id) => _hov.GetValueOrDefault(id);
    bool Act(string id) => _act.GetValueOrDefault(id);

    float TextW(IOverlayDraw ui, string text, float px)
    {
        const float measurePx = 20f;
        if (_font.IsValid) ui.PushFont(_font, measurePx);
        float w = ui.CalcTextSize(text).X;
        if (_font.IsValid) ui.PopFont();
        return w * px / measurePx;
    }

    /// <summary>Text at (x, y); centred in [x, x + w] when w &gt; 0, right-aligned to x when w &lt; 0.</summary>
    void Txt(IOverlayDraw ui, string text, uint color, float px, float x, float y, float w = 0f)
    {
        if (string.IsNullOrEmpty(text)) return;
        float tx = x;
        if (w > 0f) tx = x + MathF.Max(0f, (w - TextW(ui, text, px)) * 0.5f);
        else if (w < 0f) tx = x - TextW(ui, text, px);
        ui.SetCursorPosX(tx);
        ui.SetCursorPosY(y);
        if (_font.IsValid) ui.PushFont(_font, px);
        ui.TextColored(color, text);
        if (_font.IsValid) ui.PopFont();
    }

    bool SpriteButton(IOverlayDraw ui, string id, Spr normal, Spr hover, Spr down, float x, float y, float w, float h)
    {
        Img(ui, Act(id) ? down : Hov(id) ? hover : normal, x, y, w, h);
        return Hit(ui, id, x, y, w, h);
    }

    /// <summary>The standard three-piece brown PoE button with a centred caption.</summary>
    bool TextButton(IOverlayDraw ui, string id, string caption, float x, float y, float w, float h, float px)
    {
        bool hover = Hov(id), down = Act(id);
        float cap = h * 31f / 58f;
        var (l, m, r) = down ? (BtnDownLeft, BtnDownMid, BtnRight) : hover ? (BtnHoverLeft, BtnHoverMid, BtnHoverRight) : (BtnLeft, BtnMid, BtnRight);
        Img(ui, l, x, y, cap, h);
        Img(ui, m, x + cap, y, MathF.Max(0f, w - 2f * cap), h);
        Img(ui, r, x + w - cap, y, cap, h);
        bool clicked = Hit(ui, id, x, y, w, h);
        Txt(ui, caption, hover ? ColValue : ColButton, px, x, y + (h - px) * 0.5f - 1f, w);
        return clicked;
    }

    void PushPlain(float x, float y, float w, float h, IOverlayDraw ui)
    {
        ui.SetNextWindowPos(x, y, OverlayCond.Always, 0f, 0f);
        ui.SetNextWindowSize(w, h, OverlayCond.Always);
        ui.PushStyleVar(OverlayStyleVar.WindowPadding, 0f, 0f);
        ui.PushStyleVar(OverlayStyleVar.WindowBorderSize, 0f);
        ui.PushStyleVar(OverlayStyleVar.ItemSpacing, 0f, 0f);
        ui.PushStyleVar(OverlayStyleVar.FramePadding, 4f, 2f);
        ui.PushStyleVar(OverlayStyleVar.WindowRounding, 0f);
        ui.PushStyleColor(OverlayStyleColor.WindowBg, 0u);
        ui.PushStyleColor(OverlayStyleColor.ChildBg, 0u);
        ui.PushStyleColor(OverlayStyleColor.Border, 0u);
        ui.PushStyleColor(OverlayStyleColor.Header, 0u);
        ui.PushStyleColor(OverlayStyleColor.HeaderHovered, 0u);
        ui.PushStyleColor(OverlayStyleColor.HeaderActive, 0u);
        ui.PushStyleColor(OverlayStyleColor.FrameBg, 0u);
        ui.PushStyleColor(OverlayStyleColor.ScrollbarBg, OverlayColors.Rgba(0, 0, 0, 90));
        ui.PushStyleColor(OverlayStyleColor.ScrollbarGrab, OverlayColors.Rgba(92, 86, 76, 220));
    }

    const OverlayWindowFlags PlainFlags = NoKeys | OverlayWindowFlags.NoTitleBar | OverlayWindowFlags.NoResize
        | OverlayWindowFlags.NoMove | OverlayWindowFlags.NoCollapse | OverlayWindowFlags.NoBackground
        | OverlayWindowFlags.NoScrollbar | OverlayWindowFlags.NoScrollWithMouse | OverlayWindowFlags.NoSavedSettings;

    static void PopPlain(IOverlayDraw ui)
    {
        ui.PopStyleColor(9);
        ui.PopStyleVar(5);
    }

    // ---- HUD button: the Lantern of Arimor medallion ---------------------------------------------------------------
    /// <summary>The round Necropolis button beside the life globe. Hidden for now: Arimor's "View Necropolis Morgue", the
    /// door medallions, the Map Device and /lantern open the same windows.</summary>
    static readonly bool ShowHudButton = false;

    void DrawHudButton(IOverlayDraw ui, float k, float dw, float dh)
    {
        float w = 58f * k, h = w * LanternButtonDefault.H / LanternButtonDefault.W;
        float x = dw - 318f * k, y = dh - 162f * k - h;
        PushPlain(x, y, w, h, ui);
        ui.BeginWindow("##necro_hud", PlainFlags);
        try
        {
            if (ArtOk(LanternButtonDefault))
            {
                if (SpriteButton(ui, "##necro_hud_btn", LanternButtonDefault, LanternButtonHover, LanternButtonClicked, 0f, 0f, w, h))
                    ToggleHud();
            }
            else if (ui.Button("Necropolis", w, h))
            {
                ToggleHud();
            }
            if (Hov("##necro_hud_btn"))
            {
                ui.BeginTooltip();
                ui.TextColored(ColTitle, "Necropolis");
                if (_state is { } s)
                    ui.TextColored(ColCaption, $"Morgue {s.Morgue.Length}/{s.MaxMorgue}   Buried {s.Summary.Buried}/88");
                ui.TextColored(ColCaption, _state?.InCombat == true ? "Click to open the Lantern of Arimor" : "Click to open the Necropolis Morgue");
                ui.EndTooltip();
            }
        }
        finally
        {
            ui.EndWindow();
            PopPlain(ui);
        }
    }

    // ---- the Lantern medallion above each door into a combat area --------------------------------------------------
    const float DoorLanternRange = 1500f;   // world units from the player
    const float DoorLanternLift = 210f;     // px (at 1080p) above the door's base: the top middle of its arch

    void DrawDoorLanterns(IOverlayDraw ui, DoorDto[] doors, float k, float dw, float dh)
    {
        if (_ctx is not { } ctx || ctx.Game.World.GetLocalPlayer() is not { } me) return;
        var mePos = me.Position;
        float size = 66f * k, h = size * LanternButtonDefault.H / LanternButtonDefault.W;
        foreach (var door in doors)
        {
            if (ctx.Game.World.GetEntityPosition(door.Id) is not { } pos) continue;
            float dx = pos.X - mePos.X, dy = pos.Y - mePos.Y;
            if (dx * dx + dy * dy > DoorLanternRange * DoorLanternRange) continue;
            if (!ctx.Game.Camera.TryWorldToScreen(pos.X, pos.Y, pos.Z, out float sx, out float sy)) continue;
            sy -= DoorLanternLift * k;
            if (sx < -size || sx > dw + size || sy < h || sy > dh + h || UnderPanel(sx - size * 0.5f, size)) continue;

            string id = $"##necro_door_{door.Id}";
            PushPlain(sx - size * 0.5f, sy - h, size, h, ui);
            ui.BeginWindow($"##necro_door_win_{door.Id}", PlainFlags | OverlayWindowFlags.NoBringToFrontOnFocus);
            try
            {
                if (SpriteButton(ui, id, LanternButtonDefault, LanternButtonHover, LanternButtonClicked, 0f, 0f, size, h))
                    _ctx?.Net.Send(new PreviewLantern(door.Area));
                if (Hov(id))
                {
                    ui.BeginTooltip();
                    if (_font.IsValid) ui.PushFont(_font, 17f * k);
                    ui.TextColored(ColTitle, "The Lantern of Arimor");
                    if (_font.IsValid) ui.PopFont();
                    ui.TextColored(ColCaption, $"See the haunted packs of {door.Name}");
                    ui.EndTooltip();
                }
            }
            finally
            {
                ui.EndWindow();
                PopPlain(ui);
            }
        }
    }

    // ---- the game's own panels: world labels never draw over them -------------------------------------------------
    // Each open panel's live outer box (IScreensService.TryGetPanelExteriorBounds, virtual UI units 1600 high) covers the
    // labels under it; full-screen panels hide them all. Always-on HUD parts (the HUD, minimap, chat) do not count.
    static readonly GamePanel[] FullScreenPanels =
    [
        GamePanel.EscapeMenu, GamePanel.PassiveTree, GamePanel.AtlasPassiveTree, GamePanel.DeathScreen,
        GamePanel.Cosmetics, GamePanel.TradeMarket, GamePanel.CurrencyExchange,
    ];
    static readonly GamePanel[] CoveringPanels = [.. Enum.GetValues<GamePanel>().Distinct()
        .Where(p => p is not (GamePanel.None or GamePanel.Hud or GamePanel.Minimap or GamePanel.ChatBox))];
    bool _fullPanel;
    readonly List<(float X, float Y, float W, float H)> _panelBoxes = [];
    bool _hudSeen;

    void ReadOpenPanels(IClientContext ctx, float dw, float dh)
    {
        var screens = ctx.Game.Screens;
        _fullPanel = false;
        _panelBoxes.Clear();
        // Screens the SDK does not list (the in-game Shop, …) hide the whole HUD: with the HUD gone while in game, every
        // label goes too. Only once the HUD was seen open, so a HUD the SDK cannot read never hides them for good.
        bool hud;
        try { hud = screens.IsPanelOpen(GamePanel.Hud); } catch { hud = true; }
        if (hud) { _hudSeen = true; _labelsWaitHud = false; }
        else if (_hudSeen && screens.IsInGame) _fullPanel = true;
        if (_labelsIn > 0f || _labelsWaitHud && _labelsIn > -4f) _fullPanel = true;   // at most 5 s, should the HUD never report
        float scale = dh / 1600f, side = dh * 632f / 1080f;
        foreach (var panel in CoveringPanels)
        {
            bool isOpen;
            try { isOpen = screens.IsPanelOpen(panel); } catch { continue; }
            if (!isOpen) continue;
            if (FullScreenPanels.Contains(panel)) { _fullPanel = true; continue; }
            if (screens.TryGetPanelExteriorBounds(panel, out var r) && r.Width > 0 && r.Height > 0)
                _panelBoxes.Add((r.X * scale, r.Y * scale, r.Width * scale, r.Height * scale));
            else if (panel == GamePanel.LeftSide) _panelBoxes.Add((0f, 0f, side, dh));
            else if (panel == GamePanel.RightSide) _panelBoxes.Add((dw - side, 0f, side, dh));
        }
    }

    /// <summary>Whether a label spanning x..x+w (around height y) lies under an open game panel.</summary>
    bool UnderPanel(float x, float w, float y = -1f)
    {
        if (_fullPanel) return true;
        foreach (var (bx, by, bw, bh) in _panelBoxes)
            if (x + w > bx && x < bx + bw && (y < 0f || (y > by && y < by + bh))) return true;
        return false;
    }

    // ---- collectable corpses on the ground (retail 3.24.0b: Collect sends it to the Morgue, Itemise makes a Filled Coffin)
    const float GroundCorpseRange = 1100f;   // world units from the player

    void DrawGroundCorpses(IOverlayDraw ui, GroundCorpseDto[] fallen, float k, float dw, float dh)
    {
        if (_ctx is not { } ctx || ctx.Game.World.GetLocalPlayer() is not { } me) return;
        var mePos = me.Position;
        float w = 300f * k, h = 74f * k, px = 15f * k, bh = 24f * k, bw = 88f * k;
        foreach (var c in fallen)
        {
            if (c.Entity == 0 || ctx.Game.World.GetEntityPosition(c.Entity) is not { } pos) continue;
            float dx = pos.X - mePos.X, dy = pos.Y - mePos.Y;
            if (dx * dx + dy * dy > GroundCorpseRange * GroundCorpseRange) continue;
            if (!ctx.Game.Camera.TryWorldToScreen(pos.X, pos.Y, pos.Z, out float sx, out float sy)) continue;
            float x = sx - w * 0.5f, y = sy - h - 30f * k;
            if (x < -w || x > dw || y < 0f || y > dh || UnderPanel(x, w)) continue;

            PushPlain(x, y, w, h, ui);
            ui.BeginWindow($"##necro_fallen_{c.Id}", PlainFlags | OverlayWindowFlags.NoBringToFrontOnFocus);
            try
            {
                Img(ui, BurySlot, 0f, 0f, w, h, OverlayColors.Rgba(255, 255, 255, 235));
                string title = c.Mod.Length > 44 ? c.Mod[..43] + "…" : c.Mod;
                Txt(ui, title, ColMagic, px, 0f, 6f * k, w);
                Txt(ui, $"{c.Name}  ·  Level {c.Level}", ColCaption, px - 2f * k, 0f, 6f * k + px + 2f * k, w);
                float by = h - bh - 6f * k, gap = 10f * k, bx = (w - 2f * bw - gap) * 0.5f;
                if (TextButton(ui, $"##necro_fallen_collect_{c.Id}", "Collect", bx, by, bw, bh, px - 1f * k))
                    _ctx?.Net.Send(new CollectGroundCorpse(c.Id));
                if (Hov($"##necro_fallen_collect_{c.Id}")) Tip(ui, "Call the Undertaker to collect this corpse");
                if (TextButton(ui, $"##necro_fallen_itemise_{c.Id}", "Itemise", bx + bw + gap, by, bw, bh, px - 1f * k))
                    _ctx?.Net.Send(new ItemiseGroundCorpse(c.Id));
                if (Hov($"##necro_fallen_itemise_{c.Id}")) Tip(ui, "Add this Corpse to a Filled Coffin Item");
            }
            finally
            {
                ui.EndWindow();
                PopPlain(ui);
            }
        }
    }

    void Tip(IOverlayDraw ui, string text)
    {
        ui.BeginTooltip();
        ui.TextColored(ColValue, text);
        ui.EndTooltip();
    }

    void ToggleHud()
    {
        if (_view != View.None) { _view = View.None; return; }
        Open(_state?.InCombat == true ? View.Lantern : View.Morgue);
        if (_state is null) _ctx?.Net.Send(new ClientReady());
    }

    // ---- grave labels above the in-world headstones -----------------------------------------------------------------
    /// <summary>
    /// Every filled grave floats the retail grave label above its headstone (the stone arch with the corpse's name, then
    /// "Corpse Level", "Monster Category" with the family icon and the crafting modifier); empty graves near the player
    /// float the same arch reading "Empty Grave". Clicking either opens the Necropolis Grave window for that grave.
    /// </summary>
    void DrawGraveLabels(IOverlayDraw ui, NecropolisState s, uint[] graveIds, float k, float dw, float dh)
    {
        if (_ctx is not { } ctx) return;
        if (!ReferenceEquals(_graveSpotsFor, graveIds))
        {
            if (!_graveSpotsFor.AsSpan().SequenceEqual(graveIds)) _graveSpots.Clear();
            _graveSpotsFor = graveIds;
        }

        var game = ctx.Game;
        if (game.World.GetLocalPlayer() is not { } me) return;
        var mePos = me.Position;
        var graveBySlot = new Dictionary<int, GraveDto>(s.Graves.Length);
        foreach (var g in s.Graves) graveBySlot[g.Slot] = g;

        float lift = GraveIconLift * k;
        for (int slot = 0; slot < graveIds.Length; slot++)
        {
            uint id = graveIds[slot];
            if (id == 0) continue;
            if (!_graveSpots.TryGetValue(slot, out var pos))
            {
                if (game.World.GetEntityPosition(id) is not { } found) continue;
                _graveSpots[slot] = pos = found;
                if (!_graveSpotLogged)
                {
                    _graveSpotLogged = true;
                    bool ok = game.Camera.TryWorldToScreen(found.X, found.Y, found.Z, out float px, out float py);
                    ctx.Logger.Info($"necropolis: grave {slot + 1} entity {id} at ({found.X:0}, {found.Y:0}, {found.Z:0}) -> screen {(ok ? $"({px:0}, {py:0})" : "off")}; player at ({mePos.X:0}, {mePos.Y:0}, {mePos.Z:0})");
                }
            }

            bool filled = graveBySlot.TryGetValue(slot, out var grave);
            float dx = pos.X - mePos.X, dy = pos.Y - mePos.Y;
            float range = filled ? GraveIconRange : EmptyGraveIconRange;
            if (dx * dx + dy * dy > range * range) continue;
            if (!game.Camera.TryWorldToScreen(pos.X, pos.Y, pos.Z, out float sx, out float sy)) continue;
            sy -= lift;
            if (sx < -200f * k || sx > dw + 200f * k || sy < 0f || sy > dh + 160f * k || UnderPanel(sx - 90f * k, 180f * k)) continue;

            if (DrawGraveLabel(ui, slot, filled ? grave : null, sx, sy, k))
                Open(View.Grave, slot);
        }
    }

    bool DrawGraveLabel(IOverlayDraw ui, int slot, GraveDto? grave, float sx, float sy, float k)
    {
        float w = (grave is null ? 190f : 262f) * k;
        float topH = w * LabelTop.H / LabelTop.W;
        float botH = w * LabelBottom.H / LabelBottom.W;
        float line = 17f * k, px = 15f * k;
        List<string> modLines = grave is null ? [] : Wrap(grave.Mod, 30).ToList();
        int bodyLines = grave is null ? 0 : 2 + modLines.Count;
        float bodyH = bodyLines == 0 ? 0f : bodyLines * line + 8f * k;
        float h = topH + bodyH + botH * 0.6f;
        float x = sx - w * 0.5f, y = sy - h;
        string hit = $"##necro_grave_label_{slot}";
        bool focused = _view == View.Grave && _graveSlot == slot;
        bool clicked;

        PushPlain(x, y, w, h, ui);
        ui.BeginWindow($"##necro_grave_{slot}", PlainFlags | OverlayWindowFlags.NoBringToFrontOnFocus);
        try
        {
            float inset = w * 0.07f;
            if (bodyH > 0f)
                Img(ui, BurySlot, inset, topH - 6f * k, w - 2f * inset, bodyH + 10f * k, OverlayColors.Rgba(255, 255, 255, 235));
            Img(ui, focused || Hov(hit) ? LabelTopLeague : LabelTop, 0f, 0f, w, topH);
            Img(ui, LabelBottom, 0f, topH + bodyH - botH * 0.4f, w, botH);
            clicked = Hit(ui, hit, 0f, 0f, w, h);

            // Name in the arch's plate (the plate spans about 20%-80% across, 35%-75% down the arch).
            Txt(ui, grave?.Name ?? "Empty Grave", ColTitle, 16f * k, w * 0.2f, topH * 0.55f - 8f * k, w * 0.6f);

            if (grave is not null)
            {
                float y0 = topH + 2f * k;
                string lvlCap = "Corpse Level: ", lvl = grave.Level.ToString();
                float lw = TextW(ui, lvlCap, px) + TextW(ui, lvl, px);
                float lx = (w - lw) * 0.5f;
                Txt(ui, lvlCap, ColCaption, px, lx, y0);
                Txt(ui, lvl, ColValue, px, lx + TextW(ui, lvlCap, px), y0);

                string catCap = "Monster Category: ";
                float icon = 15f * k;
                bool hasIcon = FamilyIcons.TryGetValue(grave.Family, out var fam) && ArtOk(fam);
                float cw = TextW(ui, catCap, px) + (hasIcon ? icon + 3f * k : 0f) + TextW(ui, grave.Family, px);
                float cx = (w - cw) * 0.5f, cy = y0 + line;
                Txt(ui, catCap, ColCaption, px, cx, cy);
                cx += TextW(ui, catCap, px);
                if (hasIcon) { Img(ui, fam, cx, cy + 1f * k, icon, icon); cx += icon + 3f * k; }
                Txt(ui, grave.Family, ColValue, px, cx, cy);

                for (int i = 0; i < modLines.Count; i++)
                    Txt(ui, modLines[i], ColMagic, px, 0f, y0 + (2 + i) * line, w);
            }
        }
        finally
        {
            ui.EndWindow();
            PopPlain(ui);
        }
        return clicked;
    }

    // ---- the Necropolis Grave window -----------------------------------------------------------------------------
    void DrawGraveWindow(IOverlayDraw ui, NecropolisState s, float k, float dw, float dh)
    {
        if (!s.InHub || _graveSlot < 0) { _view = View.None; return; }
        var grave = s.Graves.FirstOrDefault(g => g.Slot == _graveSlot);
        string title = "Necropolis Grave";

        if (DrawListWindow(ui, "grave", title, k, dw, dh, out float lx, out float ly, out float lw, out float lh, out float by, out var close))
        {
            if (grave is not null)
            {
                // A filled grave lists its corpse; Craft opens the Tome of Arimor, Unbury returns it to the Morgue.
                DrawCorpseRow(ui, "grave_row", grave.Mod, grave.Level, grave.Family, lx, ly, lw, k, selected: true, buttons: false, out _, out _);
            }
            else
            {
                ui.SetCursorPosX(lx);
                ui.SetCursorPosY(ly);
                ui.BeginChild("##necro_grave_list", lw, lh, OverlayChildFlags.None, OverlayWindowFlags.NoBackground);
                float y = 0f;
                foreach (var c in FilteredMorgue(s))
                {
                    if (DrawCorpseRow(ui, $"grave_c{c.Id}", c.Mod, c.Level, c.Family, 0f, y, lw - 14f * k, k, c.Id == _selectedCorpseId, buttons: false, out _, out _))
                        _selectedCorpseId = c.Id;
                    y += RowH(k) + 2f * k;
                }
                if (s.Morgue.Length == 0)
                    Txt(ui, "Your Morgue holds no corpses", ColCaption, 15f * k, 0f, 12f * k, lw - 14f * k);
                ui.EndChild();
            }
        }
        DrawListWindowFooter(ui);
        if (close) _view = View.None;

        // Buttons under the frame.
        float bw = 150f * k, bh = bw * BuryButton.H / BuryButton.W;
        PushPlain(GraveX(k, dw) + (GraveW(k) - (grave is null ? bw : 2f * bw + 12f * k)) * 0.5f, by, grave is null ? bw : 2f * bw + 12f * k, bh, ui);
        ui.BeginWindow("##necro_grave_buttons", PlainFlags);
        try
        {
            if (grave is null)
            {
                if (BuryStyleButton(ui, "##necro_bury", "Bury", 0f, 0f, bw, bh, k) && _selectedCorpseId >= 0)
                    _ctx?.Net.Send(new BuryCorpse(_selectedCorpseId, _graveSlot));
            }
            else
            {
                if (BuryStyleButton(ui, "##necro_craft", "Craft", 0f, 0f, bw, bh, k))
                {
                    _tomeCategory = null;
                    // The craft is this grave's: it and the corpses connected to it by row or column (retail).
                    _ctx?.Net.Send(new SelectItemType(s.SelectedItemType, _graveSlot, s.SelectedBase.Length > 0 ? s.SelectedBase : null));
                    Open(View.Tome);
                }
                if (BuryStyleButton(ui, "##necro_unbury", "Unbury", bw + 12f * k, 0f, bw, bh, k))
                    _ctx?.Net.Send(new ExhumeCorpse(_graveSlot));
            }
        }
        finally
        {
            ui.EndWindow();
            PopPlain(ui);
        }
    }

    bool BuryStyleButton(IOverlayDraw ui, string id, string caption, float x, float y, float w, float h, float k)
    {
        Img(ui, BuryButton, x, y, w, h, Hov(id) ? OverlayColors.Rgba(255, 255, 255, 255) : OverlayColors.Rgba(210, 210, 210, 255));
        bool clicked = Hit(ui, id, x, y, w, h);
        Txt(ui, caption, Hov(id) ? ColValue : ColTitle, 17f * k, x, y + (h - 17f * k) * 0.5f - 1f, w);
        return clicked;
    }

    static float GraveW(float k) => 430f * k;
    static float GraveX(float k, float dw) => MathF.Max(20f * k, dw * 0.5f - GraveW(k) - 120f * k);
    static float RowH(float k) => 58f * k;

    IEnumerable<CorpseDto> FilteredMorgue(NecropolisState s)
    {
        IEnumerable<CorpseDto> list = s.Morgue;
        if (!string.IsNullOrWhiteSpace(_filter))
            list = list.Where(c => c.Mod.Contains(_filter, StringComparison.OrdinalIgnoreCase)
                || c.Family.Contains(_filter, StringComparison.OrdinalIgnoreCase)
                || c.Name.Contains(_filter, StringComparison.OrdinalIgnoreCase));
        // Retail sorts the Morgue by type of craft, then by level.
        return list.OrderBy(c => c.Mod, StringComparer.OrdinalIgnoreCase).ThenByDescending(c => c.Level);
    }

    /// <summary>
    /// The shared stone frame of the Necropolis Grave and Morgue windows (GraveyardBuryWindow, its header plate with the
    /// close button, and the filter box). Returns the inner list rectangle; the caller fills it, then calls
    /// <see cref="DrawListWindowFooter"/>.
    /// </summary>
    bool DrawListWindow(IOverlayDraw ui, string key, string title, float k, float dw, float dh,
        out float lx, out float ly, out float lw, out float lh, out float buttonsY, out bool close)
    {
        float w = GraveW(k), h = w * BuryWindow.H / BuryWindow.W;
        float headerH = w * 0.68f * GraveHeader.H / GraveHeader.W;
        float x = GraveX(k, dw), y = MathF.Max(60f * k, (dh - h - 60f * k) * 0.42f);
        lx = w * 0.115f; ly = headerH * 0.55f + h * 0.065f; lw = w * 0.78f; lh = h * 0.79f;
        buttonsY = y + headerH * 0.55f + h + 4f * k;
        close = false;

        PushPlain(x, y, w, headerH * 0.55f + h, ui);
        ui.BeginWindow($"##necro_{key}_window", PlainFlags);
        Img(ui, BuryWindow, 0f, headerH * 0.55f, w, h);
        float hw = w * 0.68f;
        Img(ui, GraveHeader, (w - hw) * 0.5f, 0f, hw, headerH);
        Txt(ui, title, ColTitle, 20f * k, (w - hw) * 0.5f, headerH * 0.5f - 11f * k, hw);
        float cs = 28f * k;
        close = SpriteButton(ui, $"##necro_{key}_close", CloseNormal, CloseHover, CloseDown, (w + hw) * 0.5f + 6f * k, headerH * 0.5f - cs * 0.5f, cs, cs);

        // Filter box (the dark slot at the bottom of the frame).
        float fy = headerH * 0.55f + h * 0.885f;
        ui.SetCursorPosX(w * 0.36f);
        ui.SetCursorPosY(fy);
        ui.SetNextItemWidth(w * 0.51f);
        if (_font.IsValid) ui.PushFont(_font, 15f * k);
        ui.InputText($"##necro_{key}_filter", ref _filter, "Filter Corpses", 64);
        if (_font.IsValid) ui.PopFont();
        return true;
    }

    static void DrawListWindowFooter(IOverlayDraw ui)
    {
        ui.EndWindow();
        PopPlain(ui);
    }


    /// <summary>One corpse row (GraveyardBurySlot): the crafting modifier centred in blue, "Level: N [family]" below it on
    /// the right; with <paramref name="buttons"/> the retail Itemise (coffin) and Cremate (flame) buttons on the left.</summary>
    bool DrawCorpseRow(IOverlayDraw ui, string id, string mod, int level, string family, float x, float y, float w, float k,
        bool selected, bool buttons, out bool itemise, out bool cremate)
    {
        float h = RowH(k);
        string hid = "##necro_" + id;
        Img(ui, selected ? BurySlotLeague : Hov(hid) ? BurySlotHighlight : BurySlot, x, y, w, h,
            selected || Hov(hid) ? 0xFFFFFFFFu : OverlayColors.Rgba(255, 255, 255, 230));
        // No overlap flag in this overlay: the row's click area leaves out the two buttons on its left.
        float b = 24f * k, btnArea = buttons ? 2f * b + 16f * k : 0f;
        bool clicked = Hit(ui, hid, x + btnArea, y, w - btnArea, h);

        float textX = x, textW = w;
        itemise = cremate = false;
        if (buttons)
        {
            itemise = SpriteButton(ui, hid + "_itm", ItemiseDefault, ItemiseHover, ItemiseClicked, x + 8f * k, y + (h - b) * 0.5f, b, b);
            cremate = SpriteButton(ui, hid + "_brn", BurnDefault, BurnHover, BurnClicked, x + 12f * k + b, y + (h - b) * 0.5f, b, b);
            textX += btnArea;
            textW -= btnArea;
        }

        var lines = Wrap(mod, buttons ? 34 : 40).Take(2).ToList();
        float px = 15f * k;
        float ty = y + 7f * k + (lines.Count == 1 ? 4f * k : 0f);
        foreach (var l in lines) { Txt(ui, l, ColMagic, px, textX, ty, textW); ty += px + 1f * k; }

        float icon = 14f * k;
        float rx = x + w - 10f * k;
        float ly = y + h - px - 6f * k;
        if (FamilyIcons.TryGetValue(family, out var fam) && ArtOk(fam)) { Img(ui, fam, rx - icon, ly + 1f * k, icon, icon); rx -= icon + 3f * k; }
        Txt(ui, level.ToString(), ColValue, px, rx, ly, -1f);
        Txt(ui, "Level: ", ColCaption, px, rx - TextW(ui, level.ToString(), px), ly, -1f);
        return clicked;
    }

    // ---- the Necropolis Morgue -------------------------------------------------------------------------------------
    void DrawMorgueWindow(IOverlayDraw ui, NecropolisState s, float k, float dw, float dh)
    {
        DrawListWindow(ui, "morgue", "Necropolis Morgue", k, dw, dh, out float lx, out float ly, out float lw, out float lh, out float by, out var close);
        ui.SetCursorPosX(lx);
        ui.SetCursorPosY(ly);
        ui.BeginChild("##necro_morgue_list", lw, lh, OverlayChildFlags.None, OverlayWindowFlags.NoBackground);
        float y = 0f;
        foreach (var c in FilteredMorgue(s))
        {
            DrawCorpseRow(ui, $"morgue_c{c.Id}", c.Mod, c.Level, c.Family, 0f, y, lw - 14f * k, k, false, buttons: true, out bool itemise, out bool cremate);
            if (itemise) _ctx?.Net.Send(new ItemiseCorpse(c.Id));
            if (cremate)
            {
                // Retail confirms before destroying a corpse: the first click arms the flame, the second cremates.
                if (_cremateArmed == c.Id) { _ctx?.Net.Send(new CremateCorpse(c.Id)); _cremateArmed = -1; }
                else _cremateArmed = c.Id;
            }
            if (_cremateArmed == c.Id && (Hov($"##necro_morgue_c{c.Id}_brn") || Act($"##necro_morgue_c{c.Id}_brn")))
            {
                ui.BeginTooltip();
                ui.TextColored(ColDevoted, "Click again to cremate this corpse (it is destroyed)");
                ui.EndTooltip();
            }
            y += RowH(k) + 2f * k;
        }
        if (s.Morgue.Length == 0)
            Txt(ui, "Slay haunted monsters to collect corpses", ColCaption, 15f * k, 0f, 12f * k, lw - 14f * k);
        ui.EndChild();
        DrawListWindowFooter(ui);
        if (close) _view = View.None;

        float bw = 150f * k, bh = bw * BuryButton.H / BuryButton.W;
        PushPlain(GraveX(k, dw) + (GraveW(k) - bw) * 0.5f, by, bw, bh + 22f * k, ui);
        ui.BeginWindow("##necro_morgue_buttons", PlainFlags);
        try
        {
            if (!s.InHub)
            {
                if (BuryStyleButton(ui, "##necro_visit", "Visit", 0f, 0f, bw, bh, k))
                    _ctx?.Net.Send(new VisitNecropolis());
            }
            Txt(ui, $"{s.Morgue.Length} / {s.MaxMorgue} corpses", ColCaption, 14f * k, 0f, bh + 4f * k, bw);
        }
        finally
        {
            ui.EndWindow();
            PopPlain(ui);
        }
    }

    // ---- the Tome of Arimor ----------------------------------------------------------------------------------------
    void DrawTome(IOverlayDraw ui, NecropolisState s, float k, float dw, float dh)
    {
        float w = MathF.Min(860f * k, dw * 0.8f), h = w * BookBg.H / BookBg.W;
        float tabW = 150f * k, tabH = 28f * k;
        float x = (dw - w) * 0.5f + tabW * 0.5f, y = MathF.Max(20f * k, (dh - h) * 0.45f);
        string type = s.SelectedItemType;
        string? category = _tomeCategory;

        // Side tabs: Contents, then the item types of the open category.
        var tabs = new List<(string Label, string? Type)> { ("Contents", null) };
        if (category is not null)
            foreach (var t in TomeCategories.First(c => c.Name == category).Types) tabs.Add((Pretty(t), t));
        PushPlain(x - tabW + 14f * k, y + h * 0.15f, tabW, tabs.Count * (tabH + 3f * k), ui);
        ui.BeginWindow("##necro_tome_tabs", PlainFlags);
        try
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                var (label, t) = tabs[i];
                string id = $"##necro_tab_{i}";
                bool sel = t is null ? category is null : string.Equals(t, type, StringComparison.OrdinalIgnoreCase);
                float ty = i * (tabH + 3f * k);
                Img(ui, sel ? BurySlotLeague : Hov(id) ? BurySlotHighlight : BurySlot, 0f, ty, tabW, tabH);
                if (Hit(ui, id, 0f, ty, tabW, tabH))
                {
                    if (t is null) _tomeCategory = null;
                    else _ctx?.Net.Send(new SelectItemType(t, _graveSlot));
                }
                float ic = tabH - 6f * k;
                if (TabIcons.TryGetValue(t ?? "Contents", out var tabIcon)) Img(ui, tabIcon, 6f * k, ty + 3f * k, ic, ic);
                Txt(ui, label, sel ? ColValue : ColTitle, 15f * k, 10f * k + ic, ty + (tabH - 15f * k) * 0.5f - 1f);
            }
        }
        finally
        {
            ui.EndWindow();
            PopPlain(ui);
        }

        PushPlain(x, y, w, h, ui);
        ui.BeginWindow("##necro_tome", PlainFlags);
        try
        {
            Img(ui, BookBg, 0f, 0f, w, h);
            Txt(ui, "The Tome of Arimor", ColTitle, 22f * k, w * 0.295f, h * 0.137f - 12f * k, w * 0.41f);
            float cs = 28f * k;
            if (SpriteButton(ui, "##necro_tome_close", CloseNormal, CloseHover, CloseDown, w * 0.955f - cs, h * 0.12f, cs, cs))
                _view = View.None;

            // Left page.
            float pl = w * 0.125f, pw = w * 0.32f, pt = h * 0.19f, pb = h * 0.9f;
            if (category is null)
            {
                float bw = pw * 0.62f, bh = bw * ContentsDefault.H / ContentsDefault.W;
                float by = pt + (pb - pt - 3f * bh - 2f * 10f * k) * 0.5f;
                foreach (var (name, types) in TomeCategories)
                {
                    string id = "##necro_cat_" + name;
                    if (SpriteButton(ui, id, ContentsDefault, ContentsHighlight, ContentsClicked, pl + (pw - bw) * 0.5f, by, bw, bh))
                    {
                        _tomeCategory = name;
                        if (!types.Contains(type, StringComparer.OrdinalIgnoreCase)) _ctx?.Net.Send(new SelectItemType(types[0], _graveSlot));
                    }
                    Txt(ui, name, ColInk, 17f * k, pl + (pw - bw) * 0.5f, by + (bh - 17f * k) * 0.5f - 1f, bw);
                    by += bh + 10f * k;
                }
            }
            else
            {
                float iw = pw * 0.62f, ih = iw * 401f / 326f;
                if (Illustrations.TryGetValue(type, out var ill))
                    Img(ui, ill, pl + (pw - iw) * 0.5f, pt + 6f * k, iw, ih);
                float ty = pt + ih + 18f * k;
                Img(ui, PageDivider, pl + pw * 0.12f, ty, pw * 0.76f, 3f * k);
                ty += 10f * k;
                if (s.UniqueCraft.Length > 0)
                {
                    // Four corpses of one Eternal family: the craft makes its unique.
                    Txt(ui, $"Unique: {s.UniqueCraft}", ColUnique, 16f * k, pl, ty, pw); ty += 18f * k;
                    Txt(ui, s.Summary.Corrupt ? "Rarity: Unique (Corrupted)" : "Rarity: Unique", ColInk, 16f * k, pl, ty, pw); ty += 18f * k;
                }
                else
                {
                    // The base: any of the type's (retail Tome) up to the craft's item level, chosen with the arrows.
                    var bases = s.TomeBases ?? [];
                    int at = Array.FindIndex(bases, b => b.Id == s.SelectedBase);
                    string baseName = at >= 0 ? bases[at].Name : bases.Length > 0 ? "Any base" : Pretty(type);
                    float ab = 20f * k;
                    if (bases.Length > 0)
                    {
                        if (TextButton(ui, "##necro_base_prev", "<", pl, ty - 2f * k, ab, ab, 14f * k))
                            _ctx?.Net.Send(new SelectItemType(type, _graveSlot, at <= 0 ? (at == 0 ? "" : bases[^1].Id) : bases[at - 1].Id));
                        if (TextButton(ui, "##necro_base_next", ">", pl + pw - ab, ty - 2f * k, ab, ab, 14f * k))
                            _ctx?.Net.Send(new SelectItemType(type, _graveSlot, at + 1 >= bases.Length ? "" : bases[at + 1].Id));
                    }
                    Txt(ui, $"Name: {baseName}", ColInk, 16f * k, pl + ab, ty, pw - 2f * ab); ty += 18f * k;
                    Txt(ui, s.Summary.Corrupt ? "Rarity: Rare (Corrupted)" : "Rarity: Rare", ColInk, 16f * k, pl, ty, pw); ty += 18f * k;
                }
                Txt(ui, $"Item Level: {s.Summary.Ilvl}", ColInk, 16f * k, pl, ty, pw); ty += 22f * k;
                Img(ui, PageDivider, pl + pw * 0.12f, ty, pw * 0.76f, 3f * k);

                float bw = 140f * k, bh = 34f * k;
                if (TextButton(ui, "##necro_exorcise", "Exorcise", pl + (pw - bw) * 0.5f, pb - bh - 4f * k, bw, bh, 16f * k))
                    _ctx?.Net.Send(new ExorciseCraft(type, _graveSlot, s.SelectedBase.Length > 0 ? s.SelectedBase : null));
            }

            // Right page (retail): the cumulative totals of the buried corpses, keyword-coloured.
            float rl = w * 0.52f, rw = w * 0.36f;
            float ry = h * 0.24f;
            var lines = TomeLines(s);
            if (lines.Count == 0)
                Txt(ui, "Bury corpses to empower the craft", ColCaption, 15f * k, rl, ry, rw);
            foreach (var segs in lines)
            {
                TxtSegs(ui, segs, 14.5f * k, rl, ry, rw);
                ry += 16.5f * k;
                if (ry > h * 0.87f) break;
            }
        }
        finally
        {
            ui.EndWindow();
            PopPlain(ui);
        }
    }

    static readonly Dictionary<string, uint> TagColours = new(StringComparer.OrdinalIgnoreCase)
    {
        ["physical"] = OverlayColors.Rgba(200, 200, 200), ["chaos"] = OverlayColors.Rgba(208, 32, 144),
        ["fire"] = OverlayColors.Rgba(150, 0, 0), ["cold"] = OverlayColors.Rgba(54, 100, 146),
        ["lightning"] = OverlayColors.Rgba(255, 215, 0), ["elemental"] = OverlayColors.Rgba(255, 140, 60),
        ["life"] = OverlayColors.Rgba(194, 59, 59), ["mana"] = OverlayColors.Rgba(80, 100, 230),
        ["attack"] = OverlayColors.Rgba(218, 128, 48), ["caster"] = OverlayColors.Rgba(120, 160, 255),
        ["defences"] = OverlayColors.Rgba(200, 170, 90), ["defence"] = OverlayColors.Rgba(200, 170, 90),
        ["speed"] = OverlayColors.Rgba(150, 220, 90), ["critical"] = OverlayColors.Rgba(230, 230, 120),
        ["minion"] = OverlayColors.Rgba(160, 120, 220), ["resistance"] = OverlayColors.Rgba(220, 220, 255),
        ["attribute"] = OverlayColors.Rgba(220, 200, 160), ["damage"] = OverlayColors.Rgba(230, 120, 100),
    };

    static string Cap(string tag) => tag.Length == 0 ? tag : char.ToUpperInvariant(tag[0]) + tag[1..].Replace('_', ' ');

    /// <summary>The Tome's right page as retail words it: one line per total, each a list of (text, colour) parts.</summary>
    static List<List<(string Text, uint Colour)>> TomeLines(NecropolisState s)
    {
        var sum = s.Summary;
        var lines = new List<List<(string, uint)>>();
        void Plain(string t) => lines.Add([(t, ColMagic)]);
        if (s.Graves.Length == 0) return lines;
        // Only the "+N to Item Level" corpses' bonus: the corpses' average level is the craft's base, not a bonus.
        if (sum.IlvlBonus > 0) Plain($"+{sum.IlvlBonus} to Item Level");
        if (sum.Explicits != 4) Plain($"{(sum.Explicits > 4 ? "+" : "")}{sum.Explicits - 4} Explicit Modifier{(Math.Abs(sum.Explicits - 4) == 1 ? "" : "s")}");
        if (sum.Quality > 0) Plain($"+{sum.Quality}% to Quality");
        foreach (var (tag, pct) in (sum.TagMore ?? []).OrderByDescending(t => t.Value))
            lines.Add([($"{pct}% increased chance of ", ColMagic), (Cap(tag), TagColours.GetValueOrDefault(tag, ColMagic)), (" Modifiers", ColMagic)]);
        foreach (var (tag, pct) in (sum.TagRarer ?? []).OrderByDescending(t => t.Value))
            lines.Add([(Cap(tag), TagColours.GetValueOrDefault(tag, ColMagic)), ($" Modifiers are {pct}% rarer", ColMagic)]);
        if (sum.TierAll > 0) Plain($"+{sum.TierAll} to Modifier Tier Rating");
        if (sum.MinLinks > 0) Plain($"Item has at least {sum.MinLinks} Linked Sockets");
        if (sum.Fracture > 0) Plain($"{sum.Fracture}% chance to Fracture an Explicit Modifier");
        if (sum.Split > 0) Plain($"{sum.Split}% chance to create a Split Copy");
        if (sum.Mirror > 0) Plain($"{sum.Mirror}% chance to create a Mirrored Copy");
        if (sum.ExtraItem > 0) Plain($"{sum.ExtraItem}% chance to craft an additional Item");
        if (!string.IsNullOrEmpty(sum.Influence)) Plain($"Item has {sum.Influence} Influence");
        if (!string.IsNullOrEmpty(sum.SpecialBase)) Plain($"Item is a {sum.SpecialBase}");
        if (sum.Corrupt) lines.Add([("Item is Corrupted", OverlayColors.Rgba(210, 0, 0))]);
        // Anything the totals above do not cover: the corpses' own lines.
        if (lines.Count == 0)
            foreach (var g in s.Graves.GroupBy(g => g.Mod)) Plain(g.Count() > 1 ? $"{g.Key} (x{g.Count()})" : g.Key);
        // Wrap long totals onto two lines, keeping their colours.
        var wrapped = new List<List<(string, uint)>>();
        foreach (var line in lines)
        {
            if (line.Sum(p => p.Item1.Length) <= 38 || line.Count > 1) { wrapped.Add(line); continue; }
            foreach (var part in Wrap(line[0].Item1, 38)) wrapped.Add([(part, line[0].Item2)]);
        }
        return wrapped;
    }

    void TxtSegs(IOverlayDraw ui, List<(string Text, uint Colour)> segs, float px, float x, float y, float w)
    {
        float total = segs.Sum(sg => TextW(ui, sg.Text, px));
        float cx = x + MathF.Max(0f, (w - total) * 0.5f);
        foreach (var (text, colour) in segs)
        {
            Txt(ui, text, colour, px, cx, y);
            cx += TextW(ui, text, px);
        }
    }

    static readonly Dictionary<string, Spr> TabIcons = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Contents"] = new(2, 1984, 1640, 2022, 1679), ["TwoHandMace"] = new(2, 1984, 1688, 2022, 1727),
        ["TwoHandSword"] = new(2, 1984, 1736, 2022, 1775), ["Wand"] = new(2, 1984, 1784, 2022, 1823),
        ["Warstaff"] = new(2, 1984, 1832, 2022, 1871), ["Amulet"] = new(2, 1984, 1880, 2022, 1919),
        ["TwoHandAxe"] = new(2, 1984, 1928, 2022, 1967), ["Belt"] = new(2, 1925, 1949, 1963, 1988),
        ["BodyArmour"] = new(2, 1973, 1976, 2011, 2015), ["Boots"] = new(2, 1925, 1997, 1963, 2036),
        ["Claw"] = new(2, 325, 1999, 363, 2038), ["Ring"] = new(2, 373, 1999, 411, 2038),
        ["Dagger"] = new(2, 421, 1999, 459, 2038), ["Gloves"] = new(2, 469, 1999, 507, 2038),
        ["Helmet"] = new(2, 517, 1999, 555, 2038), ["Sceptre"] = new(2, 565, 1999, 603, 2038),
        ["OneHandAxe"] = new(2, 613, 1999, 651, 2038), ["OneHandMace"] = new(2, 661, 1999, 699, 2038),
        ["OneHandSword"] = new(2, 709, 1999, 747, 2038), ["Quiver"] = new(2, 757, 1999, 795, 2038),
        ["Bow"] = new(2, 805, 1999, 843, 2038), ["RuneDagger"] = new(2, 853, 1999, 891, 2038),
        ["Shield"] = new(2, 901, 1999, 939, 2038), ["Staff"] = new(2, 949, 1999, 987, 2038),
    };

    static string Pretty(string type) => type switch
    {
        "BodyArmour" => "Body Armour", "RuneDagger" => "Rune Dagger", "OneHandSword" => "One Hand Sword",
        "TwoHandSword" => "Two Hand Sword", "OneHandAxe" => "One Hand Axe", "TwoHandAxe" => "Two Hand Axe",
        "OneHandMace" => "One Hand Mace", "TwoHandMace" => "Two Hand Mace", _ => type,
    };

    // ---- the Lantern of Arimor ----------------------------------------------------------------------------------
    // Retail (trailer 0:40-0:47): before an area, the Lantern lists its haunted packs (portrait, modifier, tier) with ENTER
    // below; the chest on its right edge opens the side cabinet of Allflame Embers (Main Inventory, then the Necropolis
    // Locker), and an Ember dropped on a pack replaces that pack with the Ember's.
    static readonly Spr LanternLockerInventory = new(4, 0, 0, 584, 719);
    static readonly Spr LanternInventoryHeader = new(7, 0, 565, 612, 630);
    static readonly Spr InventorySquare = new(4, 897, 761, 967, 831);
    static readonly Spr ConfirmFrame = new(1, 175, 150, 374, 218);
    static readonly Spr IconNecropolis = new(4, 594, 651, 706, 710);

    bool _cabinetOpen;
    string? _pickedEmber;
    readonly Dictionary<string, OverlayTextureHandle> _emberArt = new(StringComparer.OrdinalIgnoreCase);

    // Retail Lantern portraits: NecropolisPacks.Icon names a sprite of Art/UIImages1.txt (Necropolis/Pack Icons/*.dds).
    Dictionary<string, (string Atlas, int X0, int Y0, int X1, int Y1)>? _packSprites;

    (OverlayTextureHandle Tex, float U0, float V0, float U1, float V1)? PackPortrait(string sprite)
    {
        if (string.IsNullOrEmpty(sprite) || _ctx is null) return null;
        if (_packSprites is null)
        {
            _packSprites = new(StringComparer.OrdinalIgnoreCase);
            try
            {
                string? text = _ctx.Game.Files.ReadAllText("Art/UIImages1.txt");
                foreach (var raw in (text ?? "").Split('\n'))
                {
                    if (!raw.Contains("Necropolis/Pack Icons/", StringComparison.Ordinal)) continue;
                    var q = raw.Split('"');
                    if (q.Length < 5) continue;
                    var n = q[4].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (n.Length < 4 || !int.TryParse(n[0], out int x0) || !int.TryParse(n[1], out int y0)
                        || !int.TryParse(n[2], out int x1) || !int.TryParse(n[3], out int y1)) continue;
                    if (q[1].Contains("/4K/", StringComparison.OrdinalIgnoreCase)) continue;
                    _packSprites[q[1]] = (q[3], x0, y0, x1, y1);
                }
                _ctx.Logger.Info($"necropolis: {_packSprites.Count} Lantern pack portraits");
            }
            catch (Exception ex) { _ctx.Logger.Warn($"necropolis: reading pack portraits failed: {ex.Message}"); }
        }
        if (!_packSprites.TryGetValue(sprite, out var sp)) return null;
        var tex = EmberArt(sp.Atlas);
        if (!tex.IsValid || !_ctx.Game.Overlay.TryGetTextureSize(tex, out uint aw, out uint ah) || aw == 0) return null;
        return (tex, sp.X0 / (float)aw, sp.Y0 / (float)ah, (sp.X1 + 1) / (float)aw, (sp.Y1 + 1) / (float)ah);
    }

    OverlayTextureHandle EmberArt(string path)
    {
        if (string.IsNullOrEmpty(path) || _ctx is null) return default;
        if (_emberArt.TryGetValue(path, out var t)) return t;
        try { t = _ctx.Game.Overlay.LoadGameTexture(path); } catch { t = default; }
        _emberArt[path] = t;
        return t;
    }

    void CloseLantern(NecropolisState s)
    {
        if (s.PreEntry) _ctx?.Net.Send(new CancelLantern());
        _view = View.None;
        _cabinetOpen = false;
        _pickedEmber = null;
        _lanternPick = -1;
    }

    void DrawLantern(IOverlayDraw ui, NecropolisState s, float k, float dw, float dh)
    {
        float w = 540f * k, sc = w / LanternTop.W;
        float topH = LanternTop.H * sc, rowH = LanternSides.H * sc, botH = LanternBottom.H * sc;
        int rows = Math.Max(1, s.Lantern.Length);
        float rowsY = topH * 0.66f;   // the header bar ends about two-thirds down its piece; its horns overhang the rows
        float enterH = s.PreEntry ? 44f * k : 0f;
        float h = rowsY + rows * rowH + botH + enterH;
        float cabW = 300f * k;
        // Centred like retail; the cabinet opens to its right.
        float x = (dw - w - (_cabinetOpen ? cabW + 34f * k : 0f)) * 0.5f;
        float y = MathF.Max(10f * k, (dh - h) * 0.45f);

        PushPlain(x, y, w + 60f * k, h, ui);
        ui.BeginWindow("##necro_lantern", PlainFlags);
        try
        {
            for (int i = 0; i < rows; i++) Img(ui, LanternSides, 0f, rowsY + i * rowH - 1f, w, rowH + 2f);
            Img(ui, LanternBottom, 0f, rowsY + rows * rowH - 2f * k, w, botH);
            Img(ui, LanternTop, 0f, 0f, w, topH);
            // Dark ink on the gold plate (plate spans 25%-77% across, centred 43% down the header piece).
            Txt(ui, "The Lantern of Arimor", ColInk, 19f * k, w * 0.25f, topH * 0.435f - 10f * k, w * 0.52f);
            float cs = 24f * k;
            if (SpriteButton(ui, "##necro_lantern_close", CloseNormal, CloseHover, CloseDown, w * 0.86f, topH * 0.435f - cs * 0.5f, cs, cs))
                CloseLantern(s);

            if (s.Lantern.Length == 0)
            {
                Txt(ui, "Enter an area to reveal its haunted packs", ColCaption, 15f * k, 0f, rowsY + rowH * 0.4f, w);
            }
            else
            {
                if (!string.IsNullOrEmpty(s.LanternArea))
                    Txt(ui, s.LanternLevel > 0 ? $"{s.LanternArea} (Level {s.LanternLevel})" : s.LanternArea, ColCaption, 13f * k, 0f, rowsY - 4f * k, w);

                float iconS = rowH * 0.84f;
                float modX = w * 0.27f, modW = w * 0.66f, modH = rowH * 0.88f;
                for (int i = 0; i < s.Lantern.Length; i++)
                {
                    var slot = s.Lantern[i];
                    float ry = rowsY + 10f * k + i * rowH + (rowH - modH) * 0.5f;
                    float ix = w * 0.075f, iy = rowsY + 10f * k + i * rowH + (rowH - iconS) * 0.5f;

                    // Portrait: the pack's retail Lantern portrait; with an Ember slotted, the portrait of the pack it turns it
                    // into, else the Ember's own art (an Ember that adds packs has no portrait); else the lantern crest.
                    bool ember = !string.IsNullOrEmpty(slot.Allflame);
                    var portrait = PackPortrait(ember ? slot.AllflameIcon : slot.PackIcon);
                    var art = !ember ? default
                        : EmberArt(!string.IsNullOrEmpty(slot.AllflameArt) ? slot.AllflameArt : s.Embers?.FirstOrDefault(e => e.Name == slot.Allflame)?.Art ?? "");
                    if (portrait is { } pp)
                    {
                        ui.SetCursorPosX(ix + iconS * 0.06f); ui.SetCursorPosY(iy + iconS * 0.06f);
                        ui.Image(pp.Tex, iconS * 0.88f, iconS * 0.88f, pp.U0, pp.V0, pp.U1, pp.V1);
                        Img(ui, LanternIconSlot, ix, iy, iconS, iconS, OverlayColors.Rgba(255, 255, 255, 120));
                    }
                    else if (art.IsValid)
                    {
                        Img(ui, LanternIconSlot, ix, iy, iconS, iconS);
                        ui.SetCursorPosX(ix + iconS * 0.18f); ui.SetCursorPosY(iy + iconS * 0.18f);
                        ui.Image(art, iconS * 0.64f, iconS * 0.64f);
                    }
                    else
                    {
                        Img(ui, LanternIconSlot, ix, iy, iconS, iconS);
                        float cw = iconS * 0.7f, ch = cw * IconNecropolis.H / IconNecropolis.W;
                        Img(ui, IconNecropolis, ix + (iconS - cw) * 0.5f, iy + (iconS - ch) * 0.5f, cw, ch, OverlayColors.Rgba(255, 255, 255, 170));
                    }

                    string id = $"##necro_lantern_row_{i}";
                    bool picked = _lanternPick == i;
                    bool dropTarget = _pickedEmber is not null && Hov(id);
                    Img(ui, picked || dropTarget || Hov(id) ? LanternModsSlotSelected : LanternModsSlot, modX, ry, modW, modH);
                    if (Hit(ui, id, modX, ry, modW, modH))
                    {
                        if (_pickedEmber is not null)
                        {
                            _ctx?.Net.Send(new ApplyAllflame(i, _pickedEmber));
                            _pickedEmber = null;
                        }
                        else if (_lanternPick < 0) _lanternPick = i;
                        else
                        {
                            // Retail drags a modifier onto another pack; here, click one row, then another, to swap them.
                            if (_lanternPick != i) _ctx?.Net.Send(new SwapLantern(_lanternPick, i));
                            _lanternPick = -1;
                        }
                    }

                    // The modifier's stat lines (one per " | "), then a map pack's implicits (pack size, tier) in grey.
                    var lines = (slot.ModDesc.Length > 0 ? slot.ModDesc : slot.ModName).Split(" | ", StringSplitOptions.RemoveEmptyEntries)
                        .SelectMany(part => Wrap(part, 36)).Take(3).ToList();
                    var implicits = slot.Implicits ?? [];
                    int shownImplicits = Math.Min(implicits.Length, Math.Max(0, 4 - lines.Count));
                    float ty = ry + (modH - (lines.Count + shownImplicits) * 15f * k) * 0.5f - 6f * k;
                    foreach (var l in lines) { Txt(ui, l, slot.Devoted ? ColDevoted : ColMagic, 13.5f * k, modX + 6f * k, ty, modW - 12f * k); ty += 15f * k; }
                    foreach (var l in implicits.Take(shownImplicits)) { Txt(ui, l, ColCaption, 12.5f * k, modX + 6f * k, ty, modW - 12f * k); ty += 15f * k; }
                    if (!string.IsNullOrEmpty(slot.Allflame))
                        Txt(ui, slot.Allflame, ColValue, 12f * k, modX + 10f * k, ry + modH - 17f * k);

                    // Tier numeral in its frame, bottom-right of the slot (green Devoted, red Haunted).
                    int tier = Math.Clamp(slot.Tier, 1, TierNumbers.Length);
                    float tw = 24f * k, th = tw * TierGreen.H / TierGreen.W;
                    float tx = modX + modW - tw - 8f * k, tyy = ry + modH - th - 6f * k;
                    Img(ui, slot.Devoted ? TierGreen : TierRed, tx, tyy, tw, th);
                    var num = TierNumbers[tier - 1];
                    float nw = tw * 0.8f, nh = nw * num.H / num.W;
                    Img(ui, num, tx + (tw - nw) * 0.5f, tyy + (th - nh) * 0.5f, nw, nh);

                    if (Hov(id))
                    {
                        ui.BeginTooltip();
                        ui.TextColored(ColTitle, slot.Pack);
                        if (!string.IsNullOrEmpty(slot.PackDesc)) ui.TextColored(ColCaption, slot.PackDesc);
                        ui.TextColored(slot.Devoted ? ColDevoted : ColMagic, slot.TierName.Length > 0 && !slot.Devoted ? slot.TierName : slot.ModName);
                        foreach (var l in slot.ModDesc.Split(" | ", StringSplitOptions.RemoveEmptyEntries))
                            ui.TextColored(slot.Devoted ? ColDevoted : ColMagic, l);
                        foreach (var l in slot.Implicits ?? []) ui.TextColored(ColCaption, l);
                        if (!string.IsNullOrEmpty(slot.Allflame)) ui.TextColored(ColValue, $"{slot.Allflame}: {slot.AllflameDesc}");
                        ui.TextColored(ColCaption, _pickedEmber is not null ? "Click to replace this pack with the picked Ember" : "Click two packs to swap their modifiers");
                        ui.EndTooltip();
                    }
                }

                // The chest on the right edge opens the side cabinet of Allflame Embers.
                float lb = 30f * k, lh2 = lb * LanternLockerDefault.H / LanternLockerDefault.W;
                if (SpriteButton(ui, "##necro_locker", LanternLockerDefault, LanternLockerHover, LanternLockerClicked, w - 4f * k, rowsY + (rows * rowH - lh2) * 0.5f, lb, lh2))
                    _cabinetOpen = !_cabinetOpen;
                if (Hov("##necro_locker"))
                {
                    ui.BeginTooltip();
                    ui.TextColored(ColTitle, "Embers of the Allflame");
                    ui.TextColored(ColCaption, "Open the cabinet of your Allflame Embers");
                    ui.EndTooltip();
                }
            }

            if (s.PreEntry)
            {
                float bw = 150f * k, bh = bw * ConfirmFrame.H / ConfirmFrame.W;
                float bx = (w - bw) * 0.5f, by = rowsY + rows * rowH + botH * 0.55f;
                Img(ui, ConfirmFrame, bx, by, bw, bh, Hov("##necro_enter") ? 0xFFFFFFFFu : OverlayColors.Rgba(225, 225, 225, 255));
                if (Hit(ui, "##necro_enter", bx, by, bw, bh))
                {
                    _ctx?.Net.Send(new EnterArea());
                    _view = View.None;
                    _cabinetOpen = false;
                    _pickedEmber = null;
                    _lanternPick = -1;
                }
                Txt(ui, "Enter", Hov("##necro_enter") ? ColValue : ColButton, 17f * k, bx, by + (bh - 17f * k) * 0.5f - 1f, bw);
            }
        }
        finally
        {
            ui.EndWindow();
            PopPlain(ui);
        }

        if (_cabinetOpen) DrawEmberCabinet(ui, s, k, x + w + 34f * k, y + rowsY, cabW, rows * rowH + botH * 0.3f);
    }

    /// <summary>The Lantern's side cabinet: the Allflame Embers in the main inventory, then in the Necropolis Locker, as
    /// item squares with their level. Click an Ember, then a pack, to replace that pack with it.</summary>
    void DrawEmberCabinet(IOverlayDraw ui, NecropolisState s, float k, float x, float y, float w, float h)
    {
        PushPlain(x, y, w, h, ui);
        ui.BeginWindow("##necro_cabinet", PlainFlags);
        try
        {
            Img(ui, LanternLockerInventory, 0f, 0f, w, h);
            float pad = w * 0.06f, cell = (w - 2f * pad) / 6f;
            float cy = pad;
            var embers = s.Embers ?? [];
            foreach (var (where, title) in new[] { ("inventory", "Main Inventory"), ("locker", "Necropolis Locker") })
            {
                float hh = 22f * k;
                Img(ui, LanternInventoryHeader, pad * 0.5f, cy, w - pad, hh);
                Txt(ui, title, ColTitle, 14f * k, pad, cy + (hh - 14f * k) * 0.5f - 1f);
                cy += hh + 4f * k;
                var list = embers.Where(e => e.Where == where).ToList();
                int rowsN = Math.Max(1, (list.Count + 5) / 6);
                for (int i = 0; i < rowsN * 6; i++)
                {
                    float cx = pad + (i % 6) * cell, ccy = cy + (i / 6) * cell;
                    Img(ui, InventorySquare, cx, ccy, cell, cell, OverlayColors.Rgba(255, 255, 255, 200));
                    if (i >= list.Count) continue;
                    var e = list[i];
                    string id = $"##necro_ember_{where}_{i}";
                    bool picked = _pickedEmber == e.ItemId;
                    var art = EmberArt(e.Art);
                    if (art.IsValid)
                    {
                        ui.SetCursorPosX(cx + cell * 0.1f); ui.SetCursorPosY(ccy + cell * 0.1f);
                        ui.Image(art, cell * 0.8f, cell * 0.8f, picked ? OverlayColors.Rgba(150, 255, 200, 255) : 0xFFFFFFFFu, 0u);
                    }
                    else Txt(ui, "Ember", ColMagic, 11f * k, cx, ccy + cell * 0.4f, cell);
                    if (picked) Img(ui, BurySlotLeague, cx, ccy, cell, cell, OverlayColors.Rgba(255, 255, 255, 120));
                    if (Hit(ui, id, cx, ccy, cell, cell)) _pickedEmber = picked ? null : e.ItemId;
                    Txt(ui, $"L{e.Level}", ColValue, 11f * k, cx + 2f * k, ccy + cell - 13f * k);
                    if (e.Count > 1) Txt(ui, e.Count.ToString(), ColValue, 11f * k, cx + cell - 3f * k, ccy + 1f * k, -1f);
                    if (Hov(id))
                    {
                        ui.BeginTooltip();
                        if (_font.IsValid) ui.PushFont(_font, 17f * k);
                        ui.TextColored(ColTitle, e.Name);
                        if (_font.IsValid) ui.PopFont();
                        ui.Separator();
                        foreach (var l in Wrap(e.Desc, 46)) ui.TextColored(ColMagic, l);
                        ui.TextColored(ColCaption, $"Monster Level: {e.Level}");
                        ui.TextColored(ColCaption, "Click this Ember, then a Monster Pack in the Lantern of Arimor, to have those packs in the area replaced with this pack.");
                        ui.EndTooltip();
                    }
                }
                cy += rowsN * cell + 10f * k;
            }
        }
        finally
        {
            ui.EndWindow();
            PopPlain(ui);
        }
    }
}
