using System.Buffers.Binary;
using System.Text.Json;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Necropolis.Client;

/// <summary>LanternPreEntry tells the server this client shows the Lantern before an area, so it may hold moves for it.</summary>
public sealed record ClientReady(bool LanternPreEntry = true);
public sealed record VisitNecropolis();
/// <summary>The Tome's selection: the item type, the grave it is open on (its connected corpses make the craft) and a chosen base.</summary>
public sealed record SelectItemType(string ItemType, int Slot = -1, string? BaseId = null);
public sealed record BuryCorpse(int CorpseId, int Slot);
public sealed record ExhumeCorpse(int Slot);
public sealed record ItemiseCorpse(int CorpseId);
public sealed record CollectGroundCorpse(int Id);
public sealed record ItemiseGroundCorpse(int Id);
public sealed record GroundCorpseDto(int Id, uint Entity, int X, int Y, string Name, string Family, int Level, string Mod);
public sealed record CremateCorpse(int CorpseId);
public sealed record ExorciseCraft(string ItemType, int Slot = -1, string? BaseId = null);
public sealed record TomeBaseDto(string Id, string Name, int Level);
public sealed record SwapLantern(int A, int B);
public sealed record ApplyAllflame(int Slot, string? ItemId = null);
public sealed record EnterArea();
public sealed record PreviewLantern(int Area);
public sealed record DoorDto(uint Id, int Area, string Name);
public sealed record CancelLantern();
public sealed record EmberDto(string ItemId, string Name, string Desc, int Count, int Level, string Art, string Where);
public sealed record OpenLanternMsg(bool PreEntry);

public sealed record CorpseDto(int Id, string Name, string Family, int Level, string Mod);
public sealed record GraveDto(int Slot, int Id, string Name, string Family, int Level, string Mod);
public sealed record LanternSlotDto(int Index, string Pack, string ModName, string ModDesc, bool Devoted, int Tier, string Allflame, string AllflameDesc,
    string PackIcon = "", string PackDesc = "", string AllflameIcon = "", string AllflameArt = "", string TierName = "", string[]? Implicits = null);
public sealed record SummaryDto(
    int Buried, int Ilvl, int Explicits, int Quality, int TierAll,
    int Fracture, int Split, int Mirror, int ExtraItem, int MinLinks, bool Corrupt,
    string SpecialBase, string Influence,
    Dictionary<string, int>? TagMore, Dictionary<string, int>? TagRarer, int IlvlBonus = 0);

public sealed record NecropolisState(
    bool InHub,
    bool InCombat,
    string AreaId,
    string SelectedItemType,
    int MaxMorgue,
    int TotalCrafted,
    CorpseDto[] Morgue,
    GraveDto[] Graves,
    SummaryDto Summary,
    LanternSlotDto[] Lantern,
    uint[]? GraveObjects = null,
    bool PreEntry = false,
    string LanternArea = "",
    int LanternLevel = 0,
    EmberDto[]? Embers = null,
    DoorDto[]? Doors = null,
    string SelectedBase = "",
    int TomeSlot = -1,
    TomeBaseDto[]? TomeBases = null,
    string UniqueCraft = "",
    GroundCorpseDto[]? GroundCorpses = null);

public sealed record OpenGraveyardMsg(int Slot);
public sealed record OpenMorgueMsg;

/// <summary>
/// Necropolis (3.24) LECE Client Mod:
/// 1. Patches <c>Data/SpecialMapPins.datc64</c> in memory via <see cref="IFileOverlayService"/> so row 8 (Necropolis) is
///    no longer hidden (<c>+0x3a</c>). The World panel (<c>0x140aa80af</c>) still shows that pin only with league quest flag
///    419 and league category 52, which the server sends in the Necropolis league; clicking it sends C→S <c>0x0180</c>.
/// 2. Draws the Necropolis UI in the retail style (see NecropolisRetailUi.cs): the Lantern of Arimor HUD button and
///    window, grave labels above the in-world headstones, the Necropolis Grave window, the Tome of Arimor and the Morgue.
/// </summary>
public sealed partial class NecropolisClientMod : IClientMod
{
    const OverlayWindowFlags NoKeys = OverlayWindowFlags.NoNavInputs | OverlayWindowFlags.NoNavFocus | OverlayWindowFlags.NoFocusOnAppearing;
    const int GraveRows = 8;
    const int GraveCols = 11;

