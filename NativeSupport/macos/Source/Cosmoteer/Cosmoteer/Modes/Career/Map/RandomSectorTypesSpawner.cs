using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Generators.Galaxies;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Map;

/// <summary>
/// Assigns random sector types to each galaxy map node.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RandomSectorTypes")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class RandomSectorTypesSpawner : GalaxySpawner
{
	/// <summary>
	/// Stores info about a particular sector type that can be spawned.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class SectorTypeInfo
	{
		[Serialize]
		[PortableHash]
		public ID<SectorTypeRules> Type;

		[Serialize(Optional = true)]
		[PortableHash]
		public float RandomWeight = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		public int? MinTier;

		[Serialize(Optional = true)]
		[PortableHash]
		public int? MaxTier;
	}

	[Serialize]
	[PortableHash]
	public List<SectorTypeInfo> SectorTypes;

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
		FloatRouletteWheel<SectorTypeInfo> sectorTypes = new FloatRouletteWheel<SectorTypeInfo>();
		foreach (SectorTypeInfo sti in SectorTypes)
		{
			sectorTypes.Add(sti, sti.RandomWeight);
		}
		foreach (MapNode node in map.Nodes)
		{
			CareerGameModeManager.MapNodeData data = mode.GetMapNodeData(node);
			CareerGameModeManager.MapNodeData mapNodeData = data;
			ID<SectorTypeRules> valueOrDefault = mapNodeData.SectorTypeID.GetValueOrDefault();
			if (!mapNodeData.SectorTypeID.HasValue)
			{
				valueOrDefault = _PickRandomSectorType();
				mapNodeData.SectorTypeID = valueOrDefault;
			}
			bool _IsValidSectorType(SectorTypeInfo info)
			{
				int? minTier = info.MinTier;
				if (minTier.HasValue)
				{
					int minTier2 = minTier.GetValueOrDefault();
					if (!data.TierRange.HasValue || data.TierRange.Value.Max < minTier2)
					{
						return false;
					}
				}
				minTier = info.MaxTier;
				if (minTier.HasValue)
				{
					int maxTier = minTier.GetValueOrDefault();
					if (!data.TierRange.HasValue || data.TierRange.Value.Min > maxTier)
					{
						return false;
					}
				}
				return true;
			}
			ID<SectorTypeRules> _PickRandomSectorType()
			{
				SectorTypeInfo info;
				do
				{
					info = sectorTypes.PickRandom(rand).Object;
				}
				while (!_IsValidSectorType(info));
				return info.Type;
			}
		}
	}
}
