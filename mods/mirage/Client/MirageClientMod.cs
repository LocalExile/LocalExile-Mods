using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Addresses;
using LocalExile.Client.Sdk.Raw;

namespace LocalExile.Mods.Mirage.Client;

/// <summary>
/// Optional LECE client half of the Mirage mod (Path of Exile 3.29.3c and 3.29.3d).
/// <para>
/// The 3.29 client's map-device validator (<c>FUN_141d53480</c>) rejects a MapKey carrying the enchantment
/// <c>MapEnchantmentFaridunOverrun</c> (Mods HASH32 <c>0x25A8B6CE</c>) unless the current area's league category is
/// Mirage (58). This mod allows Empowered Mirage maps in every league, including Allflame (category 59), so the
/// validator is made to see no overrun enchantment only while it runs: the normal map validation still checks tier,
/// layout, unique and Astrolabe rules. Other readers of the enchantment (tooltip/display flags) are untouched.
/// </para>
/// <para>
/// Two shared hook chains: a pre/post pair around the map-device validator tracks its call depth, and a pre-hook on
/// the overrun-enchant probe returns false only inside that validator call.
/// </para>
/// <para>
/// The optional client half also widens the two original Hive Fortress minimap icons without changing their art:
/// after a minimap entry is built, the radius of the MinimapIcons rows 30 (<c>Breach</c>) and 681
/// (<c>ChayulaBeanstalk</c>) is raised from 2 to 3 in the client's loaded table. The server still sends the rows the
/// <c>.ot</c> files name; the same client half without this tweak leaves them at their stock size.
/// </para>
/// </summary>
public sealed class MirageClientMod : IClientMod, IDisposable
{
    // Verified 3.29.3c .text RVAs; the 3.29.3d build shares the code layout and prologues (as for the item helpers
    // used by the same validation path). The expected bytes are checked before every hook is installed.
    public const ulong MapDeviceValidateRva = 0x1D53480UL;
    public const string MapDeviceValidateBytes =
        "488bc4488958084c8948204c8940185556574154415541564157488da808feff";

    public const ulong FaridunOverrunEnchantRva = 0x24B5140UL;
    public const string FaridunOverrunEnchantBytes =
        "40534883ec20488b591880bbe20200000075";

    public const ulong MinimapIconCreateRva = 0x2190F00UL;
    public const string MinimapIconCreateBytes =
        "48895c24104c894c242048894c2408555657415641574883ec600f29742450";

    private const int MinimapEntryRowOffset = 0x10;
    private const int MinimapRowRadiusOffset = 0x08;
    private const int MinimapRowLargeRadiusOffset = 0x0C;
    private const int HiveFortressIconRadius = 3;
    private const int BreachIconRow = 30;            // row 29 + 1: MinimapIcons 'Breach'
    private const int ChayulaBeanstalkIconRow = 681; // row 680 + 1: MinimapIcons 'ChayulaBeanstalk'

    [ThreadStatic] private static int _validationDepth;

    private IClientContext? _context;
    private IDisposable? _validatePre;
    private IDisposable? _validatePost;
    private IDisposable? _enchantPre;
    private IDisposable? _minimapIconPost;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        try
        {
            InstallHooks(context);
        }
        catch
        {
            Cleanup();
            throw;
        }
    }

    public void Unload() => Cleanup();

    public void Dispose() => Cleanup();

    private void InstallHooks(IClientContext context)
    {
        if (!TryResolve(context, MapDeviceValidateRva, out nint validateAddr) ||
            !TryResolve(context, FaridunOverrunEnchantRva, out nint enchantAddr) ||
            !TryResolve(context, MinimapIconCreateRva, out nint minimapIconAddr))
        {
            context.Logger.Warn(
                $"Unsupported client build '{context.Addresses.BuildVersion}' ({context.Addresses.Build}); " +
                "Mirage client hooks skipped.");
            return;
        }

        IRawMemory raw = context.Raw;
        _validatePre = raw.InstallHookChain(validateAddr, MapDeviceValidateBytes, HookPhase.Pre, OnValidatePre);
        _validatePost = raw.InstallHookChain(validateAddr, MapDeviceValidateBytes, HookPhase.Post, OnValidatePost);
        _enchantPre = raw.InstallHookChain(enchantAddr, FaridunOverrunEnchantBytes, HookPhase.Pre, OnEnchantProbePre);
        _minimapIconPost = raw.InstallHookChain(minimapIconAddr, MinimapIconCreateBytes, HookPhase.Post, OnMinimapIconCreatedPost);
    }

    private static bool TryResolve(IClientContext context, ulong fallbackRva, out nint address)
    {
        if (context.Addresses.Build is ClientBuildId.Build3293c or ClientBuildId.Build3293d &&
            context.Addresses.ImageBase != nint.Zero)
        {
            address = unchecked((nint)((ulong)context.Addresses.ImageBase + fallbackRva));
            return true;
        }
        address = nint.Zero;
        return false;
    }

    private static void OnValidatePre(HookContext ctx) => _validationDepth++;

    private static void OnValidatePost(HookContext ctx)
    {
        if (_validationDepth > 0) _validationDepth--;
    }

    private static void OnEnchantProbePre(HookContext ctx)
    {
        if (_validationDepth <= 0) return;
        ctx.SkipOriginal = true;
        ctx.ReturnValue = 0;
    }

    private void OnMinimapIconCreatedPost(HookContext ctx)
    {
        if (_context is not { } context) return;
        nint entry = unchecked((nint)ctx.ReturnValue);
        if (entry == nint.Zero) return;
        IRawMemory raw = context.Raw;
        int row = raw.Read<int>(entry + MinimapEntryRowOffset);
        if (row != BreachIconRow && row != ChayulaBeanstalkIconRow) return;
        nint data = raw.Read<nint>(entry);
        if (data == nint.Zero) return;
        raw.Write(data + MinimapRowRadiusOffset, HiveFortressIconRadius);
        raw.Write(data + MinimapRowLargeRadiusOffset, HiveFortressIconRadius);
    }

    private void Cleanup()
    {
        Interlocked.Exchange(ref _minimapIconPost, null)?.Dispose();
        Interlocked.Exchange(ref _enchantPre, null)?.Dispose();
        Interlocked.Exchange(ref _validatePost, null)?.Dispose();
        Interlocked.Exchange(ref _validatePre, null)?.Dispose();
        _context = null;
    }
}
