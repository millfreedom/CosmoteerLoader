using System.Collections.Generic;
using System.Numerics;

namespace Halfling.Physics2D.Common.ConvexHull;

/// <summary>
/// Andrew's Monotone Chain Convex Hull algorithm.
/// Used to get the convex hull of a point cloud.
///
/// Source: http://www.softsurfer.com/Archive/algorithm_0109/algorithm_0109.htm
/// </summary>
public static class ChainHull
{
	private class PointComparer : Comparer<Vector2>
	{
		public override int Compare(Vector2 a, Vector2 b)
		{
			int f = a.X.CompareTo(b.X);
			if (f == 0)
			{
				return a.Y.CompareTo(b.Y);
			}
			return f;
		}
	}

	private static PointComparer _pointComparer = new PointComparer();

	/// <summary>
	/// Returns the convex hull from the given vertices..
	/// </summary>
	public static Vertices GetConvexHull(Vertices vertices)
	{
		if (vertices.Count <= 3)
		{
			return vertices;
		}
		Vertices pointSet = new Vertices(vertices);
		pointSet.Sort(_pointComparer);
		Vector2[] h = new Vector2[pointSet.Count];
		int top = -1;
		float xmin = pointSet[0].X;
		int i;
		for (i = 1; i < pointSet.Count && pointSet[i].X == xmin; i++)
		{
		}
		int minmax = i - 1;
		Vertices res;
		if (minmax == pointSet.Count - 1)
		{
			h[++top] = pointSet[0];
			if (pointSet[minmax].Y != pointSet[0].Y)
			{
				h[++top] = pointSet[minmax];
			}
			h[++top] = pointSet[0];
			res = new Vertices(top + 1);
			for (int j = 0; j < top + 1; j++)
			{
				res.Add(h[j]);
			}
			return res;
		}
		top = -1;
		int maxmax = pointSet.Count - 1;
		float xmax = pointSet[pointSet.Count - 1].X;
		i = pointSet.Count - 2;
		while (i >= 0 && pointSet[i].X == xmax)
		{
			i--;
		}
		int maxmin = i + 1;
		h[++top] = pointSet[0];
		i = minmax;
		while (++i <= maxmin)
		{
			if (!(MathUtils.Area(pointSet[0], pointSet[maxmin], pointSet[i]) >= 0f) || i >= maxmin)
			{
				while (top > 0 && !(MathUtils.Area(h[top - 1], h[top], pointSet[i]) > 0f))
				{
					top--;
				}
				h[++top] = pointSet[i];
			}
		}
		if (maxmax != maxmin)
		{
			h[++top] = pointSet[maxmax];
		}
		int bot = top;
		i = maxmin;
		while (--i >= minmax)
		{
			if (!(MathUtils.Area(pointSet[maxmax], pointSet[minmax], pointSet[i]) >= 0f) || i <= minmax)
			{
				while (top > bot && !(MathUtils.Area(h[top - 1], h[top], pointSet[i]) > 0f))
				{
					top--;
				}
				h[++top] = pointSet[i];
			}
		}
		if (minmax != 0)
		{
			h[++top] = pointSet[0];
		}
		res = new Vertices(top + 1);
		for (int k = 0; k < top + 1; k++)
		{
			res.Add(h[k]);
		}
		return res;
	}
}
