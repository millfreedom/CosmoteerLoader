using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Specifies parameters for how to search for a spawned object.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class SpawnedObjectSearch
{
	/// <summary>
	/// How the spawned object will be searched for.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public SpawnedObjectSearchMode Mode { get; set; } = SpawnedObjectSearchMode.Latest;

	/// <summary>
	/// The tag of the spawned object to search for.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<SimObjectSpawner> Tag { get; set; }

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
	/// Reads a new SpawnedObjectSearch from the specified ObjectText node.
	/// </summary>
	[ObjectTextConstructor]
	protected SpawnedObjectSearch(ObjectTextSerializer s, IOTNode node)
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
	/// Returns the string representation of this SpawnedObjectSearch.
	/// </summary>
	public override string ToString()
	{
		return $"{{{"Mode"}: {Mode}, {"Tag"}: {Tag}, {"OnlyOpposingFactions"}: {OnlyOpposingFactions}}}";
	}
}
