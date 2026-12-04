using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Modes.Career;
using Cosmoteer.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Application;
using Halfling.Async;
using Halfling.Geometry;
using Halfling.Gui.Dialogs;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Network;
using Halfling.Network.Rpc;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// The base class for the classes that manage multiplayer network communication.
/// </summary>
internal abstract class BaseMPManager : NetManager, IChatBoxProvider
{
	/// <summary>
	/// Stores information and inputs about one player in the game.
	/// </summary>
	private class PlayerInfo : MPPlayer
	{
		private readonly BaseMPManager _mpManager;

		private readonly Queue<InputTick> _inputTicks = new Queue<InputTick>();

		private int _nextExpectedInputTick = 1;

		private bool _hasLeftGame;

		private Time _latency;

		private bool _isDelayingGame;

		private bool _isInComms;

		/// <summary>
		/// Gets this player's unique identifier.
		/// </summary>
		public override MessengerID PlayerID { get; }

		/// <summary>
		/// Gets this player's name.
		/// </summary>
		public override string Name { get; }

		/// <summary>
		/// Gets the number of input ticks that are currently queued.
		/// </summary>
		public int QueuedInputTicks => _inputTicks.Count;

		/// <summary>
		/// Gets whether this player has left the game.
		/// </summary>
		public override bool HasLeftGame => _hasLeftGame;

		/// <summary>
		/// Gets the current round-trip latency of this player to the game host.
		/// </summary>
		public override Time Latency => _latency;

		/// <summary>
		/// Gets whether this player is delaying the game.
		/// </summary>
		public override bool IsDelayingGame => _isDelayingGame;

		/// <summary>
		/// Gets whether this player is delaying the game.
		/// </summary>
		public override bool IsInComms => _isInComms;

		/// <summary>
		/// Gets whether this player is an observer.
		/// </summary>
		public override bool IsObserver { get; }

		/// <summary>
		/// Gets the set of signals that are currently flagged.
		/// </summary>
		public HashSet<MPSignals> Signals { get; } = new HashSet<MPSignals>();

		/// <summary>
		/// Creates a new PlayerInfo for the specified player.
		/// </summary>
		public PlayerInfo(BaseMPManager mpManager, GameRoot game, MessengerID playerID, string name, bool isObserver, bool hasLeft)
			: base(game)
		{
			_mpManager = mpManager;
			PlayerID = playerID;
			Name = name;
			IsObserver = isObserver;
			if (hasLeft)
			{
				OnLeftGame();
			}
		}

		/// <summary>
		/// Enqueues the specified InputTick into the input queue.
		/// </summary>
		public void EnqueueInputTick(InputTick inputTick)
		{
			if (inputTick == null)
			{
				throw new ArgumentNullException("inputTick");
			}
			if (inputTick.PlayerID != PlayerID)
			{
				throw new Exception($"Expected InputTick for player {PlayerID} but enqueued one for {inputTick.PlayerID}.");
			}
			if (inputTick.Tick != _nextExpectedInputTick)
			{
				throw new Exception($"Expected InputTick for {_nextExpectedInputTick} but enqueued one for {inputTick.Tick}.");
			}
			if (HasLeftGame)
			{
				throw new InvalidOperationException($"Received InputTick for player {PlayerID} who has left the game.");
			}
			_inputTicks.Enqueue(inputTick);
			_nextExpectedInputTick = inputTick.Tick + 1;
		}

		/// <summary>
		/// Returns whether an InputTick is queued for the specified tick.
		/// </summary>
		public bool HasQueuedInputTick(int tick)
		{
			if (_inputTicks.Count > 0)
			{
				return _inputTicks.Peek().Tick == tick;
			}
			return false;
		}

		/// <summary>
		/// Dequeues the InputTick object for the specified tick.
		/// </summary>
		public InputTick DequeueInputTick(int tick)
		{
			InputTick ret = _inputTicks.Dequeue();
			if (ret.Tick != tick)
			{
				throw new Exception($"Tried to dequeue inputs for tick {tick} but actually dequeued inputs for tick {ret.Tick}.");
			}
			return ret;
		}

		/// <summary>
		/// Should be called when a host update is generated or received.
		/// </summary>
		public void OnHostUpdate(HostUpdate update)
		{
			if (!_hasLeftGame)
			{
				_latency = update.PlayerLatencies[PlayerID];
			}
		}

		/// <summary>
		/// Should be called when this player has left the game.
		/// </summary>
		public void OnLeftGame()
		{
			if (_mpManager.Game.HumanPlayersByID.ContainsKey(PlayerID))
			{
				InputTick it = InputTick.Alloc(_mpManager.InstanceID, PlayerID, _nextExpectedInputTick, _nextExpectedInputTick);
				using TempMemoryStream tms = TempMemoryStream.Alloc();
				MPInput mpInput = new MPPlayerLeftInput();
				_mpManager._serializer.Write(tms.Writer, mpInput, typeof(MPInput));
				it.Inputs.Add(tms.ToArray());
				EnqueueInputTick(it);
			}
			_hasLeftGame = true;
		}

		/// <summary>
		/// Sets whether this player is currently delaying the game.
		/// </summary>
		public void SetIsDelayingGame(bool isDelayingGame)
		{
			_isDelayingGame = isDelayingGame;
		}

		/// <summary>
		/// Sets whether this player is currently delaying the game.
		/// </summary>
		public void SetIsInComms(bool isInComms)
		{
			_isInComms = isInComms;
		}
	}

