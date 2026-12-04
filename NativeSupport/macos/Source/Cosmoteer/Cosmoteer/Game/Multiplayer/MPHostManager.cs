using System;
using System.Collections.Generic;
using System.IO;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Modes.Pvp.BuildBattle;
using Cosmoteer.Multiplayer;
using Cosmoteer.Ships.Commands;
using Halfling;
using Halfling.IO;
using Halfling.Network;
using Halfling.Network.Rpc;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Implements BaseMPManager for the host.
/// </summary>
internal class MPHostManager : BaseMPManager
{
	private readonly SerializedChannel<HostUpdate> _hostUpdateChannel;

	private int _inputTickDelay;

	private readonly List<IntegrityHash> _queuedIntegrityHashes = new List<IntegrityHash>();

	private int _lastIntegrityHash;

	private readonly ILobbyProvider _lobbyProvider;

	private LobbyGameInfo? _lobbyGameInfo;

	/// <summary>
	/// Gets whether the player should be shown an option to abort the game when quitting.
	/// </summary>
	public override bool AllowAbortGame => true;

	/// <summary>
	/// Gets the text to display when a player clicks to quit the game.
	/// </summary>
	public override string QuitGameText => Strings.GetText("GameMenu/ConfirmQuitHost");

	/// <summary>
	/// Gets whether the local player is the host of the game.
	/// </summary>
	public override bool IsHost => true;

	/// <summary>
	/// Gets the result of the previous integrity hash check.
	/// </summary>
	public override int LastIntegrityHash => _lastIntegrityHash;

	/// <summary>
	/// Gets whether the player should be allowed to load a saved game from the game menu.
	/// </summary>
	public override bool AllowLoadGame => true;

	/// <summary>
	/// Creates a new MPHostManager.
	/// </summary>
	public MPHostManager(GameSetupScreen gameSetupScreen, ILobbyProvider lobbyProvider, GameRoot game, ConnectionSet<RemoteConnection> connections, MPNetworkSetupInfo setupInfo, bool isResync, bool recordInputs)
		: base(gameSetupScreen, game, connections, setupInfo, isHost: true, isResync, recordInputs)
	{
		_inputTickDelay = Rules.MinInputTickDelay;
		_hostUpdateChannel = new SerializedChannel<HostUpdate>(_splitter.OpenChannel(1), _serializer);
		_hostUpdateChannel.MessageReceived += delegate
		{
			throw new InvalidOperationException("Received HostUpdate message from a client!");
		};
		_lobbyProvider = lobbyProvider;
	}

	/// <summary>
	/// Causes the game to return to the game setup screen.
	/// </summary>
	public void ReturnToGameSetupScreen(bool showMessageOnHost = false, bool showMessageOnClient = false)
	{
		_returnToGameSetupRpc(showMessageOnClient, RpcReceivers.Clients);
		_returnToGameSetupRpc(showMessageOnHost, RpcReceivers.Server);
	}

	/// <summary>
	/// Called every frame while the game is being updated.
	/// </summary>
	public override void Update()
	{
		base.Update();
		ILobbyProvider lobbyProvider = _lobbyProvider;
		if (lobbyProvider != null && lobbyProvider.IsEnabled)
		{
			_lobbyProvider.Update();
		}
	}

	/// <summary>
	/// Kicks the specified player from the game.
	/// </summary>
	public void KickPlayer(MessengerID playerID)
	{
		if (!_connections.Contains(playerID))
		{
			return;
		}
		using MessageData msg = MessageData.Alloc();
		_serializer.Write(msg.GetWriter(), GameEndReason.Kicked);
		_connections.CloseConnection(playerID, msg);
	}

	/// <summary>
	/// Called when the player chooses the "Abort" option when quitting the game.
	/// </summary>
	public override void Abort()
	{
		ReturnToGameSetupScreen(showMessageOnHost: false, showMessageOnClient: true);
	}

