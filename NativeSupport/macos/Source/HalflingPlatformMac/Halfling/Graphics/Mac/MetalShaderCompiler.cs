using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Halfling.IO;
using Halfling.Platforms.Mac;

namespace Halfling.Graphics.Mac;

internal enum MetalShaderStage
{
    Vertex,
    Fragment,
}

internal enum MetalUniformKind
{
    Unsupported,
    Bool,
    Int,
    Float,
    Vector2,
    Vector3,
    Vector4,
    Color,
    Matrix,
    UInt,
}

internal readonly record struct MetalUniform(
    string Name, MetalUniformKind Kind, int Offset, int Size, int MatrixStride, bool RowMajor, int? LogicalOffset = null);
internal readonly record struct MetalUniformCopyRange(int LogicalOffset, int NativeOffset, int Length);
internal sealed record MetalUniformProjection(int LogicalSize, IReadOnlyList<MetalUniformCopyRange> Ranges);
internal readonly record struct MetalUniformBuffer(
    string Name, int Index, int Size, IReadOnlyList<MetalUniform> Uniforms, int BindingOffset = 0,
    MetalUniformProjection Projection = null);
internal readonly record struct MetalTextureBinding(string Name, int TextureIndex, int? SamplerIndex);
internal readonly record struct MetalVarying(string Semantic, int Location, int Width, uint ScalarType, bool IsScalarOrVector);
internal sealed record MetalShaderStageSource(
    string Source,
    string EntryPoint,
    IReadOnlyList<MetalVarying> Inputs,
    IReadOnlyList<MetalVarying> Outputs,
    IReadOnlyList<MetalUniformBuffer> UniformBuffers,
    IReadOnlyList<MetalTextureBinding> Textures);
internal sealed record MetalShaderSources(
    MetalShaderStageSource Vertex, MetalShaderStageSource Fragment, MetalGeometryProgram Geometry,
    IReadOnlyList<string> Dependencies);

internal sealed class MetalShaderCompiler
{
    // Increment when the shader translation or its serialized reflection changes.
    private const string CacheVersion = "Metal-MSL22-30";
    private static readonly SemaphoreSlim DxcSlots = new(Math.Max(1, Environment.ProcessorCount - 1));
    private static readonly Regex PreprocessedDependencies = new(
        @"^[ \t]*#line[ \t]+\d+[ \t]+""(?<file>(?:[^""\\\r\n]|\\[^\r\n])+)""",
        RegexOptions.CultureInvariant | RegexOptions.Multiline);
    private static readonly Regex GeometryStageMacros = new(
        @"\b(?:(?:GTE_|LTE_)?(?:GS|VS)_\d\w*|__SHADER_TARGET_STAGE[^\s]*)",
        RegexOptions.CultureInvariant);
    private static readonly Regex AmbiguousUniformTypes = new(
        @"\b(?:bool\b|(?:matrix|vector)\s*<|(?:bool|int|uint|dword|half|float|double|min16float|min10float|min16int|min12int|min16uint)(?:1(?:x[1-4])?|[2-4]x1)\b)",
        RegexOptions.CultureInvariant);

