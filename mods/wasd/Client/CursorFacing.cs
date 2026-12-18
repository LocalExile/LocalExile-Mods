using System.Runtime.InteropServices;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.Wasd.Client;

/// <summary>
/// Client-side "face the cursor" (PoE2 style): while the player stands idle in WASD mode, the character turns to
/// follow the cursor. Purely cosmetic and local: the server still sets the facing on every move and skill, and skills
/// already target the cursor on their own.
///
/// Where the facing lives (found with a memory probe on 3.29.3c, located by value so other builds work too):
/// - Positioned+0x29c: the logical yaw, radians, = atan2(worldDy, worldDx) + π/2.
/// - A turning component (3.29.3c: component vtable rva 0x34730b8, +0x168/+0x16c) holding two yaw floats followed by
///   the turn rate (5π rad/s): the drawn model follows this pair. It is found as "two floats equal to the Positioned
///   yaw, followed by a plausible turn rate".
/// Every pointer is checked with VirtualQuery before it is read or written.
/// </summary>
internal sealed unsafe class CursorFacing
{
    const int ComponentVectorOffset = 0x10;
    const int GridXOffset = 0x294;
    const int GridYOffset = 0x298;
    const int RotationOffset = 0x29c;
    const int TurnerScanBytes = 0x800;
    const int MinTurnerOffset = 0x80;         // the bad bind that crashed was at +0x24; the real turner sits at +0x168

    const double TwoPi = Math.PI * 2;
    const double YawOffset = Math.PI / 2;     // yaw = atan2(dy, dx) + π/2 (measured, exact)
    const double MinCursorPixels = 28.0;      // dead zone around the character
    const double RefindCooldownSec = 0.5;     // never scan memory more than twice a second
    // VirtualQuery is a kernel call that costs ~100 us in a game this size; a bound entity's components live as long
    // as the entity, so their pages are re-checked a few times a second instead of on every frame.
    const double RecheckSec = 0.25;

    // 3.29.3c (build 327984) layout: Positioned vtable (Agents/docs/re/010-live-login-to-instance.md) and the turning
    // component's vtable and yaw-pair offset (found with the facing probe). Trusted only on that build; any other
    // build learns the turner once by a value search and saves it under its own build name.
    const string KnownBuild = "3.29.3c";
    const long KnownPositionedVtableRva = 0x35AB608;
    const long KnownTurnerVtableRva = 0x34730B8;
    const int KnownTurnerOffset = 0x168;

    readonly IModLogger _log;
    readonly WasdSettings _settings;
    readonly Action _saveSettings;
    readonly IntPtr _imageBase;
    readonly string _build;

    IntPtr _entity;
    IntPtr _positioned;
    IntPtr _turnerYaw;                        // address of the first of the two yaw floats
    double _sinceRefind = RefindCooldownSec;
    double _sinceRecheck;
    bool _pagesOk;
    bool _reportedMissingTurner;
    bool _reportedAmbiguous;

    public CursorFacing(IModLogger log, WasdSettings settings, Action saveSettings, IntPtr imageBase, string build)
    {
        _build = build ?? "";
        _log = log;
        _settings = settings;
        _saveSettings = saveSettings;
        _imageBase = imageBase;
    }

    public void Reset()
    {
        _entity = IntPtr.Zero;
        _positioned = IntPtr.Zero;
        _turnerYaw = IntPtr.Zero;
        _sinceRefind = RefindCooldownSec;
        _pagesOk = false;
    }

    /// <summary>Turns the idle player toward the cursor. Returns true when it wrote a yaw this frame.</summary>
    // The facing this mod is showing, stepped here (not read back): while walking the game re-aims the turner at the
    // walking direction every update, and stepping from that half-reset value would jitter.
    double _shownYaw;
    bool _hasShown;

    /// <summary>The game owns the facing again (a skill is turning the character): the next turn starts from there.</summary>
    public void Release() => _hasShown = false;

