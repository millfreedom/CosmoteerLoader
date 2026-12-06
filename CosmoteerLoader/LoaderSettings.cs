using System.Text.Json;

namespace CosmoteerLoader;

internal sealed class LoaderSettings
{
    public static string DirectoryPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CosmoteerLoader");

    private static string SettingsPath => Path.Combine(DirectoryPath, "settings.json");

    public string? GameDirectory { get; set; }
    public bool AllowMultipleInstances { get; set; }
    public bool HideLauncherAfterStart { get; set; }

    public static LoaderSettings Read()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return new LoaderSettings();

            return JsonSerializer.Deserialize<LoaderSettings>(File.ReadAllText(SettingsPath)) ?? new LoaderSettings();
        }
        catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not read loader settings: {error.Message}");
            return new LoaderSettings();
        }
    }

    public void Write()
    {
        Directory.CreateDirectory(DirectoryPath);
        string temporaryPath = Path.Combine(DirectoryPath, $"{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(this));
            File.Move(temporaryPath, SettingsPath, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
