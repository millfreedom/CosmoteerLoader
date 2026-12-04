using System;
using System.ComponentModel;
using System.Threading;
using Halfling.Geometry;
using Metal.NET;

namespace Halfling.Graphics.Mac;

internal interface IMetalTexture
{
    nint Handle { get; }
    nint Sampler { get; }
    long BindingVersion { get; }
}

internal sealed class MetalTexture : Texture, IMetalTexture
{
    private readonly MetalGraphicsManager _graphics;
    private TextureData _data;
    private IntVector2 _actualSize;
    private int _mipLevels;
    private nint _handle;
    private uint _dirty; // One bit per dirty mip level.
    private MetalGraphicsManager.ResourceUse _use;
    private long _bindingVersion;
    private string _debugName;
    private TextureSampleMode _sampleMode = TextureSampleMode.Linear;
    private TextureUVMode _uMode;
    private TextureUVMode _vMode;

    internal MetalTexture(MetalGraphicsManager graphics, TextureData data, bool ownsData,
        CreationParameters createParams, PerformanceMode mode, IntVector2 sourceSize)
        : base(createParams, mode, sourceSize)
    {
        _graphics = graphics;
        bool mutable = mode != PerformanceMode.Immutable;
        _data = mutable ? (ownsData ? data : data.Clone()) : null;
        try
        {
            _actualSize = data.PixelSize;
            _mipLevels = data.MipLevels;
            SourceSize = sourceSize;
            _handle = Upload(_data ?? data);
            graphics.TrackResource(this);
        }
        catch
        {
            MetalNative.Release(_handle);
            _handle = 0;
            _data?.Dispose();
            throw;
        }
        finally
        {
            if (ownsData && !mutable)
                data.Dispose();
        }
    }

    public override IntVector2 ActualSize => _actualSize;
    public override int MipLevels => _mipLevels;
    long IMetalTexture.BindingVersion => Volatile.Read(ref _bindingVersion);

    public nint Handle
    {
        get
        {
            ObjectDisposedException.ThrowIf(_handle == 0, this);
            if (_dirty != 0)
            {
                lock (_graphics.ContextLock)
                {
                    ObjectDisposedException.ThrowIf(_handle == 0, this);
                    if (_dirty == 0)
                        return _handle;
                    if (_use?.Completed != false)
                    {
                        using var pool = MetalNative.AutoreleasePool();
                        using TextureData decoded = DecodeForDevice(_data);
                        UploadMipLevels(_handle, decoded ?? _data, _dirty);
                    }
                    else
                    {
                        // The current texture is still referenced by an encoded draw.
                        nint updated = Upload(_data);
                        MetalNative.Release(_handle);
                        _handle = updated;
                    }
                    _use = null;
                    _dirty = 0;
                }
            }
            return _handle;
        }
    }

    internal void MarkInUse(MetalGraphicsManager graphics)
    {
        if (_data != null)
            _use = graphics.TrackResourceUse();
    }

    public nint Sampler
    {
        get
        {
            ObjectDisposedException.ThrowIf(_handle == 0, this);
            return ((MetalTextureFactory)_graphics.Textures).GetSampler(_sampleMode, _uMode, _vMode);
        }
    }

    public override TextureSampleMode SampleMode
    {
        get => _sampleMode;
        set
        {
            ObjectDisposedException.ThrowIf(_handle == 0, this);
            value = MetalTextureNative.ValidateMode(value);
            if (_sampleMode != value)
            {
                _graphics.OnTextureChanging(this);
                _sampleMode = value;
                PublishBindingChange();
            }
        }
    }

    public override TextureUVMode UMode
    {
        get => _uMode;
        set
        {
            ObjectDisposedException.ThrowIf(_handle == 0, this);
            value = MetalTextureNative.ValidateMode(value);
            if (_uMode != value)
            {
                _graphics.OnTextureChanging(this);
                _uMode = value;
                PublishBindingChange();
            }
        }
    }

