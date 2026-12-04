using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Career;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Halfling;
using Halfling.Geometry;
using Halfling.Logging;
using Halfling.ObjectBits;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Simulation.Stasis;

/// <summary>
/// Manages moving ships and other objects to and from "stasis" state.
/// </summary>
internal class SimStasisManager : SimComponent, Nugget.ISimStasisManagerMembers, IReadOnlyCollection<StasisSpawner>, IEnumerable<StasisSpawner>, IEnumerable
{
	/// <summary>
	/// Contains members of StasisSpawner that should only be called by SimStasisManager.
	/// </summary>
	public interface IStasisSpawnerMembers
	{
		/// <summary>
		/// Called when this StasisSpawner is added to stasis in the specified simulation.
		/// </summary>
		void OnAddedToStasis(SimRoot sim);

		/// <summary>
		/// Called when this StasisSpawner is removed from stasis in the specified simulation.
		/// </summary>
		void OnRemovedFromStasis(SimRoot sim);
	}

	/// <summary>
	/// Stores a ship in serialized binary form while in stasis.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[TrackMultipleReferences]
	public class SerializedStasisShip : StasisSpawner, IDisposable
	{
		[Serialize(Optional = true)]
		private readonly int? _shipTier;

		[Serialize(Optional = true)]
		private readonly int _shipFame;

		[Serialize(Optional = true)]
		private readonly int _shipMaxFame;

		[Serialize(Optional = true)]
		private int _shipAllegiance = -1;

		private Task<byte[]> _asyncShipDataTask;

		private Task<Ship?>? _asyncSpawnTask;

		private List<AIStasisModule>? _stasisModules;

		/// <summary>
		/// Gets the binary ship data that can be used to recreate the ship.
		/// </summary>
		[Serialize]
		public byte[] ShipData
		{
			get
			{
				return _asyncShipDataTask.Result;
			}
			private set
			{
				_asyncShipDataTask = Task.FromResult(value);
			}
		}

		/// <summary>
		/// Gets or sets the type of AI type of the ship.
		/// (This is only used to create the stasis modules.)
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
		/// Gets the name of the spawned object.
		/// </summary>
		[field: Serialize(Optional = true)]
		public override string? ObjectName { get; }

		/// <summary>
		/// Gets the difficulty tier of the spawned object.
		/// </summary>
		public override int? ObjectTier => _shipTier;

		/// <summary>
		/// Gets the fame awarded for destroying the spawned object.
		/// </summary>
		public override int ObjectFame => _shipFame;

		/// <summary>
		/// Gets the maximum amount of total fame that the player should have after destroying the spawned object.
		/// </summary>
		public override int ObjectMaxFame => _shipMaxFame;

		/// <summary>
		/// Gets the allegiance index of the spawned object.
		/// </summary>
		public override int ObjectAllegiance
		{
			get
			{
				return _shipAllegiance;
			}
			set
			{
				_shipAllegiance = value;
			}
		}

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
		/// Gets whether this StasisSpawner should be spawned only when it is in precise spawn range.
		/// </summary>
		public override bool UsePreciseSpawnRange => true;

		public HashSet<ID<SimObjectSpawner>>? Tags { get; set; }

