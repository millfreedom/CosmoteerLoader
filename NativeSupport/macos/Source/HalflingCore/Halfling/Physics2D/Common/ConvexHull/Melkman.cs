using System.Numerics;

namespace Halfling.Physics2D.Common.ConvexHull;

/// <summary>
/// Creates a convex hull.
/// Note:
/// 1. Vertices must be of a simple polygon, i.e. edges do not overlap.
/// 2. Melkman does not work on point clouds
/// </summary>
/// <remarks>
/// Implemented using Melkman's Convex Hull Algorithm - O(n) time complexity.
/// Reference: http://www.ams.sunysb.edu/~jsbm/courses/345/melkman.pdf
/// </remarks>
public static class Melkman
{
	/// <summary>
	/// Returns a convex hull from the given vertices.
	/// </summary>
	/// <returns>A convex hull in counter clockwise winding order.</returns>
	public static Vertices GetConvexHull(Vertices vertices)
	{
		if (vertices.Count <= 3)
		{
			return vertices;
		}
		Vector2[] deque = new Vector2[vertices.Count + 1];
		int qf = 3;
		int qb = 0;
		int startIndex = 3;
		float k = MathUtils.Area(vertices[0], vertices[1], vertices[2]);
		if (k == 0f)
		{
			deque[0] = vertices[0];
			deque[1] = vertices[2];
			deque[2] = vertices[0];
			qf = 2;
			for (startIndex = 3; startIndex < vertices.Count; startIndex++)
			{
				Vector2 tmp = vertices[startIndex];
				if (MathUtils.Area(ref deque[0], ref deque[1], ref tmp) != 0f)
				{
					break;
				}
				deque[1] = vertices[startIndex];
			}
		}
		else
		{
			deque[0] = (deque[3] = vertices[2]);
			if (k > 0f)
			{
				deque[1] = vertices[0];
				deque[2] = vertices[1];
			}
			else
			{
				deque[1] = vertices[1];
				deque[2] = vertices[0];
			}
		}
		int qfm1 = ((qf == 0) ? (deque.Length - 1) : (qf - 1));
		int qbm1 = ((qb != deque.Length - 1) ? (qb + 1) : 0);
		for (int i = startIndex; i < vertices.Count; i++)
		{
			Vector2 nextPt = vertices[i];
			if (!(MathUtils.Area(ref deque[qfm1], ref deque[qf], ref nextPt) > 0f) || !(MathUtils.Area(ref deque[qb], ref deque[qbm1], ref nextPt) > 0f))
			{
				while (!(MathUtils.Area(ref deque[qfm1], ref deque[qf], ref nextPt) > 0f))
				{
					qf = qfm1;
					qfm1 = ((qf == 0) ? (deque.Length - 1) : (qf - 1));
				}
				qf = ((qf != deque.Length - 1) ? (qf + 1) : 0);
				qfm1 = ((qf == 0) ? (deque.Length - 1) : (qf - 1));
				deque[qf] = nextPt;
				while (!(MathUtils.Area(ref deque[qb], ref deque[qbm1], ref nextPt) > 0f))
				{
					qb = qbm1;
					qbm1 = ((qb != deque.Length - 1) ? (qb + 1) : 0);
				}
				qb = ((qb == 0) ? (deque.Length - 1) : (qb - 1));
				qbm1 = ((qb != deque.Length - 1) ? (qb + 1) : 0);
				deque[qb] = nextPt;
			}
		}
		if (qb < qf)
		{
			Vertices convexHull = new Vertices(qf);
			for (int j = qb; j < qf; j++)
			{
				convexHull.Add(deque[j]);
			}
			return convexHull;
		}
		Vertices convexHull2 = new Vertices(qf + deque.Length);
		for (int l = 0; l < qf; l++)
		{
			convexHull2.Add(deque[l]);
		}
		for (int m = qb; m < deque.Length; m++)
		{
			convexHull2.Add(deque[m]);
		}
		return convexHull2;
	}
}
