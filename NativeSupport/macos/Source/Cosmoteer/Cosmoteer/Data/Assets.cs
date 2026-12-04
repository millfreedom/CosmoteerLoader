#define STEAM
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Backgrounds;
using Cosmoteer.Editors;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Textures;
using Cosmoteer.Gui;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career;
using Cosmoteer.Modes.Creative;
using Cosmoteer.Mods;
using Cosmoteer.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Logging;
using Halfling.ObjectText;
using Halfling.Serialization;

namespace Cosmoteer.Data;

/// <summary>
/// Contains all of the application assets loaded on launch.
/// When the state is pushed onto the stack, triggers the loading of assets in a background thread.
/// </summary>
internal class Assets : GuiRoot
{
	private ProgressTracker? _pt;

	private Thread? _loaderThread;

	private volatile bool _loaded;

	private float? _oldFpsLimit;

	private readonly List<ModInfo> _loadedMods = new List<ModInfo>();

	private bool _modsDisabledOnUpgrade;

	private readonly List<(string ModID, string Error)>? _modLoadErrors = (GameApp.IsDeveloperMode ? null : new List<(string, string)>());

	private readonly ProgressBar _progressBar;

	private Label? _uncachedLabel;

	private readonly Texture? _bgTexture;

	private readonly Shader? _bgShader;

	private bool _skipInitState;

	/// <summary>
	/// Gets the root object containing all of the game rules.
	/// </summary>
	public Rules Rules { get; private set; }

	/// <summary>
	/// Gets or sets whether mods have been loaded.
	/// </summary>
	public bool HasMods { get; private set; }

	/// <summary>
	/// Gets a list of the mods that are currently loaded.
	/// </summary>
	public Dictionary<ModData, AbsolutePath> LoadedMods { get; } = new Dictionary<ModData, AbsolutePath>();

	/// <summary>
	/// Gets a list of the mods that are loaded that effect gameplay.
	/// </summary>
	public HashSet<ModData> LoadedGameplayMods { get; } = new HashSet<ModData>();

	/// <summary>
	/// Gets or sets whether uncached assets are being loaded.
	/// </summary>
	public bool LoadingUncachedAssets { get; set; }

	/// <summary>
	/// Creates the Assets object.
	/// </summary>
	public Assets(ref Assets? assets)
	{
		assets = this;
		OTFile otf = new OTFile(Paths.LoadingScreenFile);
		if (App.Graphics.Capabilities.MaxTextureSize.X >= 4096 && App.Graphics.Capabilities.MaxTextureSize.Y > 4096 && (App.Window.Size.X > 1920 || App.Window.Size.Y > 1080))
		{
			Image background = new Image();
			App.ObjectTextSerializer.ReadContentFromPath(otf, "Background2x", background);
			AddChild(background);
			_bgTexture = background.Sprite.Texture;
			_bgShader = background.Sprite.Shader;
		}
		else
		{
			Image background2 = new Image();
			App.ObjectTextSerializer.ReadContentFromPath(otf, "Background", background2);
			AddChild(background2);
			_bgTexture = background2.Sprite.Texture;
			_bgShader = background2.Sprite.Shader;
		}
		_progressBar = new ProgressBar();
		App.ObjectTextSerializer.ReadContentFromPath(otf, "LoadingBar", _progressBar);
		_progressBar.Value = 0f;
		AddChild(_progressBar);
	}

	/// <summary>
	/// Returns the mod, if any, that contains the specified path.
	/// </summary>
	public ModData? GetMatchingLoadedMod(AbsolutePath path)
	{
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		foreach (var (mod, modPath) in LoadedMods)
		{
			if (path.IsSubPathOf(modPath))
			{
				return mod;
			}
		}
		return null;
	}

