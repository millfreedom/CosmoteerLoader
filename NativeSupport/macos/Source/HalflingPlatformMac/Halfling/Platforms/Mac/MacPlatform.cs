using System;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Security.Cryptography;
using System.Text;
using Halfling.Audio;
using Halfling.Audio.Mac;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Mac;
using Halfling.IO;
using Halfling.Input;
using Halfling.Input.Mac;
using Halfling.Logging;
using Halfling.Windows;
using Halfling.Windows.Mac;

namespace Halfling.Platforms.Mac;

public sealed class MacPlatform : Platform
{
    private readonly Lazy<MachineID> _machineId = new(CreateMachineID);
    private readonly Lazy<SystemInfo> _systemInfo = new(CreateSystemInfo);
    private readonly MacDialogs _dialogs = new();

    public static Action<Type> PrepareGraphicsArray { get; set; }

    public override MachineID MachineID => _machineId.Value;

    public static bool SupportsMultiplayerCpu =>
        RuntimeInformation.ProcessArchitecture == Architecture.Arm64 || Sse2.IsSupported;

    public static ProcessStartInfo CreateSteamClientStartInfo(string uri)
    {
        var start = new ProcessStartInfo("/usr/bin/open") { UseShellExecute = false };
        start.ArgumentList.Add(uri);

        // A cold Steam launch must not associate Steam's own helper processes with the game.
        start.Environment.Remove("SteamAppId");
        start.Environment.Remove("SteamGameId");
        start.Environment.Remove("SteamOverlayGameId");
        return start;
    }

    public MacDialogs DesktopDialogs => _dialogs;

    public static void MoveFileToTrash(string path) => MacDialogs.MoveFileToTrash(path);

    public override Window CreateWindow(
        WindowMode windowMode = WindowMode.ResizableWindow,
        IntVector2 windowedLocation = default, IntVector2 windowedSize = default,
        ScreenMode fullScreenMode = default, bool maximized = false,
        VSyncMode vSync = VSyncMode.Off, AntialiasMode antialiasMode = default,
        int adapterIndex = 0, int monitorIndex = 0,
        string caption = "Halfling Application", string iconFile = null,
        bool gfxDebug = false, bool autoHighPerfGpu = true, string featureLevel = null)
    {
        return new SdlWindow(windowMode, windowedLocation, windowedSize, fullScreenMode,
            maximized, vSync, antialiasMode, adapterIndex, monitorIndex, caption, iconFile,
            ignoreDisplayDpi: false, gfxDebug, autoHighPerfGpu, featureLevel);
    }

    public override GraphicsManager CreateGraphicsManager(Window window)
    {
        return new MetalGraphicsManager((SdlWindow)window, Environment.CurrentDirectory);
    }

    public override InputManager CreateInputManager(Window window)
    {
        return new SdlInputManager((SdlWindow)window);
    }

    public override AudioManager CreateAudioManager()
    {
        return new SdlAudioManager();
    }

    public static string ResolveAssetPath(string path) => MacAssetPaths.Resolve(path);

    public static bool TryApplyDisplaySettings(Window window, WindowMode mode, int monitorIndex,
        ScreenMode fullScreenMode, VSyncMode vsync)
    {
        if (window is not SdlWindow native)
            return false;
        native.ApplyDisplaySettings(mode, monitorIndex, fullScreenMode, vsync);
        return true;
    }

    public static IntVector2 GetMonitorDesktopResolution(Window window, int monitorIndex) =>
        window is SdlWindow native ? native.GetMonitorDesktopResolution(monitorIndex) : window.GetMonitorDesktopBounds(monitorIndex).Size;

    public static bool TryGetDequeuedImeComposition(Keyboard keyboard, out string text, out int caretIndex)
    {
        if (keyboard is SdlKeyboard { DequeuedComposition: { } composition })
        {
            (text, caretIndex) = composition;
            return true;
        }
        text = string.Empty;
        caretIndex = 0;
        return false;
    }

    public override void ShowError(string message, string details, AbsolutePath logFile = null) =>
        ShowError(message, details, logFile, null, null);

