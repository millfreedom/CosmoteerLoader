using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Nebulas;

/// <summary>
/// Represents the location of a triangle on a grid of equilateral triangles where every side of every triangle is of length 1.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct TriCoord(int X, int Y) : IComparable<TriCoord>
{
	[Serialize]
	public int X = X;

	[Serialize]
	public int Y = Y;

	public const float WIDTH = 1f;

	public const float HALF_WIDTH = 0.5f;

	public const float HEIGHT = 0.8660254f;

	public const float INV_HEIGHT = 1.1547005f;

	public const float CENTER_TO_CORNER = 0.57735026f;

	public const float CENTER_TO_EDGE = 0.28867513f;

	public const float DOWN_Y_OFFSET = -0.28867513f;

	/// <summary>
	/// Gets whether the triangle at this TriCoord is pointing "up".
	/// </summary>
	public bool IsUp => ((X + Y) & 1) == 0;

	/// <summary>
	/// Gets the center of the triangle at this TriCoord in floating-point coordinates.
	/// This assumes the triangles have sides of length 1.
	/// </summary>
	public Vector2 Center
	{
		get
		{
			if (IsUp)
			{
				return new Vector2((float)X * 0.5f, (float)Y * 0.8660254f);
			}
			return new Vector2((float)X * 0.5f, (float)Y * 0.8660254f + -0.28867513f);
		}
	}

	/// <summary>
	/// Returns the center of the triangle at this TriCoord, assuming the specified triangle side length.
	/// </summary>
	public Vector2 GetCenter(float triSize)
	{
		return Center * triSize;
	}

	/// <summary>
	/// Returns the point location of the corner at the specified index.
	/// </summary>
	public Vector2 GetCorner(int index)
	{
		return GetCorner(index, Center, IsUp);
	}

	/// <summary>
	/// Returns the point location of the corner at the specified index, assuming the specified triangle side length.
	/// </summary>
	public Vector2 GetCorner(int index, float triSize)
	{
		return GetCorner(index) * triSize;
	}

	/// <summary>
	/// Outputs the point locations of all three triangle corners.
	/// This is more efficient than calling GetCorner() three times.
	/// </summary>
	public void GetCorners(out Vector2 corner0, out Vector2 corner1, out Vector2 corner2)
	{
		Vector2 center = Center;
		bool isUp = IsUp;
		corner0 = GetCorner(0, in center, isUp);
		corner1 = GetCorner(1, in center, isUp);
		corner2 = GetCorner(2, in center, isUp);
	}

	/// <summary>
	/// Outputs the point locations of all three triangle corners, assuming the specified triangle side length.
	/// This is more efficient than calling GetCorner() three times.
	/// </summary>
	public void GetCorners(out Vector2 corner0, out Vector2 corner1, out Vector2 corner2, float triSize)
	{
		GetCorners(out corner0, out corner1, out corner2);
		corner0 *= triSize;
		corner1 *= triSize;
		corner2 *= triSize;
	}

	/// <summary>
	/// Returns the point locations of all three triangle corners.
	/// </summary>
	public IEnumerable<Vector2> GetCorners()
	{
		Vector2 center = Center;
		bool isUp = IsUp;
		yield return GetCorner(0, in center, isUp);
		yield return GetCorner(1, in center, isUp);
		yield return GetCorner(2, in center, isUp);
	}

	/// <summary>
	/// Returns the point locations of all three triangle corners, assuming the specified triangle side length.
	/// </summary>
	public IEnumerable<Vector2> GetCorners(float triSize)
	{
		Vector2 center = Center;
		bool isUp = IsUp;
		yield return GetCorner(0, in center, isUp) * triSize;
		yield return GetCorner(1, in center, isUp) * triSize;
		yield return GetCorner(2, in center, isUp) * triSize;
	}

	/// <summary>
	/// Returns the coordinates of the edge at the specified index.
	/// </summary>
	public Segment GetEdge(int index)
	{
		return GetEdge(index, Center, IsUp);
	}

	/// <summary>
	/// Returns the coordinates of the edge at the specified index, assuming the specified triangle side length.
	/// </summary>
	public Segment GetEdge(int index, float triSize)
	{
		Segment edge = GetEdge(index);
		edge.Point1 *= triSize;
		edge.Point2 *= triSize;
		return edge;
	}

	/// <summary>
	/// Outputs the coordinates of each of the three triangle edges.
	/// This is more efficient than calling GetEdge() three times.
	/// </summary>
	public void GetEdges(out Segment edge0, out Segment edge1, out Segment edge2)
	{
		GetCorners(out var corner1, out var corner2, out var corner3);
		edge0 = new Segment(in corner1, in corner2);
		edge1 = new Segment(in corner2, in corner3);
		edge2 = new Segment(in corner3, in corner1);
	}

	/// <summary>
	/// Outputs the coordinates of each of the three triangle edges, assuming the specified triangle side length.
	/// This is more efficient than calling GetEdge() three times.
	/// </summary>
	public void GetEdges(out Segment edge0, out Segment edge1, out Segment edge2, float triSize)
	{
		GetCorners(out var corner1, out var corner2, out var corner3, triSize);
		edge0 = new Segment(in corner1, in corner2);
		edge1 = new Segment(in corner2, in corner3);
		edge2 = new Segment(in corner3, in corner1);
	}

	/// <summary>
	/// Returns the coordinates of each of the three triangle edges.
	/// </summary>
	public IEnumerable<Segment> GetEdges()
	{
		GetCorners(out var corner1, out var corner2, out var corner3);
		yield return new Segment(in corner1, in corner2);
		yield return new Segment(in corner2, in corner3);
		yield return new Segment(in corner3, in corner1);
	}

	/// <summary>
	/// Returns the coordinates of each of the three triangle edges, assuming the specified triangle side length.
	/// </summary>
	public IEnumerable<Segment> GetEdges(float triSize)
	{
		GetCorners(out var corner1, out var corner2, out var corner3, triSize);
		yield return new Segment(in corner1, in corner2);
		yield return new Segment(in corner2, in corner3);
		yield return new Segment(in corner3, in corner1);
	}

	/// <summary>
	/// Returns the coordinates of the opposite triangle touching the specified corner.
	/// </summary>
	public TriCoord GetAtCorner(int index)
	{
		if (IsUp)
		{
			return index switch
			{
				0 => new TriCoord(X, Y - 1), 
				1 => new TriCoord(X + 2, Y + 1), 
				2 => new TriCoord(X - 2, Y + 1), 
				_ => throw new ArgumentOutOfRangeException("index"), 
			};
		}
		return index switch
		{
			0 => new TriCoord(X - 2, Y - 1), 
			1 => new TriCoord(X + 2, Y - 1), 
			2 => new TriCoord(X, Y + 1), 
			_ => throw new ArgumentOutOfRangeException("index"), 
		};
	}

	/// <summary>
	/// Returns the coordinates of the adjacent triangle touching the specified edge.
	/// </summary>
	public TriCoord GetAtEdge(int index)
	{
		if (IsUp)
		{
			return index switch
			{
				0 => new TriCoord(X + 1, Y), 
				1 => new TriCoord(X, Y + 1), 
				2 => new TriCoord(X - 1, Y), 
				_ => throw new ArgumentOutOfRangeException("index"), 
			};
		}
		return index switch
		{
			0 => new TriCoord(X, Y - 1), 
			1 => new TriCoord(X + 1, Y), 
			2 => new TriCoord(X - 1, Y), 
			_ => throw new ArgumentOutOfRangeException("index"), 
		};
	}

	/// <summary>
	/// Returns all TriCoords adjacent to this TriCoord.
	/// </summary>
	public IEnumerable<TriCoord> GetAllAdjacent(bool includeCorners)
	{
		yield return GetAtEdge(0);
		yield return GetAtEdge(1);
		yield return GetAtEdge(2);
		if (includeCorners)
		{
			if (IsUp)
			{
				yield return GetAtCorner(0);
				yield return GetAtCorner(0).GetAtEdge(2);
				yield return GetAtCorner(0).GetAtEdge(1);
				yield return GetAtCorner(1);
				yield return GetAtCorner(1).GetAtEdge(0);
				yield return GetAtCorner(1).GetAtEdge(2);
				yield return GetAtCorner(2);
				yield return GetAtCorner(2).GetAtEdge(1);
				yield return GetAtCorner(2).GetAtEdge(0);
			}
			else
			{
				yield return GetAtCorner(0);
				yield return GetAtCorner(0).GetAtEdge(0);
				yield return GetAtCorner(0).GetAtEdge(1);
				yield return GetAtCorner(1);
				yield return GetAtCorner(1).GetAtEdge(1);
				yield return GetAtCorner(1).GetAtEdge(2);
				yield return GetAtCorner(2);
				yield return GetAtCorner(2).GetAtEdge(2);
				yield return GetAtCorner(2).GetAtEdge(0);
			}
		}
	}

	/// <summary>
	/// Compares this TriCoord to the specified other TriCoord.
	/// </summary>
	public int CompareTo(TriCoord other)
	{
		int xComparison = X.CompareTo(other.X);
		if (xComparison != 0)
		{
			return xComparison;
		}
		return Y.CompareTo(other.Y);
	}

	/// <summary>
	/// Returns the TriCoord representing the triangle containing the specified point.
	/// </summary>
	public static TriCoord FromPoint(Vector2 point)
	{
		int y = (int)Mathx.Floor((point.Y + 0.57735026f) * 1.1547005f);
		int x = (int)Mathx.Floor(point.X * 2f);
		TriCoord leftTri = new TriCoord(x, y);
		Vector2 leftTriCenter = leftTri.Center;
		Vector2 corner1;
		Vector2 corner2;
		if (leftTri.IsUp)
		{
			corner1 = GetCorner(0, in leftTriCenter, isUp: true);
			corner2 = GetCorner(1, in leftTriCenter, isUp: true);
		}
		else
		{
			corner1 = GetCorner(1, in leftTriCenter, isUp: false);
			corner2 = GetCorner(2, in leftTriCenter, isUp: false);
		}
		if ((corner2 - corner1).Perp().Dot(point - corner1) >= 0f)
		{
			return leftTri;
		}
		return new TriCoord(x + 1, y);
	}

	/// <summary>
	/// Returns the TriCoord representing the triangle containing the specified point, assuming the specified triangle side length.
	/// </summary>
	public static TriCoord FromPoint(Vector2 point, float triSize)
	{
		return FromPoint(point / triSize);
	}

	/// <summary>
	/// Returns the point location of the corner at the specified index.
	/// </summary>
	private static Vector2 GetCorner(int index, in Vector2 center, bool isUp)
	{
		if (isUp)
		{
			return index switch
			{
				0 => new Vector2(center.X, center.Y - 0.57735026f), 
				1 => new Vector2(center.X + 0.5f, center.Y + 0.28867513f), 
				2 => new Vector2(center.X - 0.5f, center.Y + 0.28867513f), 
				_ => throw new ArgumentOutOfRangeException("index"), 
			};
		}
		return index switch
		{
			0 => new Vector2(center.X - 0.5f, center.Y - 0.28867513f), 
			1 => new Vector2(center.X + 0.5f, center.Y - 0.28867513f), 
			2 => new Vector2(center.X, center.Y + 0.57735026f), 
			_ => throw new ArgumentOutOfRangeException("index"), 
		};
	}

	/// <summary>
	/// Returns the coordinates of the edge at the specified index.
	/// </summary>
	private static Segment GetEdge(int index, in Vector2 center, bool isUp)
	{
		return index switch
		{
			0 => new Segment(GetCorner(0, in center, isUp), GetCorner(1, in center, isUp)), 
			1 => new Segment(GetCorner(1, in center, isUp), GetCorner(2, in center, isUp)), 
			2 => new Segment(GetCorner(2, in center, isUp), GetCorner(0, in center, isUp)), 
			_ => throw new ArgumentOutOfRangeException("index"), 
		};
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out int X, out int Y)
	{
		X = this.X;
		Y = this.Y;
	}
}
