using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.ObjectBits;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Stasis;

/// <summary>
/// A stasis spawner that spawns doodads.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Doodad")]
[TrackMultipleReferences]
internal class StasisDoodadSpawner : StasisSpawner
{
	/// <summary>
	/// Handles stasis logic for doodads such that they are reverted back into stasis spawners when put into stasis.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "DoodadStasis")]
	public class StasisHandler : SpecialShipComponent, ISpecialStasisHandler
	{
		/// <summary>
		/// Gets the ID of the type of doodad.
		/// </summary>
		[Serialize]
		public ID<DoodadRules> DoodadID { get; private set; }

		/// <summary>
		/// Gets the seed used to generate the doodad.
		/// </summary>
		[Serialize]
		public ulong Seed { get; private set; }

		/// <summary>
		/// Gets the scale factor of the doodad.
		/// </summary>
		[Serialize]
		public float ScaleFactor { get; private set; }

		/// <summary>
		/// Creates a new StasisHandler from the specified spawner.
		/// </summary>
		public StasisHandler(StasisDoodadSpawner spawner)
		{
			if (spawner == null)
			{
				throw new ArgumentNullException("spawner");
			}
			DoodadID = spawner.DoodadID;
			Seed = spawner.Seed;
			ScaleFactor = spawner.ScaleFactor;
		}

		/// <summary>
		/// Required so that the base class is properly initialized during deserialization.
		/// </summary>
		[GenericConstructor]
		protected StasisHandler(GenericSerialReader reader)
		{
			reader.ReflectiveRead(this);
		}