	/// <summary>
	/// Loads the specified saved game for all players.
	/// </summary>
	public override async void LoadGame(string filepath)
	{
		if (Game.HumanPlayerCount > 1)
		{
			CommandID voteID = AllocLocalVoteID();
			string gameName = GameRoot.GetNameFromFilename(filepath);
			_onLoadGameVoteRpc(voteID, gameName, RpcReceivers.Clients);
			if (!(await ShowLoadGameVoteGui(voteID, gameName)))
			{
				return;
			}
		}
		byte[] data = File.ReadAllBytes(filepath);
		LoadGameInit init = new LoadGameInit(Game.Mode.Init.MPPlayers, data, new AbsolutePath(filepath));
		_onLoadGameStartRpc(RpcReceivers.Clients);
		GameRoot newGame;
		using (IChannel rpcChannel = _splitter.OpenChannel(9))
		{
			using IChannel streamChannel = _splitter.OpenChannel(10);
			newGame = await GameLaunchFlow.StartHostLaunchFlow(_connections, _lobbyProvider, rpcChannel, streamChannel, init, _gameSetupScreen, _recordInputs, Settings.EnableDesyncDebugging);
		}
		if (newGame != null)
		{
			EndGame(GameEndReason.Loading, showMessage: false);
			App.Director.PushState(newGame);
		}
	}

	/// <summary>
	/// Called when the game is pushed onto the state stack.
	/// </summary>
	protected override void OnGamePushed(object? sender, EventArgs e)
	{
		base.OnGamePushed(sender, e);
		_lobbyGameInfo = _gameSetupScreen.CreateLobbyGameInfo();
		if (Game.Mode is BuildBattleGameModeManager)
		{
			BuildBattleInit init = (BuildBattleInit)Game.Mode.Init;
			_lobbyGameInfo.CurrentRound = 1;
			_lobbyGameInfo.MaxTotalRounds = init.GetMaxRoundsThisGame;
		}
		_lobbyGameInfo.TimeRemaining = (Time?)(Sim.Mode.TimeRemaining / Sim.ClockScale.Confirmed);
		_lobbyProvider.Enable(LobbySubscriptions.None, null, _lobbyGameInfo);
		LobbyInfoRefreshLoop();
	}

	/// <summary>
	/// Called when the game is popped off the state stack.
	/// </summary>
	protected override void OnGamePopped(object? sender, EventArgs e)
	{
		_lobbyProvider.DisableAndClear(clearEventSubscribers: true);
		_lobbyGameInfo = null;
		base.OnGamePopped(sender, e);
	}

	/// <summary>
	/// Continuously refreshes the lobby game info for this game.
	/// </summary>
	private async void LobbyInfoRefreshLoop()
	{
		await App.Clock.UntilElapsed(10f);
		while (_lobbyGameInfo != null)
		{
			bool needsUpdate = false;
			if (_lobbyGameInfo.CurrentRound.HasValue)
			{
				BuildBattleGameModeManager modeManager = (BuildBattleGameModeManager)Game.Mode;
				int currentRound = modeManager.CurrentRoundNumber + 1;
				if (_lobbyGameInfo.CurrentRound != currentRound)
				{
					_lobbyGameInfo.CurrentRound = currentRound;
					needsUpdate = true;
				}
			}
			else
			{
				TimeSpan? remaining = (Time?)(Sim.Mode.TimeRemaining / Sim.ClockScale.Confirmed);
				if (remaining != _lobbyGameInfo.TimeRemaining)
				{
					_lobbyGameInfo.TimeRemaining = remaining;
					needsUpdate = true;
				}
			}
			if (needsUpdate)
			{
				_lobbyProvider.SetLocalLobbyGameInfo(_lobbyGameInfo);
			}
			await App.Clock.UntilElapsed(10f);
		}
	}

	/// <summary>
	/// Called when a tick occurs and after inputs have been executed.
	/// </summary>
	protected override void OnTick(int tick)
	{
		_inputTickDelay = CalculateInputTickDelay();
		using (HostUpdate update = HostUpdate.Alloc(_inputTickDelay))
		{
			update.IntegrityHashes.AddRange(_queuedIntegrityHashes);
			foreach (RemoteConnection rc in _connections)
			{
				update.PlayerLatencies.Add(rc.TargetID, rc.Latency);
			}
			update.PlayerLatencies.Add(LocalPlayerID, Time.Zero);
			_hostUpdateChannel.SendMessage(update, TransmitMode.Reliable, 0);
			OnHostUpdate(update);
		}
		_queuedIntegrityHashes.Clear();
	}

