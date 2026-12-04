using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Threading.Tasks;
using Cosmoteer.Backgrounds;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Input;
using Cosmoteer.Modes;
using Cosmoteer.Nebulas;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Async;
using Halfling.Audio;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Logging;
using Halfling.Performance;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Simulation;

/// <summary>
/// Extends the SceneRoot class to contain Cosmoteer-specific simulation logic.
/// </summary>
internal class SimRoot : SceneRoot, SimObject.ISimRootMembers, IBackgroundScene, IViewControllerScene, IGenericSerializable, IMediaEffectCache
{
	/// <summary>
	/// Assists with automatically popping the source player of the current action.
	/// </summary>
	public class SourcePlayerPopper : IDisposable
	{
		private readonly SimRoot _sim;

		public SourcePlayerPopper(SimRoot sim)
		{
			if (sim == null)
			{
				throw new ArgumentNullException("sim");
			}
			_sim = sim;
		}

		public void Dispose()
		{
			_sim._sourcePlayerStack.Pop();
		}
	}

	/// <summary>
	/// Pairs a queued action together with its ship identifier.
	/// </summary>
	private readonly struct QueuedAction(ObjectID shipID, int actionID, Action<object?> action, object? data) : IComparable<QueuedAction>
	{
		private readonly ObjectID _shipID = shipID;

		private readonly int _actionID = actionID;

		public readonly Action<object?> Action = action;

		public readonly object? Data = data;

		public int CompareTo(QueuedAction other)
		{
			int ret = _shipID.CompareTo(other._shipID);
			if (ret != 0)
			{
				return ret;
			}
			return _actionID.CompareTo(other._actionID);
		}
	}

	/// <summary>
	/// Pairs a queued hit effect together with its ship identifier and parameters.
	/// </summary>
	private readonly struct QueuedHitEffects(ObjectID shipID, int actionID, MultiHitEffectRules hitEffects, HitEffectParams effectParams) : IComparable<QueuedHitEffects>
	{
		private readonly ObjectID _shipID = shipID;

		private readonly int _actionID = actionID;

		public readonly MultiHitEffectRules HitEffects = hitEffects;

		public readonly HitEffectParams EffectParams = effectParams;

		public readonly Vector2? HitShipRelativePoint = effectParams.HitShip?.DetTransformPointFromWorld(effectParams.WorldPoint);

		public int CompareTo(QueuedHitEffects other)
		{
			int ret = _shipID.CompareTo(other._shipID);
			if (ret != 0)
			{
				return ret;
			}
			return _actionID.CompareTo(other._actionID);
		}
	}

	/// <summary>
	/// The maximum distance than an object can be from the center of the world.
	/// </summary>
	public const float MaxObjDistFromCenter = 100000f;

	/// <summary>
	/// The default lighting normal used when none is specified.
	/// </summary>
	public static readonly Vector3 DefaultLightNormal = new Vector3(-1f, -1f, 0.5f).Normalize();

	private readonly Dictionary<ObjectID, SimObject> _simObjects = new Dictionary<ObjectID, SimObject>();

	private readonly List<QueuedAction> _queuedDeterministic = new List<QueuedAction>();

	private readonly ConcurrentQueue<Action> _queuedNonDeterministic = new ConcurrentQueue<Action>();

	private readonly List<QueuedHitEffects> _queuedHitEffects = new List<QueuedHitEffects>();

	private readonly Queue<IQueuedRenderable> _queuedRenderables = new Queue<IQueuedRenderable>();

	private Time _inputTickClockTime;

	private float _audioSpeedChangeRate = float.PositiveInfinity;

	private readonly UntilValueTaskQueue<Time> _logicalTimeTasks = new UntilValueTaskQueue<Time>();

	private readonly Stack<ActionSourcePlayer?> _sourcePlayerStack = new Stack<ActionSourcePlayer>();

	private SourcePlayerPopper _sourcePlayerPopper;

	private SceneNode _mediaEffectsNode;

	private readonly Dictionary<MultiMediaEffectRules, Stack<MultiMediaEffectNode>> _cachedMediaEffectsNodes = new Dictionary<MultiMediaEffectRules, Stack<MultiMediaEffectNode>>();

	private bool _disposed;

	/// <summary>
	/// Gets the rules for the simulation.
	/// </summary>
	[Editable]
	public SimRules Rules => GameApp.Rules.Simulation;

	/// <summary>
	/// Gets or sets the GameRoot that owns this SimRoot.
	/// </summary>
	[Editable]
	public GameRoot? Game { get; private set; }

	/// <summary>
	/// Gets the FarseerPhysics.Dynamics.World object that runs the game physics.
	/// </summary>
	[Editable]
	public new World PhysicsWorld
	{
		get
		{
			return base.PhysicsWorld;
		}
		private set
		{
			base.PhysicsWorld = value;
		}
	}

	/// <summary>
	/// Gets the AudioGroup in which sounds in this scene will be played by default (when they don't specify their own AudioGroup).
	/// </summary>
	[Editable]
	public new AudioGroup DefaultAudioGroup
	{
		get
		{
			return base.DefaultAudioGroup;
		}
		private set
		{
			base.DefaultAudioGroup = value;
		}
	}

	/// <summary>
	/// Gets the SimModeManager that manages the mode-specific functionality for this SimRoot.
	/// </summary>
	[Editable]
	public SimModeManager Mode => field ?? SerialState.CurrentOperation?.GetCustomObject<SimModeManager>() ?? throw new NullReferenceException("SimModeManager hasn't been set yet.");

	/// <summary>
	/// Gets the MapNode to which this simulation is attached.
	/// </summary>
	[Editable]
	public MapNode? MapNode { get; private set; }

	/// <summary>
	/// Gets the component that tracks and manages all of the ships in the game.
	/// </summary>
	[Editable]
	public SimShipsManager Ships { get; private set; }

	/// <summary>
	/// Gets the component that tracks and manages all of the bullets in the game.
	/// </summary>
	[Editable]
	public SimBulletsManager Bullets { get; private set; }

	/// <summary>
	/// Gets the component that tracks and manages all of the doodads in the game.
	/// </summary>
	[Editable]
	public SimDoodadsManager Doodads { get; private set; }

	/// <summary>
	/// Gets the component that tracks and manages all of the crew in the game.
	/// </summary>
	[Editable]
	public SimCrewManager Crew { get; private set; }

	/// <summary>
	/// Gets the component that tracks and manages all of the resource nuggets in the game.
	/// </summary>
	[Editable]
	public SimNuggetManager Nuggets { get; private set; }

	/// <summary>
	/// Gets the components that manages the nebulas hex grid for this simulation.
	/// </summary>
	[Editable]
	public SimNebulasManager Nebulas { get; private set; }

