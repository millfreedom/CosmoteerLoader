using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Metal.NET;

namespace Halfling.Graphics.Mac;

internal sealed class MetalPipeline : IDisposable
{
    internal const int VertexBufferStart = 16;
    private const string RestoreColorSource = """
        #include <metal_stdlib>
        using namespace metal;
        vertex float4 restoreVertex(uint id [[vertex_id]])
        {
            const float2 positions[3] = { {-1, -1}, {3, -1}, {-1, 3} };
            return float4(positions[id], 0, 1);
        }
        fragment float4 restoreFragment(float4 position [[position]], texture2d<float> color [[texture(0)]])
        {
            return color.read(uint2(position.xy));
        }
        """;

    private readonly record struct VertexLayouts(
        MetalPrimitiveLayout First, MetalPrimitiveLayout Second, MetalPrimitiveLayout Third, MetalPrimitiveLayout Fourth,
        MetalPrimitiveLayout Fifth, MetalPrimitiveLayout Sixth, MetalPrimitiveLayout Seventh, MetalPrimitiveLayout Eighth)
    {
        internal static VertexLayouts From(ReadOnlySpan<MetalVertexStream> streams) => new(
            streams[0].Layout,
            streams.Length >= 2 ? streams[1].Layout : null,
            streams.Length >= 3 ? streams[2].Layout : null,
            streams.Length >= 4 ? streams[3].Layout : null,
            streams.Length >= 5 ? streams[4].Layout : null,
            streams.Length >= 6 ? streams[5].Layout : null,
            streams.Length >= 7 ? streams[6].Layout : null,
            streams.Length >= 8 ? streams[7].Layout : null);
    }

    private readonly record struct StateKey(
        VertexLayouts Layouts, TargetBlendMode Blend, ChannelMask Mask, bool HasDepthStencil, int SampleCount);

    internal readonly record struct DrawState(nint Pipeline, MetalWideVertexInput WideInput);

    private sealed class ShaderStates : IDisposable
    {
        internal readonly Dictionary<StateKey, DrawState> States = new();
        ~ShaderStates() => Release();

        public void Dispose()
        {
            Release();
            GC.SuppressFinalize(this);
        }

        private void Release()
        {
            foreach (var state in States.Values)
                MetalNative.Release(state.Pipeline);
            States.Clear();
        }
    }

    private readonly nint _device;
    private readonly ConditionalWeakTable<MetalShader, ShaderStates> _shaders = new();
    private readonly Dictionary<(DepthBufferMode Depth, StencilBufferMode Stencil), nint> _depthStencilStates = new();
    private readonly Dictionary<int, nint> _restoreColorStates = new();

    internal MetalPipeline(nint device)
    {
        _device = device;
    }

    internal DrawState GetState(MetalShader shader, ReadOnlySpan<MetalVertexStream> streams,
        TargetBlendMode blend, ChannelMask mask, bool hasDepthStencil, int sampleCount)
    {
        var states = _shaders.GetValue(shader, static _ => new ShaderStates()).States;
        var key = new StateKey(VertexLayouts.From(streams), blend, mask, hasDepthStencil, sampleCount);
        if (states.TryGetValue(key, out DrawState existing))
            return existing;

        var wideInput = MetalWideVertexInput.IsNeeded(shader.VertexStage.Inputs)
            ? new MetalWideVertexInput(shader.VertexStage.Inputs, streams, shader.Geometry)
            : null;
        var state = new DrawState(CreatePipeline(shader, streams, blend, mask, hasDepthStencil, sampleCount,
            wideInput != null), wideInput);
        states.Add(key, state);
        return state;
    }

