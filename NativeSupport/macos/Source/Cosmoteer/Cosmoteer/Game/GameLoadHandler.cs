using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Logging;
using Halfling.ObjectBits;
using Halfling.Serialization;

namespace Cosmoteer.Game;

internal class GameLoadHandler(GameRoot game)
{
	private readonly GameRoot _game = game;

	public const string SOURCE_FILE_SERIAL_KEY = "SourceFile";

	/// <summary>
	/// Loads the last-saved game.
	/// </summary>
	public void QuickLoad()
	{
		if (!string.IsNullOrEmpty(_game.LastSaveFile))
		{
			_game.NetManager.LoadGame(_game.LastSaveFile);
		}
	}

	/// <summary>
	/// Loads a new GameRoot from the specified file.
	/// </summary>
	public static GameRoot Load(string filepath, NetManagerFactory netManager, bool paused = false)
	{
		using (DataStack.PushStackFrame(new AbsolutePath(filepath)))
		{
			string gameName = Path.GetFileNameWithoutExtension(filepath);
			using FileStream stream = new FileStream(filepath, FileMode.Open, FileAccess.Read);
			GameRoot game = Load(stream, netManager, paused, new AbsolutePath(filepath));
			Logger.Log("Loaded game named '" + gameName + "'.");
			return game;
		}
	}

	/// <summary>
	/// Loads a new GameRoot from the specified stream.
	/// </summary>
	public static GameRoot Load(Stream stream, NetManagerFactory netManager, bool paused = false, AbsolutePath? sourceFile = null)
	{
		if (stream.CheckHeader(GameSaveHandler.SAVE_FILE_HEADER))
		{
			new OBNode(stream);
		}
		else if (!stream.CheckHeader(GameSaveHandler.SAVE_FILE_HEADER_OLD))
		{
			throw new IncompatibleSavedGameVersionException();
		}
		using MemoryStream decompressed = stream.DecompressGzip();
		OBNode node = new OBNode(decompressed);
		return Load(node, netManager, paused, sourceFile);
	}

	/// <summary>
	/// Outputs the header info from the specified file, or default values if there is no header.
	/// </summary>
	public static GameSaveHandler.SaveHeaderInfo GetHeaderInfo(string filepath)
	{
		GameSaveHandler.SaveHeaderInfo saveHeaderInfo = new GameSaveHandler.SaveHeaderInfo();
		try
		{
			using FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Read);
			if (fs.CheckHeader(GameSaveHandler.SAVE_FILE_HEADER))
			{
				OBNode metadata = new OBNode(fs);
				App.ObjectBitsSerializer.ReadContent(metadata, saveHeaderInfo);
				GameSaveHandler.SaveHeaderInfo saveHeaderInfo2 = saveHeaderInfo;
				if (saveHeaderInfo2.Mode == null)
				{
					saveHeaderInfo2.Mode = App.ObjectBitsSerializer.ReadOptionalFromPath<string>(metadata, "Mode", null);
				}
				saveHeaderInfo2 = saveHeaderInfo;
				if (saveHeaderInfo2.ThumbnailData == null)
				{
					saveHeaderInfo2.ThumbnailData = App.ObjectBitsSerializer.ReadOptionalFromPath<byte[]>(metadata, "Thumbnail", null);
				}
			}
		}
		catch
		{
		}
		return saveHeaderInfo;
	}

	/// <summary>
	/// Loads a new GameRoot from the specified OBNode.
	/// </summary>
	public static GameRoot Load(OBNode node, NetManagerFactory netManager, bool paused = false, AbsolutePath? sourceFile = null)
	{
		if (netManager == null)
		{
			throw new ArgumentNullException("netManager");
		}
		SavedGameUpgrader.Upgrade(node);
		using (SerialState.BeginOperation())
		{
			SerialState.CurrentOperation.SetCustomObject(netManager);
			SerialState.CurrentOperation.SetCustomObject("SourceFile", sourceFile);
			GameRoot ret = App.ObjectBitsSerializer.Read<GameRoot>(node);
			if (paused)
			{
				ret.Sim.IsPaused = new MPValue<bool>(value: true);
				ret.Sim.Clock.Paused = true;
				ret.Sim.Clock.ScaleFactor = 0f;
			}
			return ret;
		}
	}

	/// <summary>
	/// Attempts to load a new GameRoot from the specified file. Returns null if it failed.
	/// </summary>
	/// <param name="showErrorDialog">If true and an error occurs, shows a dialog with the error message.</param>
	public static GameRoot? TryLoad(string filepath, NetManagerFactory netManager, bool showErrorDialog, bool paused = false)
	{
		GameRoot ret = null;
		try
		{
			ret = Load(filepath, netManager, paused);
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			if (showErrorDialog)
			{
				OneButtonDialog.Show(Strings.FormatText("Misc/LoadGameError", StringTools.EscapeForXml(ex.GetBaseException().Message)));
			}
		}
		return ret;
	}

	/// <summary>
	/// Asynchronously attempts to load a new GameRoot from the specified file. Returns null if it failed.
	/// </summary>
	/// <param name="showLoadingDialog">If true, a "Loading..." dialog will be displayed while the game is being loaded.</param>
	/// <param name="showErrorDialog">If true and an error occurs, shows a dialog with the error message.</param>
	public static async Task<GameRoot?> TryLoadAsync(string filepath, NetManagerFactory netManager, bool showLoadingDialog, bool showErrorDialog, bool paused = false)
	{
		ZeroButtonDialog zbd = null;
		Task zbdTask = null;
		if (showLoadingDialog)
		{
			zbd = new ZeroButtonDialog(Strings.GetText("LoadSaveGame/Loading"));
			zbdTask = App.Director.PushState(zbd);
			await App.Clock.UntilElapsed(0.3f);
		}
		GameRoot ret = null;
		string error = null;
		try
		{
			ret = await Task.Run(() => Load(filepath, netManager, paused));
			ret.SetMainThread(Thread.CurrentThread);
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			if (showErrorDialog)
			{
				error = Strings.FormatText("Misc/LoadGameError", StringTools.EscapeForXml(ex.GetBaseException().Message));
			}
		}
		if (zbd != null)
		{
			App.Director.PopState(zbd);
			await zbdTask;
		}
		if (error != null)
		{
			await OneButtonDialog.Show(error);
		}
		return ret;
	}
}