	/// <summary>
	/// Calculates the current input tick delay based on latency to the clients.
	/// </summary>
	private int CalculateInputTickDelay()
	{
		using TempList<Time> latencies = TempList<Time>.Alloc();
		foreach (RemoteConnection connection in _connections)
		{
			Time latency = connection.Latency / (1f - connection.CurrentUnreliableMessageLossRate);
			int index = latencies.BinarySearch(latency);
			if (index < 0)
			{
				index = ~index;
			}
			latencies.Insert(index, latency);
		}
		Time totalLatency = Time.Zero;
		for (int i = 0; i < 2 && i < latencies.Count; i++)
		{
			totalLatency += latencies[i];
		}
		Time factoredLatency = (float)totalLatency * Rules.InputTickDelayLatencyFactor;
		int baseTickDelay = (int)Mathx.Ceiling((float)factoredLatency * Rules.InputTicksPerSecond);
		return Mathx.Clamp(baseTickDelay, Rules.MinInputTickDelay, Rules.MaxInputTickDelay);
	}

	/// <summary>
	/// Validates the current game hash to make sure it is in sync with all other players.
	/// </summary>
	protected override void CheckGameSyncImpl(IntegrityHashPhase phase, int bucket, bool isDebug)
	{
		IntegrityHash ih = IntegrityHash.Alloc(Sim.Tick, NetworkInputTick, phase, bucket, recordHashes: false, GetHashValidator(Sim.Tick, NetworkInputTick, phase, bucket));
		Game.GetIntegrityHash(ih);
		if (!isDebug)
		{
			_lastIntegrityHash = ih.Hash;
		}
		_queuedIntegrityHashes.Add(ih);
	}

	/// <summary>
	/// Returns whether the specified ID is allowed to send input to us for the specified player.
	/// </summary>
	protected override bool ValidateSendingPlayer(MessengerID fromID, MessengerID playerID)
	{
		return fromID == playerID;
	}

	/// <summary>
	/// Returns the number of ticks into the future to delay inputs from this player.
	/// </summary>
	protected override int GetInputTickDelay()
	{
		return _inputTickDelay;
	}

	/// <summary>
	/// Sends the specified InputTick object to all players but the sender.
	/// </summary>
	protected override void ForwardInputTick(InputTick it, MessengerID senderID, SerializedChannel<InputTick> channel)
	{
		channel.SendMessage(it, TransmitMode.Reliable, 0, (MessengerID cid) => cid != senderID);
	}

	/// <summary>
	/// Called when a connection has been closed.
	/// </summary>
	/// <param name="reason">Why the connection was closed.</param>
	/// <param name="connectionID">The messenger ID of the connection that was closed.</param>
	protected override void OnConnectionClosed(GameEndReason reason, MessengerID connectionID)
	{
		PlayerLeaveCause cause = reason switch
		{
			GameEndReason.Deliberate => PlayerLeaveCause.Left, 
			GameEndReason.Kicked => PlayerLeaveCause.Kicked, 
			GameEndReason.ConnectionLost => PlayerLeaveCause.Disconnected, 
			_ => throw new ArgumentOutOfRangeException("reason", reason, null), 
		};
		_onPlayerLeftRpc(connectionID, cause);
	}

	/// <summary>
	/// Will be called when the game needs to be resynced.
	/// </summary>
	protected override async void ResyncGame()
	{
		GameRoot newGame;
		using (IChannel rpcChannel = _splitter.OpenChannel(9))
		{
			using IChannel streamChannel = _splitter.OpenChannel(10);
			newGame = await GameResyncFlow.StartHostResyncFlow(_connections, _lobbyProvider, rpcChannel, streamChannel, Game, _gameSetupScreen);
		}
		if (newGame != null)
		{
			EndGame(GameEndReason.Resyncing, showMessage: false);
			App.Director.PushState(newGame);
		}
	}
}
