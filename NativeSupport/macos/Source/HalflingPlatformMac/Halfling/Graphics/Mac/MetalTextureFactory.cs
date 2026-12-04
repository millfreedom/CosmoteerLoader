using System;
using Halfling.Geometry;
using Metal.NET;

namespace Halfling.Graphics.Mac;

internal sealed class MetalTextureFactory : TextureFactory, IDisposable
{
    private readonly MetalGraphicsManager _graphics;
    private readonly nint[,,] _samplers = new nint[2, 2, 2];
    private bool _disposed;

    internal MetalTextureFactory(MetalGraphicsManager graphics) => _graphics = graphics;

    protected override Texture CreateTexture(TextureData data, bool ownsData, Texture.CreationParameters createParams,
        TextureSampleMode sampleMode, TextureUVMode uMode, TextureUVMode vMode, PerformanceMode perfMode,
        IntVector2 sourceSize)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return new MetalTexture(_graphics, data, ownsData, createParams, perfMode, sourceSize)
        {
            SampleMode = sampleMode,
            UMode = uMode,
            VMode = vMode,
        };
    }

    internal nint GetSampler(TextureSampleMode filter, TextureUVMode uMode, TextureUVMode vMode)
    {
        lock (_samplers)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ref nint sampler = ref _samplers[(int)filter, (int)uMode, (int)vMode];
            if (sampler != 0)
                return sampler;

            using var pool = MetalNative.AutoreleasePool();
            var minMag = filter == TextureSampleMode.Point ? MTLSamplerMinMagFilter.Nearest : MTLSamplerMinMagFilter.Linear;
            using var descriptor = new MTLSamplerDescriptor
            {
                MinFilter = minMag,
                MagFilter = minMag,
                MipFilter = MTLSamplerMipFilter.Linear,
                SAddressMode = uMode == TextureUVMode.Wrap ? MTLSamplerAddressMode.Repeat : MTLSamplerAddressMode.ClampToEdge,
                TAddressMode = vMode == TextureUVMode.Wrap ? MTLSamplerAddressMode.Repeat : MTLSamplerAddressMode.ClampToEdge,
                RAddressMode = MTLSamplerAddressMode.ClampToEdge,
            };
            sampler = MetalNative.Require(new MTLDevice(_graphics.Device).MakeSamplerState(descriptor).NativePtr,
                "create the requested sampler state");
            return sampler;
        }
    }

    public void Dispose()
    {
        lock (_samplers)
        {
            if (_disposed)
                return;

            _disposed = true;
            foreach (nint sampler in _samplers)
                MetalNative.Release(sampler);
            Array.Clear(_samplers);
        }
    }
}
