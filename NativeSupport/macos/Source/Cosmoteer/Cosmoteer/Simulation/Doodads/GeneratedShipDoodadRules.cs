using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Generators.Ships;
using Cosmoteer.Generators.Ships.Editor;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Modes.Creative.SelectionStates;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.ObjectBits;
using Halfling.Performance;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Stores rules for a doodad that is actually a randomly-generated ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "GeneratedShip")]
[ReflectivePortableHashing(Explicit = true)]
internal class GeneratedShipDoodadRules : DoodadRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public int Allegiance;

	[Serialize]
	[PortableHash]
	public ShipGenerator Generator;

	/// <summary>
	/// Gets whether this doodad type supports asynchronous spawning.
	/// </summary>
	public override bool SupportsAsyncSpawning => true;

	/// <summary>
	/// Reads a GeneratedShipDoodadRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public GeneratedShipDoodadRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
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
	public override SimObject SpawnAt(SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, SpawnedObjectCollection? spawnedObjects, byte[]? savedData, bool loadInstantly, ObjectID id = default(ObjectID), float scaleFactor = 1f, HashSet<ID<SimObjectSpawner>>? spawnTags = null)
	{
		Ship ship = CreateShip(rand, id, savedData);
		SpawnShip(sim, ship, loc, rot, spawnTags);
		return ship;
	}

	/// <summary>
	/// Starts an asynchronous spawn, returning the object that should be passed to FinishAsyncSpawn().
	/// </summary>
	public override object StartAsyncSpawn(SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, byte[]? savedData, bool loadInstantly, ObjectID id = default(ObjectID), float scaleFactor = 1f)
	{
		rand = new FastRand(rand.UInt64());
		return sim.Game.SingleThreadTaskQueue.Run((ThreadedTaskQueue _) => CreateShip(rand, id, savedData));
	}

	/// <summary>
	/// Needs to be called to finish an asynchronous spawn operation.
	/// </summary>
	/// <param name="asyncSpawnObj">The object returned from StartAsyncSpawn().</param>
	public override SimObject FinishAsyncSpawn(object asyncSpawnObj, SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, bool loadInstantly, float scaleFactor = 1f, HashSet<ID<SimObjectSpawner>>? spawnTags = null)
	{
		Task<Ship> task = (Task<Ship>)asyncSpawnObj;
		Ship ship = task.Result;
		SpawnShip(sim, ship, loc, rot, spawnTags);
		return ship;
	}

	/// <summary>
	/// Creates a selection state that can be used to spawn doodads of this type.
	/// </summary>
	public override ISelectionState CreateSpawnerSelectionState(GameRoot game)
	{
		return new PlaceGeneratedShipState(game, Generator, DescriptionKey)
		{
			Allegiance = Allegiance
		};
	}

	/// <summary>
	/// Configures any alt-click behavior for this doodad's button.
	/// </summary>
	public override void ConfigureAltClick(GameRoot game, SelectableButton btn)
	{
		if (GameApp.IsDeveloperMode)
		{
			btn.ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				ShipGeneratorEditor child = new ShipGeneratorEditor(game, Generator, DescriptionKey)
				{
					Location = game.Gui.UIMouseLocation
				};
				game.Gui.RootWidget.AddChild(child);
				btn.IsSelected = true;
			}, WidgetRules.Instance.RightClickCursor);
		}
	}

	/// <summary>
	/// Generates the ship to spawn.
	/// </summary>
	private Ship CreateShip(Rand rand, ObjectID id, byte[]? savedData)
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
		string name = DescriptionKey?.Text ?? "";
		Ship ship = new Ship(Generator.ShipRules, name, Allegiance, null, id);
		ship.Rand.Reseed(0uL);
		Generator.GenerateShipInstantly(ship, rand, createPhysical: true, initializeToMax: true);
		ship.Metadata.PlayerIndex = Allegiance;
		return ship;
	}

	/// <summary>
	/// Spawns the ship into the simulation at the specified position.
	/// </summary>
	private static void SpawnShip(SimRoot sim, Ship ship, Vector2 loc, Direction rot, HashSet<ID<SimObjectSpawner>>? spawnTags = null)
	{
		ship.Tags = ((spawnTags != null) ? new HashSet<ID<SimObjectSpawner>>(spawnTags) : null);
		ship.WorldRotation = rot;
		ship.WorldCenter = ShipSpawner.GetSpawnLocation(sim, loc, ship.WorldBoundingRadius, sim.Rand);
		sim.Ships.Add(ship);
	}
}
