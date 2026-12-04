using System;
using System.Collections.Generic;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Logging;
using Halfling.Network;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Implements BaseMPManager for a client.
/// </summary>
internal class MPClientManager : BaseMPManager
{
	private int _inputTickDelay;

	private readonly Queue<IntegrityHash> _ourIntegrityHashQueue = new Queue<IntegrityHash>();

	private readonly Queue<IntegrityHash> _theirIntegrityHashQueue = new Queue<IntegrityHash>();

	private int _lastIntegrityHash;

	/// <summary>
	/// Gets whether the player should be shown an option to abort the game when quitting.
	/// </summary>
	public override bool AllowAbortGame => false;

	/// <summary>
	/// Gets the text to display when a player clicks to quit the game.
	/// </summary>
	public override string QuitGameText => Strings.GetText("GameMenu/ConfirmQuitClient");

	/// <summary>
	/// Gets whether the local player is the host of the game.
	/// </summary>
	public override bool IsHost => false;

	/// <summary>
	/// Gets the result of the previous integrity hash check.
	/// </summary>
	public override int LastIntegrityHash => _lastIntegrityHash;

	/// <summary>
	/// Gets whether the player should be allowed to load a saved game from the game menu.
	/// </summary>
	public override bool AllowLoadGame => false;

	/// <summary>
	/// Creates a new MPClientManager.
	/// </summary>
	public MPClientManager(GameSetupScreen gameSetupScreen, GameRoot game, ConnectionSet<RemoteConnection> connections, MPNetworkSetupInfo setupInfo, bool isResync, bool recordInputs)
		: base(gameSetupScreen, game, connections, setupInfo, isHost: false, isResync, recordInputs)
	{
		_inputTickDelay = Rules.MinInputTickDelay;
		SerializedChannel<HostUpdate> hostUpdateChannel = new SerializedChannel<HostUpdate>(_splitter.OpenChannel(1), _serializer);
		hostUpdateChannel.MessageReceived += OnHostUpdateReceived;
	}

	/// <summary>
	/// Loads the specified saved game for all players.
	/// </summary>
	public override void LoadGame(string filepath)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the number of ticks into the future to delay inputs from this player.
	/// </summary>
	protected override int GetInputTickDelay()
	{
		return _inputTickDelay;
	}

	/// <summary>
	/// Called when an update is received from the host.
	/// </summary>
	private void OnHostUpdateReceived(object? sender, DeserializedMessageReceivedEventArgs<HostUpdate> e)
	{
		using (HostUpdate update = e.Message.Object)
		{
			_inputTickDelay = update.InputTickDelay;
			foreach (IntegrityHash ih in update.IntegrityHashes)
			{
				ih.Retain();
				_theirIntegrityHashQueue.Enqueue(ih);
			}
			OnHostUpdate(update);
		}
		ValidateIntegrityHashes();
	}

	/// <summary>
	/// Validates the current game hash to make sure it is in sync with all other players.
	/// </summary>
	protected override void CheckGameSyncImpl(IntegrityHashPhase phase, int bucket, bool isDebug)
	{
		IntegrityHash ihash = IntegrityHash.Alloc(Sim.Tick, NetworkInputTick, phase, bucket, recordHashes: true, GetHashValidator(Sim.Tick, NetworkInputTick, phase, bucket));
		Game.GetIntegrityHash(ihash);
		if (!isDebug)
		{
			_lastIntegrityHash = ihash.Hash;
		}
		_ourIntegrityHashQueue.Enqueue(ihash);
		ValidateIntegrityHashes();
	}

	/// <summary>
	/// Validates the integrity hashes stored in the queues to make sure the game is in a consistent state.
	/// </summary>
	private void ValidateIntegrityHashes()
	{
		while (_ourIntegrityHashQueue.Count > 0 && _theirIntegrityHashQueue.Count > 0)
		{
			IntegrityHash ourHash = _ourIntegrityHashQueue.Dequeue();
			IntegrityHash theirHash = _theirIntegrityHashQueue.Dequeue();
			if (!object.Equals(ourHash, theirHash))
			{
				_WriteHashToRec(ourHash, 1);
				Logger.LogError("Out of sync!");
				Logger.LogError($"Our hash: {ourHash}");
				Logger.LogError($"Their hash: {theirHash}");
				_ourIntegrityHashQueue.Clear();
				_theirIntegrityHashQueue.Clear();
				_onOutOfSyncRpc();
			}
			ourHash.Release();
			theirHash.Release();
		}
		void _WriteHashToRec(IntegrityHash hash, byte type)
		{
			if (_recording != null)
			{
				_recording.Write(type);
				_serializer.Write(_recording, hash);
				byte[] bytes = hash.GetHashRecordingBytes();
				_recording.Write(bytes.Length);
				_recording.Write(bytes);
				_recording.Flush();
			}
		}
	}

	/// <summary>
	/// Returns whether the specified ID is allowed to send input to us for the specified player.
	/// </summary>
	protected override bool ValidateSendingPlayer(MessengerID fromID, MessengerID playerID)
	{
		return playerID != LocalPlayerID;
	}

	/// <summary>
	/// Called when a connection has been closed.
	/// </summary>
	/// <param name="reason">Why the connection was closed.</param>
	/// <param name="connectionID">The messenger ID of the connection that was closed.</param>
	protected override void OnConnectionClosed(GameEndReason reason, MessengerID connectionID)
	{
		if (!IsEnded)
		{
			EndGame(reason, showMessage: true);
		}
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
			newGame = await GameResyncFlow.StartClientResyncFlow(_connections, rpcChannel, streamChannel, Game, _gameSetupScreen);
		}
		if (newGame != null)
		{
			EndGame(GameEndReason.Resyncing, showMessage: false);
			App.Director.PushState(newGame);
		}
	}

	/// <summary>
	/// Will be called on the client when a new game should be started from the specified GameInit object.
	/// </summary>
	protected override async void StartNewGameClient()
	{
		GameRoot newGame;
		using (IChannel rpcChannel = _splitter.OpenChannel(9))
		{
			using IChannel streamChannel = _splitter.OpenChannel(10);
			newGame = await GameLaunchFlow.StartClientLaunchFlow(_connections, rpcChannel, streamChannel, _gameSetupScreen, _recordInputs);
		}
		if (newGame != null)
		{
			EndGame(GameEndReason.Loading, showMessage: false);
			App.Director.PushState(newGame);
		}
	}
}