    private nint CreatePipeline(MetalShader shader, ReadOnlySpan<MetalVertexStream> streams,
        TargetBlendMode blend, ChannelMask mask, bool hasDepthStencil, int sampleCount, bool usesWideInput)
    {
        using var descriptor = new MTLRenderPipelineDescriptor
        {
            VertexFunction = new MTLFunction(shader.VertexFunction),
            FragmentFunction = new MTLFunction(shader.FragmentFunction),
            RasterSampleCount = (nuint)sampleCount,
        };
        if (!usesWideInput)
            descriptor.VertexDescriptor = new MTLVertexDescriptor(CreateVertexDescriptor(shader.VertexStage.Inputs, streams, shader.Geometry));
        using NSString label = string.IsNullOrEmpty(shader.DebugName) ? default : new NSString(shader.DebugName);
        if (!label.IsNull)
            descriptor.Label = label;

        var attachment = descriptor.ColorAttachments[0];
        attachment.PixelFormat = MTLPixelFormat.BGRA8Unorm;
        attachment.WriteMask = (MTLColorWriteMask)ToWriteMask(mask);
        bool replacesRgb = ReplacesDestination(blend.SourceRgbFactor, blend.DestRgbFactor, blend.RgbOperator);
        bool replacesAlpha = ReplacesDestination(blend.SourceAlphaFactor, blend.DestAlphaFactor, blend.AlphaOperator);
        if (mask != ChannelMask.None && !(replacesRgb && replacesAlpha))
        {
            attachment.IsBlendingEnabled = true;
            attachment.SourceRGBBlendFactor = (MTLBlendFactor)blend.SourceRgbFactor;
            attachment.DestinationRGBBlendFactor = (MTLBlendFactor)blend.DestRgbFactor;
            attachment.RgbBlendOperation = (MTLBlendOperation)ToBlendOperation(blend.RgbOperator);
            attachment.SourceAlphaBlendFactor = (MTLBlendFactor)blend.SourceAlphaFactor;
            attachment.DestinationAlphaBlendFactor = (MTLBlendFactor)blend.DestAlphaFactor;
            attachment.AlphaBlendOperation = (MTLBlendOperation)ToBlendOperation(blend.AlphaOperator);
        }
        if (hasDepthStencil)
        {
            descriptor.DepthAttachmentPixelFormat = MTLPixelFormat.Depth32Float_Stencil8;
            descriptor.StencilAttachmentPixelFormat = MTLPixelFormat.Depth32Float_Stencil8;
        }

        return MetalNative.NewRenderPipeline(_device, descriptor.NativePtr);
    }

    internal void RestoreMultisampleColor(nint handle, nint source, int sampleCount)
    {
        if (!_restoreColorStates.TryGetValue(sampleCount, out nint state))
        {
            using var library = new MTLLibrary(MetalNative.LibraryFromSource(_device, RestoreColorSource));
            using var vertex = new MTLFunction(MetalNative.MakeFunction(library.NativePtr, "restoreVertex"));
            using var fragment = new MTLFunction(MetalNative.MakeFunction(library.NativePtr, "restoreFragment"));
            using var descriptor = new MTLRenderPipelineDescriptor
            {
                VertexFunction = vertex,
                FragmentFunction = fragment,
                RasterSampleCount = (nuint)sampleCount,
            };
            var attachment = descriptor.ColorAttachments[0];
            attachment.PixelFormat = MTLPixelFormat.BGRA8Unorm;
            state = MetalNative.NewRenderPipeline(_device, descriptor.NativePtr);
            _restoreColorStates.Add(sampleCount, state);
        }
        var encoder = new MTLRenderCommandEncoder(handle);
        encoder.SetRenderPipelineState(new MTLRenderPipelineState(state));
        encoder.SetFragmentTexture(new MTLTexture(source), 0);
        encoder.DrawPrimitives(MTLPrimitiveType.Triangle, 0, 3);
    }

    internal nint GetDepthStencil(DepthBufferMode depth, StencilBufferMode stencil)
    {
        stencil.Reference = 0; // Metal sets the current reference on the render encoder.
        var key = (depth, stencil);
        if (_depthStencilStates.TryGetValue(key, out nint existing))
            return existing;

        nint state = CreateDepthStencil(depth, stencil);
        _depthStencilStates.Add(key, state);
        return state;
    }

    private nint CreateDepthStencil(DepthBufferMode depth, StencilBufferMode stencil)
    {
        using var descriptor = new MTLDepthStencilDescriptor
        {
            DepthCompareFunction = depth.TestingEnabled ? MTLCompareFunction.LessEqual : MTLCompareFunction.Always,
            IsDepthWriteEnabled = depth.WritingEnabled,
        };
        if (stencil != StencilBufferMode.Disabled)
        {
            using var face = new MTLStencilDescriptor
            {
                StencilCompareFunction = (MTLCompareFunction)ToStencilComparison(stencil.Comparison),
                ReadMask = stencil.TestMask,
                WriteMask = stencil.WriteMask,
                DepthStencilPassOperation = (MTLStencilOperation)stencil.Modification,
            };
            descriptor.FrontFaceStencil = face;
            descriptor.BackFaceStencil = face;
        }
        return MetalNative.Require(new MTLDevice(_device).MakeDepthStencilState(descriptor).NativePtr, "create depth/stencil state");
    }

