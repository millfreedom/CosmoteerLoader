using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Metal.NET;

namespace Halfling.Graphics.Mac;

internal static partial class MetalGeometryShader
{
    internal static bool HasCullDistance(ReadOnlySpan<byte> spirv)
    {
        const uint spirvMagic = 0x07230203;
        const uint opCapability = 17;
        const uint cullDistance = 33;
        if (spirv.Length < 20 || BinaryPrimitives.ReadUInt32LittleEndian(spirv) != spirvMagic)
            throw new ArgumentException("A SPIR-V module must contain a valid header.", nameof(spirv));

        for (int offset = 20; offset + 8 <= spirv.Length; offset += 8)
        {
            uint instruction = BinaryPrimitives.ReadUInt32LittleEndian(spirv[offset..]);
            if (instruction != ((2u << 16) | opCapability)) break;
            if (BinaryPrimitives.ReadUInt32LittleEndian(spirv[(offset + 4)..]) == cullDistance) return true;
        }
        return false;
    }

    internal static (string Source, MetalGeometryProgram Program) ExpandCullVertex(string source, string path, string entry)
    {
        const int packedCorners = 3;
        var interfaceSource = new InterfaceSource(source, path);
        VertexSignature signature = ReadVertexSignature(interfaceSource, entry, entry);
        Match declaration = FindVertexDeclarations(source, entry)[0];
        string[] authoredArguments = SplitParameters(declaration.Groups["args"].Value).Where(value => value.Length != 0).ToArray();
        bool usesVertexIds = signature.Parameters.Any(parameter => parameter.Read && parameter.Fields.Any(IsVertexId));
        bool hasInput = signature.Parameters.Any(parameter => parameter.Read && parameter.Fields.Any(field => !IsInstanceId(field)));

        var stage = new StringBuilder();
        var setup = new StringBuilder();
        var cornerOutputs = new Dictionary<string, string>[packedCorners];
        AppendQualifiedVertexArguments(signature, "", stage);
        if (hasInput) stage.AppendLine("struct HalflingMetalCullInput {");
        for (int corner = 0; corner < packedCorners; corner++)
        {
            if (usesVertexIds) stage.AppendLine($"    uint id{corner} : {VertexIdSemantic}{corner};");
            cornerOutputs[corner] = AppendVertexCall(signature, "", entry, entry, corner, stage, setup);
        }
        if (hasInput) stage.AppendLine("};");

        var parameters = new List<string>();
        if (hasInput) parameters.Add("HalflingMetalCullInput packed");
        parameters.Add("uint halfling_vertex : SV_VertexID");
        parameters.Add("uint halfling_primitive : SV_InstanceID");
        parameters.Add("out nointerpolation uint halfling_primitive_output : HALFLINGPRIMITIVEID0");

        // Keep the authored output declarations so interpolation modifiers and system values survive the wrapper.
        var fields = new List<SemanticField>(signature.ReturnFields);
        string position = FindPosition(signature.ReturnFields, "halfling_result");
        for (int index = 0; index < signature.Parameters.Length; index++)
        {
            VertexParameter parameter = signature.Parameters[index];
            if (!parameter.Write) continue;

            string argument = authoredArguments[index];
            Match declared = ReadVertexParameter(argument);
            string name = declared.Groups["name"].Value;
            Group mode = declared.Groups["mode"];
            parameters.Add(mode.Value == "inout" ? argument[..mode.Index] + "out" + argument[(mode.Index + mode.Length)..] : argument);
            fields.AddRange(parameter.Fields);
            position ??= FindPosition(parameter.Fields, name);
            string values = string.Join(", ", Enumerable.Range(0, packedCorners).Select(corner => VertexArgumentValue(parameter, corner, index)));
            setup.AppendLine($"    {parameter.Type} halfling_out{index}[{packedCorners}] = {{ {values} }};");
            setup.AppendLine($"    {name} = halfling_out{index}[halfling_vertex];");
        }

        string returnSuffix = "";
        string returnValue = "";
        if (signature.ReturnType != "void")
        {
            string semantic = declaration.Groups["semantic"].Value;
            if (semantic.Length != 0) returnSuffix = " : " + semantic;
            string values = string.Join(", ", Enumerable.Range(0, packedCorners).Select(corner => $"halfling_result{corner}"));
            setup.AppendLine($"    {signature.ReturnType} halfling_results[{packedCorners}] = {{ {values} }};");
            setup.AppendLine($"    {signature.ReturnType} halfling_result = halfling_results[halfling_vertex];");
            returnValue = "return halfling_result;";
        }

        string condition = BuildCullCondition(fields, packedCorners,
            (field, corner) => cornerOutputs[corner][SemanticKey(field.Semantic)]);
        if (position == null || condition.Length == 0)
            throw Unsupported(entry, "the vertex signature must expose both SV_Position and SV_CullDistance");

        string returnType = declaration.Groups["major"].Value + declaration.Groups["type"].Value;
        stage.AppendLine($$"""
            {{returnType}} {{VertexEntry}}({{string.Join(", ", parameters)}}){{returnSuffix}}
            {
            {{setup}}
                halfling_primitive_output = halfling_primitive;
                if ({{condition}}) {{position}} = float4(2, 2, 2, 1);
                {{returnValue}}
            }
            """);
        return (RewriteCullDistance(source + "\n" + stage),
            new MetalGeometryProgram(MTLPrimitiveType.Triangle, packedCorners, MTLPrimitiveType.Triangle, packedCorners,
                UsesVertexIds: usesVertexIds, ExportsPrimitiveId: true, ExportsCullDistance: true, CullOrdinaryPrimitives: true));

        static string FindPosition(SemanticField[] outgoing, string name)
        {
            var position = outgoing.FirstOrDefault(field => SemanticKey(field.Semantic).Equals("SV_POSITION0", StringComparison.OrdinalIgnoreCase));
            return position.Semantic == null ? null : FieldReference(name, position);
        }
    }
}
