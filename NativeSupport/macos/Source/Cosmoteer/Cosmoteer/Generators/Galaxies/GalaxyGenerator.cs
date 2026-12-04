using System;
using Cosmoteer.GalaxyMap;
using Halfling.Developer.Editing;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Galaxies;

/// <summary>
/// Procedurally generates galaxy maps.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class GalaxyGenerator
{
	[Serialize]
	[PortableHash]
	[Editable]
	public GalaxySpawner[] Spawners;

	/// <summary>
	/// Generates a galaxy map using the specified random number generator.
	/// </summary>
	/// <param name="onNodeCreated">Will be called for every MapNode that is created.</param>
	public void Generate(MapRoot map, Rand rand, Action<MapNode>? onNodeCreated = null)
	{
		if (map == null)
		{
			throw new ArgumentNullException("map");
		}
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		GalaxySpawner[] spawners = Spawners;
		foreach (GalaxySpawner spawner in spawners)
		{
			spawner.Spawn(map, rand, onNodeCreated);
		}
	}
}
