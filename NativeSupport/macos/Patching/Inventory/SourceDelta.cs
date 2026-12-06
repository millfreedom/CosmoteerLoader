using System.Globalization;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace NativeSupport.Inventory;

internal sealed partial class SourceDelta
{
    private static readonly string[] ProjectNames = ["Cosmoteer", "HalflingCore"];
    private readonly Dictionary<string, List<LineRange>> changed = new(StringComparer.Ordinal);
    private readonly HashSet<string> mapped = new(StringComparer.Ordinal);

    public string[] UnmatchedDocuments => changed.Keys.Where(key => !mapped.Contains(key)).Order(StringComparer.Ordinal).ToArray();
    public int FilteredHunks { get; private set; }

    public static SourceDelta Read(string diffPath)
    {
        var delta = new SourceDelta();
        string? document = null;
        LineRange? range = null;
        var removed = new List<string>();
        var added = new List<string>();
        foreach (string line in File.ReadLines(diffPath))
        {
            if (line.StartsWith("diff --git ", StringComparison.Ordinal) ||
                line.StartsWith("+++ ", StringComparison.Ordinal) ||
                line.StartsWith("@@ ", StringComparison.Ordinal))
                Flush();
            if (line.StartsWith("diff --git ", StringComparison.Ordinal))
            {
                document = null;
            }
            else if (line.StartsWith("+++ ", StringComparison.Ordinal))
            {
                document = ProjectPath(line[4..].TrimEnd('\t').Trim('"'));
            }
            else if (document is not null && Hunk().Match(line) is { Success: true } match)
            {
                int start = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                int count = match.Groups[2].Success
                    ? int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) : 1;
                // An empty target hunk marks a deletion between two lines. Match both sides.
                range = count == 0 ? new LineRange(start, start + 1) : new LineRange(start, start + count - 1);
            }
            else if (range is not null && line.StartsWith('-'))
                removed.Add(line[1..]);
            else if (range is not null && line.StartsWith('+'))
                added.Add(line[1..]);
        }
        Flush();
        return delta;

        void Flush()
        {
            if (document is not null && range is { } hunk)
            {
                if (IsDecompilerCleanup(removed, added))
                {
                    delta.FilteredHunks++;
                }
                else
                {
                    if (!delta.changed.TryGetValue(document, out List<LineRange>? ranges))
                        delta.changed.Add(document, ranges = []);
                    ranges.Add(hunk);
                }
            }
            range = null;
            removed.Clear();
            added.Clear();
        }
    }

    private static bool IsDecompilerCleanup(IEnumerable<string> removed, IEnumerable<string> added)
    {
        // These placeholder constructor calls are introduced by the decompiler. The
        // stock assembly already contains the real base call.
        IEnumerable<string> oldCode = removed.Where(line => !line.Trim().StartsWith("base._002Ector(", StringComparison.Ordinal));
        return oldCode.Select(NormalizeCleanup).Where(line => line is not null)
            .SequenceEqual(added.Select(NormalizeCleanup).Where(line => line is not null));
    }

    private static string? NormalizeCleanup(string line)
    {
        string text = line.Trim();
        if (text == "[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers]")
            return null;
        if (text.StartsWith("scoped ref ", StringComparison.Ordinal))
            return text["scoped ".Length..];
        if (text.StartsWith("ref ", StringComparison.Ordinal))
            return text;
        if (text.StartsWith("DoCopySettingsFrom(base.CopySettingsFrom,", StringComparison.Ordinal))
            return text.Replace("base.CopySettingsFrom", "CopySettingsFrom", StringComparison.Ordinal);
        if (text.StartsWith("DoCopySettingsFrom(CopySettingsFrom,", StringComparison.Ordinal))
            return text;
        if (ExpandedAssignment().Match(text) is { Success: true } match)
            return $"{match.Groups[1].Value} {match.Groups[2].Value}= {match.Groups[3].Value}";
        if (CompoundAssignment().Match(text) is { Success: true } compound)
            return $"{compound.Groups[1].Value} {compound.Groups[2].Value}= {compound.Groups[3].Value}";
        return line;
    }

    public bool Impacts(SequencePoint point)
    {
        if (point.IsHidden || ProjectPath(point.Document.Url) is not { } document ||
            !changed.TryGetValue(document, out List<LineRange>? ranges))
            return false;
        mapped.Add(document);
        return ranges.Any(range => range.First <= point.EndLine && range.Last >= point.StartLine);
    }

    public bool Mentions(TypeDefinition type)
    {
        while (type.DeclaringType is { } parent)
            type = parent;
        string fileName = type.Name.Split('`')[0] + ".cs";
        string folder = type.Namespace.Replace('.', '/');
        string document = type.Module.Assembly.Name.Name + "/" + folder + "/" + fileName;
        if (!changed.ContainsKey(document))
            return false;
        mapped.Add(document);
        return true;
    }

    // Git diff --no-index and portable PDBs have unrelated root paths. Match project-relative
    // suffixes, beginning at a project directory with an outer file or a known namespace directory.
    private static string? ProjectPath(string path)
    {
        if (!path.EndsWith(".cs", StringComparison.Ordinal))
            return null;
        string[] parts = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        for (int index = parts.Length - 2; index >= 0; index--)
        {
            if (!ProjectNames.Contains(parts[index], StringComparer.Ordinal))
                continue;
            if (index > 0 && parts[index - 1] == parts[index])
                index--;
            return string.Join('/', parts[index..]);
        }
        return null;
    }

    private readonly record struct LineRange(int First, int Last);

    [GeneratedRegex(@"^@@ -\d+(?:,\d+)? \+(\d+)(?:,(\d+))? @@", RegexOptions.CultureInvariant)]
    private static partial Regex Hunk();

    // Normalize only a simple local or direct instance member. Re-evaluating a complex
    // left-hand expression can have side effects and is not a mechanical source edit.
    [GeneratedRegex(@"^((?:this\.)?[_a-zA-Z]\w*)\s*=\s*\1\s*(<<|>>|[+\-*/%&|^])\s*(\S.*;)$",
        RegexOptions.CultureInvariant)]
    private static partial Regex ExpandedAssignment();

    [GeneratedRegex(@"^((?:this\.)?[_a-zA-Z]\w*)\s*(<<|>>|[+\-*/%&|^])=\s*(\S.*;)$",
        RegexOptions.CultureInvariant)]
    private static partial Regex CompoundAssignment();
}
