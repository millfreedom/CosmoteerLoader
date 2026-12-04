using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Creative.SelectionStates;
using Cosmoteer.Nebulas;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Stores rules for a nebula doodad.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Nebula")]
[ReflectivePortableHashing(Explicit = true)]
internal class NebulaDoodadRules : DoodadRules
{
	[Serialize]
	public ID<NebulaTypeRules> NebulaID;

	/// <summary>
	/// Reads a DoodadRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public NebulaDoodadRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Returns whether a doodad of this type can be spawned directly into stasis using a stasis spawner.
	/// </summary>
	public override bool CanSpawnIntoStasis(DoodadParameters? parameters)
	{
		return false;
	}

	/// <summary>
	/// Spawns a doodad of this type into the specified simulation at the specified location.
	/// </summary>
	public override SimObject? SpawnAt(SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, SpawnedObjectCollection? spawnedObjects, byte[]? savedData, bool loadInstantly, ObjectID id = default(ObjectID), float scaleFactor = 1f, HashSet<ID<SimObjectSpawner>>? tags = null)
	{
		TriCoord coord = sim.Nebulas.GetCoordUnderWorldPoint(loc);
		sim.Nebulas[coord] = NebulaID;
		return null;
	}

	/// <summary>
	/// Creates a selection state that can be used to spawn doodads of this type.
	/// </summary>
	public override ISelectionState CreateSpawnerSelectionState(GameRoot game)
	{
		return new SetNebulaTypeState(game, NebulaID);
	}
}
