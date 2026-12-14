using System.Runtime.InteropServices;
using LocalExile.Client.Sdk;

namespace LocalExile.Mods.Wasd.Client;

/// <summary>
/// Moves the game's own skill-bar binding off W (WASD movement) onto F, and back, through the same Options calls
/// the Options &gt; Input panel uses, so the skill bar label and the saved ACTION_KEYS follow.
/// 3.29.3c (build 327984), from InputPanel::OnKey (0x14095c3c0):
/// - 0x14190abe0 Options* Options::Get()
/// - 0x14191b760 bool Options::GetBinding(Options*, int action, int* vk, int* modifierVk) (reads ACTION_KEYS)
/// - 0x14191c710 void Options::SetBindings(Options*, const std::vector&lt;{int action, vk, modifierVk}&gt;*)
///   (reads the vector, writes every one of the 69 actions; a missing action becomes unbound, so pass all 69).
/// </summary>
internal sealed unsafe class SkillKeySwap
{
    const int ActionCount = 69;
    const int VkW = 0x57;
    const int VkF = 0x46;

    static readonly (long Rva, byte[] Bytes)[] Expected =
    {
        (0x190ABE0, new byte[] { 0x40, 0x53, 0x48, 0x83, 0xEC, 0x20, 0x65, 0x48, 0x8B, 0x04 }),
        (0x191B760, new byte[] { 0x48, 0x89, 0x5C, 0x24, 0x08, 0x48, 0x89, 0x74, 0x24, 0x18 }),
        (0x191C710, new byte[] { 0x48, 0x89, 0x5C, 0x24, 0x08, 0x48, 0x89, 0x74, 0x24, 0x10 }),
    };

    readonly IModLogger _log;
    readonly delegate* unmanaged<IntPtr> _getOptions;
    readonly delegate* unmanaged<IntPtr, int, int*, int*, byte> _getBinding;
    readonly delegate* unmanaged<IntPtr, IntPtr, void> _setBindings;

    SkillKeySwap(IModLogger log, long imageBase)
    {
        _log = log;
        _getOptions = (delegate* unmanaged<IntPtr>)(imageBase + Expected[0].Rva);
        _getBinding = (delegate* unmanaged<IntPtr, int, int*, int*, byte>)(imageBase + Expected[1].Rva);
        _setBindings = (delegate* unmanaged<IntPtr, IntPtr, void>)(imageBase + Expected[2].Rva);
    }

    public static SkillKeySwap? TryCreate(IModLogger log, IntPtr imageBase)
    {
        long b = imageBase.ToInt64();
        foreach (var (rva, bytes) in Expected)
        {
            var code = new ReadOnlySpan<byte>((void*)(b + rva), bytes.Length);
            if (!code.SequenceEqual(bytes))
            {
                log.Warn($"WASD: skill key swap unavailable on this client build (no match at rva 0x{rva:X}).");
                return null;
            }
        }
        return new SkillKeySwap(log, b);
    }

    /// <summary>
    /// Swaps the plain W and plain F bindings: toF moves the W skill actions to F and whatever held F to W
    /// (remembered in the two lists); !toF puts exactly those back. Returns a short message when it could not.
    /// Game thread only.
    /// </summary>
    public string? Apply(bool toF, List<int> movedActions, List<int> displacedActions)
    {
        IntPtr options = _getOptions();
        if (options == IntPtr.Zero) return null;

        var bindings = new int[ActionCount * 3];
        for (int a = 0; a < ActionCount; a++)
        {
            int vk = 0, mod = 0;
            bool bound = _getBinding(options, a, &vk, &mod) != 0;
            bindings[a * 3] = a;
            bindings[a * 3 + 1] = bound ? vk : 0;
            bindings[a * 3 + 2] = bound ? mod : 0;
        }

        bool Plain(int a, int vk) => bindings[a * 3 + 1] == vk && bindings[a * 3 + 2] == 0;
        if (toF && movedActions.Count > 0)
        {
            // The swap is saved in the game's config, so it survives a restart: when an action this mod moved is
            // still on F it is already applied. Swapping again would move whatever now sits on W (the displaced key).
            foreach (int a in movedActions)
                if (a is >= 0 and < ActionCount && Plain(a, VkF)) return null;
            movedActions.Clear();       // the user rebound things themselves since: start over from what is on W
            displacedActions.Clear();
        }
        var change = new List<int>();   // skill actions: W -> F (or back)
        var swapped = new List<int>();  // what held F: F -> W (or back)
        for (int a = 0; a < ActionCount; a++)
        {
            if (toF)
            {
                if (Plain(a, VkW)) change.Add(a);
                else if (Plain(a, VkF)) swapped.Add(a);
            }
            else
            {
                if (Plain(a, VkF) && movedActions.Contains(a)) change.Add(a);
                else if (Plain(a, VkW) && displacedActions.Contains(a)) swapped.Add(a);
            }
        }
        if (change.Count == 0)
        {
            // Nothing on W to move (toF), or the user rebound things themselves since (!toF).
            if (!toF) { movedActions.Clear(); displacedActions.Clear(); }
            return null;
        }
        if (!toF)
        {
            for (int a = 0; a < ActionCount; a++)
                if (Plain(a, VkW) && !swapped.Contains(a))
                    return "W is now bound to something else in Options > Input, so the skill key stays on F.";
        }

        foreach (int a in change) bindings[a * 3 + 1] = toF ? VkF : VkW;
        foreach (int a in swapped) bindings[a * 3 + 1] = toF ? VkW : VkF;

        int bytes = bindings.Length * sizeof(int);
        IntPtr data = Marshal.AllocHGlobal(bytes);
        IntPtr vector = Marshal.AllocHGlobal(3 * IntPtr.Size);
        try
        {
            Marshal.Copy(bindings, 0, data, bindings.Length);
            var v = (IntPtr*)vector;
            v[0] = data;
            v[1] = data + bytes;
            v[2] = data + bytes;
            _setBindings(options, vector);
        }
        finally
        {
            Marshal.FreeHGlobal(vector);
            Marshal.FreeHGlobal(data);
        }

        movedActions.Clear();
        displacedActions.Clear();
        if (toF) { movedActions.AddRange(change); displacedActions.AddRange(swapped); }
        _log.Info($"WASD: skill key moved to {(toF ? "F" : "W")} (actions {string.Join(", ", change)}; swapped {string.Join(", ", swapped)}).");
        return null;
    }
}
