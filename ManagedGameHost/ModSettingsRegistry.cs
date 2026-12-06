using System.Globalization;
using System.Text.Json;
using CosmoteerLoader;

namespace ManagedGameHost;

internal enum ModSettingKind
{
    Toggle,
    Integer,
    Number,
    Text,
    Choice
}

internal sealed record ModSettingsRestartNotice(string Tooltip, bool PromptToRestartGame)
{
    public static ModSettingsRestartNotice Default { get; } = new("Takes effect after restarting the game.", true);
}

internal abstract class ModSettingsEntry(string label)
{
    public string Label { get; } = label;
}

internal sealed class ModSettingsSection(string label, ModSettingOption? toggle) : ModSettingsEntry(label)
{
    private readonly List<ModSettingsEntry> entries = [];

    public IReadOnlyList<ModSettingsEntry> Entries => entries;
    public ModSettingOption? Toggle { get; } = toggle;

    internal void Add(ModSettingsEntry entry) => entries.Add(entry);

    internal ModSettingsSection? Snapshot()
    {
        var section = new ModSettingsSection(Label, Toggle);
        foreach (ModSettingsEntry entry in entries)
        {
            ModSettingsEntry? visible = entry is ModSettingsSection child ? child.Snapshot() : entry;
            if (visible is not null)
                section.Add(visible);
        }
        return section.Entries.Count > 0 || Toggle is not null ? section : null;
    }
}

internal sealed class ModSettingOption : ModSettingsEntry
{
    private readonly bool requiresRestart;
    private Func<ModSettingsRestartNotice>? readRestartNotice;
    private string value;

    public ModSettingOption(string key, string label, string description, ModSettingKind kind, string defaultValue,
        double? minimum = null, double? maximum = null, IReadOnlyList<ModSettingChoice>? choices = null,
        bool requiresRestart = false) : base(label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(description);
        if (minimum is { } min && !double.IsFinite(min) || maximum is { } max && !double.IsFinite(max)
            || minimum > maximum)
            throw new ArgumentException("Invalid setting bounds.");

        Key = key;
        Description = description;
        Kind = kind;
        Minimum = minimum;
        Maximum = maximum;
        Choices = choices is null ? [] : choices.ToArray();
        this.requiresRestart = requiresRestart;
        if (kind == ModSettingKind.Choice && (Choices.Count == 0
            || Choices.Any(choice => choice is null || string.IsNullOrWhiteSpace(choice.Value) || string.IsNullOrWhiteSpace(choice.Label))
            || Choices.Select(choice => choice.Value).Distinct(StringComparer.Ordinal).Count() != Choices.Count))
            throw new ArgumentException("Choice settings require distinct, non-empty values and labels.", nameof(choices));

        DefaultValue = Normalize(defaultValue);
        value = DefaultValue;
    }

    public string Key { get; }
    public string Description { get; }
    public ModSettingKind Kind { get; }
    public string DefaultValue { get; }
    public string Value => Volatile.Read(ref value);
    public double? Minimum { get; }
    public double? Maximum { get; }
    public IReadOnlyList<ModSettingChoice> Choices { get; }
    public ModSettingsRestartNotice? RestartNotice =>
        requiresRestart ? readRestartNotice?.Invoke() ?? ModSettingsRestartNotice.Default : null;
    internal bool IsSectionToggle { get; set; }

    internal event Action<string, Action<Exception>>? Changed;

    internal void SetValue(string newValue) => Volatile.Write(ref value, newValue);

    internal void UseRestartNotice(Func<ModSettingsRestartNotice> readNotice) => readRestartNotice = readNotice;

    internal void NotifyChanged(string newValue, Action<Exception> reportError)
    {
        if (Changed is not { } handlers)
            return;
        foreach (Action<string, Action<Exception>> handler in handlers.GetInvocationList())
        {
            try { handler(newValue, reportError); }
            catch (Exception error) { reportError(error); }
        }
    }

    public string Normalize(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        switch (Kind)
        {
            case ModSettingKind.Toggle when bool.TryParse(input, out bool enabled):
                return enabled ? "true" : "false";
            case ModSettingKind.Integer when int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int integer)
                && InRange(integer):
                return integer.ToString(CultureInfo.InvariantCulture);
            case ModSettingKind.Number when double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                && double.IsFinite(number) && InRange(number):
                return number.ToString("R", CultureInfo.InvariantCulture);
            case ModSettingKind.Text:
            case ModSettingKind.Choice when Choices.Any(choice => choice.Value == input):
                return input;
        }

