using System.Text.RegularExpressions;

namespace CosmoteerLoader;

internal static class GameInstall
{
    public const string SteamAppId = "799600";

    private static readonly Regex LibraryPath = new(
        """^\s*"path"\s+"([^"]+)"\s*$""", RegexOptions.IgnoreCase | RegexOptions.Multiline);
    private static readonly Regex InstallDirectory = new(
        """^\s*"installdir"\s+"([^"]+)"\s*$""", RegexOptions.IgnoreCase | RegexOptions.Multiline);

    public static string? Find(string? selectedDirectory)
    {
        if (selectedDirectory is not null && HasGameData(selectedDirectory))
            return selectedDirectory;

        foreach (string steamRoot in GetSteamRoots())
        {
            string steamApps = Path.Combine(steamRoot, "steamapps");
            var libraries = LibraryPath.Matches(ReadSteamFile(Path.Combine(steamApps, "libraryfolders.vdf")));
            foreach (string library in libraries.Select(match => UnescapeVdf(match.Groups[1].Value)).Prepend(steamRoot))
            {
                string apps = Path.Combine(library, "steamapps");
                string manifest = ReadSteamFile(Path.Combine(apps, $"appmanifest_{SteamAppId}.acf"));
                string directory = InstallDirectory.Match(manifest).Groups[1].Value;
                if (directory.Length == 0 || directory is "." or ".." || directory.Contains('/') || directory.Contains('\\'))
                    continue;

                string candidate = Path.Combine(apps, "common", directory);
                if (HasGameData(candidate))
                    return candidate;
            }

            string defaultDirectory = Path.Combine(steamApps, "common", "Cosmoteer");
            if (HasGameData(defaultDirectory))
                return defaultDirectory;
        }

        return null;
    }

    public static bool HasGameData(string directory)
    {
        string data = Path.Combine(directory, "Data");
        return (File.Exists(Path.Combine(data, "cosmoteer.rules")) || File.Exists(Path.Combine(data, "Cosmoteer.rules")))
            && Directory.Exists(Path.Combine(directory, "Standard Mods"));
    }

    public static string? FindWindowsExecutable(string? directory)
        => directory is null ? null : FirstExisting(
            Path.Combine(directory, "Bin", "Cosmoteer.exe"), Path.Combine(directory, "Cosmoteer.exe"));

    public static string? FindSteamExecutable()
    {
        if (OperatingSystem.IsWindows())
            return FirstExisting(GetSteamRoots().Select(root => Path.Combine(root, "steam.exe")).ToArray())
                ?? FindInPath("steam.exe");
        return OperatingSystem.IsLinux() ? FindInPath("steam") : null;
    }

    public static bool HasFlatpakSteam()
    {
        if (!OperatingSystem.IsLinux() || FindInPath("flatpak") is null)
            return false;
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Directory.Exists("/var/lib/flatpak/app/com.valvesoftware.Steam")
            || Directory.Exists(Path.Combine(home, ".local/share/flatpak/app/com.valvesoftware.Steam"));
    }

    public static string? FindInPath(string executable)
    {
        foreach (string directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            if (!Path.IsPathFullyQualified(directory))
                continue;
            string candidate = Path.Combine(directory, executable);
            if (File.Exists(candidate))
                return candidate;
        }
        return null;
    }

    private static IEnumerable<string> GetSteamRoots()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsWindows())
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            if (key?.GetValue("SteamPath") is string path && Path.IsPathFullyQualified(path))
                yield return path;
            yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
        }
        else if (OperatingSystem.IsMacOS())
        {
            yield return Path.Combine(home, "Library/Application Support/Steam");
        }
        else if (OperatingSystem.IsLinux())
        {
            yield return Path.Combine(home, ".local/share/Steam");
            yield return Path.Combine(home, ".steam/steam");
            yield return Path.Combine(home, ".var/app/com.valvesoftware.Steam/.local/share/Steam");
        }
    }

    private static string? FirstExisting(params string[] candidates) => candidates.FirstOrDefault(File.Exists);

    private static string UnescapeVdf(string value) => value.Replace(@"\\", @"\");

    private static string ReadSteamFile(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }
}
