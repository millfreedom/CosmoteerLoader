using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Halfling;
using Halfling.Application;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Logging;
using Halfling.ObjectBits;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Game;

internal class GameSaveHandler
{
	/// <summary>
	/// When Dispose is called, calls <see cref="M:Cosmoteer.Game.GameSaveHandler.UnblockGameSaving" />.
	/// </summary>
	public readonly struct GameSavingUnblocker : IDisposable
	{
		private readonly GameSaveHandler _saveHandler;

		public GameSavingUnblocker(GameSaveHandler saveHandler)
		{
			if (saveHandler == null)
			{
				throw new ArgumentNullException("saveHandler");
			}
			_saveHandler = saveHandler;
		}

		public void Dispose()
		{
			_saveHandler.UnblockGameSaving();
		}
	}

	/// <summary>
	/// Use for passing around the player facing data involved in saving a game
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class SaveHeaderInfo
	{
		[Serialize(Optional = true)]
		public string? Mode;

		[Serialize(Alias = "Thumbnail", Optional = true)]
		public byte[]? ThumbnailData;

		[Serialize(Optional = true)]
		public int? Credits;

		[Serialize(Optional = true)]
		public int? Fame;

		[Serialize(Optional = true)]
		public Range<int>? Tier;

		[Serialize(Optional = true)]
		public List<ModData>? Mods;

		[Serialize(Optional = true)]
		public bool IronmanMode;
	}

	public static readonly char[] SAVE_FILE_HEADER = new char[9] { 'C', 'O', 'S', 'M', 'O', 'S', 'A', 'V', 'E' };

	public static readonly char[] SAVE_FILE_HEADER_OLD = new char[9] { 'C', 'O', 'S', 'M', 'O', 'G', 'A', 'M', 'E' };

	private static readonly IntVector2 THUMBNAIL_SIZE = new IntVector2(160, 90);

	private readonly GameRoot _game;

	private int _gameSaveBlocks;

	/// <summary>
	/// The number of blocks currently applied to saving the game.
	/// </summary>
	public int GameSaveBlocks => _gameSaveBlocks;

	/// <summary>
	/// Gets whether the player cannot currently save the game.
	/// </summary>
	public bool IsGameSavingBlocked => _gameSaveBlocks > 0;

	/// <summary>
	/// Whether the game is currently saving asynchronously.
	/// </summary>
	public bool IsSavingAsync { get; private set; }

	/// <summary>
	/// Gets the file from or to which the game was last loaded or saved, or null if it hasn't been saved yet.
	/// </summary>
	public AbsolutePath? LastSaveFile { get; private set; }

