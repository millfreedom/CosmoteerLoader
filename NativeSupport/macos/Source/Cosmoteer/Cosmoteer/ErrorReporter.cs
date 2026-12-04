using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.Logging;
using Halfling.ObjectBits;
using Halfling.Platforms;

namespace Cosmoteer;

/// <summary>
/// Assists with reporting errors and associated files.
/// </summary>
internal static class ErrorReporter
{
	/// <summary>
	/// Gets or sets the saved game that should be attached to the next automated crash report.
	/// </summary>
	public static GameRoot? AttachSavedGameOnCrash { get; set; }

	/// <summary>
	/// Gets a modifiable list of files to attach to the next automated crash report.
	/// </summary>
	public static List<(byte[] Data, string Filename)> AttachFilesOnCrash { get; } = new List<(byte[], string)>();

	/// <summary>
	/// Should be called when an exception occurs in the application.
	/// </summary>
	public static void OnException(Exception e)
	{
		if (e == null)
		{
			throw new ArgumentNullException("e");
		}
		if (!ShouldReportErrors() || !ShouldReportException(e))
		{
			return;
		}
		Dictionary<string, byte[]> attachFiles = new Dictionary<string, byte[]>();
		if (TryGetScreenshot(out byte[] screenshotBytes))
		{
			attachFiles.Add("screenshot.jpg", screenshotBytes);
		}
		if (TryGetSavedGame(out byte[] savedGameBytes))
		{
			attachFiles.Add("game.savedgame", savedGameBytes);
		}
		if (TryGetRecordingFile(out byte[] recordingBytes, out string recordingFilename))
		{
			attachFiles.Add(recordingFilename, recordingBytes);
		}
		foreach (var item in AttachFilesOnCrash)
		{
			byte[] data = item.Data;
			string filename = item.Filename;
			attachFiles[filename] = data;
		}
		SendErrorReport("EXCEPTION", e.ToString(), asynchronous: false, attachFiles);
	}

	/// <summary>
	/// Should be called when a multiplayer game goes out-of-sync.
	/// </summary>
	public static void OnOutOfSync(bool isHost, bool isOriginalClient, int inputTick, bool desyncDebugging)
	{
		if (isOriginalClient && inputTick <= 5000 && desyncDebugging && ShouldReportErrors())
		{
			Dictionary<string, byte[]> attachFiles = new Dictionary<string, byte[]>();
			if (TryGetScreenshot(out byte[] screenshotBytes))
			{
				attachFiles.Add("screenshot.jpg", screenshotBytes);
			}
			if (TryGetRecordingFile(out byte[] recordingBytes, out string recordingFilename))
			{
				attachFiles.Add(recordingFilename, recordingBytes);
			}
			string errorType;
			if (isHost)
			{
				errorType = "OUT OF SYNC (HOST)";
			}
			else
			{
				errorType = ((!isOriginalClient) ? "OUT OF SYNC (NON-ORIGINAL CLIENT)" : "OUT OF SYNC (ORIGINAL CLIENT)");
			}
			SendErrorReport(errorType, "Multiplayer game is out of sync!", asynchronous: true, attachFiles);
		}
	}

	/// <summary>
	/// Should be called when the a saved game fails to load.
	/// </summary>
	public static void OnLoadGameError(string gameName, Exception e)
	{
		if (e == null)
		{
			throw new ArgumentNullException("e");
		}
		if (ShouldReportErrors())
		{
			SendErrorReport("LOAD GAME ERROR", e.ToString(), asynchronous: true);
		}
	}

	/// <summary>
	/// Should be called when the a saved ship fails to load.
	/// </summary>
	public static void OnLoadShipError(string shipName, Exception e)
	{
		if (e == null)
		{
			throw new ArgumentNullException("e");
		}
		if (ShouldReportErrors())
		{
			SendErrorReport("LOAD SHIP ERROR", e.ToString(), asynchronous: true);
		}
	}

