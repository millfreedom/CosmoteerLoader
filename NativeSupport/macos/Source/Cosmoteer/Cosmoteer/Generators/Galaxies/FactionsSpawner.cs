using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Galaxies;

[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Factions")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class FactionsSpawner : GalaxySpawner
{
	/// <summary>
	/// Stores rules for how to spawn a faction's territory.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class FactionSpawnRules
	{
		[Serialize]
		[PortableHash]
		public ID<FactionRules> FactionID;

		[Serialize]
		[PortableHash]
		public float TerritoryRatio;

		[Serialize(Optional = true)]
		[PortableHash]
		public float AvoidOtherFactionsStrength = 0.2f;

		[Serialize(Optional = true)]
		[PortableHash]
		public float AvoidEdgeStrength = 0.2f;

		[Serialize(Optional = true)]
		[PortableHash]
		public float FactionStrengthExponent = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		public float MinFactionStrength;
	}

	[Serialize]
	[PortableHash]
	public FactionSpawnRules[] Factions;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<FactionRules>? RemainderFaction;

	[Serialize(Optional = true)]
	[PortableHash]
	public float RemainderFactionThreshold = 0.5f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinRemainderFactionStrength;

	[Serialize(Optional = true)]
	[PortableHash]
	public int AvoidIterations = 10;

	/// <summary>
	/// Spawns into the specified map using the specified random number generator.
	/// </summary>
	/// <param name="onNodeCreated">Should be called for every MapNode that is created.</param>
	protected override void DoSpawn(MapRoot map, Rand rand, Action<MapNode>? onNodeCreated)
	{
		Dictionary<FactionSpawnRules, Vector2> locs = GetFactionLocations(map, rand);
		FactionSpawnRules[] factions = Factions;
		foreach (FactionSpawnRules fsr in factions)
		{
			Vector2 startingLoc = locs[fsr];
			SpawnFaction(map, startingLoc, fsr);
		}
		SpawnRemainderFaction(map);
	}

	/// <summary>
	/// Returns the homeworld locations for the factions.
	/// </summary>
	private Dictionary<FactionSpawnRules, Vector2> GetFactionLocations(MapRoot map, Rand rand)
	{
		Circle bounds = Circle.BoundPoints(map.Nodes.Select((MapNode n) => n.Location)).Value;
		Dictionary<FactionSpawnRules, Vector2> locs = new Dictionary<FactionSpawnRules, Vector2>();
		FactionSpawnRules[] factions = Factions;
		foreach (FactionSpawnRules fsr in factions)
		{
			locs.Add(fsr, rand.PointInside(bounds));
		}
		for (int i = 0; i < AvoidIterations; i++)
		{
			FactionSpawnRules[] factions2 = Factions;
			foreach (FactionSpawnRules fsr2 in factions2)
			{
				Vector2 loc = locs[fsr2];
				Vector2 move = (bounds.Center - loc) * fsr2.AvoidEdgeStrength;
				FactionSpawnRules[] factions3 = Factions;
				foreach (FactionSpawnRules other in factions3)
				{
					if (other != fsr2)
					{
						Vector2 otherLoc = locs[other];
						move += (loc - otherLoc).Normalize() * Mathx.Max(1f - loc.DistanceTo(in otherLoc) / bounds.Radius, 0f) * fsr2.AvoidOtherFactionsStrength * bounds.Radius;
					}
				}
				locs[fsr2] = loc + move;
			}
		}
		return locs;
	}

	/// <summary>
	/// Spawns a faction's territory starting at the node closest to the specified location.
	/// </summary>
	private void SpawnFaction(MapRoot map, Vector2 startingLoc, FactionSpawnRules fsr)
	{
		MapNode startingNode = map.Nodes.GetNodeClosestTo(startingLoc);
		int startingCount = (int)Mathx.Ceiling((float)map.Nodes.NodeCount * fsr.TerritoryRatio);
		int count = startingCount;
		foreach (var item in map.Nodes.SearchAllNodesFrom(startingNode, requireJumpable: false))
		{
			MapNode node = item.Item1;
			float strength = Mathx.Pow((float)count / (float)startingCount, fsr.FactionStrengthExponent);
			if (strength >= fsr.MinFactionStrength)
			{
				node.SetFactionStrength(fsr.FactionID, strength);
			}
			count--;
			if (count <= 0)
			{
				break;
			}
		}
	}

	/// <summary>
	/// Spawns the remainder faction, if any.
	/// </summary>
	private void SpawnRemainderFaction(MapRoot map)
	{
		ID<FactionRules>? remainderFaction = RemainderFaction;
		if (!remainderFaction.HasValue)
		{
			return;
		}
		ID<FactionRules> id = remainderFaction.GetValueOrDefault();
		foreach (MapNode node in map.Nodes)
		{
			float totalStrength = node.FactionStrengths.Values.Sum();
			if (totalStrength < RemainderFactionThreshold)
			{
				float str = RemainderFactionThreshold - totalStrength;
				if (str >= MinRemainderFactionStrength)
				{
					node.SetFactionStrength(id, str);
				}
			}
		}
	}
}
