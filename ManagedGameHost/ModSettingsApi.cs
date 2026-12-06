using System.Globalization;
using ManagedGameHost;

namespace CosmoteerLoader;

public sealed record ModSettingChoice(string Value, string Label);

public sealed class ModSetting<T>
{
    private readonly Func<T> read;

    internal ModSetting(Func<T> read) => this.read = read;

    public T Value => read();

    /// <summary>Runs on the game's UI thread after a changed value is saved.</summary>
    public event Action<T>? Changed;

    internal void NotifyChanged(T value, Action<Exception> reportError)
    {
        if (Changed is not { } handlers)
            return;
        foreach (Action<T> handler in handlers.GetInvocationList())
        {
            try { handler(value); }
            catch (Exception error) { reportError(error); }
        }
    }
}

/// <summary>Registers settings for the mod whose loader initializer is running.</summary>
public static class ModSettings
{
    private sealed record Registration(ModSettingsRegistry Registry, CodeMods.Mod Mod, ModSettingsSection? Section = null);

    [ThreadStatic]
    private static Registration? registration;

    private static Registration Current => registration
        ?? throw new InvalidOperationException("Register mod settings during a CosmoteerLoader mod initializer.");

    /// <summary>Sets the timing tooltip for this mod's C# settings marked as requiring a restart.</summary>
    /// <param name="tooltip">The text shown when the player points at the timing indicator.</param>
    /// <param name="promptToRestartGame">Whether saving one of these settings offers to restart the game.</param>
    public static void ConfigureRestartNotice(string tooltip, bool promptToRestartGame = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tooltip);
        var current = Current;
        current.Registry.ConfigureRestartNotice(current.Mod.Id, current.Mod.Name, new(tooltip, promptToRestartGame));
    }

    /// <summary>Registers options in a collapsible subsection of this mod's settings.</summary>
    public static void RegisterSection(string label, Action register) => RegisterSection(label, register, null);

    /// <summary>Registers a collapsible section with a profile-backed checkbox in its header.</summary>
    /// <remarks>The checkbox controls editing within the section. The mod can use the returned handle to enable its behavior.</remarks>
    public static ModSetting<bool> RegisterSection(string key, string label, bool defaultValue, Action register,
        string description = "", bool requiresRestart = false)
    {
        var toggle = new ModSettingOption(key, label, description, ModSettingKind.Toggle, defaultValue ? "true" : "false",
            requiresRestart: requiresRestart);
        RegisterSection(label, register, toggle);
        return CreateHandle(toggle, bool.Parse);
    }

    private static void RegisterSection(string label, Action register, ModSettingOption? toggle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(register);

        var current = Current;
        var section = current.Registry.RegisterSection(current.Mod.Id, current.Mod.Name, label, current.Section, toggle, fromCode: true);
        registration = current with { Section = section };
        try
        {
            register();
        }
        finally
        {
            registration = current;
        }
    }

    public static ModSetting<bool> RegisterToggle(string key, string label, bool defaultValue,
        string description = "", bool requiresRestart = false)
        => Register(new(key, label, description, ModSettingKind.Toggle, defaultValue ? "true" : "false",
            requiresRestart: requiresRestart), bool.Parse);

    public static ModSetting<int> RegisterInteger(string key, string label, int defaultValue,
        int? minimum = null, int? maximum = null, string description = "", bool requiresRestart = false)
        => Register(new(key, label, description, ModSettingKind.Integer, defaultValue.ToString(CultureInfo.InvariantCulture),
            minimum, maximum, requiresRestart: requiresRestart), value => int.Parse(value, CultureInfo.InvariantCulture));

    public static ModSetting<double> RegisterNumber(string key, string label, double defaultValue,
        double? minimum = null, double? maximum = null, string description = "", bool requiresRestart = false)
        => Register(new(key, label, description, ModSettingKind.Number, defaultValue.ToString("R", CultureInfo.InvariantCulture),
            minimum, maximum, requiresRestart: requiresRestart), value => double.Parse(value, CultureInfo.InvariantCulture));

    public static ModSetting<string> RegisterText(string key, string label, string defaultValue,
        string description = "", bool requiresRestart = false)
        => Register(new(key, label, description, ModSettingKind.Text, defaultValue, requiresRestart: requiresRestart), value => value);

    public static ModSetting<string> RegisterChoice(string key, string label, string defaultValue,
        IReadOnlyList<ModSettingChoice> choices, string description = "", bool requiresRestart = false)
        => Register(new(key, label, description, ModSettingKind.Choice, defaultValue, choices: choices,
            requiresRestart: requiresRestart), value => value);

    /// <summary>Observes a choice declared by this mod, including one declared in mod.rules.</summary>
    /// <remarks>The handle's value is available once the game loads this mod's rules.</remarks>
    public static ModSetting<string?> ObserveChoice(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var current = registration
            ?? throw new InvalidOperationException("Observe mod settings during a CosmoteerLoader mod initializer.");
        return current.Registry.ObserveChoice(current.Mod.Id, key);
    }

    private static ModSetting<T> Register<T>(ModSettingOption option, Func<string, T> parse)
    {
        var current = Current;
        current.Registry.Register(current.Mod.Id, current.Mod.Name, option, current.Section, fromCode: true);
        return CreateHandle(option, parse);
    }

    private static ModSetting<T> CreateHandle<T>(ModSettingOption option, Func<string, T> parse)
    {
        var setting = new ModSetting<T>(() => parse(option.Value));
        option.Changed += (value, reportError) => setting.NotifyChanged(parse(value), reportError);
        return setting;
    }

    internal static void RunInitializer(ModSettingsRegistry registry, CodeMods.Mod mod, Action initialize)
    {
        var previous = registration;
        registration = new Registration(registry, mod);
        try
        {
            initialize();
        }
        finally
        {
            registration = previous;
        }
    }
}
