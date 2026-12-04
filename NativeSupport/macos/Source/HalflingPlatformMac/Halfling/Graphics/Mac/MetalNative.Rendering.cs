using System;
using Halfling.Geometry;
using Metal.NET;

namespace Halfling.Graphics.Mac;

internal sealed class MetalCommandException(string message, MTLCommandBufferError? error) : Exception(message)
{
    internal bool IsOutOfMemory => error == MTLCommandBufferError.OutOfMemory;
#pragma warning disable CS0618
    // DeviceRemoved is still relevant to Intel Macs and external GPUs.
    internal bool IsGpuFault => error is MTLCommandBufferError.Internal or MTLCommandBufferError.Timeout or
        MTLCommandBufferError.PageFault or MTLCommandBufferError.AccessRevoked or MTLCommandBufferError.DeviceRemoved;
#pragma warning restore CS0618
}

internal static partial class MetalNative
{
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    internal readonly record struct Viewport(double X, double Y, double Width, double Height, double Near, double Far);
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    internal readonly record struct Scissor(nuint X, nuint Y, nuint Width, nuint Height);

    internal static nint Require(nint value, string operation)
    {
        if (value == 0)
            throw new InvalidOperationException($"Metal could not {operation}.");
        return value;
    }

    internal static nint PreferredDevice(nint layer) => new CAMetalLayer(layer).PreferredDevice.NativePtr;
    internal static nint MakeQueue(nint device) => new MTLDevice(device).MakeCommandQueue().NativePtr;

    internal static void ConfigureLayer(nint handle, nint device, int pixelFormat)
    {
        var layer = new CAMetalLayer(handle);
        layer.Device = new MTLDevice(device);
        layer.PixelFormat = (MTLPixelFormat)pixelFormat;
        layer.FramebufferOnly = false;
    }

    internal static void DetachDevice(nint handle)
    {
        var layer = new CAMetalLayer(handle);
        layer.Device = default;
    }

    internal static void ConfigurePresentation(nint handle, bool syncEnabled, int drawableCount)
    {
        var layer = new CAMetalLayer(handle);
        layer.DisplaySyncEnabled = syncEnabled;
        layer.MaximumDrawableCount = (nuint)drawableCount;
    }

    internal static nint NextDrawable(nint layer) => new CAMetalLayer(layer).NextDrawable().NativePtr;
    internal static nint DrawableTexture(nint drawable) => new CAMetalDrawable(drawable).Texture.NativePtr;

    internal static bool TextureMatchesSize(nint handle, IntVector2 size)
    {
        var texture = new MTLTexture(handle);
        return texture.Width == (nuint)size.X && texture.Height == (nuint)size.Y;
    }

    internal static void Present(nint command, nint drawable) =>
        new MTLCommandBuffer(command).Present(new MTLDrawable(drawable));

    internal static nint MakeCommandBuffer(nint queue, bool debug)
    {
        var commandQueue = new MTLCommandQueue(queue);
        if (!debug)
            return commandQueue.MakeCommandBuffer().NativePtr;

        using var descriptor = new MTLCommandBufferDescriptor
        {
            RetainedReferences = true,
            ErrorOptions = MTLCommandBufferErrorOption.EncoderExecutionStatus,
        };
        return commandQueue.MakeCommandBuffer(descriptor).NativePtr;
    }

    internal static void Commit(nint handle) => new MTLCommandBuffer(handle).Commit();

    internal static bool IsComplete(nint handle) =>
        new MTLCommandBuffer(handle).Status is MTLCommandBufferStatus.Completed or MTLCommandBufferStatus.Error;

    internal static void CheckCommand(nint handle, bool wait)
    {
        var command = new MTLCommandBuffer(handle);
        if (wait)
            command.WaitUntilCompleted();
        if (command.Status != MTLCommandBufferStatus.Error)
            return;
        var error = command.Error;
        if (error.IsNull)
            throw new MetalCommandException("Metal command failed without an error description.", null);
        string domain = error.Domain.ToString();
        throw new MetalCommandException($"Metal command failed ({domain} {error.Code}). {error.LocalizedDescription}",
            domain == "MTLCommandBufferErrorDomain" ? (MTLCommandBufferError)error.Code : null);
    }

    internal static nint MakeBlitEncoder(nint command) =>
        new MTLCommandBuffer(command).MakeBlitCommandEncoder().NativePtr;

    internal static void EndEncoder(nint encoder) => new MTLCommandEncoder(encoder).EndEncoding();

    internal static void SetRasterizerState(nint handle)
    {
        var encoder = new MTLRenderCommandEncoder(handle);
        encoder.SetFrontFacing(MTLWinding.Clockwise);
        encoder.SetCullMode(MTLCullMode.Back);
    }

    internal static void BindDrawState(nint handle, nint pipeline, nint depthStencil, uint stencilReference)
    {
        var encoder = new MTLRenderCommandEncoder(handle);
        encoder.SetRenderPipelineState(new MTLRenderPipelineState(pipeline));
        encoder.SetDepthStencilState(new MTLDepthStencilState(depthStencil));
        encoder.SetStencilReferenceValue(stencilReference);
    }

    internal static void BindBuffer(nint handle, bool vertex, nint buffer, int offset, int index)
    {
        var encoder = new MTLRenderCommandEncoder(handle);
        if (vertex)
            encoder.SetVertexBuffer(new MTLBuffer(buffer), (nuint)offset, (nuint)index);
        else
            encoder.SetFragmentBuffer(new MTLBuffer(buffer), (nuint)offset, (nuint)index);
    }