    public override TextureUVMode VMode
    {
        get => _vMode;
        set
        {
            ObjectDisposedException.ThrowIf(_handle == 0, this);
            value = MetalTextureNative.ValidateMode(value);
            if (_vMode != value)
            {
                _graphics.OnTextureChanging(this);
                _vMode = value;
                PublishBindingChange();
            }
        }
    }

    public override string DebugName
    {
        get => _debugName;
        set
        {
            ObjectDisposedException.ThrowIf(_handle == 0, this);
            MetalTextureNative.SetLabel(_handle, value);
            _debugName = value;
        }
    }

    public override IntColor this[int x, int y, int mipLevel = 0]
    {
        get => GetData()[x, y, mipLevel];
        set
        {
            _graphics.OnTextureChanging(this);
            GetData()[x, y, mipLevel] = value;
            _dirty |= 1u << mipLevel;
            PublishBindingChange();
        }
    }

    public override Texture Clone(PerformanceMode perfMode)
    {
        return new MetalTexture(_graphics, GetData(), ownsData: false, CreateParams, perfMode, SourceSize)
        {
            SampleMode = SampleMode,
            UMode = UMode,
            VMode = VMode,
        };
    }

    public override void UploadHint()
    {
        GetData();
        _ = Handle;
    }

    public override void Resize(IntVector2? newSize, int? newMipLevels, bool keepData)
    {
        TextureData current = GetData();
        IntVector2 size = newSize ?? ActualSize;
        int levels = newMipLevels ?? MipLevels;
        if (keepData && size == ActualSize && levels == MipLevels)
            return;

        using TextureData resized = keepData ? current.Clone() : new TextureData(size, levels, current.Format);
        if (keepData)
        {
            if (size != ActualSize)
                resized.Resize(size, ResizeMode.CanvasOnly);
            if (levels != MipLevels)
                resized.SetMipmapLevels(levels);
        }
        Reload(resized);
    }

    public override void Reload(TextureData data)
    {
        ObjectDisposedException.ThrowIf(_handle == 0, this);
        _graphics.OnTextureChanging(this);
        TextureData replacement = _data == null ? null : data.Clone();
        nint uploaded;
        try
        {
            uploaded = Upload(replacement ?? data);
        }
        catch
        {
            replacement?.Dispose();
            throw;
        }

        MetalNative.Release(_handle);
        _data?.Dispose();
        _handle = uploaded;
        _data = replacement;
        _actualSize = data.PixelSize;
        _mipLevels = data.MipLevels;
        SourceSize = new IntVector2(Math.Min(SourceSize.X, ActualSize.X), Math.Min(SourceSize.Y, ActualSize.Y));
        _use = null;
        _dirty = 0;
        PublishBindingChange();
    }

    public override nint GetUnsafeTempPointer(int mipLevel, out int strideBytes, bool readOnly)
    {
        GetData().GetMipLevelData(mipLevel, out nint pixels, out _, out _, out strideBytes);
        if (!readOnly)
        {
            _graphics.OnTextureChanging(this);
            _dirty |= 1u << mipLevel;
            PublishBindingChange();
        }
        return pixels;
    }

    public override IntVector2 GetMipLevelSize(int mipLevel)
    {
        ObjectDisposedException.ThrowIf(_handle == 0, this);
        if ((uint)mipLevel >= (uint)MipLevels)
            throw new ArgumentOutOfRangeException(nameof(mipLevel));
        return TextureData.CalculateMipmapLevelSize(ActualSize, mipLevel);
    }

    protected override GraphicsManager GetGraphicsManager() => _graphics;

