using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Halfling.Graphics.Mac;

internal static class SpirvToMetal
{
    private const string Library = "spirv-cross-c-shared";
    private const int MetalBackend = 3;
    private const int TakeOwnership = 1;
    private const int MslVersion = 0x08000000 | 17;
    private const int MslPlatform = 0x08000000 | 31;
    private const int MslDefaultPointSize = 0x08000000 | 93;
    private const uint MacOs = 1;
    private const uint Metal22 = 20200;
    private const int MaxConstantBufferArguments = 14;

    private static readonly Regex ConstantBufferParameter = new(
        @"(?<separator>^|,\s*)constant\s+(?<type>[A-Za-z_]\w*)\s*&\s*(?<name>[A-Za-z_]\w*)\s*\[\[buffer\((?<slot>\d+)\)\]\](?=\s*(?:,|$))",
        RegexOptions.CultureInvariant);

    private const int UniformBuffer = 1;
    private const int StageInput = 3;
    private const int StageOutput = 4;
    private const int SeparateImage = 10;
    private const int SeparateSampler = 11;
    private const int RowMajor = 4;
    private const int Location = 30;
    private const int Binding = 33;
    private const int DescriptorSet = 34;
    private const int HlslSemantic = 5635;
    private const uint Boolean = 2;
    private const uint Int32 = 7;
    private const uint UInt32 = 8;
    private const uint Float32 = 13;

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct Resource
    {
        internal readonly uint Id;
        internal readonly uint BaseTypeId;
        internal readonly uint TypeId;
        internal readonly IntPtr Name;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MslShaderInterfaceVariable
    {
        internal uint Location;
        internal uint Format;
        internal uint BuiltIn;
        internal uint VectorSize;
        internal uint Rate;
    }

    internal static MetalUniformBuffer[] ReadUniformBuffers(byte[] spirv)
    {
        Check(IntPtr.Zero, spvc_context_create(out IntPtr context));
        try
        {
            Check(context, spvc_context_parse_spirv(context, spirv, (nuint)(spirv.Length / sizeof(uint)), out IntPtr ir));
            Check(context, spvc_context_create_compiler(context, MetalBackend, ir, TakeOwnership, out IntPtr compiler));
            Check(context, spvc_compiler_create_shader_resources(compiler, out IntPtr resources));
            return GetResources(context, resources, UniformBuffer)
                .Select(buffer => ReadUniforms(context, compiler, buffer)).ToArray();
        }
        finally
        {
            spvc_context_destroy(context);
        }
    }

    internal static MetalShaderStageSource Translate(
        byte[] spirv, string requestedEntryPoint, MetalShaderStage stage, bool combinedGeometry,
        bool instancedVertexExpansion, IReadOnlyList<MetalVarying> vertexOutputs, string sourcePath, bool relinkFragmentInputs)
    {
        if (spirv.Length < 20 || spirv.Length % sizeof(uint) != 0)
            throw new ArgumentException("A SPIR-V module must contain complete 32-bit words.", nameof(spirv));

        Check(IntPtr.Zero, spvc_context_create(out IntPtr context));
        try
        {
            Check(context, spvc_context_parse_spirv(context, spirv, (nuint)(spirv.Length / sizeof(uint)), out IntPtr ir));
            Check(context, spvc_context_create_compiler(context, MetalBackend, ir, TakeOwnership, out IntPtr compiler));
            Check(context, spvc_compiler_create_compiler_options(compiler, out IntPtr options));
            Check(context, spvc_compiler_options_set_uint(options, MslVersion, Metal22));
            Check(context, spvc_compiler_options_set_uint(options, MslPlatform, MacOs));
            if (stage == MetalShaderStage.Vertex)
                Check(context, spvc_compiler_options_set_bool(options, MslDefaultPointSize, 1));
            Check(context, spvc_compiler_install_compiler_options(compiler, options));
            Check(context, spvc_compiler_create_shader_resources(compiler, out IntPtr resources));

            var inputs = ReadVaryings(context, compiler, resources, StageInput, relinkFragmentInputs ? vertexOutputs : null);
            var outputs = ReadVaryings(context, compiler, resources, StageOutput);
            if (vertexOutputs != null)
                MatchFragmentInputs(context, compiler, vertexOutputs, inputs, sourcePath);
            var uniforms = GetResources(context, resources, UniformBuffer)
                .Select(item => (item.Id, Buffer: ReadUniforms(context, compiler, item))).ToArray();
            var textureResources = GetResources(context, resources, SeparateImage)
                .Select(item => (item.Id, Name: ReadString(item.Name))).ToArray();
            var samplerResources = GetResources(context, resources, SeparateSampler)
                .Select(item => (item.Id, Name: ReadString(item.Name))).ToArray();
            if (combinedGeometry)
                SeparateFoldedBindings(compiler, uniforms.Select(item => item.Id)
                    .Concat(textureResources.Select(item => item.Id)).Concat(samplerResources.Select(item => item.Id)));

            // Metal resource indices are assigned when SPIRV-Cross emits the stage.
            Check(context, spvc_compiler_compile(compiler, out IntPtr source));
            var buffers = uniforms
                .Select(item => (Index: GetMetalIndex(compiler, item.Id), item.Buffer))
                .Where(item => item.Index.HasValue)
                .Select(item => item.Buffer with { Index = item.Index.Value }).ToArray();
            var samplers = samplerResources
                .Select(item => (Index: GetMetalIndex(compiler, item.Id), item.Name))
                .Where(item => item.Index.HasValue)
                .ToLookup(item => item.Name, item => item.Index.Value, StringComparer.Ordinal);
            var textureSlots = textureResources
                .Select(item => (Index: GetMetalIndex(compiler, item.Id), item.Name))
                .Where(item => item.Index.HasValue)
                .GroupBy(item => item.Name, item => item.Index.Value, StringComparer.Ordinal);
            var textures = new List<MetalTextureBinding>();
            foreach (var slots in textureSlots)
            {
                // Separately preprocessed VS and GS declarations can share the same
                // Halfling texture name while occupying different Metal resource slots.
                using var samplerSlots = samplers[slots.Key + "_SS"].GetEnumerator();
                foreach (int textureSlot in slots)
                {
                    int? samplerSlot = samplerSlots.MoveNext() ? samplerSlots.Current : null;
                    textures.Add(new MetalTextureBinding(slots.Key, textureSlot, samplerSlot));
                }
                while (samplerSlots.MoveNext())
                    textures.Add(new MetalTextureBinding(slots.Key, slots.First(), samplerSlots.Current));
            }

            int executionModel = stage == MetalShaderStage.Vertex ? 0 : 4;
            string entryPoint = ReadString(
                spvc_compiler_get_cleansed_entry_point_name(compiler, requestedEntryPoint, executionModel));
            string msl = ReadString(source);
            if (stage == MetalShaderStage.Vertex && !instancedVertexExpansion)
                msl = MetalDrawIds.RewriteVertexSource(msl, entryPoint);
            if (stage == MetalShaderStage.Vertex && (buffers.Length > MaxConstantBufferArguments ||
                buffers.Any(buffer => buffer.Index >= MetalPipeline.VertexBufferStart)))
                msl = PackVertexUniforms(msl, entryPoint, buffers);
            if (stage == MetalShaderStage.Vertex && MetalWideVertexInput.IsNeeded(inputs))
                msl = MetalWideVertexInput.RewriteVertexSource(msl, entryPoint, inputs, instancedVertexExpansion);
            return new MetalShaderStageSource(msl, entryPoint, inputs, outputs, buffers, textures);
        }
        finally
        {
            spvc_context_destroy(context);
        }
    }

    private static void SeparateFoldedBindings(IntPtr compiler, IEnumerable<uint> resourceIds)
    {
        // D3D assigns registers per stage. SPIRV-Cross treats coinciding set/binding
        // pairs in the folded stage as one resource, even when their IDs differ.
        var bindings = resourceIds.Distinct().ToLookup(id => (
            Set: spvc_compiler_get_decoration(compiler, id, DescriptorSet),
            Slot: spvc_compiler_get_decoration(compiler, id, Binding)));
        var occupied = bindings.Select(group => group.Key).ToHashSet();
        uint unused = 0;
        foreach (var group in bindings)
        {
            foreach (uint id in group.Skip(1))
            {
                while (!occupied.Add((group.Key.Set, unused)))
                    unused++;
                spvc_compiler_set_decoration(compiler, id, Binding, unused);
            }
        }
    }

    private static string PackVertexUniforms(string source, string entryPoint, MetalUniformBuffer[] buffers)
    {
        // A folded VS and GS can have 28 independent cbuffers before vertex streams are counted.
        // Keep the original struct types and alignment while binding the blocks as a single argument.
        int slot = buffers.Min(buffer => buffer.Index);
        var offsets = new Dictionary<int, int>(buffers.Length);
        int offset = 0;
        for (int index = 0; index < buffers.Length; index++)
        {
            var buffer = buffers[index];
            offsets.Add(buffer.Index, offset);
            buffers[index] = buffer with { Index = slot, BindingOffset = offset };
            offset = checked(offset + buffer.Size);
        }

        var entry = Regex.Match(source,
            @"^vertex\s+\w+\s+" + Regex.Escape(entryPoint) + @"\((?<arguments>[^\r\n]*)\)\s*\{",
            RegexOptions.CultureInvariant | RegexOptions.Multiline);
        if (!entry.Success)
            throw new InvalidOperationException($"Could not find the Metal vertex entry point '{entryPoint}' to pack its constant buffers.");

        string storage = "halfling_packed_uniform_bytes";
        while (source.Contains(storage, StringComparison.Ordinal))
            storage += "_";
        var aliases = new StringBuilder();
        var arguments = entry.Groups["arguments"];
        string rewritten = ConstantBufferParameter.Replace(arguments.Value, parameter =>
        {
            int originalSlot = int.Parse(parameter.Groups["slot"].Value, CultureInfo.InvariantCulture);
            if (!offsets.Remove(originalSlot, out int blockOffset))
                return parameter.Value;

            bool first = aliases.Length == 0;
            string type = parameter.Groups["type"].Value;
            string name = parameter.Groups["name"].Value;
            aliases.Append(CultureInfo.InvariantCulture,
                $"\n    constant {type}& {name} = *reinterpret_cast<constant {type}*>({storage} + {blockOffset});");
            return first ? FormattableString.Invariant($"{parameter.Groups["separator"].Value}constant uchar* {storage} [[buffer({slot})]]")
                : string.Empty;
        });
        if (offsets.Count != 0)
            throw new InvalidOperationException($"Could not pack every Metal vertex constant buffer in '{entryPoint}'.");

        int bodyStart = entry.Index + entry.Length;
        return source[..arguments.Index] + rewritten + source[(arguments.Index + arguments.Length)..bodyStart] +
            aliases + source[bodyStart..];
    }

    private static MetalVarying[] ReadVaryings(IntPtr context, IntPtr compiler, IntPtr resources, int category,
        IReadOnlyList<MetalVarying> linkedOutputs = null)
    {
        return GetResources(context, resources, category)
            .Select(item =>
            {
                string semantic = ReadString(spvc_compiler_get_decoration_string(compiler, item.Id, HlslSemantic));
                if (semantic.Length == 0)
                    throw new InvalidOperationException($"Shader stage interface '{ReadString(item.Name)}' lacks an HLSL semantic.");
                // HLSL interprets an omitted semantic index as zero and ignores case.
                semantic = semantic.ToUpperInvariant();
                if (!char.IsAsciiDigit(semantic[^1]))
                    semantic += '0';
                IntPtr type = spvc_compiler_get_type_handle(compiler, item.TypeId);
                bool isScalarOrVector = spvc_type_get_columns(type) == 1 && spvc_type_get_num_array_dimensions(type) == 0;
                int location = checked((int)spvc_compiler_get_decoration(compiler, item.Id, Location));
                uint scalar = spvc_type_get_basetype(type);
                if (linkedOutputs != null)
                {
                    // A fragment stage can omit some of the producer's cull distances. Link the lowered user varyings by semantic.
                    var match = linkedOutputs.FirstOrDefault(candidate => candidate.Semantic == semantic && candidate.ScalarType == scalar);
                    if (match.Semantic != null && location != match.Location)
                    {
                        location = match.Location;
                        spvc_compiler_set_decoration(compiler, item.Id, Location, checked((uint)location));
                    }
                }
                return new MetalVarying(semantic, location, checked((int)spvc_type_get_vector_size(type)), scalar, isScalarOrVector);
            })
            .OrderBy(varying => varying.Location).ToArray();
    }

    private static void MatchFragmentInputs(IntPtr context, IntPtr compiler, IReadOnlyList<MetalVarying> vertexOutputs,
        IReadOnlyList<MetalVarying> fragmentInputs, string sourcePath)
    {
        foreach (MetalVarying input in fragmentInputs)
        {
            MetalVarying output = vertexOutputs.FirstOrDefault(candidate =>
                candidate.Location == input.Location && candidate.Semantic == input.Semantic &&
                candidate.ScalarType == input.ScalarType);
            if (output.Semantic == null || output.Width < input.Width ||
                (output.Width != input.Width && !(input.IsScalarOrVector && output.IsScalarOrVector)))
            {
                throw new InvalidOperationException(
                    $"Shader '{sourcePath}' has no matching vertex output for fragment input {input.Semantic} at location {input.Location}.");
            }
            if (output.Width == input.Width)
                continue;

            // Direct3D links component lanes directly. Metal requires the same interface type,
            // so have SPIRV-Cross expose the full vector and extract the fragment shader's lanes.
            spvc_msl_shader_interface_var_init_2(out var varying);
            varying.Location = checked((uint)input.Location);
            varying.VectorSize = checked((uint)output.Width);
            Check(context, spvc_compiler_msl_add_shader_input_2(compiler, in varying));
        }
    }

    private static MetalUniformBuffer ReadUniforms(IntPtr context, IntPtr compiler, Resource resource)
    {
        string bufferName = ReadString(resource.Name);
        if (bufferName.StartsWith("type.", StringComparison.Ordinal))
            bufferName = bufferName[5..];

        IntPtr type = spvc_compiler_get_type_handle(compiler, resource.BaseTypeId);
        Check(context, spvc_compiler_get_declared_struct_size(compiler, type, out nuint bufferSize));
        var members = new MetalUniform[checked((int)spvc_type_get_num_member_types(type))];
        for (uint index = 0; index < members.Length; index++)
        {
            var memberType = spvc_compiler_get_type_handle(compiler, spvc_type_get_member_type(type, index));
            Check(context, spvc_compiler_type_struct_member_offset(compiler, type, index, out uint offset));
            Check(context, spvc_compiler_get_declared_struct_member_size(compiler, type, index, out nuint size));
            string name = ReadString(spvc_compiler_get_member_name(compiler, resource.BaseTypeId, index));
            MetalUniformKind kind = GetUniformKind(memberType);
            uint matrixStride = 0;
            bool rowMajor = false;
            if (kind == MetalUniformKind.Matrix)
            {
                Check(context, spvc_compiler_type_struct_member_matrix_stride(compiler, type, index, out matrixStride));
                rowMajor = spvc_compiler_has_member_decoration(compiler, resource.BaseTypeId, index, RowMajor) != 0;
            }
            members[index] = new MetalUniform(name, kind, checked((int)offset), checked((int)size),
                checked((int)matrixStride), rowMajor);
        }
        // Metal may read the final aggregate's alignment padding.
        int paddedSize = checked(((int)bufferSize + 15) & ~15);
        return new MetalUniformBuffer(bufferName, -1, paddedSize, members);
    }

    private static MetalUniformKind GetUniformKind(IntPtr type)
    {
        // A Direct3D setter writes the element type at the start of the variable. SPIRV-Cross
        // exposes that type's scalar and shape on arrays too, without changing their byte layout.
        uint scalar = spvc_type_get_basetype(type);
        uint rows = spvc_type_get_vector_size(type);
        uint columns = spvc_type_get_columns(type);
        return (scalar, rows, columns) switch
        {
            (Boolean, 1, 1) => MetalUniformKind.Bool,
            (UInt32, 1, 1) => MetalUniformKind.UInt,
            (Int32, 1, 1) => MetalUniformKind.Int,
            (Float32, 1, 1) => MetalUniformKind.Float,
            (Float32, 2, 1) => MetalUniformKind.Vector2,
            (Float32, 3, 1) => MetalUniformKind.Vector3,
            (Float32, 4, 1) => MetalUniformKind.Vector4,
            (Float32, 4, 4) => MetalUniformKind.Matrix,
            _ => MetalUniformKind.Unsupported,
        };
    }

    private static Resource[] GetResources(IntPtr context, IntPtr resources, int category)
    {
        Check(context, spvc_resources_get_resource_list_for_type(resources, category, out IntPtr pointer, out nuint count));
        int stride = Marshal.SizeOf<Resource>();
        var list = new Resource[checked((int)count)];
        for (int index = 0; index < list.Length; index++)
            list[index] = Marshal.PtrToStructure<Resource>(IntPtr.Add(pointer, checked(index * stride)));
        return list;
    }

    private static int? GetMetalIndex(IntPtr compiler, uint id)
    {
        uint index = spvc_compiler_msl_get_automatic_resource_binding(compiler, id);
        return index == uint.MaxValue ? null : checked((int)index);
    }

    private static string ReadString(IntPtr pointer) => Marshal.PtrToStringUTF8(pointer) ?? string.Empty;

    private static void Check(IntPtr context, int result)
    {
        if (result != 0)
        {
            string error = context != IntPtr.Zero ? ReadString(spvc_context_get_last_error_string(context)) : string.Empty;
            throw new InvalidOperationException($"SPIRV-Cross failed ({result}). {error}");
        }
    }

    [DllImport(Library)] private static extern int spvc_context_create(out IntPtr context);
    [DllImport(Library)] private static extern void spvc_context_destroy(IntPtr context);
    [DllImport(Library)] private static extern IntPtr spvc_context_get_last_error_string(IntPtr context);
    [DllImport(Library)] private static extern int spvc_context_parse_spirv(IntPtr context, [In] byte[] words, nuint wordCount, out IntPtr ir);
    [DllImport(Library)] private static extern int spvc_context_create_compiler(IntPtr context, int backend, IntPtr ir, int captureMode, out IntPtr compiler);
    [DllImport(Library)] private static extern int spvc_compiler_create_compiler_options(IntPtr compiler, out IntPtr options);
    [DllImport(Library)] private static extern int spvc_compiler_options_set_uint(IntPtr options, int option, uint value);
    [DllImport(Library)] private static extern int spvc_compiler_options_set_bool(IntPtr options, int option, byte value);
    [DllImport(Library)] private static extern int spvc_compiler_install_compiler_options(IntPtr compiler, IntPtr options);
    [DllImport(Library)] private static extern int spvc_compiler_create_shader_resources(IntPtr compiler, out IntPtr resources);
    [DllImport(Library)] private static extern int spvc_resources_get_resource_list_for_type(IntPtr resources, int category, out IntPtr entries, out nuint count);
    [DllImport(Library)] private static extern int spvc_compiler_compile(IntPtr compiler, out IntPtr source);
    [DllImport(Library)] private static extern uint spvc_compiler_get_decoration(IntPtr compiler, uint id, int decoration);
    [DllImport(Library)] private static extern void spvc_compiler_set_decoration(IntPtr compiler, uint id, int decoration, uint value);
    [DllImport(Library)] private static extern IntPtr spvc_compiler_get_decoration_string(IntPtr compiler, uint id, int decoration);
    [DllImport(Library)] private static extern byte spvc_compiler_has_member_decoration(IntPtr compiler, uint typeId, uint member, int decoration);
    [DllImport(Library)] private static extern IntPtr spvc_compiler_get_member_name(IntPtr compiler, uint typeId, uint member);
    [DllImport(Library)] private static extern IntPtr spvc_compiler_get_type_handle(IntPtr compiler, uint typeId);
    [DllImport(Library)] private static extern uint spvc_type_get_basetype(IntPtr type);
    [DllImport(Library)] private static extern uint spvc_type_get_columns(IntPtr type);
    [DllImport(Library)] private static extern uint spvc_type_get_vector_size(IntPtr type);
    [DllImport(Library)] private static extern uint spvc_type_get_num_array_dimensions(IntPtr type);
    [DllImport(Library)] private static extern uint spvc_type_get_num_member_types(IntPtr type);
    [DllImport(Library)] private static extern uint spvc_type_get_member_type(IntPtr type, uint member);
    [DllImport(Library)] private static extern int spvc_compiler_get_declared_struct_size(IntPtr compiler, IntPtr type, out nuint size);
    [DllImport(Library)] private static extern int spvc_compiler_get_declared_struct_member_size(IntPtr compiler, IntPtr type, uint member, out nuint size);
    [DllImport(Library)] private static extern int spvc_compiler_type_struct_member_offset(IntPtr compiler, IntPtr type, uint member, out uint offset);
    [DllImport(Library)] private static extern int spvc_compiler_type_struct_member_matrix_stride(IntPtr compiler, IntPtr type, uint member, out uint stride);
    [DllImport(Library)] private static extern uint spvc_compiler_msl_get_automatic_resource_binding(IntPtr compiler, uint id);
    [DllImport(Library)] private static extern void spvc_msl_shader_interface_var_init_2(out MslShaderInterfaceVariable source);
    [DllImport(Library)] private static extern int spvc_compiler_msl_add_shader_input_2(IntPtr compiler, in MslShaderInterfaceVariable input);
    [DllImport(Library)] private static extern IntPtr spvc_compiler_get_cleansed_entry_point_name(
        IntPtr compiler, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int executionModel);
}