	/// <summary>
	/// Draws the user interface to the screen.
	/// </summary>
	public override void Draw()
	{
		App.Graphics.Clear();
		if (_pt != null)
		{
			_progressBar.Value = _pt.CurrentProgress;
		}
		base.Draw();
		if (_skipInitState)
		{
			Font font = Font.Default;
			GraphicsManager graphics = App.Graphics;
			Vector2 zero = Vector2.Zero;
			Color red = Color.Red;
			int pixelSize = (int)(16f * GuiRoot.GlobalUIScale);
			font.DrawText(graphics, "Skipping initial state.", zero, red, default, pixelSize, 1f, FontStyle.Regular, 0f, orthographic: true);
		}
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		if (GameApp.IsDeveloperMode && _pt != null)
		{
			_CreateUncachedLabel(setText: false);
			_uncachedLabel.Text = _pt.CurrentSubOperationNameStack;
		}
		else if (LoadingUncachedAssets && Strings.IsLoaded)
		{
			_CreateUncachedLabel(setText: true);
		}
		if (GameApp.IsDeveloperMode && (bool)App.Keyboard.ViTildeBacktick)
		{
			_skipInitState = true;
		}
		if (_loaded)
		{
			OnFinishedLoading();
		}
		[MemberNotNull("_uncachedLabel")]
		void _CreateUncachedLabel(bool setText)
		{
			if (_uncachedLabel == null)
			{
				OTFile otf = new OTFile(Paths.LoadingScreenFile);
				_uncachedLabel = new Label();
				App.ObjectTextSerializer.ReadContentFromPath(otf, "LoadingUncachedLabel", _uncachedLabel);
				if (setText)
				{
					_uncachedLabel.TextProvider = Strings.KeyString("Misc/LoadingUncachedAssets");
				}
				AddChild(_uncachedLabel);
			}
		}
	}

	/// <summary>
	/// Called when the game has finished loading.
	/// </summary>
	private async void OnFinishedLoading()
	{
		Settings.OnFinishedLoading();
		await UntilUpdate();
		if (GameApp.IsDeveloperMode)
		{
			App.Setters.Dev = GameApp.Instance.CreateDevTools();
			App.Director.PushDevState(App.Dev);
		}
		GameApp.Instance.SettingsFile.MakeAtPath("InputSettings");
		Inputs.ReadFrom(App.ObjectTextSerializer.GetGenericReaderForPath(GameApp.Instance.SettingsFile, "InputSettings"));
		TitleScreen titleScreen = new TitleScreen();
		App.Director.SetState(titleScreen);
		switch ((GameApp.IsDeveloperMode && !_skipInitState) ? Settings.InitState : GameApp.InitialState.MainMenu)
		{
		case GameApp.InitialState.NewGameCareerMode:
		{
			ShipFile starterShip = Rules.CareerMode.StarterShips[Mathx.Max(Settings.DefaultCareerModeStarterShip, 0)].Ship;
			string shipName = starterShip.ShipName;
			byte[] shipData = Ship.LoadBytes(starterShip.FilePath);
			ulong seed = (Settings.DevModeUseStaticCareerSeed ? Settings.DevModeStaticCareerSeed : App.Rand.UInt64());
			CareerInit init = new CareerInit(null, Settings.DefaultCareerModeMapSize, Settings.DefaultCareerModeCombatDifficulty, Settings.DefaultCareerModeEconDifficulty, Settings.DefaultCareerModeCrewScarcity, Settings.DefaultCareerModeDisableCrewConstruction, Settings.DefaultCareerModeDisableExploration, Settings.DefaultCareerModeDisableSalvaging, Settings.DefaultCareerModeDisableNebulas, enableIronmanMode: false, null, seed, (shipName, shipData));
			GameRoot game = init.CreateGame(SPManager.Create);
			App.Director.PushState(game);
			break;
		}
		case GameApp.InitialState.NewGameCreativeMode:
		{
			CreativeInit init2 = new CreativeInit(null, Settings.DefaultCreativeModeMapSize, Settings.DefaultCreativeModeSimGenFlags, App.Rand.UInt64());
			GameRoot game4 = init2.CreateGame(SPManager.Create);
			App.Director.PushState(game4);
			break;
		}
		case GameApp.InitialState.LoadTestGame:
		{
			string savedGameFile = Paths.SavedGamesFolder / "Test.savedgame";
			if (File.Exists(savedGameFile))
			{
				GameRoot game2 = null;
				Task.Run(() => game2 = GameRoot.TryLoad(savedGameFile, SPManager.Create, showErrorDialog: false, paused: true)).Wait();
				if (game2 != null)
				{
					game2.SetMainThread(Thread.CurrentThread);
					App.Director.PushState(game2);
				}
			}
			break;
		}
		case GameApp.InitialState.LoadLastSave:
		{
			string savedGameFile2 = GameRoot.GetLastSavedGame();
			if (savedGameFile2 != null)
			{
				GameRoot game3 = null;
				Task.Run(() => game3 = GameRoot.TryLoad(savedGameFile2, SPManager.Create, showErrorDialog: false, paused: true)).Wait();
				if (game3 != null)
				{
					game3.SetMainThread(Thread.CurrentThread);
					App.Director.PushState(game3);
				}
			}
			break;
		}
		case GameApp.InitialState.MultiplayerLobby:
			if (!GameApp.IsDemo)
			{
				GameApp.InitializeNetworking();
				App.Director.PushState(LobbyScreen.CreateDefault(titleScreen.Background));
				break;
			}
			goto default;
		case GameApp.InitialState.TextureGeneratorEditor:
			App.Director.PushState(TextureGeneratorEditor.Instance);
			break;
		case GameApp.InitialState.PlanetGeneratorEditor:
			App.Director.PushState(PlanetGeneratorEditor.Instance);
			break;
		case GameApp.InitialState.BackgroundEditor:
			App.Director.PushState(BackgroundEditor.Instance);
			break;
		case GameApp.InitialState.ParticleEffectEditor:
			App.Director.PushState(ParticleEffectEditor.Instance);
			break;
		default:
			if (_modsDisabledOnUpgrade)
			{
				OneButtonDialog.Show(Strings.GetText("Mods/AutoDisabled"));
			}
			break;
		}
		GameApp.Instance.OnGameBooted();
		if (_modLoadErrors != null)
		{
			ShowErrors(_modLoadErrors);
		}
	}

