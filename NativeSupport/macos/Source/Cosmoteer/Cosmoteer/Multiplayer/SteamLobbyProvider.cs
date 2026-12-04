using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Gui.Components.DataBinding;
using Halfling.Pooling;
using Halfling.Timing;
using Steamworks;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Implements ILobbyProvider using Steam's lobby features.
/// </summary>
internal class SteamLobbyProvider : ILobbyProvider, IChatProvider
{
	/// <summary>
	/// Indicates the type Steam "chat" message being sent.
	/// </summary>
	private enum ChatMsgType : byte
	{
		PlayerChat
	}

	private const string IN_LOBBY_KEY = "InLobby";

	private const string IN_GAME_KEY = "InGame";

	private const string GAME_INFO_KEY = "HostedGameInfo";

	private const string PING_LOCATION_KEY = "PingLocation";

	private const string PLAYER_NAME_KEY = "PlayerName";

	private readonly SteamLobbyConnection _connection;

	private LobbySubscriptions _subscriptions;

	private readonly ListDataSource<LobbyGameInfo> _games = new ListDataSource<LobbyGameInfo>();

	private readonly Dictionary<CSteamID, LobbyGameInfo> _gamesByID = new Dictionary<CSteamID, LobbyGameInfo>();

	private readonly ConditionalWeakTable<LobbyGameInfo, string> _pingLocationStrings = new ConditionalWeakTable<LobbyGameInfo, string>();

	private readonly ListDataSource<LobbyPlayerInfo> _players = new ListDataSource<LobbyPlayerInfo>();

	private readonly Dictionary<CSteamID, LobbyPlayerInfo> _playersByID = new Dictionary<CSteamID, LobbyPlayerInfo>();

	private Action<ChatMessage>? e_chatReceived;

	/// <summary>
	/// Gets whether this lobby provider is currently connected.
	/// </summary>
	public bool IsConnected => _connection.IsJoined;

	/// <summary>
	/// Gets whether this lobby provider is currently enabled and has its network channels registered.
	/// </summary>
	public bool IsEnabled { get; private set; }

	/// <summary>
	/// Gets the collection of games listed in the lobby.
	/// </summary>
	public IDataSource<LobbyGameInfo> Games => _games;

	/// <summary>
	/// Gets the collection of players listed in the lobby.
	/// </summary>
	public IDataSource<LobbyPlayerInfo>? Players => _players;

	/// <summary>
	/// Gets the IChatProvider object through which chat messages are sent and received.
	/// </summary>
	public IChatProvider? Chat => this;

	/// <summary>
	/// Gets the name of the lobby, or null if the lobby has no name.
	/// </summary>
	public string LobbyName => _connection.LobbyName;

	/// <summary>
	/// Gets the lobby type, or null if the lobby has no type.
	/// </summary>
	public LobbyType? LobbyType => _connection.LobbyType;

	/// <summary>
	/// Gets whether chat messages can currently be sent.
	/// </summary>
	bool IChatProvider.CanSendChat => IsEnabled;

	/// <summary>
	/// Gets the cross-session key that uniquely identifies the local player, if available.
	/// </summary>
	public string? LocalUniquePlayerKey => SteamUser.GetSteamID().m_SteamID.ToString();

	/// <summary>
	/// Invoked when this lobby provider becomes disconnected.
	/// </summary>
	event EventHandler<EventArgs> ILobbyProvider.Disconnected
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Invoked when a chat message is received from another player.
	/// </summary>
	event Action<ChatMessage> IChatProvider.ChatReceived
	{
		add
		{
			e_chatReceived = (Action<ChatMessage>)Delegate.Combine(e_chatReceived, value);
		}
		remove
		{
			e_chatReceived = (Action<ChatMessage>)Delegate.Remove(e_chatReceived, value);
		}
	}

	/// <summary>
	/// Creates a new SteamLobbyProvider that provides lobby information for the specified Steam lobby.
	/// </summary>
	public SteamLobbyProvider(SteamLobbyConnection lobbyConnection)
	{
		if (lobbyConnection == null)
		{
			throw new ArgumentNullException("lobbyConnection");
		}
		_connection = lobbyConnection;
	}

