using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Cosmoteer.Game.DebugTools;
using Cosmoteer.Gui;
using Cosmoteer.Modes;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.IO;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Network;
using Halfling.Serialization.Binary;
using Halfling.Timing;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// The base class for classes that manage network communication.
/// </summary>
internal abstract class NetManager
{
	protected const byte RECORDING_TYPE_INPUT_TICK = 0;

	protected const byte RECORDING_TYPE_OUT_OF_SYNC = 1;

	protected const byte RECORDING_TYPE_SIGNAL = 2;

	protected const byte RECORDING_TYPE_INTEGRITY_HASH = 3;

	protected const byte RECORDING_TYPE_LOCAL_INPUT = 4;

	protected const byte RECORDING_TYPE_INTEGRITY_HASH_FULL = 5;

	protected BinaryWriter? _recording;

	private AbsolutePath? _recordingPath;

	/// <summary>
	/// Gets the game whose network communication is managed by this NetManager.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the current time of the deterministic network-synced clock.
	/// </summary>
	public abstract Time NetworkTime { get; }

	/// <summary>
	/// Gets the elapsed time since the last input tick.
	/// </summary>
	public abstract Time TimeSinceInputTick { get; }

	/// <summary>
	/// Gets the elapsed time since the last input tick that processed an <see cref="T:Cosmoteer.Game.Multiplayer.MPInput" />.
	/// </summary>
	public abstract Time TimeSinceLastProcessedInput { get; }

	/// <summary>
	/// Gets the time between each input tick.
	/// </summary>
	public abstract Time InputTickInterval { get; }

	/// <summary>
	/// Gets a number that identifies the local player.
	/// </summary>
	public abstract MessengerID LocalPlayerID { get; }

	/// <summary>
	/// Gets whether the game should always be updated even when it's not the top state on the stack.
	/// </summary>
	public abstract bool AlwaysUpdate { get; }

	/// <summary>
	/// Gets whether the player should be allowed to start a new game from the game menu.
	/// </summary>
	public abstract bool AllowNewGame { get; }

	/// <summary>
	/// Gets whether the player should be allowed to load a saved game from the game menu.
	/// </summary>
	public abstract bool AllowLoadGame { get; }

	/// <summary>
	/// Gets whether the player should be shown an option to abort the game when quitting.
	/// </summary>
	public abstract bool AllowAbortGame { get; }

	/// <summary>
	/// Gets whether the player should be allowed to quit straight to the desktop.
	/// </summary>
	public abstract bool AllowQuitToDesktop { get; }

	/// <summary>
	/// Gets the text to display when a player clicks to quit the game.
	/// </summary>
	public abstract string QuitGameText { get; }

	/// <summary>
	/// Gets whether the game can be automatically paused.
	/// </summary>
	public abstract bool AllowAutoPause { get; }

	/// <summary>
	/// Gets whether the game can autosave
	/// </summary>
	public abstract bool AllowAutoSave { get; protected set; }

	/// <summary>
	/// Gets whether the current game session requires all gameplay-affecting player inputs to be networked.
	/// </summary>
	public abstract bool RequiresNetworkedInputs { get; }

	/// <summary>
	/// Gets whether the list of players should be shown in the corner of the screen.
	/// </summary>
	public abstract bool ShowPlayerBoard { get; }

	/// <summary>
	/// Gets whether the local player is the host of the game.
	/// </summary>
	public abstract bool IsHost { get; }

	/// <summary>
	/// Gets whether the current game is capable of having multiple players.
	/// </summary>
	public abstract bool IsMultiplayer { get; }

	/// <summary>
	/// Gets the result of the previous integrity hash check.
	/// </summary>
	public abstract int LastIntegrityHash { get; }

	/// <summary>
	/// Gets whether the current game instance is a recording file being replayed.
	/// </summary>
	public abstract bool IsViewingReplay { get; }

	/// <summary>
	/// Gets whether desync debugging is currently enabled.
	/// </summary>
	public bool DesyncDebuggingEnabled { get; private set; }

