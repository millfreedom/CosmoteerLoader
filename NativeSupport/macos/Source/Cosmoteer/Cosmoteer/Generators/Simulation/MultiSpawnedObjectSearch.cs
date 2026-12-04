using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Specifies parameters for how to search for multiple spawned objects.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class MultiSpawnedObjectSearch
{
	/// <summary>
	/// How the spawned objects will be searched for.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public SpawnedObjectSearchMode Mode { get; set; } = SpawnedObjectSearchMode.Latest;

	/// <summary>
	/// The tag of the spawned objects to search for.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<SimObjectSpawner> Tag { get; set; }

	/// <summary>
	/// The maximum number of spawned objects to find.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public int Max { get; set; } = int.MaxValue;

	/// <summary>
	/// Whether only the spawned objects belonging to the same batch as the first spawned object will be found.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool LimitToBatch { get; set; }

	/// <summary>
	/// Whether only the spawned objects belonging to the same fleet as the first spawned object will be found.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool LimitToFleet { get; set; }

	/// <summary>
	/// The maximum distance that the spawned objects can be from the search location.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float Distance { get; set; } = float.PositiveInfinity;

	/// <summary>
	/// If not null, only objects belonging to these factions will be found.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<FactionRules>>? OnlyFactions { get; set; }

	/// <summary>
	/// Whether only objects with opposing factions should be returned.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool OnlyOpposingFactions { get; set; }

	/// <summary>
	/// Reads a new MultiSpawnedObjectSearch from the specified ObjectText node.
	/// </summary>
	[ObjectTextConstructor]
	protected MultiSpawnedObjectSearch(ObjectTextSerializer s, IOTNode node)
	{
		if (node is OTFieldNode f)
		{
			Tag = s.Read<ID<SimObjectSpawner>>(f);
		}
		else
		{
			s.ReflectiveRead(node, this);
		}
	}

	/// <summary>
	/// Returns the string representation of this MultiSpawnedObjectSearch.
	/// </summary>
	public override string ToString()
	{
		return $"{{{"Mode"}: {Mode}, {"Tag"}: {Tag}, {"Max"}: {Max}, {"LimitToBatch"}: {LimitToBatch}, {"LimitToFleet"}: {LimitToFleet}, {"Distance"}: {Distance}, {"OnlyOpposingFactions"}: {OnlyOpposingFactions}}}";
	}
}