    /// <param name="moving">Walking: only the drawn model is turned; Positioned's yaw stays the walk's.</param>
    public bool Apply(WorldEntitySnapshot player, double dt, bool moving, double mouseX, double mouseY,
        double playerScreenX, double playerScreenY, double jacA, double jacB, double jacC, double jacD, double jacDet)
    {
        double vx = mouseX - playerScreenX;
        double vy = mouseY - playerScreenY;
        if (vx * vx + vy * vy < MinCursorPixels * MinCursorPixels) return false;

        // Screen direction -> world direction through the inverse world->screen Jacobian at the player's height.
        double wx = (jacD * vx - jacB * vy) / jacDet;
        double wy = (-jacC * vx + jacA * vy) / jacDet;
        if (wx * wx + wy * wy < 1e-9) return false;

        if (!Resolve(player, dt)) return false;

        double aim = Math.Atan2(wy, wx);

        float target = (float)Normalize(aim + YawOffset);
        float* logical = (float*)(_positioned + RotationOffset);

        if (_turnerYaw == IntPtr.Zero)
        {
            // No model turner found: the logical yaw is all there is (idle only; the walk owns it while moving).
            if (moving) return false;
            *logical = target;
            return true;
        }

        if (!TurnerValuesPlausible(_turnerYaw)) return false; // skip this frame, keep the binding
        float* first = (float*)_turnerYaw;
        float* second = first + 1;
        if (!_hasShown)
        {
            _shownYaw = *first;
            _hasShown = true;
        }
        double delta = Wrap(target - _shownYaw);
        double maxStep = Math.Max(1.0, _settings.FacingTurnSpeed) * Math.Max(dt, 0.001);
        _shownYaw = Normalize(Math.Abs(delta) <= maxStep ? target : _shownYaw + Math.Sign(delta) * maxStep);

        // Both turner floats get the shown facing every frame, so the game's own smoothing has nothing to pull
        // toward but the cursor. Positioned's yaw follows only while standing: while walking it is the walk's.
        if (!moving) *logical = target;
        *second = (float)_shownYaw;
        *first = (float)_shownYaw;
        return true;
    }

    bool Resolve(WorldEntitySnapshot player, double dt)
    {
        _sinceRefind += dt;
        _sinceRecheck += dt;
        IntPtr entity = player.EntityHandle;
        if (entity == IntPtr.Zero) return false;

        // Components live and die with their entity, and area changes call Reset(): while the entity is the same
        // object the binding stays. (A per-frame grid check here used to fail while walking, because the snapshot
        // and Positioned update at different moments, and every re-search dropped turning for half a second.)
        if (_positioned != IntPtr.Zero && entity == _entity)
        {
            if (_turnerYaw == IntPtr.Zero && _sinceRefind >= RefindCooldownSec)
            {
                _sinceRefind = 0;
                if (TryReadComponents(entity, out var again)) { FindTurner(again); _pagesOk = false; }
            }
            if (!_pagesOk || _sinceRecheck >= RecheckSec)
            {
                _sinceRecheck = 0;
                _pagesOk = Mem.IsReadable(_positioned + RotationOffset, 4)
                    && (_turnerYaw == IntPtr.Zero || Mem.IsReadable(_turnerYaw, 8));
            }
            return _pagesOk;
        }

        _positioned = IntPtr.Zero;
        _turnerYaw = IntPtr.Zero;
        _pagesOk = false;
        _entity = entity;
        if (_sinceRefind < RefindCooldownSec) return false;
        _sinceRefind = 0;

        if (!TryReadComponents(entity, out var components)) return false;

        // Positioned: by its vtable on the known build (checked against the player's cell), else by the cell alone.
        _positioned = _build == KnownBuild ? ByVtable(components, KnownPositionedVtableRva) : IntPtr.Zero;
        if (_positioned != IntPtr.Zero && !NearPlayerCell(_positioned, player)) _positioned = IntPtr.Zero;
        if (_positioned == IntPtr.Zero)
        {
            foreach (IntPtr c in components)
            {
                if (!Mem.IsReadable(c + GridXOffset, 12)) continue;
                if (*(int*)(c + GridXOffset) != player.GridX || *(int*)(c + GridYOffset) != player.GridY) continue;
                _positioned = c;
                break;
            }
        }
        if (_positioned == IntPtr.Zero) return false;

        FindTurner(components);
        _pagesOk = true; // every pointer above was page-checked as it was found
        _sinceRecheck = 0;
        return true;
    }