	/// <summary>
	/// Gets the component that tracks and manages object stasis.
	/// </summary>
	[Editable]
	public SimStasisManager Stasis { get; private set; }

	/// <summary>
	/// Gets the component that tracks and manages resumable effects.
	/// </summary>
	[Editable]
	public SimResumableEffectsManager ResumableEffects { get; private set; }

	/// <summary>
	/// Gets the player's camera.
	/// </summary>
	[Editable]
	public CameraNode Camera { get; private set; }

	/// <summary>
	/// Gets the camera viewport.
	/// </summary>
	public SceneViewport Viewport { get; private set; }

	/// <summary>
	/// Gets the component that manages the high-level gameplay rendering.
	/// </summary>
	[Editable]
	public SimRenderManager Rendering { get; private set; }

	/// <summary>
	/// Gets the component that manages all of the shared particle systems.
	/// </summary>
	public SharedParticleSystemManager SharedParticleSystems { get; private set; }

	/// <summary>
	/// Gets the component that tracks all of the concurrently-limited sound effects.
	/// </summary>
	public ConcurrentSoundEffectManager ConcurrentSounds { get; private set; }

	/// <summary>
	/// Gets the component that renders in-game overlays and underlays.
	/// </summary>
	public SimOverlayRenderer Overlays { get; private set; }

	/// <summary>
	/// Gets the component that handles player interaction with game objects.
	/// </summary>
	public PlayerInputHandler PlayerInput { get; private set; }

	/// <summary>
	/// Gets the random number generator for this SimRoot.
	/// </summary>
	public FastRand Rand { get; } = new FastRand(0uL);

