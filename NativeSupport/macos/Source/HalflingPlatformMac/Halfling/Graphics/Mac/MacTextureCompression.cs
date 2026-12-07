#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Halfling.Geometry;
using TeximpNet;
using TeximpNet.Compression;
using TeximpNet.DDS;
using EncoderFormat = TeximpNet.Compression.CompressionFormat;

namespace Halfling.Graphics.Mac;

public static class MacTextureCompression
{
    private static readonly int WorkerCount = Math.Max(1, Environment.ProcessorCount - 1);
    private static readonly ParallelOptions Workers = new()
    {
        TaskScheduler = new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default, WorkerCount).ConcurrentScheduler,
    };

    public static TextureData Encode(TextureData source, CompressionFormat compression)
    {
        var (format, encoderFormat) = compression switch
        {
            CompressionFormat.NoAlpha => (TextureFormat.BC1, EncoderFormat.DXT1),
            CompressionFormat.AlphaCutout => (TextureFormat.BC1, EncoderFormat.DXT1a),
            CompressionFormat.FullAlpha => (TextureFormat.BC3, EncoderFormat.DXT5),
            CompressionFormat.NormalMap => (TextureFormat.BC3, EncoderFormat.DXT5n),
            _ => throw new ArgumentOutOfRangeException(nameof(compression)),
        };
        IntVector2 size = source.PixelSize;
        if (size.X % 4 != 0 || size.Y % 4 != 0)
            throw new InvalidOperationException("Texture dimensions must be a multiple of four for block compression.");

        var encoded = new TextureData(size, source.MipLevels, format);
        try
        {
            var chunks = new List<Chunk>();
            for (int level = 0; level < source.MipLevels; level++)
            {
                source.GetMipLevelData(level, out nint input, out IntVector2 mipSize, out _, out int inputStride);
                encoded.GetMipLevelData(level, out nint output, out _, out _, out int outputStride);
                int rows = ChunkRows(mipSize);
                for (int row = 0; row < mipSize.Y; row += rows)
                {
                    chunks.Add(new Chunk(mipSize.X, Math.Min(rows, mipSize.Y - row), input + row * inputStride,
                        inputStride, output + row / 4 * outputStride, outputStride));
                }
            }

            if (chunks.Count == 1)
            {
                using Compressor compressor = CreateCompressor(encoderFormat);
                chunks[0].Encode(compressor);
            }
            else
            {
                Parallel.For(0, chunks.Count, Workers,
                    () => CreateCompressor(encoderFormat),
                    (index, _, compressor) =>
                    {
                        chunks[index].Encode(compressor);
                        return compressor;
                    },
                    compressor => compressor.Dispose());
            }
            return encoded;
        }
        catch
        {
            encoded.Dispose();
            throw;
        }
    }

    private static int ChunkRows(IntVector2 size)
    {
        const int minimumPixels = 16 * 1024;
        int maximumPixels = Math.Max(minimumPixels, 1024 * 1024 / WorkerCount);
        int maximumRows = Math.Max(4, Mathx.MultipleFloor(maximumPixels / size.X, 4));
        int minimumRows = Mathx.MultipleCeiling((minimumPixels - 1) / size.X + 1, 4);
        int rowsPerWorker = Mathx.MultipleCeiling((size.Y - 1) / WorkerCount + 1, 4);
        return Math.Min(maximumRows, Math.Max(minimumRows, rowsPerWorker));
    }

    private static Compressor CreateCompressor(EncoderFormat format)
    {
        var compressor = new Compressor();
        try
        {
            compressor.Input.GenerateMipmaps = false;
            compressor.Output.OutputHeader = false;
            compressor.Compression.Format = format;
            compressor.Compression.Quality = CompressionQuality.Production;
            return compressor;
        }
        catch
        {
            compressor.Dispose();
            throw;
        }
    }

    private readonly record struct Chunk(int Width, int Height, nint Input, int InputStride, nint Output, int OutputStride)
    {
        internal unsafe void Encode(Compressor compressor)
        {
            compressor.Input.SetTextureLayout(TextureType.Texture2D, Width, Height);
            compressor.Input.SetMipmapData(Input, isBGRA: true,
                new ImageInfo(Width, Height, 1, 0, 0, InputStride, InputStride * Height));
            if (!compressor.Process(out var dds))
                throw new InvalidOperationException("Texture compression failed.");
            using (dds)
            {
                MipData data = dds.MipChains[0][0];
                int expectedBytes = (Height + 3) / 4 * OutputStride;
                if (data.SizeInBytes != expectedBytes)
                    throw new InvalidOperationException("Texture compression returned an unexpected block count.");
                Unsafe.CopyBlock((void*)Output, (void*)data.Data, (uint)expectedBytes);
            }
        }
    }
}
