using System;
using System.Collections.Generic;
using System.IO;
using Halfling;
using Halfling.Logging;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Manages the list of globally-banned/muted players.
/// </summary>
internal static class GlobalBanMuteListManager
{
	private static readonly HashSet<string> s_bannedPlayers = new HashSet<string>();

	private static readonly HashSet<string> s_mutedPlayers = new HashSet<string>();

	/// <summary>
	/// Returns whether the specified player has been globally banned.
	/// </summary>
	public static bool IsPlayerBanned(string uniquePlayerKey)
	{
		lock (s_bannedPlayers)
		{
			return s_bannedPlayers.Contains(uniquePlayerKey);
		}
	}

	/// <summary>
	/// Returns whether the specified player has been globally muted.
	/// </summary>
	public static bool IsPlayerMuted(string uniquePlayerKey)
	{
		lock (s_mutedPlayers)
		{
			lock (s_bannedPlayers)
			{
				return s_mutedPlayers.Contains(uniquePlayerKey) || s_bannedPlayers.Contains(uniquePlayerKey);
			}
		}
	}

	/// <summary>
	/// Downloads the global ban and mute lists from the web server.
	/// </summary>
	public static void DownloadBanMuteLists(string banListUrl, string muteListUrl)
	{
		_Download(banListUrl, s_bannedPlayers);
		_Download(muteListUrl, s_mutedPlayers);
		static async void _Download(string url, HashSet<string> players)
		{
			try
			{
				Uri uri = new Uri(url);
				if (uri.IsFile && !File.Exists(url))
				{
					return;
				}
				using TextReader reader = new StreamReader(await Util.DownloadFileAsync(uri));
				lock (players)
				{
					while (true)
					{
						string id = reader.ReadLine();
						if (id == null)
						{
							break;
						}
						players.Add(id.Trim());
					}
				}
			}
			catch (Exception ex)
			{
				Logger.Log(ex.ToString());
			}
		}
	}
}
