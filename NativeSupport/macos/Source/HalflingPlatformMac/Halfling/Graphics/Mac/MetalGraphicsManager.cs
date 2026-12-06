using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Graphics.Text.Mac;
using Halfling.Gui.Dialogs;
using Halfling.Logging;
using Halfling.Windows;
using Halfling.Windows.Mac;
using Metal.NET;

namespace Halfling.Graphics.Mac;

internal sealed class MetalGraphicsManager : GraphicsManager
{
    private const int Bgra8 = 80;
    private const int TransientCapacity = 4 * 1024 * 1024;
    private const int CachedTransientBufferLimit = 3;
    private const int DirectGeometryCapacity = 110592;
    private const int MaximumIndicesPerDraw = 65535;
    private const int InlineUniformCapacity = 4096;
    private const int CachedBindingSlotsPerStage = 16;

    private const string ClearSource = """
        struct Vertex { float3 position : POSITION; float4 color : COLOR0; };
        struct Fragment { float4 position : SV_POSITION; float4 color : COLOR0; };
        float4x4 _transform;
        Fragment vert(Vertex input)
        {
            Fragment output;
            output.position = mul(float4(input.position, 1), _transform);
            output.color = input.color;
            return output;
        }
        float4 pix(Fragment input) : SV_TARGET { return input.color; }
        """;

    private readonly SdlWindow _window;
    private readonly nint _layer;
    private readonly object _gate = new();
    private readonly Dictionary<MetalPrimitiveLayout, (nint Buffer, int PrimitiveCapacity, MTLIndexType Type)> _indexBuffers = new();
    private readonly List<nint> _transientBuffers = new();
    private readonly Stack<nint> _cachedTransientBuffers = new(CachedTransientBufferLimit);
    private readonly Queue<(nint Command, nint ReusableBuffer, ResourceUse Use)> _submittedCommands = new();
    private readonly ConcurrentDictionary<MetalShader, long> _shaderReloads = new();
    private readonly List<TaskCompletionSource<TextureData>> _screenshots = new();
    private readonly WeakCollection<IDisposable> _ownedResources = new();
    private readonly List<DirectTextureBinding> _directTextureBindings = new();
    private readonly (MetalShader.Buffer Buffer, long Revision)[] _boundUniforms = new (MetalShader.Buffer, long)[2 * CachedBindingSlotsPerStage];
    private readonly nint[] _boundTextures = new nint[2 * CachedBindingSlotsPerStage];
    private readonly nint[] _boundSamplers = new nint[2 * CachedBindingSlotsPerStage];
    private readonly MetalRenderPass _renderPass;
    private MetalNative.Pool _drawPool;
    private nint _queue;
    private nint _command;
    private ResourceUse _recordingUse;
    private nint _encoder;
    private nint _encoderColor;
    private nint _encoderDepthStencil;
    private (nint Pipeline, nint DepthStencil, uint StencilReference) _boundDrawState;
    private IntRect _boundViewport;
    private IntRect _boundScissor;
    private MetalShader _boundUniformShader;
    private long _boundUniformVersion;
    private long _uniformVersion;
    private nint _reusableTransientBuffer;
    private nint _transientBuffer;
    private nint _transientContents;
    private int _transientSize;
    private int _transientUsed;
    private int _drawDepth;
    private volatile bool _disposed;
    private bool _backBufferReady;
    private bool _lastFrameReady;
    private AntialiasMode? _requestedAntialiasMode;
    private int _sampleCount = 1;
    private int _pendingColorResolves;
    private VSyncMode? _layerVSync;
    private MetalRenderTarget _backBuffer;
    private MetalRenderTarget _lastFrame;
    private MetalAsyncPresenter _presenter;
    private bool _lastPresentedOnWorker;
    private (MetalRenderTarget Target, Color Color) _pendingColorClear;
    private MetalPipeline _pipeline;
    private Texture _whiteTexture;
    private Shader _clearShader;
    private byte[] _directGeometry;
    private (nint Buffer, int Offset, nint Contents, int Capacity) _directUpload;
    private MetalPrimitiveLayout _directLayout;
    private PreparedDraw _directDraw;
    private int _directBytesQueued;
    private int _directBytesRendered;
    private long _textureBindingVersion;
    private long _directTextureBindingVersion;

    private readonly record struct PreparedDraw(nint Encoder, MetalShader Shader,
        MetalGeometryProgram Geometry, MetalWideVertexInput WideInput)
    {
        internal int VertexBufferOffset { get; init; }
    }

    private readonly record struct DirectTextureBinding(IMetalTexture Texture, long Version, nint Handle);

    internal sealed class ResourceUse
    {
        internal volatile bool Completed;
    }

    internal ResourceUse TrackResourceUse() => _recordingUse ??= new ResourceUse();

    internal nint Device { get; private set; }
    public override TextureFactory Textures { get; }
    public override ShaderFactory Shaders { get; }
    public override FontFactory Fonts { get; }
    public override GraphicsCapabilities Capabilities { get; } = new(new IntVector2(16384, 16384));
    public override bool CanRender
    {
        get
        {
            IntVector2 size = _window.Size;
            return !_disposed && !_window.IsMinimized && size.X > 0 && size.Y > 0;
        }
    }

