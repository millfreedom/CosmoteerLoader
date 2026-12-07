using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Halfling.IO;

namespace Halfling.Graphics.Mac;

internal sealed class MetalShader : Shader
{
    internal sealed class Buffer
    {
        internal int Index { get; }
        internal bool Vertex { get; }
        internal byte[] Data { get; }
        internal long Revision { get; private set; }

        internal Buffer(int index, int size, bool vertex)
        {
            Index = index;
            Data = new byte[size];
            Vertex = vertex;
        }

        internal void Write(int offset, ReadOnlySpan<byte> bytes)
        {
            Span<byte> destination = Data.AsSpan(offset, bytes.Length);
            if (bytes.SequenceEqual(destination))
                return;
            bytes.CopyTo(destination);
            Revision++;
        }
    }

    internal readonly record struct UniformBinding(Buffer Buffer, int Offset, int LogicalSize,
        IReadOnlyList<MetalUniformCopyRange> Ranges)
    {
        internal void Write(int logicalOffset, ReadOnlySpan<byte> bytes)
        {
            int length = Math.Min(bytes.Length, LogicalSize - logicalOffset);
            if (length <= 0)
                return;
            if (Ranges == null)
            {
                Buffer.Write(Offset + logicalOffset, bytes[..length]);
                return;
            }

            int end = logicalOffset + length;
            // A constant can land in several ranges of a differently laid out consumer.
            for (int index = FirstRangeEndingAfter(logicalOffset); index < Ranges.Count; index++)
            {
                var range = Ranges[index];
                if (range.LogicalOffset >= end)
                    break;
                int start = Math.Max(logicalOffset, range.LogicalOffset);
                int count = Math.Min(end, range.LogicalOffset + range.Length) - start;
                int destination = Offset + range.NativeOffset + (start - range.LogicalOffset);
                Buffer.Write(destination, bytes.Slice(start - logicalOffset, count));
            }
        }

        private int FirstRangeEndingAfter(int offset)
        {
            int first = 0, last = Ranges.Count;
            while (first < last)
            {
                int middle = first + (last - first) / 2;
                var range = Ranges[middle];
                if (range.LogicalOffset + range.Length <= offset)
                    first = middle + 1;
                else
                    last = middle;
            }
            return first;
        }
    }

    private sealed record UniformBlock(int LogicalSize, List<UniformBinding> Destinations);

    internal sealed class Constant : ShaderConstant
    {
        private readonly List<UniformBinding> _uniformBindings;
        private readonly int _uniformOffset;
        internal readonly List<(MetalTextureBinding Binding, bool Vertex)> Textures = new();
        internal Texture Texture { get; set; }

        internal Constant(MetalShader shader, string name, ShaderConstantType type,
            List<UniformBinding> uniformBindings = null, int uniformOffset = 0) : base(shader, name, type)
        {
            _uniformBindings = uniformBindings;
            _uniformOffset = uniformOffset;
        }

