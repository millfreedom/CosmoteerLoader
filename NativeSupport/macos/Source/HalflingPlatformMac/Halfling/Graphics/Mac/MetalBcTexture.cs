using System;
using System.Buffers.Binary;

namespace Halfling.Graphics.Mac;

internal static class MetalBcTexture
{
    // Preserve DDS and compressed cache compatibility on GPUs without native BC sampling.
    internal static unsafe TextureData Decode(TextureData source)
    {
        bool hasAlphaBlock = source.Format == TextureFormat.BC3;
        if (!hasAlphaBlock && source.Format != TextureFormat.BC1)
            throw new ArgumentException("Expected BC1 or BC3 texture data.", nameof(source));

        var output = new TextureData(source.PixelSize, source.MipLevels);
        try
        {
            Span<IntColor> palette = stackalloc IntColor[4];
            Span<byte> alpha = stackalloc byte[8];
            int blockBytes = hasAlphaBlock ? 16 : 8;
            for (int level = 0; level < source.MipLevels; level++)
            {
                source.GetMipLevelData(level, out nint input, out var size, out _, out int blockStride);
                output.GetMipLevelData(level, out nint outputPixels, out _, out _, out int pixelStride);
                for (int y = 0; y < size.Y; y += 4)
                {
                    for (int x = 0; x < size.X; x += 4)
                    {
                        nint blockStart = input + y / 4 * blockStride + x / 4 * blockBytes;
                        var block = new ReadOnlySpan<byte>((void*)blockStart, blockBytes);
                        ReadOnlySpan<byte> colorBlock = hasAlphaBlock ? block[8..] : block;
                        FillColorPalette(colorBlock, palette, hasAlphaBlock);
                        uint colorIndices = BinaryPrimitives.ReadUInt32LittleEndian(colorBlock[4..]);
                        ulong alphaIndices = 0;
                        if (hasAlphaBlock)
                        {
                            FillAlphaPalette(block[0], block[1], alpha);
                            alphaIndices = BinaryPrimitives.ReadUInt64LittleEndian(block) >> 16;
                        }
                        int width = Math.Min(4, size.X - x);
                        int height = Math.Min(4, size.Y - y);
                        for (int row = 0; row < height; row++)
                        {
                            var destination = (IntColor*)(outputPixels + (y + row) * pixelStride) + x;
                            for (int col = 0; col < width; col++)
                            {
                                int index = row * 4 + col;
                                IntColor color = palette[(int)(colorIndices >> (index * 2) & 3)];
                                if (hasAlphaBlock)
                                    color.A = alpha[(int)(alphaIndices >> (index * 3) & 7)];
                                destination[col] = color;
                            }
                        }
                    }
                }
            }
            return output;
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }

    private static void FillColorPalette(ReadOnlySpan<byte> block, Span<IntColor> palette, bool fourColors)
    {
        ushort first = BinaryPrimitives.ReadUInt16LittleEndian(block);
        ushort second = BinaryPrimitives.ReadUInt16LittleEndian(block[2..]);
        IntColor a = palette[0] = DecodeRgb565(first);
        IntColor b = palette[1] = DecodeRgb565(second);
        if (fourColors || first > second)
        {
            palette[2] = Blend(a, b, 1, 3);
            palette[3] = Blend(a, b, 2, 3);
        }
        else
        {
            palette[2] = Blend(a, b, 1, 2);
            palette[3] = IntColor.Zero;
        }
    }

    private static IntColor DecodeRgb565(ushort value)
    {
        int r = value >> 11;
        int g = value >> 5 & 63;
        int b = value & 31;
        return new IntColor((byte)(r << 3 | r >> 2), (byte)(g << 2 | g >> 4), (byte)(b << 3 | b >> 2), 255);
    }

    private static IntColor Blend(IntColor a, IntColor b, int step, int steps) => new(
        Blend(a.R, b.R, step, steps), Blend(a.G, b.G, step, steps), Blend(a.B, b.B, step, steps), 255);

    private static byte Blend(byte a, byte b, int step, int steps) =>
        (byte)(((steps - step) * a + step * b) / steps);

    private static void FillAlphaPalette(byte a, byte b, Span<byte> palette)
    {
        palette[0] = a;
        palette[1] = b;
        int steps = a > b ? 7 : 5;
        for (int step = 1; step < steps; step++)
            palette[step + 1] = Blend(a, b, step, steps);
        if (steps == 5)
        {
            palette[6] = 0;
            palette[7] = 255;
        }
    }
}
