using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Modes;
using Cosmoteer.Modes.Career;
using Cosmoteer.Nebulas;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// The base class for classes that spawn objects into the game simulation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class SimObjectSpawner : SimSpawner
{
	/// <summary>
	/// Specifies where the root of a spawn should be centered.
	/// </summary>
	public enum RootLocationMode
	{
		/// <summary>
		/// The spawn should be centered on the parent's location.
		/// </summary>
		Parent,
		/// <summary>
		/// The spawn should be centered on the grandparent's location.
		/// </summary>
		Grandparent,
		/// <summary>
		/// The spawn should be centered on the world (0,0) point.
		/// </summary>
		WorldCenter,
		/// <summary>
		/// The spawn will be centered on an object tagged with RootLocationTag.
		/// </summary>
		Tag,
		/// <summary>
		/// The spawn will be centered on the lowest-tier FTL gate.
		/// </summary>
		MinTierGate
	}

	/// <summary>
	/// Specifies a dynamic value to use when spawning objects.
	/// </summary>
	public enum DynamicValueMode
	{
		/// <summary>
		/// The value will not be modified.
		/// </summary>
		None,
		/// <summary>
		/// The value will be modified based on the parent's distance to the grandparent.
		/// </summary>
		ParentToGrandparent,
		/// <summary>
		/// The value will be modified based on the parent's distance to the world (0,0) point.
		/// </summary>
		ParentToWorldCenter,
		/// <summary>
		/// The value will be modified based on the game area's area in square kilometers.
		/// </summary>
		AreaSquareKM,
		/// <summary>
		/// The value will be modified based on the game area's radius in kilometers.
		/// </summary>
		AreaRadiusKM
	}

	[ThreadStatic]
	protected static ID<FactionRules>? s_synchronizedFaction;

	[ThreadStatic]
	protected static int s_synchronizeFactionsCount;

	[ThreadStatic]
	protected static int? s_synchronizedAllegiance;

	[ThreadStatic]
	protected static int s_synchronizedAllegianceCount;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<SimObjectSpawner>>? Tags;

	[Serialize(Optional = true)]
	[PortableHash]
	public float SpawnChance = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public int ForEachRootMax = 1;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> Count = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public int Retries = 500;

	[Serialize(Optional = true)]
	[PortableHash]
	public DynamicValueMode MultiplyCount;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> Distance;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool SortByDistanceToSpawnPoint;

	[Serialize(Optional = true)]
	[PortableHash]
	public RootLocationMode RootLocation;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<SimObjectSpawner>? RootLocationTag;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<SimObjectSpawner>? RootLocationFarthestFromTag;

	[Serialize(Optional = true)]
	[PortableHash]
	public DynamicValueMode MultiplyDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public DynamicValueMode AddDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinDistanceFromSiblings = float.NegativeInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinDistanceFromSiblingOrbits = float.NegativeInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public Angle MinAngleFromSiblings = 0f - (float)Halfling.Geometry.Angle.ThreeSixty;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinDistanceFromCousins = float.NegativeInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinDistanceFromCousinOrbits = float.NegativeInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public Angle MinAngleFromCousins = float.NegativeInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public List<(ID<SimObjectSpawner> Tag, float Distance)>? MinDistanceFromTags;

	[Serialize(Optional = true)]
	[PortableHash]
	public List<(ID<SimObjectSpawner> Tag, float Distance)>? MaxDistanceFromTags;

	[Serialize(Optional = true)]
	[PortableHash]
	public List<(ID<SimObjectSpawner> Tag, float Distance)>? MinDistanceFromTagOrbits;

	[Serialize(Optional = true)]
	[PortableHash]
	public List<(ID<SimObjectSpawner> Tag, Angle Angle)>? MinAngleFromTags;

	[Serialize(Optional = true)]
	[PortableHash]
	public List<(ID<NebulaTypeRules> Type, float Distance)>? MaxDistanceFromNebulas;

	[Serialize(Optional = true)]
	[PortableHash]
	public List<(ID<NebulaTypeRules> Type, float Distance)>? MinDistanceFromNebulas;

	[Serialize(Optional = true)]
	[PortableHash]
	public Arc Angle = Arc.ThreeSixty;

	[Serialize(Optional = true)]
	[PortableHash]
	public int SpawnsPerSlice;

	[Serialize(Optional = true)]
	[PortableHash]
	public float SpawnSlicePadding;

	[Serialize(Optional = true)]
	public bool SuppressLocationAssertions;

	[Serialize(Optional = true)]
	[PortableHash]
	public SimSpawner[]? SubSpawners;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<int>? RandomSubSpawnerCount;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool SynchronizeFactions;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool SynchronizeAllegiance;

	/// <summary>
	/// Spawns into the specified SimRoot using the specified random number generator and relative to the specified location.
	/// </summary>
	protected sealed override void DoSpawn(SimRoot sim, Rand rand, List<SpawnedObject> parentTree, ref uint nextBatchNum, ref uint nextFleetNum, bool loadInstantly, List<SpawnedObject> cousins, SpawnedObjectCollection spawnedObjects, HashSet<ID<SpawnFlag>>? spawnFlags, float areaRadius)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		if (parentTree == null)
		{
			throw new ArgumentNullException("parentTree");
		}
		if (cousins == null)
		{
			throw new ArgumentNullException("cousins");
		}
		if (spawnedObjects == null)
		{
			throw new ArgumentNullException("spawnedObjects");
		}
		if (!(SpawnChance > 0f) || !(rand.Single() <= SpawnChance))
		{
			return;
		}
		if (SynchronizeFactions)
		{
			s_synchronizeFactionsCount++;
		}
		if (SynchronizeAllegiance)
		{
			s_synchronizedAllegianceCount++;
		}
		using TempList<SpawnedObject> siblings = TempList<SpawnedObject>.Alloc();
		List<Vector2> rootLocs = GetRootLocations(RootLocation, sim, rand, parentTree, spawnedObjects);
		float extraDist = GetDynamicValue(AddDistance, parentTree, areaRadius);
		Direction sliceOffset = ((SpawnsPerSlice > 0 && Angle.Width == Halfling.Geometry.Angle.ThreeSixty) ? rand.Direction() : Direction.Zero);
		int wholeSpawnSeed = rand.Int32();
		List<(Vector2, object, float)> spawns = new List<(Vector2, object, float)>();
		List<(SpawnedObject Obj, List<SpawnedObject> List)> removeFromLists = new List<(SpawnedObject, List<SpawnedObject>)>();
		foreach (Vector2 rootLoc in rootLocs)
		{
			int count = GetCount(sim, rand, parentTree, areaRadius);
			for (int i = 0; i < count; i++)
			{
				object spawnData = GetSpawnData(sim, i, count, rand);
				float radius = GetRadius(sim, rand, spawnData);
				Vector2? location = GetLocation(sim, i, count, rand, spawnData, radius, rootLoc, extraDist, sliceOffset, parentTree, cousins, siblings, spawnedObjects, areaRadius);
				SpawnedObject so;
				if (location.HasValue)
				{
					Vector2 loc = location.GetValueOrDefault();
					Circle c = new Circle(in loc, radius);
					so = new SpawnedObject(c);
					spawns.Add((loc, spawnData, radius));
					siblings.Add(so);
					cousins.Add(so);
					removeFromLists.Add((so, cousins));
					_AddTags(Tags);
					_AddTags(GetExtraTags(spawnData));
					continue;
				}
				if (SuppressLocationAssertions)
				{
				}
				break;
				void _AddTags(HashSet<ID<SimObjectSpawner>>? hashSet)
				{
					if (hashSet != null && hashSet.Count > 0)
					{
						foreach (ID<SimObjectSpawner> tag in hashSet)
						{
							if (!spawnedObjects.TryGetValue(tag, out List<SpawnedObject> tagLocsList))
							{
								spawnedObjects.Add(tag, tagLocsList = new List<SpawnedObject>());
							}
							tagLocsList.Add(so);
							removeFromLists.Add((so, tagLocsList));
						}
					}
				}
			}
		}
		if (SortByDistanceToSpawnPoint && sim.Game.Mode is CareerGameModeManager mode)
		{
			Vector2 origin = mode.GetMapNodeData(sim.MapNode).SpawnPoint;
			spawns.Sort(((Vector2 Loc, object? Data, float Radius) tuple3, (Vector2 Loc, object? Data, float Radius) tuple4) => tuple3.Loc.DistanceSquaredTo(in origin).CompareTo(tuple4.Loc.DistanceSquaredTo(in origin)));
		}
		foreach (var (so2, list) in removeFromLists)
		{
			list.Remove(so2);
		}
		uint newBatchNum = nextBatchNum++;
		for (int i2 = 0; i2 < spawns.Count; i2++)
		{
			var (loc2, spawnData2, radius2) = spawns[i2];
			using TempList<(ObjectID?, Ship, StasisSpawner, int?)> spawned = TempList<(ObjectID?, Ship, StasisSpawner, int?)>.Alloc();
			DoSpawn(sim, rand, wholeSpawnSeed, i2, spawns.Count, spawnData2, loc2, parentTree, spawnedObjects, areaRadius, loadInstantly, spawned);
			SpawnedObject mainSO = null;
			uint newFleetNum = nextFleetNum++;
			foreach (var s in spawned)
			{
				SpawnedObject so3 = ((s.Item2 != null) ? new SpawnedObject(s.Item2, newBatchNum, newFleetNum) : new SpawnedObject(new Circle(in loc2, radius2), s.Item1, s.Item3, newBatchNum, newFleetNum, s.Item4));
				if (mainSO == null)
				{
					mainSO = so3;
				}
				cousins.Add(so3);
				_AddTags2(Tags);
				_AddTags2(GetExtraTags(spawnData2));
				void _AddTags2(HashSet<ID<SimObjectSpawner>>? tags)
				{
					if (tags != null && tags.Count > 0)
					{
						foreach (ID<SimObjectSpawner> tag in tags)
						{
							if (!spawnedObjects.TryGetValue(tag, out List<SpawnedObject> tagLocsList))
							{
								spawnedObjects.Add(tag, tagLocsList = new List<SpawnedObject>());
							}
							tagLocsList.Add(so3);
						}
					}
				}
			}
			if (SubSpawners == null || mainSO == null)
			{
				continue;
			}
			using TempList<SpawnedObject> theirCousins = TempList<SpawnedObject>.Alloc();
			parentTree.Add(mainSO);
			int dbgCount = parentTree.Count;
			List<SimSpawner> subSpawners = new List<SimSpawner>(SubSpawners.Where((SimSpawner simSpawner) => simSpawner.Conditions?.CheckConditions(sim, i2, loc2, spawnFlags) ?? true));
			Range<int>? randomSubSpawnerCount = RandomSubSpawnerCount;
			if (randomSubSpawnerCount.HasValue)
			{
				Range<int> randomSubSpawnerCount2 = randomSubSpawnerCount.GetValueOrDefault();
				using TempFloatRouletteWheel<SimSpawner> wheel = TempFloatRouletteWheel<SimSpawner>.Alloc();
				SimSpawner[] subSpawners2 = SubSpawners;
				foreach (SimSpawner ss in subSpawners2)
				{
					SpawnConditions? conditions = ss.Conditions;
					if (conditions == null || conditions.CheckConditions(sim, i2, loc2, spawnFlags))
					{
						wheel.Add(ss, 1f / ss.RandomWeight);
					}
				}
				int subSpawnerCount = rand.Int32(randomSubSpawnerCount2);
				while (subSpawners.Count > subSpawnerCount)
				{
					subSpawners.Remove(wheel.RemoveRandom(rand).Object);
				}
			}
			foreach (SimSpawner spawner in subSpawners)
			{
				spawner.Spawn(sim, rand, parentTree, i2, ref nextBatchNum, ref nextFleetNum, loadInstantly, theirCousins, spawnedObjects, spawnFlags, areaRadius);
			}
			parentTree.RemoveAt(parentTree.Count - 1);
		}
		if (SynchronizeAllegiance)
		{
			s_synchronizedAllegianceCount--;
			if (s_synchronizedAllegianceCount == 0)
			{
				s_synchronizedAllegiance = null;
			}
		}
		if (SynchronizeFactions)
		{
			s_synchronizeFactionsCount--;
			if (s_synchronizeFactionsCount == 0)
			{
				s_synchronizedFaction = null;
			}
		}
	}

	/// <summary>
	/// Spawns into the specified SimRoot using the specified random number generator and at the specified location.
	/// </summary>
	protected abstract void DoSpawn(SimRoot sim, Rand rand, int wholeSpawnSeed, int index, int totalCount, object? spawnData, Vector2 loc, List<SpawnedObject> parentTree, SpawnedObjectCollection spawnedObjects, float areaRadius, bool loadInstantly, List<(ObjectID? ObjectID, Ship? Ship, StasisSpawner? StasisSpawner, int? PlayerIndex)> spawned);

	/// <summary>
	/// Returns the number of objects to spawn.
	/// </summary>
	protected virtual int GetCount(SimRoot sim, Rand rand, List<SpawnedObject> parentTree, float areaRadius)
	{
		float f = GetDynamicValue(MultiplyCount, parentTree, areaRadius, 1f);
		int low = (int)Mathx.Ceiling(Count.Min * f);
		int high = (int)Mathx.Ceiling(Count.Max * f);
		return rand.Int32(low, high);
	}

	/// <summary>
	/// Returns any custom data needed to spawn an object.
	/// </summary>
	protected virtual object? GetSpawnData(SimRoot sim, int i, int totalCount, Rand rand)
	{
		return null;
	}

	/// <summary>
	/// Returns the radius of the spawned object, which is used to prevent other objects from spawning overtop.
	/// </summary>
	protected virtual float GetRadius(SimRoot sim, Rand rand, object? spawnData)
	{
		return 0f;
	}

	/// <summary>
	/// Returns the location of an object to spawn, or null if no location could be found.
	/// </summary>
	protected virtual Vector2? GetLocation(SimRoot sim, int i, int totalCount, Rand rand, object? spawnData, float radius, Vector2 rootLoc, float extraDist, Direction sliceOffset, List<SpawnedObject> parentTree, List<SpawnedObject> cousins, TempList<SpawnedObject> siblings, SpawnedObjectCollection spawnedObjects, float areaRadius)
	{
		for (int t = 0; t <= Retries; t++)
		{
			Vector2 loc = GetCandidateLocation(sim, i, totalCount, rand, spawnData, rootLoc, extraDist, sliceOffset, parentTree, cousins, siblings, spawnedObjects, areaRadius);
			if (CheckLocation(sim, new Circle(in loc, radius), rootLoc, spawnData, siblings, cousins, spawnedObjects))
			{
				return loc;
			}
		}
		return null;
	}

	protected virtual HashSet<ID<SimObjectSpawner>>? GetExtraTags(object? spawnData)
	{
		return null;
	}

	/// <summary>
	/// Returns a candidate location to check for legality.
	/// </summary>
	protected virtual Vector2 GetCandidateLocation(SimRoot sim, int i, int totalCount, Rand rand, object? spawnData, Vector2 rootLoc, float extraDist, Direction sliceOffset, List<SpawnedObject> parentTree, List<SpawnedObject> cousins, TempList<SpawnedObject> siblings, Dictionary<ID<SimObjectSpawner>, List<SpawnedObject>> byTag, float areaRadius)
	{
		Arc spawnArc;
		if (SpawnsPerSlice > 0)
		{
			int slices = (int)Mathx.Ceiling((float)totalCount / (float)SpawnsPerSlice);
			int slice = i % slices;
			Angle sliceWidth = (float)Angle.Width / (float)slices;
			Angle padding = (float)sliceWidth * SpawnSlicePadding;
			spawnArc = new Arc(Angle.NearEdge + (float)sliceWidth * (float)slice + padding + (float)sliceOffset, (float)sliceWidth - (float)padding * 2f);
		}
		else
		{
			spawnArc = Angle;
		}
		float distF = GetDynamicValue(MultiplyDistance, parentTree, areaRadius, 1f);
		float minDist = Distance.Min * distF + extraDist;
		float maxDist = Distance.Max * distF + extraDist;
		float dist = Mathx.Sqrt(rand.Single() * (maxDist.Squared() - minDist.Squared()) + minDist.Squared());
		Direction angle = rand.Direction(spawnArc);
		return rootLoc + Vector2.FromAngle(angle) * dist;
	}

	/// <summary>
	/// Returns whether the specified location is valid.
	/// </summary>
	protected virtual bool CheckLocation(SimRoot sim, Circle loc, Vector2 rootLoc, object? spawnData, List<SpawnedObject> siblings, List<SpawnedObject> cousins, SpawnedObjectCollection spawnedObjects)
	{
		if (MaxDistanceFromNebulas != null)
		{
			bool hasNebula = false;
			float triSize = sim.Nebulas.TriangleSize;
			foreach (var (onlyType, dist) in MaxDistanceFromNebulas)
			{
				if (sim.Nebulas.GetInsideStrength(loc.Center, onlyType) > 0f)
				{
					hasNebula = true;
					break;
				}
				if (!(dist > 0f))
				{
					continue;
				}
				float radius = dist + triSize * 0.28867513f;
				using TempHashSet<ID<NebulaTypeRules>> types = TempHashSet<ID<NebulaTypeRules>>.Alloc();
				sim.Nebulas.GetApproxInside(new Circle(in loc.Center, radius), types);
				if (types.Contains(onlyType))
				{
					hasNebula = true;
					break;
				}
			}
			if (!hasNebula)
			{
				return false;
			}
		}
		if (MinDistanceFromNebulas != null)
		{
			float triSize2 = sim.Nebulas.TriangleSize;
			foreach (var (excludeType, dist2) in MinDistanceFromNebulas)
			{
				if (sim.Nebulas.GetInsideStrength(loc.Center, excludeType) > 0f)
				{
					return false;
				}
				if (!(dist2 > 0f))
				{
					continue;
				}
				float radius2 = dist2 + triSize2 * 0.28867513f;
				using TempHashSet<ID<NebulaTypeRules>> types2 = TempHashSet<ID<NebulaTypeRules>>.Alloc();
				sim.Nebulas.GetApproxInside(new Circle(in loc.Center, radius2), types2);
				if (types2.Contains(excludeType))
				{
					return false;
				}
			}
		}
		if (MinDistanceFromSiblings >= 0f || MinDistanceFromSiblingOrbits >= 0f || (float)MinAngleFromSiblings >= 0f)
		{
			foreach (SpawnedObject sib in siblings)
			{
				float d = loc.DistanceTo(in sib.Location);
				if (d <= MinDistanceFromSiblings)
				{
					return false;
				}
				float r1 = loc.DistanceTo(in rootLoc);
				float r2 = sib.Location.DistanceTo(in rootLoc);
				if (Mathx.Abs(r1 - r2) <= MinDistanceFromSiblingOrbits)
				{
					return false;
				}
				Direction d2 = rootLoc.DirectionTo(in loc.Center);
				Direction d3 = rootLoc.DirectionTo(in sib.Location.Center);
				if ((float)d2.AngularDistanceTo(d3) <= (float)MinAngleFromSiblings)
				{
					return false;
				}
			}
		}
		if (MinDistanceFromCousins >= 0f || MinDistanceFromCousinOrbits >= 0f || (float)MinAngleFromCousins >= 0f)
		{
			foreach (SpawnedObject cousin in cousins)
			{
				float d4 = loc.DistanceTo(in cousin.Location);
				if (d4 <= MinDistanceFromCousins)
				{
					return false;
				}
				float r3 = loc.Center.DistanceTo(in rootLoc);
				float r4 = cousin.Location.Center.DistanceTo(in rootLoc);
				if (Mathx.Abs(r3 - r4) <= MinDistanceFromCousinOrbits)
				{
					return false;
				}
				Direction d5 = rootLoc.DirectionTo(in loc.Center);
				Direction d6 = rootLoc.DirectionTo(in cousin.Location.Center);
				if ((float)d5.AngularDistanceTo(d6) <= (float)MinAngleFromCousins)
				{
					return false;
				}
			}
		}
		if (MinDistanceFromTags != null)
		{
			foreach (var (tag, dist3) in MinDistanceFromTags)
			{
				if (!spawnedObjects.TryGetValue(tag, out List<SpawnedObject> list))
				{
					continue;
				}
				foreach (SpawnedObject so in list)
				{
					float d7 = loc.DistanceTo(in so.Location);
					if (d7 <= dist3)
					{
						return false;
					}
				}
			}
		}
		if (MaxDistanceFromTags != null)
		{
			foreach (var maxDistanceFromTag in MaxDistanceFromTags)
			{
				var (tag2, dist4) = maxDistanceFromTag;
				if (!spawnedObjects.TryGetValue(tag2, out List<SpawnedObject> list2) || !list2.Any((SpawnedObject spawnedObject) => loc.DistanceTo(in spawnedObject.Location) < dist4))
				{
					return false;
				}
			}
		}
		if (MinDistanceFromTagOrbits != null)
		{
			foreach (var (tag3, dist5) in MinDistanceFromTagOrbits)
			{
				if (!spawnedObjects.TryGetValue(tag3, out List<SpawnedObject> list3))
				{
					continue;
				}
				foreach (SpawnedObject so2 in list3)
				{
					float r5 = loc.DistanceTo(in Vector2.Zero);
					float r6 = so2.Location.DistanceTo(in Vector2.Zero);
					if (Mathx.Abs(r5 - r6) <= dist5)
					{
						return false;
					}
				}
			}
		}
		if (MinAngleFromTags != null)
		{
			foreach (var (tag4, angle) in MinAngleFromTags)
			{
				if (!spawnedObjects.TryGetValue(tag4, out List<SpawnedObject> list4))
				{
					continue;
				}
				foreach (SpawnedObject so3 in list4)
				{
					Direction d8 = loc.Center.Direction;
					Direction d9 = so3.Location.Center.Direction;
					if ((float)d8.AngularDistanceTo(d9) <= (float)angle)
					{
						return false;
					}
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Returns the root location for the specified mode.
	/// </summary>
	protected List<Vector2> GetRootLocations(RootLocationMode mode, SimRoot sim, Rand rand, List<SpawnedObject> parentTree, SpawnedObjectCollection spawnedObjects)
	{
		List<Vector2> ret = new List<Vector2>();
		switch (mode)
		{
		case RootLocationMode.Parent:
			ret.Add(parentTree[parentTree.Count - 1].Location.Center);
			break;
		case RootLocationMode.Grandparent:
			ret.Add(parentTree[parentTree.Count - 2].Location.Center);
			break;
		case RootLocationMode.WorldCenter:
			ret.Add(Vector2.Zero);
			break;
		case RootLocationMode.Tag:
		{
			ID<SimObjectSpawner> rootLocTag = RootLocationTag ?? throw new InvalidOperationException("If RootLocation is Tag then RootLocationTag must be specified.");
			if (!spawnedObjects.TryGetValue(rootLocTag, out List<SpawnedObject> candidates) || candidates.Count == 0)
			{
				break;
			}
			List<Vector2> candidatePoints = new List<Vector2>(candidates.Select((SpawnedObject so) => so.Location.Center));
			for (int i = 0; i < ForEachRootMax; i++)
			{
				if (candidatePoints.Count <= 0)
				{
					break;
				}
				ID<SimObjectSpawner>? rootLocationFarthestFromTag = RootLocationFarthestFromTag;
				List<SpawnedObject> objs;
				if (rootLocationFarthestFromTag.HasValue)
				{
					ID<SimObjectSpawner> farthestFromTag = rootLocationFarthestFromTag.GetValueOrDefault();
					if (!spawnedObjects.TryGetValue(farthestFromTag, out objs))
					{
						objs = new List<SpawnedObject>();
					}
					Vector2 farthest = candidatePoints.MaxBy(_SqrDistanceToNearest);
					ret.Add(farthest);
					candidatePoints.Remove(farthest);
				}
				else
				{
					ret.Add(rand.RemoveElement(candidatePoints));
				}
				float _SqrDistanceToNearest(Vector2 point)
				{
					float sqrDist = float.PositiveInfinity;
					foreach (SpawnedObject so in objs)
					{
						sqrDist = Mathx.Min(sqrDist, so.Location.Center.DistanceSquaredTo(in point));
					}
					return sqrDist;
				}
			}
			break;
		}
		case RootLocationMode.MinTierGate:
		{
			GameModeManager mode2 = sim.Game.Mode;
			CareerGameModeManager gameMode = mode2 as CareerGameModeManager;
			if (gameMode == null)
			{
				throw new InvalidOperationException("Cannot use MinTierGate with game modes other than career mode.");
			}
			ret.Add(FtlGate.GetGates(sim)
				.MinBy(gate => gameMode.GetMapNodeData(gate.DestinationNode).TierRange.Value.Min)
				.DetWorldCenter);
			break;
		}
		default:
			throw new Exception("Unknown RootLocation");
		}
		return ret;
	}

	/// <summary>
	/// Returns a dynamic value for the specified mode.
	/// </summary>
	protected static float GetDynamicValue(DynamicValueMode mode, List<SpawnedObject> parentTree, float areaRadius, float noneValue = 0f)
	{
		switch (mode)
		{
		case DynamicValueMode.None:
			return noneValue;
		case DynamicValueMode.ParentToGrandparent:
			return parentTree[parentTree.Count - 1].Location.Center.DistanceTo(in parentTree[parentTree.Count - 2].Location.Center);
		case DynamicValueMode.ParentToWorldCenter:
			return parentTree[parentTree.Count - 1].Location.Center.Length;
		case DynamicValueMode.AreaSquareKM:
			return (areaRadius / 1000f).Squared() * (float)Math.PI;
		case DynamicValueMode.AreaRadiusKM:
			return areaRadius / 1000f;
		default:
			throw new Exception("Unknown AddDistance");
		}
	}
}
