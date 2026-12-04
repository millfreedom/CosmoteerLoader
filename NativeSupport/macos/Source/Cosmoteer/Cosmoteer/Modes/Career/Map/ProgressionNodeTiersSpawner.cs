using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Generators.Galaxies;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Map;

/// <summary>
/// Assigns difficulty tiers to create a "path" of difficulty progression through the galaxy while attempting to modify existing tiers as little as possible.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ProgressionNodeTiers")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class ProgressionNodeTiersSpawner : GalaxySpawner
{
	/// <summary>
	/// Stores rules for a specific desired tier delta.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class DesiredTierDeltaRules
	{
		[Serialize]
		[PortableHash]
		public int SourceLowTierDelta;

		[Serialize]
		[PortableHash]
		public int Priority;

		[Serialize(Optional = true)]
		[PortableHash]
		public int HighTierSpread;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<int> SourceLowTierRange = new Range<int>(0, int.MaxValue);

		[Serialize(Optional = true)]
		[PortableHash]
		public int PreferredAvailableConnections;
	}

	[Serialize]
	[PortableHash]
	public DesiredTierDeltaRules[] DesiredTierDeltas;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MinLowTier = 1;

	[Serialize]
	[PortableHash]
	public int MaxLowTier;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MaxHighTier = int.MaxValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MinChangeableLowTier;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MaxChangeableLowTier = int.MaxValue;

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
		Dictionary<MapNode, int> originalTiers = new Dictionary<MapNode, int>();
		foreach (MapNode n in map.Nodes)
		{
			originalTiers.Add(n, mode2.GetMapNodeData(n).TierRange?.Min ?? (-1));
		}
		MapNode initNode = map.Nodes.FirstOrDefault((MapNode node2) => mode2.GetMapNodeData(node2).IsInitNode);
		if (initNode == null)
		{
			initNode = map.Nodes.GetNodeClosestTo(Vector2.Zero);
		}
		Dictionary<MapNode, int> usedNodes = new Dictionary<MapNode, int>();
		List<MapNode>[] queuesByPriority = new List<MapNode>[DesiredTierDeltas.Length];
		for (int i = 0; i < queuesByPriority.Length; i++)
		{
			queuesByPriority[i] = new List<MapNode>();
		}
		queuesByPriority[0].Add(initNode);
		MapNode node;
		while (_TryDequeue(out node))
		{
			usedNodes[node] = -1;
			using TempHashSet<MapNode> recentlyUsed = TempHashSet<MapNode>.Alloc();
			int curTier = mode2.GetMapNodeData(node).TierRange?.Min ?? (-1);
			DesiredTierDeltaRules[] desiredTierDeltas = DesiredTierDeltas;
			foreach (DesiredTierDeltaRules dtdr in desiredTierDeltas)
			{
				if (curTier < dtdr.SourceLowTierRange.Min || curTier > dtdr.SourceLowTierRange.Max)
				{
					continue;
				}
				int desiredAdjTier = curTier + dtdr.SourceLowTierDelta;
				if (desiredAdjTier < MinLowTier || desiredAdjTier > MaxLowTier)
				{
					continue;
				}
				MapNode best = GetBestAdjNode(node, desiredAdjTier, dtdr, usedNodes, recentlyUsed, originalTiers, mode2);
				if (best != null)
				{
					recentlyUsed.Add(best);
					if (!usedNodes.TryGetValue(best, out var curPriority) || dtdr.Priority < curPriority)
					{
						int highTier = Mathx.Min(desiredAdjTier + dtdr.HighTierSpread, MaxHighTier);
						int lowTier = Mathx.Max(highTier - dtdr.HighTierSpread, MinLowTier);
						mode2.GetMapNodeData(best).TierRange = new Range<int>(lowTier, highTier);
						usedNodes[best] = dtdr.Priority;
						_Remove(best);
						queuesByPriority[dtdr.Priority].Add(best);
					}
				}
			}
		}
		void _Remove(MapNode item)
		{
			for (int j = 0; j < queuesByPriority.Length && !queuesByPriority[j].Remove(item); j++)
			{
			}
		}
		bool _TryDequeue([MaybeNullWhen(false)] out MapNode reference)
		{
			foreach (List<MapNode> queue in queuesByPriority)
			{
				if (queue.Count > 0)
				{
					reference = queue[0];
					queue.RemoveAt(0);
					return true;
				}
			}
			reference = null;
			return false;
		}
	}

	/// <summary>
	/// Returns the map node adjacent to the specified node that is closest in its current tier to the specified tier,
	/// or null if it has no available adjacent nodes.
	/// </summary>
	private MapNode? GetBestAdjNode(MapNode node, int desiredAdjTier, DesiredTierDeltaRules dtdr, Dictionary<MapNode, int> usedNodes, HashSet<MapNode> recentlyUsedNodes, Dictionary<MapNode, int> originalTiers, CareerGameModeManager mode)
	{
		MapNode best = null;
		int bestAvailableConnections = int.MinValue;
		int bestTierDist = int.MaxValue;
		foreach (MapNode connection in node.Connections)
		{
			MapNode adjNode = connection;
			int originalAdjTier = originalTiers[adjNode];
			if (originalAdjTier >= MinChangeableLowTier && originalAdjTier <= MaxChangeableLowTier && !recentlyUsedNodes.Contains(adjNode))
			{
				if (!usedNodes.TryGetValue(adjNode, out var usedPriority) || dtdr.Priority < usedPriority)
				{
					int availableConnections = Mathx.Min(CountAvailableConnections(adjNode, dtdr.Priority, usedNodes), dtdr.PreferredAvailableConnections);
					int tierDist = Mathx.Abs(desiredAdjTier - originalAdjTier);
					_UpdateBest(availableConnections, tierDist);
				}
				else if (desiredAdjTier == (mode.GetMapNodeData(adjNode).TierRange?.Min ?? (-1)))
				{
					int availableConnections2 = int.MaxValue;
					int tierDist2 = -1;
					_UpdateBest(availableConnections2, tierDist2);
				}
			}
			void _UpdateBest(int num, int num2)
			{
				if (_IsBetter(num, num2))
				{
					best = adjNode;
					bestAvailableConnections = num;
					bestTierDist = num2;
				}
			}
		}
		return best;
		bool _IsBetter(int num, int num2)
		{
			if (num != bestAvailableConnections)
			{
				return num > bestAvailableConnections;
			}
			return num2 < bestTierDist;
		}
	}

	/// <summary>
	/// Returns the number of available connections that can come after the specified node at the specified priority.
	/// </summary>
	private static int CountAvailableConnections(MapNode node, int priority, Dictionary<MapNode, int> usedNodes)
	{
		int total = 0;
		foreach (MapNode adjNode in node.Connections)
		{
			if (!usedNodes.TryGetValue(adjNode, out var adjPriority) || priority < adjPriority)
			{
				total++;
			}
		}
		return total;
	}
}
