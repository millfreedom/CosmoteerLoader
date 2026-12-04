#define STEAM
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game.DebugTools;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Application;
using Halfling.Collections;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Logging;
using Halfling.Network;
using Halfling.ObjectBits;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Scene2D.Sprites;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;
using Halfling.Windows;

namespace Cosmoteer.Game;

/// <summary>
/// Extends the SceneRoot class to contain Cosmoteer-specific game logic.
/// </summary>
internal class GameRoot : AppStateEx, IGenericSerializable, IDisposable
{
	/// <summary>
	/// When Dispose is called, calls GameRoot.UnblockMapInteraction().
	/// </summary>
	public readonly struct MapInteractionUnblocker : IDisposable
	{
		private readonly GameRoot _game;

		public MapInteractionUnblocker(GameRoot game)
		{
			if (game == null)
			{
				throw new ArgumentNullException("game");
			}
			_game = game;
		}

		public void Dispose()
		{
			_game.UnblockMapInteraction();
		}
	}

	private readonly SortedDictionary<int, PlayerState> _playerStates = new SortedDictionary<int, PlayerState>();

	private int _mapInteractBlocks;

	private bool _isSimFrozen;

	private readonly List<int> _humanPlayersIndexes = new List<int>();

	private readonly Dictionary<MessengerID, int> _humanPlayersByID = new Dictionary<MessengerID, int>();

	private readonly Dictionary<MessengerID, int> _disconnectedPlayersByID = new Dictionary<MessengerID, int>();

	private PlayerState? _cachedLocalPlayerState;

	private Time _mapTransitionStartTime = Time.MinValue;

	private readonly List<Ship> _shipsInJumpLimbo = new List<Ship>();

	private GameSaveHandler _saveHandler;

	private GameLoadHandler _loadHandler;

	private AutoSaver _autoSaver;

	private NetManager p_netManager;

	/// <summary>
	/// Gets the rules for the game.
	/// </summary>
	[Editable]
	public GameRules Rules => GameApp.Rules.Game;

	/// <summary>
	/// Gets the GameModeManager that manages mode-specific functionality for this GameRoot.
	/// </summary>
	[Editable]
	public GameModeManager Mode => field ?? SerialState.CurrentOperation?.GetCustomObject<GameModeManager>() ?? throw new NullReferenceException("GameModeManager hasn't been set yet.");

	/// <summary>
	/// Gets or sets the NetManager that manages the network communication.
	/// </summary>
	[Editable]
	public NetManager NetManager
	{
		get
		{
			return p_netManager;
		}
		[MemberNotNull("p_netManager")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			p_netManager = value;
		}
	}

	/// <summary>
	/// Gets a mapping of human player IDs to their player indexes.
	/// </summary>
	public IReadOnlyDictionary<MessengerID, int> HumanPlayersByID => _humanPlayersByID;

	/// <summary>
	/// Gets the set of human player indexes in the game.
	/// </summary>
	public IReadOnlyList<int> HumanPlayersIndexes => _humanPlayersIndexes;

	/// <summary>
	/// Gets the number of human players in the game.
	/// </summary>
	public int HumanPlayerCount => _humanPlayersByID.Count;

	/// <summary>
	/// Gets the number of unique player indexes used by human players.
	/// </summary>
	public int LogicalHumanPlayerCount => _humanPlayersIndexes.Count;

	/// <summary>
	/// Gets a modifiable dictionary mapping IDs of disconnected human players to what used to be their player indexes.
	/// </summary>
	public IReadOnlyDictionary<MessengerID, int> DisconnectedPlayersByID => _disconnectedPlayersByID;

	/// <summary>
	/// Gets the index number of the local player.
	/// </summary>
	public int LocalPlayerIndex { get; private set; }

	/// <summary>
	/// Gets the LocalPlayerState for the local player.
	/// </summary>
	[Editable]
	public PlayerState LocalPlayerState => _cachedLocalPlayerState ?? (_cachedLocalPlayerState = GetPlayerState(LocalPlayerIndex, deterministic: false));

	/// <summary>
	/// Gets the local player's current amount of money.
	/// </summary>
	public int LocalPlayerMoney => LocalPlayerState.Money;

	/// <summary>
	/// Gets the amount of money that the local player can currently spend.
	/// </summary>
	public int LocalPlayerSpendableMoney => Mode.GetSpendableMoney(LocalPlayerIndex);

	/// <summary>
	/// Gets the object that stores information needed only by the local player that doesn't need to be tied to a specific player index.
	/// </summary>
	[Editable]
	public LocalPlayerMemory LocalPlayerMemory { get; } = new LocalPlayerMemory();

	/// <summary>
	/// Gets all of the PlayerState objects for the current players in the game.
	/// </summary>
	[Editable]
	public IEnumerable<PlayerState> PlayerStates => _playerStates.Values;

	/// <summary>
	/// Gets all of the PlayerState objects for the current players in the game, but only those that have been created deterministically.
	/// </summary>
	public IEnumerable<PlayerState> DetPlayerStates => _playerStates.Values.Where((PlayerState ps) => ps.ExistsDeterministically);

	/// <summary>
	/// Contains the collection of players who have signalled that they are ready to jump.
	/// </summary>
	public HashSet<MessengerID> PlayersReadyToJump { get; } = new HashSet<MessengerID>();

	/// <summary>
	/// Gets the object containing non-gameplay data about the player's activities.
	/// </summary>
	[Editable]
	public GameStats Stats { get; } = new GameStats();

	/// <summary>
	/// Gets the GuiRoot for the HUD user interface.
	/// </summary>
	[Editable]
	public GameGui Gui { get; private set; }

	/// <summary>
	/// Gets or sets the cursor that will be displayed to the player, or null if the default cursor should be displayed.
	/// </summary>
	public Cursor? Cursor
	{
		get
		{
			return GetStateCursor();
		}
		set
		{
			SetStateCursor(value);
		}
	}

	/// <summary>
	/// Gets whether the player cannot currently interact with the galaxy map.
	/// </summary>
	public bool IsMapInteractionBlocked => _mapInteractBlocks > 0;

	/// <summary>
	/// Gets the GameScriptAccess object for this GameRoot.
	/// </summary>
	public GameScriptAccess ScriptAccess { get; private set; }

	/// <summary>
	/// Gets the simulation currently being run by this GameRoot.
	/// </summary>
	public SimRoot Sim { get; private set; }

	/// <summary>
	/// Gets the galaxy map currently being run by this GameRoot.
	/// </summary>
	public MapRoot Map { get; private set; }

	/// <summary>
	/// Gets the EventHub that can be used to send and receive general gameplay events.
	/// </summary>
	public EventHub EventHub { get; } = new EventHub();

	/// <summary>
	/// Gets the current galaxy map node with which the current simulation is associated.
	/// </summary>
	public MapNode CurrentMapNode { get; private set; }

