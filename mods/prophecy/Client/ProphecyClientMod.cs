using System;
using System.IO;
using System.Runtime.InteropServices;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using LocalExile.Client.Sdk.Raw;

namespace LocalExile.Mods.Prophecy.Client;

/// <summary>
/// Client-only LECE mod: adds a "test" tab into the game's own TabContainer in the in-game
/// left-side panel (GamePanel.LeftSide), with real content inside the tab page, plus checks
/// around every step. If the panel has no native TabContainer, falls back to its own container.
/// </summary>
public sealed class ProphecyClientMod : IClientMod
{
    private const string TabTitle = "Prophecies";
    private const string ContentText = "test tab content";
    private const string UiVirtualPath = "Metadata/UI/Mods/prophecy/TestTabPage.ui";

    private const string UiLayoutText = """
// prophecy-client: content of the native "test" tab page.
<DEFINITIONS>

begin Frame
	id = testtab_page;
	location = 0, 0;
	size = 620, 320;
	auto_size = false, false;
	visible = true;
	background_colour = argb( 236, 12, 13, 18 );
	pixel_border_colour = rgb( 137, 100, 64 );

	begin Label
		id = testtab_title;
		location = 24, 20;
		size = 560, 44;
		auto_size = false;
		text_align = MiddleLeft;
		font = Fonts.LargeSC;
		foreground_colour = rgb( 227, 194, 146 );
		outline_colour = rgb( 0, 0, 0 );
		text = "test tab content";
	end

	begin Label
		id = testtab_subtitle;
		location = 24, 68;
		size = 560, 28;
		auto_size = false;
		text_align = MiddleLeft;
		font = Fonts.SmallNormalSC;
		foreground_colour = rgb( 196, 204, 216 );
		text = "Native tab added by the prophecy client mod";
	end

	begin BasicButton
		id = testtab_button;
		location = 24, 112;
		size = 220, 44;
		mouse_enabled = true;
		background_colour = argb( 235, 36, 46, 62 );
		pixel_border_colour = rgb( 116, 152, 196 );

		begin Label
			id = testtab_button_label;
			location = 0, 0;
			size = 220, 44;
			auto_size = false;
			text_align = MiddleCentre;
			font = Fonts.NormalSC;
			foreground_colour = rgb( 218, 236, 255 );
			mouse_enabled = false;
			text = "test button";
		end
	end
end
""";

    private const string ProphecyCardVirtualPath = "Metadata/UI/Mods/prophecy/ProphecyCard.ui";
    private const string ProphecyHeaderVirtualPath = "Metadata/UI/Mods/prophecy/ProphecyHeader.ui";

    private const string ProphecyCardUi = """
// Prophecy description card: title, gold flavour on top, white prediction anchored to the bottom.
<DEFINITIONS>

begin Frame
	id = prophecy_card_root;
	size = 520, 270;
	float = centre;
	visible = true;
	mouse_enabled = false;
	background_colour = argb( 255, 10, 8, 11 );
	pixel_border_colour = rgb( 96, 74, 44 );

	begin Label
		id = card_title;
		location = 10, 6;
		size = 500, 24;
		auto_size = false;
		text_align = MiddleCentre;
		font = Fonts.LargeSC;
		foreground_colour = rgb( 163, 64, 226 );
		text = "";
	end

	begin Label
		id = card_f1;
		location = 10, 40;
		size = 500, 18;
		auto_size = false;
		text_align = MiddleCentre;
		font = Fonts.SmallSC;
		foreground_colour = rgb( 189, 153, 75 );
		text = "";
	end

	begin Label
		id = card_f2;
		location = 10, 66;
		size = 500, 18;
		auto_size = false;
		text_align = MiddleCentre;
		font = Fonts.SmallSC;
		foreground_colour = rgb( 189, 153, 75 );
		text = "";
	end

	begin Label
		id = card_f3;
		location = 10, 92;
		size = 500, 18;
		auto_size = false;
		text_align = MiddleCentre;
		font = Fonts.SmallSC;
		foreground_colour = rgb( 189, 153, 75 );
		text = "";
	end

	begin Label
		id = card_p1;
		location = 10, 150;
		size = 500, 20;
		auto_size = false;
		text_align = MiddleCentre;
		font = Fonts.NormalSC;
		foreground_colour = rgb( 213, 211, 207 );
		text = "";
	end

	begin Label
		id = card_p2;
		location = 10, 176;
		size = 500, 20;
		auto_size = false;
		text_align = MiddleCentre;
		font = Fonts.NormalSC;
		foreground_colour = rgb( 213, 211, 207 );
		text = "";
	end

	begin Label
		id = card_p3;
		location = 10, 202;
		size = 500, 20;
		auto_size = false;
		text_align = MiddleCentre;
		font = Fonts.NormalSC;
		foreground_colour = rgb( 213, 211, 207 );
		text = "";
	end

	begin Label
		id = card_p4;
		location = 10, 228;
		size = 500, 20;
		auto_size = false;
		text_align = MiddleCentre;
		font = Fonts.NormalSC;
		foreground_colour = rgb( 213, 211, 207 );
		text = "";
	end

	begin Label
		id = card_h1;
		location = 10, 230;
		size = 500, 20;
		auto_size = false;
		text_align = MiddleCentre;
		font = Fonts.SmallSC;
		foreground_colour = rgb( 120, 110, 100 );
		text = "";
	end

	begin Label
		id = card_h2;
		location = 10, 252;
		size = 500, 20;
		auto_size = false;
		text_align = MiddleCentre;
		font = Fonts.SmallSC;
		foreground_colour = rgb( 120, 110, 100 );
		text = "";
	end
end

""";

    private IClientContext? _ctx;
    private IScreensService? _screens;
    private IUiService? _ui;

    private ITabContainer? _nativeTabs;
    private IUiControl? _nativePage;
    private ITabContainer? _ownTabs;

    // Prophecy board (Challenges > Prophecies tab): one window inside our native tab page, rebuilt when state.json changes.
    private IUiWindow? _boardWindow;
    private string _boardWindowId = "";
    private string _boardPath = "";
    private IDisposable? _boardRegistration;
    private IUiControl? _boardPage;
    private string _boardSig = "";
    private int _boardSeq;
    private float _boardPoll;
    private readonly Dictionary<string, IDisposable> _tabHeaderRegistrations = new();
    private readonly Dictionary<string, string> _tabHeaderPaths = new();
    private nint _tintedTabHandle;
    private bool _nativeTabDumpDone;
    private int _lastActiveTab = -1;