    ~MetalTexture() => Dispose(disposing: false);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            lock (_graphics.ContextLock)
                DisposeCore(disposing: true);
        }
        else
        {
            DisposeCore(disposing: false);
        }
    }

    private void DisposeCore(bool disposing)
    {
        if (_handle == 0)
            return;

        try
        {
            if (disposing && (_graphics.Shader ?? _graphics.DefaultShader) != null)
                base.Dispose(disposing);
        }
        finally
        {
            MetalNative.Release(_handle);
            _handle = 0;
            if (disposing)
            {
                _data?.Dispose();
                GC.SuppressFinalize(this);
            }
        }
    }

    private TextureData GetData()
    {
        ObjectDisposedException.ThrowIf(_handle == 0, this);
        return _data ?? throw new InvalidOperationException("Cannot access the CPU data of an immutable texture.");
    }

    private void PublishBindingChange()
    {
        Interlocked.Increment(ref _bindingVersion);
        _graphics.OnTextureBindingChanged();
    }

    private nint Upload(TextureData data)
    {
        using var pool = MetalNative.AutoreleasePool();
        nint device = _graphics.Device;
        using TextureData decoded = DecodeForDevice(data);
        data = decoded ?? data;
        nint format = data.Format switch
        {
            TextureFormat.B8G8R8A8 => MetalTextureNative.Bgra8,
            TextureFormat.BC1 => MetalTextureNative.Bc1,
            TextureFormat.BC3 => MetalTextureNative.Bc3,
            _ => throw new ArgumentOutOfRangeException(nameof(data), data.Format, "Unknown texture format."),
        };
        nint texture = MetalTextureNative.CreateTexture2D(
            device, format, data.PixelSize, data.MipLevels, MetalTextureNative.ShaderRead, cpuAccessible: true);
        try
        {
            UploadMipLevels(texture, data, uint.MaxValue);
            if (_debugName != null)
                MetalTextureNative.SetLabel(texture, _debugName);
            return texture;
        }
        catch
        {
            MetalNative.Release(texture);
            throw;
        }
    }

    private TextureData DecodeForDevice(TextureData data) =>
        (data.Format is TextureFormat.BC1 or TextureFormat.BC3) &&
        !MetalTextureNative.SupportsBcCompression(_graphics.Device) ? MetalBcTexture.Decode(data) : null;

    private static void UploadMipLevels(nint texture, TextureData data, uint levels)
    {
        for (int level = 0; level < data.MipLevels; level++)
        {
            if ((levels & (1u << level)) == 0)
                continue;
            data.GetMipLevelData(level, out nint pixels, out IntVector2 size, out _, out int stride);
            MetalTextureNative.ReplaceBytes(texture, level, size, pixels, stride);
        }
    }
}

internal static class MetalTextureNative
{
    internal const int Bgra8 = 80;
    internal const int Bc1 = 130;
    internal const int Bc3 = 134;
    internal const int DepthStencil = 260;
    internal const int ShaderRead = 1;
    internal const int RenderTargetUsage = 4;

    internal static bool SupportsBcCompression(nint device) =>
        new MTLDevice(device).SupportsBCTextureCompression;

    private static bool HasUnifiedMemory(nint device) => new MTLDevice(device).HasUnifiedMemory;

    internal static nint CreateTexture2D(nint device, nint pixelFormat, IntVector2 size, int mipLevels,
        nint usage, bool cpuAccessible, int sampleCount = 1)
    {
        // Intel GPUs with dedicated memory use managed textures for CPU access.
#pragma warning disable CS0618
        var storage = cpuAccessible
            ? (HasUnifiedMemory(device) ? MTLStorageMode.Shared : MTLStorageMode.Managed)
            : MTLStorageMode.Private;
#pragma warning restore CS0618
        using var pool = MetalNative.AutoreleasePool();
        using var descriptor = new MTLTextureDescriptor
        {
            TextureType = sampleCount == 1 ? MTLTextureType.MTL2D : MTLTextureType.MTL2DMultisample,
            PixelFormat = (MTLPixelFormat)pixelFormat,
            Width = (nuint)size.X,
            Height = (nuint)size.Y,
            MipmapLevelCount = (nuint)mipLevels,
            SampleCount = (nuint)sampleCount,
            Usage = (MTLTextureUsage)usage,
            StorageMode = storage,
        };
        var texture = new MTLDevice(device).MakeTexture(descriptor);
        if (texture.IsNull)
            throw new InvalidOperationException($"Metal could not allocate a {size.X}x{size.Y} texture with pixel format {pixelFormat}.");
        return texture.NativePtr;
    }

