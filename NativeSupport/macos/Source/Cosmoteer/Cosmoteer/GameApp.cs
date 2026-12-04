#define STEAM
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Xml;
using Cosmoteer.Backgrounds;
using Cosmoteer.Codex;
using Cosmoteer.Data;
using Cosmoteer.Editors;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Textures;
using Cosmoteer.Gui;
using Cosmoteer.Gui.SettingsConfig;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Multiplayer;
using Cosmoteer.Music;
using Cosmoteer.News;
using Cosmoteer.Recording;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Application;
using Halfling.Application.Bases;
using Halfling.Audio;
using Halfling.Audio.Null;
using Halfling.Developer;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Quick;
using Halfling.IO;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Network;
using Halfling.ObjectText;
using Halfling.Performance;
using Halfling.Physics2D;
using Halfling.Platforms;
using Halfling.Timing;
using Halfling.Windows;
using Steamworks;

namespace Cosmoteer;

/// <summary>
/// Contains the main application entry point.
/// </summary>
internal class GameApp : GenericAppWithSettings
{
	/// <summary>
	/// Specifies which state is loaded when the game starts.
	/// </summary>
	public enum InitialState
	{
		MainMenu,
		NewGameCareerMode,
		NewGameCreativeMode,
		LoadTestGame,
		LoadLastSave,
		MultiplayerLobby,
		TextureGeneratorEditor,
		PlanetGeneratorEditor,
		BackgroundEditor,
		ParticleEffectEditor
	}

	private static Mutex s_mutex = null;

	private static Assets? s_assets;

	private static NetworkMessenger? s_messenger;

	private static Sound? _musicSound;

	private static SoundInstance? _musicInstance;

	private MusicDebugger? _musicDebugger;

	private readonly FreezeDetector? _fd;

	private static DateTime? _isShowingQuitDialogSince;

	public const bool IsDebugBuild = false;

	public static GameApp Instance { get; private set; } = null;

	public static Assets Assets => s_assets;

	public static Rules Rules => Assets.Rules;

	public static bool IsDeveloperMode { get; private set; }

	public static bool IsDemo => false;

	public static bool IsNoModsMode { get; } = Environment.GetCommandLineArgs().Contains("--no-mods") || Environment.GetCommandLineArgs().Contains("--nomods");

	public static bool IsHeadlessMode { get; } = Environment.GetCommandLineArgs().Contains("--headless");

	public static bool IsNoPlanetsMode { get; } = Environment.GetCommandLineArgs().Contains("--no-planets") || Environment.GetCommandLineArgs().Contains("--noplanets");

	public static bool IsSingleThreadedPlanetsMode { get; } = Environment.GetCommandLineArgs().Contains("--single-threaded-planets") || Environment.GetCommandLineArgs().Contains("--singlethreadedplanets");

	public static bool IsCachingDisabled { get; } = Environment.GetCommandLineArgs().Contains("--no-cache") || Environment.GetCommandLineArgs().Contains("--nocache");

	private static ProcessStartInfo? FileToRunOnExit { get; set; }

	/// <summary>
	/// Gets the NetworkMessenger to use for all network communication.
	/// Should call InitializeNetworking() before retrieving.
	/// </summary>
	public static NetworkMessenger Messenger
	{
		get
		{
			if (s_messenger == null)
			{
				throw new InvalidOperationException("Networking not initialized.");
			}
			return s_messenger;
		}
	}

	/// <summary>
	/// Gets whether networking has been initialized.
	/// </summary>
	public static bool IsNetworkingInitialized => s_messenger != null;

	/// <summary>
	/// Gets the MusicStream that handles rendering of music.
	/// </summary>
	public static MusicStream? Music { get; private set; }

	/// <summary>
	/// Gets the path of the current log file.
	/// </summary>
	public AbsolutePath LogFilePath => _logFilePath;

	/// <summary>
	/// The main application entry point.
	/// </summary>
	[STAThread]
	private static void Main(string[] args)
	{
		PlatformBootstrap.Register();
		int freezelogIndex = args.IndexOf("--freezelog");
		if (freezelogIndex >= 0)
		{
			try
			{
				HandleFreezeLog(args, freezelogIndex);
			}
			catch (Exception ex)
			{
				Console.Error.WriteLine("Could not write the freeze log: " + ex.Message);
				Environment.ExitCode = 1;
			}
			return;
		}
		if (args.Contains("--datahash"))
		{
			try
			{
				DataHasher.GenerateDatahashFile();
			}
			catch (Exception ex)
			{
				Console.Error.WriteLine("Could not generate the data hash: " + ex);
				Environment.ExitCode = 1;
			}
			return;
		}
#if DEBUG
		string? mxParserSignature = Environment.GetEnvironmentVariable("COSMOTEER_MXPARSER_NONCOMMERCIAL_SIGNATURE");
		if (!string.IsNullOrWhiteSpace(mxParserSignature))
		{
			org.mariuszgromada.math.mxparser.License.iConfirmNonCommercialUse(mxParserSignature);
		}
#endif
		Steam.Init();
		s_mutex = new Mutex(initiallyOwned: false, "Cosmoteer");
		IsDeveloperMode = args.Contains("--devmode");
		InitializePhysicsSettings();
		Instance = new GameApp();
		int coresIndex = args.IndexOf("--cores");
		if (coresIndex >= 0)
		{
			int coresCount = int.Parse(args[coresIndex + 1]);
			if (coresCount > 0)
			{
				FastParallel.ThreadCount = coresCount - 1;
			}
		}
		Logger.Log($"Multicore helper thread count: {FastParallel.ThreadCount}");
		Instance.ApplicationMain(args);
		s_messenger?.ShutdownNetworking(immediate: true);
		_musicInstance?.Stop();
		_musicSound?.Dispose();
		TextureCache.DeleteUnusedCacheFiles();
		ShaderCache.DeleteUnusedCacheFiles();
		Steam.Shutdown();
		if (FileToRunOnExit is ProcessStartInfo startInfo)
		{
			try
			{
				using Process? process = Process.Start(startInfo);
			}
			catch (Exception innerException)
			{
				throw new Exception("Error running program '" + startInfo.FileName + "'.", innerException);
			}
			Environment.Exit(0);
		}
	}

	/// <summary>
	/// Creates and initializes the GameApp.
	/// </summary>
	private GameApp()
	{
		AudioGroups.Init();
		Logger.Log($"Initial app state is '{Settings.InitState}'");
		SettingsFile.MakeAtPath("GameSettings");
		Settings.ReadFrom(App.ObjectTextSerializer.GetGenericReaderForPath(SettingsFile, "GameSettings"));
		Logger.Log("Initial application settings:");
		Settings.WriteSettingsToLog("\t");
		RemoveOldLogFiles();
		Settings.ApplySettings();
		Widget.GlobalDefaultInteractionButton = Inputs.General.UIClick;
		InitializeInputOverrides();
		InitializeCustomXmlHandlers();
		App.Director.FrameEnded += OnUpdateTrapCursor;
		_fd = new FreezeDetector();
		App.Director.FrameEnded += delegate
		{
			_fd.OnNotFrozen();
		};
		if (Environment.GetCommandLineArgs().Contains("--dottrace"))
		{
			DotTraceRunner.Attach();
		}
		App.Director.FrameStarting += delegate
		{
			Steam.RunCallbacks();
		};
	}