	/// <summary>
	/// Stores all of the player inputs for a single tick.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class InputTick : ReferenceCounted
	{
		/// <summary>
		/// Gets the ID of the current multiplayer game instance.
		/// </summary>
		[Serialize]
		public ulong InstanceID { get; private set; }

		/// <summary>
		/// Gets the identifier of the player who sent the inputs.
		/// </summary>
		[Serialize]
		public MessengerID PlayerID { get; private set; }

		/// <summary>
		/// Gets the tick on which these inputs should be applied.
		/// </summary>
		[Serialize]
		public int Tick { get; private set; }

		/// <summary>
		/// Gets the tick on which these inputs were created by the player.
		/// </summary>
		[Serialize]
		public int OriginalTick { get; private set; }

		/// <summary>
		/// Gets a modifiable in-order list of inputs to be applied on the tick.
		/// </summary>
		[Serialize(ReadContentOnly = true)]
		public List<byte[]> Inputs { get; } = new List<byte[]>();

		/// <summary>
		/// Gets or sets the collection of input local data objects that correspond with the actual inputs.
		/// </summary>
		public List<object?>? InputsLocalData { get; set; }

		/// <summary>
		/// Initializes the ObjectPool.
		/// </summary>
		static InputTick()
		{
			ObjectPool<InputTick>.Allocator = () => new InputTick();
		}

		/// <summary>
		/// Private constructor to enforce recycle pattern.
		/// </summary>
		private InputTick()
		{
		}

		/// <summary>
		/// Returns a new InputTick, allocating it if necessary.
		/// </summary>
		public static InputTick Alloc()
		{
			InputTick ret = ObjectPool<InputTick>.Alloc();
			ret._refCount = 1;
			return ret;
		}

		/// <summary>
		/// Returns a new InputTick, allocating it if necessary, and
		/// initializing it with the specified value.
		/// </summary>
		public static InputTick Alloc(ulong instanceID, MessengerID playerID, int tick, int originalTick)
		{
			InputTick ret = Alloc();
			ret.InstanceID = instanceID;
			ret.PlayerID = playerID;
			ret.Tick = tick;
			ret.OriginalTick = originalTick;
			return ret;
		}

		/// <summary>
		/// Reads an InputTick from the specified GenericSerialReader.
		/// </summary>
		[GenericConstructor]
		private static InputTick ReadFrom(GenericSerialReader reader)
		{
			InputTick ret = Alloc();
			reader.ReadContent(ret);
			return ret;
		}

		/// <summary>
		/// Will be called when this object's reference count becomes zero.
		/// </summary>
		protected override void Destroy()
		{
			InstanceID = 0uL;
			PlayerID = MessengerID.Zero;
			Tick = 0;
			OriginalTick = 0;
			Inputs.Clear();
			InputsLocalData = null;
			ObjectPool<InputTick>.Recycle(this);
		}
	}

	/// <summary>
	/// Sent by the host to the clients to update them on the game state.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	protected class HostUpdate : ReferenceCounted
	{
		/// <summary>
		/// The number of ticks into the future that input should be delayed.
		/// </summary>
		[Serialize]
		public int InputTickDelay { get; set; }

		/// <summary>
		/// The integrity hashes that were computed since the last host update.
		/// </summary>
		[Serialize(ReadContentOnly = true)]
		public List<IntegrityHash> IntegrityHashes { get; } = new List<IntegrityHash>();

		/// <summary>
		/// The current latency for each player in the game.
		/// </summary>
		[Serialize(ReadContentOnly = true)]
		public Dictionary<MessengerID, Time> PlayerLatencies { get; } = new Dictionary<MessengerID, Time>();

		/// <summary>
		/// Initializes the ObjectPool.
		/// </summary>
		static HostUpdate()
		{
			ObjectPool<HostUpdate>.Allocator = () => new HostUpdate();
		}

		/// <summary>
		/// Private constructor to enforce recycle pattern.
		/// </summary>
		private HostUpdate()
		{
		}

		/// <summary>
		/// Returns a new HostUpdate, allocating it if necessary.
		/// </summary>
		private static HostUpdate Alloc()
		{
			HostUpdate ret = ObjectPool<HostUpdate>.Alloc();
			ret._refCount = 1;
			return ret;
		}

		/// <summary>
		/// Returns a new HostUpdate, allocating it if necessary, and
		/// initializing it with the specified value.
		/// </summary>
		public static HostUpdate Alloc(int inputTickDelay)
		{
			HostUpdate ret = Alloc();
			ret.InputTickDelay = inputTickDelay;
			return ret;
		}

		/// <summary>
		/// Reads a HostUpdate from the specified GenericSerialReader.
		/// </summary>
		[GenericConstructor]
		private static HostUpdate ReadFrom(GenericSerialReader reader)
		{
			HostUpdate ret = Alloc();
			reader.ReadContent(ret);
			return ret;
		}

		/// <summary>
		/// Will be called when this object's reference count becomes zero.
		/// </summary>
		protected override void Destroy()
		{
			InputTickDelay = 0;
			for (int i = 0; i < IntegrityHashes.Count; i++)
			{
				IntegrityHashes[i].Release();
			}
			IntegrityHashes.Clear();
			PlayerLatencies.Clear();
			ObjectPool<HostUpdate>.Recycle(this);
		}
	}

	/// <summary>
	/// The reason why the game was ended.
	/// </summary>
	protected enum GameEndReason
	{
		/// <summary>
		/// The game was deliberately ended.
		/// </summary>
		Deliberate,
		/// <summary>
		/// The player was kicked from the game.
		/// </summary>
		Kicked,
		/// <summary>
		/// The connection with the host was lost.
		/// </summary>
		ConnectionLost,
		/// <summary>
		/// The game state became out-of-sync and is being re-synced with a new game instance.
		/// </summary>
		Resyncing,
		/// <summary>
		/// A new saved game is being loaded.
		/// </summary>
		Loading,
		/// <summary>
		/// Everyone should return to the game setup screen.
		/// </summary>
		ReturnToGameSetup
	}