    internal static void ReplaceBytes(nint texture, int level, IntVector2 size, nint pixels, int stride) =>
        new MTLTexture(texture).Replace(FullRegion(size), (nuint)level, pixels, (nuint)stride);

    internal static void CopyRegion(nint encoder, nint source, int sourceMipLevel, IntRect sourceRect,
        nint destination, IntVector2 destinationOrigin, int destinationMipLevel = 0) =>
        new MTLBlitCommandEncoder(encoder).Copy(
            new MTLTexture(source), 0, (nuint)sourceMipLevel, new MTLOrigin((nuint)sourceRect.X, (nuint)sourceRect.Y, 0),
            new MTLSize((nuint)sourceRect.Width, (nuint)sourceRect.Height, 1), new MTLTexture(destination),
            0, (nuint)destinationMipLevel, new MTLOrigin((nuint)destinationOrigin.X, (nuint)destinationOrigin.Y, 0));

    internal static void GenerateMipmaps(nint encoder, nint texture) =>
        new MTLBlitCommandEncoder(encoder).GenerateMipmaps(new MTLTexture(texture));

    private static void Synchronize(nint encoder, nint texture)
    {
        // Synchronize updates the CPU copy of the managed staging texture.
#pragma warning disable CS0618
        new MTLBlitCommandEncoder(encoder).Synchronize((MTLResource)new MTLTexture(texture));
#pragma warning restore CS0618
    }

    private static void ReadBytes(nint texture, IntVector2 size, nint pixels, int stride) =>
        new MTLTexture(texture).GetBytes(pixels, (nuint)stride, FullRegion(size), 0);

    private static MTLRegion FullRegion(IntVector2 size) =>
        new(new MTLOrigin(0, 0, 0), new MTLSize((nuint)size.X, (nuint)size.Y, 1));

    internal static void SetLabel(nint handle, string label)
    {
        using var pool = MetalNative.AutoreleasePool();
        using NSString nativeLabel = label == null ? default : new NSString(label);
        var texture = new MTLTexture(handle);
        texture.Label = nativeLabel;
    }

    internal static nint CreateDepthStencil(nint device, IntVector2 size, int sampleCount) =>
        CreateTexture2D(device, DepthStencil, size, 1, RenderTargetUsage, cpuAccessible: false, sampleCount);

    internal static int SampleCount(nint texture) => (int)new MTLTexture(texture).SampleCount;

    internal static TextureData ReadColorTexture(MetalGraphicsManager graphics, nint texture, IntVector2 size, int mipLevel = 0)
    {
        nint staging = CreateTexture2D(graphics.Device, Bgra8, size, 1, ShaderRead, cpuAccessible: true);
        try
        {
            var sourceRect = new IntRect(IntVector2.Zero, size);
            bool synchronize = !HasUnifiedMemory(graphics.Device);
            graphics.Blit(encoder =>
            {
                CopyRegion(encoder, texture, mipLevel, sourceRect, staging, IntVector2.Zero);
                if (synchronize)
                    Synchronize(encoder, staging);
            }, waitForCompletion: true);

            var data = new TextureData(size);
            try
            {
                data.GetMipLevelData(0, out nint pixels, out _, out _, out int stride);
                ReadBytes(staging, size, pixels, stride);
                return data;
            }
            catch
            {
                data.Dispose();
                throw;
            }
        }
        finally
        {
            MetalNative.Release(staging);
        }
    }

    internal static T ValidateMode<T>(T mode) where T : struct, Enum
    {
        if (!Enum.IsDefined(mode))
            throw new InvalidEnumArgumentException("value", Convert.ToInt32(mode), typeof(T));
        return mode;
    }
}
