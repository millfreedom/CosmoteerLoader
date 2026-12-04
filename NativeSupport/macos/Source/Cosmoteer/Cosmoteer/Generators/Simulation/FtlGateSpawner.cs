using System.Collections.Generic;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Spawns FTL gates into the game simulation; one gate for each connected map node.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FtlGates")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class FtlGateSpawner : DoodadSpawner
{
	/// <summary>
	/// Reads a DoodadSpawner from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected FtlGateSpawner(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Returns the number of objects to spawn.
	/// </summary>
	protected override int GetCount(SimRoot sim, Rand rand, List<SpawnedObject> parentTree, float areaRadius)
	{
		return sim.MapNode.Connections.Count;
	}

	/// <summary>
	/// Returns the location of an object to spawn, or null if no location could be found.
	/// </summary>
	protected override Vector2? GetLocation(SimRoot sim, int i, int totalCount, Rand rand, object? spawnData, float radius, Vector2 rootLoc, float extraDist, Direction sliceOffset, List<SpawnedObject> parentTree, List<SpawnedObject> cousins, TempList<SpawnedObject> siblings, SpawnedObjectCollection spawnedObjects, float areaRadius)
	{
		using TempList<MapNode> connections = TempList<MapNode>.Alloc(sim.MapNode.Connections);
		MapNode connection = connections[i];
		for (int t = 0; t <= Retries; t++)
		{
			float dist = rand.Single(Distance) + extraDist;
			Direction angle = sim.MapNode.Location.DirectionTo(connection.Location);
			Vector2 loc = rootLoc + Vector2.FromAngle(angle) * dist;
			if (CheckLocation(sim, new Circle(in loc, radius), rootLoc, spawnData, siblings, cousins, spawnedObjects))
			{
				return loc;
			}
		}
		return null;
	}
}
