using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using VertexFormat = Halfling.Graphics.Mac.MetalPrimitiveLayout.VertexFormat;

namespace Halfling.Graphics.Mac;

// Direct3D supports 32 vertex attributes, and folding geometry replicates them for each input corner.
// Layouts that exceed Metal's 31 attributes fetch four-component values from a buffer instead.
internal sealed class MetalWideVertexInput
{
    private const int MaximumMetalAttributes = 31;
    private const int BytesPerAttribute = 4 * sizeof(uint);
    private const RegexOptions PatternOptions = RegexOptions.CultureInvariant | RegexOptions.Multiline;
    private static readonly Regex StageInputArgument = new(
        @"\b(?<type>\w+)\s+(?<name>\w+)\s+\[\[stage_in\]\]", PatternOptions);
    private static readonly Regex InstanceArgument = new(@"\buint\s+(?<name>\w+)\s+\[\[instance_id\]\]", PatternOptions);
    private static readonly Regex VertexArgument = new(@"\buint\s+(?<name>\w+)\s+\[\[vertex_id\]\]", PatternOptions);
    private static readonly Regex InputField = new(
        @"\b(?<type>(?:float|uint|int|half)[2-4]?)\s+(?<name>\w+)\s+\[\[attribute\((?<location>\d+)\)\]\];", PatternOptions);

    private enum Component { Float, Half, Word, Short, UShort, Char, UChar, Bgra }

    private readonly record struct Attribute(int Corner, int Stream, int Offset, int Stride, Component Kind, int Width);

    private readonly Attribute[] _attributes;
    private readonly int _corners;

    internal static bool IsNeeded(IReadOnlyList<MetalVarying> inputs) =>
        inputs.Any(input => input.Location >= MaximumMetalAttributes);

    internal static string RewriteVertexSource(string source, string entryPoint, IReadOnlyList<MetalVarying> inputs,
        bool foldedGeometry)
    {
        // This edits SPIRV-Cross output, whose flattened stage-in members are identified by attribute number.
        var entry = Regex.Match(source,
            @"^vertex\s+\w+\s+" + Regex.Escape(entryPoint) + @"\((?<arguments>[^\r\n]*)\)\s*\{", PatternOptions);
        var arguments = entry.Groups["arguments"];
        var stageInput = StageInputArgument.Match(arguments.Value);
        if (!stageInput.Success)
            throw new InvalidOperationException($"Could not find the stage-in argument of Metal vertex entry '{entryPoint}'.");
        string inputType = stageInput.Groups["type"].Value;
        string inputName = stageInput.Groups["name"].Value;
        var structure = Regex.Match(source, $@"^struct\s+{Regex.Escape(inputType)}\s*\{{(?<fields>[^}}]*)\}};", PatternOptions);
        if (!structure.Success)
            throw new InvalidOperationException($"Could not find input type '{inputType}' of Metal vertex entry '{entryPoint}'.");

        var indexArgument = (foldedGeometry ? InstanceArgument : VertexArgument).Match(arguments.Value);
        string prefix = "halfling_wide_vertex";
        while (source.Contains(prefix, StringComparison.Ordinal))
            prefix += "_";
        string vertexIndex = indexArgument.Success ? indexArgument.Groups["name"].Value : prefix + "_id";
        string buffer = prefix + "_values";
        string rewrittenArguments = arguments.Value.Remove(stageInput.Index, stageInput.Length).Insert(stageInput.Index,
            FormattableString.Invariant($"device const uint4* {buffer} [[buffer({MetalPipeline.VertexBufferStart})]]"));
        if (!indexArgument.Success)
            rewrittenArguments += $", uint {vertexIndex} [[{(foldedGeometry ? "instance_id" : "vertex_id")}]]";

        // The header in an indexed submission stores the first packed vertex. Use the absolute
        // native ID for lookup even when the translated HLSL body consumes an index relative to the draw.
        string baseAddress = foldedGeometry ? buffer : buffer + " + 1";
        string recordIndex = foldedGeometry ? vertexIndex : $"({vertexIndex} - {buffer}[0].x)";

        var offsets = new Dictionary<int, int>(inputs.Count);
        for (int index = 0; index < inputs.Count; index++)
            offsets.Add(inputs[index].Location, index);

        var setup = new StringBuilder();
        setup.AppendLine().AppendLine($"    {inputType} {inputName};");
        setup.Append(CultureInfo.InvariantCulture, $"    device const uint4* {prefix} = {baseAddress} + {recordIndex} * {inputs.Count};\n");
        var fields = structure.Groups["fields"];
        string rewrittenFields = InputField.Replace(fields.Value, field =>
        {
            int location = int.Parse(field.Groups["location"].Value, CultureInfo.InvariantCulture);
            if (!offsets.Remove(location, out int offset))
                throw new InvalidOperationException($"Unexpected Metal vertex attribute {location} in '{entryPoint}'.");

            string type = field.Groups["type"].Value;
            string member = field.Groups["name"].Value;
            string lanes = char.IsAsciiDigit(type[^1]) ? "xyzw"[..(type[^1] - '0')] : "x";
            string raw = FormattableString.Invariant($"{prefix}[{offset}].{lanes}");
            string value = type.StartsWith("half", StringComparison.Ordinal)
                ? $"{type}(as_type<{type.Replace("half", "float", StringComparison.Ordinal)}>({raw}))"
                : $"as_type<{type}>({raw})";
            setup.AppendLine($"    {inputName}.{member} = {value};");
            return $"{type} {member};";
        });
        if (offsets.Count != 0)
            throw new InvalidOperationException($"Could not match every reflected vertex attribute in '{entryPoint}'.");

        return source[..fields.Index] + rewrittenFields + source[(fields.Index + fields.Length)..arguments.Index] +
            rewrittenArguments + source[(arguments.Index + arguments.Length)..(entry.Index + entry.Length)] + setup +
            source[(entry.Index + entry.Length)..];
    }

