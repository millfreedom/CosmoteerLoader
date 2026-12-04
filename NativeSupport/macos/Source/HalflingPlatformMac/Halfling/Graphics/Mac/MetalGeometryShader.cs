using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Metal.NET;

namespace Halfling.Graphics.Mac;

internal sealed record MetalGeometryProgram(
    MTLPrimitiveType InputTopology, int InputVertices, MTLPrimitiveType OutputTopology, int OutputVertices,
    bool UsesVertexIds = false, bool ExportsPrimitiveId = false, bool CullOrdinaryPrimitives = false,
    bool ExportsCullDistance = false);

internal static partial class MetalGeometryShader
{
    internal const string VertexEntry = "halfling_metal_vertex";
    internal const string InputSemanticPrefix = "HALFLINGINPUT";
    internal const string VertexIdSemantic = "HALFLINGVERTEXID";
    private const string VertexNamespace = "HalflingMetalVertexStage";
    private const string GeometryNamespace = "HalflingMetalGeometryStage";
    private const RegexOptions PatternOptions = RegexOptions.CultureInvariant;
    private const string Identifier = @"[A-Za-z_]\w*";
    private static readonly Regex StructureField = new(
        $@"^\s*(?<modifiers>(?:{Identifier}\s+)*)(?<type>{InterfaceType})\s+(?<name>{Identifier})(?:\s*\[\s*(?<elements>[^;{{}}]+?)\s*\])?(?:\s*:\s*(?<semantic>{Identifier}))?\s*$",
        PatternOptions);
    private static readonly Regex StructureDeclarations = new("[^;]+", PatternOptions);
    private static readonly Regex PreprocessorLine = new(@"^[ \t]*#[^\r\n]*", PatternOptions | RegexOptions.Multiline);
    private static readonly Regex MatrixPacking = new(@"^[ \t]*#[ \t]*pragma\s+pack_matrix\s*\(\s*(?<mode>row_major|column_major)\s*\)",
        PatternOptions | RegexOptions.Multiline);
    private static readonly Regex MatrixType = new(@"^(?<scalar>bool|int|uint|half|float|double|min16float|min10float|min16int|min12int|min16uint)(?<rows>[1-4])x(?<columns>[1-4])$",
        PatternOptions);
    private static readonly Regex GenericMatrixType = new($@"^matrix\s*<\s*(?<scalar>{Identifier})\s*,\s*(?<rows>[1-4])\s*,\s*(?<columns>[1-4])\s*>$",
        PatternOptions);
    private static readonly Regex PrimitiveId = new(
        $@"\b(?:nointerpolation\s+)?(?<type>{Identifier})\s+(?<name>{Identifier})\s*:\s*SV_PrimitiveID0?\b",
        PatternOptions | RegexOptions.IgnoreCase);

    internal sealed record Declaration(int Index, int Length, string[] Parameters, string MaximumVertices, string Instances)
    {
        internal bool TryReadLiteralLimits(out int maximum, out int instances)
        {
            bool hasMaximum = int.TryParse(MaximumVertices, NumberStyles.None, CultureInfo.InvariantCulture, out maximum);
            instances = 1;
            return hasMaximum && (Instances == null ||
                int.TryParse(Instances, NumberStyles.None, CultureInfo.InvariantCulture, out instances));
        }
    }

    internal static Declaration FindDeclaration(string source, string entry, bool requireMaximum = true)
    {
        source = MaskDirectives(source);
        foreach (Match function in Regex.Matches(source, $@"\bvoid\s+{Regex.Escape(entry)}\s*\(", PatternOptions))
        {
            int parameterStart = function.Index + function.Length;
            int parameterEnd = FindDelimiter(source, parameterStart, '(', ')', direction: 1);
            int bodyStart = parameterEnd + 1;
            while (bodyStart < source.Length && char.IsWhiteSpace(source[bodyStart]))
                bodyStart++;
            if (parameterEnd < 0 || bodyStart >= source.Length || source[bodyStart] != '{')
                continue;

            int declarationStart = function.Index;
            string maximum = null;
            string instances = null;
            int attributeEnd = declarationStart - 1;
            while (attributeEnd >= 0)
            {
                if (char.IsWhiteSpace(source[attributeEnd]))
                {
                    attributeEnd--;
                    continue;
                }
                if (source[attributeEnd] != ']')
                    break;
                int attributeStart = FindDelimiter(source, attributeEnd - 1, '[', ']', direction: -1);
                if (attributeStart < 0)
                    break;
                Match attribute = Regex.Match(source[(attributeStart + 1)..attributeEnd],
                    @"^\s*(?<name>maxvertexcount|instance)\s*\((?<value>.*)\)\s*$", PatternOptions | RegexOptions.Singleline);
                if (!attribute.Success)
                    break;
                string value = attribute.Groups["value"].Value.Trim();
                if (attribute.Groups["name"].Value == "instance")
                    instances = value;
                else
                    maximum = value;
                declarationStart = attributeStart;
                attributeEnd = attributeStart - 1;
            }
            if (maximum == null)
            {
                if (requireMaximum)
                    throw Unsupported(entry, "the geometry entry must declare maxvertexcount");
                continue;
            }
            return new Declaration(declarationStart, bodyStart - declarationStart,
                SplitParameters(source[parameterStart..parameterEnd]), maximum, instances);
        }
        return null;
    }

