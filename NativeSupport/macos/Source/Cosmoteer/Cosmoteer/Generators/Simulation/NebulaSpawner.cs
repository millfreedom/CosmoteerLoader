using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Nebulas;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Spawns a nebula into the game simulation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Nebula")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class NebulaSpawner : SimObjectSpawner
{
	/// <summary>
	/// Can be pushed onto the data stack before generating nebulas to control the symmetry of nebula generation.
	/// </summary>
	public record NebulaSymmetry(bool Mirrored, int Slices);

	[Serialize]
	[PortableHash]
	public ID<NebulaTypeRules> NebulaType;

	[Serialize]
	[PortableHash]
	public float NebulaRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	public DynamicValueMode MultiplyNebulaRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	public DynamicValueMode AddNebulaRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<int>? NebulaSplatTriCount;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool UseIrregularSplatShape;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MaxDistanceFromWorldOrigin = float.PositiveInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? ContiguousPathCheckSearchIterations;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<NebulaTypeRules>>? OnlyReplaceNebulaTypes;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<NebulaTypeRules>>? DontReplaceNebulaTypes;

	[Serialize(Optional = true)]
	[PortableHash]
	public PerlinNoise2D? PerlinNoise;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> PerlinNoiseRange = new Range<float>(0f, float.PositiveInfinity);

	[Serialize(Optional = true)]
	[PortableHash]
	public float PerlinNoiseEdgeOffset;

	[Serialize(Optional = true)]
	[PortableHash]
	public float PerlinNoiseEdgeOffsetExponent = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float PerlinNoiseCenterOffset;

	[Serialize(Optional = true)]
	[PortableHash]
	public float PerlinNoiseCenterOffsetExponent = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool UsePolarPerlinCoordinates;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MinPerlinNebulaTris;

	/// <summary>
	/// Spawns into the specified SimRoot using the specified random number generator and at the specified location.
	/// </summary>
	protected override void DoSpawn(SimRoot sim, Rand rand, int wholeSpawnSeed, int index, int totalCount, object? spawnData, Vector2 loc, List<SpawnedObject> parentTree, SpawnedObjectCollection spawnedObjects, float areaRadius, bool loadInstantly, List<(ObjectID? ObjectID, Ship? Ship, StasisSpawner? StasisSpawner, int? PlayerIndex)> spawned)
	{
		float radius = NebulaRadius * SimObjectSpawner.GetDynamicValue(MultiplyNebulaRadius, parentTree, areaRadius, 1f) + SimObjectSpawner.GetDynamicValue(AddNebulaRadius, parentTree, areaRadius);
		Circle c = new Circle(in loc, radius);
		DataStack.TryGetValue<NebulaSymmetry>(out var symmetry);
		Range<int>? nebulaSplatTriCount = NebulaSplatTriCount;
		if (nebulaSplatTriCount.HasValue)
		{
			Range<int> countRange = nebulaSplatTriCount.GetValueOrDefault();
			GenerateSplatFrom(c, countRange, sim, rand, symmetry);
		}
		else
		{
			GenerateInCircle(c, sim, rand, symmetry);
		}
	}

	/// <summary>
	/// Generates the nebula within a circle.
	/// </summary>
	private void GenerateInCircle(Circle bounds, SimRoot sim, Rand rand, NebulaSymmetry? symmetry)
	{
		HashSet<TriCoord> coords = new HashSet<TriCoord>();
		sim.Nebulas.GetApproxInside(bounds, coords);
		float triSize = sim.Nebulas.TriangleSize;
		uint perlinSeed = rand.UInt32();
		Dictionary<TriCoord, ID<NebulaTypeRules>> prevTypes = new Dictionary<TriCoord, ID<NebulaTypeRules>>();
		foreach (TriCoord tri in coords.OrderBy((TriCoord t) => (t.Center * triSize).DistanceTo(in bounds.Center)))
		{
			if (TestLocation(bounds.Center, tri, triSize, perlinSeed, bounds.Radius, sim, symmetry))
			{
				prevTypes.Add(tri, sim.Nebulas[tri]);
				sim.Nebulas[tri] = NebulaType;
			}
		}
		if (MinPerlinNebulaTris <= 1)
		{
			return;
		}
		HashSet<TriCoord> floodedTris = new HashSet<TriCoord>();
		HashSet<TriCoord> checkedTris = new HashSet<TriCoord>();
		foreach (TriCoord tri2 in coords)
		{
			if (!checkedTris.Add(tri2))
			{
				continue;
			}
			sim.Nebulas.FloodFill(tri2, NebulaType, bounds, floodedTris);
			if (floodedTris.Count < MinPerlinNebulaTris)
			{
				foreach (TriCoord tri3 in floodedTris)
				{
					if (prevTypes.TryGetValue(tri3, out var prevType))
					{
						sim.Nebulas[tri3] = prevType;
					}
				}
			}
			floodedTris.Clear();
		}
	}

	/// <summary>
	/// Generates the nebula by "splatting" out from the center of the circle.
	/// </summary>
	private void GenerateSplatFrom(Circle bounds, Range<int> countRange, SimRoot sim, Rand rand, NebulaSymmetry? symmetry)
	{
		int count = rand.Int32(countRange);
		List<TriCoord> availableTris = new List<TriCoord>();
		HashSet<TriCoord> addedTris = new HashSet<TriCoord>();
		_AddAdjacentTri(sim.Nebulas.GetCoordUnderWorldPoint(bounds.Center));
		float triSize = sim.Nebulas.TriangleSize;
		uint perlinSeed = rand.UInt32();
		for (int i = 0; i < count; i++)
		{
			if (availableTris.Count <= 0)
			{
				break;
			}
			int index = rand.Int32(0, availableTris.Count - 1);
			TriCoord tri = availableTris[index];
			_RemoveTri(index);
			if (!UseIrregularSplatShape)
			{
				addedTris.Add(tri);
			}
			if (bounds.Contains(tri.Center * triSize) && TestLocation(bounds.Center, tri, triSize, perlinSeed, bounds.Radius, sim, symmetry))
			{
				sim.Nebulas[tri] = NebulaType;
				for (int edge = 0; edge < 3; edge++)
				{
					_AddAdjacentTri(tri.GetAtEdge(edge));
				}
			}
		}
		void _AddAdjacentTri(TriCoord item)
		{
			if (UseIrregularSplatShape ? addedTris.Add(item) : (!addedTris.Contains(item)))
			{
				int insertIndex = availableTris.BinarySearch(item);
				if (insertIndex < 0)
				{
					insertIndex = ~insertIndex;
				}
				availableTris.Insert(insertIndex, item);
			}
		}
		void _RemoveTri(int num)
		{
			TriCoord tri2 = availableTris[num];
			int low = num;
			while (low > 0 && availableTris[low - 1] == tri2)
			{
				low--;
			}
			int high;
			for (high = num; high < availableTris.Count - 1 && availableTris[high + 1] == tri2; high++)
			{
			}
			availableTris.RemoveRange(low, high - low + 1);
		}
	}

	/// <summary>
	/// Returns whether the specified location is allowed by the perlin noise (if any) and other conditions.
	/// </summary>
	private bool TestLocation(Vector2 nebulaCenter, TriCoord tri, float triSize, uint seed, float nebulaRadius, SimRoot sim, NebulaSymmetry? symmetry)
	{
		Vector2 triCenter = tri.Center * triSize;
		if (triCenter.LengthSquared > (MaxDistanceFromWorldOrigin - 0.57735026f * triSize).Squared())
		{
			return false;
		}
		ID<NebulaTypeRules> curType = sim.Nebulas[tri];
		if (OnlyReplaceNebulaTypes != null && !OnlyReplaceNebulaTypes.Contains(curType))
		{
			return false;
		}
		if (DontReplaceNebulaTypes != null && DontReplaceNebulaTypes.Contains(curType))
		{
			return false;
		}
		if (PerlinNoise != null)
		{
			Vector2 normalizedTriCenter = (triCenter - nebulaCenter) / nebulaRadius;
			if (symmetry != null)
			{
				if (symmetry.Mirrored && normalizedTriCenter.X > 0f)
				{
					normalizedTriCenter.X = 0f - normalizedTriCenter.X;
				}
				if (symmetry.Slices > 1)
				{
					Direction dir = normalizedTriCenter.Direction;
					dir = (Direction)Mathx.Wrap(dir, Direction.LowerBound, Direction.LowerBound + (float)Math.PI * 2f / (float)symmetry.Slices);
					normalizedTriCenter = Vector2.FromAngle(dir) * normalizedTriCenter.Length;
				}
			}
			float noise = (UsePolarPerlinCoordinates ? PerlinNoise.GetValue(new Vector2((float)normalizedTriCenter.Direction / ((float)Math.PI * 2f), normalizedTriCenter.Length), seed) : PerlinNoise.GetValue(normalizedTriCenter, seed));
			float d = Mathx.Clamp01(normalizedTriCenter.Length);
			noise += Mathx.Lerp(0f, PerlinNoiseEdgeOffset, Mathx.Pow(d, PerlinNoiseEdgeOffsetExponent));
			noise += Mathx.Lerp(0f, PerlinNoiseCenterOffset, Mathx.Pow(1f - d, PerlinNoiseCenterOffsetExponent));
			if (noise < PerlinNoiseRange.Min || noise > PerlinNoiseRange.Max)
			{
				return false;
			}
		}
		int? contiguousPathCheckSearchIterations = ContiguousPathCheckSearchIterations;
		if (contiguousPathCheckSearchIterations.HasValue)
		{
			int iterations = contiguousPathCheckSearchIterations.GetValueOrDefault();
			if (!CheckPathContiguity(tri, iterations, sim))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether the triangles adjacent to the specified triangle will remain contiguous.
	/// </summary>
	private bool CheckPathContiguity(TriCoord tri, int iterations, SimRoot sim)
	{
		Vector2 triCenter = tri.Center;
		using (TempMinQueue<TriCoord> queue = TempMinQueue<TriCoord>.Alloc(Comparer<TriCoord>.Create(_Compare)))
		{
			using TempHashSet<TriCoord> added = TempHashSet<TriCoord>.Alloc();
			using TempHashSet<TriCoord> required = TempHashSet<TriCoord>.Alloc();
			foreach (TriCoord adj in tri.GetAllAdjacent(includeCorners: true))
			{
				if (sim.Nebulas[adj] != NebulaType)
				{
					if (queue.Count == 0)
					{
						queue.Enqueue(adj);
						added.Add(adj);
					}
					else
					{
						required.Add(adj);
					}
				}
			}
			while (iterations > 0 && queue.Count > 0 && required.Count > 0)
			{
				foreach (TriCoord adj2 in queue.Dequeue().GetAllAdjacent(includeCorners: true))
				{
					if (adj2 != tri && sim.Nebulas[adj2] != NebulaType && added.Add(adj2))
					{
						queue.Enqueue(adj2);
						required.Remove(adj2);
					}
				}
				iterations--;
			}
			return required.Count == 0;
		}
		int _Compare(TriCoord t1, TriCoord t2)
		{
			float d1 = t1.Center.DistanceSquaredTo(in triCenter);
			float d2 = t2.Center.DistanceSquaredTo(in triCenter);
			return d1.CompareTo(d2);
		}
	}
}
