using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Career;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Special;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.Logging;
using Halfling.ObjectBits;
using Halfling.Performance;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Simulation.Stasis;

/// <summary>
/// A stasis spawner that spawns ships from files.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType]
internal class StasisShipSpawner : StasisSpawner, IDisposable, ITextProvider
{
	/// <summary>
	/// Handles stasis logic for ships such that they are reverted back into stasis spawners when put into stasis.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "ShipStasis")]
	public class StasisHandler : SpecialShipComponent, ISpecialStasisHandler
	{
		/// <summary>
		/// Gets the original stasis spawner that was used to spawn the ship.
		/// </summary>
		[Serialize]
		public StasisShipSpawner OriginalSpawner { get; private set; }

		/// <summary>
		/// Creates a new StasisHandler from the specified spawner.
		/// </summary>
		public StasisHandler(StasisShipSpawner spawner)
		{
			if (spawner == null)
			{
				throw new ArgumentNullException("spawner");
			}
			OriginalSpawner = spawner;
		}

		/// <summary>
		/// Required so that the base class is properly initialized during deserialization.
		/// </summary>
		[GenericConstructor]
		protected StasisHandler(GenericSerialReader reader)
		{
			reader.ReflectiveRead(this);
			if (OriginalSpawner == null)
			{
				throw new DeserializeAsNullException();
			}
		}

		/// <summary>
		/// Will be called by the stasis manager when the ship is about to be put into stasis.
		/// </summary>
		/// <returns> True if the ship should be put into normal stasis. False if this handler will handle any special stasis actions.</returns>
		bool ISpecialStasisHandler.OnEnteringStasis()
		{
			Ship ship = Ship;
			SimRoot sim = Sim;
			OriginalSpawner.Location = ship.DetWorldCenter;
			OriginalSpawner.Direction = ship.DetWorldFlightDirection;
			OriginalSpawner.Tags = ((ship.Tags != null) ? new HashSet<ID<SimObjectSpawner>>(ship.Tags) : null);
			OriginalSpawner.ObjectAllegiance = ship.Metadata.PlayerIndex;
			bool isAltered = OriginalSpawner.IsShipAltered(ship);
			if (!isAltered || OriginalSpawner.RememberPhysicalState)
			{
				OriginalSpawner._asyncSpawnTask = Task.FromResult(ship);
			}
			if (OriginalSpawner.Node != null)
			{
				foreach (SpecialShipComponent ssc in ship.SpecialComponents)
				{
					ssc.CopyToStasisComponents(OriginalSpawner.Node.Components);
				}
			}
			if (OriginalSpawner._stasisModules != null)
			{
				bool alreadyActioned = false;
				for (int i = OriginalSpawner._stasisModules.Count - 1; i >= 0; i--)
				{
					alreadyActioned = OriginalSpawner._stasisModules[i].OnEnteringStasis(ship, OriginalSpawner, sim, alreadyActioned) | alreadyActioned;
				}
			}
			OriginalSpawner.OnShipDespawning(ship);
			ship.DoPreStasisActions();
			ship.RemoveSpecialComponent(this);
			sim.Ships.Remove(ship, dispose: false, handleLostShip: false);
			if (isAltered && OriginalSpawner.RememberPhysicalState)
			{
				OriginalSpawner._asyncShipDataTask = Task.Run(() =>
				{
					lock (ship)
					{
						if (ship.Sim != null)
						{
							return (byte[])null;
						}
						OBNode oBNode = new OBNode();
						App.ObjectBitsSerializer.Write(oBNode, ship);
						byte[] result;
						using (MemoryStream memoryStream = new MemoryStream())
						{
							using (GZipStream stream = new GZipStream(memoryStream, CompressionLevel.Fastest))
							{
								oBNode.WriteTo(stream);
							}
							result = memoryStream.ToArray();
						}
						return result;
					}
				});
			}
			else if (OriginalSpawner.RememberResourcesAndCrew)
			{
				OriginalSpawner.ResourcesMemory = new StoredResourcesMemory(ship, onlyStackable: true);
			}
			sim.Stasis.AddStasisSpawner(OriginalSpawner);
			return false;
		}

