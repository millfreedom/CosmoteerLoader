using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Creative.SelectionStates;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.ObjectBits;
using Halfling.Performance;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Stores rules for a doodad that is just a pre-designed ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Ship")]
[ReflectivePortableHashing(Explicit = true)]
internal class ShipDoodadRules : DoodadRules
{
	/// <summary>
	/// Contains dynamic parameters for ship doodads.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	[SerialDerivedType(TypeName = "Ship")]
	public class Parameters : DoodadParameters
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public bool Invulnerable;
	}

	[Serialize]
	[PortableHash]
	public ShipFile Ship;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? Allegiance;

	/// <summary>
	/// Gets whether this doodad type supports asynchronous spawning.
	/// </summary>
	public override bool SupportsAsyncSpawning => true;

	/// <summary>
	/// Reads a ShipDoodadRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public ShipDoodadRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Reads a parameters object from the specified reader.
	/// </summary>
	public override DoodadParameters? ReadParameters(GenericSerialReader reader)
	{
		return reader.Read<Parameters>();
	}

	/// <summary>
	/// Returns whether a doodad of this type can be spawned directly into stasis using a stasis spawner.
	/// </summary>
	public override bool CanSpawnIntoStasis(DoodadParameters? parameters)
	{
		return true;
	}

	/// <summary>
	/// Spawns a doodad of this type into the specified simulation at the specified location.
	/// </summary>
	public sealed override SimObject SpawnAt(SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, SpawnedObjectCollection? spawnedObjects, byte[]? savedData, bool loadInstantly, ObjectID id = default(ObjectID), float scaleFactor = 1f, HashSet<ID<SimObjectSpawner>>? tags = null)
	{
		Ship ship = CreateShip(sim, rand, parameters, savedData, id, loc, rot);
		SpawnShip(sim, ship, loc, rot, tags);
		return ship;
	}

	/// <summary>
	/// Starts an asynchronous spawn, returning the object that should be passed to FinishAsyncSpawn().
	/// </summary>
	public sealed override object StartAsyncSpawn(SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, byte[]? savedData, bool loadInstantly, ObjectID id = default(ObjectID), float scaleFactor = 1f)
	{
		return sim.Game.SingleThreadTaskQueue.Run((ThreadedTaskQueue _) => CreateShip(sim, rand, parameters, savedData, id, loc, rot));
	}

	/// <summary>
	/// Needs to be called to finish an asynchronous spawn operation.
	/// </summary>
	/// <param name="asyncSpawnObj">The object returned from StartAsyncSpawn().</param>
	public sealed override SimObject FinishAsyncSpawn(object asyncSpawnObj, SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, bool loadInstantly, float scaleFactor = 1f, HashSet<ID<SimObjectSpawner>>? tags = null)
	{
		Task<Ship> task = (Task<Ship>)asyncSpawnObj;
		Ship ship = task.Result;
		SpawnShip(sim, ship, loc, rot, tags);
		return ship;
	}

	/// <summary>
	/// Creates a selection state that can be used to spawn doodads of this type.
	/// </summary>
	public override ISelectionState CreateSpawnerSelectionState(GameRoot game)
	{
		return new PlaceSavedShipState(game, Ship, DescriptionKey)
		{
			Allegiance = Allegiance
		};
	}

	/// <summary>
	/// Creates the ship to spawn. This may be called asynchronously.
	/// </summary>
	protected virtual Ship CreateShip(SimRoot sim, Rand rand, DoodadParameters? parameters, byte[]? savedData, ObjectID id, Vector2 loc, Direction rot)
	{
		if (savedData != null)
		{
			using (MemoryStream stream = new MemoryStream(savedData))
			{
				using MemoryStream decompressed = stream.DecompressGzip();
				OBNode node = new OBNode(decompressed);
				return App.ObjectBitsSerializer.Read<Ship>(node);
			}
		}
		Ship ship = Ship.LoadShipBlueprints(id);
		string name = DescriptionKey?.Text;
		if (name != null)
		{
			ship.Metadata.PlainShipName = name;
		}
		ship.Rand.Reseed(0uL);
		ship.MatchPhysicalToBlueprints(adjustCrew: true);
		ship.InitializeToMax();
		ship.WorldRotation = rot;
		ship.WorldCenter = loc;
		if (Allegiance.HasValue)
		{
			ship.Metadata.PlayerIndex = Allegiance.Value;
		}
		ship.SelfInvulnerable = ((Parameters)parameters)?.Invulnerable ?? false;
		ConfigureSpawnedShip(sim, ship, rand, parameters);
		return ship;
	}

	/// <summary>
	/// Spawns the ship into the simulation at the specified position.
	/// </summary>
	protected virtual void SpawnShip(SimRoot sim, Ship ship, Vector2 loc, Direction rot, HashSet<ID<SimObjectSpawner>>? spawnTags = null)
	{
		ship.Tags = ((spawnTags != null) ? new HashSet<ID<SimObjectSpawner>>(spawnTags) : null);
		ship.WorldRotation = rot;
		ship.WorldCenter = ShipSpawner.GetSpawnLocation(sim, loc, ship.WorldBoundingRadius, sim.Rand);
		sim.Ships.Add(ship);
	}

	/// <summary>
	/// Will be called when the spawned ship should be configured with any thing special required by this doodad type.
	/// </summary>
	protected virtual void ConfigureSpawnedShip(SimRoot sim, Ship ship, Rand rand, DoodadParameters? parameters)
	{
	}
}