    // Board buttons (SEAL/SEEK): three strip states (base / hover / press) + hit rects in UI units.
    private readonly IUiControl?[] _sealBase = new IUiControl?[7];
    private readonly IUiControl?[] _sealHover = new IUiControl?[7];
    private readonly IUiControl?[] _sealPress = new IUiControl?[7];
    private readonly UiRect[] _sealRect = new UiRect[7];
    private readonly bool[] _slotHasName = new bool[7];
    private IUiControl? _seekBase;
    private IUiControl? _seekHover;
    private IUiControl? _seekPress;
    private UiRect _seekRect;
    private readonly IUiControl?[] _slotEye = new IUiControl?[7];
    private readonly IUiControl?[] _slotSealText = new IUiControl?[7];
    private readonly IUiControl?[] _slotName = new IUiControl?[7];
    private readonly string[] _slotNames = new string[7];
    // Slot prophecy ids from state.json "activeIds" (parallel to _slotNames); "" when the server does not write them.
    private readonly string[] _slotIds = new string[7];
    // Eye hover tooltip: name / flavour / prediction / seal cost, placed above the hovered eye.
    private IUiWindow? _hoverWindow;
    private string _hoverWindowId = "";
    private string _hoverUiPath = "";
    private IDisposable? _hoverUiRegistration;
    private string _hoverKey = "";
    private int _hoverSlot = -1;
    private int _hoverTooltipSeq;
    private (float X0, float Y0, float X1, float Y1)? _hoverCoinPx;
    private OverlayTextureHandle _coinTex;
    private bool _coinTexTried;
    // Prophecy catalogue (data/mods/prophecy/prophecies.json, server-written from the roster): one entry per mark,
    // looked up by id (primary), by name (old state without activeIds) and by mark (sealed items).
    private readonly Dictionary<string, ProphecyCatalogEntry> _catalogById = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ProphecyCatalogEntry> _catalogByName = new(StringComparer.OrdinalIgnoreCase);
    // All entries of a name: "A Master Seeks Help" x5 (different flavours) and "Mysterious Invaders" x5 (same flavour,
    // one per damage type) share a name, so the interceptor resolves the 0x17 line by (name, flavour) and, when several
    // variants match, by the one active in state.json. _catalogByName (last wins) stays only as a fallback elsewhere.
    private readonly Dictionary<string, List<ProphecyCatalogEntry>> _catalogByNameAll = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, ProphecyCatalogEntry> _catalogByMark = new();
    private DateTime _prophecyCatalogStamp;
    private bool _prophecyCatalogTried;
    // The 0x17 whisper ("@<name>": <flavour>) is intercepted before PoE's chat panel. What happens next depends on the
    // state the server wrote just BEFORE sending it (state.json activeIds): a prophecy that is in a slot was just
    // drawn -> seek (Prophecy_2 plaque with the flavour, nothing in chat); one that is not -> completion (local purple
    // flavour in chat + Prophecy_3 "Prophecy Complete" plaque). A client without this mod keeps showing the server line
    // ("@From <name>: <flavour>") as the fallback. Purple = reference gameplay screenshot (175,114,227).
    // See OnProphecyFlavourLine.
    private const uint ProphecyChatColorArgb = 0xFFAF72E3;
    private IChatService? _chat;
    private IUiControl? _seekText;
    private IUiControl? _emptyNote;
    // Overlay glow (LECE 1.7.2 overlay: image tint ABGR carries alpha). data/mods/prophecy/client.json {"glow":"overlay"|"ui"}.
    private IDisposable? _glowRenderer;
    private OverlayTextureHandle _atlasTex;
    private OverlayTextureHandle _eyeTex;
    private bool _atlasTexTried;
    private string _glowMode = "overlay";
    private bool _glowOverlayActive;
    private bool _leftSideOpen;
    private bool _screenShown;
    private readonly bool[] _glowAnim = new bool[7];
    private readonly float[] _glowAnimAge = new float[7];
    private int _glowDrawFailures;
    private bool _glowLoggedOnce;
    private bool _glowSkipLogged;
    // ---- Prophecy plaques + audio: client.json settings (read by ReadClientConfig; same file as "glow") ----------------
    private bool _seekPlaqueEnabled = true;
    private bool _completeBannerEnabled = true;
    private float _plaqueHoldSeconds = 5f;
    private float _plaqueFadeOutSeconds = 1f;
    private float _plaqueScale = 0.66f;
    private float _seekCenterY = 0.58f;
    // Reference: the full Prophecy_3 asset sits at 0.622 H (672 px at 1080p; visible body 577..725, magenta border bottom
    // 710) and "Prophecy Complete" is centred at y 681 = the plaque centre + 9 px (671..691 in the reference). Earlier
    // 0.60 H + 33 px put the text at the bottom border of the plaque: the text is 24 px higher relative to the plaque now.
    private float _completeCenterY = 0.622f;
    private bool _soundEnabled = true;
    private float _sfxVolume = 0.7f;
    private float _voVolume = 0.9f;
    private float _configPoll;
    private bool _configWarned;
    // ---- Prophecy plaques (overlay renderer, reference 1080p geometry). Asset 784x384 shown at scale 0.66 = 517x253 px;
    // "slightly below the middle" = plaque centre at 0.58 (seek) / 0.60 (completion) of screen height; horizontally the
    // centre of the free band between the open LeftSide/RightSide panels. Appear instantly (alpha 1), hold 5 s, fade out
    // over 1 s. Text PNGs (Fontin, baked by tools/gen_plaque_text.py) are centred on the plaque centre + offset px.
    private const string PlaqueDirRelativePath = @"..\data\mods\prophecy\plaque";
    private const string VoiceMapRelativePath = @"..\data\mods\prophecy\voice-map.json";
    private const string SoundsDirRelativePath = @"..\data\mods\prophecy\sounds";
    private const string VoiceDirRelativePath = @"..\data\mods\prophecy\voice";
    private const string AudioVirtualPrefix = "Audio/Mods/Prophecy/";
    private const float PlaqueAssetWidthPx = 784f;
    private const float PlaqueAssetHeightPx = 384f;
    private const float PlaqueScaleRef = 0.66f;
    private const float PlaqueRefWidthPx = PlaqueAssetWidthPx * PlaqueScaleRef;   // 517.44 px at 1080p
    private const float PlaqueRefHeightPx = PlaqueAssetHeightPx * PlaqueScaleRef; // 253.44 px at 1080p
    private const float PlaqueScreenHeightRefPx = 1080f;
    // Virtual UI: 1600 high; 16:9 -> 2844.44 wide; at 1920x1080 one VU is 0.675 px. Panel bounds come back in VU.
    private const float PlaqueVuuToPxX = 0.6751f;
    private const float PlaqueScreenWidthVu = 1600f * 1920f / 1080f;
    private const float SeekTextOffsetXPx = -5f;
    private const float SeekTextOffsetYPx = 39f;
    private const float CompleteTextOffsetXPx = 0f;
    private const float CompleteTextOffsetYPx = 9f;
    private bool _seekPlaqueActive;
    private long _seekPlaqueStartMs;
    private long _seekPlaqueHoldMs;
    private long _seekPlaqueFadeMs;
    private string _seekPlaqueId = "";
    private string _seekPlaqueName = "";
    private bool _completePlaqueActive;
    private long _completePlaqueStartMs;
    private long _completePlaqueHoldMs;
    private long _completePlaqueFadeMs;
    private IDisposable? _plaqueRenderer;
    private OverlayTextureHandle _seekPlaqueTex;
    private OverlayTextureHandle _completePlaqueTex;
    private OverlayTextureHandle _completeTextTex;
    private OverlayTextureHandle _seekTextTex;
    private int _completeTextW;
    private int _completeTextH;
    private int _seekTextW;
    private int _seekTextH;
    private string _seekTextTexId = "";
    private int _plaqueDrawFailures;
    // ---- Prophecy audio: random ProphecyAccept0{1,2,3}.ogg first; when it ends, Navali's flavour voice-over for the
    // prophecy (voice-map.json). Overlap rule: while the accept sound still plays a new event starts no sound at all;
    // while only the voice plays a new event starts just the accept sound (no new voice). 4 master prophecies (Alva,
    // Einhar, Jun, Niko) have no recording -> accept sound only.
    private int _audioAcceptChannel;
    private long _audioAcceptNominalEndMs;
    private long _audioAcceptVoAtMs;
    private string? _areaId;
    private string? _plaqueOriginArea;
    private string? _audioOriginArea;
    private int _audioVoiceChannel;
    private long _audioVoiceNominalEndMs;
    private string _audioPendingVoId = "";
    private bool _audioVoiceMapTried;
    private Dictionary<string, VoiceEntry>? _voiceMap;
    private readonly HashSet<string> _audioRegistered = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<IDisposable> _audioRegistrations = new();
    private bool _audioWarned;
    private sealed record VoiceEntry(string File, float Duration);
    private bool _boardSafe = true;
    private string _hoverBtn = "";
    private string _pressBtn = "";
    private float _cursorScale = 1.4926f;
    private bool _prevMouseDown;
    private bool _prevRightDown;

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);
    private sealed class ProphecyCardState
    {
        public IUiWindow Window = null!;
        public string Id = string.Empty;
        public int Width;
        public int Height;
        public string Key = string.Empty;
        public uint ItemId;
    }

    private IUiWindow? _prophecyCardWindow;
    private int _headerWindowSeq;

    // One overlay card per native ItemPopup control. The card is created into the popup during the popup build (same
    // frame, no native flash) and rebuilt fresh whenever the game rebuilds the popup; a popup the game serves from its
    // cache keeps the card attached to it (no rebuild), so the card shows with it. _cardedItemIds names the items whose
    // current popup already carries their card: a hover for any other sealed item asks for one rebuild.
    private readonly Dictionary<nint, ProphecyCardState> _prophecyCards = new();
    private readonly Dictionary<string, string> _cardUiPaths = new();
    private readonly HashSet<uint> _cardedItemIds = new();
    private readonly List<IDisposable> _cardUiRegistrations = new();

    // ---- Prophecy stash search (by name / prediction / flavour) (2026-12-17) ----
    // The stock stash "Highlight Items" box only searches the base item's built-in description, which for every sealed
    // prophecy is the same sample text ("A Firm Foothold" / "...powerful Seething Brine... unique item when slain").
    // So the box can never find "Wind and Thunder" or a prediction's action words.
    // This block reads the live search box + the real stash snapshot (context.Game.Inventory), matches sealed prophecy
    // marks against their prophecy name / prediction / flavour, and draws gold highlight frames over matching cells in
    // the overlay.
    // 2026-12-18: the Alt hacks were removed on the user's request. The mod no longer registers a low-level key hook,
    // never swallows Alt, never polls Alt every frame and runs no UI-tree diagnostics on Alt presses - Alt is left
    // entirely to the game (the stock pinned tooltip is acceptable). Pressing Alt heavily used to lag the client badly.
    private const float ScreenPxPerUi = 0.675f; // 1080 px / 1600 UI units (the client's virtual UI canvas is 1600 high)
    private sealed class SearchHighlight
    {
        public UiRect Rect;
        public int Mark;
    }

    private IReadOnlyList<SearchHighlight> _searchHits = Array.Empty<SearchHighlight>();
    private int _searchMatchTotal;
    private string _searchQuerySeen = "";
    private UiRect _searchBoxRect;
    private bool _searchBoxRectValid;
    private float _searchPollAt;
    private IDisposable? _searchRenderer;
    private string?[]? _searchCorpus;
    private bool _searchDiagLogged;
    private bool _searchStashWasOpen;
    private bool _searchBoxDiagLogged;
    private bool _searchRendererWarned;
    private int _searchSealedSeen;
    private bool _stashGeomValid;
    private uint _stashGeomInv;
    private float _stashGeomX, _stashGeomY, _stashGeomW, _stashGeomH;
    // Standard stash grid area in virtual UI units (same box for 12x12 and 24x24 tabs; measured from the live stash
    // items: cell (0,0) at (25,199) with a 39 UI cell for the 24x24 Quad tab, 936 UI = 24 * 39).
    private const float StashGridOriginX = 25f;
    private const float StashGridOriginY = 199f;
    private const float StashGridExtent = 936f;
    private int _searchSealedInTab;
    private bool _searchGeomLogged;
    private long _hudWarnAt;

    private nint _panelHandle;
    private nint _rootHandle;
    private nint _containerHandle;
    private nint _pageHandle;

    private bool _subscribed;
    private bool _unloaded;
    private int _retries;
    private float _tabWatchAt;

    // The shipped HUD textures live in the mod payload under Mods/prophecy and are seeded into data/mods/prophecy on
    // first load; an existing user file is never overwritten, so local customisations survive.
    private static readonly string[] BundledAssetDirs = [];
    private static readonly string[] BundledAssetFiles = ["coin.png", "eye-overlay.png"];

    // Payload files are served by LECE/Waypoint from Client/Mods/prophecy/files (shipped paths lower-cased), while a
    // direct project build puts client-assets beside the assembly. Return the roots that can hold them for this run.
    private static IEnumerable<string> PayloadRoots()
    {
        string cwd = Directory.GetCurrentDirectory();
        yield return Path.Combine(cwd, "Mods", "prophecy", "files");
        yield return Path.Combine(cwd, "Mods", "prophecy", "client-assets");
        yield return Path.Combine(cwd, "..", "Client", "Mods", "prophecy", "files");
    }

    private static void EnsureBundledAssets(IClientContext context)
    {
        try
        {
            string source = "";
            foreach (string root in PayloadRoots())
            {
                string installed = Path.Combine(root, "Mods", "prophecy");
                string merged = Path.Combine(root, "mods", "prophecy");
                if (Directory.Exists(installed)) { source = installed; break; }
                if (Directory.Exists(merged)) { source = merged; break; }
            }
            if (source.Length == 0) return;

            string cwd = Directory.GetCurrentDirectory();
            string target = Path.Combine(cwd, "..", "data", "mods", "prophecy");
            Directory.CreateDirectory(target);
            int copied = 0;
            foreach (string dir in BundledAssetDirs)
            {
                string from = Path.Combine(source, dir);
                if (!Directory.Exists(from))
                {
                    continue;
                }

                foreach (string file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
                {
                    string dest = Path.Combine(target, dir, Path.GetRelativePath(from, file));
                    if (File.Exists(dest))
                    {
                        continue;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    File.Copy(file, dest);
                    copied++;
                }
            }

            foreach (string name in BundledAssetFiles)
            {
                string from = Path.Combine(source, name);
                string dest = Path.Combine(target, name);
                if (File.Exists(from) && !File.Exists(dest))
                {
                    File.Copy(from, dest);
                    copied++;
                }
            }

            if (copied > 0)
            {
                context.Logger.Info($"prophecy-client: seeded {copied} bundled asset file(s) into data/mods/prophecy");
            }
        }
        catch (Exception ex)
        {
            context.Logger.Warn("prophecy-client: bundled asset seeding failed: " + ex.Message);
        }
    }

    public void Load(IClientContext context)
    {
        _ctx = context;
        _screens = context.Game.Screens;
        _ui = context.Game.Ui;
        EnsureBundledAssets(context);
        ReadClientConfig();

        context.Logger.Info(
            $"prophecy-client: loading (sdk={context.SdkVersion}, screen={_screens.CurrentPreGameScreen})");

        try
        {
            _screens.ScreenChanged += OnScreenChanged;
            _screens.HudChanged += OnHudChanged;
            context.Game.Hover.HoverChanged += OnHoverChanged;
            context.TrackDisposable(new ActionDisposable(() => { try { if (_ctx != null) { _ctx.Game.Hover.HoverChanged -= OnHoverChanged; } } catch { } }));
            context.Game.Frame += OnBoardFrame;
            context.TrackDisposable(new ActionDisposable(() => { try { if (_ctx != null) { _ctx.Game.Frame -= OnBoardFrame; } } catch { } }));
            _subscribed = true;
            context.TrackDisposable(new ActionDisposable(Unsubscribe));
            context.TrackDisposable(new ActionDisposable(ForgetAll));

            // The overlay renderer is not registered here on purpose: it is created only while at least one slot runs
            // the glow cycle and released as soon as none does, so the static board costs zero overlay frames. Static
            // eyes are drawn by the game from the .ui layer (the overlay only draws the animating slots).

            try
            {
                var registration = context.Game.Files.RegisterVirtualTextFile(UiVirtualPath, UiLayoutText, 200);
                context.TrackDisposable(registration);
                context.Logger.Info($"prophecy-client: registered '{UiVirtualPath}' in the file overlay");
            }
            catch (Exception ex)
            {
                context.Logger.Warn($"prophecy-client: file overlay registration failed: {ex.Message}");
            }

            try
            {
                var cardRegistration = context.Game.Files.RegisterVirtualTextFile(ProphecyCardVirtualPath, ProphecyCardUi, 200);
                context.TrackDisposable(cardRegistration);
                context.Logger.Info("prophecy-client: registered prophecy card layout");
            }
            catch (Exception ex)
            {
                context.Logger.Warn("prophecy-client: prophecy card registration failed: " + ex.Message);
            }

            // Prophecy tooltips get a dynamic card (name / flavour / prediction / hint) resolved from the sealed-prophecy mark; every other item keeps its stock tooltip.
            try
            {
                var augmenter = context.Game.Tooltips.RegisterItemTooltipAugmenter(
                    itemContext =>
                    {
                        var item = itemContext.Item;
                        try
                        {
                            _ctx?.Logger.Info(
                                "prophecy-client: augment alt=" + (itemContext.IsAltHeld ? 1 : 0) +
                                " popup=0x" + itemContext.PopupHandle.ToString("X") +
                                " item=0x" + item.ItemId.ToString("X8") +
                                " path=" + (item.MetadataPath ?? "") +
                                " style=" + itemContext.FrameStyle +
                                " compact=" + (itemContext.IsCompact ? 1 : 0));
                        }
                        catch { }
                        var prophesy = string.Equals(item.MetadataPath, "Metadata/Items/Currency/CurrencyItemisedProphecy", StringComparison.OrdinalIgnoreCase)
                            || (item.MetadataPath ?? string.Empty).StartsWith("Metadata/Items/Currency/Mods/prophecy/", StringComparison.OrdinalIgnoreCase);

                        try
                        {
                            if (itemContext.PopupHandle != 0 && _ui != null)
                            {
                                var popup = _ui.WrapControl(itemContext.PopupHandle);
                                if (popup == null)
                                {
                                    _ctx?.Logger.Warn("prophecy-client: popup wrap returned null");
                                }
                                else if (prophesy)
                                {
                                    EditProphecyPopup(popup, item, itemContext.PopupHandle, itemContext.FrameStyle);
                                    return BuildProphecyLines();
                                }
                                else
                                {
                                    CloseProphecyCardFor(popup.NativeHandle);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _ctx?.Logger.Warn("prophecy-client: popup edit failed: " + ex.Message);
                        }

                        return Array.Empty<TooltipSection>();
                    },
                    priority: 100);

                context.TrackDisposable(augmenter);
                context.Logger.Info("prophecy-client: item tooltip augmenter registered (all items)");


            }
            catch (Exception ex)
            {
                context.Logger.Error("prophecy-client: tooltip augmenter registration failed", ex);
            }

            // S→C chat: intercept the prophecy flavour line ("@<name>" + flavour): a seek shows the Prophecy_2 plaque only
            // (nothing in chat), a completion spawns the local purple flavour and the Prophecy_3 plaque. Both also start
            // the audio (accept sound -> Navali voice-over). See OnProphecyFlavourLine.
            try
            {
                _chat = context.Game.Chat;
                if (_chat != null)
                {
                    context.TrackDisposable(_chat.RegisterInterceptor(OnProphecyFlavourLine));
                    context.Logger.Info("prophecy-client: chat interceptor registered (prophecy flavour: seek -> plaque, completion -> purple + plaque)");
                }
            }
            catch (Exception ex)
            {
                context.Logger.Warn("prophecy-client: chat interceptor registration failed: " + ex.Message);
                _chat = null;
            }

            DumpPanel("load");
            if (_screens.IsPanelOpen(GamePanel.LeftSide))
            {
                TryAttach("on-load");
            }
        }
        catch (Exception ex)
        {
            context.Logger.Error("prophecy-client: load failed", ex);
        }
    }

    public void Unload()
    {
        _unloaded = true;
        _glowOverlayActive = false;
        Unsubscribe();
        ForgetAll();
        try { _glowRenderer?.Dispose(); } catch { }
        _glowRenderer = null;
        try
        {
            if (_ctx != null)
            {
                if (_atlasTex.IsValid)
                {
                    _ctx.Game.Overlay.DestroyTexture(_atlasTex);
                }

                if (_eyeTex.IsValid)
                {
                    _ctx.Game.Overlay.DestroyTexture(_eyeTex);
                }

                if (_coinTex.IsValid)
                {
                    _ctx.Game.Overlay.DestroyTexture(_coinTex);
                }
            }
        }
        catch
        {
            // ignore
        }

        _atlasTex = default;
        _eyeTex = default;
        _coinTex = default;

        // Prophecy plaques: drop the renderer, the cached textures and any running audio (channels + virtual ogg files).
        try { _plaqueRenderer?.Dispose(); } catch { }
        _plaqueRenderer = null;
        _seekPlaqueActive = false;
        _completePlaqueActive = false;
        try
        {
            if (_ctx != null)
            {
                var overlay = _ctx.Game.Overlay;
                if (_seekPlaqueTex.IsValid) overlay.DestroyTexture(_seekPlaqueTex);
                if (_completePlaqueTex.IsValid) overlay.DestroyTexture(_completePlaqueTex);
                if (_completeTextTex.IsValid) overlay.DestroyTexture(_completeTextTex);
                if (_seekTextTex.IsValid) overlay.DestroyTexture(_seekTextTex);
            }
        }
        catch
        {
            // ignore
        }
        _seekPlaqueTex = default;
        _completePlaqueTex = default;
        _completeTextTex = default;
        _seekTextTex = default;
        StopAudioChannels("unload");
        try
        {
            foreach (var registration in _audioRegistrations)
            {
                try { registration.Dispose(); } catch { }
            }
        }
        catch
        {
            // ignore
        }
        _audioRegistrations.Clear();
        _audioRegistered.Clear();
    }

    private void OnScreenChanged(ScreenChangedEventArgs e)
    {
        if (e.Panel != GamePanel.LeftSide)
        {
            return;
        }

        _ctx?.Logger.Info(
            $"prophecy-client: LeftSide open={e.IsOpen} control={(e.PanelControl == null ? "<null>" : e.PanelControl.ControlType)}");

        _leftSideOpen = e.IsOpen;
        if (e.IsOpen)
        {
            DumpPanel("panel-open");
            TryAttach("panel-open");
        }
        else
        {
            // The panel is hidden, not destroyed: keep the native tab, just drop the cached control refs.
            _nativePage = null;
        }
    }

    private void OnHudChanged(HudChangedEventArgs e)
    {
        // The old UI root is freed by the game; never touch its natives again.
        _ctx?.Logger.Info($"prophecy-client: hud changed old=0x{e.OldHud:X} new=0x{e.NewHud:X}");
        ForgetAll();
        if (e.NewHud != 0)
        {
            _retries = 0;
        }
    }

    private void DumpPanel(string tag)
    {
        if (_screens == null || _ctx == null)
        {
            return;
        }

        try
        {
            var panel = _screens.GetPanelControl(GamePanel.LeftSide);
            if (panel == null)
            {
                _ctx.Logger.Info($"prophecy-client: [{tag}] LeftSide panel=<null> inGame={_screens.IsInGame}");
                return;
            }

            var r = panel.Rect;
            _ctx.Logger.Info(
                $"prophecy-client: [{tag}] LeftSide title='{PanelTitle(panel)}' native=0x{panel.NativeHandle:X} " +
                $"rect=({r.X},{r.Y},{r.Width},{r.Height}) children={panel.Children.Count}");

            int budget = 240;
            DumpChildren(panel, tag, 0, 4, ref budget);
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn($"prophecy-client: [{tag}] panel dump failed: {ex.Message}");
        }
    }

    private void DumpChildren(IUiControl node, string tag, int depth, int maxDepth, ref int budget)
    {
        if (_ctx == null || depth >= maxDepth)
        {
            return;
        }

        foreach (var child in node.Children)
        {
            if (budget-- <= 0)
            {
                _ctx.Logger.Info($"prophecy-client: [{tag}] ... dump budget exhausted");
                return;
            }

            var cr = child.Rect;
            var text = child.Text;
            if (text.Length > 60)
            {
                text = text[..60];
            }

            _ctx.Logger.Info(
                $"prophecy-client: [{tag}] {new string('.', depth + 1)}type={child.ControlType} id='{child.Id}' " +
                $"text='{text}' rect=({cr.X},{cr.Y},{cr.Width},{cr.Height}) native=0x{child.NativeHandle:X} " +
                $"children={child.Children.Count} visible={child.Visible}");

            DumpChildren(child, tag, depth + 1, maxDepth, ref budget);
        }
    }

    // Temporary diagnostic: log the native tab buttons' actual control trees and properties so we can compare
    // Bestiary's coloured tab with the runtime-added Prophecies button.
    private void DumpNativeTabButton(IUiControl node, string tag, int depth, int maxDepth, ref int budget)
    {
        if (_ctx == null || node == null || depth >= maxDepth || budget-- <= 0)
        {
            return;
        }

        try
        {
            var r = node.Rect;
            var text = node.Text ?? "";
            if (text.Length > 60) text = text[..60];
            var props = new System.Text.StringBuilder();
            try
            {
                foreach (var kv in node.Properties)
                {
                    if (props.Length > 320) { props.Append("..."); break; }
                    props.Append(kv.Key).Append('=').Append(kv.Value).Append(';');
                }
            }
            catch { }
            _ctx.Logger.Info(
                $"prophecy-client: [{tag}] {new string(' ', depth)}type={node.ControlType} id='{node.Id}' text='{text}' " +
                $"rect=({r.X:F0},{r.Y:F0},{r.Width:F0},{r.Height:F0}) visible={node.Visible} children={node.Children.Count} " +
                $"native=0x{node.NativeHandle:X} props=[{props}]");
            foreach (var child in node.Children)
            {
                DumpNativeTabButton(child, tag, depth + 1, maxDepth, ref budget);
            }
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"prophecy-client: [{tag}] native tab dump failed: {ex.Message}");
        }
    }

    private void TryAttach(string reason)
    {
        if (_unloaded || _ctx == null || _screens == null || _ui == null)
        {
            return;
        }

        try
        {
            var panel = _screens.GetPanelControl(GamePanel.LeftSide);
            if (panel == null || panel.NativeHandle == 0)
            {
                _ctx.Logger.Info($"prophecy-client: [{reason}] check failed: no left panel yet");
                ScheduleRetry(reason);
                return;
            }

            var rootHandle = _ui.GetRootControl()?.NativeHandle ?? 0;

            if (_panelHandle != 0 && _panelHandle != panel.NativeHandle)
            {
                _ctx.Logger.Info("prophecy-client: left panel recreated; dropping stale references");
                ForgetAll();
            }

            if (_panelHandle != 0 && _nativeTabs != null && _containerHandle != 0)
            {
                // Already attached to this panel's own tab container. An area transition makes the game rebuild the
                // native strip and hide tabs added at runtime, so the cache is only trusted while our own button is
                // still visible; otherwise the stale page/board is dropped and the hidden runtime tab is reused
                // (TryReuseHiddenTab), with a fresh AddTab as fallback.
                bool ourTabVisible = false;
                var existingNow = FindFirstTabContainer(panel, 0);
                if (existingNow != null && existingNow.NativeHandle == _containerHandle)
                {
                    ourTabVisible = FindVisibleTabIndex(existingNow) >= 0;
                }

                _ctx.Logger.Info(
                    $"prophecy-client: [{reason}] already attached to native container 0x{_containerHandle:X} " +
                    $"(game tab stays, ourTabVisible={ourTabVisible})");
                if (ourTabVisible)
                {
                    RefreshProphecyBoard(reason);
                    return;
                }

                _ctx.Logger.Info($"prophecy-client: [{reason}] native strip hides our tab; re-attaching");
                ForgetAll();
            }

            var panelTitle = PanelTitle(panel);
            if (!panelTitle.Contains("Challenges", StringComparison.OrdinalIgnoreCase) &&
                !panelTitle.Contains("Achievements", StringComparison.OrdinalIgnoreCase))
            {
                _ctx.Logger.Info(
                    $"prophecy-client: [{reason}] check: LeftSide content='{panelTitle}' is not the Challenges/Achievements panel; skipping");
                return;
            }

            var existing = FindFirstTabContainer(panel, 0);
            if (existing == null)
            {
                _ctx.Logger.Info(
                    $"prophecy-client: [{reason}] check: LeftSide content='{PanelTitle(panel)}' has no native TabContainer; using own container");
                CreateOwnTab(reason, panel);
                return;
            }

            var wrapped = _ui.WrapControl(existing.NativeHandle) as ITabContainer;
            if (wrapped == null)
            {
                _ctx.Logger.Warn(
                    $"prophecy-client: [{reason}] check failed: WrapControl did not return ITabContainer for 0x{existing.NativeHandle:X}; using own container");
                CreateOwnTab(reason, panel);
                return;
            }

            int countBefore = SafeTabCount(wrapped);
            int activeBefore = SafeActiveTab(wrapped);
            bool alreadyThere = SubtreeHasText(wrapped, TabTitle, 0);
            var er = existing.Rect;
            _ctx.Logger.Info(
                $"prophecy-client: [{reason}] check: content='{PanelTitle(panel)}' nativeTabContainer=0x{existing.NativeHandle:X} " +
                $"tabs={countBefore} active={activeBefore} hasTestTab={alreadyThere} rect=({er.X},{er.Y},{er.Width},{er.Height})");

            // A hidden 'Prophecies' label left behind when the native strip was rebuilt (area transition) does not
            // count as our tab: only a visible button is usable, otherwise a fresh tab is added below.
            if (alreadyThere && FindVisibleTabIndex(existing) >= 0)
            {
                _nativeTabs = wrapped;
                _panelHandle = panel.NativeHandle;
                _rootHandle = rootHandle;
                _containerHandle = existing.NativeHandle;
                _ctx.Logger.Info("prophecy-client: 'test' tab already present; nothing to add");
                // A native rebuild can reorder pages_container, so the last page is not necessarily ours (it can be a
                // native page such as Bestiary). Identify ours by briefly selecting the last tab and restoring a native
                // tab afterwards; never leave our tab selected.
                var existingPage = FindRuntimePageByProbe(existing, wrapped, countBefore, activeBefore, reason)
                    ?? FindPageWithContent(existing) ?? FindLastPage(existing);
                if (existingPage != null)
                {
                    _nativePage = existingPage;
                    EnsureContent(existingPage, existing.Rect.Width, existing.Rect.Height);
                }
                else
                {
                    _ctx.Logger.Warn("prophecy-client: could not locate the existing 'test' page");
                }
                return;
            }

            if (alreadyThere)
            {
                // Do NOT resurrect the old hidden runtime button/page after a native rebuild. Its click binding and the
                // pages_container order are no longer reliable (the reused button ended up selecting a native page while
                // a native Bestiary button selected ours). A fresh AddTab lets the game create a matching button+page
                // pair and lay out the row itself; the old hidden runtime tab stays hidden and unused.
                _ctx.Logger.Info($"prophecy-client: [{reason}] a hidden '{TabTitle}' tab from an earlier strip exists; adding a fresh runtime tab");
            }

            // The native strip re-lays out and hides runtime-added tabs on every area transition. Each rebuild adds one
            // fresh runtime tab (the previous hidden one stays hidden); keep a generous ceiling and rely on the native
            // AddTab failure path if the game ever refuses one.
            if (countBefore >= 256)
            {
                _ctx.Logger.Warn($"prophecy-client: [{reason}] check failed: {countBefore} tabs is too many to extend");
                return;
            }

            var page = wrapped.AddTab(
                TabTitle,
                null,
                false,
                backgroundColor: 0xFF311E54u,
                foregroundColor: 0xFFC9B7F0u);
            if (page == null || page.NativeHandle == 0)
            {
                _ctx.Logger.Error(
                    $"prophecy-client: [{reason}] AddTab returned no native page (page={page?.NativeHandle ?? 0}); leaving container untouched");
                return;
            }

            _nativeTabs = wrapped;
            _nativePage = page;
            _panelHandle = panel.NativeHandle;
            _rootHandle = rootHandle;
            _containerHandle = existing.NativeHandle;
            _pageHandle = page.NativeHandle;

            _nativePage = page;
            EnsureContent(page, er.Width, er.Height);
            int countAfter = SafeTabCount(wrapped);

            // AddTab selects the newly appended tab; put a native tab back so our tab is never auto-selected just
            // because the panel was opened or because the mod attached during this open. After an area transition the
            // native ActiveTabIndex is transiently 0 (or even the new last index), so fall back to the native default
            // tab (index 17 in the current builds) instead of restoring that transient value.
            int restoreTab = activeBefore;
            if (restoreTab <= 0 || restoreTab >= countBefore)
            {
                restoreTab = Math.Min(17, countAfter - 2);
            }
            // AddTab does not reliably select anything after a rebuild: the native ActiveTabIndex can stay at the
            // transient 0 with no page visible. Always put the restore tab back when it is not active.
            if (restoreTab >= 0 && restoreTab < countAfter - 1 && SafeActiveTab(wrapped) != restoreTab)
            {
                try
                {
                    wrapped.SelectTab(restoreTab);
                }
                catch (Exception ex)
                {
                    _ctx.Logger.Warn($"prophecy-client: [{reason}] restore native tab {restoreTab} failed: {ex.Message}");
                }
            }

            var pr = page.Rect;
            _ctx.Logger.Info(
                $"prophecy-client: [{reason}] added native tab: page=0x{page.NativeHandle:X} rect=({pr.X},{pr.Y},{pr.Width},{pr.Height}) " +
                $"children={page.Children.Count} tabs {countBefore}->{countAfter} active={SafeActiveTab(wrapped)} " +
                $"content='{ContentText}'");

            if (countAfter >= 0 && countBefore >= 0 && countAfter <= countBefore)
            {
                _ctx.Logger.Warn(
                    $"prophecy-client: [{reason}] check failed: tab count did not grow ({countBefore} -> {countAfter})");
            }

            _ctx.Logger.Info($"prophecy-client: [{reason}] native tab kept selected (was {activeBefore}, now {SafeActiveTab(wrapped)})");
        }
        catch (Exception ex)
        {
            _ctx.Logger.Error($"prophecy-client: [{reason}] attach failed", ex);
        }
    }

    // After a native rebuild pages_container can be reordered: the LAST page is not reliably the runtime tab's page (in
    // one live build it was a native page such as Bestiary, so the board was mounted on Bestiary's page: opening
    // Bestiary showed the board over it, while clicking Prophecies showed the real, empty native page). Identify our
    // page by briefly selecting the last tab (the runtime tab AddTab appended) and seeing which page becomes visible;
    // then restore a native tab so our tab is never left auto-selected. If our tab was already active before the
    // rebuild, keep it selected and just report the visible page.
    private IUiControl? FindRuntimePageByProbe(IUiControl container, ITabContainer wrapped, int count, int activeBefore, string reason)
    {
        var pages = FindById(container, "pages_container", 0);
        if (pages == null || count <= 0 || count - 1 < 0)
        {
            return null;
        }

        var pageList = new List<IUiControl>();
        var pageWas = new List<bool>();
        foreach (var p in pages.Children)
        {
            pageList.Add(p);
            bool vis = false;
            try { vis = p.Visible; } catch { }
            pageWas.Add(vis);
        }

        IUiControl? shown = null;
        int shownIndex = -1;
        try
        {
            if (activeBefore == count - 1)
            {
                // The player already had our tab active before the rebuild: do not touch the selection.
                for (int i = 0; i < pageList.Count; i++)
                {
                    bool vis = false;
                    try { vis = pageList[i].Visible; } catch { }
                    if (vis)
                    {
                        shown = pageList[i];
                        shownIndex = i;
                        break;
                    }
                }

                _ctx?.Logger.Info(
                    $"prophecy-client: [{reason}] page probe: our tab was already active ({activeBefore}); visiblePage={shownIndex} page=0x{shown?.NativeHandle ?? 0:X}");
                return shown;
            }

            wrapped.SelectTab(count - 1);
            for (int i = 0; i < pageList.Count; i++)
            {
                bool vis = false;
                try { vis = pageList[i].Visible; } catch { }
                if (vis && !pageWas[i])
                {
                    shown = pageList[i];
                    shownIndex = i;
                    break;
                }
            }

            // Restore the native tab: keep the caller's native selection when it is a real native index (17/18/19),
            // otherwise fall back to the panel's default native tab (index 17 in the current builds; never ours).
            int restore = activeBefore;
            if (restore <= 0 || restore >= count - 1)
            {
                restore = Math.Min(17, count - 2);
            }
            if (restore >= 0 && restore < count - 1)
            {
                try { wrapped.SelectTab(restore); } catch { }
            }

            _ctx?.Logger.Info(
                $"prophecy-client: [{reason}] page probe: selected {count - 1} -> shownPage={shownIndex} page=0x{shown?.NativeHandle ?? 0:X}; " +
                $"restored native tab {restore} -> active={SafeActiveTab(wrapped)} (was {activeBefore})");
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"prophecy-client: [{reason}] page probe failed: {ex.Message}");
            try
            {
                int restore = activeBefore;
                if (restore <= 0 || restore >= count - 1)
                {
                    restore = Math.Min(17, count - 2);
                }
                if (restore >= 0 && restore < count - 1)
                {
                    wrapped.SelectTab(restore);
                }
            }
            catch { }
        }

        return shown;
    }

    // After an area transition the native strip rebuilds its own buttons and leaves the runtime-added tabs as hidden
    // children. The SDK has no remove-tab call (ITabContainer exposes AddTab/SelectTab/ClearTabs only; ClearTabs would
    // take the 19 native tabs too), so instead of appending another tab the newest hidden one is reused:
    //   * the container's last entry is the newest runtime tab; its page is where the board window is mounted again.
    //     We do NOT select it here: the native tab the player opened stays active, and the board window stays hidden
    //     until the player clicks our tab (OnBoardFrame follows the page's Visible flag);
    //   * the rebuilt strip lists the old runtime buttons in reverse entry order, so the FIRST hidden 'Prophecies'
    //     button is that newest entry's button (clicking it selects entry count-1 again; verified live: click on it
    //     gives active=35, pagesVisible=[35], board visible=True);
    //   * the button is shown and moved into the free right-hand slot (x=602, y=161.5 UI units — the slot AddTab lands
    //     in), and the two native visible tabs are put back where the three-tab strip has them (Achievements at 196,
    //     Challenges at 418), because the native layout only lays out its own two tabs after a rebuild.
    // Returns false without leaving a half-shown button when any of this does not hold; the caller then falls back to
    // AddTab (a fresh runtime tab, the old way).
    private bool TryReuseHiddenTab(IUiControl container, ITabContainer wrapped, IUiControl panel, nint rootHandle, string reason)
    {
        IUiControl? buttons = null;
        IUiControl? oldButton = null;
        try
        {
            buttons = FindById(container, "buttons_container", 0);
            var pages = FindById(container, "pages_container", 0);
            if (buttons == null || pages == null)
            {
                _ctx?.Logger.Info($"prophecy-client: [{reason}] reuse: buttons_container/pages_container missing");
                return false;
            }

            int count = SafeTabCount(wrapped);
            int activeBefore = SafeActiveTab(wrapped);
            // Identify which page belongs to the runtime tab: pages_container is reordered by the native rebuild and
            // the last page is NOT always ours. The probe selects the last tab, observes the shown page, then restores
            // a native tab, so the panel still opens on the player's native tab.
            var oldPage = FindRuntimePageByProbe(container, wrapped, count, activeBefore, reason);

            int oldButtonIdx = -1;
            int bi = 0;
            var hiddenList = new List<string>();
            foreach (var child in buttons.Children)
            {
                if (!child.Visible && FindControlWithText(child, TabTitle) != null)
                {
                    if (oldButton == null)
                    {
                        oldButton = child;
                        oldButtonIdx = bi;
                    }

                    hiddenList.Add($"{bi}:0x{child.NativeHandle:X}");
                }

                bi++;
            }

            _ctx?.Logger.Info(
                $"prophecy-client: [{reason}] reuse: tabs={count} active={activeBefore} buttons={buttons.Children.Count} " +
                $"oldestHiddenPropheciesButton={oldButtonIdx} hidden=[{string.Join(" ", hiddenList)}] pages={pages.Children.Count} oldPage=0x{oldPage?.NativeHandle ?? 0:X}");
            if (oldButton == null || oldButtonIdx < 0 || count <= 0 || oldPage == null)
            {
                if (oldPage == null)
                {
                    _ctx?.Logger.Warn($"prophecy-client: [{reason}] reuse: page probe found no runtime page; falling back to a fresh tab");
                }
                return false;
            }

            oldButton.Visible = true;
            try { oldButton.UpdateLayout(); } catch { }
            if (!oldButton.Visible)
            {
                _ctx?.Logger.Warn($"prophecy-client: [{reason}] reuse: old button could not be shown; falling back to a fresh tab");
                try { oldButton.Visible = false; } catch { }
                return false;
            }

            // Lay ALL visible native tabs and ours out as one centred row. The native strip rebuilds with however many
            // native tabs the panel currently has (3 in the current build: widths 222/184/151) - the old code moved only
            // Achievements/Challenges to hard-coded slots, so with 3 native tabs the third stayed at x=620 underneath our
            // button at x=602 and clicks hit the wrong tab (the whole strip stopped responding). Sort the native buttons
            // by their current x, append ours, and centre the row inside buttons_container exactly like native AddTab did.
            if (!LayoutReusedTab(buttons, oldButton, reason))
            {
                _ctx?.Logger.Warn($"prophecy-client: [{reason}] reuse: could not lay out the tab row; falling back to a fresh tab");
                try { oldButton.Visible = false; } catch { }
                return false;
            }

            _nativeTabs = wrapped;
            _panelHandle = panel.NativeHandle;
            _rootHandle = rootHandle;
            _containerHandle = container.NativeHandle;
            _nativePage = oldPage;
            _boardPage = oldPage;
            _pageHandle = oldPage.NativeHandle;

            var st = ReadProphecyState();
            EnsureBoardWindow(oldPage, st);
            EnsureTabHeader(reason);

            // Our page normally stays hidden here because the native tab the player opened is still active; that is
            // success. The board window follows oldPage.Visible each frame and appears when the player clicks ours.
            bool ok = oldButton.Visible;
            var br = oldButton.Rect;
            _ctx?.Logger.Info(
                $"prophecy-client: [{reason}] reused hidden tab: button[{oldButtonIdx}] rect=({br.X},{br.Y},{br.Width},{br.Height}) " +
                $"visible={oldButton.Visible} page=0x{oldPage.NativeHandle:X} pageVisible={oldPage.Visible} tabs={SafeTabCount(wrapped)} " +
                $"active={SafeActiveTab(wrapped)} (was {activeBefore}, unchanged) ok={ok}");
            if (!ok)
            {
                _ctx?.Logger.Warn($"prophecy-client: [{reason}] reuse: old page/button not visible after mount; falling back to a fresh tab");
                try { oldButton.Visible = false; } catch { }
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"prophecy-client: [{reason}] reuse hidden tab failed: {ex.GetType().Name}: {ex.Message}");
            try { if (oldButton != null) oldButton.Visible = false; } catch { }
            return false;
        }
    }

    // Visible native tab buttons in buttons_container, sorted left-to-right by their current position. Skips the
    // fade_bar/background Frame, the wide row filler, hidden tabs and any Prophecies button (ours or stale copies).
    private List<IUiControl> NativeTabButtons(IUiControl buttons, nint excludeHandle)
    {
        var natives = new List<IUiControl>();
        foreach (var child in buttons.Children)
        {
            try
            {
                if (!child.Visible || child.NativeHandle == excludeHandle) continue;
                string ct = child.ControlType ?? "";
                if (string.Equals(ct, "Frame", StringComparison.OrdinalIgnoreCase)) continue;
                var r = child.Rect;
                if (r.Width < 40f || r.Width > 600f || r.Height < 20f || r.Height > 100f) continue;
                if (FindControlWithText(child, TabTitle) != null) continue;
                natives.Add(child);
            }
            catch { }
        }

        natives.Sort((a, b) =>
        {
            try { return a.Rect.X.CompareTo(b.Rect.X); } catch { return 0; }
        });
        return natives;
    }

    // Centres [visible native tabs..., our tab last] inside buttons_container, matching the native AddTab layout
    // (contiguous buttons, 1px gaps absorbed by centring). Returns false without leaving buttons half-moved.
    private bool LayoutReusedTab(IUiControl buttons, IUiControl ourButton, string reason)
    {
        var moved = new List<(IUiControl C, float X, float Y)>();
        try
        {
            var row = buttons.Rect;
            var natives = NativeTabButtons(buttons, ourButton.NativeHandle);
            var or = ourButton.Rect;
            if (natives.Count == 0 || or.Width < 40f || or.Width > 600f || row.Width < 100f)
            {
                _ctx?.Logger.Warn($"prophecy-client: [{reason}] reuse layout: bad geometry natives={natives.Count} ourW={or.Width:F1} rowW={row.Width:F1}");
                return false;
            }

            float total = or.Width;
            foreach (var n in natives) total += n.Rect.Width;
            if (row.Width < total + 4f)
            {
                _ctx?.Logger.Warn($"prophecy-client: [{reason}] reuse layout: row too narrow rowW={row.Width:F1} total={total:F1}");
                return false;
            }

            float startX = row.X + (row.Width - total) / 2f;
            const float rowY = 161.5f;
            var plan = new List<(IUiControl C, float X, string Label)>();
            float x = startX;
            foreach (var n in natives)
            {
                plan.Add((n, x, "native"));
                moved.Add((n, n.Rect.X, n.Rect.Y));
                x += n.Rect.Width;
            }
            plan.Add((ourButton, x, "ours"));
            moved.Add((ourButton, or.X, or.Y));

            foreach (var step in plan)
            {
                bool ok = false;
                try { ok = step.C.MoveTo(step.X, rowY); } catch (Exception ex) { _ctx?.Logger.Warn($"prophecy-client: [{reason}] reuse layout: MoveTo({step.Label}) failed: {ex.Message}"); }
                var r = step.C.Rect;
                _ctx?.Logger.Info($"prophecy-client: [{reason}] reuse layout: {step.Label} x={step.X:F1} ok={ok} rect=({r.X:F1},{r.Y:F1},{r.Width:F1},{r.Height:F1})");
                if (!ok)
                {
                    foreach (var m in moved)
                    {
                        try { m.C.MoveTo(m.X, m.Y); } catch { }
                    }
                    return false;
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"prophecy-client: [{reason}] reuse layout failed: {ex.Message}");
            foreach (var m in moved)
            {
                try { m.C.MoveTo(m.X, m.Y); } catch { }
            }
            return false;
        }
    }

    // True while every visible native tab sits at its computed slot and ours is the last one in the centred row.
    // Used by the watchdog to repair the strip if the game re-lays it out after we attached.
    private bool IsTabRowLaidOut(IUiControl buttons, IUiControl ourButton)
    {
        try
        {
            var row = buttons.Rect;
            var natives = NativeTabButtons(buttons, ourButton.NativeHandle);
            var or = ourButton.Rect;
            if (natives.Count == 0 || or.Width < 40f || or.Width > 600f) return false;
            float total = or.Width;
            foreach (var n in natives) total += n.Rect.Width;
            if (row.Width < total + 4f) return false;
            float x = row.X + (row.Width - total) / 2f;
            foreach (var n in natives)
            {
                if (MathF.Abs(n.Rect.X - x) > 3f) return false;
                x += n.Rect.Width;
            }
            return MathF.Abs(or.X - x) <= 3f;
        }
        catch
        {
            return true; // unreadable tree: do not fight it; the visibility check already passed
        }
    }

    private void CreateOwnTab(string reason, IUiControl panel)
    {
        if (_ctx == null || _ui == null)
        {
            return;
        }

        try
        {
            // Only when the panel has no native container: its own small tab strip at the panel top.
            if (_ownTabs != null)
            {
                _ownTabs.Visible = true;
                return;
            }

            var panelRect = panel.Rect;
            var tabs = _ui.CreateTabContainer(panel, "testtab.tabs");
            var content = tabs.AddTab(TabTitle);
            var label = _ui.CreateLabel(content, ContentText, "testtab.label");
            label.SetPosition(24f, 24f);

            float width = panelRect.Width is > 40f and < 4000f ? panelRect.Width : 360f;
            float height = panelRect.Height is > 40f and < 4000f ? MathF.Min(panelRect.Height, 80f) : 80f;
            tabs.SetSize(width, height);
            tabs.MoveTo(panelRect.X, panelRect.Y);
            tabs.Visible = true;

            _ownTabs = tabs;
            _panelHandle = panel.NativeHandle;
            _ctx.Logger.Info($"prophecy-client: [{reason}] own tab container created (tabs={tabs.TabCount})");
        }
        catch (Exception ex)
        {
            _ctx.Logger.Error($"prophecy-client: [{reason}] own container failed", ex);
        }
    }

    private void LogPopupLabels(IUiControl node, int depth)
    {
        if (depth > 4)
        {
            return;
        }

        foreach (var child in node.Children)
        {
            if (string.Equals(child.ControlType, "Label", StringComparison.OrdinalIgnoreCase))
            {
                var text = (child.Text ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
                if (text.Length > 70)
                {
                    text = text.Substring(0, 70) + "...";
                }

                _ctx?.Logger.Info(
                    "prophecy-client: popup label depth=" + depth + " native=0x" + child.NativeHandle.ToString("X") +
                    " visible=" + child.Visible + " parent=" + child.Parent?.ControlType + " text=" + text);
            }

            LogPopupLabels(child, depth + 1);
        }
    }

    private sealed record ProphecyData(string Id, string Name, string[] Flavour, string[] Prediction, string[] Hint);

    private static readonly string[] ProphecyHintLines =
    {
        "Right-click to add this prophecy to your",
        "character.",
    };

    // Order is the mark the server writes into data/mods/prophecy/sealed.json (1-based, append only).
    private static readonly ProphecyData[] Prophecies =
    {
        new("the-corrupt", "The Corrupt",
            new[]
            {
                "To plow a field, you need a tool.",
                "To harvest grain, you need a tool.",
                "To spread corruption, you need a tool.",
            },
            new[]
            {
                "You will slay a powerful enemy in a Vaal",
                "side area and it will drop a Vaal Orb.",
            },
            ProphecyHintLines),
        new("firm-foothold", "A Firm Foothold",
            new[]
            {
                "Water slicks the stone, a misstep chills",
                "the bone, the living pools hold the cure.",
            },
            new[]
            {
                "You will track down a powerful",
                "Seething Brine who will drop a unique",
                "item when slain.",
            },
            ProphecyHintLines),
        new("hungering-swarm", "The Hungering Swarm",
            new[]
            {
                "Skittering across the ground, insects",
                "nest near unlikely allies.",
            },
            new[]
            {
                "You will discover an area with large",
                "packs of Insects.",
            },
            ProphecyHintLines),
        new("fated-connections", "Fated Connections",
            new[]
            {
                "Five and fewer stand alone,",
                "but six draws them together.",
            },
            new[]
            {
                "You will create a fully-linked",
                "six-socket item using only",
                "Jeweller's Orbs.",
            },
            ProphecyHintLines),
    };

    private ProphecyData? _currentProphecy;

    private static IUiControl? FindBodyStack(IUiControl node, int depth)
    {
        if (depth > 3)
        {
            return null;
        }

        foreach (var ch in node.Children)
        {
            if (string.Equals(ch.ControlType, "StackLayout", StringComparison.OrdinalIgnoreCase) && ch.Rect.Width > 150)
            {
                return ch;
            }

            var inner = FindBodyStack(ch, depth + 1);
            if (inner != null)
            {
                return inner;
            }
        }

        return null;
    }
    // One row of data/mods/prophecy/prophecies.json (the server writes id/name/flavour/prediction/sealCost/mark,
    // mark = 1-based roster order). Mark is the explicit "mark" field when present, else the 1-based file index
    // (old 4-entry catalogue without mark).
    private sealed record ProphecyCatalogEntry(string Id, string Name, string Flavour, string Prediction, int SealCost, int Mark);

    // Auto-wrap tuning for the sealed card. The old hand-wrapped cards used 31-41 char flavour lines and 36-40 char
    // prediction lines; 41/40 keeps all four old cards' line counts and card heights: The Corrupt flavour 3 lines and
    // prediction 2 (exact old breaks), A Firm Foothold flavour 2 (exact old breaks) and prediction 3, The Hungering
    // Swarm 2+2 (exact old breaks), Fated Connections flavour 2 / prediction 3 (prediction exact old breaks; 41 is
    // what keeps Firm Foothold's old 41-char second flavour line on one line instead of growing a 3rd line).
    // 2026-12-17: the roster holds 173 prophecies, not those 22. Two predictions (marks 114, 136) and four flavours
    // (marks 54, 58, 146, 148) needed a 4th line at these widths; a 3-line cap ellipsized them ("...rare...",
    // "Orchar...", "determin...", "wes...", "Emperor's...", "howls th..."). 4 lines fit every roster text with room
    // to spare: longest prediction 121 chars (<= 4*40), longest flavour 137 chars (<= 4*41) - nothing is truncated now.
    // The cap stays as a safety net for texts added later.
    private const int ProphecyFlavourWrapChars = 41;
    private const int ProphecyPredictionWrapChars = 40;
    private const int ProphecyMaxFlavourLines = 4;
    private const int ProphecyMaxPredictionLines = 4;

    // Greedy word wrap for the card texts, with the safety needed for arbitrary roster texts:
    //  - a sentence that ends when the line is >= 70% full breaks the line (The Corrupt's three sentences stay one
    //    per line); no other roster text is affected at these widths;
    //  - a word longer than maxChars is hard-split, so no line can ever be wider than maxChars;
    //  - a short single-word last line is folded back with the previous line's last word when that still fits
    //    ("Jeweller's Orbs.", "when slain." instead of "Orbs." / "slain." alone);
    //  - at most maxLines lines: the remainder is merged into the last line and ellipsized if it still does not fit.
    //    The 22 roster texts fit in <= 3 + 3 at the widths above; the cap is a safety net only.
    private static string[] WrapCardText(string? text, int maxChars, int maxLines)
    {
        if (maxChars < 8)
        {
            maxChars = 8;
        }

        if (maxLines < 1)
        {
            maxLines = 1;
        }

        string[] words = (text ?? string.Empty)
            .Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ')
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return new[] { "" };
        }

        var lines = new List<string>();
        var cur = new System.Text.StringBuilder();
        void Flush()
        {
            if (cur.Length > 0)
            {
                lines.Add(cur.ToString());
                cur.Clear();
            }
        }

        foreach (string raw in words)
        {
            string word = raw;
            while (word.Length > maxChars)
            {
                // Over-long word: finish the current line, then emit maxChars chunks (cannot overflow the card).
                Flush();
                lines.Add(word.Substring(0, maxChars));
                word = word.Substring(maxChars);
            }

            if (word.Length == 0)
            {
                continue;
            }

            if (cur.Length == 0)
            {
                cur.Append(word);
                continue;
            }

            bool sentenceEnd = (cur[^1] == '.' || cur[^1] == '!' || cur[^1] == '?') && cur.Length * 10 >= maxChars * 7;
            if (sentenceEnd || cur.Length + 1 + word.Length > maxChars)
            {
                Flush();
                cur.Append(word);
            }
            else
            {
                cur.Append(' ').Append(word);
            }
        }

        Flush();

        // Fold a short single-word last line back together with the previous line's last word (widow fix).
        if (lines.Count >= 2 && lines[^1].IndexOf(' ') < 0 && lines[^1].Length <= maxChars / 2 && lines[^2].IndexOf(' ') >= 0)
        {
            int cut = lines[^2].LastIndexOf(' ');
            string moved = lines[^2].Substring(cut + 1) + " " + lines[^1];
            if (moved.Length <= maxChars)
            {
                string prev = lines[^2].Substring(0, cut);
                lines[^2] = prev;
                lines[^1] = moved;
            }
        }

        // Hard cap: never more than maxLines; ellipsis only as a safety net for texts that do not fit.
        if (lines.Count > maxLines)
        {
            string tail = string.Join(" ", lines.GetRange(maxLines - 1, lines.Count - (maxLines - 1)));
            if (tail.Length > maxChars)
            {
                tail = tail.Substring(0, Math.Max(0, maxChars - 3)).TrimEnd() + "...";
            }

            var kept = new List<string>(maxLines);
            for (int i = 0; i < maxLines - 1; i++)
            {
                kept.Add(lines[i]);
            }

            kept.Add(tail);
            lines = kept;
        }

        return lines.ToArray();
    }

    private static ProphecyData BuildCardProphecy(ProphecyCatalogEntry entry)
    {
        string id = entry.Id.Length > 0 ? entry.Id : "mark-" + entry.Mark;
        return new ProphecyData(
            id,
            entry.Name,
            WrapCardText(entry.Flavour, ProphecyFlavourWrapChars, ProphecyMaxFlavourLines),
            WrapCardText(entry.Prediction, ProphecyPredictionWrapChars, ProphecyMaxPredictionLines),
            ProphecyHintLines);
    }

    // The four old named item bases (Metadata/Items/Currency/Mods/prophecy/<Name>) map to their roster ids.
    private static string? NamedProphecyId(string path)
    {
        if (path.EndsWith("/TheCorrupt", StringComparison.OrdinalIgnoreCase))
        {
            return "the-corrupt";
        }

        if (path.EndsWith("/AFirmFoothold", StringComparison.OrdinalIgnoreCase))
        {
            return "firm-foothold";
        }

        if (path.EndsWith("/TheHungeringSwarm", StringComparison.OrdinalIgnoreCase))
        {
            return "hungering-swarm";
        }

        if (path.EndsWith("/FatedConnections", StringComparison.OrdinalIgnoreCase))
        {
            return "fated-connections";
        }

        return null;
    }

    // Sealed items made by the server carry the prophecy mark in their item id: 0x70000000 + (copy << 8) + mark
    // (mark 1..255; the id stays on the item through the inventory, the cursor and every stash tab, so this works
    // wherever the item is and however it was moved). Items sealed before that have a plain id and are found in
    // sealed.json by the pair "<inventoryId>:<itemId>" (legacy fallback below).
    private const uint SealIdBase = 0x70000000;
    private const uint SealIdEnd = 0x70010000;

    // data/mods/prophecy/sealed.json: {"<inventoryId>:<itemId>": <mark>} (written by the server when an item is sealed).
    private static int ReadSealedMark(HoveredItemInfo item)
    {
        if (item.ItemId >= SealIdBase && item.ItemId < SealIdEnd)
        {
            int fromId = (int)((item.ItemId - SealIdBase) & 0xFF);
            if (fromId >= 1)
            {
                return fromId;
            }
        }

        try
        {
            string[] candidates =
            {
                Path.Combine("..", "data", "mods", "prophecy", "sealed.json"),
                Path.Combine("data", "mods", "prophecy", "sealed.json"),
            };
            foreach (var candidate in candidates)
            {
                if (!File.Exists(candidate))
                {
                    continue;
                }

                var text = File.ReadAllText(candidate);
                var match = System.Text.RegularExpressions.Regex.Match(
                    text, "\"" + item.InventoryId + ":" + item.ItemId + "\"\\s*:\\s*(\\d+)");
                if (match.Success && int.TryParse(match.Groups[1].Value, out int mark) && mark >= 1)
                {
                    return mark;
                }
            }
        }
        catch { }

        return 0;
    }

    // Sealed card resolution: catalogue first (by id for the old named bases; by mark for sealed items), then the
    // embedded old-4 Prophecies as fallback (mark <= 4), then Prophecies[1] as the final crash guard.
    private ProphecyData ResolveProphecy(HoveredItemInfo item)
    {
        ReadProphecyCatalog();
        var path = item.MetadataPath ?? string.Empty;

        string? namedId = NamedProphecyId(path);
        if (namedId != null)
        {
            if (_catalogById.TryGetValue(namedId, out var named) && named.Name.Length > 0)
            {
                return BuildCardProphecy(named);
            }

            var embeddedNamed = Prophecies.FirstOrDefault(p => string.Equals(p.Id, namedId, StringComparison.OrdinalIgnoreCase));
            return embeddedNamed ?? Prophecies[1];
        }

        int mark = ReadSealedMark(item);
        if (mark >= 1)
        {
            if (_catalogByMark.TryGetValue(mark, out var byMark) && byMark.Name.Length > 0)
            {
                return BuildCardProphecy(byMark);
            }

            if (mark <= Prophecies.Length)
            {
                return Prophecies[mark - 1];
            }
        }

        return Prophecies[1];
    }

    private void EditProphecyPopup(IUiControl popup, HoveredItemInfo item, nint popupHandle, uint frameStyle)
    {
        var prophecy = ResolveProphecy(item);
        _currentProphecy = prophecy;

        var title = FindLabel(popup, node =>
        {
            var value = (node.Text ?? string.Empty).Trim();
            return value.Equals("Prophecy", StringComparison.OrdinalIgnoreCase) ||
                   value.Equals(item.BaseName, StringComparison.OrdinalIgnoreCase);
        }, 0);

        if (title != null)
        {
            title.Visible = false;
        }

        var description = FindDescriptionLabel(popup, 0);
        var directions = FindLabel(popup, node =>
        {
            var value = (node.Text ?? string.Empty).Trim();
            return value.StartsWith("Right click", StringComparison.OrdinalIgnoreCase) ||
                   value.Contains("right-click", StringComparison.OrdinalIgnoreCase);
        }, 0);
        var flavour = FindLabel(popup, node =>
            (node.Text ?? string.Empty).Contains("Water slicks", StringComparison.OrdinalIgnoreCase), 0);

        try
        {
            _ctx?.Logger.Info(
                "prophecy-client: stock labels for " + prophecy.Id +
                ": title='" + ShortText(title?.Text, 28) +
                "' desc='" + ShortText(description?.Text, 90) +
                "' dir='" + ShortText(directions?.Text, 52) +
                "' flav='" + ShortText(flavour?.Text, 52) + "'");
        }
        catch { }

        if (description != null)
        {
            description.Text = "x";
            description.Visible = false;
        }
        if (directions != null)
        {
            directions.Text = "x";
            directions.Visible = false;
        }
        if (flavour != null)
        {
            flavour.Text = "x";
            flavour.Visible = false;
        }

        // Hide the stock "Account-bound" row and the stock separator frames that exist before our section lines are
        // added: they only add fixed height to the native popup, while the overlay card defines the final size.
        var bodyStack = FindBodyStack(popup, 0);
        if (bodyStack != null)
        {
            foreach (var ch in bodyStack.Children)
            {
                if (string.Equals(ch.ControlType, "Frame", StringComparison.OrdinalIgnoreCase))
                {
                    ch.Visible = false;
                }
                else if (string.Equals(ch.ControlType, "Label", StringComparison.OrdinalIgnoreCase)
                    && (ch.Text ?? string.Empty).IndexOf("Account-bound", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ch.Visible = false;
                }
            }
        }

        // Same-frame overlay: attach the card before the native popup is drawn, so the stock tooltip never flashes.
        EnsureProphecyCard(popup, CardWidth(prophecy), CardHeight(prophecy), prophecy, item.ItemId);

        _ctx?.Scheduler.RunAfter(TimeSpan.FromMilliseconds(900), () =>
        {
            try { DumpGeometry(popup, "post"); } catch { }
        });
        _ctx?.Logger.Info(
            "prophecy-client: prophecy edit '" + prophecy.Id + "' title=" + (title != null) + " hidden=" +
            ((description != null ? 1 : 0) + (directions != null ? 1 : 0) + (flavour != null ? 1 : 0)) +
            " frame=" + frameStyle + " rarity=" + item.Rarity);
    }

    private static int CardHeight(ProphecyData prophecy)
    {
        int nF = prophecy.Flavour.Length;
        int nP = prophecy.Prediction.Length;
        int nH = prophecy.Hint.Length;
        int sep1 = 86 + (nF - 1) * 32 + 22;
        int yWhite = sep1 + 23;
        int sep2 = yWhite + (nP - 1) * 32 + 24;
        int yHint = sep2 + 25;
        return yHint + (nH - 1) * 32 + 13 + 12;
    }

    // Card width follows the content: it is the longest rendered line plus a small padding (~7 px per side), so the
    // longest line sits near the walls (like the old tooltip). The hidden native section lines must still fit inside the
    // card (the native labels are rendered wider than our .ui labels), so their width is a floor, not the driver.
    // 2026-12-17: per-char estimates calibrated against the real FontinSC advances at these sizes, measured on a
    // rendered card: prediction (Fonts.NormalSC 36) reaches 16.66 UI/char (the old 15.6 was below the real width of
    // some lines - e.g. Wind and Thunder's first line rendered ~616 UI in a 622 UI card - so a wide line could spill out
    // of the card; 16.2 gives every wrapped line of all 173 texts at least ~15 UI of slack inside the card), the title
    // (Fonts.LargeSC 36) reaches ~19.0 UI/char ("Wind and Thunder" 303.7 UI; a 31-char name like "The Fortune Teller's
    // Collection" ~504 UI, which the old 15.5 estimate sized too narrow for the 510 UI title label). Flavour (15.2) and
    // hint (14.2) estimates already exceed their measured widths (<= 15.05 and <= 13.71 UI/char).
    private static int CardWidth(ProphecyData prophecy)
    {
        int nativeMax = 0;
        int ourMax = 0;

        void Add(string line, double nativePerChar, double ourPerChar)
        {
            nativeMax = Math.Max(nativeMax, (int)Math.Round(line.Length * nativePerChar));
            ourMax = Math.Max(ourMax, (int)Math.Round(line.Length * ourPerChar));
        }

        Add(prophecy.Name.ToUpperInvariant(), 15.5, 18.5);
        foreach (var line in prophecy.Flavour)
        {
            Add(line, 13.6, 15.2);
        }
        foreach (var line in prophecy.Prediction)
        {
            Add(line, 15.0, 16.2);
        }
        foreach (var line in prophecy.Hint)
        {
            Add(line, 13.6, 14.2);
        }

        return Math.Max(ourMax + 14, nativeMax + 20);
    }
    // Virtual .ui path token: roster ids are alphanumeric, the old four use hyphens; keep the name filesystem/UI-safe.
    private static string SafeUiPathToken(string value)
    {
        var sb = new System.Text.StringBuilder(value.Length);
        foreach (char ch in value)
        {
            sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
        }

        return sb.Length > 0 ? sb.ToString() : "prophecy";
    }

    private void EnsureProphecyCard(IUiControl popup, int width, int height, ProphecyData prophecy, uint itemId)
    {
        try
        {
            if (width < 160 || height < 120)
            {
                _ctx?.Logger.Warn("prophecy-client: card bad size " + width + "x" + height);
                return;
            }

            string key = prophecy.Id + "|" + width + "x" + height;
            if (!_cardUiPaths.TryGetValue(key, out var path))
            {
                path = "Metadata/UI/Mods/prophecy/ProphecyCard_" + SafeUiPathToken(prophecy.Id) + "_" + width + "x" + height + ".ui";
                var registration = _ctx!.Game.Files.RegisterVirtualTextFile(path, BuildProphecyCardUi(width, height, prophecy), 300);
                _cardUiRegistrations.Add(registration);
                _cardUiPaths[key] = path;
            }

            nint handle = popup.NativeHandle;
            if (_prophecyCards.TryGetValue(handle, out var existing))
            {
                // Never reuse a card left by an earlier build. The game can rebuild a cached popup in place (same control,
                // same handle) after the inventory or items change - e.g. when a new sealed prophecy is added - and that
                // rebuild drops the card overlay attached to the popup while the window object still reports open. A
                // rebuild for the same prophecy therefore used to "reuse" a detached card and show the bare native
                // tooltip for the older sealed items; a fresh window created into the control of this build always shows.
                // The old item's id leaves the carded set: if its popup is reused for another item it has to be rebuilt.
                try { _ui!.CloseWindow(existing.Id); } catch { }
                _prophecyCards.Remove(handle);
                if (existing.ItemId != itemId) _cardedItemIds.Remove(existing.ItemId);
            }

            string id = "testtab_prophecy_card_" + (++_headerWindowSeq);
            var window = _ui!.CreateWindowInto(popup, path, id);
            window.SetPosition(0f, 0f);
            window.Visible = true;
            _prophecyCards[handle] = new ProphecyCardState { Window = window, Id = id, Width = width, Height = height, Key = key, ItemId = itemId };
            _cardedItemIds.Add(itemId);
            _ctx?.Logger.Info(
                "prophecy-client: card attached popup=0x" + handle.ToString("X") +
                " popupRect=" + RectStr(popup.Rect) + " card=" + width + "x" + height +
                " prophecy=" + prophecy.Id +
                " winNative=0x" + window.NativeHandle.ToString("X"));
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: card attach failed: " + ex.GetType().Name + ": " + ex.Message);
        }
    }

    private void CloseProphecyCardFor(nint popupHandle)
    {
        if (_prophecyCards.TryGetValue(popupHandle, out var state))
        {
            try { _ui?.CloseWindow(state.Id); } catch { }
            _prophecyCards.Remove(popupHandle);
            _cardedItemIds.Remove(state.ItemId);
        }
    }

    private void CloseAllProphecyCards()
    {
        ClearProphecySearchHits();
        foreach (var state in _prophecyCards.Values)
        {
            try { _ui?.CloseWindow(state.Id); } catch { }
        }

        _prophecyCards.Clear();
        _cardedItemIds.Clear();
        foreach (var registration in _cardUiRegistrations)
        {
            try { registration.Dispose(); } catch { }
        }

        _cardUiRegistrations.Clear();
        _cardUiPaths.Clear();
    }
    private static string BuildProphecyCardUi(int width, int height, ProphecyData prophecy)
    {
        const int bandH = 58;
        const int side = 52;
        const int pitch = 32;
        int midW = Math.Max(10, width - side * 2);
        int rightX = Math.Max(side + midW, width - side);
        int titleY = 5;
        int titleH = bandH - 10;
        int sepX = 28;
        int sepW = Math.Max(40, width - 56);
        // 2026-12-17: every text label is centred and made WIDER than the card (+100 UI each side, starting left of it),
        // so the UI's own label auto-wrap never triggers on a line we laid out: a single-line text is drawn on one line
        // at the label's centre = the card's centre. The labels used to be width-8 wide: the longest prediction line
        // ("You will track down a powerful Galvanic", 39 chars) rendered a few UI wider than that 614 UI box, so the
        // label wrapped it into "YOU WILL TRACK DOWN A POWERFUL" / "GALVANIC" inside a 26 UI high box - the two lines
        // were then centred on the box (28 px apart) and spilled up onto the purple separator and down onto the next
        // prediction label ("RIBBON IN A MAP WHO WILL DROP A UNIQUE"), which overlapped "GALVANIC". The same could
        // happen to any 39-40 char prediction line and to long titles ("The Fortune Teller's Collection": 31 chars,
        // ~504 UI in a 510 UI title box). Now the line breaks are only the ones WrapCardText chose, and CardWidth keeps
        // the rendered text inside the card. Label height stays 26 UI: a single line is centred on it.
        int fullW = Math.Max(40, width + 200);
        int fullX = (width - fullW) / 2;

        const string gold = "rgb( 188, 146, 102 )";
        const string white = "rgb( 213, 211, 207 )";
        const string grey = "rgb( 136, 130, 126 )";

        int nF = prophecy.Flavour.Length;
        int nP = prophecy.Prediction.Length;
        int yGold = 86;
        int sep1 = yGold + (nF - 1) * pitch + 22;
        int yWhite = sep1 + 23;
        int sep2 = yWhite + (nP - 1) * pitch + 24;
        int yHint = sep2 + 25;

        var sb = new System.Text.StringBuilder();
        sb.Append("// Prophecy card: 2.3.0 header band + centred body + purple separators, drawn inside the native ItemPopup.\n");
        sb.Append("<DEFINITIONS>\n\n");
        sb.Append("begin Frame\n");
        sb.Append("\tid = prophecy_card_root;\n");
        sb.Append("\tsize = ").Append(width).Append(", ").Append(height).Append(";\n");
        sb.Append("\tvisible = true;\n");
        sb.Append("\tmouse_enabled = false;\n");
        sb.Append("\tbackground_colour = argb( 255, 10, 8, 12 );\n\n");

        sb.Append("\tbegin Frame\n");
        sb.Append("\t\tid = header_left;\n\t\tlocation = 0, 0;\n");
        sb.Append("\t\tsize = ").Append(side).Append(", ").Append(bandH).Append(";\n");
        sb.Append("\t\tbackground = \"Art/2DArt/UIImages/InGame/ItemsHeaderProphecyLeft\", stretch;\n");
        sb.Append("\t\tmouse_enabled = false;\n\tend\n\n");
        sb.Append("\tbegin Frame\n");
        sb.Append("\t\tid = header_mid;\n\t\tlocation = ").Append(side).Append(", 0;\n");
        sb.Append("\t\tsize = ").Append(midW).Append(", ").Append(bandH).Append(";\n");
        sb.Append("\t\tbackground = \"Art/2DArt/UIImages/InGame/ItemsHeaderProphecyMiddle\", stretch;\n");
        sb.Append("\t\tmouse_enabled = false;\n\tend\n\n");
        sb.Append("\tbegin Frame\n");
        sb.Append("\t\tid = header_right;\n\t\tlocation = ").Append(rightX).Append(", 0;\n");
        sb.Append("\t\tsize = ").Append(side).Append(", ").Append(bandH).Append(";\n");
        sb.Append("\t\tbackground = \"Art/2DArt/UIImages/InGame/ItemsHeaderProphecyRight\", stretch;\n");
        sb.Append("\t\tmouse_enabled = false;\n\tend\n\n");

        AppendLabel(sb, "card_title", fullX, titleY, fullW, titleH, "Fonts.LargeSC", "rgb( 190, 150, 236 )", prophecy.Name.ToUpperInvariant(), fontSize: 36);

        int y = yGold;
        for (int i = 0; i < nF; i++)
        {
            AppendLabel(sb, "card_f" + i, fullX, y - 13, fullW, 26, "Fonts.SmallSC", gold, prophecy.Flavour[i], italic: true, fontSize: 34);
            y += pitch;
        }

        AppendSeparator(sb, "card_sep1", sepX, sep1 - 6, sepW, 13);

        y = yWhite;
        for (int i = 0; i < nP; i++)
        {
            AppendLabel(sb, "card_p" + i, fullX, y - 13, fullW, 26, "Fonts.NormalSC", white, prophecy.Prediction[i], fontSize: 36);
            y += pitch;
        }

        AppendSeparator(sb, "card_sep2", sepX, sep2 - 6, sepW, 13);

        y = yHint;
        for (int i = 0; i < prophecy.Hint.Length; i++)
        {
            AppendLabel(sb, "card_h" + i, fullX, y - 13, fullW, 26, "Fonts.SmallSC", grey, prophecy.Hint[i], italic: true, fontSize: 34);
            y += pitch;
        }

        sb.Append("end\n");
        return sb.ToString();
    }

    private static void AppendLabel(System.Text.StringBuilder sb, string id, int x, int y, int w, int h, string font, string colour, string text, bool italic = false, int fontSize = 0, bool visible = true)
    {
        sb.Append("\tbegin Label\n");
        sb.Append("\t\tid = ").Append(id).Append(";\n");
        sb.Append("\t\tlocation = ").Append(x).Append(", ").Append(y).Append(";\n");
        sb.Append("\t\tsize = ").Append(w).Append(", ").Append(h).Append(";\n");
        sb.Append("\t\tauto_size = false;\n");
        sb.Append("\t\ttext_align = MiddleCentre;\n");
        sb.Append("\t\tfont = ").Append(font).Append(";\n");
        if (fontSize > 0)
        {
            sb.Append("\t\tfont_size = ").Append(fontSize).Append(";\n");
        }
        if (italic)
        {
            sb.Append("\t\tfont_italic = true;\n");
        }
        sb.Append("\t\tforeground_colour = ").Append(colour).Append(";\n");
        sb.Append("\t\ttext = \"").Append(text).Append("\";\n");
        if (!visible)
        {
            sb.Append("\t\tvisible = false;\n");
        }
        sb.Append("\tend\n\n");
    }
    private static void AppendSeparator(System.Text.StringBuilder sb, string id, int x, int y, int w, int h)
    {
        sb.Append("\tbegin Frame\n");
        sb.Append("\t\tid = ").Append(id).Append(";\n");
        sb.Append("\t\tlocation = ").Append(x).Append(", ").Append(y).Append(";\n");
        sb.Append("\t\tsize = ").Append(w).Append(", ").Append(h).Append(";\n");
        sb.Append("\t\tbackground = \"Art/2DArt/UIImages/InGame/ItemsSeparatorProphecy\", stretch;\n");
        sb.Append("\t\tmouse_enabled = false;\n");
        sb.Append("\tend\n\n");
    }

    private void DumpGeometry(IUiControl popup, string tag)
    {
        try
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("prophecy-client: geom ").Append(tag).Append(" popup=").Append(RectStr(popup.Rect));
            void Walk(IUiControl c, int depth)
            {
                if (depth > 3)
                {
                    return;
                }

                foreach (var ch in c.Children)
                {
                    sb.Append(" | ").Append(ch.ControlType).Append('#').Append(ch.Id).Append(' ').Append(RectStr(ch.Rect));
                    var t = (ch.Text ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
                    if (t.Length > 0)
                    {
                        sb.Append(" \"").Append(t.Length > 30 ? t.Substring(0, 30) : t).Append('"');
                    }

                    Walk(ch, depth + 1);
                }
            }

            Walk(popup, 1);
            _ctx?.Logger.Info(sb.ToString());
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: geom dump failed: " + ex.Message);
        }
    }

    private static string RectStr(UiRect r) =>
        "(" + r.X.ToString("0") + "," + r.Y.ToString("0") + " " + r.Width.ToString("0") + "x" + r.Height.ToString("0") + ")";

    private TooltipSection[] BuildProphecyLines()
    {
        var prophecy = _currentProphecy ?? Prophecies[1];
        const string gold = "rgb(188, 146, 102)";
        const string white = "rgb(213, 211, 207)";
        const string grey = "rgb(136, 130, 126)";

        return new[]
        {
            new TooltipSection(prophecy.Flavour.Select(line => new TooltipLine(line, gold, Centered: true)).ToArray(), PrependSeparator: false),
            new TooltipSection(prophecy.Prediction.Select(line => new TooltipLine(line, white, Centered: true)).ToArray(), PrependSeparator: true),
            new TooltipSection(prophecy.Hint.Select(line => new TooltipLine(line, grey, Centered: true)).ToArray(), PrependSeparator: true),
        };
    }
    private static bool IsProphecyItem(string? path)
    {
        return string.Equals(path, "Metadata/Items/Currency/CurrencyItemisedProphecy", StringComparison.OrdinalIgnoreCase)
            || (path ?? string.Empty).StartsWith("Metadata/Items/Currency/Mods/prophecy/", StringComparison.OrdinalIgnoreCase);
    }

    private void WarnHud(string what, Exception ex)
    {
        long now = Environment.TickCount64;
        if (now - _hudWarnAt < 3000)
        {
            return;
        }
        _hudWarnAt = now;
        try { _ctx?.Logger.Warn("prophecy-client: " + what + ": " + ex.Message); } catch { }
    }

    private static string ShortText(string? text, int max)
    {
        text ??= "";
        return text.Length <= max ? text : text[..max];
    }

    // ---- Stash search by prophecy name / prediction / flavour ----------------------------------------------
    // The live catalogue (data/mods/prophecy/prophecies.json) holds all 173 prophecies by mark; the embedded
    // Prophecies[] array is only the old 4 fallback. Build one lowercase search text per mark from the catalogue:
    // id (hyphens -> spaces) + name + raw prediction + raw flavour. Every query word must occur in it.
    private string?[] SearchCorpus()
    {
        var corpus = _searchCorpus;
        if (corpus != null)
        {
            return corpus;
        }
        ReadProphecyCatalog();
        var arr = new string?[256];
        foreach (var kv in _catalogByMark)
        {
            int mark = kv.Key;
            if (mark < 1 || mark >= arr.Length)
            {
                continue;
            }
            var e = kv.Value;
            if (e.Name.Length == 0 && e.Prediction.Length == 0 && e.Id.Length == 0)
            {
                continue;
            }
            var sb = new System.Text.StringBuilder(320);
            sb.Append(e.Id.Replace('-', ' ')).Append(' ').Append(e.Name).Append(' ').Append(e.Prediction).Append(' ').Append(e.Flavour);
            arr[mark] = sb.ToString().ToLowerInvariant();
        }
        for (int i = 0; i < Prophecies.Length && i + 1 < arr.Length; i++)
        {
            if (arr[i + 1] != null)
            {
                continue;
            }
            var p = Prophecies[i];
            var sb = new System.Text.StringBuilder(256);
            sb.Append(p.Id.Replace('-', ' ')).Append(' ').Append(p.Name).Append(' ').Append(string.Join(" ", p.Prediction)).Append(' ').Append(string.Join(" ", p.Flavour));
            arr[i + 1] = sb.ToString().ToLowerInvariant();
        }
        _searchCorpus = arr;
        return arr;
    }

    private IUiControl? FindStashSearchBox(IUiControl panel, List<IUiControl> boxes)
    {
        int budget = 3500;
        void Walk(IUiControl node, int depth)
        {
            if (budget-- <= 0 || depth > 26)
            {
                return;
            }
            try
            {
                foreach (var ch in node.Children)
                {
                    if (budget-- <= 0)
                    {
                        return;
                    }
                    bool isBox = string.Equals(ch.ControlType, "TextBox", StringComparison.OrdinalIgnoreCase);
                    if (isBox && ch.Visible)
                    {
                        boxes.Add(ch);
                    }
                    Walk(ch, depth + 1);
                }
            }
            catch { }
        }
        Walk(panel, 0);
        if (!_searchBoxDiagLogged)
        {
            _searchBoxDiagLogged = true;
            _ctx?.Logger.Info($"prophecy-client: search diag: stashPanel={RectStr(panel.Rect)} textBoxes={boxes.Count}");
            foreach (var b in boxes)
            {
                try
                {
                    var r = b.Rect;
                    _ctx?.Logger.Info($"prophecy-client: search diag: TextBox id='{b.Id}' text='{ShortText(b.Text, 44)}' rect=({r.X:0},{r.Y:0} {r.Width:0}x{r.Height:0}) vis={b.Visible}");
                }
                catch { }
            }
        }
        IUiControl? best = null;
        float bestY = float.MinValue;
        foreach (var b in boxes)
        {
            try
            {
                var r = b.Rect;
                if (r.Width < 80f || r.Height < 10f)
                {
                    continue;
                }
                if (r.Y > bestY)
                {
                    bestY = r.Y;
                    best = b;
                }
            }
            catch { }
        }
        return best;
    }

    private void StopProphecySearchOverlay()
    {
        if (_searchRenderer != null)
        {
            try { _searchRenderer.Dispose(); } catch { }
            _searchRenderer = null;
        }
    }

    private void ClearProphecySearchHits()
    {
        _searchHits = Array.Empty<SearchHighlight>();
        _searchMatchTotal = 0;
        _searchQuerySeen = "";
        StopProphecySearchOverlay();
    }

    private void EnsureProphecySearchRenderer()
    {
        if (_searchRenderer != null || _ctx == null)
        {
            return;
        }
        try
        {
            _searchRenderer = _ctx.Game.Overlay.RegisterRenderer("prophecy.prophecy-search", OnProphecySearchOverlayDraw, 0, drawWhenHidden: true);
            if (_searchRenderer != null)
            {
                _ctx.Logger.Info("prophecy-client: search overlay renderer registered");
            }
        }
        catch (Exception ex)
        {
            _searchRenderer = null;
            try { _ctx.Logger.Warn("prophecy-client: search overlay renderer registration failed: " + ex.Message); } catch { }
        }
    }

    private void UpdateProphecySearch(float delta)
    {
        if (_ctx == null || _screens == null || _ui == null || _unloaded)
        {
            StopProphecySearchOverlay();
            return;
        }
        if (!_screens.IsInGame || !_screens.IsPanelOpen(GamePanel.Stash))
        {
            if (_searchStashWasOpen)
            {
                _searchDiagLogged = false;
                _searchBoxDiagLogged = false;
                _searchGeomLogged = false;
            }
            _searchStashWasOpen = false;
            _searchSealedInTab = 0;
            ClearProphecySearchHits();
            return;
        }
        _searchStashWasOpen = true;
        _searchPollAt -= delta;
        if (_searchPollAt > 0f)
        {
            return;
        }
        _searchPollAt = 0.12f;

        var panel = _screens.GetPanelControl(GamePanel.Stash);
        if (panel == null)
        {
            ClearProphecySearchHits();
            StopProphecySearchOverlay();
            return;
        }
        var boxes = new List<IUiControl>();
        var box = FindStashSearchBox(panel, boxes);
        string raw = "";
        if (box != null)
        {
            try
            {
                raw = (box.Text ?? "").Trim();
                var br = box.Rect;
                if (br.Width > 1f)
                {
                    _searchBoxRect = br;
                    _searchBoxRectValid = true;
                }
            }
            catch { }
        }
        if (raw.Equals("Type keywords here...", StringComparison.OrdinalIgnoreCase) || raw.Equals("Highlight Items", StringComparison.OrdinalIgnoreCase))
        {
            raw = "";
        }

        var tab = _screens.ActiveStashTab;
        uint invId = tab != null ? (uint)(2048 + Math.Max(0, tab.Index)) : 0u;
        InventorySnapshot? inv = null;
        if (invId != 0)
        {
            try { inv = _ctx.Game.Inventory.GetInventory(invId); } catch { }
        }
        if (inv == null && tab != null && tab.Id != 0)
        {
            try { inv = _ctx.Game.Inventory.GetInventory(tab.Id); } catch { }
        }
        if (!_searchDiagLogged)
        {
            _searchDiagLogged = true;
            string tabStr = tab == null ? "<null>" : $"index={tab.Index} id={tab.Id} name='{tab.Name}' type={tab.Type} guild={tab.IsGuild}";
            string invStr = inv == null ? "<null>" : $"{inv.Width}x{inv.Height} items={inv.Items.Count}";
            _ctx.Logger.Info($"prophecy-client: search diag: tab={tabStr} invId={invId} inv={invStr}");
        }
        if (inv == null)
        {
            _searchSealedInTab = 0;
            ClearProphecySearchHits();
            StopProphecySearchOverlay();
            return;
        }

        // Geometry (UI units): prefer the hovered item's own InventoryItemView rect (exact cell size and origin), else
        // use the standard stash grid area: (25,199) 936x936 UI, which held for the 24x24 Quad tab (39 UI cells).
        try
        {
            var hov = _ctx.Game.Hover.HoveredItem;
            if (hov != null && hov.InventoryId == invId && hov.ControlHandle != 0 && hov.Width > 0 && hov.Height > 0)
            {
                var hv = _ui.WrapControl(hov.ControlHandle);
                if (hv != null)
                {
                    var hr = hv.Rect;
                    if (hr.Width > 1f && hr.Height > 1f)
                    {
                        float cw = hr.Width / hov.Width;
                        float ch = hr.Height / hov.Height;
                        if (cw > 4f && ch > 4f)
                        {
                            _stashGeomW = cw;
                            _stashGeomH = ch;
                            _stashGeomX = hr.X - hov.GridX * cw;
                            _stashGeomY = hr.Y - hov.GridY * ch;
                            _stashGeomInv = invId;
                            _stashGeomValid = true;
                        }
                    }
                }
            }
        }
        catch { }
        if (!_stashGeomValid || _stashGeomInv != invId)
        {
            if (inv.Width > 0 && inv.Height > 0)
            {
                _stashGeomW = StashGridExtent / inv.Width;
                _stashGeomH = StashGridExtent / inv.Height;
                _stashGeomX = StashGridOriginX;
                _stashGeomY = StashGridOriginY;
                _stashGeomInv = invId;
                _stashGeomValid = true;
            }
        }

        string q = raw.ToLowerInvariant();
        if (q.Length > 96)
        {
            q = q[..96];
        }
        var words = q.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var corpus = SearchCorpus();
        var hits = new List<SearchHighlight>();
        int sealedCount = 0, withHandle = 0, wrapOk = 0, noRect = 0;
        foreach (var it in inv.Items)
        {
            if (it == null || !IsProphecyItem(it.MetadataPath))
            {
                continue;
            }
            int mark = ReadSealedMark(it);
            if (mark < 1 || mark >= corpus.Length || corpus[mark] == null)
            {
                continue;
            }
            sealedCount++;
            if (it.ControlHandle != 0)
            {
                withHandle++;
            }
            if (words.Length == 0)
            {
                continue;
            }
            string hay = corpus[mark]!;
            bool match = true;
            foreach (var w in words)
            {
                if (hay.IndexOf(w, StringComparison.Ordinal) < 0)
                {
                    match = false;
                    break;
                }
            }
            if (!match)
            {
                continue;
            }
            UiRect rect = default;
            bool haveRect = false;
            if (it.ControlHandle != 0)
            {
                try
                {
                    var v = _ui.WrapControl(it.ControlHandle);
                    if (v != null)
                    {
                        wrapOk++;
                        var rr = v.Rect;
                        if (rr.Width > 1f && rr.Height > 1f)
                        {
                            rect = rr;
                            haveRect = true;
                        }
                    }
                }
                catch { }
            }
            if (!haveRect && _stashGeomValid && _stashGeomInv == invId)
            {
                rect = new UiRect(_stashGeomX + it.GridX * _stashGeomW, _stashGeomY + it.GridY * _stashGeomH, _stashGeomW, _stashGeomH);
                haveRect = rect.Width > 1f && rect.Height > 1f;
            }
            if (!haveRect)
            {
                noRect++;
                continue;
            }
            hits.Add(new SearchHighlight { Rect = rect, Mark = mark });
        }
        hits.Sort((a, b) =>
        {
            int cy = a.Rect.Y.CompareTo(b.Rect.Y);
            return cy != 0 ? cy : a.Rect.X.CompareTo(b.Rect.X);
        });
        _searchSealedInTab = sealedCount;
        if (!_searchGeomLogged && sealedCount > 0)
        {
            _searchGeomLogged = true;
            _ctx.Logger.Info($"prophecy-client: search geom: inv={inv.Width}x{inv.Height} sealed={sealedCount} withControlHandle={withHandle} wrapOk={wrapOk} origin=({_stashGeomX:0},{_stashGeomY:0}) cell={_stashGeomW:0}x{_stashGeomH:0} valid={_stashGeomValid}");
        }
        bool changed = q != _searchQuerySeen || hits.Count != _searchMatchTotal || sealedCount != _searchSealedSeen;
        _searchSealedSeen = sealedCount;
        _searchQuerySeen = q;
        _searchMatchTotal = hits.Count;
        _searchHits = hits;
        if (changed && (q.Length > 0 || hits.Count > 0))
        {
            try
            {
                string marks = hits.Count > 0 ? string.Join(",", hits.ConvertAll(h => h.Mark)) : "";
                if (marks.Length > 160)
                {
                    marks = marks[..160] + "...";
                }
                _ctx.Logger.Info($"prophecy-client: search q='{ShortText(q, 60)}' matches={hits.Count} noRect={noRect} sealed={sealedCount} marks=[{marks}]");
            }
            catch { }
        }
        if ((sealedCount > 0 && _searchBoxRectValid) || hits.Count > 0)
        {
            EnsureProphecySearchRenderer();
        }
        else
        {
            StopProphecySearchOverlay();
        }
    }

    private void OnProphecySearchOverlayDraw(IOverlayDraw draw)
    {
        if (_unloaded || _ctx == null)
        {
            return;
        }
        var hits = _searchHits;
        if (hits.Count == 0 && (_searchSealedInTab == 0 || !_searchBoxRectValid))
        {
            return;
        }
        try
        {
            if (_screens == null || !_screens.IsInGame || !_screens.IsPanelOpen(GamePanel.Stash))
            {
                return;
            }
            const uint border = 0xFF3CA8FFu; // packed ABGR: A=FF B=3C G=A8 R=FF (warm orange/gold)
            const uint fill = 0x303CA8FFu;
            const uint textCol = 0xFF5ADCFFu; // packed ABGR gold-yellow
            draw.BeginScreenDraw(OverlayDrawLayer.Foreground);
            foreach (var h in hits)
            {
                var r = h.Rect;
                float x0 = r.X * ScreenPxPerUi + 1.5f;
                float y0 = r.Y * ScreenPxPerUi + 1.5f;
                float x1 = (r.X + r.Width) * ScreenPxPerUi - 1.5f;
                float y1 = (r.Y + r.Height) * ScreenPxPerUi - 1.5f;
                if (x1 - x0 < 4f || y1 - y0 < 4f)
                {
                    continue;
                }
                draw.DrawRect(x0, y0, x1, y1, fill, true, 0f, 3f);
                draw.DrawRect(x0, y0, x1, y1, border, false, 2.6f, 3f);
            }
            if (_searchBoxRectValid)
            {
                var br = _searchBoxRect;
                float tx = br.X * ScreenPxPerUi + 2f;
                float ty = br.Y * ScreenPxPerUi - 18f;
                string msg;
                if (_searchQuerySeen.Length == 0)
                {
                    msg = "Prophecy search: name or action words (wind, strongbox, unique)";
                }
                else if (_searchMatchTotal == 0)
                {
                    msg = $"Prophecy search: no matches for '{ShortText(_searchQuerySeen, 36)}'";
                }
                else
                {
                    msg = $"Prophecy matches: {_searchMatchTotal}";
                }
                draw.DrawText(tx, ty, textCol, msg, 1.0f);
            }
            draw.EndScreenDraw();
        }
        catch (Exception ex)
        {
            if (!_searchRendererWarned)
            {
                _searchRendererWarned = true;
                try { _ctx.Logger.Warn("prophecy-client: search overlay draw failed: " + ex.Message); } catch { }
            }
        }
    }

    private void OnHoverChanged(HoverChangedEventArgs e)
    {
        try
        {
            // The card is attached inside the native popup build (same frame), and stays attached to the game's cached
            // popup. Only when a prophecy item's popup has no card yet (e.g. the popup was built before the mod loaded
            // or before a hot reload, and the game reuses it without rebuilding) ask for one rebuild.
            var item = e.Item;
            if (item != null && IsProphecyItem(item.MetadataPath) && !_cardedItemIds.Contains(item.ItemId))
            {
                try { _ctx?.Game.Tooltips.InvalidateHoveredItemTooltip(); } catch { }
            }

            // The old top-level test card stays hidden.
            HideProphecyCard();
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: hover handler failed: " + ex.Message);
        }
    }

    private void ShowProphecyCard(HoveredItemInfo item)
    {
        if (_ui == null || _ctx == null)
        {
            return;
        }

        if (_prophecyCardWindow == null || !_prophecyCardWindow.IsOpen)
        {
            _prophecyCardWindow = _ui.Load(ProphecyCardVirtualPath, "testtab_prophecy_card");
            _ctx.Logger.Info("prophecy-client: prophecy card window loaded native=0x" + _prophecyCardWindow.NativeHandle.ToString("X"));
        }

        var card = _prophecyCardWindow;
        SetCardText(card, "card_title", "A Firm Foothold");
        SetCardText(card, "card_f1", "Water slicks the stone, a misstep");
        SetCardText(card, "card_f2", "chills the bone, the living pools");
        SetCardText(card, "card_f3", "hold the cure.");
        SetCardText(card, "card_p1", "You will track down a powerful");
        SetCardText(card, "card_p2", "Seething Brine who will drop");
        SetCardText(card, "card_p3", "a unique item when slain.");
        SetCardText(card, "card_h1", "Right-click to add this prophecy.");
        SetCardText(card, "card_h2", "");

        var (mx, my) = _ctx.Game.Input.MousePosition;
        const float scale = 1600f / 1920f;
        float x = mx * scale - 260f;
        float y = my * scale - 270f - 24f;
        if (y < 10f)
        {
            y = my * scale + 24f;
        }

        x = Math.Clamp(x, 8f, 1600f - 528f);
        y = Math.Clamp(y, 8f, 900f - 280f);
        card.MoveTo(x, y);
        card.Visible = true;
        _ctx.Logger.Info("prophecy-client: prophecy card shown at (" + x + "," + y + ") item=" + item.MetadataPath + " id=" + item.ItemId);
    }

    private void HideProphecyCard()
    {
        if (_prophecyCardWindow != null && _prophecyCardWindow.IsOpen)
        {
            _prophecyCardWindow.Visible = false;
        }
    }

    private void SetCardText(IUiControl card, string id, string value)
    {
        try
        {
            var label = FindById(card, id, 0);
            if (label != null)
            {
                label.Text = value;
            }
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: card label " + id + " failed: " + ex.Message);
        }
    }

    private static IUiControl? FindLabel(IUiControl node, Func<IUiControl, bool> match, int depth)
    {
        if (depth > 4)
        {
            return null;
        }

        foreach (var child in node.Children)
        {
            if (string.Equals(child.ControlType, "Label", StringComparison.OrdinalIgnoreCase) && match(child))
            {
                return child;
            }
        }

        foreach (var child in node.Children)
        {
            var found = FindLabel(child, match, depth + 1);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private static IUiControl? FindDescriptionLabel(IUiControl node, int depth)
    {
        if (depth > 4)
        {
            return null;
        }

        foreach (var child in node.Children)
        {
            if (string.Equals(child.ControlType, "Label", StringComparison.OrdinalIgnoreCase))
            {
                var value = child.Text ?? string.Empty;
                if (value.StartsWith("<augmented>", StringComparison.OrdinalIgnoreCase) ||
                    value.Contains("augmented>{"))
                {
                    return child;
                }
            }
        }

        foreach (var child in node.Children)
        {
            var found = FindDescriptionLabel(child, depth + 1);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private void DumpPopup(IUiControl node, int depth, ref int budget)
    {
        if (budget <= 0 || depth > 5)
        {
            return;
        }

        budget--;
        try
        {
            var r = node.Rect;
            var text = (node.Text ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
            if (text.Length > 90)
            {
                text = text.Substring(0, 90) + "...";
            }

            _ctx?.Logger.Info(
                "prophecy-client: popup[" + depth + "] type=" + node.ControlType + " id=" + node.Id +
                " native=0x" + node.NativeHandle.ToString("X") +
                " rect=(" + r.X + "," + r.Y + "," + r.Width + "," + r.Height + ")" +
                " visible=" + node.Visible + " children=" + node.Children.Count + " text=" + text);

            foreach (var child in node.Children)
            {
                DumpPopup(child, depth + 1, ref budget);
            }
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: popup dump node failed: " + ex.Message);
        }
    }

    private static IUiControl? FindLabelWithText(IUiControl node, string text, int depth)
    {
        if (depth > 3)
        {
            return null;
        }

        foreach (var child in node.Children)
        {
            if (string.Equals(child.ControlType, "Label", StringComparison.OrdinalIgnoreCase) &&
                string.Equals((child.Text ?? string.Empty).Trim(), text, StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }

            var found = FindLabelWithText(child, text, depth + 1);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private void EnsureTabHeaderVisible(IUiControl tabContainer, string reason)
    {
        if (_ctx == null)
        {
            return;
        }

        try
        {
            var buttons = FindById(tabContainer, "buttons_container", 0);
            if (buttons == null)
            {
                _ctx.Logger.Warn($"prophecy-client: [{reason}] no buttons_container in the tab container");
                return;
            }

            IUiControl? caption = null;
            foreach (var button in buttons.Children)
            {
                caption = FindLabelWithText(button, TabTitle, 0);
                if (caption != null)
                {
                    break;
                }
            }

            if (caption == null)
            {
                _ctx.Logger.Warn($"prophecy-client: [{reason}] no '{TabTitle}' caption among {buttons.Children.Count} tab buttons");
                return;
            }

            var chain = new System.Collections.Generic.List<IUiControl>();
            IUiControl? cur = caption;
            for (int level = 0; level < 3 && cur != null; level++)
            {
                try
                {
                    cur.Visible = true;
                }
                catch (Exception ex)
                {
                    _ctx.Logger.Warn($"prophecy-client: [{reason}] visible(level {level}) failed: {ex.Message}");
                }

                chain.Add(cur);
                cur = cur.Parent;
            }

            // The native add leaves the new tab button at a stale position, so it overlaps the
            // stock "Challenges" tab. Move it right of every visible tab and re-layout the row.
            try
            {
                buttons.UpdateLayout();
                IUiControl? headerControl = chain.Count >= 3 ? chain[2] : chain[1];
                if (headerControl != null)
                {
                    float rightEdge = 0f;
                    var ownRect = headerControl.Rect;
                    foreach (var sibling in buttons.Children)
                    {
                        if (sibling.NativeHandle == headerControl.NativeHandle || !sibling.Visible)
                        {
                            continue;
                        }

                        if (string.Equals(sibling.ControlType, "Frame", StringComparison.OrdinalIgnoreCase))
                        {
                            continue; // fade_bar
                        }

                        var sr = sibling.Rect;
                        if (sr.Width <= 1f || sr.Width > 2000f)
                        {
                            continue;
                        }

                        rightEdge = MathF.Max(rightEdge, sr.X + sr.Width);
                    }

                    if (rightEdge > 0f)
                    {
                        bool moved = headerControl.MoveTo(rightEdge + 6f, ownRect.Y);
                        var nr = headerControl.Rect;
                        _ctx.Logger.Info(
                            $"prophecy-client: [{reason}] tab header moved={moved} from x={ownRect.X:F1} to x={nr.X:F1} " +
                            $"(row right edge was {rightEdge:F1}, width={nr.Width:F1})");
                    }
                }
            }
            catch (Exception ex)
            {
                _ctx.Logger.Warn($"prophecy-client: [{reason}] tab header reposition failed: {ex.Message}");
            }

            var pr = buttons.Rect;
            _ctx.Logger.Info(
                $"prophecy-client: [{reason}] tab header found: rowRect=({pr.X},{pr.Y},{pr.Width},{pr.Height}) visible={buttons.Visible}");
            for (int i = 0; i < chain.Count; i++)
            {
                var n = chain[i];
                var r = n.Rect;
                _ctx.Logger.Info(
                    $"prophecy-client: [{reason}]   header[{i}] type={n.ControlType} id='{n.Id}' native=0x{n.NativeHandle:X} " +
                    $"rect=({r.X},{r.Y},{r.Width},{r.Height}) visible={n.Visible}");
            }
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn($"prophecy-client: [{reason}] tab header check failed: {ex.Message}");
        }
    }

    private static IUiControl? FindById(IUiControl node, string id, int depth)
    {
        if (depth > 6)
        {
            return null;
        }

        foreach (var child in node.Children)
        {
            if (string.Equals(child.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }

            var found = FindById(child, id, depth + 1);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private static IUiControl? FirstOfType(IUiControl node, string type, int depth)
    {
        if (depth > 6)
        {
            return null;
        }

        foreach (var child in node.Children)
        {
            if (string.Equals(child.ControlType, type, StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }

            var found = FirstOfType(child, type, depth + 1);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private static IUiControl? FindPageWithContent(IUiControl tabContainer)
    {
        var pages = FindById(tabContainer, "pages_container", 0);
        if (pages == null)
        {
            return null;
        }

        foreach (var page in pages.Children)
        {
            if (FindById(page, "prophecy_board_root", 0) != null || FindById(page, "testtab_text", 0) != null || FindById(page, "testtab_label", 0) != null)
            {
                return page;
            }
        }

        return null;
    }

    private static IUiControl? FindLastPage(IUiControl tabContainer)
    {
        var pages = FindById(tabContainer, "pages_container", 0);
        if (pages == null)
        {
            return null;
        }

        IUiControl? last = null;
        foreach (var page in pages.Children)
        {
            last = page;
        }

        return last;
    }

    /// <summary>Copies the properties of a visible stock label (font, colour, alignment) onto ours.</summary>
    private void CopyLabelStyle(IUiControl target)
    {
        if (_screens == null || _ctx == null)
        {
            return;
        }

        try
        {
            var panel = _screens.GetPanelControl(GamePanel.LeftSide);
            var stock = panel == null ? null : (FindById(panel, "label_title", 0) ?? FirstOfType(panel, "Label", 0));
            if (stock == null)
            {
                _ctx.Logger.Warn("prophecy-client: no stock label to copy style from");
                return;
            }

            int copied = 0;
            foreach (var kv in stock.Properties)
            {
                if (string.Equals(kv.Key, "text", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                try
                {
                    target.SetProperty(kv.Key, kv.Value);
                    copied++;
                }
                catch
                {
                    // ignore one property
                }
            }

            _ctx.Logger.Info($"prophecy-client: copied {copied} label properties from stock label id='{stock.Id}'");
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn($"prophecy-client: copy label style failed: {ex.Message}");
        }
    }

    // ===================== Prophecies tab: board in the Challenges panel =====================

    // Active = display names from state.json "active" (board); ActiveIds = ids from "activeIds" (parallel, hover/card
    // lookup); "" in ActiveIds when the server state predates activeIds (hover then falls back to the name).
    private sealed record ProphecyBoardState(string[] Active, string[] ActiveIds, int Coins, bool Safe, string Sig);

    private static string ProphecyStatePath()
    {
        try
        {
            return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "data", "mods", "prophecy", "state.json"));
        }
        catch
        {
            return "";
        }
    }

    private ProphecyBoardState ReadProphecyState()
    {
        try
        {
            string path = ProphecyStatePath();
            if (path.Length == 0 || !File.Exists(path))
            {
                return new ProphecyBoardState(new string[7], new string[7], 0, true, "none");
            }

            var fi = new FileInfo(path);
            string raw = File.ReadAllText(path);
            var slots = new string[7];
            var ids = new string[7];
            int coins = 0;
            bool safe = true;
            using (var doc = System.Text.Json.JsonDocument.Parse(raw))
            {
                var root = doc.RootElement;
                if (root.TryGetProperty("active", out var a) && a.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    int idx = 0;
                    foreach (var el in a.EnumerateArray())
                    {
                        if (idx >= 7)
                        {
                            break;
                        }

                        var s = el.ValueKind == System.Text.Json.JsonValueKind.String ? el.GetString() : null;
                        slots[idx++] = string.IsNullOrWhiteSpace(s) ? "" : s!.Trim();
                    }
                }

                // Optional "activeIds": string[7] parallel to "active"; missing in old state.json -> hover falls back
                // to the slot name. Non-string/null entries are tolerated as "".
                if (root.TryGetProperty("activeIds", out var ai) && ai.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    int idx = 0;
                    foreach (var el in ai.EnumerateArray())
                    {
                        if (idx >= 7)
                        {
                            break;
                        }

                        string? s = el.ValueKind == System.Text.Json.JsonValueKind.String ? el.GetString() : null;
                        ids[idx++] = string.IsNullOrWhiteSpace(s) ? "" : s!.Trim();
                    }
                }

                if (root.TryGetProperty("coins", out var c) && c.TryGetInt32(out int cv))
                {
                    coins = cv;
                }

                if (root.TryGetProperty("safe", out var sf) &&
                    (sf.ValueKind == System.Text.Json.JsonValueKind.True || sf.ValueKind == System.Text.Json.JsonValueKind.False))
                {
                    safe = sf.GetBoolean();
                }
            }

            int filled = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!string.IsNullOrEmpty(slots[i]))
                {
                    filled++;
                }
                else
                {
                    ids[i] = "";
                }
            }

            string sig = fi.LastWriteTimeUtc.Ticks + ":" + raw.Length + ":" + filled + ":" + coins;
            return new ProphecyBoardState(slots, ids, coins, safe, sig);
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: state read failed: " + ex.GetType().Name + ": " + ex.Message + " | " + (ex.StackTrace ?? "").Replace("\n", " / ").Replace("\r", ""));
            return new ProphecyBoardState(new string[7], new string[7], 0, true, "err");
        }
    }

    // ---- area transitions: plaques, the animated eye and the sound belong to the area visit -------------------------
    // The live area id (IGameLifecycle.CurrentAreaId; null while loading / outside an area) is polled every frame: the
    // AreaLeft event did not fire on a /goto transition in testing, CurrentAreaId always changes. Leaving the area we
    // were in ends everything that started there: plaques, the glow cycle and the audio. Events of the area being
    // entered (an enter-prophecy completion arrives while the client is still loading, CurrentAreaId null) are adopted
    // by the new area and are NOT cleared by the transition itself.
    private void UpdateAreaState()
    {
        if (_ctx == null) return;
        try
        {
            string? cur = _ctx.Game.Lifecycle.CurrentAreaId;
            string? prev = _areaId;
            if (cur != prev)
            {
                _areaId = cur;
                _ctx.Logger.Info($"prophecy-client: area now '{cur ?? "(null)"}' (was '{prev ?? "(null)"}')");
                if (prev != null)
                {
                    ClearForAreaLeave(prev);
                }
            }
            if (cur != null)
            {
                if (_plaqueOriginArea == null && (_seekPlaqueActive || _completePlaqueActive)) _plaqueOriginArea = cur;
                if (_audioOriginArea == null && AudioBusy()) _audioOriginArea = cur;
            }
        }
        catch (Exception ex)
        {
            if (!_configWarned)
            {
                _configWarned = true;
                _ctx?.Logger.Warn("prophecy-client: area state update failed: " + ex.Message);
            }
        }
    }

    private bool AudioBusy() => _audioAcceptChannel != 0 || _audioVoiceChannel != 0 || _audioPendingVoId.Length > 0;

    private void ClearForAreaLeave(string leftArea)
    {
        if (_ctx == null) return;
        try
        {
            // Only what belongs to the area being left is cleared. An enter-completion's plaque/audio carry the area
            // they are for in the server marker (the area being entered), so they survive this transition and are
            // cleared later when that area is left. The glow cycle belongs to the board visit, not to an area: it
            // always ends with the transition (the panel normally closes first, which already ends it).
            bool hadPlaque = _seekPlaqueActive || _completePlaqueActive;
            bool clearPlaque = hadPlaque && (_plaqueOriginArea == null
                || string.Equals(_plaqueOriginArea, leftArea, StringComparison.OrdinalIgnoreCase));
            bool hadGlow = AnyGlowAnimated() || _glowRenderer != null;
            bool hadAudio = AudioBusy();
            bool clearAudio = hadAudio && (_audioOriginArea == null
                || string.Equals(_audioOriginArea, leftArea, StringComparison.OrdinalIgnoreCase));
            _ctx.Logger.Info($"prophecy-client: left area '{leftArea}' -> hide plaques={clearPlaque}" +
                (hadPlaque && !clearPlaque ? $" (kept plaque of '{_plaqueOriginArea}')" : "") +
                $", stop glow animation={hadGlow}, stop audio={clearAudio}" +
                (hadAudio && !clearAudio ? $" (kept audio of '{_audioOriginArea}')" : ""));
            if (clearPlaque)
            {
                _seekPlaqueActive = false;
                _completePlaqueActive = false;
                _plaqueOriginArea = null;
                UpdatePlaqueRenderer();
            }
            if (hadGlow)
            {
                for (int i = 0; i < 7; i++)
                {
                    _glowAnim[i] = false;
                    _glowAnimAge[i] = 0f;
                }
                if (_boardWindow != null)
                {
                    ApplyBoardButtons();
                }
                UpdateGlowRenderer();
            }
            if (clearAudio)
            {
                StopAudioChannels("area change");
                _audioOriginArea = null;
            }
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: area-left cleanup failed: " + ex.Message);
        }
    }

    private void OnBoardFrame(float delta)
    {
        if (_unloaded || _ctx == null)
        {
            return;
        }

        // Prophecy plaques, audio and the client config run every frame, independent of the board being built or visible
        // (the board code below returns early when the Prophecies tab was never opened).
        UpdateAreaState();
        UpdatePlaques();
        UpdateAudio();
        PollClientConfig(delta);
        try { UpdateProphecySearch(delta); } catch (Exception ex) { WarnHud("search poll failed", ex); }
        WatchProphecyTab(delta);

        try
        {
            if (_nativeTabs != null)
            {
                int act = SafeActiveTab(_nativeTabs);
                if (act != _lastActiveTab)
                {
                    _lastActiveTab = act;
                    var pages = FindById((IUiControl)_nativeTabs, "pages_container", 0);
                    var vis = new List<string>();
                    if (pages != null)
                    {
                        int i = 0;
                        foreach (var p in pages.Children)
                        {
                            if (p.Visible) vis.Add(i.ToString());
                            i++;
                        }
                    }

                    _ctx.Logger.Info($"prophecy-client: active tab now {act} (tabs={SafeTabCount(_nativeTabs)}, pagesVisible=[{string.Join(",", vis)}])");
                }
            }
        }
        catch
        {
            // ignore debug read failure
        }

        for (int i = 0; i < 7; i++)
        {
            if (_glowAnim[i])
            {
                _glowAnimAge[i] += delta;
            }
        }

        // Right-click on a sealed prophecy item: the client sends no use packet for it, so the old Prophecy client
        // sent the server command itself. Same here: /prophecy use <inventoryId> <itemId> while such an item is hovered.
        PollSealedItemRightClick();

        if (_ui == null || _boardWindow == null || _boardPage == null)
        {
            return;
        }

        try
        {
            bool pageVisible = _boardPage != null && _boardPage.Visible;
            if (_boardWindow != null && _boardWindow.Visible != pageVisible)
            {
                _boardWindow.Visible = pageVisible;
                if (!pageVisible)
                {
                    _hoverBtn = "";
                    _pressBtn = "";
                    ApplyBoardButtons();
                }

                _ctx?.Logger.Info($"prophecy-client: board visible={pageVisible} (tab page)");
            }

            // The glow cycle belongs to one visit of this screen: once the board is off screen (another tab or the panel
            // closed), every slot drops its back glow (eye only); only slots that appear after re-entering animate again.
            bool shown = pageVisible && _leftSideOpen;
            if (!shown && _screenShown)
            {
                for (int i = 0; i < 7; i++)
                {
                    _glowAnim[i] = false;
                    _glowAnimAge[i] = 0f;
                }

                ApplyBoardButtons();
                HideEyeTooltip();
            }

            _screenShown = shown;
            UpdateGlowRenderer();
        }
        catch
        {
            // ignore visibility sync failure
        }

        UpdateBoardHover();
        PollBoardMouse();
        UpdateEyeHover();
        _boardPoll += delta;
        if (_boardPoll < 0.4f)
        {
            return;
        }

        _boardPoll = 0f;
        RefreshGlowOverlayMode();

        // Keep the catalogue hot from the same poll as state.json: reloads when the server rewrites prophecies.json and
        // logs "prophecy catalog loaded (N)" without waiting for a hover (so the reload check is visible in the log).
        ReadProphecyCatalog();
        try
        {
            var st = ReadProphecyState();
            if (st.Sig == _boardSig)
            {
                return;
            }

            var page = _nativePage ?? _boardPage;
            if (page != null)
            {
                if (_boardWindow != null && ReferenceEquals(_boardPage, page))
                {
                    _ctx?.Logger.Info($"prophecy-client: state changed -> update board in place (sig={st.Sig})");
                    UpdateBoardState(st);
                    UpdateGlowRenderer();
                }
                else
                {
                    _ctx?.Logger.Info($"prophecy-client: state changed -> rebuild board (sig={st.Sig})");
                    EnsureBoardWindow(page, st);
                    _nativePage = page;
                    UpdateBoardHover();
                }
            }
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: board poll failed: " + ex.Message);
        }
    }

    private void RefreshProphecyBoard(string reason)
    {
        if (_ctx == null || _ui == null)
        {
            return;
        }

        try
        {
            var st = ReadProphecyState();
            // Never select our tab here: the native panel decides which tab is active when it opens, and the board
            // window follows our page's Visible flag (hidden while a native tab is active, shown when ours is clicked).
            // Use our known page: after a native strip rebuild the LAST page in pages_container can be a native page
            // (Bestiary), and mounting the board on that page made it show over Bestiary and vanish on our own tab.
            IUiControl? page = _nativePage ?? _boardPage;
            if (page == null && _nativeTabs != null)
            {
                try { page = FindLastPage((IUiControl)_nativeTabs); } catch { }
            }
            if (page == null)
            {
                return;
            }

            bool pageVisible = false;
            try { pageVisible = page.Visible; } catch { }
            bool current = _boardWindow != null && _boardWindowId.Length > 0 && _boardSig == st.Sig &&
                           ReferenceEquals(_boardPage, page);
            // Do not rebuild just because our page is currently hidden behind a native tab: the existing board window
            // is valid and OnBoardFrame will simply show it when our page becomes visible. Rebuilding it while hidden
            // on every panel open was needless and could leave an unlaid-out window.
            if (!current)
            {
                _ctx.Logger.Info(
                    $"prophecy-client: [{reason}] board rebuild (current={current} pageVisible={pageVisible} sig={st.Sig})");
                EnsureBoardWindow(page, st);
            }

            _nativePage = page;
            EnsureTabHeader(reason);
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn($"prophecy-client: [{reason}] board refresh failed: {ex.Message}");
        }
    }

    // The native strip can rebuild its buttons *after* the panel-open event (the game re-lays out the strip lazily).
    // A one-shot check in TryAttach can therefore see the old visible button, return early, and then the rebuilt strip
    // hides our tab for the rest of that open - the tab only came back after closing and reopening Challenges. While
    // LeftSide is open on Challenges/Achievements, re-check the live native tree a few times a second: if our button
    // vanished, forget the stale cache and re-attach (which reuses the hidden runtime tab); if our purple header
    // overlay was dropped, recreate it. While everything is present this is a cheap read with no logging.
    private void WatchProphecyTab(float delta)
    {
        if (_unloaded || _ctx == null || _screens == null || _ui == null)
        {
            return;
        }

        try
        {
            if (!_screens.IsInGame || !_screens.IsPanelOpen(GamePanel.LeftSide))
            {
                _tabWatchAt = 0f;
                return;
            }
        }
        catch
        {
            return;
        }

        _tabWatchAt -= delta;
        if (_tabWatchAt > 0f)
        {
            return;
        }

        _tabWatchAt = 0.25f;
        try
        {
            var panel = _screens.GetPanelControl(GamePanel.LeftSide);
            if (panel == null || panel.NativeHandle == 0)
            {
                return;
            }

            string title = PanelTitle(panel);
            if (!title.Contains("Challenges", StringComparison.OrdinalIgnoreCase) &&
                !title.Contains("Achievements", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (_nativeTabs != null)
            {
                var existingNow = FindFirstTabContainer(panel, 0);
                bool ourTabVisible = existingNow != null && existingNow.NativeHandle == _containerHandle && FindVisibleTabIndex(existingNow) >= 0;
                if (ourTabVisible)
                {
                    // The native strip rebuilt after our attach can hide its own re-layout until a later layout pass;
                    // if the buttons no longer tile cleanly (or overlap ours), put the whole row back in order.
                    bool relaidOut = false;
                    var buttonsNow = FindById(existingNow!, "buttons_container", 0);
                    if (buttonsNow != null)
                    {
                        IUiControl? ourButtonNow = null;
                        foreach (var ch in buttonsNow.Children)
                        {
                            try
                            {
                                if (ch.Visible && FindControlWithText(ch, TabTitle) != null)
                                {
                                    ourButtonNow = ch;
                                    break;
                                }
                            }
                            catch { }
                        }

                        if (ourButtonNow != null && !IsTabRowLaidOut(buttonsNow, ourButtonNow))
                        {
                            _ctx.Logger.Info("prophecy-client: [watchdog] tab row layout drifted (overlap/misplaced tabs); re-laying it out");
                            relaidOut = LayoutReusedTab(buttonsNow, ourButtonNow, "watchdog");
                        }
                    }

                    // No overlay window: tint the native TabButton in place (only our own button; stock tabs are
                    // never touched). EnsureTabHeader is a cheap no-op once this button handle is already tinted.
                    EnsureTabHeader("watchdog");
                    return;
                }

                _ctx.Logger.Info("prophecy-client: [watchdog] our tab became hidden or the native strip was rebuilt; re-attaching");
                ForgetAll();
                TryAttach("watchdog");
                return;
            }

            if (_ownTabs != null)
            {
                return; // fallback container mode (panel without a native TabContainer)
            }

            // Panel is open on Challenges/Achievements but the open event did not manage to attach (for example the
            // content title was still the previous panel at that moment). Retry until it sticks.
            TryAttach("watchdog");
        }
        catch (Exception ex)
        {
            WarnHud("tab watchdog failed", ex);
        }
    }

    // Board geometry: the original 2.3.0 968x1028 board at 1:1, placed where it sits in the reference screenshot:
    // image origin at px (7, 140.5) -> UI units (10.4, 205.7). It is mounted on the Challenges panel (not the tab page)
    // so it can span the full panel width; visibility follows the native page's Visible flag (page hidden = other tab).
    private const int BoardW = 972;      // round(968 * BoardSx)
    private const int BoardH = 1018;     // round(1028 * BoardSy)
    private const float BoardRootX = 10.4f;
    private const float BoardRootY = 205.7f;
    private const float BoardSx = 1.0037f;
    private const float BoardSy = 0.9899f;
    private const int BoardNameYOffset = -5;   // original layout: the name label starts 5 units above the yellow box
    // Name text line: single-line labels start 23 units above the yellow box; when a name is too wide for the box it
    // wraps and the label starts 12 units above, so the first line keeps the same reference line for every name.
    private const int BoardNameTop = -23;
    private const int BoardNameTopWrapped = -12;
    private const float BoardNameWrapPx = 160f;

    // Atlas sprite rects (atlas 2048x2048): ProphecyGlow 1000,0-1146,149; ProphecyEye 1000,200-1078,278.
    private const float GlowU0 = 1000f / 2048f, GlowV0 = 0f / 2048f, GlowU1 = 1146f / 2048f, GlowV1 = 149f / 2048f;
    private const float EyeU0 = 1000f / 2048f, EyeV0 = 200f / 2048f, EyeU1 = 1078f / 2048f, EyeV1 = 278f / 2048f;
    // Back glow at full visibility is 1.2x the old .ui glow frame (the reference look); a newly appeared prophecy cycles
    // its back glow: fade in 1 s -> hold 0.5 s -> fade out 1 s -> repeat; the orb itself is always fully visible.
    private const float GlowScale = 1.2f;
    private const float GlowCycleIn = 1.0f;
    private const float GlowCycleHold = 0.5f;
    private const float GlowCycleOut = 1.0f;
    private const float GlowCycleLength = GlowCycleIn + GlowCycleHold + GlowCycleOut;
    private const string GlowConfigRelativePath = @"..\data\mods\prophecy\client.json";
    // The overlay renders raw texture values while the game's .ui layer displays the atlas sRGB-encoded, so the overlay
    // eye is brighter with a pre-encoded copy of the 78x78 eye sprite (same alpha); without it the overlay eye looks a
    // little darker than the .ui eye of every static slot.
    private const string EyeOverlayRelativePath = @"..\data\mods\prophecy\eye-overlay.png";
    private const string CoinRelativePath = @"..\data\mods\prophecy\coin.png";
    private const string ProphecyCatalogRelativePath = @"..\data\mods\prophecy\prophecies.json";
    // Hover tooltip geometry (UI units; 900 units ~ 607 px wide, like the reference).
    private const int HoverTooltipWidth = 900;

    // rough rendered width of a name at the board font, only used to decide whether it will wrap in the 160 px box
    private static float EstimateNameWidth(string name)
    {
        float w = 0;
        foreach (char ch in name ?? "")
        {
            w += ch == 'I' || ch == ' ' || ch == '!' || ch == '.' || ch == '\'' || ch == ',' ? 4.2f : 7.7f;
        }

        return w;
    }

    private void EnsureBoardWindow(IUiControl page, ProphecyBoardState st)
    {
        if (_ctx == null || _ui == null)
        {
            return;
        }

        try
        {
            var panel = _screens?.GetPanelControl(GamePanel.LeftSide);
            IUiControl parent = panel ?? page;
            var pr = parent.Rect;

            if (_boardWindowId.Length > 0)
            {
                try { _ui.CloseWindow(_boardWindowId); } catch { }
                _boardWindow = null;
                _boardWindowId = "";
            }

            if (_boardRegistration != null)
            {
                try { _boardRegistration.Dispose(); } catch { }
                _boardRegistration = null;
            }

            string text = BuildProphecyBoardUi(st.Active, st.Coins);
            string path = "Metadata/UI/Mods/prophecy/ProphecyBoard_" + (++_boardSeq) + ".ui";
            _boardRegistration = _ctx.Game.Files.RegisterVirtualTextFile(path, text, 300);
            _boardPath = path;

            string id = "testtab_prophecy_board_" + _boardSeq;
            var win = _ui.CreateWindowInto(parent, path, id);
            if (win == null)
            {
                _ctx.Logger.Warn("prophecy-client: CreateWindowInto returned no board window");
                return;
            }

            float defX = (pr.Width - BoardW) / 2f;
            float defY = (pr.Height - BoardH) / 2f;
            win.SetPosition(BoardRootX - pr.X - defX, BoardRootY - pr.Y - defY);
            win.Visible = false; // shown by the page-visible sync in OnBoardFrame
            _boardWindow = win;
            _boardWindowId = id;
            _boardPage = page;
            _leftSideOpen = true;
            _screenShown = false;
            _boardSig = st.Sig;
            CacheBoardControls(win, st, page);
            var fr = win.Rect;
            _ctx.Logger.Info(
                $"prophecy-client: prophecy board built parent={(panel != null ? "panel" : "page")} ({pr.X},{pr.Y},{pr.Width},{pr.Height}) " +
                $"target=({BoardRootX},{BoardRootY}) rect=({fr.X},{fr.Y},{fr.Width},{fr.Height}) native=0x{win.NativeHandle:X} " +
                $"active=[{string.Join("|", st.Active)}] ids=[{string.Join("|", st.ActiveIds)}] coins={st.Coins} safe={st.Safe} sig={st.Sig}");
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn("prophecy-client: board build failed: " + ex.GetType().Name + ": " + ex.Message);
        }
    }

    private void CacheBoardControls(IUiWindow win, ProphecyBoardState st, IUiControl page)
    {
        _hoverBtn = "";
        _pressBtn = "";
        _boardSafe = st.Safe;
        for (int i = 0; i < 7; i++)
        {
            _slotHasName[i] = i < st.Active.Length && !string.IsNullOrEmpty(st.Active[i]);
            _slotNames[i] = i < st.Active.Length ? (st.Active[i] ?? "") : "";
            _slotIds[i] = _slotHasName[i] && i < st.ActiveIds.Length ? (st.ActiveIds[i] ?? "") : "";
            _slotEye[i] = FindById(win, "eye" + i, 0);
            _sealBase[i] = FindById(win, "seal" + i + "_base", 0);
            _sealHover[i] = FindById(win, "seal" + i + "_hover", 0);
            _sealPress[i] = FindById(win, "seal" + i + "_press", 0);
            _sealRect[i] = _sealBase[i] != null ? _sealBase[i]!.Rect : default;
            _slotSealText[i] = FindById(win, "seal" + i + "_text", 0);
            _slotName[i] = FindById(win, "name" + i, 0);
        }

        _seekBase = FindById(win, "seek_base", 0);
        _seekHover = FindById(win, "seek_hover", 0);
        _seekPress = FindById(win, "seek_press", 0);
        _seekText = FindById(win, "seek_text", 0);
        _seekRect = _seekBase != null ? _seekBase!.Rect : default;
        _emptyNote = FindById(win, "empty_note", 0);

        try
        {
            var root = _ui?.GetRootControl();
            if (root != null && root.Rect.Height > 300f)
            {
                _cursorScale = root.Rect.Height / 1080f;
            }
        }
        catch
        {
            // keep the fallback scale
        }

        for (int i = 0; i < 7; i++)
        {
            _glowAnim[i] = false;
            _glowAnimAge[i] = 0f;
        }

        RefreshGlowOverlayMode(force: true);
        ApplyBoardButtons();
        try
        {
            var rr = _ui?.GetRootControl()?.Rect;
            var s0 = _sealBase[0]?.Rect;
            _ctx?.Logger.Info(
                $"prophecy-client: board maps root=({rr?.X},{rr?.Y},{rr?.Width},{rr?.Height}) " +
                $"seal0=({s0?.X},{s0?.Y},{s0?.Width},{s0?.Height}) seek=({_seekRect.X},{_seekRect.Y},{_seekRect.Width},{_seekRect.Height})");
        }
        catch
        {
            // ignore logging failure
        }
    }

    private static string GlowConfigPath()
    {
        try
        {
            return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), GlowConfigRelativePath));
        }
        catch
        {
            return "";
        }
    }

    private static string GlowAtlasPath()
    {
        try
        {
            string[] relatives =
            [
                "art/textures/interface/2d/2dart/uiimages/mods/prophecy/prophecyatlas.dds",
                "Art/Textures/Interface/2D/2DArt/UIImages/Mods/Prophecy/ProphecyAtlas.dds",
            ];
            foreach (string root in PayloadRoots())
            {
                foreach (string relative in relatives)
                {
                    string path = Path.GetFullPath(Path.Combine(root, relative));
                    if (File.Exists(path)) return path;
                }
            }
            return "";
        }
        catch
        {
            return "";
        }
    }

    // Reads data/mods/prophecy/client.json: {"glow":"overlay"} (default) draws the glow cycle through the overlay for the
    // animating slots only; {"glow":"ui"} (or a missing overlay backend / texture) keeps the stock .ui eye and draws no
    // overlay at all.
    private bool EnsureGlowAtlasTexture()
    {
        if (_atlasTexTried)
        {
            return _atlasTex.IsValid;
        }

        _atlasTexTried = true;
        try
        {
            string path = GlowAtlasPath();
            if (path.Length == 0 || !File.Exists(path))
            {
                _ctx?.Logger.Warn("prophecy-client: glow overlay: atlas not found at " + path + "; using the .ui eye");
                return false;
            }

            byte[] dds = File.ReadAllBytes(path);
            _atlasTex = _ctx!.Game.Overlay.CreateTextureFromDds(dds);
            if (!_atlasTex.IsValid)
            {
                _ctx.Logger.Warn("prophecy-client: glow overlay: CreateTextureFromDds returned an invalid handle; using the .ui eye");
                return false;
            }

            _ctx.Logger.Info($"prophecy-client: glow overlay: atlas texture loaded ({dds.Length} bytes)");
            try
            {
                string eyePath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), EyeOverlayRelativePath));
                if (File.Exists(eyePath))
                {
                    byte[] png = File.ReadAllBytes(eyePath);
                    _eyeTex = _ctx.Game.Overlay.CreateTextureFromPng(png);
                    if (!_eyeTex.IsValid)
                    {
                        _ctx.Logger.Warn("prophecy-client: glow overlay: eye overlay texture invalid; the overlay eye falls back to the raw atlas sprite");
                    }
                }
            }
            catch (Exception ex)
            {
                _ctx.Logger.Warn("prophecy-client: glow overlay: eye overlay texture failed: " + ex.Message);
            }

            return true;
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: glow overlay: atlas load failed: " + ex.Message + "; using the .ui eye");
            return false;
        }
    }

    private void RefreshGlowOverlayMode(bool force = false)
    {
        ReadClientConfig();
        string mode = _glowMode;
        try
        {
            string path = GlowConfigPath();
            if (path.Length > 0 && File.Exists(path))
            {
                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("glow", out var g) && g.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    string v = (g.GetString() ?? "").Trim().ToLowerInvariant();
                    if (v == "ui" || v == "overlay")
                    {
                        mode = v;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            if (force)
            {
                _ctx?.Logger.Warn("prophecy-client: glow config read failed: " + ex.Message);
            }
        }

        bool available = false;
        try
        {
            available = _ctx != null && _ctx.Game.Overlay.IsAvailable;
        }
        catch
        {
            available = false;
        }

        bool texture = mode == "overlay" && available && EnsureGlowAtlasTexture();
        bool overlayOn = mode == "overlay" && available && texture;
        bool changed = overlayOn != _glowOverlayActive || !string.Equals(mode, _glowMode, StringComparison.Ordinal);
        _glowMode = mode;
        _glowOverlayActive = overlayOn;
        if (!overlayOn)
        {
            for (int i = 0; i < 7; i++)
            {
                _glowAnim[i] = false;
                _glowAnimAge[i] = 0f;
            }
        }

        if (changed)
        {
            _glowSkipLogged = false;
            _ctx?.Logger.Info(
                $"prophecy-client: glow mode='{_glowMode}' overlayAvailable={available} texture={texture} -> {(overlayOn ? "overlay glow+eye (animation only)" : ".ui eye (static, no overlay)")}");
            ApplyBoardButtons();
            UpdateGlowRenderer();
        }
    }

    private bool AnyGlowAnimated()
    {
        for (int i = 0; i < 7; i++)
        {
            if (_glowAnim[i] && _slotHasName[i])
            {
                return true;
            }
        }

        return false;
    }

    // Registers the overlay renderer only while some slot runs the glow cycle, and releases it when none does: with no
    // animation there is no overlay callback and no overlay frame at all (the old eyes come from the .ui layer).
    private void UpdateGlowRenderer()
    {
        if (_ctx == null)
        {
            return;
        }

        bool hoverCoin = _hoverCoinPx != null && _hoverWindow != null && _hoverWindow.Visible;
        bool want = _glowOverlayActive && !_unloaded && (AnyGlowAnimated() || hoverCoin);
        if (want && _glowRenderer == null)
        {
            try
            {
                _glowRenderer = _ctx.Game.Overlay.RegisterRenderer("prophecy.prophecy-glow", OnGlowOverlayDraw, 0, drawWhenHidden: true);
                if (_glowRenderer != null)
                {
                    _ctx.Logger.Info("prophecy-client: glow overlay renderer registered (animation/hover)");
                }
            }
            catch (Exception ex)
            {
                _glowRenderer = null;
                _ctx.Logger.Warn("prophecy-client: glow overlay renderer registration failed: " + ex.Message);
            }
        }
        else if (!want && _glowRenderer != null)
        {
            try { _glowRenderer.Dispose(); } catch { }
            _glowRenderer = null;
            _ctx.Logger.Info("prophecy-client: glow overlay renderer released (idle)");
        }
    }

    private static float Smooth01(float x)
    {
        x = Math.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }

    // Slots that were already there when this screen was entered have no back glow at all: just the orb.
    // A slot that appeared during this visit runs the cycle: fade in 1 s -> hold full 0.5 s -> fade out 1 s -> repeat,
    // until the screen is left; the orb always stays fully visible (only the back glow's alpha changes).
    private float GlowAlpha(int slot)
    {
        if (!_glowAnim[slot])
        {
            return 0f;
        }

        float t = _glowAnimAge[slot] % GlowCycleLength;
        if (t < GlowCycleIn)
        {
            return Smooth01(t / GlowCycleIn);
        }

        if (t < GlowCycleIn + GlowCycleHold)
        {
            return 1f;
        }

        return 1f - Smooth01((t - GlowCycleIn - GlowCycleHold) / GlowCycleOut);
    }

    // Screen-pixel rect of a board-local UI-unit rect (same mapping the .ui board is placed with).
    private static (float X0, float Y0, float X1, float Y1) BoardScreenRect(int localX, int localY, int w, int h)
    {
        float ux0 = BoardRootX + localX;
        float uy0 = BoardRootY + localY;
        float ux1 = ux0 + w;
        float uy1 = uy0 + h;
        return (0.6745f * ux0, 0.6774f * uy0 + 1.15f, 0.6745f * ux1, 0.6774f * uy1 + 1.15f);
    }

    private void OnGlowOverlayDraw(IOverlayDraw draw)
    {
        if (!_glowOverlayActive || _unloaded || _ctx == null)
        {
            return;
        }

        try
        {
            if (!_leftSideOpen || _panelHandle == 0 || !BoardVisible() || !_atlasTex.IsValid)
            {
                if (!_glowSkipLogged)
                {
                    _glowSkipLogged = true;
                    _ctx.Logger.Info(
                        $"prophecy-client: glow overlay: skip draw (leftOpen={_leftSideOpen} panel=0x{_panelHandle:X} boardVisible={BoardVisible()} tex={_atlasTex.IsValid})");
                }

                return;
            }

            _glowSkipLogged = false;
            draw.BeginScreenDraw(OverlayDrawLayer.Background);
            int drawn = 0;
            for (int i = 0; i < 7; i++)
            {
                // Only slots that run the glow cycle are drawn here; every other eye is the .ui one, rendered by the game.
                if (!_slotHasName[i] || !_glowAnim[i])
                {
                    continue;
                }

                var sl = BoardSlots[i];
                int cx = sl[0], cy = sl[1];

                // glow (146x149 at cx-73, cy-74) behind the orb, then the orb (78x78 at cx-39, cy-39) on top:
                // both in this overlay draw list, so the glow stays behind the eye; the .ui eye is hidden meanwhile.
                float alpha = GlowAlpha(i);
                if (alpha > 0.004f)
                {
                    var g = BoardScreenRect(Bx(cx - 73), By(cy - 74), Bw(146), Bh(149));
                    float gcx = (g.X0 + g.X1) * 0.5f;
                    float gcy = (g.Y0 + g.Y1) * 0.5f;
                    float ghw = (g.X1 - g.X0) * 0.5f * GlowScale;
                    float ghh = (g.Y1 - g.Y0) * 0.5f * GlowScale;
                    uint tint = ((uint)Math.Clamp((int)MathF.Round(alpha * 255f), 0, 255) << 24) | 0x00FFFFFFu;
                    draw.DrawImage(_atlasTex, gcx - ghw, gcy - ghh, gcx + ghw, gcy + ghh, tint, GlowU0, GlowV0, GlowU1, GlowV1);
                }

                var e = BoardScreenRect(Bx(cx - 39), By(cy - 39), Bw(78), Bh(78));
                if (_eyeTex.IsValid)
                {
                    draw.DrawImage(_eyeTex, e.X0, e.Y0, e.X1, e.Y1, 0xFFFFFFFFu, 0f, 0f, 1f, 1f);
                }
                else
                {
                    draw.DrawImage(_atlasTex, e.X0, e.Y0, e.X1, e.Y1, 0xFFFFFFFFu, EyeU0, EyeV0, EyeU1, EyeV1);
                }

                drawn++;
            }

            if (_hoverCoinPx is { } cp && _coinTex.IsValid && _hoverWindow is { Visible: true })
            {
                draw.DrawImage(_coinTex, cp.X0, cp.Y0, cp.X1, cp.Y1, 0xFFFFFFFFu, 0f, 0f, 1f, 1f);
                drawn++;
            }

            draw.EndScreenDraw();
            _glowLoggedOnce = true;
        }
        catch (Exception ex)
        {
            _glowDrawFailures++;
            if (!_glowLoggedOnce || _glowDrawFailures <= 2)
            {
                _ctx?.Logger.Warn("prophecy-client: glow overlay draw failed: " + ex.Message);
            }

            // Fail safe: after a few failures go back to the stock .ui eye (the board never ends up without eyes).
            if (_glowDrawFailures >= 3)
            {
                _glowDrawFailures = 0;
                _glowOverlayActive = false;
                for (int i = 0; i < 7; i++)
                {
                    _glowAnim[i] = false;
                    _glowAnimAge[i] = 0f;
                }

                _ctx?.Logger.Warn("prophecy-client: glow overlay disabled after failures; back to .ui eye");
                ApplyBoardButtons();
                UpdateGlowRenderer();
            }
        }
    }

    // ---- prophecy flavour line: the server 0x17 whisper "@<name>": <flavour> -----------------------------------------
    // Both seek and completion send exactly this line; the server writes state.json BEFORE sending it. If the prophecy's
    // id is in activeIds the prophecy was just drawn -> seek: hide the line, show the Prophecy_2 plaque with the flavour
    // (nothing in chat). If it is no longer active -> completion: hide the line, append the flavour locally in purple
    // (IChatService.AddLocalMessage: channel 0, bypassFilter, zero network), show the Prophecy_3 "Prophecy Complete"
    // plaque. Both events also start the audio (random accept sound -> Navali's flavour voice-over, see StartAudioEvent).
    // Without this mod the server line shows as before ("@From <name>: <flavour>").
    private bool OnProphecyFlavourLine(string sender, string text)
    {
        try
        {
            if (_unloaded || string.IsNullOrEmpty(text)) return false;
            ReadProphecyCatalog();

            string name = (sender ?? string.Empty).Trim();
            while (name.StartsWith("@", StringComparison.Ordinal))
            {
                name = name[1..].TrimStart();
            }

            if (name.StartsWith("From ", StringComparison.OrdinalIgnoreCase))
            {
                name = name[5..].TrimStart();
            }

            if (name.Length == 0 || !_catalogByNameAll.TryGetValue(name, out var candidates) || candidates.Count == 0)
            {
                return false;
            }

            // A name can be shared by several prophecies: "A Master Seeks Help" x5 has five flavours (the flavour picks
            // the entry), "Mysterious Invaders" x5 share one flavour but have one id per damage type (only the id tells
            // the variant). The server's one-shot marker (last-event.json: kind + id + area, written right before this
            // line) resolves both exactly and names the area the event belongs to; without it (missing/stale) fall back
            // to state.json activeIds and the live area.
            var (eventKind, eventId, eventArea) = ReadLastEvent();
            ProphecyCatalogEntry? entry = null;
            bool seeking = false;
            if ((eventKind == "seek" || eventKind == "complete") && eventId.Length > 0)
            {
                foreach (var candidate in candidates)
                {
                    if (candidate.Flavour.Length > 0 && SameChatText(text, candidate.Flavour)
                        && string.Equals(candidate.Id, eventId, StringComparison.OrdinalIgnoreCase))
                    {
                        entry = candidate;
                        seeking = eventKind == "seek";
                        break;
                    }
                }
            }
            if (entry == null)
            {
                foreach (var candidate in candidates)
                {
                    if (candidate.Flavour.Length == 0 || !SameChatText(text, candidate.Flavour))
                    {
                        continue;
                    }
                    entry = candidate;
                    if (FreshStateHasActive(candidate.Id))
                    {
                        break;
                    }
                }
                if (entry == null)
                {
                    return false;
                }
                seeking = FreshStateHasActive(entry.Id);
            }

            var chat = _chat;
            if (chat == null)
            {
                return false;
            }

            // The area this event belongs to: from the server marker when it names one (an enter-completion's marker
            // names the area being entered while the client still reports the old one), else the live area.
            string eventOrigin = eventArea;
            if (eventOrigin.Length == 0)
            {
                try { eventOrigin = _ctx?.Game.Lifecycle.CurrentAreaId ?? ""; } catch { eventOrigin = ""; }
                if (eventOrigin.Length == 0) eventOrigin = _areaId ?? "";
            }
            if (!AudioBusy())
            {
                _audioOriginArea = eventOrigin.Length > 0 ? eventOrigin : null;
            }

            if (seeking)
            {
                // The prophecy is in a slot now: it was just drawn. No chat line; the flavour goes on the Prophecy_2 plaque.
                _plaqueOriginArea = eventOrigin.Length > 0 ? eventOrigin : null;
                StartSeekPlaque(entry);
                StartAudioEvent(entry.Id);
                _ctx?.Logger.Info($"prophecy-client: seek flavour '{entry.Name}' intercepted -> " +
                    $"{(_seekPlaqueEnabled ? "Prophecy_2 plaque" : "no plaque (seekPlaque=false)")}, no chat line; audio {(_soundEnabled ? "on" : "off")}");
                return true;
            }

            // Not in a slot any more: the prophecy just completed. Purple flavour in chat + the Prophecy_3 plaque.
            chat.AddLocalMessage(text.Trim(), null, ProphecyChatColorArgb);
            _plaqueOriginArea = eventOrigin.Length > 0 ? eventOrigin : null;
            StartCompleteBanner();
            StartAudioEvent(entry.Id);
            _ctx?.Logger.Info($"prophecy-client: completion flavour '{entry.Name}' intercepted -> local purple chat line + " +
                $"{(_completeBannerEnabled ? "Prophecy_3 plaque" : "no plaque (completeBanner=false)")}; audio {(_soundEnabled ? "on" : "off")}");
            return true;
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: prophecy chat interceptor failed: " + ex.Message);
            return false;
        }
    }

    // Reads the one-shot marker the server writes right before the 0x17 flavour line (data/mods/prophecy/last-event.json):
    // kind "seek" or "complete", the prophecy id and the area the event belongs to. Exact even when one name has several
    // ids with the same flavour.
    private static (string Kind, string Id, string Area) ReadLastEvent()
    {
        try
        {
            string path = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), @"..\data\mods\prophecy\last-event.json"));
            if (!File.Exists(path)) return ("", "", "");
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object) return ("", "", "");
            string kind = doc.RootElement.TryGetProperty("kind", out var k) && k.ValueKind == System.Text.Json.JsonValueKind.String
                ? (k.GetString() ?? "").Trim().ToLowerInvariant() : "";
            string id = doc.RootElement.TryGetProperty("id", out var i) && i.ValueKind == System.Text.Json.JsonValueKind.String
                ? (i.GetString() ?? "").Trim() : "";
            string area = doc.RootElement.TryGetProperty("area", out var a) && a.ValueKind == System.Text.Json.JsonValueKind.String
                ? (a.GetString() ?? "").Trim() : "";
            return (kind, id, area);
        }
        catch
        {
            return ("", "", "");
        }
    }

    // Reads state.json fresh from disk (not the cached board state): the server wrote it right before the 0x17 line, so
    // it tells seek (id in activeIds) from completion (id gone). Used only when the last-event marker is missing/stale.
    private static bool FreshStateHasActive(string id)
    {
        try
        {
            string path = ProphecyStatePath();
            if (path.Length == 0 || !File.Exists(path)) return false;
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object
                && doc.RootElement.TryGetProperty("activeIds", out var ids)
                && ids.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                foreach (var el in ids.EnumerateArray())
                {
                    if (el.ValueKind == System.Text.Json.JsonValueKind.String
                        && string.Equals((el.GetString() ?? "").Trim(), id, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
        }
        catch
        {
            // unreadable state: treat as completion
        }
        return false;
    }

    // ---- client.json settings for the plaques and audio (the same file that carries "glow") --------------------------
    private void PollClientConfig(float delta)
    {
        _configPoll += delta;
        if (_configPoll < 2f) return;
        _configPoll = 0f;
        ReadClientConfig();
    }

    private void ReadClientConfig()
    {
        try
        {
            string path = GlowConfigPath();
            if (path.Length == 0 || !File.Exists(path)) return;
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
            var root = doc.RootElement;
            if (root.ValueKind != System.Text.Json.JsonValueKind.Object) return;
            bool b;
            float f;
            if (TryReadBool(root, "seekPlaque", out b)) _seekPlaqueEnabled = b;
            if (TryReadBool(root, "completeBanner", out b)) _completeBannerEnabled = b;
            if (TryReadFloat(root, "holdSeconds", out f)) _plaqueHoldSeconds = Math.Clamp(f, 0f, 60f);
            if (TryReadFloat(root, "fadeOutSeconds", out f)) _plaqueFadeOutSeconds = Math.Clamp(f, 0f, 60f);
            if (TryReadFloat(root, "plaqueScale", out f)) _plaqueScale = Math.Clamp(f, 0.2f, 2f);
            if (TryReadFloat(root, "seekCenterY", out f)) _seekCenterY = Math.Clamp(f, 0.3f, 0.9f);
            if (TryReadFloat(root, "completeCenterY", out f)) _completeCenterY = Math.Clamp(f, 0.3f, 0.9f);
            if (TryReadBool(root, "sound", out b)) _soundEnabled = b;
            if (TryReadFloat(root, "sfxVolume", out f)) _sfxVolume = Math.Clamp(f, 0f, 1f);
            if (TryReadFloat(root, "voVolume", out f)) _voVolume = Math.Clamp(f, 0f, 1f);
        }
        catch (Exception ex)
        {
            if (!_configWarned)
            {
                _configWarned = true;
                _ctx?.Logger.Warn("prophecy-client: client config read failed: " + ex.Message);
            }
        }
    }

    private static bool TryReadBool(System.Text.Json.JsonElement root, string name, out bool value)
    {
        value = false;
        if (root.TryGetProperty(name, out var e)
            && (e.ValueKind == System.Text.Json.JsonValueKind.True || e.ValueKind == System.Text.Json.JsonValueKind.False))
        {
            value = e.GetBoolean();
            return true;
        }
        return false;
    }

    private static bool TryReadFloat(System.Text.Json.JsonElement root, string name, out float value)
    {
        value = 0f;
        return root.TryGetProperty(name, out var e)
            && e.ValueKind == System.Text.Json.JsonValueKind.Number
            && e.TryGetSingle(out value);
    }

    // ---- Prophecy_2 / Prophecy_3 plaques: overlay draw, fade and placement --------------------------------------------

    private void StartSeekPlaque(ProphecyCatalogEntry entry)
    {
        if (_unloaded || _ctx == null) return;
        if (!_seekPlaqueEnabled)
        {
            _ctx.Logger.Info($"prophecy-client: seek plaque skipped for '{entry.Name}': seekPlaque=false");
            return;
        }
        if (!PlaqueOverlayAvailable())
        {
            _ctx.Logger.Warn("prophecy-client: seek plaque skipped: overlay unavailable");
            return;
        }
        if (!EnsureSeekTextures(entry.Id))
        {
            _ctx.Logger.Warn($"prophecy-client: seek plaque skipped: assets missing under {PlaqueFilePath("")} (run tools/gen_plaque_text.py)");
            return;
        }
        // The latest event wins: a seek plaque hides a completion plaque that is still fading.
        _completePlaqueActive = false;
        _seekPlaqueActive = true;
        _seekPlaqueStartMs = Environment.TickCount64;
        _seekPlaqueHoldMs = (long)MathF.Round(Math.Max(0f, _plaqueHoldSeconds) * 1000f);
        _seekPlaqueFadeMs = (long)MathF.Round(Math.Max(0f, _plaqueFadeOutSeconds) * 1000f);
        _seekPlaqueId = entry.Id;
        _seekPlaqueName = entry.Name;
        UpdatePlaqueRenderer();
        LogPlaqueGeometry("seek", entry.Name);
    }

    private void StartCompleteBanner()
    {
        if (_unloaded || _ctx == null) return;
        if (!_completeBannerEnabled)
        {
            _ctx.Logger.Info("prophecy-client: completion plaque skipped: completeBanner=false");
            return;
        }
        if (!PlaqueOverlayAvailable())
        {
            _ctx.Logger.Warn("prophecy-client: completion plaque skipped: overlay unavailable");
            return;
        }
        if (!EnsureCompleteTextures())
        {
            _ctx.Logger.Warn($"prophecy-client: completion plaque skipped: assets missing under {PlaqueFilePath("")} (run tools/gen_plaque_text.py)");
            return;
        }
        _seekPlaqueActive = false;
        _completePlaqueActive = true;
        _completePlaqueStartMs = Environment.TickCount64;
        _completePlaqueHoldMs = (long)MathF.Round(Math.Max(0f, _plaqueHoldSeconds) * 1000f);
        _completePlaqueFadeMs = (long)MathF.Round(Math.Max(0f, _plaqueFadeOutSeconds) * 1000f);
        UpdatePlaqueRenderer();
        LogPlaqueGeometry("completion", "Prophecy Complete");
    }

    private void UpdatePlaques()
    {
        if (_unloaded || _ctx == null) return;
        try
        {
            long now = Environment.TickCount64;
            if (_seekPlaqueActive && now >= _seekPlaqueStartMs + _seekPlaqueHoldMs + _seekPlaqueFadeMs)
            {
                _seekPlaqueActive = false;
                _ctx.Logger.Info($"prophecy-client: seek plaque '{_seekPlaqueName}' hidden (hold {_seekPlaqueHoldMs}ms + fade {_seekPlaqueFadeMs}ms elapsed)");
            }
            if (_completePlaqueActive && now >= _completePlaqueStartMs + _completePlaqueHoldMs + _completePlaqueFadeMs)
            {
                _completePlaqueActive = false;
                _ctx.Logger.Info($"prophecy-client: completion plaque hidden (hold {_completePlaqueHoldMs}ms + fade {_completePlaqueFadeMs}ms elapsed)");
            }
            UpdatePlaqueRenderer();
        }
        catch (Exception ex)
        {
            if (!_configWarned)
            {
                _configWarned = true;
                _ctx?.Logger.Warn("prophecy-client: plaque update failed: " + ex.Message);
            }
        }
    }

    // Registers the plaque overlay renderer only while a plaque is on screen (same pattern as the glow renderer).
    private void UpdatePlaqueRenderer()
    {
        if (_ctx == null) return;
        bool want = (_seekPlaqueActive || _completePlaqueActive) && !_unloaded;
        try
        {
            if (want && _plaqueRenderer == null)
            {
                _plaqueRenderer = _ctx.Game.Overlay.RegisterRenderer("prophecy.prophecy-plaques", OnPlaqueOverlayDraw, 0, drawWhenHidden: true);
            }
            else if (!want && _plaqueRenderer != null)
            {
                _plaqueRenderer.Dispose();
                _plaqueRenderer = null;
            }
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn("prophecy-client: plaque renderer update failed: " + ex.Message);
        }
        if (!want && _seekTextTex.IsValid)
        {
            DestroySeekTextTexture();
        }
    }

    private static float PlaqueAlpha(long now, long startMs, long holdMs, long fadeMs)
    {
        long t = now - startMs;
        if (t <= holdMs) return 1f; // instant appearance, no fade-in
        if (fadeMs <= 0 || t >= holdMs + fadeMs) return 0f;
        float u = Math.Clamp((float)(t - holdMs) / (float)fadeMs, 0f, 1f);
        u = u * u * (3f - 2f * u); // smoothstep
        return 1f - u;
    }

    // Centre of the free band between the open LeftSide / RightSide panels (virtual UI units; any other panels are
    // ignored on purpose: the panels are only the abstract LeftSide / RightSide). No panels open -> screen centre.
    private float PlaqueCenterXVu()
    {
        float left = 0f;
        float right = PlaqueScreenWidthVu;
        try
        {
            var screens = _screens;
            if (screens != null)
            {
                if (screens.IsPanelOpen(GamePanel.LeftSide))
                {
                    if (screens.TryGetPanelExteriorBounds(GamePanel.LeftSide, out var lb) && lb.Width > 1f)
                    {
                        left = Math.Clamp(lb.X + lb.Width, 0f, PlaqueScreenWidthVu);
                    }
                    else if (screens.GetPanelControl(GamePanel.LeftSide) is { } lc && lc.Rect.Width > 1f)
                    {
                        left = Math.Clamp(lc.Rect.X + lc.Rect.Width, 0f, PlaqueScreenWidthVu);
                    }
                }
                if (screens.IsPanelOpen(GamePanel.RightSide))
                {
                    if (screens.TryGetPanelExteriorBounds(GamePanel.RightSide, out var rb) && rb.Width > 1f)
                    {
                        right = Math.Clamp(rb.X, 0f, PlaqueScreenWidthVu);
                    }
                    else if (screens.GetPanelControl(GamePanel.RightSide) is { } rc && rc.Rect.Width > 1f)
                    {
                        right = Math.Clamp(rc.Rect.X, 0f, PlaqueScreenWidthVu);
                    }
                }
            }
        }
        catch
        {
            // ignore panel lookup failures: fall back to the screen centre
        }
        if (right - left < 200f)
        {
            return PlaqueScreenWidthVu * 0.5f;
        }
        return (left + right) * 0.5f;
    }

    private void LogPlaqueGeometry(string kind, string name)
    {
        try
        {
            string left = "none";
            string right = "none";
            var screens = _screens;
            if (screens != null)
            {
                if (screens.IsPanelOpen(GamePanel.LeftSide))
                {
                    if (screens.TryGetPanelExteriorBounds(GamePanel.LeftSide, out var lb)) left = $"{lb.X:0.0}+{lb.Width:0.0}vu";
                    else if (screens.GetPanelControl(GamePanel.LeftSide) is { } lc) left = $"ctrl {lc.Rect.X:0.0}+{lc.Rect.Width:0.0}vu";
                    else left = "open-no-bounds";
                }
                if (screens.IsPanelOpen(GamePanel.RightSide))
                {
                    if (screens.TryGetPanelExteriorBounds(GamePanel.RightSide, out var rb)) right = $"{rb.X:0.0}+{rb.Width:0.0}vu";
                    else if (screens.GetPanelControl(GamePanel.RightSide) is { } rc) right = $"ctrl {rc.Rect.X:0.0}+{rc.Rect.Width:0.0}vu";
                    else right = "open-no-bounds";
                }
            }
            float yFrac = kind == "completion" ? _completeCenterY : _seekCenterY;
            _ctx?.Logger.Info(
                $"prophecy-client: {kind} plaque '{name}' shown: centerXvu={PlaqueCenterXVu():0.0} (cx={PlaqueVuuToPxX * PlaqueCenterXVu():0.0}px) " +
                $"cy={(yFrac * PlaqueScreenHeightRefPx):0.0}px left=[{left}] right=[{right}] " +
                $"size={(PlaqueAssetWidthPx * _plaqueScale):0.0}x{(PlaqueAssetHeightPx * _plaqueScale):0.0}px hold={_plaqueHoldSeconds:0.0}s fade={_plaqueFadeOutSeconds:0.0}s");
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: plaque geometry log failed: " + ex.Message);
        }
    }

    // Overlay draw: plaque DDS (full 784x384 asset), then the baked text PNG on top, both tinted with the same alpha
    // (ABGR tint: (alpha << 24) | 0x00FFFFFF, like the glow). Foreground layer, click-through.
    private void OnPlaqueOverlayDraw(IOverlayDraw draw)
    {
        try
        {
            if (_unloaded || _ctx == null) return;
            long now = Environment.TickCount64;
            float scale = _plaqueScale <= 0.05f ? PlaqueScaleRef : _plaqueScale;
            float w = PlaqueAssetWidthPx * scale;
            float h = PlaqueAssetHeightPx * scale;
            float textScale = scale / PlaqueScaleRef;
            float cxp = PlaqueVuuToPxX * PlaqueCenterXVu();
            bool complete = _completePlaqueActive && _completePlaqueTex.IsValid && _completeTextTex.IsValid && _completeTextW > 0;
            bool seek = !complete && _seekPlaqueActive && _seekPlaqueTex.IsValid && _seekTextTex.IsValid && _seekTextW > 0;
            if (!complete && !seek)
            {
                return;
            }
            long startMs = complete ? _completePlaqueStartMs : _seekPlaqueStartMs;
            long holdMs = complete ? _completePlaqueHoldMs : _seekPlaqueHoldMs;
            long fadeMs = complete ? _completePlaqueFadeMs : _seekPlaqueFadeMs;
            float alpha = PlaqueAlpha(now, startMs, holdMs, fadeMs);
            if (alpha <= 0.003f)
            {
                return;
            }
            float cyp = (complete ? _completeCenterY : _seekCenterY) * PlaqueScreenHeightRefPx;
            uint tint = ((uint)Math.Clamp((int)MathF.Round(alpha * 255f), 0, 255) << 24) | 0x00FFFFFFu;
            draw.BeginScreenDraw(OverlayDrawLayer.Foreground);
            float x0 = cxp - w * 0.5f;
            float y0 = cyp - h * 0.5f;
            draw.DrawImage(complete ? _completePlaqueTex : _seekPlaqueTex, x0, y0, x0 + w, y0 + h, tint, 0f, 0f, 1f, 1f);
            int texW = complete ? _completeTextW : _seekTextW;
            int texH = complete ? _completeTextH : _seekTextH;
            float tw = texW * textScale;
            float th = texH * textScale;
            float dx = (complete ? CompleteTextOffsetXPx : SeekTextOffsetXPx) * textScale;
            float dy = (complete ? CompleteTextOffsetYPx : SeekTextOffsetYPx) * textScale;
            float tx = cxp + dx - tw * 0.5f;
            float ty = cyp + dy - th * 0.5f;
            draw.DrawImage(complete ? _completeTextTex : _seekTextTex, tx, ty, tx + tw, ty + th, tint, 0f, 0f, 1f, 1f);
            draw.EndScreenDraw();
        }
        catch (Exception ex)
        {
            _plaqueDrawFailures++;
            if (_plaqueDrawFailures <= 2)
            {
                _ctx?.Logger.Warn("prophecy-client: plaque overlay draw failed: " + ex.Message);
            }
        }
    }

    private bool PlaqueOverlayAvailable()
    {
        try
        {
            return _ctx != null && _ctx.Game.Overlay.IsAvailable;
        }
        catch
        {
            return false;
        }
    }

    private static string PlaqueFilePath(string relative)
    {
        try
        {
            string root = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), PlaqueDirRelativePath));
            return relative.Length == 0 ? root + Path.DirectorySeparatorChar : Path.GetFullPath(Path.Combine(root, relative));
        }
        catch
        {
            return "";
        }
    }

    // Same mapping as tools/gen_plaque_text.py safe_name(): seek-text/<token>.png.
    private static string SafePlaqueToken(string id)
    {
        if (string.IsNullOrEmpty(id)) return "_";
        var sb = new System.Text.StringBuilder(id.Length);
        foreach (char ch in id)
        {
            bool ok = (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_' || ch == '-';
            sb.Append(ok ? ch : '_');
        }
        return sb.ToString();
    }

    private bool EnsureSeekTextures(string id)
    {
        if (_ctx == null) return false;
        try
        {
            if (!_seekPlaqueTex.IsValid)
            {
                string p = PlaqueFilePath("ProphecySeek.dds");
                if (File.Exists(p)) _seekPlaqueTex = _ctx.Game.Overlay.CreateTextureFromDds(File.ReadAllBytes(p));
                if (!_seekPlaqueTex.IsValid)
                {
                    _ctx.Logger.Warn("prophecy-client: plaque: ProphecySeek.dds missing or invalid: " + p);
                    return false;
                }
            }
            string token = SafePlaqueToken(id);
            if (!_seekTextTex.IsValid || !string.Equals(_seekTextTexId, token, StringComparison.Ordinal))
            {
                DestroySeekTextTexture();
                string tp = PlaqueFilePath(Path.Combine("seek-text", token + ".png"));
                if (!File.Exists(tp))
                {
                    _ctx.Logger.Warn("prophecy-client: plaque: seek text not found: " + tp);
                    return false;
                }
                _seekTextTex = _ctx.Game.Overlay.CreateTextureFromPng(File.ReadAllBytes(tp));
                if (!_seekTextTex.IsValid)
                {
                    _ctx.Logger.Warn("prophecy-client: plaque: seek text texture invalid: " + tp);
                    return false;
                }
                _seekTextTexId = token;
                if (_ctx.Game.Overlay.TryGetTextureSize(_seekTextTex, out uint sw, out uint sh))
                {
                    _seekTextW = (int)sw;
                    _seekTextH = (int)sh;
                }
            }
            return _seekTextTex.IsValid && _seekTextW > 0 && _seekTextH > 0;
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn("prophecy-client: plaque: seek texture load failed: " + ex.Message);
            return false;
        }
    }

    private bool EnsureCompleteTextures()
    {
        if (_ctx == null) return false;
        try
        {
            if (!_completePlaqueTex.IsValid)
            {
                string p = PlaqueFilePath("ProphecyComplete.dds");
                if (File.Exists(p)) _completePlaqueTex = _ctx.Game.Overlay.CreateTextureFromDds(File.ReadAllBytes(p));
                if (!_completePlaqueTex.IsValid)
                {
                    _ctx.Logger.Warn("prophecy-client: plaque: ProphecyComplete.dds missing or invalid: " + p);
                    return false;
                }
            }
            if (!_completeTextTex.IsValid)
            {
                string p = PlaqueFilePath("complete-text.png");
                if (File.Exists(p)) _completeTextTex = _ctx.Game.Overlay.CreateTextureFromPng(File.ReadAllBytes(p));
                if (!_completeTextTex.IsValid)
                {
                    _ctx.Logger.Warn("prophecy-client: plaque: complete-text.png missing or invalid: " + p);
                    return false;
                }
                if (_ctx.Game.Overlay.TryGetTextureSize(_completeTextTex, out uint cw, out uint ch))
                {
                    _completeTextW = (int)cw;
                    _completeTextH = (int)ch;
                }
            }
            return _completeTextTex.IsValid && _completeTextW > 0 && _completeTextH > 0;
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn("prophecy-client: plaque: completion texture load failed: " + ex.Message);
            return false;
        }
    }

    private void DestroySeekTextTexture()
    {
        try
        {
            if (_ctx != null && _seekTextTex.IsValid)
            {
                _ctx.Game.Overlay.DestroyTexture(_seekTextTex);
            }
        }
        catch
        {
            // ignore
        }
        _seekTextTex = default;
        _seekTextTexId = "";
        _seekTextW = 0;
        _seekTextH = 0;
    }

    // ---- Prophecy audio: random accept sound (4 s) -> Navali voice-over for that prophecy -----------------------------
    // Overlap rule: while the accept sound still plays a new event starts no sound at all; while only the voice plays a
    // new event starts just the accept sound (no new voice). 4 master prophecies have no voice recording -> accept only.
    private void StartAudioEvent(string prophecyId)
    {
        if (_unloaded || _ctx == null) return;
        try
        {
            if (!_soundEnabled)
            {
                _ctx.Logger.Info($"prophecy-client: audio: sound=false -> no sound for '{prophecyId}'");
                return;
            }
            long now = Environment.TickCount64;
            UpdateAudioNow(now);
            bool acceptActive = AudioStillPlaying(_audioAcceptChannel, _audioAcceptNominalEndMs, now);
            bool voiceActive = AudioStillPlaying(_audioVoiceChannel, _audioVoiceNominalEndMs, now);
            if (acceptActive)
            {
                _ctx.Logger.Info($"prophecy-client: audio: accept sound still playing -> event '{prophecyId}' starts no sound");
                return;
            }
            if (voiceActive)
            {
                // Voice playing, accept sound already over: start only the accept sound, no new voice.
                _ctx.Logger.Info($"prophecy-client: audio: voice playing -> event '{prophecyId}' starts accept sound only (no voice)");
                StartAccept(now, "");
                return;
            }
            StartAccept(now, prophecyId);
        }
        catch (Exception ex)
        {
            if (!_audioWarned)
            {
                _audioWarned = true;
                _ctx?.Logger.Warn("prophecy-client: audio: start failed: " + ex.Message);
            }
        }
    }

    private void UpdateAudio()
    {
        if (_unloaded || _ctx == null) return;
        try
        {
            UpdateAudioNow(Environment.TickCount64);
        }
        catch (Exception ex)
        {
            if (!_audioWarned)
            {
                _audioWarned = true;
                _ctx?.Logger.Warn("prophecy-client: audio: update failed: " + ex.Message);
            }
        }
    }

    private void UpdateAudioNow(long now)
    {
        // Navali starts one second before the accept sound ends (3.0 s into the 4.0 s accept): the voice overlaps the
        // accept sound's tail instead of waiting for its very end.
        if (_audioPendingVoId.Length > 0 && now >= _audioAcceptVoAtMs)
        {
            string early = _audioPendingVoId;
            _audioPendingVoId = "";
            StartVoice(early, now);
        }
        if (_audioAcceptChannel != 0 && !AudioStillPlaying(_audioAcceptChannel, _audioAcceptNominalEndMs, now))
        {
            _audioAcceptChannel = 0;
            string pending = _audioPendingVoId;
            _audioPendingVoId = "";
            if (pending.Length > 0)
            {
                StartVoice(pending, now);
            }
        }
        if (_audioVoiceChannel != 0 && !AudioStillPlaying(_audioVoiceChannel, _audioVoiceNominalEndMs, now))
        {
            _audioVoiceChannel = 0;
        }
    }

    // Stops both audio channels and drops any pending voice-over (area transition, unload). Virtual-file registrations
    // stay: the channels are stopped, the files are kept for the next sound.
    private void StopAudioChannels(string reason)
    {
        if (_ctx == null) return;
        int accept = _audioAcceptChannel;
        int voice = _audioVoiceChannel;
        try
        {
            if (accept != 0) _ctx.Game.Audio.StopChannel(accept);
            if (voice != 0) _ctx.Game.Audio.StopChannel(voice);
        }
        catch
        {
            // ignore
        }
        _audioAcceptChannel = 0;
        _audioAcceptNominalEndMs = 0;
        _audioAcceptVoAtMs = 0;
        _audioVoiceChannel = 0;
        _audioVoiceNominalEndMs = 0;
        _audioPendingVoId = "";
        _audioOriginArea = null;
        if (accept != 0 || voice != 0)
        {
            _ctx.Logger.Info($"prophecy-client: audio: stopped channels (accept={accept}, voice={voice}) on {reason}");
        }
    }

    private bool AudioStillPlaying(int channel, long nominalEndMs, long now)
    {
        if (channel == 0) return false;
        if (now < nominalEndMs) return true;
        if (now > nominalEndMs + 2000) return false;
        try
        {
            return _ctx != null && _ctx.Game.Audio.IsChannelPlaying(channel);
        }
        catch
        {
            return false;
        }
    }

    private void StartAccept(long now, string pendingVoId)
    {
        if (_ctx == null) return;
        int index = Random.Shared.Next(3) + 1;
        string file = $"accept0{index}.ogg";
        string disk = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), SoundsDirRelativePath, file));
        int ch = PlayProphecyAudio(disk, file, _sfxVolume, "accept " + file);
        _audioPendingVoId = pendingVoId;
        if (ch > 0)
        {
            _audioAcceptChannel = ch;
            _audioAcceptNominalEndMs = now + 4000;
            // Navali starts one second before the accept sound ends (3.0 s into the 4.0 s accept): the voice overlaps the
            // accept sound's tail instead of waiting for its very end.
            _audioAcceptVoAtMs = now + 3000;
        }
        else
        {
            _audioAcceptChannel = 0;
            _audioAcceptNominalEndMs = 0;
            _audioAcceptVoAtMs = 0;
            _ctx.Logger.Warn("prophecy-client: audio: accept sound failed to start: " + disk);
            string pending = _audioPendingVoId;
            _audioPendingVoId = "";
            if (pending.Length > 0)
            {
                StartVoice(pending, now);
            }
        }
    }

    private void StartVoice(string prophecyId, long now)
    {
        if (_ctx == null) return;
        var entry = FindVoice(prophecyId);
        if (entry == null)
        {
            _ctx.Logger.Info($"prophecy-client: audio: no voice-over for '{prophecyId}' -> accept sound only");
            return;
        }
        string disk = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), VoiceDirRelativePath, entry.File));
        int ch = PlayProphecyAudio(disk, "voice/" + entry.File, _voVolume, $"voice '{prophecyId}' ({entry.File})");
        if (ch > 0)
        {
            _audioVoiceChannel = ch;
            _audioVoiceNominalEndMs = now + (long)MathF.Round(Math.Max(0.5f, entry.Duration) * 1000f);
        }
        else
        {
            _ctx.Logger.Warn("prophecy-client: audio: voice sound failed to start: " + disk);
        }
    }

    // Plays an ogg through the client's audio manager. The file is first registered as a virtual file under
    // Audio/Mods/Prophecy/... (the documented way for mod .ogg files); if that yields no channel, the disk path is tried
    // as the fallback ("resolved through the client's file overlay or disk").
    private int PlayProphecyAudio(string diskPath, string virtualRelative, float volume, string label)
    {
        if (_ctx == null) return 0;
        int ch = 0;
        string? virt = EnsureAudioRegistered(diskPath, virtualRelative);
        if (virt != null)
        {
            try { ch = _ctx.Game.Audio.PlaySoundFile(virt, Math.Clamp(volume, 0f, 1f)); }
            catch { ch = 0; }
        }
        string via = "virtual";
        if (ch <= 0)
        {
            via = "disk";
            try { ch = _ctx.Game.Audio.PlaySoundFile(diskPath, Math.Clamp(volume, 0f, 1f)); }
            catch { ch = 0; }
        }
        _ctx.Logger.Info($"prophecy-client: audio: {label} -> {(ch > 0 ? "playing" : "FAILED")} (ch={ch}, via={via}, vol={volume:0.00}, path={(virt ?? "(not registered)")})");
        return ch;
    }

    private string? EnsureAudioRegistered(string diskPath, string virtualRelative)
    {
        if (_ctx == null) return null;
        string virt = AudioVirtualPrefix + virtualRelative;
        if (_audioRegistered.Contains(virt)) return virt;
        try
        {
            if (!File.Exists(diskPath))
            {
                _ctx.Logger.Warn("prophecy-client: audio: file not found: " + diskPath);
                return null;
            }
            byte[] bytes = File.ReadAllBytes(diskPath);
            var registration = _ctx.Game.Files.RegisterVirtualFile(virt, bytes, 100);
            if (registration != null)
            {
                _audioRegistrations.Add(registration);
            }
            _audioRegistered.Add(virt);
            return virt;
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn("prophecy-client: audio: virtual file registration failed (" + virt + "): " + ex.Message);
            return null;
        }
    }

    private VoiceEntry? FindVoice(string prophecyId)
    {
        if (!_audioVoiceMapTried)
        {
            _audioVoiceMapTried = true;
            try
            {
                string path = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), VoiceMapRelativePath));
                if (File.Exists(path))
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
                    var map = new Dictionary<string, VoiceEntry>(StringComparer.OrdinalIgnoreCase);
                    if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        foreach (var prop in doc.RootElement.EnumerateObject())
                        {
                            if (prop.Value.ValueKind != System.Text.Json.JsonValueKind.Object) continue;
                            if (!prop.Value.TryGetProperty("file", out var f) || f.ValueKind != System.Text.Json.JsonValueKind.String) continue;
                            string? file = f.GetString();
                            if (string.IsNullOrWhiteSpace(file)) continue;
                            float dur = 6f;
                            if (prop.Value.TryGetProperty("dur", out var d) && d.ValueKind == System.Text.Json.JsonValueKind.Number && d.TryGetSingle(out float dd))
                            {
                                dur = dd;
                            }
                            map[prop.Name] = new VoiceEntry(file!, dur);
                        }
                    }
                    _voiceMap = map;
                    _ctx?.Logger.Info($"prophecy-client: audio: voice map loaded ({map.Count} prophecies)");
                }
                else
                {
                    _ctx?.Logger.Warn("prophecy-client: audio: voice-map.json not found at " + path + "; no voice-overs will play");
                }
            }
            catch (Exception ex)
            {
                _ctx?.Logger.Warn("prophecy-client: audio: voice map load failed: " + ex.Message);
            }
        }
        return _voiceMap != null && _voiceMap.TryGetValue(prophecyId, out var entry) ? entry : null;
    }

    // Compares chat text ignoring whitespace: trimming or wrapping between the roster, the wire and the client must not
    // stop the match, while the words themselves still have to be the prophecy's flavour.
    private static bool SameChatText(string a, string b)
    {
        static string Squash(string s)
        {
            var sb = new System.Text.StringBuilder(s.Length);
            foreach (char ch in s)
            {
                if (!char.IsWhiteSpace(ch)) sb.Append(ch);
            }

            return sb.ToString();
        }

        return string.Equals(Squash(a), Squash(b), StringComparison.Ordinal);
    }

    // ---- eye hover tooltip: name / flavour / prediction / seal cost above the hovered eye -------------------------

    // Loads data/mods/prophecy/prophecies.json into the three lookups, cached by file mtime as before. Every entry
    // keeps id / name / flavour / prediction / sealCost / mark; the old 4-entry catalogue without "id"/"mark" still
    // loads (mark falls back to the 1-based index, name lookup still works, hover falls back to the slot name).
    private void ReadProphecyCatalog()
    {
        try
        {
            string path = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), ProphecyCatalogRelativePath));
            if (!File.Exists(path))
            {
                return;
            }

            var stamp = File.GetLastWriteTimeUtc(path);
            if (_prophecyCatalogTried && stamp == _prophecyCatalogStamp)
            {
                return;
            }

            _prophecyCatalogTried = true;
            _prophecyCatalogStamp = stamp;
            string raw = File.ReadAllText(path);
            var parsed = new List<(ProphecyCatalogEntry Entry, bool ExplicitMark)>();
            using (var doc = System.Text.Json.JsonDocument.Parse(raw))
            {
                if (doc.RootElement.TryGetProperty("prophecies", out var arr) && arr.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    int index = 0;
                    foreach (var e in arr.EnumerateArray())
                    {
                        int rawIndex = index++;
                        if (e.ValueKind != System.Text.Json.JsonValueKind.Object)
                        {
                            continue;
                        }

                        string id = ReadCatalogString(e, "id");
                        string name = ReadCatalogString(e, "name");
                        if (id.Length == 0 && name.Length == 0)
                        {
                            continue;
                        }

                        string flavour = ReadCatalogString(e, "flavour");
                        string prediction = ReadCatalogString(e, "prediction");
                        int cost = e.TryGetProperty("sealCost", out var cp) && cp.TryGetInt32(out var cv) ? cv : 0;
                        int mark = 0;
                        if (e.TryGetProperty("mark", out var mp) && mp.TryGetInt32(out var mv) && mv >= 1)
                        {
                            mark = mv;
                        }

                        bool explicitMark = mark >= 1;
                        if (mark < 1)
                        {
                            mark = rawIndex + 1; // old catalogue without "mark": 1-based file index
                        }

                        parsed.Add((new ProphecyCatalogEntry(id, name, flavour, prediction, cost, mark), explicitMark));
                    }
                }
            }

            _catalogById.Clear();
            _catalogByName.Clear();
            _catalogByNameAll.Clear();
            _catalogByMark.Clear();
            foreach (var p in parsed)
            {
                if (p.Entry.Id.Length > 0)
                {
                    _catalogById[p.Entry.Id] = p.Entry; // ids are unique; an id always wins over a (duplicate) name
                }

                if (p.Entry.Name.Length > 0)
                {
                    _catalogByName[p.Entry.Name] = p.Entry; // duplicate names: last wins, and only as a fallback
                    if (!_catalogByNameAll.TryGetValue(p.Entry.Name, out var group))
                    {
                        group = new List<ProphecyCatalogEntry>();
                        _catalogByNameAll[p.Entry.Name] = group;
                    }
                    group.Add(p.Entry);
                }
            }

            // Marks: explicit "mark" values win; the 1-based file index only fills marks no entry claimed explicitly
            // (old 4-entry catalogue). Lookup order is therefore mark match first, index fallback second.
            foreach (var p in parsed)
            {
                if (p.ExplicitMark)
                {
                    _catalogByMark[p.Entry.Mark] = p.Entry;
                }
            }

            foreach (var p in parsed)
            {
                if (!p.ExplicitMark && !_catalogByMark.ContainsKey(p.Entry.Mark))
                {
                    _catalogByMark[p.Entry.Mark] = p.Entry;
                }
            }

            _ctx?.Logger.Info($"prophecy-client: prophecy catalog loaded ({parsed.Count})");
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: prophecy catalog read failed: " + ex.Message);
        }
    }

    private static string ReadCatalogString(System.Text.Json.JsonElement e, string name)
    {
        return e.TryGetProperty(name, out var p) && p.ValueKind == System.Text.Json.JsonValueKind.String ? (p.GetString() ?? "") : "";
    }

    private static List<string> WrapHoverText(string text, int maxChars)
    {
        var lines = new List<string>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return lines;
        }

        var cur = new System.Text.StringBuilder();
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (cur.Length == 0)
            {
                cur.Append(word);
            }
            else if (cur.Length + 1 + word.Length <= maxChars)
            {
                cur.Append(' ').Append(word);
            }
            else
            {
                lines.Add(cur.ToString());
                cur.Clear().Append(word);
            }
        }

        if (cur.Length > 0)
        {
            lines.Add(cur.ToString());
        }

        return lines;
    }

    // Reference look: dark translucent box, purple name, orange italic flavour, white prediction, "Seal Cost:" and the
    // cost row (5x [coin] Silver Coin). The coin is drawn by the overlay on top of this window (withCoin).
    private static string BuildHoverTooltipUi(string title, List<string> flavour, List<string> prediction, int sealCost, bool withCoin, out int height, out float coinLocalY)
    {
        const int W = HoverTooltipWidth;
        const int pad = 22;
        int textW = W - pad * 2;
        var body = new System.Text.StringBuilder();
        int y = 12;
        const string titleColour = "rgb( 165, 90, 228 )";
        const string flavourColour = "rgb( 198, 122, 52 )";
        const string predColour = "rgb( 236, 234, 230 )";
        const string labelColour = "rgb( 176, 168, 164 )";
        const string costColour = "rgb( 220, 214, 210 )";

        AppendLabel(body, "hover_title", pad, y, textW, 44, "Fonts.LargeNormalSC", titleColour, EscapeUi(title), fontSize: 36);
        y += 46;

        int f = 0;
        foreach (var line in flavour)
        {
            AppendLabel(body, "hover_f" + f++, pad, y, textW, 28, "Fonts.SmallSC", flavourColour, EscapeUi(line), italic: true, fontSize: 30);
            y += 28;
        }

        if (flavour.Count > 0)
        {
            y += 8;
        }

        int p = 0;
        foreach (var line in prediction)
        {
            AppendLabel(body, "hover_p" + p++, pad, y, textW, 32, "Fonts.NormalSC", predColour, EscapeUi(line), fontSize: 31);
            y += 31;
        }

        if (prediction.Count > 0)
        {
            y += 10;
        }

        coinLocalY = 0f;
        if (sealCost > 0)
        {
            AppendLabel(body, "hover_cost_label", pad, y, textW, 26, "Fonts.SmallSC", labelColour, "Seal Cost:", fontSize: 23);
            y += 26;
            if (withCoin)
            {
                int cy = y + 1;
                coinLocalY = cy;
                AppendLabel(body, "hover_cost_qty", 450 - 118, y + 7, 70, 30, "Fonts.SmallSC", costColour, sealCost + "x", fontSize: 26);
                AppendLabel(body, "hover_cost_name", 450 - 44, y + 7, 170, 30, "Fonts.SmallSC", costColour, "Silver Coin", fontSize: 26);
                y += 44;
            }
            else
            {
                AppendLabel(body, "hover_cost", pad, y + 5, textW, 32, "Fonts.SmallSC", costColour, sealCost + "x Silver Coin", fontSize: 26);
                y += 40;
            }
        }

        height = y + 10;
        var sb = new System.Text.StringBuilder();
        sb.Append("// Prophecy eye hover tooltip: name, flavour, prediction, seal cost.\n<DEFINITIONS>\n\nbegin Frame\n");
        sb.Append("\tid = prophecy_hover_root;\n\tlocation = 0, 0;\n\tsize = ").Append(W).Append(", ").Append(height).Append(";\n");
        sb.Append("\tvisible = true;\n\tmouse_enabled = false;\n");
        sb.Append("\tbackground_colour = argb( 215, 9, 8, 11 );\n\tpixel_border_colour = rgb( 58, 48, 38 );\n\n");
        sb.Append(body);
        sb.Append("end\n");
        return sb.ToString();
    }

    private bool EnsureCoinTexture()
    {
        if (_coinTexTried)
        {
            return _coinTex.IsValid;
        }

        _coinTexTried = true;
        try
        {
            string path = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), CoinRelativePath));
            if (!File.Exists(path))
            {
                _ctx?.Logger.Warn("prophecy-client: coin icon missing at " + path);
                return false;
            }

            _coinTex = _ctx!.Game.Overlay.CreateTextureFromPng(File.ReadAllBytes(path));
            if (!_coinTex.IsValid)
            {
                _ctx.Logger.Warn("prophecy-client: coin icon texture invalid");
                return false;
            }

            _ctx.Logger.Info("prophecy-client: coin icon overlay texture loaded (SilverObol " + (_coinTex.IsValid ? "ok" : "bad") + ")");
            return true;
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: coin icon texture failed: " + ex.Message);
            return false;
        }
    }

    private void UpdateEyeHover()
    {
        if (_ctx == null || _ui == null)
        {
            return;
        }

        bool visible = _boardWindow != null && _boardPage != null && _leftSideOpen && !_unloaded && BoardVisible();
        int hovered = -1;
        if (visible)
        {
            try
            {
                var (mx, my) = _ctx.Game.Input.MousePosition;
                float ux = mx / 0.6745f;
                float uy = (my - 1.15f) / 0.6774f;
                for (int i = 0; i < 7; i++)
                {
                    if (!_slotHasName[i])
                    {
                        continue;
                    }

                    var sl = BoardSlots[i];
                    float x0 = BoardRootX + Bx(sl[0] - 39) - 6f;
                    float y0 = BoardRootY + By(sl[1] - 39) - 6f;
                    float x1 = BoardRootX + Bx(sl[0] - 39) + Bw(78) + 6f;
                    float y1 = BoardRootY + By(sl[1] - 39) + Bh(78) + 6f;
                    if (ux >= x0 && ux <= x1 && uy >= y0 && uy <= y1)
                    {
                        hovered = i;
                        break;
                    }
                }
            }
            catch
            {
                hovered = -1;
            }
        }

        if (hovered >= 0 && hovered < 7 && _glowAnim[hovered])
        {
            // Hovering an eye stops its back-glow animation if it is still running: the eye falls back to the static .ui
            // one for the rest of this visit (the glow cycle does not resume when the mouse leaves).
            _glowAnim[hovered] = false;
            _glowAnimAge[hovered] = 0f;
            _ctx?.Logger.Info($"prophecy-client: glow animation stopped on hover (slot {hovered + 1})");
            ApplyBoardButtons();
            UpdateGlowRenderer();
        }

        if (hovered == _hoverSlot)
        {
            return;
        }

        if (hovered < 0)
        {
            _hoverSlot = -1;
            HideEyeTooltip();
            return;
        }

        _hoverSlot = hovered;
        ShowEyeTooltip(hovered);
    }

    private void ShowEyeTooltip(int slot)
    {
        try
        {
            if (slot < 0 || slot >= 7 || !_slotHasName[slot])
            {
                HideEyeTooltip();
                return;
            }

            string name = _slotNames[slot];
            if (name.Length == 0)
            {
                HideEyeTooltip();
                return;
            }

            // Slot -> catalogue entry: the slot's id from state.json "activeIds" first; fall back to the slot name (old
            // state.json without activeIds); fall back to the embedded old-4 Prophecies by name. Flavour, prediction
            // and seal cost all come from the entry that matched (the 22 roster prophecies have no client-side texts).
            string slotId = slot < _slotIds.Length ? (_slotIds[slot] ?? "") : "";
            ReadProphecyCatalog();
            ProphecyCatalogEntry? entry = null;
            string source = "none";
            if (slotId.Length > 0 && _catalogById.TryGetValue(slotId, out var byId))
            {
                entry = byId;
                source = "id";
            }
            else if (_catalogByName.TryGetValue(name, out var byName))
            {
                entry = byName;
                source = "name";
            }

            string flavour;
            string prediction;
            int sealCost;
            if (entry != null)
            {
                flavour = entry.Flavour;
                prediction = entry.Prediction;
                sealCost = entry.SealCost;
            }
            else
            {
                var embedded = Prophecies.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
                if (embedded != null)
                {
                    flavour = string.Join(" ", embedded.Flavour);
                    prediction = string.Join(" ", embedded.Prediction);
                    source = "embedded";
                }
                else
                {
                    flavour = "";
                    prediction = "";
                }

                sealCost = 0; // no catalogue entry -> no cost block, same as before
            }

            bool withCoin = _glowOverlayActive && EnsureCoinTexture();
            var flavourLines = WrapHoverText(flavour, 58);
            var predictionLines = WrapHoverText(prediction, 60);

            var sl = BoardSlots[slot];
            float ecxPx = 0.6745f * (BoardRootX + Bx(sl[0] - 39) + Bw(78) / 2f);
            float eyTopPx = 0.6774f * (BoardRootY + By(sl[1] - 39)) + 1.15f;
            float eyBottomPx = 0.6774f * (BoardRootY + By(sl[1] - 39) + Bh(78)) + 1.15f;

            string ui = BuildHoverTooltipUi(name, flavourLines, predictionLines, sealCost, withCoin, out int heightUnits, out float coinLocalY);
            float widthPx = HoverTooltipWidth * 0.6745f;
            float heightPx = heightUnits * 0.6774f;
            float px = Math.Clamp(ecxPx - widthPx / 2f, 8f, 1920f - widthPx - 8f);
            float py = eyTopPx - heightPx - 12f;
            if (py < 130f)
            {
                // Above the eye would cover the panel header / tab bar (or leave the screen): show it below instead.
                py = eyBottomPx + 14f;
            }

            py = Math.Clamp(py, 8f, 1080f - heightPx - 8f);
            float ux = px / 0.6745f;
            float uy = (py - 1.15f) / 0.6774f;

            string key = name + "|" + (entry?.Id ?? slotId) + "|" + sealCost + "|" + flavour.Length + "|" + prediction.Length + "|" + (withCoin ? "coin" : "text");
            if (key != _hoverKey || _hoverWindow == null || !_hoverWindow.IsOpen || _hoverWindowId.Length == 0)
            {
                CloseEyeTooltipWindow();
                // The tooltip must draw above the native Challenges panel: mount it next to the panel (its parent's
                // layer) rather than on the plain root, where the game's panel windows are drawn above it.
                var panel = _screens?.GetPanelControl(GamePanel.LeftSide);
                var tooltipParent = panel?.Parent ?? _ui!.GetRootControl();
                if (tooltipParent == null)
                {
                    _ctx?.Logger.Warn("prophecy-client: eye tooltip: no UI parent");
                    return;
                }

                if (_hoverTooltipSeq == 0)
                {
                    _ctx?.Logger.Info(
                        $"prophecy-client: eye tooltip parent={(panel?.Parent != null ? panel.Parent.ControlType : "<root>")} " +
                        $"parentRect={RectStr(panel?.Parent?.Rect ?? default)} panelRect={RectStr(panel?.Rect ?? default)}");
                }

                _hoverUiPath = "Metadata/UI/Mods/prophecy/ProphecyHover_" + (++_hoverTooltipSeq) + ".ui";
                _hoverUiRegistration = _ctx!.Game.Files.RegisterVirtualTextFile(_hoverUiPath, ui, 320);
                string id = "testtab_prophecy_hover_" + _hoverTooltipSeq;
                var win = _ui!.CreateWindowInto(tooltipParent, _hoverUiPath, id);
                if (win == null)
                {
                    _ctx?.Logger.Warn("prophecy-client: eye tooltip: CreateWindowInto returned no window");
                    return;
                }

                _hoverWindow = win;
                _hoverWindowId = id;
                _hoverKey = key;
            }

            _hoverWindow!.MoveTo(ux, uy);
            _hoverWindow.Visible = true;
            if (withCoin)
            {
                // Real Silver Coin item sprite (Art/2DItems/Currency/SilverObol.dds, extracted to coin.png): keep its
                // aspect, draw it in the gap between "Nx" and "Silver Coin".
                float coinW = 32f;
                float coinH = 32f;
                try
                {
                    if (_ctx!.Game.Overlay.TryGetTextureSize(_coinTex, out uint tw, out uint th) && tw > 0)
                    {
                        coinH = coinW * th / tw;
                    }
                }
                catch
                {
                    // square fallback
                }

                float cxc = 0.6745f * (ux + 450f - 40f);
                float cyc = 0.6774f * (uy + coinLocalY + 21f) + 1.15f;
                _hoverCoinPx = (cxc - coinW / 2f, cyc - coinH / 2f, cxc + coinW / 2f, cyc + coinH / 2f);
            }
            else
            {
                _hoverCoinPx = null;
            }

            UpdateGlowRenderer();
            var rr = _hoverWindow.Rect;
            _ctx?.Logger.Info(
                $"prophecy-client: eye tooltip slot={slot + 1} name='{name}' cost={sealCost} coin={(withCoin ? 1 : 0)} " +
                $"id='{slotId}' src={source} " +
                $"px=({px:0},{py:0},{widthPx:0},{heightPx:0}) rect=({rr.X},{rr.Y},{rr.Width},{rr.Height})");
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: eye tooltip failed: " + ex.GetType().Name + ": " + ex.Message);
            HideEyeTooltip();
        }
    }

    private void HideEyeTooltip()
    {
        _hoverCoinPx = null;
        if (_hoverWindow != null && _hoverWindow.IsOpen && _hoverWindow.Visible)
        {
            _hoverWindow.Visible = false;
        }

        UpdateGlowRenderer();
    }

    private void CloseEyeTooltipWindow()
    {
        try
        {
            if (_hoverWindowId.Length > 0 && _ui != null)
            {
                _ui.CloseWindow(_hoverWindowId);
            }
        }
        catch
        {
            // ignore
        }

        _hoverWindow = null;
        _hoverWindowId = "";
        _hoverKey = "";
        _hoverCoinPx = null;
        try { _hoverUiRegistration?.Dispose(); } catch { }
        _hoverUiRegistration = null;
        _hoverUiPath = "";
    }

    private static void SetBoardVisible(IUiControl? control, bool visible)
    {
        if (control == null)
        {
            return;
        }

        try
        {
            control.Visible = visible;
        }
        catch
        {
            // ignore one control
        }
    }

    // Visibility of every board element from the current state: eyes/names/SEAL only in filled slots; SEAL/SEEK only in
    // a safe area; base/hover/press strips follow the hover and press state. Runs both after a build and on every state
    // change (in place, so the window is never recreated and the board does not blink).
    private void ApplyBoardButtons()
    {
        bool safe = _boardSafe;
        int filled = 0;
        for (int i = 0; i < 7; i++)
        {
            bool has = _slotHasName[i];
            if (has)
            {
                filled++;
            }

            bool hov = safe && has && _hoverBtn == "seal" + i;
            bool prs = safe && has && _pressBtn == "seal" + i;
            // Static eyes are drawn by the game from the .ui layer; only a slot running the glow cycle is hidden in .ui
            // and drawn by the overlay (glow behind, then the orb), so the overlay does work only where it is needed.
            bool hideUiEye = _glowOverlayActive && _glowAnim[i];
            SetBoardVisible(_slotEye[i], has && !hideUiEye);
            SetBoardVisible(_sealBase[i], safe && has && !hov && !prs);
            SetBoardVisible(_sealHover[i], safe && hov && !prs);
            SetBoardVisible(_sealPress[i], safe && prs);
            SetBoardVisible(_slotSealText[i], safe && has);
            SetBoardVisible(_slotName[i], has);
        }

        bool sh = safe && _hoverBtn == "seek";
        bool sp = safe && _pressBtn == "seek";
        SetBoardVisible(_seekBase, safe && !sh && !sp);
        SetBoardVisible(_seekHover, safe && sh && !sp);
        SetBoardVisible(_seekPress, safe && sp);
        SetBoardVisible(_seekText, safe);
        SetBoardVisible(_emptyNote, filled == 0);
    }

    // State change while the board window already exists: update visibility and the name texts in place.
    private void UpdateBoardState(ProphecyBoardState st)
    {
        _boardSafe = st.Safe;
        for (int i = 0; i < 7; i++)
        {
            string name = i < st.Active.Length ? (st.Active[i] ?? "") : "";
            bool has = name.Length > 0;
            bool oldHas = _slotHasName[i];
            string id = has && i < st.ActiveIds.Length ? (st.ActiveIds[i] ?? "") : "";
            // Same slot (still filled) now holds a different prophecy (e.g. completed + re-activated while hovered):
            // drop the tooltip so the next frame resolves the new id/name instead of showing stale texts.
            if (has && oldHas && _hoverSlot == i &&
                (!string.Equals(_slotIds[i], id, StringComparison.OrdinalIgnoreCase) ||
                 !string.Equals(_slotNames[i], name, StringComparison.Ordinal)))
            {
                _hoverSlot = -1;
                HideEyeTooltip();
            }

            if (has && !oldHas && _screenShown && BoardVisible())
            {
                _glowAnim[i] = true;
                _glowAnimAge[i] = 0f;
                _ctx?.Logger.Info($"prophecy-client: glow cycle started in slot {i + 1}");
            }
            else if (!has)
            {
                _glowAnim[i] = false;
                _glowAnimAge[i] = 0f;
            }

            _slotHasName[i] = has;
            _slotNames[i] = has ? name : "";
            _slotIds[i] = has ? id : "";

            var lbl = _slotName[i];
            if (lbl != null)
            {
                try
                {
                    lbl.Text = has ? EscapeUi(name).ToUpperInvariant() : "-";
                }
                catch (Exception ex)
                {
                    _ctx?.Logger.Warn($"prophecy-client: name {i} update failed: {ex.Message}");
                }
            }

            if (!has)
            {
                if (_hoverBtn == "seal" + i)
                {
                    _hoverBtn = "";
                }

                if (_pressBtn == "seal" + i)
                {
                    _pressBtn = "";
                }
            }
        }

        _boardSig = st.Sig;
        ApplyBoardButtons();
    }

    private bool BoardVisible()
    {
        try
        {
            return _boardWindow != null && _boardWindow.Visible && _boardPage != null && _boardPage.Visible;
        }
        catch
        {
            return false;
        }
    }

    private void UpdateBoardHover()
    {
        if (_ctx == null || _boardWindow == null || _boardPage == null)
        {
            return;
        }

        string h = "";
        if (BoardVisible() && _boardSafe)
        {
            try
            {
                var (mx, my) = _ctx.Game.Input.MousePosition;
                float ux = mx / 0.6745f;
                float uy = (my - 1.15f) / 0.6774f;
                for (int i = 0; i < 7; i++)
                {
                    if (!_slotHasName[i] || _sealBase[i] == null)
                    {
                        continue;
                    }

                    var r = _sealRect[i];
                    if (ux >= r.X && ux <= r.X + r.Width && uy >= r.Y && uy <= r.Y + r.Height)
                    {
                        h = "seal" + i;
                        break;
                    }
                }

                if (h.Length == 0 && _seekBase != null)
                {
                    var r = _seekRect;
                    if (ux >= r.X && ux <= r.X + r.Width && uy >= r.Y && uy <= r.Y + r.Height)
                    {
                        h = "seek";
                    }
                }
            }
            catch
            {
                h = "";
            }
        }

        if (h == _hoverBtn)
        {
            return;
        }

        if (h != _hoverBtn)
        {
            _ctx?.Logger.Info($"prophecy-client: board hover '{_hoverBtn}' -> '{h}'");
        }

        _hoverBtn = h;
        ApplyBoardButtons();
    }

    private void PollSealedItemRightClick()
    {
        if (_ctx == null)
        {
            return;
        }

        bool down;
        try
        {
            down = (GetAsyncKeyState(0x02) & 0x8000) != 0;
        }
        catch
        {
            return;
        }

        bool rising = down && !_prevRightDown;
        _prevRightDown = down;
        if (!rising)
        {
            return;
        }

        try
        {
            var item = _ctx.Game.Hover.HoveredItem;
            if (item == null)
            {
                return;
            }

            string meta = item.MetadataPath ?? "";
            if (!string.Equals(meta, "Metadata/Items/Currency/CurrencyItemisedProphecy", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string cmd = $"/prophecy use {item.InventoryId} {item.ItemId}";
            _ctx.Game.Chat.SendLine(cmd);
            _ctx.Logger.Info($"prophecy-client: right-click sealed prophecy -> {cmd} (grid {item.GridX},{item.GridY})");
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: right-click sealed prophecy failed: " + ex.Message);
        }
    }

    private void PollBoardMouse()
    {
        if (_ctx == null)
        {
            return;
        }

        bool down;
        try
        {
            down = (GetAsyncKeyState(0x01) & 0x8000) != 0;
        }
        catch
        {
            return;
        }

        if (down == _prevMouseDown)
        {
            return;
        }

        _prevMouseDown = down;
        if (!_boardSafe || !BoardVisible())
        {
            if (_pressBtn.Length > 0)
            {
                _pressBtn = "";
                ApplyBoardButtons();
            }

            return;
        }

        if (down)
        {
            if (_hoverBtn.Length > 0)
            {
                _pressBtn = _hoverBtn;
                ApplyBoardButtons();
            }

            return;
        }

        if (_pressBtn.Length == 0)
        {
            return;
        }

        string btn = _pressBtn;
        _pressBtn = "";
        ApplyBoardButtons();
        if (btn == _hoverBtn)
        {
            string cmd = btn == "seek"
                ? "/prophecy seek"
                : "/prophecy seal " + (int.Parse(btn.Substring(4)) + 1);
            try
            {
                _ctx.Game.Chat.SendLine(cmd);
                _ctx.Logger.Info($"prophecy-client: prophecy button -> {cmd}");
            }
            catch (Exception ex)
            {
                _ctx.Logger.Warn("prophecy-client: send command failed: " + ex.Message);
            }
        }
    }

    private void OnBoardMouse(MouseEventArgs e)
    {
        if (_ctx == null || e.Button != MouseButton.Left || !_boardSafe || !BoardVisible())
        {
            return;
        }

        try
        {
            if (e.Kind == InputEventKind.Down)
            {
                if (_hoverBtn.Length == 0)
                {
                    return;
                }

                _pressBtn = _hoverBtn;
                ApplyBoardButtons();
                e.Handled = true;
            }
            else if (e.Kind == InputEventKind.Up && _pressBtn.Length > 0)
            {
                string btn = _pressBtn;
                _pressBtn = "";
                ApplyBoardButtons();
                e.Handled = true;
                if (btn == _hoverBtn)
                {
                    string cmd = btn == "seek"
                        ? "/prophecy seek"
                        : "/prophecy seal " + (int.Parse(btn.Substring(4)) + 1);
                    _ctx.Game.Chat.SendLine(cmd);
                    _ctx.Logger.Info($"prophecy-client: prophecy button -> {cmd}");
                }
            }
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn("prophecy-client: board mouse failed: " + ex.Message);
        }
    }

    private static string EscapeUi(string s)
    {
        return (s ?? "").Replace("\\", "/").Replace("\"", "'").Replace("\r", " ").Replace("\n", " ").Trim();
    }

    // { eyeCx, eyeCy, boxX0, boxY0, boxX1, boxY1 } in original 968x1028 units (the marked 2.3.0 reference layout).
    // ScrollCenters: vertical centers of the painted scroll ribbons in ProphecyBg (measured from the board art), so
    // the name is centred on the scroll itself, not on the hand-drawn yellow box.
    private static readonly float[] BoardScrollCenters = { 302.5f, 389f, 390f, 630f, 627f, 871.5f, 872.5f };
    private static readonly int[][] BoardSlots =
    {
        new[] { 483, 203, 364, 279, 609, 327 },
        new[] { 268, 288, 144, 365, 389, 413 },
        new[] { 699, 288, 573, 365, 818, 413 },
        new[] { 216, 535, 92, 613, 337, 662 },
        new[] { 751, 535, 627, 608, 872, 657 },
        new[] { 348, 778, 223, 856, 468, 904 },
        new[] { 620, 777, 501, 856, 746, 904 },
    };

    // Everything on the board is placed by one reference mapping (original units -> UI units):
    //   rootX + x*Sx = 10.4 + 1.0037*x,  rootY + y*Sy = 205.7 + 0.9899*y
    // chosen so that all marked eyes / text boxes / buttons land on the same pixels as the reference screenshot
    // (px = 0.677*x+7, py = 0.6706*y+140.5 there). The yellow boxes are the unified name boundary: every name label
    // is exactly its box (245x48 units), text centred; the long name wraps inside that same box and nothing is
    // positioned per name by hand. Eyes/names/SEAL still exist only for slots that hold a prophecy (dynamic zone).
    private static int Bx(int v) => (int)Math.Round(v * BoardSx);
    private static int By(int v) => (int)Math.Round(v * BoardSy);
    private static int Bw(int v) => (int)Math.Round(v * BoardSx);
    private static int Bh(int v) => (int)Math.Round(v * BoardSy);

    private static string BuildProphecyBoardUi(string[] slots, int coins)
    {
        const string sealText = "rgb( 218, 200, 242 )";
        const string nameText = "rgb( 28, 16, 12 )";

        var sb = new System.Text.StringBuilder();
        sb.Append("// Prophecies tab: original 2.3.0 board at the reference mapping. All seven slots are built once and\n");
        sb.Append("// toggled in place (eyes/names/SEAL visible only for slots that hold a prophecy), so state changes never\n");
        sb.Append("// recreate the window and nothing flickers.\n");
        sb.Append("<DEFINITIONS>\n\n");
        sb.Append("begin Frame\n");
        sb.Append("\tid = prophecy_board_root;\n");
        sb.Append("\tlocation = 0, 0;\n");
        sb.Append("\tsize = ").Append(BoardW).Append(", ").Append(BoardH).Append(";\n");
        sb.Append("\tvisible = true;\n");
        sb.Append("\tmouse_enabled = false;\n\n");

        sb.Append("\tbegin Frame\n");
        sb.Append("\t\tid = board_bg;\n");
        sb.Append("\t\tlocation = 0, 0;\n");
        sb.Append("\t\tsize = ").Append(BoardW).Append(", ").Append(BoardH).Append(";\n");
        sb.Append("\t\tbackground = \"Art/2DArt/UIImages/Mods/Prophecy/ProphecyBg\", stretch;\n");
        sb.Append("\t\tmouse_enabled = false;\n");
        sb.Append("\tend\n\n");

        int filled = 0;
        for (int i = 0; i < 7; i++)
        {
            string name = i < slots.Length ? (slots[i] ?? "") : "";
            bool has = name.Length > 0;
            if (has)
            {
                filled++;
            }

            var sl = BoardSlots[i];
            int cx = sl[0], cy = sl[1], x0 = sl[2], y0 = sl[3], x1 = sl[4], y1 = sl[5];

            // the eye orb (glow is off for now; it is dynamic and comes back with the mod core)
            sb.Append("\tbegin Frame\n");
            sb.Append("\t\tid = eye").Append(i).Append(";\n");
            sb.Append("\t\tlocation = ").Append(Bx(cx - 39)).Append(", ").Append(By(cy - 39)).Append(";\n");
            sb.Append("\t\tsize = ").Append(Bw(78)).Append(", ").Append(Bh(78)).Append(";\n");
            sb.Append("\t\tbackground = \"Art/2DArt/UIImages/Mods/Prophecy/ProphecyEye\", stretch;\n");
            sb.Append("\t\tvisible = ").Append(has ? "true" : "false").Append(";\n");
            sb.Append("\t\tmouse_enabled = false;\n");
            sb.Append("\tend\n\n");

            // SEAL strip: base (button2, like SEEK), hover (button1), press (button3), then the label on top
            int bx = Bx(cx - 57), by = By(cy - 77), bw = Bw(115), bh = Bh(33);
            sb.Append("\tbegin Frame\n");
            sb.Append("\t\tid = seal").Append(i).Append("_base;\n");
            sb.Append("\t\tlocation = ").Append(bx).Append(", ").Append(by).Append(";\n");
            sb.Append("\t\tsize = ").Append(bw).Append(", ").Append(bh).Append(";\n");
            sb.Append("\t\tbackground = \"Art/2DArt/UIImages/Mods/Prophecy/ProphecyBtnSeek\", stretch;\n"); // button2 by default, like SEEK
            sb.Append("\t\tvisible = ").Append(has ? "true" : "false").Append(";\n");
            sb.Append("\t\tmouse_enabled = false;\n");
            sb.Append("\tend\n\n");
            sb.Append("\tbegin Frame\n");
            sb.Append("\t\tid = seal").Append(i).Append("_hover;\n");
            sb.Append("\t\tlocation = ").Append(bx).Append(", ").Append(by).Append(";\n");
            sb.Append("\t\tsize = ").Append(bw).Append(", ").Append(bh).Append(";\n");
            sb.Append("\t\tbackground = \"Art/2DArt/UIImages/Mods/Prophecy/ProphecyBtnHover\", stretch;\n");
            sb.Append("\t\tvisible = false;\n");
            sb.Append("\t\tmouse_enabled = false;\n");
            sb.Append("\tend\n\n");
            sb.Append("\tbegin Frame\n");
            sb.Append("\t\tid = seal").Append(i).Append("_press;\n");
            sb.Append("\t\tlocation = ").Append(bx).Append(", ").Append(by).Append(";\n");
            sb.Append("\t\tsize = ").Append(bw).Append(", ").Append(bh).Append(";\n");
            sb.Append("\t\tbackground = \"Art/2DArt/UIImages/Mods/Prophecy/ProphecyBtnSeal\", stretch;\n");
            sb.Append("\t\tvisible = false;\n");
            sb.Append("\t\tmouse_enabled = false;\n");
            sb.Append("\tend\n\n");
            AppendLabel(sb, "seal" + i + "_text", bx, by, bw, bh, "Fonts.SmallSC", sealText, "SEAL", fontSize: 20, visible: has);

            // the name lives inside the yellow box of the marked layout (same box size for every slot);
            // one rule for every name: the first line sits on the same reference line (yellow box top - 6 px), inside the
            // same yellow box (245x48 units); if the name is too wide for the box it wraps and the block starts one
            // line higher so the first line stays on that line (no per-name positions).
            int nameTop = has && EstimateNameWidth(name) > 160f ? BoardNameTopWrapped : BoardNameTop;
            AppendLabel(sb, "name" + i, Bx(x0), By(y0 + nameTop), Bw(x1 - x0), 48, "Fonts.NormalSC", nameText,
                has ? EscapeUi(name).ToUpperInvariant() : "-", fontSize: 23, visible: has);
        }

        AppendLabel(sb, "empty_note", Bx(300), By(470), Bw(360), Bh(40), "Fonts.NormalSC", nameText, "No active prophecies", fontSize: 28, visible: filled == 0);

        // SEEK strip at the bottom centre: base = seek strip (button2), hover = button1, press = button3
        int sx = Bx(427), sy = By(933), sw = Bw(112), sh = Bh(36);
        sb.Append("\tbegin Frame\n");
        sb.Append("\t\tid = seek_base;\n");
        sb.Append("\t\tlocation = ").Append(sx).Append(", ").Append(sy).Append(";\n");
        sb.Append("\t\tsize = ").Append(sw).Append(", ").Append(sh).Append(";\n");
        sb.Append("\t\tbackground = \"Art/2DArt/UIImages/Mods/Prophecy/ProphecyBtnSeek\", stretch;\n");
        sb.Append("\t\tmouse_enabled = false;\n");
        sb.Append("\tend\n\n");
        sb.Append("\tbegin Frame\n");
        sb.Append("\t\tid = seek_hover;\n");
        sb.Append("\t\tlocation = ").Append(sx).Append(", ").Append(sy).Append(";\n");
        sb.Append("\t\tsize = ").Append(sw).Append(", ").Append(sh).Append(";\n");
        sb.Append("\t\tbackground = \"Art/2DArt/UIImages/Mods/Prophecy/ProphecyBtnHover\", stretch;\n");
        sb.Append("\t\tvisible = false;\n");
        sb.Append("\t\tmouse_enabled = false;\n");
        sb.Append("\tend\n\n");
        sb.Append("\tbegin Frame\n");
        sb.Append("\t\tid = seek_press;\n");
        sb.Append("\t\tlocation = ").Append(sx).Append(", ").Append(sy).Append(";\n");
        sb.Append("\t\tsize = ").Append(sw).Append(", ").Append(sh).Append(";\n");
        sb.Append("\t\tbackground = \"Art/2DArt/UIImages/Mods/Prophecy/ProphecyBtnSeal\", stretch;\n");
        sb.Append("\t\tvisible = false;\n");
        sb.Append("\t\tmouse_enabled = false;\n");
        sb.Append("\tend\n\n");
        AppendLabel(sb, "seek_text", sx, sy, sw, sh, "Fonts.SmallSC", sealText, "SEEK", fontSize: 22);

        sb.Append("end\n");
        return sb.ToString();
    }

    private static string BuildTabHeaderUi(int w, int h)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("// Prophecies tab header: reference-style purple rounded tab with lavender title, drawn over the native tab button.\n");
        sb.Append("<DEFINITIONS>\n\n");
        sb.Append("begin Frame\n");
        sb.Append("\tid = prophecy_tab_header;\n");
        sb.Append("\tsize = ").Append(w).Append(", ").Append(h).Append(";\n");
        sb.Append("\tvisible = true;\n");
        sb.Append("\tmouse_enabled = false;\n");
        sb.Append("\tbackground = \"Art/2DArt/UIImages/Mods/Prophecy/ProphecyTabBg\", stretch;\n\n");
        AppendLabel(sb, "prophecy_tab_header_label", 0, 0, w, h, "Fonts.Normal", "rgb( 201, 183, 240 )", "Prophecies", fontSize: 27);
        sb.Append("end\n");
        return sb.ToString();
    }

    /// <summary>Index of the first visible tab button that carries our title, or -1 when the native strip has none.
    /// After an area transition the game rebuilds the strip and leaves the runtime-added tab hidden (its label is
    /// still in the tree, which is why a plain text search is not enough).</summary>
    private static int FindVisibleTabIndex(IUiControl tabContainer)
    {
        try
        {
            var buttons = FindById(tabContainer, "buttons_container", 0);
            if (buttons == null)
            {
                return -1;
            }

            int index = 0;
            foreach (var child in buttons.Children)
            {
                if (child.Visible && FindControlWithText(child, TabTitle) != null)
                {
                    return index;
                }

                index++;
            }
        }
        catch
        {
            // ignore tree read errors
        }

        return -1;
    }

    private static IUiControl? FindControlWithText(IUiControl node, string text)
    {
        if (string.Equals(node.ControlType, "Label", StringComparison.OrdinalIgnoreCase) &&
            string.Equals((node.Text ?? "").Trim(), text, StringComparison.OrdinalIgnoreCase))
        {
            return node;
        }

        foreach (var child in node.Children)
        {
            var found = FindControlWithText(child, text);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private void EnsureTabHeader(string reason)
    {
        if (_ctx == null || _ui == null || _nativeTabs == null || _screens == null)
        {
            return;
        }

        try
        {
            var container = FindById((IUiControl)_nativeTabs, "buttons_container", 0);
            if (container == null)
            {
                _ctx.Logger.Warn($"prophecy-client: [{reason}] tab header: buttons_container not found");
                return;
            }

            IUiControl? button = null;
            IUiControl? nativeLabel = null;
            int idx = 0;
            foreach (var child in container.Children)
            {
                var lbl = FindControlWithText(child, TabTitle);
                var cr0 = child.Rect;
                if (!_nativeTabDumpDone)
                {
                    try
                    {
                        _ctx.Logger.Info(
                            $"prophecy-client: [{reason}] tab child[{idx}] visible={child.Visible} rect=({cr0.X:F1},{cr0.Y:F1},{cr0.Width:F1},{cr0.Height:F1}) " +
                            $"text='{(lbl != null ? (lbl.Text ?? "") : "")}'");
                    }
                    catch { }
                    if (child.Visible)
                    {
                        int tabBudget = 90;
                        DumpNativeTabButton(child, reason + "/tabbtn" + idx, 0, 5, ref tabBudget);
                    }
                }
                idx++;
                if (lbl != null && child.Visible)
                {
                    button = child;
                    nativeLabel = lbl;
                }
            }
            _nativeTabDumpDone = true;

            if (button == null)
            {
                // Never draw our header over a native tab that is not ours; without a visible Prophecies button the
                // native strip is left alone (attach adds a fresh tab when the native window dropped ours).
                _ctx.Logger.Warn($"prophecy-client: [{reason}] tab header: no visible '{TabTitle}' tab button; skipping header");
                return;
            }

            var panel = _screens.GetPanelControl(GamePanel.LeftSide);
            if (panel == null)
            {
                _ctx.Logger.Warn($"prophecy-client: [{reason}] tab header: no LeftSide panel");
                return;
            }

            var br = button.Rect;
            var pr = panel.Rect;
            float ox = br.X - pr.X;
            float oy = br.Y - pr.Y;
            float bw = br.Width;
            float bh = br.Height;
            if (bw < 30f || bh < 14f || bw > 600f || bh > 120f)
            {
                _ctx.Logger.Warn($"prophecy-client: [{reason}] tab header: unexpected button rect ({br.X},{br.Y},{bw},{bh}) panel=({pr.X},{pr.Y},{pr.Width},{pr.Height})");
                return;
            }

            // Colours are applied through the LECE AddTab(title, iconPath, hidden, backgroundColor, foregroundColor)
            // overload: dark purple background #311E54 + lavender caption #C9B7F0, like the reference photo.
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn($"prophecy-client: [{reason}] tab header failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>Dark purple tint sampled from the reference photo (dominant fill #311E54).</summary>
    private const uint TabTintArgb = 0xFF311E54u;
    /// <summary>Text colour in the selected state (+0x334), set to the lavender from the reference photo (#C9B7F0).</summary>
    private const uint TabTint2Argb = 0xFFC9B7F0u;

    /// <summary>
    /// Live native TabButton layout (3.29.3d, inspected on the Bestiary / Challenges / Achievements buttons):
    ///   +0x330  ARGB tint: stock tabs 0xFF7C5436 (brown), Bestiary 0xFF25A315 (green)
    ///   +0x334  high dword/flags: stock 0, Bestiary 0xFFFFFFFF
    ///   +0x340  style flags: stock 0, Bestiary 0x100
    ///   +0x1EC  alpha/end: stock 0xFFD8, Bestiary 0xFFFF
    /// Only our own runtime-added button is touched; stock tabs are never modified. The text is left completely
    /// untouched so the native label keeps its plain caption.
    /// </summary>
    private void ApplyNativeTabTint(IUiControl button, string reason)
    {
        if (_ctx == null || button == null)
        {
            return;
        }

        nint h = button.NativeHandle;
        if (h == 0 || h == _tintedTabHandle)
        {
            return;
        }

        try
        {
            var raw = _ctx.Raw;
            // +0x330: dark purple ARGB. +0x334: experimental second colour, set to red (was 0xFFFFFFFF on Bestiary).
            raw.Write<uint>((nint)((long)h + 0x330), TabTintArgb);
            raw.Write<uint>((nint)((long)h + 0x334), TabTint2Argb);
            // +0x340 restored to Bestiary's 0x100 (0 made no difference). +0x1EC stays Bestiary's 0xFFFF.
            raw.Write<int>((nint)((long)h + 0x340), 0x100);
            raw.Write<ushort>((nint)((long)h + 0x1EC), 0xFFFF);
            _tintedTabHandle = h;
            _ctx.Logger.Info(
                $"prophecy-client: [{reason}] native tab tinted: +0x330=#{TabTintArgb & 0xFFFFFF:X6} (dark purple), " +
                $"+0x334=#{TabTint2Argb & 0xFFFFFF:X6} (lavender text), +0x1EC=0xFFFF, +0x340=0x0100 button=0x{h:X}");
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn($"prophecy-client: [{reason}] native tab tint failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private void EnsureContent(IUiControl page, float pageWidth, float pageHeight)
    {
        if (_ctx == null || _ui == null)
        {
            return;
        }

        try
        {
            // Drop bare controls created by earlier builds (invisible without .ui styles).
            foreach (var legacy in new[] { "testtab.label", "testtab_body", "testtab_text", "testtab_button" })
            {
                var oldControl = FindById(page, legacy, 0);
                if (oldControl == null)
                {
                    continue;
                }

                try
                {
                    oldControl.Destroy();
                    _ctx.Logger.Info($"prophecy-client: removed legacy control '{legacy}'");
                }
                catch (Exception ex)
                {
                    _ctx.Logger.Warn($"prophecy-client: destroy legacy '{legacy}' failed: {ex.Message}");
                }
            }

            // Old prophecy page window (from earlier builds of this mod) is not used anymore.
            var oldRoot = FindById(page, "testtab_page", 0);
            if (oldRoot != null)
            {
                try { _ui.CloseWindow(oldRoot.Id); } catch { }
                try { oldRoot.Destroy(); } catch { }
            }

            try
            {
                foreach (var child in page.Children)
                {
                    var cid = child.Id ?? "";
                    if (cid.StartsWith("testtab_prophecy_board_", StringComparison.Ordinal) && cid != _boardWindowId)
                    {
                        try { _ui.CloseWindow(cid); } catch { }
                    }
                }
            }
            catch
            {
                // ignore stale cleanup
            }

            _nativePage = page;
            var st = ReadProphecyState();
            EnsureBoardWindow(page, st);
            EnsureTabHeader("content");
        }
        catch (Exception ex)
        {
            _ctx.Logger.Error("prophecy-client: EnsureContent failed", ex);
        }
    }
    private void LogControl(string tag, IUiControl c)
    {
        if (_ctx == null)
        {
            return;
        }

        try
        {
            var r = c.Rect;
            var props = new System.Text.StringBuilder();
            foreach (var kv in c.Properties)
            {
                if (props.Length > 220)
                {
                    props.Append("...");
                    break;
                }

                props.Append(kv.Key).Append('=').Append(kv.Value).Append(';');
            }

            _ctx.Logger.Info(
                $"prophecy-client: {tag}: type={c.ControlType} id='{c.Id}' native=0x{c.NativeHandle:X} " +
                $"rect=({r.X},{r.Y},{r.Width},{r.Height}) visible={c.Visible} children={c.Children.Count} props=[{props}]");
        }
        catch (Exception ex)
        {
            _ctx.Logger.Warn($"prophecy-client: LogControl({tag}) failed: {ex.Message}");
        }
    }

    private void SelectTabForced(ITabContainer tabs, int index)
    {
        try
        {
            int count = SafeTabCount(tabs);
            if (count <= 1 || index < 0 || index >= count)
            {
                _ctx?.Logger.Info($"prophecy-client: cannot select index {index} of {count}");
                return;
            }

            int current = SafeActiveTab(tabs);
            if (current == index)
            {
                int alt = index == 0 ? 1 : 0;
                tabs.SelectTab(alt);
            }

            tabs.SelectTab(index);
            _ctx?.Logger.Info($"prophecy-client: selected tab index {index} (was {current}, count={count})");
        }
        catch (Exception ex)
        {
            _ctx?.Logger.Warn($"prophecy-client: select tab {index} failed: {ex.Message}");
        }
    }

    private static int SafeTabCount(ITabContainer tabs)
    {
        try
        {
            return tabs.TabCount;
        }
        catch
        {
            return -1;
        }
    }

    private static int SafeActiveTab(ITabContainer tabs)
    {
        try
        {
            return tabs.ActiveTabIndex;
        }
        catch
        {
            return -1;
        }
    }

    /// <summary>Depth-first search for the game's own TabContainer inside the panel.</summary>
    private static IUiControl? FindFirstTabContainer(IUiControl node, int depth)
    {
        if (depth > 5)
        {
            return null;
        }

        foreach (var child in node.Children)
        {
            if (child.NativeHandle != 0 &&
                string.Equals(child.ControlType, "TabContainer", StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }

            var found = FindFirstTabContainer(child, depth + 1);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private static bool SubtreeHasText(IUiControl node, string needle, int depth)
    {
        if (depth > 6)
        {
            return false;
        }

        foreach (var child in node.Children)
        {
            var text = child.Text;
            if (!string.IsNullOrWhiteSpace(text) &&
                text.Trim().Equals(needle, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (SubtreeHasText(child, needle, depth + 1))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads the panel's own header title, e.g. "World" or "Challenges".</summary>
    private static string PanelTitle(IUiControl panel)
    {
        foreach (var child in panel.Children)
        {
            if (string.Equals(child.Id, "label_title", StringComparison.OrdinalIgnoreCase))
            {
                return child.Text;
            }
        }

        return string.Empty;
    }

    private void ScheduleRetry(string reason)
    {
        if (_unloaded || _ctx == null || _retries >= 6)
        {
            return;
        }

        _retries++;
        var delay = TimeSpan.FromMilliseconds(250.0 * _retries);
        _ctx.Scheduler.RunAfter(delay, () =>
        {
            if (!_unloaded && _nativeTabs == null && _ownTabs == null)
            {
                TryAttach(reason + "/retry" + _retries);
            }
        });
    }

    private void ForgetAll()
    {
        CloseAllProphecyCards();
        CloseEyeTooltipWindow();
        _hoverSlot = -1;
        try { if (_boardWindowId.Length > 0 && _ui != null) { _ui.CloseWindow(_boardWindowId); } } catch { }
        _boardWindow = null;
        _boardWindowId = "";
        _boardPath = "";
        _boardPage = null;
        _boardSig = "";
        _leftSideOpen = false;
        _screenShown = false;
        _glowOverlayActive = false;
        for (int i = 0; i < 7; i++)
        {
            _slotHasName[i] = false;
            _glowAnim[i] = false;
            _glowAnimAge[i] = 0f;
        }
        try { _boardRegistration?.Dispose(); } catch { }
        _boardRegistration = null;
        foreach (var reg in _tabHeaderRegistrations.Values) { try { reg.Dispose(); } catch { } }
        _tabHeaderRegistrations.Clear();
        _tabHeaderPaths.Clear();
        _nativeTabs = null;
        _tintedTabHandle = 0;
        _nativeTabDumpDone = false;
        _nativePage = null;
        _ownTabs = null;
        _panelHandle = 0;
        _rootHandle = 0;
        _containerHandle = 0;
        _pageHandle = 0;
        UpdateGlowRenderer();
    }

    private void Unsubscribe()
    {
        if (!_subscribed || _screens == null)
        {
            return;
        }

        _subscribed = false;
        try
        {
            _screens.ScreenChanged -= OnScreenChanged;
            _screens.HudChanged -= OnHudChanged;
        }
        catch
        {
            // ignore
        }
    }

    private sealed class ActionDisposable(Action action) : IDisposable
    {
        private Action? _action = action;

        public void Dispose()
        {
            var act = _action;
            _action = null;
            act?.Invoke();
        }
    }
}


