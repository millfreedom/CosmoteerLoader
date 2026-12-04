using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Random;

namespace Cosmoteer.Modes.Pvp.Domination;

/// <summary>
/// Generates random maps for Domination mode games.
/// </summary>
internal class DominationMap
{
	[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
	public struct DoodadSpawnInfo(DoodadRules rules, Vector2 loc, Direction rot, ulong seed, SimSpawner.SpawnConditions? conditions)
	{
		public required DoodadRules Rules = rules;

		public required Vector2 Location = loc;

		public required Direction Rotation = rot;

		public required ulong Seed = seed;

		public SimSpawner.SpawnConditions? Conditions = conditions;
	}

	private const int MAX_TRIES = 100;

	public readonly List<(CapturePoint CapturePoint, int GeneratorIndex)> CapturePoints = new List<(CapturePoint, int)>();

	public readonly List<SpawnPoint> SpawnPoints = new List<SpawnPoint>();

	public readonly List<DoodadSpawnInfo> Doodads = new List<DoodadSpawnInfo>();

	public readonly HashSet<ID<SimSpawner.SpawnFlag>> SpawnFlags = new HashSet<ID<SimSpawner.SpawnFlag>>();

	/// <summary>
	/// Generates a new DominationMap.
	/// </summary>
	public static DominationMap Generate(DominationModeRules rules, DominationMapRules mapRules, DominationInit init, out NebulaSpawner.NebulaSymmetry nebulaSymmetry)
	{
		FastRand rand = new FastRand(init.RandSeed);
		DominationMap map;
		do
		{
			map = TryGenerate(rand, rules, mapRules, init, out nebulaSymmetry);
		}
		while (map == null);
		return map;
	}

	/// <summary>
	/// Tries to generate a new DominationMap.
	/// </summary>
	private static DominationMap? TryGenerate(FastRand rand, DominationModeRules rules, DominationMapRules mapRules, DominationInit init, out NebulaSpawner.NebulaSymmetry nebulaSymmetry)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		if (init == null)
		{
			throw new ArgumentNullException("init");
		}
		DominationMap map = new DominationMap();
		if (!init.SpawnAsteroids)
		{
			map.SpawnFlags.Add(new ID<SimSpawner.SpawnFlag>("disable_asteroids"));
		}
		int[] cpCounts = (int[])mapRules.CapturePointTypeCounts.Clone();
		int[] startingCPCounts = (int[])mapRules.StartingCapturePointTypeCountsPerTeam.Clone();
		DoodadTypeCount[] doodadCounts = (DoodadTypeCount[])mapRules.DoodadTypeCounts?.Clone();
		int nameIndex = 0;
		for (int type = 0; type < cpCounts.Length; type++)
		{
			int extraCount = cpCounts[type] % mapRules.Teams;
			if (extraCount > 0)
			{
				cpCounts[type] -= extraCount;
				cpCounts[type]++;
			}
		}
		if (doodadCounts != null)
		{
			for (int i = 0; i < doodadCounts.Length; i++)
			{
				int extraCount2 = doodadCounts[i].Count % mapRules.Teams;
				if (extraCount2 > 0)
				{
					doodadCounts[i].Count -= extraCount2;
				}
			}
		}
		Circle mapCircle = ComputeMapCircle(rules, cpCounts, mapRules.Teams);
		bool mirrored = mapRules.Teams == 2 && rand.Boolean();
		nebulaSymmetry = new NebulaSpawner.NebulaSymmetry(mirrored, mapRules.Teams);
		SpawnPointRules spRules = rules.SpawnPointType;
		int team = 0;
		List<(Vector2, Direction)> spawnLocations = GetSpawnLocations(rand, mapCircle, mirrored, mapRules.Teams);
		foreach (var item in spawnLocations)
		{
			Vector2 loc = item.Item1;
			map.SpawnPoints.Add(new SpawnPoint(spRules, loc, loc.DirectionTo(in mapCircle.Center), team));
			team++;
		}
		using (TempList<int> loneCPs = TempList<int>.Alloc())
		{
			for (int j = 0; j < cpCounts.Length; j++)
			{
				if (cpCounts[j] % mapRules.Teams > 0)
				{
					loneCPs.Add(j);
					cpCounts[j]--;
				}
			}
			rand.RandomizeOrder(loneCPs);
			foreach (int type2 in loneCPs)
			{
				CapturePointRules cpRules = rules.CapturePointTypes[type2];
				Vector2? loc2 = map.GetLoneLocation(rand, mapCircle, cpRules.Radius, mirrored, cpRules.MinDistanceBuffer, useMinDistanceBuffer: true);
				if (!loc2.HasValue)
				{
					return null;
				}
				int genIndex = ((cpRules.RandomGenerators != null) ? rand.Int32(0, cpRules.RandomGenerators.Length - 1) : 0);
				map.CapturePoints.Add((new CapturePoint(cpRules, loc2.Value, -1, init, nameIndex++), genIndex));
			}
		}
		using (TempList<int> siblingSets = TempList<int>.Alloc())
		{
			for (int k = 0; k < cpCounts.Length; k++)
			{
				while (cpCounts[k] > 0)
				{
					siblingSets.Add(k);
					cpCounts[k] -= mapRules.Teams;
				}
			}
			rand.RandomizeOrder(siblingSets);
			foreach (int type3 in siblingSets)
			{
				CapturePointRules cpRules2 = rules.CapturePointTypes[type3];
				List<(Vector2, Direction)> setLocations = map.GetSetLocations(rand, mapCircle, cpRules2.Radius, mirrored, cpRules2.MinDistanceBuffer, mapRules.Teams, useMinDistanceBuffer: true);
				if (setLocations == null)
				{
					return null;
				}
				int firstCPTeam = map.GetClosestSpawnPoint(setLocations[0].Item1).Team;
				int genIndex2 = ((cpRules2.RandomGenerators != null) ? rand.Int32(0, cpRules2.RandomGenerators.Length - 1) : 0);
				for (int l = 0; l < setLocations.Count; l++)
				{
					Vector2 loc3 = setLocations[l].Item1;
					int startingTeam = ((startingCPCounts[type3] > 0) ? ((firstCPTeam + l) % mapRules.Teams) : (-1));
					map.CapturePoints.Add((new CapturePoint(cpRules2, loc3, startingTeam, init, nameIndex++), genIndex2));
				}
				startingCPCounts[type3]--;
			}
		}
		if (doodadCounts != null)
		{
			using TempList<int> siblingSets2 = TempList<int>.Alloc();
			for (int m = 0; m < doodadCounts.Length; m++)
			{
				while (doodadCounts[m].Count > 0)
				{
					siblingSets2.Add(m);
					doodadCounts[m].Count -= mapRules.Teams;
				}
			}
			rand.RandomizeOrder(siblingSets2);
			foreach (int type4 in siblingSets2)
			{
				DoodadTypeCount typeCount = doodadCounts[type4];
				DoodadRules dr = GameApp.Rules.GetDoodadRules(typeCount.DoodadID);
				List<(Vector2, Direction)> setLocations2 = map.GetSetLocations(rand, mapCircle, dr.SpawnRadius, mirrored, float.Epsilon, mapRules.Teams, useMinDistanceBuffer: false);
				if (setLocations2 == null)
				{
					continue;
				}
				ulong seed = rand.UInt64();
				foreach (var (loc4, rot) in setLocations2)
				{
					map.Doodads.Add(new DoodadSpawnInfo(dr, loc4, rot, seed, typeCount.Conditions));
				}
			}
		}
		return map;
	}

