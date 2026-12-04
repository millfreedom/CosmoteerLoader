using System;
using System.Collections.Generic;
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
/// Chooses the initial starting node based on a variety of criteria.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "StartingNodePicker")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class StartingNodePickerSpawner : GalaxySpawner
{
	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<FactionRules>>? AllowedFactions;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MinTier;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MaxTier = int.MaxValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MinConnections;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MaxConnections = int.MaxValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public int CandidatesClosestToCenter;

	[Serialize(Optional = true)]
	[PortableHash]
	public int CandidatesFarthestFromCenter;

	[Serialize(Optional = true)]
	[PortableHash]
	public (int Count, HashSet<ID<FactionRules>> Factions)? CandidatesClosestToFactions;

	[Serialize(Optional = true)]
	[PortableHash]
	public (int Count, HashSet<ID<FactionRules>> Factions)? CandidatesFarthestFromFactions;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<int>? SetTierRangeTo;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<SectorTypeRules>? SetSectorTypeTo;

	/// <summary>
	/// Spawns into the specified map using the specified random number generator.
	/// </summary>
	/// <param name="onNodeCreated">Should be called for every MapNode that is created.</param>
	protected override void DoSpawn(MapRoot map, Rand rand, Action<MapNode>? onNodeCreated)
	{
		GameModeManager mode = map.Game.Mode;
		CareerGameModeManager mode2 = mode as CareerGameModeManager;
		if (mode2 == null)
		{
			return;
		}
		List<MapNode> nodes = new List<MapNode>(map.Nodes);
		if (AllowedFactions != null)
		{
			nodes.RemoveAll((MapNode n) => !n.ControllingFaction.HasValue || !AllowedFactions.Contains(n.ControllingFaction.Value));
		}
		if (MinTier > 0)
		{
			nodes.RemoveAll((MapNode n) => (mode2.GetMapNodeData(n).TierRange?.Min ?? int.MinValue) < MinTier);
		}
		if (MaxTier < int.MaxValue)
		{
			nodes.RemoveAll((MapNode n) => (mode2.GetMapNodeData(n).TierRange?.Max ?? int.MaxValue) > MaxTier);
		}
		if (MinConnections > 0)
		{
			nodes.RemoveAll((MapNode n) => n.Connections.Count < MinConnections);
		}
		if (MaxConnections < int.MaxValue)
		{
			nodes.RemoveAll((MapNode n) => n.Connections.Count > MaxConnections);
		}
		if (CandidatesClosestToCenter > 0)
		{
			nodes.Sort((MapNode n1, MapNode n2) =>
			{
				float length = n1.Location.Length;
				float length2 = n2.Location.Length;
				return length.CompareTo(length2);
			});
			_RemoveAllBut(CandidatesClosestToCenter);
		}
		if (CandidatesFarthestFromCenter > 0)
		{
			nodes.Sort((MapNode n1, MapNode n2) =>
			{
				float length = n1.Location.Length;
				return n2.Location.Length.CompareTo(length);
			});
			_RemoveAllBut(CandidatesFarthestFromCenter);
		}
		if (CandidatesFarthestFromFactions.HasValue)
		{
			Dictionary<MapNode, float> distanceCache = new Dictionary<MapNode, float>();
			nodes.Sort((MapNode n1, MapNode n2) =>
			{
				float distanceToFactions = GetDistanceToFactions(n1, CandidatesFarthestFromFactions.Value.Factions, map, distanceCache);
				return GetDistanceToFactions(n2, CandidatesFarthestFromFactions.Value.Factions, map, distanceCache).CompareTo(distanceToFactions);
			});
			_RemoveAllBut(CandidatesFarthestFromFactions.Value.Count);
		}
		if (CandidatesClosestToFactions.HasValue)
		{
			Dictionary<MapNode, float> distanceCache2 = new Dictionary<MapNode, float>();
			nodes.Sort((MapNode n1, MapNode n2) =>
			{
				float distanceToFactions = GetDistanceToFactions(n1, CandidatesClosestToFactions.Value.Factions, map, distanceCache2);
				float distanceToFactions2 = GetDistanceToFactions(n2, CandidatesClosestToFactions.Value.Factions, map, distanceCache2);
				return distanceToFactions.CompareTo(distanceToFactions2);
			});
			_RemoveAllBut(CandidatesClosestToFactions.Value.Count);
		}
		if (nodes.Count == 0)
		{
			throw new InvalidOperationException("No map nodes match all starting node criteria.");
		}
		MapNode initNode = rand.SelectElement(nodes);
		CareerGameModeManager.MapNodeData data = mode2.GetMapNodeData(initNode);
		data.IsInitNode = true;
		if (SetTierRangeTo.HasValue)
		{
			data.TierRange = SetTierRangeTo.Value;
		}
		if (SetSectorTypeTo.HasValue)
		{
			data.SectorTypeID = SetSectorTypeTo.Value;
		}
		void _RemoveAllBut(int count)
		{
			if (nodes.Count > count)
			{
				nodes.RemoveRange(count, nodes.Count - count);
			}
		}
	}

	/// <summary>
	/// Returns the distance from the specified node to the closest node controlled by one of the specified factions.
	/// </summary>
	private static float GetDistanceToFactions(MapNode node, HashSet<ID<FactionRules>> factions, MapRoot map, Dictionary<MapNode, float> distanceCache)
	{
		if (distanceCache.TryGetValue(node, out var dist))
		{
			return dist;
		}
		dist = float.PositiveInfinity;
		foreach (var item in map.Nodes.SearchAllNodesFrom(node, requireJumpable: false))
		{
			MapNode other = item.Item1;
			float otherDist = item.Distance;
			ID<FactionRules>? controllingFaction = other.ControllingFaction;
			if (controllingFaction.HasValue)
			{
				ID<FactionRules> faction = controllingFaction.GetValueOrDefault();
				if (factions.Contains(faction))
				{
					dist = otherDist;
					break;
				}
			}
		}
		distanceCache.Add(node, dist);
		return dist;
	}
}