	/// <summary>
	/// Gets or sets whether the game is currently paused.
	/// </summary>
	[Editable]
	public MPValue<bool> IsPaused
	{
		get;
		set
		{
			bool wasPausedConfirmed = field.Confirmed;
			field = value;
			if (wasPausedConfirmed != field.Confirmed)
			{
				UpdateAudioSpeedChangeRate();
				if (field.Confirmed)
				{
					Paused?.Invoke(this, EventArgs.Empty);
				}
				else
				{
					Unpaused?.Invoke(this, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the current game clock time scale.
	/// </summary>
	[Editable]
	public MPValue<float> ClockScale
	{
		get;
		set
		{
			float prevClockScaleConfirmed = field.Confirmed;
			field = value;
			if (!prevClockScaleConfirmed.Equals(field.Confirmed))
			{
				UpdateAudioSpeedChangeRate();
			}
		}
	} = new MPValue<float>(1f);

	/// <summary>
	/// Gets the current or most recent physics tick.
	/// </summary>
	public int Tick
	{
		get;
		set
		{
			field = value;
			LogicalTime = (double)value * (double)FixedUpdater.Interval;
		}
	}

	/// <summary>
	/// Gets the current logical time as of the last physics tick.
	/// </summary>
	public Time LogicalTime { get; private set; }

	/// <summary>
	/// Gets the location in the game world of the mouse cursor.
	/// </summary>
	public Vector2 WorldMouseLoc
	{
		get;
		set
		{
			if (float.IsNaN(value.X) || float.IsNaN(value.Y))
			{
				throw new ArgumentOutOfRangeException("value", "WorldMouseLoc set to NaN.");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets the world-relative rectangle that the player can currently view.
	/// </summary>
	public RotRect WorldViewRect { get; private set; }

	/// <summary>
	/// Gets the cached sine value of the WorldViewRect's rotation.
	/// </summary>
	public float WorldViewRectRotSin { get; private set; }

	/// <summary>
	/// Gets the cached cosine value of the WorldViewRect's rotation.
	/// </summary>
	public float WorldViewRectRotCos { get; private set; }

	/// <summary>
	/// Gets the world-relative rectangle that the player can currently view in the miniview, or null
	/// if the miniview is not being shown.
	/// </summary>
	public RotRect? WorldMiniviewRect { get; private set; }

	/// <summary>
	/// Gets the factor to convert from pixel space to world space.
	/// </summary>
	public float PixelToWorldScale => Viewport.TransformScreenOffsetToWorld(new Vector2(1f, 0f)).Length;

	/// <summary>
	/// Gets the SimScriptAccess object for this SimRoot.
	/// </summary>
	public SimScriptAccess ScriptAccess { get; private set; }

	/// <summary>
	/// Gets whether the game is currently processing updates in parallel.
	/// </summary>
	public bool IsDoingParallelUpdate { get; private set; }

	/// <summary>
	/// Gets or sets the opacity of the background dimming overlay.
	/// </summary>
	float IBackgroundScene.BackgroundDimOpacity => Overlays.BackgroundDimOpacity;

	/// <summary>
	/// Gets the node to which the scene camera is attached.
	/// </summary>
	SceneNode IBackgroundScene.CameraNode => Camera.Camera.Node;

	/// <summary>
	/// Gets the minimum scale of the camera.
	/// </summary>
	float IBackgroundScene.MinCameraScale => Rules.Camera.MinScale;

	/// <summary>
	/// Gets whether the game is currently rendering the miniview as opposed to the main view.
	/// </summary>
	bool IBackgroundScene.IsRenderingMiniview => Rendering.IsRenderingMiniview;

	/// <summary>
	/// Gets the opacity of the background grid.
	/// </summary>
	public float GridOpacity
	{
		get
		{
			if (Game != null)
			{
				if (Game.Gui.RootWidget.SelfActive)
				{
					ISelectionState? selectionState = Game.Gui.GetSelectionState();
					if (selectionState == null || !selectionState.HideBackgroundGrid)
					{
						goto IL_0047;
					}
				}
				return 0f;
			}
			goto IL_0047;
			IL_0047:
			return 1f - Overlays.ShipGridOpacity;
		}
	}

	/// <summary>
	/// Gets the volume at which the zoom sound should be played.
	/// </summary>
	float IViewControllerScene.ZoomSoundVolume => (1f - Game?.MapDisplayFactor).GetValueOrDefault();

	/// <summary>
	/// Gets the player that is causing the current sequence of events, or null if there is no source player.
	/// </summary>
	public ActionSourcePlayer? CurrentActionSourcePlayer
	{
		get
		{
			if (_sourcePlayerStack.Count == 0)
			{
				return null;
			}
			return _sourcePlayerStack.Peek();
		}
	}

	/// <summary>
	/// Returns the SimObject that corresponds to the specified id, or null if there is no such object in the game simulation.
	/// </summary>
	public SimObject? this[ObjectID id]
	{
		get
		{
			_simObjects.TryGetValue(id, out SimObject obj);
			return obj;
		}
	}

	/// <summary>
	/// Gets an object that can be used by MusicParameters to detect SimRoot switches without actually holding a reference to the SimRoot.
	/// </summary>
	public object MusicParamsKey { get; } = new object();

	/// <summary>
	/// Invoked when the game has been paused.
	/// </summary>
	public event EventHandler<EventArgs>? Paused;

	/// <summary>
	/// Invoked when the game has been unpaused.
	/// </summary>
	public event EventHandler<EventArgs>? Unpaused;

	/// <summary>
	/// Performs common initialization tasks that should happen at the beginning of SimRoot initialization.
	/// </summary>
	/// <param name="bgKey">The key used to procedurally generate the game background.</param>
	/// <param name="defaultLightNormal">The direction normal of the global light, or null to use the global default.</param>
	[MemberNotNull("_sourcePlayerPopper")]
	[MemberNotNull("_mediaEffectsNode")]
	[MemberNotNull("ScriptAccess")]
	[MemberNotNull("DefaultAudioGroup")]
	[MemberNotNull("ConcurrentSounds")]
	[MemberNotNull("PhysicsWorld")]
	[MemberNotNull("Ships")]
	[MemberNotNull("Bullets")]
	[MemberNotNull("Doodads")]
	[MemberNotNull("Crew")]
	[MemberNotNull("Nuggets")]
	[MemberNotNull("Nebulas")]
	[MemberNotNull("Stasis")]
	[MemberNotNull("ResumableEffects")]
	[MemberNotNull("Rendering")]
	[MemberNotNull("SharedParticleSystems")]
	[MemberNotNull("Overlays")]
	[MemberNotNull("PlayerInput")]
	[MemberNotNull("Viewport")]
	[MemberNotNull("Camera")]
	private void StartInit(GameRoot? game, MapNode? mapNode, BackgroundKey? bgKey, Vector3? defaultLightNormal)
	{
		_sourcePlayerPopper = new SourcePlayerPopper(this);
		Game = game;
		MapNode = mapNode;
		_mediaEffectsNode = new SceneNode("Sim-Global Media Effects");
		_mediaEffectsNode.Parent = this;
		ScriptAccess = new SimScriptAccess(this);
		DefaultAudioGroup = App.Audio.CreateAudioGroup("GameRoot", AudioGroups.Effects);
		DefaultAudioGroup.Volume = 0f;
		DefaultAudioGroup.Speed = 0f;
		ConcurrentSounds = new ConcurrentSoundEffectManager(DefaultAudioGroup);
		PhysicsWorld = new World(Vector2.Zero);
		PhysicsWorldBucket = 0;
		Ships = new SimShipsManager(this);
		Bullets = new SimBulletsManager(this);
		Doodads = new SimDoodadsManager(this);
		Crew = new SimCrewManager(this);
		Nuggets = new SimNuggetManager(this);
		Nebulas = new SimNebulasManager(this);
		Stasis = new SimStasisManager(this);
		ResumableEffects = new SimResumableEffectsManager(this);
		NodeChildren children = Children;
		CameraNode item = (Camera = new CameraNode(this));
		children.Add(item);
		Rendering = new SimRenderManager(this, bgKey, defaultLightNormal ?? DefaultLightNormal, mapNode);
		SharedParticleSystems = new SharedParticleSystemManager(this);
		Overlays = new SimOverlayRenderer(this);
		PlayerInput = new PlayerInputHandler(this);
		Viewport = new SceneViewport();
		Viewport.ClearColor = null;
		Viewport.ClearDepth = null;
		Viewport.ClearStencil = null;
		Viewport.AspectMode = AspectMode.AdjustY;
		Viewport.ForcePixelOrthographicLens = true;
		Viewport.PixelOrthographicFactor = Rules.Camera.PixelOrthographicFactor / GuiRoot.GlobalUIScale;
		Viewport.Camera = Camera.Camera;
		Viewport.BeforeDraw += OnBeforeDraw;
		Camera.Camera.CameraTransformChanged += OnCameraTransformChanged;
		SetCustomUpdateBucketHandler(8, ParallelUpdate);
		SetCustomUpdateBucketHandler(10, ParallelUpdate);
		SetCustomUpdateBucketHandler(15, ParallelUpdate);
		SetCustomUpdateBucketHandler(12, ParallelUpdate);
		SetCustomFixedUpdateBucketHandler(-10, ParallelFixedUpdate);
		SetCustomFixedUpdateBucketHandler(16, ParallelFixedUpdate);
		SetCustomFixedUpdateBucketHandler(-6, ParallelFixedUpdate);
		SetCustomFixedUpdateBucketHandler(-15, ParallelFixedUpdate);
		SetCustomFixedUpdateBucketHandler(-17, ParallelFixedUpdate);
		SetCustomFixedUpdateBucketHandler(-14, ParallelFixedUpdate);
		SetCustomFixedUpdateBucketHandler(-13, ParallelFixedUpdate);
		SetCustomFixedUpdateBucketHandler(-25, ParallelFixedUpdate);
		SetCustomFixedUpdateBucketHandler(-24, ParallelFixedUpdate);
		SetCustomFixedUpdateBucketHandler(6, ParallelFixedUpdate);
		SetBucketNames(RenderBucketNames, typeof(RenderBuckets));
		SetBucketNames(UpdateBucketNames, typeof(UpdateBuckets));
		SetBucketNames(FixedUpdateBucketNames, typeof(FixedUpdateBuckets));
		SetBucketNames(InputBucketNames, typeof(InputBuckets));
		if (game?.Sim != null)
		{
			CopyTimeFrom(game.Sim);
		}
	}

	/// <summary>
	/// Creates a new SimRoot object.
	/// </summary>
	/// <param name="bgKey">The key used to procedurally generate the game background.</param>
	/// <param name="simMode">The factory that creates the SimModeManager that controls mode-specific simulation logic.</param>
	/// <param name="defaultLightNormal">The direction normal of the global light, or null to use the global default.</param>
	public SimRoot(GameRoot? game, MapNode? mapNode, BackgroundKey? bgKey, SimModeFactory simMode, ulong simSeed, Vector3? defaultLightNormal = null)
		: base("SimRoot", 1f / GameApp.Rules.Simulation.PhysicsUpdatesPerSecond)
	{
		StartInit(game, mapNode, bgKey, defaultLightNormal);
		if (GameApp.IsDeveloperMode)
		{
			Logger.Log($"Simulation seed: {simSeed}");
		}
		Rand.Reseed(simSeed);
		Mode = simMode(this);
		Mode.InitSimRoot();
		Mode.OnSimStarting(loaded: false);
	}

	/// <summary>
	/// Creates the SimRoot and initializes it from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected SimRoot(GenericSerialReader reader)
		: base("SimRoot", 1f / GameApp.Rules.Simulation.PhysicsUpdatesPerSecond)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		using (SerialState state = SerialState.BeginOperation())
		{
			state.SetCustomObject(this);
			Tick = reader.ReadOptionalFromPath("Tick", 0);
			Clock.Paused = (IsPaused = new MPValue<bool>(reader.ReadFromPath<bool>("Paused"))).Confirmed;
			ClockScale = new MPValue<float>(reader.ReadFromPath<float>("ClockScale"));
			Clock.ScaleFactor = GetTargetClockScale();
			StartInit(SerialState.CurrentOperation.GetCustomObject<GameRoot>(), SerialState.CurrentOperation.GetCustomObject<MapNode>(), reader.ReadOptionalFromPath<BackgroundKey?>("BackgroundKey", null), null);
			_logicalTimeTasks.Value = LogicalTime;
			if (reader.TryReadFromPath<SimModeManager>("SimMode", out var simMode))
			{
				Mode = simMode;
			}
			else
			{
				GameRoot game = SerialState.CurrentOperation.GetCustomObject<GameRoot>();
				MapNode mapNode = SerialState.CurrentOperation.GetCustomObject<MapNode>();
				Mode = game.Mode.CreateSimMode(this, mapNode);
			}
			if (reader.TryGetReaderForPath("Camera", out GenericSerialReader cameraReader))
			{
				Camera.ReadFrom(cameraReader);
			}
			if (reader.TryGetReaderForPath("Nebulas", out GenericSerialReader nebulasReader))
			{
				Nebulas.ReadFrom(nebulasReader);
			}
			if (reader.TryGetReaderForPath("Ships", out GenericSerialReader shipsReader))
			{
				Ships.ReadFrom(shipsReader);
			}
			if (reader.TryGetReaderForPath("Crew", out GenericSerialReader crewReader))
			{
				Crew.ReadFrom(crewReader);
			}
			if (reader.TryGetReaderForPath("Nuggets", out GenericSerialReader nuggetsReader))
			{
				Nuggets.ReadFrom(nuggetsReader);
			}
			if (reader.TryGetReaderForPath("Bullets", out GenericSerialReader bulletsReader))
			{
				Bullets.ReadFrom(bulletsReader);
			}
			if (reader.TryGetReaderForPath("Doodads", out GenericSerialReader doodadsReader))
			{
				Doodads.ReadFrom(doodadsReader);
			}
			if (reader.TryGetReaderForPath("Stasis", out GenericSerialReader stasisReader))
			{
				Stasis.ReadFrom(stasisReader);
			}
			if (reader.TryGetReaderForPath("ResumableEffects", out GenericSerialReader resumableEffectsReader))
			{
				ResumableEffects.ReadFrom(resumableEffectsReader);
			}
			reader.TryReadContentFromPath("Rand", Rand);
			PlayerInput.ReadFrom(reader);
		}
		Mode.OnSimStarting(loaded: true);
		Ships.HardResetAllSightAndRadarCircles();
	}

	/// <summary>
	/// Releases all the unmanaged resources allocated by this SimRoot.
	/// </summary>
	public override void Dispose()
	{
		while (Ships.Count > 0)
		{
			Ships.Remove(Ships[0], dispose: true, handleLostShip: true);
		}
		base.Dispose();
		DefaultAudioGroup.Dispose();
		Rendering.Dispose();
		_disposed = true;
	}

	/// <summary>
	/// Generates the integrity hash for the entire simulation.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		if (iHash.Phase == IntegrityHashPhase.TickStart)
		{
			Clock.Time.GetIntegrityHash(iHash);
		}
		_inputTickClockTime.GetIntegrityHash(iHash);
		FixedUpdater.FixedUpdateCount.GetIntegrityHash(iHash);
		Tick.GetIntegrityHash(iHash);
		LogicalTime.GetIntegrityHash(iHash);
		Ships.GetIntegrityHash(iHash);
		Crew.GetIntegrityHash(iHash);
		Nuggets.GetIntegrityHash(iHash);
		Nebulas.GetIntegrityHash(iHash);
		Bullets.GetIntegrityHash(iHash);
		Doodads.GetIntegrityHash(iHash);
		Mode.GetIntegrityHash(iHash);
		Rand.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Writes the current state of the simulation to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? pt, MemberInfo? member)
	{
		writer.WriteToPath("Version", 0);
		writer.WriteToPath("BackgroundKey", Rendering.Background.Key);
		writer.WriteToPath("Tick", Tick);
		writer.WriteToPath("Paused", IsPaused.Confirmed);
		writer.WriteToPath("ClockScale", ClockScale.Confirmed);
		Camera.WriteTo(writer.GetWriterForPath("Camera"));
		Nebulas.WriteTo(writer.GetWriterForPath("Nebulas"));
		Ships.WriteTo(writer.GetWriterForPath("Ships"));
		Crew.WriteTo(writer.GetWriterForPath("Crew"));
		Nuggets.WriteTo(writer.GetWriterForPath("Nuggets"));
		Bullets.WriteTo(writer.GetWriterForPath("Bullets"));
		Doodads.WriteTo(writer.GetWriterForPath("Doodads"));
		Stasis.WriteTo(writer.GetWriterForPath("Stasis"));
		ResumableEffects.WriteTo(writer.GetWriterForPath("ResumableEffects"));
		writer.WriteToPath("SimMode", Mode, typeof(SimModeManager));
		writer.WriteToPath("Rand", Rand);
		PlayerInput.WriteTo(writer);
	}

	/// <summary>
	/// Called by the GameRoot to handle player input.
	/// </summary>
	public void Input(bool allowWorldInput)
	{
		WorldMouseLoc = Viewport.TransformScreenPointToWorld(App.Mouse.Location);
		if (!allowWorldInput)
		{
			Inputs.WorldMouseInputEnabled = false;
		}
		Viewport.Input();
		WorldMiniviewRect = ((Game != null && Game.Gui.Miniview.SelfActive) ? new RotRect?(Game.Gui.Miniview.GetWorldViewRect()) : ((RotRect?)null));
		PlayerInput.HandleInput();
		Mode.Input();
		if (!allowWorldInput)
		{
			Inputs.WorldMouseInputEnabled = true;
		}
	}

	/// <summary>
	/// Called once per network tick. Can be used to handle deterministic logic that needs to run in real-world time.
	/// </summary>
	/// <param name="dt">The time between each network tick.</param>
	public void OnInputTick(Time dt)
	{
		_inputTickClockTime += (Time)((double)dt * (double)Clock.ScaleFactor);
		Clock.ScaleFactor = GetTargetClockScale();
		Clock.Paused = Clock.ScaleFactor.Equals(0f);
		if (Game != null)
		{
			float audioSpeed = (float.IsFinite(_audioSpeedChangeRate) ? Mathx.MoveToward(DefaultAudioGroup.Speed, Clock.ScaleFactor, _audioSpeedChangeRate * (float)dt) : Clock.ScaleFactor);
			DefaultAudioGroup.Speed = audioSpeed;
			DefaultAudioGroup.Volume = Mathx.InverseLerp(0f, 0.1f, audioSpeed) * (1f - Game.MapDisplayFactor);
		}
		else
		{
			DefaultAudioGroup.Volume = 0f;
		}
		Mode.OnInputTick(dt);
	}

	/// <summary>
	/// Called by the GameRoot to update the simulation logic.
	/// </summary>
	public override void Update()
	{
		FastParallel.Start();
		ExecuteQueued(deterministic: false);
		base.Update();
		ExecuteQueued(deterministic: false);
		Mode.Update();
		FastParallel.Stop();
	}

	/// <summary>
	/// Called by the gameRoot to render the simulation to the screen.
	/// </summary>
	public void Draw(bool allowWorldInput, float zoomScale = 1f)
	{
		if (!allowWorldInput)
		{
			Inputs.WorldMouseInputEnabled = false;
		}
		Viewport.PixelOrthographicFactor = Rules.Camera.PixelOrthographicFactor / GuiRoot.GlobalUIScale;
		float prevZoomScale = Camera.ViewController.FRZoomScale;
		Camera.ViewController.FRZoomScale *= zoomScale;
		Viewport.Draw();
		Camera.ViewController.UpdateZoomSound();
		Camera.ViewController.FRZoomScale = prevZoomScale;
		Mode.Draw();
		if (!allowWorldInput)
		{
			Inputs.WorldMouseInputEnabled = true;
		}
	}

	/// <summary>
	/// Enqueues the specified action to be called after the current or next fixed-update tick.
	/// </summary>
	public void EnqueueDeterministic(ObjectID objectID, object? data, Action<object?> callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		lock (_queuedDeterministic)
		{
			_queuedDeterministic.Add(new QueuedAction(objectID, _queuedDeterministic.Count, callback, data));
		}
	}

	/// <summary>
	/// Enqueues the specified action to be called after the current or next fixed-update tick.
	/// </summary>
	public void EnqueueDeterministic(ObjectID objectID, Action callback)
	{
		EnqueueDeterministic(objectID, callback, (object? data) =>
		{
			((Action)data)();
		});
	}

	/// <summary>
	/// Enqueues the specified hit effects to be run after the current or next fixed-update or tick.
	/// </summary>
	public void EnqueueDeterministic(ObjectID objectID, MultiHitEffectRules hitEffects, HitEffectParams effectParams)
	{
		if (hitEffects == null)
		{
			throw new ArgumentNullException("hitEffects");
		}
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		effectParams.Retain();
		lock (_queuedHitEffects)
		{
			_queuedHitEffects.Add(new QueuedHitEffects(objectID, _queuedHitEffects.Count, hitEffects, effectParams));
		}
	}

	/// <summary>
	/// Enqueues the specified action to be called either immediately or, if called during a parallel update, after the current or next update or fixed-update tick.
	/// </summary>
	/// <param name="force">If true, the callback will be queued even if the caller is running on the main thread.</param>
	public void EnqueueNonDeterministic(Action callback, bool force = false)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (_disposed)
		{
			Logger.LogError("EnqueueNonDeterministic was called on disposed SimRoot.\nStackTrace:\n" + Environment.StackTrace);
		}
		if (force || IsDoingParallelUpdate || SerialState.CurrentOperation != null)
		{
			_queuedNonDeterministic.Enqueue(callback);
		}
		else
		{
			callback();
		}
	}

	/// <summary>
	/// Executes any deterministic and non-deterministic actions that have been queued.
	/// </summary>
	public void ExecuteQueued(bool deterministic = true, bool nonDeterministic = true)
	{
		if (_disposed)
		{
			Logger.LogError($"ExecuteQueued was called on disposed SimRoot. D: {deterministic}, ND: {nonDeterministic}\nStackTrace:\n{Environment.StackTrace}");
		}
		if (deterministic)
		{
			_queuedDeterministic.Sort();
			for (int i = 0; i < _queuedDeterministic.Count; i++)
			{
				QueuedAction qa = _queuedDeterministic[i];
				qa.Action(qa.Data);
			}
			_queuedDeterministic.Clear();
			_queuedHitEffects.Sort();
			for (int j = 0; j < _queuedHitEffects.Count; j++)
			{
				QueuedHitEffects qhe = _queuedHitEffects[j];
				Vector2? hitShipRelativePoint = qhe.HitShipRelativePoint;
				if (hitShipRelativePoint.HasValue)
				{
					Vector2 hitShipRelativePoint2 = hitShipRelativePoint.GetValueOrDefault();
					qhe.EffectParams.WorldPoint = qhe.EffectParams.HitShip.DetTransformPointToWorld(hitShipRelativePoint2);
				}
				qhe.HitEffects.DoEffect(qhe.EffectParams);
				qhe.EffectParams.Release();
			}
			_queuedHitEffects.Clear();
		}
		if (nonDeterministic)
		{
			Action action;
			while (_queuedNonDeterministic.TryDequeue(out action))
			{
				ArgumentNullException.ThrowIfNull(action, "action");
				action();
			}
		}
	}

	/// <summary>
	/// Enqueues the specified renderable object to be rendered at the end of the current or next render bucket.
	/// </summary>
	public void EnqueueRenderable(IQueuedRenderable renderable)
	{
		if (renderable == null)
		{
			throw new ArgumentNullException("renderable");
		}
		_queuedRenderables.Enqueue(renderable);
	}

	/// <summary>
	/// Returns a task that is completed on or after the specified logical time.
	/// </summary>
	public Task UntilLogicalTime(Time logicalTime)
	{
		return _logicalTimeTasks.UntilValue(logicalTime);
	}

	/// <summary>
	/// Returns a task that is completed after the specified amount of logical time passes from now.
	/// </summary>
	public Task UntilLogicalTimeElapsed(Time logicalTimeElapsed)
	{
		return _logicalTimeTasks.UntilDelta(logicalTimeElapsed);
	}

	/// <summary>
	/// Copies the time state from the specified SimRoot.
	/// </summary>
	public void CopyTimeFrom(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		_inputTickClockTime = sim._inputTickClockTime;
		FixedUpdater.FixedUpdateCount = sim.FixedUpdater.FixedUpdateCount;
		FixedUpdater.AccumulatedTime = sim.FixedUpdater.AccumulatedTime;
		FixedUpdater.LogicalTime = sim.FixedUpdater.LogicalTime;
		Tick = sim.Tick;
		Clock.SetTime(sim.Clock.Time, sim.Clock.DeltaTime);
		IsPaused = sim.IsPaused;
		ClockScale = sim.ClockScale;
	}

	/// <summary>
	/// Called when a multiplayer game is resynced to copy any local data from the old SimRoot as needed.
	/// </summary>
	public void OnResyncedFrom(SimRoot fromSim)
	{
		if (fromSim == null)
		{
			throw new ArgumentNullException("fromSim");
		}
		foreach (Ship fromShip in fromSim.Ships)
		{
			Ships[fromShip.UniqueID]?.OnResyncedFrom(fromShip);
		}
		Camera.Location = fromSim.Camera.Location;
		Camera.Rotation = fromSim.Camera.Rotation;
		Camera.UniformScale = fromSim.Camera.UniformScale;
		foreach (Ship fromShip2 in fromSim.PlayerInput.SelectedShips)
		{
			Ship toShip = Ships[fromShip2.UniqueID];
			if (toShip != null)
			{
				PlayerInput.SelectShip(toShip);
			}
		}
	}

	/// <summary>
	/// Pushes the specified player as the source player of the current action.
	/// </summary>
	public SourcePlayerPopper PushCurrentActionSourcePlayer(int sourcePlayer, Time? sourceInitiateTime = null, bool isForgivable = false)
	{
		return PushCurrentActionSourcePlayer(new ActionSourcePlayer(sourcePlayer, sourceInitiateTime, isForgivable));
	}

	/// <summary>
	/// Pushes the specified player as the source player of the current action.
	/// </summary>
	public SourcePlayerPopper PushCurrentActionSourcePlayer(ActionSourcePlayer? actionSourcePlayer)
	{
		_sourcePlayerStack.Push(actionSourcePlayer);
		return _sourcePlayerPopper;
	}

	/// <summary>
	/// Pushes the source player in the specified HitEffectsParam as the source player of the current action.
	/// </summary>
	public SourcePlayerPopper PushCurrentActionSourcePlayer(HitEffectParams effectParams)
	{
		return PushCurrentActionSourcePlayer(effectParams.CurrentActionSourcePlayer ?? CurrentActionSourcePlayer);
	}

	/// <summary>
	/// Will be called when the specified SimObject is added to the game simulation.
	/// Its UniqueID will already be set to an available ID.
	/// </summary>
	void SimObject.ISimRootMembers.OnSimObjectAdded(SimObject obj)
	{
		_simObjects.Add(obj.UniqueID, obj);
	}

	/// <summary>
	/// Will be called when the specified SimObject is removed from the game simulation.
	/// </summary>
	void SimObject.ISimRootMembers.OnSimObjectRemoved(SimObject obj)
	{
		_simObjects.Remove(obj.UniqueID);
	}

	/// <summary>
	/// Allocates a MultiMediaEffectNode with the specified rules.
	/// It should be already parented to the correct scene node.
	/// </summary>
	MultiMediaEffectNode IMediaEffectCache.Alloc(MultiMediaEffectRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		if (_cachedMediaEffectsNodes.TryGetValue(rules, out Stack<MultiMediaEffectNode> stack) && stack.Count > 0)
		{
			MultiMediaEffectNode node = stack.Pop();
			node.SelfActive = true;
			return node;
		}
		return MultiMediaEffectNode.Alloc(rules, _mediaEffectsNode, default, default, 1f, disableCaching: true);
	}

	/// <summary>
	/// Recycles the specified MultiMediaEffectNode for later reuse.
	/// </summary>
	void IMediaEffectCache.Recycle(MultiMediaEffectNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		node.SelfActive = false;
		if (!_cachedMediaEffectsNodes.TryGetValue(node.Rules, out Stack<MultiMediaEffectNode> stack))
		{
			_cachedMediaEffectsNodes.Add(node.Rules, stack = new Stack<MultiMediaEffectNode>());
		}
		stack.Push(node);
	}

	/// <summary>
	/// Clamps the specified world-relative view location to within reasonable boundaries.
	/// </summary>
	Vector2 IViewControllerScene.ClampWorldViewLoc(Vector2 worldLoc)
	{
		return new Circle(in Vector2.Zero, 100000f).ClampPoint(in worldLoc);
	}

	/// <summary>
	/// Returns the location at which the specified ship should jump in.
	/// </summary>
	/// <param name="gate">The gate to which the ships are jumping, or null if they are not jumping to a gate.</param>
	public Vector2 GetFtlJumpInLocation(Ship ship, MetaFtlGate? gate, Direction jumpInDir)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		TempList<Circle> shipCircles = TempList<Circle>.Alloc();
		shipCircles.Add(ship.DetWorldBoundingCircle);
		TempList<Vector2> centerPoints = TempList<Vector2>.Alloc();
		GetFtlJumpInLocations(shipCircles, gate, jumpInDir, centerPoints);
		return centerPoints[0];
	}

	/// <summary>
	/// Returns the location at which the specified ship should jump in.
	/// </summary>
	/// <param name="gate">The gate to which the ships are jumping, or null if they are not jumping to a gate.</param>
	public Vector2 GetFtlJumpInLocation(Circle ship, MetaFtlGate? gate, Direction jumpInDir)
	{
		using TempList<Circle> ships = TempList<Circle>.Alloc();
		ships.Add(ship);
		using TempList<Vector2> shipCenters = TempList<Vector2>.Alloc();
		GetFtlJumpInLocations(ships, gate, jumpInDir, shipCenters);
		return shipCenters[0];
	}

	/// <summary>
	/// Fills the specified dictionary with the locations at which the specified ships should jump in.
	/// </summary>
	/// <param name="gate">The gate to which the ships are jumping, or null if they are not jumping to a gate.</param>
	public void GetFtlJumpInLocations(List<Ship> ships, MetaFtlGate? gate, Direction jumpInDir, Dictionary<Ship, Vector2> shipCenters)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		if (shipCenters == null)
		{
			throw new ArgumentNullException("shipCenters");
		}
		TempList<Circle> shipCircles = TempList<Circle>.Alloc();
		foreach (Ship ship in ships)
		{
			shipCircles.Add(ship.DetWorldBoundingCircle);
		}
		TempList<Vector2> centerPoints = TempList<Vector2>.Alloc();
		GetFtlJumpInLocations(shipCircles, gate, jumpInDir, centerPoints);
		for (int i = 0; i < centerPoints.Count; i++)
		{
			shipCenters.Add(ships[i], centerPoints[i]);
		}
	}

	/// <summary>
	/// Fills the specified dictionary with the locations at which the specified ships should jump in.
	/// </summary>
	/// <param name="gate">The gate to which the ships are jumping, or null if they are not jumping to a gate.</param>
	public void GetFtlJumpInLocations(List<Circle> ships, MetaFtlGate? gate, Direction jumpInDir, List<Vector2> shipCenters)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		if (shipCenters == null)
		{
			throw new ArgumentNullException("shipCenters");
		}
		Vector2 gateLoc = gate?.DetWorldCenter ?? Mode.GetNoGateFtlJumpInLocation();
		foreach (Circle c in ships)
		{
			shipCenters.Add(gateLoc + c.Center.RotateAroundOrigin(jumpInDir));
		}
		TempList<IAvoidableDoodad> avoidableDoodads = TempList<IAvoidableDoodad>.Alloc();
		try
		{
			HashSet<ID<SimObjectSpawner>> avoidTags = GameApp.Rules.Commands.FtlGateJump.AvoidableDoodadTags;
			foreach (IAvoidableDoodad d in Doodads.AvoidableDoodads)
			{
				if (d.MatchesTags(avoidTags))
				{
					avoidableDoodads.Add(d);
				}
			}
			Algorithms.SeparateCircles(Rand, ships.Count, Ships.Count + avoidableDoodads.Count, (int i) =>
			{
				if (i < ships.Count)
				{
					return new Circle(shipCenters[i], ships[i].Radius * GameApp.Rules.Commands.FtlGateJump.DestinationSeparationRadiusFactor);
				}
				i -= ships.Count;
				if (i < Ships.Count)
				{
					return new Circle(Ships[i].DetWorldCenter, Ships[i].WorldBoundingRadius * GameApp.Rules.Commands.FtlGateJump.DestinationSeparationRadiusFactor);
				}
				i -= Ships.Count;
				return avoidableDoodads[i].WorldCircle;
			}, (int i, Vector2 value) =>
			{
				shipCenters[i] = value;
			}, (int i, int j) =>
			{
				Vector2 v = _GetCenter(i);
				return (_GetCenter(j) - v).Normalize();
				Vector2 _GetCenter(int index)
				{
					if (i < ships.Count)
					{
						return ships[i].Center;
					}
					i -= ships.Count;
					if (i < Ships.Count)
					{
						return Ships[i].DetWorldCenter;
					}
					i -= Ships.Count;
					return avoidableDoodads[i].WorldCircle.Center;
				}
			});
		}
		finally
		{
			if (avoidableDoodads != null)
			{
				((IDisposable)avoidableDoodads).Dispose();
			}
		}
	}

	/// <summary>
	/// Returns the total cost to jump the specified ships to the specified destination.
	/// </summary>
	/// <param name="canAfford">True if all of the specified ships have enough fuel to make the jump.</param>
	/// <param name="fuelCostPerShip">If specified, will be filled with the cost to jump each individual ship.</param>
	public int GetTotalFtlJumpFuelCost(IEnumerable<Ship> ships, Ship dest, out bool canAfford, Dictionary<Ship, (int Cost, float Distance)>? fuelCostPerShip = null)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		int total = 0;
		canAfford = true;
		foreach (Ship ship in ships)
		{
			if (ship.Ftl.HasFtlDrives)
			{
				int fuel = ship.Ftl.GetFtlLocalJumpFuelCost(dest, out var dist);
				total += fuel;
				fuelCostPerShip?.Add(ship, (fuel, dist));
				if (fuel > ship.Ftl.GetTotalFuel())
				{
					canAfford = false;
				}
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the total cost to jump the specified ships the specified distance across the sim map.
	/// </summary>
	/// <param name="canAfford">True if all of the specified ships have enough fuel to make the jump.</param>
	/// <param name="fuelCostPerShip">If specified, will be filled with the cost to jump each individual ship.</param>
	public int GetTotalFtlJumpFuelCost(IEnumerable<Ship> ships, Vector2 dest, out bool canAfford, Dictionary<Ship, (int Cost, float Distance)>? fuelCostPerShip = null)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		int total = 0;
		canAfford = true;
		foreach (Ship ship in ships)
		{
			if (ship.Ftl.HasFtlDrives)
			{
				float dist = ship.DetWorldCenter.DistanceTo(in dest);
				int fuel = ship.Ftl.GetFtlLocalJumpFuelCost(dist);
				total += fuel;
				fuelCostPerShip?.Add(ship, (fuel, dist));
				if (fuel > ship.Ftl.GetTotalFuel())
				{
					canAfford = false;
				}
			}
		}
		return total;
	}

	/// <summary>
	/// Returns whether the specified ObjectID is currently available for use with new objects.
	/// </summary>
	public bool IsObjectIDAvailable(ObjectID id)
	{
		if (!_simObjects.ContainsKey(id) && !Stasis.IsObjectIDInStasis(id))
		{
			return !FtlLocalJumpCommand.IsShipJumping(this, id);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified location should be avoided by AI ships.
	/// </summary>
	public bool ShouldAIAvoidLocation(Vector2 loc, HashSet<ID<SimObjectSpawner>>? tags, float buffer = 0f)
	{
		if (!Doodads.ShouldAvoidLocation(loc, tags, buffer))
		{
			return Nebulas.IsInside(loc, (NebulaStrengthInfo nsi) => nsi.TypeRules.AIShouldAvoid, NebulaFeatherType.AvoidDistance, buffer);
		}
		return true;
	}

	/// <summary>
	/// Called every update to advance the scene clock's time.
	/// </summary>
	protected override void AdvanceClockTime()
	{
		if (Game?.NetManager != null)
		{
			float scaleFactor = (Clock.Paused ? 0f : Clock.ScaleFactor);
			Clock.SetTime(_inputTickClockTime + (float)Game.NetManager.TimeSinceInputTick * scaleFactor);
		}
		else
		{
			base.AdvanceClockTime();
		}
	}

	/// <summary>
	/// Runs an update for the specified bucket.
	/// </summary>
	protected override void UpdateForBucket(int bucket)
	{
		if (!(Clock.DeltaTime <= Time.Zero) || (uint)(bucket - 1) <= 1u || bucket == 19)
		{
			base.UpdateForBucket(bucket);
			ExecuteQueued(deterministic: false);
		}
	}

	/// <summary>
	/// Updates physics.
	/// </summary>
	protected override void UpdatePhysics()
	{
		PhysicsWorld.ProcessChanges();
		base.UpdatePhysics();
	}

	/// <summary>
	/// Called once for every fixed update that occurs.
	/// </summary>
	protected override void FixedUpdate()
	{
		Tick++;
		Game?.NetManager.CheckGameSyncDebug(IntegrityHashPhase.FixedUpdate, -10000);
		_logicalTimeTasks.Value = LogicalTime;
		ExecuteQueued();
		Game?.NetManager.CheckGameSyncDebug(IntegrityHashPhase.FixedUpdate, -9999);
		base.FixedUpdate();
		Game?.NetManager.CheckGameSyncDebug(IntegrityHashPhase.FixedUpdate, 9999);
		ExecuteQueued();
		Mode.FixedUpdate();
		Game?.EventHub.OnTick(this);
		Game?.NetManager.CheckGameSyncDebug(IntegrityHashPhase.FixedUpdate, 10000);
	}

	/// <summary>
	/// Runs a fixed-update for the specified bucket.
	/// </summary>
	protected override void FixedUpdateForBucket(int bucket)
	{
		base.FixedUpdateForBucket(bucket);
		ExecuteQueued();
		if (FixedUpdateBuckets.IsGameplayBucket(bucket))
		{
			Game?.NetManager.CheckGameSyncDebug(IntegrityHashPhase.FixedUpdate, bucket);
		}
	}

	private void OnBeforeDraw(object? sender, DrawEventArgs e)
	{
		App.Graphics.SetMatrix(ShaderConstantIDs.CamRotMatrix, Matrix.RotationZ(Camera.Rotation));
		App.Graphics.SetFloat(ShaderConstantIDs.CamRotation, Camera.Rotation);
	}

	/// <summary>
	/// Renders the specified bucket.
	/// </summary>
	protected override void DrawForBucket(SceneViewport viewport, SceneCamera camera, RotRect viewRect, int bucket)
	{
		base.DrawForBucket(viewport, camera, viewRect, bucket);
		IQueuedRenderable renderable;
		while (_queuedRenderables.TryDequeue(out renderable))
		{
			renderable.Draw(viewport, camera, viewRect, bucket);
		}
	}

	/// <summary>
	/// Returns whether the specified bucket should be sorted by its object's hash codes before rendering.
	/// </summary>
	protected override bool EnableDrawSort(int bucket)
	{
		if (bucket == 3160 || (uint)(bucket - 3170) <= 1u)
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns the current target clock scale given the current ClockScale and IsPaused settings.
	/// </summary>
	private float GetTargetClockScale()
	{
		if (!IsPaused.Confirmed)
		{
			return ClockScale.Confirmed;
		}
		return 0f;
	}

	/// <summary>
	/// Updates the current _clockScaleChangeRate depending on how much the current and target scales differ and whether it is increasing or decreasing.
	/// </summary>
	private void UpdateAudioSpeedChangeRate()
	{
		float target = GetTargetClockScale();
		if (DefaultAudioGroup == null)
		{
			_audioSpeedChangeRate = float.PositiveInfinity;
		}
		else if (target > Clock.ScaleFactor)
		{
			_audioSpeedChangeRate = Mathx.Abs(DefaultAudioGroup.Speed - target) / Rules.AudioSpeedIncreaseDuration;
		}
		else if (target < Clock.ScaleFactor)
		{
			_audioSpeedChangeRate = Mathx.Abs(DefaultAudioGroup.Speed - target) / Rules.AudioSpeedDecreaseDuration;
		}
		else
		{
			_audioSpeedChangeRate = 0f;
		}
	}

	/// <summary>
	/// Sets the specified bucket names to match the specified type containing bucket constants.
	/// </summary>
	private static void SetBucketNames(IDictionary<int, string> bucketNames, Type constants)
	{
		FieldInfo[] fields = constants.GetFields(BindingFlags.Static | BindingFlags.Public);
		foreach (FieldInfo fi in fields)
		{
			if (fi.IsLiteral)
			{
				int bucket = (int)fi.GetValue(null);
				bucketNames[bucket] = fi.Name;
			}
		}
	}

	/// <summary>
	/// Updates the specified list of objects in parallel.
	/// </summary>
	private void ParallelUpdate(int bucket, IUpdateableSceneObject[] array, int startIndex, int count)
	{
		IsDoingParallelUpdate = true;
		if (count > 1)
		{
			TempWrapper<(SimRoot, IUpdateableSceneObject[])> data = TempWrapper<(SimRoot, IUpdateableSceneObject[])>.Alloc((this, array));
			string profilerName = (FastParallel.EnableProfiling ? (UpdateBuckets.GetBucketName(bucket) + " (Update)") : null);
			int toExclusive = startIndex + count;
			FastParallelAction body = (int from, int to, object? obj) =>
			{
				(SimRoot, IUpdateableSceneObject[]) value = ((TempWrapper<(SimRoot, IUpdateableSceneObject[])>)obj).Value;
				SimRoot item = value.Item1;
				IUpdateableSceneObject[] item2 = value.Item2;
				for (int i = from; i < to; i++)
				{
					IUpdateableSceneObject updateableSceneObject = item2[i];
					updateableSceneObject.Update(item);
				}
			};
			string profilerName2 = profilerName;
			FastParallel.For(startIndex, toExclusive, body, data, copyStackData: false, null, profilerName2);
		}
		else if (count > 0)
		{
			array[startIndex].Update(this);
		}
		IsDoingParallelUpdate = false;
	}

	/// <summary>
	/// Fixed-updates the specified list of objects in parallel.
	/// </summary>
	private void ParallelFixedUpdate(int bucket, IFixedUpdateableSceneObject[] array, int startIndex, int count)
	{
		IsDoingParallelUpdate = true;
		if (count > 1)
		{
			TempWrapper<(SimRoot, IFixedUpdateableSceneObject[])> data = TempWrapper<(SimRoot, IFixedUpdateableSceneObject[])>.Alloc((this, array));
			string profilerName = (FastParallel.EnableProfiling ? (FixedUpdateBuckets.GetBucketName(bucket) + " (Update)") : null);
			int toExclusive = startIndex + count;
			FastParallelAction body = (int from, int to, object? obj) =>
			{
				(SimRoot, IFixedUpdateableSceneObject[]) value = ((TempWrapper<(SimRoot, IFixedUpdateableSceneObject[])>)obj).Value;
				SimRoot item = value.Item1;
				IFixedUpdateableSceneObject[] item2 = value.Item2;
				for (int i = from; i < to; i++)
				{
					IFixedUpdateableSceneObject fixedUpdateableSceneObject = item2[i];
					fixedUpdateableSceneObject.FixedUpdate(item.FixedUpdater, item);
				}
			};
			string profilerName2 = profilerName;
			FastParallel.For(startIndex, toExclusive, body, data, copyStackData: false, null, profilerName2);
		}
		else if (count > 0)
		{
			array[startIndex].FixedUpdate(FixedUpdater, this);
		}
		IsDoingParallelUpdate = false;
	}

	/// <summary>
	/// Called when the camera transform has changed.
	/// </summary>
	private void OnCameraTransformChanged(object? sender, EventArgs e)
	{
		WorldMouseLoc = Viewport.TransformScreenPointToWorld(App.Mouse.Location);
		WorldViewRect = Viewport.GetWorldViewRect();
		Mathx.SinCos(WorldViewRect.Rotation, out var s, out var c);
		WorldViewRectRotSin = s;
		WorldViewRectRotCos = c;
	}
}