        throw new ArgumentException($"Invalid value for {Label}.");
    }

    private bool InRange(double number) => !(number < Minimum || number > Maximum);
}

internal sealed record ModSettingsGroup(string ModId, string DisplayName, IReadOnlyList<ModSettingsEntry> Entries);

internal sealed class ModSettingsRegistry(Func<string> profilePath, Action<string> log)
{
    private sealed class Group(string displayName)
    {
        public string DisplayName { get; } = displayName;
        public List<ModSettingsEntry> Entries { get; } = [];
        public Dictionary<string, ModSettingOption> Options { get; } = new(StringComparer.Ordinal);
        public ModSettingsRestartNotice RestartNotice = ModSettingsRestartNotice.Default;
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly object sync = new();
    private readonly Dictionary<string, Group> groups = new(StringComparer.Ordinal);
    private readonly Dictionary<ModSettingOption, string> owners = new();
    private readonly Dictionary<(string ModId, string Key), Action<string, Action<Exception>>> pendingChoiceObservers = new();
    private HashSet<string> activeMods = new(StringComparer.Ordinal);
    private Dictionary<(string ModId, string Key), ModSettingOption> liveOptions = new();
    private Dictionary<string, Dictionary<string, string>>? saved;

    public void ConfigureRestartNotice(string modId, string displayName, ModSettingsRestartNotice notice)
    {
        lock (sync)
        {
            Group group = GetOrCreateGroup(modId, displayName);
            Volatile.Write(ref group.RestartNotice, notice);
        }
    }

    public ModSettingsSection RegisterSection(string modId, string displayName, string label,
        ModSettingsSection? parent, ModSettingOption? toggle = null, bool fromCode = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        lock (sync)
        {
            Group group = GetOrCreateGroup(modId, displayName);
            if (fromCode && toggle is null)
            {
                IReadOnlyList<ModSettingsEntry> siblings = parent?.Entries ?? group.Entries;
                // Repeated calls to the original C# overload share a section among siblings.
                foreach (ModSettingsSection sibling in siblings.OfType<ModSettingsSection>())
                {
                    if (sibling.Toggle is null && sibling.Label == label)
                        return sibling;
                }
            }

            if (toggle is not null)
            {
                RegisterOption(modId, group, toggle, fromCode);
                toggle.IsSectionToggle = true;
            }

            var section = new ModSettingsSection(label, toggle);
            AddEntry(group, parent, section);
            return section;
        }
    }

    public void Register(string modId, string displayName, ModSettingOption option, ModSettingsSection? parent = null,
        bool fromCode = false)
    {
        lock (sync)
        {
            Group group = GetOrCreateGroup(modId, displayName);
            RegisterOption(modId, group, option, fromCode);
            AddEntry(group, parent, option);
        }
    }

    private Group GetOrCreateGroup(string modId, string displayName)
    {
        if (!groups.TryGetValue(modId, out Group? group))
        {
            group = new Group(displayName);
            groups.Add(modId, group);
        }
        return group;
    }

    private static void AddEntry(Group group, ModSettingsSection? parent, ModSettingsEntry entry)
    {
        if (parent is null)
            group.Entries.Add(entry);
        else
            parent.Add(entry);
    }

    private void RegisterOption(string modId, Group group, ModSettingOption option, bool fromCode)
    {
        if (group.Options.ContainsKey(option.Key))
            throw new ArgumentException($"Mod '{modId}' already registered a setting with ID '{option.Key}'.");

        saved ??= ReadForRegistration();
        if (saved.TryGetValue(modId, out var modValues) && modValues.TryGetValue(option.Key, out string? storedValue))
        {
            try { option.SetValue(option.Normalize(storedValue)); }
            catch (ArgumentException) { log($"Mod setting {modId}/{option.Key} uses its default because the saved value is invalid."); }
        }

        if (fromCode && option.RestartNotice is not null)
            option.UseRestartNotice(() => Volatile.Read(ref group.RestartNotice));
        group.Options.Add(option.Key, option);
        owners.Add(option, modId);
        if (pendingChoiceObservers.Remove((modId, option.Key), out var observers) && option.Kind == ModSettingKind.Choice)
            option.Changed += observers;
    }

    public ModSetting<string?> ObserveChoice(string modId, string key)
    {
        var handle = new ModSetting<string?>(() => GetChoice(modId, key));
        lock (sync)
        {
            if (groups.TryGetValue(modId, out var group) && group.Options.TryGetValue(key, out var option))
            {
                if (option.Kind == ModSettingKind.Choice)
                    option.Changed += handle.NotifyChanged;
            }
            else
            {
                var address = (modId, key);
                pendingChoiceObservers[address] = pendingChoiceObservers.GetValueOrDefault(address) + handle.NotifyChanged;
            }
        }
        return handle;
    }

