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

    private int _validationDepth;
    private volatile bool _disposed;
    private IDisposable? _validatePre;
    private IDisposable? _validatePost;
    private IDisposable? _enchantPre;

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _disposed = false;
        Volatile.Write(ref _validationDepth, 0);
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
        Interlocked.Increment(ref _validationDepth);
    }

    private void OnValidatePost(HookContext ctx)
    {
        while (true)
        {
            int depth = Volatile.Read(ref _validationDepth);
            if (depth <= 0) return;
            if (Interlocked.CompareExchange(ref _validationDepth, depth - 1, depth) == depth) return;
        }
    }

    private void OnEnchantProbePre(HookContext ctx)
    {
        if (_disposed || Volatile.Read(ref _validationDepth) <= 0) return;
        ctx.SkipOriginal = true;
        ctx.ReturnValue = 0;
    }

    private void Cleanup()
    {
        _disposed = true;
        Interlocked.Exchange(ref _enchantPre, null)?.Dispose();
        Interlocked.Exchange(ref _validatePost, null)?.Dispose();
        Interlocked.Exchange(ref _validatePre, null)?.Dispose();
        Volatile.Write(ref _validationDepth, 0);
    }
}
