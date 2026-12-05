using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using CosmoteerLoader;

namespace ManagedGameHost;

internal sealed class RulesModSettings(
    Type readerType,
    Type listNodeType,
    Type actionListType,
    Func<object, string, Type, object?> readFromPath,
    Action<string> log)
{
    private readonly ConditionalWeakTable<object, object> readers = new();
    private readonly MethodInfo getReaderForPath = readerType.GetMethod("GetReaderForPath", [typeof(string)])!;

    // A manifest can be read before the game decides to auto-disable its mod.
    // Retain the reader until the game returns its list of active mods.
    public void RememberReader(object mod, object reader) => readers.Add(mod, reader);

    public object? TakeReader(object mod)
        => readers.TryGetValue(mod, out object? reader) && readers.Remove(mod) ? reader : null;

    public IList? ReadSelectedActions(object reader, string modId, string displayName, ModSettingsRegistry registry)
    {
        IList? selectedActions = null;
        var optionIds = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            foreach (object optionReader in ReadList(reader, "ModSettings", optional: true))
            {
                string? optionId = null;
                try
                {
                    optionId = ReadRequiredString(optionReader, "ID");
                    var choices = new Dictionary<string, IList?>(StringComparer.Ordinal);
                    var choiceLabels = new List<ModSettingChoice>();
                    foreach (object choiceReader in ReadList(optionReader, "Choices"))
                    {
                        string choiceId = ReadRequiredString(choiceReader, "ID");
                        string choiceName = ReadRequiredString(choiceReader, "Name");
                        var choiceActions = (IList?)readFromPath(choiceReader, "Actions", actionListType);
                        if (choiceActions?.Contains(null) is true)
                            throw new FormatException($"Choice '{choiceId}' contains an empty action.");
                        if (!choices.TryAdd(choiceId, choiceActions))
                            throw new FormatException($"Duplicate choice ID '{choiceId}'.");
                        choiceLabels.Add(new ModSettingChoice(choiceId, choiceName));
                    }

                    string defaultChoice = ReadRequiredString(optionReader, "Default");
                    if (!choices.ContainsKey(defaultChoice))
                        throw new FormatException($"Default '{defaultChoice}' must match a choice ID.");
                    var option = new ModSettingOption(optionId, ReadRequiredString(optionReader, "Name"),
                        ReadString(optionReader, "Description") ?? "", ModSettingKind.Choice, defaultChoice,
                        choices: choiceLabels, requiresRestart: choices.Values.Any(actions => actions is { Count: > 0 }));
                    if (!optionIds.Add(optionId))
                        throw new FormatException($"Duplicate setting ID '{optionId}'.");

                    registry.Register(modId, displayName, option);
                    if (choices[option.Value] is { Count: > 0 } actions)
                    {
                        selectedActions ??= (IList)Activator.CreateInstance(actionListType)!;
                        foreach (object action in actions)
                            selectedActions.Add(action);
                    }
                }
                catch (Exception error)
                {
                    log($"CosmoteerLoader could not load mod setting '{optionId ?? "(missing ID)"}' for '{modId}': {error.GetBaseException().Message}");
                }
            }
        }
        catch (Exception error)
        {
            log($"CosmoteerLoader could not read ModSettings for '{modId}': {error.GetBaseException().Message}");
        }

        return selectedActions;
    }

    private IEnumerable<object> ReadList(object reader, string path, bool optional = false)
    {
        object? node = readFromPath(reader, path, listNodeType);
        if (node is null && optional)
            yield break;
        if (!listNodeType.IsInstanceOfType(node) || node is not IEnumerable elements)
            throw new FormatException($"'{path}' must be a list.");

        int index = 0;
        foreach (object _ in elements)
        {
            string childPath = path + "/" + index.ToString(CultureInfo.InvariantCulture);
            yield return getReaderForPath.Invoke(reader, [childPath])!;
            index++;
        }
    }

    private string? ReadString(object reader, string path)
        => (string?)readFromPath(reader, path, typeof(string));

    private string ReadRequiredString(object reader, string path)
        => ReadString(reader, path) is { } value && !string.IsNullOrWhiteSpace(value)
            ? value : throw new FormatException($"'{path}' is required.");
}