		/// <summary>
		/// Will be called by the stasis manager when the ship is about to be put into stasis.
		/// </summary>
		/// <returns> True if the ship should be put into normal stasis. False if this handler will handle any special stasis actions.</returns>
		bool ISpecialStasisHandler.OnEnteringStasis()
		{
			Ship ship = Ship;
			SimRoot sim = Sim;
			StasisDoodadSpawner spawner = new StasisDoodadSpawner(sim, DoodadID, ship.DetWorldCenter, ship.DetRotation, Seed, null, ScaleFactor, Ship.Tags);
			spawner.ReservedObjectID = ship.UniqueID;
			spawner._asyncSpawnTask = Task.FromResult(ship);
			if (spawner.Node != null)
			{
				foreach (SpecialShipComponent ssc in ship.SpecialComponents)
				{
					ssc.CopyToStasisComponents(spawner.Node.Components);
				}
			}
			ship.DoPreStasisActions();
			bool isAltered = !ship.PhysicalMatchesBlueprints || ship.NeedsRepairs;
			sim.Ships.Remove(ship, dispose: false, handleLostShip: false);
			if (isAltered)
			{
				spawner._asyncObjectDataTask = Task.Run(() =>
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
			sim.Stasis.AddStasisSpawner(spawner);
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

	private Task<byte[]>? _asyncObjectDataTask;

	private FastRand? _rand;

	/// <summary>
	/// Gets the ID of the type of doodad to spawn.
	/// </summary>
	[Serialize]
	public ID<DoodadRules> DoodadID
	{
		get;
		[MemberNotNull("DoodadRules")]
		set
		{
			field = value;
			DoodadRules = GameApp.Rules.GetDoodadRules(value);
		}
	}

	/// <summary>
	/// Gets the type of doodad to spawn.
	/// </summary>
	public DoodadRules DoodadRules { get; private set; }

	/// <summary>
	/// Gets the seed used to generate the doodad.
	/// </summary>
	[Serialize]
	public ulong Seed { get; set; }

	/// <summary>
	/// Gets the parameters to pass to the doodad during creation.
	/// </summary>
	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public DoodadParameters? Parameters { get; set; }

	/// <summary>
	/// Gets the scale factor of the doodad.
	/// </summary>
	[Serialize]
	public float ScaleFactor { get; set; }

	/// <summary>
	/// Gets the binary object data that can be used to recreate the ship when re-spawning.
	/// This will be null on first spawn and *may* still be null on subsequent spawns if the object is unmodified and thus doesn't need to be serialized.
	/// </summary>
	[Serialize(Optional = true)]
	public byte[]? ObjectData
	{
		get
		{
			return _asyncObjectDataTask?.Result;
		}
		private set
		{
			_asyncObjectDataTask = ((value != null) ? Task.FromResult(value) : null);
		}
	}

	/// <summary>
	/// Gets or sets the tags for other spawners to use.
	/// </summary>
	[Serialize(Optional = true)]
	public HashSet<ID<SimObjectSpawner>>? Tags { get; set; }

	/// <summary>
	/// Gets the name of the spawned object.
	/// </summary>
	public override string? ObjectName => DoodadRules.DescriptionKey?.Text;

	/// <summary>
	/// Gets whether this spawner supports preloading.
	/// </summary>
	public override bool SupportsPreloading => DoodadRules.SupportsAsyncSpawning;

	/// <summary>
	/// Gets whether this stasis spawner is currently preloaded (or in progress of being preloaded).
	/// </summary>
	public override bool IsPreloaded => _asyncSpawnTask != null;

	/// <summary>
	/// Gets the SceneNode, if any, that will be automatically parented into the simulation along with this spawner.
	/// Its location and rotation will also automatically be set to match this spawner.
	/// </summary>
	public override SceneNode? Node => _node;

	/// <summary>
	/// Gets the sort order in which this StasisSpawner should spawn relative to other spawners.
	/// </summary>
	public override int SpawnSortOrder
	{
		get
		{
			if (!(DoodadRules is LandmarkDoodadRules))
			{
				return 0;
			}
			return -1;
		}
	}

	/// <summary>
	/// Gets whether this StasisSpawner should be spawned only when it is in precise spawn range.
	/// </summary>
	public override bool UsePreciseSpawnRange => true;

	/// <summary>
	/// Creates a new StasisDoodadSpawner that spawns the specified type of doodad at the specified location.
	/// </summary>
	public StasisDoodadSpawner(SimRoot sim, ID<DoodadRules> doodadID, Vector2 loc, Direction rot, ulong seed, DoodadParameters? parameters, float scaleFactor = 1f, HashSet<ID<SimObjectSpawner>>? spawnTags = null)
		: base(loc)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		DoodadID = doodadID;
		Direction = rot;
		Parameters = parameters;
		Seed = seed;
		ScaleFactor = scaleFactor;
		Tags = DoodadRules.MergeExtraSpawnTags(spawnTags);
		CreateComponents(sim);
	}

	/// <summary>
	/// Reads a new StasisDoodadSpawner from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected StasisDoodadSpawner(GenericSerialReader reader)
		: base(reader)
	{
		Tags = DoodadRules.MergeExtraSpawnTags(Tags);
		SimRoot sim = SerialState.CurrentOperation.GetCustomObject<SimRoot>();
		CreateComponents(sim);
		if (Node == null)
		{
			return;
		}
		foreach (SceneComponent sc in Node.Components)
		{
			string path = sc.GetType().Name;
			reader.TryReadContentFromPath(path, sc);
		}
	}

	/// <summary>
	/// Creates the special stasis components for this spawner, if any.
	/// </summary>
	private void CreateComponents(SimRoot sim)
	{
		SceneNode node = null;
		foreach (SceneComponent sc in DoodadRules.CreateStasisSpawnerComponents(sim, this, Parameters))
		{
			if (node == null)
			{
				node = new SceneNode
				{
					Location = Location,
					Rotation = Direction
				};
			}
			node.Components.Add(sc);
		}
		_node = node;
	}

	/// <summary>
	/// *Might* be called sometime before Spawn() is called to pre-load the spawned object in the background.
	/// </summary>
	public override void Preload(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (_rand == null)
		{
			_rand = new FastRand(Seed);
		}
		else
		{
			_rand.Reseed(Seed);
		}
		_asyncSpawnTask = (Task<Ship>)DoodadRules.StartAsyncSpawn(sim, Location, Direction, _rand, Parameters, ObjectData, loadInstantly: true, ReservedObjectID, ScaleFactor);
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
		if (_rand == null)
		{
			_rand = new FastRand(Seed);
		}
		else
		{
			_rand.Reseed(Seed);
		}
		SimObject doodad;
		if (_asyncSpawnTask != null)
		{
			lock (_asyncSpawnTask.Result)
			{
				doodad = DoodadRules.FinishAsyncSpawn(_asyncSpawnTask, sim, Location, Direction, _rand, Parameters, loadInstantly: true, ScaleFactor, Tags);
			}
			_asyncSpawnTask = null;
		}
		else
		{
			doodad = DoodadRules.SpawnAt(sim, Location, Direction, _rand, Parameters, null, ObjectData, loadInstantly: true, ReservedObjectID, ScaleFactor, Tags);
		}
		ObjectData = null;
		if (!(doodad is Ship ship))
		{
			return;
		}
		if (ship.SpecialStasisHandler == null)
		{
			ship.AddSpecialComponent(new StasisHandler(this));
		}
		if (Node == null)
		{
			return;
		}
		foreach (SpecialShipComponent ssc in ship.SpecialComponents)
		{
			ssc.CopyFromStasisComponents(Node.Components);
		}
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		if (Node == null)
		{
			return;
		}
		foreach (SceneComponent sc in Node.Components)
		{
			writer.WriteToPath(sc.GetType().Name, sc);
		}
	}
}