    public void SetActiveMods(IEnumerable<string> modIds)
    {
        lock (sync)
        {
            activeMods = new HashSet<string>(modIds, StringComparer.Ordinal);
            var options = new Dictionary<(string, string), ModSettingOption>();
            foreach (string modId in activeMods)
            {
                if (!groups.TryGetValue(modId, out var group))
                    continue;
                foreach (ModSettingOption option in group.Options.Values)
                {
                    if (option.Kind == ModSettingKind.Choice || option.IsSectionToggle)
                        options.Add((modId, option.Key), option);
                }
            }
            // Publish a read-only map for script evaluations on other game threads.
            Volatile.Write(ref liveOptions, options);
        }
    }

    public string? GetChoice(string modId, string key) =>
        Volatile.Read(ref liveOptions).GetValueOrDefault((modId, key)) is { Kind: ModSettingKind.Choice } choice
            ? choice.Value : null;

    public string? GetLiveValue(string modId, string key) =>
        Volatile.Read(ref liveOptions).GetValueOrDefault((modId, key))?.Value;

    public IReadOnlyList<ModSettingsGroup> GetGroups()
    {
        lock (sync)
        {
            return groups.Where(pair => activeMods.Contains(pair.Key) && pair.Value.Options.Count != 0)
                .Select(pair => new ModSettingsGroup(pair.Key, pair.Value.DisplayName, pair.Value.Entries
                    .Select(entry => entry is ModSettingsSection section ? section.Snapshot() : entry)
                    .OfType<ModSettingsEntry>().ToArray()))
                .OrderBy(group => group.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(group => group.ModId, StringComparer.Ordinal)
                .ToArray();
        }
    }

    public Action? Commit(IReadOnlyDictionary<ModSettingOption, string> values)
    {
        var changes = new List<(string ModId, ModSettingOption Option, string Value)>();
        lock (sync)
        {
            foreach (var (option, input) in values)
            {
                if (!owners.TryGetValue(option, out string? modId) || !activeMods.Contains(modId))
                    throw new InvalidOperationException($"Setting '{option.Label}' is no longer registered for an active mod.");
                string normalized = option.Normalize(input);
                if (normalized != option.Value)
                    changes.Add((modId, option, normalized));
            }

            if (changes.Count == 0)
                return null;

            string path = GetFilePath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // Merge under a profile lock so another game instance's edits are preserved.
            using var profileLock = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var latest = ReadForCommit(path);
            foreach (var (modId, option, newValue) in changes)
            {
                if (!latest.TryGetValue(modId, out var modValues))
                    latest.Add(modId, modValues = new Dictionary<string, string>(StringComparer.Ordinal));
                modValues[option.Key] = newValue;
            }

            Write(path, latest);
            saved = latest;
            foreach (var (_, option, newValue) in changes)
                option.SetValue(newValue);
        }

        return () =>
        {
            foreach (var (modId, option, newValue) in changes)
                option.NotifyChanged(newValue, error => log($"Mod setting callback for {modId}/{option.Key}: {error.GetBaseException()}"));
        };
    }

    private string GetFilePath() => Path.Combine(profilePath(), "mod-settings.json");

    private Dictionary<string, Dictionary<string, string>> ReadForRegistration()
    {
        try { return Read(GetFilePath()); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            log($"Could not read mod settings from the game profile: {error.Message}");
            return new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        }
    }

    private Dictionary<string, Dictionary<string, string>> ReadForCommit(string path)
    {
        try { return Read(path); }
        catch (JsonException error)
        {
            string backup = $"{path}.{DateTime.UtcNow:yyyyMMddHHmmss}.{Guid.NewGuid():N}.invalid";
            File.Copy(path, backup);
            log($"Backed up invalid mod settings to {Path.GetFileName(backup)}: {error.Message}");
            return new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        }
    }

    private static Dictionary<string, Dictionary<string, string>> Read(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var values = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream);
            if (values is null || values.Values.Any(mod => mod is null))
                throw new JsonException("Expected a mod settings object.");
            return values;
        }
        catch (FileNotFoundException) { return new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal); }
        catch (DirectoryNotFoundException) { return new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal); }
    }

    private static void Write(string path, Dictionary<string, Dictionary<string, string>> values)
    {
        string temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                JsonSerializer.Serialize(stream, values, JsonOptions);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