	/// <summary>
	/// Initializes a new NetManager for the specified game.
	/// </summary>
	protected NetManager(GameRoot game, bool enableDesyncDebugging)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		DesyncDebuggingEnabled = enableDesyncDebugging;
		Game.Pushing += OnGamePushed;
		Game.Popping += OnGamePopped;
	}

	/// <summary>
	/// Will be called when the GameRoot has finished being created.
	/// </summary>
	public virtual void OnGameCreated(GameInit? init)
	{
	}

	/// <summary>
	/// Called every frame while the game is being updated.
	/// </summary>
	public abstract void Update();

	/// <summary>
	/// Called to advance the network time in sync with the other players.
	/// </summary>
	/// <param name="isInputTick">Outputs true if a network tick has been processed.</param>
	/// <returns>Whether time was advanced and there may be more time that needs to be advanced after the game is updated.</returns>
	public abstract bool AdvanceNetworkTime(out bool isInputTick);

	/// <summary>
	/// Enqueues the specified input to be executed locally and on all other players.
	/// </summary>
	public abstract void EnqueueInput(MPInput input);

	/// <summary>
	/// Returns a task that is completed only once all players have sent the same signal.
	/// The returned task will be completed deterministically.
	/// </summary>
	public abstract ValueTask UntilSignalled(MPSignals signal);

	/// <summary>
	/// Returns a Task that is completed when the specified number of network ticks are executed.
	/// </summary>
	public abstract Task UntilTick(int count = 1);

	/// <summary>
	/// Returns a Task that is completed after the specified number of network ticks are executed.
	/// </summary>
	public abstract Task UntilAfterTick(int count = 1);

	/// <summary>
	/// Returns a task that is completed deterministically once the specified amount of network time has passed.
	/// </summary>
	public abstract Task UntilNetworkTimeElapsed(Time time);

	/// <summary>
	/// Validates the current game hash to make sure it is in sync with all other players.
	/// </summary>
	public void CheckGameSync(IntegrityHashPhase phase, int bucket)
	{
		bool desyncDebuggingEnabled = DesyncDebuggingEnabled;
		DesyncDebuggingEnabled = false;
		CheckGameSyncImpl(phase, bucket, isDebug: false);
		DesyncDebuggingEnabled = desyncDebuggingEnabled;
	}

	/// <summary>
	/// The same as CheckGameSync(), but only called if desync debugging is enabled.
	/// </summary>
	public void CheckGameSyncDebug(IntegrityHashPhase phase, int bucket)
	{
		if (DesyncDebuggingEnabled)
		{
			CheckGameSyncImpl(phase, bucket, isDebug: true);
		}
	}

	/// <summary>
	/// Checks to make sure the specified text is identical and sent on the same tick on all computers.
	/// </summary>
	[Conditional("DEBUG")]
	public void SendSyncDebug(string text, string extraInfo = "")
	{
	}

	/// <summary>
	/// Queues a deterministic check to make sure the specified text is identical and sent on the same tick on all computers.
	/// </summary>
	[Conditional("DEBUG")]
	public void EnqueueSyncDebug(ObjectID objectID, string text, string extraInfo = "")
	{
		Sim.EnqueueDeterministic(objectID, () =>
		{
		});
	}

	/// <summary>
	/// Returns the debug text to print on the screen, if any.
	/// </summary>
	public virtual string? GetDebugText()
	{
		return null;
	}

	/// <summary>
	/// Returns the path of the gameplay recording file, or null if there is no recording.
	/// </summary>
	/// <param name="closeFile">If true, the recording file will be closed if it is currently open for writing.</param>
	public AbsolutePath? GetRecordingFile(bool closeFile)
	{
		if (closeFile)
		{
			_recording?.Close();
			_recording = null;
		}
		return _recordingPath;
	}

	/// <summary>
	/// Called when the player presses the escape/cancel key to close any UIs that the player has open.
	/// </summary>
	/// <returns>True if there were any UIs to close, otherwise false.</returns>
	public virtual bool OnEscapePressed()
	{
		return false;
	}

	/// <summary>
	/// Called when the player chooses the "Abort" option when quitting the game.
	/// </summary>
	public virtual void Abort()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns whether the specified player is the game host.
	/// </summary>
	public abstract bool IsPlayerHost(MessengerID playerID);

	/// <summary>
	/// Loads the specified saved game for all players.
	/// </summary>
	public virtual void LoadGame(string filepath)
	{
		App.Director.PopStatesUntil(Game, including: true);
		_DoLoad(filepath);
		static async void _DoLoad(string filename)
		{
			FakeLoadingBackground bg = new FakeLoadingBackground();
			App.Director.PushState(bg);
			await bg.UntilDraw(2);
			GameRoot loadedGame = await GameRoot.TryLoadAsync(filename, SPManager.Create, showLoadingDialog: true, showErrorDialog: true, paused: true);
			App.Director.PopState(bg);
			if (loadedGame != null)
			{
				App.Director.PushState(loadedGame);
				App.Clock.ResetThisFrameElapsedTime();
			}
		}
	}

	/// <summary>
	/// Called when the game is pushed onto the state stack.
	/// </summary>
	protected virtual void OnGamePushed(object? sender, EventArgs e)
	{
	}

	/// <summary>
	/// Called when the GameRoot has been popped off the stack.
	/// </summary>
	protected virtual void OnGamePopped(object? sender, EventArgs e)
	{
		_recording?.Close();
		_recording = null;
	}

	/// <summary>
	/// Returns the clock delta time adjusted to hit the target framerate.
	/// </summary>
	protected Time GetTargetAdjustedDeltaTime()
	{
		GameDebugTools? debugTools = Game.DebugTools;
		if (debugTools != null && debugTools.TickStepMode)
		{
			App.Dev.Print("TICK STEP MODE ENABLED");
			App.Dev.Print("Press ~ to advance one tick.");
			App.Dev.Print("Press shift-~ to disable.");
			App.Dev.Print($"Tick: {Sim.Tick}");
			if (Sim.Clock.ScaleFactor != 0f)
			{
				if (!App.Keyboard.HotkeyPressed(ViKey.Shift, ViKey.TildeBacktick))
				{
					if (App.Keyboard.ViTildeBacktick.WasPressed)
					{
						return 1f / Sim.Rules.PhysicsUpdatesPerSecond / Sim.Clock.ScaleFactor;
					}
					if (Game.DebugTools.RequestedTickSteps > 0)
					{
						int steps = Mathx.Min(Game.DebugTools.RequestedTickSteps, (int)Sim.Rules.PhysicsUpdatesPerSecond);
						Game.DebugTools.RequestedTickSteps -= steps;
						return (float)steps / Sim.Rules.PhysicsUpdatesPerSecond / Sim.Clock.ScaleFactor;
					}
					return 0f;
				}
				Game.DebugTools.TickStepMode = false;
			}
		}
		GameDebugTools? debugTools2 = Game.DebugTools;
		if (debugTools2 != null && debugTools2.FullThrottle)
		{
			Time dt = 1f / Sim.Rules.PhysicsUpdatesPerSecond;
			float rate = App.Director.Fps / Sim.Rules.PhysicsUpdatesPerSecond * Sim.Clock.ScaleFactor;
			App.Dev.Print($"{rate:.00}x");
			return dt;
		}
		float desiredDt = 1f / (float)Settings.TargetFps;
		float dt2 = ((App.Clock.DeltaTime > desiredDt) ? (desiredDt.Squared() / App.Clock.DeltaTime) : ((float)App.Clock.DeltaTime));
		float maxDT = 1f / Sim.Rules.PhysicsUpdatesPerSecond;
		return Mathx.Min(dt2, maxDT);
	}

	/// <summary>
	/// Validates the current game hash to make sure it is in sync with all other players.
	/// </summary>
	protected abstract void CheckGameSyncImpl(IntegrityHashPhase phase, int bucket, bool isDebug);

	/// <summary>
	/// Initializes the game recording.
	/// </summary>
	protected void SetupRecording(GameInit? init)
	{
		if (DataStack.TryGetValue<AbsolutePath>(out var path))
		{
			init = new LoadGameInit(IsMultiplayer ? Game.Mode.Init.MPPlayers : null, File.ReadAllBytes(path));
		}
		else if (init == null)
		{
			init = Game.Mode.Init;
		}
		try
		{
			GameApp.RemoveOldFiles(Paths.MPRecordingsFolder, ".rec", Settings.KeepRecFiles - 1);
			_recordingPath = Paths.MPRecordingsFolder / $"mp {DateTime.Now:yyyy-MM-dd HH_mm_ss}.rec";
			_recording = new BinaryWriter(File.Create(_recordingPath));
			_recording.Write("0.30.5a");
			App.BinarySerializer.Write(_recording, GameApp.Assets.LoadedGameplayMods);
			_recording.Write(Game.LocalPlayerIndex);
			_recording.Write(DesyncDebuggingEnabled);
			App.BinarySerializer.Write(_recording, init, typeof(GameInit));
		}
		catch (Exception ex)
		{
			Logger.LogError(ex.ToString());
		}
	}

	/// <summary>
	/// Creates a BinarySerializer that can be used to serialize player inputs over the network.
	/// </summary>
	protected BinarySerializer CreateSerializer()
	{
		BinarySerializer serializer = new BinarySerializer(App.BinarySerializer);
		SimObjectReferenceSerializer sors = new SimObjectReferenceSerializer(Game);
		serializer.RegisterCustomSerializer(sors);
		serializer.RegisterCustomDeserializer(sors);
		ShipReferenceSerializer srs = new ShipReferenceSerializer(Game);
		serializer.RegisterCustomSerializer(srs);
		serializer.RegisterCustomDeserializer(srs);
		PartByShipLocSerializer pbsls = new PartByShipLocSerializer(Game);
		serializer.RegisterCustomSerializer(pbsls);
		serializer.RegisterCustomDeserializer(pbsls);
		PartComponentByIDSerializer pcbids = new PartComponentByIDSerializer();
		serializer.RegisterCustomSerializer(pcbids);
		serializer.RegisterCustomDeserializer(pcbids);
		CrewSoulReferenceSerializer csrs = new CrewSoulReferenceSerializer(Game);
		serializer.RegisterCustomSerializer(csrs);
		serializer.RegisterCustomDeserializer(csrs);
		NuggetReferenceSerializer nrs = new NuggetReferenceSerializer(Game);
		serializer.RegisterCustomSerializer(nrs);
		serializer.RegisterCustomDeserializer(nrs);
		MapNodeReferenceSerializer mnrs = new MapNodeReferenceSerializer(Game);
		serializer.RegisterCustomSerializer(mnrs);
		serializer.RegisterCustomDeserializer(mnrs);
		DoodadReferenceSerializer drs = new DoodadReferenceSerializer(Game);
		serializer.RegisterCustomSerializer(drs);
		serializer.RegisterCustomDeserializer(drs);
		QueuedConstructionReferenceSerializer qcrs = new QueuedConstructionReferenceSerializer(Game);
		serializer.RegisterCustomSerializer(qcrs);
		serializer.RegisterCustomDeserializer(qcrs);
		return serializer;
	}
}
