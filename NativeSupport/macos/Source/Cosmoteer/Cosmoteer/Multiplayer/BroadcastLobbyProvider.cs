using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net;
using Halfling;
using Halfling.Gui.Components.DataBinding;
using Halfling.Network;
using Halfling.Timing;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Implements ILobbyProvider using a network Broadcaster.
/// </summary>
internal class BroadcastLobbyProvider : ILobbyProvider, IChatProvider
{
	private static readonly Time UPDATE_INTERVAL = 1f;

	private static readonly Time EXPIRE_TIME = 5f;

	private readonly Broadcaster _broadcaster;

	private ChannelSplitter8? _splitter;

	private IChannel? _gameUpdateChannel;

	private IChannel? _playerUpdateChannel;

	private IChannel? _chatChannel;

	private LobbySubscriptions _subscriptions;

	private readonly ListDataSource<LobbyGameInfo> _games = new ListDataSource<LobbyGameInfo>();

	private readonly Dictionary<EndPoint, Time> _lastRemoteGameUpdateTimes = new Dictionary<EndPoint, Time>();

	private bool _hasLocalGame;

	private Time _lastLocalGameUpdateTime;

	private readonly ListDataSource<LobbyPlayerInfo> _players = new ListDataSource<LobbyPlayerInfo>();

	private readonly Dictionary<EndPoint, Time> _lastRemotePlayerUpdateTimes = new Dictionary<EndPoint, Time>();

	private bool _hasLocalPlayer;

	private Time _lastLocalPlayerUpdateTime;

	private Action<ChatMessage>? e_chatReceived;

	/// <summary>
	/// Gets whether this lobby provider is currently connected.
	/// </summary>
	bool ILobbyProvider.IsConnected => true;

	/// <summary>
	/// Gets whether this lobby provider is currently enabled and has its network channels registered.
	/// </summary>
	[MemberNotNullWhen(true, "_gameUpdateChannel")]
	[MemberNotNullWhen(true, "_playerUpdateChannel")]
	[MemberNotNullWhen(true, "_chatChannel")]
	public bool IsEnabled
	{
		[MemberNotNullWhen(true, "_gameUpdateChannel")]
		[MemberNotNullWhen(true, "_playerUpdateChannel")]
		[MemberNotNullWhen(true, "_chatChannel")]
		get;
		[MemberNotNullWhen(true, "_gameUpdateChannel")]
		[MemberNotNullWhen(true, "_playerUpdateChannel")]
		[MemberNotNullWhen(true, "_chatChannel")]
		private set;
	}

	/// <summary>
	/// Gets the collection of games listed in the lobby.
	/// </summary>
	public IDataSource<LobbyGameInfo> Games => _games;

	/// <summary>
	/// Gets the collection of players listed in the lobby.
	/// </summary>
	public IDataSource<LobbyPlayerInfo> Players => _players;

	/// <summary>
	/// Gets the IChatProvider object through which chat messages are sent and received.
	/// </summary>
	public IChatProvider Chat => this;

	/// <summary>
	/// Gets the name of the lobby, or null if the lobby has no name.
	/// </summary>
	string? ILobbyProvider.LobbyName => null;

	/// <summary>
	/// Gets the lobby type, or null if the lobby has no type.
	/// </summary>
	LobbyType? ILobbyProvider.LobbyType => null;

	/// <summary>
	/// Gets whether chat messages can currently be sent.
	/// </summary>
	bool IChatProvider.CanSendChat => IsEnabled;

