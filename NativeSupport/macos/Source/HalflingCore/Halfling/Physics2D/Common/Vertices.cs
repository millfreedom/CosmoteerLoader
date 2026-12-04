using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Text;
using Halfling.Geometry;
using Halfling.Physics2D.Collision;

namespace Halfling.Physics2D.Common;

[DebuggerDisplay("Count = {Count} Vertices = {ToString()}")]
public class Vertices : List<System.Numerics.Vector2>
{
	internal bool AttachedToBody { get; set; }

	/// <summary>
	/// You can add holes to this collection.
	/// It will get respected by some of the triangulation algoithms, but otherwise not used.
	/// </summary>
	public List<Vertices>? Holes { get; set; }

	public Vertices()
	{
	}

	public Vertices(int capacity)
		: base(capacity)
	{
	}

	public Vertices(IEnumerable<System.Numerics.Vector2> vertices)
	{
		AddRange(vertices);
	}

	/// <summary>
	/// Gets the next index. Used for iterating all the edges with wrap-around.
	/// </summary>
	/// <param name="index">The current index</param>
	public int NextIndex(int index)
	{
		if (index + 1 <= Count - 1)
		{
			return index + 1;
		}
		return 0;
	}

	/// <summary>
	/// Gets the next vertex. Used for iterating all the edges with wrap-around.
	/// </summary>
	/// <param name="index">The current index</param>
	public System.Numerics.Vector2 NextVertex(int index)
	{
		return base[NextIndex(index)];
	}

	/// <summary>
	/// Gets the previous index. Used for iterating all the edges with wrap-around.
	/// </summary>
	/// <param name="index">The current index</param>
	public int PreviousIndex(int index)
	{
		if (index - 1 >= 0)
		{
			return index - 1;
		}
		return Count - 1;
	}

	/// <summary>
	/// Gets the previous vertex. Used for iterating all the edges with wrap-around.
	/// </summary>
	/// <param name="index">The current index</param>
	public System.Numerics.Vector2 PreviousVertex(int index)
	{
		return base[PreviousIndex(index)];
	}

	/// <summary>
	/// Gets the signed area.
	/// If the area is less than 0, it indicates that the polygon is clockwise winded.
	/// </summary>
	/// <returns>The signed area</returns>
	public float GetSignedArea()
	{
		if (Count < 3)
		{
			return 0f;
		}
		float area = 0f;
		for (int i = 0; i < Count; i++)
		{
			int j = (i + 1) % Count;
			System.Numerics.Vector2 vi = base[i];
			System.Numerics.Vector2 vj = base[j];
			area += vi.X * vj.Y;
			area -= vi.Y * vj.X;
		}
		return area / 2f;
	}

	/// <summary>
	/// Gets the area.
	/// </summary>
	/// <returns></returns>
	public float GetArea()
	{
		float area = GetSignedArea();
		if (!(area < 0f))
		{
			return area;
		}
		return 0f - area;
	}

	/// <summary>
	/// Gets the centroid.
	/// </summary>
	/// <returns></returns>
	public System.Numerics.Vector2 GetCentroid()
	{
		if (Count < 3)
		{
			return new System.Numerics.Vector2(float.NaN, float.NaN);
		}
		System.Numerics.Vector2 c = System.Numerics.Vector2.Zero;
		float area = 0f;
		for (int i = 0; i < Count; i++)
		{
			System.Numerics.Vector2 current = base[i];
			System.Numerics.Vector2 next = ((i + 1 < Count) ? base[i + 1] : base[0]);
			float triangleArea = 0.5f * (current.X * next.Y - current.Y * next.X);
			area += triangleArea;
			c += triangleArea * (1f / 3f) * (current + next);
		}
		return c * (1f / area);
	}

	/// <summary>
	/// Returns an AABB that fully contains this polygon.
	/// </summary>
	public AABB GetAABB()
	{
		System.Numerics.Vector2 lowerBound = new System.Numerics.Vector2(float.MaxValue, float.MaxValue);
		System.Numerics.Vector2 upperBound = new System.Numerics.Vector2(float.MinValue, float.MinValue);
		for (int i = 0; i < Count; i++)
		{
			if (base[i].X < lowerBound.X)
			{
				lowerBound.X = base[i].X;
			}
			if (base[i].X > upperBound.X)
			{
				upperBound.X = base[i].X;
			}
			if (base[i].Y < lowerBound.Y)
			{
				lowerBound.Y = base[i].Y;
			}
			if (base[i].Y > upperBound.Y)
			{
				upperBound.Y = base[i].Y;
			}
		}
		AABB aabb = default;
		aabb.LowerBound = lowerBound;
		aabb.UpperBound = upperBound;
		return aabb;
	}