	/// <summary>
	/// Will be called by Assets when the title screen is displayed.
	/// </summary>
	public async void OnGameBooted()
	{
		App.Director.InputStarting += OnHandleGlobalHotkeys;
		App.Director.DrawEnded += delegate
		{
			GifRecorder.Record();
		};
		Music = new MusicStream(Rules.Music.RootTrack, new MusicParameters(), Rules.Music.ChannelCount, Rules.Music.Frequency);
		_musicSound = App.Audio.Sounds.Create(Music, ownsStream: true, StreamingMode.Streaming, new StreamingSoundConfig(Rules.Music.BufferTime, App.Audio.Sounds.DefaultStreamingConfig.BufferSegments));
		Music.Parameters.Update(GetTopNonDialogState());
		App.Director.FrameEnded += delegate
		{
			Music.Parameters.Update(GetTopNonDialogState());
		};
		_musicInstance = App.Audio.Play(_musicSound, AudioGroups.Music);
		if (IsDemo)
		{
			OccasionalWishlistPrompt();
		}
		DynamicConfig.DownloadDynamicConfig("https://cosmoteer.net/dynamic_config.rules");
		if (!IsDemo)
		{
			GlobalBanMuteListManager.DownloadBanMuteLists(Paths.BanListUrl, Paths.MuteListUrl);
		}
		if (App.Director.PeekState() is TitleScreen)
		{
			if (await NewsChecker.CheckForNews(Paths.NewsUrl) && Settings.ShowNewsOnStartup && App.Director.PeekState() is TitleScreen)
			{
				NewsDialog dialog;
				try
				{
					dialog = new NewsDialog(NewsChecker.Articles.Where((NewsArticle a) => a.IsUnread));
				}
				catch (Exception ex)
				{
					Logger.Log(ex.ToString());
					return;
				}
				App.Director.PushState(dialog);
			}
			else if (Settings.ShowTipsOnStartup && !Settings.IsFirstBoot && (Rules.Codex.TipsRequiredTutorials.All((string id) => Settings.CodexPageStates.TryGetValue(id, out var value) && (value & CodexPageState.Seen) != 0) || !Settings.ShowTutorials))
			{
				CodexPageRules nextTip = Rules.Codex.CodexPages.FirstOrDefault((CodexPageRules p) => p.IsTip && !p.IsSeen);
				if (nextTip != null && App.Director.PeekState() is TitleScreen)
				{
					App.Director.PushState(new TipsDialog(nextTip));
				}
			}
		}
		Settings.IsFirstBoot = false;
	}

	/// <summary>
	/// Saves the application settings.
	/// </summary>
	public override void SaveSettings()
	{
		Settings.LastGameVersion = "0.30.5a";
		SettingsFile.Clear();
		Settings.WriteTo(App.ObjectTextSerializer.GetGenericWriterForPath(SettingsFile, "GameSettings"));
		Inputs.WriteTo(App.ObjectTextSerializer.GetGenericWriterForPath(SettingsFile, "InputSettings"));
		base.SaveSettings();
	}

