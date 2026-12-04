using System;
using System.Collections.Generic;
using System.Numerics;

namespace Halfling.Physics2D.Common.Decomposition;

/// <summary>
/// Convex decomposition algorithm using ear clipping
///
/// Properties:
/// - Only works on simple polygons.
/// - Does not support holes.
/// - Running time is O(n^2), n = number of vertices.
///
/// Source: http://www.ewjordan.com/earClip/
/// </summary>
internal static class EarclipDecomposer
{
	private class Triangle : Vertices
	{
		public Triangle(float x1, float y1, float x2, float y2, float x3, float y3)
		{
			float cross = (x2 - x1) * (y3 - y1) - (x3 - x1) * (y2 - y1);
			if (cross > 0f)
			{
				Add(new Vector2(x1, y1));
				Add(new Vector2(x2, y2));
				Add(new Vector2(x3, y3));
			}
			else
			{
				Add(new Vector2(x1, y1));
				Add(new Vector2(x3, y3));
				Add(new Vector2(x2, y2));
			}
		}

		public bool IsInside(float x, float y)
		{
			Vector2 a = base[0];
			Vector2 b = base[1];
			Vector2 c = base[2];
			if (x < a.X && x < b.X && x < c.X)
			{
				return false;
			}
			if (x > a.X && x > b.X && x > c.X)
			{
				return false;
			}
			if (y < a.Y && y < b.Y && y < c.Y)
			{
				return false;
			}
			if (y > a.Y && y > b.Y && y > c.Y)
			{
				return false;
			}
			float vx2 = x - a.X;
			float vy2 = y - a.Y;
			float vx3 = b.X - a.X;
			float vy3 = b.Y - a.Y;
			float vx4 = c.X - a.X;
			float vy4 = c.Y - a.Y;
			float dot00 = vx4 * vx4 + vy4 * vy4;
			float dot1 = vx4 * vx3 + vy4 * vy3;
			float dot2 = vx4 * vx2 + vy4 * vy2;
			float dot11 = vx3 * vx3 + vy3 * vy3;
			float dot12 = vx3 * vx2 + vy3 * vy2;
			float invDenom = 1f / (dot00 * dot11 - dot1 * dot1);
			float u = (dot11 * dot2 - dot1 * dot12) * invDenom;
			float v = (dot00 * dot12 - dot1 * dot2) * invDenom;
			if (u > 0f && v > 0f)
			{
				return u + v < 1f;
			}
			return false;
		}
	}

	/// <summary>
	/// Decompose the polygon into several smaller non-concave polygon.
	/// Each resulting polygon will have no more than Settings.MaxPolygonVertices vertices.
	/// </summary>
	/// <param name="vertices">The vertices.</param>
	/// <param name="tolerance">The tolerance.</param>
	public static List<Vertices> ConvexPartition(Vertices vertices, float tolerance = 0.001f)
	{
		return TriangulatePolygon(vertices, tolerance);
	}

