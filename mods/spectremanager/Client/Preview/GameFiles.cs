using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace LocalExile.Mods.SpectreManager.Client.Preview;

/// <summary>Reads the user's own stock game files through the client extender (already decompressed per file).</summary>
public sealed class GameFiles(Func<string, byte[]?> read)
{
    public static string Norm(string p) => p.Replace('\\', '/').TrimStart('/');

    public byte[]? TryRead(string p) => read(Norm(p)) is { Length: > 0 } b ? b : null;

    public byte[] Read(string p) => TryRead(p) ?? throw new FileNotFoundException(p);

    /// <summary>PoE text files are UTF-16LE (usually with BOM); fall back to UTF-8.</summary>
    public static string DecodeText(byte[] b)
    {
        if (b.Length >= 2 && b[0] == 0xFF && b[1] == 0xFE) return Encoding.Unicode.GetString(b, 2, b.Length - 2);
        if (b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF) return Encoding.UTF8.GetString(b, 3, b.Length - 3);
        if (b.Length >= 2 && b[1] == 0) return Encoding.Unicode.GetString(b);
        return Encoding.UTF8.GetString(b);
    }

    public string ReadText(string p) => DecodeText(Read(p));
    public string? TryReadText(string p) => TryRead(p) is { } b ? DecodeText(b) : null;
}

/// <summary>A PoE bundle (the animation tracks inside .ast files): 60-byte header, chunk sizes, Oodle chunks.</summary>
public static class Bundle
{
    public static byte[] Decompress(ReadOnlySpan<byte> b)
    {
        int size = BinaryPrimitives.ReadInt32LittleEndian(b);
        int chunks = BinaryPrimitives.ReadInt32LittleEndian(b[36..]);
        int granularity = BinaryPrimitives.ReadInt32LittleEndian(b[40..]);
        if (size <= 0 || chunks <= 0 || granularity <= 0 || 60 + (chunks * 4) > b.Length) throw new InvalidDataException("bad bundle header");
        var output = new byte[size];
        int src = 60 + (chunks * 4), dst = 0;
        for (int i = 0; i < chunks; i++)
        {
            int packed = BinaryPrimitives.ReadInt32LittleEndian(b[(60 + (i * 4))..]);
            int unpacked = i == chunks - 1 ? size - dst : granularity;
            var chunk = b.Slice(src, packed);
            if (packed == unpacked) chunk.CopyTo(output.AsSpan(dst));
            else GameOodle.Decompress(chunk, output.AsSpan(dst, unpacked));
            src += packed;
            dst += unpacked;
        }
        return output;
    }
}

/// <summary>
/// The game's own OodleLZ_Decompress (Oodle is linked into Game.exe; the mod runs in the game's process). Pure managed
/// decoders miss codecs these files use (Mermaid/Leviathan entropy paths). Called only when its first bytes are the
/// 3.29.3d function's; any other build gets no previews.
/// </summary>
public static unsafe class GameOodle
{
    const long Rva = 0x2C9D520; // 3.29.3d: callers pass 14 arguments, threadPhase 3 (e.g. the [SHADER] loader, sub_14107FEC0)
    static readonly byte[] Prologue = [0x40, 0x55, 0x53, 0x56, 0x57, 0x41, 0x54, 0x41, 0x55, 0x41, 0x56, 0x41, 0x57, 0x48, 0x81, 0xEC, 0xF8, 0x00, 0x00, 0x00];
    const int DecoderMemory = 4 << 20; // more than Oodle's decoder needs for a 256 KB chunk; given so Oodle never allocates

    static readonly Lazy<nint> Function = new(Find);
    [ThreadStatic] static byte[]? t_memory;

    static nint Find()
    {
        ProcessModule? main = Process.GetCurrentProcess().MainModule;
        if (main is null || !main.ModuleName.StartsWith("Game", StringComparison.OrdinalIgnoreCase) || main.ModuleMemorySize <= Rva + Prologue.Length) return 0;
        nint at = main.BaseAddress + (nint)Rva;
        return new ReadOnlySpan<byte>((void*)at, Prologue.Length).SequenceEqual(Prologue) ? at : 0;
    }

    public static bool Available => Function.Value != 0;