        internal void Write<T>(in T value) where T : unmanaged
        {
            ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in value, 1));
            foreach (var binding in _uniformBindings)
                binding.Write(_uniformOffset, bytes);
        }
    }

    private sealed class Resources(MetalShaderSources source) : IDisposable
    {
        internal readonly MetalShaderSources Source = source;
        internal readonly Dictionary<(ShaderConstantID, ShaderConstantType), Constant> ConstantsById = new();
        internal readonly List<ShaderConstant> Constants = new();
        internal readonly List<Buffer> Buffers = new();
        internal readonly List<Constant> Textures = new();
        internal nint VertexFunction;
        internal nint FragmentFunction;

        public void Dispose()
        {
            MetalNative.Release(VertexFunction);
            MetalNative.Release(FragmentFunction);
        }
    }

    private static readonly List<ShaderConstant> NoConstants = [];

    private readonly MetalGraphicsManager _graphics;
    private readonly MetalShaderCompiler _compiler;
    private readonly HashSet<AbsolutePath> _watchedFiles = new();
    private Resources _resources;

    internal List<Buffer> Buffers => _resources.Buffers;
    internal List<Constant> TextureConstants => _resources.Textures;
    internal MetalShaderStageSource VertexStage => _resources.Source.Vertex;
    internal MetalGeometryProgram Geometry => _resources.Source.Geometry;
    internal nint VertexFunction => _resources?.VertexFunction ?? 0;
    internal nint FragmentFunction => _resources?.FragmentFunction ?? 0;
    public override IReadOnlyList<ShaderConstant> Constants => _resources?.Constants ?? NoConstants;
    public override string DebugName { get; set; }

    internal MetalShader(
        MetalGraphicsManager graphics, AbsolutePath path, string vertexEntryPoint, string pixelEntryPoint, string geometryEntryPoint,
        MetalShaderCompiler compiler, MetalShaderSources source, IReadOnlyList<AbsolutePath> watchedFiles = null)
        : base(new CreationParameters(path, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint))
    {
        _graphics = graphics;
        _compiler = compiler;
        _resources = CreateResources(source);
        if (watchedFiles == null)
            return;
        try
        {
            UpdateWatchedFiles(MergeDependencies(watchedFiles, source));
        }
        catch
        {
            Dispose(disposing: true);
            throw;
        }
    }

    private Resources CreateResources(MetalShaderSources source)
    {
        using var pool = MetalNative.AutoreleasePool();
        var resources = new Resources(source);
        try
        {
            resources.VertexFunction = LoadFunction(_graphics.Device, source.Vertex);
            resources.FragmentFunction = LoadFunction(_graphics.Device, source.Fragment);
            var uniformBlocks = new Dictionary<string, UniformBlock>(StringComparer.Ordinal);
            AddBindings(resources, uniformBlocks, source.Vertex, vertex: true);
            AddBindings(resources, uniformBlocks, source.Fragment, vertex: false);
            return resources;
        }
        catch
        {
            resources.Dispose();
            throw;
        }
    }

    ~MetalShader() => Dispose(disposing: false);

    private static nint LoadFunction(nint device, MetalShaderStageSource stage)
    {
        nint library = MetalNative.LibraryFromSource(device, stage.Source);
        try
        {
            return MetalNative.Require(MetalNative.MakeFunction(library, stage.EntryPoint),
                $"find shader function '{stage.EntryPoint}'");
        }
        finally
        {
            MetalNative.Release(library);
        }
    }

    private void AddBindings(Resources resources, Dictionary<string, UniformBlock> uniformBlocks,
        MetalShaderStageSource stage, bool vertex)
    {
        var buffers = stage.UniformBuffers.Where(block => block.Index >= 0).GroupBy(block => block.Index)
            .ToDictionary(group => group.Key,
                group => new Buffer(group.Key, group.Max(block => block.BindingOffset + block.Size), vertex));
        resources.Buffers.AddRange(buffers.Values);
        foreach (var block in stage.UniformBuffers)
        {
            int logicalSize = block.Projection?.LogicalSize ?? block.Size;
            if (!uniformBlocks.TryGetValue(block.Name, out var shared))
            {
                // A standalone stage's public layout survives even if folding removes its native binding.
                shared = new UniformBlock(logicalSize, []);
                uniformBlocks.Add(block.Name, shared);
                AddUniforms(resources, shared.Destinations, block);
            }
            else if (logicalSize > shared.LogicalSize)
                throw new InvalidOperationException($"Constant buffer '{block.Name}' is larger in a later shader stage.");

            if (block.Index >= 0)
                shared.Destinations.Add(new UniformBinding(buffers[block.Index], block.BindingOffset, logicalSize,
                    block.Projection?.Ranges));
        }
        foreach (var texture in stage.Textures)
        {
            var key = (ShaderConstantID.Allocate(texture.Name, ShaderConstantType.Texture), ShaderConstantType.Texture);
            if (!resources.ConstantsById.TryGetValue(key, out Constant constant))
            {
                constant = new Constant(this, texture.Name, ShaderConstantType.Texture);
                resources.ConstantsById.Add(key, constant);
                resources.Constants.Add(constant);
                resources.Textures.Add(constant);
            }
            constant.Textures.Add((texture, vertex));
        }
    }

    private void AddUniforms(Resources resources, List<UniformBinding> destinations, MetalUniformBuffer block)
    {
        foreach (var uniform in block.Uniforms)
        {
            ShaderConstantType? type = uniform.Kind switch
            {
                MetalUniformKind.Bool => ShaderConstantType.Bool,
                MetalUniformKind.Int => ShaderConstantType.Int,
                MetalUniformKind.Float => ShaderConstantType.Float,
                MetalUniformKind.Vector2 => ShaderConstantType.Vector2,
                MetalUniformKind.Vector3 => ShaderConstantType.Vector3,
                MetalUniformKind.Vector4 => ShaderConstantType.Vector4,
                MetalUniformKind.Color => ShaderConstantType.Color,
                MetalUniformKind.Matrix when uniform.MatrixStride == 16 && uniform.RowMajor => ShaderConstantType.Matrix,
                _ => null,
            };
            if (!type.HasValue)
                continue;
            var constant = new Constant(this, uniform.Name, type.Value, destinations, uniform.LogicalOffset ?? uniform.Offset);
            resources.ConstantsById.Add((ShaderConstantID.Allocate(uniform.Name, type.Value), type.Value), constant);
            resources.Constants.Add(constant);
        }
    }

    public override ShaderConstant GetConstant(ShaderConstantID id, ShaderConstantType type) =>
        _resources.ConstantsById[(id, type)];

    public override bool TryGetConstant(ShaderConstantID id, ShaderConstantType type, out ShaderConstant sc)
    {
        bool found = _resources.ConstantsById.TryGetValue((id, type), out Constant constant);
        sc = constant;
        return found;
    }

    public override bool DefinesConstant(ShaderConstantID id, ShaderConstantType type) =>
        _resources.ConstantsById.ContainsKey((id, type));

    protected override GraphicsManager GetGraphicsManager() => _graphics;

    private static IEnumerable<AbsolutePath> MergeDependencies(IEnumerable<AbsolutePath> files, MetalShaderSources source) =>
        files.Concat(source.Dependencies.Select(static path => new AbsolutePath(path)));

    private void UpdateWatchedFiles(IEnumerable<AbsolutePath> files)
    {
        var next = new HashSet<AbsolutePath>();
        var added = new List<AbsolutePath>();
        try
        {
            foreach (AbsolutePath file in files)
            {
                if (!Directory.Exists(file.Directory) || !next.Add(file) || _watchedFiles.Contains(file))
                    continue;
                FileChangeWatcher.Subscribe(file, OnSourceChanged);
                added.Add(file);
            }
        }
        catch
        {
            foreach (AbsolutePath file in added)
                FileChangeWatcher.Unsubscribe(file, OnSourceChanged);
            throw;
        }
        foreach (AbsolutePath file in _watchedFiles)
        {
            if (!next.Contains(file))
                FileChangeWatcher.Unsubscribe(file, OnSourceChanged);
        }
        _watchedFiles.Clear();
        _watchedFiles.UnionWith(next);
    }

    private void OnSourceChanged(object sender, FileSystemEventArgs args) => _graphics.QueueShaderReload(this);

    internal void Reload()
    {
        if (_resources == null)
            return;

        AbsolutePath path = CreateParams.FilePath;
        var watchedFiles = _compiler.GetSourceFiles(path, out _);
        UpdateWatchedFiles(MergeDependencies(watchedFiles, _resources.Source));
        MetalShaderSources source = _compiler.CompileFile(path,
            CreateParams.VertexEntryPoint, CreateParams.PixelEntryPoint, CreateParams.GeometryEntryPoint);
        Resources replacement = CreateResources(source);
        try
        {
            UpdateWatchedFiles(MergeDependencies(watchedFiles, source));
            _graphics.ReleaseShader(this);
        }
        catch
        {
            replacement.Dispose();
            throw;
        }

        Resources previous = _resources;
        _resources = replacement;
        previous.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (_resources == null)
            return;
        if (disposing)
        {
            base.Dispose(disposing);
            UpdateWatchedFiles([]);
            _graphics.ReleaseShader(this);
            GC.SuppressFinalize(this);
        }
        _resources.Dispose();
        _resources = null;
    }
}

internal sealed class MetalShaderFactory : ShaderFactory
{
    private readonly MetalGraphicsManager _graphics;
    private readonly MetalShaderCompiler _compiler;

    internal MetalShaderFactory(MetalGraphicsManager graphics, string gameDirectory)
    {
        _graphics = graphics;
        _compiler = new MetalShaderCompiler(gameDirectory);
    }

    protected override Shader LoadShader(AbsolutePath filepath, string vertexEntryPoint, string pixelEntryPoint,
        string geometryEntryPoint, bool hotReload)
    {
        bool canCache = false;
        var files = ShaderCache != null || hotReload ? _compiler.GetSourceFiles(filepath, out canCache) : null;
        return new MetalShader(_graphics, filepath, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint, _compiler,
            _compiler.CompileCached(filepath, null, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint,
                canCache ? ShaderCache : null, files), hotReload ? files : null);
    }

    protected override Shader CreateShader(byte[] textBytes, string vertexEntryPoint, string pixelEntryPoint,
        string geometryEntryPoint) =>
        new MetalShader(_graphics, null, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint, _compiler,
            _compiler.CompileCached(null, textBytes, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint, ShaderCache, null));
}
