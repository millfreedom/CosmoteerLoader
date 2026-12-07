#nullable enable

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using Halfling.Logging;
using Halfling.Platforms.Mac;
using HarmonyLib;
using Steamworks;

namespace Halfling.Platforms;

internal static class MacSteamPatches
{
    private static Action<bool> setInitialized = null!;
    private static Func<bool> isInitialized = null!;
    private static Func<bool> isDisabled = null!;
    private static Action<Action<bool>> registerOverlay = null!;
    private static AppId_t appId;
    private static string? cloudMessage;
    private static string? initializationError;

    internal static void Install(Harmony harmony, Assembly game, Type gameApp)
    {
        Type steam = game.GetType("Cosmoteer.Steamworks.Steam", throwOnError: true)!;
        PropertyInfo initialized = AccessTools.DeclaredProperty(steam, "IsInitialized");
        setInitialized = initialized.SetMethod!.CreateDelegate<Action<bool>>();
        isInitialized = initialized.GetMethod!.CreateDelegate<Func<bool>>();
        isDisabled = AccessTools.PropertyGetter(steam, "IsSteamDisabled").CreateDelegate<Func<bool>>();
        appId = (AppId_t)AccessTools.Field(steam, "AppID").GetValue(null)!;
        registerOverlay = AccessTools.DeclaredMethod(steam, "RegisterGameOverlayActivated", [typeof(Action<bool>)])
            .CreateDelegate<Action<Action<bool>>>();

        PatchPrefix(harmony, steam, "RestartAppIfNecessary", nameof(KeepStandaloneLaunch));
        PatchPrefix(harmony, steam, "Init", nameof(Initialize));
        MethodInfo shutdown = MacGamePatches.RequiredMethod(steam, "Shutdown", []);
        harmony.Patch(shutdown, postfix: new HarmonyMethod(typeof(MacSteamPatches), nameof(AfterShutdown)));
        MethodInfo setupLogging = MacGamePatches.RequiredMethod(gameApp, "SetupLogging", []);
        harmony.Patch(setupLogging, postfix: new HarmonyMethod(typeof(MacSteamPatches), nameof(LogStartup)));
    }

    private static void PatchPrefix(Harmony harmony, Type steam, string name, string prefix) =>
        harmony.Patch(MacGamePatches.RequiredMethod(steam, name, []), prefix: new HarmonyMethod(typeof(MacSteamPatches), prefix));

    private static bool KeepStandaloneLaunch() => false;

    [SupportedOSPlatform("macos")]
    private static bool Initialize()
    {
        if (isDisabled() || isInitialized())
            return false;

        try
        {
            cloudMessage = MacSteamAutoCloud.Prepare(appId.m_AppId);
            ESteamAPIInitResult result = Connect(out string error);
            if (result != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
            {
                ReportError($"Steamworks initialization failed for app {appId} ({result}). {error}");
                return false;
            }

            setInitialized(true);
            registerOverlay(_ => App.Input?.ClearAllInputs());
            Console.WriteLine($"Steamworks initialized for app {SteamUtils.GetAppID()}.");
        }
        catch (Exception error) when (error is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException or TypeLoadException)
        {
            if (isInitialized())
                SteamAPI.Shutdown();
            setInitialized(false);
            ReportError($"Could not load Steamworks for app {appId}. {error.Message}");
        }
        return false;
    }

    private static ESteamAPIInitResult Connect(out string error)
    {
        ESteamAPIInitResult result = SteamAPI.InitEx(out error);
        if (!CanRetry(result) || (result == ESteamAPIInitResult.k_ESteamAPIInitResult_FailedGeneric && SteamAPI.IsSteamRunning()))
            return result;

        Console.WriteLine("Opening the Steam client.");
        try
        {
            using Process? launch = Process.Start(MacPlatform.CreateSteamClientStartInfo("steam://open/main"));
            TimeSpan timeout = TimeSpan.FromSeconds(90);
            Stopwatch wait = Stopwatch.StartNew();
            do
            {
                if (launch is { HasExited: true, ExitCode: not 0 })
                {
                    error += $" The Steam client launch returned status {launch.ExitCode}.";
                    return result;
                }
                Thread.Sleep(500);
                result = SteamAPI.InitEx(out error);
            }
            while (CanRetry(result) && wait.Elapsed < timeout);

            if (CanRetry(result))
                error += " Steamworks could not connect within 90 seconds of opening the Steam client.";
        }
        catch (Win32Exception launchError)
        {
            error += $" Could not open the Steam client. {launchError.Message}";
        }
        return result;
    }

    private static bool CanRetry(ESteamAPIInitResult result) =>
        result is ESteamAPIInitResult.k_ESteamAPIInitResult_NoSteamClient or ESteamAPIInitResult.k_ESteamAPIInitResult_FailedGeneric;

    private static void ReportError(string error)
    {
        initializationError = error;
        Console.Error.WriteLine(error);
    }

    private static void AfterShutdown() => setInitialized(false);

    private static void LogStartup()
    {
        if (cloudMessage is not null)
            Logger.Log(cloudMessage);
        if (initializationError is not null)
            Logger.LogError(initializationError);
    }

    internal static bool CanDismissSteamWarning() => isInitialized() || isDisabled();
}
