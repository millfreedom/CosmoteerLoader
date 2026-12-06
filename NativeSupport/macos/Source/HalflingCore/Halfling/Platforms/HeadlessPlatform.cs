using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Halfling.Audio;
using Halfling.Audio.Null;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Null;
using Halfling.IO;
using Halfling.Input;
using Halfling.Input.Null;
using Halfling.Windows;
using Halfling.Windows.Null;
using NAudio.Wave;

namespace Halfling.Platforms;

/// <summary>
/// A "headless" implementation of Platform that creates no windows, displays no graphics, and plays no audio.
/// </summary>
public class HeadlessPlatform : Platform
{
	private readonly Platform _underlying;

	/// <summary>
	/// Gets an identifier that is probably unique to the machine on which the application is running.
	/// </summary>
	public override MachineID MachineID => _underlying.MachineID;

	public override bool SupportsMultiplayerCpu => _underlying.SupportsMultiplayerCpu;

	/// <summary>
	/// Creates a new HeadlessPlatform on top of the specified underlying Platform object.
	/// </summary>
	public HeadlessPlatform(Platform underlyingPlatform)
	{
		if (underlyingPlatform == null)
		{
			throw new ArgumentNullException("underlyingPlatform");
		}
		_underlying = underlyingPlatform;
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
	public override Window CreateWindow(WindowMode windowMode = WindowMode.ResizableWindow, IntVector2 windowedLocation = default(IntVector2), IntVector2 windowedSize = default(IntVector2), ScreenMode fullScreenMode = default(ScreenMode), bool maximized = false, VSyncMode vSync = VSyncMode.Off, AntialiasMode antialiasMode = (AntialiasMode)0, int adapterIndex = 0, int monitorIndex = 0, string caption = "Halfling Application", string? iconFile = null, bool gfxDebug = false, bool autoHighPerfGpu = true, string? featureLevel = null)
	{
		return new NullWindow(windowMode, windowedLocation, windowedSize, fullScreenMode, maximized, vSync, antialiasMode, adapterIndex, monitorIndex, caption);
	}

	/// <summary>
	/// Creates a GraphicsManager device.
	/// </summary>
	/// <param name="window">Window to which graphics will be rendered.</param>
	public override GraphicsManager CreateGraphicsManager(Window window)
	{
		return new NullGraphicsManager(window);
	}

	/// <summary>
	/// Creates an InputManager device.
	/// </summary>
	public override InputManager CreateInputManager(Window window)
	{
		return new NullInputManager();
	}

	/// <summary>
	/// Creates a AudioManager device.
	/// </summary>
	public override AudioManager CreateAudioManager()
	{
		return new NullAudioManager();
	}

	public override WaveStream CreateMp3Reader(Stream stream) => _underlying.CreateMp3Reader(stream);

	public override IDesktopDialogs DesktopDialogs => _underlying.DesktopDialogs;

	public override void MoveFileToTrash(string path) => _underlying.MoveFileToTrash(path);

	/// <summary>
	/// Displays the specified exception to the user.
	/// </summary>
	public override void ShowError(string message, string details, AbsolutePath? logFile = null)
	{
		Console.Error.WriteLine(message);
		Console.Error.WriteLine(details);
	}

	/// <summary>
	/// Returns an object containing information about the user's current computer system.
	/// </summary>
	public override SystemInfo GetSystemInfo()
	{
		return _underlying.GetSystemInfo();
	}

	/// <summary>
	/// Returns the text currently on the operating system's clipboard, or null if there is no text on the clipboard.
	/// </summary>
	public override string? GetClipboardText()
	{
		return _underlying.GetClipboardText();
	}

	/// <summary>
	/// Puts the specified text onto the operating system's clipboard.
	/// </summary>
	public override void SetClipboardText(string text)
	{
		_underlying.SetClipboardText(text);
	}

	/// <summary>
	/// Returns the image currently on the operating system's clipboard, or null if there is no image on the clipboard.
	/// </summary>
	public override TextureData? GetClipboardImage()
	{
		return _underlying.GetClipboardImage();
	}

	/// <summary>
	/// Puts the specified image into the operating system's clipboard.
	/// </summary>
	public override void SetClipboardImage(TextureData image)
	{
		_underlying.SetClipboardImage(image);
	}

	/// <summary>
	/// Returns the path of the specified special operating system folder.
	/// </summary>
	public override bool TryGetSpecialFolder(SpecialFolder specialFolder, [MaybeNullWhen(false)] out AbsolutePath path)
	{
		return _underlying.TryGetSpecialFolder(specialFolder, out path);
	}

	public override string ResolveAssetPath(string path) => _underlying.ResolveAssetPath(path);

	/// <summary>
	/// Gets the debug text to be printed by the Director.
	/// </summary>
	public override string GetDebugText()
	{
		return GetType().Name;
	}
}