    IClientContext? _ctx;
    /// <summary>The server message handlers, released on unload so a client hot reload leaves no delegate behind.</summary>
    readonly List<IDisposable> _netSubscriptions = [];
    NecropolisState? _state;
    bool _live;
    float _liveIn = -1f;
    /// <summary>World labels wait this long after entering an area: the loading screen is still up when the area is entered.</summary>
    float _labelsIn;
    /// <summary>After entering an area, world labels also wait for the HUD to show (it is not up during the loading screen).</summary>
    bool _labelsWaitHud;
    int _selectedCorpseId = -1;
    IDisposable? _overlayHandle;
    IDisposable? _menuHandle;
    IDisposable? _pinOverlayHandle;
    IDisposable? _pinBalanceOverlayHandle;
    bool _drawFaultLogged;

    const float GraveIconRange = 900f;       // filled-grave labels: world units from the player (~80 grid cells)
    const float EmptyGraveIconRange = 380f;  // empty-grave bury icons only near the player (~35 grid cells)
    const float GraveIconLift = 70f;      // px (at 1080p) above the headstone's base

    bool _graveSpotLogged;
    readonly Dictionary<int, WorldPosition3D> _graveSpots = [];
    uint[] _graveSpotsFor = [];

    public void Load(IClientContext ctx)
    {
        _ctx = ctx;

        // 0. Keep Allflame Ember popups from crashing the client (see FixPackChanceFormat).
        FixPackChanceFormat(ctx);

        // 1. Patch Data/SpecialMapPins.datc64 & Data/Balance/SpecialMapPins.datc64 so row 8 (Necropolis) is visible in all leagues
        PatchSpecialMapPins(ctx);

        // 3. Register server -> client state handlers
        _netSubscriptions.Add(ctx.Net.OnGameThread<NecropolisState>(s =>
        {
            _state = s;
            _live = true;
        }, "NecropolisState"));
        _netSubscriptions.Add(ctx.Net.OnGameThread<OpenLanternMsg>(msg =>
        {
            Open(View.Lantern);
            _live = true;
        }, "OpenLantern"));
        _netSubscriptions.Add(ctx.Net.OnGameThread<OpenGraveyardMsg>(msg =>
        {
            Open(View.Grave, msg.Slot);
            _live = true;
        }, "OpenGraveyard"));
        _netSubscriptions.Add(ctx.Net.OnGameThread<OpenMorgueMsg>(_ =>
        {
            Open(View.Morgue);
            _live = true;
        }, "OpenMorgue"));
        ctx.Net.HandshakeCompleted += OnHandshakeCompleted;

        // 3. Lifecycle hooks
        ctx.Game.Lifecycle.AreaEntered += OnAreaEntered;
        ctx.Game.Lifecycle.AreaLeft += OnAreaLeft;
        ctx.Game.Lifecycle.Disconnected += OnDisconnected;
        ctx.Game.Lifecycle.Frame += OnFrame;

        // 4. Register HUD menu entry & overlay renderer
        try
        {
            _menuHandle = ctx.Game.Screens.RegisterHudMenuEntry(
                "necropolis_menu",
                "Necropolis",
                "Open the Lantern of Arimor or the Necropolis Morgue",
                ToggleHud);
        }
        catch (Exception ex)
        {
            ctx.Logger.Warn($"necropolis: RegisterHudMenuEntry skipped: {ex.Message}");
        }

        _overlayHandle = ctx.Game.Overlay.RegisterRenderer("necropolis_ui", Draw, 0, true);
        ctx.Logger.Info("necropolis: client mod loaded (alwaysDraw=true)");
    }

    public void Unload()
    {
        if (_ctx is { } ctx)
        {
            ctx.Net.HandshakeCompleted -= OnHandshakeCompleted;
            ctx.Game.Lifecycle.AreaEntered -= OnAreaEntered;
            ctx.Game.Lifecycle.AreaLeft -= OnAreaLeft;
            ctx.Game.Lifecycle.Disconnected -= OnDisconnected;
            ctx.Game.Lifecycle.Frame -= OnFrame;
        }
        foreach (var subscription in _netSubscriptions) subscription.Dispose();
        _netSubscriptions.Clear();
        _monsterPacksOverlayHandle?.Dispose();
        _monsterPacksOverlayHandle = null;
        _overlayHandle?.Dispose();
        _menuHandle?.Dispose();
        _pinOverlayHandle?.Dispose();
        _pinBalanceOverlayHandle?.Dispose();
        _artTried = false;
        _graveSpots.Clear();
        _overlayHandle = null;
        _menuHandle = null;
        _pinOverlayHandle = null;
        _pinBalanceOverlayHandle = null;
        _ctx = null;
    }

