using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using CosmoteerLoader;

namespace ManagedGameHost;

internal sealed class RulesModSettings(
    Type readerType,
    Type listNodeType,
    Type groupNodeType,
    Type actionListType,
    Func<object, string, Type, object?> readFromPath,
    Action<string> log)
{
    private abstract record Declaration(string Identity, bool HasActions);

    private sealed record Choice(ModSettingOption Option, IReadOnlyDictionary<string, IList?> Actions, bool HasChoiceActions)
        : Declaration(Option.Key, HasChoiceActions);

    private sealed record Section(string Name, ModSettingOption? Toggle, IReadOnlyList<Declaration> Options, bool HasSubtreeActions)
        : Declaration(Toggle?.Key ?? Name, HasSubtreeActions);

    private readonly ConditionalWeakTable<object, object> readers = new();
    private readonly MethodInfo getReaderForPath = readerType.GetMethod("GetReaderForPath", [typeof(string)])!;
    private readonly MethodInfo tryGetReaderForPath = readerType.GetMethod("TryGetReaderForPath",
        [typeof(string), readerType.MakeByRefType()])!;

    // A manifest can be read before the game decides to auto-disable its mod.
    // Retain the reader until the game returns its list of active mods.
    public void RememberReader(object mod, object reader) => readers.Add(mod, reader);

    public object? TakeReader(object mod)
        => readers.TryGetValue(mod, out object? reader) && readers.Remove(mod) ? reader : null;

    public IList? ReadSelectedActions(object reader, string modId, string displayName, ModSettingsRegistry registry)
    {
        IList? selectedActions = null;
        try
        {
            var ancestors = new HashSet<object>(ReferenceEqualityComparer.Instance);
            IReadOnlyList<Declaration> declarations = ReadDeclarations(reader, "ModSettings", modId, ancestors, optional: true);
            RegisterDeclarations(declarations, modId, displayName, registry, null, true, ref selectedActions);
        }
        catch (Exception error)
        {
            log($"CosmoteerLoader could not read ModSettings for '{modId}': {error.GetBaseException().Message}");
        }

        return selectedActions;
    }

    private IReadOnlyList<Declaration> ReadDeclarations(object reader, string path, string modId,
        HashSet<object> ancestors, bool optional = false)
    {
        IEnumerable? elements = ReadList(reader, path, optional);
        if (elements is null)
            return [];
        if (!ancestors.Add(elements))
            throw new FormatException($"'{path}' references a section's ancestor list.");

        var declarations = new List<Declaration>();
        try
        {
            foreach (string entryPath in GetEntryPaths(path, elements))
            {
                try
                {
                    object entry = GetReader(reader, entryPath);
                    Declaration declaration = ReadString(entry, "Type") switch
                    {
                        null or "Choice" => ReadChoice(entry),
                        "Section" => ReadSection(entry, modId, ancestors),
                        string type => throw new FormatException($"Unknown mod setting type '{type}'.")
                    };
                    declarations.Add(declaration);
                }
                catch (Exception error)
                {
                    log($"CosmoteerLoader could not read mod setting '{entryPath}' for '{modId}': {error.GetBaseException().Message}");
                }
            }
        }
        finally
        {
            ancestors.Remove(elements);
        }
        return declarations;
    }

    private Choice ReadChoice(object reader)
    {
        string id = ReadRequiredString(reader, "ID");
        var choices = new Dictionary<string, IList?>(StringComparer.Ordinal);
        var labels = new List<ModSettingChoice>();
        foreach (string path in GetEntryPaths("Choices", ReadList(reader, "Choices")!))
        {
            object choice = GetReader(reader, path);
            string choiceId = ReadRequiredString(choice, "ID");
            string label = ReadRequiredString(choice, "Name");
            var actions = (IList?)readFromPath(choice, "Actions", actionListType);
            if (actions?.Contains(null) is true)
                throw new FormatException($"Choice '{choiceId}' contains an empty action.");
            if (!choices.TryAdd(choiceId, actions))
                throw new FormatException($"Duplicate choice ID '{choiceId}'.");
            labels.Add(new ModSettingChoice(choiceId, label));
        }

        string defaultChoice = ReadRequiredString(reader, "Default");
        if (!choices.ContainsKey(defaultChoice))
            throw new FormatException($"Default '{defaultChoice}' must match a choice ID.");
        bool hasActions = choices.Values.Any(actions => actions is { Count: > 0 });
        var option = new ModSettingOption(id, ReadRequiredString(reader, "Name"), ReadString(reader, "Description") ?? "",
            ModSettingKind.Choice, defaultChoice, choices: labels, requiresRestart: hasActions);
        return new Choice(option, choices, hasActions);
    }

    private Section ReadSection(object reader, string modId, HashSet<object> ancestors)
    {
        string name = ReadRequiredString(reader, "Name");
        IReadOnlyList<Declaration> options = ReadDeclarations(reader, "Options", modId, ancestors);
        bool hasActions = options.Any(option => option.HasActions);

        ModSettingOption? toggle = null;
        if (TryGetReader(reader, "Toggle") is { } toggleReader)
        {
            if (!groupNodeType.IsInstanceOfType(readFromPath(reader, "Toggle", groupNodeType)))
                throw new FormatException("'Toggle' must be an object.");
            string id = ReadRequiredString(toggleReader, "ID");
            if (readFromPath(toggleReader, "Default", typeof(bool)) is not bool enabled)
                throw new FormatException("'Toggle/Default' must be a boolean.");
            toggle = new ModSettingOption(id, name, ReadString(toggleReader, "Description") ?? "", ModSettingKind.Toggle,
                enabled ? "true" : "false", requiresRestart: hasActions);
        }

        return new Section(name, toggle, options, hasActions);
    }

    private void RegisterDeclarations(IEnumerable<Declaration> declarations, string modId, string displayName,
        ModSettingsRegistry registry, ModSettingsSection? parent, bool enabled, ref IList? selectedActions)
    {
        foreach (Declaration declaration in declarations)
        {
            try
            {
                if (declaration is Section section)
                {
                    ModSettingsSection registered = registry.RegisterSection(modId, displayName, section.Name, parent, section.Toggle);
                    RegisterDeclarations(section.Options, modId, displayName, registry, registered,
                        enabled && section.Toggle?.Value != "false", ref selectedActions);
                }
                else if (declaration is Choice choice)
                {
                    registry.Register(modId, displayName, choice.Option, parent);
                    if (enabled && choice.Actions[choice.Option.Value] is { Count: > 0 } actions)
                    {
                        selectedActions ??= (IList)Activator.CreateInstance(actionListType)!;
                        foreach (object action in actions)
                            selectedActions.Add(action);
                    }
                }
            }
            catch (Exception error)
            {
                log($"CosmoteerLoader could not load mod setting '{declaration.Identity}' for '{modId}': {error.GetBaseException().Message}");
            }
        }
    }

    private IEnumerable? ReadList(object reader, string path, bool optional = false)
    {
        object? node = readFromPath(reader, path, listNodeType);
        if (node is null && optional)
            return null;
        if (!listNodeType.IsInstanceOfType(node) || node is not IEnumerable elements)
            throw new FormatException($"'{path}' must be a list.");
        return elements;
    }

    private static IEnumerable<string> GetEntryPaths(string path, IEnumerable elements)
    {
        int index = 0;
        foreach (object _ in elements)
            yield return path + "/" + (index++).ToString(CultureInfo.InvariantCulture);
    }

    private object GetReader(object reader, string path) => getReaderForPath.Invoke(reader, [path])!;

    private object? TryGetReader(object reader, string path)
    {
        object?[] arguments = [path, null];
        return tryGetReaderForPath.Invoke(reader, arguments) is true ? arguments[1] : null;
    }

    private string? ReadString(object reader, string path)
        => (string?)readFromPath(reader, path, typeof(string));

    private string ReadRequiredString(object reader, string path)
        => ReadString(reader, path) is { } value && !string.IsNullOrWhiteSpace(value)
            ? value : throw new FormatException($"'{path}' is required.");
}
