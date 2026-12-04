using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Geometry;

/// <summary>
/// Stores a 2-dimensional line segment as a pair of point Vectors.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public struct Segment : IBounded2DShape, I2DShape, IShape, IShapeMethods<IShape>, IShapeMethods<I2DShape>, IShapeMethods<Circle>, IShapeMethods<Line>, IShapeMethods<Ray>, IShapeMethods<Rect>, IShapeMethods<RotRect>, IShapeMethods<Sector>, IShapeMethods<Segment>, IShapeMethods<Vector2>, IShapeCardinalMethods, IBounded2D, IShapeMethods<IBounded2DShape>, IEquatable<Segment>, IComparable, IComparable<Segment>, IFormattable
{
	public static readonly Segment Zero = new Segment(in Vector2.Zero, in Vector2.Zero);

	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public Vector2 Point1;

	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public Vector2 Point2;

	/// <summary>
	/// Gets the Line coinciding with this Segment.
	/// </summary>
	public readonly Line Line
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Line(in Point1, in Point2);
		}
	}

	/// <summary>
	/// Gets the length of this Segment.
	/// </summary>
	public readonly float Length
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Point1.DistanceTo(in Point2);
		}
	}

	/// <summary>
	/// Gets the length squared of this Segment.
	/// This is faster than getting the regular length.
	/// </summary>
	public readonly float LengthSquared
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Point1.DistanceSquaredTo(in Point2);
		}
	}

	/// <summary>
	/// Gets whether the values in this Segment create a valid mathematical line segment.
	/// </summary>
	public readonly bool IsValid
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Point1 != Point2;
		}
	}

	/// <summary>
	/// Gets whether this Segment is absolutely vertical.
	/// </summary>
	public readonly bool IsVertical
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Point1.X == Point2.X;
		}
	}

	/// <summary>
	/// Gets whether this Segment is absolutely horizontal.
	/// </summary>
	public readonly bool IsHorizontal
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Point1.Y == Point2.Y;
		}
	}

	/// <summary>
	/// Gets the center point Vector2 of this Segment.
	/// </summary>
	public readonly Vector2 Center
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (Point1 + Point2) / 2f;
		}
	}

	/// <summary>
	/// Gets the smallest Rect that contains this Segment.
	/// </summary>
	public readonly Rect BoundingRect
	{
		get
		{
			Rect r = default;
			if (Point1.X <= Point2.X)
			{
				r.Left = Point1.X;
				r.Right = Point2.X;
			}
			else
			{
				r.Left = Point2.X;
				r.Right = Point1.X;
			}
			if (Point1.Y <= Point2.Y)
			{
				r.Top = Point1.Y;
				r.Bottom = Point2.Y;
			}
			else
			{
				r.Top = Point2.Y;
				r.Bottom = Point1.Y;
			}
			return r;
		}
	}

	/// <summary>
	/// Gets the smallest Circle that contains this Segment.
	/// </summary>
	public readonly Circle BoundingCircle
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Circle(Center, Length / 2f);
		}
	}

	/// <summary>
	/// Creates a new Segment from the specified end point Vectors.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Segment(in Vector2 point1, in Vector2 point2)
	{
		Point1 = point1;
		Point2 = point2;
	}

	/// <summary>
	/// Deconstructs this Segment into its constituent points.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out Vector2 point1, out Vector2 point2)
	{
		point1 = Point1;
		point2 = Point2;
	}

	/// <summary>
	/// Returns whether this Segment is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Segment s)
		{
			return Equals(in s);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Segment is equal to the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Segment seg)
	{
		if (Point1.Equals(in seg.Point1))
		{
			return Point2.Equals(in seg.Point2);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Segment is equal to the specified Segment.
	/// </summary>
	bool IEquatable<Segment>.Equals(Segment other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this Segment to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Segment)obj);
	}

	/// <summary>
	/// Compares this Segment to the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int CompareTo(in Segment seg)
	{
		int result = Point1.CompareTo(in seg.Point1);
		if (result == 0)
		{
			return Point2.CompareTo(in seg.Point2);
		}
		return result;
	}

	/// <summary>
	/// Compares this Segment to the specified Segment.
	/// </summary>
	int IComparable<Segment>.CompareTo(Segment other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns the hash code for this Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Point1.GetHashCode();
		return hash * 23 + Point2.GetHashCode();
	}

	/// <summary>
	/// Returns the result of rotating this Segment around the specified point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment RotateAround(in Vector2 point, float radians)
	{
		Mathx.SinCos(radians, out var sinRot, out var cosRot);
		return new Segment(Point1.RotateAround(in point, cosRot, sinRot), Point2.RotateAround(in point, cosRot, sinRot));
	}

	/// <summary>
	/// Returns the result of rotating this Segment around the specified point using the specified precalculated cosine and sine values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment RotateAround(in Vector2 point, float cosRot, float sinRot)
	{
		return new Segment(Point1.RotateAround(in point, cosRot, sinRot), Point2.RotateAround(in point, cosRot, sinRot));
	}

	/// <summary>
	/// Returns the result of rotating this Segment around the (0,0) origin point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment RotateAroundOrigin(float radians)
	{
		Mathx.SinCos(radians, out var sinRot, out var cosRot);
		return new Segment(Point1.RotateAroundOrigin(cosRot, sinRot), Point2.RotateAroundOrigin(cosRot, sinRot));
	}

	/// <summary>
	/// Returns the result of rotating this Segment around the (0,0) origin point using the specified precalculated cosine and sine values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment RotateAroundOrigin(float cosRot, float sinRot)
	{
		return new Segment(Point1.RotateAroundOrigin(cosRot, sinRot), Point2.RotateAroundOrigin(cosRot, sinRot));
	}

	/// <summary>
	/// Returns whether this Segment contains the specified shape.
	/// </summary>
	public readonly bool Contains(in IShape s)
	{
		return GeometryHelpers.Contains(this, s);
	}

	/// <summary>
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	bool IShapeMethods<I2DShape>.Contains(in I2DShape s)
	{
		return GeometryHelpers.Contains(this, s);
	}

	/// <summary>
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	bool IShapeMethods<IBounded2DShape>.Contains(in IBounded2DShape s)
	{
		return GeometryHelpers.Contains(this, s);
	}

	/// <summary>
	/// Returns whether this Segment contains the specified point Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Vector2 point)
	{
		return DistanceSquaredTo(in point) == 0f;
	}

	/// <summary>
	/// Returns whether this Segment contains the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Segment seg)
	{
		if (Contains(in seg.Point1))
		{
			return Contains(in seg.Point2);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Segment contains the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Circle circle)
	{
		if (circle.Radius == 0f)
		{
			return Contains(in circle.Center);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Segment contains the specified Rect.
	/// </summary>
	public readonly bool Contains(in Rect rect)
	{
		if (IsHorizontal)
		{
			if (rect.Height != 0f || rect.Y != Point1.Y)
			{
				return false;
			}
			if (Point1.X < Point2.X)
			{
				if (rect.Left >= Point1.X)
				{
					return rect.Right <= Point2.X;
				}
				return false;
			}
			if (rect.Left >= Point2.X)
			{
				return rect.Right <= Point1.X;
			}
			return false;
		}
		if (IsVertical)
		{
			if (rect.Width != 0f || rect.X != Point1.X)
			{
				return false;
			}
			if (Point1.Y < Point2.Y)
			{
				if (rect.Top >= Point1.Y)
				{
					return rect.Bottom <= Point2.Y;
				}
				return false;
			}
			if (rect.Top >= Point2.Y)
			{
				return rect.Bottom <= Point1.Y;
			}
			return false;
		}
		if (rect.Width == 0f && rect.Height == 0f)
		{
			return Contains(rect.Location);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Segment contains the specified RotRect.
	/// </summary>
	public readonly bool Contains(in RotRect rr)
	{
		if (rr.Rotation == Direction.Zero)
		{
			return Contains(in rr.Rect);
		}
		return RotateAround(rr.Location, 0f - (float)rr.Rotation).Contains(in rr.Rect);
	}

	/// <summary>
	/// Returns whether this Segment contains the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Sector sector)
	{
		if (sector.Circle.Radius == 0f)
		{
			return Contains(in sector.Circle.Center);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Line>.Contains(in Line line)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Ray>.Contains(in Ray ray)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<IShape>.ContainedBy(in IShape s)
	{
		return GeometryHelpers.ContainedBy(this, s);
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	bool IShapeMethods<I2DShape>.ContainedBy(in I2DShape s)
	{
		return GeometryHelpers.ContainedBy(this, s);
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	bool IShapeMethods<IBounded2DShape>.ContainedBy(in IBounded2DShape s)
	{
		return GeometryHelpers.ContainedBy(this, s);
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Circle>.ContainedBy(in Circle circle)
	{
		return circle.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Line>.ContainedBy(in Line line)
	{
		return line.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Ray>.ContainedBy(in Ray ray)
	{
		return ray.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Rect>.ContainedBy(in Rect rect)
	{
		return rect.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<RotRect>.ContainedBy(in RotRect rr)
	{
		return rr.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Sector>.ContainedBy(in Sector sector)
	{
		return sector.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Segment>.ContainedBy(in Segment segment)
	{
		return segment.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Vector2>.ContainedBy(in Vector2 point)
	{
		if (point == Point1)
		{
			return point == Point2;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Segment intersects with the specified shape.
	/// </summary>
	public readonly bool IntersectsWith(in IShape s)
	{
		return GeometryHelpers.IntersectsWith(this, s);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	bool IShapeMethods<I2DShape>.IntersectsWith(in I2DShape s)
	{
		return GeometryHelpers.IntersectsWith(this, s);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	bool IShapeMethods<IBounded2DShape>.IntersectsWith(in IBounded2DShape s)
	{
		return GeometryHelpers.IntersectsWith(this, s);
	}

	/// <summary>
	/// Returns whether this Segment intersects with the specified line Segment.
	/// </summary>
	/// <param name="excludeOurPoint1">Whether our first endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeOurPoint2">Whether our second endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeTheirPoint1">Whether their first endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeTheirPoint2">Whether their second endpoint will be exclude from the intersection test.</param>
	public readonly bool IntersectsWith(in Segment segment, bool excludeOurPoint1 = false, bool excludeOurPoint2 = false, bool excludeTheirPoint1 = false, bool excludeTheirPoint2 = false)
	{
		if (GeometryHelpers.TryGetLineIntersectionT(in segment.Point1, in segment.Point2, in Point1, in Point2, out var t1, out var t2) && GeometryHelpers.GreaterThan(t1, 0f, excludeTheirPoint1) && GeometryHelpers.LessThan(t1, 1f, excludeTheirPoint2) && GeometryHelpers.GreaterThan(t2, 0f, excludeOurPoint1))
		{
			return GeometryHelpers.LessThan(t2, 1f, excludeOurPoint2);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Segment intersects with the specified line Segment.
	/// </summary>
	readonly bool IShapeMethods<Segment>.IntersectsWith(in Segment segment)
	{
		return IntersectsWith(in segment);
	}

	/// <summary>
	/// Returns whether this Segment intersects with the specified Ray.
	/// </summary>
	/// <param name="excludeOurPoint1">Whether our first endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeOurPoint2">Whether our second endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeTheirPoint1">Whether their endpoint will be exclude from the intersection test.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Ray ray, bool excludeOurPoint1 = false, bool excludeOurPoint2 = false, bool excludeTheirPoint1 = false)
	{
		return ray.IntersectsWith(this, excludeTheirPoint1, excludeOurPoint1, excludeOurPoint2);
	}

	/// <summary>
	/// Returns whether this Segment intersects with the specified Ray.
	/// </summary>
	readonly bool IShapeMethods<Ray>.IntersectsWith(in Ray ray)
	{
		return IntersectsWith(in ray);
	}

	/// <summary>
	/// Returns whether this Segment intersects with the specified Line.
	/// </summary>
	/// <param name="excludeOurPoint1">Whether our first endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeOurPoint2">Whether our second endpoint will be exclude from the intersection test.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Line line, bool excludeOurPoint1 = false, bool excludeOurPoint2 = false)
	{
		return line.IntersectsWith(this, excludeOurPoint1, excludeOurPoint2);
	}

	/// <summary>
	/// Returns whether this Segment intersects with the specified Line.
	/// </summary>
	readonly bool IShapeMethods<Line>.IntersectsWith(in Line line)
	{
		return IntersectsWith(in line);
	}

	/// <summary>
	/// Returns whether this Segment intersects with the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Circle circle)
	{
		return circle.IntersectsWith(this);
	}

	/// <summary>
	/// Returns whether this Segment intersects with the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Sector sector)
	{
		return sector.IntersectsWith(this);
	}

	/// <summary>
	/// Gets whether this Segment intersects with the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Rect rect)
	{
		return rect.IntersectsWith(this);
	}

	/// <summary>
	/// Gets whether this Segment intersects with the specified RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in RotRect rr)
	{
		return rr.IntersectsWith(this);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Vector2>.IntersectsWith(in Vector2 point)
	{
		return Contains(in point);
	}

	/// <summary>
	/// Returns whether this Segment is parallel to the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsParallelTo(in Segment seg)
	{
		return Line.IsParallelTo(seg.Line);
	}

	/// <summary>
	/// Returns whether this Segment is parallel to the specified Ray.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsParallelTo(in Ray ray)
	{
		return Line.IsParallelTo(ray.Line);
	}

	/// <summary>
	/// Returns whether this Segment is parallel to the specified Line.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsParallelTo(in Line line)
	{
		return Line.IsParallelTo(in line);
	}

	/// <summary>
	/// Returns whether this Segment intersects with the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool CoincidesWith(in Segment segment)
	{
		if (segment.Line.CoincidesWith(Line))
		{
			if (!Contains(in segment.Point1) && !Contains(in segment.Point2) && !segment.Contains(in Point1))
			{
				return segment.Contains(in Point2);
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Segment coincides with the specified Ray.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool CoincidesWith(in Ray ray)
	{
		return ray.CoincidesWith(this);
	}

	/// <summary>
	/// Returns whether this Segment coincides with the specified Line.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool CoincidesWith(in Line line)
	{
		return line.CoincidesWith(Line);
	}

	/// <summary>
	/// Returns the intersection between this Segment and the specified shape or null if none was found.
	/// </summary>
	public readonly IShape? FindIntersection(in IShape s)
	{
		return GeometryHelpers.FindIntersection(this, s);
	}

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	IShape? IShapeMethods<I2DShape>.FindIntersection(in I2DShape s)
	{
		return GeometryHelpers.FindIntersection(this, s);
	}

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	IShape? IShapeMethods<IBounded2DShape>.FindIntersection(in IBounded2DShape s)
	{
		return GeometryHelpers.FindIntersection(this, s);
	}

	/// <summary>
	/// Returns the intersecting point Vector2 between this Segment and the specified Segment, or null if
	/// none was found or they coincide.
	/// </summary>
	/// <param name="excludeOurPoint1">Whether our first endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeOurPoint2">Whether our second endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeTheirPoint1">Whether their first endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeTheirPoint2">Whether their second endpoint will be exclude from the intersection test.</param>
	public readonly Vector2? FindIntersection(in Segment segment, bool excludeOurPoint1 = false, bool excludeOurPoint2 = false, bool excludeTheirPoint1 = false, bool excludeTheirPoint2 = false)
	{
		if (CompareTo(in segment) <= 0)
		{
			return _FindIntersection(this, in segment, excludeOurPoint1, excludeOurPoint2, excludeTheirPoint1, excludeTheirPoint2);
		}
		return _FindIntersection(in segment, this, excludeTheirPoint1, excludeTheirPoint2, excludeOurPoint1, excludeOurPoint2);
		Vector2? _FindIntersection(in Segment s1, in Segment s2, bool excludeS1Point1, bool excludeS1Point2, bool excludeS2Point1, bool excludeS2Point2)
		{
			if (GeometryHelpers.TryGetLineIntersectionT(in s1.Point1, in s1.Point2, in s2.Point1, in s2.Point2, out var t1, out var t2) && GeometryHelpers.GreaterThan(t1, 0f, excludeTheirPoint1) && GeometryHelpers.LessThan(t1, 1f, excludeTheirPoint2) && GeometryHelpers.GreaterThan(t2, 0f, excludeOurPoint1) && GeometryHelpers.LessThan(t2, 1f, excludeOurPoint2))
			{
				return s1.Point1 + t1 * (s1.Point2 - s1.Point1);
			}
			return null;
		}
	}

	/// <summary>
	/// Returns the intersecting point Vector2 between this Segment and the specified Segment, or null if
	/// none was found or they coincide.
	/// </summary>
	readonly IShape? IShapeMethods<Segment>.FindIntersection(in Segment s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting point Vector2 between this Segment and the specified Ray, or null if none
	/// was found or they coincide.
	/// </summary>
	/// <param name="excludeOurPoint1">Whether our first endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeOurPoint2">Whether our second endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeTheirPoint1">Whether their endpoint will be exclude from the intersection test.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2? FindIntersection(in Ray ray, bool excludeOurPoint1 = false, bool excludeOurPoint2 = false, bool excludeTheirPoint1 = false)
	{
		return ray.FindIntersection(this, excludeTheirPoint1, excludeOurPoint1, excludeOurPoint2);
	}

	/// <summary>
	/// Returns the intersecting point Vector2 between this Segment and the specified Ray, or null if none
	/// was found or they coincide.
	/// </summary>
	readonly IShape? IShapeMethods<Ray>.FindIntersection(in Ray s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting point Vector2 between this Segment and the specified Line, or null if none
	/// was found or they coincide.
	/// </summary>
	/// <param name="excludeOurPoint1">Whether our first endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeOurPoint2">Whether our second endpoint will be exclude from the intersection test.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2? FindIntersection(in Line line, bool excludeOurPoint1 = false, bool excludeOurPoint2 = false)
	{
		return line.FindIntersection(this, excludeOurPoint1, excludeOurPoint2);
	}

	/// <summary>
	/// Returns the intersecting point Vector2 between this Segment and the specified Line, or null if none
	/// was found or they coincide.
	/// </summary>
	readonly IShape? IShapeMethods<Line>.FindIntersection(in Line s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the Segment resulting from the intersection between this Segment and the specified
	/// Circle, or null if none was found.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment? FindIntersection(in Circle circle)
	{
		return circle.FindIntersection(this);
	}

	/// <summary>
	/// Returns the Segment resulting from the intersection between this Segment and the specified
	/// Circle, or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<Circle>.FindIntersection(in Circle s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the Segment created by the intersection between this Segment and the specified Rect,
	/// or null if none was found.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment? FindIntersection(in Rect rect)
	{
		return rect.FindIntersection(this);
	}

	/// <summary>
	/// Returns the Segment created by the intersection between this Segment and the specified Rect,
	/// or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<Rect>.FindIntersection(in Rect s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the Segment created by the intersection between this Segment and the specified RotRect,
	/// or null if none was found.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment? FindIntersection(in RotRect rr)
	{
		return rr.FindIntersection(this);
	}

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	readonly IShape? IShapeMethods<RotRect>.FindIntersection(in RotRect s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	readonly IShape? IShapeMethods<Vector2>.FindIntersection(in Vector2 point)
	{
		if (!Contains(in point))
		{
			return null;
		}
		return point;
	}

	/// <summary>
	/// Returns the distance from this Segment to the specified shape.
	/// </summary>
	public readonly float DistanceTo(in IShape s)
	{
		return GeometryHelpers.DistanceTo(this, s);
	}

	/// <summary>
	/// Returns the distance from this shape to the specified shape.
	/// </summary>
	float IShapeMethods<I2DShape>.DistanceTo(in I2DShape s)
	{
		return GeometryHelpers.DistanceTo(this, s);
	}

	/// <summary>
	/// Returns the distance from this shape to the specified shape.
	/// </summary>
	float IShapeMethods<IBounded2DShape>.DistanceTo(in IBounded2DShape s)
	{
		return GeometryHelpers.DistanceTo(this, s);
	}

	/// <summary>
	/// Returns the distance squared from this Segment to the specified shape.
	/// This can sometimes be faster than finding the regular distance to a shape.
	/// </summary>
	public readonly float DistanceSquaredTo(in IShape s)
	{
		return GeometryHelpers.DistanceSquaredTo(this, s);
	}

	/// <summary>
	/// Returns the distance squared from this shape to the specified shape.
	/// This can sometimes be faster than finding the regular distance to a shape.
	/// </summary>
	float IShapeMethods<I2DShape>.DistanceSquaredTo(in I2DShape s)
	{
		return GeometryHelpers.DistanceSquaredTo(this, s);
	}

	/// <summary>
	/// Returns the distance squared from this shape to the specified shape.
	/// This can sometimes be faster than finding the regular distance to a shape.
	/// </summary>
	float IShapeMethods<IBounded2DShape>.DistanceSquaredTo(in IBounded2DShape s)
	{
		return GeometryHelpers.DistanceSquaredTo(this, s);
	}

	/// <summary>
	/// Returns the distance from this Segment to the specified point Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Vector2 point)
	{
		return point.DistanceTo(FindClosestPoint(in point));
	}

	/// <summary>
	/// Returns the distance squared from this Segment to the specified point Vector2.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Vector2 point)
	{
		return point.DistanceSquaredTo(FindClosestPoint(in point));
	}

	/// <summary>
	/// Returns the distance from this Segment to the specified Segment.
	/// </summary>
	public readonly float DistanceTo(in Segment seg)
	{
		if (CompareTo(in seg) <= 0)
		{
			return _DistanceTo(this, in seg);
		}
		return _DistanceTo(in seg, this);
		static float _DistanceTo(in Segment s1, in Segment s2)
		{
			if (GeometryHelpers.TryGetLineIntersectionT(in s1.Point1, in s1.Point2, in s2.Point1, in s2.Point2, out var t1, out var t2))
			{
				if (t1 >= 0f && t1 <= 1f && t2 >= 0f && t2 <= 1f)
				{
					return 0f;
				}
				t1 = Mathx.Clamp01(t1);
				t2 = Mathx.Clamp01(t2);
				Vector2 p1 = s1.Point1 + t1 * (s1.Point2 - s1.Point1);
				Vector2 p2 = s2.Point1 + t2 * (s2.Point2 - s2.Point1);
				return s2.FindClosestPoint(in p1).DistanceTo(s1.FindClosestPoint(in p2));
			}
			Vector2 theirDelta = s1.Point2 - s1.Point1;
			float theirSqrLength = theirDelta.LengthSquared;
			float ourP1 = (s2.Point1 - s1.Point1).Dot(in theirDelta) / theirSqrLength;
			float ourP2 = (s2.Point2 - s1.Point1).Dot(in theirDelta) / theirSqrLength;
			float ourMax = Mathx.Max(ourP1, ourP2);
			if (ourMax < 0f)
			{
				if (ourP1 >= ourP2)
				{
					return s2.Point1.DistanceTo(in s1.Point1);
				}
				return s2.Point2.DistanceTo(in s1.Point1);
			}
			float ourMin = Mathx.Min(ourP1, ourP2);
			if (ourMin > 1f)
			{
				if (ourP1 <= ourP2)
				{
					return s2.Point1.DistanceTo(in s1.Point2);
				}
				return s2.Point2.DistanceTo(in s1.Point2);
			}
			Vector2 perp = theirDelta.Perp();
			return Mathx.Abs((s2.Point1 - s1.Point1).ScalarProjectOnto(in perp));
		}
	}

	/// <summary>
	/// Returns the distance squared from this Segment to the specified Segment.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Segment seg)
	{
		if (CompareTo(in seg) <= 0)
		{
			return _DistanceSquaredTo(this, in seg);
		}
		return _DistanceSquaredTo(in seg, this);
		static float _DistanceSquaredTo(in Segment s1, in Segment s2)
		{
			if (GeometryHelpers.TryGetLineIntersectionT(in s1.Point1, in s1.Point2, in s2.Point1, in s2.Point2, out var t1, out var t2))
			{
				if (t1 >= 0f && t1 <= 1f && t2 >= 0f && t2 <= 1f)
				{
					return 0f;
				}
				t1 = Mathx.Clamp01(t1);
				t2 = Mathx.Clamp01(t2);
				Vector2 p1 = s1.Point1 + t1 * (s1.Point2 - s1.Point1);
				Vector2 p2 = s2.Point1 + t2 * (s2.Point2 - s2.Point1);
				return s2.FindClosestPoint(in p1).DistanceSquaredTo(s1.FindClosestPoint(in p2));
			}
			Vector2 theirDelta = s1.Point2 - s1.Point1;
			float theirSqrLength = theirDelta.LengthSquared;
			float ourP1 = (s2.Point1 - s1.Point1).Dot(in theirDelta) / theirSqrLength;
			float ourP2 = (s2.Point2 - s1.Point1).Dot(in theirDelta) / theirSqrLength;
			float ourMax = Mathx.Max(ourP1, ourP2);
			if (ourMax < 0f)
			{
				if (ourP1 >= ourP2)
				{
					return s2.Point1.DistanceSquaredTo(in s1.Point1);
				}
				return s2.Point2.DistanceSquaredTo(in s1.Point1);
			}
			float ourMin = Mathx.Min(ourP1, ourP2);
			if (ourMin > 1f)
			{
				if (ourP1 <= ourP2)
				{
					return s2.Point1.DistanceSquaredTo(in s1.Point2);
				}
				return s2.Point2.DistanceSquaredTo(in s1.Point2);
			}
			Vector2 perp = theirDelta.Perp();
			return Mathx.Abs((s2.Point1 - s1.Point1).ScalarProjectOntoSquared(in perp));
		}
	}

	/// <summary>
	/// Returns the distance from this Segment to the specified Ray.
	/// </summary>
	public readonly float DistanceTo(in Ray ray)
	{
		if (GeometryHelpers.TryGetLineIntersectionT(in ray.Point1, in ray.Point2, in Point1, in Point2, out var t1, out var t2))
		{
			if (t1 >= 0f && t2 >= 0f && t2 <= 1f)
			{
				return 0f;
			}
			t1 = Mathx.Max(t1, 0f);
			t2 = Mathx.Clamp01(t2);
			Vector2 p1 = ray.Point1 + t1 * (ray.Point2 - ray.Point1);
			Vector2 p2 = Point1 + t2 * (Point2 - Point1);
			return FindClosestPoint(in p1).DistanceTo(ray.FindClosestPoint(in p2));
		}
		Vector2 theirDelta = ray.Point2 - ray.Point1;
		float theirSqrLength = theirDelta.LengthSquared;
		float ourP1 = (Point1 - ray.Point1).Dot(in theirDelta) / theirSqrLength;
		float ourP2 = (Point2 - ray.Point1).Dot(in theirDelta) / theirSqrLength;
		float ourMax = Mathx.Max(ourP1, ourP2);
		if (ourMax < 0f)
		{
			if (ourP1 >= ourP2)
			{
				return Point1.DistanceTo(in ray.Point1);
			}
			return Point2.DistanceTo(in ray.Point1);
		}
		Vector2 perp = theirDelta.Perp();
		return Mathx.Abs((Point1 - ray.Point1).ScalarProjectOnto(in perp));
	}

	/// <summary>
	/// Returns the distance squared from this Segment to the specified Ray.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Ray ray)
	{
		if (GeometryHelpers.TryGetLineIntersectionT(in ray.Point1, in ray.Point2, in Point1, in Point2, out var t1, out var t2))
		{
			if (t1 >= 0f && t2 >= 0f && t2 <= 1f)
			{
				return 0f;
			}
			t1 = Mathx.Max(t1, 0f);
			t2 = Mathx.Clamp01(t2);
			Vector2 p1 = ray.Point1 + t1 * (ray.Point2 - ray.Point1);
			Vector2 p2 = Point1 + t2 * (Point2 - Point1);
			return FindClosestPoint(in p1).DistanceSquaredTo(ray.FindClosestPoint(in p2));
		}
		Vector2 theirDelta = ray.Point2 - ray.Point1;
		float theirSqrLength = theirDelta.LengthSquared;
		float ourP1 = (Point1 - ray.Point1).Dot(in theirDelta) / theirSqrLength;
		float ourP2 = (Point2 - ray.Point1).Dot(in theirDelta) / theirSqrLength;
		float ourMax = Mathx.Max(ourP1, ourP2);
		if (ourMax < 0f)
		{
			if (ourP1 >= ourP2)
			{
				return Point1.DistanceSquaredTo(in ray.Point1);
			}
			return Point2.DistanceSquaredTo(in ray.Point1);
		}
		Vector2 perp = theirDelta.Perp();
		return Mathx.Abs((Point1 - ray.Point1).ScalarProjectOntoSquared(in perp));
	}

	/// <summary>
	/// Returns the distance from this Segment to the specified Line.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Line line)
	{
		return line.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Segment to the specified Line.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Line line)
	{
		return line.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this Segment to the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Circle circle)
	{
		return circle.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Segment to the specified Circle.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Circle circle)
	{
		return circle.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this Segment to the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Sector sector)
	{
		return sector.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Segment to the specified Sector.
	/// This can sometimes be faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Sector sector)
	{
		return sector.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this line Segment to the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Rect rect)
	{
		return rect.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Segment to the specified Rect.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Rect rect)
	{
		return rect.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this line Segment to the specified RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in RotRect rr)
	{
		return rr.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Segment to the specified RotRect.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in RotRect rr)
	{
		return rr.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns whether this Segment is entirely to the left of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsLeftOf(float x)
	{
		if (Point1.IsLeftOf(x))
		{
			return Point2.IsLeftOf(x);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Segment is entirely to the right of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsRightOf(float x)
	{
		if (Point1.IsRightOf(x))
		{
			return Point2.IsRightOf(x);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Segment is entirely above the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsAbove(float y)
	{
		if (Point1.IsAbove(y))
		{
			return Point2.IsAbove(y);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Segment is entirely below the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsBelow(float y)
	{
		if (Point1.IsBelow(y))
		{
			return Point2.IsBelow(y);
		}
		return false;
	}

	/// <summary>
	/// Returns the point Vector2 on this Segment that is closest to the specified point Vector2.
	/// </summary>
	public readonly Vector2 FindClosestPoint(in Vector2 point)
	{
		if (Point1 == Point2)
		{
			return Point1;
		}
		float t = GeometryHelpers.GetClosestLinePointT(in Point1, in Point2, point);
		if (t <= 0f)
		{
			return Point1;
		}
		if (t >= 1f)
		{
			return Point2;
		}
		return Point1 + t * (Point2 - Point1);
	}

	/// <summary>
	/// Calls the specified callback once for every grid cell intersecting with this Segment.
	/// Grid cells are assumed to be exactly 1.0x1.0 in size and lie on integer boundaries.
	/// </summary>
	public readonly void Raytrace(RaytraceCallback callbackPerCell)
	{
		if (callbackPerCell == null)
		{
			throw new ArgumentNullException("callbackPerCell");
		}
		float dx = Mathx.Abs(Point2.X - Point1.X);
		float dy = Mathx.Abs(Point2.Y - Point1.Y);
		int x = (int)Mathx.Floor(Point1.X);
		int y = (int)Mathx.Floor(Point1.Y);
		int n = 1;
		int xInc;
		float error;
		if (dx == 0f)
		{
			xInc = 0;
			error = float.PositiveInfinity;
		}
		else if (Point2.X > Point1.X)
		{
			xInc = 1;
			n += (int)Mathx.Floor(Point2.X) - x;
			error = (Mathx.Floor(Point1.X) + 1f - Point1.X) * dy;
		}
		else
		{
			xInc = -1;
			n += x - (int)Mathx.Floor(Point2.X);
			error = (Point1.X - Mathx.Floor(Point1.X)) * dy;
		}
		int yInc;
		if (dy == 0f)
		{
			yInc = 0;
			error -= float.PositiveInfinity;
		}
		else if (Point2.Y > Point1.Y)
		{
			yInc = 1;
			n += (int)Mathx.Floor(Point2.Y) - y;
			error -= (Mathx.Floor(Point1.Y) + 1f - Point1.Y) * dx;
		}
		else
		{
			yInc = -1;
			n += y - (int)Mathx.Floor(Point2.Y);
			error -= (Point1.Y - Mathx.Floor(Point1.Y)) * dx;
		}
		while (n > 0)
		{
			bool stop = false;
			callbackPerCell(new IntVector2(x, y), ref stop);
			if (stop)
			{
				break;
			}
			if (error > 0f)
			{
				y += yInc;
				error -= dx;
			}
			else
			{
				x += xInc;
				error += dy;
			}
			n--;
		}
	}

	/// <summary>
	/// Adds every grid cell intersecting with this Segment to the specified list.
	/// Grid cells are assumed to be exactly 1.0x1.0 in size and lie on integer boundaries.
	/// </summary>
	public readonly void Raytrace(List<IntVector2> cells)
	{
		if (cells == null)
		{
			throw new ArgumentNullException("cells");
		}
		float dx = Mathx.Abs(Point2.X - Point1.X);
		float dy = Mathx.Abs(Point2.Y - Point1.Y);
		int x = (int)Mathx.Floor(Point1.X);
		int y = (int)Mathx.Floor(Point1.Y);
		int n = 1;
		int x_inc;
		float error;
		if (dx == 0f)
		{
			x_inc = 0;
			error = float.PositiveInfinity;
		}
		else if (Point2.X > Point1.X)
		{
			x_inc = 1;
			n += (int)Mathx.Floor(Point2.X) - x;
			error = (Mathx.Floor(Point1.X) + 1f - Point1.X) * dy;
		}
		else
		{
			x_inc = -1;
			n += x - (int)Mathx.Floor(Point2.X);
			error = (Point1.X - Mathx.Floor(Point1.X)) * dy;
		}
		int y_inc;
		if (dy == 0f)
		{
			y_inc = 0;
			error -= float.PositiveInfinity;
		}
		else if (Point2.Y > Point1.Y)
		{
			y_inc = 1;
			n += (int)Mathx.Floor(Point2.Y) - y;
			error -= (Mathx.Floor(Point1.Y) + 1f - Point1.Y) * dx;
		}
		else
		{
			y_inc = -1;
			n += y - (int)Mathx.Floor(Point2.Y);
			error -= (Point1.Y - Mathx.Floor(Point1.Y)) * dx;
		}
		while (n > 0)
		{
			cells.Add(new IntVector2(x, y));
			if (error > 0f)
			{
				y += y_inc;
				error -= dx;
			}
			else
			{
				x += x_inc;
				error += dy;
			}
			n--;
		}
	}

	/// <summary>
	/// Returns every grid cell intersecting with this Segment.
	/// Grid cells are assumed to be exactly 1.0x1.0 in size and lie on integer boundaries.
	/// </summary>
	public readonly IEnumerable<IntVector2> Raytrace()
	{
		float dx = Mathx.Abs(Point2.X - Point1.X);
		float dy = Mathx.Abs(Point2.Y - Point1.Y);
		int x = (int)Mathx.Floor(Point1.X);
		int y = (int)Mathx.Floor(Point1.Y);
		int n = 1;
		int x_inc;
		float error;
		if (dx == 0f)
		{
			x_inc = 0;
			error = float.PositiveInfinity;
		}
		else if (Point2.X > Point1.X)
		{
			x_inc = 1;
			n += (int)Mathx.Floor(Point2.X) - x;
			error = (Mathx.Floor(Point1.X) + 1f - Point1.X) * dy;
		}
		else
		{
			x_inc = -1;
			n += x - (int)Mathx.Floor(Point2.X);
			error = (Point1.X - Mathx.Floor(Point1.X)) * dy;
		}
		int y_inc;
		if (dy == 0f)
		{
			y_inc = 0;
			error -= float.PositiveInfinity;
		}
		else if (Point2.Y > Point1.Y)
		{
			y_inc = 1;
			n += (int)Mathx.Floor(Point2.Y) - y;
			error -= (Mathx.Floor(Point1.Y) + 1f - Point1.Y) * dx;
		}
		else
		{
			y_inc = -1;
			n += y - (int)Mathx.Floor(Point2.Y);
			error -= (Point1.Y - Mathx.Floor(Point1.Y)) * dx;
		}
		while (n > 0)
		{
			yield return new IntVector2(x, y);
			if (error > 0f)
			{
				y += y_inc;
				error -= dx;
			}
			else
			{
				x += x_inc;
				error += dy;
			}
			int num = n - 1;
			n = num;
		}
	}

	/// <summary>
	/// Returns the string representation of this Segment.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{Point1={Point1}, Point2={Point2}}}";
	}

	/// <summary>
	/// Returns the string representation of this Segment using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{Point1={Point1.ToString(format)}, Point2={Point2.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Segment.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{Point1={Point1.ToString(provider)}, Point2={Point2.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Segment using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{Point1={Point1.ToString(format, provider)}, Point2={Point2.ToString(format, provider)}}}";
	}

	readonly IShape IShapeMethods<Sector>.FindIntersection(in Sector s)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	public static Segment Lerp(in Segment from, in Segment to, float t)
	{
		if ((from.Point2 - from.Point1).Dot(to.Point2 - to.Point1) < 0f)
		{
			return new Segment(Vector2.Lerp(in from.Point1, in to.Point2, t), Vector2.Lerp(in from.Point2, in to.Point1, t));
		}
		return new Segment(Vector2.Lerp(in from.Point1, in to.Point1, t), Vector2.Lerp(in from.Point2, in to.Point2, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Segment EaseIn(in Segment from, in Segment to, float t)
	{
		if ((from.Point2 - from.Point1).Dot(to.Point2 - to.Point1) < 0f)
		{
			return new Segment(Vector2.EaseIn(in from.Point1, in to.Point2, t), Vector2.EaseIn(in from.Point2, in to.Point1, t));
		}
		return new Segment(Vector2.EaseIn(in from.Point1, in to.Point1, t), Vector2.EaseIn(in from.Point2, in to.Point2, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Segment EaseOut(in Segment from, in Segment to, float t)
	{
		if ((from.Point2 - from.Point1).Dot(to.Point2 - to.Point1) < 0f)
		{
			return new Segment(Vector2.EaseOut(in from.Point1, in to.Point2, t), Vector2.EaseOut(in from.Point2, in to.Point1, t));
		}
		return new Segment(Vector2.EaseOut(in from.Point1, in to.Point1, t), Vector2.EaseOut(in from.Point2, in to.Point2, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Segment EaseInOut(in Segment from, in Segment to, float t)
	{
		if ((from.Point2 - from.Point1).Dot(to.Point2 - to.Point1) < 0f)
		{
			return new Segment(Vector2.EaseInOut(in from.Point1, in to.Point2, t), Vector2.EaseInOut(in from.Point2, in to.Point1, t));
		}
		return new Segment(Vector2.EaseInOut(in from.Point1, in to.Point1, t), Vector2.EaseInOut(in from.Point2, in to.Point2, t));
	}

	/// <summary>
	/// Returns whether the specified Segments are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Segment ls1, in Segment ls2)
	{
		if (ls1.Point1 == ls2.Point1)
		{
			return ls1.Point2 == ls2.Point2;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Segments are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Segment ls1, in Segment ls2)
	{
		if (!(ls1.Point1 != ls2.Point1))
		{
			return ls1.Point2 != ls2.Point2;
		}
		return true;
	}

	/// <summary>
	/// Implicitly converts a Segment to a tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (Vector2 Point1, Vector2 Point2)(in Segment segment)
	{
		return (Point1: segment.Point1, Point2: segment.Point2);
	}

	/// <summary>
	/// Implicitly converts a tuple to a Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Segment(in (Vector2 Point1, Vector2 Point2) tuple)
	{
		return new Segment(in tuple.Point1, in tuple.Point2);
	}

	bool IShapeMethods<IShape>.Contains(in IShape s)
	{
		return Contains(in s);
	}

	bool IShapeMethods<IShape>.IntersectsWith(in IShape s)
	{
		return IntersectsWith(in s);
	}

	IShape? IShapeMethods<IShape>.FindIntersection(in IShape s)
	{
		return FindIntersection(in s);
	}

	float IShapeMethods<IShape>.DistanceTo(in IShape s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<IShape>.DistanceSquaredTo(in IShape s)
	{
		return DistanceSquaredTo(in s);
	}

	bool IShapeMethods<Circle>.Contains(in Circle s)
	{
		return Contains(in s);
	}

	bool IShapeMethods<Circle>.IntersectsWith(in Circle s)
	{
		return IntersectsWith(in s);
	}

	float IShapeMethods<Circle>.DistanceTo(in Circle s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<Circle>.DistanceSquaredTo(in Circle s)
	{
		return DistanceSquaredTo(in s);
	}

	float IShapeMethods<Line>.DistanceTo(in Line s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<Line>.DistanceSquaredTo(in Line s)
	{
		return DistanceSquaredTo(in s);
	}

	float IShapeMethods<Ray>.DistanceTo(in Ray s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<Ray>.DistanceSquaredTo(in Ray s)
	{
		return DistanceSquaredTo(in s);
	}

	bool IShapeMethods<Rect>.Contains(in Rect s)
	{
		return Contains(in s);
	}

	bool IShapeMethods<Rect>.IntersectsWith(in Rect s)
	{
		return IntersectsWith(in s);
	}

	float IShapeMethods<Rect>.DistanceTo(in Rect s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<Rect>.DistanceSquaredTo(in Rect s)
	{
		return DistanceSquaredTo(in s);
	}

	bool IShapeMethods<RotRect>.Contains(in RotRect s)
	{
		return Contains(in s);
	}

	bool IShapeMethods<RotRect>.IntersectsWith(in RotRect s)
	{
		return IntersectsWith(in s);
	}

	float IShapeMethods<RotRect>.DistanceTo(in RotRect s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<RotRect>.DistanceSquaredTo(in RotRect s)
	{
		return DistanceSquaredTo(in s);
	}

	bool IShapeMethods<Sector>.Contains(in Sector s)
	{
		return Contains(in s);
	}

	bool IShapeMethods<Sector>.IntersectsWith(in Sector s)
	{
		return IntersectsWith(in s);
	}

	float IShapeMethods<Sector>.DistanceTo(in Sector s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<Sector>.DistanceSquaredTo(in Sector s)
	{
		return DistanceSquaredTo(in s);
	}

	bool IShapeMethods<Segment>.Contains(in Segment s)
	{
		return Contains(in s);
	}

	float IShapeMethods<Segment>.DistanceTo(in Segment s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<Segment>.DistanceSquaredTo(in Segment s)
	{
		return DistanceSquaredTo(in s);
	}

	bool IShapeMethods<Vector2>.Contains(in Vector2 s)
	{
		return Contains(in s);
	}

	float IShapeMethods<Vector2>.DistanceTo(in Vector2 s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<Vector2>.DistanceSquaredTo(in Vector2 s)
	{
		return DistanceSquaredTo(in s);
	}
}
