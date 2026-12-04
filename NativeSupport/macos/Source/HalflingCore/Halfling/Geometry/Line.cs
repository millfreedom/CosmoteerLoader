using System;
using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Geometry;

/// <summary>
/// Stores a 2-dimensional infinite line in parametric form.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public struct Line : I2DShape, IShape, IShapeMethods<IShape>, IShapeMethods<I2DShape>, IShapeMethods<Circle>, IShapeMethods<Line>, IShapeMethods<Ray>, IShapeMethods<Rect>, IShapeMethods<RotRect>, IShapeMethods<Sector>, IShapeMethods<Segment>, IShapeMethods<Vector2>, IShapeCardinalMethods, IEquatable<Line>, IComparable, IComparable<Line>, IFormattable
{
	public static readonly Line Zero = new Line(in Vector2.Zero, in Vector2.Zero);

	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public Vector2 Point1;

	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public Vector2 Point2;

	/// <summary>
	/// Gets whether values in this Line create a valid mathematical line.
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
	/// Gets whether this line is absolutely vertical.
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
	/// Gets whether this line is absolutely horizontal.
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
	/// Gets the M value if this were an explicit line.
	/// </summary>
	public readonly float ExplM
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return ImplA / (0f - ImplB);
		}
	}

	/// <summary>
	/// Gets the B value if this were an explicit line.
	/// </summary>
	public readonly float ExplB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return ImplC / (0f - ImplB);
		}
	}

	/// <summary>
	/// Gets the A value if this were an implicit line.
	/// </summary>
	public readonly float ImplA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Point1.Y - Point2.Y;
		}
	}

	/// <summary>
	/// Gets the B value if this were an implicit line.
	/// </summary>
	public readonly float ImplB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Point1.X - Point2.X;
		}
	}

	/// <summary>
	/// Gets the C value if this were an implicit line.
	/// </summary>
	public readonly float ImplC
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Point1.X * Point2.Y - Point2.X * Point1.Y;
		}
	}

	/// <summary>
	/// Creates a new Line that coincides with the specified point Vectors.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Line(in Vector2 point1, in Vector2 point2)
	{
		Point1 = point1;
		Point2 = point2;
	}

	/// <summary>
	/// Creates a new Line that coincides with the specified point and has the specified direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Line(in Vector2 point1, in Direction dir)
	{
		Point1 = point1;
		Point2 = point1 + Vector2.FromAngle(dir);
	}

	/// <summary>
	/// Deconstructs this Line into its constituent points.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out Vector2 point1, out Vector2 point2)
	{
		point1 = Point1;
		point2 = Point2;
	}

	/// <summary>
	/// Returns whether this Line is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Line l)
		{
			return Equals(in l);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Line is equal to the specified Line.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Line line)
	{
		if (Point1.Equals(in line.Point1))
		{
			return Point2.Equals(in line.Point2);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Line is equal to the specified Line.
	/// </summary>
	bool IEquatable<Line>.Equals(Line other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this Line to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Line)obj);
	}

	/// <summary>
	/// Compares this Line to the specified Line.
	/// </summary>
	public readonly int CompareTo(in Line line)
	{
		int result = Point1.CompareTo(in line.Point1);
		if (result == 0)
		{
			return Point2.CompareTo(in line.Point2);
		}
		return result;
	}

	/// <summary>
	/// Compares this Line to the specified Line.
	/// </summary>
	int IComparable<Line>.CompareTo(Line other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns the hash code of this Line.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Point1.GetHashCode();
		return hash * 23 + Point2.GetHashCode();
	}

	/// <summary>
	/// Returns the result of rotating this Line around the specified point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Line RotateAround(in Vector2 point, float radians)
	{
		Mathx.SinCos(radians, out var sinRot, out var cosRot);
		return new Line(Point1.RotateAround(in point, cosRot, sinRot), Point2.RotateAround(in point, cosRot, sinRot));
	}

	/// <summary>
	/// Returns the result of rotating this Line around the specified point using the specified precalculated cosine and sine values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Line RotateAround(in Vector2 point, float cosRot, float sinRot)
	{
		return new Line(Point1.RotateAround(in point, cosRot, sinRot), Point2.RotateAround(in point, cosRot, sinRot));
	}

	/// <summary>
	/// Returns the result of rotating this Line around the (0,0) origin point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Line RotateAroundOrigin(float radians)
	{
		Mathx.SinCos(radians, out var sinRot, out var cosRot);
		return new Line(Point1.RotateAroundOrigin(cosRot, sinRot), Point2.RotateAroundOrigin(cosRot, sinRot));
	}

	/// <summary>
	/// Returns the result of rotating this Line around the (0,0) origin point using the specified precalculated cosine and sine values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Line RotateAroundOrigin(float cosRot, float sinRot)
	{
		return new Line(Point1.RotateAroundOrigin(cosRot, sinRot), Point2.RotateAroundOrigin(cosRot, sinRot));
	}

	/// <summary>
	/// Solves for Y given X.
	/// </summary>
	public readonly float SolveY(float x)
	{
		float a = ImplA;
		float b = ImplB;
		float c = ImplC;
		return a / (0f - b) * x + c / (0f - b);
	}

	/// <summary>
	/// Solves for X given Y.
	/// </summary>
	public readonly float SolveX(float y)
	{
		float a = ImplA;
		float b = ImplB;
		float c = ImplC;
		return b / (0f - a) * y + c / (0f - a);
	}

	/// <summary>
	/// Returns whether this Line contains the specified shape.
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
	/// Returns whether this Line contains the specified point Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Vector2 point)
	{
		return DistanceSquaredTo(in point) == 0f;
	}

	/// <summary>
	/// Returns whether this Line contains the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Segment segment)
	{
		if (DistanceSquaredTo(in segment.Point1) == 0f)
		{
			return DistanceSquaredTo(in segment.Point2) == 0f;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Line contains the specified Ray.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Ray ray)
	{
		if (DistanceSquaredTo(in ray.Point1) == 0f)
		{
			return DistanceSquaredTo(in ray.Point2) == 0f;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Line line)
	{
		if (DistanceSquaredTo(in line.Point1) == 0f)
		{
			return DistanceSquaredTo(in line.Point2) == 0f;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Line contains the specified Circle.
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
	/// Returns whether this Line contains the specified Rect.
	/// </summary>
	public readonly bool Contains(in Rect rect)
	{
		if (IsHorizontal)
		{
			if (rect.Height == 0f)
			{
				return rect.Y == Point1.Y;
			}
			return false;
		}
		if (IsVertical)
		{
			if (rect.Width == 0f)
			{
				return rect.X == Point1.X;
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
	/// Returns whether this Line contains the specified RotRect.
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
	/// Returns whether this Line contains the specified Sector.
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
	readonly bool IShapeMethods<Circle>.ContainedBy(in Circle circle)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Line>.ContainedBy(in Line line)
	{
		return Contains(in line);
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Ray>.ContainedBy(in Ray ray)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Rect>.ContainedBy(in Rect rect)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<RotRect>.ContainedBy(in RotRect rr)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Sector>.ContainedBy(in Sector sector)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Segment>.ContainedBy(in Segment segment)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Vector2>.ContainedBy(in Vector2 point)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this Line intersects with the specified shape.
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
	/// Returns whether this Line intersects with the specified Segment.
	/// </summary>
	/// <param name="excludeTheirPoint1">Whether their first endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeTheirPoint2">Whether their second endpoint will be exclude from the intersection test.</param>
	public readonly bool IntersectsWith(in Segment segment, bool excludeTheirPoint1 = false, bool excludeTheirPoint2 = false)
	{
		if (GeometryHelpers.TryGetLineIntersectionT(in segment.Point1, in segment.Point2, in Point1, in Point2, out var t1) && GeometryHelpers.GreaterThan(t1, 0f, excludeTheirPoint1))
		{
			return GeometryHelpers.LessThan(t1, 1f, excludeTheirPoint2);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Line intersects with the specified Segment.
	/// </summary>
	readonly bool IShapeMethods<Segment>.IntersectsWith(in Segment segment)
	{
		return IntersectsWith(in segment);
	}

	/// <summary>
	/// Returns whether this Line intersects with the specified Ray.
	/// </summary>
	/// <param name="excludeTheirPoint1">Whether their endpoint will be exclude from the intersection test.</param>
	public readonly bool IntersectsWith(in Ray ray, bool excludeTheirPoint1 = false)
	{
		if (GeometryHelpers.TryGetLineIntersectionT(in ray.Point1, in ray.Point2, in Point1, in Point2, out var t1))
		{
			return GeometryHelpers.GreaterThan(t1, 0f, excludeTheirPoint1);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Line intersects with the specified Ray.
	/// </summary>
	readonly bool IShapeMethods<Ray>.IntersectsWith(in Ray ray)
	{
		return IntersectsWith(in ray);
	}

	/// <summary>
	/// Returns whether this Line intersects with the specified Line.
	/// </summary>
	public readonly bool IntersectsWith(in Line line)
	{
		return GeometryHelpers.LinesIntersect(in line.Point1, in line.Point2, in Point1, in Point2);
	}

	/// <summary>
	/// Returns whether this Line intersects with the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Circle circle)
	{
		return circle.IntersectsWith(this);
	}

	/// <summary>
	/// Returns whether this Line intersects with the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Sector sector)
	{
		return sector.IntersectsWith(this);
	}

	/// <summary>
	/// Returns whether this Line intersects with the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Rect rect)
	{
		return rect.IntersectsWith(this);
	}

	/// <summary>
	/// Returns whether this Line intersects with the specified RotRect.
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
	/// Returns whether this Line is parallel to the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsParallelTo(in Segment seg)
	{
		return IsParallelTo(seg.Line);
	}

	/// <summary>
	/// Returns whether this Line is parallel to the specified Ray.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsParallelTo(in Ray ray)
	{
		return IsParallelTo(ray.Line);
	}

	/// <summary>
	/// Returns whether this Line is parallel to the specified Line.
	/// </summary>
	public readonly bool IsParallelTo(in Line line)
	{
		return !IntersectsWith(in line);
	}

	/// <summary>
	/// Returns whether this Line coincides with the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool CoincidesWith(in Segment segment)
	{
		return CoincidesWith(segment.Line);
	}

	/// <summary>
	/// Returns whether this Line coincides with the specified Ray.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool CoincidesWith(in Ray ray)
	{
		return CoincidesWith(ray.Line);
	}

	/// <summary>
	/// Returns whether this line coincides with the specified line.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool CoincidesWith(in Line line)
	{
		if (IsParallelTo(in line))
		{
			return DistanceSquaredTo(in line.Point1) == 0f;
		}
		return false;
	}

	/// <summary>
	/// Returns the intersection between this Line and the specified shape, or null if none was found.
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
	/// Returns the intersecting point Vector2 between this Line and the specified Segment, or null if
	/// none was found or they coincide.
	/// </summary>
	/// <param name="excludeTheirPoint1">Whether their first endpoint will be exclude from the intersection test.</param>
	/// <param name="excludeTheirPoint2">Whether their second endpoint will be exclude from the intersection test.</param>
	public readonly Vector2? FindIntersection(in Segment segment, bool excludeTheirPoint1 = false, bool excludeTheirPoint2 = false)
	{
		if (GeometryHelpers.TryGetLineIntersectionT(in segment.Point1, in segment.Point2, in Point1, in Point2, out var t1) && GeometryHelpers.GreaterThan(t1, 0f, excludeTheirPoint1) && GeometryHelpers.LessThan(t1, 1f, excludeTheirPoint2))
		{
			return segment.Point1 + t1 * (segment.Point2 - segment.Point1);
		}
		return null;
	}

	/// <summary>
	/// Returns the intersecting point Vector2 between this Line and the specified Segment, or null if
	/// none was found or they coincide.
	/// </summary>
	readonly IShape? IShapeMethods<Segment>.FindIntersection(in Segment s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting point Vector2 between this Line and the specified Ray, or null if
	/// none was found or they coincide.
	/// </summary>
	/// <param name="excludeTheirPoint1">Whether their endpoint will be exclude from the intersection test.</param>
	public readonly Vector2? FindIntersection(in Ray ray, bool excludeTheirPoint1 = false)
	{
		if (GeometryHelpers.TryGetLineIntersectionT(in ray.Point1, in ray.Point2, in Point1, in Point2, out var t1) && GeometryHelpers.GreaterThan(t1, 0f, excludeTheirPoint1))
		{
			return ray.Point1 + t1 * (ray.Point2 - ray.Point1);
		}
		return null;
	}

	/// <summary>
	/// Returns the intersecting point Vector2 between this Line and the specified Ray, or null if
	/// none was found or they coincide.
	/// </summary>
	readonly IShape? IShapeMethods<Ray>.FindIntersection(in Ray s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting point Vector2 between this Line and the specified Line, or null if
	/// none was found or they coincide.
	/// </summary>
	public readonly Vector2? FindIntersection(in Line line)
	{
		if (CompareTo(in line) <= 0)
		{
			return _FindIntersection(this, in line);
		}
		return _FindIntersection(in line, this);
		static Vector2? _FindIntersection(in Line l1, in Line l2)
		{
			if (GeometryHelpers.TryGetLineIntersectionT(in l1.Point1, in l1.Point2, in l2.Point1, in l2.Point2, out var t1))
			{
				return l1.Point1 + t1 * (l1.Point2 - l1.Point1);
			}
			return null;
		}
	}

	/// <summary>
	/// Returns the intersecting point Vector2 between this Line and the specified Line, or null if
	/// none was found or they coincide.
	/// </summary>
	readonly IShape? IShapeMethods<Line>.FindIntersection(in Line s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting Segment between this Line and the specified Circle, or null if none
	/// was found.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment? FindIntersection(in Circle circle)
	{
		return circle.FindIntersection(this);
	}

	/// <summary>
	/// Returns the intersecting Segment between this Line and the specified Circle, or null if none
	/// was found.
	/// </summary>
	readonly IShape? IShapeMethods<Circle>.FindIntersection(in Circle s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting Segment between this Line and the specified Rect, or null if none
	/// was found.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment? FindIntersection(in Rect rect)
	{
		return rect.FindIntersection(this);
	}

	/// <summary>
	/// Returns the intersecting Segment between this Line and the specified Rect, or null if none
	/// was found.
	/// </summary>
	readonly IShape? IShapeMethods<Rect>.FindIntersection(in Rect s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting Segment between this Line and the specified RotRect, or null if none
	/// was found.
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
		if (!IntersectsWith((IShape)point))
		{
			return null;
		}
		return point;
	}

	/// <summary>
	/// Returns the distance from this Line to the specified shape.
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
	/// Returns the distance squared from this Line to the specified shape.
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
	/// Returns the distance from this Line to the specified point Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Vector2 point)
	{
		Vector2 axis = (Point2 - Point1).Perp();
		return Mathx.Abs((point - Point1).ScalarProjectOnto(in axis));
	}

	/// <summary>
	/// Returns the distance squared from this Line to the specified point Vector2.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Vector2 point)
	{
		Vector2 axis = (Point2 - Point1).Perp();
		return (point - Point1).ScalarProjectOntoSquared(in axis);
	}

	/// <summary>
	/// Returns the distance from this Line to the specified Segment.
	/// </summary>
	public readonly float DistanceTo(in Segment seg)
	{
		if (GeometryHelpers.TryGetLineIntersectionT(in seg.Point1, in seg.Point2, in Point1, in Point2, out var t1))
		{
			if (t1 >= 0f && t1 <= 1f)
			{
				return 0f;
			}
			t1 = Mathx.Clamp01(t1);
			return DistanceTo(seg.Point1 + t1 * (seg.Point2 - seg.Point1));
		}
		return DistanceTo(in seg.Point1);
	}

	/// <summary>
	/// Returns the distance squared from this Line to the specified Segment.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Segment seg)
	{
		if (GeometryHelpers.TryGetLineIntersectionT(in seg.Point1, in seg.Point2, in Point1, in Point2, out var t1))
		{
			if (t1 >= 0f && t1 <= 1f)
			{
				return 0f;
			}
			t1 = Mathx.Clamp01(t1);
			return DistanceSquaredTo(seg.Point1 + t1 * (seg.Point2 - seg.Point1));
		}
		return DistanceSquaredTo(in seg.Point1);
	}

	/// <summary>
	/// Returns the distance from this Line to the specified Ray.
	/// </summary>
	public readonly float DistanceTo(in Ray ray)
	{
		if (!IntersectsWith(in ray))
		{
			return DistanceTo(in ray.Point1);
		}
		return 0f;
	}

	/// <summary>
	/// Returns the distance squared from this Line to the specified Ray.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Ray ray)
	{
		if (!IntersectsWith(in ray))
		{
			return DistanceSquaredTo(in ray.Point1);
		}
		return 0f;
	}

	/// <summary>
	/// Returns the distance from this Line to the specified Line.
	/// </summary>
	public readonly float DistanceTo(in Line line)
	{
		if (IntersectsWith(in line))
		{
			return 0f;
		}
		if (CompareTo(in line) <= 0)
		{
			return DistanceTo(in line.Point1);
		}
		return line.DistanceTo(in Point1);
	}

	/// <summary>
	/// Returns the distance squared from this Line to the specified Line.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Line line)
	{
		if (IntersectsWith(in line))
		{
			return 0f;
		}
		if (CompareTo(in line) <= 0)
		{
			return DistanceSquaredTo(in line.Point1);
		}
		return line.DistanceSquaredTo(in Point1);
	}

	/// <summary>
	/// Returns the distance from this Line to the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Circle circle)
	{
		return circle.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Line to the specified Circle.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Circle circle)
	{
		return circle.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this Line to the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Sector sector)
	{
		return sector.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Line to the specified Sector.
	/// This may be either faster or slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Sector sector)
	{
		return sector.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this Line to the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Rect rect)
	{
		return rect.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Line to the specified Rect.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Rect rect)
	{
		return rect.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this Line to the specified RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in RotRect rr)
	{
		return rr.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Line to the specified RotRect.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in RotRect rr)
	{
		return rr.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns whether this Line is entirely to the left of the specified x coordinate.
	/// (Always false unless this Line is perfectly vertical.)
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsLeftOf(float x)
	{
		if (IsVertical)
		{
			return Point1.X < x;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Line is entirely to the right of the specified x coordinate.
	/// (Always false unless this Line is perfectly vertical.)
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsRightOf(float x)
	{
		if (IsVertical)
		{
			return Point1.X > x;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Line is entirely above the specified y coordinate.
	/// (Always false unless this Line is perfectly horizontal.)
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsAbove(float y)
	{
		if (IsHorizontal)
		{
			return Point1.Y < y;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Line is entirely below the specified y coordinate.
	/// (Always false unless this Line is perfectly horizontal.)
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsBelow(float y)
	{
		if (IsHorizontal)
		{
			return Point1.Y > y;
		}
		return false;
	}

	/// <summary>
	/// Returns the point Vector2 on this Line that is closest to the specified point Vector2.
	/// </summary>
	public readonly Vector2 FindClosestPoint(in Vector2 point)
	{
		float t = GeometryHelpers.GetClosestLinePointT(in Point1, in Point2, point);
		return Point1 + t * (Point2 - Point1);
	}

	/// <summary>
	/// Returns the normalized equivalent of this Line.
	/// </summary>
	public readonly Line Normalize()
	{
		Vector2 diff = Point2 - Point1;
		Vector2 newP2 = Point1 + diff.Normalize();
		return new Line(in Point1, in newP2);
	}

	/// <summary>
	/// Returns the string representation of this Line.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{Point1={Point1}, Point2={Point2}}}";
	}

	/// <summary>
	/// Returns the string representation of this Line using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{Point1={Point1.ToString(format)}, Point2={Point2.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Line.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{Point1={Point1.ToString(provider)}, Point2={Point2.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Line using the specified formatting.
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
	public static Line Lerp(in Line from, in Line to, float t)
	{
		if ((from.Point2 - from.Point1).Dot(to.Point2 - to.Point1) < 0f)
		{
			return new Line(Vector2.Lerp(in from.Point1, in to.Point2, t), Vector2.Lerp(in from.Point2, in to.Point1, t));
		}
		return new Line(Vector2.Lerp(in from.Point1, in to.Point1, t), Vector2.Lerp(in from.Point2, in to.Point2, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Line EaseIn(in Line from, in Line to, float t)
	{
		if ((from.Point2 - from.Point1).Dot(to.Point2 - to.Point1) < 0f)
		{
			return new Line(Vector2.EaseIn(in from.Point1, in to.Point2, t), Vector2.EaseIn(in from.Point2, in to.Point1, t));
		}
		return new Line(Vector2.EaseIn(in from.Point1, in to.Point1, t), Vector2.EaseIn(in from.Point2, in to.Point2, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Line EaseOut(in Line from, in Line to, float t)
	{
		if ((from.Point2 - from.Point1).Dot(to.Point2 - to.Point1) < 0f)
		{
			return new Line(Vector2.EaseOut(in from.Point1, in to.Point2, t), Vector2.EaseOut(in from.Point2, in to.Point1, t));
		}
		return new Line(Vector2.EaseOut(in from.Point1, in to.Point1, t), Vector2.EaseOut(in from.Point2, in to.Point2, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Line EaseInOut(in Line from, in Line to, float t)
	{
		if ((from.Point2 - from.Point1).Dot(to.Point2 - to.Point1) < 0f)
		{
			return new Line(Vector2.EaseInOut(in from.Point1, in to.Point2, t), Vector2.EaseInOut(in from.Point2, in to.Point1, t));
		}
		return new Line(Vector2.EaseInOut(in from.Point1, in to.Point1, t), Vector2.EaseInOut(in from.Point2, in to.Point2, t));
	}

	/// <summary>
	/// Returns whether the specified Lines are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Line l1, in Line l2)
	{
		if (l1.Point1 == l2.Point1)
		{
			return l1.Point2 == l2.Point2;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Lines are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Line l1, in Line l2)
	{
		if (!(l1.Point1 != l2.Point1))
		{
			return l1.Point2 != l2.Point2;
		}
		return true;
	}

	/// <summary>
	/// Implicitly converts a Line to a tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (Vector2 Point1, Vector2 Point2)(in Line line)
	{
		return (Point1: line.Point1, Point2: line.Point2);
	}

	/// <summary>
	/// Implicitly converts a tuple to a Line.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Line(in (Vector2 Point1, Vector2 Point2) tuple)
	{
		return new Line(in tuple.Point1, in tuple.Point2);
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

	bool IShapeMethods<Line>.Contains(in Line s)
	{
		return Contains(in s);
	}

	bool IShapeMethods<Line>.IntersectsWith(in Line s)
	{
		return IntersectsWith(in s);
	}

	float IShapeMethods<Line>.DistanceTo(in Line s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<Line>.DistanceSquaredTo(in Line s)
	{
		return DistanceSquaredTo(in s);
	}

	bool IShapeMethods<Ray>.Contains(in Ray s)
	{
		return Contains(in s);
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
