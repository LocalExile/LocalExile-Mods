using System.Buffers.Binary;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.HeadhunterQoL.Client;

/// <summary>
/// Runtime client-only overlays for the Headhunter buff:
/// <list type="bullet">
/// <item>Recolors the stock <c>Art/2DArt/BuffIcons/stolenmod.dds</c> (BC1/DXT1) into a polychromatic
/// DX10 RGBA8 <c>.dds</c> + <c>.dds.header</c> pair in memory.</item>
/// <item>Updates the live Headhunter buff hover tooltip title to <c>"Headhunter: Headhunter QoL is installed"</c>.</item>
/// </list>
/// Reads directly from the running client's stock archive via <see cref="IFileOverlayService"/> so no
/// game assets are bundled or downloaded and no main files are modified.
/// </summary>
internal static class HeadhunterBuffOverlay
{
    public const string BuffIconDdsPath = "Art/2DArt/BuffIcons/stolenmod.dds";
    public const string BuffIconHeaderPath = "Art/2DArt/BuffIcons/stolenmod.dds.header";

    const string StockTitlePrefix = "Headhunter:";
    const string PatchedTitlePrefix = "Headhunter: Headhunter QoL is installed";
    const string StockDescriptionSnippet = "You have taken the mods of a slain Rare Monster";
    const int OverlayPriority = 100;

    // Top-left Headhunter buff icon hover region (pixels; leftmost icon only).
    const int BuffHoverMaxX = 220;
    const int BuffHoverMaxY = 160;
    const int MaxTreeDepth = 12;
    const int MaxVisitedNodes = 512;

    const uint DdsMagic = 0x20534444u;        // "DDS "
    const uint Dx10FourCc = 0x30315844u;      // "DX10"
    const uint Dxt1FourCc = 0x31545844u;      // "DXT1"
    const uint DxgiFormatRgba8Unorm = 28u;
    const uint DxgiFormatBc1Unorm = 71u;
    const uint DxgiFormatBc1UnormSrgb = 72u;
    const int LegacyHeaderSize = 128;
    const int Dx10HeaderSize = 148;
    const int PoeHeaderPrefixSize = 28;
    const uint PoeHeaderVersion = 3u;
    const uint PoeHeaderFormatRgba8 = 21u;

    static IDisposable? _iconDdsRegistration;
    static IDisposable? _iconHeaderRegistration;

    public static void Register(IClientContext context, IGameServices game)
    {
        RegisterPolychromaticIcon(context, game);
    }

    public static void SetPolychromaticEnabled(IClientContext context, bool enabled)
    {
        if (enabled)
        {
            if (_iconDdsRegistration is null)
                RegisterPolychromaticIcon(context, context.Game);
        }
        else
        {
            UnregisterPolychromaticIcon(context.Game);
        }
    }

    public static void UnregisterPolychromaticIcon(IGameServices game)
    {
        _iconDdsRegistration?.Dispose();
        _iconDdsRegistration = null;
        _iconHeaderRegistration?.Dispose();
        _iconHeaderRegistration = null;
        InvalidateIcon(game);
    }

    public static void InvalidateIcon(IGameServices game)
    {
        try
        {
            game.Files.InvalidateCachedAsset(BuffIconDdsPath);
            game.Files.InvalidateCachedAsset(BuffIconHeaderPath);
        }
        catch (Exception) { }
    }

    /// <summary>
    /// When the cursor is over the top-left buff bar, finds the visible Headhunter buff tooltip control
    /// and appends <c>"Headhunter QoL is installed"</c> to its title line.
    /// </summary>
    public static void TryPatchHoveredBuffTooltip(IGameServices game, IntPtr ignoreHandle)
    {
        var mouse = game.Input.MousePosition;
        if (mouse.X < 0 || mouse.Y < 0 || mouse.X > BuffHoverMaxX || mouse.Y > BuffHoverMaxY)
            return;

        IUiControl? root = game.Ui.GetRootControl();
        IUiControl? hud = game.Screens.GetPanelControl(GamePanel.Hud);
        int visited = 0;

        if (root is not null && PatchTooltipSubtree(root, ignoreHandle, 0, ref visited))
            return;

        if (hud is not null && (root is null || hud.NativeHandle != root.NativeHandle))
            PatchTooltipSubtree(hud, ignoreHandle, 0, ref visited);
    }

