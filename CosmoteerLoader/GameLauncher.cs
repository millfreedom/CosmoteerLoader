using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace CosmoteerLoader;

public sealed record LaunchOption(string Id, string Title, string Detail, Func<bool, ProcessStartInfo>? CreateLaunch,
    bool UsesSteam = false);

internal static class GameLauncher
{
    public static IReadOnlyList<LaunchOption> GetOptions(string? gameDirectory)
    {
        if (OperatingSystem.IsWindows())
            return [GetWindowsOption(gameDirectory)];
        if (OperatingSystem.IsMacOS())
            return [GetMacOption(gameDirectory)];
        if (OperatingSystem.IsLinux())
            return [GetProtonOption(gameDirectory)];
        return [];
    }

    private static LaunchOption GetMacOption(string? gameDirectory)
    {
        const string title = "Cosmoteer for macOS";
        string platformEntry = Path.Combine("Cosmoteer.app", "Contents", "MacOS", "LaunchCosmoteer");
        string? executable = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "..", "Helpers", platformEntry),
            Path.Combine(AppContext.BaseDirectory, "NativeSupport", "macos", platformEntry)
        }
            .Select(Path.GetFullPath)
            .FirstOrDefault(path => File.Exists(path) && HasMacPayload(Path.GetDirectoryName(path)!));

        if (executable is null)
            return new LaunchOption("macos", title, "The built-in macOS support is missing from this launcher build.", null);
        if (gameDirectory is null)
            return new LaunchOption("macos", title, "Choose the original Cosmoteer game installation.", null);
        if (!HasInstalledMacAssemblies(gameDirectory))
            return new LaunchOption("macos", title,
                "Choose the installed game folder containing the original Cosmoteer.dll and HalflingCore.dll.", null);

        return new LaunchOption("macos", title, "Run the selected installation with built-in macOS support.",
            disabled => CreateMacLaunch(executable, gameDirectory, disabled));
    }

    private static bool HasMacPayload(string directory) =>
        File.Exists(Path.Combine(directory, "HalflingPlatform.dll"))
        && File.Exists(Path.Combine(directory, "HalflingPlatform.deps.json"))
        && File.Exists(Path.Combine(directory, "Patches", "Cosmoteer.patch.dll"))
        && File.Exists(Path.Combine(directory, "Patches", "HalflingCore.patch.dll"));

    private static bool HasInstalledMacAssemblies(string directory) =>
        new[] { Path.Combine(directory, "Bin"), directory }.Any(bin =>
            File.Exists(Path.Combine(bin, "Cosmoteer.dll")) && File.Exists(Path.Combine(bin, "HalflingCore.dll")));

    private static ProcessStartInfo CreateMacLaunch(string executable, string gameDirectory, bool disableMods)
    {
        string game = Path.TrimEndingDirectorySeparator(Path.GetFullPath(gameDirectory));
        string resources = PrepareNativeGameResources(game);
        string hostDirectory = AppContext.BaseDirectory;
        var start = StartInfo(executable, resources, [], disableMods);
        start.Environment["COSMOTEER_LOADER_HOST_DIRECTORY"] = hostDirectory;
        start.Environment["COSMOTEER_LOADER_GAME_INSTALLATION"] = game;
        start.Environment["COSMOTEER_LOADER_GAME_RESOURCES"] = resources;
        start.Environment["DOTNET_ReadyToRun"] = "0";

        // A framework-dependent development build uses its installed .NET runtime.
        if (!File.Exists(Path.Combine(hostDirectory, "libhostfxr.dylib")))
        {
            var framework = new DirectoryInfo(RuntimeEnvironment.GetRuntimeDirectory());
            string dotnetRoot = framework.Parent?.Parent?.Parent?.FullName
                ?? throw new DirectoryNotFoundException("Could not locate the .NET installation running the launcher.");
            string hostFxrDirectory = Path.Combine(dotnetRoot, "host", "fxr");
            string hostFxr = Directory.EnumerateDirectories(hostFxrDirectory)
                .OrderByDescending(path => Version.TryParse(Path.GetFileName(path).Split('-')[0], out var version) ? version : new Version())
                .Select(path => Path.Combine(path, "libhostfxr.dylib"))
                .FirstOrDefault(File.Exists)
                ?? throw new FileNotFoundException("The launcher’s .NET installation is missing libhostfxr.dylib.");
            start.Environment["COSMOTEER_LOADER_DOTNET_ROOT"] = dotnetRoot;
            start.Environment["COSMOTEER_LOADER_HOSTFXR"] = hostFxr;
        }

        return start;
    }

    private static string PrepareNativeGameResources(string game)
    {
        if (!GameInstall.HasGameData(game))
            throw new DirectoryNotFoundException("The selected game installation no longer contains Cosmoteer’s data.");

        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(game)))[..24];
        string runtimeRoot = Path.Combine(LoaderSettings.DirectoryPath, "GameResources");
        string destination = Path.Combine(runtimeRoot, key);
        Directory.CreateDirectory(runtimeRoot);
        if (Directory.Exists(destination))
            return destination;

        string staging = Path.Combine(runtimeRoot, $".{Guid.NewGuid():N}");
        Directory.CreateDirectory(staging);
        try
        {
            foreach (string name in new[] { "Data", "Standard Mods" })
                Directory.CreateSymbolicLink(Path.Combine(staging, name), Path.Combine(game, name));
            foreach (string name in new[] { "datahash", "LICENSES.txt" })
            {
                if (File.Exists(Path.Combine(game, name)))
                    File.CreateSymbolicLink(Path.Combine(staging, name), Path.Combine(game, name));
            }
            File.WriteAllText(Path.Combine(staging, "steam_appid.txt"), $"{GameInstall.SteamAppId}\n");
            try
            {
                Directory.Move(staging, destination);
            }
            catch (IOException) when (Directory.Exists(destination))
            {
                // Another launcher prepared the same installation.
            }
        }
        finally
        {
            if (Directory.Exists(staging))
                Directory.Delete(staging, recursive: true);
        }

        return destination;
    }

    internal static ProcessStartInfo StartInfo(string executable, string workingDirectory,
        IEnumerable<string> arguments, bool disableMods)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            WorkingDirectory = workingDirectory
        };
        foreach (string argument in arguments)
            start.ArgumentList.Add(argument);
        if (disableMods)
            start.ArgumentList.Add("--no-mods");
        return start;
    }

    private static LaunchOption GetWindowsOption(string? game)
    {
        const string title = "Cosmoteer for Windows";
        if (game is not null && GameInstall.FindWindowsExecutable(game) is { } executable)
        {
            if (RuntimeInformation.ProcessArchitecture != Architecture.X64)
                return new LaunchOption("windows", title, "Use the x64 launcher to host the x64 Windows game.", null);

            string gameAssembly = Path.ChangeExtension(executable, ".dll");
            if (!File.Exists(gameAssembly))
                return new LaunchOption("windows", title, "The installation is missing Cosmoteer.dll.", null);
            return new LaunchOption("windows", title, "Load the installed Windows game with CosmoteerLoader.",
                disabled => CreateWindowsLaunch(game, gameAssembly, disabled));
        }

        if (GameInstall.FindSteamExecutable() is { } steam)
        {
            return new LaunchOption("windows", title, "Launch through Steam. Select the game installation to use the shared loader.",
                disabled => StartInfo(steam, AppContext.BaseDirectory, ["-applaunch", GameInstall.SteamAppId], disabled),
                UsesSteam: true);
        }

        return new LaunchOption("windows", title, "Install Cosmoteer or select its Windows game folder.", null);
    }

    private static ProcessStartInfo CreateWindowsLaunch(string gameDirectory, string gameAssembly, bool disableMods)
    {
        // Steam reads its development App ID from the initial working directory. Keep that file
        // in the loader's directory and switch to the actual game data directory during setup.
        string steamDirectory = Path.Combine(LoaderSettings.DirectoryPath, "Steam");
        Directory.CreateDirectory(steamDirectory);
        string appId = Path.Combine(steamDirectory, "steam_appid.txt");
        if (!File.Exists(appId))
            File.WriteAllText(appId, $"{GameInstall.SteamAppId}\n");

        string executable = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot locate the loader executable.");
        string[] args = [Program.ManagedGameArgument, gameAssembly];
        if (Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            args = [typeof(Program).Assembly.Location, .. args];

        var start = StartInfo(executable, steamDirectory, args, disableMods);
        start.Environment["COSMOTEER_LOADER_START_DIRECTORY"] = steamDirectory;
        start.Environment["COSMOTEER_LOADER_GAME_RESOURCES"] = gameDirectory;
        start.Environment["DOTNET_ReadyToRun"] = "0";
        return start;
    }

    private static LaunchOption GetProtonOption(string? game)
    {
        const string title = "Cosmoteer with Proton";
        if (GameInstall.FindSteamExecutable() is { } steam)
        {
            return new LaunchOption("proton", title, "Launch the Steam Play installation directly through Steam.",
                disabled => StartInfo(steam, game ?? AppContext.BaseDirectory, ["-applaunch", GameInstall.SteamAppId], disabled),
                UsesSteam: true);
        }

        if (GameInstall.HasFlatpakSteam() && GameInstall.FindInPath("flatpak") is { } flatpak)
        {
            return new LaunchOption("proton", title, "Launch the Steam Play installation directly through Steam.",
                disabled => StartInfo(flatpak, game ?? AppContext.BaseDirectory,
                    ["run", "com.valvesoftware.Steam", "-applaunch", GameInstall.SteamAppId], disabled), UsesSteam: true);
        }

        return new LaunchOption("proton", title, "Install Steam and enable Steam Play for Cosmoteer.", null);
    }
}
