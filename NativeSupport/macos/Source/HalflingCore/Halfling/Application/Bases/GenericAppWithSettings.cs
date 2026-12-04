using System;
using System.IO;
using Halfling.Geometry;
using Halfling.IO;
using Halfling.Logging;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Windows;

namespace Halfling.Application.Bases;

/// <summary>
/// Extends GenericApp to load basic settings from a settings file.
/// </summary>
public abstract class GenericAppWithSettings : GenericApp
{
	/// <summary>
	/// Stores the initial application settings.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class InitAppSettings
	{
		[Serialize(Optional = true)]
		public InitWindowSettings Window = new InitWindowSettings();

		[Serialize(Optional = true)]
		public DebugMode DebugMode;

		[Serialize(Optional = true)]
		public AppPreferences Preferences = new AppPreferences();
	}

	/// <summary>
	/// Stores the initial Window settings.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class InitWindowSettings
	{
		[Serialize(Optional = true)]
		public WindowMode Mode = WindowMode.BorderlessFullScreen;

		[Serialize(Optional = true)]
		public IntVector2 WindowedLocation = IntVector2.Zero;

		[Serialize(Optional = true)]
		public IntVector2 WindowedSize = new IntVector2(800, 600);

		[Serialize(Optional = true)]
		public bool Maximized;

		[Serialize(Optional = true)]
		public IntVector2 FullscreenResolution = IntVector2.Zero;

		[Serialize(Optional = true)]
		public int FullscreenRefreshRate;

		[Serialize(Optional = true)]
		public VSyncMode VSync = VSyncMode.OnDoubleBuffered;

		[Serialize(Optional = true)]
		public AntialiasMode AntialiasMode = AntialiasMode.None;

		[Serialize(Optional = true)]
		public int AdapterIndex;

		[Serialize(Optional = true)]
		public int MonitorIndex;

		[Serialize(Optional = true)]
		public float LimitFps;

		[Serialize(Optional = true)]
		public float LimitFpsUnfocused;
	}

	private InitAppSettings _initAppSettings;

	protected bool _dontSaveSettings;

	/// <summary>
	/// Gets the file used to load the application settings.
	/// </summary>
	public OTFile SettingsFile { get; private set; }

	/// <summary>
	/// Shuts down the application.
	/// </summary>
	protected override void Dispose(bool disposing)
	{
		try
		{
			if (disposing && !_dontSaveSettings && SettingsFile != null && App.Window != null && App.ObjectTextSerializer != null)
			{
				SaveSettings();
			}
		}
		finally
		{
			base.Dispose(disposing);
		}
	}

	/// <summary>
	/// Saves the application settings.
	/// </summary>
	public virtual void SaveSettings()
	{
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/WindowedLocation", App.Window.WindowedLocation);
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/WindowedSize", App.Window.WindowedSize);
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/Maximized", App.Window.IsMaximized);
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/Mode", App.Window.WindowMode);
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/FullscreenResolution", App.Window.FullScreenMode.Resolution);
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/FullscreenRefreshRate", App.Window.FullScreenMode.RefreshRate);
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/VSync", App.Window.VSync);
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/AntialiasMode", App.Window.AntialiasMode);
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/AdapterIndex", App.Window.AdapterIndex);
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/MonitorIndex", App.Window.MonitorIndex);
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/LimitFps", App.Window.FpsLimit.GetValueOrDefault());
		App.ObjectTextSerializer.WriteToPath(SettingsFile, "Window/LimitFpsUnfocused", App.Window.UnfocusedFpsLimit.GetValueOrDefault());
		if (App.Director != null)
		{
			App.ObjectTextSerializer.WriteToPath(SettingsFile, "DebugMode", App.Director.DebugMode);
		}
		if (App.Preferences != null)
		{
			App.ObjectTextSerializer.WriteToPath(SettingsFile, "Preferences", App.Preferences);
		}
		SettingsFile.Format(OTFormatters.HumanReadable);
		FilePath path = (FilePath?)GetSettingsFilePath();
		Directory.CreateDirectory(path.Directory);
		try
		{
			SettingsFile.SaveAs(path);
		}
		catch (Exception ex)
		{
			Logger.Log("Error saving log file: " + ex);
		}
		Logger.Log("Saved app settings.");
	}