    internal MetalWideVertexInput(IReadOnlyList<MetalVarying> inputs, ReadOnlySpan<MetalVertexStream> streams,
        MetalGeometryProgram geometry)
    {
        _corners = geometry?.InputVertices ?? 1;
        _attributes = new Attribute[inputs.Count];
        for (int i = 0; i < inputs.Count; i++)
        {
            ReadOnlySpan<char> semantic = inputs[i].Semantic.AsSpan();
            if (geometry != null && semantic.StartsWith(MetalGeometryShader.VertexIdSemantic, StringComparison.OrdinalIgnoreCase))
            {
                _attributes[i] = new Attribute(semantic[MetalGeometryShader.VertexIdSemantic.Length] - '0', -1, 0, 0, Component.Word, 1);
                continue;
            }

            int corner = 0;
            if (geometry != null && semantic.StartsWith(MetalGeometryShader.InputSemanticPrefix, StringComparison.OrdinalIgnoreCase))
            {
                int prefixLength = MetalGeometryShader.InputSemanticPrefix.Length;
                corner = semantic[prefixLength] - '0';
                semantic = semantic[(prefixLength + 2)..];
            }
            var (stream, field) = MetalPipeline.GetVertexField(streams, semantic);
            var (kind, width) = GetFormat(field.Format);
            _attributes[i] = new Attribute(corner, stream, field.Offset, streams[stream].Layout.VertexBytes, kind, width);
        }
    }

    internal int GetByteCount(int instanceCount) => checked(instanceCount * _attributes.Length * BytesPerAttribute);

    internal unsafe void Pack(nint destination, ReadOnlySpan<MetalVertexStream> streams,
        ReadOnlySpan<ushort> indices, int baseVertex, int count)
    {
        Span<nint> mappedStreams = stackalloc nint[streams.Length];
        MapStreams(streams, mappedStreams, baseVertex);
        var layout = streams[0].Layout;
        uint* output = (uint*)destination;
        for (int item = 0; item < count; item++)
        {
            int firstVertex = checked(item * layout.VerticesPerPrimitive);
            for (int first = 0; first < indices.Length; first += _corners)
            {
                foreach (Attribute attribute in _attributes)
                {
                    int vertex = checked(firstVertex + indices[first + attribute.Corner]);
                    PackVertexAttribute(output, mappedStreams, vertex, attribute);
                    output += 4;
                }
            }
        }
    }

    internal int GetIndexedByteCount(int vertexCount) => checked(BytesPerAttribute + GetByteCount(vertexCount));

