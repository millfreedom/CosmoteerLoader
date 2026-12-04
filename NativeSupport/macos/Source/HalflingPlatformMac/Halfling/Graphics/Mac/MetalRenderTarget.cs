using System;
using System.Threading;
using Halfling.Geometry;

namespace Halfling.Graphics.Mac;

internal sealed class MetalRenderTarget : RenderTarget, IMetalTexture
{
    private readonly MetalGraphicsManager _graphics;
    private nint _color;
    private nint _depthStencil;
    private nint _linkedDepthStencil;
    private nint _multisampleColor;
    private int _multisampleCount;
    private bool _multisampleColorValid;
    private bool _colorNeedsResolve;
    private IntVector2 _actualSize;
    private int _mipLevels;
    private readonly int _ownedSampleCount;
    private TextureData _readBack;
    private string _debugName;
    private TextureSampleMode _sampleMode = TextureSampleMode.Linear;
    private TextureUVMode _uMode;
    private TextureUVMode _vMode;
    private long _bindingVersion;

    internal MetalRenderTarget(MetalGraphicsManager graphics, IntVector2 size, bool depthStencil, int mipLevels,
        int sampleCount = 1)
        : base(size)
    {
        _graphics = graphics;
        _ownedSampleCount = sampleCount;
        _actualSize = size;
        int maxMipLevels = TextureData.CalculateMaxMipmapLevels(size);
        if (mipLevels < 0 || mipLevels > maxMipLevels)
            throw new ArgumentOutOfRangeException(nameof(mipLevels));
        _mipLevels = mipLevels == 0 ? maxMipLevels : mipLevels;

        _color = MetalTextureNative.CreateTexture2D(graphics.Device, MetalTextureNative.Bgra8, size, MipLevels,
            MetalTextureNative.ShaderRead | MetalTextureNative.RenderTargetUsage, cpuAccessible: false);
        try
        {
            if (depthStencil)
                _depthStencil = MetalTextureNative.CreateDepthStencil(graphics.Device, size, sampleCount);
            graphics.InitializeRenderTargetColor(_color, MipLevels);
            graphics.TrackResource(this);
        }
        catch
        {
            MetalNative.Release(_depthStencil);
            MetalNative.Release(_color);
            _depthStencil = 0;
            _color = 0;
            throw;
        }
    }

    public override IntVector2 ActualSize => _actualSize;
    public override int MipLevels => _mipLevels;
    public override bool HasDepthStencil => _depthStencil != 0;
    long IMetalTexture.BindingVersion => Volatile.Read(ref _bindingVersion);
    internal int SampleCount => HasDepthStencil ? _ownedSampleCount :
        _linkedDepthStencil == 0 ? 1 : MetalTextureNative.SampleCount(_linkedDepthStencil);

    internal nint GetColorAttachment(bool clearColor, int sampleCount)
    {
        if (_colorNeedsResolve && sampleCount != _multisampleCount)
        {
            if (clearColor)
                SetPendingColorResolve(false);
            else
                GetReadableColor();
        }
        if (sampleCount == 1)
        {
            _multisampleColorValid = false;
            return Handle;
        }
        if (_multisampleColor == 0 || _multisampleCount != sampleCount)
        {
            nint replacement = MetalTextureNative.CreateTexture2D(_graphics.Device, MetalTextureNative.Bgra8,
                ActualSize, 1, MetalTextureNative.RenderTargetUsage, cpuAccessible: false, sampleCount);
            MetalNative.Release(_multisampleColor);
            _multisampleColor = replacement;
            _multisampleCount = sampleCount;
            _multisampleColorValid = false;
        }
        if (!_multisampleColorValid && !clearColor)
            _graphics.RestoreMultisampleColor(Handle, _multisampleColor, sampleCount);
        _multisampleColorValid = true;
        return _multisampleColor;
    }

    internal void SetPendingColorResolve(bool pending)
    {
        if (_colorNeedsResolve == pending)
            return;
        _colorNeedsResolve = pending;
        _graphics.OnPendingColorResolveChanged(pending);
    }

    internal nint GetReadableColor()
    {
        _graphics.EncodePendingClear(this);
        nint color = Handle;
        if (_colorNeedsResolve)
        {
            lock (_graphics.ContextLock)
            {
                if (_colorNeedsResolve)
                {
                    color = Handle;
                    _graphics.ResolveMultisampleColor(_multisampleColor, color);
                    SetPendingColorResolve(false);
                }
            }
        }
        return color;
    }