	/// <summary>
	/// Returns whether errors of any type should be reported.
	/// </summary>
	private static bool ShouldReportErrors()
	{
		if (GameApp.IsDeveloperMode)
		{
			return false;
		}
		if (Debugger.IsAttached)
		{
			return false;
		}
		if (!Steam.IsInitialized)
		{
			return false;
		}
		if (GameApp.Assets is not { } assets || assets.HasMods || !DataHasher.ValidateDataHash())
		{
			return false;
		}
		if (Platform.IsProton)
		{
			Logger.Log("Is running on Proton. Exception will not be reported.");
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified exception should be reported.
	/// </summary>
	private static bool ShouldReportException(Exception exception)
	{
		PlatformExceptionType exType = App.Platform.GetPlatformExceptionType(exception);
		if (exception is OutOfMemoryException || exType == PlatformExceptionType.OutOfMemory)
		{
			return App.Platform.GetSystemInfo().SystemRAM >= 4000000000u;
		}
		return true;
	}

	/// <summary>
	/// Sends an error report to the server to be logged.
	/// </summary>
	private static async void SendErrorReport(string errorType, string msg, bool asynchronous, Dictionary<string, byte[]>? attachFiles = null)
	{
		StringBuilder sb = new StringBuilder("ERROR TYPE: " + errorType);
		sb.AppendLine();
		sb.AppendLine();
		sb.AppendLine(msg);
		sb.AppendLine();
		Logger.CensorUserFolderIn(sb);
		sb.Append(Logger.History);
		try
		{
			using MultipartFormDataContent formData = new MultipartFormDataContent();
			formData.Add(new StringContent(sb.ToString()), "message");
			if (attachFiles != null)
			{
				foreach (var (filename, bytes) in attachFiles)
				{
					formData.Add(new ByteArrayContent(bytes), filename, filename);
				}
			}
			using HttpClient client = new HttpClient();
			HttpResponseMessage httpResponseMessage = ((!asynchronous) ? client.PostAsync("https://cosmoteer.net/error_report.php", formData).Result : (await client.PostAsync("https://cosmoteer.net/error_report.php", formData)));
			HttpResponseMessage response = httpResponseMessage;
			if (response.IsSuccessStatusCode)
			{
				string text2 = ((!asynchronous) ? response.Content.ReadAsStringAsync().Result : (await response.Content.ReadAsStringAsync()));
				string responseMsg = text2;
				Logger.Log(responseMsg);
			}
			else
			{
				Logger.Log("Error reporting error: " + response.StatusCode);
			}
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
		}
	}

	/// <summary>
	/// Attempts to take a screenshot of the current application state for attaching to an error report.
	/// </summary>
	private static bool TryGetScreenshot([MaybeNullWhen(false)] out byte[] screenshotBytes)
	{
		if (App.Window.IsMinimized)
		{
			screenshotBytes = null;
			return false;
		}
		try
		{
			using TextureData td = App.Graphics.GetLastFrameScreenShot();
			_MarkMouseLocation(td);
			using MemoryStream stream = new MemoryStream();
			td.SaveTo(stream, ImageFileFormat.Jpeg);
			screenshotBytes = stream.ToArray();
			return true;
		}
		catch (Exception ex)
		{
			Logger.Log("Exception taking screenshot: " + ex.Message);
			screenshotBytes = null;
			return false;
		}
		static void _MarkMouseLocation(TextureData textureData)
		{
			IntVector2 mouseLoc = App.Mouse.Location;
			int xMin = Mathx.Max(mouseLoc.X - 50, 0);
			int xMax = Mathx.Min(mouseLoc.X + 50, textureData.PixelSize.X - 1);
			int yMin = Mathx.Max(mouseLoc.Y - 50, 0);
			int yMax = Mathx.Min(mouseLoc.Y + 50, textureData.PixelSize.Y - 1);
			if (mouseLoc.Y >= 0 && mouseLoc.Y < textureData.PixelSize.Y - 1)
			{
				for (int x = xMin; x <= xMax; x++)
				{
					textureData[x, mouseLoc.Y] = IntColor.White;
				}
			}
			if (mouseLoc.X >= 0 && mouseLoc.X < textureData.PixelSize.X - 1)
			{
				for (int y = yMin; y <= yMax; y++)
				{
					textureData[mouseLoc.X, y] = IntColor.White;
				}
			}
		}
	}

	/// <summary>
	/// Attempts to save the game specified by AttachSavedGameOnCrash for attaching to the error report.
	/// </summary>
	private static bool TryGetSavedGame([MaybeNullWhen(false)] out byte[] savedGameBytes)
	{
		if (AttachSavedGameOnCrash == null)
		{
			savedGameBytes = null;
			return false;
		}
		try
		{
			using MemoryStream stream = new MemoryStream();
			AttachSavedGameOnCrash.SaveTo(stream, out OBNode _, force: true);
			savedGameBytes = stream.ToArray();
			return true;
		}
		catch (Exception ex)
		{
			Logger.Log("Exception saving game: " + ex.Message);
			savedGameBytes = null;
			return false;
		}
	}

	/// <summary>
	/// Attempts to get the recording file for the current game for attaching to the error report.
	/// </summary>
	private static bool TryGetRecordingFile([MaybeNullWhen(false)] out byte[] recordingBytes, [MaybeNullWhen(false)] out string filename)
	{
		GameRoot game = App.Director.States.OfType<GameRoot>().FirstOrDefault();
		if (game == null)
		{
			recordingBytes = null;
			filename = null;
			return false;
		}
		AbsolutePath path = game.NetManager.GetRecordingFile(closeFile: true);
		if (path != null)
		{
			recordingBytes = File.ReadAllBytes(path);
			filename = path.Filename;
			return true;
		}
		recordingBytes = null;
		filename = null;
		return false;
	}
}
