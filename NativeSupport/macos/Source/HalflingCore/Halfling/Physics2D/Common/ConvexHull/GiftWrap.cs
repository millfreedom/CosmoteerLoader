using System.Numerics;

namespace Halfling.Physics2D.Common.ConvexHull;

/// <summary>
/// Giftwrap convex hull algorithm.
/// O(nh) time complexity, where n is the number of points and h is the number of points on the convex hull.
///
/// See http://en.wikipedia.org/wiki/Gift_wrapping_algorithm for more details.
/// </summary>
public static class GiftWrap
{
	/// <summary>
	/// Returns the convex hull from the given vertices.
	/// </summary>
	/// <param name="vertices">The vertices.</param>
	public static Vertices GetConvexHull(Vertices vertices)
	{
		if (vertices.Count <= 3)
		{
			return vertices;
		}
		int i0 = 0;
		float x0 = vertices[0].X;
		for (int j = 1; j < vertices.Count; j++)
		{
			float x1 = vertices[j].X;
			if (x1 > x0 || (x1 == x0 && vertices[j].Y < vertices[i0].Y))
			{
				i0 = j;
				x0 = x1;
			}
		}
		int[] hull = new int[vertices.Count];
		int m = 0;
		int ih = i0;
		int ie;
		do
		{
			hull[m] = ih;
			ie = 0;
			for (int k = 1; k < vertices.Count; k++)
			{
				if (ie == ih)
				{
					ie = k;
					continue;
				}
				Vector2 r = vertices[ie] - vertices[hull[m]];
				Vector2 v = vertices[k] - vertices[hull[m]];
				float c = MathUtils.Cross(ref r, ref v);
				if (c < 0f)
				{
					ie = k;
				}
				if (c == 0f && v.LengthSquared() > r.LengthSquared())
				{
					ie = k;
				}
			}
			m++;
			ih = ie;
		}
		while (ie != i0);
		Vertices result = new Vertices(m);
		for (int l = 0; l < m; l++)
		{
			result.Add(vertices[hull[l]]);
		}
		return result;
	}
}