    public nint Handle
    {
        get
        {
            ObjectDisposedException.ThrowIf(_color == 0, this);
            return _color;
        }
    }

    public nint Sampler
    {
        get
        {
            ObjectDisposedException.ThrowIf(_color == 0, this);
            return ((MetalTextureFactory)_graphics.Textures).GetSampler(_sampleMode, _uMode, _vMode);
        }
    }

    internal nint DepthStencilHandle
    {
        get
        {
            ObjectDisposedException.ThrowIf(_color == 0, this);
            return _depthStencil != 0 ? _depthStencil : _linkedDepthStencil;
        }
    }

    public override TextureSampleMode SampleMode
    {
        get => _sampleMode;
        set
        {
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
            MetalTextureNative.SetLabel(Handle, value);
            if (_depthStencil != 0)
                MetalTextureNative.SetLabel(_depthStencil, value);
            _debugName = value;
        }
    }

    public override IntVector2 GetMipLevelSize(int mipLevel)
    {
        if ((uint)mipLevel >= (uint)MipLevels)
            throw new ArgumentOutOfRangeException(nameof(mipLevel));
        return TextureData.CalculateMipmapLevelSize(ActualSize, mipLevel);
    }

    public override void Resize(IntVector2? newSize, int? newMipLevels, bool keepData)
    {
        ObjectDisposedException.ThrowIf(_color == 0, this);
        if (keepData)
            throw new InvalidOperationException("Keeping data is not supported when resizing render targets.");

        IntVector2 size = newSize ?? ActualSize;
        int levels = newMipLevels ?? MipLevels;
        bool sizeChanged = size != ActualSize;
        if (!sizeChanged && levels == MipLevels)
            return;
        if (size.X < 1 || size.Y < 1)
            throw new ArgumentOutOfRangeException(nameof(newSize));
        if (levels < 1 || levels > TextureData.CalculateMaxMipmapLevels(size))
            throw new ArgumentOutOfRangeException(nameof(newMipLevels));

        IntVector2 sourceSize = SourceSize == ActualSize ? size : IntVector2.Min(SourceSize, size);
        using var replacement = new MetalRenderTarget(_graphics, size, HasDepthStencil, levels, _ownedSampleCount);
        replacement.DebugName = _debugName;
        SetPendingColorResolve(false);
        MetalNative.Release(_color);
        MetalNative.Release(_depthStencil);
        MetalNative.Release(_multisampleColor);
        _multisampleColor = 0;
        _multisampleColorValid = false;
        _color = MetalNative.Retain(replacement._color);
        _depthStencil = MetalNative.Retain(replacement._depthStencil);
        _actualSize = replacement.ActualSize;
        _mipLevels = replacement.MipLevels;
        if (sizeChanged)
        {
            SourceSize = sourceSize;
            MetalNative.Release(_linkedDepthStencil);
            _linkedDepthStencil = 0;
        }
        _readBack?.Dispose();
        _readBack = null;
    }

    public override void GenerateMipLevels()
    {
        if (MipLevels > 1)
        {
            nint color = GetReadableColor();
            _graphics.Blit(encoder => MetalTextureNative.GenerateMipmaps(encoder, color));
        }
    }

    public override void LinkDepthStencilTo(RenderTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        ValidateDepthStencilLink(target.ActualSize);
        if (target is not MetalRenderTarget source || source._graphics != _graphics)
            throw new ArgumentException("The target belongs to another graphics manager.", nameof(target));

        nint sourceDepth = source.DepthStencilHandle;
        if (sourceDepth == 0)
            throw new InvalidOperationException("The target does not have a depth/stencil attachment.");
        if (sourceDepth == _linkedDepthStencil)
            return;
        _graphics.OnDepthStencilLinkChanging(this);
        nint linked = MetalNative.Retain(sourceDepth);
        MetalNative.Release(_linkedDepthStencil);
        _linkedDepthStencil = linked;
    }

    public override void LinkDepthStencilToBackBuffer() => _graphics.LinkBackBufferDepthStencil(this);