	/// <summary>
	/// Triangulates a polygon using simple ear-clipping algorithm. Returns
	/// size of Triangle array unless the polygon can't be triangulated.
	/// This should only happen if the polygon self-intersects,
	/// though it will not _always_ return null for a bad polygon - it is the
	/// caller's responsibility to check for self-intersection, and if it
	/// doesn't, it should at least check that the return value is non-null
	/// before using. You're warned!
	///
	/// Triangles may be degenerate, especially if you have identical points
	/// in the input to the algorithm.  Check this before you use them.
	///
	/// This is totally unoptimized, so for large polygons it should not be part
	/// of the simulation loop.
	/// </summary>
	/// <remarks>
	/// Only works on simple polygons.
	/// </remarks>
	private static List<Vertices> TriangulatePolygon(Vertices vertices, float tolerance)
	{
		if (vertices.Count < 3)
		{
			return new List<Vertices>();
		}
		List<Vertices> results = new List<Vertices>();
		Vertices pin = new Vertices(vertices);
		if (ResolvePinchPoint(pin, out Vertices pA, out Vertices pB, tolerance))
		{
			List<Vertices> mergeA = TriangulatePolygon(pA, tolerance);
			List<Vertices> mergeB = TriangulatePolygon(pB, tolerance);
			if (mergeA.Count == -1 || mergeB.Count == -1)
			{
				throw new Exception("Can't triangulate your polygon.");
			}
			for (int i = 0; i < mergeA.Count; i++)
			{
				results.Add(new Vertices(mergeA[i]));
			}
			for (int j = 0; j < mergeB.Count; j++)
			{
				results.Add(new Vertices(mergeB[j]));
			}
			return results;
		}
		Vertices[] buffer = new Vertices[vertices.Count - 2];
		int bufferSize = 0;
		float[] xrem = new float[vertices.Count];
		float[] yrem = new float[vertices.Count];
		for (int k = 0; k < vertices.Count; k++)
		{
			xrem[k] = vertices[k].X;
			yrem[k] = vertices[k].Y;
		}
		int vNum = vertices.Count;
		while (vNum > 3)
		{
			int earIndex = -1;
			float earMaxMinCross = -10f;
			for (int l = 0; l < vNum; l++)
			{
				if (IsEar(l, xrem, yrem, vNum))
				{
					int lower = Remainder(l - 1, vNum);
					int upper = Remainder(l + 1, vNum);
					Vector2 d1 = new Vector2(xrem[upper] - xrem[l], yrem[upper] - yrem[l]);
					Vector2 d2 = new Vector2(xrem[l] - xrem[lower], yrem[l] - yrem[lower]);
					Vector2 d3 = new Vector2(xrem[lower] - xrem[upper], yrem[lower] - yrem[upper]);
					d1 = Vector2.Normalize(d1);
					d2 = Vector2.Normalize(d2);
					d3 = Vector2.Normalize(d3);
					MathUtils.Cross(ref d1, ref d2, out var cross12);
					cross12 = Mathx.Abs(cross12);
					MathUtils.Cross(ref d2, ref d3, out var cross23);
					cross23 = Mathx.Abs(cross23);
					MathUtils.Cross(ref d3, ref d1, out var cross31);
					cross31 = Mathx.Abs(cross31);
					float minCross = Mathx.Min(cross12, Mathx.Min(cross23, cross31));
					if (minCross > earMaxMinCross)
					{
						earIndex = l;
						earMaxMinCross = minCross;
					}
				}
			}
			if (earIndex == -1)
			{
				for (int m = 0; m < bufferSize; m++)
				{
					results.Add(buffer[m]);
				}
				return results;
			}
			vNum--;
			float[] newx = new float[vNum];
			float[] newy = new float[vNum];
			int currDest = 0;
			for (int n = 0; n < vNum; n++)
			{
				if (currDest == earIndex)
				{
					currDest++;
				}
				newx[n] = xrem[currDest];
				newy[n] = yrem[currDest];
				currDest++;
			}
			int under = ((earIndex == 0) ? vNum : (earIndex - 1));
			int over = ((earIndex != vNum) ? (earIndex + 1) : 0);
			Triangle toAdd = new Triangle(xrem[earIndex], yrem[earIndex], xrem[over], yrem[over], xrem[under], yrem[under]);
			buffer[bufferSize] = toAdd;
			bufferSize++;
			xrem = newx;
			yrem = newy;
		}
		Triangle tooAdd = new Triangle(xrem[1], yrem[1], xrem[2], yrem[2], xrem[0], yrem[0]);
		buffer[bufferSize] = tooAdd;
		bufferSize++;
		for (int num = 0; num < bufferSize; num++)
		{
			results.Add(new Vertices(buffer[num]));
		}
		return results;
	}

