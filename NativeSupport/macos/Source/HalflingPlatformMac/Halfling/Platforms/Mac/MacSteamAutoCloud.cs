#nullable enable

using System;
using System.IO;
using System.Runtime.Versioning;

namespace Halfling.Platforms.Mac;

[SupportedOSPlatform("macos")]
public static class MacSteamAutoCloud
{
    private const int MaxPatchAttempts = 3;
    private const UnixFileMode PrivateFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    public static string? Prepare(uint appId)
    {
        if (appId != MacSteamAppInfo.CosmoteerAppId)
            return null;

        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (home.Length == 0)
            return null;

        return PrepareCache(Path.Combine(home, "Library", "Application Support", "Steam", "appcache", "appinfo.vdf"));
    }

    internal static string PrepareCache(string path)
    {
        if (!File.Exists(path))
            return "Steam Auto-Cloud: appinfo.vdf is unavailable. The override will be checked on the next launch.";

        try
        {
            using var patchLock = new FileStream(path + ".cosmoteer.lock", new FileStreamOptions
            {
                Mode = FileMode.OpenOrCreate,
                Access = FileAccess.Write,
                Share = FileShare.None,
                UnixCreateMode = PrivateFileMode,
            });

            for (int attempt = 0; attempt < MaxPatchAttempts; attempt++)
            {
                byte[] snapshot = File.ReadAllBytes(path);
                Backup(path + ".cosmoteer-startup.bak", snapshot);
                if (!MacSteamAppInfo.TryAddCosmoteerCloudRootOverride(snapshot, out byte[]? patched, out string? error))
                    return $"Steam Auto-Cloud: {error}";

                if (patched is null)
                    return "Steam Auto-Cloud: the macOS save root is already present in appinfo.vdf.";

                // Preserve the last unpatched snapshot even after subsequent launches.
                Backup(path + ".cosmoteer-before-patch.bak", snapshot);
                if (!WriteAtomically(path, patched, File.GetUnixFileMode(path), expectedContents: snapshot))
                    continue;

                return "Steam Auto-Cloud: added the macOS save root for app 799600. A running Steam client may retain its previous rules.";
            }

            return "Steam Auto-Cloud: Steam kept updating appinfo.vdf during startup. The override will be retried on the next launch.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return $"Steam Auto-Cloud: could not prepare appinfo.vdf. {error.Message}";
        }
    }

    private static void Backup(string path, byte[] contents)
    {
        if (File.Exists(path) && contents.AsSpan().SequenceEqual(File.ReadAllBytes(path)))
            return;

        WriteAtomically(path, contents, PrivateFileMode);
    }

    private static bool WriteAtomically(string path, byte[] contents, UnixFileMode mode, byte[]? expectedContents = null)
    {
        string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var output = new FileStream(temporaryPath, new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                Share = FileShare.None,
                UnixCreateMode = PrivateFileMode,
            }))
            {
                output.Write(contents);
                File.SetUnixFileMode(temporaryPath, mode);
                output.Flush(flushToDisk: true);
            }

            // Steam can refresh its cache while the replacement is being prepared.
            if (expectedContents is not null && !expectedContents.AsSpan().SequenceEqual(File.ReadAllBytes(path)))
                return false;

            File.Move(temporaryPath, path, overwrite: true);
            return true;
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