		/// <summary>
		/// Called when this SceneComponent has been activated.
		/// This method will be called before events are fired.
		/// </summary>
		protected override void OnComponentActivated()
		{
			Ship.SpecialStasisHandler = this;
			Ship.Metadata.PlayerIndexChanged += OnShipAllegianceChanged;
		}

		/// <summary>
		/// Called when this SceneComponent has been deactivated.
		/// This method will be called before events are fired.
		/// </summary>
		protected override void OnComponentDeactivated()
		{
			Ship.SpecialStasisHandler = null;
			Ship.Metadata.PlayerIndexChanged -= OnShipAllegianceChanged;
		}

		/// <summary>
		/// Called when the attached ship's allegiance has changed.
		/// </summary>
		private void OnShipAllegianceChanged(object? sender, EventArgs e)
		{
			if (Ship.IsJunk || Ship.IsHumanPlayerShip)
			{
				Ship.RemoveSpecialComponent(this);
			}
		}
	}

	private SceneNode? _node;

	private Task<Ship>? _asyncSpawnTask;

	private Task<byte[]?>? _asyncShipDataTask;

	private List<AIStasisModule>? _stasisModules;

	private EventHandler<ValueChangedEventArgs<string>>? e_textChanged;

	/// <summary>
	/// Gets the ship file ID of the ship to spawn.
	/// </summary>
	[Serialize]
	public ID<BuiltinShipRules> ShipID { get; private set; }

	/// <summary>
	/// Gets the file of the ship to spawn.
	/// </summary>
	public ShipFile ShipFile => GameApp.Rules.BuiltinShips[ShipID].File;

	/// <summary>
	/// Gets the binary ship data that can be used to recreate the ship when re-spawning.
	/// This will be null on first spawn and *may* still be null on subsequent spawns if the ship is unmodified and thus doesn't need to be serialized.
	/// </summary>
	[Serialize(Optional = true)]
	public byte[]? ShipData
	{
		get
		{
			return _asyncShipDataTask?.Result;
		}
		private set
		{
			_asyncShipDataTask = ((value != null) ? Task.FromResult(value) : null);
		}
	}

	/// <summary>
	/// Gets or sets the resources that the ship will spawn with when exiting stasis.
	/// If this is not null, it will suppress initialization to max.
	/// </summary>
	[Serialize(Optional = true)]
	public StoredResourcesMemory? ResourcesMemory { get; set; }