    internal MetalGraphicsManager(SdlWindow window, string gameDirectory) : base(window)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _layer = MetalNative.Retain(MetalNative.Require(window.MetalLayer, "attach a layer to the window"));
        using var pool = MetalNative.AutoreleasePool();
        try
        {
            nint preferredDevice = MetalNative.PreferredDevice(_layer);
            var (device, adapterIndex) = MetalNative.CreateDevice(preferredDevice, _window.RequestedAdapterIndex,
                _window.AutoHighPerfGpu, _window.FeatureLevel);
            Device = device;
            _window.SetAdapterIndex(adapterIndex);
            _queue = MetalNative.Require(MetalNative.MakeQueue(Device), "create a command queue");
            MetalNative.ConfigureLayer(_layer, Device, Bgra8);
            _renderPass = new MetalRenderPass();
            _pipeline = new MetalPipeline(Device);
            Textures = new MetalTextureFactory(this);
            Shaders = new MetalShaderFactory(this, gameDirectory);
            Fonts = new MetalFontFactory(this);

            using (var image = new TextureData(new IntVector2(1, 1)))
            {
                image[0, 0, 0] = IntColor.White;
                _whiteTexture = Textures.Create(image);
                _whiteTexture.DebugName = "White";
            }
            _clearShader = Shaders.Create(ClearSource);
            _clearShader.DebugName = "Clear";
            InitDefaultShader();
            EnsureBackBuffer();
            _window.FrameEnded += CompleteFrame;
            _window.PresentationSurfaceChanging += DrainPresenter;
        }
        catch
        {
            Dispose(disposing: true);
            throw;
        }
    }

    // Metal's shared buffers stay CPU-addressable while command buffers are encoded.
    public override void UnmapBuffers() { }
    public override void RemapBuffers() { }

    public override DrawEnder BeginDraw()
    {
        Monitor.Enter(_gate);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_drawDepth == 0)
            {
                _drawPool = MetalNative.AutoreleasePool();
                try
                {
                    CheckSubmittedCommands();
                    ReloadChangedShaders();
                    EnsureBackBuffer();
                }
                catch
                {
                    _drawPool.Dispose();
                    throw;
                }
            }
            _drawDepth++;
            return _drawEnder;
        }
        catch
        {
            Monitor.Exit(_gate);
            throw;
        }
    }

    public override void EndDraw()
    {
        if (!Monitor.IsEntered(_gate) || _drawDepth == 0)
            throw new InvalidOperationException("BeginDraw must precede EndDraw.");
        bool outermost = --_drawDepth == 0;
        try
        {
            if (outermost)
                EndEncoding();
            else
                FlushDirectDraws();
        }
        finally
        {
            try
            {
                if (outermost)
                    _drawPool.Dispose();
            }
            finally
            {
                Monitor.Exit(_gate);
            }
        }
    }

    private void EnsureBackBuffer()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        IntVector2 size = _window.Size;
        if (size.X <= 0 || size.Y <= 0)
            return;
        int samples = GetSampleCount();
        if (_backBuffer?.ActualSize == size && _backBuffer.SampleCount == samples)
            return;

        using var pool = MetalNative.AutoreleasePool();
        _presenter?.Drain();
        EndEncoding();
        Submit(wait: false);
        var replacement = new MetalRenderTarget(this, size, true, 1, samples);
        _backBuffer?.Dispose();
        _backBuffer = replacement;
        MetalNative.SetDrawableSize(_layer, size.X, size.Y);
        _backBufferReady = false;
    }

    private int GetSampleCount()
    {
        AntialiasMode requested = _window.AntialiasMode;
        if (_requestedAntialiasMode == requested)
            return _sampleCount;

        int samples = (int)requested;
        while (samples > 1 && !MetalNative.SupportsSampleCount(Device, samples))
            samples /= 2;
        if (samples != (int)requested && App.Platform != null)
            Logger.Log($"Metal does not support {(int)requested}× multisampling on this GPU. Using {samples}×.");
        _requestedAntialiasMode = requested;
        return _sampleCount = samples;
    }

    private nint Command
    {
        get
        {
            if (_command == 0)
                _command = MetalNative.Retain(MetalNative.Require(
                    MetalNative.MakeCommandBuffer(_queue, _window.GraphicsDebug), "create a command buffer"));
            return _command;
        }
    }

    private void Submit(bool wait)
    {
        if (_command == 0)
            return;
        if (!wait)
            CheckSubmittedCommands();
        nint command = _command;
        nint reusableBuffer = _reusableTransientBuffer;
        ResourceUse use = _recordingUse;
        _recordingUse = null;
        _command = 0;
        _reusableTransientBuffer = _transientBuffer = _transientContents = 0;
        _transientSize = _transientUsed = 0;
        try
        {
            _renderPass.ClearAttachments();
            MetalNative.Commit(command);
            if (!wait)
            {
                _submittedCommands.Enqueue((command, reusableBuffer, use));
                command = reusableBuffer = 0;
            }
            else
            {
                MetalNative.CheckCommand(command, wait: true);
                ReturnTransientBuffer(reusableBuffer);
                reusableBuffer = 0;
                CheckSubmittedCommands();
            }
        }
        finally
        {
            if (use != null && command != 0 && MetalNative.IsComplete(command))
                use.Completed = true;
            MetalNative.Release(command);
            MetalNative.Release(reusableBuffer);
            ReleaseTransientBuffers();
        }
    }

    private void CheckSubmittedCommands(bool wait = false)
    {
        while (_submittedCommands.TryPeek(out var submission) && (wait || MetalNative.IsComplete(submission.Command)))
        {
            _submittedCommands.Dequeue();
            nint reusableBuffer = submission.ReusableBuffer;
            try
            {
                MetalNative.CheckCommand(submission.Command, wait);
                ReturnTransientBuffer(reusableBuffer);
                reusableBuffer = 0;
            }
            finally
            {
                if (submission.Use != null && MetalNative.IsComplete(submission.Command))
                    submission.Use.Completed = true;
                MetalNative.Release(reusableBuffer);
                MetalNative.Release(submission.Command);
            }
        }
    }

    private void ReturnTransientBuffer(nint buffer)
    {
        if (buffer == 0)
            return;
        if (_cachedTransientBuffers.Count < CachedTransientBufferLimit)
            _cachedTransientBuffers.Push(buffer);
        else
            MetalNative.Release(buffer);
    }

    private void ReleaseTransientBuffers()
    {
        foreach (nint buffer in _transientBuffers)
            MetalNative.Release(buffer);
        _transientBuffers.Clear();
    }

    private void EndEncoding()
    {
        try
        {
            FlushDirectDraws();
        }
        finally
        {
            if (_encoder != 0)
            {
                MetalNative.EndEncoder(_encoder);
                MetalNative.Release(_encoder);
                _encoder = 0;
                _encoderColor = 0;
                _encoderDepthStencil = 0;
            }
        }
        if (_pendingColorClear.Target is { } target)
        {
            Color color = _pendingColorClear.Color;
            _pendingColorClear = default;
            // No draw followed the clear. The shared depth and stencil attachments are untouched.
            int samples = target.SampleCount;
            nint attachment = target.GetColorAttachment(clearColor: true, samples);
            nint clear = MetalNative.Require(
                _renderPass.MakeEncoder(Command, attachment, depthStencil: 0, clearColor: color,
                    clearDepth: null, clearStencil: null), "clear the color attachment");
            MetalNative.EndEncoder(clear);
            if (samples > 1)
                target.SetPendingColorResolve(true);
            if (target == _backBuffer)
                _backBufferReady = true;
        }
    }

    internal void EncodePendingClear(MetalRenderTarget target)
    {
        if (_pendingColorClear.Target != target)
            return;
        lock (_gate)
        {
            if (_pendingColorClear.Target == target)
                EndEncoding();
        }
    }

    internal void DiscardPendingClear(MetalRenderTarget target)
    {
        if (_pendingColorClear.Target == target)
            _pendingColorClear = default;
    }

    internal void InitializeRenderTargetColor(nint texture, int mipLevels)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            using var pool = MetalNative.AutoreleasePool();
            EndEncoding();

            // New private textures have undefined contents. Store transparent pixels before any partial write.
            nint encoder = MetalNative.Require(
                _renderPass.MakeEncoder(Command, texture, depthStencil: 0,
                    clearColor: Color.Zero, clearDepth: null, clearStencil: null),
                "initialize the render target color texture");
            MetalNative.EndEncoder(encoder);
            if (mipLevels > 1)
                EncodeBlit(blit => MetalTextureNative.GenerateMipmaps(blit, texture));
            if (_drawDepth == 0)
                Submit(wait: false);
        }
    }

    internal void Blit(Action<nint> encode, bool waitForCompletion = false)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            using var pool = MetalNative.AutoreleasePool();
            EndEncoding();
            EncodeBlit(encode);
            if (waitForCompletion || _drawDepth == 0)
                Submit(waitForCompletion);
        }
    }

    private void EncodeBlit(Action<nint> encode)
    {
        nint blit = MetalNative.Require(MetalNative.MakeBlitEncoder(Command), "create a blit encoder");
        try
        {
            encode(blit);
        }
        finally
        {
            MetalNative.EndEncoder(blit);
        }
    }

    private MetalRenderTarget ActiveTarget => RenderTarget == null ? _backBuffer : (MetalRenderTarget)RenderTarget;

    internal void RestoreMultisampleColor(nint source, nint destination, int sampleCount)
    {
        nint encoder = MetalNative.Require(
            _renderPass.MakeEncoder(Command, destination, depthStencil: 0,
                clearColor: null, clearDepth: null, clearStencil: null, loadColor: false),
            "restore the multisampled render target");
        try
        {
            _pipeline.RestoreMultisampleColor(encoder, source, sampleCount);
        }
        finally
        {
            MetalNative.EndEncoder(encoder);
        }
    }

    internal void OnPendingColorResolveChanged(bool pending) =>
        Interlocked.Add(ref _pendingColorResolves, pending ? 1 : -1);

    internal void ResolveMultisampleColor(nint source, nint destination)
    {
        using var pool = MetalNative.AutoreleasePool();
        EndEncoding();
        // Preserve the original samples for later passes that load this target for more drawing.
        nint resolve = MetalNative.Require(
            _renderPass.MakeEncoder(Command, source, depthStencil: 0, clearColor: null,
                clearDepth: null, clearStencil: null, resolveColor: destination),
            "resolve a multisampled render target");
        MetalNative.EndEncoder(resolve);
    }

    private nint BeginPass(MetalRenderTarget target, Color? clearColor, float? clearDepth, byte? clearStencil)
    {
        nint colorTexture = target.Handle;
        nint depthStencil = target.DepthStencilHandle;
        if (_encoder != 0 && _encoderColor == colorTexture && _encoderDepthStencil == depthStencil)
            return _encoder;
        if (_pendingColorClear.Target == target)
        {
            clearColor ??= _pendingColorClear.Color;
            _pendingColorClear = default;
        }
        EndEncoding();
        int samples = target.SampleCount;
        nint attachment = target.GetColorAttachment(clearColor.HasValue, samples);
        _encoder = MetalNative.Retain(MetalNative.Require(
            _renderPass.MakeEncoder(Command, attachment, depthStencil, clearColor, clearDepth, clearStencil),
            "create a render encoder"));
        if (samples > 1 && clearColor.HasValue)
            target.SetPendingColorResolve(true);
        MetalNative.SetRasterizerState(_encoder);
        _encoderColor = colorTexture;
        _encoderDepthStencil = depthStencil;
        _boundDrawState = default;
        _boundViewport = _boundScissor = default;
        _boundUniformShader = null;
        Array.Clear(_boundUniforms);
        Array.Clear(_boundTextures);
        Array.Clear(_boundSamplers);
        if (target == _backBuffer)
            _backBufferReady = true;
        return _encoder;
    }

    private void CompleteFrame(bool dontPresent)
    {
        lock (_gate)
        {
            if (_disposed)
                return;
            using var pool = MetalNative.AutoreleasePool();
            CheckSubmittedCommands();
            EndEncoding();
            if (!dontPresent && _backBuffer is { } backBuffer)
            {
                if (_backBufferReady && _window.IsVisible)
                    PresentBackBuffer(backBuffer);
                ResolveScreenshots(backBuffer);
            }
            Submit(wait: false);
        }
    }

    private void PresentBackBuffer(MetalRenderTarget backBuffer)
    {
        UpdateDisplaySync();
        nint source = backBuffer.GetReadableColor();
        if (_layerVSync == VSyncMode.Off && backBuffer.SampleCount == 1 && !_window.GraphicsDebug &&
            _window.IsFocused && !_window.IsInLiveResize)
        {
            PresentOnWorker(backBuffer.ActualSize, source);
            return;
        }
        _presenter?.Drain();
        // Let the GPU render the scene while Core Animation makes a drawable available.
        // The presentation commands use the same queue and run after the scene.
        if (_layerVSync == VSyncMode.Off)
            Submit(wait: false);

        IntVector2 size = backBuffer.ActualSize;
        nint drawable = MetalNative.NextDrawable(_layer);
        nint screenTexture = drawable == 0 ? 0 : MetalNative.DrawableTexture(drawable);
        if (screenTexture == 0 || !MetalNative.TextureMatchesSize(screenTexture, size))
            return;

        if (_lastFrame?.ActualSize != size)
        {
            var replacement = new MetalRenderTarget(this, size, false, 1);
            _lastFrame?.Dispose();
            _lastFrame = replacement;
        }
        var bounds = new IntRect(IntVector2.Zero, size);
        EncodeBlit(blit =>
        {
            MetalTextureNative.CopyRegion(blit, source, 0, bounds, _lastFrame.Handle, IntVector2.Zero);
            MetalTextureNative.CopyRegion(blit, source, 0, bounds, screenTexture, IntVector2.Zero);
        });
        MetalNative.Present(Command, drawable);
        _lastFrameReady = true;
        _lastPresentedOnWorker = false;
    }

    private void PresentOnWorker(IntVector2 size, nint source)
    {
        _presenter ??= new MetalAsyncPresenter(_layer, Device);
        var snapshot = _presenter.Reserve(size);
        nint producer = 0;
        try
        {
            var bounds = new IntRect(IntVector2.Zero, size);
            EncodeBlit(blit => MetalTextureNative.CopyRegion(blit, source, 0, bounds, snapshot.Texture, IntVector2.Zero));
            producer = MetalNative.Retain(Command);
            Submit(wait: false);
        }
        catch
        {
            try
            {
                if (producer != 0 && new MTLCommandBuffer(producer).Status is
                    MTLCommandBufferStatus.Committed or MTLCommandBufferStatus.Scheduled)
                    new MTLCommandBuffer(producer).WaitUntilCompleted();
            }
            finally
            {
                MetalNative.Release(producer);
                _presenter.Complete(snapshot, presented: false);
            }
            throw;
        }
        _presenter.Publish(snapshot, producer);
        _lastPresentedOnWorker = true;
    }

    private void DrainPresenter()
    {
        lock (_gate)
            _presenter?.Drain();
    }

    private void UpdateDisplaySync()
    {
        VSyncMode mode = _window.VSync;
        if (_layerVSync == mode)
            return;
        _presenter?.Drain();
        // Core Animation can still hold the previous drawable after an unsynchronized present.
        // Leave a third drawable available so rendering can overlap its retirement.
        MetalNative.ConfigurePresentation(_layer, mode != VSyncMode.Off, mode == VSyncMode.OnDoubleBuffered ? 2 : 3);
        _layerVSync = mode;
    }

    private void ResolveScreenshots(MetalRenderTarget backBuffer)
    {
        if (_screenshots.Count == 0)
            return;
        try
        {
            using var frame = MetalTextureNative.ReadColorTexture(this, backBuffer.GetReadableColor(), backBuffer.ActualSize);
            foreach (var screenshot in _screenshots)
                screenshot.SetResult(frame.Clone());
        }
        catch (Exception error)
        {
            foreach (var screenshot in _screenshots)
                screenshot.TrySetException(error);
            if (error is MetalCommandException)
                throw;
        }
        finally
        {
            _screenshots.Clear();
        }
    }

    public override TextureData GetLastFrameScreenShot()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_lastPresentedOnWorker)
            {
                _presenter.Drain();
                if (_presenter.GetLastFrame() is { } snapshot)
                    return MetalTextureNative.ReadColorTexture(this, snapshot.Texture, snapshot.Size);
            }
            if (!_lastFrameReady)
                throw new InvalidOperationException("No Metal frame has been completed.");
            return MetalTextureNative.ReadColorTexture(this, _lastFrame.Handle, _lastFrame.ActualSize);
        }
    }

    public override Task<TextureData> GetEndOfFrameScreenShot()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var completion = new TaskCompletionSource<TextureData>(TaskCreationOptions.RunContinuationsAsynchronously);
            _screenshots.Add(completion);
            return completion.Task;
        }
    }

    public override void CopyBackBufferTo(
        RenderTarget target, IntRect sourceRect, IntVector2 destLoc, bool copyRgba = true, bool copyDepthStencil = false)
    {
        lock (_gate)
        {
            if (_drawDepth == 0)
                EnsureBackBuffer();
            if (_backBuffer == null)
                throw new InvalidOperationException("The back buffer is not available.");
            _backBuffer.CopyTo(target, sourceRect, destLoc, copyRgba, copyDepthStencil);
        }
    }

    public override RenderTarget CreateRenderTarget(IntVector2 size, bool depthStencil = false, int mipLevels = 1)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (size.X <= 0 || size.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(size));
        int maximum = TextureData.CalculateMaxMipmapLevels(size);
        if (mipLevels < 0 || mipLevels > maximum)
            throw new ArgumentOutOfRangeException(nameof(mipLevels));
        return new MetalRenderTarget(this, size, depthStencil, mipLevels == 0 ? maximum : mipLevels);
    }

    public override void Clear(Color? color, float? depth, byte? stencil)
    {
        RequireDraw();
        FlushDirectDraws();
        if ((!color.HasValue && !depth.HasValue && !stencil.HasValue) || ActiveTarget is not { } target)
            return;

        var bounds = new IntRect(IntVector2.Zero, target.ActualSize);
        if (!TryGetDrawBounds(in bounds, out _, out IntRect scissor))
            return;
        if (scissor == bounds)
        {
            if (color is Color clear && !depth.HasValue && !stencil.HasValue && target.DepthStencilHandle != 0)
            {
                if (_pendingColorClear.Target != target)
                    EndEncoding();
                _pendingColorClear = (target, clear);
                return;
            }
            EndEncoding();
            BeginPass(target, color, depth, stencil);
            return;
        }

        Shader oldShader = Shader;
        Matrix oldTransform = Transform;
        TargetBlendMode oldBlend = TargetBlendMode;
        DepthBufferMode oldDepth = DepthBufferMode;
        StencilBufferMode oldStencil = StencilBufferMode;
        ChannelMask oldMask = ChannelWriteMask;
        try
        {
            Shader = _clearShader;
            Transform = Matrix.YFlip;
            TargetBlendMode = TargetBlendMode.ReplaceNoBlend;
            DepthBufferMode = depth.HasValue ? DepthBufferMode.WriteOnly : DepthBufferMode.Disabled;
            StencilBufferMode = stencil.HasValue
                ? new StencilBufferMode(0, byte.MaxValue, stencil.Value, StencilComparison.AlwaysPass, StencilModification.ReplaceWithReference)
                : StencilBufferMode.Disabled;
            ChannelWriteMask = color.HasValue ? ChannelMask.All : ChannelMask.None;
            var quad = new Quad(new Rect(-1, -1, 2, 2), color.GetValueOrDefault());
            quad.SetZ(depth.GetValueOrDefault());
            Draw(in quad);
        }
        finally
        {
            Shader = oldShader;
            Transform = oldTransform;
            TargetBlendMode = oldBlend;
            DepthBufferMode = oldDepth;
            StencilBufferMode = oldStencil;
            ChannelWriteMask = oldMask;
        }
    }

    public override GraphicsArray<T> CreateGraphicsArray<T>(int size, PerformanceMode perfMode) =>
        new MetalGraphicsArray<T>(this, size, null, perfMode);

    public override GraphicsArray<T> CreateGraphicsArray<T>(T[] initData, PerformanceMode perfMode) =>
        new MetalGraphicsArray<T>(this, initData?.Length ?? 0, initData, perfMode);

    internal void TrackResource(IDisposable resource)
    {
        lock (_ownedResources)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _ownedResources.Add(resource);
        }
    }

    public override unsafe void Draw<T>(in T primitive)
    {
        RequireDraw();
        var layout = MetalPrimitiveLayout.For<T>.Value;
        int size = layout.PrimitiveBytes;
        // WDX starts a new ID range when its dynamic vertex buffer wraps or its draw state changes.
        if (_directBytesRendered + _directBytesQueued + size > DirectGeometryCapacity)
        {
            FlushDirectDraws();
            _directBytesRendered = 0;
        }
        if (size > DirectGeometryCapacity)
        {
            fixed (T* pointer = &primitive)
            {
                var stream = new MetalVertexStream(layout, (nint)pointer, 0, 1);
                DrawStreams(MemoryMarshal.CreateReadOnlySpan(ref stream, 1), 0, 1);
            }
            return;
        }

        if (_directLayout != layout || HaveDirectTextureBindingsChanged())
            FlushDirectDraws();
        if (_directBytesQueued == 0)
        {
            var stream = new MetalVertexStream(layout, 0, 0, 0);
            _directTextureBindingVersion = Volatile.Read(ref _textureBindingVersion);
            try
            {
                _directDraw = PrepareDraw(MemoryMarshal.CreateReadOnlySpan(ref stream, 1), trackDirectTextures: true);
                if (_directDraw.Encoder != 0)
                {
                    if (_directDraw.Geometry == null && _directDraw.WideInput == null)
                    {
                        // Leave room for this batch to grow without another draw or a change to its vertex IDs.
                        int capacity = DirectGeometryCapacity - _directBytesRendered;
                        var (buffer, offset, contents) = ReserveTransient(capacity);
                        _directUpload = (buffer, offset, contents, capacity);
                    }
                    else
                    {
                        _directGeometry ??= new byte[DirectGeometryCapacity];
                    }
                }
            }
            catch
            {
                _directDraw = default;
                ReleaseDirectTextureBindings();
                throw;
            }
            _directLayout = layout;
        }
        if (_directUpload.Buffer != 0)
        {
            var destination = new Span<byte>((void*)(_directUpload.Contents + _directBytesQueued), size);
            MemoryMarshal.Write(destination, in primitive);
        }
        else if (_directDraw.Encoder != 0)
        {
            MemoryMarshal.Write(_directGeometry.AsSpan(_directBytesQueued, size), in primitive);
        }
        _directBytesQueued += size;
    }

    private unsafe void FlushDirectDraws()
    {
        if (_directBytesQueued == 0)
            return;

        var layout = _directLayout;
        var draw = _directDraw;
        var upload = _directUpload;
        int bytes = _directBytesQueued;
        int count = bytes / layout.PrimitiveBytes;
        _directBytesRendered += bytes;
        if (_directBytesRendered + layout.PrimitiveBytes > DirectGeometryCapacity)
            _directBytesRendered = 0;
        _directBytesQueued = 0;
        _directDraw = default;
        _directUpload = default;
        _directLayout = null;

        try
        {
            if (draw.Encoder == 0)
                return;
            if (upload.Buffer != 0)
            {
                // Reuse the unwritten tail while keeping the encoded vertices reserved for the GPU.
                if (_transientBuffer == upload.Buffer && _transientUsed == upload.Offset + upload.Capacity)
                    _transientUsed = upload.Offset + bytes;

                var stream = new MetalVertexStream(layout, 0, upload.Buffer, count);
                draw = draw with { VertexBufferOffset = upload.Offset };
                EncodeDraw(in draw, MemoryMarshal.CreateReadOnlySpan(ref stream, 1), 0, count);
            }
            else
            {
                fixed (byte* pointer = _directGeometry)
                {
                    var stream = new MetalVertexStream(layout, (nint)pointer, 0, count);
                    EncodeDraw(in draw, MemoryMarshal.CreateReadOnlySpan(ref stream, 1), 0, count);
                }
            }
        }
        finally
        {
            ReleaseDirectTextureBindings();
        }
    }

    private bool HaveDirectTextureBindingsChanged()
    {
        long version = Volatile.Read(ref _textureBindingVersion);
        if (_directTextureBindingVersion == version)
            return false;

        _directTextureBindingVersion = version;
        foreach (var binding in _directTextureBindings)
        {
            if (binding.Version != binding.Texture.BindingVersion)
                return true;
        }
        return false;
    }

    private void ReleaseDirectTextureBindings()
    {
        foreach (var binding in _directTextureBindings)
            MetalNative.Release(binding.Handle);
        _directTextureBindings.Clear();
    }

    public override void Draw<T>(GraphicsArray<T> array, int start, int count)
    {
        var stream = Stream(array, count);
        DrawStreams(MemoryMarshal.CreateReadOnlySpan(ref stream, 1), start, count);
    }

    public override void DrawInterleaved<T1, T2>(GraphicsArray<T1> a, GraphicsArray<T2> b, int start, int count) =>
        DrawStreams([Stream(a, count), Stream(b, count)], start, count);

    public override void DrawInterleaved<T1, T2, T3>(
        GraphicsArray<T1> a, GraphicsArray<T2> b, GraphicsArray<T3> c, int start, int count) =>
        DrawStreams([Stream(a, count), Stream(b, count), Stream(c, count)], start, count);

    public override void DrawInterleaved<T1, T2, T3, T4>(
        GraphicsArray<T1> a, GraphicsArray<T2> b, GraphicsArray<T3> c, GraphicsArray<T4> d, int start, int count) =>
        DrawStreams([Stream(a, count), Stream(b, count), Stream(c, count), Stream(d, count)], start, count);

    public override void DrawInterleaved<T1, T2, T3, T4, T5>(
        GraphicsArray<T1> a, GraphicsArray<T2> b, GraphicsArray<T3> c, GraphicsArray<T4> d, GraphicsArray<T5> e, int start, int count) =>
        DrawStreams([Stream(a, count), Stream(b, count), Stream(c, count), Stream(d, count), Stream(e, count)], start, count);

    public override void DrawInterleaved<T1, T2, T3, T4, T5, T6>(
        GraphicsArray<T1> a, GraphicsArray<T2> b, GraphicsArray<T3> c, GraphicsArray<T4> d, GraphicsArray<T5> e, GraphicsArray<T6> f,
        int start, int count) =>
        DrawStreams([Stream(a, count), Stream(b, count), Stream(c, count), Stream(d, count), Stream(e, count), Stream(f, count)], start, count);

    public override void DrawInterleaved<T1, T2, T3, T4, T5, T6, T7>(
        GraphicsArray<T1> a, GraphicsArray<T2> b, GraphicsArray<T3> c, GraphicsArray<T4> d, GraphicsArray<T5> e, GraphicsArray<T6> f,
        GraphicsArray<T7> g, int start, int count) =>
        DrawStreams([Stream(a, count), Stream(b, count), Stream(c, count), Stream(d, count), Stream(e, count), Stream(f, count),
            Stream(g, count)], start, count);

    public override void DrawInterleaved<T1, T2, T3, T4, T5, T6, T7, T8>(
        GraphicsArray<T1> a, GraphicsArray<T2> b, GraphicsArray<T3> c, GraphicsArray<T4> d, GraphicsArray<T5> e, GraphicsArray<T6> f,
        GraphicsArray<T7> g, GraphicsArray<T8> h, int start, int count) =>
        DrawStreams([Stream(a, count), Stream(b, count), Stream(c, count), Stream(d, count), Stream(e, count), Stream(f, count),
            Stream(g, count), Stream(h, count)], start, count);

    private MetalVertexStream Stream<T>(GraphicsArray<T> array, int count) where T : unmanaged =>
        ((MetalGraphicsArray<T>)array).GetStream(this, count);

    private void RequireDraw()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!Monitor.IsEntered(_gate) || _drawDepth == 0)
            throw new InvalidOperationException("BeginDraw must precede a draw command.");
    }

    private bool TryGetDrawBounds(in IntRect bounds, out IntRect view, out IntRect scissor)
    {
        IntRect requestedView = Viewport ?? bounds;
        view = requestedView.FindIntersection(in bounds).GetValueOrDefault();
        scissor = view;
        if (Clipper is { } clip)
        {
            // Clip coordinates are relative to the requested viewport, even when it extends outside the target.
            clip.Location += requestedView.Location;
            scissor = clip.FindIntersection(in view).GetValueOrDefault();
        }
        return scissor.Width > 0 && scissor.Height > 0;
    }

    private void DrawStreams(ReadOnlySpan<MetalVertexStream> streams, int start, int count)
    {
        RequireDraw();
        int available = streams[0].PrimitiveCount;
        if ((uint)start > (uint)available || count > available - start)
            throw new ArgumentOutOfRangeException(nameof(start), "The draw range must lie within the first graphics array.");
        if (count == 0)
            return;

        // WDX applies the first layout's base vertex and indices to every bound stream.
        var layout = streams[0].Layout;
        int firstVertex = checked(start * layout.VerticesPerPrimitive);
        int endVertex = checked(firstVertex + layout.GetIndexedVertexCount(count));
        for (int i = 1; i < streams.Length; i++)
        {
            var other = streams[i].Layout;
            if (layout.Topology != other.Topology || !layout.Indices.AsSpan().SequenceEqual(other.Indices))
                throw new ArgumentException("Interleaved arrays must have matching primitive index layouts.", nameof(streams));
            if (endVertex > (long)streams[i].PrimitiveCount * other.VerticesPerPrimitive)
                throw new ArgumentOutOfRangeException(nameof(streams), $"Interleaved stream {i} does not contain the required vertices.");
        }

        FlushDirectDraws();
        var draw = PrepareDraw(streams);
        if (draw.Encoder != 0)
            EncodeDraw(in draw, streams, firstVertex, count);
    }

    private PreparedDraw PrepareDraw(ReadOnlySpan<MetalVertexStream> streams, bool trackDirectTextures = false)
    {
        if (ActiveTarget is not { } target)
            return default;
        var bounds = new IntRect(IntVector2.Zero, target.ActualSize);
        if (!TryGetDrawBounds(in bounds, out IntRect view, out IntRect scissor))
            return default;

        var layout = streams[0].Layout;
        var shader = (MetalShader)(Shader ?? DefaultShader);
        ObjectDisposedException.ThrowIf(shader.VertexFunction == 0, shader);
        var geometry = shader.Geometry;
        if (geometry != null && !geometry.CullOrdinaryPrimitives && layout.Topology != (nint)geometry.InputTopology)
            throw new ArgumentException($"The geometry shader expects {geometry.InputTopology} input.", nameof(streams));
        if (Volatile.Read(ref _pendingColorResolves) != 0)
        {
            foreach (var constant in shader.TextureConstants)
            {
                if (constant.Texture is MetalRenderTarget texture && texture != target)
                    texture.GetReadableColor();
            }
        }
        nint encoder = BeginPass(target, null, null, null);
        bool hasDepth = target.DepthStencilHandle != 0;
        int samples = target.SampleCount;
        var drawState = _pipeline.GetState(shader, streams, TargetBlendMode, ChannelWriteMask, hasDepth, samples);
        nint depthStencil = _pipeline.GetDepthStencil(
            hasDepth ? DepthBufferMode : DepthBufferMode.Disabled, hasDepth ? StencilBufferMode : StencilBufferMode.Disabled);
        var encoderState = (drawState.Pipeline, DepthStencil: depthStencil, StencilReference: (uint)StencilBufferMode.Reference);
        if (_boundDrawState != encoderState)
        {
            MetalNative.BindDrawState(encoder, encoderState.Pipeline, encoderState.DepthStencil, encoderState.StencilReference);
            _boundDrawState = encoderState;
        }
        if (_boundViewport != view)
        {
            MetalNative.SetViewport(encoder, new MetalNative.Viewport(view.X, view.Y, view.Width, view.Height, 0, 1));
            _boundViewport = view;
        }
        if (_boundScissor != scissor)
        {
            MetalNative.SetScissor(encoder, new MetalNative.Scissor((nuint)scissor.X, (nuint)scissor.Y,
                (nuint)scissor.Width, (nuint)scissor.Height));
            _boundScissor = scissor;
        }
        BindShaderResources(encoder, shader, trackDirectTextures);
        if (samples > 1 && ChannelWriteMask != ChannelMask.None)
            target.SetPendingColorResolve(true);
        return new PreparedDraw(encoder, shader, geometry, drawState.WideInput);
    }

    private void EncodeDraw(in PreparedDraw draw, ReadOnlySpan<MetalVertexStream> streams, int firstVertex, int count)
    {
        var layout = streams[0].Layout;
        nint encoder = draw.Encoder;
        var wideInput = draw.WideInput;
        if (draw.Geometry != null)
        {
            DrawExpandedGeometry(encoder, draw.Geometry, wideInput, streams, firstVertex, count);
            return;
        }

        if (wideInput == null)
        {
            for (int i = 0; i < streams.Length; i++)
            {
                var stream = streams[i];
                var (buffer, offset) = stream.Buffer != 0
                    ? (stream.Buffer, draw.VertexBufferOffset)
                    : Upload(stream.Data, checked(stream.Layout.PrimitiveBytes * count));
                if (stream.Owner is IMetalMutableVertexBuffer owner)
                    owner.MarkInUse(this);
                MetalNative.BindBuffer(encoder, vertex: true, buffer, offset, MetalPipeline.VertexBufferStart + i);
            }
        }

        var (indices, capacity, indexType) = GetIndexBuffer(layout);
        for (int first = 0; first < count;)
        {
            int drawCount = Math.Min(count - first, capacity);
            int baseVertex = checked(firstVertex + first * layout.VerticesPerPrimitive);
            if (wideInput != null)
            {
                int vertexCount = layout.GetIndexedVertexCount(drawCount);
                var (buffer, offset, contents) = ReserveTransient(wideInput.GetIndexedByteCount(vertexCount));
                wideInput.PackIndexed(contents, streams, baseVertex, vertexCount);
                MetalNative.BindBuffer(encoder, vertex: true, buffer, offset, MetalPipeline.VertexBufferStart);
            }
            MetalNative.DrawIndexed(encoder, layout.Topology, checked(drawCount * layout.Indices.Length),
                indices, indexType, baseVertex);
            first += drawCount;
        }
        for (int i = 0; i < streams.Length; i++)
            GC.KeepAlive(streams[i].Owner);
    }

    private void DrawExpandedGeometry(nint encoder, MetalGeometryProgram geometry, MetalWideVertexInput wideInput,
        ReadOnlySpan<MetalVertexStream> streams, int firstVertex, int count)
    {
        var layout = streams[0].Layout;
        ReadOnlySpan<ushort> packedIndices = layout.GetPackedIndices(geometry.InputVertices);
        int instancesPerItem = packedIndices.Length / geometry.InputVertices;
        MTLPrimitiveType topology = geometry.CullOrdinaryPrimitives ? (MTLPrimitiveType)layout.Topology : geometry.OutputTopology;
        int vertices = geometry.CullOrdinaryPrimitives ? layout.VerticesPerElement : geometry.OutputVertices;
        int capacity = IndexPrimitiveCapacity(layout);
        for (int first = 0; first < count;)
        {
            int drawCount = Math.Min(count - first, capacity);
            int instanceCount = checked(drawCount * instancesPerItem);
            int baseVertex = checked(firstVertex + first * layout.VerticesPerPrimitive);
            if (wideInput != null)
            {
                var (buffer, offset, contents) = ReserveTransient(wideInput.GetByteCount(instanceCount));
                wideInput.Pack(contents, streams, packedIndices, baseVertex, drawCount);
                MetalNative.BindBuffer(encoder, vertex: true, buffer, offset, MetalPipeline.VertexBufferStart);
            }
            else
            {
                BindGeometryStreams(encoder, geometry, streams, packedIndices, baseVertex, drawCount);
            }
            MetalNative.DrawExpandedGeometry(encoder, topology, vertices, instanceCount);
            first += drawCount;
        }
        foreach (var stream in streams)
            GC.KeepAlive(stream.Owner);
    }

    private void BindGeometryStreams(nint encoder, MetalGeometryProgram geometry, ReadOnlySpan<MetalVertexStream> streams,
        ReadOnlySpan<ushort> packedIndices, int firstVertex, int count)
    {
        var layout = streams[0].Layout;
        bool sequential = layout.IndicesAreSequential && packedIndices.Length == layout.Indices.Length;
        for (int i = 0; i < streams.Length; i++)
        {
            MetalVertexStream stream = streams[i];
            var (buffer, offset) = sequential
                ? stream.Buffer != 0
                    ? (stream.Buffer, stream.GetByteOffset(firstVertex))
                    : Upload(stream.GetDataAddress(firstVertex), stream.GetByteOffset(checked(layout.VerticesPerPrimitive * count)))
                : ExpandIndexedStream(stream, layout.VerticesPerPrimitive, packedIndices, firstVertex, count);
            if (sequential && stream.Owner is IMetalMutableVertexBuffer owner)
                owner.MarkInUse(this);
            MetalNative.BindBuffer(encoder, vertex: true, buffer, offset, MetalPipeline.VertexBufferStart + i);
        }
        if (geometry.UsesVertexIds)
        {
            var (ids, offset) = UploadGeometryVertexIds(layout, packedIndices, count);
            MetalNative.BindBuffer(encoder, vertex: true, ids, offset, MetalPipeline.VertexBufferStart + streams.Length);
        }
    }

    private unsafe (nint Buffer, int Offset) UploadGeometryVertexIds(MetalPrimitiveLayout layout, ReadOnlySpan<ushort> indices, int count)
    {
        int length = checked(count * indices.Length * sizeof(uint));
        var (buffer, offset, contents) = ReserveTransient(length);
        uint* target = (uint*)contents;
        uint firstVertex = 0;
        uint stride = (uint)layout.VerticesPerPrimitive;
        for (int item = 0; item < count; item++)
        {
            foreach (ushort index in indices)
                *target++ = firstVertex + index;
            firstVertex += stride;
        }
        return (buffer, offset);
    }

    private unsafe (nint Buffer, int Offset) ExpandIndexedStream(MetalVertexStream stream, int verticesPerPrimitive,
        ReadOnlySpan<ushort> indices, int firstVertex, int count)
    {
        int vertexBytes = stream.Layout.VertexBytes;
        int stride = stream.GetByteOffset(verticesPerPrimitive);
        int length = stream.GetByteOffset(checked(count * indices.Length));
        var (buffer, offset, contents) = ReserveTransient(length);
        byte* destination = (byte*)contents;
        byte* source = (byte*)stream.GetDataAddress(firstVertex);
        for (int i = 0; i < count; i++)
        {
            foreach (ushort index in indices)
            {
                Unsafe.CopyBlockUnaligned(destination, source + index * vertexBytes, (uint)vertexBytes);
                destination += vertexBytes;
            }
            source += stride;
        }
        return (buffer, offset);
    }

    private unsafe void BindShaderResources(nint encoder, MetalShader shader, bool trackDirectTextures)
    {
        long uniformVersion = _uniformVersion;
        if (_boundUniformShader != shader || _boundUniformVersion != uniformVersion)
        {
            _boundUniformShader = null;
            foreach (var buffer in shader.Buffers)
            {
                bool cacheBuffer = (uint)buffer.Index < CachedBindingSlotsPerStage;
                int slot = buffer.Index + (buffer.Vertex ? 0 : CachedBindingSlotsPerStage);
                var binding = (buffer, buffer.Revision);
                if (cacheBuffer && _boundUniforms[slot] == binding)
                    continue;

                fixed (byte* source = buffer.Data)
                {
                    if (buffer.Data.Length <= InlineUniformCapacity)
                    {
                        MetalNative.BindBytes(encoder, buffer.Vertex, (nint)source, buffer.Data.Length, buffer.Index);
                    }
                    else
                    {
                        var (handle, offset) = Upload((nint)source, buffer.Data.Length);
                        MetalNative.BindBuffer(encoder, buffer.Vertex, handle, offset, buffer.Index);
                    }
                }
                if (cacheBuffer)
                    _boundUniforms[slot] = binding;
            }
            _boundUniformShader = shader;
            _boundUniformVersion = uniformVersion;
        }
        foreach (var constant in shader.TextureConstants)
        {
            var texture = (IMetalTexture)(constant.Texture ?? _whiteTexture);
            long version = trackDirectTextures ? texture.BindingVersion : 0;
            nint handle = texture.Handle;
            if (handle == _encoderColor)
                throw new InvalidOperationException("A render target cannot be sampled while drawing into it.");
            if (texture is MetalTexture pixels)
                pixels.MarkInUse(this);
            if (trackDirectTextures)
            {
                // The encoder has texture state, but no draw command uses it until the batch is flushed.
                _directTextureBindings.Add(new DirectTextureBinding(texture, version, handle));
                MetalNative.Retain(handle);
            }
            nint sampler = 0;
            foreach (var (binding, vertex) in constant.Textures)
            {
                int stageOffset = vertex ? 0 : CachedBindingSlotsPerStage;
                int textureSlot = binding.TextureIndex;
                bool cacheTexture = (uint)textureSlot < CachedBindingSlotsPerStage;
                if (!cacheTexture || _boundTextures[stageOffset + textureSlot] != handle)
                {
                    MetalNative.BindTexture(encoder, vertex, handle, textureSlot);
                    if (cacheTexture)
                        _boundTextures[stageOffset + textureSlot] = handle;
                }

                if (binding.SamplerIndex is int samplerSlot)
                {
                    if (sampler == 0)
                        sampler = texture.Sampler;
                    bool cacheSampler = (uint)samplerSlot < CachedBindingSlotsPerStage;
                    if (!cacheSampler || _boundSamplers[stageOffset + samplerSlot] != sampler)
                    {
                        MetalNative.BindSampler(encoder, vertex, sampler, samplerSlot);
                        if (cacheSampler)
                            _boundSamplers[stageOffset + samplerSlot] = sampler;
                    }
                }
            }
        }
    }

    private unsafe (nint Buffer, int Offset) Upload(nint source, int length)
    {
        var (buffer, offset, destination) = ReserveTransient(length);
        Buffer.MemoryCopy((void*)source, (void*)destination, length, length);
        return (buffer, offset);
    }

    private (nint Buffer, int Offset, nint Contents) ReserveTransient(int length)
    {
        int offset = checked((_transientUsed + 255) & ~255);
        if (_transientBuffer == 0 || length > _transientSize - offset)
        {
            int capacity = Math.Max(TransientCapacity, length);
            // Keep one standard page with each submission until the GPU finishes reading it.
            bool reusable = capacity == TransientCapacity && _reusableTransientBuffer == 0;
            if (!reusable || !_cachedTransientBuffers.TryPop(out nint buffer))
                buffer = MetalNative.Require(MetalNative.MakeSharedBuffer(Device, capacity), "allocate transient geometry data");
            nint contents;
            try
            {
                contents = MetalNative.Require(MetalNative.BufferContents(buffer), "map transient geometry data");
                if (reusable)
                    _reusableTransientBuffer = buffer;
                else
                    _transientBuffers.Add(buffer);
            }
            catch
            {
                MetalNative.Release(buffer);
                throw;
            }
            _transientBuffer = buffer;
            _transientContents = contents;
            _transientSize = capacity;
            offset = 0;
        }
        _transientUsed = offset + length;
        return (_transientBuffer, offset, _transientContents + offset);
    }

    private (nint Buffer, int PrimitiveCapacity, MTLIndexType Type) GetIndexBuffer(MetalPrimitiveLayout layout)
    {
        if (_indexBuffers.TryGetValue(layout, out var result))
            return result;
        int capacity = IndexPrimitiveCapacity(layout);
        // Keep the current draw boundaries and leave the all-ones primitive-restart index unused.
        long lastIndex = (capacity - 1L) * layout.VerticesPerPrimitive + layout.LastIndexedVertex;
        result = lastIndex < ushort.MaxValue
            ? (CreateIndexBuffer<ushort>(layout, capacity), capacity, MTLIndexType.UInt16)
            : (CreateIndexBuffer<uint>(layout, capacity), capacity, MTLIndexType.UInt32);
        _indexBuffers.Add(layout, result);
        return result;
    }

    private unsafe nint CreateIndexBuffer<T>(MetalPrimitiveLayout layout, int capacity)
        where T : unmanaged, System.Numerics.IBinaryInteger<T>
    {
        var indices = new T[checked(capacity * layout.Indices.Length)];
        for (int primitive = 0, index = 0; primitive < capacity; primitive++)
        {
            uint vertexOffset = checked((uint)(primitive * layout.VerticesPerPrimitive));
            foreach (ushort indexInPrimitive in layout.Indices)
                indices[index++] = T.CreateChecked(vertexOffset + indexInPrimitive);
        }
        fixed (T* pointer = indices)
        {
            return MetalNative.Require(MetalNative.MakeImmutableBuffer(Device,
                (nint)pointer, checked(indices.Length * sizeof(T))), "allocate index data");
        }
    }

    private static int IndexPrimitiveCapacity(MetalPrimitiveLayout layout) =>
        Math.Max(1, MaximumIndicesPerDraw / layout.Indices.Length);

    public override string GetDebugText()
    {
        using var pool = MetalNative.AutoreleasePool();
        return $"Metal | {MetalNative.DeviceName(Device)} | AA: {_sampleCount}×";
    }

    internal void ReleaseShader(MetalShader shader)
    {
        lock (_gate)
            _pipeline?.ReleaseShader(shader);
    }

    internal void QueueShaderReload(MetalShader shader) =>
        _shaderReloads[shader] = Environment.TickCount64 + 250;

    private void ReloadChangedShaders()
    {
        foreach (var request in _shaderReloads)
        {
            if (request.Value > Environment.TickCount64 || !_shaderReloads.TryRemove(request))
                continue;
            var shader = request.Key;
            if (shader.VertexFunction == 0)
                continue;

            var director = App.Director;
            while (director?.PeekState() is OneButtonDialog previous && previous.RootWidget.UserData == shader)
                director.PopState(previous);
            try
            {
                shader.Reload();
                if (ReferenceEquals(Shader ?? DefaultShader, shader))
                    RefreshShaderConstants();
            }
            catch (Exception error)
            {
                string message = $"Could not reload shader '{shader.CreateParams.FilePath}'. {error}";
                if (App.Platform != null)
                    Logger.LogError(message);
                else
                    Console.Error.WriteLine(message);
                if (director != null)
                {
                    var dialog = new OneButtonDialog(error.Message);
                    dialog.RootWidget.UserData = shader;
                    director.PushState(dialog);
                }
            }
        }
    }

    protected override void OnStateChanged(RenderStateProperty changedProperty)
    {
        if (changedProperty == RenderStateProperty.RenderTarget)
            EndEncoding();
        else
            FlushDirectDraws();
    }

    protected override void OnCurrentBoolConstantChanged(ShaderConstant constant, bool value) =>
        WriteUniform(constant, value ? 1 : 0);
    protected override void OnCurrentIntConstantChanged(ShaderConstant constant, int value) =>
        WriteUniform(constant, value);
    protected override void OnCurrentFloatConstantChanged(ShaderConstant constant, float value) =>
        WriteUniform(constant, value);
    protected override void OnCurrentVector2ConstantChanged(ShaderConstant constant, Vector2 value) =>
        WriteUniform(constant, value);
    protected override void OnCurrentVector3ConstantChanged(ShaderConstant constant, Vector3 value) =>
        WriteUniform(constant, value);
    protected override void OnCurrentVector4ConstantChanged(ShaderConstant constant, Vector4 value) =>
        WriteUniform(constant, value);
    protected override void OnCurrentColorConstantChanged(ShaderConstant constant, Color value) =>
        WriteUniform(constant, value);
    protected override unsafe void OnCurrentMatrixConstantChanged(ShaderConstant constant, Matrix* value) =>
        WriteUniform(constant, in *value);

    private void WriteUniform<T>(ShaderConstant constant, in T value) where T : unmanaged
    {
        FlushDirectDraws();
        _uniformVersion++;
        ((MetalShader.Constant)constant).Write(in value);
    }

    protected override void OnCurrentTextureConstantChanged(ShaderConstant constant, Texture value)
    {
        FlushDirectDraws();
        ((MetalShader.Constant)constant).Texture = value;
    }

    internal void OnTextureChanging(Texture texture)
    {
        if (!Monitor.IsEntered(_gate) || _directDraw.Shader is not { } shader)
            return;

        foreach (var binding in shader.TextureConstants)
        {
            if (ReferenceEquals(binding.Texture ?? _whiteTexture, texture))
            {
                FlushDirectDraws();
                break;
            }
        }
    }

    internal void OnTextureBindingChanged() => Interlocked.Increment(ref _textureBindingVersion);

    internal object ContextLock => _gate;

    internal void LinkBackBufferDepthStencil(MetalRenderTarget target)
    {
        lock (_gate)
        {
            if (_drawDepth == 0)
                EnsureBackBuffer();
            if (_backBuffer == null)
                throw new InvalidOperationException("The back buffer does not have a depth/stencil attachment.");

            // Retain the same attachment as a regular target link before a resize can replace the buffer.
            target.LinkDepthStencilTo(_backBuffer);
        }
    }

    internal void OnDepthStencilLinkChanging(MetalRenderTarget target)
    {
        if (Monitor.IsEntered(_gate) && ReferenceEquals(ActiveTarget, target))
            EndEncoding();
    }

    protected override void Dispose(bool disposing)
    {
        if (!disposing)
            return;
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
            _window.FrameEnded -= CompleteFrame;
            _window.PresentationSurfaceChanging -= DrainPresenter;
            using var pool = MetalNative.AutoreleasePool();
            try
            {
                EndEncoding();
                Submit(wait: true);
                CheckSubmittedCommands(wait: true);
            }
            finally
            {
                _presenter?.Dispose();
                foreach (var submission in _submittedCommands)
                {
                    MetalNative.Release(submission.ReusableBuffer);
                    MetalNative.Release(submission.Command);
                }
                _submittedCommands.Clear();
                while (_cachedTransientBuffers.TryPop(out nint buffer))
                    MetalNative.Release(buffer);
                MetalNative.Release(_reusableTransientBuffer);
                MetalNative.Release(_command);
                ReleaseTransientBuffers();
                _renderPass?.Dispose();
                foreach (var screenshot in _screenshots)
                    screenshot.TrySetCanceled();
                _screenshots.Clear();
                if (Fonts != null)
                {
                    foreach (Font font in Fonts)
                        font.Dispose();
                }
                lock (_ownedResources)
                {
                    foreach (IDisposable resource in _ownedResources)
                        resource.Dispose();
                    _ownedResources.Dispose();
                }
                if (Shaders != null)
                {
                    foreach (Shader shader in Shaders)
                        shader.Dispose();
                }
                _shaderReloads.Clear();
                (Textures as IDisposable)?.Dispose();
                _pipeline?.Dispose();
                foreach (var buffer in _indexBuffers.Values)
                    MetalNative.Release(buffer.Buffer);
                _indexBuffers.Clear();
                MetalNative.DetachDevice(_layer);
                MetalNative.Release(_layer);
                MetalNative.Release(_queue);
                MetalNative.Release(Device);
                Device = 0;
                base.Dispose(disposing);
            }
        }
    }
}