	/// <summary>
	/// Enables this lobby provider and sets the specified subscriptions and local player/game info.
	/// </summary>
	public void Enable(LobbySubscriptions subscriptions = LobbySubscriptions.None, LobbyPlayerInfo? localPlayerInfo = null, LobbyGameInfo? localGameInfo = null)
	{
		if (IsEnabled)
		{
			throw new InvalidOperationException("Already enabled.");
		}
		IsEnabled = true;
		SetSubscriptions(subscriptions);
		SetLocalLobbyPlayerInfo(localPlayerInfo);
		SetLocalLobbyGameInfo(localGameInfo);
	}

	/// <summary>
	/// Disables this lobby provider and clears all subscriptions and local player/game info.
	/// </summary>
	/// <param name="clearEventSubscribers">If true, all event subscribers will also be unsubscribed.</param>
	public void DisableAndClear(bool clearEventSubscribers)
	{
		if (!IsEnabled)
		{
			throw new InvalidOperationException("Not enabled.");
		}
		if (clearEventSubscribers)
		{
			e_chatReceived = null;
			_games.ClearSubscribers();
			_players.ClearSubscribers();
		}
		SetSubscriptions(LobbySubscriptions.None);
		SetLocalLobbyGameInfo(null);
		SetLocalLobbyPlayerInfo(null);
		IsEnabled = false;
		_games.Clear();
		_gamesByID.Clear();
		_players.Clear();
		_playersByID.Clear();
	}

	/// <summary>
	/// Should be called every frame to update the status of the lobby.
	/// Can only be called while enabled.
	/// </summary>
	public void Update()
	{
		if (!IsEnabled)
		{
			throw new InvalidOperationException("Not enabled.");
		}
	}

	/// <summary>
	/// Sets what kind of updates the local player should receive from the lobby.
	/// Can only be called while enabled.
	/// </summary>
	public void SetSubscriptions(LobbySubscriptions subscriptions)
	{
		if (!IsEnabled)
		{
			throw new InvalidOperationException("Not enabled.");
		}
		if (!IsConnected)
		{
			return;
		}
		bool wasGames = (_subscriptions & LobbySubscriptions.Games) != 0;
		bool isGames = (subscriptions & LobbySubscriptions.Games) != 0;
		bool wasPlayers = (_subscriptions & LobbySubscriptions.Players) != 0;
		bool isPlayers = (subscriptions & LobbySubscriptions.Players) != 0;
		bool wasChat = (_subscriptions & LobbySubscriptions.Chat) != 0;
		bool isChat = (subscriptions & LobbySubscriptions.Chat) != 0;
		_subscriptions = subscriptions;
		if ((isGames | isPlayers) && !(wasGames | wasPlayers))
		{
			Steam.RegisterCallback<LobbyDataUpdate_t>(OnLobbyDataUpdate);
		}
		else if ((wasGames | wasPlayers) && !(isGames | isPlayers))
		{
			Steam.UnregisterCallback<LobbyDataUpdate_t>(OnLobbyDataUpdate);
		}
		if (isPlayers && !wasPlayers)
		{
			Steam.RegisterCallback<LobbyChatUpdate_t>(OnLobbyChatUpdate);
			int playerCount = SteamMatchmaking.GetNumLobbyMembers(_connection.LobbyID);
			for (int i = 0; i < playerCount; i++)
			{
				CSteamID memberID = SteamMatchmaking.GetLobbyMemberByIndex(_connection.LobbyID, i);
				OnPlayerInfoUpdate(memberID);
			}
		}
		else if (wasPlayers && !isPlayers)
		{
			Steam.UnregisterCallback<LobbyChatUpdate_t>(OnLobbyChatUpdate);
		}
		if (isGames && !wasGames)
		{
			int playerCount2 = SteamMatchmaking.GetNumLobbyMembers(_connection.LobbyID);
			for (int j = 0; j < playerCount2; j++)
			{
				CSteamID memberID2 = SteamMatchmaking.GetLobbyMemberByIndex(_connection.LobbyID, j);
				OnPlayerGameInfoUpdate(memberID2);
			}
		}
		if (isChat && !wasChat)
		{
			Steam.RegisterCallback<LobbyChatMsg_t>(OnLobbyChatMsg);
		}
		else if (wasChat && !isChat)
		{
			Steam.UnregisterCallback<LobbyChatMsg_t>(OnLobbyChatMsg);
		}
		if (!isGames)
		{
			_games.Clear();
			_gamesByID.Clear();
		}
		if (!isPlayers)
		{
			_players.Clear();
			_playersByID.Clear();
		}
	}