    static bool PatchTooltipSubtree(IUiControl control, IntPtr ignoreHandle, int depth, ref int visited)
    {
        if (depth > MaxTreeDepth || visited >= MaxVisitedNodes)
            return false;

        if (ignoreHandle != IntPtr.Zero && control.NativeHandle == ignoreHandle)
            return false;

        visited++;

        bool visible;
        try { visible = control.Visible; }
        catch (Exception) { return false; }

        if (!visible)
            return false;

        try
        {
            string? text = control.Text;
            if (!string.IsNullOrEmpty(text)
                && !text.Contains(PatchedTitlePrefix, StringComparison.Ordinal)
                && text.Contains(StockTitlePrefix, StringComparison.Ordinal))
            {
                string? updated = null;
                if (string.Equals(text.Trim(), StockTitlePrefix, StringComparison.Ordinal))
                {
                    updated = PatchedTitlePrefix;
                }
                else if (text.StartsWith(StockTitlePrefix, StringComparison.Ordinal))
                {
                    updated = PatchedTitlePrefix + text[StockTitlePrefix.Length..];
                }
                else if (text.Contains(StockDescriptionSnippet, StringComparison.Ordinal))
                {
                    updated = text.Replace(StockTitlePrefix, PatchedTitlePrefix, StringComparison.Ordinal);
                }

                if (updated is not null)
                {
                    control.Text = updated;
                    try { control.Parent?.UpdateLayout(); } catch (Exception) { }
                    return true;
                }
            }
        }
        catch (Exception) { }

        IReadOnlyList<IUiControl> children;
        try { children = control.GetChildren(); }
        catch (Exception) { return false; }

        for (int i = 0; i < children.Count; i++)
        {
            if (PatchTooltipSubtree(children[i], ignoreHandle, depth + 1, ref visited))
                return true;
        }

        return false;
    }

    static void RegisterPolychromaticIcon(IClientContext context, IGameServices game)
    {
        try
        {
            byte[]? stockDds = game.Files.ReadStockGameFile(BuffIconDdsPath);
            if (stockDds is null || stockDds.Length < LegacyHeaderSize)
            {
                context.Logger.Warn($"Could not read stock '{BuffIconDdsPath}'; keeping default Headhunter icon.");
                return;
            }

            if (!TryDecodeMip0(stockDds, out byte[] rgba, out int width, out int height))
            {
                context.Logger.Warn($"Unsupported DDS format in '{BuffIconDdsPath}'; keeping default Headhunter icon.");
                return;
            }

            byte[] polychromatic = RecolorPolychromatic(rgba, width, height);
            (byte[] ddsBytes, byte[] headerBytes) = BuildDdsPair(polychromatic, width, height);

            _iconDdsRegistration?.Dispose();
            _iconHeaderRegistration?.Dispose();
            _iconDdsRegistration = game.Files.RegisterVirtualFile(BuffIconDdsPath, ddsBytes, OverlayPriority);
            _iconHeaderRegistration = game.Files.RegisterVirtualFile(BuffIconHeaderPath, headerBytes, OverlayPriority);
            context.TrackDisposable(_iconDdsRegistration);
            context.TrackDisposable(_iconHeaderRegistration);
            InvalidateIcon(game);
            context.Logger.Info($"Registered polychromatic Headhunter buff icon overlay ({width}x{height}).");
        }
        catch (Exception ex)
        {
            context.Logger.Warn($"Failed to register polychromatic Headhunter buff icon: {ex.Message}");
        }
    }

    // ───────────────────────── DDS decoding & polychromatic recolor ─────────────────────────

    internal static (byte[] DdsBytes, byte[] HeaderBytes) BuildDdsPair(byte[] rgba, int width, int height)
    {
        List<MipLevel> mips = GenerateMipChain(new MipLevel(width, height, rgba));
        byte[] ddsBytes = BuildDx10Rgba8Dds(mips);
        byte[] headerBytes = BuildPoeDdsHeader(mips, ddsBytes.Length);
        return (ddsBytes, headerBytes);
    }

