#define STEAM
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Logging;
using Halfling.Platforms;
using Steamworks;

namespace Cosmoteer.Steamworks;

/// <summary>
/// Contains static methods for dealing with steamworks.
/// </summary>
internal static class Steam
{
	public static readonly AppId_t AppID = new AppId_t(GameApp.IsDemo ? 1110960u : 799600u);

	private static readonly Dictionary<object, object> s_callbacks = new Dictionary<object, object>();

	private static readonly HashSet<object> s_callResults = new HashSet<object>();

	/// <summary>
	/// Gets whether Steamworks is initialized.
	/// </summary>
	public static bool IsInitialized { get; private set; }

	public static string? InitializationError { get; private set; }

	public static string? CloudPreparationMessage { get; private set; }

	/// <summary>
	/// Gets whether the game is running on a Steam Deck.
	/// </summary>
	public static bool IsSteamDeck
	{
		get
		{
			if (IsInitialized)
			{
				return SteamUtils.IsRunningOnSteamHardware() == ESteamHardwareType.k_ESteamHardwareTypeSteamDeck;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether Steam features should be disabled.
	/// </summary>
	public static bool IsSteamDisabled
	{
		get
		{
			if (!Environment.GetCommandLineArgs().Contains("--nosteam"))
			{
				return Environment.GetCommandLineArgs().Contains("--no-steam");
			}
			return true;
		}
	}

	/// <summary>
	/// Initializes Steamworks, allowing Steam to start the installed game when required.
	/// </summary>
	[Conditional("STEAM")]
	public static void Init()
	{
		if (IsSteamDisabled)
		{
			return;
		}

		try
		{
			CloudPreparationMessage = PlatformBootstrap.PrepareSteamApp(AppID.m_AppId);
			if (SteamAPI.RestartAppIfNecessary(AppID))
			{
				Environment.Exit(0);
			}

			var result = ConnectToSteam(out string error);
			if (result != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
			{
				ReportInitializationError($"Steamworks initialization failed for app {AppID} ({result}). {error}");
				return;
			}
		}
		catch (Exception error) when (error is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
		{
			ReportInitializationError($"Could not load Steamworks for app {AppID}. {error.Message}");
			return;
		}

		IsInitialized = true;
		RegisterGameOverlayActivated(_ => App.Input.ClearAllInputs());
		Console.WriteLine($"Steamworks initialized for app {SteamUtils.GetAppID()}.");
	}

	private static ESteamAPIInitResult ConnectToSteam(out string error)
	{
		var result = SteamAPI.InitEx(out error);
		if (!CanRetrySteamConnection(result) ||
			(result == ESteamAPIInitResult.k_ESteamAPIInitResult_FailedGeneric && SteamAPI.IsSteamRunning()))
			return result;

		// Standalone builds can supply their own App ID. Open the client without
		// asking Steam to replace the running game with its library copy.
		Console.WriteLine("Opening the Steam client.");
		try
		{
			using Process? launch = Process.Start(PlatformBootstrap.CreateSteamClientStartInfo());
			const int startupTimeoutSeconds = 90;
			var startupTimeout = TimeSpan.FromSeconds(startupTimeoutSeconds);
			var wait = Stopwatch.StartNew();
			do
			{
				if (launch is { HasExited: true, ExitCode: not 0 })
				{
					error += $" The Steam client launch returned status {launch.ExitCode}.";
					return result;
				}
				Thread.Sleep(500);
				result = SteamAPI.InitEx(out error);
			}
			while (CanRetrySteamConnection(result) && wait.Elapsed < startupTimeout);
			if (CanRetrySteamConnection(result))
				error += $" Steamworks could not connect within {startupTimeoutSeconds} seconds of opening the Steam client.";
		}
		catch (Win32Exception launchError)
		{
			error += $" Could not open the Steam client. {launchError.Message}";
		}
		return result;
	}

	private static bool CanRetrySteamConnection(ESteamAPIInitResult result) =>
		result is ESteamAPIInitResult.k_ESteamAPIInitResult_NoSteamClient or ESteamAPIInitResult.k_ESteamAPIInitResult_FailedGeneric;

	private static void ReportInitializationError(string error)
	{
		InitializationError = error;
		Console.Error.WriteLine(error);
	}

	/// <summary>
	/// Runs any pending Steam callbacks.
	/// </summary>
	[Conditional("STEAM")]
	public static void RunCallbacks()
	{
		if (IsInitialized)
		{
			SteamAPI.RunCallbacks();
		}
	}

	/// <summary>
	/// Shuts down Steamworks.
	/// </summary>
	[Conditional("STEAM")]
	public static void Shutdown()
	{
		if (IsInitialized)
		{
			SteamAPI.Shutdown();
			IsInitialized = false;
		}
	}

	/// <summary>
	/// Outputs the total and available cloud storage.
	/// </summary>
	public static void GetCloudQuota(out ulong totalBytes, out ulong availableBytes)
	{
		if (IsInitialized)
		{
			SteamRemoteStorage.GetQuota(out totalBytes, out availableBytes);
			return;
		}
		totalBytes = 0uL;
		availableBytes = 0uL;
	}

	/// <summary>
	/// Returns the number of downloads that are currently in-progress from the Steam Workshop.
	/// </summary>
	public static int CountInProgressDownloads()
	{
		if (!IsInitialized)
		{
			return 0;
		}
		return GetInProgressDownloadIDs().Count;
	}

	/// <summary>
	/// Logs the IDs and names of downloads that are currently in-progress from the Steam Workshop.
	/// The names are queried asynchronously from Steam, so the log output may be delayed.
	/// </summary>
	[Conditional("STEAM")]
	public static async void LogInProgressDownloads()
	{
		if (!IsInitialized)
		{
			return;
		}
		List<PublishedFileId_t> ids = GetInProgressDownloadIDs();
		if (ids.Count == 0)
		{
			return;
		}
		Dictionary<PublishedFileId_t, string> names = new Dictionary<PublishedFileId_t, string>();
		for (int start = 0; start < ids.Count; start += 50)
		{
			PublishedFileId_t[] queryIDs = ids.GetRange(start, Mathx.Min(50, ids.Count - start)).ToArray();
			UGCQueryHandle_t handle = SteamUGC.CreateQueryUGCDetailsRequest(queryIDs, (uint)queryIDs.Length);
			SteamUGCQueryCompleted_t? steamUGCQueryCompleted_t = await SteamUGC.SendQueryUGCRequest(handle).GetAsyncResult<SteamUGCQueryCompleted_t>();
			if (steamUGCQueryCompleted_t.HasValue)
			{
				SteamUGCQueryCompleted_t result = steamUGCQueryCompleted_t.GetValueOrDefault();
				EResult eResult = result.m_eResult;
				if (eResult == EResult.k_EResultOK)
				{
					for (uint i = 0u; i < result.m_unNumResultsReturned; i++)
					{
						if (SteamUGC.GetQueryUGCResult(handle, i, out var details))
						{
							names[details.m_nPublishedFileId] = details.m_rgchTitle;
						}
					}
				}
			}
			SteamUGC.ReleaseQueryUGCRequest(handle);
		}
		Logger.Log("Waiting for Steam Workshop downloads:");
		foreach (PublishedFileId_t id in ids)
		{
			Logger.Log($"\t[{id}] - {names.GetValueOrDefault(id, "<unknown name>")}");
		}
	}

	/// <summary>
	/// Opens the store page in the Steam overlay or in the browser if the overlay isn't available.
	/// </summary>
	public static void OpenStorePage(out bool overlayOpened)
	{
		if (IsInitialized)
		{
			if (SteamUtils.IsOverlayEnabled())
			{
				if (GameApp.IsDemo)
				{
					SteamFriends.ActivateGameOverlayToWebPage($"https://store.steampowered.com/app/{799600}?utm_source=demo");
				}
				else
				{
					SteamFriends.ActivateGameOverlayToStore(new AppId_t(799600u), EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
				}
				overlayOpened = true;
			}
			else
			{
				if (GameApp.IsDemo)
				{
					Util.ShellExecute($"steam://store/{799600}?utm_source=demo");
				}
				else
				{
					Util.ShellExecute($"steam://store/{799600}");
				}
				overlayOpened = false;
			}
			if (GameApp.IsDemo && !App.Preferences.Get("SteamOverlayShown", defaultValue: false))
			{
				ABTester.Report("demo_overlay");
				App.Preferences.Set("SteamOverlayShown", true);
			}
		}
		else
		{
			Util.ShellExecute("https://store.steampowered.com/app/799600?utm_source=cosmoteer_client");
			overlayOpened = false;
		}
	}

	/// <summary>
	/// Opens the specified URL in teh Steam overlay or in the browser if the overlay isn't available.
	/// </summary>
	public static void OpenURL(string url, out bool overlayOpened)
	{
		if (IsInitialized && SteamUtils.IsOverlayEnabled())
		{
			SteamFriends.ActivateGameOverlayToWebPage(url);
			overlayOpened = true;
		}
		else
		{
			Util.ShellExecute(url);
			overlayOpened = false;
		}
	}

	/// <summary>
	/// Registers for a GameOverlayActivated callback
	/// </summary>
	[Conditional("STEAM")]
	public static void RegisterGameOverlayActivated(Action<bool> callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (IsInitialized)
		{
			Callback<GameOverlayActivated_t> c = Callback<GameOverlayActivated_t>.Create((GameOverlayActivated_t info) =>
			{
				callback(info.m_bActive != 0);
			});
			s_callbacks.Add(callback, c);
		}
	}

	/// <summary>
	/// Unregisters the specified GameOverlayActivated callback.
	/// </summary>
	[Conditional("STEAM")]
	public static void UnregisterGameOverlayActivated(Action<bool> callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (IsInitialized)
		{
			Callback<GameOverlayActivated_t> c = (Callback<GameOverlayActivated_t>)s_callbacks[callback];
			c.Dispose();
			s_callbacks.Remove(callback);
		}
	}

	/// <summary>
	/// Marks a spot in the steam timeline recording for when a ship died via part destruction.
	/// </summary>
	public static void MarkTimelineShipDeath(string shipName)
	{
		if (IsInitialized && SteamUtils.IsOverlayEnabled())
		{
			string title = Strings.GetText("Misc/SteamTimelineShipDeathTitle");
			string description = Strings.FormatText("Misc/SteamTimelineShipDeathDesc", shipName);
			SteamTimeline.AddInstantaneousTimelineEvent(title, description, "ShipDestroyed", 0u, 0f, ETimelineEventClipPriority.k_ETimelineEventClipPriority_Standard);
		}
	}

	/// <summary>
	/// Registers a callback of the specified type with the Steamworks API.
	/// </summary>
	public static void RegisterCallback<T>(Action<T> callback) where T : struct, ISteamCallbackIdentity
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (!IsInitialized)
		{
			throw new InvalidOperationException("Steam API not initialized.");
		}
		Callback<T> c = Callback<T>.Create((T info) =>
		{
			callback(info);
		});
		s_callbacks.Add(callback, c);
	}

	/// <summary>
	/// Unregisters the specified callback from the Steamworks API.
	/// </summary>
	public static void UnregisterCallback<T>(Action<T> callback) where T : struct, ISteamCallbackIdentity
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (!IsInitialized)
		{
			throw new InvalidOperationException("Steam API not initialized.");
		}
		Callback<T> c = (Callback<T>)s_callbacks[callback];
		c.Dispose();
		bool removed = s_callbacks.Remove(callback);
	}

	/// <summary>
	/// Returns a task that is completed when the specified Steamworks API callback is received.
	/// </summary>
	public static Task<T> UntilCallback<T>(Predicate<T>? condition = null) where T : struct, ISteamCallbackIdentity
	{
		TaskCompletionSource<T> tsc = new TaskCompletionSource<T>();
		Action<T> callback = null;
		callback = _Callback;
		RegisterCallback(callback);
		return tsc.Task;
		void _Callback(T info)
		{
			if (condition == null || condition(info))
			{
				UnregisterCallback(callback);
				tsc.SetResult(info);
			}
		}
	}

	/// <summary>
	/// Returns a Task that asynchronously provides the result of the specified Steamworks API call.
	/// </summary>
	public static Task<T?> GetAsyncResult<T>(this SteamAPICall_t apiCall) where T : struct, ISteamCallbackIdentity
	{
		CallResult<T> cr = CallResult<T>.Create();
		s_callResults.Add(cr);
		TaskCompletionSource<T?> tsc = new TaskCompletionSource<T?>();
		cr.Set(apiCall, _OnCallResult);
		return tsc.Task;
		void _OnCallResult(T result, bool bIOFailure)
		{
			bool removed = s_callResults.Remove(cr);
			cr.Dispose();
			if (bIOFailure)
			{
				tsc.SetResult(null);
			}
			else
			{
				tsc.SetResult(result);
			}
		}
	}

	/// <summary>
	/// Returns the IDs of subscribed Steam Workshop items that are not yet installed.
	/// </summary>
	private static List<PublishedFileId_t> GetInProgressDownloadIDs()
	{
		List<PublishedFileId_t> ids = new List<PublishedFileId_t>();
		uint subscribed = SteamUGC.GetNumSubscribedItems();
		if (subscribed != 0)
		{
			PublishedFileId_t[] fileIDs = new PublishedFileId_t[subscribed];
			subscribed = SteamUGC.GetSubscribedItems(fileIDs, (uint)fileIDs.Length);
			for (int i = 0; i < subscribed; i++)
			{
				PublishedFileId_t id = fileIDs[i];
				if ((SteamUGC.GetItemState(id) & 4) == 0)
				{
					ids.Add(id);
				}
			}
		}
		return ids;
	}
}
