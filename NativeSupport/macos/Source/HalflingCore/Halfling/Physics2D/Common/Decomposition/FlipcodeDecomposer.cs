using System.Collections.Generic;
using System.Numerics;

namespace Halfling.Physics2D.Common.Decomposition;

/// <summary>
/// Convex decomposition algorithm created by unknown
///
/// Properties:
/// - No support for holes
/// - Very fast
/// - Only works on simple polygons
/// - Only works on counter clockwise polygons
///
/// More information: http://www.flipcode.com/archives/Efficient_Polygon_Triangulation.shtml
/// </summary>
internal static class FlipcodeDecomposer
{
	private static Vector2 _tmpA;

	private static Vector2 _tmpB;

	private static Vector2 _tmpC;

	/// <summary>
	/// Decompose the polygon into triangles.
	///
	/// Properties:
	/// - Only works on counter clockwise polygons
	///
	/// </summary>
	/// <param name="vertices">The list of points describing the polygon</param>
	public static List<Vertices> ConvexPartition(Vertices vertices)
	{
		int[] polygon = new int[vertices.Count];
		for (int v = 0; v < vertices.Count; v++)
		{
			polygon[v] = v;
		}
		int nv = vertices.Count;
		int count = 2 * nv;
		List<Vertices> result = new List<Vertices>();
		int v2 = nv - 1;
		while (nv > 2)
		{
			if (0 >= count--)
			{
				return new List<Vertices>();
			}
			int u = v2;
			if (nv <= u)
			{
				u = 0;
			}
			v2 = u + 1;
			if (nv <= v2)
			{
				v2 = 0;
			}
			int w = v2 + 1;
			if (nv <= w)
			{
				w = 0;
			}
			_tmpA = vertices[polygon[u]];
			_tmpB = vertices[polygon[v2]];
			_tmpC = vertices[polygon[w]];
			if (Snip(vertices, u, v2, w, nv, polygon))
			{
				Vertices triangle = new Vertices(3);
				triangle.Add(_tmpA);
				triangle.Add(_tmpB);
				triangle.Add(_tmpC);
				result.Add(triangle);
				int s = v2;
				for (int t = v2 + 1; t < nv; t++)
				{
					polygon[s] = polygon[t];
					s++;
				}
				nv--;
				count = 2 * nv;
			}
		}
		return result;
	}

	/// <summary>
	/// Check if the point P is inside the triangle defined by
	/// the points A, B, C
	/// </summary>
	/// <param name="a">The A point.</param>
	/// <param name="b">The B point.</param>
	/// <param name="c">The C point.</param>
	/// <param name="p">The point to be tested.</param>
	/// <returns>True if the point is inside the triangle</returns>
	private static bool InsideTriangle(ref Vector2 a, ref Vector2 b, ref Vector2 c, ref Vector2 p)
	{
		float abp = (c.X - b.X) * (p.Y - b.Y) - (c.Y - b.Y) * (p.X - b.X);
		float aap = (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
		float bcp = (a.X - c.X) * (p.Y - c.Y) - (a.Y - c.Y) * (p.X - c.X);
		if (abp >= 0f && bcp >= 0f)
		{
			return aap >= 0f;
		}
		return false;
	}

	/// <summary>
	/// Cut a the contour and add a triangle into V to describe the
	/// location of the cut
	/// </summary>
	/// <param name="contour">The list of points defining the polygon</param>
	/// <param name="u">The index of the first point</param>
	/// <param name="v">The index of the second point</param>
	/// <param name="w">The index of the third point</param>
	/// <param name="n">The number of elements in the array.</param>
	/// <param name="V">The array to populate with indicies of triangles.</param>
	/// <returns>True if a triangle was found</returns>
	private static bool Snip(Vertices contour, int u, int v, int w, int n, int[] V)
	{
		if (1.1920929E-07f > MathUtils.Area(ref _tmpA, ref _tmpB, ref _tmpC))
		{
			return false;
		}
		for (int p = 0; p < n; p++)
		{
			if (p != u && p != v && p != w)
			{
				Vector2 point = contour[V[p]];
				if (InsideTriangle(ref _tmpA, ref _tmpB, ref _tmpC, ref point))
				{
					return false;
				}
			}
		}
		return true;
	}
}