    internal static bool TryDecodeMip0(byte[] dds, out byte[] rgba, out int width, out int height)
    {
        rgba = [];
        width = 0;
        height = 0;

        if (dds.Length < LegacyHeaderSize || BinaryPrimitives.ReadUInt32LittleEndian(dds.AsSpan(0, 4)) != DdsMagic)
            return false;

        height = (int)BinaryPrimitives.ReadUInt32LittleEndian(dds.AsSpan(12, 4));
        width = (int)BinaryPrimitives.ReadUInt32LittleEndian(dds.AsSpan(16, 4));
        if (width <= 0 || height <= 0 || width > 1024 || height > 1024)
            return false;

        uint pfFlags = BinaryPrimitives.ReadUInt32LittleEndian(dds.AsSpan(80, 4));
        uint fourCc = BinaryPrimitives.ReadUInt32LittleEndian(dds.AsSpan(84, 4));

        if ((pfFlags & 0x4u) != 0)
        {
            if (fourCc == Dxt1FourCc)
                return TryDecodeBc1(dds, LegacyHeaderSize, width, height, out rgba);

            if (fourCc == Dx10FourCc && dds.Length >= Dx10HeaderSize)
            {
                uint dxgiFormat = BinaryPrimitives.ReadUInt32LittleEndian(dds.AsSpan(128, 4));
                if (dxgiFormat is DxgiFormatBc1Unorm or DxgiFormatBc1UnormSrgb)
                    return TryDecodeBc1(dds, Dx10HeaderSize, width, height, out rgba);

                if (dxgiFormat == DxgiFormatRgba8Unorm)
                {
                    int byteLen = width * height * 4;
                    if (dds.Length < Dx10HeaderSize + byteLen) return false;
                    rgba = new byte[byteLen];
                    Buffer.BlockCopy(dds, Dx10HeaderSize, rgba, 0, byteLen);
                    return true;
                }
            }
        }

        return false;
    }

    static bool TryDecodeBc1(byte[] dds, int dataOffset, int width, int height, out byte[] rgba)
    {
        rgba = [];
        int blocksX = (width + 3) / 4;
        int blocksY = (height + 3) / 4;
        if (dds.Length < dataOffset + (blocksX * blocksY * 8)) return false;

        rgba = new byte[width * height * 4];
        Span<byte> palette = stackalloc byte[16];

        for (int by = 0; by < blocksY; by++)
        {
            for (int bx = 0; bx < blocksX; bx++)
            {
                int bo = dataOffset + (((by * blocksX) + bx) * 8);
                ushort c0 = BinaryPrimitives.ReadUInt16LittleEndian(dds.AsSpan(bo, 2));
                ushort c1 = BinaryPrimitives.ReadUInt16LittleEndian(dds.AsSpan(bo + 2, 2));
                uint bits = BinaryPrimitives.ReadUInt32LittleEndian(dds.AsSpan(bo + 4, 4));

                UnpackRgb565(c0, out palette[0], out palette[1], out palette[2]);
                palette[3] = 255;
                UnpackRgb565(c1, out palette[4], out palette[5], out palette[6]);
                palette[7] = 255;

                if (c0 > c1)
                {
                    palette[8]  = (byte)(((2 * palette[0]) + palette[4] + 1) / 3);
                    palette[9]  = (byte)(((2 * palette[1]) + palette[5] + 1) / 3);
                    palette[10] = (byte)(((2 * palette[2]) + palette[6] + 1) / 3);
                    palette[11] = 255;
                    palette[12] = (byte)((palette[0] + (2 * palette[4]) + 1) / 3);
                    palette[13] = (byte)((palette[1] + (2 * palette[5]) + 1) / 3);
                    palette[14] = (byte)((palette[2] + (2 * palette[6]) + 1) / 3);
                    palette[15] = 255;
                }
                else
                {
                    palette[8]  = (byte)((palette[0] + palette[4]) / 2);
                    palette[9]  = (byte)((palette[1] + palette[5]) / 2);
                    palette[10] = (byte)((palette[2] + palette[6]) / 2);
                    palette[11] = 255;
                    palette[12] = palette[13] = palette[14] = palette[15] = 0;
                }

                for (int py = 0; py < 4; py++)
                {
                    int y = (by * 4) + py;
                    if (y >= height) continue;
                    for (int px = 0; px < 4; px++)
                    {
                        int x = (bx * 4) + px;
                        if (x >= width) continue;
                        int idx = (int)((bits >> (2 * ((py * 4) + px))) & 3) * 4;
                        int di = ((y * width) + x) * 4;
                        rgba[di]     = palette[idx];
                        rgba[di + 1] = palette[idx + 1];
                        rgba[di + 2] = palette[idx + 2];
                        rgba[di + 3] = palette[idx + 3];
                    }
                }
            }
        }

        return true;
    }

    static void UnpackRgb565(ushort value, out byte r, out byte g, out byte b)
    {
        int r5 = (value >> 11) & 31;
        int g6 = (value >> 5) & 63;
        int b5 = value & 31;
        r = (byte)((r5 << 3) | (r5 >> 2));
        g = (byte)((g6 << 2) | (g6 >> 4));
        b = (byte)((b5 << 3) | (b5 >> 2));
    }