	/// <summary>
	/// The time of the last save operation.
	/// </summary>
	public Time LastSaveTime
	{
		get;
		private set
		{
			if (!(value == field))
			{
				field = value;
				LastSaveTimeChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public event EventHandler<EventArgs>? LastSaveTimeChanged;

	public GameSaveHandler(GameRoot game, AbsolutePath? sourceFile)
	{
		_game = game;
		_game.PushingDelayed += OnGameRootPushed;
		LastSaveFile = sourceFile;
	}

	/// <summary>
	/// Populates the <paramref name="saveFiles" /> collection with all existing save files of the enabled types.
	/// </summary>
	public static void GetSaveFiles(ICollection<string> saveFiles, bool manualSaves = true, bool autoSaves = true, bool quickSaves = true)
	{
		if (manualSaves && Directory.Exists(Paths.SavedGamesFolder))
		{
			saveFiles.AddRange(SavedGameLibrary.EnumerateSaveFiles(Paths.SavedGamesFolder));
		}
		if (autoSaves && Directory.Exists(Paths.AutoSavesFolder))
		{
			saveFiles.AddRange(SavedGameLibrary.EnumerateSaveFiles(Paths.AutoSavesFolder));
		}
		if (quickSaves && Directory.Exists(Paths.QuickSavesFolder))
		{
			saveFiles.AddRange(SavedGameLibrary.EnumerateSaveFiles(Paths.QuickSavesFolder));
		}
	}

	/// <summary>
	/// Returns the saved game with the most recent timestamp, or null if there are no saved games.
	/// </summary>
	public static string? GetLastSavedGame()
	{
		TempList<string> saveFiles = TempList<string>.Alloc();
		GetSaveFiles(saveFiles);
		string latestFilename = null;
		DateTime latestTime = DateTime.MinValue;
		foreach (string filename in saveFiles)
		{
			DateTime time = File.GetLastWriteTime(filename);
			if (time > latestTime)
			{
				latestFilename = filename;
				latestTime = time;
			}
		}
		return latestFilename;
	}

	/// <summary>
	/// Saves the game to an automatically-determined filename.
	/// </summary>
	public async void QuickSave()
	{
		if (_game.Mode.IsIronmanModeEnabled)
		{
			await TrySaveIfIronmanAsync(exitingGame: false);
		}
		else
		{
			string saveGameName = $"Quick-Save {DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
			string filepath = Paths.QuickSavesFolder / (saveGameName + ".savedgame");
			await TrySaveAsAsync(filepath, showSavingDialog: true, showErrorDialog: true, "LoadSaveGame/QuickSaving");
			try
			{
				GameApp.RemoveOldFiles(Paths.QuickSavesFolder, ".savedgame", Mathx.Max(Settings.QuickSavesToKeep, 1));
			}
			catch (Exception e)
			{
				Logger.Log("Attempted to save to: " + filepath);
				ErrorReporter.OnException(e);
			}
		}
		App.Clock.ResetThisFrameElapsedTime();
	}

	/// <summary>
	/// Attempts to asynchronously save the game to the specified file, returning true if successful.
	/// </summary>
	/// <param name="showSavingDialog">If true, a "Saving..." dialog box will be displayed while the game is being saved.</param>
	/// <param name="showErrorDialog">If true, a dialog box will be displayed if there is an error saving the game.</param>
	/// <param name="savingStringKey">The key of the text to display in the saving dialog.</param>
	public async Task<bool> TrySaveAsAsync(string filepath, bool showSavingDialog, bool showErrorDialog, string savingStringKey = "LoadSaveGame/Saving")
	{
		ArgumentNullException.ThrowIfNull(filepath, "filepath");
		try
		{
			if (IsGameSavingBlocked)
			{
				throw new InvalidOperationException("Game saving is currently blocked.");
			}
			if (!_game.Mode.AllowSaveGame)
			{
				throw new InvalidOperationException("Game mode does not allow the game to be saved.");
			}
		}
		catch (Exception e)
		{
			await _OnSaveDisallowed(e);
			return false;
		}
		IsSavingAsync = true;
		ZeroButtonDialog zbd = null;
		Task zbdTask = null;
		if (showSavingDialog)
		{
			zbd = new ZeroButtonDialog(Strings.GetText(savingStringKey));
			zbd.BeforeFrameInput += delegate
			{
				if (Inputs.Game.PauseToggle.WasPressed)
				{
					_game.Gui.GameSpeedBar.TogglePaused();
				}
				if (Inputs.Game.IncreaseSpeed.WasPressed)
				{
					_game.Gui.GameSpeedBar.IncreaseSpeed();
				}
				if (Inputs.Game.DecreaseSpeed.WasPressed)
				{
					_game.Gui.GameSpeedBar.DecreaseSpeed();
				}
				_game.Gui.PausedLabel.SelfActive = _game.Sim.IsPaused.Displayed;
			};
			zbdTask = App.Director.PushState(zbd, PopTaskMode.AfterLimbo);
			await App.Clock.UntilElapsed(0.3f);
		}
		string error = null;
		bool ret = false;
		try
		{
			await Task.Run(() =>
			{
				SaveAs(filepath);
			});
			ret = true;
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			ErrorReporter.OnException(ex);
			if (showErrorDialog)
			{
				error = ((!(ex is UnauthorizedAccessException)) ? Strings.FormatText("Misc/SaveGameError", StringTools.EscapeForXml(filepath), StringTools.EscapeForXml(ex.Message)) : Strings.FormatText("Misc/SaveGameUnauthorizedAccess", StringTools.EscapeForXml(filepath), StringTools.EscapeForXml(ex.Message)));
			}
		}
		if (zbd != null && App.Director.PeekState() == zbd)
		{
			App.Director.PopState(zbd);
			await zbdTask;
		}
		IsSavingAsync = false;
		if (error != null)
		{
			await OneButtonDialog.Show(error);
		}
		if (ret && Settings.DevModeSPRecording && Settings.DevModeSPRecordingAutoLoad && _game.AllowQuickLoad)
		{
			_game.QuickLoad();
		}
		return ret;
		Task _OnSaveDisallowed(Exception ex2)
		{
			Logger.Log(ex2.ToString());
			if (!showErrorDialog)
			{
				return Task.CompletedTask;
			}
			string message = Strings.FormatText("Misc/SaveGameError", StringTools.EscapeForXml(filepath), StringTools.EscapeForXml(ex2.Message));
			return OneButtonDialog.Show(message);
		}
	}

	/// <summary>
	/// Saves the game if in ironman mode. Call before quit/load operations.
	/// Returns false if save failed and user chose to cancel.
	/// </summary>
	public async Task<bool> TrySaveIfIronmanAsync(bool exitingGame)
	{
		if (_game.Mode.IsIronmanModeEnabled && _game.Mode.AllowSaveGame && _game.NetManager.IsHost)
		{
			string filepath = _game.Mode.IronmanSavePath;
			if (!(await TrySaveAsAsync(filepath, showSavingDialog: true, showErrorDialog: false)))
			{
				return await TwoButtonDialog.Show(Strings.GetText("LoadSaveGame/IronmanSaveFailedConfirm")) == TwoButtonDialog.DialogResponse.Option1;
			}
		}
		_game.HasSavedOnExiting = exitingGame;
		return true;
	}

	/// <summary>
	/// Saves the state of the game to the specified stream.
	/// </summary>
	/// <param name="force">If true, the game will be saved even if it is not in a savable state. The save data may not perfectly reproduce the state of the game when it was saved.</param>
	public void SaveTo(Stream stream, out OBNode toNode, bool force = false)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		if (IsGameSavingBlocked && !force)
		{
			throw new InvalidOperationException("Game saving is currently blocked.");
		}
		stream.WriteHeader(SAVE_FILE_HEADER);
		OBNode metadata = new OBNode();
		SaveHeaderInfo saveHeaderInfo = new SaveHeaderInfo();
		saveHeaderInfo.Mode = _game.Mode.GetType().GetCustomAttribute<SerialDerivedTypeAttribute>(inherit: false).TypeName;
		if (!GameApp.IsHeadlessMode)
		{
			using TextureData td = _game.CaptureScreenShot(THUMBNAIL_SIZE, (float)THUMBNAIL_SIZE.X / (float)THUMBNAIL_SIZE.Y);
			using MemoryStream ms = new MemoryStream();
			td.SaveTo(ms, ImageFileFormat.Jpeg);
			saveHeaderInfo.ThumbnailData = ms.ToArray();
		}
		_game.Mode.FillSaveHeaderInfo(saveHeaderInfo);
		if (GameApp.Assets.LoadedGameplayMods.Count > 0)
		{
			saveHeaderInfo.Mods = new List<ModData>(GameApp.Assets.LoadedGameplayMods);
		}
		App.ObjectBitsSerializer.Write(metadata, saveHeaderInfo);
		metadata.WriteTo(stream);
		toNode = new OBNode();
		SaveTo(toNode, ignoreSaveBlocks: true);
		using GZipStream gz = new GZipStream(stream, CompressionMode.Compress, leaveOpen: true);
		using BinaryWriter bw = new BinaryWriter(gz);
		toNode.WriteTo(bw);
	}

	/// <summary>
	/// Saves the state of the game to the specified OBNode.
	/// </summary>
	public void SaveTo(OBNode toNode, bool ignoreSaveBlocks)
	{
		if (!ignoreSaveBlocks && IsGameSavingBlocked)
		{
			throw new InvalidOperationException("Game saving is currently blocked.");
		}
		if (toNode == null)
		{
			throw new ArgumentNullException("toNode");
		}
		App.ObjectBitsSerializer.Write(toNode.GetOrMakeChild("Version"), 10);
		App.ObjectBitsSerializer.Write(toNode, _game);
	}

	/// <summary>
	/// Prevents the game from being saved until a corresponding UnblockGameSaving() call is made.
	/// </summary>
	public GameSavingUnblocker BlockGameSaving()
	{
		Interlocked.Increment(ref _gameSaveBlocks);
		return new GameSavingUnblocker(this);
	}

	/// <summary>
	/// Clears the last save files path
	/// </summary>
	public void ClearLastSave()
	{
		LastSaveFile = null;
	}

	/// <summary>
	/// Saves the state of the game to the specified file.
	/// </summary>
	public void SaveAs(string filepath)
	{
		if (filepath == null)
		{
			throw new ArgumentNullException("filepath");
		}
		if (IsGameSavingBlocked)
		{
			throw new InvalidOperationException("Game saving is currently blocked.");
		}
		if (!_game.Mode.AllowSaveGame)
		{
			throw new InvalidOperationException("Game mode does not allow the game to be saved.");
		}
		LastSaveTime = App.Clock.Time;
		string directory = Path.GetDirectoryName(filepath);
		if (directory != null)
		{
			Directory.CreateDirectory(directory);
		}
		string tempPath = Path.GetTempFileName();
		using (FileStream fs = File.Create(tempPath))
		{
			SaveTo(fs, out OBNode _);
		}
		File.Move(tempPath, filepath, overwrite: true);
		Logger.Log("Saved game as \"" + Path.GetFileNameWithoutExtension(filepath) + "\".");
		LastSaveFile = new AbsolutePath(filepath);
	}

	private void OnGameRootPushed(object? sender, EventArgs args)
	{
		LastSaveTime = App.Clock.Time;
	}

	/// <summary>
	/// Undoes a previous BlockGameSaving() call.
	/// Allows the game to be saved again once all BlockGameSaving() calls are matched with UnblockGameSaving() calls.
	/// </summary>
	private void UnblockGameSaving()
	{
		if (_gameSaveBlocks == 0)
		{
			throw new InvalidOperationException("Too many calls to UnblockGameSaving.");
		}
		Interlocked.Decrement(ref _gameSaveBlocks);
	}
}
