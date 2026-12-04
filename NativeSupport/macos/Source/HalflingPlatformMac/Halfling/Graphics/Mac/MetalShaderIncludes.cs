using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Halfling.IO;
using Halfling.Platforms.Mac;

namespace Halfling.Graphics.Mac;

internal sealed class MetalShaderIncludes(string gameDirectory)
{
    private const string Comment = @"/\*[\s\S]*?\*/";
    private const string Continuation = @"\\(?:\r\n|[\r\n])";
    private const string Trivia = $@"(?:[ \t]|{Comment}|{Continuation})*";
    private static readonly Regex Tokens = new(
        $$"""
        (?<include>^{{Trivia}}\#{{Trivia}}include\b{{Trivia}}
            (?:"(?<quoted>(?:{{Continuation}}|[^"\r\n])*)"|<(?<angled>(?:{{Continuation}}|[^>\r\n])*)>|(?<macro>))
            (?<trailing>(?:{{Continuation}}|{{Comment}}|[^\r\n])*))
        | {{Comment}} | //[^\r\n]* | "(?:\\[^\r\n]|[^"\\\r\n])*"
        """, RegexOptions.CultureInvariant | RegexOptions.Multiline | RegexOptions.IgnorePatternWhitespace);
    private static readonly Regex LineContinuations = new(Continuation, RegexOptions.CultureInvariant);

    private static IEnumerable<Match> Directives(string source)
    {
        foreach (Match token in Tokens.Matches(source))
        {
            if (token.Groups["include"].Success)
                yield return token;
        }
    }

    internal static bool HasIncludes(string source)
    {
        using var directives = Directives(source).GetEnumerator();
        return directives.MoveNext();
    }

    internal List<AbsolutePath> GetSourceFiles(AbsolutePath mainFile, out bool canCache) =>
        Scan(new AbsolutePath(MacAssetPaths.ResolveShaderPath(mainFile)), isInline: false, out canCache, out _);

    // DXC looks beside the including file even for an explicitly rooted "./" include.
    // Only stage the source graph when a literal include needs a different path.
    internal string Prepare(string mainFile, string temporaryDirectory, bool isInline, out string stagedRoot,
        out bool useNativePreprocessor)
    {
        List<AbsolutePath> paths = Scan(new AbsolutePath(mainFile), isInline, out bool canCache, out bool needsStaging);
        stagedRoot = null;
        useNativePreprocessor = !canCache;
        if (!needsStaging || useNativePreprocessor)
            return mainFile;

        string root = Path.Combine(temporaryDirectory, "includes");
        var staged = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (AbsolutePath path in paths)
        {
            if (File.Exists(path))
                staged.Add(path, Path.Combine(root, Path.GetRelativePath("/", path)));
        }

        foreach ((string original, string destination) in staged)
        {
            string source = File.ReadAllText(original);
            string updated = Tokens.Replace(source, match =>
            {
                if (!match.Groups["include"].Success)
                    return match.Value;
                string selected = Resolve(match, original, isInline && original == mainFile, out _);
                string includeFile = staged.TryGetValue(selected, out string prepared) ? prepared : selected;
                return ReplaceLiteral(includeFile, match);
            });
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            // Preserve filenames used by diagnostics and the HLSL __FILE__ macro.
            File.WriteAllText(destination, LineMarker(original, 1) + updated);
        }

        stagedRoot = root;
        return staged[mainFile];
    }

    internal (string Source, string[] Dependencies) Preprocess(string mainFile, bool isInline, string entryPoint,
        IReadOnlyList<string> arguments)
    {
        var sources = new VirtualSources(this, mainFile, isInline);
        string source = MetalDxcPreprocessor.Preprocess(sources.MainSource, mainFile, entryPoint, arguments, sources.Load);
        return (source, sources.Dependencies.ToArray());
    }

    private sealed class VirtualSources
    {
        private readonly MetalShaderIncludes _includes;
        private readonly string _mainFile;
        private readonly bool _isInline;
        private readonly string _virtualRoot = "/__halfling_dxc_" + Guid.NewGuid().ToString("N") + "/";
        private readonly string _wrapperName = ".operand-" + Guid.NewGuid().ToString("N") + ".hlsl";
        private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);
        private readonly List<(string File, int Line)> _wrappers = new();

        internal VirtualSources(MetalShaderIncludes includes, string mainFile, bool isInline)
        {
            _includes = includes;
            _mainFile = mainFile;
            _isInline = isInline;
            MainSource = Rewrite(mainFile);
        }

        internal byte[] MainSource { get; }
        internal HashSet<string> Dependencies { get; } = new(StringComparer.Ordinal);

        internal byte[] Load(string candidate)
        {
            if (_files.TryGetValue(candidate, out byte[] bytes))
                return bytes;

            if (candidate.StartsWith(_virtualRoot, StringComparison.Ordinal))
            {
                ReadOnlySpan<char> virtualName = candidate.AsSpan(_virtualRoot.Length);
                int separator = virtualName.IndexOf('/');
                if (separator < 0 || !int.TryParse(virtualName[..separator], out int index) || (uint)index >= _wrappers.Count)
                    return null;

                var (includingFile, line) = _wrappers[index];
                // The wrapper has no physical directory. DXC retains the raw expanded
                // suffix, including leading ./, when asking us for the quoted file.
                string includeName = virtualName[(separator + 1)..].ToString();
                string selected = _includes.ResolveQuoted(includeName, includingFile, _isInline && includingFile == _mainFile);
                string directive = File.Exists(selected) ? Include(selected) + "\n" : $"#error Include file '{selected}' could not be opened.\n";
                return Encoding.UTF8.GetBytes(LineMarker(includingFile, line) + directive);
            }

            string original = _includes.AbsoluteGamePath(candidate);
            if (!File.Exists(original))
                return null;
            if (candidate != original)
                return Encoding.UTF8.GetBytes(Include(original) + "\n");
            bytes = Rewrite(original);
            _files.Add(candidate, bytes);
            if (original != _mainFile)
                Dependencies.Add(original);
            return bytes;
        }

