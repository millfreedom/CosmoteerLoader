using System;
using System.Runtime.InteropServices;
using Halfling.Logging;
using Metal.NET;

namespace Halfling.Graphics.Mac;

internal static partial class MetalNative
{
    internal static nint Retain(nint value) => new NSObject(value).Retain().NativePtr;
    internal static void Release(nint value) => new NSObject(value).Release();

    internal static Pool AutoreleasePool() => new(new NSAutoreleasePool());

    internal readonly struct Pool(NSAutoreleasePool value) : IDisposable
    {
        public void Dispose() => value.Dispose();
    }

    internal static (nint Device, int Index) CreateDevice(nint preferredHandle, int requestedIndex,
        bool autoHighPerfGpu, string featureLevel)
    {
        using var pool = AutoreleasePool();
        MTLGPUFamily? family = ParseFeatureLevel(featureLevel);
        bool explicitIndex = requestedIndex > 0 || (requestedIndex == 0 && !autoHighPerfGpu);
        using var devices = MTLDevice.CopyAllDevices();
        if (devices.Count == 0)
        {
            var defaultDevice = MTLDevice.CreateSystemDefaultDevice();
            if (defaultDevice.IsNull)
                throw new InvalidOperationException("Metal could not find a GPU.");
            if (family.HasValue && !defaultDevice.SupportsFamily(family.Value))
            {
                defaultDevice.Dispose();
                throw new InvalidOperationException($"The default Metal GPU does not support GPU family '{family.Value}'.");
            }
            return (defaultDevice.NativePtr, 0);
        }

        int count = checked((int)devices.Count);
        if (requestedIndex < 0 || requestedIndex >= count)
        {
            if (App.Platform != null)
                Logger.Log($"Metal adapter index {requestedIndex} is unavailable. Using the default adapter.");
            explicitIndex = false;
        }
        int index = explicitIndex ? requestedIndex : 0;
        ulong preferredId = preferredHandle == 0 ? 0 : new MTLDevice(preferredHandle).RegistryID;
        for (int i = 0; i < count; i++)
        {
            var candidate = devices[(nuint)i];
            if (App.Platform != null)
                Logger.Log($"Metal adapter #{i}: {candidate.Name}");
            if (!explicitIndex && preferredId != 0 && candidate.RegistryID == preferredId)
                index = i;
        }

        // Intel Macs can have an integrated GPU and a discrete GPU. Honor an explicit adapter index.
#pragma warning disable CS0618
        if (!explicitIndex && autoHighPerfGpu && RuntimeInformation.ProcessArchitecture == Architecture.X64 &&
            devices[(nuint)index].IsLowPower)
        {
            for (int i = 0; i < count; i++)
            {
                var candidate = devices[(nuint)i];
                if (candidate.IsLowPower || candidate.IsHeadless || (family.HasValue && !candidate.SupportsFamily(family.Value)))
                    continue;
                index = i;
                break;
            }
        }
#pragma warning restore CS0618

        var device = devices[(nuint)index];
        if (family.HasValue && !device.SupportsFamily(family.Value))
            throw new InvalidOperationException($"Metal adapter '{device.Name}' does not support GPU family '{family.Value}'.");
        if (App.Platform != null)
            Logger.Log($"Using Metal adapter #{index}: {device.Name}");
        return (device.Retain().NativePtr, index);
    }

    private static MTLGPUFamily? ParseFeatureLevel(string level)
    {
        if (string.IsNullOrWhiteSpace(level))
            return null;
        if (Enum.TryParse(level, ignoreCase: true, out MTLGPUFamily family) && Enum.IsDefined(family))
            return family;
        throw new ArgumentException($"Invalid Metal GPU family '{level}'. Use a name such as Mac2.", nameof(level));
    }

    internal static nint LibraryFromSource(nint device, string source)
    {
        using var text = new NSString(source);
        using var options = new MTLCompileOptions { LanguageVersion = MTLLanguageVersion.MTL2_2 };
        var library = new MTLDevice(device).MakeLibrary(text, options, out var error);
        if (library.IsNull)
            throw new InvalidOperationException($"Metal shader compilation failed. {error.LocalizedDescription}");
        return library.NativePtr;
    }

    internal static nint MakeFunction(nint library, string entryPoint)
    {
        using var name = new NSString(entryPoint);
        return new MTLLibrary(library).MakeFunction(name).NativePtr;
    }

    internal static nint NewRenderPipeline(nint device, nint descriptor)
    {
        var pipeline = new MTLDevice(device).MakeRenderPipelineState(new MTLRenderPipelineDescriptor(descriptor), out var error);
        if (pipeline.IsNull)
            throw new InvalidOperationException($"Metal render pipeline creation failed. {error.LocalizedDescription}");
        return pipeline.NativePtr;
    }

    internal static void SetDrawableSize(nint handle, int width, int height)
    {
        var layer = new CAMetalLayer(handle);
        layer.DrawableSize = new CGSize(width, height);
    }

    internal static void SetViewport(nint encoder, Viewport viewport) =>
        new MTLRenderCommandEncoder(encoder).SetViewport(
            new MTLViewport(viewport.X, viewport.Y, viewport.Width, viewport.Height, viewport.Near, viewport.Far));

    internal static void SetScissor(nint encoder, Scissor scissor) =>
        new MTLRenderCommandEncoder(encoder).SetScissorRect(
            new MTLScissorRect(scissor.X, scissor.Y, scissor.Width, scissor.Height));

    internal static void DrawIndexed(nint encoder, nint primitiveType, int indexCount, nint indexBuffer,
        MTLIndexType indexType, int baseVertex) =>
        new MTLRenderCommandEncoder(encoder).DrawIndexedPrimitives(
            (MTLPrimitiveType)primitiveType, (nuint)indexCount, indexType, new MTLBuffer(indexBuffer),
            0, 1, baseVertex, 0);

    internal static void SetBufferLabel(nint buffer, string label)
    {
        using var name = label == null ? default : new NSString(label);
        new MTLBuffer(buffer).Label = name;
    }

    internal static void DrawExpandedGeometry(nint encoder, MTLPrimitiveType topology, int vertices, int instances) =>
        new MTLRenderCommandEncoder(encoder).DrawPrimitives(topology, 0, (nuint)vertices, (nuint)instances);
}