	/// <summary>
	/// Calculates and returns the Circle in which capture and spawn points can be placed.
	/// </summary>
	private static Circle ComputeMapCircle(DominationModeRules rules, int[] cpCounts, int teams)
	{
		float area = (float)teams * rules.SpawnPointType.AreaExpand;
		for (int i = 0; i < cpCounts.Length; i++)
		{
			area += rules.CapturePointTypes[i].AreaExpand;
		}
		float r = Mathx.Sqrt(area / (float)Math.PI);
		return new Circle(in Vector2.Zero, r);
	}

	/// <summary>
	/// Returns the location for a lone capture point.
	/// </summary>
	private Vector2? GetLoneLocation(Rand rand, Circle mapCircle, float radius, bool mirrored, float minDistance, bool useMinDistanceBuffer)
	{
		if (mirrored)
		{
			int tries = 0;
			Vector2 loc;
			do
			{
				if (tries >= 100)
				{
					return null;
				}
				loc = new Vector2(mapCircle.Center.X, mapCircle.Center.Y + rand.Single(0f - mapCircle.Radius, mapCircle.Radius));
				tries++;
			}
			while (!IsValidLocation(new Circle(in loc, radius), minDistance, Enumerable.Empty<(Vector2, Direction)>(), useMinDistanceBuffer));
			return loc;
		}
		if (IsValidLocation(new Circle(in mapCircle.Center, radius), minDistance, Enumerable.Empty<(Vector2, Direction)>(), useMinDistanceBuffer))
		{
			return mapCircle.Center;
		}
		return null;
	}