    private static readonly Regex UniformDeclarations = new(
        @"^[ \t]*\#[^\r\n]* | //[^\r\n]* | /\*[\s\S]*?\*/ | ""(?:\\.|[^""\\])*""
        | \bnamespace\s+(?<namespace>[A-Za-z_]\w*)\s*\{
        | \bcbuffer\s+(?<buffer>[A-Za-z_]\w*)[^{]*\{
        | \b(?:(?<static>static)\s+|const\s+)*[A-Za-z_]\w*(?:::[A-Za-z_]\w*)*(?:\s*<[^;>{}()]*>)?\s+
          (?<color>[A-Za-z_]\w*)\s*(?<dimensions>\[[^;=]*\]\s*)?
          (?::\s*(?:packoffset|register)\s*\([^)]*\)\s*)?=\s*(?<initializer>[^;]+);
        | [(){}]",
        RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace | RegexOptions.Multiline);
    private static readonly Regex ColorProbeReturns = new(
        @"^define float @""\\01\?(?<name>HalflingColorProbe_\w+)@(?:\w+@)*@[^""\r\n]+""\(\)[^\r\n]*\{\r?\n[ \t]*ret float (?<value>[^\r\n]+)\r?\n\}",
        RegexOptions.CultureInvariant | RegexOptions.Multiline);

    private readonly record struct SourceUniform(string Buffer, string Name, int NameOffset);
    private readonly record struct ColorInitializer(SourceUniform Field, string Expression, string[] Namespaces, string Dimensions);

    private readonly string _gameDirectory;
    private readonly string _dxcPath;
    private readonly MetalShaderIncludes _includes;

    internal MetalShaderCompiler(string gameDirectory)
    {
        _gameDirectory = Path.GetFullPath(gameDirectory);
        _includes = new MetalShaderIncludes(_gameDirectory);
        string bundledDxc = Path.Combine(MacAssetPaths.RuntimeDirectory, "Helpers", "bin", "dxc");
        _dxcPath = File.Exists(bundledDxc) ? bundledDxc : "dxc";
    }

    internal MetalShaderSources CompileFile(
        string filePath, string vertexEntryPoint, string pixelEntryPoint, string geometryEntryPoint,
        IReadOnlyList<string> defines = null)
    {
        string fullPath = MacAssetPaths.ResolveShaderPath(Path.GetFullPath(filePath, _gameDirectory));
        return CompileAsync(fullPath, null, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint, defines)
            .GetAwaiter().GetResult();
    }

    internal MetalShaderSources CompileSource(
        byte[] source, string vertexEntryPoint, string pixelEntryPoint, string geometryEntryPoint,
        IReadOnlyList<string> defines = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        return CompileAsync(null, source, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint, defines)
            .GetAwaiter().GetResult();
    }

    internal List<AbsolutePath> GetSourceFiles(AbsolutePath mainFile, out bool canCache) =>
        _includes.GetSourceFiles(mainFile, out canCache);

    internal MetalShaderSources CompileCached(AbsolutePath path, byte[] source, string vertex, string fragment,
        string geometry, IShaderCache cache, IReadOnlyList<AbsolutePath> files)
    {
        bool hasInlineIncludes = source != null && MetalShaderIncludes.HasIncludes(Encoding.UTF8.GetString(source));
        string key = cache == null || hasInlineIncludes ? null : GetCacheKey(source, vertex, fragment, geometry, files);
        if (key != null && cache.TryGetCachedShader(files, key, out byte[] data))
        {
            try
            {
                MetalShaderSources resolved = JsonSerializer.Deserialize<MetalShaderSources>(data);
                if (resolved?.Vertex != null && resolved.Fragment != null && resolved.Dependencies != null)
                    return resolved;
            }
            catch (JsonException)
            {
                // A stale or partially written cache entry can be regenerated.
            }
            cache.DeleteCachedShader(files, key);
        }

        MetalShaderSources compiled = path == null
            ? CompileSource(source, vertex, fragment, geometry)
            : CompileFile(path, vertex, fragment, geometry);
        if (key != null && compiled.Dependencies.All(dependency => files?.Contains(new AbsolutePath(dependency)) == true) &&
            key == GetCacheKey(source, vertex, fragment, geometry, files))
            cache.PutCachedShader(files, key, JsonSerializer.SerializeToUtf8Bytes(compiled));
        return compiled;
    }

    private static string GetCacheKey(byte[] source, string vertex, string fragment, string geometry,
        IReadOnlyList<AbsolutePath> files)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        if (source != null)
            hash.AppendData(SHA256.HashData(source));
        foreach (var file in files ?? [])
        {
            if (!File.Exists(file))
                continue;
            using var stream = File.OpenRead(file);
            hash.AppendData(SHA256.HashData(stream));
        }
        return $"{CacheVersion}|{JsonSerializer.Serialize(new[] { vertex, fragment, geometry })}|{Convert.ToHexString(hash.GetHashAndReset())}";
    }

    private async Task<MetalShaderSources> CompileAsync(
        string filePath, byte[] source, string vertexEntryPoint, string pixelEntryPoint, string geometryEntryPoint,
        IReadOnlyList<string> defines)
    {
        string temporaryDirectory = Path.Combine(Path.GetTempPath(), "halfling-shader-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaryDirectory);
        try
        {
            if (source != null)
            {
                filePath = Path.Combine(temporaryDirectory, "shader.hlsl");
                File.WriteAllBytes(filePath, source);
            }

            bool isInline = source != null;
            string compilerInput = _includes.Prepare(filePath, temporaryDirectory, isInline, out string stagedRoot,
                out bool useNativePreprocessor);
            var geometryReady = new TaskCompletionSource<MetalGeometryProgram>(TaskCreationOptions.RunContinuationsAsynchronously);
            var vertexTask = CompileVertexStageAsync();
            var fragmentTask = CompileStageAsync(compilerInput, MetalShaderStage.Fragment, pixelEntryPoint,
                null, defines, temporaryDirectory, stagedRoot, isInline, useNativePreprocessor,
                geometryInput: geometryReady.Task, vertexStage: vertexTask);
            var stages = await Task.WhenAll(vertexTask, fragmentTask).ConfigureAwait(false);
            var (vertex, geometry, vertexDependencies) = stages[0];
            return new MetalShaderSources(vertex, stages[1].Source, geometry,
                vertexDependencies.Union(stages[1].Dependencies).ToArray());

            async Task<(MetalShaderStageSource Source, MetalGeometryProgram Geometry, string[] Dependencies)> CompileVertexStageAsync()
            {
                try
                {
                    return await CompileStageAsync(compilerInput, MetalShaderStage.Vertex, vertexEntryPoint,
                        geometryEntryPoint, defines, temporaryDirectory, stagedRoot, isInline, useNativePreprocessor,
                        geometryOutput: geometryReady).ConfigureAwait(false);
                }
                finally
                {
                    // Let the fragment worker finish even if vertex preprocessing fails.
                    geometryReady.TrySetResult(null);
                }
            }
        }
        finally
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    private sealed record CompiledStageLayout(string ExecutableSource, byte[] Spirv, MetalUniformBuffer[] Buffers);
    private static readonly IReadOnlyDictionary<string, string> EmptyNames = new Dictionary<string, string>();

    private async Task<(MetalShaderStageSource Source, MetalGeometryProgram Geometry, string[] Dependencies)> CompileStageAsync(
        string filePath, MetalShaderStage stage, string entryPoint, string geometryEntryPoint,
        IReadOnlyList<string> defines, string temporaryDirectory, string stagedRoot, bool isInline, bool useNativePreprocessor,
        Task<MetalGeometryProgram> geometryInput = null, TaskCompletionSource<MetalGeometryProgram> geometryOutput = null,
        Task<(MetalShaderStageSource Source, MetalGeometryProgram Geometry, string[] Dependencies)> vertexStage = null)
    {
        bool isVertex = stage == MetalShaderStage.Vertex;
        string profile = isVertex ? "vs_6_0" : "ps_6_0";
        string prefix = isVertex ? "VS" : "PS";
        string preprocessedPath = Path.Combine(temporaryDirectory, prefix + ".hlsl");
        var shaderArguments = ShaderArguments(profile, prefix, defines);

        string[] dependencies = await PreprocessAsync(filePath, entryPoint, shaderArguments, preprocessedPath,
            isInline, useNativePreprocessor).ConfigureAwait(false);
        string source = File.ReadAllText(preprocessedPath);
        string sourcePath = OriginalPath(Path.GetFullPath(filePath), stagedRoot);
        dependencies ??= ReadDependencies(source, sourcePath, stagedRoot).ToArray();

        string geometrySource = null;
        string preprocessedGeometry = Path.Combine(temporaryDirectory, "GS.hlsl");
        var geometryArguments = isVertex && !string.IsNullOrEmpty(geometryEntryPoint)
            ? ShaderArguments("gs_6_0", "GS", defines) : null;
        if (geometryArguments != null && (useNativePreprocessor ||
            dependencies.Prepend(sourcePath).Any(path => GeometryStageMacros.IsMatch(File.ReadAllText(path)))))
        {
            string[] geometryDependencies = await PreprocessAsync(filePath, geometryEntryPoint, geometryArguments,
                preprocessedGeometry, isInline, useNativePreprocessor).ConfigureAwait(false);
            geometrySource = File.ReadAllText(preprocessedGeometry);
            dependencies = dependencies.Union(geometryDependencies ?? ReadDependencies(geometrySource, sourcePath, stagedRoot)).ToArray();
            if (geometrySource == source || useNativePreprocessor &&
                WithoutVirtualIncludeMarkers(geometrySource) == WithoutVirtualIncludeMarkers(source))
                geometrySource = null;
        }

        CompiledStageLayout standaloneFirst;
        CompiledStageLayout standaloneGeometry = null;
        MetalGeometryBufferAliases geometryAliases = null;
        MetalGeometryProgram geometry = null;
        MetalGeometryProgram fragmentGeometry = null;
        bool separateGeometry = false;
        byte[] spirv;
        if (geometryArguments != null && MetalGeometryShader.FindDeclaration(geometrySource ?? source, geometryEntryPoint) is { } declaration)
        {
            string authoredGeometry = geometrySource ?? source;
            string flatGeometry = MetalGeometryShader.FlattenStreamOutput(authoredGeometry,
                geometrySource == null ? preprocessedPath : preprocessedGeometry, declaration);
            if (flatGeometry != authoredGeometry)
            {
                geometrySource = flatGeometry;
                preprocessedGeometry = Path.Combine(temporaryDirectory, "GS-flat.hlsl");
                File.WriteAllText(preprocessedGeometry, geometrySource);
                declaration = MetalGeometryShader.FindDeclaration(geometrySource, geometryEntryPoint);
            }
            Task<CompiledStageLayout> CompileGeometryLayoutAsync() => CompileUniformStageAsync(
                geometrySource == null ? preprocessedPath : preprocessedGeometry, geometrySource ?? source,
                geometryEntryPoint, geometryArguments, temporaryDirectory, "standalone-GS");
            if (!declaration.TryReadLiteralLimits(out int maximum, out int instances))
            {
                standaloneGeometry = await CompileGeometryLayoutAsync().ConfigureAwait(false);
                (maximum, instances) = ReadGeometryLimits(standaloneGeometry.Spirv);
            }
            var (reflectionEntry, wrapper) = MetalGeometryShader.VertexReflectionEntry(source, entryPoint, geometryEntryPoint,
                geometrySource, declaration, maximum, instances);
            var standalone = await Task.WhenAll(
                CompileUniformStageAsync(preprocessedPath, source, reflectionEntry, shaderArguments, temporaryDirectory, "standalone-VS", wrapper),
                standaloneGeometry == null ? CompileGeometryLayoutAsync() : Task.FromResult(standaloneGeometry)).ConfigureAwait(false);
            standaloneFirst = standalone[0];
            standaloneGeometry = standalone[1];

            string vertexSource = standaloneFirst.ExecutableSource;
            string separateGeometrySource = null;
            separateGeometry = geometrySource != null || standaloneGeometry.ExecutableSource != vertexSource;
            bool splitGlobals = separateGeometry && (HasGlobals(standaloneFirst) || HasGlobals(standaloneGeometry));
            if (separateGeometry)
            {
                var globals = standaloneGeometry.Buffers.FirstOrDefault(buffer => buffer.Name == MetalSpirvGlobals.PublicName);
                var geometryGlobalNames = globals.Uniforms?.Select(uniform => uniform.Name).ToHashSet(StringComparer.Ordinal) ?? [];
                (separateGeometrySource, geometryAliases) = MetalGeometryBufferAliases.Rewrite(vertexSource,
                    standaloneGeometry.ExecutableSource, geometrySource == null ? preprocessedPath : preprocessedGeometry, geometryGlobalNames);
                if (splitGlobals)
                {
                    // The split restores each executable stage's offsets after DXC combines its globals.
                    vertexSource = MetalGeometryBufferAliases.RemoveGlobalRegisters(vertexSource);
                    separateGeometrySource = MetalGeometryBufferAliases.RemoveGlobalRegisters(separateGeometrySource);
                }
            }
            declaration = MetalGeometryShader.FindDeclaration(separateGeometrySource ?? vertexSource, geometryEntryPoint);
            (string expandedSource, geometry) = MetalGeometryShader.Expand(vertexSource, preprocessedPath, entryPoint,
                geometryEntryPoint, separateGeometrySource, geometrySource == null ? preprocessedPath : preprocessedGeometry,
                declaration, maximum, instances);
            geometryOutput?.TrySetResult(geometry);
            string foldedPath = Path.Combine(temporaryDirectory, "metal-geometry.hlsl");
            File.WriteAllText(foldedPath, expandedSource);
            entryPoint = MetalGeometryShader.VertexEntry;
            spirv = await CompileSpirvAsync(foldedPath, entryPoint, shaderArguments,
                Path.Combine(temporaryDirectory, prefix + ".spv")).ConfigureAwait(false);
            if (splitGlobals)
                spirv = MetalSpirvGlobals.Split(spirv, standaloneFirst.Spirv, standaloneGeometry.Spirv, geometryAliases?.ImplicitMembers ?? EmptyNames);
        }
        else
        {
            if (geometryInput != null)
                fragmentGeometry = await geometryInput.ConfigureAwait(false);
            if (fragmentGeometry?.ExportsPrimitiveId == true || fragmentGeometry?.ExportsCullDistance == true)
            {
                preprocessedPath = Path.Combine(temporaryDirectory, "metal-fragment.hlsl");
                if (fragmentGeometry.ExportsPrimitiveId) source = MetalGeometryShader.RewritePrimitiveId(source);
                if (fragmentGeometry.ExportsCullDistance) source = MetalGeometryShader.RewriteCullDistance(source);
                File.WriteAllText(preprocessedPath, source);
            }
            standaloneFirst = await CompileUniformStageAsync(preprocessedPath, source, entryPoint, shaderArguments, temporaryDirectory, prefix).ConfigureAwait(false);
            spirv = standaloneFirst.Spirv;
            if (isVertex && MetalGeometryShader.HasCullDistance(spirv))
            {
                (string expandedSource, geometry) = MetalGeometryShader.ExpandCullVertex(standaloneFirst.ExecutableSource, preprocessedPath, entryPoint);
                string cullPath = Path.Combine(temporaryDirectory, "metal-cull-vertex.hlsl");
                File.WriteAllText(cullPath, expandedSource);
                entryPoint = MetalGeometryShader.VertexEntry;
                geometryOutput?.TrySetResult(geometry);
                spirv = await CompileSpirvAsync(cullPath, entryPoint, shaderArguments,
                    Path.Combine(temporaryDirectory, "cull-VS.spv")).ConfigureAwait(false);
            }
            geometryOutput?.TrySetResult(geometry);
        }

        var vertexOutputs = vertexStage == null ? null : (await vertexStage.ConfigureAwait(false)).Source.Outputs;
        var translated = SpirvToMetal.Translate(spirv, entryPoint, stage,
            combinedGeometry: geometry != null && !geometry.CullOrdinaryPrimitives,
            instancedVertexExpansion: geometry != null, vertexOutputs: vertexOutputs, sourcePath: sourcePath,
            relinkFragmentInputs: fragmentGeometry?.ExportsCullDistance == true);
        translated = translated with { UniformBuffers = AttachNativeBindings(translated.UniformBuffers,
            standaloneFirst.Buffers, standaloneGeometry?.Buffers, separateGeometry, geometryAliases) };
        return (translated, geometry, dependencies);
    }

    private static bool HasGlobals(CompiledStageLayout layout) => layout.Buffers.Any(buffer => buffer.Name == MetalSpirvGlobals.PublicName);

    private async Task<byte[]> CompileSpirvAsync(string filePath, string entryPoint, IReadOnlyList<string> shaderArguments,
        string spirvPath, bool dxLayout = false)
    {
        // Distinct Vulkan binding ranges prevent HLSL register classes from colliding.
        await RunDxcAsync(filePath, entryPoint, shaderArguments,
        [
            "-spirv", "-fspv-target-env=vulkan1.1", "-fspv-reflect", "-fvk-stage-io-order=decl",
            "-fvk-b-shift", "0", "0", "-fvk-t-shift", "32", "0", "-fvk-s-shift", "64", "0", "-fvk-u-shift", "96", "0", "-fvk-auto-shift-bindings",
            // The metadata-only module uses Direct3D packing and is never submitted to a Vulkan or Metal driver.
            .. (dxLayout ? new[] { "-fvk-use-dx-layout", "-Vd" } : Array.Empty<string>()),
            "-Fo", spirvPath,
        ], spirvPath).ConfigureAwait(false);
        return File.ReadAllBytes(spirvPath);
    }

    private async Task<CompiledStageLayout> CompileUniformStageAsync(string path, string source, string entryPoint,
        IReadOnlyList<string> arguments, string temporaryDirectory, string prefix, string entryWrapper = null)
    {
        if (entryWrapper != null)
        {
            path = Path.Combine(temporaryDirectory, prefix + "-entry-wrapper.hlsl");
            File.WriteAllText(path, source + entryWrapper);
        }
        string dxPath = Path.Combine(temporaryDirectory, prefix + "-dx.spv");
        string executableSource = source;
        byte[] logical = null;
        byte[] native;
        try
        {
            native = await CompileSpirvAsync(path, entryPoint, arguments, Path.Combine(temporaryDirectory, prefix + ".spv")).ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            executableSource = MetalGeometryBufferAliases.RemoveExplicitPacking(source);
            if (executableSource == source)
                throw;

            // Preserve authored offsets in the metadata module. Only the executable copy is repacked.
            logical = await CompileSpirvAsync(path, entryPoint, arguments, dxPath, dxLayout: true).ConfigureAwait(false);
            string legalizedPath = Path.Combine(temporaryDirectory, prefix + "-metal-layout.hlsl");
            File.WriteAllText(legalizedPath, executableSource + entryWrapper);
            native = await CompileSpirvAsync(legalizedPath, entryPoint, arguments,
                Path.Combine(temporaryDirectory, prefix + "-metal-layout.spv")).ConfigureAwait(false);
        }

        var buffers = SpirvToMetal.ReadUniformBuffers(native);
        if (buffers.Length == 0)
            return new CompiledStageLayout(executableSource, native, buffers);

        logical ??= await CompileSpirvAsync(path, entryPoint, arguments, dxPath, dxLayout: true).ConfigureAwait(false);
        var logicalModule = MetalSpirvUniformProjection.Read(logical);
        var nativeModule = MetalSpirvUniformProjection.Read(native);
        bool needsAuthoredTypes = AmbiguousUniformTypes.IsMatch(source) || buffers.Any(buffer =>
            buffer.Uniforms.Select(uniform => uniform.Name).Distinct(StringComparer.Ordinal).Count() != buffer.Uniforms.Count);
        var authored = needsAuthoredTypes ? MetalDxcPreprocessor.ReadUniformTypes(path, Encoding.UTF8.GetBytes(source)) : [];
        var reflectedVectors = buffers.SelectMany(buffer => buffer.Uniforms
                .Where(uniform => uniform.Kind == MetalUniformKind.Vector4).Select(uniform => (Buffer: buffer.Name, Name: uniform.Name)))
            .ToHashSet();
        var (colors, ambiguousColors) = ReadColorMarkers(source, reflectedVectors);
        await AddEvaluatedColorMarkersAsync(source, ambiguousColors, colors, temporaryDirectory, prefix).ConfigureAwait(false);
        var colorNames = colors.Select(field => (field.Buffer, field.Name)).ToHashSet();
        for (int index = 0; index < buffers.Length; index++)
        {
            var buffer = buffers[index];
            var (projection, logicalOffsets, loweredMatrices) = MetalSpirvUniformProjection.Match(
                logicalModule, nativeModule, buffer.Name, buffer.Name);
            var types = MatchAuthoredTypes(buffer, authored);
            var uniforms = new MetalUniform[buffer.Uniforms.Count];
            for (int member = 0; member < uniforms.Length; member++)
            {
                var uniform = buffer.Uniforms[member];
                var original = types[member];
                bool isColor = original is { } field
                    ? colors.Contains(new SourceUniform(buffer.Name, uniform.Name, field.DeclarationOffset))
                    : colorNames.Contains((buffer.Name, uniform.Name));
                var kind = ClassifyUniform(uniform.Kind, original?.Kind, loweredMatrices[member], isColor);
                uniforms[member] = uniform with
                {
                    Kind = kind,
                    LogicalOffset = logicalOffsets[member] == uniform.Offset ? null : logicalOffsets[member],
                };
            }
            if (projection.LogicalSize == buffer.Size && (projection.Ranges == null ||
                projection.Ranges.All(range => range.LogicalOffset == range.NativeOffset)))
                projection = null;
            buffers[index] = buffer with { Uniforms = uniforms, Projection = projection };
        }
        return new CompiledStageLayout(executableSource, native, buffers);
    }

    private static MetalDxcPreprocessor.AuthoredUniformType?[] MatchAuthoredTypes(MetalUniformBuffer buffer,
        IReadOnlyList<MetalDxcPreprocessor.AuthoredUniformType> authored)
    {
        var types = new MetalDxcPreprocessor.AuthoredUniformType?[buffer.Uniforms.Count];
        if (authored.Count == 0)
            return types;

        var fieldsByName = authored.Where(field => field.Buffer == buffer.Name).ToLookup(field => field.Name, StringComparer.Ordinal);
        var reflectedByName = Enumerable.Range(0, buffer.Uniforms.Count)
            .GroupBy(index => buffer.Uniforms[index].Name, StringComparer.Ordinal);
        foreach (var reflected in reflectedByName)
        {
            var fields = fieldsByName[reflected.Key].ToArray();
            if (fields.Length != reflected.Count())
            {
                if (reflected.Count() > 1)
                    throw new InvalidDataException($"Could not match source declarations for repeated member '{reflected.Key}' in '{buffer.Name}'.");
                continue;
            }
            // DXC emits buffer fields in declaration order, including repeated namespace leaf names.
            int ordinal = 0;
            foreach (int index in reflected)
                types[index] = fields[ordinal++];
        }
        return types;
    }

    private static MetalUniformKind ClassifyUniform(MetalUniformKind kind, MetalDxcPreprocessor.AuthoredUniformKind? authored,
        bool loweredMatrix, bool isColor)
    {
        if (loweredMatrix || (authored == MetalDxcPreprocessor.AuthoredUniformKind.Matrix && kind != MetalUniformKind.Matrix))
            return MetalUniformKind.Unsupported;
        if (authored == MetalDxcPreprocessor.AuthoredUniformKind.Vector &&
            kind is MetalUniformKind.Bool or MetalUniformKind.Int or MetalUniformKind.UInt or MetalUniformKind.Float)
            return MetalUniformKind.Unsupported;
        if (authored == MetalDxcPreprocessor.AuthoredUniformKind.Bool && kind == MetalUniformKind.UInt)
            return MetalUniformKind.Bool;
        return kind == MetalUniformKind.Vector4 && isColor ? MetalUniformKind.Color : kind;
    }

    private static List<MetalUniformBuffer> AttachNativeBindings(IReadOnlyList<MetalUniformBuffer> native,
        IReadOnlyList<MetalUniformBuffer> first, IReadOnlyList<MetalUniformBuffer> geometry, bool separateGeometry,
        MetalGeometryBufferAliases aliases)
    {
        var nativeFirst = new Dictionary<string, MetalUniformBuffer>(StringComparer.Ordinal);
        var nativeGeometry = new Dictionary<string, MetalUniformBuffer>(StringComparer.Ordinal);
        foreach (var buffer in native)
        {
            bool fromGeometry = buffer.Name == MetalSpirvGlobals.GeometryName || aliases?.IsGeometryBuffer(buffer.Name) == true;
            string name = buffer.Name == MetalSpirvGlobals.GeometryName ? MetalSpirvGlobals.PublicName :
                aliases?.PublicBufferName(buffer.Name) ?? buffer.Name;
            if (!(fromGeometry ? nativeGeometry : nativeFirst).TryAdd(name, buffer))
                throw new InvalidDataException($"Metal emitted duplicate uniform buffer '{name}' in one shader stage.");
        }
        var restored = new List<MetalUniformBuffer>(first.Count + (geometry?.Count ?? 0));
        foreach (var block in first)
            restored.Add(Attach(block, nativeFirst));
        foreach (var block in geometry ?? [])
            if (separateGeometry || !first.Any(existing => existing.Name == block.Name))
                restored.Add(Attach(block, separateGeometry ? nativeGeometry : nativeFirst));
        if (nativeFirst.Count != 0 || nativeGeometry.Count != 0)
            throw new InvalidDataException($"Metal emitted uniform buffer '{nativeFirst.Keys.Concat(nativeGeometry.Keys).First()}' without a standalone layout.");
        return restored;

        MetalUniformBuffer Attach(MetalUniformBuffer standalone, Dictionary<string, MetalUniformBuffer> bindings)
        {
            if (!bindings.Remove(standalone.Name, out var binding))
                return standalone;
            if (binding.Size != standalone.Size || binding.Uniforms.Count != standalone.Uniforms.Count)
                throw new InvalidDataException($"The Metal layout for '{standalone.Name}' differs from the standalone layout.");
            for (int index = 0; index < binding.Uniforms.Count; index++)
            {
                var member = binding.Uniforms[index];
                var original = standalone.Uniforms[index];
                if ((aliases?.PublicMemberName(member.Name) ?? member.Name) != original.Name ||
                    member.Offset != original.Offset || member.Size != original.Size ||
                    member.MatrixStride != original.MatrixStride || member.RowMajor != original.RowMajor)
                    throw new InvalidDataException($"The Metal layout for '{standalone.Name}.{original.Name}' differs from the standalone layout.");
            }
            return standalone with { Index = binding.Index, BindingOffset = binding.BindingOffset };
        }
    }

    private IEnumerable<string> ReadDependencies(string preprocessed, string sourcePath, string stagedRoot) =>
        PreprocessedDependencies.Matches(preprocessed)
            .Select(match => MetalDxcPreprocessor.DecodeLineDirectivePath(match.Groups["file"].Value))
            .Select(path => OriginalPath(Path.GetFullPath(path, _gameDirectory), stagedRoot))
            .Where(path => path != sourcePath && File.Exists(path)).Distinct();

    // Each native preprocessing call generates unique virtual filenames for macro includes.
    // These diagnostic lines do not require separate stage source when the actual code matches.
    private static string WithoutVirtualIncludeMarkers(string source) => PreprocessedDependencies.Replace(source,
        static marker => marker.Groups["file"].ValueSpan.StartsWith("/__halfling_dxc_", StringComparison.Ordinal)
            ? string.Empty : marker.Value);

    private static string OriginalPath(string path, string stagedRoot) =>
        stagedRoot != null && path.StartsWith(stagedRoot + "/", StringComparison.Ordinal) ? path[stagedRoot.Length..] : path;

    private async Task<string[]> PreprocessAsync(string filePath, string entryPoint, IReadOnlyList<string> shaderArguments,
        string outputPath, bool isInline, bool useNativePreprocessor)
    {
        if (!useNativePreprocessor)
        {
            await RunDxcAsync(filePath, entryPoint, shaderArguments, ["-P", "-Fi", outputPath], outputPath)
                .ConfigureAwait(false);
            return null;
        }

        await DxcSlots.WaitAsync().ConfigureAwait(false);
        try
        {
            var (source, dependencies) = await Task.Run(() =>
                _includes.Preprocess(filePath, isInline, entryPoint, shaderArguments)).ConfigureAwait(false);
            File.WriteAllText(outputPath, source);
            return dependencies;
        }
        finally
        {
            DxcSlots.Release();
        }
    }

    private static (int Maximum, int Instances) ReadGeometryLimits(ReadOnlySpan<byte> spirv)
    {
        const int word = sizeof(uint);
        const uint spirvMagic = 0x07230203;
        const uint executionMode = 16;
        const uint invocations = 0;
        const uint outputVertices = 26;
        if (spirv.Length < 5 * word || spirv.Length % word != 0 || BinaryPrimitives.ReadUInt32LittleEndian(spirv) != spirvMagic)
            throw new InvalidDataException("DXC returned an invalid geometry shader module.");

        int maximum = 0;
        int instances = 1;
        for (int offset = 5 * word; offset < spirv.Length;)
        {
            uint instruction = BinaryPrimitives.ReadUInt32LittleEndian(spirv[offset..]);
            int length = (int)(instruction >> 16) * word;
            if (length == 0 || length > spirv.Length - offset)
                throw new InvalidDataException("DXC returned an incomplete geometry shader instruction.");
            if ((instruction & 0xFFFF) == executionMode && length == 4 * word)
            {
                uint mode = BinaryPrimitives.ReadUInt32LittleEndian(spirv[(offset + 2 * word)..]);
                if (mode == outputVertices)
                    maximum = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(spirv[(offset + 3 * word)..]));
                else if (mode == invocations)
                    instances = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(spirv[(offset + 3 * word)..]));
            }
            offset += length;
        }
        return (maximum, instances);
    }

    private List<string> ShaderArguments(string profile, string prefix, IReadOnlyList<string> defines)
    {
        // Existing shaders select feature branches using the original D3D11 SM5.0 macros.
        var arguments = new List<string>
        {
            "-T", profile, "-HV", "2016", "-I", _gameDirectory,
            $"-D{prefix}_5_0", $"-DGTE_{prefix}_4_0_level_9_1", $"-DGTE_{prefix}_4_0_level_9_3",
            $"-DGTE_{prefix}_4_0", $"-DGTE_{prefix}_4_1", $"-DGTE_{prefix}_5_0", $"-DLTE_{prefix}_5_0",
        };
        if (defines != null)
        {
            foreach (string define in defines)
                arguments.Add("-D" + define);
        }
        return arguments;
    }

    // WDX identifies Color by the first float of the reflected vector's default value.
    private static (HashSet<SourceUniform> Colors, List<ColorInitializer> AmbiguousColors) ReadColorMarkers(
        string source, IReadOnlySet<(string Buffer, string Name)> reflectedVectors)
    {
        var colors = new HashSet<SourceUniform>();
        var ambiguousColors = new List<ColorInitializer>();
        if (reflectedVectors.Count == 0)
            return (colors, ambiguousColors);

        var scopes = new Stack<(string Namespace, string Buffer)>();
        int localBraces = 0;
        int parentheses = 0;
        string buffer = null;

        for (Match token = UniformDeclarations.Match(source); token.Success;)
        {
            if (token.Groups["color"].Success && (parentheses != 0 || localBraces != 0))
            {
                // A default argument can look like an initializer. Its closing delimiters still belong to the scope scanner.
                token = UniformDeclarations.Match(source, token.Index + 1);
                continue;
            }
            if (token.Groups["namespace"].Success)
            {
                scopes.Push((token.Groups["namespace"].Value, null));
            }
            else if (token.Groups["buffer"].Success)
            {
                buffer = token.Groups["buffer"].Value;
                scopes.Push((null, buffer));
            }
            else if (token.Groups["color"].Success)
            {
                var name = token.Groups["color"];
                string bufferName = buffer ?? MetalSpirvGlobals.PublicName;
                if (!token.Groups["static"].Success && reflectedVectors.Contains((bufferName, name.Value)))
                {
                    var field = new SourceUniform(bufferName, name.Value, Encoding.UTF8.GetByteCount(source.AsSpan(0, name.Index)));
                    Group initializer = token.Groups["initializer"];
                    float? firstComponent = ReadLiteralFirstComponent(initializer.ValueSpan);
                    if (firstComponent == 255f)
                        colors.Add(field);
                    else if (!firstComponent.HasValue)
                        ambiguousColors.Add(new ColorInitializer(field, initializer.Value,
                            scopes.Reverse().Where(scope => scope.Namespace != null).Select(scope => scope.Namespace).ToArray(),
                            token.Groups["dimensions"].Value));
                }
            }
            else
            {
                switch (token.Value)
                {
                    case "{":
                        scopes.Push(default);
                        localBraces++;
                        break;
                    case "}":
                        if (!scopes.TryPop(out var scope))
                            break;
                        if (scope.Buffer != null)
                            buffer = null;
                        else if (scope.Namespace == null)
                            localBraces--;
                        break;
                    case "(":
                        parentheses++;
                        break;
                    case ")":
                        parentheses--;
                        break;
                }
            }
            token = token.NextMatch();
        }
        return (colors, ambiguousColors);
    }

    private static float? ReadLiteralFirstComponent(ReadOnlySpan<char> initializer)
    {
        while (true)
        {
            initializer = initializer.Trim();
            if (ReadFloatLiteral(initializer) is float scalar)
                return scalar;

            char opening = '{';
            char closing = '}';
            if (initializer.StartsWith("float4", StringComparison.Ordinal))
            {
                initializer = initializer[6..].TrimStart();
                opening = '(';
                closing = ')';
            }
            if (initializer.Length < 3 || initializer[0] != opening || initializer[^1] != closing)
                return null;

            int depth = 0;
            int firstEnd = initializer.Length - 1;
            for (int i = 1; i < initializer.Length - 1; i++)
            {
                char token = initializer[i];
                if (token is '(' or '{')
                    depth++;
                else if (token is ')' or '}')
                {
                    if (--depth < 0)
                        return null;
                }
                else if (token == ',' && depth == 0 && firstEnd == initializer.Length - 1)
                    firstEnd = i;
            }
            if (depth != 0)
                return null;
            initializer = initializer[1..firstEnd];
        }
    }

    private static float? ReadFloatLiteral(ReadOnlySpan<char> value) =>
        float.TryParse(value.Trim().TrimEnd("fF"), NumberStyles.Float, CultureInfo.InvariantCulture, out float marker) &&
        float.IsFinite(marker) ? marker : null;

    private async Task AddEvaluatedColorMarkersAsync(string source, IReadOnlyList<ColorInitializer> initializers,
        HashSet<SourceUniform> colors, string temporaryDirectory, string stagePrefix)
    {
        if (initializers.Count == 0)
            return;

        // Normal DXIL and SPIR-V omit uniform defaults. Export small functions so DXC can fold
        // the original expressions in their original declaration context without changing the shader.
        string prefix = "HalflingColorProbe_" + Guid.NewGuid().ToString("N") + "_";
        var functions = new Dictionary<string, SourceUniform>(StringComparer.Ordinal);
        var probe = new StringBuilder(source).AppendLine();
        for (int index = 0; index < initializers.Count; index++)
        {
            var candidate = initializers[index];
            string functionName = prefix + index.ToString(CultureInfo.InvariantCulture);
            string valueName = functionName + "_value";
            functions.Add(functionName, candidate.Field);
            foreach (string name in candidate.Namespaces)
                probe.Append("namespace ").Append(name).AppendLine(" {");
            probe.Append("export float ").Append(functionName).AppendLine("() {");
            probe.Append("    const float4 ").Append(valueName).Append(candidate.Dimensions)
                .Append(" = ").Append(candidate.Expression).AppendLine(";");
            probe.Append("    return ").Append(valueName);
            int bracketDepth = 0;
            foreach (char token in candidate.Dimensions)
            {
                if (token == '[' && bracketDepth++ == 0)
                    probe.Append("[0]");
                else if (token == ']')
                    bracketDepth--;
            }
            probe.AppendLine(".x;").AppendLine("}");
            foreach (string _ in candidate.Namespaces)
                probe.AppendLine("}");
        }

        string probePath = Path.Combine(temporaryDirectory, stagePrefix + "-color-probe.hlsl");
        string objectPath = Path.Combine(temporaryDirectory, stagePrefix + "-color-probe.dxil");
        string listingPath = Path.Combine(temporaryDirectory, stagePrefix + "-color-probe.txt");
        try
        {
            File.WriteAllText(probePath, probe.ToString());
            await RunDxcAsync(probePath, null, ["-T", "lib_6_3", "-HV", "2016", "-O3"],
                ["-Fo", objectPath, "-Fc", listingPath], listingPath).ConfigureAwait(false);
            foreach (Match result in ColorProbeReturns.Matches(File.ReadAllText(listingPath)))
            {
                if (functions.TryGetValue(result.Groups["name"].Value, out var field) &&
                    ReadFloatLiteral(result.Groups["value"].ValueSpan) == 255f)
                    colors.Add(field);
            }
        }
        catch (Exception error) when (error is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            // The normal shader compiled successfully and can use Vector4 reflection if this probe is unavailable.
        }
    }

    private async Task RunDxcAsync(
        string filePath, string entryPoint, IReadOnlyList<string> shaderArguments,
        IReadOnlyList<string> modeArguments, string expectedOutput)
    {
        var startInfo = new ProcessStartInfo(_dxcPath)
        {
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            CreateNoWindow = true,
            WorkingDirectory = _gameDirectory,
        };
        // The Steam overlay belongs in the game process.
        startInfo.Environment.Remove("DYLD_INSERT_LIBRARIES");
        foreach (string argument in modeArguments)
            startInfo.ArgumentList.Add(argument);
        foreach (string argument in shaderArguments)
            startInfo.ArgumentList.Add(argument);
        if (entryPoint != null)
        {
            startInfo.ArgumentList.Add("-E");
            startInfo.ArgumentList.Add(entryPoint);
        }
        startInfo.ArgumentList.Add(filePath);

        await DxcSlots.WaitAsync().ConfigureAwait(false);
        try
        {
            using var process = new Process { StartInfo = startInfo };
            try
            {
                process.Start();
            }
            catch (Win32Exception ex)
            {
                throw new InvalidOperationException($"Could not start DXC at '{_dxcPath}'.", ex);
            }

            Task<string> stdout = process.StandardOutput.ReadToEndAsync();
            Task<string> stderr = process.StandardError.ReadToEndAsync();
            await Task.WhenAll(process.WaitForExitAsync(), stdout, stderr).ConfigureAwait(false);
            // DXC's -P can report a fatal preprocessing error with an exit code of zero.
            if (process.ExitCode != 0 || !File.Exists(expectedOutput))
            {
                throw new InvalidOperationException(
                    $"DXC failed for '{filePath}' ({entryPoint}):{Environment.NewLine}{stderr.Result}{stdout.Result}");
            }
        }
        finally
        {
            DxcSlots.Release();
        }
    }
}