        private byte[] Rewrite(string file)
        {
            string source = File.ReadAllText(file);
            int line = 1;
            int lastOffset = 0;
            bool isInline = _isInline && file == _mainFile;
            string updated = Tokens.Replace(source, match =>
            {
                if (!match.Groups["include"].Success)
                    return match.Value;

                string selected = _includes.Resolve(match, file, isInline, out _);
                if (selected != null)
                    return ReplaceLiteral(selected, match);

                // Evaluate the original operand in an isolated virtual directory. Every
                // spelling that selects the same real file includes its canonical path,
                // so include guards and #pragma once still see a single file identity.
                line += source.AsSpan(lastOffset, match.Index - lastOffset).Count('\n');
                lastOffset = match.Index;
                string wrapper = $"{_virtualRoot}{_wrappers.Count}/{_wrapperName}";
                _wrappers.Add((file, line));
                _files.Add(wrapper, Encoding.UTF8.GetBytes(LineMarker(file, line) + match.Value + "\n"));
                return Include(wrapper) + new string('\n', match.Value.AsSpan().Count('\n'));
            });
            return Encoding.UTF8.GetBytes(updated);
        }
    }

    private List<AbsolutePath> Scan(AbsolutePath mainFile, bool isInline, out bool canCache, out bool needsStaging)
    {
        var paths = new List<AbsolutePath> { mainFile };
        var visited = new HashSet<AbsolutePath> { mainFile };
        canCache = true;
        needsStaging = false;
        for (int index = 0; index < paths.Count; index++)
        {
            AbsolutePath file = paths[index];
            if (!File.Exists(file))
                continue;
            foreach (Match match in Directives(File.ReadAllText(file)))
            {
                string selected = Resolve(match, file, isInline && index == 0, out bool differsFromDxc);
                if (selected == null)
                {
                    canCache = false;
                    continue;
                }
                needsStaging |= differsFromDxc;
                var dependency = new AbsolutePath(selected);
                if (visited.Add(dependency))
                    paths.Add(dependency);
            }
        }
        return paths;
    }

    private string Resolve(Match directive, string includingFile, bool isInline, out bool differsFromDxc)
    {
        differsFromDxc = false;
        Group quoted = directive.Groups["quoted"];
        Group angled = directive.Groups["angled"];
        if (!quoted.Success && !angled.Success)
            return null;

        string original = LineContinuations.Replace(quoted.Success ? quoted.Value : angled.Value, "");
        string normalized = original.Replace('\\', '/');
        string gamePath = Path.GetFullPath(normalized, gameDirectory);
        differsFromDxc = original != normalized;
        if (angled.Success)
            return ResolveExistingInclude(gamePath, ref differsFromDxc);

        string localPath = Path.GetFullPath(normalized, Path.GetDirectoryName(includingFile));
        if (normalized.StartsWith("./", StringComparison.Ordinal))
        {
            differsFromDxc |= localPath != gamePath && File.Exists(localPath);
            return ResolveExistingInclude(gamePath, ref differsFromDxc);
        }

        string localFile = ResolveExistingInclude(localPath, ref differsFromDxc);
        bool hasLocalFile = File.Exists(localFile);
        if (isInline && !hasLocalFile)
            return ResolveExistingInclude(gamePath, ref differsFromDxc);

        // WDX's quoted includes are relative to the containing file. Prevent
        // DXC's game-directory search path from supplying a missing sibling.
        differsFromDxc |= !hasLocalFile && localPath != gamePath && File.Exists(gamePath);
        return localFile;
    }

    private string ResolveQuoted(string name, string includingFile, bool isInline)
    {
        string normalized = name.Replace('\\', '/');
        string directory = isInline || normalized.StartsWith("./", StringComparison.Ordinal)
            ? gameDirectory : Path.GetDirectoryName(includingFile);
        return MacAssetPaths.ResolveShaderPath(Path.GetFullPath(normalized, directory));
    }

    private string AbsoluteGamePath(string path) => MacAssetPaths.ResolveShaderPath(Path.GetFullPath(path, gameDirectory));

    private static string ResolveExistingInclude(string path, ref bool differsFromDxc)
    {
        string resolved = MacAssetPaths.ResolveShaderPath(path);
        differsFromDxc |= path != resolved;
        return resolved;
    }

    private static string Include(string path) => $"#include \"{path}\"";

    private static string ReplaceLiteral(string path, Match directive)
    {
        Group trailing = directive.Groups["trailing"];
        int carriedLines = directive.Value.AsSpan(0, trailing.Index - directive.Index).Count('\n');
        return Include(path) + trailing.Value + new string('\n', carriedLines);
    }

    private static string LineMarker(string path, int line) =>
        $"#line {line} \"{path.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"\n";
}
