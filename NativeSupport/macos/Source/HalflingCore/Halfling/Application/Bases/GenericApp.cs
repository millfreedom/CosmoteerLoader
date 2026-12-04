using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Audio;
using Halfling.Audio.Null;
using Halfling.Developer;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.IO;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Platforms;
using Halfling.Random;
using Halfling.Scripting;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;
using Halfling.Timing;
using Halfling.Windows;
using HalflingCore.Properties;

namespace Halfling.Application.Bases;

/// <summary>
/// Generic base class for quickly creating Halfling applications.
/// </summary>
public abstract class GenericApp : AppState, IDisposable
{
	/// <summary>
	/// Specifies what colorblind filter should be applied.
	/// </summary>
	public enum ColorblindFilterMode
	{
		/// <summary>
		/// No colorblind filter should be applied; the game should be rendered normally.
		/// </summary>
		None,
		/// <summary>
		/// The game should be rendered using a filter that emulates Protanopia.
		/// </summary>
		Protanopia,
		/// <summary>
		/// The game should be rendered using a filter that emulates Deuteranopia.
		/// </summary>
		Deuteranopia,
		/// <summary>
		/// The game should be rendered using a filter that emulates Tritanopia.
		/// </summary>
		Tritanopia,
		/// <summary>
		/// The game should be rendered using a filter that emulates Achromatopsia.
		/// </summary>
		Achromatopsia
	}

	private bool _disposed;
	private readonly Thread _applicationThread = Thread.CurrentThread;

	protected AbsolutePath _logFilePath;

	protected StreamWriter _logFile;

	private Exception? _unhandledException;

	private Shader? _colorblindFilterShader;

	/// <summary>
	/// Gets the working directory current at the time the application was launched.
	/// </summary>
	public AbsolutePath InitWorkingDirectory { get; }

	/// <summary>
	/// Gets or sets a colorblind filter to apply to the rendered graphics to simulate colorblindness.
	/// </summary>
	public ColorblindFilterMode ColorblindFilter
	{
		get;
		set
		{
			if (App.Director == null)
			{
				throw new InvalidOperationException("Cannot set colorblind filter without a Director.");
			}
			if (value != field)
			{
				field = value;
				if (field != ColorblindFilterMode.None)
				{
					App.Director.DrawEnded += OnDrawColorblindFilter;
				}
				else
				{
					App.Director.DrawEnded -= OnDrawColorblindFilter;
				}
			}
		}
	}

	/// <summary>
	/// Invoked when the application is about to exit.
	/// </summary>
	public event EventHandler<EventArgs>? Exiting;

	/// <summary>
	/// Creates the GenericApp instance.
	/// </summary>
	protected GenericApp()
	{
		if (!Debugger.IsAttached)
		{
			AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
			TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
		}
		InitWorkingDirectory = new AbsolutePath(".");
		App.Setters.Platform = CreatePlatform();
		SetupDirectories();
		SetupLogging();
		Logger.Log(App.Platform.GetSystemInfo().ToString());
		App.Setters.BinarySerializer = CreateBinarySerializer();
		App.Setters.ObjectTextSerializer = CreateObjectTextSerializer();
		App.Setters.ObjectBitsSerializer = CreateObjectBitsSerializer();
		App.Setters.Preferences = LoadAppPreferences();
		OnPreferencesLoaded();
		App.Setters.Window = CreateWindow();
		App.Setters.Clock = CreateClock();
		App.Setters.Graphics = CreateGraphicsManager();
		App.Setters.Audio = CreateAudioManager();
		App.Setters.Input = CreateInputManager();
		if (App.ObjectTextSerializer != null)
		{
			App.ObjectTextSerializer.RegisterCustomSerializer(App.Window.Cursors);
			App.ObjectTextSerializer.RegisterCustomDeserializer(App.Window.Cursors);
			App.ObjectTextSerializer.RegisterCustomSerializer(App.Graphics.Textures);
			App.ObjectTextSerializer.RegisterCustomDeserializer(App.Graphics.Textures);
			App.ObjectTextSerializer.RegisterCustomSerializer(App.Graphics.Shaders);
			App.ObjectTextSerializer.RegisterCustomDeserializer(App.Graphics.Shaders);
			App.ObjectTextSerializer.RegisterCustomDeserializer(App.Graphics.Fonts);
			App.ObjectTextSerializer.RegisterCustomSerializer(App.Audio.Sounds);
			App.ObjectTextSerializer.RegisterCustomDeserializer(App.Audio.Sounds);
		}
		Font.Default = CreateDefaultFont();
		App.Setters.Director = CreateDirector();
		if (App.Director != null)
		{
			App.Director.DefaultCursor = CreateDefaultCursor();
		}
		App.Setters.Rand = CreateRand();
		App.Setters.Scripts = CreateScriptManager();
		RegisterCustomSerializersAndDeserializers();
		if (ShouldCreateDeveloperTools())
		{
			App.Setters.Dev = CreateDeveloperTools();
			if (App.Dev != null)
			{
				App.Director?.PushDevState(App.Dev);
			}
		}
	}

