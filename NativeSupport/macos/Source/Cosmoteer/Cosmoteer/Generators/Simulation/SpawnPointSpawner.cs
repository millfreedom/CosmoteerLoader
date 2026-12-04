using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Modes.Career;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Sets the progression origin point based on a desired strategy.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SpawnPoint")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class SpawnPointSpawner : SimObjectSpawner
{
	/// <summary>
	/// Spawns into the specified SimRoot using the specified random number generator and at the specified location.
	/// </summary>
	protected override void DoSpawn(SimRoot sim, Rand rand, int wholeSpawnSeed, int index, int totalCount, object? spawnData, Vector2 loc, List<SpawnedObject> parentTree, SpawnedObjectCollection spawnedObjects, float areaRadius, bool loadInstantly, List<(ObjectID? ObjectID, Ship? Ship, StasisSpawner? StasisSpawner, int? PlayerIndex)> spawned)
	{
		if (sim.Game.Mode is CareerGameModeManager mode)
		{
			mode.GetMapNodeData(sim.MapNode).SpawnPoint = loc;
		}
		spawned.Add(default);
	}
}
