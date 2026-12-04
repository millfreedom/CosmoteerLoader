using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Halfling.Graphics.Mac;

internal static partial class MetalGeometryShader
{
    private const string TypePath = @"(?:::\s*)?" + Identifier + @"(?:\s*::\s*" + Identifier + ")*";
    private const string InterfaceType = TypePath + @"(?:\s*<[^;{}]+?>)?";
    private static readonly Regex ScalarTemplateName = new(@"\b(?:vector|matrix)\s*\z",
        PatternOptions | RegexOptions.RightToLeft);
    private static readonly Regex ScalarTemplate = new(
        $@"^(?<kind>vector|matrix)\s*<\s*(?<scalar>{TypePath})\s*,\s*(?<dimensions>[^;{{}}]+)>$", PatternOptions);
    private static readonly Regex NamespaceTokens = new(
        $@"\bnamespace\s+(?<name>{TypePath})\s*\{{|[{{}}]", PatternOptions);
    private static readonly Regex StructureTypes = new(
        $@"\bstruct\s+(?<name>{Identifier})\s*\{{(?<fields>[^}}]*)\}}", PatternOptions);
    private static readonly Regex TypeAliases = new(
        $@"\btypedef\s+(?<underlying>{InterfaceType})\s+(?<name>{Identifier})\s*;", PatternOptions);
    private static readonly Regex ScopeSeparators = new(@"\s*::\s*", PatternOptions);
    private static readonly Regex AbsoluteQualifier = new($@"(?<![\w:])\:\:\s*(?<name>{Identifier})", PatternOptions);
    private static readonly Regex InterfaceTrivia = new("""
        ^[ \t]*\#[^\r\n]* | //[^\r\n]* | /\*[\s\S]*?\*/ | "(?:\\.|[^"\\])*"
        """, PatternOptions | RegexOptions.Multiline | RegexOptions.IgnorePatternWhitespace);

    private static string NormalizeTypePath(string name) => ScopeSeparators.Replace(name, "::");

    private static string TypeNamespace(string name)
    {
        int delimiter = name.LastIndexOf("::", StringComparison.Ordinal);
        return delimiter < 0 ? "" : name[..delimiter];
    }

    private static string LocalTypeName(string name)
    {
        int delimiter = name.LastIndexOf("::", StringComparison.Ordinal);
        return delimiter < 0 ? name : name[(delimiter + 2)..];
    }

    private static string InNamespace(string @namespace, string name) =>
        @namespace.Length == 0 ? name : @namespace + "::" + name;

    private static string AbsoluteType(string name) => name.Contains("::", StringComparison.Ordinal) ? "::" + name : name;

    private static string MaskInterfaceTrivia(string source) => InterfaceTrivia.Replace(source,
        trivia => new string(trivia.Value.Select(character => char.IsWhiteSpace(character) ? character : ' ').ToArray()));

    private static string WrapStageNamespace(string source, string name)
    {
        if (source.Contains("::", StringComparison.Ordinal))
        {
            string code = MaskInterfaceTrivia(source);
            source = new InterfaceTypeNames(code).RebaseAbsoluteTypes(source, code, name);
        }
        return $"namespace {name} {{\n{source}\n}}\n";
    }

    private sealed class InterfaceTypeNames
    {
        private readonly record struct Scope(int Offset, string Namespace, int LocalDepth);
        private readonly List<Scope> _scopes = [new(0, "", 0)];
        private readonly Dictionary<string, Match> _structures = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Match> _aliases = new(StringComparer.Ordinal);
        private readonly HashSet<string> _rootNamespaces = new(StringComparer.Ordinal);
        private readonly HashSet<string> _namespaceNames = new(StringComparer.Ordinal);
        private readonly Func<int, bool, string[], string[]> _evaluateDimensions;