	/// <summary>
	/// Finds and fixes "pinch points," points where two polygon
	/// vertices are at the same point.
	///
	/// If a pinch point is found, pin is broken up into poutA and poutB
	/// and true is returned; otherwise, returns false.
	///
	/// Mostly for internal use.
	///
	/// O(N^2) time, which sucks...
	/// </summary>
	/// <param name="pin">The pin.</param>
	/// <param name="poutA">The pout A.</param>
	/// <param name="poutB">The pout B.</param>
	/// <param name="tolerance"></param>
	private static bool ResolvePinchPoint(Vertices pin, out Vertices poutA, out Vertices poutB, float tolerance)
	{
		poutA = new Vertices();
		poutB = new Vertices();
		if (pin.Count < 3)
		{
			return false;
		}
		bool hasPinchPoint = false;
		int pinchIndexA = -1;
		int pinchIndexB = -1;
		for (int i = 0; i < pin.Count; i++)
		{
			for (int j = i + 1; j < pin.Count; j++)
			{
				if (Mathx.Abs(pin[i].X - pin[j].X) < tolerance && Mathx.Abs(pin[i].Y - pin[j].Y) < tolerance && j != i + 1)
				{
					pinchIndexA = i;
					pinchIndexB = j;
					hasPinchPoint = true;
					break;
				}
			}
			if (hasPinchPoint)
			{
				break;
			}
		}
		if (hasPinchPoint)
		{
			int sizeA = pinchIndexB - pinchIndexA;
			if (sizeA == pin.Count)
			{
				return false;
			}
			for (int k = 0; k < sizeA; k++)
			{
				int ind = Remainder(pinchIndexA + k, pin.Count);
				poutA.Add(pin[ind]);
			}
			int sizeB = pin.Count - sizeA;
			for (int l = 0; l < sizeB; l++)
			{
				int ind2 = Remainder(pinchIndexB + l, pin.Count);
				poutB.Add(pin[ind2]);
			}
		}
		return hasPinchPoint;
	}

	/// <summary>
	/// Fix for obnoxious behavior for the % operator for negative numbers...
	/// </summary>
	/// <param name="x">The x.</param>
	/// <param name="modulus">The modulus.</param>
	/// <returns></returns>
	private static int Remainder(int x, int modulus)
	{
		int rem;
		for (rem = x % modulus; rem < 0; rem += modulus)
		{
		}
		return rem;
	}

	/// <summary>
	/// Checks if vertex i is the tip of an ear in polygon defined by xv[] and  yv[].
	/// </summary>
	/// <param name="i">The i.</param>
	/// <param name="xv">The xv.</param>
	/// <param name="yv">The yv.</param>
	/// <param name="xvLength">Length of the xv.</param>
	/// <remarks>
	/// Assumes clockwise orientation of polygon.
	/// </remarks>
	/// <returns>
	/// 	<c>true</c> if the specified i is ear; otherwise, <c>false</c>.
	/// </returns>
	private static bool IsEar(int i, float[] xv, float[] yv, int xvLength)
	{
		if (i >= xvLength || i < 0 || xvLength < 3)
		{
			return false;
		}
		int upper = i + 1;
		int lower = i - 1;
		float dx0;
		float dy0;
		float dx1;
		float dy1;
		if (i == 0)
		{
			dx0 = xv[0] - xv[xvLength - 1];
			dy0 = yv[0] - yv[xvLength - 1];
			dx1 = xv[1] - xv[0];
			dy1 = yv[1] - yv[0];
			lower = xvLength - 1;
		}
		else if (i == xvLength - 1)
		{
			dx0 = xv[i] - xv[i - 1];
			dy0 = yv[i] - yv[i - 1];
			dx1 = xv[0] - xv[i];
			dy1 = yv[0] - yv[i];
			upper = 0;
		}
		else
		{
			dx0 = xv[i] - xv[i - 1];
			dy0 = yv[i] - yv[i - 1];
			dx1 = xv[i + 1] - xv[i];
			dy1 = yv[i + 1] - yv[i];
		}
		float cross = dx0 * dy1 - dx1 * dy0;
		if (cross > 0f)
		{
			return false;
		}
		Triangle myTri = new Triangle(xv[i], yv[i], xv[upper], yv[upper], xv[lower], yv[lower]);
		for (int j = 0; j < xvLength; j++)
		{
			if (j != i && j != lower && j != upper && myTri.IsInside(xv[j], yv[j]))
			{
				return false;
			}
		}
		return true;
	}
}
