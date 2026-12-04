using System;
using Cosmoteer.GalaxyMap;
using Halfling.Developer.Editing;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Galaxies;

/// <summary>
/// The base class for classes that spawn into the galaxy map.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
internal abstract class GalaxySpawner
{
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public float SpawnChance = 1f;

	/// <summary>
	/// Spawns into the specified map using the specified random number generator.
	/// </summary>
	/// <param name="onNodeCreated">Will be called for every MapNode that is created.</param>
	public void Spawn(MapRoot map, Rand rand, Action<MapNode>? onNodeCreated = null)
	{
		if (map == null)
		{
			throw new ArgumentNullException("map");
		}
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		if (SpawnChance > 0f && rand.Single() <= SpawnChance)
		{
			DoSpawn(map, rand, onNodeCreated);
		}
	}

	/// <summary>
	/// Spawns into the specified map using the specified random number generator.
	/// </summary>
	/// <param name="onNodeCreated">Should be called for every MapNode that is created.</param>
	protected abstract void DoSpawn(MapRoot map, Rand rand, Action<MapNode>? onNodeCreated);
}
