using System;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Generators.Galaxies;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Map;

/// <summary>
/// Assigns random difficulty tiers to each galaxy map node.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RandomNodeTiers")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class RandomNodeTiersSpawner : GalaxySpawner
{
	[Serialize]
	[PortableHash]
	public Range<int> TierRangeLow;

	[Serialize]
	[PortableHash]
	public Range<int> TierRangeHigh;

	/// <summary>
	/// Spawns into the specified map using the specified random number generator.
	/// </summary>
	/// <param name="onNodeCreated">Should be called for every MapNode that is created.</param>
	protected override void DoSpawn(MapRoot map, Rand rand, Action<MapNode>? onNodeCreated)
	{
		if (!(map.Game.Mode is CareerGameModeManager mode))
		{
			return;
		}
		foreach (MapNode node in map.Nodes)
		{
			CareerGameModeManager.MapNodeData data = mode.GetMapNodeData(node);
			data.TierRange = new Range<int>(rand.Int32(TierRangeLow), rand.Int32(TierRangeHigh));
		}
	}
}