        internal InterfaceTypeNames(string code, Func<int, bool, string[], string[]> evaluateDimensions = null)
        {
            _evaluateDimensions = evaluateDimensions;
            var open = new Stack<Scope>();
            Scope current = _scopes[0];
            foreach (Match token in NamespaceTokens.Matches(code))
            {
                if (token.ValueSpan[0] == '}')
                {
                    if (!open.TryPop(out Scope parent)) continue;
                    current = parent with { Offset = token.Index + token.Length };
                }
                else
                {
                    open.Push(current);
                    Group name = token.Groups["name"];
                    string @namespace = current.Namespace;
                    int localDepth = current.LocalDepth;
                    if (name.Success)
                    {
                        string part = NormalizeTypePath(name.Value);
                        string[] components = part.Split("::", StringSplitOptions.None);
                        if (@namespace.Length == 0) _rootNamespaces.Add(components[0]);
                        _namespaceNames.UnionWith(components);
                        @namespace = InNamespace(@namespace, part);
                    }
                    else
                        localDepth++;
                    current = new Scope(token.Index + token.Length, @namespace, localDepth);
                }
                _scopes.Add(current);
            }
            Add(StructureTypes, _structures);
            Add(TypeAliases, _aliases);

            void Add(Regex pattern, Dictionary<string, Match> names)
            {
                foreach (Match declaration in pattern.Matches(code))
                {
                    Scope scope = ScopeAt(declaration.Index);
                    if (scope.LocalDepth != 0) continue;
                    names.TryAdd(InNamespace(scope.Namespace, declaration.Groups["name"].Value), declaration);
                }
            }
        }

        internal Match Structure(string resolvedType) => _structures.GetValueOrDefault(resolvedType, Match.Empty);

        internal string Resolve(string type, int useOffset = 0) =>
            Resolve(NormalizeTypePath(type), useOffset, null);

        private string Resolve(string name, int useOffset, HashSet<string> visited)
        {
            while (true)
            {
                Scope scope = ScopeAt(useOffset);
                string resolved = Lookup(name, scope.Namespace);
                if (!_aliases.TryGetValue(resolved, out Match alias))
                {
                    Match template = ScalarTemplate.Match(resolved);
                    if (!template.Success)
                        return resolved;
                    string scalar = Resolve(template.Groups["scalar"].Value, useOffset, visited);
                    string[] dimensions = SplitParameters(template.Groups["dimensions"].Value, parseTemplateTypes: false);
                    if (_evaluateDimensions != null && dimensions.Any(dimension => dimension.Length != 1 || dimension[0] is < '1' or > '4'))
                        dimensions = _evaluateDimensions(useOffset, scope.LocalDepth != 0, dimensions);
                    return $"{template.Groups["kind"].Value}<{scalar}, {string.Join(", ", dimensions)}>";
                }
                visited ??= new HashSet<string>(StringComparer.Ordinal);
                if (!visited.Add(resolved))
                    throw new InvalidOperationException($"Metal cannot translate recursive shader type alias '{resolved}'.");
                name = NormalizeTypePath(alias.Groups["underlying"].Value);
                useOffset = alias.Index;
            }
        }

        private string Lookup(string name, string scope)
        {
            if (name.StartsWith("::", StringComparison.Ordinal)) return name[2..];
            while (scope.Length != 0)
            {
                string candidate = InNamespace(scope, name);
                if (_structures.ContainsKey(candidate) || _aliases.ContainsKey(candidate))
                    return candidate;
                scope = TypeNamespace(scope);
            }
            return name;
        }

        internal string RebaseAbsoluteTypes(string text, string masked, string stageNamespace)
        {
            // Split stages enclose the whole authored source. A leading :: in a shader type
            // or namespace reference must point at that stage's former global declarations.
            var result = new StringBuilder(text);
            var matches = AbsoluteQualifier.Matches(masked);
            for (int index = matches.Count - 1; index >= 0; index--)
            {
                Match reference = matches[index];
                string name = reference.Groups["name"].Value;
                int start = reference.Index;
                int previous = start;
                while (previous > 0 && char.IsWhiteSpace(masked[previous - 1])) previous--;
                int end = previous;
                while (previous > 0 && (char.IsLetterOrDigit(masked[previous - 1]) || masked[previous - 1] == '_')) previous--;
                if (previous != end && _namespaceNames.Contains(masked[previous..end])) continue;
                if (_rootNamespaces.Contains(name) || _structures.ContainsKey(name) || _aliases.ContainsKey(name))
                    result.Insert(start + 2, stageNamespace + "::");
            }
            return result.ToString();
        }

        private Scope ScopeAt(int offset)
        {
            int first = 0, end = _scopes.Count;
            while (first + 1 < end)
            {
                int middle = first + (end - first) / 2;
                if (_scopes[middle].Offset <= offset) first = middle;
                else end = middle;
            }
            return _scopes[first];
        }
    }
}
