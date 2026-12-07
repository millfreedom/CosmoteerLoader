#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Intrinsics.X86;
using System.Threading;
using Halfling.Application.Bases;
using Halfling.IO;
using Halfling.Logging;
using Halfling.Platforms.Mac;
using Halfling.Serialization.Generic;
using Halfling.Windows;
using HarmonyLib;

namespace Halfling.Platforms;

internal static class MacGamePatches
{
    private static readonly Dictionary<MethodBase, Dictionary<MethodInfo, MethodInfo>> CallReplacements = new();
    private static readonly Dictionary<Type, FieldInfo[]> DisplayFields = new();

    private static Func<HashSet<AbsolutePath>> enabledMods = null!;
    private static Func<bool> isHeadless = null!;
    private static FieldInfo freezeDetector = null!;
    private static FieldInfo assets = null!;
    private static MethodInfo hasMods = null!;
    private static MethodInfo stopWatchdog = null!;
    private static MethodInfo resetWatchdog = null!;
    private static FieldInfo watchdogStopped = null!;
    private static FieldInfo lastResponsive = null!;
    private static FieldInfo freezeStarted = null!;
    private static Func<int?> findGameProcess = null!;
    private static Action<(string, string, string)?> setRestart = null!;
    private static ProcessStartInfo? pendingRestart;

    internal static void Install(Harmony harmony, Assembly game, Assembly core)
    {
        Type gameApp = GameType(game, "GameApp");
        Type steam = GameType(game, "Steamworks.Steam");
        MacSteamPatches.Install(harmony, game, gameApp);

        Type title = GameType(game, "Gui.TitleScreen");
        ReplaceCall(harmony, RequiredMethod(title, "Pushed", []),
            AccessTools.DeclaredPropertyGetter(steam, "IsInitialized"),
            AccessTools.DeclaredMethod(typeof(MacSteamPatches), nameof(MacSteamPatches.CanDismissSteamWarning)));
        ReplaceCall(harmony, RequiredMethod(title, "OnMultiplayerClicked", [typeof(object), typeof(EventArgs)]),
            AccessTools.DeclaredPropertyGetter(typeof(Sse2), nameof(Sse2.IsSupported)),
            AccessTools.DeclaredPropertyGetter(typeof(MacPlatform), nameof(MacPlatform.SupportsMultiplayerCpu)));

        isHeadless = AccessTools.DeclaredPropertyGetter(gameApp, "IsHeadlessMode").CreateDelegate<Func<bool>>();
        freezeDetector = AccessTools.DeclaredField(gameApp, "_fd");
        assets = AccessTools.DeclaredField(gameApp, "s_assets");
        hasMods = AccessTools.PropertyGetter(assets.FieldType, "HasMods");
        Type watchdog = freezeDetector.FieldType;
        stopWatchdog = RequiredMethod(watchdog, "Stop", []);
        resetWatchdog = RequiredMethod(watchdog, "OnNotFrozen", []);
        watchdogStopped = AccessTools.DeclaredField(watchdog, "_stop");
        lastResponsive = AccessTools.DeclaredField(watchdog, "_lastNotFrozen");
        freezeStarted = AccessTools.DeclaredField(watchdog, "_freezeStartedAt");
        findGameProcess = RequiredMethod(watchdog, "GetOtherCosmoteerProcessID", []).CreateDelegate<Func<int?>>();
        Patch(harmony, RequiredMethod(watchdog, "FreezeCheckThread", []), prefix: nameof(WatchForFreeze));
        Patch(harmony, RequiredMethod(gameApp, "HandleFreezeLog", [typeof(string[]), typeof(int)]), prefix: nameof(HandleFreezeLog));

        Type genericApp = core.GetType(typeof(GenericApp).FullName!, throwOnError: true)!;
        Type[] errorArguments = [typeof(Platform), typeof(string), typeof(string)];
        ReplaceCall(harmony, RequiredMethod(genericApp, "OnUnhandledException", [typeof(Exception)]),
            RequiredMethod(genericApp, "ShowError", errorArguments), HookMethod(nameof(ShowCrash)));

        setRestart = AccessTools.DeclaredPropertySetter(gameApp, "FileToRunOnExit")
            .CreateDelegate<Action<(string, string, string)?>>();
        Patch(harmony, RequiredMethod(gameApp, "RestartApp", [typeof(string[])]), prefix: nameof(ArrangeRestart));
        ReplaceCall(harmony, game.EntryPoint!, RequiredMethod(typeof(Process), nameof(Process.Start), [typeof(ProcessStartInfo)]),
            HookMethod(nameof(StartAfterExit)));

        PatchFilePaths(harmony, game);
        PatchDisplay(harmony, game);
    }