    IntPtr ByVtable(List<IntPtr> components, long rva)
    {
        if (rva <= 0) return IntPtr.Zero;
        long vtable = _imageBase.ToInt64() + rva;
        foreach (IntPtr c in components)
            if (Mem.IsReadable(c, 8) && *(long*)c == vtable) return c;
        return IntPtr.Zero;
    }

    void FindTurner(List<IntPtr> components)
    {
        // Known layout first: the turning component by its vtable, the yaw pair at a fixed offset (3.29.3c values,
        // or whatever a value search learned and saved on another build). No guessing on the known path.
        long knownRva = 0;
        int knownOffset = 0;
        if (_build == KnownBuild) { knownRva = KnownTurnerVtableRva; knownOffset = KnownTurnerOffset; }
        else if (_settings.FacingTurnerBuild == _build) { knownRva = _settings.FacingTurnerVtableRva; knownOffset = _settings.FacingTurnerOffset; }
        if (knownRva > 0)
        {
            if (ByVtable(components, knownRva) is var known && known != IntPtr.Zero
                && knownOffset is > 0 and < TurnerScanBytes && TurnerPlausible(known + knownOffset))
            {
                _turnerYaw = known + knownOffset;
                _log.Info($"Cursor facing bound: Positioned 0x{_positioned.ToInt64():X}, model turner 0x{_turnerYaw.ToInt64():X} ({_build}: vtable rva 0x{knownRva:X} +0x{knownOffset:X}).");
            }
            // With a known layout, never fall back to guessing.
            return;
        }

        float yaw = *(float*)(_positioned + RotationOffset);
        // A facing of (nearly) 0 or 2π matches any pair of zeroed floats: wait until the player faces somewhere real.
        if (yaw < 0.05f || yaw > (float)TwoPi - 0.05f) return;
        // The turner is the one place holding the facing twice (current, target). Bind only to a unique match deep
        // inside a component: on 3.29.3c it is +0x168 of component vtable rva 0x34730b8, and every probe stop had
        // exactly one such pair. Anything ambiguous is left alone: a wrong write here crashes the client.
        IntPtr match = IntPtr.Zero, matchComponent = IntPtr.Zero;
        int matches = 0;
        foreach (IntPtr c in components)
        {
            if (c == _positioned || !Mem.IsReadable(c, TurnerScanBytes)) continue;
            for (int o = MinTurnerOffset; o + 8 <= TurnerScanBytes; o += 4)
            {
                float a = *(float*)(c + o), b = *(float*)(c + o + 4);
                if (Math.Abs(Wrap(a - yaw)) > 1e-4 || Math.Abs(Wrap(b - yaw)) > 1e-4) continue;
                matches++;
                match = c + o;
                matchComponent = c;
            }
        }

        if (matches == 1)
        {
            _turnerYaw = match;
            long rva = *(long*)matchComponent - _imageBase.ToInt64();
            int offset = (int)(match.ToInt64() - matchComponent.ToInt64());
            _log.Info($"Cursor facing learned: model turner at vtable rva 0x{rva:X} +0x{offset:X} (yaw {yaw:0.###}); saved, later binds use it directly.");
            _settings.FacingTurnerBuild = _build;
            _settings.FacingTurnerVtableRva = rva;
            _settings.FacingTurnerOffset = offset;
            _saveSettings();
            return;
        }
        if (matches > 1 && !_reportedAmbiguous)
        {
            _reportedAmbiguous = true;
            _log.Warn($"Cursor facing: {matches} candidate turners for yaw {yaw:0.###}; not binding until it is unambiguous.");
        }

        if (!_reportedMissingTurner)
        {
            _reportedMissingTurner = true;
            _log.Warn($"Cursor facing: Positioned 0x{_positioned.ToInt64():X} found but no model turner yet (yaw {yaw:0.###}); setting the logical yaw and still looking.");
        }
    }

