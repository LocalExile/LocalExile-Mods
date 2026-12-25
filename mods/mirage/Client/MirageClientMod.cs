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

    static long _nextInstance;
    readonly long _instance = Interlocked.Increment(ref _nextInstance);
    [ThreadStatic] private static int _validationDepth;
    [ThreadStatic] private static long _validationOwner;

    private readonly object _stateGate = new();
    private volatile bool _disposed;
    private Action<string>? _info;
    private int _installed;
    private IDisposable? _validatePre;
    private IDisposable? _validatePost;
    private IDisposable? _enchantPre;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Cleanup();
        _disposed = false;
        lock (_stateGate) _info = context.Logger.Info;
        try
        {
            InstallHooks(context);
        }
        catch (Exception e) when (e is FormatException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            Cleanup();
            context.Logger.Warn(
                $"Mirage map-device gate hooks skipped on '{context.Addresses.BuildVersion}' ({context.Addresses.Build}): {e.Message}");
        }
    }

    public void Unload() => Cleanup();

    public void Dispose() => Cleanup();

    private void InstallHooks(IClientContext context)
    {
        if (!TryResolve(context, MapDeviceValidateRva, out nint validateAddr) ||
            !TryResolve(context, FaridunOverrunEnchantRva, out nint enchantAddr))
        {
            context.Logger.Warn(
                $"Unsupported client build '{context.Addresses.BuildVersion}' ({context.Addresses.Build}); " +
                "Mirage map-device gate hook skipped.");
            return;
        }

        IRawMemory raw = context.Raw;
        _validatePre = raw.InstallHookChain(validateAddr, MapDeviceValidateBytes, HookPhase.Pre, OnValidatePre);
        _validatePost = raw.InstallHookChain(validateAddr, MapDeviceValidateBytes, HookPhase.Post, OnValidatePost);
        _enchantPre = raw.InstallHookChain(enchantAddr, FaridunOverrunEnchantBytes, HookPhase.Pre, OnEnchantProbePre);
        Action<string>? info;
        lock (_stateGate)
        {
            _installed = 1;
            info = _info;
        }
        info?.Invoke($"Mirage map-device gate hooks installed on '{context.Addresses.BuildVersion}' ({context.Addresses.Build}).");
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

    private void OnValidatePre(HookContext ctx)
    {
        if (_disposed) return;
        if (_validationOwner != _instance)
        {
            _validationOwner = _instance;
            _validationDepth = 0;
        }
        _validationDepth++;
    }

    private void OnValidatePost(HookContext ctx)
    {
        if (_disposed || _validationOwner != _instance) return;
        if (_validationDepth > 0) _validationDepth--;
    }

    private void OnEnchantProbePre(HookContext ctx)
    {
        if (_disposed || _validationOwner != _instance || _validationDepth <= 0) return;
        ctx.SkipOriginal = true;
        ctx.ReturnValue = 0;
    }

    private void Cleanup()
    {
        _disposed = true;
        Interlocked.Exchange(ref _enchantPre, null)?.Dispose();
        Interlocked.Exchange(ref _validatePost, null)?.Dispose();
        Interlocked.Exchange(ref _validatePre, null)?.Dispose();
        if (_validationOwner == _instance)
        {
            _validationOwner = 0;
            _validationDepth = 0;
        }
        bool installed;
        Action<string>? info;
        lock (_stateGate)
        {
            installed = _installed != 0;
            _installed = 0;
            info = _info;
            _info = null;
        }
        if (installed) info?.Invoke("Mirage map-device gate hooks removed.");
    }
}