	/// <summary>
	/// Returns the locations for a set of spawn points.
	/// </summary>
	private static List<(Vector2 Loc, Direction Rot)> GetSpawnLocations(Rand rand, Circle mapCircle, bool mirrored, int teams)
	{
		List<(Vector2, Direction)> ret = new List<(Vector2, Direction)>();
		Vector2 loc = mapCircle.FindPointAtDirection(mirrored ? Direction.Left : rand.Direction());
		ret.Add((loc, Direction.Zero));
		ret.AddRange(GetSiblingLocations(loc, Direction.Zero, mirrored, teams));
		return ret;
	}

	/// <summary>
	/// Returns the locations for a set of capture points.
	/// </summary>
	private List<(Vector2 Loc, Direction Rot)>? GetSetLocations(Rand rand, Circle mapCircle, float radius, bool mirrored, float minDistance, int teams, bool useMinDistanceBuffer)
	{
		List<(Vector2, Direction)> ret = new List<(Vector2, Direction)>();
		int tries = 0;
		Vector2 loc;
		Direction rot;
		do
		{
			if (tries >= 100)
			{
				return null;
			}
			loc = rand.PointInside(mapCircle);
			rot = rand.Direction();
			ret.Clear();
			ret.AddRange(GetSiblingLocations(loc, rot, mirrored, teams));
			tries++;
		}
		while (loc.DistanceTo(in mapCircle.Center) < minDistance || !IsValidLocation(new Circle(in loc, radius), minDistance, ret, useMinDistanceBuffer));
		ret.Insert(0, (loc, rot));
		return ret;
	}

	/// <summary>
	/// Returns whether the specified location is valid for a new capture point.
	/// </summary>
	private bool IsValidLocation(Circle circle, float minDistance, IEnumerable<(Vector2 Loc, Direction Rot)> siblingLocs, bool useMinDistanceBuffer)
	{
		foreach (var capturePoint in CapturePoints)
		{
			CapturePoint cp = capturePoint.CapturePoint;
			float d = cp.Circle.DistanceTo(in circle);
			if (d < minDistance || (useMinDistanceBuffer && d < cp.Rules.MinDistanceBuffer))
			{
				return false;
			}
		}
		foreach (SpawnPoint sp in SpawnPoints)
		{
			float d2 = sp.Circle.DistanceTo(in circle);
			if (d2 < minDistance || (useMinDistanceBuffer && d2 < sp.Rules.MinDistanceBuffer))
			{
				return false;
			}
		}
		foreach (DoodadSpawnInfo doodad2 in Doodads)
		{
			DoodadSpawnInfo doodad = doodad2;
			Circle c = new Circle(in doodad.Location, doodad.Rules.SpawnRadius);
			float d3 = c.DistanceTo(in circle);
			if (d3 < minDistance || d3 < c.Radius)
			{
				return false;
			}
		}
		foreach (var siblingLoc in siblingLocs)
		{
			Vector2 sibling = siblingLoc.Loc;
			float d4 = circle.DistanceTo(new Circle(in sibling, circle.Radius));
			if (d4 < minDistance)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns the locations of the siblings of the specified location.
	/// </summary>
	private static IEnumerable<(Vector2 Loc, Direction Rot)> GetSiblingLocations(Vector2 loc, Direction rot, bool mirrored, int teams)
	{
		if (mirrored)
		{
			yield return (Loc: new Vector2(0f - loc.X, loc.Y), Rot: rot + Angle.OneEighty);
			yield break;
		}
		Angle a = (float)Angle.ThreeSixty / (float)teams;
		for (int i = 1; i < teams; i++)
		{
			yield return (Loc: loc.RotateAroundOrigin((float)a * (float)i), Rot: rot + (float)a * (float)i);
		}
	}

	/// <summary>
	/// Returns the spawn point that is closest to the specified location.
	/// </summary>
	private SpawnPoint GetClosestSpawnPoint(Vector2 loc)
	{
		SpawnPoint closest = null;
		float closestSqrDist = float.MaxValue;
		foreach (SpawnPoint sp in SpawnPoints)
		{
			float sqrDist = sp.Location.DistanceSquaredTo(in loc);
			if (sqrDist < closestSqrDist)
			{
				closest = sp;
				closestSqrDist = sqrDist;
			}
		}
		return closest ?? throw new Exception("There were no spawn points.");
	}
}
