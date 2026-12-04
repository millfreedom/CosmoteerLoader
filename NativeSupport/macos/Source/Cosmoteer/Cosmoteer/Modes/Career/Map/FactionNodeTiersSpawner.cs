using System;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Generators.Galaxies;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Map;

/// <summary>
/// Assigns difficulty tiers based on the strengths of the factions of each galaxy map node.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FactionNodeTiers")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class FactionNodeTiersSpawner : GalaxySpawner
{
	/// <summary>
	/// Stores rules for how difficulty tiers should be chosen for a specific faction.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class FactionTiersRules
	{
		[Serialize]
		[PortableHash]
		public ID<FactionRules> FactionID;

		[Serialize]
		[PortableHash]
		public Range<int> TierRangeLow;

		[Serialize]
		[PortableHash]
		public Range<int> TierRangeHigh;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<float> FactionStrengthRange = new Range<float>(0f, 1f);

		[Serialize(Optional = true)]
		[PortableHash]
		public CombineMode CombineMode;
	}

	/// <summary>
	/// Specifies how the faction strengths of multiple factions should be combined.
	/// </summary>
	public enum CombineMode
	{
		Max,
		Min,
		Sum
	}

	[Serialize]
	[PortableHash]
	public FactionTiersRules[] Factions;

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
		FactionTiersRules[] factions = Factions;
		foreach (FactionTiersRules ftr in factions)
		{
			foreach (MapNode node in map.Nodes)
			{
				float str = node.GetFactionStrength(ftr.FactionID);
				if (str <= 0f)
				{
					continue;
				}
				float t = Mathx.InverseLerp(ftr.FactionStrengthRange, str);
				int tierLow = Mathx.Lerp(ftr.TierRangeLow, t);
				int tierHigh = Mathx.Lerp(ftr.TierRangeHigh, t);
				CareerGameModeManager.MapNodeData data = mode.GetMapNodeData(node);
				Range<int>? tierRange = data.TierRange;
				if (tierRange.HasValue)
				{
					Range<int> tierRange2 = tierRange.GetValueOrDefault();
					switch (ftr.CombineMode)
					{
					case CombineMode.Max:
						data.TierRange = new Range<int>(Mathx.Max(tierRange2.Min, tierLow), Mathx.Max(tierRange2.Max, tierHigh));
						break;
					case CombineMode.Min:
						data.TierRange = new Range<int>(Mathx.Min(tierRange2.Min, tierLow), Mathx.Min(tierRange2.Max, tierHigh));
						break;
					case CombineMode.Sum:
						data.TierRange = new Range<int>(tierRange2.Min + tierLow, tierRange2.Max + tierHigh);
						break;
					default:
						throw new ArgumentOutOfRangeException();
					}
				}
				else
				{
					data.TierRange = new Range<int>(tierLow, tierHigh);
				}
			}
		}
	}
}