    private static void PatchFilePaths(Harmony harmony, Assembly game)
    {
        Type paths = GameType(game, "Paths");
        Patch(harmony, AccessTools.DeclaredPropertyGetter(paths, "StringsFolder"), postfix: nameof(SetStringsFolder));
        Type settings = GameType(game, "Settings");
        enabledMods = AccessTools.DeclaredPropertyGetter(settings, "EnabledMods").CreateDelegate<Func<HashSet<AbsolutePath>>>();
        harmony.Patch(RequiredMethod(settings, "ReadFrom", [typeof(GenericSerialReader)]),
            postfix: new HarmonyMethod(HookMethod(nameof(ResolveEnabledMods))) { priority = Priority.First });
        Type cleaner = GameType(game, "Data.DataCleaner");
        Patch(harmony, RequiredMethod(cleaner, "MarkFileUsed", [typeof(AbsolutePath)]), prefix: nameof(ResolvePath));
        Type cache = GameType(game, "Data.TextureCache");
        foreach (MethodInfo method in AccessTools.GetDeclaredMethods(cache).Where(method => method.Name == "LoadTexture"))
            Patch(harmony, method, prefix: nameof(ResolveFilename));

        Type strings = GameType(game, "Localization.Strings");
        MethodInfo fileExists = RequiredMethod(typeof(File), nameof(File.Exists), [typeof(string)]);
        ReplaceCall(harmony, RequiredMethod(strings, "GetPathsForID", [typeof(string)]),
            fileExists, HookMethod(nameof(AssetExists)));

        Type markerType = GameType(game, "Generators.Names.MarkovGenerator");
        MethodInfo openRead = RequiredMethod(typeof(File), nameof(File.OpenRead), [typeof(string)]);
        PatchCallers(harmony, markerType.GetConstructors(AccessTools.allDeclared), openRead, HookMethod(nameof(OpenAsset)), markerType.FullName!);
        Type saveLibrary = GameType(game, "Game.SavedGameLibrary");
        Type[] getFilesArgs = [typeof(string), typeof(string)];
        MethodInfo getFiles = RequiredMethod(typeof(Directory), nameof(Directory.GetFiles), getFilesArgs);
        PatchCallers(harmony, saveLibrary.GetConstructors(AccessTools.allDeclared), getFiles,
            HookMethod(nameof(GetSaveFiles)), saveLibrary.FullName!);
    }

    private static bool AssetExists(string path) => File.Exists(MacPlatform.ResolveAssetPath(path));
    private static FileStream OpenAsset(string path) => File.OpenRead(MacPlatform.ResolveAssetPath(path));

    private static void ResolveEnabledMods()
    {
        HashSet<AbsolutePath> paths = enabledMods();
        foreach (AbsolutePath saved in paths.ToArray())
        {
            string resolved = MacPlatform.ResolveAssetPath(saved);
            if (!string.Equals(saved, resolved, StringComparison.Ordinal) && Directory.Exists(resolved))
            {
                paths.Remove(saved);
                paths.Add(new AbsolutePath(resolved));
            }
        }
    }

    private static void SetStringsFolder(ref AbsolutePath __result) =>
        __result = new AbsolutePath(MacPlatform.ResolveAssetPath(__result));

    private static void ResolvePath(ref AbsolutePath __0)
    {
        string resolved = MacPlatform.ResolveAssetPath(__0);
        if (!string.Equals(__0, resolved, StringComparison.Ordinal))
            __0 = new AbsolutePath(resolved);
    }

    private static void ResolveFilename(ref string __0) => __0 = MacPlatform.ResolveAssetPath(__0);

