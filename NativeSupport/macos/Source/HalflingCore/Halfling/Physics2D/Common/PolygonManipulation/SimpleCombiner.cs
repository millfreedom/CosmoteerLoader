using System.Collections.Generic;
using System.Numerics;

namespace Halfling.Physics2D.Common.PolygonManipulation;

/// <summary>
/// Combines a list of triangles into a list of convex polygons.
/// Starts with a seed triangle, keep adding triangles to it until you can't add any more without making the polygon non-convex.
/// </summary>
public static class SimpleCombiner
{
	/// <summary>
	/// Combine a list of triangles into a list of convex polygons.
	///
	/// Note: This only works on triangles.
	/// </summary>
	///             <param name="triangles">The triangles.</param>
	///             <param name="maxPolys">The maximun number of polygons to return.</param>
	///             <param name="tolerance">The tolerance</param>
	public static List<Vertices> PolygonizeTriangles(List<Vertices> triangles, int maxPolys = int.MaxValue, float tolerance = 0.001f)
	{
		if (triangles.Count <= 0)
		{
			return triangles;
		}
		List<Vertices> polys = new List<Vertices>();
		bool[] covered = new bool[triangles.Count];
		for (int i = 0; i < triangles.Count; i++)
		{
			covered[i] = false;
			Vertices triangle = triangles[i];
			Vector2 a = triangle[0];
			Vector2 b = triangle[1];
			Vector2 c = triangle[2];
			if ((a.X == b.X && a.Y == b.Y) || (b.X == c.X && b.Y == c.Y) || (a.X == c.X && a.Y == c.Y))
			{
				covered[i] = true;
			}
		}
		int polyIndex = 0;
		bool notDone = true;
		while (notDone)
		{
			int currTri = -1;
			for (int j = 0; j < triangles.Count; j++)
			{
				if (!covered[j])
				{
					currTri = j;
					break;
				}
			}
			if (currTri == -1)
			{
				notDone = false;
				continue;
			}
			Vertices poly = new Vertices(3);
			for (int k = 0; k < 3; k++)
			{
				poly.Add(triangles[currTri][k]);
			}
			covered[currTri] = true;
			int index = 0;
			int i2 = 0;
			while (i2 < 2 * triangles.Count)
			{
				while (index >= triangles.Count)
				{
					index -= triangles.Count;
				}
				if (!covered[index])
				{
					Vertices newP = AddTriangle(triangles[index], poly);
					if (newP != null && newP.Count <= 8 && newP.IsConvex())
					{
						poly = new Vertices(newP);
						covered[index] = true;
					}
				}
				i2++;
				index++;
			}
			if (polyIndex < maxPolys)
			{
				SimplifyTools.MergeParallelEdges(poly, tolerance);
				if (poly.Count >= 3)
				{
					polys.Add(new Vertices(poly));
				}
			}
			if (poly.Count >= 3)
			{
				polyIndex++;
			}
		}
		for (int i3 = polys.Count - 1; i3 >= 0; i3--)
		{
			if (polys[i3].Count == 0)
			{
				polys.RemoveAt(i3);
			}
		}
		return polys;
	}

	private static Vertices AddTriangle(Vertices t, Vertices vertices)
	{
		int firstP = -1;
		int firstT = -1;
		int secondP = -1;
		int secondT = -1;
		for (int i = 0; i < vertices.Count; i++)
		{
			if (t[0].X == vertices[i].X && t[0].Y == vertices[i].Y)
			{
				if (firstP == -1)
				{
					firstP = i;
					firstT = 0;
				}
				else
				{
					secondP = i;
					secondT = 0;
				}
			}
			else if (t[1].X == vertices[i].X && t[1].Y == vertices[i].Y)
			{
				if (firstP == -1)
				{
					firstP = i;
					firstT = 1;
				}
				else
				{
					secondP = i;
					secondT = 1;
				}
			}
			else if (t[2].X == vertices[i].X && t[2].Y == vertices[i].Y)
			{
				if (firstP == -1)
				{
					firstP = i;
					firstT = 2;
				}
				else
				{
					secondP = i;
					secondT = 2;
				}
			}
		}
		if (firstP == 0 && secondP == vertices.Count - 1)
		{
			firstP = vertices.Count - 1;
			secondP = 0;
		}
		if (secondP == -1)
		{
			return null;
		}
		int tipT = 0;
		if (tipT == firstT || tipT == secondT)
		{
			tipT = 1;
		}
		if (tipT == firstT || tipT == secondT)
		{
			tipT = 2;
		}
		Vertices result = new Vertices(vertices.Count + 1);
		for (int j = 0; j < vertices.Count; j++)
		{
			result.Add(vertices[j]);
			if (j == firstP)
			{
				result.Add(t[tipT]);
			}
		}
		return result;
	}
}