	/// <summary>
	/// Gets or sets the type of AI to give to the spawned ship.
	/// </summary>
	[Serialize(Optional = true)]
	public ID<ShipAIRules>? AI
	{
		get;
		set
		{
			if (!(value != field))
			{
				return;
			}
			_stasisModules?.Clear();
			field = value;
			ID<ShipAIRules>? iD = field;
			if (!iD.HasValue)
			{
				return;
			}
			ID<ShipAIRules> id = iD.GetValueOrDefault();
			ShipAIRules rules = GameApp.Rules.ShipAIs[id];
			if (rules.StasisModules.Count > 0)
			{
				if (_stasisModules == null)
				{
					_stasisModules = new List<AIStasisModule>(rules.StasisModules.Count);
				}
				for (int i = 0; i < rules.StasisModules.Count; i++)
				{
					AIStasisModule module = rules.StasisModules[i].CreateModule(AIParameters);
					_stasisModules.Add(module);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the AIParameters to pass to the ship AI when creating it.
	/// </summary>
	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public AIParameters? AIParameters { get; set; }

	/// <summary>
	/// Gets or sets the additional features that should be added to the spawned ship.
	/// </summary>
	[Serialize(Optional = true)]
	public SpawnedShipFeatures Features { get; private init; }

	/// <summary>
	/// Gets or sets whether the spawned ship should be initialized to full ready.
	/// </summary>
	[Serialize(Optional = true)]
	public bool InitToMax { get; set; } = true;

	/// <summary>
	/// Gets or sets whether crew should be spawned inside the spawned ship.
	/// </summary>
	[Serialize(Optional = true)]
	public bool SpawnCrew { get; set; } = true;

	/// <summary>
	/// Gets or sets the random seed used to initialize the ship.
	/// </summary>
	[Serialize(Optional = true)]
	public ulong RandSeed { get; set; }

	/// <summary>
	/// Gets or sets whether the physical state of the ship should be remembered when despawned and restored when respawned.
	/// </summary>
	[Serialize(Optional = true)]
	public bool RememberPhysicalState { get; set; }

	/// <summary>
	/// Gets or sets whether the resources and crew of an unmodified ship will be remembered when despawned and restored when respawned.
	/// </summary>
	[Serialize(Optional = true)]
	public bool RememberResourcesAndCrew { get; set; }

	/// <summary>
	/// Gets or sets the name to use for the spawned ship, or null to use the default name.
	/// </summary>
	[Serialize(Optional = true)]
	public string? OverrideName
	{
		get;
		set
		{
			if (value != field)
			{
				string oldName = ObjectName;
				field = value;
				e_textChanged?.Invoke(this, new ValueChangedEventArgs<string>(oldName, ObjectName));
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount of fame that should be awarded for destroying the spawned ship.
	/// </summary>
	[Serialize(Optional = true)]
	public int Fame { get; set; }

	/// <summary>
	/// Gets or sets the maximum amount of total fame that the player should have after destroying the spawned ship.
	/// </summary>
	[Serialize(Optional = true)]
	public int MaxFame { get; set; }

	/// <summary>
	/// Gets or sets the random fractional health range that each part will be set to.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<float>? RandomHealthRange { get; set; }

	/// <summary>
	/// Gets or sets the types of resources and their chances that may spawn inside the ship's flex tiles.
	/// </summary>
	[Serialize(Optional = true)]
	public List<ResourceTypeLoadoutRules>? ResourceLoadout { get; set; }

	/// <summary>
	/// Gets or sets the labels that should be applied to the spawned ship.
	/// </summary>
	[Serialize(Optional = true)]
	public List<string>? Labels { get; set; }

	/// <summary>
	/// Gets the sort order in which this StasisSpawner should spawn relative to other spawners.
	/// </summary>
	public override int SpawnSortOrder
	{
		get
		{
			if ((Features & SpawnedShipFeatures.Landmark) != 0 || (Features & SpawnedShipFeatures.Station) != 0 || (Features & SpawnedShipFeatures.OperationalStation) != 0)
			{
				return -1;
			}
			return 0;
		}
	}

	/// <summary>
	/// Gets the name of the spawned object.
	/// </summary>
	public override string ObjectName => OverrideName ?? ShipFile.ShipName;

	/// <summary>
	/// Gets the text.
	/// </summary>
	string ITextProvider.Text => ObjectName;

	/// <summary>
	/// Gets the difficulty tier of the spawned object.
	/// </summary>
	public override int? ObjectTier => GameApp.Rules.BuiltinShips[ShipID].Tier;

	/// <summary>
	/// Gets the fame awarded for destroying the spawned object.
	/// </summary>
	public override int ObjectFame => Fame;

	/// <summary>
	/// Gets the maximum amount of total fame that the player should have after destroying the spawned object.
	/// </summary>
	public override int ObjectMaxFame => MaxFame;

	/// <summary>
	/// Gets the allegiance index of the spawned object.
	/// </summary>
	[Serialize(Optional = true, Alias = "PlayerIndex")]
	public override int ObjectAllegiance { get; set; } = -1;

	/// <summary>
	/// Gets whether this spawner supports preloading.
	/// </summary>
	public sealed override bool SupportsPreloading => true;

	/// <summary>
	/// Gets whether this stasis spawner is currently preloaded (or in progress of being preloaded).
	/// </summary>
	public sealed override bool IsPreloaded => _asyncSpawnTask != null;

	/// <summary>
	/// Gets whether this StasisSpawner's StasisUpdate() method should be called while it is active.
	/// If desired, this must be true *before* being added to the SimStasisManager and must not become false until removed.
	/// </summary>
	public override bool EnableStasisUpdating
	{
		get
		{
			List<AIStasisModule> stasisModules = _stasisModules;
			if (stasisModules != null)
			{
				return stasisModules.Count > 0;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the SceneNode, if any, that will be automatically parented into the simulation along with this spawner.
	/// Its location and rotation will also automatically be set to match this spawner.
	/// </summary>
	public override SceneNode? Node => _node;

	/// <summary>
	/// Gets whether this StasisSpawner should be spawned only when it is in precise spawn range.
	/// </summary>
	public override bool UsePreciseSpawnRange => true;

	/// <summary>
	/// Gets or sets the tags for other spawners to use.
	/// </summary>
	[Serialize(Optional = true)]
	public HashSet<ID<SimObjectSpawner>>? Tags { get; set; }

	/// <summary>
	/// Invoked when the value of the Text property has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<string>>? ITextProvider.TextChanged
	{
		add
		{
			e_textChanged = (EventHandler<ValueChangedEventArgs<string>>)Delegate.Combine(e_textChanged, value);
		}
		remove
		{
			e_textChanged = (EventHandler<ValueChangedEventArgs<string>>)Delegate.Remove(e_textChanged, value);
		}
	}

	/// <summary>
	/// Creates a new StasisShipSpawner.
	/// </summary>
	public StasisShipSpawner(SimRoot sim, ID<BuiltinShipRules> shipID, Vector2 loc, SpawnedShipFeatures features, ulong randSeed, HashSet<ID<SimObjectSpawner>>? spawnTags = null)
		: base(loc)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		ShipID = shipID;
		Features = features;
		RandSeed = randSeed;
		Tags = ((spawnTags != null) ? new HashSet<ID<SimObjectSpawner>>(spawnTags) : null);
		CreateComponents(sim);
	}

	/// <summary>
	/// Reads a new StasisShipSpawner from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected StasisShipSpawner(GenericSerialReader reader)
		: base(reader)
	{
		if (!GameApp.Rules.BuiltinShips.HasShip(ShipID))
		{
			throw new DeserializeAsNullException();
		}
		SimRoot sim = SerialState.CurrentOperation.GetCustomObject<SimRoot>();
		CreateComponents(sim);
		if (Node != null)
		{
			foreach (SceneComponent sc in Node.Components)
			{
				string path = sc.GetType().Name;
				reader.TryReadContentFromPath(path, sc);
			}
		}
		if (_stasisModules == null)
		{
			return;
		}
		Dictionary<Type, int> moduleTypeCounts = new Dictionary<Type, int>();
		foreach (AIStasisModule sm in _stasisModules)
		{
			Type moduleType = sm.GetType();
			moduleTypeCounts.TryGetValue(moduleType, out var count);
			string name = $"{moduleType.Name}_{count}";
			if (reader.TryGetReaderForPath(name, out GenericSerialReader smReader))
			{
				sm.ReadFrom(smReader);
			}
			moduleTypeCounts[moduleType] = count + 1;
		}
	}

	/// <summary>
	/// Creates the special stasis components for this spawner, if any.
	/// </summary>
	private void CreateComponents(SimRoot sim)
	{
		bool isFtlPoint = (Features & SpawnedShipFeatures.FtlPoint) != 0;
		if ((Features & SpawnedShipFeatures.Station) != 0 || (Features & SpawnedShipFeatures.OperationalStation) != 0)
		{
			BuiltinShipRules bsr = GameApp.Rules.BuiltinShips[ShipID];
			_AddComponent(new StasisSpaceStation(this, this, bsr.StasisLandmarkIcons, isFtlPoint)
			{
				IsDiscovered = ((Features & SpawnedShipFeatures.HideUntilDiscovered) == 0),
				IsOperating = ((Features & SpawnedShipFeatures.OperationalStation) != 0)
			});
		}
		else if ((Features & SpawnedShipFeatures.Landmark) != 0)
		{
			BuiltinShipRules bsr2 = GameApp.Rules.BuiltinShips[ShipID];
			_AddComponent(new StasisLandmark(this, this, bsr2.StasisLandmarkIcons, isFtlPoint)
			{
				IsDiscovered = ((Features & SpawnedShipFeatures.HideUntilDiscovered) == 0)
			});
		}
		void _AddComponent(SceneComponent sc)
		{
			if (_node == null)
			{
				_node = new SceneNode
				{
					Location = Location,
					Rotation = Direction
				};
			}
			_node.Components.Add(sc);
		}
	}

	/// <summary>
	/// Gets the integrity hash for this StasisSpawner.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		ShipID.GetIntegrityHash(iHash);
		AI.GetValueOrDefault().GetIntegrityHash(iHash);
		if (AIParameters != null)
		{
			AIParameters.GetIntegrityHash(iHash);
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
		Features.GetIntegrityHash(iHash);
		ObjectAllegiance.GetIntegrityHash(iHash);
		InitToMax.GetIntegrityHash(iHash);
		SpawnCrew.GetIntegrityHash(iHash);
		Fame.GetIntegrityHash(iHash);
		MaxFame.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this spawner.
	/// </summary>
	public void Dispose()
	{
		if (_asyncSpawnTask != null)
		{
			CancelPreload();
		}
	}

	/// <summary>
	/// *Might* be called sometime before Spawn() is called to pre-load the spawned object in the background.
	/// The SupportsPreloading property must be overridden to return true.
	/// </summary>
	public sealed override void Preload(SimRoot sim)
	{
		_asyncSpawnTask = sim.Game.SingleThreadTaskQueue.Run((ThreadedTaskQueue _) => LoadSpawnShip(sim));
	}

	/// <summary>
	/// Can be called sometime after Preload() to free any preloaded data if the object isn't actually going to be spawned soon.
	/// The SupportsPreloading property must be overridden to return true.
	/// </summary>
	public override async void CancelPreload()
	{
		Task<Ship> task = _asyncSpawnTask;
		_asyncSpawnTask = null;
		Ship ship = await task;
		lock (ship)
		{
			ship.Dispose();
		}
	}

	/// <summary>
	/// Spawns the object into the specified simulation.
	/// </summary>
	public override void Spawn(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		bool initSpawn = ShipData == null && ResourcesMemory == null;
		Ship ship = _asyncSpawnTask?.Result ?? LoadSpawnShip(sim);
		_asyncSpawnTask = null;
		ShipData = null;
		ResourcesMemory = null;
		lock (ship)
		{
			ship.WorldRotation = Direction - (float)ship.FlightDirection;
			ship.WorldCenter = ShipSpawner.GetSpawnLocation(sim, Location, ship.WorldBoundingRadius, sim.Rand);
			ship.Tags = ((Tags != null) ? new HashSet<ID<SimObjectSpawner>>(Tags) : null);
			ship.Metadata.PlayerIndex = ObjectAllegiance;
			sim.Ships.Add(ship);
			if (ReservedObjectID == default(ObjectID))
			{
				ReservedObjectID = ship.UniqueID;
			}
			if (initSpawn)
			{
				if (ResourceLoadout != null)
				{
					ShipSpawner.AddResourceLoadout(ship, ResourceLoadout, RandSeed);
				}
				else
				{
					ShipSpawner.SimulateTrading(ship, Features, sim);
				}
			}
			sim.Mode.OnShipSpawned(ship, initSpawn);
			if (_stasisModules != null)
			{
				bool alreadyActioned = false;
				for (int i = _stasisModules.Count - 1; i >= 0; i--)
				{
					alreadyActioned = _stasisModules[i].OnLeavingStasis(ship, this, alreadyActioned) | alreadyActioned;
				}
			}
			if (ship.SpecialStasisHandler == null)
			{
				ship.AddSpecialComponent(new StasisHandler(this));
			}
			if (Node != null)
			{
				foreach (SpecialShipComponent ssc in ship.SpecialComponents)
				{
					ssc.CopyFromStasisComponents(Node.Components);
				}
			}
			if (Fame > 0 && sim.Mode is CareerSimModeManager mode)
			{
				mode.SetShipFameInfo(ship, Fame, MaxFame);
			}
			OnShipSpawned(ship);
		}
	}

	/// <summary>
	/// Returns the first AIStasisModule of the specified type, if any.
	/// </summary>
	public TModule? GetStasisModule<TModule>() where TModule : AIStasisModule
	{
		List<AIStasisModule>? stasisModules = _stasisModules;
		if (stasisModules == null)
		{
			return null;
		}
		return stasisModules.OfType<TModule>().FirstOrDefault();
	}

	/// <summary>
	/// If EnableStasisUpdating is true, then this will be called every stasis tick while active in the SimStasisManager.
	/// </summary>
	public override void StasisUpdate(SimRoot sim, Time interval)
	{
		int i = _stasisModules.Count - 1;
		while (i >= 0 && !_stasisModules[i].StasisUpdate(sim, this, AIParameters, interval))
		{
			i--;
		}
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		if (Node != null)
		{
			foreach (SceneComponent sc in Node.Components)
			{
				writer.WriteToPath(sc.GetType().Name, sc);
			}
		}
		if (_stasisModules == null)
		{
			return;
		}
		Dictionary<Type, int> moduleTypeCounts = new Dictionary<Type, int>();
		foreach (AIStasisModule sm in _stasisModules)
		{
			Type moduleType = sm.GetType();
			moduleTypeCounts.TryGetValue(moduleType, out var count);
			string name = $"{moduleType.Name}_{count}";
			sm.WriteTo(writer.GetWriterForPath(name));
			moduleTypeCounts[moduleType] = count + 1;
		}
	}

	/// <summary>
	/// Loads the ship to spawn, either from the ship file or from the serialized ship data.
	/// </summary>
	private Ship LoadSpawnShip(SimRoot sim)
	{
		Ship ship = null;
		byte[] data = ShipData;
		if (data != null)
		{
			try
			{
				using MemoryStream stream = new MemoryStream(data);
				using MemoryStream decompressed = stream.DecompressGzip();
				OBNode node = new OBNode(decompressed);
				ship = App.ObjectBitsSerializer.Read<Ship>(node);
			}
			catch (Exception ex)
			{
				Logger.LogError(ex.ToString());
			}
		}
		if (ship == null)
		{
			ship = ShipFile.LoadFullShip(ObjectAllegiance, blueprintsOnly: false, centerOnZero: false, SpawnCrew && ResourcesMemory == null, initializeToMax: false, builtByPlayer: false, RandSeed, ReservedObjectID);
			if (OverrideName != null)
			{
				ship.Metadata.PlainShipName = OverrideName;
			}
			ShipSpawner.AddFeatures(ship, Features);
			ShipSpawner.SetRandomHealth(ship, RandomHealthRange, RandSeed);
			if (InitToMax)
			{
				ship.InitializeToMax(fillResources: true, teleportCrew: false);
			}
			if (ResourcesMemory != null)
			{
				ResourcesMemory.RestoreResources(ship);
			}
			if (InitToMax || ResourceLoadout != null)
			{
				ship.InitializeToMax(fillResources: false);
			}
			ID<ShipAIRules>? aI = AI;
			if (aI.HasValue)
			{
				ID<ShipAIRules> ai = aI.GetValueOrDefault();
				ship.AI = new ShipAI(GameApp.Rules.ShipAIs[ai], AIParameters);
			}
		}
		if (Labels != null)
		{
			foreach (string label in Labels)
			{
				ship.AddLabel(label);
			}
		}
		return ship;
	}

	/// <summary>
	/// Called when the specified ship has been spawned.
	/// </summary>
	protected virtual void OnShipSpawned(Ship ship)
	{
	}

	/// <summary>
	/// Called when the specified ship is about to be "despawned" and converted back into a stasis spawner.
	/// </summary>
	protected virtual void OnShipDespawning(Ship ship)
	{
	}

	/// <summary>
	/// Returns whether the specified ship has been altered in a way that requires it be serialized instead of spawned from scratch.
	/// </summary>
	protected virtual bool IsShipAltered(Ship ship)
	{
		if (!ship.PhysicalMatchesBlueprints)
		{
			return true;
		}
		Range<float>? randomHealthRange = RandomHealthRange;
		if (randomHealthRange.HasValue)
		{
			Range<float> rhr = randomHealthRange.GetValueOrDefault();
			foreach (Part part in ship.Parts)
			{
				int min = Mathx.Max((int)((float)part.Rules.MaxHealth * rhr.Min), 1);
				int max = Mathx.Min((int)((float)part.Rules.MaxHealth * rhr.Max), part.Rules.MaxHealth);
				if (part.Health < min || part.Health > max)
				{
					return true;
				}
			}
		}
		else if (ship.NeedsPhysicalRepairs)
		{
			return true;
		}
		if (SpawnCrew)
		{
			if (ship.Crew.Assigned.Count < ship.Crew.TotalCrewCapacity)
			{
				return true;
			}
		}
		else if (ship.Crew.Assigned.Count > 0)
		{
			return true;
		}
		return false;
	}
}
