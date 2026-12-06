#nullable enable

using System.Diagnostics;

namespace Halfling.Platforms;

public static partial class PlatformBootstrap
{
    static partial void RegisterNativePlatform() => Mac.MacPlatform.Register();

    static partial void PrepareNativeSteamApp(uint appId, ref string? message)
    {
        if (System.OperatingSystem.IsMacOS())
            message = Mac.MacSteamAutoCloud.Prepare(appId);
    }

    static partial void ConfigureNativeSteamClientStart(ref ProcessStartInfo start) =>
        start = Mac.MacPlatform.CreateSteamClientStartInfo(start.FileName);
}
