using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Halfling.Graphics.Mac;

internal static partial class MetalGeometryShader
{
    private static readonly Regex StreamParameter = new(
        $@"\b(?<stream>Point|Line|Triangle)Stream\s*<\s*(?<type>{TypePath})\s*>\s+(?<name>{Identifier})\b", PatternOptions);
    private static readonly Regex StreamAppend = new(@"\G\s*\.\s*Append\s*\(", PatternOptions);
    private static readonly Regex InterpolationQualifier = new(
        @"\b(?:linear|centroid|nointerpolation|noperspective|sample|precise)\b", PatternOptions);

    private static string InterpolationModifiers(string modifiers) =>
        string.Join(" ", InterpolationQualifier.Matches(modifiers).Select(match => match.Value));

    // DXC's SPIR-V geometry stream writer cannot emit nested output structures. Expose the
    // same semantic leaves through a flat stream before compiling the standalone geometry stage.
    internal static string FlattenStreamOutput(string source, string sourcePath, Declaration declaration)
    {
        Match entryStream = declaration.Parameters.Select(parameter => StreamParameter.Match(parameter)).FirstOrDefault(match => match.Success);
        if (entryStream == null)
            return source;

        var interfaceSource = new InterfaceSource(source, sourcePath);
        string authoredType = interfaceSource.ResolveType(entryStream.Groups["type"].Value, declaration.Index);
        SemanticField[] fields = ReadSemantics(interfaceSource, authoredType);
        if (!fields.Any(field => field.Name.Contains('.')))
            return source;

        string prefix = "HalflingStreamOutput";
        while (source.Contains(prefix, StringComparison.Ordinal))
            prefix += "_";
        string convert = prefix + "Convert";
        string streamNamespace = TypeNamespace(authoredType);
        string flatType = AbsoluteType(InNamespace(streamNamespace, prefix));
        string conversion = AbsoluteType(InNamespace(streamNamespace, convert));
        string streamKind = entryStream.Groups["stream"].Value;
        string code = interfaceSource.Code;
        int insert = EndOfStructure(interfaceSource, authoredType);

        byte[] utf8 = Encoding.UTF8.GetBytes(source);
        var parameters = new Dictionary<int, string>();
        var edits = new List<(int Index, int Length, string Text)> { (insert, 0, ConversionSource()) };
        foreach (Match stream in StreamParameter.Matches(code))
        {
            Group type = stream.Groups["type"];
            if (!IsStreamType(interfaceSource, stream, streamKind, authoredType)) continue;
            Group name = stream.Groups["name"];
            parameters.Add(Encoding.UTF8.GetByteCount(source.AsSpan(0, name.Index)), name.Value);
            edits.Add((type.Index, type.Length, flatType));
        }

        var (_, references) = MetalDxcPreprocessor.ReadBufferSymbols(sourcePath, utf8);
        foreach (var reference in references.Distinct())
        {
            if (!parameters.TryGetValue(reference.DeclarationOffset, out string receiver))
                continue;
            int start = Encoding.UTF8.GetCharCount(utf8.AsSpan(0, reference.Offset));
            if (!code.AsSpan(start).StartsWith(receiver, StringComparison.Ordinal))
                throw new InvalidOperationException($"DXC reported an invalid geometry stream reference in '{sourcePath}'.");
            int end = start + receiver.Length;
            // Parenthesized stream receivers still refer to the original inout parameter.
            for (int before = start - 1; before >= 0; before--)
            {
                if (char.IsWhiteSpace(code[before])) continue;
                if (code[before] != '(') break;
                while (end < code.Length && char.IsWhiteSpace(code[end])) end++;
                if (end == code.Length || code[end] != ')') break;
                end++;
            }
            Match append = StreamAppend.Match(code, end);
            if (!append.Success)
                continue;
            int argument = append.Index + append.Length;
            int close = FindDelimiter(code, argument, '(', ')', direction: 1);
            if (close < 0)
                throw new InvalidOperationException($"Metal cannot locate the Append argument in '{sourcePath}'.");
            edits.Add((argument, 0, conversion + "("));
            edits.Add((close, 0, ")"));
        }

        return ApplyStreamEdits(source, edits);

        string ConversionSource()
        {
            var generated = new StringBuilder().Append("\nstruct ").Append(prefix).AppendLine(" {");
            for (int index = 0; index < fields.Length; index++)
            {
                var field = fields[index];
                string modifier = field.Interpolation.Length == 0 ? "" : field.Interpolation + " ";
                generated.AppendLine(CultureInfo.InvariantCulture, $"    {modifier}{field.Type} field{index} : {field.Semantic};");
            }
            generated.AppendLine("};").AppendLine(CultureInfo.InvariantCulture, $"{prefix} {convert}({LocalTypeName(authoredType)} value) {{")
                .AppendLine(CultureInfo.InvariantCulture, $"    {prefix} result;");
            for (int index = 0; index < fields.Length; index++)
                generated.AppendLine(CultureInfo.InvariantCulture, $"    result.field{index} = {ReadField("value", fields[index])};");
            return generated.AppendLine("    return result;").AppendLine("}").ToString();
        }
    }

    private static bool IsStreamType(InterfaceSource source, Match stream, string kind, string type) =>
        stream.Groups["stream"].Value == kind && source.ResolveType(stream.Groups["type"].Value, stream.Index) == type;

    private static int EndOfStructure(InterfaceSource source, string type)
    {
        Match structure = source.Structure(type);
        int end = structure.Success ? source.Code.IndexOf(';', structure.Index + structure.Length) : -1;
        if (end < 0)
            throw new InvalidOperationException($"Metal cannot locate the end of stream element '{type}'.");
        return end + 1;
    }

    private static string ApplyStreamEdits(string source, List<(int Index, int Length, string Text)> edits)
    {
        var rewritten = new StringBuilder(source.Length);
        int copied = 0;
        foreach (var edit in edits.OrderBy(edit => edit.Index))
        {
            rewritten.Append(source, copied, edit.Index - copied).Append(edit.Text);
            copied = edit.Index + edit.Length;
        }
        return rewritten.Append(source, copied, source.Length - copied).ToString();
    }
}
