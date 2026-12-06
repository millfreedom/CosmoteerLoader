using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.Input;
using Halfling.Windows;
using NAudio.Wave;

namespace Halfling.Platforms;

/// <summary>
/// The base class that abstracts creation of platform-specific classes and platform-specific functionality.
/// </summary>
public abstract class Platform : IDisposable
{
	private sealed record Registration(
		Func<Platform> Create, Action? AttachParentConsole, Func<int, string?>? CaptureFreezeLog);

	private static readonly ConcurrentDictionary<OSPlatform, Registration> Registrations = new();

	public static void RegisterFactory(OSPlatform os, Func<Platform> factory)
	{
		ArgumentNullException.ThrowIfNull(factory);
		Registrations.AddOrUpdate(os, new Registration(factory, null, null),
			(_, registration) => registration with { Create = factory });
	}

	/// <summary>
	/// Registers the platform factory and services callable before a platform instance is created.
	/// </summary>
	public static void RegisterFactory(OSPlatform os, Func<Platform> factory,
		Action? attachParentConsole, Func<int, string?>? captureFreezeLog)
	{
		ArgumentNullException.ThrowIfNull(factory);
		Registrations[os] = new Registration(factory, attachParentConsole, captureFreezeLog);
	}

	/// <summary>
	/// Attaches the process to the parent console when the platform supports it.
	/// </summary>
	public static void AttachParentConsole()
	{
		if (Registrations.TryGetValue(GetOSPlatform(), out Registration? registration))
		{
			registration.AttachParentConsole?.Invoke();
		}
	}

	/// <summary>
	/// Captures a freeze log through the native backend, or returns null if it provides no capture service.
	/// </summary>
	public static string? CaptureFreezeLog(int processId) =>
		Registrations.TryGetValue(GetOSPlatform(), out Registration? registration)
			? registration.CaptureFreezeLog?.Invoke(processId)
			: null;

	/// <summary>
	/// Gets whether the application is currently running under the Proton compatibility layer.
	/// </summary>
	public static bool IsProton { get; } = Environment.GetEnvironmentVariable("STEAM_COMPAT_DATA_PATH") != null;

	/// <summary>
	/// Gets an identifier that is probably unique to the machine on which the application is running.
	/// </summary>
	public abstract MachineID MachineID { get; }

	/// <summary>
	/// Gets whether the current process architecture supports multiplayer simulation.
	/// </summary>
	public abstract bool SupportsMultiplayerCpu { get; }

	internal TextureCompressionPool? TextureCompressionPool { get; }

	protected Platform()
	{
	}

	protected Platform(int textureCompressionWorkers)
	{
		if (textureCompressionWorkers > 0)
		{
			TextureCompressionPool = new TextureCompressionPool(textureCompressionWorkers);
			AppDomain.CurrentDomain.ProcessExit += DisposeTextureCompressionOnExit;
		}
	}

	/// <summary>
	/// Creates a Platform instance using the factory registered for the specified operating system.
	/// </summary>
	public static Platform Create(OSPlatform os)
	{
		if (Registrations.TryGetValue(os, out Registration? registration))
		{
			return registration.Create();
		}
		throw new NotSupportedException($"No platform factory is registered for {os}.");
	}

	/// <summary>
	/// Creates the Platform instance for the current automatically-detected operating system.
	/// </summary>
	public static Platform Create()
	{
		return Create(GetOSPlatform());
	}

	/// <summary>
	/// Returns the OSPlatform object for the current operating system.
	/// </summary>
	public static OSPlatform GetOSPlatform()
	{
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return OSPlatform.Windows;
		}
		if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
		{
			return OSPlatform.OSX;
		}
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
		{
			return OSPlatform.Linux;
		}
		if (RuntimeInformation.IsOSPlatform(OSPlatform.FreeBSD))
		{
			return OSPlatform.FreeBSD;
		}
		throw new InvalidOperationException("Unable to determins the OSPlatform for the current operating system.");
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this Platform.
	/// </summary>
	public void Dispose()
	{
		if (TextureCompressionPool != null)
		{
			TextureCompressionPool.Dispose();
			AppDomain.CurrentDomain.ProcessExit -= DisposeTextureCompressionOnExit;
		}
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

	// Some startup and crash paths call Environment.Exit directly.
	private void DisposeTextureCompressionOnExit(object? sender, EventArgs e) => TextureCompressionPool?.Dispose();

	/// <summary>
	/// Releases any unmanaged resources allocated by this Platform.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
	}

