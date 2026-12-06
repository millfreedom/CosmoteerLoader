#nullable enable

using System.Diagnostics;

namespace Halfling.Platforms;

public static partial class PlatformBootstrap
{
    public static void Register() => RegisterNativePlatform();

    public static string? PrepareSteamApp(uint appId)
    {
        string? message = null;
        PrepareNativeSteamApp(appId, ref message);
        return message;
    }

    public static ProcessStartInfo CreateSteamClientStartInfo()
    {
        var start = new ProcessStartInfo("steam://open/main") { UseShellExecute = true };
        ConfigureNativeSteamClientStart(ref start);
        return start;
    }

    static partial void RegisterNativePlatform();

    static partial void PrepareNativeSteamApp(uint appId, ref string? message);

    static partial void ConfigureNativeSteamClientStart(ref ProcessStartInfo start);
}
