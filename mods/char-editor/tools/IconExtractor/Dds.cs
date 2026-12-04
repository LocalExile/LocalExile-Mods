using System.Buffers.Binary;

namespace IconExtractor;

/// <summary>
/// The top level of a DDS texture as RGBA8. The game's 2D item art is uncompressed: a DX10 header with
/// R8G8B8A8_UNORM (28) or its sRGB twin (29), sometimes B8G8R8A8 (87, 91), or a legacy header with 32-bit masks.
/// Block-compressed formats are not decoded (null): the caller counts and skips them.
/// </summary>
public static class Dds
{
    public sealed record Image(int Width, int Height, byte[] Rgba);

    const int DdpfFourCc = 0x4, DdpfRgb = 0x40;

    public static Image? Decode(ReadOnlySpan<byte> dds)
    {
        if (dds.Length < 128 || !dds[..4].SequenceEqual("DDS "u8)) return null;
        int height = BinaryPrimitives.ReadInt32LittleEndian(dds[12..]);
        int width = BinaryPrimitives.ReadInt32LittleEndian(dds[16..]);
        int flags = BinaryPrimitives.ReadInt32LittleEndian(dds[80..]);
        var fourCc = dds.Slice(84, 4);
        if (width <= 0 || height <= 0 || width > 4096 || height > 4096) return null;

        int offset;
        bool bgra;
        if ((flags & DdpfFourCc) != 0 && fourCc.SequenceEqual("DX10"u8))
        {
            if (dds.Length < 148) return null;
            int format = BinaryPrimitives.ReadInt32LittleEndian(dds[128..]);
            if (format is 28 or 29) bgra = false;
            else if (format is 87 or 91) bgra = true;
            else return null;
            offset = 148;
        }
        else if ((flags & DdpfRgb) != 0 && BinaryPrimitives.ReadInt32LittleEndian(dds[88..]) == 32)
        {
            // Legacy 32-bit: the red mask tells RGBA (0x000000ff) from BGRA (0x00ff0000).
            bgra = BinaryPrimitives.ReadUInt32LittleEndian(dds[92..]) == 0x00ff0000;
            offset = 128;
        }
        else return null;

        int size = width * height * 4;
        if (dds.Length < offset + size) return null;
        var rgba = dds.Slice(offset, size).ToArray();
        if (bgra)
            for (int i = 0; i < rgba.Length; i += 4) (rgba[i], rgba[i + 2]) = (rgba[i + 2], rgba[i]);
        return new Image(width, height, rgba);
    }
}