    internal unsafe void PackIndexed(nint destination, ReadOnlySpan<MetalVertexStream> streams, int baseVertex, int vertexCount)
    {
        Span<nint> mappedStreams = stackalloc nint[streams.Length];
        MapStreams(streams, mappedStreams, baseVertex);
        uint* output = (uint*)destination;
        output[0] = (uint)baseVertex;
        output[1] = 0;
        output[2] = 0;
        output[3] = 0;
        output += 4;
        for (int vertex = 0; vertex < vertexCount; vertex++)
        {
            foreach (var attribute in _attributes)
            {
                PackVertexAttribute(output, mappedStreams, vertex, attribute);
                output += 4;
            }
        }
    }

    private static void MapStreams(ReadOnlySpan<MetalVertexStream> streams, Span<nint> mappedStreams, int baseVertex)
    {
        for (int i = 0; i < streams.Length; i++)
        {
            mappedStreams[i] = streams[i].GetDataAddress(baseVertex);
        }
    }

    private static unsafe void PackVertexAttribute(uint* output, ReadOnlySpan<nint> mappedStreams, int vertex, Attribute attribute)
    {
        if (attribute.Stream < 0)
        {
            output[0] = (uint)vertex;
            output[1] = 0;
            output[2] = 0;
            output[3] = 1;
            return;
        }

        nint data = mappedStreams[attribute.Stream] + checked(vertex * attribute.Stride + attribute.Offset);
        PackAttribute(output, (byte*)data, attribute.Kind, attribute.Width);
    }

    private static unsafe void PackAttribute(uint* output, byte* data, Component kind, int width)
    {
        // The input assembler extends missing components as (0, 0, 0, 1), using the source format's type.
        output[0] = 0;
        output[1] = 0;
        output[2] = 0;
        output[3] = kind is Component.Float or Component.Half or Component.Bgra ? BitConverter.SingleToUInt32Bits(1f) : 1u;
        for (int i = 0; i < width; i++)
        {
            output[i] = kind switch
            {
                Component.Float or Component.Word => Unsafe.ReadUnaligned<uint>(data + i * sizeof(uint)),
                Component.Half => BitConverter.SingleToUInt32Bits((float)Unsafe.ReadUnaligned<Half>(data + i * sizeof(ushort))),
                Component.Short => unchecked((uint)Unsafe.ReadUnaligned<short>(data + i * sizeof(short))),
                Component.UShort => Unsafe.ReadUnaligned<ushort>(data + i * sizeof(ushort)),
                Component.Char => unchecked((uint)(sbyte)data[i]),
                Component.UChar => data[i],
                Component.Bgra => BitConverter.SingleToUInt32Bits(data[i < 3 ? 2 - i : i] / 255f),
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };
        }
    }

    private static (Component Kind, int Width) GetFormat(VertexFormat format) => format switch
    {
        VertexFormat.Float => (Component.Float, 1),
        VertexFormat.Float2 => (Component.Float, 2),
        VertexFormat.Float3 => (Component.Float, 3),
        VertexFormat.Float4 => (Component.Float, 4),
        VertexFormat.Int or VertexFormat.UInt => (Component.Word, 1),
        VertexFormat.Int2 or VertexFormat.UInt2 => (Component.Word, 2),
        VertexFormat.Int3 or VertexFormat.UInt3 => (Component.Word, 3),
        VertexFormat.Int4 or VertexFormat.UInt4 => (Component.Word, 4),
        VertexFormat.Half => (Component.Half, 1),
        VertexFormat.Half2 => (Component.Half, 2),
        VertexFormat.Half4 => (Component.Half, 4),
        VertexFormat.Short => (Component.Short, 1),
        VertexFormat.Short2 => (Component.Short, 2),
        VertexFormat.Short4 => (Component.Short, 4),
        VertexFormat.UShort => (Component.UShort, 1),
        VertexFormat.UShort2 => (Component.UShort, 2),
        VertexFormat.UShort4 => (Component.UShort, 4),
        VertexFormat.Char => (Component.Char, 1),
        VertexFormat.Char2 => (Component.Char, 2),
        VertexFormat.Char4 => (Component.Char, 4),
        VertexFormat.UChar => (Component.UChar, 1),
        VertexFormat.UChar2 => (Component.UChar, 2),
        VertexFormat.UChar4 => (Component.UChar, 4),
        VertexFormat.UChar4NormalizedBgra => (Component.Bgra, 4),
        _ => throw new ArgumentOutOfRangeException(nameof(format)),
    };
}