    private static int FindDelimiter(string source, int start, char opening, char closing, int direction)
    {
        int depth = direction;
        for (int i = start; i >= 0 && i < source.Length; i += direction)
        {
            if (source[i] == opening)
                depth++;
            else if (source[i] == closing)
                depth--;
            if (depth == 0)
                return i;
        }
        return -1;
    }

    private static string[] SplitParameters(string parameters, bool parseTemplateTypes = true)
    {
        var result = new List<string>();
        int start = 0;
        int groups = 0;
        int angleBrackets = 0;
        bool scalarTemplate = false;
        for (int i = 0; i < parameters.Length; i++)
        {
            char token = parameters[i];
            if (token is '[' or '(')
                groups++;
            else if (token is ']' or ')')
                groups--;
            else if (parseTemplateTypes && groups == 0 && (token is '<' or '>'))
            {
                if (i + 1 < parameters.Length && parameters[i + 1] == token)
                    i++; // Shift operators in integral template arguments.
                else if (token == '<')
                {
                    if (angleBrackets == 0)
                        scalarTemplate = ScalarTemplateName.IsMatch(parameters.AsSpan(start, i - start));
                    // In a vector or matrix type, a subsequent '<' belongs to the dimension expression.
                    if (!scalarTemplate || angleBrackets == 0)
                        angleBrackets++;
                }
                else if (angleBrackets != 0)
                    angleBrackets--;
            }
            else if (token == ',' && groups == 0 && angleBrackets == 0)
            {
                result.Add(parameters[start..i].Trim());
                start = i + 1;
            }
        }
        result.Add(parameters[start..].Trim());
        return result.ToArray();
    }