    // Both turner floats stay angles in [0, 2π).
    static bool TurnerPlausible(IntPtr yawPair) => Mem.IsReadable(yawPair, 8) && TurnerValuesPlausible(yawPair);

    // The same check without the page query, for a binding whose pages Resolve checked recently.
    static bool TurnerValuesPlausible(IntPtr yawPair)
    {
        float a = *(float*)yawPair, b = *((float*)yawPair + 1);
        return a is >= 0 and < (float)TwoPi + 0.01f && b is >= 0 and < (float)TwoPi + 0.01f;
    }

    static bool NearPlayerCell(IntPtr c, WorldEntitySnapshot player)
    {
        if (!Mem.IsReadable(c + GridXOffset, 12)) return false;
        int gx = *(int*)(c + GridXOffset);
        int gy = *(int*)(c + GridYOffset);
        return Math.Abs(gx - player.GridX) <= 3 && Math.Abs(gy - player.GridY) <= 3;
    }

    static bool TryReadComponents(IntPtr entity, out List<IntPtr> components)
    {
        components = [];
        if (!Mem.IsReadable(entity + ComponentVectorOffset, 16)) return false;
        IntPtr begin = *(IntPtr*)(entity + ComponentVectorOffset);
        IntPtr end = *(IntPtr*)(entity + ComponentVectorOffset + 8);
        long bytes = end.ToInt64() - begin.ToInt64();
        if (bytes <= 0 || bytes % 8 != 0 || bytes > 64 * 8 || !Mem.IsReadable(begin, (int)bytes)) return false;
        for (int i = 0; i < bytes / 8; i++)
        {
            IntPtr c = *(IntPtr*)(begin + i * 8);
            if (c.ToInt64() >= 0x10000 && (c.ToInt64() & 7) == 0) components.Add(c);
        }
        return components.Count > 0;
    }

    static double Wrap(double a)
    {
        a %= TwoPi;
        if (a > Math.PI) a -= TwoPi;
        else if (a < -Math.PI) a += TwoPi;
        return a;
    }

    static double Normalize(double a)
    {
        a %= TwoPi;
        return a < 0 ? a + TwoPi : a;
    }
}

internal static class Mem
{
    [StructLayout(LayoutKind.Sequential)]
    struct MemoryBasicInformation
    {
        public IntPtr BaseAddress;
        public IntPtr AllocationBase;
        public uint AllocationProtect;
        public ushort PartitionId;
        public IntPtr RegionSize;
        public uint State;
        public uint Protect;
        public uint Type;
    }

    [DllImport("kernel32.dll")]
    static extern IntPtr VirtualQuery(IntPtr address, out MemoryBasicInformation info, IntPtr length);

    const uint MemCommit = 0x1000;
    const uint PageGuardOrNoAccess = 0x100 | 0x01;
    const uint Readable = 0x02 | 0x04 | 0x08 | 0x20 | 0x40 | 0x80;

    public static bool IsReadable(IntPtr address, int length)
    {
        long start = address.ToInt64();
        if (start < 0x10000) return false;
        long stop = start + length;
        while (start < stop)
        {
            if (VirtualQuery((IntPtr)start, out var info, (IntPtr)Marshal.SizeOf<MemoryBasicInformation>()) == IntPtr.Zero)
                return false;
            if (info.State != MemCommit || (info.Protect & PageGuardOrNoAccess) != 0 || (info.Protect & Readable) == 0)
                return false;
            long regionEnd = info.BaseAddress.ToInt64() + info.RegionSize.ToInt64();
            if (regionEnd <= start) return false;
            start = regionEnd;
        }
        return true;
    }
}
