using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Halfling.Pooling;
using Halfling.Random;
using Steamworks;

namespace Cosmoteer.Steamworks;

/// <summary>
/// Represents the player's connection to a Steam game lobby.
/// </summary>
internal class SteamLobbyConnection
{
	private const int MAX_MEMBERS = 250;

	private const int AUTO_JOIN_SLOTS_AVAILABLE = 50;

	private const int JOIN_ATTEMPTS = 10;

	private const string LOBBY_TYPE_KEY = "LobbyType";

	private static readonly string SEGREGATION = (GameApp.IsDeveloperMode ? "stable_dev" : "stable");

	/// <summary>
	/// Gets or sets the currently-active SteamLobbyConnection.
	/// </summary>
	public static SteamLobbyConnection? Current { get; set; }

	/// <summary>
	/// Gets the Steam ID of the lobby.
	/// </summary>
	public CSteamID LobbyID { get; }

	/// <summary>
	/// Returns the human-readable name of this lobby, generated from its LobbyID.
	/// </summary>
	public string LobbyName
	{
		get
		{
			using TempFastRand rand = TempFastRand.Alloc(0uL);
			return GetLobbyName(LobbyID, rand);
		}
	}

	/// <summary>
	/// Gets the lobby type, or null if the lobby has no type.
	/// </summary>
	public LobbyType? LobbyType => GetLobbyType(LobbyID);

	/// <summary>
	/// Gets whether the player is currently in this lobby.
	/// </summary>
	public bool IsJoined { get; private set; } = true;

	/// <summary>
	/// Invoked when the connection to the Steam lobby has been closed (the player left).
	/// </summary>
	public event EventHandler<EventArgs>? Closed;

	/// <summary>
	/// Creates a new SteamLobbyConnection that represents the specified lobby.
	/// </summary>
	private SteamLobbyConnection(CSteamID lobbyID)
	{
		LobbyID = lobbyID;
	}

	/// <summary>
	/// Attempts to join the specified Steam lobby.
	/// </summary>
	/// <returns>The SteamLobbyConnection if successful, otherwise null.</returns>
	public static async Task<SteamLobbyConnection?> JoinLobby(CSteamID lobbyID)
	{
		if (!Steam.IsInitialized)
		{
			return null;
		}
		LobbyEnter_t? lobbyEnter_t = await SteamMatchmaking.JoinLobby(lobbyID).GetAsyncResult<LobbyEnter_t>();
		if (lobbyEnter_t.HasValue)
		{
			uint eChatRoomEnterResponse = lobbyEnter_t.GetValueOrDefault().m_EChatRoomEnterResponse;
			if (eChatRoomEnterResponse == 1)
			{
				return new SteamLobbyConnection(lobbyID);
			}
		}
		return null;
	}