	/// <summary>
	/// Shuts down the application.
	/// </summary>
	public void Dispose()
	{
		GC.SuppressFinalize(this);
		Dispose(disposing: true);
	}

	/// <summary>
	/// Shuts down the application.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
		if (_disposed)
		{
			return;
		}
		if (disposing)
		{
			if (Font.Default != null)
			{
				App.Graphics.BeginDraw();
				Font.Default.Dispose();
				Font.Default = null;
				App.Graphics.EndDraw();
				Logger.Log("Disposed default font.");
			}
			App.Audio?.Dispose();
			App.Setters.Audio = null;
			Logger.Log("Disposed audio manager.");
			App.Clock?.Dispose();
			App.Setters.Clock = null;
			Logger.Log("Disposed clock.");
			App.Input?.Dispose();
			App.Setters.Input = null;
			Logger.Log("Disposed input manager.");
			App.Graphics?.Dispose();
			App.Setters.Graphics = null;
			Logger.Log("Disposed graphics manager.");
			App.Window?.Close();
			App.Setters.Window = null;
			Logger.Log("Disposed window.");
			App.Platform?.Dispose();
			App.Setters.Platform = null;
			Logger.Log("Disposed platform interface.");
			if (_logFile != null)
			{
				Logger.Log("Closing log output file...");
				Logger.CancelConsoleInterception();
				Logger.Flush();
				Logger.UnregisterLogOutputWriter(_logFile);
				_logFile.Close();
				_logFile = null;
			}
		}
		_disposed = true;
	}

	/// <summary>
	/// Should be called immediately after constructing the GenericApp object to run the application.
	/// </summary>
	public void ApplicationMain(string[] args)
	{
		if (args == null)
		{
			throw new ArgumentNullException("args");
		}
		App.Window.RunGameLoop(args, ApplicationMainIterator());
		Logger.Log("Main game loop ended. Exiting app...");
		OnExiting();
		Exiting?.Invoke(this, EventArgs.Empty);
		Dispose();
	}

	/// <summary>
	/// Allows the implementing application to create any game-specific directories as necessary.
	/// This will be called immediately after the Platform object is created.
	/// </summary>
	protected virtual void SetupDirectories()
	{
	}

	/// <summary>
	/// When not overridden, sets up logging to intercept console IO and output all logs to a "log.txt" file.
	/// </summary>
	protected virtual void SetupLogging()
	{
		_logFilePath = (AbsolutePath?)GetLogFilePath();
		try
		{
			_logFile = Logger.SetupLogOutputFile(_logFilePath);
		}
		catch (Exception ex)
		{
			Logger.Log("Error initializing logging: " + ex);
		}
		Logger.SetupConsoleInterception();
		Logger.Log("Logging successful initialized.");
		if (Platform.IsProton)
		{
			Logger.Log("PROCESS IS RUNNING ON PROTON.");
			LogWineInfo();
		}
		Logger.Log($".NET Runtime Version: {Environment.Version}");
		Logger.Log("Running as a " + (Environment.Is64BitProcess ? "64" : "32") + "-bit process.");
		Logger.Log($"Locale: {CultureInfo.CurrentCulture}");
		Logger.Log($"Language: {CultureInfo.CurrentUICulture}");
		Logger.Log("Executable path: " + Process.GetCurrentProcess().MainModule.FileName);
	}

	/// <summary>
	/// Logs the version of Wine and whether it exports QueueUserAPC2, to help with diagnosing Wine-specific problems.
	/// If QueueUserAPC2 exists then the .NET runtime (9+) will use "special user-mode APCs" to suspend threads for garbage collection,
	/// but (at least as of 2026) Wine accepts those without ever delivering them to a running thread. That means that any managed loop
	/// which has no GC safe point and that waits on another thread can freeze the entire process forever. (See remarks on FixedSizePool.)
	/// </summary>
	private unsafe static void LogWineInfo()
	{
		try
		{
			if (NativeLibrary.TryLoad("ntdll.dll", out var ntdll) && NativeLibrary.TryGetExport(ntdll, "wine_get_version", out var getVersion))
			{
				Logger.Log("Wine version: " + Marshal.PtrToStringAnsi((nint)((delegate* unmanaged[Cdecl]<sbyte*>)getVersion)()));
			}
			else
			{
				Logger.Log("Wine version: (unknown)");
			}
			bool hasQueueUserApc2 = NativeLibrary.TryLoad("kernel32.dll", out var kernel32) && NativeLibrary.TryGetExport(kernel32, "QueueUserAPC2", out var _);
			Logger.Log($"Wine exports QueueUserAPC2: {hasQueueUserApc2}");
		}
		catch (Exception ex)
		{
			Logger.Log("Failed to get Wine info: " + ex.Message);
		}
	}

	/// <summary>
	/// Returns the filepath for the log file.
	/// </summary>
	protected virtual string GetLogFilePath()
	{
		return "log.txt";
	}

	/// <summary>
	/// Creates the Platform object for the current operating system.
	/// </summary>
	protected virtual Platform CreatePlatform()
	{
		return Platform.Create();
	}

	/// <summary>
	/// Creates the Window.
	/// </summary>
	protected virtual Window CreateWindow()
	{
		Window ret = App.Platform.CreateWindow(GetWindowMode(), GetWindowWindowedLocation(), GetWindowWindowedSize(), GetWindowFullScreenMode(), GetWindowMaximized(), GetWindowVSync(), GetWindowAntialiasMode(), GetWindowAdapterIndex(), GetWindowMonitorIndex(), GetWindowCaption(), GetWindowIconFilePath(), GetWindowGfxDebug(), GetAutoHighPerfGpu(), GetWindowFeatureLevel());
		GetWindowFpsLimits(out var fpsLimit, out var unfocusedFpsLimit);
		ret.FpsLimit = fpsLimit;
		ret.UnfocusedFpsLimit = unfocusedFpsLimit;
		Logger.Log("Created window.");
		return ret;
	}

	/// <summary>
	/// Returns the caption to display on the Window.
	/// </summary>
	protected virtual string GetWindowCaption()
	{
		return "Halfling " + GetType().Name + " Application";
	}

	/// <summary>
	/// Returns the location of the upper-left corner of the Window.
	/// </summary>
	protected virtual IntVector2 GetWindowWindowedLocation()
	{
		return new IntVector2(0, 0);
	}

	/// <summary>
	/// Returns the size of the rendering are of the Window.
	/// </summary>
	protected virtual IntVector2 GetWindowWindowedSize()
	{
		return new IntVector2(800, 600);
	}

	/// <summary>
	/// Returns whether the Window will be created maximized.
	/// </summary>
	protected virtual bool GetWindowMaximized()
	{
		return false;
	}

	/// <summary>
	/// Returns the filepath of the icon to display on the Window, or null for no icon.
	/// </summary>
	protected virtual string? GetWindowIconFilePath()
	{
		return null;
	}

	/// <summary>
	/// Returns whether a debug graphics device should be used.
	/// </summary>
	protected virtual bool GetWindowGfxDebug()
	{
		return false;
	}

	/// <summary>
	/// Returns whether the application will be configured to automatically use the high-performance GPU if necessary.
	/// </summary>
	protected virtual bool GetAutoHighPerfGpu()
	{
		return true;
	}

	/// <summary>
	/// Returns the GPU feature level to use, or null to use the highest available.
	/// </summary>
	protected virtual string? GetWindowFeatureLevel()
	{
		return null;
	}

	/// <summary>
	/// Creates the GraphicsManager
	/// </summary>
	protected virtual GraphicsManager CreateGraphicsManager()
	{
		GraphicsManager gfx = App.Platform.CreateGraphicsManager(App.Window);
		Logger.Log("Created graphics manager.");
		return gfx;
	}

	/// <summary>
	/// Returns how the game window will be displayed.
	/// </summary>
	protected virtual WindowMode GetWindowMode()
	{
		return WindowMode.ResizableWindow;
	}

	/// <summary>
	/// Returns the resolution and refresh rate to use when in exclusive full-screen mode.
	/// </summary>
	protected virtual ScreenMode GetWindowFullScreenMode()
	{
		return ScreenMode.Default;
	}

	/// <summary>
	/// Returns whether and how rendering is synchronized with the vertical refresh rate.
	/// </summary>
	protected virtual VSyncMode GetWindowVSync()
	{
		return VSyncMode.Off;
	}

	/// <summary>
	/// Returns the type of anti-aliasing to use.
	/// </summary>
	protected virtual AntialiasMode GetWindowAntialiasMode()
	{
		return AntialiasMode.None;
	}

	/// <summary>
	/// Returns a number indicating which GPU device is used to render the game.
	/// </summary>
	protected virtual int GetWindowAdapterIndex()
	{
		return 0;
	}

	/// <summary>
	/// Returns a number indicating which monitor the game will render on when in ExclusiveFullScreen or BorderlessFullScreen modes.
	/// </summary>
	protected virtual int GetWindowMonitorIndex()
	{
		return 0;
	}

	/// <summary>
	/// Outputs the maximum number of frames that should be executed every second, or null to have no limit.
	/// </summary>
	protected virtual void GetWindowFpsLimits(out float? fpsLimit, out float? unfocusedFpsLimit)
	{
		fpsLimit = null;
		unfocusedFpsLimit = null;
	}

	/// <summary>
	/// Creates the AudioManager.
	/// </summary>
	protected virtual AudioManager CreateAudioManager()
	{
		try
		{
			AudioManager ret = App.Platform.CreateAudioManager();
			Logger.Log("Created audio manager.");
			return ret;
		}
		catch (Exception ex)
		{
			Logger.LogError("Error creating AudioManager: " + ex);
			return new NullAudioManager();
		}
	}

	/// <summary>
	/// Creates the InputManager.
	/// </summary>
	protected virtual InputManager CreateInputManager()
	{
		InputManager ret = App.Platform.CreateInputManager(App.Window);
		Logger.Log("Created input manager.");
		return ret;
	}

	/// <summary>
	/// Creates the Clock.
	/// </summary>
	protected virtual RealTimeClock CreateClock()
	{
		RealTimeClock ret = new RealTimeClock();
		ret.MaxDeltaTime = 0.25f;
		Logger.Log("Created clock.");
		return ret;
	}

	/// <summary>
	/// Creates the DefaultCursor.
	/// </summary>
	protected virtual Cursor? CreateDefaultCursor()
	{
		return App.Window.Cursors.GetOSCursor(OSCursor.Arrow);
	}

	/// <summary>
	/// Creates the DefaultFont.
	/// </summary>
	protected virtual Font? CreateDefaultFont()
	{
		Font ret = App.Graphics.Fonts.CreateGeneric();
		Logger.Log("Created default font.");
		return ret;
	}

	/// <summary>
	/// Creates the Director.
	/// </summary>
	protected virtual Director? CreateDirector()
	{
		Director ret = new Director();
		Logger.History.SynchronizationContext = ret.SynchronizationContext;
		ret.GameLoopOrder = GetDirectorGameLoopOrder();
		ret.DebugMode = GetDirectorDebugMode();
		ret.AutoPause = GetDirectorAutoPause();
		return ret;
	}

	/// <summary>
	/// Returns the order in which the various parts of the game loop are executed.
	/// </summary>
	protected virtual GameLoopOrder GetDirectorGameLoopOrder()
	{
		return GameLoopOrder.InputUpdateDrawPresent;
	}

	/// <summary>
	/// Returns the detail level of the Director's debug output.
	/// </summary>
	protected virtual DebugMode GetDirectorDebugMode()
	{
		return DebugMode.FpsInCorner;
	}

	/// <summary>
	/// Returns whether the application will be automatically paused when it loses focus.
	/// </summary>
	protected virtual bool GetDirectorAutoPause()
	{
		return false;
	}

	/// <summary>
	/// Creates the IRand object.
	/// </summary>
	protected virtual Rand? CreateRand()
	{
		return new ThreadSafeFastRand();
	}

	/// <summary>
	/// Creates the ScriptManager object.
	/// </summary>
	protected virtual ScriptManager? CreateScriptManager()
	{
		return new ScriptManager();
	}

	/// <summary>
	/// Creates the BinarySerializer object.
	/// </summary>
	protected virtual BinarySerializer? CreateBinarySerializer()
	{
		return new BinarySerializer();
	}

	/// <summary>
	/// Creates the ObjectTextSerializer object.
	/// </summary>
	protected virtual ObjectTextSerializer? CreateObjectTextSerializer()
	{
		return new ObjectTextSerializer();
	}

	/// <summary>
	/// Creates the ObjectBitsSerializer object.
	/// </summary>
	protected virtual ObjectBitsSerializer? CreateObjectBitsSerializer()
	{
		return new ObjectBitsSerializer();
	}

	/// <summary>
	/// Registers any custom serializers and deserializers that need registering.
	/// </summary>
	protected virtual void RegisterCustomSerializersAndDeserializers()
	{
	}

	/// <summary>
	/// Returns whether the developer tools should be created and pushed onto the dev state stack.
	/// </summary>
	protected virtual bool ShouldCreateDeveloperTools()
	{
		return false;
	}

	/// <summary>
	/// Creates the developer tools state, if any.
	/// </summary>
	protected virtual DeveloperTools? CreateDeveloperTools()
	{
		DeveloperTools dev = new DeveloperTools();
		dev.AddDebugMenus((QuickGui gui) =>
		{
			bool open;
			using (gui.MenuCategory("App", out open))
			{
				if (open)
				{
					if (App.Director != null)
					{
						bool open2;
						using (gui.MenuSubCategory("Debug Mode", out open2))
						{
							if (open2)
							{
								DebugMode debugMode = App.Director.DebugMode;
								DebugMode[] array = (DebugMode[])Enum.GetValues(typeof(DebugMode));
								for (int i = 0; i < array.Length; i++)
								{
									DebugMode debugMode2 = array[i];
									if (gui.MenuToggleItem(ToggleButton.Style.Radio, debugMode2.ToString(), debugMode2 == debugMode) && debugMode2 != debugMode)
									{
										App.Director.DebugMode = debugMode2;
									}
								}
							}
						}
					}
					bool open3;
					using (gui.MenuSubCategory("Devices", out open3))
					{
						if (open3)
						{
							if (gui.MenuItem("Window"))
							{
								dev.OpenEditorWindow(App.Window);
							}
							if (gui.MenuItem("Graphics"))
							{
								dev.OpenEditorWindow(App.Graphics);
							}
							if (gui.MenuItem("Audio"))
							{
								dev.OpenEditorWindow(App.Audio);
							}
							if (gui.MenuItem("Input"))
							{
								dev.OpenEditorWindow(App.Input);
							}
							if (gui.MenuItem("Clock"))
							{
								dev.OpenEditorWindow(App.Clock);
							}
							if (Font.Default != null && gui.MenuItem("Default Font"))
							{
								dev.OpenEditorWindow(Font.Default);
							}
							if (App.Director != null && gui.MenuItem("Director"))
							{
								dev.OpenEditorWindow(App.Director);
							}
						}
					}
					bool open4;
					using (gui.MenuSubCategory("Colorblind Filter", out open4))
					{
						if (open4)
						{
							ColorblindFilterMode? colorblindFilterMode = null;
							ColorblindFilterMode[] array2 = (ColorblindFilterMode[])Enum.GetValues(typeof(ColorblindFilterMode));
							for (int j = 0; j < array2.Length; j++)
							{
								ColorblindFilterMode colorblindFilterMode2 = array2[j];
								bool flag = colorblindFilterMode2 == ColorblindFilter;
								if (gui.MenuToggleItem(ToggleButton.Style.Radio, colorblindFilterMode2.ToString(), flag) && !flag)
								{
									colorblindFilterMode = colorblindFilterMode2;
								}
							}
							if (colorblindFilterMode.HasValue)
							{
								ColorblindFilter = colorblindFilterMode.Value;
							}
						}
					}
					bool open5;
					using (gui.MenuSubCategory("GC", out open5))
					{
						if (open5)
						{
							for (int k = 0; k <= GC.MaxGeneration; k++)
							{
								if (gui.MenuItem($"Collect Gen-{k}"))
								{
									GC.Collect(k);
								}
							}
						}
					}
					if (gui.MenuItem("Profiler"))
					{
						dev.ShowProfilerWindow();
					}
					if (gui.MenuItem("FastParallel Profiler"))
					{
						dev.ShowFastParallelProfilerWindow();
					}
					if (App.Director != null && gui.MenuItem("Frame Step Mode"))
					{
						App.Director.EnableFrameStepMode = true;
						dev.HideConsole();
					}
					gui.MenuSeparator();
					if (App.Director != null && gui.MenuItem("Exit"))
					{
						App.Director.Exit();
					}
				}
			}
		});
		dev.OnRegisterShellVariables += (DeveloperTools developerTools) =>
		{
			developerTools.SetScriptVariable("genapp", this);
		};
		return dev;
	}

	/// <summary>
	/// Loads the AppPreferences object. By default it returns null, meaning that App.Preferences will be null.
	/// </summary>
	protected virtual AppPreferences? LoadAppPreferences()
	{
		return null;
	}

	/// <summary>
	/// Will be called immediately after the preferences are loaded.
	/// </summary>
	protected virtual void OnPreferencesLoaded()
	{
	}

	/// <summary>
	/// Returns the iterator that when looped through runs the application.
	/// </summary>
	protected IEnumerable<ApplicationMainIterationResult> ApplicationMainIterator()
	{
		Logger.Log("Starting main game loop...");
		foreach (ApplicationMainIterationResult result in GetRunIterator())
		{
			if (_unhandledException != null)
			{
				OnUnhandledException(_unhandledException);
			}
			yield return result;
		}
	}

	/// <summary>
	/// Returns an iterator that runs the game as it is looped through.
	/// </summary>
	protected virtual IEnumerable<ApplicationMainIterationResult> GetRunIterator()
	{
		return App.Director?.GetRunIterator(GetInitState()) ?? throw new InvalidOperationException("No Director was created. GetRunIterator() must be overridden to return a custom iterator.");
	}

	/// <summary>
	/// Called right before the application exits.
	/// </summary>
	protected virtual void OnExiting()
	{
	}

	/// <summary>
	/// Returns the initial application state to give to the Director.
	/// </summary>
	protected virtual IAppState GetInitState()
	{
		return this;
	}

	/// <summary>
	/// Called when an exception is thrown that was not caught by the application.
	/// </summary>
	private void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e)
	{
		if (e.ExceptionObject is Exception ex)
		{
			if (App.Director?.MainThread == null || Thread.CurrentThread == App.Director.MainThread)
			{
				OnUnhandledException(ex);
				return;
			}
			Interlocked.CompareExchange(ref _unhandledException, ex, null);
			App.Director.MainThread?.Join();
		}
	}

	/// <summary>
	/// Called when an exception is thrown by an unobserved task.
	/// </summary>
	private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
	{
		OnUnhandledException(sender, new UnhandledExceptionEventArgs(e.Exception, isTerminating: false));
		e.SetObserved();
	}

	/// <summary>
	/// Called when an exception is thrown that was not caught by the application.
	/// </summary>
	protected virtual void OnUnhandledException(Exception ex)
	{
		using (Process p = Process.GetCurrentProcess())
		{
			p.Refresh();
			long memoryUsage = p.PrivateMemorySize64 > 0 ? p.PrivateMemorySize64 : p.WorkingSet64;
			Logger.Log($"Memory usage at time of crash: {memoryUsage:n0}");
		}
		if (App.Director != null)
		{
			Logger.Log("Application state stack at time of crash:");
			foreach (IAppState devState in App.Director.DevStates)
			{
				Logger.Log("\t" + devState);
			}
			foreach (IAppState state2 in App.Director.States)
			{
				Logger.Log("\t" + state2);
			}
			Logger.Log("FPS at time of crash: " + App.Director.Fps);
		}
		StringBuilder sb = new StringBuilder("Running processes at time of crash: ");
		foreach (string procName in (from process in Process.GetProcesses()
			select process.ProcessName into s
			orderby s
			select s).Distinct())
		{
			sb.Append(procName + ", ");
		}
		Logger.Log(sb.ToString());
		Logger.LogError(ex.ToString());
		Platform? platform = App.Platform;
		try
		{
			platform?.LogPlatformSpecificExceptionInfo(ex);
			OnUnhandledExceptionLogged(ex);
		}
		catch (Exception diagnosticsError)
		{
			Logger.LogError("Error collecting crash diagnostics: " + diagnosticsError);
		}
		App.Director?.Exit();
		try
		{
			if (Thread.CurrentThread == (App.Director?.MainThread ?? _applicationThread))
			{
				Dispose();
			}
			else
			{
				Logger.Flush();
			}
		}
		catch (Exception cleanupError)
		{
			Logger.LogError("Error during crash cleanup: " + cleanupError);
			Logger.Flush();
		}
		try
		{
			string message = Logger.CensorUserFolderIn(ex.Message);
			string details = Logger.CensorUserFolderIn(ex.ToString()) + "\n\n" + Logger.History;
			if (platform == null)
			{
				Console.Error.WriteLine(details);
			}
			else
			{
				try
				{
					AddExtraErrorDetails(platform, ex, ref details);
				}
				catch (Exception diagnosticsError)
				{
					Logger.LogError("Error formatting crash details: " + diagnosticsError);
				}
				ShowError(platform, message, details);
			}
		}
		catch
		{
		}
		Environment.Exit(1);
	}

	/// <summary>
	/// Shows an error message to the user.
	/// </summary>
	protected virtual void ShowError(Platform platform, string message, string details)
	{
		platform.ShowError(message, details, _logFilePath);
	}

	/// <summary>
	/// Allows the implementing application to add extra error details.
	/// </summary>
	protected virtual void AddExtraErrorDetails(Platform platform, Exception ex, ref string details)
	{
	}

	/// <summary>
	/// Called immediately after an unhandled exception has been logged to the logger.
	/// </summary>
	protected virtual void OnUnhandledExceptionLogged(Exception ex)
	{
	}

	/// <summary>
	/// Called when the colorblind filter should be rendered.
	/// </summary>
	private void OnDrawColorblindFilter(object? sender, EventArgs e)
	{
		if (_colorblindFilterShader == null)
		{
			_colorblindFilterShader = App.Graphics.Shaders.Create(Resources.ColorblindShader);
		}
		RenderTarget rt = RenderTargetCache.AllocFullViewport();
		App.Graphics.CopyBackBufferTo(rt);
		using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
		{
			Rect r = new Rect(in Vector2.Zero, (Vector2)App.Graphics.CurrentViewportSize);
			App.Graphics.SetToMaterial(rt);
			App.Graphics.Shader = _colorblindFilterShader;
			App.Graphics.SetInt(BuiltinShaderConstantIDs.Mode, (int)ColorblindFilter);
			App.Graphics.Draw<Quad>(new Quad(r, rt));
			App.Graphics.SetToMaterial(null);
		}
		RenderTargetCache.Release(rt);
	}
}