	/// <summary>
	/// Creates a Window device.
	/// </summary>
	/// <param name="windowMode">How the game window will be displayed.</param>
	/// <param name="windowedLocation">Location of the upper-left corner on the desktop when in windowed mode.</param>
	/// <param name="windowedSize">Size of the client (rendering) area when in windowed mode.</param>
	/// <param name="fullScreenMode">Display resolution and refresh rate to use when rendering in fullscreen. If ScreenMode.Default, or any non-supported mode, then the current mode will be used.</param>
	/// <param name="maximized">Whether the window is maximized. This only has an effect if resizable is true.</param>
	/// <param name="vSync">Whether and how the application's rendering is synchronized to the monitor's refresh rate.</param>
	/// <param name="antialiasMode">The type of antialiasing to use.</param>
	/// <param name="adapterIndex">A number indicating which GPU device is used to render the game.</param>
	/// <param name="monitorIndex">A number indicating which monitor the game will render on when in ExclusiveFullScreen or BorderlessFullScreen modes.</param>
	/// <param name="caption">Titlebar caption.</param>
	/// <param name="iconFile">File with which to create window icon. Empty string or null for default icon.</param>
	/// <param name="gfxDebug">If true, a slower, debug version of the graphics device will be used that produces more debug output.</param>
	/// <param name="autoHighPerfGpu">If true, the application will be configured to automatically use the high-performance GPU if necessary.</param>
	/// <param name="featureLevel">If not null, requests that a specific GPU feature level be used.</param>
	public abstract Window CreateWindow(WindowMode windowMode = WindowMode.ResizableWindow, IntVector2 windowedLocation = default(IntVector2), IntVector2 windowedSize = default(IntVector2), ScreenMode fullScreenMode = default(ScreenMode), bool maximized = false, VSyncMode vSync = VSyncMode.Off, AntialiasMode antialiasMode = (AntialiasMode)0, int adapterIndex = 0, int monitorIndex = 0, string caption = "Halfling Application", string? iconFile = null, bool gfxDebug = false, bool autoHighPerfGpu = true, string? featureLevel = null);

	/// <summary>
	/// Creates a GraphicsManager device.
	/// </summary>
	/// <param name="window">Window to which graphics will be rendered.</param>
	public abstract GraphicsManager CreateGraphicsManager(Window window);

	/// <summary>
	/// Creates an InputManager device.
	/// </summary>
	public abstract InputManager CreateInputManager(Window window);

	/// <summary>
	/// Creates a AudioManager device.
	/// </summary>
	public abstract AudioManager CreateAudioManager();

	public virtual WaveStream CreateMp3Reader(Stream stream) =>
		throw new PlatformNotSupportedException("This platform does not provide an MP3 decoder.");

	public virtual IDesktopDialogs DesktopDialogs =>
		throw new PlatformNotSupportedException("This platform does not provide desktop dialogs.");

	/// <summary>
	/// Moves a file to the operating system's recoverable Trash or Recycle Bin.
	/// </summary>
	public virtual void MoveFileToTrash(string path) =>
		throw new PlatformNotSupportedException("This platform does not provide a desktop Trash.");

	/// <summary>
	/// Displays the specified exception to the user.
	/// </summary>
	public abstract void ShowError(string message, string details, AbsolutePath? logFile = null);

	/// <summary>
	/// Displays an error with an optional action the user can take to recover.
	/// </summary>
	public virtual void ShowError(string message, string details, AbsolutePath? logFile,
		string recoveryButtonText, Action recover) => ShowError(message, details, logFile);

	/// <summary>
	/// Returns an object containing information about the user's current computer system.
	/// </summary>
	public abstract SystemInfo GetSystemInfo();

	/// <summary>
	/// Returns the text currently on the operating system's clipboard, or null if there is no text on the clipboard.
	/// </summary>
	public abstract string? GetClipboardText();

	/// <summary>
	/// Puts the specified text onto the operating system's clipboard.
	/// </summary>
	public abstract void SetClipboardText(string text);

	/// <summary>
	/// Returns the image currently on the operating system's clipboard, or null if there is no image on the clipboard.
	/// </summary>
	public abstract TextureData? GetClipboardImage();

	/// <summary>
	/// Puts the specified image into the operating system's clipboard.
	/// </summary>
	public abstract void SetClipboardImage(TextureData image);

	/// <summary>
	/// Returns the path of the specified special operating system folder.
	/// </summary>
	public abstract bool TryGetSpecialFolder(SpecialFolder specialFolder, [MaybeNullWhen(false)] out AbsolutePath path);

	/// <summary>
	/// Returns the path of the specified special operating system folder.
	/// </summary>
	public AbsolutePath GetSpecialFolder(SpecialFolder specialFolder)
	{
		if (TryGetSpecialFolder(specialFolder, out AbsolutePath ret))
		{
			return ret;
		}
		throw new NotSupportedException($"The operating system does not support the '{specialFolder}' special folder.");
	}

	/// <summary>
	/// Resolves the path of an existing asset for reading.
	/// </summary>
	public virtual string ResolveAssetPath(string path) => path;

	/// <summary>
	/// Gets the debug text to be printed by the Director.
	/// </summary>
	public abstract string GetDebugText();

	/// <summary>
	/// Logs any platform-specific information about the specified exception.
	/// </summary>
	public virtual void LogPlatformSpecificExceptionInfo(Exception ex)
	{
	}

	/// <summary>
	/// Returns the PlatformExceptionType that corresponds to the specified Exception,
	/// which may or may not be an exception thrown by platform-specific code.
	/// </summary>
	public virtual PlatformExceptionType GetPlatformExceptionType(Exception ex)
	{
		return PlatformExceptionType.None;
	}
}