    static byte[] RecolorPolychromatic(byte[] src, int width, int height)
    {
        byte[] dst = new byte[src.Length];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = ((y * width) + x) * 4;
                float r = src[i] / 255f;
                float g = src[i + 1] / 255f;
                float b = src[i + 2] / 255f;

                float max = MathF.Max(r, MathF.Max(g, b));
                float min = MathF.Min(r, MathF.Min(g, b));
                float delta = max - min;

                float hue = 0f;
                if (delta > 1e-4f)
                {
                    if (max == r) hue = 60f * (((g - b) / delta) % 6f);
                    else if (max == g) hue = 60f * (((b - r) / delta) + 2f);
                    else hue = 60f * (((r - g) / delta) + 4f);
                    if (hue < 0f) hue += 360f;
                }

                float sat = max > 1e-4f ? delta / max : 0f;

                // Mask warm orange/yellow/red emblem pixels while keeping the dark purple background untouched.
                float warmHue = (hue <= 85f || hue >= 320f) ? 1f : 0f;
                float warmth = warmHue * SmoothStep(0.05f, 0.22f, r - b) * SmoothStep(0.16f, 0.42f, max);
                if (warmth <= 0.001f)
                {
                    dst[i]     = src[i];
                    dst[i + 1] = src[i + 1];
                    dst[i + 2] = src[i + 2];
                    dst[i + 3] = src[i + 3];
                    continue;
                }

                float nx = x / (float)width;
                float ny = y / (float)height;
                float targetHue = (((nx * 0.95f) + (ny * 0.70f)) * 360f + 335f) % 360f;

                float hotCore = SmoothStep(0.72f, 0.98f, g) * SmoothStep(0.85f, 1.0f, r);
                float targetSat = Math.Clamp(MathF.Max(sat, 0.85f) * (1f - (0.42f * hotCore)), 0.35f, 1f);
                float targetVal = Math.Clamp(max * (1f + (0.12f * hotCore)), 0f, 1f);

                HsvToRgb(targetHue, targetSat, targetVal, out float pr, out float pg, out float pb);

                dst[i]     = (byte)Math.Clamp(MathF.Round((r + ((pr - r) * warmth)) * 255f), 0f, 255f);
                dst[i + 1] = (byte)Math.Clamp(MathF.Round((g + ((pg - g) * warmth)) * 255f), 0f, 255f);
                dst[i + 2] = (byte)Math.Clamp(MathF.Round((b + ((pb - b) * warmth)) * 255f), 0f, 255f);
                dst[i + 3] = src[i + 3];
            }
        }

        return dst;
    }

    static float SmoothStep(float e0, float e1, float x)
    {
        float t = Math.Clamp((x - e0) / (e1 - e0), 0f, 1f);
        return t * t * (3f - (2f * t));
    }

    static void HsvToRgb(float h, float s, float v, out float r, out float g, out float b)
    {
        float c = v * s;
        float x = c * (1f - MathF.Abs(((h / 60f) % 2f) - 1f));
        float m = v - c;
        (r, g, b) = h switch
        {
            < 60f  => (c, x, 0f),
            < 120f => (x, c, 0f),
            < 180f => (0f, c, x),
            < 240f => (0f, x, c),
            < 300f => (x, 0f, c),
            _      => (c, 0f, x),
        };
        r += m;
        g += m;
        b += m;
    }

    // ───────────────────────── PoE 3.29 DX10 RGBA8 .dds + .dds.header encoding ─────────────────────────

    sealed record MipLevel(int Width, int Height, byte[] Pixels);

    static List<MipLevel> GenerateMipChain(MipLevel mip0)
    {
        var mips = new List<MipLevel> { mip0 };
        MipLevel current = mip0;
        while (current.Width > 1 || current.Height > 1)
        {
            current = DownsampleHalf(current);
            mips.Add(current);
        }

        return mips;
    }

    static MipLevel DownsampleHalf(MipLevel src)
    {
        int nextW = Math.Max(1, src.Width >> 1);
        int nextH = Math.Max(1, src.Height >> 1);
        byte[] dst = new byte[nextW * nextH * 4];
        byte[] pixels = src.Pixels;

        for (int y = 0; y < nextH; y++)
        {
            int sy0 = Math.Min(y * 2, src.Height - 1);
            int sy1 = Math.Min((y * 2) + 1, src.Height - 1);
            for (int x = 0; x < nextW; x++)
            {
                int sx0 = Math.Min(x * 2, src.Width - 1);
                int sx1 = Math.Min((x * 2) + 1, src.Width - 1);

                int p00 = ((sy0 * src.Width) + sx0) * 4;
                int p10 = ((sy0 * src.Width) + sx1) * 4;
                int p01 = ((sy1 * src.Width) + sx0) * 4;
                int p11 = ((sy1 * src.Width) + sx1) * 4;

                int di = ((y * nextW) + x) * 4;
                for (int c = 0; c < 4; c++)
                {
                    int sum = pixels[p00 + c] + pixels[p10 + c] + pixels[p01 + c] + pixels[p11 + c];
                    dst[di + c] = (byte)((sum + 2) >> 2);
                }
            }
        }

        return new MipLevel(nextW, nextH, dst);
    }

    static byte[] BuildDx10Rgba8Dds(List<MipLevel> mips)
    {
        MipLevel mip0 = mips[0];
        int totalPayload = 0;
        foreach (MipLevel mip in mips) totalPayload += mip.Pixels.Length;

        byte[] output = new byte[Dx10HeaderSize + totalPayload];
        Span<byte> header = output.AsSpan(0, Dx10HeaderSize);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(0, 4), DdsMagic);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(4, 4), 124u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(8, 4), 0x00021007u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(12, 4), (uint)mip0.Height);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(16, 4), (uint)mip0.Width);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(24, 4), 1u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(28, 4), (uint)mips.Count);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(76, 4), 32u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(80, 4), 0x4u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(84, 4), Dx10FourCc);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(108, 4), mips.Count > 1 ? 0x00401008u : 0x00001000u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(128, 4), DxgiFormatRgba8Unorm);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(132, 4), 3u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(140, 4), 1u);

        int offset = Dx10HeaderSize;
        foreach (MipLevel mip in mips)
        {
            Buffer.BlockCopy(mip.Pixels, 0, output, offset, mip.Pixels.Length);
            offset += mip.Pixels.Length;
        }

        return output;
    }

    static byte[] BuildPoeDdsHeader(List<MipLevel> mips, int fullDdsLength)
    {
        int startMip = 0;
        for (int i = 0; i < mips.Count; i++)
        {
            startMip = i;
            if (Math.Max(mips[i].Width, mips[i].Height) <= 20) break;
        }

        List<MipLevel> tailMips = mips.GetRange(startMip, mips.Count - startMip);
        byte[] embeddedDds = BuildLegacyRgba8Dds(tailMips);
        byte[] output = new byte[PoeHeaderPrefixSize + embeddedDds.Length];

        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(0, 4), PoeHeaderVersion);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(4, 4), (uint)mips[0].Width);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(8, 4), (uint)mips[0].Height);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(12, 4), (uint)mips.Count);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(16, 4), PoeHeaderFormatRgba8);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(20, 4), (uint)embeddedDds.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(24, 4), (uint)fullDdsLength);
        Buffer.BlockCopy(embeddedDds, 0, output, PoeHeaderPrefixSize, embeddedDds.Length);

        return output;
    }

    static byte[] BuildLegacyRgba8Dds(List<MipLevel> mips)
    {
        MipLevel top = mips[0];
        int totalPayload = 0;
        foreach (MipLevel mip in mips) totalPayload += mip.Pixels.Length;

        byte[] output = new byte[LegacyHeaderSize + totalPayload];
        Span<byte> header = output.AsSpan(0, LegacyHeaderSize);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(0, 4), DdsMagic);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(4, 4), 124u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(8, 4), 0x0002100Fu);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(12, 4), (uint)top.Height);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(16, 4), (uint)top.Width);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(20, 4), (uint)(top.Width * 4));
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(24, 4), 1u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(28, 4), (uint)mips.Count);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(76, 4), 32u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(80, 4), 0x41u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(88, 4), 32u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(92, 4), 0x000000FFu);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(96, 4), 0x0000FF00u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(100, 4), 0x00FF0000u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(104, 4), 0xFF000000u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(108, 4), mips.Count > 1 ? 0x00401008u : 0x00001000u);

        int offset = LegacyHeaderSize;
        foreach (MipLevel mip in mips)
        {
            Buffer.BlockCopy(mip.Pixels, 0, output, offset, mip.Pixels.Length);
            offset += mip.Pixels.Length;
        }

        return output;
    }
}