	/// <summary>
	/// Shows an error box for each of the specified errors.
	/// </summary>
	private static async void ShowErrors(IEnumerable<(string ModID, string Error)> errors)
	{
		foreach (var (modID, error) in errors)
		{
			await ExceptionDialog.Show(Strings.FormatText("Mods/ModLoadError", modID, error));
		}
	}

	/// <summary>
	/// Called soon after this state becomes the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void ActivatedDelayed()
	{
		_oldFpsLimit = App.Window.FpsLimit;
		App.Window.FpsLimit = 30f;
		App.Window.Cursors.ShowCursor = false;
	}

	/// <summary>
	/// Called soon after this state loses its top position in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void DeactivatedDelayed()
	{
		App.Window.FpsLimit = _oldFpsLimit;
		App.Window.Cursors.ShowCursor = true;
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override async void Pushed()
	{
		base.Pushed();
		App.Director.ExitRequested += OnExitRequested;
		await WaitForWorkshopDownloads();
		if (_pt == null)
		{
			_pt = new ProgressTracker();
			_loaderThread = new Thread(LoaderThread)
			{
				IsBackground = true,
				Name = "Asset Loader"
			};
			_loaderThread.Start();
		}
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		base.Popped();
		App.Director.ExitRequested -= OnExitRequested;
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PoppedDelayed()
	{
		base.PoppedDelayed();
		_bgTexture?.Dispose();
		_bgShader?.Dispose();
	}

	/// <summary>
	/// Called when the player requests that the application exit.
	/// </summary>
	private static void OnExitRequested(object? sender, CancelEventArgs e)
	{
		Environment.Exit(0);
	}

	/// <summary>
	/// Called in a separate thread to load the application assets in the background.
	/// </summary>
	private void LoaderThread()
	{
		DateTime start = DateTime.Now;
		OTFile rulesFile = new OTFile(Paths.RulesFile);
		if (!GameApp.IsDemo)
		{
			ApplyPreLoadMods(rulesFile);
		}
		Strings.AfterModsApplied();
		using (SerialState state = SerialState.BeginOperation())
		{
			state.SetCustomObject<Action<Rules>>(SetRulesInstance);
			Rules rules = App.ObjectTextSerializer.Read<Rules>(rulesFile, ReadFlags.None, _pt);
		}
		if (!GameApp.IsDemo)
		{
			ApplyPostLoadMods();
		}
		if (GameApp.IsDeveloperMode)
		{
			foreach (OTFile otf in rulesFile.ReferencedFiles)
			{
				DataCleaner.MarkFileUsed(otf.FilePath);
			}
		}
		double seconds = (DateTime.Now - start).TotalSeconds;
		Logger.Log($"Loaded game data in {seconds:.0} seconds.");
		if (GameApp.IsDeveloperMode && Environment.GetCommandLineArgs().Contains("--cleandata"))
		{
			DataCleaner.CleanDataFolder();
			Environment.Exit(0);
		}
		else
		{
			_loaderThread = null;
			_loaded = true;
		}
	}

	/// <summary>
	/// Applies enabled mods to the specified rules file.
	/// </summary>
	private void ApplyPreLoadMods(OTFile rulesFile)
	{
		ModInfo.RefreshEnabledModPaths();
		if (GameApp.IsNoModsMode)
		{
			return;
		}
		bool autoDisable = Settings.AutoDisableMods && Settings.LastGameVersion != "0.30.5a" && !Versions.ModCompatibleGameVersions.Contains(Settings.LastGameVersion);
		Logger.Log("Enabled mods:");
		foreach (ModInfo modInfo in ModInfo.LoadMods(loadActions: true, enabledOnly: true, autoDisable, out _modsDisabledOnUpgrade, _modLoadErrors))
		{
			string modID;
			if (modInfo.SteamID != null)
			{
				modID = "Workshop ID " + modInfo.SteamID;
			}
			else
			{
				modID = ((modInfo.InstallSource == ModInstallSource.BuiltIn) ? "Built-in" : "User Folder");
			}
			Logger.Log($"\t[{modID}] - {modInfo.ID} ({modInfo.Version})");
			HasMods = true;
			modInfo.ApplyPreLoadMods(rulesFile);
			_loadedMods.Add(modInfo);
			LoadedMods.Add(new ModData(modInfo), modInfo.Folder);
			if (modInfo.ModifiesGameplay)
			{
				LoadedGameplayMods.Add(new ModData(modInfo));
			}
		}
	}

	/// <summary>
	/// Applies enabled mods to the loaded game data.
	/// </summary>
	private void ApplyPostLoadMods()
	{
		if (GameApp.IsNoModsMode)
		{
			return;
		}
		foreach (ModInfo modInfo in _loadedMods)
		{
			modInfo.ApplyPostLoadMods();
		}
		_loadedMods.Clear();
	}

	/// <summary>
	/// Sets the Rules property to the specified object.
	/// </summary>
	private void SetRulesInstance(Rules rules)
	{
		Rules = rules;
	}

	/// <summary>
	/// Waits for any workshop items to finish downloading.
	/// </summary>
	private async Task WaitForWorkshopDownloads()
	{
		if (Steam.IsInitialized && !GameApp.IsNoModsMode && Settings.EnabledMods.Count != 0 && Steam.CountInProgressDownloads() > 0)
		{
			OTFile otf = new OTFile(Paths.LoadingScreenFile);
			Label lbl = new Label();
			App.ObjectTextSerializer.ReadContentFromPath(otf, "LoadingUncachedLabel", lbl);
			lbl.Text = "Waiting for Steam Workshop downloads to finish.\nPress SPACEBAR to skip.";
			AddChild(lbl);
			Steam.LogInProgressDownloads();
			while (Steam.CountInProgressDownloads() > 0 && !App.Keyboard.ViSpace)
			{
				await App.Director.UntilNewFrame();
			}
			RootWidget.Children.Remove(lbl);
		}
	}
}