	/// <summary>
	/// Attempts to join the best (closest) lobby for the player, or creates a new one if there are no available lobbies to join.
	/// </summary>
	/// <returns>The SteamLobbyConnection if successful, otherwise null.</returns>
	public static async Task<SteamLobbyConnection?> JoinOrCreateBestLobby(LobbyType lobbyType)
	{
		if (!Steam.IsInitialized)
		{
			return null;
		}
		for (int i = 0; i < 10; i++)
		{
			SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
			SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(50);
			SteamMatchmaking.AddRequestLobbyListStringFilter("Segregation", SEGREGATION, ELobbyComparison.k_ELobbyComparisonEqual);
			SteamMatchmaking.AddRequestLobbyListStringFilter("LobbyType", lobbyType.ToString(), ELobbyComparison.k_ELobbyComparisonEqual);
			LobbyMatchList_t? lobbyMatchList_t = await SteamMatchmaking.RequestLobbyList().GetAsyncResult<LobbyMatchList_t>();
			if (!lobbyMatchList_t.HasValue)
			{
				return null;
			}
			if (lobbyMatchList_t.GetValueOrDefault().m_nLobbiesMatching != 0)
			{
				CSteamID lobbyID = SteamMatchmaking.GetLobbyByIndex(0);
				SteamLobbyConnection slc = await JoinLobby(lobbyID);
				if (slc != null)
				{
					return slc;
				}
				continue;
			}
			LobbyCreated_t? lobbyCreated_t = await SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePublic, 250).GetAsyncResult<LobbyCreated_t>();
			if (lobbyCreated_t.HasValue)
			{
				LobbyCreated_t lc = lobbyCreated_t.GetValueOrDefault();
				EResult eResult = lc.m_eResult;
				if (eResult == EResult.k_EResultOK)
				{
					CSteamID id = new CSteamID(lc.m_ulSteamIDLobby);
					SteamMatchmaking.SetLobbyData(id, "Segregation", SEGREGATION);
					SteamMatchmaking.SetLobbyData(id, "LobbyType", lobbyType.ToString());
					return new SteamLobbyConnection(id);
				}
			}
			return null;
		}
		return null;
	}

	/// <summary>
	/// Returns a list of all current public lobbies, excluding those that are full.
	/// </summary>
	public static async Task<List<PublicLobbyInfo>> GetAllPublicLobbies(CSteamID? curLobby, LobbyType lobbyType)
	{
		List<PublicLobbyInfo> ret = new List<PublicLobbyInfo>();
		if (!Steam.IsInitialized)
		{
			return ret;
		}
		SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
		SteamMatchmaking.AddRequestLobbyListStringFilter("Segregation", SEGREGATION, ELobbyComparison.k_ELobbyComparisonEqual);
		SteamMatchmaking.AddRequestLobbyListStringFilter("LobbyType", lobbyType.ToString(), ELobbyComparison.k_ELobbyComparisonEqual);
		LobbyMatchList_t? lobbyMatchList_t = await SteamMatchmaking.RequestLobbyList().GetAsyncResult<LobbyMatchList_t>();
		if (lobbyMatchList_t.HasValue)
		{
			LobbyMatchList_t lml = lobbyMatchList_t.GetValueOrDefault();
			using TempFastRand rand = TempFastRand.Alloc(0uL);
			bool hasCurLobby = false;
			for (int i = 0; i < lml.m_nLobbiesMatching; i++)
			{
				CSteamID id = SteamMatchmaking.GetLobbyByIndex(i);
				bool flag = hasCurLobby;
				CSteamID value = id;
				CSteamID? cSteamID = curLobby;
				hasCurLobby = flag | (value == cSteamID);
				PublicLobbyInfo pli = new PublicLobbyInfo(id, GetLobbyName(id, rand), SteamMatchmaking.GetNumLobbyMembers(id), SteamMatchmaking.GetLobbyMemberLimit(id));
				ret.Add(pli);
			}
			if (curLobby.HasValue)
			{
				CSteamID curID = curLobby.GetValueOrDefault();
				if (!hasCurLobby)
				{
					PublicLobbyInfo pli2 = new PublicLobbyInfo(curID, GetLobbyName(curID, rand), SteamMatchmaking.GetNumLobbyMembers(curID), SteamMatchmaking.GetLobbyMemberLimit(curID));
					ret.Insert(0, pli2);
				}
			}
			return ret;
		}
		return ret;
	}

	/// <summary>
	/// Removes the player from this lobby.
	/// </summary>
	public void Leave()
	{
		if (!IsJoined)
		{
			throw new InvalidOperationException("Already left lobby.");
		}
		SteamMatchmaking.LeaveLobby(LobbyID);
		IsJoined = false;
		Closed?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Returns the generated name for the specified lobby ID.
	/// </summary>
	private static string GetLobbyName(CSteamID lobbyID, FastRand rand)
	{
		rand.Reseed(lobbyID.m_SteamID);
		string lobbyTypeText = "";
		return GetLobbyType(lobbyID) switch
		{
			Cosmoteer.Multiplayer.LobbyType.CoOp => Strings.KeyString("LobbyScreen/LobbyTypes/Coop").Text, 
			Cosmoteer.Multiplayer.LobbyType.PvP => Strings.KeyString("LobbyScreen/LobbyTypes/PvP").Text, 
			_ => Strings.KeyString("Misc/Unknown").Text, 
		} + " - " + GameApp.Rules.Menus.LobbyNameGenerator.GenerateName(rand, int.MaxValue);
	}

	/// <summary>
	/// Returns the lobby type for the specified lobby ID.
	/// </summary>
	private static LobbyType? GetLobbyType(CSteamID lobbyID)
	{
		try
		{
			return Enum.Parse<LobbyType>(SteamMatchmaking.GetLobbyData(lobbyID, "LobbyType"));
		}
		catch (Exception)
		{
			return null;
		}
	}
}
