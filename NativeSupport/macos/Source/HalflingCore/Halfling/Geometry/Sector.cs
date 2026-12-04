using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Geometry;

/// <summary>
/// Stores a center point, radius, and arc, resulting in a pie-like shape.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public struct Sector : IBounded2DShape, I2DShape, IShape, IShapeMethods<IShape>, IShapeMethods<I2DShape>, IShapeMethods<Circle>, IShapeMethods<Line>, IShapeMethods<Ray>, IShapeMethods<Rect>, IShapeMethods<RotRect>, IShapeMethods<Sector>, IShapeMethods<Segment>, IShapeMethods<Vector2>, IShapeCardinalMethods, IBounded2D, IShapeMethods<IBounded2DShape>, IEquatable<Sector>, IComparable, IComparable<Sector>, IFormattable
{
	public static readonly Sector Zero = new Sector(in Vector2.Zero, 0f, Direction.Zero, Angle.Zero);

	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public Circle Circle;

	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public Arc Arc;

	/// <summary>
	/// Returns the fraction of the circle covered by this Sector.
	/// </summary>
	public readonly float CircleFraction
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (float)Arc.Width / ((float)Math.PI * 2f);
		}
	}

	/// <summary>
	/// Gets the area covered by this Sector.
	/// </summary>
	public readonly float Area
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Circle.Area * CircleFraction;
		}
	}

	/// <summary>
	/// Gets the length of this Sector's curved arc.
	/// </summary>
	public readonly float ArcLength
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Circle.Perimeter * CircleFraction;
		}
	}

	/// <summary>
	/// Gets the length of the perimeter of this Sector.
	/// </summary>
	public readonly float Perimeter
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return ArcLength + Circle.Radius * 2f;
		}
	}

	/// <summary>
	/// Gets the smallest possible Rect that contains this Sector.
	/// </summary>
	public readonly Rect BoundingRect
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Rect.BoundPoints(GetBoundingPoints());
		}
	}

	/// <summary>
	/// Returns the Segment for the NearEdge of this Sector's Arc.
	/// </summary>
	public readonly Segment NearSegment
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Segment(in Circle.Center, Circle.FindPointAtDirection(Arc.NearEdge));
		}
	}

	/// <summary>
	/// Returns the Segment for the FarEdge of this Sector's Arc.
	/// </summary>
	public readonly Segment FarSegment
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Segment(in Circle.Center, Circle.FindPointAtDirection(Arc.FarEdge));
		}
	}

	/// <summary>
	/// Creates a new Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Sector(in Circle circle, in Arc arc)
	{
		Circle = circle;
		Arc = arc;
	}

	/// <summary>
	/// Creates a new Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Sector(in Vector2 center, float radius, Direction nearEdge, Angle width)
	{
		Circle = new Circle(in center, radius);
		Arc = new Arc(nearEdge, width);
	}

	/// <summary>
	/// Creates a new Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Sector(float x, float y, float radius, Direction nearEdge, Angle width)
	{
		Circle = new Circle(x, y, radius);
		Arc = new Arc(nearEdge, width);
	}

	/// <summary>
	/// Returns whether this Sector is equal to the specified Sector.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Sector s)
		{
			return Equals(in s);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Sector is equal to the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Sector sector)
	{
		if (Circle.Equals(in sector.Circle))
		{
			return Arc.Equals(in sector.Arc);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Sector is equal to the specified Sector.
	/// </summary>
	bool IEquatable<Sector>.Equals(Sector other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this Sector to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Sector)obj);
	}

	/// <summary>
	/// Compares this Sector to the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int CompareTo(in Sector sector)
	{
		int result = Circle.CompareTo(in sector.Circle);
		if (result == 0)
		{
			return Arc.CompareTo(in sector.Arc);
		}
		return result;
	}

	/// <summary>
	/// Compares this Sector to the specified Sector.
	/// </summary>
	int IComparable<Sector>.CompareTo(Sector other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns the hash code for this Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Circle.GetHashCode();
		return hash * 23 + Arc.GetHashCode();
	}

	/// <summary>
	/// Returns the result of rotating this Sector around the specified point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Sector RotateAround(in Vector2 point, float radians)
	{
		return new Sector(Circle.RotateAround(in point, radians), Arc.Rotate(radians));
	}

	/// <summary>
	/// Returns the result of rotating this Sector around the (0,0) origin point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Sector RotateAroundOrigin(float radians)
	{
		return new Sector(Circle.RotateAroundOrigin(radians), Arc.Rotate(radians));
	}

	/// <summary>
	/// Returns whether this Sector contains the specified shape.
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
	/// Returns whether the specified point is contained within this Sector.
	/// </summary>
	public readonly bool Contains(in Vector2 point)
	{
		if (!Circle.Contains(in point))
		{
			return false;
		}
		if (!(Arc.Width == Angle.ThreeSixty))
		{
			return Arc.Contains(Circle.Center.DirectionTo(in point));
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified Segment is contained within this Sector.
	/// </summary>
	public readonly bool Contains(in Segment segment)
	{
		if (!Circle.Contains(in segment))
		{
			return false;
		}
		if (Arc.Width == Angle.ThreeSixty)
		{
			return true;
		}
		if (Arc.Contains(Circle.Center.DirectionTo(in segment.Point1)) && Arc.Contains(Circle.Center.DirectionTo(in segment.Point2)))
		{
			if (!((float)Arc.Width < (float)Angle.OneEighty))
			{
				return Arc.Contains(Circle.Center.DirectionTo(segment.FindClosestPoint(in Circle.Center)));
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Circle is contained within this Sector.
	/// </summary>
	public readonly bool Contains(in Circle circle)
	{
		if (!Circle.Contains(in circle))
		{
			return false;
		}
		if (Arc.Width == Angle.ThreeSixty)
		{
			return true;
		}
		if (Arc.Contains(Circle.Center.DirectionTo(in circle.Center)) && !circle.IntersectsWith(new Ray(in Circle.Center, Circle.Center + Vector2.FromAngle(Arc.NearEdge))))
		{
			return !circle.IntersectsWith(new Ray(in Circle.Center, Circle.Center + Vector2.FromAngle(Arc.FarEdge)));
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Sector is contained within this Sector.
	/// </summary>
	public readonly bool Contains(in Sector sector)
	{
		if (sector.Arc.Width == Angle.ThreeSixty)
		{
			return Contains(in sector.Circle);
		}
		if (!Circle.Contains(in sector))
		{
			return false;
		}
		if (Arc.Width == Angle.ThreeSixty)
		{
			return true;
		}
		if (Arc.Contains(Circle.Center.DirectionTo(in sector.Circle.Center)) && !sector.IntersectsWith(new Ray(in Circle.Center, Circle.Center + Vector2.FromAngle(Arc.NearEdge))))
		{
			return !sector.IntersectsWith(new Ray(in Circle.Center, Circle.Center + Vector2.FromAngle(Arc.FarEdge)));
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Rect is contained within this Sector.
	/// </summary>
	public readonly bool Contains(in Rect rect)
	{
		if (!Circle.Contains(in rect))
		{
			return false;
		}
		if (Arc.Width == Angle.ThreeSixty)
		{
			return true;
		}
		if (Arc.Contains(Circle.Center.DirectionTo(rect.Center)) && !rect.IntersectsWith(new Ray(in Circle.Center, Circle.Center + Vector2.FromAngle(Arc.NearEdge))))
		{
			return !rect.IntersectsWith(new Ray(in Circle.Center, Circle.Center + Vector2.FromAngle(Arc.FarEdge)));
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified RotRect is contained within this Sector.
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
		if (Circle.Radius == 0f)
		{
			return point == Circle.Center;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Sector intersects with the specified shape.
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
	/// Returns whether this Sector intersects with the specified Segment.
	/// </summary>
	public readonly bool IntersectsWith(in Segment segment)
	{
		if (!Circle.IntersectsWith(in segment))
		{
			return false;
		}
		if (Arc.Width == Angle.ThreeSixty)
		{
			return true;
		}
		if (!Arc.Contains(Circle.Center.DirectionTo(segment.FindClosestPoint(in Circle.Center))) && !segment.IntersectsWith(NearSegment))
		{
			return segment.IntersectsWith(FarSegment);
		}
		return true;
	}

	/// <summary>
	/// Returns whether this Sector intersects with the specified Ray.
	/// </summary>
	public readonly bool IntersectsWith(in Ray ray)
	{
		if (!Circle.IntersectsWith(in ray))
		{
			return false;
		}
		if (Arc.Width == Angle.ThreeSixty)
		{
			return true;
		}
		if (!Arc.Contains(Circle.Center.DirectionTo(ray.FindClosestPoint(in Circle.Center))) && !ray.IntersectsWith(NearSegment))
		{
			return ray.IntersectsWith(FarSegment);
		}
		return true;
	}

	/// <summary>
	/// Returns whether this Sector intersects with the specified Line.
	/// </summary>
	public readonly bool IntersectsWith(in Line line)
	{
		if (!Circle.IntersectsWith(in line))
		{
			return false;
		}
		if (Arc.Width == Angle.ThreeSixty)
		{
			return true;
		}
		if (!Arc.Contains(Circle.Center.DirectionTo(in line)) && !line.IntersectsWith(NearSegment))
		{
			return line.IntersectsWith(FarSegment);
		}
		return true;
	}

	/// <summary>
	/// Returns whether this Sector intersects with the specified Circle.
	/// </summary>
	public readonly bool IntersectsWith(in Circle circle)
	{
		if (!Circle.IntersectsWith(in circle))
		{
			return false;
		}
		if (Arc.Width == Angle.ThreeSixty)
		{
			return true;
		}
		if (!Arc.Contains(Circle.Center.DirectionTo(in circle.Center)) && !circle.IntersectsWith(NearSegment))
		{
			return circle.IntersectsWith(FarSegment);
		}
		return true;
	}

	/// <summary>
	/// Returns whether this Sector intersects with the specified Sector.
	/// </summary>
	public readonly bool IntersectsWith(in Sector sector)
	{
		if (!sector.IntersectsWith(in Circle))
		{
			return false;
		}
		if (Arc.Width == Angle.ThreeSixty)
		{
			return true;
		}
		if (!Arc.Contains(Circle.Center.DirectionTo(sector.ClampPoint(in Circle.Center))) && !sector.IntersectsWith(NearSegment))
		{
			return sector.IntersectsWith(FarSegment);
		}
		return true;
	}

	/// <summary>
	/// Returns whether this Sector intersects with the specified RotRect.
	/// </summary>
	public readonly bool IntersectsWith(in Rect rect)
	{
		if (!rect.IntersectsWith(in Circle))
		{
			return false;
		}
		if (Arc.Width == Angle.ThreeSixty)
		{
			return true;
		}
		if (!Arc.Contains(Circle.Center.DirectionTo(rect.ClampPoint(Circle.Center))) && !rect.IntersectsWith(NearSegment))
		{
			return rect.IntersectsWith(FarSegment);
		}
		return true;
	}

	/// <summary>
	/// Returns whether this Sector intersects with the specified Rect.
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
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	readonly IShape? IShapeMethods<IShape>.FindIntersection(in IShape s)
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
	/// Returns the distance from this Sector to the specified shape.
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
	/// Returns the distance squared from this Sector to the specified shape.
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
	/// Returns the distance from this Sector to the specified point.
	/// </summary>
	public readonly float DistanceTo(in Vector2 point)
	{
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in point)))
		{
			return Circle.DistanceTo(in point);
		}
		return Mathx.Min(NearSegment.DistanceTo(in point), FarSegment.DistanceTo(in point));
	}

	/// <summary>
	/// Returns the distance squared from this Sector to the specified point.
	/// This may be either faster or slower than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Vector2 point)
	{
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in point)))
		{
			return Circle.DistanceSquaredTo(in point);
		}
		return Mathx.Min(NearSegment.DistanceSquaredTo(in point), FarSegment.DistanceSquaredTo(in point));
	}

	/// <summary>
	/// Returns the distance from this Sector to the specified Segment.
	/// </summary>
	public readonly float DistanceTo(in Segment seg)
	{
		Vector2 point = seg.FindClosestPoint(in Circle.Center);
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in point)))
		{
			return Circle.DistanceTo(in point);
		}
		return Mathx.Min(NearSegment.DistanceTo(in seg), FarSegment.DistanceTo(in seg));
	}

	/// <summary>
	/// Returns the distance squared from this Sector to the specified Segment.
	/// This may be either faster or slower than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Segment seg)
	{
		Vector2 point = seg.FindClosestPoint(in Circle.Center);
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in point)))
		{
			return Circle.DistanceSquaredTo(in point);
		}
		return Mathx.Min(NearSegment.DistanceSquaredTo(in seg), FarSegment.DistanceSquaredTo(in seg));
	}

	/// <summary>
	/// Returns the distance from this Sector to the specified Ray.
	/// </summary>
	public readonly float DistanceTo(in Ray ray)
	{
		Vector2 point = ray.FindClosestPoint(in Circle.Center);
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in point)))
		{
			return Circle.DistanceTo(in point);
		}
		return Mathx.Min(NearSegment.DistanceTo(in ray), FarSegment.DistanceTo(in ray));
	}

	/// <summary>
	/// Returns the distance squared from this Sector to the specified Ray.
	/// This may be either faster or slower than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Ray ray)
	{
		Vector2 point = ray.FindClosestPoint(in Circle.Center);
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in point)))
		{
			return Circle.DistanceSquaredTo(in point);
		}
		return Mathx.Min(NearSegment.DistanceSquaredTo(in ray), FarSegment.DistanceSquaredTo(in ray));
	}

	/// <summary>
	/// Returns the distance from this Sector to the specified Line.
	/// </summary>
	public readonly float DistanceTo(in Line line)
	{
		Vector2 point = line.FindClosestPoint(in Circle.Center);
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in point)))
		{
			return Circle.DistanceTo(in point);
		}
		return Mathx.Min(NearSegment.DistanceTo(in line), FarSegment.DistanceTo(in line));
	}

	/// <summary>
	/// Returns the distance squared from this Sector to the specified Line.
	/// This may be either faster or slower than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Line line)
	{
		Vector2 point = line.FindClosestPoint(in Circle.Center);
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in point)))
		{
			return Circle.DistanceSquaredTo(in point);
		}
		return Mathx.Min(NearSegment.DistanceSquaredTo(in line), FarSegment.DistanceSquaredTo(in line));
	}

	/// <summary>
	/// Returns the distance from this Sector to the specified Circle.
	/// </summary>
	public readonly float DistanceTo(in Circle circle)
	{
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in circle.Center)))
		{
			return Circle.DistanceTo(in circle);
		}
		return Mathx.Min(NearSegment.DistanceTo(in circle), FarSegment.DistanceTo(in circle));
	}

	/// <summary>
	/// Returns the distance squared from this Sector to the specified Circle.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Circle circle)
	{
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in circle.Center)))
		{
			return Circle.DistanceSquaredTo(in circle);
		}
		return Mathx.Min(NearSegment.DistanceSquaredTo(in circle), FarSegment.DistanceSquaredTo(in circle));
	}

	/// <summary>
	/// Returns the distance from this Sector to the specified Sector.
	/// </summary>
	public readonly float DistanceTo(in Sector sector)
	{
		if (CompareTo(in sector) <= 0)
		{
			return _DistanceTo(this, in sector);
		}
		return _DistanceTo(in sector, this);
		static float _DistanceTo(in Sector s1, in Sector s2)
		{
			Vector2 point = s1.ClampPoint(in s2.Circle.Center);
			if (s2.Arc.Width == Angle.ThreeSixty || s2.Arc.Contains(s2.Circle.Center.DirectionTo(in point)))
			{
				return s2.Circle.DistanceTo(in point);
			}
			return Mathx.Min(s1.DistanceTo(s2.NearSegment), s1.DistanceTo(s2.FarSegment));
		}
	}

	/// <summary>
	/// Returns the distance squared from this Sector to the specified Sector.
	/// This may be either faster or slower than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Sector sector)
	{
		if (CompareTo(in sector) <= 0)
		{
			return _DistanceSquaredTo(this, in sector);
		}
		return _DistanceSquaredTo(in sector, this);
		static float _DistanceSquaredTo(in Sector s1, in Sector s2)
		{
			Vector2 point = s1.ClampPoint(in s2.Circle.Center);
			if (s2.Arc.Width == Angle.ThreeSixty || s2.Arc.Contains(s2.Circle.Center.DirectionTo(in point)))
			{
				return s2.Circle.DistanceSquaredTo(in point);
			}
			return Mathx.Min(s1.DistanceSquaredTo(s2.NearSegment), s1.DistanceSquaredTo(s2.FarSegment));
		}
	}

	/// <summary>
	/// Returns the distance from this Sector to the specified Rect.
	/// </summary>
	public readonly float DistanceTo(in Rect rect)
	{
		Vector2 point = rect.ClampPoint(Circle.Center);
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in point)))
		{
			return Circle.DistanceTo(in point);
		}
		return Mathx.Min(rect.DistanceTo(NearSegment), rect.DistanceTo(FarSegment));
	}

	/// <summary>
	/// Returns the distance squared from this Sector to the specified Rect.
	/// This may be either faster or slower than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Rect rect)
	{
		Vector2 point = rect.ClampPoint(Circle.Center);
		if (Arc.Width == Angle.ThreeSixty || Arc.Contains(Circle.Center.DirectionTo(in point)))
		{
			return Circle.DistanceSquaredTo(in point);
		}
		return Mathx.Min(rect.DistanceSquaredTo(NearSegment), rect.DistanceSquaredTo(FarSegment));
	}

	/// <summary>
	/// Returns the distance from this Sector to the specified RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in RotRect rr)
	{
		return rr.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Sector to the specified RotRect.
	/// This may be either faster or slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in RotRect rr)
	{
		return rr.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns whether this Sector is entirely to the left of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsLeftOf(float x)
	{
		return GetBoundingPoints().All((Vector2 p) => p.IsLeftOf(x));
	}

	/// <summary>
	/// Returns whether this Sector is entirely to the right of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsRightOf(float x)
	{
		return GetBoundingPoints().All((Vector2 p) => p.IsRightOf(x));
	}

	/// <summary>
	/// Returns whether this Sector is entirely above the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsAbove(float y)
	{
		return GetBoundingPoints().All((Vector2 p) => p.IsAbove(y));
	}

	/// <summary>
	/// Returns whether this Sector is entirely below the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsBelow(float y)
	{
		return GetBoundingPoints().All((Vector2 p) => p.IsBelow(y));
	}

	/// <summary>
	/// Returns the specified point or, if the point is not contained within this Sector, the perimeter point closest to the specified point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 ClampPoint(in Vector2 point)
	{
		if (Arc.Contains(Circle.Center.DirectionTo(in point)))
		{
			return Circle.ClampPoint(in point);
		}
		Vector2 p1 = NearSegment.FindClosestPoint(in point);
		Vector2 p2 = FarSegment.FindClosestPoint(in point);
		float d1 = point.DistanceSquaredTo(in p1);
		float d2 = point.DistanceSquaredTo(in p2);
		if (!(d1 <= d2))
		{
			return p2;
		}
		return p1;
	}

	/// <summary>
	/// Returns the string representation of this Sector.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{Circle={Circle}, Arc={Arc}}}";
	}

	/// <summary>
	/// Returns the string representation of this Sector using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{Circle={Circle.ToString(format)}, Arc={Arc.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Sector.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{Circle={Circle.ToString(provider)}, Arc={Arc.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Sector using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{Circle={Circle.ToString(format, provider)}, Arc={Arc.ToString(format, provider)}}}";
	}

	readonly IShape IShapeMethods<Circle>.FindIntersection(in Circle s)
	{
		throw new NotSupportedException();
	}

	readonly IShape IShapeMethods<Line>.FindIntersection(in Line s)
	{
		throw new NotSupportedException();
	}

	readonly IShape IShapeMethods<Ray>.FindIntersection(in Ray s)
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

	readonly IShape IShapeMethods<Segment>.FindIntersection(in Segment s)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	public static Sector Lerp(in Sector from, in Sector to, float t)
	{
		return new Sector(Circle.Lerp(in from.Circle, in to.Circle, t), Arc.Lerp(in from.Arc, in to.Arc, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Sector EaseIn(in Sector from, in Sector to, float t)
	{
		return new Sector(Circle.EaseIn(in from.Circle, in to.Circle, t), Arc.EaseIn(in from.Arc, in to.Arc, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Sector EaseOut(in Sector from, in Sector to, float t)
	{
		return new Sector(Circle.EaseOut(in from.Circle, in to.Circle, t), Arc.EaseOut(in from.Arc, in to.Arc, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Sector EaseInOut(in Sector from, in Sector to, float t)
	{
		return new Sector(Circle.EaseInOut(in from.Circle, in to.Circle, t), Arc.EaseInOut(in from.Arc, in to.Arc, t));
	}

	/// <summary>
	/// Returns the points from which a bounding rect for this Sector can be created.
	/// </summary>
	private readonly IEnumerable<Vector2> GetBoundingPoints()
	{
		Vector2 center = Circle.Center;
		float radius = Circle.Radius;
		yield return center;
		yield return Circle.FindPointAtDirection(Arc.NearEdge);
		yield return Circle.FindPointAtDirection(Arc.FarEdge);
		if (Arc.Contains(Direction.Left))
		{
			yield return new Vector2(center.X - radius, center.Y);
		}
		if (Arc.Contains(Direction.Up))
		{
			yield return new Vector2(center.X, center.Y - radius);
		}
		if (Arc.Contains(Direction.Right))
		{
			yield return new Vector2(center.X + radius, center.Y);
		}
		if (Arc.Contains(Direction.Down))
		{
			yield return new Vector2(center.X, center.Y + radius);
		}
	}

	/// <summary>
	/// Returns whether the specified Sectors are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Sector s1, in Sector s2)
	{
		if (s1.Circle == s2.Circle)
		{
			return s1.Arc == s2.Arc;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Sectors are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Sector s1, in Sector s2)
	{
		if (!(s1.Circle != s2.Circle))
		{
			return s1.Arc != s2.Arc;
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
