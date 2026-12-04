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
/// A spawner that emits a "tier field" around its location that influences the tier of spawned ships in its vicinity.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TierField")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class TierFieldSpawner : SimObjectSpawner
{
	/// <summary>
	/// Spawns into the specified SimRoot using the specified random number generator and at the specified location.
	/// </summary>
	protected override void DoSpawn(SimRoot sim, Rand rand, int wholeSpawnSeed, int index, int totalCount, object? spawnData, Vector2 loc, List<SpawnedObject> parentTree, SpawnedObjectCollection spawnedObjects, float areaRadius, bool loadInstantly, List<(ObjectID? ObjectID, Ship? Ship, StasisSpawner? StasisSpawner, int? PlayerIndex)> spawned)
	{
		TierFieldManager tierFields = ((CareerSimModeManager)sim.Mode).TierFields;
		tierFields.Add(loc);
		spawned.Add(default);
	}
}
