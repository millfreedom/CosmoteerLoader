using System;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Collision;

/// <summary>
/// The Gilbert–Johnson–Keerthi distance algorithm that provides the distance between shapes.
/// </summary>
public static class Distance
{
	/// <summary>
	/// The number of calls made to the ComputeDistance() function.
	/// Note: This is only activated when Settings.EnableDiagnostics = true
	/// </summary>
	[ThreadStatic]
	public static int GJKCalls;

	/// <summary>
	/// The number of iterations that was made on the last call to ComputeDistance().
	/// Note: This is only activated when Settings.EnableDiagnostics = true
	/// </summary>
	[ThreadStatic]
	public static int GJKIters;

	/// <summary>
	/// The maximum numer of iterations ever mae with calls to the CompteDistance() funtion.
	/// Note: This is only activated when Settings.EnableDiagnostics = true
	/// </summary>
	[ThreadStatic]
	public static int GJKMaxIters;

	public static void ComputeDistance(out DistanceOutput output, out SimplexCache cache, DistanceInput input)
	{
		cache = default;
		GJKCalls++;
		Simplex simplex = default;
		simplex.ReadCache(ref cache, ref input.ProxyA, ref input.TransformA, ref input.ProxyB, ref input.TransformB);
		FixedArray3<int> saveA = default;
		FixedArray3<int> saveB = default;
		int iter = 0;
		while (iter < 20)
		{
			int saveCount = simplex.Count;
			for (int i = 0; i < saveCount; i++)
			{
				saveA[i] = simplex.V[i].IndexA;
				saveB[i] = simplex.V[i].IndexB;
			}
			switch (simplex.Count)
			{
			case 2:
				simplex.Solve2();
				break;
			case 3:
				simplex.Solve3();
				break;
			}
			if (simplex.Count == 3)
			{
				break;
			}
			Vector2 d = simplex.GetSearchDirection();
			if (d.LengthSquared() < 1.4210855E-14f)
			{
				break;
			}
			SimplexVertex vertex = simplex.V[simplex.Count];
			vertex.IndexA = input.ProxyA.GetSupport(-Complex.Divide(ref d, ref input.TransformA.q));
			vertex.WA = Transform.Multiply(input.ProxyA.Vertices[vertex.IndexA], ref input.TransformA);
			vertex.IndexB = input.ProxyB.GetSupport(Complex.Divide(ref d, ref input.TransformB.q));
			vertex.WB = Transform.Multiply(input.ProxyB.Vertices[vertex.IndexB], ref input.TransformB);
			vertex.W = vertex.WB - vertex.WA;
			simplex.V[simplex.Count] = vertex;
			iter++;
			GJKIters++;
			bool duplicate = false;
			for (int j = 0; j < saveCount; j++)
			{
				if (vertex.IndexA == saveA[j] && vertex.IndexB == saveB[j])
				{
					duplicate = true;
					break;
				}
			}
			if (duplicate)
			{
				break;
			}
			simplex.Count++;
		}
		GJKMaxIters = Mathx.Max(GJKMaxIters, iter);
		simplex.GetWitnessPoints(out output.PointA, out output.PointB);
		output.Distance = (output.PointA - output.PointB).Length();
		output.Iterations = iter;
		simplex.WriteCache(ref cache);
		if (input.UseRadii)
		{
			float rA = input.ProxyA.Radius;
			float rB = input.ProxyB.Radius;
			if (output.Distance > rA + rB && output.Distance > 1.1920929E-07f)
			{
				output.Distance -= rA + rB;
				Vector2 normal = output.PointB - output.PointA;
				normal = Vector2.Normalize(normal);
				output.PointA += rA * normal;
				output.PointB -= rB * normal;
			}
			else
			{
				output.PointB = (output.PointA = 0.5f * (output.PointA + output.PointB));
				output.Distance = 0f;
			}
		}
	}
}