	/// <summary>
	/// Sets the local LobbyGameInfo broadcast by the local player, or null if the local player isn't hosting a game.
	/// Can only be called while enabled.
	/// </summary>
	public void SetLocalLobbyGameInfo(LobbyGameInfo? gameInfo)
	{
		if (!IsEnabled)
		{
			throw new InvalidOperationException("Not enabled.");
		}
		if (!IsConnected)
		{
			return;
		}
		if (gameInfo != null)
		{
			string base64 = LobbyGameInfoToBase64(gameInfo);
			SteamMatchmaking.SetLobbyMemberData(_connection.LobbyID, "HostedGameInfo", base64);
			if (SteamNetworkingUtils.GetLocalPingLocation(out var loc) >= 0f)
			{
				SteamNetworkingUtils.ConvertPingLocationToString(ref loc, out var locStr, 1024);
				SteamMatchmaking.SetLobbyMemberData(_connection.LobbyID, "PingLocation", locStr);
			}
		}
		else
		{
			SteamMatchmaking.SetLobbyMemberData(_connection.LobbyID, "HostedGameInfo", "");
		}
	}

	/// <summary>
	/// Sets the local LobbyPlayerInfo broadcast by the local player, or null if hte local player shouldn't be listed in the lobby.
	/// Can only be called while enabled.
	/// </summary>
	public void SetLocalLobbyPlayerInfo(LobbyPlayerInfo? playerInfo)
	{
		if (!IsEnabled)
		{
			throw new InvalidOperationException("Not enabled.");
		}
		if (IsConnected)
		{
			if (playerInfo != null)
			{
				SteamMatchmaking.SetLobbyMemberData(_connection.LobbyID, "InLobby", "true");
				SteamMatchmaking.SetLobbyMemberData(_connection.LobbyID, "InGame", playerInfo.GameName ?? "");
				SteamMatchmaking.SetLobbyMemberData(_connection.LobbyID, "PlayerName", playerInfo.PlayerName ?? "");
			}
			else
			{
				SteamMatchmaking.SetLobbyMemberData(_connection.LobbyID, "InLobby", "false");
				SteamMatchmaking.SetLobbyMemberData(_connection.LobbyID, "InGame", "");
				SteamMatchmaking.SetLobbyMemberData(_connection.LobbyID, "PlayerName", "");
			}
		}
	}

	/// <summary>
	/// Estimates the ping to the specified game host.
	/// </summary>
	public Task<Time?> EstimatePing(EndPoint endPoint)
	{
		if (!(endPoint is SteamEndPoint sep))
		{
			throw new ArgumentException("EndPoint must be a SteamEndPoint.", "endPoint");
		}
		if (!_gamesByID.TryGetValue(sep.SteamID.GetSteamID(), out LobbyGameInfo lgi))
		{
			return Task.FromResult<Time?>(null);
		}
		if (!_pingLocationStrings.TryGetValue(lgi, out string locStr))
		{
			return Task.FromResult<Time?>(null);
		}
		if (!SteamNetworkingUtils.ParsePingLocationString(locStr, out var loc))
		{
			return Task.FromResult<Time?>(null);
		}
		int ping = SteamNetworkingUtils.EstimatePingTimeFromLocalHost(ref loc);
		if (ping >= 0)
		{
			return Task.FromResult((Time?)Time.FromMilliseconds(ping));
		}
		return Task.FromResult<Time?>(null);
	}