    // Metal has no geometry stage. Invoke HLSL geometry over each instanced input primitive,
    // then emit its stream as a sequence of independent Metal primitives.
    internal static (string Source, MetalGeometryProgram Program) Expand(string source, string sourcePath, string vertexEntry,
        string geometryEntry, string separateGeometrySource, string geometryPath, Declaration declaration, int maximum, int instanceCount)
    {
        string geometrySource = separateGeometrySource ?? source;
        string geometryScope = separateGeometrySource == null ? "" : GeometryNamespace + "::";
        string vertexScope = separateGeometrySource == null ? "" : VertexNamespace + "::";
        if (maximum is < 1 or > 1024 || instanceCount is < 1 or > 32)
            throw Unsupported(geometryEntry, "geometry vertex and instance limits are out of range");
        string[] parameters = declaration.Parameters;
        var primitive = Array.FindIndex(parameters, value => Regex.IsMatch(value, @"^(?:in\s+)?(?:point|line|lineadj|triangle|triangleadj)\s", PatternOptions));
        var stream = Array.FindIndex(parameters, value => Regex.IsMatch(value, @"^inout\s+(?:Point|Line|Triangle)Stream\s*<", PatternOptions));
        if (primitive < 0 || stream < 0)
            throw Unsupported(geometryEntry, "one input primitive and one output stream are required");
        var input = Regex.Match(parameters[primitive],
            $@"^(?:in\s+)?(?<topology>point|line|triangle)\s+(?<type>{InterfaceType})\s+(?<name>{Identifier})\s*\[[\s\S]*\](?:\s*:\s*(?<semantic>{Identifier}))?$", PatternOptions);
        var output = Regex.Match(parameters[stream],
            $@"^inout\s+(?<stream>Point|Line|Triangle)Stream\s*<\s*(?<type>{TypePath})\s*>\s+(?<name>{Identifier})$", PatternOptions);
        if (!input.Success || !output.Success)
            throw Unsupported(geometryEntry, "point, line and triangle inputs and a typed output stream are supported");

        string inputType = input.Groups["type"].Value;
        string outputType = output.Groups["type"].Value;
        string streamName = output.Groups["name"].Value;
        var (inputTopology, inputVertices) = input.Groups["topology"].Value switch
        {
            "point" => (MTLPrimitiveType.Point, 1),
            "line" => (MTLPrimitiveType.Line, 2),
            _ => (MTLPrimitiveType.Triangle, 3),
        };
        string streamKind = output.Groups["stream"].Value;
        var (outputTopology, verticesPerEmission) = streamKind switch
        {
            "Point" => (MTLPrimitiveType.Point, 1),
            "Line" => (MTLPrimitiveType.Line, 2),
            _ => (MTLPrimitiveType.Triangle, 3),
        };

        var vertexFields = new InterfaceSource(source, sourcePath);
        var geometryFields = separateGeometrySource == null ? vertexFields : new InterfaceSource(geometrySource, geometryPath);
        inputType = geometryFields.ResolveType(inputType, declaration.Index);
        outputType = geometryFields.ResolveType(outputType, declaration.Index);
        SemanticField[] geometryOutputs = null;
        bool preferShipQuadVertex = false;

        // The stock ship-quad stages append four vertices unconditionally. Keep the
        // original strip in this hot path to avoid evaluating the geometry six times.
        if (separateGeometrySource == null && instanceCount == 1 && maximum == 4 && parameters.Length == 2 && inputVertices == 1 &&
            inputType == "VERT_GEOM_INPUT" && outputType == "GEOM_OUTPUT" && streamKind == "Triangle" &&
            TryExpandShipQuad(source, declaration, parameters, primitive, stream, streamName, vertexEntry, geometryEntry, out string fastSource))
        {
            if (PrimitiveId.IsMatch(source) || source.Contains(CullDistanceSemantic, StringComparison.OrdinalIgnoreCase))
                geometryOutputs = ReadSemantics(geometryFields, outputType);
            if (geometryOutputs?.Any(IsCullDistance) != true)
            {
                bool exportsStripPrimitiveId = geometryOutputs?.Any(IsPrimitiveId) == true;
                if (exportsStripPrimitiveId)
                    fastSource = RewritePrimitiveId(fastSource);
                return (RewriteCullDistance(fastSource), new MetalGeometryProgram(inputTopology, 1, MTLPrimitiveType.TriangleStrip, 4,
                    ExportsPrimitiveId: exportsStripPrimitiveId));
            }
            // Retain the stock entry overload when independent output triangles are needed for culling.
            preferShipQuadVertex = true;
        }

        var vertexSignature = ReadVertexSignature(vertexFields, vertexEntry, geometryEntry, preferShipQuadVertex);
        SemanticField[] geometryInputs = ReadFields(geometryFields, inputType, input.Groups["semantic"].Value, geometryEntry);
        geometryOutputs ??= ReadSemantics(geometryFields, outputType);
        string position = geometryOutputs
            .FirstOrDefault(field => SemanticKey(field.Semantic).Equals("SV_POSITION0", StringComparison.OrdinalIgnoreCase)).Name;
        if (position == null)
            throw Unsupported(geometryEntry, "the stream output must contain an SV_Position field");

        string[] arguments = new string[parameters.Length];
        arguments[primitive] = "halfling_vertices";
        arguments[stream] = "halfling_stream";
        parameters[primitive] = $"{input.Groups["type"].Value} {input.Groups["name"].Value}[{inputVertices}]";
        string streamType = InNamespace(TypeNamespace(outputType), "HalflingMetalStream");
        parameters[stream] = $"inout {AbsoluteType(streamType)} {streamName}";
        int verticesPerInstance = checked(maximum * verticesPerEmission);
        for (int i = 0; i < arguments.Length; i++)
        {
            if (arguments[i] != null)
                continue;
            var system = Regex.Match(parameters[i],
                @"^(?<declaration>.+?)\s*:\s*(?<semantic>SV_PrimitiveID|SV_GSInstanceID)0?$",
                PatternOptions | RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (!system.Success)
                throw Unsupported(geometryEntry, $"unrecognized input '{parameters[i]}'");
            // DXC already validated the standalone system input. Retain its type and parameter modifiers.
            parameters[i] = system.Groups["declaration"].Value;
            arguments[i] = system.Groups["semantic"].Value.Equals("SV_PrimitiveID", StringComparison.OrdinalIgnoreCase)
                ? "halfling_primitive" : $"halfling_vertex / {verticesPerInstance}";
        }

        string sourceWithStream = InsertStreamType(geometryFields, declaration, parameters, geometryEntry,
            streamKind, outputType, streamType, maximum);
        bool exportsPrimitiveId = geometryOutputs.Any(IsPrimitiveId);
        if (exportsPrimitiveId)
            sourceWithStream = RewritePrimitiveId(sourceWithStream);
        if (separateGeometrySource != null)
        {
            // Stage macros may select different definitions with the same names.
            // Keep each preprocessed stage in its own scope, then connect the signatures by semantic.
            // The vertex source may still contain the unused geometry entry. Its stage attribute is invalid in the wrapped vertex namespace.
            string vertexSource = RemoveGeometryEntry(source, geometryEntry);
            sourceWithStream = WrapStageNamespace(vertexSource, VertexNamespace) +
                "#pragma pack_matrix(column_major)\n" + WrapStageNamespace(sourceWithStream, GeometryNamespace);
        }
        var stage = new StringBuilder();
        var setup = new StringBuilder();
        AppendQualifiedVertexArguments(vertexSignature, vertexScope, stage);
        bool usesVertexIds = vertexSignature.Parameters.Any(parameter => parameter.Read && parameter.Fields.Any(IsVertexId));
        string packedArgument = "";
        if (vertexSignature.Parameters.Any(parameter => parameter.Read && parameter.Fields.Any(field => !IsInstanceId(field))))
        {
            stage.AppendLine("struct HalflingMetalInput {");
            packedArgument = "HalflingMetalInput packed, ";
        }
        for (int corner = 0; corner < inputVertices; corner++)
        {
            if (usesVertexIds)
                stage.AppendLine($"    uint id{corner} : {VertexIdSemantic}{corner};");
            AppendVertexInvocation(vertexSignature, geometryInputs, vertexScope, vertexEntry, geometryEntry, corner, stage, setup);
        }
        if (packedArgument.Length != 0)
            stage.AppendLine("};");
        // Reverse odd triangles while keeping the strip's leading vertex for flat interpolation.
        string selectVertex = verticesPerEmission == 3
            ? "if ((halfling_stream.relative[end] & 1) != 0 && corner != 0) corner = 3 - corner;"
            : string.Empty;
        string cullCondition = BuildCullCondition(geometryOutputs, verticesPerEmission,
            (field, corner) => ReadField($"halfling_stream.values[end - {verticesPerEmission - 1 - corner}]", field));
        string rejectPrimitive = cullCondition.Length == 0 ? "" : $"if ({cullCondition}) return absent;";
        string geometryInputType = QualifyType(geometryScope, inputType, geometryInputs);
        string geometryOutputType = geometryScope + outputType;
        stage.AppendLine($$"""
            {{geometryOutputType}} {{VertexEntry}}({{packedArgument}}uint halfling_vertex : SV_VertexID, uint halfling_primitive : SV_InstanceID)
            {
                {{geometryInputType}} halfling_vertices[{{inputVertices}}];
            {{setup}}
                {{geometryScope}}{{streamType}} halfling_stream;
                halfling_stream.count = 0;
                halfling_stream.start = 0;
                {{geometryScope}}{{geometryEntry}}({{string.Join(", ", arguments)}});
                uint slot = halfling_vertex % {{verticesPerInstance}};
                uint end = slot / {{verticesPerEmission}};
                uint corner = slot % {{verticesPerEmission}};
                {{geometryOutputType}} absent = ({{geometryOutputType}})0;
                absent.{{position}} = float4(2, 2, 2, 1);
                if (end < halfling_stream.count && halfling_stream.relative[end] >= {{verticesPerEmission - 1}})
                {
                    {{rejectPrimitive}}
                    {{selectVertex}}
                    return halfling_stream.values[end - {{verticesPerEmission - 1}} + corner];
                }
                return absent;
            }
            """);
        return (RewriteCullDistance(sourceWithStream + "\n" + stage), new MetalGeometryProgram(inputTopology, inputVertices,
            outputTopology, checked(verticesPerInstance * instanceCount), usesVertexIds, exportsPrimitiveId,
            ExportsCullDistance: cullCondition.Length != 0));
    }

    private static string MaskDirectives(string source) =>
        PreprocessorLine.Replace(source, static line => new string(' ', line.Length));

    private static string RemoveGeometryEntry(string source, string entry)
    {
        if (FindDeclaration(source, entry, requireMaximum: false) is not { } declaration)
            return source;

        string code = MaskDirectives(source);
        int bodyEnd = FindDelimiter(code, declaration.Index + declaration.Length + 1, '{', '}', direction: 1);
        if (bodyEnd < 0)
            throw Unsupported(entry, "cannot locate the end of the geometry entry in the vertex stage");
        // Keep source positions and line directives for diagnostics in the remaining vertex code.
        var vertex = new StringBuilder(source);
        for (int offset = declaration.Index; offset <= bodyEnd; offset++)
            if (!char.IsWhiteSpace(code[offset]))
                vertex[offset] = ' ';
        return vertex.ToString();
    }

    // The geometry stage can assign the ID. Forward it as a flat varying so Metal
    // does not substitute the index of the emulation's rasterized output primitive.
    internal static string RewritePrimitiveId(string source) => PrimitiveId.Replace(source,
        "nointerpolation ${type} ${name} : HALFLINGPRIMITIVEID0");

    private sealed record VertexParameter(string Type, SemanticField[] Fields, bool Read, bool Write, string Interpolation);
    private sealed record VertexSignature(string ReturnType, SemanticField[] ReturnFields, VertexParameter[] Parameters);

    private sealed class InterfaceSource(string text, string path)
    {
        private IReadOnlyDictionary<int, int> _arrayLengths;
        private Dictionary<(int Offset, string Dimensions), string[]> _templateDimensions;
        private MatchCollection _matrixPacking;
        private string _masked;
        private InterfaceTypeNames _names;
        internal string Text { get; } = text;
        internal string Code => _masked ??= MaskInterfaceTrivia(Text);
        private InterfaceTypeNames Names => _names ??= new InterfaceTypeNames(Code, EvaluateTemplateDimensions);
        internal Match Structure(string type) => Names.Structure(type);
        internal string ResolveType(string type, int useOffset = 0) => Names.Resolve(type, useOffset);

        internal bool IsRowMajor(int offset, string modifiers)
        {
            if (modifiers.Contains("row_major", StringComparison.Ordinal)) return true;
            if (modifiers.Contains("column_major", StringComparison.Ordinal)) return false;

            _matrixPacking ??= MatrixPacking.Matches(Text);
            bool rowMajor = false;
            foreach (Match packing in _matrixPacking)
            {
                if (packing.Index >= offset) break;
                rowMajor = packing.Groups["mode"].Value == "row_major";
            }
            return rowMajor;
        }

        internal int ArrayLength(string expression, int declarationOffset, string fieldName)
        {
            // A leading zero can indicate non-decimal HLSL literal syntax.
            if ((expression.Length < 2 || expression[0] != '0') &&
                int.TryParse(expression, NumberStyles.None, CultureInfo.InvariantCulture, out int length))
                return length;

            _arrayLengths ??= MetalDxcPreprocessor.ReadFieldArrayLengths(path, Text);
            if (!_arrayLengths.TryGetValue(declarationOffset, out length))
                throw new InvalidOperationException($"Metal could not resolve shader interface array '{fieldName}' of length '{expression}'.");
            return length;
        }

        private string[] EvaluateTemplateDimensions(int offset, bool insideStructure, string[] expressions)
        {
            _templateDimensions ??= new();
            var key = (offset, string.Join(", ", expressions));
            if (_templateDimensions.TryGetValue(key, out string[] dimensions))
                return dimensions;

            // DXC reports evaluated array extents but retains template expressions in type spellings.
            // Insert temporary fields at the declaration so names also resolve inside a struct or namespace.
            string prefix = "HalflingTemplateExtent";
            while (Text.Contains(prefix, StringComparison.Ordinal)) prefix += "_";
            var probe = new StringBuilder("\n");
            if (!insideStructure)
                probe.AppendLine($"struct {prefix} {{");
            int[] fieldOffsets = new int[expressions.Length];
            for (int i = 0; i < expressions.Length; i++)
            {
                probe.Append("float ");
                fieldOffsets[i] = offset + probe.Length;
                probe.AppendLine($"{prefix}{i}[{expressions[i]}];");
            }
            if (!insideStructure)
                probe.AppendLine("};");

            var lengths = MetalDxcPreprocessor.ReadFieldArrayLengths(path, Text.Insert(offset, probe.ToString()));
            dimensions = new string[expressions.Length];
            for (int i = 0; i < dimensions.Length; i++)
            {
                if (!lengths.TryGetValue(fieldOffsets[i], out int length) || length is < 1 or > 4)
                    throw new InvalidOperationException($"Metal could not resolve shader template dimension '{expressions[i]}'.");
                dimensions[i] = length.ToString(CultureInfo.InvariantCulture);
            }
            _templateDimensions.Add(key, dimensions);
            return dimensions;
        }
    }

    internal static (string Entry, string Wrapper) VertexReflectionEntry(string source, string entry, string geometry,
        string separateGeometrySource, Declaration geometryDeclaration, int maximum, int instances)
    {
        MatchCollection overloads = FindVertexDeclarations(source, entry);
        if (overloads.Count < 2)
            return (entry, null);

        Match selected = overloads[0];
        string[] parameters = geometryDeclaration.Parameters;
        if (separateGeometrySource == null && maximum == 4 && instances == 1 && parameters.Length == 2)
        {
            int primitive = Array.FindIndex(parameters, value => Regex.IsMatch(value,
                $@"^(?:in\s+)?point\s+VERT_GEOM_INPUT\s+{Identifier}\s*\[", PatternOptions));
            int stream = Array.FindIndex(parameters, value => Regex.IsMatch(value,
                $@"^inout\s+TriangleStream\s*<\s*GEOM_OUTPUT\s*>\s+(?<name>{Identifier})$", PatternOptions));
            if (primitive >= 0 && stream >= 0 && TryExpandShipQuad(source, geometryDeclaration, parameters, primitive, stream,
                    parameters[stream].Split((char[])null, StringSplitOptions.RemoveEmptyEntries)[^1], entry, geometry, out _))
            {
                // Use the same argument type as the stock geometry fold. HLSL then resolves the overload itself.
                return Wrap("VERT_GEOM_INPUT", "VERT_GEOM_INPUT input", "", "input");
            }
        }

        string arguments = selected.Groups["args"].Value;
        var argumentNames = SplitParameters(arguments).Where(argument => argument.Length != 0)
            .Select(argument =>
            {
                var parameter = ReadVertexParameter(argument);
                if (!parameter.Success)
                    throw Unsupported(geometry, $"unrecognized vertex parameter '{argument}'");
                return parameter.Groups["name"].Value;
            });
        return Wrap(selected.Groups["major"].Value + selected.Groups["type"].Value,
            arguments, selected.Groups["semantic"].Value, string.Join(", ", argumentNames));

        (string Entry, string Wrapper) Wrap(string type, string args, string semantic, string invocation)
        {
            string wrapper = "halfling_metal_vertex_layout";
            while (source.Contains(wrapper, StringComparison.Ordinal))
                wrapper += "_";
            string returnSemantic = semantic.Length == 0 ? "" : " : " + semantic;
            string keyword = type == "void" ? "" : "return ";
            return (wrapper, $"\n{type} {wrapper}({args}){returnSemantic} {{ {keyword}{entry}({invocation}); }}\n");
        }
    }

    private static MatchCollection FindVertexDeclarations(string source, string entry) => Regex.Matches(MaskInterfaceTrivia(source),
        $@"(?<![\w:])(?<major>(?:row_major|column_major)\s+)?(?<type>{InterfaceType})\s+{Regex.Escape(entry)}\s*\((?<args>(?:[^()]|\((?<paren>)|\)(?<-paren>))*)(?(paren)(?!))\)\s*(?::\s*(?<semantic>{Identifier}))?\s*\{{",
        PatternOptions);

    private static Match ReadVertexParameter(string argument) => Regex.Match(argument,
        $@"^(?:(?:(?<mode>in|out|inout)|(?<qualifiers>const|linear|centroid|nointerpolation|noperspective|sample|precise)|(?<major>row_major|column_major))\s+)*(?<type>{InterfaceType})\s+(?<name>{Identifier})(?:\s*:\s*(?<semantic>{Identifier}))?$",
        PatternOptions);

    private static VertexSignature ReadVertexSignature(InterfaceSource source, string entry, string geometry,
        bool preferShipQuadVertex = false)
    {
        var matches = FindVertexDeclarations(source.Text, entry);
        if (matches.Count == 0)
            throw Unsupported(geometry, $"cannot locate vertex entry '{entry}'");
        var declaration = preferShipQuadVertex ? matches.Cast<Match>().First(IsShipQuadVertex) : matches[0];
        string returnType = source.ResolveType(declaration.Groups["type"].Value, declaration.Index);
        SemanticField[] returnFields = returnType == "void" ? [] :
            ReadFields(source, returnType, declaration.Groups["semantic"].Value, geometry,
                source.IsRowMajor(declaration.Index, declaration.Groups["major"].Value));
        var parameters = new List<VertexParameter>();
        foreach (string argument in SplitParameters(declaration.Groups["args"].Value).Where(argument => argument.Length != 0))
        {
            var parameter = ReadVertexParameter(argument);
            if (!parameter.Success)
                throw Unsupported(geometry, $"unrecognized vertex parameter '{argument}'");
            string parameterType = source.ResolveType(parameter.Groups["type"].Value, declaration.Index);
            string mode = parameter.Groups["mode"].Value;
            string qualifiers = string.Join(" ", parameter.Groups["qualifiers"].Captures.Select(capture => capture.Value));
            parameters.Add(new VertexParameter(parameterType,
                ReadFields(source, parameterType, parameter.Groups["semantic"].Value, geometry,
                    source.IsRowMajor(declaration.Index, parameter.Groups["major"].Value)),
                mode != "out", mode is "out" or "inout", InterpolationModifiers(qualifiers)));
        }
        return new VertexSignature(returnType, returnFields, parameters.ToArray());
    }

    private static SemanticField[] ReadFields(InterfaceSource source, string type, string semantic, string geometry, bool rowMajor = false)
    {
        SemanticField[] fields = ReadSemantics(source, type, semantic, rowMajor);
        return fields.Length == 0
            ? throw Unsupported(geometry, $"type '{type}' must declare semantic fields")
            : fields;
    }

    private static void AppendVertexInvocation(VertexSignature signature, SemanticField[] geometryInputs, string scope,
        string entry, string geometry, int corner, StringBuilder stage, StringBuilder setup)
    {
        var outputs = AppendVertexCall(signature, scope, entry, geometry, corner, stage, setup);
        foreach (var field in geometryInputs)
        {
            if (!outputs.TryGetValue(SemanticKey(field.Semantic), out string value))
                throw Unsupported(geometry, $"vertex entry '{entry}' does not produce '{field.Semantic}'");
            AssignField(setup, $"halfling_vertices[{corner}]", field, value);
        }
    }

    private static Dictionary<string, string> AppendVertexCall(VertexSignature signature, string scope, string entry,
        string geometry, int corner, StringBuilder stage, StringBuilder setup)
    {
        string[] arguments = new string[signature.Parameters.Length];
        var outputs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (signature.Parameters.Any(parameter => parameter.Interpolation.Length != 0))
            setup.AppendLine($"    HalflingMetalQualifiedArguments halfling_qualified{corner};");
        for (int i = 0; i < arguments.Length; i++)
        {
            VertexParameter parameter = signature.Parameters[i];
            string name = arguments[i] = VertexArgumentValue(parameter, corner, i);
            if (parameter.Interpolation.Length == 0)
                setup.AppendLine($"    {QualifyType(scope, parameter.Type, parameter.Fields)} {name};");
            for (int fieldIndex = 0; fieldIndex < parameter.Fields.Length; fieldIndex++)
            {
                SemanticField field = parameter.Fields[fieldIndex];
                if (parameter.Write)
                    AddOutput(outputs, field.Semantic, ReadField(name, field), geometry);
                if (!parameter.Read)
                    continue;
                if (IsVertexId(field))
                    AssignField(setup, name, field, $"packed.id{corner}");
                else if (IsInstanceId(field))
                    AssignField(setup, name, field, "0");
                else
                {
                    if (field.Semantic.StartsWith("SV_", StringComparison.OrdinalIgnoreCase))
                        throw Unsupported(geometry, $"system value '{field.Semantic}' in the vertex input is unsupported");
                    string member = $"corner{corner}_{i}_{fieldIndex}";
                    stage.AppendLine($"    {field.Type} {member} : {InputSemanticPrefix}{corner}_{field.Semantic};");
                    AssignField(setup, name, field, $"packed.{member}");
                }
            }
        }

        string invocation = $"{scope}{entry}({string.Join(", ", arguments)})";
        if (signature.ReturnType == "void")
            setup.AppendLine($"    {invocation};");
        else
        {
            string result = $"halfling_result{corner}";
            setup.AppendLine($"    {QualifyType(scope, signature.ReturnType, signature.ReturnFields)} {result} = {invocation};");
            foreach (var field in signature.ReturnFields)
                AddOutput(outputs, field.Semantic, ReadField(result, field), geometry);
        }

        return outputs;
    }

    private static void AppendQualifiedVertexArguments(VertexSignature signature, string scope, StringBuilder stage)
    {
        if (!signature.Parameters.Any(parameter => parameter.Interpolation.Length != 0)) return;

        // DXC requires matching interpolation on a function argument, and accepts the qualifier on struct members.
        stage.AppendLine("struct HalflingMetalQualifiedArguments {");
        for (int index = 0; index < signature.Parameters.Length; index++)
        {
            VertexParameter parameter = signature.Parameters[index];
            if (parameter.Interpolation.Length != 0)
                stage.AppendLine($"    {parameter.Interpolation} {QualifyType(scope, parameter.Type, parameter.Fields)} value{index};");
        }
        stage.AppendLine("};");
    }

    private static string VertexArgumentValue(VertexParameter parameter, int corner, int index) =>
        parameter.Interpolation.Length == 0 ? $"halfling_arg{corner}_{index}" : $"halfling_qualified{corner}.value{index}";

    private static string QualifyType(string scope, string type, SemanticField[] fields) =>
        fields[0].Name.Length == 0 || fields[0].Name[0] == '[' ? type : scope + type;

    private static string FieldReference(string local, SemanticField field) =>
        field.Name.Length == 0 || field.Name[0] == '[' ? local + field.Name : $"{local}.{field.Name}";

    private static string ReadField(string local, SemanticField field)
    {
        string reference = FieldReference(local, field);
        if (field.MatrixColumn < 0)
            return reference;

        string lanes = string.Join(", ", Enumerable.Range(0, field.VectorWidth)
            .Select(row => $"{reference}[{row}][{field.MatrixColumn}]"));
        return $"{field.Type}({lanes})";
    }

    private static void AssignField(StringBuilder code, string local, SemanticField field, string value)
    {
        string destination = FieldReference(local, field);
        if (field.MatrixColumn < 0)
        {
            code.AppendLine($"    {destination} = {value};");
            return;
        }
        // In HLSL the first matrix subscript is a row, regardless of signature packing.
        for (int row = 0; row < field.VectorWidth; row++)
        {
            string component = field.VectorWidth > 1 ? $"({value})[{row}]" : value;
            code.AppendLine($"    {destination}[{row}][{field.MatrixColumn}] = {component};");
        }
    }

    private static string SemanticKey(string semantic) => char.IsAsciiDigit(semantic[^1]) ? semantic : semantic + '0';
    private static bool IsVertexId(SemanticField field) =>
        SemanticKey(field.Semantic).Equals("SV_VertexID0", StringComparison.OrdinalIgnoreCase);
    private static bool IsInstanceId(SemanticField field) =>
        SemanticKey(field.Semantic).Equals("SV_InstanceID0", StringComparison.OrdinalIgnoreCase);
    private static bool IsPrimitiveId(SemanticField field) =>
        SemanticKey(field.Semantic).Equals("SV_PrimitiveID0", StringComparison.OrdinalIgnoreCase);

    private static void AddOutput(Dictionary<string, string> outputs, string semantic, string expression, string geometry)
    {
        if (!outputs.TryAdd(SemanticKey(semantic), expression))
            throw Unsupported(geometry, $"vertex output '{semantic}' is declared more than once");
    }

    private static string InsertStreamType(InterfaceSource source, Declaration header, string[] parameters, string entry,
        string streamKind, string outputType, string streamType, int maximum)
    {
        int insert = EndOfStructure(source, outputType);
        string localOutput = LocalTypeName(outputType);
        string streamDefinition = $$"""

            struct HalflingMetalStream
            {
                {{localOutput}} values[{{maximum}}];
                uint relative[{{maximum}}];
                uint count;
                uint start;
                void Append({{localOutput}} value)
                {
                    if (count >= {{maximum}}) return;
                    values[count] = value;
                    relative[count] = count - start;
                    ++count;
                }
                void RestartStrip() { start = count; }
            };
            """;
        var edits = new List<(int Index, int Length, string Text)>
        {
            (header.Index, header.Length, $"void {entry}({string.Join(", ", parameters)})\n"),
            (insert, 0, streamDefinition),
        };
        foreach (Match stream in StreamParameter.Matches(source.Code))
        {
            if (stream.Index >= header.Index && stream.Index < header.Index + header.Length ||
                !IsStreamType(source, stream, streamKind, outputType)) continue;
            edits.Add((stream.Index, stream.Groups["name"].Index - stream.Index, AbsoluteType(streamType) + " "));
        }
        return ApplyStreamEdits(source.Text, edits);
    }

    private static bool TryExpandShipQuad(string source, Declaration header, string[] originalParameters, int primitive, int stream,
        string streamName, string vertexEntry, string geometryEntry, out string expanded)
    {
        expanded = null;
        int bodyStart = header.Index + header.Length;
        string code = MaskInterfaceTrivia(source);
        int bodyEnd = FindDelimiter(code, bodyStart + 1, '{', '}', direction: 1);
        if (bodyEnd < 0)
            return false;
        bodyEnd++;
        string bodyCode = code[bodyStart..bodyEnd];
        string streamReference = $@"\b{Regex.Escape(streamName)}\b";
        var appends = Regex.Matches(bodyCode, $@"{streamReference}\s*\.\s*Append\(v\)\s*;", PatternOptions);
        var restarts = Regex.Matches(bodyCode, $@"{streamReference}\s*\.\s*RestartStrip\(\)\s*;", PatternOptions);
        // The fixed array replacing the stream can serve only the direct calls rewritten below.
        if (appends.Count != 4 || restarts.Count != 1 || restarts[0].Index < appends[^1].Index ||
            Regex.Matches(bodyCode, streamReference, PatternOptions).Count != appends.Count + restarts.Count ||
            Regex.IsMatch(bodyCode, @"\b(?:if|for|while|switch|return)\b", PatternOptions))
            return false;

        // The fast entry invokes the original vertex stage with just this input struct.
        if (!FindVertexDeclarations(source, vertexEntry).Cast<Match>().Any(IsShipQuadVertex))
            return false;

        string input = Regex.Replace(originalParameters[primitive], @"^(?:in\s+)?point\s+", string.Empty, PatternOptions);
        string[] parameters = (string[])originalParameters.Clone();
        parameters[primitive] = input;
        parameters[stream] = $"out GEOM_OUTPUT {streamName}[4]";
        var edits = new List<(int Index, int Length, string Text)>
        {
            (1, 0, " uint halfling_emitted = 0;"),
            (restarts[0].Index, restarts[0].Length, string.Empty),
        };
        foreach (Match append in appends)
            edits.Add((append.Index, append.Length, $"{streamName}[halfling_emitted++] = v;"));
        string body = ApplyStreamEdits(source[bodyStart..bodyEnd], edits);
        expanded = source[..header.Index] + $"void {geometryEntry}({string.Join(", ", parameters)}) " + body +
            source[bodyEnd..] + $$"""

            GEOM_OUTPUT {{VertexEntry}}(VERT_GEOM_INPUT input, uint corner : SV_VertexID)
            {
                VERT_GEOM_INPUT points[1] = { {{vertexEntry}}(input) };
                GEOM_OUTPUT corners[4];
                {{geometryEntry}}(points, corners);
                return corners[corner];
            }
            """;
        return true;
    }

    private static bool IsShipQuadVertex(Match declaration)
    {
        if (declaration.Groups["type"].Value != "VERT_GEOM_INPUT" || declaration.Groups["semantic"].Success)
            return false;
        Match parameter = ReadVertexParameter(declaration.Groups["args"].Value.Trim());
        return parameter.Success && parameter.Groups["type"].Value == "VERT_GEOM_INPUT" &&
            (parameter.Groups["mode"].Value is "" or "in") && !parameter.Groups["semantic"].Success;
    }

    private readonly record struct SemanticField(string Type, string Name, string Semantic, int MatrixColumn = -1,
        int VectorWidth = 0, string Interpolation = "");

    private sealed class SemanticSequence
    {
        private readonly string _original;
        private readonly string _baseName;
        private int _index;
        private bool _first = true;

        internal SemanticSequence(string semantic)
        {
            _original = semantic;
            int indexStart = semantic.Length;
            while (indexStart > 0 && char.IsAsciiDigit(semantic[indexStart - 1]))
                indexStart--;
            _baseName = semantic[..indexStart];
            _index = indexStart == semantic.Length ? 0 : int.Parse(semantic.AsSpan(indexStart), CultureInfo.InvariantCulture);
        }

        internal string Take()
        {
            string semantic = _first ? _original : _baseName + _index.ToString(CultureInfo.InvariantCulture);
            _first = false;
            _index++;
            return semantic;
        }
    }

    private static SemanticField[] ReadSemantics(InterfaceSource source, string type, string semantic = "", bool rootRowMajor = false)
    {
        var fields = new List<SemanticField>();
        var ancestors = new HashSet<string>(StringComparer.Ordinal);
        ReadType(source.ResolveType(type), "", semantic.Length == 0 ? null : new SemanticSequence(semantic), rootRowMajor, "");
        return fields.ToArray();

        void ReadType(string fieldType, string name, SemanticSequence sequence, bool rowMajor, string interpolation)
        {
            var structure = source.Structure(fieldType);
            if (!structure.Success)
            {
                if (sequence != null)
                    AddLeaf(fieldType, name, sequence, rowMajor, interpolation);
                return;
            }
            if (!ancestors.Add(fieldType))
                throw new InvalidOperationException($"Metal cannot translate recursive shader interface struct '{fieldType}'.");

            string prefix = name.Length == 0 ? "" : name + ".";
            Group declarations = structure.Groups["fields"];
            string body = MaskDirectives(declarations.Value);
            foreach (Match declaration in StructureDeclarations.Matches(body))
            {
                var field = StructureField.Match(declaration.Value);
                if (!field.Success)
                    continue;
                Group fieldName = field.Groups["name"];
                string memberName = prefix + fieldName.Value;
                string ownSemantic = field.Groups["semantic"].Value;
                int declarationOffset = declarations.Index + declaration.Index;
                int offset = declarationOffset + fieldName.Index;
                string memberType = source.ResolveType(field.Groups["type"].Value, declarationOffset);
                string modifiers = field.Groups["modifiers"].Value;
                bool memberRowMajor = source.IsRowMajor(offset, modifiers);
                string memberInterpolation = interpolation.Length == 0 ? InterpolationModifiers(modifiers) : interpolation;
                // An outer semantic overrides declarations on contained fields and counts their leaves in order.
                SemanticSequence memberSequence = sequence ?? (ownSemantic.Length == 0 ? null : new SemanticSequence(ownSemantic));
                if (field.Groups["elements"].Success)
                {
                    if (memberSequence == null)
                        throw new InvalidOperationException($"Metal requires explicit semantics on shader interface array '{memberName}'.");
                    int size = source.ArrayLength(field.Groups["elements"].Value.Trim(), offset, memberName);
                    // The binder can consume up to 32 shader interface attributes.
                    if (size is < 1 or > 32)
                        throw new InvalidOperationException($"Metal cannot translate shader interface array '{memberName}' of length {size}.");
                    for (int i = 0; i < size; i++)
                        ReadType(memberType, $"{memberName}[{i}]", memberSequence, memberRowMajor, memberInterpolation);
                }
                else
                    ReadType(memberType, memberName, memberSequence, memberRowMajor, memberInterpolation);
            }
            ancestors.Remove(fieldType);
        }

        void AddLeaf(string leafType, string name, SemanticSequence sequence, bool rowMajor, string interpolation)
        {
            Match matrix = MatrixType.Match(leafType);
            if (!matrix.Success) matrix = GenericMatrixType.Match(leafType);
            if (!matrix.Success)
            {
                fields.Add(new SemanticField(leafType, name, sequence.Take(), Interpolation: interpolation));
                return;
            }

            int rows = matrix.Groups["rows"].Value[0] - '0';
            int columns = matrix.Groups["columns"].Value[0] - '0';
            int width = rowMajor ? columns : rows;
            string vector = matrix.Groups["scalar"].Value + (width == 1 ? "" : width.ToString(CultureInfo.InvariantCulture));
            if (rowMajor)
            {
                for (int row = 0; row < rows; row++)
                    fields.Add(new SemanticField(vector, $"{name}[{row}]", sequence.Take(), Interpolation: interpolation));
            }
            else
            {
                for (int column = 0; column < columns; column++)
                    fields.Add(new SemanticField(vector, name, sequence.Take(), column, width, interpolation));
            }
        }
    }

    private static InvalidOperationException Unsupported(string entry, string reason) =>
        new($"Metal cannot translate geometry shader '{entry}': {reason}.");
}
