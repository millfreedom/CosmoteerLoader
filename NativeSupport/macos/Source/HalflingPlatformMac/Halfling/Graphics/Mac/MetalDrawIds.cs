using System;
using System.Text;
using System.Text.RegularExpressions;

namespace Halfling.Graphics.Mac;

internal static class MetalDrawIds
{
    private static readonly Regex DrawIdArgument = new(
        @"\buint\s+(?<name>[A-Za-z_]\w*)\s+\[\[(?<kind>vertex|instance)_id\]\]",
        RegexOptions.CultureInvariant);

    internal static string RewriteVertexSource(string source, string entryPoint)
    {
        if (!DrawIdArgument.IsMatch(source))
            return source;

        var entry = Regex.Match(source,
            @"^vertex\s+\w+\s+" + Regex.Escape(entryPoint) + @"\((?<arguments>[^\r\n]*)\)\s*\{",
            RegexOptions.CultureInvariant | RegexOptions.Multiline);
        if (!entry.Success)
            throw new InvalidOperationException($"Could not find the Metal vertex entry point '{entryPoint}' to adjust draw IDs.");

        // D3D gives HLSL the index before base_vertex/base_instance is applied.
        // Keep the decorated native argument available to code that fetches the vertex buffer.
        string prefix = "halfling_draw";
        while (source.Contains(prefix, StringComparison.Ordinal))
            prefix += "_";

        var aliases = new StringBuilder();
        var arguments = entry.Groups["arguments"];
        string rewritten = DrawIdArgument.Replace(arguments.Value, argument =>
        {
            string original = argument.Groups["name"].Value;
            string kind = argument.Groups["kind"].Value;
            string raw = $"{prefix}_raw_{kind}_id";
            string drawBase = $"{prefix}_base_{kind}";
            aliases.Append($"\n    const uint {original} = {raw} - {drawBase};");
            return $"uint {raw} [[{kind}_id]], uint {drawBase} [[base_{kind}]]";
        });

        int bodyStart = entry.Index + entry.Length;
        return source[..arguments.Index] + rewritten + source[(arguments.Index + arguments.Length)..bodyStart] +
            aliases + source[bodyStart..];
    }
}
