using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Halfling.Graphics.Mac;

internal sealed class MetalGeometryBufferAliases
{
    private readonly Dictionary<string, string> _bufferNames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _memberNames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _implicitNames = new(StringComparer.Ordinal);
    private static readonly Regex PackingTokens = new(
        """
        ^[ \t]*\#[^\r\n]* | //[^\r\n]* | /\*[\s\S]*?\*/ | "(?:\\.|[^"\\])*"
        | (?<register>:\s*register\s*\(\s*c\d+\s*\))
        | (?<packoffset>:\s*packoffset\s*\(\s*c\d+(?:\s*\.\s*[xyzw])?\s*\))
        """,
        RegexOptions.Multiline | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant);

    internal IReadOnlyDictionary<string, string> ImplicitMembers => _implicitNames;

    internal static string RemoveGlobalRegisters(string source) => RemovePacking(source, includePackOffsets: false);

    internal static string RemoveExplicitPacking(string source) => RemovePacking(source, includePackOffsets: true);

    private static string RemovePacking(string source, bool includePackOffsets) => PackingTokens.Replace(source, token =>
        token.Groups["register"].Success || includePackOffsets && token.Groups["packoffset"].Success
            ? new string(token.Value.Select(character => char.IsWhiteSpace(character) ? character : ' ').ToArray())
            : token.Value);

    internal string PublicBufferName(string nativeName) => _bufferNames.GetValueOrDefault(nativeName, nativeName);

    internal bool IsGeometryBuffer(string nativeName) => _bufferNames.ContainsKey(nativeName) || nativeName == MetalSpirvGlobals.GeometryName;

    internal string PublicMemberName(string nativeName) => _memberNames.GetValueOrDefault(nativeName, nativeName);

    internal static (string Source, MetalGeometryBufferAliases Aliases) Rewrite(
        string vertexSource, string geometrySource, string geometryPath, IReadOnlySet<string> geometryGlobals)
    {
        if (geometryGlobals.Count == 0 && !geometrySource.Contains("cbuffer", StringComparison.Ordinal))
            return (geometrySource, null);

        byte[] input = Encoding.UTF8.GetBytes(geometrySource);
        var (declarations, references) = MetalDxcPreprocessor.ReadBufferSymbols(geometryPath, input);
        if (declarations.Count == 0)
            return (geometrySource, null);

        string prefix = "HalflingGeometryCBuffer";
        while (vertexSource.Contains(prefix, StringComparison.Ordinal) || geometrySource.Contains(prefix, StringComparison.Ordinal))
            prefix += "_";

        var aliases = new MetalGeometryBufferAliases();
        var replacements = new SortedDictionary<int, (byte[] Original, byte[] Alias)>();
        foreach (var declaration in declarations)
        {
            if (declaration.IsGlobal && !geometryGlobals.Contains(declaration.Name))
                continue;
            string alias = prefix + replacements.Count;
            var names = declaration.IsBuffer ? aliases._bufferNames : declaration.IsGlobal ? aliases._implicitNames : aliases._memberNames;
            if (replacements.TryAdd(declaration.Offset, (Encoding.UTF8.GetBytes(declaration.Name), Encoding.UTF8.GetBytes(alias))))
                names.Add(alias, declaration.Name);
        }
        foreach (var reference in references)
        {
            if (replacements.TryGetValue(reference.DeclarationOffset, out var replacement))
                replacements.TryAdd(reference.Offset, replacement);
        }

        if (replacements.Count == 0)
            return (geometrySource, null);

        using var output = new MemoryStream(input.Length);
        int written = 0;
        foreach (var (offset, replacement) in replacements)
        {
            if (offset < written || offset > input.Length || !input.AsSpan(offset).StartsWith(replacement.Original))
                throw new InvalidOperationException($"DXC reported an invalid constant-buffer identifier offset in '{geometryPath}'.");
            output.Write(input.AsSpan(written, offset - written));
            output.Write(replacement.Alias);
            written = offset + replacement.Original.Length;
        }
        output.Write(input.AsSpan(written));
        return (Encoding.UTF8.GetString(output.GetBuffer(), 0, checked((int)output.Length)), aliases);
    }
}
