using System;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Generators.Names;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Galaxies;

/// <summary>
/// Spawns galaxy map nodes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MapNodes")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class MapNodesSpawner : GalaxySpawner
{
	[Serialize]
	[PortableHash]
	[Editable]
	public Range<int> Count;

	[Serialize]
	[PortableHash]
	[Editable]
	public Range<float> Distance;

	[Serialize]
	[PortableHash]
	[Editable]
	public float ConnectionRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public PerlinNoise2D? PerlinNoise;

	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public Range<float> NoiseRange = new Range<float>(0f, float.MaxValue);

	[Serialize(Optional = true)]
	[Editable]
	public NameGenerator? NameGenerator;

	/// <summary>
	/// Spawns into the specified map relative to the specified location using the specified random number generator.
	/// </summary>
	protected override void DoSpawn(MapRoot map, Rand rand, Action<MapNode>? onNodeCreated)
	{
		int count = rand.Int32(Count);
		uint perlinSeed = rand.UInt32();
		for (int i = 0; i < count; i++)
		{
			Vector2 loc = GetNodeLocation(map, rand, perlinSeed);
			string name = NameGenerator?.GenerateName(rand, 30);
			MapNode node = new MapNode(map.Game, loc, name, rand.UInt64());
			map.Nodes.AddNode(node);
			foreach (MapNode adj in map.Nodes.FindNodesWithin(new Circle(in loc, ConnectionRadius)))
			{
				if (adj != node && !CheckOverlappingConnections(map, node, adj))
				{
					map.Nodes.AddConnection(node, adj);
				}
			}
			onNodeCreated?.Invoke(node);
		}
	}

	/// <summary>
	/// Returns a random but legal location for a new node.
	/// </summary>
	private Vector2 GetNodeLocation(MapRoot map, Rand rand, uint perlinSeed)
	{
		if (map.Nodes.NodeCount == 0)
		{
			return Vector2.Zero;
		}
		int index = 0;
		Vector2 loc;
		do
		{
			MapNode existing = map.Nodes[index++ % map.Nodes.NodeCount];
			float distance = rand.Single(Distance);
			Direction dir = rand.Direction();
			loc = existing.Location + Vector2.FromAngle(dir) * distance;
		}
		while (!ValidateNodeLocation(map, loc, perlinSeed));
		return loc;
	}

	/// <summary>
	/// Returns whether it is valid to put a node at the specified location.
	/// </summary>
	private bool ValidateNodeLocation(MapRoot map, Vector2 loc, uint perlinSeed)
	{
		if (PerlinNoise != null)
		{
			float value = PerlinNoise.GetValue(loc, perlinSeed);
			if (value < NoiseRange.Min || value > NoiseRange.Max)
			{
				return false;
			}
		}
		float sqrMinDist = Distance.Min.Squared();
		foreach (MapNode existing in map.Nodes)
		{
			if (existing.Location.DistanceSquaredTo(in loc) < sqrMinDist)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether there are any existing connections that would overlap a connection between curNode and adjNode.
	/// </summary>
	private static bool CheckOverlappingConnections(MapRoot map, MapNode curNode, MapNode adjNode)
	{
		Segment s1 = new Segment(curNode.Location, adjNode.Location);
		foreach (MapNode n1 in map.Nodes)
		{
			if (n1 == curNode || n1 == adjNode)
			{
				continue;
			}
			foreach (MapNode n2 in n1.Connections)
			{
				if (n2 != curNode && n2 != adjNode && s1.IntersectsWith(new Segment(n1.Location, n2.Location)))
				{
					return true;
				}
			}
		}
		return false;
	}
}