    public static void Decompress(ReadOnlySpan<byte> packed, Span<byte> output)
    {
        nint fn = Function.Value;
        if (fn == 0) throw new NotSupportedException("this game build's Oodle decompressor was not found");
        byte[] memory = t_memory ??= GC.AllocateUninitializedArray<byte>(DecoderMemory, pinned: true);
        long written;
        fixed (byte* src = packed)
        fixed (byte* dst = output)
        fixed (byte* mem = memory)
        {
            var decompress = (delegate* unmanaged<byte*, long, byte*, long, int, int, int, void*, long, void*, void*, void*, long, int, long>)fn;
            written = decompress(src, packed.Length, dst, output.Length, 1, 0, 0, null, 0, null, null, mem, memory.Length, 3);
        }
        if (written != output.Length) throw new InvalidDataException($"Oodle chunk decoded to {written} of {output.Length} bytes");
    }
}

/// <summary>Writes RGBA frames as the game's 2D art: DDS DX10 R8G8B8A8 with mips, plus the .dds.header beside it.</summary>
public static class DdsWriter
{
    public static (byte[] Dds, byte[] Header) Write(Image img)
    {
        var chain = new List<Image> { img };
        while (chain[^1].W > 1 || chain[^1].H > 1) chain.Add(Half(chain[^1]));

        using var dds = new MemoryStream();
        var w = new BinaryWriter(dds);
        LegacyHeader(w, img.W, img.H, chain.Count, dx10: true);
        w.Write(28); w.Write(3); w.Write(0); w.Write(1); w.Write(0); // DXGI R8G8B8A8_UNORM, 2D, array 1
        foreach (var m in chain) w.Write(m.Px);

        var small = chain.Skip(Math.Max(0, chain.Count - 5)).ToList();
        using var legacy = new MemoryStream();
        var lw = new BinaryWriter(legacy);
        LegacyHeader(lw, small[0].W, small[0].H, small.Count, dx10: false);
        foreach (var m in small) lw.Write(m.Px);

        using var header = new MemoryStream();
        var hw = new BinaryWriter(header);
        foreach (int v in new[] { 3, img.W, img.H, chain.Count, 21, (int)legacy.Length, (int)dds.Length }) hw.Write(v);
        hw.Write(legacy.ToArray());
        return (dds.ToArray(), header.ToArray());
    }

    static void LegacyHeader(BinaryWriter w, int width, int height, int mips, bool dx10)
    {
        w.Write("DDS "u8); w.Write(124); w.Write(dx10 ? 0x21007 : 0x2100f); w.Write(height); w.Write(width);
        w.Write(dx10 ? 0 : width * 4); w.Write(1); w.Write(mips);
        w.Write(new byte[44]);
        if (dx10) { w.Write(32); w.Write(4); w.Write(0x30315844); w.Write(new byte[20]); } // "DX10"
        else { w.Write(32); w.Write(0x41); w.Write(0); w.Write(32); w.Write(0xff); w.Write(0xff00); w.Write(0xff0000); w.Write(unchecked((int)0xff000000)); }
        w.Write(0x401008); w.Write(new byte[16]);
    }

    /// <summary>2x2 box filter weighted by alpha, so transparent black does not darken the edges.</summary>
    static Image Half(Image s)
    {
        var d = new Image(Math.Max(1, s.W / 2), Math.Max(1, s.H / 2));
        for (int y = 0; y < d.H; y++)
            for (int x = 0; x < d.W; x++)
            {
                int r = 0, g = 0, b = 0, a = 0;
                for (int dy = 0; dy < 2; dy++)
                    for (int dx = 0; dx < 2; dx++)
                    {
                        int sx = Math.Min(s.W - 1, (x * 2) + dx), sy = Math.Min(s.H - 1, (y * 2) + dy), i = ((sy * s.W) + sx) * 4;
                        int al = s.Px[i + 3];
                        r += s.Px[i] * al; g += s.Px[i + 1] * al; b += s.Px[i + 2] * al; a += al;
                    }
                int o = ((y * d.W) + x) * 4;
                if (a > 0) { d.Px[o] = (byte)(r / a); d.Px[o + 1] = (byte)(g / a); d.Px[o + 2] = (byte)(b / a); }
                d.Px[o + 3] = (byte)(a / 4);
            }
        return d;
    }
}