	/// <summary>
	/// Flags the sending player as "signalled".
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "Signal")]
	public class MPSignalInput : MPInput
	{
		/// <summary>
		/// Gets the kind of signal being flagged.
		/// </summary>
		[Serialize]
		public MPSignals Signal { get; private set; }

		/// <summary>
		/// Creates a new MPSignalInput.
		/// </summary>
		public MPSignalInput(MPSignals signal)
		{
			Signal = signal;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.NetManager is BaseMPManager mpManager && mpManager._playerInfos.TryGetValue(playerID, out PlayerInfo localPlayer))
			{
				localPlayer.Signals.Add(Signal);
			}
		}
	}

	private readonly bool _isHost;

	protected readonly GameSetupScreen _gameSetupScreen;

	protected readonly BinarySerializer _serializer;

	protected readonly ConnectionSet<RemoteConnection> _connections;

	protected readonly ChannelSplitter8 _splitter;

	private readonly SerializedChannel<InputTick> _inputTickChannel;

	private readonly List<MPInput> _outgoingInputs = new List<MPInput>();

	private readonly SortedDictionary<MessengerID, PlayerInfo> _playerInfos = new SortedDictionary<MessengerID, PlayerInfo>();

	private Time _realDeltaTime;

	private Time _networkTime;

	private int _curInputTick;

	private int _nextInputTickToSend = 1;

	private Time _lastProcessedInputTime;

	private Queue<InputTick>? _replayInputs;

	private Dictionary<int, List<byte[]>>? _replayLocalInputs;

	private Queue<(int Tick, MPSignals Signal)>? _replaySignals;

	private HashSet<MPSignals>? _localReplaySignals;

	private Queue<(int Tick, int Hash)>? _replayIntegrityHashes;

	private Queue<(IntegrityHash Hash, byte[] Data)>? _replayFullIntegrityHashes;

	private int? _lastReplayTick;

	private bool _gameEnded;

	private bool _isOutOfSync;

	protected readonly bool _recordInputs;

	protected IntegrityHash? _validateHashRecording;

	protected byte[]? _validateHashRecordingBytes;

	private readonly Dictionary<MPSignals, TaskCompletionSource> _signalCompletionSources = new Dictionary<MPSignals, TaskCompletionSource>();

	private readonly UntilValueTaskQueue<int> _tickTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterTickTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<Time> _networkTimeTasks = new UntilValueTaskQueue<Time>();

	private int _nextGlobalVoteID = int.MinValue;

	private int _nextLocalVoteID = int.MinValue;

	/// <summary>
	/// Called by the host to mark the specified player as having left the game.
	/// </summary>
	[RpcInvoker("OnPlayerLeftRpc")]
	protected readonly RpcActionInvoker<MessengerID, PlayerLeaveCause> _onPlayerLeftRpc;

	/// <summary>
	/// Called by the host to make everyone return to the game setup screen.
	/// </summary>
	[RpcInvoker("ReturnToGameSetupRpc")]
	protected readonly RpcActionInvoker<bool> _returnToGameSetupRpc;

	/// <summary>
	/// Called by a client to initiate an out-of-sync reset.
	/// </summary>
	[RpcInvoker("OnOutOfSyncRpc")]
	protected readonly RpcActionInvoker _onOutOfSyncRpc;

	/// <summary>
	/// Called when the host initiates a vote to load a saved game.
	/// </summary>
	[RpcInvoker("OnLoadGameVoteRpc")]
	protected readonly RpcActionInvoker<CommandID, string> _onLoadGameVoteRpc;

	/// <summary>
	/// Called when the host initiates a vote to load a saved game.
	/// </summary>
	[RpcInvoker("OnLoadGameStartRpc")]
	protected readonly RpcActionInvoker _onLoadGameStartRpc;

	/// <summary>
	/// Gets the network rules.
	/// </summary>
	public NetworkRules Rules => GameApp.Rules.Simulation.Network;

	/// <summary>
	/// Gets the ID of the current multiplayer instance.
	/// </summary>
	public ulong InstanceID { get; }

	/// <summary>
	/// Gets the current time of the deterministic network-synced clock.
	/// </summary>
	public override Time NetworkTime => _networkTime;

	/// <summary>
	/// Gets the elapsed time since the last input tick.
	/// </summary>
	public override Time TimeSinceInputTick
	{
		get
		{
			Time lastTickTime = (double)_curInputTick / (double)Rules.InputTicksPerSecond;
			return _networkTime - lastTickTime;
		}
	}

	public override Time TimeSinceLastProcessedInput => App.Clock.Time - _lastProcessedInputTime;

	/// <summary>
	/// Gets the time between each input tick.
	/// </summary>
	public override Time InputTickInterval => 1f / Rules.InputTicksPerSecond;

	/// <summary>
	/// Gets the current network input tick number.
	/// </summary>
	public int NetworkInputTick => _curInputTick;

	/// <summary>
	/// Gets a number that identifies the local player.
	/// </summary>
	public sealed override MessengerID LocalPlayerID => GameApp.Messenger.UniqueID;

	/// <summary>
	/// Gets the local player.
	/// </summary>
	public MPPlayer LocalPlayer => _playerInfos[LocalPlayerID];

	/// <summary>
	/// Gets the player ID of the host.
	/// </summary>
	public MessengerID HostPlayerID { get; }

	/// <summary>
	/// Gets the host player.
	/// </summary>
	public MPPlayer HostPlayer => _playerInfos[HostPlayerID];

	/// <summary>
	/// Gets whether the game should always be updated even when it's not the top state on the stack.
	/// </summary>
	public sealed override bool AlwaysUpdate => !_splitter.IsChannelOpen(9);

	/// <summary>
	/// Gets whether the player should be allowed to start a new game from the game menu.
	/// </summary>
	public override bool AllowNewGame => false;

	/// <summary>
	/// Gets whether the player should be allowed to quit straight to the desktop.
	/// </summary>
	public override bool AllowQuitToDesktop => false;

	/// <summary>
	/// Gets whether the game can be automatically paused.
	/// </summary>
	public override bool AllowAutoPause => false;

	/// <summary>
	/// Gets whether the game can autosave
	/// </summary>
	public override bool AllowAutoSave { get; protected set; } = true;

	/// <summary>
	/// Gets whether the current game session requires all gameplay-affecting player inputs to be networked.
	/// </summary>
	public override bool RequiresNetworkedInputs => true;

	/// <summary>
	/// Gets whether the current game is capable of having multiple players.
	/// </summary>
	public override bool IsMultiplayer => true;

	/// <summary>
	/// Gets whether the list of players should be shown in the corner of the screen.
	/// </summary>
	public override bool ShowPlayerBoard => true;

	/// <summary>
	/// Gets whether the current game instance is a recording file being replayed.
	/// </summary>
	public override bool IsViewingReplay => _replayInputs != null;

	/// <summary>
	/// Gets whether the game has been ended.
	/// </summary>
	public bool IsEnded => _gameEnded;

	/// <summary>
	/// Gets all of the players in the multiplayer game.
	/// </summary>
	public IReadOnlyCollection<MPPlayer> Players => _playerInfos.Values;

	public ChatBox ChatBox { get; }

	/// <summary>
	/// Initializes a new BaseMPManager.
	/// </summary>
	protected BaseMPManager(GameSetupScreen gameSetupScreen, GameRoot game, ConnectionSet<RemoteConnection> connections, MPNetworkSetupInfo setupInfo, bool isHost, bool isResync, bool recordInputs)
		: base(game, setupInfo.EnableDesyncDebugging)
	{
		if (gameSetupScreen == null)
		{
			throw new ArgumentNullException("gameSetupScreen");
		}
		if (connections == null)
		{
			throw new ArgumentNullException("connections");
		}
		if (setupInfo == null)
		{
			throw new ArgumentNullException("setupInfo");
		}
		InstanceID = setupInfo.InstanceID;
		_isHost = isHost;
		_gameSetupScreen = gameSetupScreen;
		_connections = connections;
		_recordInputs = recordInputs;
		_serializer = CreateSerializer();
		_splitter = new ChannelSplitter8(connections.Multicaster);
		_splitter.ThrowIfChannelNotOpen = false;
		_inputTickChannel = new SerializedChannel<InputTick>(_splitter.OpenChannel(0), _serializer);
		_inputTickChannel.MessageReceived += OnInputTickReceived;
		RpcReflector gameRpcReflector = new RpcReflector(GameApp.Messenger, _splitter.OpenChannel(2), _serializer, isHost);
		gameRpcReflector.RegisterRpcsFor(this);
		RpcReflector modeRpcReflector = new RpcReflector(GameApp.Messenger, _splitter.OpenChannel(11), _serializer, isHost);
		modeRpcReflector.RegisterRpcsFor(Game.Mode);
		if (setupInfo.Players.All((MPNetworkPlayerSetupInfo p) => p.PlayerID != LocalPlayerID))
		{
			throw new Exception("SetupInfo does not contain the ID of the local player.");
		}
		foreach (MPNetworkPlayerSetupInfo npsi in setupInfo.Players)
		{
			_playerInfos.Add(npsi.PlayerID, new PlayerInfo(this, game, npsi.PlayerID, npsi.Name, npsi.IsObserver, npsi.HasLeft));
			if (npsi.IsHost)
			{
				HostPlayerID = npsi.PlayerID;
			}
		}
		IChatProvider chatProvider = new ChannelChatProvider(_splitter.OpenChannel(3), TransmitMode.Reliable, isHost);
		ChatBox = new GameChatBox(chatProvider, gameSetupScreen.ChatMessages, setupInfo.HasTeams ? new Func<int>(GetLocalPlayerTeam) : null);
		ChatBox.Location = new Vector2(10f, 44f);
		game.Gui.TopLeftHudBox.AddChild(ChatBox);
		_connections.ConnectionRemoved += OnConnectionClosed;
	}

	/// <summary>
	/// Will be called when the GameRoot has finished being created.
	/// </summary>
	public override void OnGameCreated(GameInit? init)
	{
		base.OnGameCreated(init);
		if (_recordInputs)
		{
			SetupRecording(init);
		}
	}

	/// <summary>
	/// Called every frame while the game is being updated.
	/// </summary>
	public override void Update()
	{
		if (_isOutOfSync || !_splitter.IsOpen)
		{
			_realDeltaTime = Time.Zero;
			return;
		}
		int outgoingInputTick = _curInputTick + GetInputTickDelay();
		while (_nextInputTickToSend <= outgoingInputTick)
		{
			InputTick it = InputTick.Alloc(InstanceID, LocalPlayerID, _nextInputTickToSend, _curInputTick);
			if (_nextInputTickToSend == outgoingInputTick)
			{
				for (int i = 0; i < _outgoingInputs.Count; i++)
				{
					using TempMemoryStream tms = TempMemoryStream.Alloc();
					MPInput input = _outgoingInputs[i];
					_serializer.Write(tms.Writer, input, typeof(MPInput));
					byte[] bytes = tms.ToArray();
					it.Inputs.Add(bytes);
					InputTick inputTick = it;
					if (inputTick.InputsLocalData == null)
					{
						List<object> list = (inputTick.InputsLocalData = new List<object>());
					}
					it.InputsLocalData.Add(input.GetLocalData());
					if (_recording != null)
					{
						_recording.Write((byte)4);
						_recording.Write(outgoingInputTick);
						_recording.Write(bytes.Length);
						_recording.Write(bytes);
					}
					input.Dispose();
				}
				_outgoingInputs.Clear();
				if (_replayLocalInputs != null && _replayLocalInputs.Remove(outgoingInputTick, out List<byte[]> localInputs))
				{
					foreach (byte[] bytes2 in localInputs)
					{
						MemoryStream ms = new MemoryStream(bytes2);
						BinaryReader reader = new BinaryReader(ms);
						MPInput input2 = _serializer.Read<MPInput>(reader);
						input2.ExecuteLocalImmediate(Game);
						InputTick replayIT = _replayInputs?.FirstOrDefault((InputTick inputTick2) => inputTick2.Tick == outgoingInputTick);
						if (replayIT != null)
						{
							InputTick inputTick = replayIT;
							if (inputTick.InputsLocalData == null)
							{
								List<object> list = (inputTick.InputsLocalData = new List<object>());
							}
							replayIT.InputsLocalData.Add(input2.GetLocalData());
						}
					}
				}
			}
			_playerInfos[LocalPlayerID].EnqueueInputTick(it);
			_inputTickChannel.SendMessage(it, TransmitMode.Reliable, 0);
			_nextInputTickToSend++;
		}
		if (GameApp.IsDeveloperMode && App.Keyboard.HotkeyDown(ViKey.Shift, ViKey.TildeBacktick, ViKey.O))
		{
			Sim.Rand.Int32();
		}
		_realDeltaTime += GetTargetAdjustedDeltaTime();
		int? lastReplayTick = _lastReplayTick;
		if (lastReplayTick.HasValue)
		{
			int lastReplayTick2 = lastReplayTick.GetValueOrDefault();
			int perc = (int)((float)_curInputTick / (float)lastReplayTick2 * 100f);
			App.Dev.Print($"REPLAY: {_curInputTick}/{lastReplayTick2} ({perc}%)");
			if (_validateHashRecording != null)
			{
				App.Dev.Print("REPLAY HAS DESYNC");
				IntegrityHashPhase phase = _validateHashRecording.Phase;
				string text = ((phase != IntegrityHashPhase.FixedUpdate) ? "" : (" (" + FixedUpdateBuckets.GetBucketName(_validateHashRecording.Bucket) + ")"));
				string bucketName = text;
				App.Dev.Print($"Desync Bucket: {_validateHashRecording.Phase}/{_validateHashRecording.Bucket}{bucketName}");
			}
			else
			{
				App.Dev.Print("NO DESYNC IN REPLAY");
			}
		}
	}

	/// <summary>
	/// Called to advance the network time in sync with the other players.
	/// </summary>
	/// <param name="isInputTick">Outputs true if a network tick has been processed.</param>
	/// <returns>Whether time was advanced and there may be more time that needs to be advanced after the game is updated.</returns>
	public override bool AdvanceNetworkTime(out bool isInputTick)
	{
		if (_isOutOfSync || !_splitter.IsOpen)
		{
			isInputTick = false;
			return false;
		}
		double nextTickTime = (double)(_curInputTick + 1) / (double)Rules.InputTicksPerSecond;
		if (_networkTime >= Mathx.BitDecrement(nextTickTime))
		{
			if (!IsReadyForTick(_curInputTick + 1))
			{
				_realDeltaTime = Time.Zero;
				isInputTick = false;
				return false;
			}
			_curInputTick++;
			nextTickTime = (double)(_curInputTick + 1) / (double)Rules.InputTicksPerSecond;
			CheckGameSyncDebug(IntegrityHashPhase.TickStart, -1);
			_tickTasks.Value++;
			_networkTimeTasks.Value = _networkTime;
			foreach (PlayerInfo playerInfo in _playerInfos.Values)
			{
				if (playerInfo.QueuedInputTicks == 0)
				{
					continue;
				}
				if (Sim.Mode is CareerSimModeManager careerSMM)
				{
					bool isInComms = false;
					int playerIndex = Game.GetHumanPlayerIndex(playerInfo.PlayerID, allowUnknown: true);
					foreach (HashSet<Ship> playerShipsInComms in careerSMM.OpenComms.Values)
					{
						foreach (Ship ship in playerShipsInComms)
						{
							if (ship.Metadata.PlayerIndex == playerIndex)
							{
								isInComms = true;
								break;
							}
						}
					}
					playerInfo.SetIsInComms(isInComms);
				}
				using InputTick it = playerInfo.DequeueInputTick(_curInputTick);
				if (_replayInputs != null)
				{
					continue;
				}
				if (_recording != null && it.Inputs.Count > 0)
				{
					_recording.Write((byte)0);
					_serializer.Write(_recording, it);
					_recording.Flush();
				}
				for (int i = 0; i < it.Inputs.Count; i++)
				{
					MemoryStream ms = new MemoryStream(it.Inputs[i]);
					BinaryReader reader = new BinaryReader(ms);
					using MPInput mpInput = _serializer.Read<MPInput>(reader);
					int playerIndex2 = Game.GetHumanPlayerIndex(it.PlayerID, allowUnknown: true);
					if (Game.Mode.AllowMPInput(mpInput, playerIndex2, playerInfo.PlayerID))
					{
						if (it.InputsLocalData != null)
						{
							mpInput.SetLocalData(it.InputsLocalData[i]);
						}
						mpInput.Execute(Game, playerIndex2, playerInfo.PlayerID);
						_lastProcessedInputTime = App.Clock.Time;
					}
				}
			}
			if (_replayInputs != null)
			{
				while (_replayInputs.Count > 0 && _replayInputs.Peek().Tick == _curInputTick)
				{
					InputTick it2 = _replayInputs.Dequeue();
					if (_recording != null && it2.Inputs.Count > 0)
					{
						_recording.Write((byte)0);
						_serializer.Write(_recording, it2);
						_recording.Flush();
					}
					for (int j = 0; j < it2.Inputs.Count; j++)
					{
						MemoryStream ms2 = new MemoryStream(it2.Inputs[j]);
						BinaryReader reader2 = new BinaryReader(ms2);
						using MPInput mpInput2 = _serializer.Read<MPInput>(reader2);
						int playerIndex3 = Game.GetHumanPlayerIndex(it2.PlayerID, allowUnknown: true);
						if (Game.Mode.AllowMPInput(mpInput2, playerIndex3, it2.PlayerID))
						{
							if (it2.InputsLocalData != null)
							{
								mpInput2.SetLocalData(it2.InputsLocalData[j]);
							}
							mpInput2.Execute(Game, playerIndex3, it2.PlayerID);
						}
					}
				}
			}
			Sim.ExecuteQueued();
			if (_signalCompletionSources.Count > 0)
			{
				using TempList<(MPSignals, TaskCompletionSource)> toSignal = TempList<(MPSignals, TaskCompletionSource)>.Alloc();
				foreach (KeyValuePair<MPSignals, TaskCompletionSource> signalCompletionSource in _signalCompletionSources)
				{
					var (signal, source) = signalCompletionSource;
					if (_playerInfos.Values.All((PlayerInfo playerInfo2) => playerInfo2.HasLeftGame || playerInfo2.Signals.Contains(signal)))
					{
						toSignal.Add((signal, source));
					}
				}
				foreach (var (signal2, source2) in toSignal)
				{
					foreach (PlayerInfo p in _playerInfos.Values)
					{
						p.Signals.Remove(signal2);
					}
					_signalCompletionSources.Remove(signal2);
					source2.SetResult();
					if (_recording != null)
					{
						_recording.Write((byte)2);
						_recording.Write(_curInputTick);
						_serializer.Write(_recording, signal2);
						_recording.Flush();
					}
				}
			}
			_afterTickTasks.Value++;
			CheckGameSync(IntegrityHashPhase.TickStart, 0);
			if (_recording != null)
			{
				_recording.Write((byte)3);
				_recording.Write(_curInputTick);
				_recording.Write(LastIntegrityHash);
				_recording.Flush();
			}
			if (_replayIntegrityHashes != null)
			{
				while (_replayIntegrityHashes.Count > 0 && _replayIntegrityHashes.Peek().Tick == _curInputTick)
				{
					int hash = _replayIntegrityHashes.Dequeue().Hash;
					if (hash != LastIntegrityHash)
					{
						OneButtonDialog.Show("Recording desynced from original.");
						_replayIntegrityHashes.Clear();
					}
					else if (_replayIntegrityHashes.Count == 0)
					{
						OneButtonDialog.Show("End of Replay");
					}
				}
			}
			OnTick(_curInputTick);
			isInputTick = true;
		}
		else
		{
			isInputTick = false;
		}
		double maxNetworkTime = Mathx.BitDecrement(nextTickTime);
		double newNetworkTime = Mathx.Min(_networkTime + _realDeltaTime, maxNetworkTime);
		if (newNetworkTime > _networkTime)
		{
			_realDeltaTime -= newNetworkTime - _networkTime;
			_networkTime = newNetworkTime;
			return true;
		}
		return isInputTick;
	}

	/// <summary>
	/// Enqueues the specified input to be executed locally and on all other players.
	/// </summary>
	public sealed override void EnqueueInput(MPInput input)
	{
		if (input == null)
		{
			throw new ArgumentNullException("input");
		}
		if (!input.IsEmpty && Game.Mode.AllowMPInput(input, Game.LocalPlayerIndex, LocalPlayerID))
		{
			input.ExecuteLocalImmediate(Game);
			_outgoingInputs.Add(input);
		}
	}

	/// <summary>
	/// Returns a task that is completed only once all players have sent the same signal.
	/// The returned task will be completed deterministically.
	/// </summary>
	public sealed override ValueTask UntilSignalled(MPSignals signal)
	{
		if (!_signalCompletionSources.TryGetValue(signal, out TaskCompletionSource source))
		{
			_signalCompletionSources.Add(signal, source = new TaskCompletionSource());
		}
		if (_localReplaySignals != null)
		{
			_localReplaySignals.Add(signal);
		}
		else
		{
			EnqueueInput(new MPSignalInput(signal));
		}
		return new ValueTask(source.Task);
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of network ticks are executed.
	/// </summary>
	public sealed override Task UntilTick(int count = 1)
	{
		return _tickTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of network ticks are executed.
	/// </summary>
	public sealed override Task UntilAfterTick(int count = 1)
	{
		return _afterTickTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a task that is completed deterministically once the specified amount of network time has passed.
	/// </summary>
	public override Task UntilNetworkTimeElapsed(Time time)
	{
		return _networkTimeTasks.UntilDelta(time);
	}

	/// <summary>
	/// Returns the debug text to print on the screen, if any.
	/// </summary>
	public override string GetDebugText()
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			sb.AppendLine("Input Tick: " + NetworkInputTick);
			sb.AppendLine("Input Tick Delay: " + GetInputTickDelay());
			foreach (PlayerInfo playerInfo in _playerInfos.Values)
			{
				if (!(playerInfo.PlayerID == LocalPlayerID))
				{
					sb.AppendLine("Queued Inputs: " + playerInfo.QueuedInputTicks);
				}
			}
			return sb.ToString();
		}
	}

	/// <summary>
	/// Loads inputs to be replayed from the specified stream.
	/// </summary>
	public void LoadReplayedInputs(BinaryReader reader, Stream stream, bool loadLocalInputs)
	{
		_replayInputs = new Queue<InputTick>();
		_replayLocalInputs = new Dictionary<int, List<byte[]>>();
		_replaySignals = new Queue<(int, MPSignals)>();
		_localReplaySignals = new HashSet<MPSignals>();
		_replayIntegrityHashes = new Queue<(int, int)>();
		_replayFullIntegrityHashes = new Queue<(IntegrityHash, byte[])>();
		int lastTick = 0;
		while (stream.Position < stream.Length)
		{
			byte type = reader.ReadByte();
			switch (type)
			{
			case 0:
			{
				InputTick it = _serializer.Read<InputTick>(reader);
				_replayInputs.Enqueue(it);
				lastTick = Mathx.Max(lastTick, it.Tick);
				break;
			}
			case 1:
			{
				_validateHashRecording = _serializer.Read<IntegrityHash>(reader);
				int byteLength3 = reader.ReadInt32();
				_validateHashRecordingBytes = reader.ReadBytes(byteLength3);
				lastTick = Mathx.Max(lastTick, _validateHashRecording.InputTick);
				break;
			}
			case 2:
			{
				int tick2 = reader.ReadInt32();
				MPSignals signal = _serializer.Read<MPSignals>(reader);
				_replaySignals.Enqueue((tick2, signal));
				lastTick = Mathx.Max(lastTick, tick2);
				break;
			}
			case 3:
			{
				int tick3 = reader.ReadInt32();
				int hash2 = reader.ReadInt32();
				_replayIntegrityHashes.Enqueue((tick3, hash2));
				lastTick = Mathx.Max(lastTick, tick3);
				break;
			}
			case 4:
			{
				int tick = reader.ReadInt32();
				int byteLength2 = reader.ReadInt32();
				byte[] bytes = reader.ReadBytes(byteLength2);
				if (loadLocalInputs)
				{
					if (!_replayLocalInputs.TryGetValue(tick, out List<byte[]> list))
					{
						_replayLocalInputs.Add(tick, list = new List<byte[]>());
					}
					list.Add(bytes);
				}
				break;
			}
			case 5:
			{
				IntegrityHash hash = _serializer.Read<IntegrityHash>(reader);
				int byteLength = reader.ReadInt32();
				_replayFullIntegrityHashes.Enqueue((hash, reader.ReadBytes(byteLength)));
				lastTick = Mathx.Max(lastTick, hash.InputTick);
				break;
			}
			default:
				throw new Exception($"Unknown recording type {type}.");
			}
		}
		TimeSpan duration = TimeSpan.FromSeconds((float)lastTick / Rules.InputTicksPerSecond);
		Logger.Log($"Replay is {duration} long.");
		_lastReplayTick = lastTick;
	}

	/// <summary>
	/// Creates an MPNetworkSetupInfo object for the current players.
	/// </summary>
	public MPNetworkSetupInfo CreateMPSetupInfo(ulong instanceID)
	{
		MPNetworkSetupInfo ret = new MPNetworkSetupInfo(instanceID, ChatBox.HasTeamToggle, DesyncDebuggingEnabled);
		foreach (PlayerInfo info in _playerInfos.Values)
		{
			bool isHost = info.PlayerID == HostPlayerID;
			ret.Players.Add(new MPNetworkPlayerSetupInfo(info.PlayerID, info.Name, isHost, info.IsObserver, info.HasLeftGame));
		}
		return ret;
	}

	/// <summary>
	/// Called when the player presses the escape/cancel key to close any UIs that the player has open.
	/// </summary>
	/// <returns>True if there were any UIs to close, otherwise false.</returns>
	public override bool OnEscapePressed()
	{
		if (ChatBox.SelfInputActive)
		{
			ChatBox.SelfInputActive = false;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns the MPPlayer matching the specified ID.
	/// </summary>
	public MPPlayer GetPlayer(MessengerID playerID)
	{
		return _playerInfos[playerID];
	}

	/// <summary>
	/// Attempts to retrieve the MPPlayer matching the specified ID.
	/// </summary>
	public bool TryGetPlayer(MessengerID playerID, [MaybeNullWhen(false)] out MPPlayer player)
	{
		if (_playerInfos.TryGetValue(playerID, out PlayerInfo pi))
		{
			player = pi;
			return true;
		}
		player = null;
		return false;
	}

	/// <summary>
	/// Returns whether the specified player is the game host.
	/// </summary>
	public override bool IsPlayerHost(MessengerID playerID)
	{
		return playerID == HostPlayerID;
	}

	/// <summary>
	/// Allocates and returns a new CommandID that can be used for simulation-initiated votes.
	/// Will be unique within the simulation.
	/// </summary>
	public CommandID AllocGlobalVoteID(bool assertOnSceneThread = true)
	{
		return new CommandID(null, _nextGlobalVoteID++);
	}

	/// <summary>
	/// Allocates and returns a new CommandID that can be used for player-initiated votes.
	/// Will be unique within the simulation.
	/// </summary>
	public CommandID AllocLocalVoteID()
	{
		return new CommandID(LocalPlayerID, _nextLocalVoteID++);
	}

	/// <summary>
	/// Called when a tick occurs and after inputs have been executed.
	/// </summary>
	protected virtual void OnTick(int tick)
	{
	}

	/// <summary>
	/// Returns the number of ticks into the future to delay inputs from this player.
	/// </summary>
	protected abstract int GetInputTickDelay();

	/// <summary>
	/// Called when an InputTick has been received from a player.
	/// </summary>
	private void OnInputTickReceived(object? sender, DeserializedMessageReceivedEventArgs<InputTick> e)
	{
		InputTick it = e.Message.Object;
		if (it.InstanceID == InstanceID)
		{
			if (!ValidateSendingPlayer(e.Message.SenderID.Value, it.PlayerID))
			{
				throw new Exception($"Player {e.Message.SenderID} is not allowed to send us input on behalf of player {it.PlayerID}.");
			}
			_playerInfos[it.PlayerID].EnqueueInputTick(it);
			ForwardInputTick(it, e.Message.SenderID.Value, _inputTickChannel);
		}
	}

	/// <summary>
	/// Sends the specified InputTick object to all players but the sender.
	/// </summary>
	protected virtual void ForwardInputTick(InputTick it, MessengerID senderID, SerializedChannel<InputTick> channel)
	{
	}

	/// <summary>
	/// Returns whether the specified ID is allowed to send input to us for the specified player.
	/// </summary>
	protected abstract bool ValidateSendingPlayer(MessengerID fromID, MessengerID playerID);

	/// <summary>
	/// Returns whether the game is ready to simulate the specified tick,
	/// which is true once there are inputs received for all players.
	/// </summary>
	private bool IsReadyForTick(int tick)
	{
		bool ret = true;
		foreach (PlayerInfo playerInfo in _playerInfos.Values)
		{
			bool ready = playerInfo.HasQueuedInputTick(tick) || playerInfo.HasLeftGame;
			playerInfo.SetIsDelayingGame(!ready);
			if (!ready)
			{
				ret = false;
			}
		}
		if (_replaySignals != null)
		{
			while (_replaySignals.Count > 0)
			{
				var (signalTick, signal) = _replaySignals.Peek();
				if (signalTick != tick)
				{
					break;
				}
				if (_localReplaySignals.Remove(signal))
				{
					_playerInfos[LocalPlayerID].Signals.Add(signal);
					_replaySignals.Dequeue();
					continue;
				}
				ret = false;
				break;
			}
		}
		return ret;
	}

	/// <summary>
	/// Ends the game, disconnecting from any connected clients and sending them the reason why.
	/// </summary>
	protected async void EndGame(GameEndReason reason, bool showMessage)
	{
		if (_gameEnded)
		{
			throw new InvalidOperationException($"Game is already ended. (Reason: {reason})");
		}
		_gameEnded = true;
		Logger.Log("Ending game for reason: " + reason);
		AllowAutoSave = false;
		OnGameEnding(reason);
		_recording?.Close();
		_recording = null;
		_splitter.Close();
		_connections.ConnectionRemoved -= OnConnectionClosed;
		GameEndReason gameEndReason = reason;
		if ((uint)(gameEndReason - 3) <= 2u)
		{
			App.Director.PopStatesUntil(Game, including: true);
			if (reason == GameEndReason.ReturnToGameSetup)
			{
				App.Director.PushState(_gameSetupScreen);
				IAppState matchResults = Game.Mode.GetMatchResultsScreen(out Action disposeMatchResults);
				_gameSetupScreen.SetMatchResults(matchResults, disposeMatchResults);
				if (matchResults != null)
				{
					App.Director.PushState(matchResults);
				}
			}
			if (showMessage)
			{
				string reasonText = Strings.GetText("Multiplayer/GameEndReason/" + reason);
				OneButtonDialog.Show(reasonText);
			}
			return;
		}
		try
		{
			_gameSetupScreen.Dispose();
		}
		catch
		{
			Logger.Log("GameEndReason: " + reason);
			throw;
		}
		using MessageData msg = MessageData.Alloc();
		_serializer.Write(msg.GetWriter(), reason);
		_connections.CloseAllConnections(msg);
		if (showMessage)
		{
			App.Director.PopStatesUntil(Game, including: false);
			string reasonText2 = Strings.GetText("Multiplayer/GameEndReason/" + reason);
			await OneButtonDialog.Show(reasonText2);
			App.Director.PopState(Game);
		}
		App.Director.PushState(LobbyScreen.CreateDefault(_gameSetupScreen.Background));
	}

	/// <summary>
	/// Called after the game has ended.
	/// </summary>
	protected virtual void OnGameEnding(GameEndReason reason)
	{
	}

	/// <summary>
	/// Called when the connection to one of the clients has closed.
	/// </summary>
	private void OnConnectionClosed(object? sender, ConnectionClosedEventArgs<RemoteConnection> e)
	{
		if (IsEnded)
		{
			throw new InvalidOperationException("OnConnectionClosed called after the game was ended.");
		}
		OnConnectionClosed(e.Cause switch
		{
			DisconnectionCause.DeliberateLocal => _isHost ? GameEndReason.Kicked : GameEndReason.Deliberate, 
			DisconnectionCause.DeliberateRemote => _serializer.Read<GameEndReason>(e.Message.Data.GetReader()), 
			DisconnectionCause.NotResponding => GameEndReason.ConnectionLost, 
			_ => throw new ArgumentOutOfRangeException(), 
		}, e.Connection.TargetID);
	}

	/// <summary>
	/// Called when a connection has been closed.
	/// </summary>
	/// <param name="reason">Why the connection was closed.</param>
	/// <param name="connectionID">The messenger ID of the connection that was closed.</param>
	protected abstract void OnConnectionClosed(GameEndReason reason, MessengerID connectionID);

	/// <summary>
	/// Called when the GameRoot has been popped off the stack.
	/// </summary>
	protected override void OnGamePopped(object? sender, EventArgs e)
	{
		base.OnGamePopped(sender, e);
		if (!_gameEnded)
		{
			EndGame(GameEndReason.Deliberate, showMessage: false);
		}
	}

	/// <summary>
	/// Should be called on both client and server when a host update is received or sent.
	/// </summary>
	protected void OnHostUpdate(HostUpdate update)
	{
		foreach (PlayerInfo player in _playerInfos.Values)
		{
			player.OnHostUpdate(update);
		}
	}

	/// <summary>
	/// Will be called when the game needs to be resynced.
	/// </summary>
	protected abstract void ResyncGame();

	/// <summary>
	/// Will be called on the client when a new game should be started from the specified GameInit object.
	/// </summary>
	protected virtual void StartNewGameClient()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the hash validator to use to validate hashes for the specified tick, phase, and bucket.
	/// Returns null if no validation should happen.
	/// </summary>
	protected IntegrityHashValidator? GetHashValidator(int tick, int inputTick, IntegrityHashPhase phase, int bucket)
	{
		BinaryReader reader;
		if (_validateHashRecording != null && _IsMatchingHash(_validateHashRecording))
		{
			MemoryStream ms = new MemoryStream(_validateHashRecordingBytes);
			reader = new BinaryReader(ms);
			return _Validate;
		}
		BinaryReader reader2;
		if (_replayFullIntegrityHashes != null && _replayFullIntegrityHashes.TryPeek(out (IntegrityHash, byte[]) fullHash) && _IsMatchingHash(fullHash.Item1))
		{
			_replayFullIntegrityHashes.Dequeue();
			MemoryStream ms2 = new MemoryStream(fullHash.Item2);
			reader2 = new BinaryReader(ms2);
			return _Validate2;
		}
		return null;
		bool _IsMatchingHash(IntegrityHash hash)
		{
			if (hash.Tick == tick && hash.InputTick == inputTick && hash.Phase == phase)
			{
				return hash.Bucket == bucket;
			}
			return false;
		}
		bool _Validate(int hash, out int expectedHash)
		{
			expectedHash = reader.ReadInt32();
			return hash == expectedHash;
		}
		bool _Validate2(int hash, out int expectedHash)
		{
			expectedHash = reader2.ReadInt32();
			return hash == expectedHash;
		}
	}

	/// <summary>
	/// Returns the local player's team.
	/// </summary>
	private int GetLocalPlayerTeam()
	{
		if (LocalPlayer.IsObserver)
		{
			return -5;
		}
		return Game.GetPlayerState(LocalPlayerID, deterministic: false).Team;
	}

	/// <summary>
	/// Shows the load game vote window to the local player and returns the vote result.
	/// </summary>
	protected async Task<bool> ShowLoadGameVoteGui(CommandID voteID, string gameName)
	{
		string desc = Strings.FormatText("Multiplayer/LoadGameVoteFmt", gameName);
		return await VoteWindow.ShowVote(Game, voteID, VoteWindow.VoteMode.Unanimous, desc, HostPlayerID) == VoteWindow.VoteResult.Passed;
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void OnPlayerLeftRpc(MessengerID playerID, PlayerLeaveCause cause)
	{
		if (IsEnded)
		{
			throw new InvalidOperationException("OnPlayerLeftRpc called after the game was ended.");
		}
		PlayerInfo player = _playerInfos[playerID];
		player.OnLeftGame();
		ChatBox.DisplaySystemMessage(MPTools.GetPlayerLeaveMessage(player.Name, cause));
		App.Audio.Play(GameApp.Rules.Menus.MultiplayerLeftSound, AudioGroups.Interface);
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void ReturnToGameSetupRpc(bool showMessage)
	{
		if (!IsEnded)
		{
			EndGame(GameEndReason.ReturnToGameSetup, showMessage);
		}
	}

	[Rpc(Accessibility = RpcAccessibility.Clients)]
	private void OnOutOfSyncRpc(RpcInfo info)
	{
		if (!_isOutOfSync)
		{
			_isOutOfSync = true;
			_recording?.Close();
			_recording = null;
			bool isOriginalClient = info.SenderID == LocalPlayerID;
			ErrorReporter.OnOutOfSync(_isHost, isOriginalClient, _curInputTick, DesyncDebuggingEnabled);
			ResyncGame();
		}
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void OnLoadGameVoteRpc(CommandID voteID, string gameName)
	{
		ShowLoadGameVoteGui(voteID, gameName);
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void OnLoadGameStartRpc()
	{
		StartNewGameClient();
	}
}
