using System.Collections.Generic;
using System.Numerics;

namespace Halfling.Physics2D.Common.Decomposition;

/// <summary>
/// Convex decomposition algorithm created by Mark Bayazit (http://mnbayazit.com/)
///
/// Properties:
/// - Tries to decompose using polygons instead of triangles.
/// - Tends to produce optimal results with low processing time.
/// - Running time is O(nr), n = number of vertices, r = reflex vertices.
/// - Does not support holes.
///
/// For more information about this algorithm, see http://mnbayazit.com/406/bayazit
/// </summary>
internal static class BayazitDecomposer
{
	/// <summary>
	/// Decompose the polygon into several smaller non-concave polygon.
	/// If the polygon is already convex, it will return the original polygon, unless it is over Settings.MaxPolygonVertices.
	/// </summary>
	public static List<Vertices> ConvexPartition(Vertices vertices)
	{
		return TriangulatePolygon(vertices);
	}

	private static List<Vertices> TriangulatePolygon(Vertices vertices)
	{
		List<Vertices> list = new List<Vertices>();
		Vector2 lowerInt = default;
		Vector2 upperInt = default;
		int lowerIndex = 0;
		int upperIndex = 0;
		for (int i = 0; i < vertices.Count; i++)
		{
			if (!Reflex(i, vertices))
			{
				continue;
			}
			float upperDist;
			float lowerDist = (upperDist = float.MaxValue);
			for (int j = 0; j < vertices.Count; j++)
			{
				Vector2 p;
				if (Left(At(i - 1, vertices), At(i, vertices), At(j, vertices)) && RightOn(At(i - 1, vertices), At(i, vertices), At(j - 1, vertices)))
				{
					p = LineTools.LineIntersect(At(i - 1, vertices), At(i, vertices), At(j, vertices), At(j - 1, vertices));
					if (Right(At(i + 1, vertices), At(i, vertices), p))
					{
						float d = SquareDist(At(i, vertices), p);
						if (d < lowerDist)
						{
							lowerDist = d;
							lowerInt = p;
							lowerIndex = j;
						}
					}
				}
				if (!Left(At(i + 1, vertices), At(i, vertices), At(j + 1, vertices)) || !RightOn(At(i + 1, vertices), At(i, vertices), At(j, vertices)))
				{
					continue;
				}
				p = LineTools.LineIntersect(At(i + 1, vertices), At(i, vertices), At(j, vertices), At(j + 1, vertices));
				if (Left(At(i - 1, vertices), At(i, vertices), p))
				{
					float d = SquareDist(At(i, vertices), p);
					if (d < upperDist)
					{
						upperDist = d;
						upperIndex = j;
						upperInt = p;
					}
				}
			}
			Vertices lowerPoly;
			Vertices upperPoly;
			if (lowerIndex == (upperIndex + 1) % vertices.Count)
			{
				Vector2 p2 = (lowerInt + upperInt) / 2f;
				lowerPoly = Copy(i, upperIndex, vertices);
				lowerPoly.Add(p2);
				upperPoly = Copy(lowerIndex, i, vertices);
				upperPoly.Add(p2);
			}
			else
			{
				double highestScore = 0.0;
				double bestIndex = lowerIndex;
				for (; upperIndex < lowerIndex; upperIndex += vertices.Count)
				{
				}
				for (int k = lowerIndex; k <= upperIndex; k++)
				{
					if (CanSee(i, k, vertices))
					{
						double score = 1f / (SquareDist(At(i, vertices), At(k, vertices)) + 1f);
						if (Reflex(k, vertices))
						{
							score = ((!RightOn(At(k - 1, vertices), At(k, vertices), At(i, vertices)) || !LeftOn(At(k + 1, vertices), At(k, vertices), At(i, vertices))) ? (score + 2.0) : (score + 3.0));
						}
						else
						{
							score++;
						}
						if (score > highestScore)
						{
							bestIndex = k;
							highestScore = score;
						}
					}
				}
				lowerPoly = Copy(i, (int)bestIndex, vertices);
				upperPoly = Copy((int)bestIndex, i, vertices);
			}
			list.AddRange(TriangulatePolygon(lowerPoly));
			list.AddRange(TriangulatePolygon(upperPoly));
			return list;
		}
		if (vertices.Count > 8)
		{
			Vertices lowerPoly = Copy(0, vertices.Count / 2, vertices);
			Vertices upperPoly = Copy(vertices.Count / 2, 0, vertices);
			list.AddRange(TriangulatePolygon(lowerPoly));
			list.AddRange(TriangulatePolygon(upperPoly));
		}
		else
		{
			list.Add(vertices);
		}
		return list;
	}

	private static Vector2 At(int i, Vertices vertices)
	{
		int s = vertices.Count;
		return vertices[(i < 0) ? (s - 1 - (-i - 1) % s) : (i % s)];
	}

	private static Vertices Copy(int i, int j, Vertices vertices)
	{
		while (j < i)
		{
			j += vertices.Count;
		}
		Vertices p = new Vertices(j);
		while (i <= j)
		{
			p.Add(At(i, vertices));
			i++;
		}
		return p;
	}

	private static bool CanSee(int i, int j, Vertices vertices)
	{
		if (Reflex(i, vertices))
		{
			if (LeftOn(At(i, vertices), At(i - 1, vertices), At(j, vertices)) && RightOn(At(i, vertices), At(i + 1, vertices), At(j, vertices)))
			{
				return false;
			}
		}
		else if (RightOn(At(i, vertices), At(i + 1, vertices), At(j, vertices)) || LeftOn(At(i, vertices), At(i - 1, vertices), At(j, vertices)))
		{
			return false;
		}
		if (Reflex(j, vertices))
		{
			if (LeftOn(At(j, vertices), At(j - 1, vertices), At(i, vertices)) && RightOn(At(j, vertices), At(j + 1, vertices), At(i, vertices)))
			{
				return false;
			}
		}
		else if (RightOn(At(j, vertices), At(j + 1, vertices), At(i, vertices)) || LeftOn(At(j, vertices), At(j - 1, vertices), At(i, vertices)))
		{
			return false;
		}
		for (int k = 0; k < vertices.Count; k++)
		{
			if ((k + 1) % vertices.Count != i && k != i && (k + 1) % vertices.Count != j && k != j && LineTools.LineIntersect(At(i, vertices), At(j, vertices), At(k, vertices), At(k + 1, vertices), out var _))
			{
				return false;
			}
		}
		return true;
	}

	private static bool Reflex(int i, Vertices vertices)
	{
		return Right(i, vertices);
	}

	private static bool Right(int i, Vertices vertices)
	{
		return Right(At(i - 1, vertices), At(i, vertices), At(i + 1, vertices));
	}

	private static bool Left(Vector2 a, Vector2 b, Vector2 c)
	{
		return MathUtils.Area(ref a, ref b, ref c) > 0f;
	}

	private static bool LeftOn(Vector2 a, Vector2 b, Vector2 c)
	{
		return MathUtils.Area(ref a, ref b, ref c) >= 0f;
	}

	private static bool Right(Vector2 a, Vector2 b, Vector2 c)
	{
		return MathUtils.Area(ref a, ref b, ref c) < 0f;
	}

	private static bool RightOn(Vector2 a, Vector2 b, Vector2 c)
	{
		return MathUtils.Area(ref a, ref b, ref c) <= 0f;
	}

	private static float SquareDist(Vector2 a, Vector2 b)
	{
		float dx = b.X - a.X;
		float dy = b.Y - a.Y;
		return dx * dx + dy * dy;
	}
}
