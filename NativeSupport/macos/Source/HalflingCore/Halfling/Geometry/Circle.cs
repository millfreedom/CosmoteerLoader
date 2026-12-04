using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Geometry;

/// <summary>
/// Stores the center point and radius of a circle in 2-dimensional space.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public struct Circle : IBounded2DShape, I2DShape, IShape, IShapeMethods<IShape>, IShapeMethods<I2DShape>, IShapeMethods<Circle>, IShapeMethods<Line>, IShapeMethods<Ray>, IShapeMethods<Rect>, IShapeMethods<RotRect>, IShapeMethods<Sector>, IShapeMethods<Segment>, IShapeMethods<Vector2>, IShapeCardinalMethods, IBounded2D, IShapeMethods<IBounded2DShape>, IEquatable<Circle>, IComparable, IComparable<Circle>, IFormattable
{
	public static readonly Circle Zero = new Circle(0f, 0f, 0f);

	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public Vector2 Center;

	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public float Radius;

	/// <summary>
	/// Gets the area covered by this Circle.
	/// </summary>
	public readonly float Area
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (float)Math.PI * Radius * Radius;
		}
	}

	/// <summary>
	/// Gets the length of the perimeter of this Circle.
	/// </summary>
	public readonly float Perimeter
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (float)Math.PI * 2f * Radius;
		}
	}

	/// <summary>
	/// Gets the smallest possible Rect that contains this Circle.
	/// </summary>
	public readonly Rect BoundingRect
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Rect
			{
				Width = Radius * 2f,
				Height = Radius * 2f,
				Center = Center
			};
		}
	}

	/// <summary>
	/// Creates a new Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Circle(in Vector2 center, float radius)
	{
		Center = center;
		Radius = radius;
	}

	/// <summary>
	/// Creates a new Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Circle(float centerX, float centerY, float radius)
	{
		Center = new Vector2(centerX, centerY);
		Radius = radius;
	}

	/// <summary>
	/// Returns whether this Circle is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Circle c)
		{
			return Equals(in c);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Circle is equal to the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Circle circle)
	{
		if (Center.Equals(in circle.Center))
		{
			return Radius.Equals(circle.Radius);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Circle is equal to the specified Circle.
	/// </summary>
	bool IEquatable<Circle>.Equals(Circle other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this Circle to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Circle)obj);
	}

	/// <summary>
	/// Compares this Circle to the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int CompareTo(in Circle circle)
	{
		int result = Center.CompareTo(in circle.Center);
		if (result == 0)
		{
			return Radius.CompareTo(circle.Radius);
		}
		return result;
	}

	/// <summary>
	/// Compares this Circle to the specified Circle.
	/// </summary>
	int IComparable<Circle>.CompareTo(Circle other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns the hash code for this Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Center.GetHashCode();
		return hash * 23 + Radius.GetHashCode();
	}

	/// <summary>
	/// Returns the result of rotating this Circle around the specified point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Circle RotateAround(in Vector2 point, float radians)
	{
		return new Circle(Center.RotateAround(in point, radians), Radius);
	}

	/// <summary>
	/// Returns the result of rotating this Circle around the (0,0) origin point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Circle RotateAroundOrigin(float radians)
	{
		return new Circle(Center.RotateAroundOrigin(radians), Radius);
	}

	/// <summary>
	/// Returns whether this Circle contains the specified shape.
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
	/// Returns whether the specified point is contained within this Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Vector2 point)
	{
		return Center.DistanceSquaredTo(in point) <= Radius * Radius;
	}

	/// <summary>
	/// Returns whether the specified Segment is contained within this Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Segment segment)
	{
		if (Contains(in segment.Point1))
		{
			return Contains(in segment.Point2);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Circle is contained within this Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Circle circle)
	{
		if (Radius >= circle.Radius)
		{
			return Center.DistanceSquaredTo(in circle.Center) <= (Radius - circle.Radius).Squared();
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Sector is contained within this Circle.
	/// </summary>
	public readonly bool Contains(in Sector sector)
	{
		float dd = Center.DistanceSquaredTo(in sector.Circle.Center);
		if (dd > Radius.Squared())
		{
			return false;
		}
		if (Radius >= sector.Circle.Radius && dd <= (Radius - sector.Circle.Radius).Squared())
		{
			return true;
		}
		if (sector.Arc.Width == Angle.ThreeSixty)
		{
			return false;
		}
		if (!Contains(sector.Circle.FindPointAtDirection(sector.Arc.NearEdge)))
		{
			return false;
		}
		if (!Contains(sector.Circle.FindPointAtDirection(sector.Arc.FarEdge)))
		{
			return false;
		}
		Direction dir = Center.DirectionTo(in sector.Circle.Center);
		return !sector.Arc.Contains(dir);
	}

	/// <summary>
	/// Returns whether the specified Rect is contained within this Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Rect rect)
	{
		if (Contains(rect.TopLeftCorner) && Contains(rect.TopRightCorner) && Contains(rect.BottomLeftCorner))
		{
			return Contains(rect.BottomRightCorner);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified RotRect is contained within this Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in RotRect rr)
	{
		if (rr.Rotation == Direction.Zero)
		{
			return Contains(in rr.Rect);
		}
		Vector2 theirLoc = rr.Location;
		if (!Contains(in theirLoc))
		{
			return false;
		}
		Mathx.SinCos(rr.Rotation, out var theirSinRot, out var theirCosRot);
		if (Contains(rr.Rect.TopRightCorner.RotateAround(in theirLoc, theirCosRot, theirSinRot)) && Contains(rr.Rect.BottomLeftCorner.RotateAround(in theirLoc, theirCosRot, theirSinRot)))
		{
			return Contains(rr.Rect.BottomRightCorner.RotateAround(in theirLoc, theirCosRot, theirSinRot));
		}
		return false;
	}

	/// <summary>
	/// Always false.
	/// </summary>
	readonly bool IShapeMethods<Line>.Contains(in Line s)
	{
		return false;
	}

	/// <summary>
	/// Always false.
	/// </summary>
	readonly bool IShapeMethods<Ray>.Contains(in Ray s)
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
		if (Radius.Equals(0f))
		{
			return point == Center;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Circle intersects with the specified shape.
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
	/// Returns whether this Circle intersects with the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Segment segment)
	{
		return segment.DistanceSquaredTo(in Center) <= Radius.Squared();
	}

	/// <summary>
	/// Returns whether this Circle intersects with the specified Ray.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Ray ray)
	{
		return ray.DistanceSquaredTo(in Center) <= Radius.Squared();
	}

	/// <summary>
	/// Returns whether this Circle intersects with the specified Line.
	/// </summary>
	public readonly bool IntersectsWith(in Line line)
	{
		return line.DistanceSquaredTo(in Center) <= Radius.Squared();
	}

	/// <summary>
	/// Returns whether this Circle intersects with the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Circle circle)
	{
		return Center.DistanceSquaredTo(in circle.Center) <= (Radius + circle.Radius).Squared();
	}

	/// <summary>
	/// Returns whether this Circle intersects with the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Sector sector)
	{
		return sector.IntersectsWith(this);
	}

	/// <summary>
	/// Returns whether this Circle intersects with the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Rect rect)
	{
		return rect.IntersectsWith(this);
	}

	/// <summary>
	/// Returns whether this Circle intersects with the specified RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in RotRect rr)
	{
		return rr.IntersectsWith(this);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Vector2>.IntersectsWith(in Vector2 s)
	{
		return Contains(in s);
	}

	/// <summary>
	/// Returns the intersection between this Circle and the specified shape, or null if none was found.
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
	/// Returns the intersecting Segment between this Circle and the specified Segment, or null if none was found.
	/// </summary>
	public readonly Segment? FindIntersection(in Segment segment)
	{
		Vector2 p1 = segment.Point1;
		Vector2 p2 = segment.Point2;
		(float, float)? tuple = SolveLineIntersectionQuadratic(p1, p2);
		if (!tuple.HasValue)
		{
			return null;
		}
		float u1;
		float u2;
		(u1, u2) = tuple.GetValueOrDefault();
		if ((u1 < 0f && u2 < 0f) || (u1 > 1f && u2 > 1f))
		{
			return null;
		}
		u1 = Mathx.Clamp01(u1);
		u2 = Mathx.Clamp01(u2);
		return new Segment(p1 + u1 * (p2 - p1), p1 + u2 * (p2 - p1));
	}

	/// <summary>
	/// Returns the intersecting Segment between this Circle and the specified Segment, or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<Segment>.FindIntersection(in Segment s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting segment between this Circle and the specified Ray, or null if none was found.
	/// </summary>
	public readonly Segment? FindIntersection(in Ray ray)
	{
		Vector2 p1 = ray.Point1;
		Vector2 p2 = ray.Point2;
		(float, float)? tuple = SolveLineIntersectionQuadratic(p1, p2);
		if (!tuple.HasValue)
		{
			return null;
		}
		float u1;
		float u2;
		(u1, u2) = tuple.GetValueOrDefault();
		if (u1 < 0f && u2 < 0f)
		{
			return null;
		}
		u1 = Mathx.Max(u1, 0f);
		u2 = Mathx.Max(u2, 0f);
		return new Segment(p1 + u1 * (p2 - p1), p1 + u2 * (p2 - p1));
	}

	/// <summary>
	/// Returns the intersecting segment between this Circle and the specified Ray, or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<Ray>.FindIntersection(in Ray s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting Segment between this Circle and the specified Line, or null if none was found.
	/// </summary>
	public readonly Segment? FindIntersection(Line line)
	{
		Vector2 p1 = line.Point1;
		Vector2 p2 = line.Point2;
		(float, float)? tuple = SolveLineIntersectionQuadratic(p1, p2);
		if (!tuple.HasValue)
		{
			return null;
		}
		var (u1, u2) = tuple.GetValueOrDefault();
		return new Segment(p1 + u1 * (p2 - p1), p1 + u2 * (p2 - p1));
	}

	/// <summary>
	/// Returns the intersecting Segment between this Circle and the specified Line, or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<Line>.FindIntersection(in Line s)
	{
		return FindIntersection(s);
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
	/// Returns the line segment between the two intersection points of the perimeters of this circle and the specified circle, or null
	/// if their perimeters do not intersect or coincide.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	public readonly Segment? FindPerimeterIntersection(in Circle circle)
	{
		float d = Center.DistanceTo(in circle.Center);
		if (d > Radius + circle.Radius || d < Mathx.Abs(Radius - circle.Radius) || (d == 0f && Radius.Equals(circle.Radius)))
		{
			return null;
		}
		float a = (Radius.Squared() - circle.Radius.Squared() + d.Squared()) / (2f * d);
		Vector2 midpoint = Center + a * (circle.Center - Center) / d;
		float h = Mathx.Sqrt(Radius.Squared() - a.Squared());
		float hy = h * (circle.Center.Y - Center.Y) / d;
		float hx = h * (circle.Center.X - Center.X) / d;
		float x1 = midpoint.X + hy;
		float y1 = midpoint.Y - hx;
		float x2 = midpoint.X - hy;
		float y2 = midpoint.Y + hx;
		return new Segment(new Vector2(x1, y1), new Vector2(x2, y2));
	}

	/// <summary>
	/// Returns the distance from this Circle to the specified shape.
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
	/// Returns the distance squared from this Circle to the specified shape.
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
	/// Returns the distance from this Circle to the specified point Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Vector2 point)
	{
		return Mathx.Max(Center.DistanceTo(in point) - Radius, 0f);
	}

	/// <summary>
	/// Returns the distance squared from this Circle to the specified point Vector2.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Vector2 point)
	{
		return DistanceTo(in point).Squared();
	}

	/// <summary>
	/// Returns the distance from this Circle to the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Segment seg)
	{
		return Mathx.Max(seg.DistanceTo(in Center) - Radius, 0f);
	}

	/// <summary>
	/// Returns the distance squared from this Circle to the specified Segment.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Segment seg)
	{
		return DistanceTo(in seg).Squared();
	}

	/// <summary>
	/// Returns the distance from this Circle to the specified Ray.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Ray ray)
	{
		return Mathx.Max(ray.DistanceTo(in Center) - Radius, 0f);
	}

	/// <summary>
	/// Returns the distance squared from this Circle to the specified Ray.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Ray ray)
	{
		return DistanceTo(in ray).Squared();
	}

	/// <summary>
	/// Returns the distance from this Circle to the specified Line.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Line line)
	{
		return Mathx.Max(line.DistanceTo(in Center) - Radius, 0f);
	}

	/// <summary>
	/// Returns the distance squared from this Circle to the specified Line.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Line line)
	{
		return DistanceTo(in line).Squared();
	}

	/// <summary>
	/// Returns the distance from this Circle to the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Circle circle)
	{
		return Mathx.Max(Center.DistanceTo(in circle.Center) - Radius - circle.Radius, 0f);
	}

	/// <summary>
	/// Returns the distance squared from this Circle to the specified Circle.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Circle circle)
	{
		return DistanceTo(in circle).Squared();
	}

	/// <summary>
	/// Returns the distance from this Circle to the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Sector sector)
	{
		return sector.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Circle to the specified Sector.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Sector sector)
	{
		return sector.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this Circle to the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Rect rect)
	{
		return rect.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Circle to the specified Rect.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Rect rect)
	{
		return rect.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this Circle to the specified RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in RotRect rr)
	{
		return rr.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Circle to the specified RotRect.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in RotRect rr)
	{
		return rr.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns whether this Circle is entirely to the left of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsLeftOf(float x)
	{
		return Center.X + Radius < x;
	}

	/// <summary>
	/// Returns whether this Circle is entirely to the right of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsRightOf(float x)
	{
		return Center.X - Radius > x;
	}

	/// <summary>
	/// Returns whether this Circle is entirely above the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsAbove(float y)
	{
		return Center.Y + Radius < y;
	}

	/// <summary>
	/// Returns whether this Circle is entirely below the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsBelow(float y)
	{
		return Center.Y - Radius > y;
	}

	/// <summary>
	/// Returns the point on the perimeter this Circle at the specified direction from the center.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 FindPointAtDirection(float radians)
	{
		return Center + Vector2.FromAngle(radians) * Radius;
	}

	/// <summary>
	/// Returns the specified point or, if the point is not contained within this Circle, the perimeter point closest to the specified point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 ClampPoint(in Vector2 point)
	{
		float sqrDist = Center.DistanceSquaredTo(in point);
		if (sqrDist <= Radius.Squared())
		{
			return point;
		}
		return Center + (point - Center).Normalize() * Radius;
	}

	/// <summary>
	/// Returns the result of increasing this Circle's radius by the specified amount.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Circle Inflate(float amount)
	{
		return new Circle(in Center, Radius + amount);
	}

	/// <summary>
	/// Returns the string representation of this Circle.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{Center={Center}, Radius={Radius}}}";
	}

	/// <summary>
	/// Returns the string representation of this Circle using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{Center={Center.ToString(format)}, Radius={Radius.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Circle.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{Center={Center.ToString(provider)}, Radius={Radius.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Circle using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? formatProvider)
	{
		return $"{{Center={Center.ToString(format, formatProvider)}, Radius={Radius.ToString(format, formatProvider)}}}";
	}

	private readonly (float u1, float u2)? SolveLineIntersectionQuadratic(Vector2 p1, Vector2 p2)
	{
		Vector2 p3 = Center;
		float r = Radius;
		float a = (p2.X - p1.X) * (p2.X - p1.X) + (p2.Y - p1.Y) * (p2.Y - p1.Y);
		float b = 2f * ((p2.X - p1.X) * (p1.X - p3.X) + (p2.Y - p1.Y) * (p1.Y - p3.Y));
		float c = (p1.X - p3.X) * (p1.X - p3.X) + (p1.Y - p3.Y) * (p1.Y - p3.Y) - r * r;
		float inSqrt = b * b - 4f * a * c;
		if (inSqrt < 0f)
		{
			return null;
		}
		float sqrt = Mathx.Sqrt(inSqrt);
		float u1 = (0f - b + sqrt) / (2f * a);
		float u2 = (0f - b - sqrt) / (2f * a);
		return (u1, u2);
	}

	readonly IShape IShapeMethods<Circle>.FindIntersection(in Circle s)
	{
		throw new NotSupportedException();
	}

	readonly IShape IShapeMethods<Rect>.FindIntersection(in Rect s)
	{
		throw new NotSupportedException();
	}

	readonly IShape IShapeMethods<RotRect>.FindIntersection(in RotRect s)
	{
		throw new NotSupportedException();
	}

	readonly IShape IShapeMethods<Sector>.FindIntersection(in Sector s)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the smallest possible Circle that contains the specified points.
	/// </summary>
	/// <returns>Null if no points were passed.</returns>
	public static Circle? BoundPoints(params IEnumerable<Vector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		return BoundPoints(points, 0.0001f);
	}

	/// <summary>
	/// Returns the smallest possible Circle that contains the specified points.
	/// </summary>
	/// <param name="epsilon">The amount by which a point may be outside the circle.</param>
	/// <returns>Null if no points were passed.</returns>
	public static Circle? BoundPoints(IEnumerable<Vector2> points, float epsilon)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		using (TempList<Vector2> shuffled = TempList<Vector2>.Alloc())
		{
			shuffled.AddRange(points);
			using (TempFastRand rand = TempFastRand.Alloc(0uL))
			{
				rand.RandomizeOrder(shuffled);
			}
			Circle? circle = null;
			for (int i = 0; i < shuffled.Count; i++)
			{
				Vector2 p = shuffled[i];
				if (!circle.HasValue || !_ContainsEpsilon(circle.Value, p))
				{
					circle = _MakeCircleOnePoint(shuffled.GetRange(0, i + 1), p);
				}
			}
			return circle;
		}
		bool _ContainsEpsilon(Circle c, Vector2 point)
		{
			return c.Center.DistanceSquaredTo(in point) <= (c.Radius + epsilon).Squared();
		}
		Circle _MakeCircleOnePoint(List<Vector2> curPoints, Vector2 center)
		{
			Circle c = new Circle(in center, 0f);
			for (int j = 0; j < curPoints.Count; j++)
			{
				Vector2 q = curPoints[j];
				if (!_ContainsEpsilon(c, q))
				{
					c = ((!c.Radius.Equals(0f)) ? _MakeCircleTwoPoints(curPoints.GetRange(0, j + 1), center, q) : _MakeDiameter(center, q));
				}
			}
			return c;
		}
		Circle _MakeCircleTwoPoints(List<Vector2> curPoints, Vector2 v, Vector2 q)
		{
			Circle temp = _MakeDiameter(v, q);
			if (curPoints.TrueForAll((Vector2 point) => _ContainsEpsilon(temp, point)))
			{
				return temp;
			}
			Circle? left = null;
			Circle? right = null;
			foreach (Vector2 curPoint in curPoints)
			{
				Vector2 r = curPoint;
				Vector2 pq = q - v;
				double cross = pq.Cross(r - v);
				Circle? c = _MakeCircumcircle(v, q, r);
				if (!c.HasValue)
				{
					continue;
				}
				if (cross > 0.0)
				{
					if (left.HasValue)
					{
						Circle value = c.Value;
						float num = pq.Cross(value.Center - v);
						Circle value2 = left.Value;
						if (!(num > pq.Cross(value2.Center - v)))
						{
							goto IL_00f4;
						}
					}
					left = c;
					continue;
				}
				goto IL_00f4;
				IL_00f4:
				if (cross < 0.0)
				{
					if (right.HasValue)
					{
						Circle value = c.Value;
						float num2 = pq.Cross(value.Center - v);
						Circle value2 = right.Value;
						if (!(num2 < pq.Cross(value2.Center - v)))
						{
							continue;
						}
					}
					right = c;
				}
			}
			if (!left.HasValue)
			{
				return right.GetValueOrDefault(temp);
			}
			if (!right.HasValue)
			{
				return left.Value;
			}
			if (!(left.Value.Radius <= right.Value.Radius))
			{
				return right.Value;
			}
			return left.Value;
		}
		static Circle? _MakeCircumcircle(Vector2 a, Vector2 b, Vector2 c)
		{
			float d = (a.X * (b.Y - c.Y) + b.X * (c.Y - a.Y) + c.X * (a.Y - b.Y)) * 2f;
			if (d.Equals(0f))
			{
				return null;
			}
			float x = (a.LengthSquared * (b.Y - c.Y) + b.LengthSquared * (c.Y - a.Y) + c.LengthSquared * (a.Y - b.Y)) / d;
			float y = (a.LengthSquared * (c.X - b.X) + b.LengthSquared * (a.X - c.X) + c.LengthSquared * (b.X - a.X)) / d;
			Vector2 p2 = new Vector2(x, y);
			return new Circle(in p2, p2.DistanceTo(in a));
		}
		static Circle _MakeDiameter(Vector2 a, Vector2 b)
		{
			return new Circle(new Vector2((a.X + b.X) / 2f, (a.Y + b.Y) / 2f), a.DistanceTo(in b) / 2f);
		}
	}

	/// <summary>
	/// Returns the smallest possible Circle that bounds the specified Circles.
	/// </summary>
	public static Circle BoundCircles(Circle c1, Circle c2)
	{
		if (c1.Radius > c2.Radius)
		{
			Util.Swap(ref c1, ref c2);
		}
		if (c2.Contains(in c1))
		{
			return c2;
		}
		float centerDist = c1.Center.DistanceTo(in c2.Center);
		float radius = (centerDist + c1.Radius + c2.Radius) / 2f;
		float t = 0.5f + (c2.Radius - c1.Radius) / (2f * centerDist);
		return new Circle(Vector2.Lerp(in c1.Center, in c2.Center, t), radius);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Circle Lerp(in Circle from, in Circle to, float t)
	{
		t = Mathx.Min(Mathx.Max(t, 0f), 1f);
		return new Circle(new Vector2(from.Center.X + (to.Center.X - from.Center.X) * t, from.Center.Y + (to.Center.Y - from.Center.Y) * t), from.Radius + (to.Radius - from.Radius) * t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Circle EaseIn(in Circle from, in Circle to, float t)
	{
		return new Circle(Vector2.EaseIn(in from.Center, in to.Center, t), Mathx.EaseIn(from.Radius, to.Radius, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Circle EaseOut(in Circle from, in Circle to, float t)
	{
		return new Circle(Vector2.EaseOut(in from.Center, in to.Center, t), Mathx.EaseOut(from.Radius, to.Radius, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Circle EaseInOut(in Circle from, in Circle to, float t)
	{
		return new Circle(Vector2.EaseInOut(in from.Center, in to.Center, t), Mathx.EaseInOut(from.Radius, to.Radius, t));
	}

	/// <summary>
	/// Determines the number of seconds into the future (or past) at which the specified point traveling at the specified velocity will collide with the specified circle traveling at another velocity.
	/// </summary>
	/// <param name="t">The time in the future (if positive) or past (if negative) at which the point first made contact with the circle, or if contact is never made, the time at which it passes closest to the circle.</param>
	/// <returns>True if there is ever a collision, false if not.</returns>
	public static bool FindCollisionTime(in Vector2 point, in Vector2 pointVel, in Circle circle, in Vector2 circleVel, out float t)
	{
		Vector2 deltaLoc = point - circle.Center;
		Vector2 deltaVel = pointVel - circleVel;
		float a = deltaVel.Dot(in deltaVel);
		if (a.Equals(0f))
		{
			t = float.PositiveInfinity;
			return false;
		}
		float twoA = 2f * a;
		float b = 2f * deltaLoc.Dot(in deltaVel);
		float c = deltaLoc.Dot(in deltaLoc) - circle.Radius.Squared();
		float d = b.Squared() - 4f * a * c;
		if (d <= 0f)
		{
			t = (0f - b) / twoA;
			return t.Equals(0f);
		}
		float sqrtD = Mathx.Sqrt(d);
		float t2 = (0f - b - sqrtD) / twoA;
		float t3 = (0f - b + sqrtD) / twoA;
		t = Mathx.Min(t2, t3);
		return true;
	}

	/// <summary>
	/// Determines the number of seconds into the future (or past) at which the specified circle traveling at the specified velocity will collide with the another circle traveling at another velocity.
	/// </summary>
	/// <param name="t">The time in the future (if positive) or past (if negative) at which the circles first made contact, or if contact is never made, the time at which they pass closest to each other.</param>
	/// <returns>True if there is ever a collision, false if not.</returns>
	public static bool FindCollisionTime(in Circle c1, in Vector2 c1Vel, in Circle c2, in Vector2 c2Vel, out float t)
	{
		Circle c3 = new Circle(in c2.Center, c1.Radius + c2.Radius);
		return FindCollisionTime(in c1.Center, in c1Vel, in c3, in c2Vel, out t);
	}

	/// <summary>
	/// Returns whether the specified Circles are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Circle c1, in Circle c2)
	{
		if (c1.Center == c2.Center)
		{
			return c1.Radius == c2.Radius;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Circles are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Circle c1, in Circle c2)
	{
		if (!(c1.Center != c2.Center))
		{
			return c1.Radius != c2.Radius;
		}
		return true;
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

	bool IShapeMethods<Ray>.IntersectsWith(in Ray s)
	{
		return IntersectsWith(in s);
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

	bool IShapeMethods<Segment>.IntersectsWith(in Segment s)
	{
		return IntersectsWith(in s);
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