	/// <summary>
	/// Sends the specified chat message to the other players.
	/// </summary>
	void IChatProvider.SendChat(ChatMessage msg)
	{
		if (!IsEnabled)
		{
			throw new InvalidOperationException("Not enabled.");
		}
		if (!IsConnected)
		{
			return;
		}
		using MemoryStream stream = new MemoryStream();
		using BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8);
		writer.Write((byte)0);
		writer.Write(msg.Text);
		writer.Flush();
		byte[] bytes = stream.ToArray();
		SteamMatchmaking.SendLobbyChatMsg(_connection.LobbyID, bytes, bytes.Length);
	}

	/// <summary>
	/// Called when a LobbyDataUpdate_t callback is received from Steam.
	/// </summary>
	private void OnLobbyDataUpdate(LobbyDataUpdate_t up)
	{
		if (up.m_ulSteamIDLobby == _connection.LobbyID.m_SteamID && up.m_ulSteamIDMember != up.m_ulSteamIDLobby)
		{
			if ((_subscriptions & LobbySubscriptions.Players) != 0)
			{
				OnPlayerInfoUpdate(new CSteamID(up.m_ulSteamIDMember));
			}
			if ((_subscriptions & LobbySubscriptions.Games) != 0)
			{
				OnPlayerGameInfoUpdate(new CSteamID(up.m_ulSteamIDMember));
			}
		}
	}

	/// <summary>
	/// Called when the specified player's lobby status has changed.
	/// </summary>
	private void OnPlayerInfoUpdate(CSteamID playerID)
	{
		string inLobby = SteamMatchmaking.GetLobbyMemberData(_connection.LobbyID, playerID, "InLobby");
		LobbyPlayerInfo lpi2;
		if (inLobby == "true")
		{
			if (_playersByID.TryGetValue(playerID, out LobbyPlayerInfo lpi))
			{
				lpi.GameName = GetPlayerInGameName(playerID);
				lpi.PlayerName = GetPlayerName(playerID);
				int i = _players.IndexOf(lpi);
				_players.TriggerUpdate(i);
			}
			else
			{
				lpi = CreateLobbyPlayerInfo(playerID);
				_playersByID.Add(playerID, lpi);
				_players.Add(lpi);
			}
		}
		else if (_playersByID.Remove(playerID, out lpi2))
		{
			_players.Remove(lpi2);
		}
	}

	/// <summary>
	/// Called when the specified player's game info blob has been possibly updated.
	/// </summary>
	private void OnPlayerGameInfoUpdate(CSteamID playerID)
	{
		string base64 = SteamMatchmaking.GetLobbyMemberData(_connection.LobbyID, playerID, "HostedGameInfo");
		if (base64 != null && base64.Length > 0)
		{
			try
			{
				byte[] bytes = Convert.FromBase64String(base64);
				using MemoryStream ms = new MemoryStream(bytes);
				using GZipStream gzip = new GZipStream(ms, CompressionMode.Decompress);
				using BinaryReader reader = new BinaryReader(gzip);
				if (_gamesByID.TryGetValue(playerID, out LobbyGameInfo lgi))
				{
					App.BinarySerializer.ReadContent(reader, lgi);
					_UpdatePingLocation();
					int i = _games.IndexOf(lgi);
					_games.TriggerUpdate(i);
				}
				else
				{
					lgi = App.BinarySerializer.Read<LobbyGameInfo>(reader);
					lgi.EndPoint = new SteamEndPoint(playerID);
					_UpdatePingLocation();
					_gamesByID.Add(playerID, lgi);
					_games.Add(lgi);
				}
				return;
				void _UpdatePingLocation()
				{
					string locStr = SteamMatchmaking.GetLobbyMemberData(_connection.LobbyID, playerID, "PingLocation");
					if (!string.IsNullOrEmpty(locStr))
					{
						_pingLocationStrings.AddOrUpdate(lgi, locStr);
					}
					else
					{
						_pingLocationStrings.Remove(lgi);
					}
				}
			}
			catch (Exception)
			{
				if (_gamesByID.Remove(playerID, out LobbyGameInfo lgi2))
				{
					_games.Remove(lgi2);
				}
				return;
			}
		}
		if (_gamesByID.Remove(playerID, out LobbyGameInfo lgi3))
		{
			_games.Remove(lgi3);
		}
	}

	/// <summary>
	/// Called when a LobbyChatUpdate_t callback is received from Steam.
	/// </summary>
	private void OnLobbyChatUpdate(LobbyChatUpdate_t up)
	{
		if (up.m_ulSteamIDLobby != _connection.LobbyID.m_SteamID)
		{
			return;
		}
		CSteamID id = new CSteamID(up.m_ulSteamIDUserChanged);
		LobbyPlayerInfo lpi2;
		if ((up.m_rgfChatMemberStateChange & 1) != 0)
		{
			string inLobby = SteamMatchmaking.GetLobbyMemberData(_connection.LobbyID, id, "InLobby");
			if (inLobby == "true")
			{
				LobbyPlayerInfo lpi = CreateLobbyPlayerInfo(id);
				_playersByID.Add(id, lpi);
				_players.Add(lpi);
			}
		}
		else if ((up.m_rgfChatMemberStateChange & 0x1E) != 0 && _playersByID.Remove(id, out lpi2))
		{
			_players.Remove(lpi2);
		}
	}

	/// <summary>
	/// Called when a LobbyChatMsg_t callback is received from Steam.
	/// </summary>
	private void OnLobbyChatMsg(LobbyChatMsg_t msg)
	{
		if (msg.m_ulSteamIDLobby == _connection.LobbyID.m_SteamID)
		{
			byte[] buf = new byte[4096];
			int length = SteamMatchmaking.GetLobbyChatEntry(_connection.LobbyID, (int)msg.m_iChatID, out var _, buf, buf.Length, out var _);
			MemoryStream stream = new MemoryStream(buf, 0, length, writable: false);
			BinaryReader reader = new BinaryReader(stream, Encoding.UTF8);
			ChatMsgType type;
			try
			{
				type = (ChatMsgType)reader.ReadByte();
			}
			catch (Exception)
			{
				return;
			}
			if (type == ChatMsgType.PlayerChat)
			{
				OnPlayerChatReceived(msg, reader);
			}
		}
	}

	/// <summary>
	/// Called when a PlayerChat message has been received through the lobby connection.
	/// </summary>
	private async void OnPlayerChatReceived(LobbyChatMsg_t msg, BinaryReader reader)
	{
		if ((_subscriptions & LobbySubscriptions.Chat) == 0)
		{
			return;
		}
		CSteamID senderID = new CSteamID(msg.m_ulSteamIDUser);
		if (SteamFriends.RequestUserInformation(senderID, bRequireNameOnly: false))
		{
			await Steam.UntilCallback((PersonaStateChange_t info) => info.m_ulSteamID == msg.m_ulSteamIDUser && (info.m_nChangeFlags & EPersonaChange.k_EPersonaChangeName) != 0);
		}
		string name = GetPlayerName(senderID);
		string text;
		try
		{
			text = reader.ReadString();
		}
		catch (Exception)
		{
			return;
		}
		Action<ChatMessage>? action = e_chatReceived;
		if (action != null)
		{
			string uniquePlayerKey = msg.m_ulSteamIDUser.ToString();
			action(new ChatMessage(name, text, null, uniquePlayerKey));
		}
	}

	/// <summary>
	/// Creates a LobbyPlayerInfo for the specified lobby member.
	/// </summary>
	private LobbyPlayerInfo CreateLobbyPlayerInfo(CSteamID playerID)
	{
		return new LobbyPlayerInfo((playerID != SteamUser.GetSteamID()) ? new SteamEndPoint(playerID) : null, GetPlayerName(playerID), GetPlayerInGameName(playerID));
	}

	/// <summary>
	/// Returns the name of the game that the player is currently in, or null if they are not in a game.
	/// </summary>
	private string GetPlayerName(CSteamID playerID)
	{
		string s = SteamMatchmaking.GetLobbyMemberData(_connection.LobbyID, playerID, "PlayerName");
		if (string.IsNullOrEmpty(s))
		{
			return SteamFriends.GetFriendPersonaName(playerID);
		}
		return s;
	}

	/// <summary>
	/// Returns the name of the game that the player is currently in, or null if they are not in a game.
	/// </summary>
	private string? GetPlayerInGameName(CSteamID playerID)
	{
		string s = SteamMatchmaking.GetLobbyMemberData(_connection.LobbyID, playerID, "InGame");
		if (string.IsNullOrEmpty(s))
		{
			return null;
		}
		return s;
	}

	/// <summary>
	/// Writes a LobbyGameInfo object to a base-64 string and returns it.
	/// </summary>
	private static string LobbyGameInfoToBase64(LobbyGameInfo gameInfo)
	{
		string base64;
		using (TempMemoryStream ms = TempMemoryStream.Alloc())
		{
			using (GZipStream gzip = new GZipStream(ms, CompressionMode.Compress, leaveOpen: true))
			{
				using BinaryWriter writer = new BinaryWriter(gzip);
				App.BinarySerializer.Write(writer, gameInfo);
			}
			base64 = Convert.ToBase64String(ms.GetBuffer(), 0, (int)ms.Length);
		}
		if (base64.Length > 6144 && gameInfo.Mods.Count > 0)
		{
			gameInfo.Mods.Clear();
			return LobbyGameInfoToBase64(gameInfo);
		}
		return base64;
	}
}