    public override nint GetUnsafeTempPointer(int mipLevel, out int strideBytes, bool readOnly)
    {
        if (!readOnly)
            throw new NotSupportedException("Cannot modify a render target through its CPU pointer.");

        IntVector2 size = GetMipLevelSize(mipLevel);
        TextureData data = MetalTextureNative.ReadColorTexture(_graphics, GetReadableColor(), size, mipLevel);
        _readBack?.Dispose();
        _readBack = data;
        data.GetMipLevelData(0, out nint pixels, out _, out _, out strideBytes);
        return pixels;
    }

    public override void CopyTo(RenderTarget target, IntRect sourceRect, IntVector2 destLoc,
        bool copyRgba = true, bool copyDepthStencil = false)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (target is not MetalRenderTarget destination || destination._graphics != _graphics)
            throw new ArgumentException("The target belongs to another graphics manager.", nameof(target));
        if (sourceRect.X < 0 || sourceRect.Y < 0 || sourceRect.Width < 0 || sourceRect.Height < 0 ||
            sourceRect.Right > ActualSize.X || sourceRect.Bottom > ActualSize.Y)
            throw new ArgumentOutOfRangeException(nameof(sourceRect));
        if (destLoc.X < 0 || destLoc.Y < 0 ||
            destLoc.X + (long)sourceRect.Width > destination.ActualSize.X ||
            destLoc.Y + (long)sourceRect.Height > destination.ActualSize.Y)
            throw new ArgumentOutOfRangeException(nameof(destLoc));

        nint sourceColor = Handle;
        nint destinationColor = destination.Handle;
        if (copyDepthStencil && (_depthStencil == 0 || destination._depthStencil == 0))
            throw new InvalidOperationException("Both render targets need their own depth/stencil attachments for a depth/stencil copy.");
        if (copyDepthStencil && (_ownedSampleCount != 1 || destination._ownedSampleCount != 1))
            throw new NotSupportedException("Depth/stencil copies require single-sample render targets.");
        if (sourceRect.Width == 0 || sourceRect.Height == 0 || (!copyRgba && !copyDepthStencil))
            return;
        if (sourceColor == destinationColor)
            throw new ArgumentException("The source and destination must be different render targets.", nameof(target));

        if (copyRgba)
        {
            sourceColor = GetReadableColor();
            bool overwritesColor = destLoc == IntVector2.Zero &&
                sourceRect.Width == destination.ActualSize.X && sourceRect.Height == destination.ActualSize.Y;
            if (!overwritesColor)
                destinationColor = destination.GetReadableColor();
        }
        _graphics.Blit(encoder =>
        {
            if (copyRgba)
            {
                MetalTextureNative.CopyRegion(encoder, sourceColor, 0, sourceRect, destinationColor, destLoc);
                destination._multisampleColorValid = false;
                destination.SetPendingColorResolve(false);
            }
            if (copyDepthStencil)
                MetalTextureNative.CopyRegion(encoder, _depthStencil, 0, sourceRect, destination._depthStencil, destLoc);
        });
    }

    protected override GraphicsManager GetGraphicsManager() => _graphics;

    private void PublishBindingChange()
    {
        Interlocked.Increment(ref _bindingVersion);
        _graphics.OnTextureBindingChanged();
    }

    ~MetalRenderTarget() => Dispose(disposing: false);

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
        if (_color == 0)
            return;

        try
        {
            if (disposing)
                _graphics.DiscardPendingClear(this);
            if (disposing && (_graphics.Shader ?? _graphics.DefaultShader) != null)
                base.Dispose(disposing);
        }
        finally
        {
            SetPendingColorResolve(false);
            MetalNative.Release(_linkedDepthStencil);
            MetalNative.Release(_depthStencil);
            MetalNative.Release(_color);
            MetalNative.Release(_multisampleColor);
            _linkedDepthStencil = 0;
            _depthStencil = 0;
            _color = 0;
            _multisampleColor = 0;
            if (disposing)
            {
                _readBack?.Dispose();
                GC.SuppressFinalize(this);
            }
        }
    }

    private void ValidateDepthStencilLink(IntVector2 otherSize)
    {
        ObjectDisposedException.ThrowIf(_color == 0, this);
        if (_depthStencil != 0)
            throw new InvalidOperationException("The render target already owns a depth/stencil attachment.");
        if (otherSize != ActualSize)
            throw new InvalidOperationException("The linked depth/stencil attachment must match the render target size.");
    }
}