	/// <summary>
	/// Loads the AppPreferences object. By default it returns null, meaning that App.Preferences will be null.
	/// </summary>
	protected override AppPreferences LoadAppPreferences()
	{
		FilePath path = (FilePath?)GetSettingsFilePath();
		SettingsFile = GetSettingsFile(path);
		_initAppSettings = App.ObjectTextSerializer.Read<InitAppSettings>(SettingsFile);
		Logger.Log("Loaded app settings.");
		return _initAppSettings.Preferences;
	}

	/// <summary>
	/// Returns the path to the settings file.
	/// </summary>
	protected virtual string GetSettingsFilePath()
	{
		return "settings.rules";
	}

	/// <summary>
	/// Returns the OTFile that stores the application settings.
	/// </summary>
	protected virtual OTFile GetSettingsFile(FilePath path)
	{
		if (File.Exists(path))
		{
			return new OTFile(path);
		}
		return new OTFile();
	}

	/// <summary>
	/// Returns the location of the Window.
	/// </summary>
	protected override IntVector2 GetWindowWindowedLocation()
	{
		return _initAppSettings.Window.WindowedLocation;
	}

	/// <summary>
	/// Returns the size of the Window.
	/// </summary>
	protected override IntVector2 GetWindowWindowedSize()
	{
		return _initAppSettings.Window.WindowedSize;
	}

	/// <summary>
	/// Returns whether the Window is maximized.
	/// </summary>
	protected override bool GetWindowMaximized()
	{
		return _initAppSettings.Window.Maximized;
	}

	/// <summary>
	/// Returns the antialias mode.
	/// </summary>
	protected override AntialiasMode GetWindowAntialiasMode()
	{
		return _initAppSettings.Window.AntialiasMode;
	}

	/// <summary>
	/// Returns the resolution and refresh rate to use when in exclusive full-screen mode.
	/// </summary>
	protected override ScreenMode GetWindowFullScreenMode()
	{
		return new ScreenMode(_initAppSettings.Window.FullscreenResolution, _initAppSettings.Window.FullscreenRefreshRate);
	}

	/// <summary>
	/// Returns whether and how rendering is synchronized with the vertical refresh rate.
	/// </summary>
	protected override VSyncMode GetWindowVSync()
	{
		return _initAppSettings.Window.VSync;
	}

	/// <summary>
	/// Returns how the game window will be displayed.
	/// </summary>
	protected override WindowMode GetWindowMode()
	{
		return _initAppSettings.Window.Mode;
	}

	/// <summary>
	/// Returns a number indicating which GPU device is used to render the game.
	/// </summary>
	protected override int GetWindowAdapterIndex()
	{
		return _initAppSettings.Window.AdapterIndex;
	}

	/// <summary>
	/// Returns a number indicating which monitor the game will render on when in ExclusiveFullScreen or BorderlessFullScreen modes.
	/// </summary>
	protected override int GetWindowMonitorIndex()
	{
		return _initAppSettings.Window.MonitorIndex;
	}

	/// <summary>
	/// Outputs the maximum number of frames that should be executed every second, or null to have no limit.
	/// </summary>
	protected override void GetWindowFpsLimits(out float? fpsLimit, out float? unfocusedFpsLimit)
	{
		fpsLimit = ((_initAppSettings.Window.LimitFps != 0f) ? new float?(_initAppSettings.Window.LimitFps) : ((float?)null));
		unfocusedFpsLimit = ((_initAppSettings.Window.LimitFpsUnfocused != 0f) ? new float?(_initAppSettings.Window.LimitFpsUnfocused) : ((float?)null));
	}

	/// <summary>
	/// Returns the level of debug output.
	/// </summary>
	protected override DebugMode GetDirectorDebugMode()
	{
		return _initAppSettings.DebugMode;
	}

	/// <summary>
	/// Called when an exception is thrown that was not caught by the application.
	/// </summary>
	protected override void OnUnhandledException(Exception ex)
	{
		_dontSaveSettings = true;
		base.OnUnhandledException(ex);
	}
}
