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
    private sealed record Registration(ModSettingsRegistry Registry, CodeMods.Mod Mod);

    [ThreadStatic]
    private static Registration? registration;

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
        var current = registration
            ?? throw new InvalidOperationException("Register mod settings during a CosmoteerLoader mod initializer.");
        var setting = new ModSetting<T>(() => parse(option.Value));
        option.Changed += (value, reportError) => setting.NotifyChanged(parse(value), reportError);
        current.Registry.Register(current.Mod.Id, current.Mod.Name, option);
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