	/// <summary>
	/// Initializes the NetworkMessenger.
	/// </summary>
	public static NetworkMessenger InitializeNetworking()
	{
		if (IsDemo)
		{
			throw new InvalidOperationException("Multiplayer is not supported in the demo.");
		}
		if (s_messenger == null)
		{
			int port = MPConfig.Port;
			bool throwOnBindError = true;
			while (true)
			{
				try
				{
					s_messenger = new NetworkMessenger(70435250, port, MPConfig.LanBroadcastPort, _WrapSocket, null, throwOnBindError);
				}
				catch (SocketException ex) when (port != 0 && ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
				{
					port = 0;
					continue;
				}
				catch (SocketException) when (throwOnBindError)
				{
					throwOnBindError = false;
					continue;
				}
				break;
			}
			App.Director.FrameStarting += delegate
			{
				s_messenger.ReceiveMessages();
			};
			App.Director.FrameEnded += delegate
			{
				s_messenger.SendMessages();
			};
			App.Director.RetrievingDebugText += (object? sender, DebugTextEventArgs args) =>
			{
				args.AppendDebugText(s_messenger.GetDebugText());
			};
			Settings.ApplyNetworking();
		}
		return s_messenger;
		static IVirtualSocket _WrapSocket(IVirtualSocket socket)
		{
			if (Steam.IsInitialized)
			{
				socket = new SteamMessagesSocket(socket);
			}
			return socket;
		}
	}

	/// <summary>
	/// Creates the developer tools.
	/// </summary>
	public DeveloperTools CreateDevTools()
	{
		return CreateDeveloperTools();
	}

	/// <summary>
	///   Gets local player name, fallback to steam name if no override
	///  </summary>
	public string GetLocalPlayerName()
	{
		if (!string.IsNullOrEmpty(Settings.PlayerNameOverride))
		{
			return TextUtils.SanitizePlayerName(Settings.PlayerNameOverride);
		}
		if (Steam.IsInitialized)
		{
			return TextUtils.SanitizePlayerName(SteamFriends.GetPersonaName());
		}
		return TextUtils.SanitizePlayerName(Strings.GetText("Multiplayer/DefaultPlayerName"));
	}

	/// <summary>
	/// Restarts the application.
	/// </summary>
	/// <param name="removeArgs">Any command-line arguments that should be removed.</param>
	public static void RestartApp(params string[] removeArgs)
	{
		FileToRunOnExit = CreateRestartStartInfo(removeArgs);
		App.Director.Exit();
	}

	private static ProcessStartInfo CreateRestartStartInfo(string[]? removeArgs = null)
	{
		string[] args = Environment.GetCommandLineArgs();
		string executable = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot locate the running executable.");
		var startInfo = new ProcessStartInfo(executable)
		{
			WorkingDirectory = Directory.GetCurrentDirectory(),
		};
		if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
		{
			startInfo.ArgumentList.Add(args[0]);
		}
		for (int i = 1; i < args.Length; i++)
		{
			if (removeArgs == null || !removeArgs.Contains(args[i]))
			{
				startInfo.ArgumentList.Add(args[i]);
			}
		}
		return startInfo;
	}

	/// <summary>
	/// Called when the user requests to exit the application.
	/// </summary>
	public static async void UserExit()
	{
		if (IsDemo)
		{
			await WishlistDialog.Show(Strings.KeyString("Wishlist/ExitMsg"));
		}
		App.Director.Exit();
	}

	/// <summary>
	/// Called when the user has specified the --freezelog launch argument.
	/// </summary>
	private static void HandleFreezeLog(string[] args, int freezeLogIndex)
	{
		Platform.AttachParentConsole();
		if (args.Length > freezeLogIndex + 1 && args[freezeLogIndex + 1] == "--pid")
		{
			if (args.Length > freezeLogIndex + 3 && int.TryParse(args[freezeLogIndex + 2], out int processId) && processId > 0)
			{
				FreezeDetector.WriteFreezeLogToFile(processId, args[freezeLogIndex + 3]);
			}
			else
			{
				Console.WriteLine("Usage: --freezelog --pid <process id> <filename>");
			}
			return;
		}
		if (args.Length > freezeLogIndex + 2)
		{
			string pid = args[freezeLogIndex + 1];
			string clientHandle = args[freezeLogIndex + 2];
			FreezeDetector.WriteFreezeLogToAnonPipe(int.Parse(pid), clientHandle);
		}
		else if (args.Length > freezeLogIndex + 1)
		{
			int? otherCosmoteerProcessID = FreezeDetector.GetOtherCosmoteerProcessID();
			if (otherCosmoteerProcessID.HasValue)
			{
				int pid2 = otherCosmoteerProcessID.GetValueOrDefault();
				string filename = args[freezeLogIndex + 1];
				FreezeDetector.WriteFreezeLogToFile(pid2, filename);
			}
			else
			{
				Console.WriteLine("Unable to find a running Cosmoteer process.");
			}
		}
		else
		{
			Console.WriteLine("Insufficient arguments specified.");
		}
	}

	/// <summary>
	/// Allows the implementing application to create any game-specific directories as necessary.
	/// This will be called immediately after the Platform object is created.
	/// </summary>
	protected override void SetupDirectories()
	{
		if (!Directory.Exists(Paths.DataFolder))
		{
			Environment.CurrentDirectory = new AbsolutePath("..");
			if (!Directory.Exists(Paths.DataFolder))
			{
				throw new Exception("Unable to find Data directory in either the current directory or the above directory.");
			}
		}
		Directory.CreateDirectory(Paths.RootSavePath.Directory);
		AbsolutePath[] oldRootSavePaths = Paths.OldRootSavePaths;
		foreach (AbsolutePath oldDir in oldRootSavePaths)
		{
			if (oldDir != Paths.RootSavePath)
			{
				AttemptDirectoryMove(oldDir, Paths.RootSavePath);
			}
		}
		if (!Directory.Exists(Paths.SavedShipsFolder))
		{
			Directory.CreateDirectory(Paths.SavedShipsFolder);
			string[] files = Directory.GetFiles(Paths.InitSavedShipsFolder);
			foreach (string file in files)
			{
				AbsolutePath sourceFile = new AbsolutePath(file);
				AbsolutePath destFile = Paths.SavedShipsFolder / sourceFile.Filename;
				File.Copy(sourceFile, destFile);
			}
		}
	}

	/// <summary>
	/// Attempts to move a directory from one location to another.
	/// This will only be performed if the old directory exists and the new does not.
	/// </summary>
	private static void AttemptDirectoryMove(AbsolutePath oldDir, AbsolutePath newDir)
	{
		try
		{
			if (Directory.Exists(oldDir) && !Directory.Exists(newDir))
			{
				Directory.Move(oldDir, newDir);
			}
		}
		catch (Exception ex)
		{
			Logger.LogError($"Error while attempting to move '{oldDir}' to '{newDir}': " + ex.Message);
		}
	}

	/// <summary>
	/// Returns the filepath for the log file.
	/// </summary>
	protected override string GetLogFilePath()
	{
		return Paths.LogsFolder / $"log {DateTime.Now:yyyy-MM-dd HH_mm_ss}.txt";
	}

	/// <summary>
	/// Returns the path to the settings file.
	/// </summary>
	protected override string GetSettingsFilePath()
	{
		if (File.Exists(Paths.OldSettingsFile) && !File.Exists(Paths.SettingsFile))
		{
			File.Move(Paths.OldSettingsFile, Paths.SettingsFile);
		}
		return Paths.SettingsFile;
	}

	/// <summary>
	/// Removes all old log files past the limit.
	/// </summary>
	private static void RemoveOldLogFiles()
	{
		try
		{
			if (File.Exists(Paths.RootSavePath / "log.txt"))
			{
				File.Delete(Paths.RootSavePath / "log.txt");
			}
			RemoveOldFiles(Paths.LogsFolder, ".txt", Settings.KeepLogFiles);
		}
		catch
		{
		}
	}

	/// <summary>
	/// Initializes the global physics settings.
	/// </summary>
	private static void InitializePhysicsSettings()
	{
		Halfling.Physics2D.Settings.LinearSleepTolerance = 0.01f;
		Halfling.Physics2D.Settings.AngularSleepTolerance = Angle.FromDegrees(0.5f);
		Halfling.Physics2D.Settings.VelocityIterations = 2;
		Halfling.Physics2D.Settings.TOIPositionIterations = 5;
		Halfling.Physics2D.Settings.MaxSubSteps = 2;
		Halfling.Physics2D.Settings.MaxTOIContacts = 8;
		Halfling.Physics2D.Settings.AABBMultiplier = 1f;
	}

	/// <summary>
	/// Returns the filepath of the icon to display on the Window, or null for no icon.
	/// </summary>
	protected override string GetWindowIconFilePath()
	{
		return Paths.IconFile;
	}

	/// <summary>
	/// Initializes the input manager overrides.
	/// </summary>
	private static void InitializeInputOverrides()
	{
		App.Input.OverrideButton(InputButtonID.MouseMiddle, new MultiInputButton(App.Input, ButtonCombineMode.Any, App.Input.Mouse.MiddleButton, new MultiInputButton(App.Input, ButtonCombineMode.All, App.Input.Mouse.RightButton, Inputs.General.EmulateRightClick)));
		App.Input.OverrideButton(InputButtonID.MouseRight, new MultiInputButton(App.Input, ButtonCombineMode.Any, new MultiInputButton(App.Input, ButtonCombineMode.All, App.Input.Mouse.RightButton, new MultiInputButton(App.Input, ButtonCombineMode.None, App.Input.Mouse.MiddleButton)), new MultiInputButton(App.Input, ButtonCombineMode.All, App.Input.Mouse.LeftButton, Inputs.General.EmulateRightClick)));
		App.Input.OverrideButton(InputButtonID.MouseLeft, new MultiInputButton(App.Input, ButtonCombineMode.All, App.Input.Mouse.LeftButton, new MultiInputButton(App.Input, ButtonCombineMode.None, Inputs.General.EmulateRightClick)));
	}

	/// <summary>
	/// Initializes custom XML handlers for text rendering.
	/// </summary>
	private static void InitializeCustomXmlHandlers()
	{
		TextBuilder.CustomXmlHandlers["string"] = (XmlReader reader) =>
		{
			string key = reader.GetAttribute("id") ?? throw new XmlException("Text formatting <string> elements must have an 'id' attribute.");
			return Strings.GetText(key);
		};
		TextBuilder.CustomXmlHandlers["PlatformCmdCtrl"] = (XmlReader reader) =>
		{
			ViKey platformCmdCtrlKey = App.Keyboard.GetPlatformCmdCtrlKey();
			return CustomInputInfo.GetKeyName(platformCmdCtrlKey);
		};
		TextBuilder.CustomXmlHandlers["btn"] = (XmlReader reader) =>
		{
			string text = reader.GetAttribute("id") ?? throw new XmlException("Text formatting <btn> elements must have an 'id' attribute.");
			string[] array = text.Split('.');
			if (array.Length != 2)
			{
				throw new Exception("Expected button ID '" + text + "' to be in 2 parts.");
			}
			CustomInput customInput;
			switch (array[0])
			{
			case "PartTriggers":
				customInput = Inputs.GetPartTriggerHotkey(new ID<PartTriggerGuiRules>(array[1]));
				break;
			case "PartToggles":
				customInput = Inputs.GetPartToggleHotkey(new ID<PartToggleChoice>(array[1]));
				break;
			case "PartTargeters":
				customInput = Inputs.GetPartTargeterHotkey(new ID<PartTargeterGuiRules>(array[1]));
				break;
			case "PartTargetCancelers":
				customInput = Inputs.GetPartTargeterCancelHotkey(new ID<PartTargeterGuiRules>(array[1]));
				break;
			default:
			{
				Type nestedType = typeof(Inputs).GetNestedType(array[0]);
				FieldInfo field = nestedType.GetField(array[1]);
				customInput = (CustomInput)field.GetValue(null);
				break;
			}
			}
			string attribute = reader.GetAttribute("xml");
			return (attribute == null || bool.Parse(attribute)) ? $"<white>{customInput}</white>" : customInput.ToString();
		};
		TextBuilder.CustomXmlHandlers["good"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.GoodTextColor.FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["bad"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.BadTextColor.FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["regular"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.Label.TextRenderer.Color.FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["money_color"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.MoneyTextColor.FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["money"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.MoneyTextColor.FormatWithXml("<img name='money' colored='true'/>" + text);
		};
		TextBuilder.CustomXmlHandlers["add_money"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.MoneyTextColor.FormatWithXml("+<img name='money' colored='true'/>" + text);
		};
		TextBuilder.CustomXmlHandlers["ins_money"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.InsufficientMoneyTextColor.FormatWithXml("<img name='money' colored='true'/>" + text);
		};
		TextBuilder.CustomXmlHandlers["refund_money"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.MoneyRefundTextColor.FormatWithXml("+<img name='money' colored='true'/>" + text);
		};
		TextBuilder.CustomXmlHandlers["fame_color"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.FameTextColor.FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["fame"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.FameTextColor.FormatWithXml("<img name='fame' colored='true'/>" + text);
		};
		TextBuilder.CustomXmlHandlers["ins_fame"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.InsufficientFameTextColor.FormatWithXml("<img name='fame' colored='true'/>" + text);
		};
		TextBuilder.CustomXmlHandlers["limited_color"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return WidgetRules.Instance.LimitedTextColor.FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["copyright_year"] = (XmlReader reader) => BuildInfo.BuildDate.Year.ToString();
		TextBuilder.CustomXmlHandlers["player"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return Settings.GetCurrentPlayerColor().FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["enemy"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return Settings.GetCurrentEnemyColor().FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["ally"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return Settings.GetCurrentAllyColor().FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["neutral"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return Settings.GetCurrentNeutralColor().FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["owned_bright"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return Settings.GetCurrentPlayerColor().Brighten().FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["enemy_bright"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return Settings.GetCurrentEnemyColor().Brighten().FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["ally_bright"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return Settings.GetCurrentAllyColor().Brighten().FormatWithXml(text);
		};
		TextBuilder.CustomXmlHandlers["neutral_bright"] = (XmlReader reader) =>
		{
			string text = reader.ReadInnerXml();
			return Settings.GetCurrentNeutralColor().Brighten().FormatWithXml(text);
		};
	}

	/// <summary>
	/// Will be called when global application hotkeys should be handled.
	/// </summary>
	private static void OnHandleGlobalHotkeys(object? sender, EventArgs e)
	{
		if (Inputs.General.ToggleFullscreen.WasPressed)
		{
			switch (App.Window.WindowMode)
			{
			case WindowMode.FixedWindow:
			case WindowMode.ResizableWindow:
				App.Window.WindowMode = (Settings.PreferBorderlessWindowToggle ? WindowMode.BorderlessFullScreen : WindowMode.ExclusiveFullScreen);
				break;
			case WindowMode.BorderlessFullScreen:
			case WindowMode.ExclusiveFullScreen:
				App.Window.WindowMode = WindowMode.ResizableWindow;
				break;
			}
		}
		if (Inputs.General.TakeScreenshot.WasPressed && !SaveMediaDialog.IsDisplayed && !(App.Director.PeekState() is ZeroButtonDialog))
		{
			TakeScreenshot();
		}
		if (Inputs.General.CaptureGif.WasPressed && !SaveMediaDialog.IsDisplayed && !(App.Director.PeekState() is ZeroButtonDialog))
		{
			Texture[] frames = GifRecorder.GetRecordedFrames(reset: true);
			if (frames.Length != 0)
			{
				SaveMediaDialog.SaveGif(frames, Settings.GifRecorderFramerate);
			}
		}
		if (Inputs.General.SubmitFeedback.WasPressed)
		{
			IAppState curState = App.Director.PeekState();
			if (!(curState is FeedbackDialog) && !(curState is Assets) && !(curState is ZeroButtonDialog) && !(curState is CustomizeInputDialog))
			{
				App.Director.PushState(new FeedbackDialog());
			}
		}
		if (Inputs.General.RestartApp.WasPressed)
		{
			RestartApp();
		}
		if (Inputs.General.IncreaseUIScale.WasPressed)
		{
			Settings.DpiScaleMode++;
		}
		if (Inputs.General.DecreaseUIScale.WasPressed)
		{
			Settings.DpiScaleMode--;
		}
	}

	/// <summary>
	/// Called ever frame to update the trap cursor state.
	/// </summary>
	private static void OnUpdateTrapCursor(object? sender, EventArgs e)
	{
		if (Settings.LockCursor && App.Director.StateCount > 0 && !(App.Director.PeekState() is Assets))
		{
			App.Input.Mouse.Trap();
		}
		else
		{
			App.Input.Mouse.Untrap();
		}
	}

	/// <summary>
	/// Takes a screenshot and saves it to a file.
	/// </summary>
	private static async void TakeScreenshot()
	{
		using TextureData td = await App.Graphics.GetEndOfFrameScreenShot();
		SaveMediaDialog.SaveImage(td);
	}

	/// <summary>
	/// Returns the caption to display on the Window.
	/// </summary>
	protected override string GetWindowCaption()
	{
		string[] args = Environment.GetCommandLineArgs();
		int index = args.IndexOf("--caption");
		string caption;
		if (index >= 0)
		{
			caption = args[index + 1];
		}
		else
		{
			caption = "Cosmoteer";
			if (IsDemo)
			{
				caption += " Demo";
			}
		}
		if (IsDeveloperMode)
		{
			return $"{caption} (DEVELOPER MODE, PID:{Process.GetCurrentProcess().Id})";
		}
		return caption;
	}

	/// <summary>
	/// Returns whether a debug graphics device should be used.
	/// </summary>
	protected override bool GetWindowGfxDebug()
	{
		if (!base.GetWindowGfxDebug())
		{
			return Environment.GetCommandLineArgs().Contains("--gfx-debug");
		}
		return true;
	}

	/// <summary>
	/// Returns whether the application will be configured to automatically use the high-performance GPU if necessary.
	/// </summary>
	protected override bool GetAutoHighPerfGpu()
	{
		return !Environment.GetCommandLineArgs().Contains("--no-auto-high-perf-gpu");
	}

	/// <summary>
	/// Returns the GPU feature level to use, or null to use the highest available.
	/// </summary>
	protected override string? GetWindowFeatureLevel()
	{
		string[] args = Environment.GetCommandLineArgs();
		int index = args.IndexOf("--featurelvl");
		if (index >= 0)
		{
			return args[index + 1];
		}
		return base.GetWindowFeatureLevel();
	}

	/// <summary>
	/// Returns the initial application AppState to give to the Director.
	/// </summary>
	protected override IAppState GetInitState()
	{
		return new Assets(ref s_assets);
	}

	/// <summary>
	/// Returns whether the developer tools should be created and pushed onto the dev state stack.
	/// </summary>
	protected override bool ShouldCreateDeveloperTools()
	{
		return false;
	}

	/// <summary>
	/// Creates the developer tools state, if any.
	/// </summary>
	protected override DeveloperTools CreateDeveloperTools()
	{
		DeveloperTools dt = base.CreateDeveloperTools();
		dt.ToggleInput = Inputs.General.ToggleDevTools;
		dt.AddDebugMenus(OnDebugMenus);
		dt.AddDebugMenus(AtlasTools.OnDebugMenus);
		dt.OnRegisterShellVariables += delegate
		{
			dt.SetScriptVariable("gameapp", this);
			dt.SetScriptVariable("rules", Rules);
			dt.SetScriptVariable("assets", Assets);
		};
		return dt;
	}

	/// <summary>
	/// Called to generate the debug menus.
	/// </summary>
	private void OnDebugMenus(QuickGui gui)
	{
		bool gameOpen;
		using (gui.MenuCategory("Cosmoteer", out gameOpen))
		{
			if (gameOpen)
			{
				FilePath testGameFile = Paths.SavedGamesFolder / "test.savedgame";
				if (gui.MenuItem("Load Test Game", File.Exists(testGameFile) ? null : QuickWidgetModifiers.InputDisabled))
				{
					App.Director.SetState(GameRoot.Load(testGameFile, SPManager.Create, paused: true));
				}
				bool stateOpen;
				using (gui.MenuSubCategory("Initial State", out stateOpen))
				{
					if (stateOpen)
					{
						foreach (InitialState state in Enum.GetValues(typeof(InitialState)))
						{
							if (gui.MenuToggleItem(ToggleButton.Style.Radio, state.ToString(), Settings.InitState == state) && Settings.InitState != state)
							{
								Settings.InitState = state;
								SaveSettings();
							}
						}
					}
				}
				if (gui.MenuItem("Load save from .rec"))
				{
					LoadSaveFromRec();
				}
				if (gui.MenuItem("Edit Rules"))
				{
					App.Dev.OpenEditorWindow(Rules);
				}
				if (gui.MenuItem("Clean Data Folder"))
				{
					DataCleaner.CleanDataFolder();
				}
				Settings.DevModeSPRecording = gui.MenuToggleItem(ToggleButton.Style.Check, "Record Single-Player", Settings.DevModeSPRecording);
				if (Settings.DevModeSPRecording)
				{
					Settings.DevModeSPRecordingAutoLoad = gui.MenuToggleItem(ToggleButton.Style.Check, "Auto-Load After Save", Settings.DevModeSPRecordingAutoLoad);
				}
				Settings.DevModeUseStaticCareerSeed = gui.MenuToggleItem(ToggleButton.Style.Check, "Static Career Seed", Settings.DevModeUseStaticCareerSeed);
				if (gui.MenuItem("Save Settings"))
				{
					SaveSettings();
				}
			}
		}
		bool editorsOpen;
		using (gui.MenuCategory("Editors", out editorsOpen))
		{
			if (editorsOpen)
			{
				if (gui.MenuItem("Texture Generator"))
				{
					App.Director.PushState(TextureGeneratorEditor.Instance);
				}
				if (gui.MenuItem("Planet Generator"))
				{
					App.Director.PushState(PlanetGeneratorEditor.Instance);
				}
				if (gui.MenuItem("Background"))
				{
					App.Director.PushState(BackgroundEditor.Instance);
				}
				if (gui.MenuItem("Particle Effect"))
				{
					App.Director.PushState(ParticleEffectEditor.Instance);
				}
			}
		}
		bool langOpen;
		using (gui.MenuCategory("Language", out langOpen))
		{
			if (langOpen)
			{
				if (gui.MenuItem("Reload Current"))
				{
					Strings.Reload();
				}
				gui.MenuSeparator();
				foreach (LanguageInfo lang in Strings.GetAvailableLanguages())
				{
					bool selected = lang == Strings.CurrentLanguage;
					if (gui.MenuToggleItem(ToggleButton.Style.Radio, lang.Name + " (" + lang.ID + ")", selected) && !selected)
					{
						Strings.LoadLanguage(lang);
					}
				}
			}
		}
		bool musicOpen;
		using (gui.MenuCategory("Music", out musicOpen))
		{
			if (!musicOpen)
			{
				return;
			}
			if (gui.MenuItem("Music Debugger"))
			{
				if (_musicDebugger == null)
				{
					_musicDebugger = new MusicDebugger(Music);
					App.Dev.AddChild(_musicDebugger);
				}
				_musicDebugger.SelfActive = true;
			}
			if (gui.MenuItem("Log Music Stuck Bug"))
			{
				Logger.Log("Logging music stuck bug info...");
				Logger.Log("File path: " + MusicFileTrack.DebugReadingPath);
				long? debugReadingStartSample = MusicFileTrack.DebugReadingStartSample;
				Logger.Log("Start sample: " + debugReadingStartSample);
				debugReadingStartSample = MusicFileTrack.DebugReadingSampleCount;
				Logger.Log("Sample Count: " + debugReadingStartSample);
			}
		}
	}

	/// <summary>
	/// Loads a saved game file from a .rec file.
	/// </summary>
	private static void LoadSaveFromRec()
	{
		string? selectedPath = DesktopFileDialog.Open("Recording files (*.rec)|*.rec", restoreDirectory: true);
		if (selectedPath == null)
		{
			return;
		}
		try
		{
			string filename = selectedPath;
			using FileStream stream = File.OpenRead(filename);
			using BinaryReader reader = new BinaryReader(stream);
			reader.ReadString();
			GameInit init = App.BinarySerializer.Read<GameInit>(reader);
			while (!(App.Director.PeekState() is TitleScreen))
			{
				App.Director.PopState();
			}
			GameRoot game = init.CreateGame(SPManager.Create);
			App.Director.PushState(game);
		}
		catch (Exception ex)
		{
			OneButtonDialog.Show(ex.Message);
		}
	}

	/// <summary>
	/// Generates the fleet tier remap table and saves it to a file.
	/// </summary>
	private static void GenerateFleetTierRemapTable()
	{
		StringBuilder sb = new StringBuilder();
		sb.AppendLine("FleetTierRemapTable");
		sb.AppendLine("[");
		for (int tier = 1; tier <= Rules.CareerMode.Gui.TierValueMaximums.Length; tier++)
		{
			List<List<int>> remaps = _GenerateRemapsForTier(tier);
			if (remaps.Count <= 0)
			{
				continue;
			}
			sb.AppendLine("\t{");
			StringBuilder stringBuilder = sb;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
			handler.AppendLiteral("\t\tOriginalTier = ");
			handler.AppendFormatted(tier);
			stringBuilder.AppendLine(ref handler);
			sb.AppendLine("\t\tNewTiers");
			sb.AppendLine("\t\t[");
			for (int i = 0; i < remaps.Count; i++)
			{
				sb.Append("\t\t\t[");
				List<int> newTiers = remaps[i];
				for (int j = 0; j < newTiers.Count; j++)
				{
					if (j > 0)
					{
						sb.Append(", ");
					}
					sb.Append(newTiers[j]);
				}
				sb.AppendLine("]");
			}
			sb.AppendLine("\t\t]");
			sb.AppendLine("\t}");
		}
		sb.AppendLine("]");
		File.WriteAllText(Paths.DataFolder / "Modes/Career/fleet_tier_remap_table.rules", sb.ToString());
		OneButtonDialog.Show("Saved fleet_tier_remap_table.rules");
		static List<List<int>> _GenerateRemapsForTier(int num)
		{
			List<List<int>> ret = new List<List<int>>();
			int maxValue = _GetFleetValue(num, 1);
			for (int t1 = num - 1; t1 >= 1; t1--)
			{
				int n1 = _GetMaxShipsUnderValue(t1, maxValue);
				if (n1 > 0)
				{
					int remaining = maxValue - _GetFleetValue(t1, n1) + Rules.CareerMode.Gui.TierValueCombineOverhead;
					for (int t2 = t1 - 1; t2 >= 1; t2--)
					{
						int n2 = _GetMaxShipsUnderValue(t2, remaining);
						if (n1 + n2 >= 2 && n2 >= n1 && n1 + n2 <= 12)
						{
							List<int> newTiers2 = new List<int>();
							for (int k = 0; k < n1; k++)
							{
								newTiers2.Add(t1);
							}
							for (int l = 0; l < n2; l++)
							{
								newTiers2.Add(t2);
							}
							if (_IsBetterThanPreviousTiers(newTiers2))
							{
								ret.Add(newTiers2);
							}
						}
					}
					if (n1 >= 2 && n1 <= 12)
					{
						List<int> newTiers3 = new List<int>();
						for (int m = 0; m < n1; m++)
						{
							newTiers3.Add(t1);
						}
						if (_IsBetterThanPreviousTiers(newTiers3))
						{
							ret.Add(newTiers3);
						}
					}
				}
			}
			return ret;
			bool _IsBetterThanPreviousTiers(List<int> tiers)
			{
				foreach (List<int> prevTiers in ret)
				{
					if (!_IsBetterThan(tiers, prevTiers))
					{
						return false;
					}
				}
				return true;
			}
		}
		static int _GetFleetValue(int shipTier, int shipCount)
		{
			int baseValue = Rules.CareerMode.Gui.TierValueMaximums[shipTier - 1];
			int overhead = Rules.CareerMode.Gui.TierValueCombineOverhead;
			return (baseValue - overhead) * shipCount + overhead;
		}
		static int _GetMaxShipsUnderValue(int shipTier, int maxValue)
		{
			int n;
			for (n = 1; _GetFleetValue(shipTier, n) <= maxValue; n++)
			{
			}
			return n - 1;
		}
		static bool _IsBetterThan(List<int> tiers, List<int> prevTiers)
		{
			if (tiers.Count > prevTiers.Count)
			{
				return true;
			}
			for (int k = 0; k < tiers.Count; k++)
			{
				if (tiers[k] > prevTiers[k])
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Generates the decal whitelist file for each decal folder.
	/// </summary>
	private static void GenerateDecalWhitelists()
	{
		ShipRules[] ships = Rules.Ships;
		foreach (ShipRules shipRules in ships)
		{
			IEnumerable<DecalGroupRules> roofDecalGroups = shipRules.Roofs.RoofDecalGroups;
			foreach (DecalGroupRules group in roofDecalGroups ?? Enumerable.Empty<DecalGroupRules>())
			{
				AbsolutePath[] folders = group.Folders;
				foreach (AbsolutePath folder in folders)
				{
					using StreamWriter writer = new StreamWriter(folder / "whitelist.txt");
					string[] files = Directory.GetFiles(folder, "*.png");
					foreach (string filename in files)
					{
						writer.WriteLine(Path.GetFileNameWithoutExtension(filename));
					}
				}
			}
		}
	}

	/// <summary>
	/// Registers any custom serializers and deserializers that need registering.
	/// </summary>
	protected override void RegisterCustomSerializersAndDeserializers()
	{
		base.RegisterCustomSerializersAndDeserializers();
		if (IsDeveloperMode)
		{
			App.ObjectTextSerializer.RegisterCustomDeserializer(new PathDeserializer());
		}
	}

	/// <summary>
	/// Creates the Platform object for the current operating system.
	/// </summary>
	protected override Platform CreatePlatform()
	{
		Platform platform = base.CreatePlatform();
		if (IsHeadlessMode)
		{
			return new HeadlessPlatform(platform);
		}
		return platform;
	}

	/// <summary>
	/// Creates the Window.
	/// </summary>
	protected override Window CreateWindow()
	{
		Window window = base.CreateWindow();
		window.MinWholeWindowSize = new IntVector2(1024, 720);
		window.ResizedOrModeChanged += OnWindowResized;
		window.Deactivated += OnWindowDeactivated;
		window.Activated += OnWindowActivated;
		window.Minimized += OnWindowDeactivated;
		window.Restored += OnWindowActivated;
		if (IsDeveloperMode)
		{
			window.DragEnter += OnDragEnter;
			window.DragDrop += OnDragDrop;
		}
		return window;
	}

	/// <summary>
	/// Creates the GraphicsManager
	/// </summary>
	protected override GraphicsManager CreateGraphicsManager()
	{
		GraphicsManager gfx = base.CreateGraphicsManager();
		gfx.Textures.CustomTextureLoader = TextureCache.LoadTexture;
		gfx.Textures.DefaultHotReload = IsDeveloperMode;
		gfx.Shaders.ShaderCache = ShaderCache.Instance;
		gfx.Shaders.DefaultHotReload = IsDeveloperMode;
		Logger.Log("Max Texture Size: " + gfx.Capabilities.MaxTextureSize);
		return gfx;
	}

	/// <summary>
	/// Creates the AudioManager.
	/// </summary>
	protected override AudioManager CreateAudioManager()
	{
		if (Environment.GetCommandLineArgs().Contains("--no-audio"))
		{
			Logger.Log("Not using audio as specified on the command-line.");
			return new NullAudioManager();
		}
		try
		{
			AudioManager ret = App.Platform.CreateAudioManager();
			ret.Sounds.DefaultHotReload = IsDeveloperMode;
			if (IsDeveloperMode)
			{
				ret.Sounds.CustomSoundLoader = (string filepath) =>
				{
					DataCleaner.MarkFileUsed(filepath);
					return SoundStream.FromFile(filepath);
				};
			}
			Logger.Log("Created audio manager.");
			return ret;
		}
		catch (Exception ex)
		{
			Logger.LogError("Error creating AudioManager: " + ex);
			ErrorReporter.OnException(ex);
			return new NullAudioManager();
		}
	}

	/// <summary>
	/// Creates the Director.
	/// </summary>
	protected override Director CreateDirector()
	{
		Director director = base.CreateDirector();
		director.ExitRequested += OnExitRequested;
		director.DrawEnded += OnDrawPostShader;
		return director;
	}

	/// <summary>
	/// Returns the order in which the various parts of the game loop are executed.
	/// </summary>
	protected override GameLoopOrder GetDirectorGameLoopOrder()
	{
		return GameLoopOrder.UpdateInputDrawPresent;
	}

	/// <summary>
	/// When not overridden, sets up logging to intercept console IO and output all logs to a "log.txt" file.
	/// </summary>
	protected override void SetupLogging()
	{
		Directory.CreateDirectory(Paths.LogsFolder);
		base.SetupLogging();
		Logger.Log("Cosmoteer version 0.30.5a build 0.30.5a_steam");
		Logger.Log($"Build Date: {BuildInfo.BuildDate}");
		Logger.Log("Build Commit: " + BuildInfo.GitCommitHash);
		if (IsNoModsMode)
		{
			Logger.Log("Running in --no-mods mode. All mods have been disabled.");
		}
		if (IsDeveloperMode)
		{
			Logger.Log("Developer mode enabled.");
		}
		if (Steam.CloudPreparationMessage is { } cloudMessage)
		{
			Logger.Log(cloudMessage);
		}
		if (Steam.IsInitialized)
		{
			Logger.Log("Steam API successfully initialized.");
		}
		else if (Steam.InitializationError is { } steamError)
		{
			Logger.LogError(steamError);
		}
	}

	/// <summary>
	/// Removes the oldest files in the specified folder such that there are no more than the specified number of files remaining.
	/// </summary>
	public static void RemoveOldFiles(string folder, string extension, int maxToKeep, Action<string>? onFileDeleted = null)
	{
		try
		{
			List<string> existingFiles = new List<string>(Directory.GetFiles(folder, "*" + extension));
			existingFiles.Sort((string file1, string file2) => File.GetLastWriteTime(file2).CompareTo(File.GetLastWriteTime(file1)));
			for (int i = maxToKeep; i < existingFiles.Count; i++)
			{
				File.Delete(existingFiles[i]);
				onFileDeleted?.Invoke(existingFiles[i]);
			}
		}
		catch (Exception ex)
		{
			Logger.LogError(ex.ToString());
		}
	}

	/// <summary>
	/// Returns the OTFile that stores the application settings.
	/// </summary>
	protected override OTFile GetSettingsFile(FilePath path)
	{
		if (!File.Exists(path))
		{
			return new OTFile();
		}
		try
		{
			using StreamReader reader = new StreamReader(path);
			string text = reader.ReadToEnd();
			text = text.Replace("StarWrightApp", "GameApp");
			text = text.Replace("StarWright", "Cosmoteer");
			text = text.Replace("Cosmoteer.Game.Tutorials", "Cosmoteer.Tutorials");
			text = text.Replace("Cosmoteer.ID`1", "Cosmoteer.Data.ID`1");
			using StringReader sr = new StringReader(text);
			OTFile ret = new OTFile(sr);
			ret.FilePath = new AbsolutePath(path);
			return ret;
		}
		catch (Exception ex)
		{
			Logger.LogError(ex.ToString());
			return new OTFile();
		}
	}

	/// <summary>
	/// Called when the game window has been resized.
	/// </summary>
	private static void OnWindowResized(object? sender, EventArgs e)
	{
		Settings.ApplyDpiScaling();
	}

	/// <summary>
	/// Called when the game window has lost input focus.
	/// </summary>
	private static void OnWindowDeactivated(object? sender, EventArgs e)
	{
		if (Settings.MuteWhenUnfocused && AudioGroups.Master != null)
		{
			AudioGroups.Master.Volume = 0f;
		}
	}

	/// <summary>
	/// Called when teh game window has gained input focus.
	/// </summary>
	private static void OnWindowActivated(object? sender, EventArgs e)
	{
		Settings.ApplyMasterVolume();
	}

	/// <summary>
	/// Called when an exception is thrown that was not caught by the application.
	/// </summary>
	protected override void OnUnhandledException(Exception ex)
	{
		try
		{
			if (App.Director != null)
			{
				foreach (IAppState state in App.Director.States)
				{
					if (state is GameRoot game)
					{
						foreach (Ship ship in game.Sim.Ships)
						{
							LostShipSaver.OnShipPotentiallyLost(ship, game.Sim.Mode, disposeWhenDone: false, asynchronous: false);
						}
					}
				}
			}
		}
		catch (Exception saveError)
		{
			Logger.LogError("Error saving ships during crash recovery: " + saveError);
		}
		base.OnUnhandledException(ex);
	}

	/// <summary>
	/// Called immediately after an unhandled exception has been logged to the logger.
	/// </summary>
	protected override void OnUnhandledExceptionLogged(Exception ex)
	{
		if (App.Preferences != null)
		{
			ErrorReporter.OnException(ex);
		}
	}

	/// <summary>
	/// Allows the implementing application to add extra error details.
	/// </summary>
	protected override void AddExtraErrorDetails(Platform platform, Exception ex, ref string details)
	{
		if (!Strings.IsLoaded)
		{
			try
			{
				Strings.AfterModsApplied();
			}
			catch
			{
				return;
			}
		}
		Exception innermost = _GetInnermostException();
		details = innermost.Message + "\n\n" + details;
		if ((platform.GetPlatformExceptionType(ex) == PlatformExceptionType.GpuCrash ||
			platform.GetPlatformExceptionType(innermost) == PlatformExceptionType.GpuCrash) &&
			Strings.TryGetText("Errors/GpuCrash", out string gpuCrash))
		{
			details = gpuCrash + "\n\n" + details;
		}
		Assets? assets = s_assets;
		if (assets != null && assets.HasMods && Strings.TryGetText("Errors/HasMods", out string hasMods))
		{
			details = hasMods + "\n\n" + details;
		}
		Exception _GetInnermostException()
		{
			Exception current = ex;
			while (current.InnerException != null)
			{
				current = current.InnerException;
			}
			return current;
		}
	}

	/// <summary>
	/// Shows an error message to the user.
	/// </summary>
	protected override void ShowError(Platform platform, string message, string details)
	{
		_fd?.Stop();
#if WINDOWS
		if (!IsHeadlessMode)
		{
			ErrorBox.Show(message, details, _logFilePath, s_assets?.HasMods ?? false);
			return;
		}
#endif
		if (!IsHeadlessMode && s_assets?.HasMods == true)
		{
			platform.ShowError(message, details, _logFilePath, "Restart Without Mods", () =>
			{
				ProcessStartInfo startInfo = CreateRestartStartInfo();
				startInfo.ArgumentList.Add("--no-mods");
				using Process? process = Process.Start(startInfo);
			});
			return;
		}
		platform.ShowError(message, details, _logFilePath);
	}

	/// <summary>
	/// Called right before the application exits.
	/// </summary>
	protected override void OnExiting()
	{
		if (Settings.CycleMainMenuBackground && Rules != null && Rules.Menus != null && Rules.Menus.MainMenuBackgrounds != null)
		{
			Settings.MainMenuBackgroundIndex = Mathx.Wrap(Settings.MainMenuBackgroundIndex + 1, Rules.Menus.MainMenuBackgrounds.Length);
		}
		SynchronizationContext.SetSynchronizationContext(App.Director.SynchronizationContext);
		while (!LostShipSaver.IsReadyToExit)
		{
			Thread.Sleep(0);
			App.Director.SynchronizationContext.HandleQueue();
		}
	}

	/// <summary>
	/// Called to render the active post shader, if any.
	/// </summary>
	private static void OnDrawPostShader(object? sender, EventArgs e)
	{
		if (Rules == null || Rules.PostShaders == null)
		{
			return;
		}
		int index = ((Settings.PostShaderIndex >= 0 && Settings.PostShaderIndex < Rules.PostShaders.Length) ? Settings.PostShaderIndex : 0);
		PostShaderRules rules = Rules.PostShaders[index];
		if (rules.Material != null)
		{
			RenderTarget rt = RenderTargetCache.AllocFullViewport();
			App.Graphics.CopyBackBufferTo(rt);
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
			{
				App.Graphics.SetToMaterial(rules.Material);
				App.Graphics.Texture = rt;
				App.Graphics.SetVector2(ShaderConstantIDs.MouseLoc, (Vector2)App.Mouse.Location / (Vector2)App.Window.Size);
				App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f)));
				App.Graphics.SetToMaterial(null);
			}
			RenderTargetCache.Release(rt);
		}
	}

	/// <summary>
	/// Called when the user has requested to exit the application.
	/// </summary>
	private static async void OnExitRequested(object? sender, CancelEventArgs e)
	{
		if ((bool)Inputs.General.SuppressConfirmation != IsDeveloperMode)
		{
			return;
		}
		e.Cancel = true;
		DateTime now = DateTime.Now;
		DateTime? dateTime = _isShowingQuitDialogSince + TimeSpan.FromSeconds(1L);
		if (now < dateTime || App.Director.PeekState() is ZeroButtonDialog)
		{
			return;
		}
		if (_isShowingQuitDialogSince.HasValue)
		{
			UserExit();
			return;
		}
		string confirmExitMessage = GameRoot.Current?.NetManager.QuitGameText ?? Strings.GetText("TitleScreen/ConfirmExitGame");
		_isShowingQuitDialogSince = DateTime.Now;
		if (await TwoButtonDialog.Show(confirmExitMessage) == TwoButtonDialog.DialogResponse.Option1)
		{
			UserExit();
		}
		_isShowingQuitDialogSince = null;
	}

	/// <summary>
	/// Called when the user is dragging into the game window.
	/// </summary>
	private static void OnDragEnter(object? sender, Halfling.Windows.DragEventArgs e)
	{
		if (IsSavedGameDrop(e))
		{
			e.Accept = true;
		}
	}

	/// <summary>
	/// Called when the user has dragged and dropped into the game window.
	/// </summary>
	private static async void OnDragDrop(object? sender, Halfling.Windows.DragEventArgs e)
	{
		if (!IsSavedGameDrop(e))
		{
			return;
		}
		bool flag = !IsDemo;
		bool flag2 = flag;
		if (flag2)
		{
			flag2 = !(await LoadSaveGameDialog.PromptForModsSync(e.Text, allowModSync: true));
		}
		if (flag2)
		{
			return;
		}
		GameRoot game = await GameRoot.TryLoadAsync(e.Text, SPManager.Create, showLoadingDialog: true, showErrorDialog: true, paused: true);
		if (game != null)
		{
			App.Director.PopStatesUntil((IAppState state) => state is TitleScreen, including: false);
			App.Director.PushState(game);
			App.Clock.ResetThisFrameElapsedTime();
		}
	}

	/// <summary>
	/// Returns whether the specified drag event is for a saved game.
	/// </summary>
	private static bool IsSavedGameDrop(Halfling.Windows.DragEventArgs e)
	{
		if (e.Text != null && File.Exists(e.Text))
		{
			return e.Text.EndsWith(".savedgame", StringComparison.InvariantCultureIgnoreCase);
		}
		return false;
	}

	/// <summary>
	/// Returns the top-most app state that is not a dialog.
	/// </summary>
	private static IAppState GetTopNonDialogState()
	{
		if (!(App.Director.PeekState() is DialogBase))
		{
			return App.Director.PeekState();
		}
		foreach (IAppState state in App.Director.States)
		{
			if (!(state is DialogBase))
			{
				return state;
			}
		}
		throw new InvalidOperationException("All app states were dialogs.");
	}

	/// <summary>
	/// Occasionally displays the wishlist prompt to the player.
	/// </summary>
	private static async void OccasionalWishlistPrompt()
	{
		int hours = 0;
		while (true)
		{
			await App.Clock.UntilElapsed(Time.FromHours(1.0));
			hours++;
			while (true)
			{
				IAppState appState = App.Director.PeekState();
				if ((!(appState is DialogBase) && !(appState is FakeLoadingBackground)) || 1 == 0)
				{
					break;
				}
				await App.Director.UntilNewFrame();
			}
			await WishlistDialog.Show(Strings.KeyStringFmt("Wishlist/HoursFmt", hours));
		}
	}
}