    private static string[] GetSaveFiles(string path, string searchPattern) =>
        Directory.GetFiles(path, searchPattern,
            new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive, AttributesToSkip = 0, IgnoreInaccessible = false });

    private static bool WatchForFreeze(object __instance)
    {
        while (!(bool)watchdogStopped.GetValue(__instance)!)
        {
            if (MacFileDialogPatches.IsOpen)
                resetWatchdog.Invoke(__instance, null);

            DateTime last;
            lock (__instance)
            {
                last = (DateTime)lastResponsive.GetValue(__instance)!;
                if (!Debugger.IsAttached && DateTime.UtcNow - last.ToUniversalTime() >= TimeSpan.FromSeconds(10))
                {
                    freezeStarted.SetValue(__instance, last);
                    lastResponsive.SetValue(__instance, DateTime.MaxValue);
                }
                else
                {
                    last = DateTime.MaxValue;
                }
            }

            if (last != DateTime.MaxValue)
            {
                try
                {
                    Logger.Log("The game stopped responding. Capturing its thread stacks.");
                    Logger.Log(MacFreezeLog.Capture(Environment.ProcessId));
                }
                catch (Exception error)
                {
                    Logger.LogError($"Could not capture a freeze log: {error.Message}");
                }
            }
            Thread.Sleep(1000);
        }
        return false;
    }

    private static bool HandleFreezeLog(string[] __0, int __1)
    {
        try
        {
            int remaining = __0.Length - __1 - 1;
            if (remaining == 3 && __0[__1 + 1] == "--pid" && int.TryParse(__0[__1 + 2], out int pid) && pid > 0)
                File.WriteAllText(__0[__1 + 3], MacFreezeLog.Capture(pid));
            else if (remaining == 1 && findGameProcess() is int other)
                File.WriteAllText(__0[__1 + 1], MacFreezeLog.Capture(other));
            else
                throw new ArgumentException("Use --freezelog --pid <process id> <filename>.");
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"Could not write the freeze log: {error.Message}");
            Environment.ExitCode = 1;
        }
        return false;
    }

    private static void ShowCrash(GenericApp instance, Platform platform, string message, string details)
    {
        if (freezeDetector.GetValue(instance) is { } detector)
            stopWatchdog.Invoke(detector, null);

        AbsolutePath? logFile = AccessTools.Field(instance.GetType(), "_logFilePath")?.GetValue(instance) as AbsolutePath;
        if (!isHeadless() && platform is MacPlatform mac && assets.GetValue(null) is { } value &&
            hasMods.Invoke(value, null) is true)
        {
            mac.ShowError(message, details, logFile, "Restart Without Mods", () =>
            {
                var start = RestartStartInfo([]);
                start.ArgumentList.Add("--no-mods");
                Process.Start(start)?.Dispose();
            });
        }
        else
        {
            platform.ShowError(message, details, logFile);
        }
    }

    private static bool ArrangeRestart(string[]? __0)
    {
        pendingRestart = RestartStartInfo(__0 ?? []);
        setRestart((pendingRestart.FileName, "", pendingRestart.WorkingDirectory));
        App.Director.Exit();
        return false;
    }

    private static ProcessStartInfo RestartStartInfo(string[] removeArguments)
    {
        string executable = Environment.GetEnvironmentVariable("COSMOTEER_LOADER_MAC_LAUNCHER")
            ?? Environment.ProcessPath
            ?? throw new InvalidOperationException("Cannot locate the macOS game launcher.");
        var start = new ProcessStartInfo(executable) { WorkingDirectory = Directory.GetCurrentDirectory() };
        string[] command = Environment.GetCommandLineArgs();
        if (Path.GetFileName(executable) == "dotnet")
            start.ArgumentList.Add(command[0]);
        foreach (string argument in command.Skip(1))
            if (!removeArguments.Contains(argument, StringComparer.Ordinal))
                start.ArgumentList.Add(argument);
        return start;
    }

    private static Process? StartAfterExit(ProcessStartInfo stock) => Process.Start(pendingRestart ?? stock);

    private static void PatchDisplay(Harmony harmony, Assembly game)
    {
        Type tab = GameType(game, "Gui.SettingsConfig.GraphicsSettingsTab");
        Type saved = GameType(game, "Gui.SettingsConfig.DisplayRevertDialog+Settings");
        var setters = new Dictionary<MethodInfo, MethodInfo>
        {
            [AccessTools.PropertySetter(typeof(Window), nameof(Window.WindowMode))] = HookMethod(nameof(SkipWindowMode)),
            [AccessTools.PropertySetter(typeof(Window), nameof(Window.MonitorIndex))] = HookMethod(nameof(SkipMonitorIndex)),
            [AccessTools.PropertySetter(typeof(Window), nameof(Window.FullScreenMode))] = HookMethod(nameof(SkipScreenMode)),
            [AccessTools.PropertySetter(typeof(Window), nameof(Window.VSync))] = HookMethod(nameof(SkipVSync))
        };

        Install(tab, "ApplySettings", ["_windowMode", "_monitorIndex", "_fullscreenMode", "_vsyncMode"]);
        Install(saved, "Apply", ["WindowMode", "MonitorIndex", "FullScreenMode", "VSync"]);

        void Install(Type type, string name, string[] fields)
        {
            MethodInfo target = RequiredMethod(type, name, []);
            DisplayFields.Add(type, fields.Select(field => AccessTools.DeclaredField(type, field)
                ?? throw new MissingFieldException(type.FullName, field)).ToArray());
            CallReplacements.Add(target, setters);
            Patch(harmony, target, prefix: nameof(ApplyDisplay), transpiler: nameof(RewriteCalls));
        }
    }

    private static void ApplyDisplay(object __instance)
    {
        FieldInfo[] fields = DisplayFields[__instance.GetType()];
        var mode = (WindowMode)fields[0].GetValue(__instance)!;
        var monitor = (int)fields[1].GetValue(__instance)!;
        var screen = (ScreenMode)fields[2].GetValue(__instance)!;
        var vsync = (VSyncMode)fields[3].GetValue(__instance)!;
        Window window = App.Window;
        if (!MacPlatform.TryApplyDisplaySettings(window, mode, monitor, screen, vsync))
        {
            window.WindowMode = mode;
            window.MonitorIndex = monitor;
            window.FullScreenMode = screen;
            window.VSync = vsync;
        }
    }

    // The prefix applies these four properties as one native display transition.
    private static void SkipWindowMode(Window window, WindowMode value) { }
    private static void SkipMonitorIndex(Window window, int value) { }
    private static void SkipScreenMode(Window window, ScreenMode value) { }
    private static void SkipVSync(Window window, VSyncMode value) { }

    private static void PatchCallers(Harmony harmony, IEnumerable<MethodBase> targets, MethodInfo original,
        MethodInfo replacement, string callerType)
    {
        bool found = false;
        foreach (MethodBase target in targets)
        {
            if (!PatchProcessor.GetOriginalInstructions(target).Any(instruction => instruction.Calls(original)))
                continue;
            ReplaceCall(harmony, target, original, replacement);
            found = true;
        }
        if (!found)
            throw new MissingMethodException($"{callerType} does not call {original}.");
    }

    private static void ReplaceCall(Harmony harmony, MethodBase target, MethodInfo original, MethodInfo replacement)
    {
        CallReplacements.Add(target, new() { [original] = replacement });
        Patch(harmony, target, transpiler: nameof(RewriteCalls));
    }

    private static IEnumerable<CodeInstruction> RewriteCalls(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        Dictionary<MethodInfo, MethodInfo> replacements = CallReplacements[original];
        var found = new HashSet<MethodInfo>();
        foreach (CodeInstruction instruction in instructions)
        {
            if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) &&
                instruction.operand is MethodInfo method && replacements.TryGetValue(method, out MethodInfo? replacement))
            {
                found.Add(method);
                instruction.opcode = OpCodes.Call;
                instruction.operand = replacement;
            }
            yield return instruction;
        }
        if (found.Count != replacements.Count)
            throw new InvalidOperationException($"A required call was missing from {original.DeclaringType}.{original.Name}.");
    }

    private static void Patch(Harmony harmony, MethodBase target, string? prefix = null, string? postfix = null, string? transpiler = null) =>
        harmony.Patch(target, Hook(prefix), Hook(postfix), Hook(transpiler));

    private static HarmonyMethod? Hook(string? name) => name is null ? null : new HarmonyMethod(HookMethod(name));
    private static MethodInfo HookMethod(string name) => AccessTools.DeclaredMethod(typeof(MacGamePatches), name);
    private static Type GameType(Assembly game, string name) => game.GetType("Cosmoteer." + name, throwOnError: true)!;

    internal static MethodInfo RequiredMethod(Type type, string name, Type[] parameters) =>
        AccessTools.DeclaredMethod(type, name, parameters) ?? throw new MissingMethodException(type.FullName, name);
}