	/// <summary>
	/// Translates the vertices with the specified vector.
	/// </summary>
	/// <param name="value">The value.</param>
	public void Translate(System.Numerics.Vector2 value)
	{
		Translate(ref value);
	}

	/// <summary>
	/// Translates the vertices with the specified vector.
	/// </summary>
	/// <param name="value">The vector.</param>
	public void Translate(ref System.Numerics.Vector2 value)
	{
		for (int i = 0; i < Count; i++)
		{
			base[i] = System.Numerics.Vector2.Add(base[i], value);
		}
		if (Holes == null || Holes.Count <= 0)
		{
			return;
		}
		foreach (Vertices hole in Holes)
		{
			hole.Translate(ref value);
		}
	}

	/// <summary>
	/// Scales the vertices with the specified vector.
	/// </summary>
	/// <param name="value">The Value.</param>
	public void Scale(System.Numerics.Vector2 value)
	{
		Scale(ref value);
	}

	/// <summary>
	/// Scales the vertices with the specified vector.
	/// </summary>
	/// <param name="value">The Value.</param>
	public void Scale(ref System.Numerics.Vector2 value)
	{
		for (int i = 0; i < Count; i++)
		{
			base[i] = System.Numerics.Vector2.Multiply(base[i], value);
		}
		if (Holes == null || Holes.Count <= 0)
		{
			return;
		}
		foreach (Vertices hole in Holes)
		{
			hole.Scale(ref value);
		}
	}

	/// <summary>
	/// Rotate the vertices with the defined value in radians.
	///
	/// Warning: Using this method on an active set of vertices of a Body,
	/// will cause problems with collisions. Use Body.Rotation instead.
	/// </summary>
	/// <param name="value">The amount to rotate by in radians.</param>
	public void Rotate(float value)
	{
		Mathx.SinCos(value, out var s, out var c);
		for (int i = 0; i < Count; i++)
		{
			System.Numerics.Vector2 position = base[i];
			base[i] = new System.Numerics.Vector2(position.X * c + position.Y * (0f - s), position.X * s + position.Y * c);
		}
		if (Holes == null || Holes.Count <= 0)
		{
			return;
		}
		foreach (Vertices hole in Holes)
		{
			hole.Rotate(value);
		}
	}