		/// <summary>
		/// Creates a SerializedStasisShip for the specified ship.
		/// </summary>
		public SerializedStasisShip(Ship ship, SimRoot sim)
			: base(ship.DetWorldCenter)
		{
			_asyncSpawnTask = Task.FromResult(ship);
			ReservedObjectID = ship.UniqueID;
			ObjectName = ship.Metadata.PlainShipName;
			_shipAllegiance = ship.Metadata.PlayerIndex;
			Tags = ((ship.Tags != null) ? new HashSet<ID<SimObjectSpawner>>(ship.Tags) : null);
			ObjectAllegiance = ship.Metadata.PlayerIndex;
			if (ship.SpecialStasisHandler is StasisShipSpawner.StasisHandler handler)
			{
				_shipTier = GameApp.Rules.BuiltinShips[handler.OriginalSpawner.ShipID].Tier;
			}
			if (sim.Mode is CareerSimModeManager mode)
			{
				mode.GetShipFameInfo(ship, out _shipFame, out _shipMaxFame, applyDifficultyScaling: false);
			}
			if (ship.AI != null)
			{
				AI = ship.AI.Rules.ID;
				AIParameters = ship.AI.Parameters;
			}
			if (_stasisModules != null)
			{
				bool alreadyActioned = false;
				for (int i = _stasisModules.Count - 1; i >= 0; i--)
				{
					alreadyActioned = _stasisModules[i].OnEnteringStasis(ship, this, sim, alreadyActioned) | alreadyActioned;
				}
			}
			_asyncShipDataTask = Task.Run(() =>
			{
				lock (ship)
				{
					if (ship.Sim != null)
					{
						return Array.Empty<byte>();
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

		/// <summary>
		/// Reads a new SerializedStasisShip from the specified reader.
		/// </summary>
		[GenericConstructor]
		protected SerializedStasisShip(GenericSerialReader reader)
			: base(reader)
		{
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
		/// Gets the integrity hash for this StasisSpawner.
		/// </summary>
		public override void GetIntegrityHash(IntegrityHash iHash)
		{
			base.GetIntegrityHash(iHash);
			(_shipTier ?? int.MinValue).GetIntegrityHash(iHash);
			_shipFame.GetIntegrityHash(iHash);
			_shipMaxFame.GetIntegrityHash(iHash);
			_shipAllegiance.GetIntegrityHash(iHash);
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
			_asyncSpawnTask = sim.Game.SingleThreadTaskQueue.Run((ThreadedTaskQueue _) => LoadShip(sim));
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
			if (ship != null)
			{
				lock (ship)
				{
					ship.Dispose();
				}
			}
		}

		/// <summary>
		/// Spawns the object into the specified simulation.
		/// </summary>
		public override void Spawn(SimRoot sim)
		{
			Ship ship = _asyncSpawnTask?.Result ?? LoadShip(sim);
			if (ship == null)
			{
				return;
			}
			lock (ship)
			{
				_asyncSpawnTask = null;
				ship.WorldRotation = Direction - (float)ship.FlightDirection;
				ship.WorldCenter = Location;
				ship.Tags = ((Tags != null) ? new HashSet<ID<SimObjectSpawner>>(Tags) : null);
				sim.Ships.Add(ship, giveDefaultCommand: false, reseedShipRand: false);
				ship.Metadata.PlayerIndex = ObjectAllegiance;
				if (_stasisModules != null)
				{
					bool alreadyActioned = false;
					for (int i = _stasisModules.Count - 1; i >= 0; i--)
					{
						alreadyActioned = _stasisModules[i].OnLeavingStasis(ship, this, alreadyActioned) | alreadyActioned;
					}
				}
			}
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
		/// Loads the ship from the data.
		/// </summary>
		private Ship? LoadShip(SimRoot sim)
		{
			try
			{
				using MemoryStream stream = new MemoryStream(ShipData);
				using MemoryStream decompressed = stream.DecompressGzip();
				OBNode node = new OBNode(decompressed);
				using (SerialState.BeginOperation())
				{
					SerialState.CurrentOperation.SetCustomObject(sim);
					return App.ObjectBitsSerializer.Read<Ship>(node);
				}
			}
			catch (Exception ex)
			{
				Logger.LogError(ex.ToString());
				return null;
			}
		}
	}

	/// <summary>
	/// Stores information about a resource nugget while in stasis.
	/// </summary>
	private class StasisNugget : StasisSpawner, SimNuggetManager.INuggetDotInfo
	{
		[Serialize]
		private readonly ID<ResourceRules> _resourceType;

		[Serialize]
		private readonly int _quantity;

		/// <summary>
		/// Gets whether this StasisSpawner should be spawned only when it is in precise spawn range.
		/// </summary>
		public override bool UsePreciseSpawnRange => false;

		Vector2 SimNuggetManager.INuggetDotInfo.Location
		{
			get
			{
				return Location;
			}
			set
			{
				Location = value;
			}
		}

		/// <summary>
		/// Gets or sets the index of this nugget within the dot batch
		/// </summary>
		int SimNuggetManager.INuggetDotInfo.DotBatchIndex
		{
			get;
			set
			{
				field = value;
			}
		} = -1;

		/// <summary>
		/// Gets or sets if this nugget has been scanned, and therefor would have its dot revealed
		/// </summary>
		[field: Serialize(Optional = true, Alias = "IsScanned")]
		[field: PortableHash]
		bool SimNuggetManager.INuggetDotInfo.IsScanned
		{
			get;
			set
			{
				field = value;
			}
		}

		/// <summary>
		/// Gets or sets the rarity of this nugget within its dot render batch.
		/// </summary>
		ID<ResourceRarity> SimNuggetManager.INuggetDotInfo.ResourceRarity => GameApp.Rules.GetResourceRules(_resourceType).Rarity;

		/// <summary>
		/// Creates a StasisNugget for the specified nugget.
		/// </summary>
		public StasisNugget(Nugget n)
			: base(n.DetWorldLocation)
		{
			Direction = n.Rotation;
			ReservedObjectID = n.UniqueID;
			_resourceType = n.ResourceType;
			_quantity = n.Quantity;
			((SimNuggetManager.INuggetDotInfo)this).IsScanned = ((SimNuggetManager.INuggetDotInfo)n).IsScanned;
		}

		[GenericConstructor]
		protected StasisNugget(GenericSerialReader reader)
			: base(reader)
		{
		}

		/// <summary>
		/// Spawns the object into the specified simulation.
		/// </summary>
		public override void Spawn(SimRoot sim)
		{
			ID<ResourceRules> resourceType = _resourceType;
			int quantity = _quantity;
			Vector2 location = Location;
			Direction direction = Direction;
			ObjectID reservedObjectID = ReservedObjectID;
			Nugget n = new Nugget(resourceType, quantity, location, direction, NuggetFlags.None, default, default, reservedObjectID);
			((SimNuggetManager.INuggetDotInfo)n).IsScanned = ((SimNuggetManager.INuggetDotInfo)this).IsScanned;
			sim.Nuggets.AddNugget(n);
		}

		protected override void OnAddedToStasis(SimRoot sim)
		{
			base.OnAddedToStasis(sim);
			sim.Nuggets.AddStasisNugget(this);
		}

		protected override void OnRemovedFromStasis(SimRoot sim)
		{
			base.OnRemovedFromStasis(sim);
			sim.Nuggets.RemoveStasisNugget(this);
		}
	}

	/// <summary>
	/// Stores a resource nugget in serialized binary form while in stasis.
	/// This class is obsolete and is only used when loading old saves. Use StasisNugget instead.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[TrackMultipleReferences]
	[Obsolete]
	private class SerializedStasisNugget : StasisSpawner
	{
		[Serialize]
		private readonly byte[] _nuggetData;

		/// <summary>
		/// Gets whether this StasisSpawner should be spawned only when it is in precise spawn range.
		/// </summary>
		public override bool UsePreciseSpawnRange => false;

		/// <summary>
		/// Creates a SerializedStasisNugget for the specified nugget.
		/// </summary>
		public SerializedStasisNugget(Nugget n)
			: base(n.DetWorldLocation)
		{
			ReservedObjectID = n.UniqueID;
			OBNode node = new OBNode();
			App.ObjectBitsSerializer.Write(node, n);
			using MemoryStream stream = new MemoryStream();
			node.WriteTo(stream);
			_nuggetData = stream.ToArray();
		}

		/// <summary>
		/// Spawns the object into the specified simulation.
		/// </summary>
		public override void Spawn(SimRoot sim)
		{
			using MemoryStream stream = new MemoryStream(_nuggetData);
			OBNode node = new OBNode(stream);
			Nugget n = App.ObjectBitsSerializer.Read<Nugget>(node);
			sim.Nuggets.AddNugget(n);
		}
	}

	/// <summary>
	/// Stores a point near which spawners should start preloading.
	/// </summary>
	private class TemporaryPreloadPoint : IDisposable
	{
		private readonly SimStasisManager _stasis;

		public Vector2 WorldLoc { get; }

		public TemporaryPreloadPoint(SimStasisManager stasis, Vector2 worldLoc)
		{
			if (stasis == null)
			{
				throw new ArgumentNullException("stasis");
			}
			_stasis = stasis;
			WorldLoc = worldLoc;
		}

		public void Dispose()
		{
			_stasis._temporaryPreloadPoints.Remove(this);
		}
	}

	/// <summary>
	/// Stores a point near which objects should be forced to spawn.
	/// </summary>
	private class TemporaryRootLoc : IDisposable
	{
		private readonly SimStasisManager _stasis;

		public Vector2 WorldLoc { get; }

		public TemporaryRootLoc(SimStasisManager stasis, Vector2 worldLoc)
		{
			if (stasis == null)
			{
				throw new ArgumentNullException("stasis");
			}
			_stasis = stasis;
			WorldLoc = worldLoc;
		}

		public void Dispose()
		{
			_stasis._tempRootLocs.Remove(this);
		}
	}

	private readonly List<Vector2> _rootLocs = new List<Vector2>();

	private readonly Dictionary<IntVector2, TempList<StasisSpawner>> _stasisSpawners = new Dictionary<IntVector2, TempList<StasisSpawner>>();

	private readonly Dictionary<ObjectID, StasisSpawner> _stasisSpawnersByID = new Dictionary<ObjectID, StasisSpawner>();

	private readonly Dictionary<IntVector2, TempList<StasisSpawner>> _preLoadableStasisSpawners = new Dictionary<IntVector2, TempList<StasisSpawner>>();

	private readonly HashSet<StasisSpawner> _preloadedStasisSpawners = new HashSet<StasisSpawner>();

	private readonly List<StasisSpawner> _updateableStasisSpawners = new List<StasisSpawner>();

	private readonly SortedDictionary<IntVector2, List<Nugget>> _nuggetsByCell = new SortedDictionary<IntVector2, List<Nugget>>();

	private readonly List<TemporaryPreloadPoint> _temporaryPreloadPoints = new List<TemporaryPreloadPoint>();

	private readonly List<TemporaryRootLoc> _tempRootLocs = new List<TemporaryRootLoc>();

	private readonly HashSet<ObjectID> _registeredSpawnerIDs = new HashSet<ObjectID>();

	private Time _timeUntilNextUpdate;

	private bool _addingNuggetsToStasis;

	/// <summary>
	/// Gets the simulation rules.
	/// </summary>
	public SimRules Rules => Sim.Rules;

	/// <summary>
	/// Gets the count for the IReadOnlyCollection iterator
	/// </summary>
	public int Count => _stasisSpawnersByID.Count;

	/// <summary>
	/// Gets the StasisSpawner that matches the specified ID, or null if there is none.
	/// </summary>
	public StasisSpawner? this[ObjectID id]
	{
		get
		{
			_stasisSpawnersByID.TryGetValue(id, out StasisSpawner spawner);
			return spawner;
		}
	}

	/// <summary>
	/// Invoked when a StasisSpawner whose ID was registered via RegisterSpawnerEvents() is added to the simulation.
	/// </summary>
	public event EventHandler<StasisSpawner>? RegisteredSpawnerAdded;

	/// <summary>
	/// Invoked when a StasisSpawner whose ID was registered via RegisterSpawnerEvents() is removed from the simulation.
	/// </summary>
	public event EventHandler<StasisSpawner>? RegisteredSpawnerRemoved;

	/// <summary>
	/// Creates the SimStasisManager for the specified SimRoot.
	/// </summary>
	public SimStasisManager(SimRoot sim)
		: base(sim)
	{
		FixedUpdateBucket = 13;
		SelfActive = false;
		sim.Components.Add(this);
	}

	/// <summary>
	/// Writes the current state of the game's stasis objects to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		List<StasisSpawner> stasisSpawners = new List<StasisSpawner>(_stasisSpawners.Values.SelectMany((TempList<StasisSpawner> l) => l));
		writer.WriteToPath("StasisSpawners", stasisSpawners);
	}

	/// <summary>
	/// Reads the current state of the game's stasis objects from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		if (!reader.TryReadFromPath<List<StasisSpawner>>("StasisSpawners", out var stasisSpawners))
		{
			return;
		}
		foreach (StasisSpawner spawner in stasisSpawners)
		{
			if (spawner != null)
			{
				AddStasisSpawner(spawner);
			}
		}
	}

	/// <summary>
	/// Adds the specified StasisSpawner such that a spawn will be triggered once the cell containing the spawner's
	/// location is activated by the player.
	/// </summary>
	public void AddStasisSpawner(StasisSpawner spawner)
	{
		if (spawner == null)
		{
			throw new ArgumentNullException("spawner");
		}
		while (spawner.ReservedObjectID == default(ObjectID) || !Sim.IsObjectIDAvailable(spawner.ReservedObjectID))
		{
			spawner.ReservedObjectID = ObjectID.NewRandom(Sim.Rand);
		}
		_stasisSpawnersByID.Add(spawner.ReservedObjectID, spawner);
		IntVector2 cell = GetCell(spawner.Location);
		if (!_stasisSpawners.TryGetValue(cell, out TempList<StasisSpawner> list))
		{
			_stasisSpawners.Add(cell, list = TempList<StasisSpawner>.Alloc());
		}
		list.Add(spawner);
		if (spawner.SupportsPreloading)
		{
			if (spawner.IsPreloaded)
			{
				_preloadedStasisSpawners.Add(spawner);
			}
			else
			{
				if (!_preLoadableStasisSpawners.TryGetValue(cell, out list))
				{
					_preLoadableStasisSpawners.Add(cell, list = TempList<StasisSpawner>.Alloc());
				}
				list.Add(spawner);
			}
		}
		if (spawner.EnableStasisUpdating)
		{
			_updateableStasisSpawners.Add(spawner);
		}
		if (spawner.Node != null)
		{
			Sim.Children.Add(spawner.Node);
		}
		spawner.LocationChanged += OnStasisSpawnerLocationChanged;
		((IStasisSpawnerMembers)spawner).OnAddedToStasis(Sim);
		if (RegisteredSpawnerAdded != null && _registeredSpawnerIDs.Contains(spawner.ReservedObjectID))
		{
			RegisteredSpawnerAdded(this, spawner);
		}
	}

	/// <summary>
	/// Removes the specified StasisSpawner such that it will no longer trigger a spawn.
	/// </summary>
	public void RemoveStasisSpawner(StasisSpawner spawner)
	{
		if (spawner == null)
		{
			throw new ArgumentNullException("spawner");
		}
		IntVector2 cell = GetCell(spawner.Location);
		if (!_stasisSpawners.TryGetValue(cell, out TempList<StasisSpawner> list) || !list.Remove(spawner))
		{
			return;
		}
		if (list.Count == 0)
		{
			_stasisSpawners.Remove(cell);
			list.Dispose();
		}
		spawner.LocationChanged -= OnStasisSpawnerLocationChanged;
		if (spawner.EnableStasisUpdating)
		{
			bool removed = _updateableStasisSpawners.Remove(spawner);
		}
		if (spawner.SupportsPreloading)
		{
			TempList<StasisSpawner> preloadableList;
			if (_preloadedStasisSpawners.Remove(spawner))
			{
				spawner.CancelPreload();
			}
			else if (!_preLoadableStasisSpawners.TryGetValue(cell, out preloadableList) || !preloadableList.Remove(spawner))
			{
				throw new InvalidOperationException("The specified StasisSpawner supports preloading but was not in either the pre-loadable or preloaded lists.");
			}
		}
		if (spawner.ReservedObjectID != default(ObjectID))
		{
			bool removed2 = _stasisSpawnersByID.Remove(spawner.ReservedObjectID);
		}
		if (spawner.Node != null)
		{
			bool removed3 = Sim.Children.Remove(spawner.Node);
		}
		((IStasisSpawnerMembers)spawner).OnRemovedFromStasis(Sim);
		if (RegisteredSpawnerRemoved != null && _registeredSpawnerIDs.Contains(spawner.ReservedObjectID))
		{
			RegisteredSpawnerRemoved(this, spawner);
		}
	}

	/// <summary>
	/// The RegisteredSpawnerAdded and RegisteredSpawnerRemoved events will be invoked whenever a spawner with the specified ID is added to or removed from stasis.
	/// </summary>
	public void RegisterSpawnerID(ObjectID id)
	{
		_registeredSpawnerIDs.Add(id);
	}

	/// <summary>
	/// The RegisteredSpawnerAdded and RegisteredSpawnerRemoved events will no longer be invoked for spawners with the specified ID.
	/// </summary>
	public void UnregisterSpawnerID(ObjectID id)
	{
		_registeredSpawnerIDs.Remove(id);
	}

	/// <summary>
	/// Instructs stasis spawners near the specified point to start preloading.
	/// The returned object should be disposed when preloading should stop.
	/// </summary>
	public IDisposable StartPreloadingNear(Vector2 point)
	{
		TemporaryPreloadPoint tpp = new TemporaryPreloadPoint(this, point);
		_temporaryPreloadPoints.Add(tpp);
		return tpp;
	}

	/// <summary>
	/// Forces objects to spawn near the specified point until the returned object is disposed.
	/// </summary>
	public IDisposable ForceSpawnsNear(Vector2 point)
	{
		TemporaryRootLoc trl = new TemporaryRootLoc(this, point);
		_tempRootLocs.Add(trl);
		if (IsActive)
		{
			UpdateStasis();
		}
		return trl;
	}

	/// <summary>
	/// Returns whether the specified ObjectID is being used by any objects in stasis.
	/// </summary>
	public bool IsObjectIDInStasis(ObjectID id)
	{
		return _stasisSpawnersByID.ContainsKey(id);
	}

	/// <summary>
	/// Returns whether there are any StasisSpawners within the specified area, optionally satisfying the specified condition.
	/// </summary>
	public bool DetHasSpawnersWithin<TShape>(TShape area, Predicate<StasisSpawner>? condition = null) where TShape : IBounded2D, IShapeMethods<Vector2>
	{
		Rect bounds = area.BoundingRect;
		IntVector2 tl = GetCell(bounds.TopLeftCorner);
		IntVector2 br = GetCell(bounds.BottomRightCorner);
		for (int y = tl.Y; y <= br.Y; y++)
		{
			for (int x = tl.X; x <= br.X; x++)
			{
				IntVector2 cell = new IntVector2(x, y);
				if (!_stasisSpawners.TryGetValue(cell, out TempList<StasisSpawner> list))
				{
					continue;
				}
				for (int i = 0; i < list.Count; i++)
				{
					StasisSpawner ss = list[i];
					scoped ref TShape reference = ref area;
					TShape val = default;
					if (val == null)
					{
						val = reference;
						reference = ref val;
					}
					Vector2 s = ss.Location;
					if (reference.Contains(in s) && (condition == null || condition(list[i])))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether an object spawned at the specified location should spawn directly into stasis.
	/// </summary>
	public bool ShouldSpawnIntoStasis(Vector2 loc)
	{
		float sqrRange = Rules.StasisLiveRange.Squared();
		for (int i = 0; i < _rootLocs.Count; i++)
		{
			if (loc.DistanceSquaredTo(_rootLocs[i]) < sqrRange)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the StasisSpawners currently in the game.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return _stasisSpawnersByID.Values.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the StasisSpawners currently in the game.
	/// </summary>
	public IEnumerator<StasisSpawner> GetEnumerator()
	{
		return _stasisSpawnersByID.Values.GetEnumerator();
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated()
	{
		foreach (Nugget n in Sim.Nuggets)
		{
			OnNuggetAdded(null, n);
		}
		Sim.Nuggets.NuggetAdded += OnNuggetAdded;
		Sim.Nuggets.NuggetRemoved += OnNuggetRemoved;
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Sim.Nuggets.NuggetAdded -= OnNuggetAdded;
		Sim.Nuggets.NuggetRemoved -= OnNuggetRemoved;
		_nuggetsByCell.Clear();
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_timeUntilNextUpdate -= fixedUpdater.Interval;
		if (_timeUntilNextUpdate <= Time.Zero)
		{
			UpdateStasis();
			_timeUntilNextUpdate = Mathx.Max(_timeUntilNextUpdate + Rules.StasisUpdateInterval, 0.0);
		}
	}

	/// <summary>
	/// Updates the stasis states of all ships and spawners in the simulation.
	/// </summary>
	/// <exception cref="T:System.Exception"></exception>
	private void UpdateStasis()
	{
		Sim.Nebulas.StasisPathfindsThisTick = 0;
		for (int i = 0; i < _updateableStasisSpawners.Count; i++)
		{
			_updateableStasisSpawners[i].StasisUpdate(Sim, Rules.StasisUpdateInterval);
		}
		TempDictionary<IntVector2, TempList<Ship>> shipsToStasis = null;
		TempHashSet<IntVector2> liveCells = TempHashSet<IntVector2>.Alloc();
		TempHashSet<IntVector2> preloadableCells;
		try
		{
			preloadableCells = TempHashSet<IntVector2>.Alloc();
			try
			{
				_rootLocs.Clear();
				for (int j = 0; j < _tempRootLocs.Count; j++)
				{
					_AddRootLoc(_tempRootLocs[j].WorldLoc);
				}
				for (int k = 0; k < Sim.Ships.Count; k++)
				{
					Ship ship = Sim.Ships[k];
					switch (Sim.Mode.GetShipStasisMode(ship))
					{
					case StasisMode.Normal:
					{
						IntVector2 shipCell = GetCell(ship);
						if (!liveCells.Contains(shipCell))
						{
							if (shipsToStasis == null)
							{
								shipsToStasis = TempDictionary<IntVector2, TempList<Ship>>.Alloc();
							}
							if (!shipsToStasis.TryGetValue(shipCell, out TempList<Ship> list))
							{
								shipsToStasis.Add(shipCell, list = TempList<Ship>.Alloc());
							}
							list.Add(ship);
						}
						break;
					}
					case StasisMode.Root:
						_AddRootLoc(ship.DetWorldCenter);
						break;
					default:
						throw new Exception("Unknown StasisMode.");
					case StasisMode.Exempt:
						break;
					}
				}
				for (int l = 0; l < _temporaryPreloadPoints.Count; l++)
				{
					preloadableCells.Add(GetCell(_temporaryPreloadPoints[l].WorldLoc));
				}
				IntVector2 key;
				if (shipsToStasis != null)
				{
					foreach (KeyValuePair<IntVector2, TempList<Ship>> item in shipsToStasis)
					{
						item.Deconstruct(out key, out var value);
						TempList<Ship> list2 = value;
						foreach (Ship ship2 in list2)
						{
							if (ship2.OnEnteringStasis())
							{
								Sim.Ships.Remove(ship2, dispose: false, handleLostShip: false);
								AddStasisSpawner(new SerializedStasisShip(ship2, Sim));
							}
						}
						list2.Dispose();
					}
					shipsToStasis.Dispose();
				}
				if (_nuggetsByCell.Count > 0)
				{
					_addingNuggetsToStasis = true;
					TempList<IntVector2> cellsToRemove = null;
					foreach (KeyValuePair<IntVector2, List<Nugget>> item2 in _nuggetsByCell)
					{
						item2.Deconstruct(out key, out var value2);
						IntVector2 cell = key;
						List<Nugget> list3 = value2;
						if (liveCells.Contains(cell))
						{
							continue;
						}
						int count = Mathx.Min(list3.Count, 100);
						int start = list3.Count - count;
						for (int m = start; m < list3.Count; m++)
						{
							Nugget n = list3[m];
							Sim.Nuggets.RemoveNugget(n);
							StasisNugget stasisNugget = new StasisNugget(n);
							AddStasisSpawner(stasisNugget);
						}
						list3.RemoveRange(start, count);
						if (list3.Count == 0)
						{
							if (cellsToRemove == null)
							{
								cellsToRemove = TempList<IntVector2>.Alloc();
							}
							cellsToRemove.Add(cell);
						}
					}
					_addingNuggetsToStasis = false;
					if (cellsToRemove != null)
					{
						foreach (IntVector2 cell2 in cellsToRemove)
						{
							_nuggetsByCell.Remove(cell2);
						}
						cellsToRemove.Dispose();
					}
				}
				foreach (IntVector2 cell3 in liveCells)
				{
					if (_stasisSpawners.TryGetValue(cell3, out TempList<StasisSpawner> spawnersList))
					{
						TempList<StasisSpawner> toSpawn = null;
						for (int num = 0; num < spawnersList.Count; num++)
						{
							StasisSpawner spawner = spawnersList[num];
							if (!spawner.UsePreciseSpawnRange || _IsInSpawnRange(spawner.Location, Rules.StasisLiveRange))
							{
								if (toSpawn == null)
								{
									toSpawn = TempList<StasisSpawner>.Alloc();
								}
								toSpawn.Add(spawner);
							}
						}
						if (toSpawn != null)
						{
							toSpawn.Sort((StasisSpawner s1, StasisSpawner s2) => s1.SpawnSortOrder.CompareTo(s2.SpawnSortOrder));
							for (int i2 = 0; i2 < toSpawn.Count; i2++)
							{
								StasisSpawner spawner2 = toSpawn[i2];
								bool removed2 = _stasisSpawnersByID.Remove(spawner2.ReservedObjectID);
								spawner2.Spawn(Sim);
								spawnersList.Remove(spawner2);
								_preloadedStasisSpawners.Remove(spawner2);
								if (spawner2.EnableStasisUpdating)
								{
									bool removed3 = _updateableStasisSpawners.Remove(spawner2);
								}
								if (spawner2.Node != null)
								{
									bool removed4 = Sim.Children.Remove(spawner2.Node);
								}
								spawner2.LocationChanged -= OnStasisSpawnerLocationChanged;
								((IStasisSpawnerMembers)spawner2).OnRemovedFromStasis(Sim);
								if (RegisteredSpawnerRemoved != null && _registeredSpawnerIDs.Contains(spawner2.ReservedObjectID))
								{
									RegisteredSpawnerRemoved(this, spawner2);
								}
							}
							toSpawn.Dispose();
							if (spawnersList.Count == 0)
							{
								spawnersList.Dispose();
								_stasisSpawners.Remove(cell3);
							}
						}
					}
					if (!_preLoadableStasisSpawners.TryGetValue(cell3, out spawnersList))
					{
						continue;
					}
					for (int i3 = spawnersList.Count - 1; i3 >= 0; i3--)
					{
						StasisSpawner spawner3 = spawnersList[i3];
						if (_IsInSpawnRange(spawner3.Location, Rules.StasisLiveRange))
						{
							spawnersList.RemoveAt(i3);
						}
					}
					if (spawnersList.Count == 0)
					{
						spawnersList.Dispose();
						_preLoadableStasisSpawners.Remove(cell3);
					}
				}
				if (_preloadedStasisSpawners.Count > 0)
				{
					TempList<StasisSpawner> toRemove = null;
					foreach (StasisSpawner spawner4 in _preloadedStasisSpawners)
					{
						IntVector2 cell4 = GetCell(spawner4.Location);
						if (!preloadableCells.Contains(cell4))
						{
							spawner4.CancelPreload();
							if (toRemove == null)
							{
								toRemove = TempList<StasisSpawner>.Alloc();
							}
							toRemove.Add(spawner4);
							if (!_preLoadableStasisSpawners.TryGetValue(cell4, out TempList<StasisSpawner> list4))
							{
								_preLoadableStasisSpawners.Add(cell4, list4 = TempList<StasisSpawner>.Alloc());
							}
							list4.Add(spawner4);
						}
					}
					if (toRemove != null)
					{
						foreach (StasisSpawner spawner5 in toRemove)
						{
							_preloadedStasisSpawners.Remove(spawner5);
						}
						toRemove.Dispose();
					}
				}
				foreach (IntVector2 cell5 in preloadableCells)
				{
					if (!_preLoadableStasisSpawners.TryGetValue(cell5, out TempList<StasisSpawner> spawnersList2))
					{
						continue;
					}
					for (int i4 = spawnersList2.Count - 1; i4 >= 0; i4--)
					{
						StasisSpawner spawner6 = spawnersList2[i4];
						if (_IsInPreloadRange(spawner6.Location, Rules.StasisPreloadRange))
						{
							spawner6.Preload(Sim);
							spawnersList2.RemoveAt(i4);
							_preloadedStasisSpawners.Add(spawner6);
						}
					}
					if (spawnersList2.Count == 0)
					{
						spawnersList2.Dispose();
						_preLoadableStasisSpawners.Remove(cell5);
					}
				}
			}
			finally
			{
				if (preloadableCells != null)
				{
					((IDisposable)preloadableCells).Dispose();
				}
			}
		}
		finally
		{
			if (liveCells != null)
			{
				((IDisposable)liveCells).Dispose();
			}
		}
		void _AddRootLoc(Vector2 rootLoc)
		{
			_rootLocs.Add(rootLoc);
			IntVector2 shipCell2 = GetCell(rootLoc);
			for (int y = shipCell2.Y - 2; y <= shipCell2.Y + 2; y++)
			{
				for (int x = shipCell2.X - 2; x <= shipCell2.X + 2; x++)
				{
					IntVector2 cell6 = new IntVector2(x, y);
					if (Mathx.Abs(cell6.X - shipCell2.X) <= 1 && Mathx.Abs(cell6.Y - shipCell2.Y) <= 1 && liveCells.Add(cell6) && shipsToStasis != null && shipsToStasis.Remove(cell6, out TempList<Ship> list5))
					{
						list5.Dispose();
					}
					preloadableCells.Add(cell6);
				}
			}
		}
		bool _IsInPreloadRange(Vector2 loc, float range)
		{
			float sqrRange = range.Squared();
			for (int num2 = 0; num2 < _rootLocs.Count; num2++)
			{
				if (loc.DistanceSquaredTo(_rootLocs[num2]) < sqrRange)
				{
					return true;
				}
			}
			for (int num3 = 0; num3 < _temporaryPreloadPoints.Count; num3++)
			{
				if (loc.DistanceSquaredTo(_temporaryPreloadPoints[num3].WorldLoc) < sqrRange)
				{
					return true;
				}
			}
			return false;
		}
		bool _IsInSpawnRange(Vector2 loc, float range)
		{
			for (int num2 = 0; num2 < _rootLocs.Count; num2++)
			{
				if (loc.DistanceSquaredTo(_rootLocs[num2]) < range.Squared())
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Called when the location of one of the StasisSpawners has been changed.
	/// </summary>
	private void OnStasisSpawnerLocationChanged(StasisSpawner spawner, Vector2 oldLoc, Vector2 newLoc)
	{
		IntVector2 oldCell = GetCell(oldLoc);
		IntVector2 newCell = GetCell(newLoc);
		if (!(oldCell != newCell))
		{
			return;
		}
		if (!_stasisSpawners.TryGetValue(oldCell, out TempList<StasisSpawner> oldList) || !oldList.Remove(spawner))
		{
			throw new Exception("StasisSpawner was not in the expected list.");
		}
		if (oldList.Count == 0)
		{
			_stasisSpawners.Remove(oldCell);
			oldList.Dispose();
		}
		if (!_stasisSpawners.TryGetValue(newCell, out TempList<StasisSpawner> newList))
		{
			_stasisSpawners.Add(newCell, newList = TempList<StasisSpawner>.Alloc());
		}
		newList.Add(spawner);
		if (spawner.SupportsPreloading && !_preloadedStasisSpawners.Contains(spawner))
		{
			if (!_preLoadableStasisSpawners.TryGetValue(oldCell, out oldList) || !oldList.Remove(spawner))
			{
				throw new Exception("StasisSpawner was not in the expected pre-loadable list.");
			}
			if (oldList.Count == 0)
			{
				_preLoadableStasisSpawners.Remove(oldCell);
				oldList.Dispose();
			}
			if (!_preLoadableStasisSpawners.TryGetValue(newCell, out newList))
			{
				_preLoadableStasisSpawners.Add(newCell, newList = TempList<StasisSpawner>.Alloc());
			}
			newList.Add(spawner);
		}
	}

	/// <summary>
	/// Called when a nugget is added to the sim.
	/// </summary>
	private void OnNuggetAdded(object? sender, Nugget n)
	{
		IntVector2 cell = GetCell(n);
		if (!_nuggetsByCell.TryGetValue(cell, out List<Nugget> list))
		{
			_nuggetsByCell.Add(cell, list = new List<Nugget>());
		}
		list.Add(n);
	}

	/// <summary>
	/// Called when a nugget is removed from the sim.
	/// </summary>
	private void OnNuggetRemoved(object? sender, Nugget n)
	{
		if (!_addingNuggetsToStasis)
		{
			IntVector2 cell = GetCell(n);
			List<Nugget> list = _nuggetsByCell[cell];
			bool removed = list.Remove(n);
			if (list.Count == 0)
			{
				_nuggetsByCell.Remove(cell);
			}
		}
	}

	/// <summary>
	/// Will be called when the specified nugget is about to be moved to a new location.
	/// </summary>
	void Nugget.ISimStasisManagerMembers.OnNuggetMoving(Nugget n, Vector2 oldLoc, Vector2 newLoc)
	{
		if (!IsActive)
		{
			return;
		}
		IntVector2 oldCell = GetCell(oldLoc);
		IntVector2 newCell = GetCell(newLoc);
		if (oldCell != newCell)
		{
			List<Nugget> list = _nuggetsByCell[oldCell];
			bool removed = list.Remove(n);
			if (list.Count == 0)
			{
				_nuggetsByCell.Remove(oldCell);
			}
			if (!_nuggetsByCell.TryGetValue(newCell, out List<Nugget> list2))
			{
				_nuggetsByCell.Add(newCell, list2 = new List<Nugget>());
			}
			list2.Add(n);
		}
	}

	/// <summary>
	/// Returns the stasis cell coordinates for the specified ship.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private IntVector2 GetCell(Ship ship)
	{
		return GetCell(ship.DetWorldCenter);
	}

	/// <summary>
	/// Returns the stasis cell coordinates for the specified Nugget.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private IntVector2 GetCell(Nugget n)
	{
		return GetCell(n.DetWorldLocation);
	}

	/// <summary>
	/// Returns the stasis cell coordinates for the specified location.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private IntVector2 GetCell(Vector2 loc)
	{
		float cellSize = Rules.StasisCellSize;
		return new IntVector2((int)Mathx.Floor(loc.X / cellSize), (int)Mathx.Floor(loc.Y / cellSize));
	}
}
