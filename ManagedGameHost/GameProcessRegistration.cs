using System.Diagnostics;

namespace ManagedGameHost;

public static class GameProcessRegistration
{
    public const string DirectoryVariable = "COSMOTEER_LOADER_SESSION_DIRECTORY";
    public const string FileName = "game-process";

    internal static void Register()
    {
        string? directory = Environment.GetEnvironmentVariable(DirectoryVariable);
        if (directory is null || !Directory.Exists(directory))
            return;

        string temporaryFile = Path.Combine(directory, $"{Environment.ProcessId}.tmp");
        try
        {
            using var process = Process.GetCurrentProcess();
            File.WriteAllText(temporaryFile,
                FormattableString.Invariant($"{process.Id} {process.StartTime.ToUniversalTime().Ticks}"));
            File.Move(temporaryFile, Path.Combine(directory, FileName), overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not register the game process: {error.Message}");
        }
    }
}
