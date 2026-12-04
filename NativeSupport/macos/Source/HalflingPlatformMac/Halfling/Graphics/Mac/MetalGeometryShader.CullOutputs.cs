using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Halfling.Graphics.Mac;

internal static partial class MetalGeometryShader
{
    private const string CullDistanceSemantic = "SV_CullDistance";
    private const string MetalCullDistanceSemantic = "HALFLINGCULLDISTANCE";

    private static readonly Regex CullDistanceDeclarations = new(
        $"""
        ^[ \t]* \# [^\r\n]* | //[^\r\n]* | /\*[\s\S]*?\*/ | "(?:\\.|[^"\\])*" |
        (?<separator>:\s*) {CullDistanceSemantic} (?<index>[0-9]*) \b
        """,
        PatternOptions | RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.Multiline);
    private static readonly Regex CullDistanceRecipient = new(
        $@"\b{Identifier}(?:\s*<[^<>;{{}}]+>)?\s+{Identifier}\s*(?:\([^;{{}}]*\)|\[[^;{{}}]*\])?\s*\z",
        PatternOptions | RegexOptions.RightToLeft);

    internal static string RewriteCullDistance(string source)
    {
        if (!source.Contains(CullDistanceSemantic, StringComparison.OrdinalIgnoreCase))
            return source;
        // Carry the distances as regular interpolated varyings after primitive assembly.
        return CullDistanceDeclarations.Replace(source, match =>
            match.Groups["separator"].Success && CullDistanceRecipient.IsMatch(source.AsSpan(0, match.Index))
                ? match.Groups["separator"].Value + MetalCullDistanceSemantic + match.Groups["index"].Value
                : match.Value);
    }

    private static bool IsCullDistance(SemanticField field) =>
        field.Semantic is string semantic && semantic.StartsWith(CullDistanceSemantic, StringComparison.OrdinalIgnoreCase) &&
        !semantic.AsSpan(CullDistanceSemantic.Length).ContainsAnyExceptInRange('0', '9');

    private static string BuildCullCondition(IReadOnlyList<SemanticField> fields, int corners,
        Func<SemanticField, int, string> readField)
    {
        // HLSL 2016 applies && to each vector lane. One plane must be negative at every corner.
        return string.Join(" || ", fields.Where(IsCullDistance).Select(field =>
            $"any({string.Join(" && ", Enumerable.Range(0, corners).Select(corner => $"({readField(field, corner)} < 0.0f)"))})"));
    }
}