    private static nint CreateVertexDescriptor(IReadOnlyList<MetalVarying> inputs,
        ReadOnlySpan<MetalVertexStream> streams, MetalGeometryProgram geometry)
    {
        var descriptor = MTLVertexDescriptor.VertexDescriptor();
        nint vertexDescriptor = descriptor.NativePtr;
        var attributes = descriptor.Attributes;
        var layouts = descriptor.Layouts;
        int usedStreams = 0;
        if (geometry?.UsesVertexIds == true)
        {
            var ids = layouts[(nuint)(VertexBufferStart + streams.Length)];
            ids.Stride = checked((nuint)(geometry.InputVertices * sizeof(uint)));
            ids.StepFunction = MTLVertexStepFunction.PerInstance;
            ids.StepRate = 1;
        }
        foreach (MetalVarying input in inputs)
        {
            ReadOnlySpan<char> semantic = input.Semantic.AsSpan();
            if (geometry?.UsesVertexIds == true && semantic.StartsWith(MetalGeometryShader.VertexIdSemantic, StringComparison.OrdinalIgnoreCase))
            {
                int slot = semantic[MetalGeometryShader.VertexIdSemantic.Length] - '0';
                var attr = attributes[(nuint)input.Location];
                attr.Format = MTLVertexFormat.UInt;
                attr.Offset = (nuint)(slot * sizeof(uint));
                attr.BufferIndex = (nuint)(VertexBufferStart + streams.Length);
                continue;
            }
            int corner = 0;
            if (geometry != null && semantic.StartsWith(MetalGeometryShader.InputSemanticPrefix, StringComparison.OrdinalIgnoreCase))
            {
                corner = semantic[MetalGeometryShader.InputSemanticPrefix.Length] - '0';
                semantic = semantic[(MetalGeometryShader.InputSemanticPrefix.Length + 2)..];
            }
            var (stream, field) = GetVertexField(streams, semantic);
            var attribute = attributes[(nuint)input.Location];
            attribute.Format = (MTLVertexFormat)field.Format;
            attribute.Offset = (nuint)(field.Offset + corner * streams[stream].Layout.VertexBytes);
            attribute.BufferIndex = (nuint)(VertexBufferStart + stream);
            if ((usedStreams & (1 << stream)) == 0)
            {
                var layout = layouts[(nuint)(VertexBufferStart + stream)];
                layout.Stride = (nuint)(streams[stream].Layout.VertexBytes * (geometry?.InputVertices ?? 1));
                layout.StepFunction = geometry != null ? MTLVertexStepFunction.PerInstance : MTLVertexStepFunction.PerVertex;
                layout.StepRate = 1;
                usedStreams |= 1 << stream;
            }
        }
        return vertexDescriptor;
    }

    internal static (int Stream, MetalPrimitiveLayout.Attribute Field) GetVertexField(
        ReadOnlySpan<MetalVertexStream> streams, ReadOnlySpan<char> semantic)
    {
        for (int stream = 0; stream < streams.Length; stream++)
        {
            foreach (var field in streams[stream].Layout.Attributes)
            {
                if (SameSemantic(field.Semantic, semantic))
                    return (stream, field);
            }
        }
        throw new InvalidOperationException($"The vertex data has no field for shader input '{semantic.ToString()}'.");
    }

    private static bool SameSemantic(string field, ReadOnlySpan<char> shader) =>
        field.AsSpan().Equals(shader, StringComparison.OrdinalIgnoreCase) ||
        (field.Length == shader.Length + 1 && field[^1] == '0' &&
         field.AsSpan(0, shader.Length).Equals(shader, StringComparison.OrdinalIgnoreCase));

    private static int ToWriteMask(ChannelMask mask) =>
        (((int)mask & 1) << 3) | (((int)mask & 2) << 1) | (((int)mask & 4) >> 1) | (((int)mask & 8) >> 3);

    // WDX bypasses blending for these modes, including Max, which ignores factors when enabled.
    private static bool ReplacesDestination(BlendFactor source, BlendFactor destination, BlendOperator operation) =>
        source == BlendFactor.One && destination == BlendFactor.Zero &&
        operation is BlendOperator.Add or BlendOperator.Max or BlendOperator.SubtractDestFromSource;

    private static int ToBlendOperation(BlendOperator value) => value switch
    {
        BlendOperator.SubtractSourceFromDest => 2,
        BlendOperator.SubtractDestFromSource => 1,
        _ => (int)value,
    };

    private static int ToStencilComparison(StencilComparison comparison) => comparison switch
    {
        StencilComparison.AlwaysPass => 7,
        StencilComparison.AlwaysFail => 0,
        StencilComparison.Greater => 4,
        StencilComparison.GreaterEqual => 6,
        StencilComparison.Equal => 2,
        StencilComparison.LessEqual => 3,
        StencilComparison.Less => 1,
        StencilComparison.NotEqual => 5,
        _ => throw new ArgumentOutOfRangeException(nameof(comparison)),
    };

    internal void ReleaseShader(MetalShader shader)
    {
        if (_shaders.TryGetValue(shader, out ShaderStates value))
        {
            _shaders.Remove(shader);
            value.Dispose();
        }
    }

    public void Dispose()
    {
        foreach (var entry in _shaders)
            entry.Value.Dispose();
        foreach (nint state in _depthStencilStates.Values)
            MetalNative.Release(state);
        foreach (nint state in _restoreColorStates.Values)
            MetalNative.Release(state);
        _shaders.Clear();
        _depthStencilStates.Clear();
        _restoreColorStates.Clear();
    }
}