	/// <summary>
	/// Determines whether the polygon is convex.
	/// O(n^2) running time.
	///
	/// Assumptions:
	/// - The polygon is in counter clockwise order
	/// - The polygon has no overlapping edges
	/// </summary>
	/// <returns>
	/// 	<c>true</c> if it is convex; otherwise, <c>false</c>.
	/// </returns>
	public bool IsConvex()
	{
		if (Count < 3)
		{
			return false;
		}
		if (Count == 3)
		{
			return true;
		}
		for (int i = 0; i < Count; i++)
		{
			int next = ((i + 1 < Count) ? (i + 1) : 0);
			System.Numerics.Vector2 edge = base[next] - base[i];
			for (int j = 0; j < Count; j++)
			{
				if (j != i && j != next)
				{
					System.Numerics.Vector2 r = base[j] - base[i];
					float s = edge.X * r.Y - edge.Y * r.X;
					if (s <= 0f)
					{
						return false;
					}
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Indicates if the vertices are in counter clockwise order.
	/// Warning: If the area of the polygon is 0, it is unable to determine the winding.
	/// </summary>
	public bool IsCounterClockWise()
	{
		if (Count < 3)
		{
			return false;
		}
		return GetSignedArea() > 0f;
	}

	/// <summary>
	/// Forces the vertices to be counter clock wise order.
	/// </summary>
	public void ForceCounterClockWise()
	{
		if (Count >= 3 && !IsCounterClockWise())
		{
			Reverse();
		}
	}

	/// <summary>
	/// Checks if the vertices forms an simple polygon by checking for edge crossings.
	/// </summary>
	public bool IsSimple()
	{
		if (Count < 3)
		{
			return false;
		}
		for (int i = 0; i < Count; i++)
		{
			System.Numerics.Vector2 a1 = base[i];
			System.Numerics.Vector2 a2 = NextVertex(i);
			for (int j = i + 1; j < Count; j++)
			{
				System.Numerics.Vector2 b1 = base[j];
				System.Numerics.Vector2 b2 = NextVertex(j);
				if (LineTools.LineIntersect2(ref a1, ref a2, ref b1, ref b2, out var _))
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Checks if the polygon is valid for use in the engine.
	///
	/// Performs a full check, for simplicity, convexity,
	/// orientation, minimum angle, and volume.
	///
	/// From Eric Jordan's convex decomposition library
	/// </summary>
	/// <returns>PolygonError.NoError if there were no error.</returns>
	public PolygonError CheckPolygon()
	{
		if (Count < 3 || Count > 8)
		{
			return PolygonError.InvalidAmountOfVertices;
		}
		if (!IsSimple())
		{
			return PolygonError.NotSimple;
		}
		if (GetArea() <= 1.1920929E-07f)
		{
			return PolygonError.AreaTooSmall;
		}
		if (!IsConvex())
		{
			return PolygonError.NotConvex;
		}
		for (int i = 0; i < Count; i++)
		{
			int next = ((i + 1 < Count) ? (i + 1) : 0);
			if ((base[next] - base[i]).LengthSquared() <= 1.4210855E-14f)
			{
				return PolygonError.SideTooSmall;
			}
		}
		if (!IsCounterClockWise())
		{
			return PolygonError.NotCounterClockWise;
		}
		return PolygonError.NoError;
	}

	/// <summary>
	/// Projects to axis.
	/// </summary>
	/// <param name="axis">The axis.</param>
	/// <param name="min">The min.</param>
	/// <param name="max">The max.</param>
	public void ProjectToAxis(ref System.Numerics.Vector2 axis, out float min, out float max)
	{
		max = (min = System.Numerics.Vector2.Dot(axis, base[0]));
		for (int i = 0; i < Count; i++)
		{
			float dotProduct = System.Numerics.Vector2.Dot(base[i], axis);
			if (dotProduct < min)
			{
				min = dotProduct;
			}
			else if (dotProduct > max)
			{
				max = dotProduct;
			}
		}
	}

	/// <summary>
	/// Winding number test for a point in a polygon.
	/// </summary>
	/// See more info about the algorithm here: http://softsurfer.com/Archive/algorithm_0103/algorithm_0103.htm
	/// <param name="point">The point to be tested.</param>
	/// <returns>-1 if the winding number is zero and the point is outside
	/// the polygon, 1 if the point is inside the polygon, and 0 if the point
	/// is on the polygons edge.</returns>
	public int PointInPolygon(ref System.Numerics.Vector2 point)
	{
		int wn = 0;
		for (int i = 0; i < Count; i++)
		{
			System.Numerics.Vector2 p1 = base[i];
			System.Numerics.Vector2 p2 = base[NextIndex(i)];
			System.Numerics.Vector2 edge = p2 - p1;
			float area = MathUtils.Area(ref p1, ref p2, ref point);
			if (area == 0f && System.Numerics.Vector2.Dot(point - p1, edge) >= 0f && System.Numerics.Vector2.Dot(point - p2, edge) <= 0f)
			{
				return 0;
			}
			if (p1.Y <= point.Y)
			{
				if (p2.Y > point.Y && area > 0f)
				{
					wn++;
				}
			}
			else if (p2.Y <= point.Y && area < 0f)
			{
				wn--;
			}
		}
		if (wn != 0)
		{
			return 1;
		}
		return -1;
	}

	/// <summary>
	/// Compute the sum of the angles made between the test point and each pair of points making up the polygon.
	/// If this sum is 2pi then the point is an interior point, if 0 then the point is an exterior point.
	/// ref: http://ozviz.wasp.uwa.edu.au/~pbourke/geometry/insidepoly/  - Solution 2
	/// </summary>
	public bool PointInPolygonAngle(ref System.Numerics.Vector2 point)
	{
		double angle = 0.0;
		for (int i = 0; i < Count; i++)
		{
			System.Numerics.Vector2 p1 = base[i] - point;
			System.Numerics.Vector2 p2 = base[NextIndex(i)] - point;
			angle += MathUtils.VectorAngle(ref p1, ref p2);
		}
		if (Mathx.Abs(angle) < 3.1415927410125732)
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Transforms the polygon using the defined matrix.
	/// </summary>
	/// <param name="transform">The matrix to use as transformation.</param>
	public void Transform(ref Matrix transform)
	{
		for (int i = 0; i < Count; i++)
		{
			base[i] = System.Numerics.Vector2.Transform(base[i], transform);
		}
		if (Holes == null || Holes.Count <= 0)
		{
			return;
		}
		for (int j = 0; j < Holes.Count; j++)
		{
			System.Numerics.Vector2[] temp = Holes[j].ToArray();
			for (int k = 0; k < temp.Length; k++)
			{
				temp[k] = transform.TransformPoint((Halfling.Geometry.Vector2)temp[k]);
			}
			Holes[j] = new Vertices(temp);
		}
	}

	public override string ToString()
	{
		StringBuilder builder = new StringBuilder();
		for (int i = 0; i < Count; i++)
		{
			builder.Append(base[i].ToString());
			if (i < Count - 1)
			{
				builder.Append(" ");
			}
		}
		return builder.ToString();
	}
}