    internal static void BindBytes(nint handle, bool vertex, nint bytes, int length, int index)
    {
        var encoder = new MTLRenderCommandEncoder(handle);
        if (vertex)
            encoder.SetVertexBytes(bytes, (nuint)length, (nuint)index);
        else
            encoder.SetFragmentBytes(bytes, (nuint)length, (nuint)index);
    }

    internal static void BindTexture(nint handle, bool vertex, nint texture, int index)
    {
        var encoder = new MTLRenderCommandEncoder(handle);
        if (vertex)
            encoder.SetVertexTexture(new MTLTexture(texture), (nuint)index);
        else
            encoder.SetFragmentTexture(new MTLTexture(texture), (nuint)index);
    }

    internal static void BindSampler(nint handle, bool vertex, nint sampler, int index)
    {
        var encoder = new MTLRenderCommandEncoder(handle);
        if (vertex)
            encoder.SetVertexSamplerState(new MTLSamplerState(sampler), (nuint)index);
        else
            encoder.SetFragmentSamplerState(new MTLSamplerState(sampler), (nuint)index);
    }

    internal static nint MakeSharedBuffer(nint device, int length) =>
        new MTLDevice(device).MakeBuffer((nuint)length, MTLResourceOptions.StorageModeShared).NativePtr;

    internal static nint MakeSharedBuffer(nint device, nint data, int length) =>
        new MTLDevice(device).MakeBuffer(data, (nuint)length, MTLResourceOptions.StorageModeShared).NativePtr;

    internal static nint MakeImmutableBuffer(nint device, nint data, int length)
    {
        var gpu = new MTLDevice(device);
        if (!gpu.HasUnifiedMemory)
        {
            // Managed storage gives discrete GPUs a local copy without losing CPU access for vertex expansion.
#pragma warning disable CS0618
            nint buffer = gpu.MakeBuffer(data, (nuint)length, MTLResourceOptions.StorageModeManaged).NativePtr;
#pragma warning restore CS0618
            if (buffer != 0)
                return buffer;
        }
        return MakeSharedBuffer(device, data, length);
    }

    internal static nint BufferContents(nint buffer) => new MTLBuffer(buffer).Contents();
    internal static string DeviceName(nint device) => new MTLDevice(device).Name.ToString();
    internal static bool SupportsSampleCount(nint device, int samples) =>
        new MTLDevice(device).SupportsTextureSampleCount((nuint)samples);
}

internal sealed class MetalRenderPass : IDisposable
{
    private readonly MTLRenderPassDescriptor _descriptor;
    private MTLRenderPassColorAttachmentDescriptor _color;
    private MTLRenderPassDepthAttachmentDescriptor _depth;
    private MTLRenderPassStencilAttachmentDescriptor _stencil;

    internal MetalRenderPass()
    {
        var descriptor = MTLRenderPassDescriptor.RenderPassDescriptor();
        _descriptor = new MTLRenderPassDescriptor(MetalNative.Retain(
            MetalNative.Require(descriptor.NativePtr, "create a render pass descriptor")));
        _color = _descriptor.ColorAttachments[0];
        _depth = _descriptor.DepthAttachment;
        _stencil = _descriptor.StencilAttachment;
    }

    internal nint MakeEncoder(nint command, nint colorTexture, nint depthStencil,
        Color? clearColor, float? clearDepth, byte? clearStencil, nint resolveColor = 0, bool loadColor = true)
    {
        _color.Texture = new MTLTexture(colorTexture);
        _color.LoadAction = clearColor.HasValue ? MTLLoadAction.Clear :
            loadColor ? MTLLoadAction.Load : MTLLoadAction.DontCare;
        _color.StoreAction = resolveColor == 0 ? MTLStoreAction.Store : MTLStoreAction.StoreAndMultisampleResolve;
        _color.ResolveTexture = new MTLTexture(resolveColor);
        if (clearColor is Color rgba)
            _color.ClearColor = new MTLClearColor(rgba.R, rgba.G, rgba.B, rgba.A);

        var texture = new MTLTexture(depthStencil);
        _depth.Texture = texture;
        _stencil.Texture = texture;
        if (depthStencil != 0)
        {
            _depth.LoadAction = clearDepth.HasValue ? MTLLoadAction.Clear : MTLLoadAction.Load;
            _depth.StoreAction = MTLStoreAction.Store;
            if (clearDepth.HasValue)
                _depth.ClearDepth = clearDepth.Value;
            _stencil.LoadAction = clearStencil.HasValue ? MTLLoadAction.Clear : MTLLoadAction.Load;
            _stencil.StoreAction = MTLStoreAction.Store;
            if (clearStencil.HasValue)
                _stencil.ClearStencil = clearStencil.Value;
        }

        // Metal copies the descriptor state when it creates an encoder.
        return new MTLCommandBuffer(command).MakeRenderCommandEncoder(_descriptor).NativePtr;
    }

    internal void ClearAttachments()
    {
        _color.Texture = default;
        _color.ResolveTexture = default;
        _depth.Texture = default;
        _stencil.Texture = default;
    }

    public void Dispose() => MetalNative.Release(_descriptor.NativePtr);
}