    // The item popup of an Allflame Ember prints its pack's "chance to contain Extra Monster" (MonsterPacks
    // BossMonsterSpawnChance) when it is neither 0 nor 100, through a client routine that hands fmt "{:+d}%" an argument
    // typed unsigned: fmt throws "format specifier requires signed argument" and the client dies as soon as such an Ember
    // is shown. Eight Ember packs have such a chance (the five Gemlings' and the Frogs' 50, the Currency and Totem packs'
    // 20). The client's own copy of MonsterPacks (a LECE virtual file) gives them 0, so the popup leaves the line out; the
    // server spawns from its own data, so the packs keep their real chance in game.
    static readonly (int Row, int Chance)[] EmberPackChances =
        [(3001, 50), (3002, 50), (3003, 50), (3004, 50), (3005, 50), (3008, 50), (3094, 20), (3095, 20)];
    const int BossChanceOffset = 36;   // MonsterPacks: Id, i32, WorldAreasKeys[], MinCount, MaxCount, BossMonsterSpawnChance
    IDisposable? _monsterPacksOverlayHandle;

    void FixPackChanceFormat(IClientContext ctx)
    {
        const string path = "Data/MonsterPacks.datc64";
        try
        {
            var raw = ctx.Game.Files.ReadAllBytes(path);
            if (raw is null || raw.Length < 16) { ctx.Logger.Warn($"necropolis: {path} not present; Ember popup fix skipped"); return; }
            byte[] data = raw.ToArray();
            int rows = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(0, 4));
            int sep = data.AsSpan(4).IndexOf(stackalloc byte[] { 0xBB, 0xBB, 0xBB, 0xBB, 0xBB, 0xBB, 0xBB, 0xBB });
            if (rows <= 0 || sep < 0 || sep % rows != 0) { ctx.Logger.Warn($"necropolis: {path} layout not recognised; Ember popup fix skipped"); return; }
            int stride = sep / rows, changed = 0;
            foreach (var (row, chance) in EmberPackChances)
            {
                int at = 4 + row * stride + BossChanceOffset;
                if (row >= rows || BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(at, 4)) != chance) continue;   // another build
                BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(at, 4), 0);
                changed++;
            }
            if (changed == 0) { ctx.Logger.Warn($"necropolis: {path} Ember packs not found; Ember popup fix skipped"); return; }
            _monsterPacksOverlayHandle = ctx.Game.Files.RegisterVirtualFile(path, data);
            ctx.Logger.Info($"necropolis: Ember popup fix: {changed} Ember pack chance(s) hidden in {path}");
        }
        catch (Exception ex)
        {
            ctx.Logger.Warn($"necropolis: Ember popup fix failed: {ex.Message}");
        }
    }

    void PatchSpecialMapPins(IClientContext ctx)
    {
        _pinOverlayHandle = PatchOneSpecialMapPins(ctx, "Data/SpecialMapPins.datc64");
        _pinBalanceOverlayHandle = PatchOneSpecialMapPins(ctx, "Data/Balance/SpecialMapPins.datc64");
    }

    static IDisposable? PatchOneSpecialMapPins(IClientContext ctx, string path)
    {
        try
        {
            var raw = ctx.Game.Files.ReadAllBytes(path);
            if (raw is null || raw.Length < 16)
            {
                ctx.Logger.Info($"necropolis: {path} not present or empty");
                return null;
            }

            byte[] data = raw.ToArray();
            int rowCount = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(0, 4));
            if (rowCount <= 8)
            {
                ctx.Logger.Warn($"necropolis: {path} has unexpected row count {rowCount}");
                return null;
            }

            // Find the 8-byte 0xBB separator between fixed rows and variable data section
            int sep = -1;
            for (int i = 4; i <= data.Length - 8; i++)
            {
                if (data[i] == 0xBB && data[i + 1] == 0xBB && data[i + 2] == 0xBB && data[i + 3] == 0xBB
                    && data[i + 4] == 0xBB && data[i + 5] == 0xBB && data[i + 6] == 0xBB && data[i + 7] == 0xBB)
                {
                    sep = i;
                    break;
                }
            }
            if (sep < 0 || (sep - 4) % rowCount != 0)
            {
                ctx.Logger.Warn($"necropolis: {path} separator not found or unaligned (sep={sep}, rows={rowCount})");
                return null;
            }

            int stride = (sep - 4) / rowCount;
            int rowOffset = 4 + 8 * stride; // Row 8 = Necropolis

            ushort hash16 = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(rowOffset + 0x3b, 2));
            int col2 = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(rowOffset + 0x10, 4));
            int col5 = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(rowOffset + 0x34, 4));
            byte col8 = data[rowOffset + 0x3a];

            if (hash16 != 42080)
            {
                ctx.Logger.Warn($"necropolis: {path} row 8 HASH16 mismatch ({hash16} != 42080), skipping patch");
                return null;
            }

            // Only the hidden byte: the World panel's own check (0x140aa80af) wants league quest flag 419 (__col2) and league
            // category 52 (__col5, the Necropolis league), which the server grants and sends there.
            data[rowOffset + 0x3a] = 0;

            // Row 8's Icon/HighlightIcon already name the stock WorldPanelNecropolisWaypoint(Highlighted)PinIcon sprites
            // (Art/UIImages1.txt -> InGame/16.dds), so the retail pin art shows as-is: never override those sprites.

            var handle = ctx.Game.Files.RegisterVirtualFile(path, data);
            ctx.Logger.Info($"necropolis: patched {path} row 8 (stride={stride}, col2 {col2}, col5 {col5}, hidden {col8}->0)");
            return handle;
        }
        catch (Exception ex)
        {
            ctx.Logger.Warn($"necropolis: failed patching {path}: {ex.Message}");
            return null;
        }
    }

    void OnHandshakeCompleted(LocalExile.Client.Sdk.Protocol.ServerHandshake _)
    {
        _live = true;
        _ctx?.Net.Send(new ClientReady());
    }

    void OnDisconnected(string? _) => OnAreaLeft("");
    void OnAreaEntered(AreaEventArgs _) { _live = true; _liveIn = 1.2f; _labelsIn = 1.0f; _labelsWaitHud = true; }
    // Leaving an area (or the server) closes any open window: a door's Lantern stayed on screen after a logout, empty, in town.
    void OnAreaLeft(string _)
    {
        _live = false; _liveIn = -1f; _state = null; _graveSpots.Clear(); _graveSpotsFor = [];
        _view = View.None; _cabinetOpen = false; _pickedEmber = null; _lanternPick = -1;
    }

    void OnFrame(float dt)
    {
        if (_labelsIn > -4f) _labelsIn -= dt;
        if (_liveIn > 0f && (_liveIn -= dt) <= 0f)
        {
            _liveIn = -1f;
            _live = true;
            _ctx?.Net.Send(new ClientReady());
        }
    }

    void Draw(IOverlayDraw ui)
    {
        try
        {
            DrawCore(ui);
        }
        catch (Exception ex)
        {
            if (!_drawFaultLogged)
            {
                _drawFaultLogged = true;
                _ctx?.Logger.Warn($"necropolis: draw faulted: {ex}");
            }
            throw; // let the host roll back the unbalanced ImGui scopes
        }
    }

    void DrawCore(IOverlayDraw ui)
    {
        if (!_live || _ctx is null) return;
        var st = ui.State;
        if (st.DisplayWidth == 0 || st.DisplayHeight == 0) return;

        float k = st.DisplayHeight / 1080f;

        EnsureArt(_ctx);
        ReadOpenPanels(_ctx, st.DisplayWidth, st.DisplayHeight);

        if (_state is { InHub: true, GraveObjects: { Length: > 0 } graveIds } hubState && _view == View.None && !_fullPanel)
            DrawGraveLabels(ui, hubState, graveIds, k, st.DisplayWidth, st.DisplayHeight);

        if (_state is { InCombat: true, GroundCorpses: { Length: > 0 } fallen })
            DrawGroundCorpses(ui, fallen, k, st.DisplayWidth, st.DisplayHeight);

        if (_state is { InCombat: true, Doors: { Length: > 0 } doors })
            DrawDoorLanterns(ui, doors, k, st.DisplayWidth, st.DisplayHeight);
        else if (ShowHudButton)
            DrawHudButton(ui, k, st.DisplayWidth, st.DisplayHeight);

        if (_state is not { } s) return;
        // The Lantern belongs to a combat area or a door's preview; anywhere else it has nothing to show.
        if (_view == View.Lantern && !s.InCombat && !s.PreEntry) _view = View.None;
        switch (_view)
        {
            case View.Grave: DrawGraveWindow(ui, s, k, st.DisplayWidth, st.DisplayHeight); break;
            case View.Tome: DrawTome(ui, s, k, st.DisplayWidth, st.DisplayHeight); break;
            case View.Lantern: DrawLantern(ui, s, k, st.DisplayWidth, st.DisplayHeight); break;
            case View.Morgue: DrawMorgueWindow(ui, s, k, st.DisplayWidth, st.DisplayHeight); break;
        }
    }

    static IEnumerable<string> Wrap(string text, int max)
    {
        if (string.IsNullOrWhiteSpace(text)) yield break;
        var line = new System.Text.StringBuilder();
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > max)
            {
                yield return line.ToString();
                line.Clear();
            }
            if (line.Length > 0) line.Append(' ');
            line.Append(word);
        }
        if (line.Length > 0) yield return line.ToString();
    }
}
