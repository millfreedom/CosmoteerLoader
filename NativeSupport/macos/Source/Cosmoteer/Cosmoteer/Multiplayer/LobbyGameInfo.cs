using System;
using System.Collections.Generic;
using System.Net;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Stores information about a game that a player is hosting.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class LobbyGameInfo
{
	public EndPoint? EndPoint;

	[Serialize]
	public string GameName;

	[Serialize]
	public string HostName;

	[Serialize]
	public int CurPlayers;

	[Serialize]
	public int MaxPlayers;

	[Serialize]
	public string Mode;

	[Serialize]
	public int? OfficialRuleset;

	[Serialize]
	public List<(string Key, int Value)> ModeSettings;

	[Serialize]
	public string GameVersion;

	[Serialize]
	public int RulesHash;

	[Serialize]
	public HashSet<ModData> Mods;

	[Serialize]
	public bool IsClosed;

	[Serialize]
	public bool IsInProgress;

	[Serialize]
	public TimeSpan? TimeRemaining;

	[Serialize]
	public int? CurrentRound;

	[Serialize]
	public int? MaxTotalRounds;

	[Serialize]
	public bool HasPassword;

	public LobbyGameInfo(string gameName, string hostName, int curPlayers, int maxPlayers, string mode, int? officialRuleset, List<(string Key, int Value)> modeSettings, string gameVersion, int rulesHash, HashSet<ModData> mods, bool isClosed, bool isInProgress, TimeSpan? timeRemaining, int? currentRound, int? maxTotalRounds, bool hasPassword)
	{
		if (gameName == null)
		{
			throw new ArgumentNullException("gameName");
		}
		if (hostName == null)
		{
			throw new ArgumentNullException("hostName");
		}
		if (mode == null)
		{
			throw new ArgumentNullException("mode");
		}
		if (modeSettings == null)
		{
			throw new ArgumentNullException("modeSettings");
		}
		if (gameVersion == null)
		{
			throw new ArgumentNullException("gameVersion");
		}
		if (mods == null)
		{
			throw new ArgumentNullException("mods");
		}
		GameName = gameName;
		HostName = hostName;
		CurPlayers = curPlayers;
		MaxPlayers = maxPlayers;
		Mode = mode;
		OfficialRuleset = officialRuleset;
		ModeSettings = modeSettings;
		GameVersion = gameVersion;
		RulesHash = rulesHash;
		Mods = mods;
		IsClosed = isClosed;
		IsInProgress = isInProgress;
		TimeRemaining = timeRemaining;
		CurrentRound = currentRound;
		MaxTotalRounds = maxTotalRounds;
		HasPassword = hasPassword;
	}

	[GenericConstructor]
	public LobbyGameInfo(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		GameName = TextUtils.SanitizeMPGameName(GameName);
		HostName = TextUtils.SanitizePlayerName(HostName);
	}
}