    public void ShowError(string message, string details, AbsolutePath logFile,
        string recoveryButtonText, Action recover)
    {
        try
        {
            _dialogs.ShowError(message, details, logFile, recoveryButtonText, recover);
            return;
        }
        catch (Exception dialogError)
        {
            Logger.LogError("Error displaying the macOS crash dialog: " + dialogError);
        }

        var text = new StringBuilder(message);
        if (!string.IsNullOrEmpty(details))
            text.AppendLine().AppendLine().Append(details);
        if (logFile != null)
            text.AppendLine().AppendLine().Append(logFile);

        Console.Error.WriteLine(text);
    }

    public override SystemInfo GetSystemInfo() => _systemInfo.Value;

    private static SystemInfo CreateSystemInfo()
    {
        int logical = MacSystem.Query<int>("hw.logicalcpu") ?? Environment.ProcessorCount;
        int physical = MacSystem.Query<int>("hw.physicalcpu") ?? logical;
        (string name, ulong dedicatedMemory, string driverVersion) gpu = default;
        try
        {
            gpu = MacSystem.GetGraphicsInfo();
        }
        catch (Exception ex)
        {
            Logger.Log("Failed to query Metal graphics information: " + ex);
        }
        return new SystemInfo("macOS", RuntimeInformation.OSArchitecture.ToString(),
            MacSystem.QueryString("kern.osproductversion") ?? Environment.OSVersion.VersionString,
            MacSystem.QueryString("machdep.cpu.brand_string") ?? RuntimeInformation.ProcessArchitecture.ToString(),
            logical, physical, MacSystem.Query<ulong>("hw.memsize") ?? 0,
            gpu.name, gpu.dedicatedMemory, gpu.driverVersion, null);
    }

    public override string GetClipboardText() => MacClipboard.GetText();

    public override void SetClipboardText(string text) => MacClipboard.SetText(text);

    public override TextureData GetClipboardImage() => MacClipboard.GetImage();

    public override void SetClipboardImage(TextureData image) => MacClipboard.SetImage(image);

    public override bool TryGetSpecialFolder(SpecialFolder specialFolder, out AbsolutePath path)
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string applicationSupport = Path.Combine(home, "Library", "Application Support");
        string folder = specialFolder switch
        {
            SpecialFolder.UserHome => home,
            SpecialFolder.Desktop => Path.Combine(home, "Desktop"),
            SpecialFolder.Documents => Path.Combine(home, "Documents"),
            SpecialFolder.Downloads => Path.Combine(home, "Downloads"),
            SpecialFolder.Music => Path.Combine(home, "Music"),
            SpecialFolder.Pictures => Path.Combine(home, "Pictures"),
            SpecialFolder.ProgramFiles => "/Applications",
            SpecialFolder.LocalAppData => Path.Combine(home, "Library", "Caches"),
            SpecialFolder.RoamingAppData or SpecialFolder.SavedGames => applicationSupport,
            SpecialFolder.Temp => Path.GetTempPath(),
            _ => null,
        };
        path = folder == null ? null : new AbsolutePath(folder);
        return path != null;
    }

    public override string GetDebugText() => "macOS / SDL2 / Metal";

    public override void LogPlatformSpecificExceptionInfo(Exception ex)
    {
        PlatformExceptionType type = GetPlatformExceptionType(ex);
        if (type != PlatformExceptionType.None)
            Logger.Log($"macOS platform error: {type}. Video adapter: {GetSystemInfo().VideoAdapterName}.");
    }

    public override PlatformExceptionType GetPlatformExceptionType(Exception ex)
    {
        if (ex is OutOfMemoryException or MetalCommandException { IsOutOfMemory: true })
            return PlatformExceptionType.OutOfMemory;
        if (ex is MetalCommandException { IsGpuFault: true })
            return PlatformExceptionType.GpuCrash;
        if (ex is AggregateException aggregate)
        {
            foreach (Exception inner in aggregate.InnerExceptions)
            {
                PlatformExceptionType type = GetPlatformExceptionType(inner);
                if (type != PlatformExceptionType.None)
                    return type;
            }
            return PlatformExceptionType.None;
        }
        return ex.InnerException == null ? PlatformExceptionType.None : GetPlatformExceptionType(ex.InnerException);
    }

    private static MachineID CreateMachineID()
    {
        string id = MacSystem.GetPlatformUuid() ?? $"{Environment.MachineName}:{Environment.UserName}";
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes("Halfling/macOS/" + id));
        return new MachineID(BinaryPrimitives.ReadUInt64LittleEndian(hash),
            BinaryPrimitives.ReadUInt64LittleEndian(hash.AsSpan(8)));
    }
}