	/// <summary>
	/// Gets or sets the current plotted destination.
	/// </summary>
	public MPValue<MapNode?> DestinationMapNode
	{
		get;
		set
		{
			if (value.Confirmed != field.Confirmed)
			{
				field.Confirmed = value.Confirmed;
				if (value.Confirmed == null)
				{
					PlayersReadyToJump.Clear();
				}
			}
			if (value.Displayed != field.Displayed)
			{
				field.Displayed = value.Displayed;
				DestinationChangedTime = App.Clock.Time;
			}
		}
	}

	/// <summary>
	/// Gets the app time at which the DestinationMapNode was last changed.
	/// </summary>
	public Time DestinationChangedTime { get; private set; }

	/// <summary>
	/// Gets the object that contains archived simulation states.
	/// </summary>
	public GameSimArchive SimArchive { get; private set; }

	/// <summary>
	/// Returns if the player is in a game.
	/// </summary>
	public static bool IsInGame => Current != null;

	/// <summary>
	/// Returns if the player is in a game.
	/// </summary>
	public static GameRoot? Current => App.Director.States.OfType<GameRoot>().FirstOrDefault();

	/// <summary>
	/// Gets or sets whether the galaxy map should be shown.
	/// </summary>
	public bool ShowMap
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				Time timeRemaining = Mathx.Max(_mapTransitionStartTime + Rules.MapTransitionDuration - App.Clock.Time, 0.0);
				_mapTransitionStartTime = App.Clock.Time - timeRemaining;
				if (ShowMap)
				{
					Gui.ShipGui.CloseOpenToolboxes();
					Gui.StateSelectionManager.ClearSelected();
					MapShown?.Invoke(this, EventArgs.Empty);
				}
				else
				{
					Map.ViewController.ClearFocus();
					MapHidden?.Invoke(this, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Flags whether the save had happened already.  Used in Ironman mode to prevent double saving.
	/// </summary>
	public bool HasSavedOnExiting { get; set; }

	/// <summary>
	/// Gets a number between 0 and 1 (inclusive) indicating whether we are showing the simulation
	/// or the galaxy map, or somewhere in between if we are transition between them.
	/// </summary>
	public float MapDisplayFactor
	{
		get
		{
			float baseFactor = Mathx.InverseLerp(_mapTransitionStartTime, _mapTransitionStartTime + Rules.MapTransitionDuration, App.Clock.Time);
			if (!ShowMap)
			{
				baseFactor = 1f - baseFactor;
			}
			return Mathx.EaseInOut(0f, 1f, baseFactor);
		}
	}

	/// <summary>
	/// Gets whether an FTL jump is currently being performed.
	/// </summary>
	public bool IsDoingNodeJump { get; private set; }

	/// <summary>
	/// Gets a list of all the player ships currently transitioning to a new sim during an FTL jump.
	/// </summary>
	public IReadOnlyList<Ship> ShipsInJumpLimbo => _shipsInJumpLimbo;

	/// <summary>
	/// Gets a ThreadedTaskQueue on which game-specific tasks can be run.
	/// </summary>
	public ThreadedTaskQueue SingleThreadTaskQueue { get; private set; }

	/// <summary>
	/// Gets the GameDebugTools for this GameRoot. May be null.
	/// </summary>
	public GameDebugTools? DebugTools { get; private set; }

	/// <summary>
	/// Gets whether the player should be allowed to start a new game from the game menu.
	/// </summary>
	public bool AllowNewGame
	{
		get
		{
			if (Mode.AllowNewGame && NetManager.AllowNewGame)
			{
				return AllowEndGame;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether the player should be allowed to load a saved game from the game menu.
	/// </summary>
	public bool AllowLoadGame
	{
		get
		{
			if (Mode.AllowLoadGame && NetManager.AllowLoadGame)
			{
				return AllowEndGame;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether the player should be allowed to save from the game menu
	/// </summary>
	public bool AllowSaveGame
	{
		get
		{
			if (Mode.AllowSaveGame && (!Mode.IsIronmanModeEnabled || NetManager.IsHost))
			{
				if (!NetManager.AlwaysUpdate)
				{
					return !IsGameSavingBlocked;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether the player should be allowed to do a quick load
	/// </summary>
	public bool AllowQuickLoad
	{
		get
		{
			if (Mode.AllowQuickLoad)
			{
				return AllowLoadGame;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether the player is allowed to end the current game.
	/// </summary>
	public bool AllowEndGame => !IsDoingNodeJump;

	/// <summary>
	/// Gets or sets the savable configuration for the camera helper.
	/// </summary>
	public CameraHelper.ConfigState? CameraHelperConfig { get; set; }

	/// <summary>
	/// Gets or sets the savable configuration for the benchmark helper.
	/// </summary>
	public BenchmarkHelper.ConfigState? BenchmarkHelperConfig { get; set; }

	/// <inheritdoc cref="P:Cosmoteer.Game.GameSaveHandler.IsGameSavingBlocked" />
	public bool IsGameSavingBlocked => _saveHandler.IsGameSavingBlocked;

	/// <inheritdoc cref="P:Cosmoteer.Game.GameSaveHandler.LastSaveFile" />
	public AbsolutePath? LastSaveFile => _saveHandler.LastSaveFile;

	/// <summary>
	/// Invoked soon after this GameRoot is being pushed onto the state stack, sometime before the next input, update, or draw operation.
	/// </summary>
	public event EventHandler<EventArgs>? PushingDelayed;

	/// <summary>
	/// Invoked soon after this GameRoot is being popped off the state stack, sometime before the next input, update, or draw operation.
	/// </summary>
	public event EventHandler<EventArgs>? PoppingDelayed;

	/// <summary>
	/// Invoked immediately when this GameRoot is pushed onto the state stack.
	/// </summary>
	public event EventHandler<EventArgs>? Pushing;

	/// <summary>
	/// Invoked immediately when this GameRoot is popped off of the state stack.
	/// </summary>
	public event EventHandler<EventArgs>? Popping;

	/// <summary>
	/// Invoked soon after this GameRoot is becoming the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	public event EventHandler<EventArgs>? ActivatingDelayed;

	/// <summary>
	/// Invoked soon after, this GameRoot is becoming no longer the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	public event EventHandler<EventArgs>? DeactivatingDelayed;

	/// <summary>
	/// Invoked right before the game simulation is changed.
	/// </summary>
	public event EventHandler<EventArgs>? SwitchingSimulation;

	/// <summary>
	/// Invoked right after the game simulation is changed.
	/// </summary>
	public event EventHandler<EventArgs>? SwitchedSimulation;

	/// <summary>
	/// Invoked when the map has been show.
	/// </summary>
	public event EventHandler<EventArgs>? MapShown;

	/// <summary>
	/// Invoked when the map has been hidden.
	/// </summary>
	public event EventHandler<EventArgs>? MapHidden;

	/// <summary>
	/// Performs common initialization tasks that should happen at the beginning of GameRoot initialization.
	/// </summary>
	[MemberNotNull("SingleThreadTaskQueue")]
	[MemberNotNull("p_netManager")]
	[MemberNotNull("_autoSaver")]
	[MemberNotNull("_saveHandler")]
	[MemberNotNull("_loadHandler")]
	[MemberNotNull("SimArchive")]
	[MemberNotNull("ScriptAccess")]
	[MemberNotNull("Gui")]
	private void StartInit(NetManagerFactory netManager)
	{
		if (netManager == null)
		{
			throw new ArgumentNullException("netManager");
		}
		SingleThreadTaskQueue = new ThreadedTaskQueue(1);
		NetManager = netManager(this);
		AbsolutePath sourceFile = null;
		SerialState? currentOperation = SerialState.CurrentOperation;
		if (currentOperation != null && currentOperation.TryGetCustomObject("SourceFile", out object sourceFileObj))
		{
			sourceFile = (AbsolutePath)sourceFileObj;
		}
		_saveHandler = new GameSaveHandler(this, sourceFile);
		_loadHandler = new GameLoadHandler(this);
		_autoSaver = new AutoSaver(this, _saveHandler);
		SimArchive = new GameSimArchive(this);
		ScriptAccess = new GameScriptAccess(this);
		Gui = new GameGui(this);
		if (GameApp.IsDeveloperMode)
		{
			DebugTools = new GameDebugTools(this);
		}
	}

	/// <summary>
	/// Creates a new GameRoot using the specified GameModeManager.
	/// </summary>
	/// <param name="gameMode">The factory that creates the GameModeManager that controls mode-specific game logic.</param>
	public GameRoot(GameModeFactory gameMode, NetManagerFactory netManager)
	{
		StartInit(netManager);
		Mode = gameMode(this);
		SwitchGalaxyMap(Mode.InitGalaxyMap(out MapNode initNode), initNode, disposeCurrent: false);
		SwitchSimulation(Mode.CreateSimRootForNode(CurrentMapNode), disposeCurrent: false);
		Mode.FinishInitNewGame();
		FinishInit(loaded: false);
	}

	/// <summary>
	/// Reads a new GameRoot from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected GameRoot(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		StartInit(SerialState.CurrentOperation.GetCustomObject<NetManagerFactory>());
		using (SerialState state = SerialState.BeginOperation())
		{
			state.SetCustomObject(this);
			if (reader.TryReadContentFromPath("PlayerStates", _playerStates))
			{
				foreach (PlayerState ps in _playerStates.Values)
				{
					ps.ExistsDeterministically = true;
				}
			}
			if (reader.TryGetReaderForPath("LocalPlayerMemory", out GenericSerialReader localPlayerMemoryReader))
			{
				LocalPlayerMemory.ReadFrom(localPlayerMemoryReader);
				Gui.PlayerResourcesDisplay.PinedResources.AddRange(LocalPlayerMemory.PinedResources);
			}
			Stats.ReadFrom(reader.GetReaderForPath("Stats"));
			Mode = reader.ReadFromPath<GameModeManager>("GameMode");
			if (reader.TryReadFromPath<MapRoot>("Map", out var map))
			{
				if (!reader.TryReadFromPath<MapNode>("CurrentMapNode", out var curNode))
				{
					curNode = map.Nodes.GetNodeClosestTo(Vector2.Zero) ?? throw new DeserializeException("Map contains no nodes.");
				}
				SwitchGalaxyMap(map, curNode, disposeCurrent: false);
				if (reader.TryReadFromPath<MapNode>("DestinationMapNode", out var destMapNode))
				{
					DestinationMapNode = new MPValue<MapNode>(destMapNode);
				}
				else
				{
					DestinationMapNode = new MPValue<MapNode>(null);
				}
			}
			else
			{
				SwitchGalaxyMap(Mode.InitGalaxyMap(out MapNode initNode), initNode, disposeCurrent: false);
			}
			state.SetCustomObject(CurrentMapNode);
			SwitchSimulation(reader.ReadFromPath<SimRoot>("Sim"), disposeCurrent: false);
			if (reader.TryGetReaderForPath("SimArchive", out GenericSerialReader simArchiveReader))
			{
				SimArchive.ReadFrom(simArchiveReader);
			}
			CameraHelperConfig = reader.ReadOptionalFromPath<CameraHelper.ConfigState>("CameraHelperConfig", null);
			BenchmarkHelperConfig = reader.ReadOptionalFromPath<BenchmarkHelper.ConfigState>("BenchmarkHelperConfig", null);
		}
		FinishInit(loaded: true);
	}

	/// <summary>
	/// Performs common initialization tasks that should happen at the end of GameRoot initialization.
	/// </summary>
	private void FinishInit(bool loaded)
	{
		NetManager.OnGameCreated(null);
		Mode.OnGameStarting(loaded);
	}

	/// <summary>
	/// Releases all the unmanaged resources allocated by this GameRoot.
	/// </summary>
	public void Dispose()
	{
		Sim.Dispose();
		Map.Dispose();
		Mode.Dispose();
		Gui.Dispose();
		SingleThreadTaskQueue.Dispose(wait: true);
	}

	/// <summary>
	/// Generates the integrity hash for the entire game state.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		NetManager.LastIntegrityHash.GetIntegrityHash(iHash);
		CurrentMapNode.UniqueID.GetIntegrityHash(iHash);
		(DestinationMapNode.Confirmed?.UniqueID ?? default(ObjectID)).GetIntegrityHash(iHash);
		Sim.GetIntegrityHash(iHash);
		Map.GetIntegrityHash(iHash);
		Mode.GetIntegrityHash(iHash);
		Enumerable.Count(_playerStates, (KeyValuePair<int, PlayerState> keyValuePair2) => keyValuePair2.Value.ExistsDeterministically && keyValuePair2.Value.Team != -5).GetIntegrityHash(iHash);
		foreach (var (player, ps) in _playerStates)
		{
			if (ps.ExistsDeterministically && ps.Team != -5)
			{
				player.GetIntegrityHash(iHash);
				ps.GetIntegrityHash(iHash);
			}
		}
	}

	/// <summary>
	/// Sets the simulation's main thread to the specified thread.
	/// </summary>
	public void SetMainThread(Thread thread)
	{
		if (thread == null)
		{
			throw new ArgumentNullException("thread");
		}
		Sim.SceneThread = thread;
		Sim.PhysicsWorld.PhysicsThread = thread;
		Map.SceneThread = thread;
	}

	/// <summary>
	/// Switches from the current simulation to the specified simulation.
	/// </summary>
	/// <param name="disposeCurrent">True if the current simulation should be disposed.</param>
	[MemberNotNull("Sim")]
	public void SwitchSimulation(SimRoot newSim, bool disposeCurrent)
	{
		if (newSim == null)
		{
			throw new ArgumentNullException("newSim");
		}
		if (newSim.Game != this)
		{
			throw new ArgumentException("The specified SimRoot was not created for this GameRoot.", "newSim");
		}
		newSim.SceneThread = Thread.CurrentThread;
		newSim.PhysicsWorld.PhysicsThread = Thread.CurrentThread;
		SwitchingSimulation?.Invoke(this, EventArgs.Empty);
		if (Sim != null)
		{
			Mode.OnSwitchingSimulation(Sim);
			Sim.DefaultAudioGroup.Volume = 0f;
			if (disposeCurrent)
			{
				Sim.Dispose();
			}
		}
		Sim = newSim;
		CurrentMapNode = newSim.MapNode;
		foreach (Ship ship in newSim.Ships)
		{
			GetPlayerState(ship.Metadata.PlayerIndex, deterministic: true);
		}
		Mode.OnSwitchedSimulation();
		SwitchedSimulation?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Switches the current galaxy map to the specified galaxy map.
	/// </summary>
	[MemberNotNull(new string[] { "Map", "CurrentMapNode" })]
	public void SwitchGalaxyMap(MapRoot newMap, MapNode newCurrentNode, bool disposeCurrent)
	{
		if (newMap == null)
		{
			throw new ArgumentNullException("newMap");
		}
		if (newMap.Game != this)
		{
			throw new ArgumentException("The specified galaxy map was not created for this GameRoot.", "newMap");
		}
		if (Map != null && disposeCurrent)
		{
			Map.Dispose();
		}
		Map = newMap;
		CurrentMapNode = newCurrentNode;
	}

	/// <summary>
	/// Jumps all of the human players' ships from the current node to the destination node.
	/// </summary>
	public async void DoHumanPlayersFtlJump()
	{
		if (DestinationMapNode.Confirmed == null)
		{
			throw new InvalidOperationException("Cannot do warp when no destination is set.");
		}
		if (IsDoingNodeJump)
		{
			throw new InvalidOperationException("Already doing an FTL jump.");
		}
		if (GameApp.IsDemo)
		{
			throw new InvalidOperationException("FTL gate-jumps are not permitted in the demo.");
		}
		if (_saveHandler.IsGameSavingBlocked)
		{
			return;
		}
		List<Ship> shipsToJump = new List<Ship>(Sim.Ships.HumanPlayerSignificantShips.Where((Ship s) => s.Ftl.IsReadyToJump));
		using TempDictionary<Ship, int> fuelCosts = TempDictionary<Ship, int>.Alloc();
		Map.GetTotalFtlJumpFuelCost(shipsToJump, DestinationMapNode.Confirmed, out var canAfford, out var _, fuelCosts);
		if (!canAfford)
		{
			return;
		}
		Logger.Log("Starting human players FTL jump...");
		if (Settings.FtlAutoSave)
		{
			IsDoingNodeJump = true;
			if (Mode.AllowSaveGame)
			{
				await _autoSaver.AutoSave();
			}
			IsDoingNodeJump = false;
		}
		await NetManager.UntilSignalled(MPSignals.JumpingReadyToJump);
		foreach (var (ship2, fuelCost) in fuelCosts)
		{
			ship2.Ftl.SubtractFuel(fuelCost);
		}
		await JumpToNode(DestinationMapNode.Confirmed, doFtlAnimation: true, shipsToJump);
		await NetManager.UntilSignalled(MPSignals.JumpingClearDestination);
		DestinationMapNode = new MPValue<MapNode>(null);
		Stats.NumFtlJumps++;
	}

	/// <summary>
	/// Jumps all of the local player's ships from the current node to the destination node.
	/// </summary>
	public async Task JumpToNode(MapNode node, bool doFtlAnimation, List<Ship>? shipsToJump = null)
	{
		if (IsDoingNodeJump)
		{
			throw new InvalidOperationException("Already doing an FTL jump.");
		}
		bool isChangingNode = node != CurrentMapNode;
		if (isChangingNode && _saveHandler.IsGameSavingBlocked)
		{
			throw new InvalidOperationException("Cannot switch to a different node while game saving is blocked.");
		}
		if (isChangingNode && !doFtlAnimation)
		{
			DestinationMapNode = new MPValue<MapNode>(null);
		}
		if (node != CurrentMapNode)
		{
			foreach (Ship ship in Sim.Ships.LocalPlayerShips)
			{
				ShipsCard.SummonCrew(ship, playSound: false);
			}
		}
		Gui.ShipGui.CloseOpenToolboxes();
		MapNode firstNodeInPath = (doFtlAnimation ? Map.Nodes.GetFirstNodeInPathTo(node, requireJumpable: true) : null);
		MapNode lastNodeInPath = (doFtlAnimation ? Map.Nodes.GetLastNodeInPathTo(node, requireJumpable: true) : null);
		Direction jumpOutDir = (doFtlAnimation ? CurrentMapNode.Location.DirectionTo(firstNodeInPath.Location) : default(Direction));
		Direction jumpInDir = (doFtlAnimation ? lastNodeInPath.Location.DirectionTo(node.Location) : default(Direction));
		IsDoingNodeJump = true;
		Logger.Log("Making FTL jump...");
		using (_saveHandler.BlockGameSaving())
		{
			using (BlockMapInteraction())
			{
				if (shipsToJump != null)
				{
					foreach (Ship ship2 in shipsToJump)
					{
						ship2.OnBeforeFtlJump();
						Sim.PlayerInput.DeselectShip(ship2);
					}
					Ship gateShip = ((firstNodeInPath == null) ? null : FtlGate.GetGateForDestination(Sim, firstNodeInPath)?.PhysicalShip);
					List<Task> jumpOutTasks = new List<Task>();
					foreach (Ship ship3 in shipsToJump)
					{
						jumpOutTasks.Add(ship3.Renderer.AnimateFtlJumpOut(jumpOutDir, gateShip));
					}
					await Task.WhenAll(jumpOutTasks);
					Sim.Camera.ViewController.ClearFocus(clearFramesOfReferenceAndRotation: true);
					await NetManager.UntilSignalled(MPSignals.JumpingRemoveShips);
					Vector2 gateLoc = gateShip?.DetWorldCenter ?? Vector2.Zero;
					int i = 0;
					while (i < shipsToJump.Count)
					{
						Ship ship4 = shipsToJump[i];
						if (ship4.ExistsInSim(Sim))
						{
							ship4.Commands.Clear();
							Sim.PlayerInput.DeselectShip(ship4);
							Sim.Ships.Remove(ship4, dispose: false, handleLostShip: false);
							_shipsInJumpLimbo.Add(ship4);
							ship4.WorldCenter = (ship4.DetWorldCenter - gateLoc).RotateAroundOrigin(0f - (float)jumpOutDir);
							i++;
						}
						else
						{
							shipsToJump.RemoveAt(i);
						}
					}
				}
				if (!ShowMap)
				{
					if (doFtlAnimation)
					{
						Map.ViewController.FRTargetZoomScale = 1f;
						Map.ViewController.FRZoomScale = 1f;
					}
					Map.Camera.Node.Location = CurrentMapNode.Location;
					ShowMap = true;
					while (MapDisplayFactor < 1f)
					{
						await UntilAfterDraw();
					}
				}
				Task task = _GoToNodeTask(shipsToJump);
				if (doFtlAnimation)
				{
					using TempList<MapNode> path = TempList<MapNode>.Alloc();
					Map.Nodes.FindPathBetween(CurrentMapNode, node, path, requireJumpable: true);
					SceneNode n = new SceneNode
					{
						Location = CurrentMapNode.Location
					};
					SceneSpriteRenderer s = new SceneSpriteRenderer(Map.Rules.FtlShip);
					s.RenderBucket = int.MaxValue;
					n.Components.Add(s);
					n.Parent = Map;
					if (n.Location == path[0].Location)
					{
						path.RemoveAt(0);
					}
					while (path.Count > 0)
					{
						n.Location = n.Location.TranslateToward(path[0].Location, Map.Rules.FtlShipSpeed * (float)App.Clock.DeltaTime);
						if (n.Location != path[0].Location)
						{
							n.Rotation = n.Location.DirectionTo(path[0].Location);
						}
						Map.Camera.Node.Location = n.Location;
						if (n.Location == path[0].Location)
						{
							path.RemoveAt(0);
						}
						await UntilAfterDraw();
					}
					Gui.MapLoadingLbl.SelfActive = true;
					while (!task.IsCompleted)
					{
						await UntilAfterDraw();
					}
					Gui.MapLoadingLbl.SelfActive = false;
					n.Parent = null;
				}
				else
				{
					while (Map.Camera.Node.Location != node.Location)
					{
						float dist = Map.Camera.Node.Location.DistanceTo(node.Location);
						float speed = Mathx.Max(1f, dist) * Map.Rules.TargetNodeFocusSpeed;
						Map.Camera.Node.Location = Map.Camera.Node.Location.TranslateToward(node.Location, speed * (float)App.Clock.DeltaTime);
						await UntilAfterDraw();
					}
					Gui.MapLoadingLbl.SelfActive = true;
					while (!task.IsCompleted)
					{
						await UntilAfterDraw();
					}
					Gui.MapLoadingLbl.SelfActive = false;
				}
				Exception ex = task.Exception;
				if (ex != null)
				{
					throw ex;
				}
			}
		}
		if (isChangingNode)
		{
			PlayersReadyToJump.Clear();
		}
		if (shipsToJump != null)
		{
			Rect? bounds = null;
			foreach (Ship ship5 in shipsToJump.Where((Ship ship6) => ship6.IsLocalPlayerShip))
			{
				Rect r = ship5.GetWorldBoundingCircle(1f).BoundingRect;
				bounds = (bounds.HasValue ? new Rect?(Rect.BoundRects(bounds.Value, in r)) : new Rect?(r));
			}
			if (bounds.HasValue)
			{
				Sim.Camera.Location = bounds.Value.Center;
			}
			shipsToJump.RemoveAll((Ship ship6) => ship6.Sim != Sim);
		}
		ShowMap = false;
		while (MapDisplayFactor > 0f)
		{
			await UntilAfterDraw();
		}
		Map.Nodes.OverridePathFromNode = null;
		if (shipsToJump != null)
		{
			_AnimateFtlJumpIn();
		}
		if (isChangingNode && node.Name.Length > 0)
		{
			Gui.ShowAreaName(node.Name);
		}
		Logger.Log("Finished FTL jump.");
		IsDoingNodeJump = false;
		async void _AnimateFtlJumpIn()
		{
			Ship gateShip2 = ((lastNodeInPath == null) ? null : FtlGate.GetGateForDestination(Sim, lastNodeInPath)?.PhysicalShip);
			List<Task> jumpInTasks = new List<Task>();
			foreach (Ship ship6 in shipsToJump)
			{
				if (ship6.ExistsInSim(Sim))
				{
					jumpInTasks.Add(ship6.Renderer.AnimateFtlJumpIn(jumpInDir, gateShip2));
				}
			}
			await Task.WhenAll(jumpInTasks);
			shipsToJump.RemoveAll((Ship ship8) => ship8.Sim != Sim);
			foreach (Ship ship7 in shipsToJump.Where((Ship ship8) => ship8.IsLocalPlayerShip))
			{
				Sim.PlayerInput.SelectShip(ship7);
			}
		}
		async Task _GoToNodeTask(List<Ship>? shipsToJumpIn)
		{
			if (node != CurrentMapNode)
			{
				if (GameApp.IsDemo)
				{
					throw new InvalidOperationException("FTL gate-jumps are not permitted in the demo.");
				}
				while (_saveHandler.GameSaveBlocks > 1)
				{
					await UntilAfterFixedUpdate();
				}
				await NetManager.UntilSignalled(MPSignals.JumpingFreezeSim);
				_isSimFrozen = true;
				SimRoot newSim = null;
				await Task.Run(() =>
				{
					SimArchive.SaveSim(CurrentMapNode, Sim);
					if (!_TryLoadSim(out newSim))
					{
						newSim = Mode.CreateSimRootForNode(node);
					}
					if (shipsToJumpIn != null)
					{
						Dictionary<Ship, Vector2> dictionary = new Dictionary<Ship, Vector2>();
						MetaFtlGate? metaFtlGate = ((lastNodeInPath != null) ? FtlGate.GetGateForDestination(newSim, lastNodeInPath) : ((MetaFtlGate?)null));
						using (newSim.Stasis.ForceSpawnsNear(metaFtlGate?.DetWorldCenter ?? newSim.Mode.GetNoGateFtlJumpInLocation()))
						{
							newSim.GetFtlJumpInLocations(shipsToJumpIn, metaFtlGate, jumpInDir, dictionary);
						}
						using (SerialState.BeginOperation())
						{
							foreach (Ship current in shipsToJumpIn)
							{
								current.WorldRotation = jumpInDir - (float)current.FlightDirection;
								current.WorldCenter = dictionary[current];
								current.Physics.PhysicsWrapper.LinearVelocity = Vector2.Zero;
								current.Physics.PhysicsWrapper.AngularVelocity = 0f;
								current.Thrusters.ZeroActivationLevels();
								current.Commands.Clear();
								newSim.Ships.Add(current);
								_shipsInJumpLimbo.Remove(current);
							}
						}
					}
				});
				await NetManager.UntilSignalled(MPSignals.JumpingSwitchSim);
				Map.Nodes.OverridePathFromNode = CurrentMapNode;
				float oldCamScale = Sim.Camera.WorldUniformScale;
				SwitchSimulation(newSim, disposeCurrent: true);
				GC.Collect();
				newSim.Camera.WorldUniformScale = oldCamScale;
				_isSimFrozen = false;
			}
		}
		bool _TryLoadSim([MaybeNullWhen(false)] out SimRoot loadedSim)
		{
			if (!SimArchive.ContainsSim(node))
			{
				loadedSim = null;
				return false;
			}
			try
			{
				loadedSim = SimArchive.LoadSim(node, deleteSaved: true);
				return true;
			}
			catch (Exception ex2)
			{
				Logger.LogError("Exception loading from sim archive: " + ex2);
				OneButtonDialog.Show(Strings.GetText("GalaxyMap/LoadingError"));
				loadedSim = null;
				return false;
			}
		}
	}

	/// <summary>
	/// Sets the player index for the specified observer.
	/// </summary>
	public void SetObserverPlayerIndex(MessengerID playerID, int playerIndex)
	{
		if (playerID == NetManager.LocalPlayerID)
		{
			LocalPlayerIndex = playerIndex;
			_cachedLocalPlayerState = null;
		}
	}

	/// <summary>
	/// Sets the player index for  the specified player.
	/// </summary>
	public void SetHumanPlayerIndex(MessengerID playerID, int playerIndex)
	{
		int insertIndex = _humanPlayersIndexes.BinarySearch(playerIndex);
		if (insertIndex < 0)
		{
			_humanPlayersIndexes.Insert(~insertIndex, playerIndex);
		}
		_humanPlayersByID[playerID] = playerIndex;
		if (playerID == NetManager.LocalPlayerID)
		{
			LocalPlayerIndex = playerIndex;
			_cachedLocalPlayerState = null;
		}
	}

	/// <summary>
	/// Removes the specified human player index from the table and optionally sets the player as disconnected.
	/// </summary>
	public void RemoveHumanPlayerIndex(MessengerID playerID, bool disconnected)
	{
		bool removed = _humanPlayersByID.Remove(playerID, out var playerIndex);
		if (!_humanPlayersByID.ContainsValue(playerIndex))
		{
			removed = _humanPlayersIndexes.Remove(playerIndex);
		}
		if (disconnected)
		{
			_disconnectedPlayersByID[playerID] = playerIndex;
		}
	}

	/// <summary>
	/// Returns the player index of the specified player.
	/// This will still work even if the specified player is disconnected.
	/// </summary>
	public int GetHumanPlayerIndex(MessengerID playerID, bool allowUnknown = false)
	{
		if (_humanPlayersByID.TryGetValue(playerID, out var index))
		{
			return index;
		}
		if (_disconnectedPlayersByID.TryGetValue(playerID, out index))
		{
			return index;
		}
		if (allowUnknown)
		{
			return -5;
		}
		throw new KeyNotFoundException($"No player index matching player ID {playerID}.");
	}

	/// <summary>
	/// Attempts to output the player index for the specified player.
	/// This will still work even if the specified player is disconnected.
	/// </summary>
	public bool TryGetHumanPlayerIndex(MessengerID playerID, out int index)
	{
		if (!_humanPlayersByID.TryGetValue(playerID, out index))
		{
			return _disconnectedPlayersByID.TryGetValue(playerID, out index);
		}
		return true;
	}

	/// <summary>
	/// Returns the PlayerState object matching the specified index.
	/// </summary>
	public PlayerState GetPlayerState(int playerIndex, bool deterministic)
	{
		if (!_playerStates.TryGetValue(playerIndex, out PlayerState state))
		{
			_playerStates.Add(playerIndex, state = new PlayerState(this, playerIndex));
		}
		if (deterministic)
		{
			state.ExistsDeterministically = true;
		}
		return state;
	}

	/// <summary>
	/// Return the PlayerState object for the specified human player ID.
	/// This may be shared with other human players if they use the same player index.
	/// </summary>
	public PlayerState GetPlayerState(MessengerID playerID, bool deterministic)
	{
		return GetPlayerState(GetHumanPlayerIndex(playerID), deterministic);
	}

	/// <summary>
	/// Attempts to output the PlayerState object for the specified human player ID.
	/// This may be shared with other human players if they use the same player index.
	/// </summary>
	public bool TryGetPlayerState(MessengerID playerID, [MaybeNullWhen(false)] out PlayerState playerState, bool deterministic)
	{
		if (TryGetHumanPlayerIndex(playerID, out var playerIndex))
		{
			playerState = GetPlayerState(playerIndex, deterministic);
			return true;
		}
		playerState = null;
		return false;
	}

	/// <summary>
	/// Fills the specified list with all of the human PlayerState objects.
	/// </summary>
	public void GetHumanPlayerStates(List<PlayerState> states, bool deterministic)
	{
		if (states == null)
		{
			throw new ArgumentNullException("states");
		}
		foreach (int index in _humanPlayersIndexes)
		{
			states.Add(GetPlayerState(index, deterministic));
		}
	}

	/// <summary>
	/// Writes the current state of the game to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? pt, MemberInfo? member)
	{
		writer.WriteToPath("PlayerStates", _playerStates);
		LocalPlayerMemory.WriteTo(writer.GetWriterForPath("LocalPlayerMemory"));
		Stats.WriteTo(writer.GetWriterForPath("Stats"));
		writer.WriteToPath("GameMode", Mode, typeof(GameModeManager));
		writer.WriteToPath("Sim", Sim, typeof(SimRoot));
		writer.WriteToPath("Map", Map, typeof(MapRoot));
		writer.WriteToPath("CurrentMapNode", CurrentMapNode);
		writer.WriteToPath("DestinationMapNode", DestinationMapNode.Confirmed, typeof(MapNode));
		SimArchive.WriteTo(writer.GetWriterForPath("SimArchive"));
		if (CameraHelperConfig != null)
		{
			writer.WriteToPath("CameraHelperConfig", CameraHelperConfig);
		}
		if (BenchmarkHelperConfig != null)
		{
			writer.WriteToPath("BenchmarkHelperConfig", BenchmarkHelperConfig);
		}
	}

	/// <summary>
	/// Prompts the user to save the game.
	/// </summary>
	public async void PromptToSave()
	{
		if (Mode.IsIronmanModeEnabled)
		{
			await TrySaveIfIronmanAsync(exitingGame: false);
		}
		else
		{
			string filename = await LoadSaveGameDialog.Show(LoadSaveGameDialogMode.Save);
			if (filename == null)
			{
				return;
			}
			while (_saveHandler.IsGameSavingBlocked)
			{
				await UntilAfterInput();
			}
			await _saveHandler.TrySaveAsAsync(filename, showSavingDialog: true, showErrorDialog: true);
		}
		App.Clock.ResetThisFrameElapsedTime();
	}

	/// <summary>
	/// Prompts the user to load the game.
	/// </summary>
	public async void PromptToLoad()
	{
		string filename = await LoadSaveGameDialog.Show(LoadSaveGameDialogMode.Load, !NetManager.IsMultiplayer);
		if (filename != null && await TrySaveIfIronmanAsync(exitingGame: true))
		{
			NetManager.LoadGame(filename);
		}
	}

	/// <summary>
	/// Prompts the user to start a new game.
	/// </summary>
	public void PromptNewGame()
	{
		NewGameDialog ngd = new NewGameDialog(showFakeBackground: true);
		ngd.StartingNewGame += delegate
		{
			App.Director.PopState(this);
		};
		App.Director.PushState(ngd);
	}

	/// <summary>
	/// Returns the text that tells the player how long it has been since they last saved.
	/// </summary>
	public string GetLastSaveText()
	{
		if (_saveHandler.LastSaveFile != null && File.Exists(_saveHandler.LastSaveFile))
		{
			string type;
			if (_saveHandler.LastSaveFile.IsSubPathOf(Paths.AutoSavesFolder))
			{
				type = Strings.GetText("LoadSaveGame/AutoSave");
			}
			else
			{
				type = ((!_saveHandler.LastSaveFile.IsSubPathOf(Paths.QuickSavesFolder)) ? Strings.GetText("LoadSaveGame/ManualSave") : Strings.GetText("LoadSaveGame/QuickSave"));
			}
			Time elapsed = App.Clock.Time - _saveHandler.LastSaveTime;
			if (elapsed.Minutes >= 1.0)
			{
				return Strings.FormatText("GameMenu/LastSaveMinutesFmt", (int)elapsed.Minutes, type);
			}
			return Strings.FormatText("GameMenu/LastSaveSecondsFmt", (int)elapsed.Seconds, type);
		}
		return Strings.GetText("GameMenu/LastSaveNever");
	}

	/// <summary>
	/// Prevents the player from interacting with the galaxy map until a corresponding UnblockMapInteraction call is made.
	/// </summary>
	public MapInteractionUnblocker BlockMapInteraction()
	{
		if (_mapInteractBlocks == 0)
		{
			Gui.ToggleMapButton.SelfInputActive = false;
			Map.ViewController.SelfActive = false;
		}
		_mapInteractBlocks++;
		return new MapInteractionUnblocker(this);
	}

	/// <summary>
	/// Undoes a previous BlockMapInteraction() call.
	/// Allows map interaction again once all BlockMapInteraction() calls are matched with UnblockMapInteraction() calls.
	/// </summary>
	public void UnblockMapInteraction()
	{
		if (_mapInteractBlocks == 0)
		{
			throw new InvalidOperationException("Too many calls to UnblockMapInteraction.");
		}
		_mapInteractBlocks--;
		if (_mapInteractBlocks == 0)
		{
			Gui.ToggleMapButton.SelfInputActive = true;
			Map.ViewController.SelfActive = true;
		}
	}

	/// <summary>
	/// Should be called when a multiplayer game is resynced to copy any local data from the old GameRoot as needed.
	/// </summary>
	public void OnResyncedFrom(GameRoot fromGame)
	{
		if (fromGame == null)
		{
			throw new ArgumentNullException("fromGame");
		}
		Sim.OnResyncedFrom(fromGame.Sim);
	}

	/// <summary>
	/// Returns a TextureData object containing a screenshot of the current game.
	/// </summary>
	public TextureData CaptureScreenShot()
	{
		TextureData ret = null;
		App.Director.ExecuteOnMainThread(() =>
		{
			using (App.Graphics.BeginDraw())
			{
				using (App.Graphics.PushViewport(null))
				{
					using RenderTarget renderTarget = App.Graphics.CreateFullViewportRenderTarget(1f, depthStencil: true);
					using (App.Graphics.PushRenderTarget(renderTarget))
					{
						Draw(null);
						ret = renderTarget.ToData();
					}
				}
			}
		});
		while (ret == null)
		{
			Thread.Sleep(0);
		}
		return ret;
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameRoot.CaptureScreenShot" />
	public TextureData CaptureScreenShot(IntVector2 maxSize, float targetAspect)
	{
		TextureData ret = CaptureScreenShot();
		float aspect = (float)ret.PixelSize.X / (float)ret.PixelSize.Y;
		IntVector2 newSize = ((!(aspect >= targetAspect)) ? new IntVector2((int)((float)maxSize.Y * aspect), maxSize.Y) : new IntVector2(maxSize.X, (int)((float)maxSize.X / aspect)));
		ret.Resize(newSize, ResizeMode.Stretch);
		return ret;
	}

	public int GetTeamFromPlayerIndex(int playerIndex)
	{
		return GetPlayerState(playerIndex, deterministic: false).Team;
	}

	/// <summary>
	/// Returns the game name given the specified filename.
	/// </summary>
	public static string GetNameFromFilename(string filename)
	{
		filename = Path.GetFileName(filename);
		if (filename.EndsWith(".savedgame", StringComparison.OrdinalIgnoreCase))
		{
			return filename.Substring(0, filename.Length - ".savedgame".Length);
		}
		return filename;
	}

	/// <summary>
	/// Returns the additional debug text to be printed by the Director, or null to print no additional debug text.
	/// </summary>
	/// <param name="getParentDebugText">Invoke this delegate to call the parent state's GetDebugText method.</param>
	protected override string GetDebugText(Func<string?> getParentDebugText)
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			sb.AppendLine("Tick: " + Sim.Tick);
			sb.Append(NetManager.GetDebugText());
			return sb.ToString();
		}
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameSaveHandler.GetLastSavedGame" />
	public static string? GetLastSavedGame()
	{
		return GameSaveHandler.GetLastSavedGame();
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameSaveHandler.QuickSave" />
	public void QuickSave()
	{
		_saveHandler.QuickSave();
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameSaveHandler.SaveAs(System.String)" />
	public void SaveAs(string filepath)
	{
		_saveHandler.SaveAs(filepath);
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameSaveHandler.TrySaveIfIronmanAsync(System.Boolean)" />
	public Task<bool> TrySaveIfIronmanAsync(bool exitingGame)
	{
		return _saveHandler.TrySaveIfIronmanAsync(exitingGame);
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameSaveHandler.SaveTo(Halfling.ObjectBits.OBNode,System.Boolean)" />
	public void SaveTo(OBNode toNode, bool ignoreSaveBlocks)
	{
		_saveHandler.SaveTo(toNode, ignoreSaveBlocks);
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameSaveHandler.SaveTo(System.IO.Stream,Halfling.ObjectBits.OBNode@,System.Boolean)" />
	public void SaveTo(Stream stream, out OBNode toNode, bool force = false)
	{
		_saveHandler.SaveTo(stream, out toNode, force);
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameSaveHandler.BlockGameSaving" />
	public GameSaveHandler.GameSavingUnblocker BlockGameSaving()
	{
		return _saveHandler.BlockGameSaving();
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameSaveHandler.ClearLastSave" />
	public void ClearLastSave()
	{
		_saveHandler.ClearLastSave();
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameLoadHandler.QuickLoad" />
	public void QuickLoad()
	{
		_loadHandler.QuickLoad();
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameLoadHandler.GetHeaderInfo(System.String)" />
	public static GameSaveHandler.SaveHeaderInfo GetHeaderInfo(string filepath)
	{
		return GameLoadHandler.GetHeaderInfo(filepath);
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameLoadHandler.Load(System.String,Cosmoteer.Game.Multiplayer.NetManagerFactory,System.Boolean)" />
	public static GameRoot Load(string filepath, NetManagerFactory netManager, bool paused = false)
	{
		return GameLoadHandler.Load(filepath, netManager, paused);
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameLoadHandler.Load(System.IO.Stream,Cosmoteer.Game.Multiplayer.NetManagerFactory,System.Boolean,Halfling.IO.AbsolutePath)" />
	public static GameRoot Load(Stream stream, NetManagerFactory netManager, bool paused = false, AbsolutePath? filepath = null)
	{
		return GameLoadHandler.Load(stream, netManager, paused, filepath);
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameLoadHandler.Load(Halfling.ObjectBits.OBNode,Cosmoteer.Game.Multiplayer.NetManagerFactory,System.Boolean,Halfling.IO.AbsolutePath)" />
	public static GameRoot Load(OBNode node, NetManagerFactory netManager, bool paused = false)
	{
		return GameLoadHandler.Load(node, netManager, paused);
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameLoadHandler.TryLoad(System.String,Cosmoteer.Game.Multiplayer.NetManagerFactory,System.Boolean,System.Boolean)" />
	public static GameRoot? TryLoad(string filepath, NetManagerFactory netManager, bool showErrorDialog, bool paused = false)
	{
		return GameLoadHandler.TryLoad(filepath, netManager, showErrorDialog, paused);
	}

	/// <inheritdoc cref="M:Cosmoteer.Game.GameLoadHandler.TryLoadAsync(System.String,Cosmoteer.Game.Multiplayer.NetManagerFactory,System.Boolean,System.Boolean,System.Boolean)" />
	public static Task<GameRoot?> TryLoadAsync(string filepath, NetManagerFactory netManager, bool showLoadingDialog, bool showErrorDialog, bool paused = false)
	{
		return GameLoadHandler.TryLoadAsync(filepath, netManager, showLoadingDialog, showErrorDialog, paused);
	}

	/// <summary>
	/// Called soon after this state is pushed onto the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PushedDelayed()
	{
		PushingDelayed?.Invoke(this, EventArgs.Empty);
		App.Director.InputEnded += OnAfterAppInput;
		App.Audio.Play(Rules.GameGui.LaunchGameSound, AudioGroups.Interface);
		Logger.Log("Game pushed onto stack.");
		Logger.Log("Game mode is: " + Mode.GetType().Name);
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PoppedDelayed()
	{
		Logger.Log("Game popped off stack.");
		App.Director.InputEnded -= OnAfterAppInput;
		PoppingDelayed?.Invoke(this, EventArgs.Empty);
		Dispose();
		App.Director.QueueGC();
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		Pushing?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		Popping?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called soon after this state becomes the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void ActivatedDelayed()
	{
		App.Window.Deactivated += OnWindowDeactivated;
		Steam.RegisterGameOverlayActivated(OnGameOverlayActivated);
		ActivatingDelayed?.Invoke(this, EventArgs.Empty);
		Sim.DefaultAudioGroup.ResumeAll();
		Gui.OnActivated();
	}

	/// <summary>
	/// Called soon after this state loses its top position in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void DeactivatedDelayed()
	{
		Sim.DefaultAudioGroup.PauseAll();
		App.Window.Deactivated -= OnWindowDeactivated;
		Steam.UnregisterGameOverlayActivated(OnGameOverlayActivated);
		DeactivatingDelayed?.Invoke(this, EventArgs.Empty);
		Gui.OnDeactivated();
	}

	/// <summary>
	/// Called when the application should handle user input.
	/// </summary>
	/// <param name="inputParent">Invoke this delegate to call the parent state's Input method.</param>
	protected override void Input(Action inputParent)
	{
		Gui.Input();
		Cursor = Gui.Cursor;
		float t = MapDisplayFactor;
		if (t >= 1f)
		{
			Map.Input(!Gui.Reacted);
		}
		else if (t <= 0f)
		{
			Sim.Input(!Gui.Reacted);
		}
		Mode.Input();
		Gui.InputSelectionState();
		Gui.UpdateIndicators();
	}

	/// <summary>
	/// Called every frame after the application has handled user input.
	/// </summary>
	private void OnAfterAppInput(object? sender, EventArgs e)
	{
		NetManager.Update();
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		float t = MapDisplayFactor;
		NetManager.AdvanceNetworkTime(out var isInputTick);
		do
		{
			if (t > 0f)
			{
				Map.Update();
			}
			if (isInputTick)
			{
				Mode.OnInputTick(NetManager.InputTickInterval);
			}
			if (!_isSimFrozen && (t < 1f || !NetManager.AllowAutoPause || (IsDoingNodeJump && _saveHandler.GameSaveBlocks > 1)))
			{
				if (isInputTick)
				{
					Sim.OnInputTick(NetManager.InputTickInterval);
				}
				Sim.Update();
			}
			Mode.Update();
		}
		while (NetManager.AdvanceNetworkTime(out isInputTick));
		_autoSaver.Update();
	}

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	protected override void Draw(Action? drawParent)
	{
		float t = MapDisplayFactor;
		float z = t.Squared();
		if (t < 1f)
		{
			Sim.Draw(!Gui.Reacted, Mathx.Lerp(1f, Rules.MapTransitionSimZoomFactor / Sim.Camera.UniformScale, z));
			DebugTools?.DrawSimulationOverlays();
		}
		else
		{
			Sim.Camera.ViewController.UpdateZoomSound();
		}
		if (t >= 1f)
		{
			Map.Draw(!Gui.Reacted);
		}
		else if (t > 0f)
		{
			RenderTarget rt = RenderTargetCache.AllocFullViewport();
			using (App.Graphics.PushRenderTarget(rt))
			{
				Map.Draw(!Gui.Reacted, Mathx.Lerp(Rules.MapTransitionMapZoomFactor / Map.Camera.Node.UniformScale, 1f, z));
			}
			using (App.Graphics.PushTransform(Matrix.Scaling(1f, -1f)))
			{
				App.Graphics.SetToMaterial(rt);
				App.Graphics.Draw<Quad>(new Quad(new Rect(-1f, -1f, 2f, 2f), new Color(1f, 1f, 1f, t)));
			}
			RenderTargetCache.Release(rt);
		}
		else
		{
			Map.ViewController.UpdateZoomSound();
		}
		App.Graphics.Clear(null, null, 0);
		Gui.Draw();
		Mode.Draw();
	}

	/// <summary>
	/// Called when the window hast lost focus.
	/// </summary>
	private void OnWindowDeactivated(object? sender, EventArgs? e)
	{
		if (Settings.AutoPauseOnLostFocus && !NetManager.AlwaysUpdate && NetManager.AllowAutoPause)
		{
			NetManager.EnqueueInput(new MPSetPausedInput(paused: true));
		}
	}

	/// <summary>
	/// Called when the Steam game overlay has been activated.
	/// </summary>
	private void OnGameOverlayActivated(bool active)
	{
		if (active)
		{
			OnWindowDeactivated(null, null);
		}
	}

	/// <summary>
	/// Gets whether this state should always be updated even when it's not the top state on the stack and isn't explicitly updated by its parent state.
	/// This is primarily used to keep gameplay logic running even when dialogs are displayed.
	/// </summary>
	protected override bool AlwaysUpdate()
	{
		if (!_saveHandler.IsSavingAsync)
		{
			return NetManager.AlwaysUpdate;
		}
		return false;
	}
}