	/// <summary>
	/// Gets the cross-session key that uniquely identifies the local player, if available.
	/// </summary>
	string? ILobbyProvider.LocalUniquePlayerKey => null;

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
	/// Creates a new BroadcastLobbyProvider for the specified network Broadcaster.
	/// </summary>
	public BroadcastLobbyProvider(Broadcaster broadcaster)
	{
		if (broadcaster == null)
		{
			throw new ArgumentNullException("broadcaster");
		}
		_broadcaster = broadcaster;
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
		_splitter = new ChannelSplitter8(_broadcaster);
		_gameUpdateChannel = _splitter.OpenChannel(7);
		_playerUpdateChannel = _splitter.OpenChannel(8);
		_chatChannel = _splitter.OpenChannel(3);
		_gameUpdateChannel.MessageReceived += OnGameUpdateReceived;
		_playerUpdateChannel.MessageReceived += OnPlayerUpdateReceived;
		_chatChannel.MessageReceived += OnChatMessageReceived;
		_broadcaster.EnableReceiving = _subscriptions != LobbySubscriptions.None;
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
		_broadcaster.EnableReceiving = false;
		_splitter.Close();
		_splitter = null;
		_gameUpdateChannel = null;
		_playerUpdateChannel = null;
		_chatChannel = null;
		_games.Clear();
		_lastRemoteGameUpdateTimes.Clear();
		_players.Clear();
		_lastRemotePlayerUpdateTimes.Clear();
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
		if (_hasLocalGame && App.Clock.Time >= _lastLocalGameUpdateTime + UPDATE_INTERVAL)
		{
			SendGameUpdate(_games[0]);
		}
		if (_hasLocalPlayer && App.Clock.Time >= _lastLocalPlayerUpdateTime + UPDATE_INTERVAL)
		{
			SendPlayerUpdate(_players[0]);
		}
		ExpireRemoteGames();
		ExpireRemotePlayers();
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
		_subscriptions = subscriptions;
		_broadcaster.EnableReceiving = _subscriptions != LobbySubscriptions.None;
		if ((_subscriptions & LobbySubscriptions.Games) == 0)
		{
			if (_hasLocalGame)
			{
				_games.RemoveRange(1, _games.Count - 1);
			}
			else
			{
				_games.Clear();
			}
			_lastRemoteGameUpdateTimes.Clear();
		}
		if ((_subscriptions & LobbySubscriptions.Players) == 0)
		{
			if (_hasLocalPlayer)
			{
				_players.RemoveRange(1, _players.Count - 1);
			}
			else
			{
				_players.Clear();
			}
			_lastRemotePlayerUpdateTimes.Clear();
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
		if (gameInfo != null)
		{
			if (_hasLocalGame)
			{
				_games[0] = gameInfo;
			}
			else
			{
				_games.Insert(0, gameInfo);
				_hasLocalGame = true;
			}
			SendGameUpdate(gameInfo);
		}
		else if (_hasLocalGame)
		{
			_games.RemoveAt(0);
			_hasLocalGame = false;
			SendGameRemove();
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
		if (playerInfo != null)
		{
			if (_hasLocalPlayer)
			{
				_players[0] = playerInfo;
			}
			else
			{
				_players.Insert(0, playerInfo);
				_hasLocalPlayer = true;
			}
			SendPlayerUpdate(playerInfo);
		}
		else if (_hasLocalPlayer)
		{
			_players.RemoveAt(0);
			_hasLocalPlayer = false;
			SendPlayerRemove();
		}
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
		using MessageData data = MessageData.Alloc();
		App.BinarySerializer.Write(data.GetWriter(), msg);
		_chatChannel.SendMessage(data, TransmitMode.UnreliableUnordered, 0);
		e_chatReceived?.Invoke(msg);
	}

	/// <summary>
	/// Removes any remote games that haven't been updated in a while.
	/// </summary>
	private void ExpireRemoteGames()
	{
		int endIndex = (_hasLocalGame ? 1 : 0);
		for (int i = _games.Count - 1; i >= endIndex; i--)
		{
			EndPoint ep = _games[i].EndPoint;
			Time lastUpdateTime = _lastRemoteGameUpdateTimes[ep];
			if (App.Clock.Time > lastUpdateTime + EXPIRE_TIME)
			{
				_games.RemoveAt(i);
				_lastRemoteGameUpdateTimes.Remove(ep);
			}
		}
	}

	/// <summary>
	/// Broadcasts the specified LobbyGameInfo to the network.
	/// </summary>
	private void SendGameUpdate(LobbyGameInfo info)
	{
		using MessageData data = MessageData.Alloc();
		BinaryWriter writer = data.GetWriter();
		writer.Write(value: true);
		App.BinarySerializer.Write(writer, info);
		_gameUpdateChannel.SendMessage(data, TransmitMode.UnreliableUnordered, 0);
		_lastLocalGameUpdateTime = App.Clock.Time;
	}

	/// <summary>
	/// Broadcasts a game removal to the network.
	/// </summary>
	private void SendGameRemove()
	{
		using MessageData data = MessageData.Alloc();
		BinaryWriter writer = data.GetWriter();
		writer.Write(value: false);
		_gameUpdateChannel.SendMessage(data, TransmitMode.UnreliableUnordered, 0);
	}

	/// <summary>
	/// Called when a game update is received from another computer.
	/// </summary>
	private void OnGameUpdateReceived(object? sender, MessageReceivedEventArgs e)
	{
		if ((_subscriptions & LobbySubscriptions.Games) == 0)
		{
			return;
		}
		try
		{
			BinaryReader reader = e.Message.Data.GetReader();
			EndPoint hostEP = e.Message.SenderEP;
			if (reader.ReadBoolean())
			{
				LobbyGameInfo newInfo = App.BinarySerializer.Read<LobbyGameInfo>(reader);
				newInfo.EndPoint = hostEP;
				if (_lastRemoteGameUpdateTimes.ContainsKey(hostEP))
				{
					int startIndex = (_hasLocalGame ? 1 : 0);
					int i = _games.FindIndex(startIndex, (LobbyGameInfo info) => object.Equals(info.EndPoint, hostEP));
					_games[i] = newInfo;
					_lastRemoteGameUpdateTimes[hostEP] = App.Clock.Time;
				}
				else
				{
					_games.Add(newInfo);
					_lastRemoteGameUpdateTimes.Add(hostEP, App.Clock.Time);
				}
			}
			else if (_lastRemoteGameUpdateTimes.ContainsKey(hostEP))
			{
				_lastRemoteGameUpdateTimes[hostEP] = Time.NegativeInfinity;
			}
		}
		catch
		{
		}
	}

	/// <summary>
	/// Removes any remote players that haven't been updated in a while.
	/// </summary>
	private void ExpireRemotePlayers()
	{
		int endIndex = (_hasLocalPlayer ? 1 : 0);
		for (int i = _players.Count - 1; i >= endIndex; i--)
		{
			EndPoint ep = _players[i].PlayerEP;
			Time lastUpdateTime = _lastRemotePlayerUpdateTimes[ep];
			if (App.Clock.Time > lastUpdateTime + EXPIRE_TIME)
			{
				_players.RemoveAt(i);
				_lastRemotePlayerUpdateTimes.Remove(ep);
			}
		}
	}

	/// <summary>
	/// Broadcasts the specified LobbyPlayerInfo to the network.
	/// </summary>
	private void SendPlayerUpdate(LobbyPlayerInfo info)
	{
		using MessageData data = MessageData.Alloc();
		BinaryWriter writer = data.GetWriter();
		writer.Write(value: true);
		App.BinarySerializer.Write(writer, info);
		_playerUpdateChannel.SendMessage(data, TransmitMode.UnreliableUnordered, 0);
		_lastLocalPlayerUpdateTime = App.Clock.Time;
	}

	/// <summary>
	/// Broadcasts a player removal to the network.
	/// </summary>
	private void SendPlayerRemove()
	{
		using MessageData data = MessageData.Alloc();
		BinaryWriter writer = data.GetWriter();
		writer.Write(value: false);
		_playerUpdateChannel.SendMessage(data, TransmitMode.UnreliableUnordered, 0);
	}

	/// <summary>
	/// Called when a player update is received from another computer.
	/// </summary>
	private void OnPlayerUpdateReceived(object? sender, MessageReceivedEventArgs e)
	{
		if ((_subscriptions & LobbySubscriptions.Players) == 0)
		{
			return;
		}
		try
		{
			BinaryReader reader = e.Message.Data.GetReader();
			EndPoint playerEP = e.Message.SenderEP;
			if (reader.ReadBoolean())
			{
				LobbyPlayerInfo newInfo = App.BinarySerializer.Read<LobbyPlayerInfo>(reader);
				newInfo.PlayerEP = playerEP;
				if (_lastRemotePlayerUpdateTimes.ContainsKey(playerEP))
				{
					int startIndex = (_hasLocalPlayer ? 1 : 0);
					int i = _players.FindIndex(startIndex, (LobbyPlayerInfo info) => object.Equals(info.PlayerEP, playerEP));
					_players[i] = newInfo;
					_lastRemotePlayerUpdateTimes[playerEP] = App.Clock.Time;
				}
				else
				{
					_players.Add(newInfo);
					_lastRemotePlayerUpdateTimes.Add(playerEP, App.Clock.Time);
				}
			}
			else if (_lastRemotePlayerUpdateTimes.ContainsKey(playerEP))
			{
				_lastRemotePlayerUpdateTimes[playerEP] = Time.NegativeInfinity;
			}
		}
		catch
		{
		}
	}

	/// <summary>
	/// Called when a chat message is received from another computer.
	/// </summary>
	private void OnChatMessageReceived(object? sender, MessageReceivedEventArgs e)
	{
		if ((_subscriptions & LobbySubscriptions.Chat) != LobbySubscriptions.None)
		{
			BinaryReader reader = e.Message.Data.GetReader();
			ChatMessage msg = App.BinarySerializer.Read<ChatMessage>(reader);
			msg.UniquePlayerKey = e.Message.SenderEP?.GetUniquePlayerKey();
			e_chatReceived?.Invoke(msg);
		}
	}
}
