using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.Physics2D.Collision;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;

namespace Halfling.Geometry;

/// <summary>
/// Stores the x, y, width, and height floating-point values of a rectangle in 2-dimensional space.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct Rect : IBounded2DShape, I2DShape, IShape, IShapeMethods<IShape>, IShapeMethods<I2DShape>, IShapeMethods<Circle>, IShapeMethods<Line>, IShapeMethods<Ray>, IShapeMethods<Rect>, IShapeMethods<RotRect>, IShapeMethods<Sector>, IShapeMethods<Segment>, IShapeMethods<Vector2>, IShapeCardinalMethods, IBounded2D, IShapeMethods<IBounded2DShape>, IEquatable<Rect>, IEquatable<RotRect>, IComparable, IComparable<Rect>, IEditable, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
	/// <summary>
	/// Bitwise combination of sides producing a total "outcode" for use in the Cohen-Sutherland algorithm.
	/// https://en.wikipedia.org/wiki/Cohen%E2%80%93Sutherland_algorithm
	/// </summary>
	[Flags]
	private enum Outcode
	{
		Left = 1,
		Right = 2,
		Top = 4,
		Bottom = 8,
		Ray1 = 0x10,
		Ray2 = 0x20
	}

	public static readonly Rect Zero;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float X;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float Y;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float Width;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float Height;

	/// <summary>
	/// Gets or sets the position of the left edge.
	/// The position of the right edge will remain unaffected.
	/// </summary>
	public float Left
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return X;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Width = Right - value;
			X = value;
		}
	}

	/// <summary>
	/// Gets or sets the position of the right edge.
	/// The position of the left ede will remain unaffected.
	/// </summary>
	public float Right
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return X + Width;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Width = value - X;
		}
	}

	/// <summary>
	/// Gets or sets the position of the top edge.
	/// The position of the bottom edge will remain unaffected.
	/// </summary>
	public float Top
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return Y;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Height = Bottom - value;
			Y = value;
		}
	}

	/// <summary>
	/// Gets or sets the position of the bottom edge.
	/// The position of the top edge will remain unaffected.
	/// </summary>
	public float Bottom
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return Y + Height;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Height = value - Y;
		}
	}

	/// <summary>
	/// Gets or sets the upper-left location of this Rect.
	/// The Size will remain unaffected.
	/// </summary>
	public Vector2 Location
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(X, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Y = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets the size of this Rect.
	/// The upper-left location will remain unaffected.
	/// </summary>
	public Vector2 Size
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(Width, Height);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Width = value.X;
			Height = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets the Left and Right edges of this Rect as a Range object.
	/// </summary>
	public Range<float> XRange
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Range<float>(Left, Right);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.Min;
			Right = value.Max;
		}
	}

	/// <summary>
	/// Gets or sets the Top and Bottom edges of this Rect as a Range object.
	/// </summary>
	public Range<float> YRange
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Range<float>(Top, Bottom);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.Min;
			Bottom = value.Max;
		}
	}

	/// <summary>
	/// Gets or sets the center of this Rect.
	/// The Width and Height will remain unaffected.
	/// </summary>
	public Vector2 Center
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(X + Width / 2f, Y + Height / 2f);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X - Width / 2f;
			Y = value.Y - Height / 2f;
		}
	}

	/// <summary>
	/// Gets the area covered by this Rect.
	/// </summary>
	public readonly float Area
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Width * Height;
		}
	}

	/// <summary>
	/// Gets the length of the perimeter of this Rect.
	/// </summary>
	public readonly float Perimeter
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Width * 2f + Height * 2f;
		}
	}

	/// <summary>
	/// Gets whether the width and height of this Rect are both zero or positive.
	/// </summary>
	public readonly bool IsPositive
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if (Width >= 0f)
			{
				return Height >= 0f;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the point Vector2 that represents the top-left corner of this Rect.
	/// </summary>
	public readonly Vector2 TopLeftCorner
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector2(Left, Top);
		}
	}

	/// <summary>
	/// Gets the point Vector2 that represents the top-right corner of this Rect.
	/// </summary>
	public readonly Vector2 TopRightCorner
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector2(Right, Top);
		}
	}

	/// <summary>
	/// Gets the point Vector2 that represents the bottom-left corner of this Rect.
	/// </summary>
	public readonly Vector2 BottomLeftCorner
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector2(Left, Bottom);
		}
	}

	/// <summary>
	/// Gets the point Vector2 that represents the bottom-right corner of this Rect.
	/// </summary>
	public readonly Vector2 BottomRightCorner
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector2(Right, Bottom);
		}
	}

	/// <summary>
	/// Gets the Segment that represents the top edge of this Rect.
	/// </summary>
	public readonly Segment TopEdge
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Segment(TopLeftCorner, TopRightCorner);
		}
	}

	/// <summary>
	/// Gets the Segment that represents the left edge of this Rect.
	/// </summary>
	public readonly Segment LeftEdge
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Segment(BottomLeftCorner, TopLeftCorner);
		}
	}

	/// <summary>
	/// Gets the Segment that represents the right edge of this Rect.
	/// </summary>
	public readonly Segment RightEdge
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Segment(TopRightCorner, BottomRightCorner);
		}
	}

	/// <summary>
	/// Gets the Segment that represents the bottom edge of this Rect.
	/// </summary>
	public readonly Segment BottomEdge
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Segment(BottomRightCorner, BottomLeftCorner);
		}
	}

	/// <summary>
	/// Gets the smallest possible Circle that contains this Rect.
	/// </summary>
	public readonly Circle BoundingCircle
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Circle(Center, Center.DistanceTo(TopLeftCorner));
		}
	}

	/// <summary>
	/// Gets the smallest possible rectangle that contains this rectangle.
	/// </summary>
	readonly Rect IBounded2D.BoundingRect
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return this;
		}
	}

	/// <summary>
	/// Creates a new Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Rect(float x, float y, float width, float height)
	{
		X = x;
		Y = y;
		Width = width;
		Height = height;
	}

	/// <summary>
	/// Creates a new Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Rect(in Vector2 loc, in Vector2 size)
	{
		X = loc.X;
		Y = loc.Y;
		Width = size.X;
		Height = size.Y;
	}

	/// <summary>
	/// Returns whether this Rect is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (!(obj is Rect r))
		{
			if (obj is RotRect rr)
			{
				return Equals(in rr);
			}
			return false;
		}
		return Equals(in r);
	}

	/// <summary>
	/// Returns whether this Rect is equal to the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Rect r)
	{
		if (X.Equals(r.X) && Y.Equals(r.Y) && Width.Equals(r.Width))
		{
			return Height.Equals(r.Height);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Rect is equal to the specified Rect.
	/// </summary>
	bool IEquatable<Rect>.Equals(Rect other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Returns whether this Rect is equal to the specified RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in RotRect rr)
	{
		if (rr.Rotation.Equals(Direction.Zero) && X.Equals(rr.X) && Y.Equals(rr.Y) && Width.Equals(rr.Width))
		{
			return Height.Equals(rr.Height);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Rect is equal to the specified RotRect.
	/// </summary>
	bool IEquatable<RotRect>.Equals(RotRect other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this Rect to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Rect)obj);
	}

	/// <summary>
	/// Compares this Rect to the specified Rect.
	/// </summary>
	public readonly int CompareTo(in Rect r)
	{
		int result = X.CompareTo(r.X);
		if (result != 0)
		{
			return result;
		}
		result = Y.CompareTo(r.Y);
		if (result != 0)
		{
			return result;
		}
		result = Width.CompareTo(r.Width);
		if (result != 0)
		{
			return result;
		}
		return Height.CompareTo(r.Height);
	}

	/// <summary>
	/// Compares this Rect to the specified Rect.
	/// </summary>
	int IComparable<Rect>.CompareTo(Rect other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns the hash code for this Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + X.GetHashCode();
		hash = hash * 23 + Y.GetHashCode();
		hash = hash * 23 + Width.GetHashCode();
		return hash * 23 + Height.GetHashCode();
	}

	/// <summary>
	/// Returns the result of rotating this Rect around the specified point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly RotRect RotateAround(in Vector2 point, float radians)
	{
		return new RotRect(Location.RotateAround(in point, radians), Size, (Direction)radians);
	}

	/// <summary>
	/// Returns the result of rotating this Rect around the (0,0) origin point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly RotRect RotateAroundOrigin(float radians)
	{
		return new RotRect(Location.RotateAroundOrigin(radians), Size, (Direction)radians);
	}

	/// <summary>
	/// Returns the result of rotating this Rect around its center by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly RotRect RotateAroundCenter(float radians)
	{
		return RotateAround(Center, radians);
	}

	/// <summary>
	/// Returns the result of rotating this Rect an integer number of 90-degree rotations.
	/// The returned Rect will always have a positive Width and Height.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Rect Rotate90(int rotations)
	{
		return new Rect(Location.Rotate90(rotations), Size.Rotate90(rotations)).Regularize();
	}

	/// <summary>
	/// Returns the result of rotating this Rect an integer number of 90-degree rotations around the specified point.
	/// The returned Rect will always have a positive Width and Height.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Rect Rotate90Around(in Vector2 point, int rotations)
	{
		return new Rect(Location.Rotate90Around(in point, rotations), Size.Rotate90(rotations)).Regularize();
	}

	/// <summary>
	/// Returns whether this Rect contains the specified shape.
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
	/// Returns whether the specified point Vector2 is contained within this Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Vector2 p)
	{
		if (p.X >= Left && p.X <= Right && p.Y >= Top)
		{
			return p.Y <= Bottom;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Rect is contained within this Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Rect r)
	{
		if (r.Left >= Left && r.Right <= Right && r.Top >= Top)
		{
			return r.Bottom <= Bottom;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified RotRect is contained within this Rect.
	/// </summary>
	public readonly bool Contains(in RotRect rr)
	{
		if ((float)rr.Rotation == 0f)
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
	/// Returns whether the specified Segment is contained within this Rect.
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
	/// Returns whether the specified Circle is contained within this Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Circle circle)
	{
		if (circle.Center.X - circle.Radius >= Left && circle.Center.X + circle.Radius <= Right && circle.Center.Y - circle.Radius >= Top)
		{
			return circle.Center.Y + circle.Radius <= Bottom;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Sector is contained within this Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Sector sector)
	{
		return Contains(sector.BoundingRect);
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
		if (Width == 0f && Height == 0f)
		{
			return point == Location;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Rect intersects with the specified shape.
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
	/// Returns whether this Rect intersects with the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Rect rect)
	{
		if (!(Right <= rect.Left) && !(Left >= rect.Right) && !(Bottom <= rect.Top))
		{
			return !(Top >= rect.Bottom);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Rect intersects with the specified RotRect.
	/// </summary>
	public readonly bool IntersectsWith(in RotRect rr)
	{
		if (rr.Rotation == Direction.Zero)
		{
			return IntersectsWith(in rr.Rect);
		}
		Mathx.SinCos(rr.Rotation, out var theirSinRot, out var theirCosRot);
		Vector2 theirCenter = rr.Rect.Center.RotateAround(rr.Location, theirCosRot, theirSinRot);
		Outcode theirOutcode = GetOutcode(theirCenter);
		if (theirOutcode == 0)
		{
			return true;
		}
		Vector2 ourCenter = Center.RotateAround(rr.Location, theirCosRot, 0f - theirSinRot);
		Outcode ourOutcode = rr.Rect.GetOutcode(ourCenter);
		if (ourOutcode == 0)
		{
			return true;
		}
		rr.GetCorners(theirCosRot, theirSinRot, out var theirCorner1, out var theirCorner2, out var theirCorner3, out var theirCorner4);
		if ((theirOutcode & Outcode.Left) != 0)
		{
			float max = Mathx.Max(Mathx.Max(theirCorner1.X, theirCorner2.X), Mathx.Max(theirCorner3.X, theirCorner4.X));
			if (max <= Left)
			{
				return false;
			}
		}
		else if ((theirOutcode & Outcode.Right) != 0)
		{
			float min = Mathx.Min(Mathx.Min(theirCorner1.X, theirCorner2.X), Mathx.Min(theirCorner3.X, theirCorner4.X));
			if (min >= Right)
			{
				return false;
			}
		}
		if ((theirOutcode & Outcode.Top) != 0)
		{
			float max2 = Mathx.Max(Mathx.Max(theirCorner1.Y, theirCorner2.Y), Mathx.Max(theirCorner3.Y, theirCorner4.Y));
			if (max2 <= Top)
			{
				return false;
			}
		}
		else if ((theirOutcode & Outcode.Bottom) != 0)
		{
			float min2 = Mathx.Min(Mathx.Min(theirCorner1.Y, theirCorner2.Y), Mathx.Min(theirCorner3.Y, theirCorner4.Y));
			if (min2 >= Bottom)
			{
				return false;
			}
		}
		Vector2 ourTopLeft = TopLeftCorner - rr.Location;
		Vector2 ourTopRight = TopRightCorner - rr.Location;
		Vector2 ourBotLeft = BottomLeftCorner - rr.Location;
		Vector2 ourBotRight = BottomRightCorner - rr.Location;
		if ((ourOutcode & Outcode.Left) != 0)
		{
			Vector2 xAxis = new Vector2(theirCosRot, theirSinRot);
			float topLeftX = ourTopLeft.Dot(in xAxis);
			float topRightX = ourTopRight.Dot(in xAxis);
			float botLeftX = ourBotLeft.Dot(in xAxis);
			float botRightX = ourBotRight.Dot(in xAxis);
			if (Mathx.Max(Mathx.Max(topLeftX, topRightX), Mathx.Max(botLeftX, botRightX)) <= 0f)
			{
				return false;
			}
		}
		else if ((ourOutcode & Outcode.Right) != 0)
		{
			Vector2 xAxis2 = new Vector2(theirCosRot, theirSinRot);
			float topLeftX2 = ourTopLeft.Dot(in xAxis2);
			float topRightX2 = ourTopRight.Dot(in xAxis2);
			float botLeftX2 = ourBotLeft.Dot(in xAxis2);
			float botRightX2 = ourBotRight.Dot(in xAxis2);
			if (Mathx.Min(Mathx.Min(topLeftX2, topRightX2), Mathx.Min(botLeftX2, botRightX2)) >= rr.Width)
			{
				return false;
			}
		}
		if ((ourOutcode & Outcode.Top) != 0)
		{
			Vector2 yAxis = new Vector2(0f - theirSinRot, theirCosRot);
			float topLeftY = ourTopLeft.Dot(in yAxis);
			float topRightY = ourTopRight.Dot(in yAxis);
			float botLeftY = ourBotLeft.Dot(in yAxis);
			float botRightY = ourBotRight.Dot(in yAxis);
			if (Mathx.Max(Mathx.Max(topLeftY, topRightY), Mathx.Max(botLeftY, botRightY)) <= 0f)
			{
				return false;
			}
		}
		else if ((ourOutcode & Outcode.Bottom) != 0)
		{
			Vector2 yAxis2 = new Vector2(0f - theirSinRot, theirCosRot);
			float topLeftY2 = ourTopLeft.Dot(in yAxis2);
			float topRightY2 = ourTopRight.Dot(in yAxis2);
			float botLeftY2 = ourBotLeft.Dot(in yAxis2);
			float botRightY2 = ourBotRight.Dot(in yAxis2);
			if (Mathx.Min(Mathx.Min(topLeftY2, topRightY2), Mathx.Min(botLeftY2, botRightY2)) >= rr.Height)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether this Rect intersects with the specified Segment.
	/// </summary>
	public readonly bool IntersectsWith(in Segment segment)
	{
		Outcode outcode1 = GetOutcode(segment.Point1);
		if (outcode1 == 0)
		{
			return true;
		}
		Outcode outcode2 = GetOutcode(segment.Point2);
		if (outcode2 == 0)
		{
			return true;
		}
		if ((outcode1 & outcode2) != 0)
		{
			return false;
		}
		Outcode outcode3 = outcode1 | outcode2;
		if (outcode3 == (Outcode.Left | Outcode.Right) || outcode3 == (Outcode.Top | Outcode.Bottom))
		{
			return true;
		}
		Vector2 rightPoint;
		Vector2 leftPoint;
		if (!(segment.Point1.X < segment.Point2.X))
		{
			Vector2 point = segment.Point2;
			Vector2 point2 = segment.Point1;
			rightPoint = point2;
			leftPoint = point;
		}
		else
		{
			Vector2 point3 = segment.Point1;
			Vector2 point2 = segment.Point2;
			rightPoint = point2;
			leftPoint = point3;
		}
		if (rightPoint.Y < leftPoint.Y)
		{
			Vector2 axis = (segment.Point2 - segment.Point1).Perp();
			float topLeft = (TopLeftCorner - segment.Point1).Dot(in axis);
			float botRight = (BottomRightCorner - segment.Point1).Dot(in axis);
			if (!(Mathx.Min(topLeft, botRight) > 0f))
			{
				return !(Mathx.Max(topLeft, botRight) < 0f);
			}
			return false;
		}
		Vector2 axis2 = (segment.Point2 - segment.Point1).Perp();
		float topRight = (TopRightCorner - segment.Point1).Dot(in axis2);
		float botLeft = (BottomLeftCorner - segment.Point1).Dot(in axis2);
		if (!(Mathx.Min(topRight, botLeft) > 0f))
		{
			return !(Mathx.Max(topRight, botLeft) < 0f);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Rect intersects with the specified Ray.
	/// </summary>
	public readonly bool IntersectsWith(in Ray ray)
	{
		Outcode outcode1 = GetOutcode(ray.Point1);
		if (outcode1 == 0)
		{
			return true;
		}
		Outcode outcode2 = GetOutcode(ray.Point2, ray.Point1);
		if (outcode2 == 0)
		{
			return true;
		}
		if ((outcode1 & outcode2) != 0)
		{
			return false;
		}
		Outcode outcode3 = outcode1 | outcode2;
		if (outcode3 == (Outcode.Left | Outcode.Right) || outcode3 == (Outcode.Top | Outcode.Bottom))
		{
			return true;
		}
		Vector2 rightPoint;
		Vector2 leftPoint;
		if (!(ray.Point1.X < ray.Point2.X))
		{
			Vector2 point = ray.Point2;
			Vector2 point2 = ray.Point1;
			rightPoint = point2;
			leftPoint = point;
		}
		else
		{
			Vector2 point3 = ray.Point1;
			Vector2 point2 = ray.Point2;
			rightPoint = point2;
			leftPoint = point3;
		}
		if (rightPoint.Y < leftPoint.Y)
		{
			Vector2 axis = (ray.Point2 - ray.Point1).Perp();
			float topLeft = (TopLeftCorner - ray.Point1).Dot(in axis);
			float botRight = (BottomRightCorner - ray.Point1).Dot(in axis);
			if (!(Mathx.Min(topLeft, botRight) > 0f))
			{
				return !(Mathx.Max(topLeft, botRight) < 0f);
			}
			return false;
		}
		Vector2 axis2 = (ray.Point2 - ray.Point1).Perp();
		float topRight = (TopRightCorner - ray.Point1).Dot(in axis2);
		float botLeft = (BottomLeftCorner - ray.Point1).Dot(in axis2);
		if (!(Mathx.Min(topRight, botLeft) > 0f))
		{
			return !(Mathx.Max(topRight, botLeft) < 0f);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Rect intersects with the specified Line.
	/// </summary>
	public readonly bool IntersectsWith(in Line line)
	{
		Outcode outcode1 = GetOutcode(line.Point1, line.Point2);
		if (outcode1 == 0)
		{
			return true;
		}
		Outcode outcode2 = GetOutcode(line.Point2, line.Point1);
		if (outcode2 == 0)
		{
			return true;
		}
		if ((outcode1 & outcode2) != 0)
		{
			return false;
		}
		Outcode outcode3 = outcode1 | outcode2;
		if (outcode3 == (Outcode.Left | Outcode.Right) || outcode3 == (Outcode.Top | Outcode.Bottom))
		{
			return true;
		}
		Vector2 rightPoint;
		Vector2 leftPoint;
		if (!(line.Point1.X < line.Point2.X))
		{
			Vector2 point = line.Point2;
			Vector2 point2 = line.Point1;
			rightPoint = point2;
			leftPoint = point;
		}
		else
		{
			Vector2 point3 = line.Point1;
			Vector2 point2 = line.Point2;
			rightPoint = point2;
			leftPoint = point3;
		}
		if (rightPoint.Y < leftPoint.Y)
		{
			Vector2 axis = (line.Point2 - line.Point1).Perp();
			float topLeft = (TopLeftCorner - line.Point1).Dot(in axis);
			float botRight = (BottomRightCorner - line.Point1).Dot(in axis);
			if (!(Mathx.Min(topLeft, botRight) > 0f))
			{
				return !(Mathx.Max(topLeft, botRight) < 0f);
			}
			return false;
		}
		Vector2 axis2 = (line.Point2 - line.Point1).Perp();
		float topRight = (TopRightCorner - line.Point1).Dot(in axis2);
		float botLeft = (BottomLeftCorner - line.Point1).Dot(in axis2);
		if (!(Mathx.Min(topRight, botLeft) > 0f))
		{
			return !(Mathx.Max(topRight, botLeft) < 0f);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Rect intersects with the specified Circle.
	/// </summary>
	public readonly bool IntersectsWith(in Circle circle)
	{
		Vector2 center = circle.Center - Location;
		if (center.X < 0f)
		{
			if (center.Y < 0f)
			{
				return center.LengthSquared < circle.Radius.Squared();
			}
			if (center.Y > Height)
			{
				return center.DistanceSquaredTo(new Vector2(0f, Height)) < circle.Radius.Squared();
			}
			return 0f - center.X < circle.Radius;
		}
		if (center.X > Width)
		{
			if (center.Y < 0f)
			{
				return center.DistanceSquaredTo(new Vector2(Width, 0f)) < circle.Radius.Squared();
			}
			if (center.Y > Height)
			{
				return center.DistanceSquaredTo(new Vector2(Width, Height)) < circle.Radius.Squared();
			}
			return center.X - Width < circle.Radius;
		}
		if (center.Y < 0f)
		{
			return 0f - center.Y < circle.Radius;
		}
		if (center.Y > Height)
		{
			return center.Y - Height < circle.Radius;
		}
		return true;
	}

	/// <summary>
	/// Returns whether this Rect intersects with the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Sector sector)
	{
		return sector.IntersectsWith(this);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Vector2>.IntersectsWith(in Vector2 point)
	{
		return Contains(in point);
	}

	/// <summary>
	/// Returns the intersection between this Rect and the specified shape, or null if none was found.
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
	/// Returns the intersecting Rect between this Rect and the specified Rect, or null if none was found.
	/// </summary>
	public readonly Rect? FindIntersection(in Rect rect)
	{
		Rect r = FromEdges(Mathx.Max(Left, rect.Left), Mathx.Max(Top, rect.Top), Mathx.Min(Right, rect.Right), Mathx.Min(Bottom, rect.Bottom));
		if (r.Left >= r.Right || r.Top >= r.Bottom)
		{
			return null;
		}
		return r;
	}

	/// <summary>
	/// Returns the intersecting Rect between this Rect and the specified Rect, or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<Rect>.FindIntersection(in Rect s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting Segment between this Rect and the specified Segment, or null if none was found.
	/// </summary>
	public readonly Segment? FindIntersection(in Segment segment)
	{
		Vector2 p1 = segment.Point1;
		Vector2 p2 = segment.Point2;
		Outcode outcode1 = GetOutcode(p1);
		Outcode outcode2 = GetOutcode(p2);
		while (true)
		{
			if ((outcode1 | outcode2) == 0)
			{
				return new Segment(in p1, in p2);
			}
			if ((outcode1 & outcode2) != 0)
			{
				break;
			}
			Outcode outcodeOut = (Outcode)Mathx.Max((int)outcode1, (int)outcode2);
			Vector2 p3;
			if ((outcodeOut & Outcode.Bottom) != 0)
			{
				p3 = new Vector2(p1.X + (p2.X - p1.X) * (Bottom - p1.Y) / (p2.Y - p1.Y), Bottom);
			}
			else if ((outcodeOut & Outcode.Top) != 0)
			{
				p3 = new Vector2(p1.X + (p2.X - p1.X) * (Top - p1.Y) / (p2.Y - p1.Y), Top);
			}
			else
			{
				p3 = (((outcodeOut & Outcode.Right) == 0) ? new Vector2(Left, p1.Y + (p2.Y - p1.Y) * (Left - p1.X) / (p2.X - p1.X)) : new Vector2(Right, p1.Y + (p2.Y - p1.Y) * (Right - p1.X) / (p2.X - p1.X)));
			}
			if (outcodeOut == outcode1)
			{
				p1 = p3;
				outcode1 = GetOutcode(p3);
			}
			else
			{
				p2 = p3;
				outcode2 = GetOutcode(p3);
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the intersecting Segment between this Rect and the specified Segment, or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<Segment>.FindIntersection(in Segment s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting Segment between this Rect and the specified Ray, or null if none was found.
	/// </summary>
	public readonly Segment? FindIntersection(in Ray ray)
	{
		Vector2 p1 = ray.Point1;
		Vector2 p2 = ray.Point2;
		Outcode outcode1 = GetOutcode(p1);
		Outcode outcode2 = GetOutcode(p2, p1) | Outcode.Ray1;
		while (true)
		{
			if ((outcode1 | outcode2) == 0)
			{
				return new Segment(in p1, in p2);
			}
			if ((outcode1 & outcode2) != 0)
			{
				break;
			}
			Outcode outcodeOut = (Outcode)Mathx.Max((int)outcode1, (int)outcode2);
			Vector2 p3;
			if ((outcodeOut & Outcode.Bottom) != 0)
			{
				p3 = new Vector2(p1.X + (p2.X - p1.X) * (Bottom - p1.Y) / (p2.Y - p1.Y), Bottom);
			}
			else if ((outcodeOut & Outcode.Top) != 0)
			{
				p3 = new Vector2(p1.X + (p2.X - p1.X) * (Top - p1.Y) / (p2.Y - p1.Y), Top);
			}
			else
			{
				p3 = (((outcodeOut & Outcode.Right) == 0) ? new Vector2(Left, p1.Y + (p2.Y - p1.Y) * (Left - p1.X) / (p2.X - p1.X)) : new Vector2(Right, p1.Y + (p2.Y - p1.Y) * (Right - p1.X) / (p2.X - p1.X)));
			}
			if (outcodeOut == outcode1)
			{
				p1 = p3;
				outcode1 = GetOutcode(p3);
			}
			else
			{
				p2 = p3;
				outcode2 = GetOutcode(p3);
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the intersecting Segment between this Rect and the specified Ray, or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<Ray>.FindIntersection(in Ray s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting segment between this Rect and the specified Line, or null if none was found.
	/// </summary>
	public readonly Segment? FindIntersection(in Line line)
	{
		Vector2 p1 = line.Point1;
		Vector2 p2 = line.Point2;
		Outcode outcode1 = GetOutcode(p1, p2) | Outcode.Ray1;
		Outcode outcode2 = GetOutcode(p2, p1) | Outcode.Ray2;
		while (true)
		{
			if ((outcode1 | outcode2) == 0)
			{
				return new Segment(in p1, in p2);
			}
			if ((outcode1 & outcode2) != 0)
			{
				break;
			}
			Outcode outcodeOut = (Outcode)Mathx.Max((int)outcode1, (int)outcode2);
			Vector2 p3;
			if ((outcodeOut & Outcode.Bottom) != 0)
			{
				p3 = new Vector2(p1.X + (p2.X - p1.X) * (Bottom - p1.Y) / (p2.Y - p1.Y), Bottom);
			}
			else if ((outcodeOut & Outcode.Top) != 0)
			{
				p3 = new Vector2(p1.X + (p2.X - p1.X) * (Top - p1.Y) / (p2.Y - p1.Y), Top);
			}
			else
			{
				p3 = (((outcodeOut & Outcode.Right) == 0) ? new Vector2(Left, p1.Y + (p2.Y - p1.Y) * (Left - p1.X) / (p2.X - p1.X)) : new Vector2(Right, p1.Y + (p2.Y - p1.Y) * (Right - p1.X) / (p2.X - p1.X)));
			}
			if (outcodeOut == outcode1)
			{
				p1 = p3;
				outcode1 = GetOutcode(p3);
			}
			else
			{
				p2 = p3;
				outcode2 = GetOutcode(p3);
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the intersecting segment between this Rect and the specified Line, or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<Line>.FindIntersection(in Line s)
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
	/// Returns the distance from this Rect to the specified shape.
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
	/// Returns the distance squared from this Rect to the specified shape.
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
	/// Returns the distance from this Rect to the specified point Vector2.
	/// </summary>
	public readonly float DistanceTo(in Vector2 point)
	{
		if (point.X < Left)
		{
			if (point.Y < Top)
			{
				return point.DistanceTo(TopLeftCorner);
			}
			if (point.Y < Bottom)
			{
				return Left - point.X;
			}
			return point.DistanceTo(BottomLeftCorner);
		}
		if (point.X < Right)
		{
			if (point.Y < Top)
			{
				return Top - point.Y;
			}
			if (point.Y < Bottom)
			{
				return 0f;
			}
			return point.Y - Bottom;
		}
		if (point.Y < Top)
		{
			return point.DistanceTo(TopRightCorner);
		}
		if (point.Y < Bottom)
		{
			return point.X - Right;
		}
		return point.DistanceTo(BottomRightCorner);
	}

	/// <summary>
	/// Returns the distance squared from this Rect to the specified point Vector2.
	/// This is faster than finding the normal distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Vector2 point)
	{
		if (point.X < Left)
		{
			if (point.Y < Top)
			{
				return point.DistanceSquaredTo(TopLeftCorner);
			}
			if (point.Y < Bottom)
			{
				return (Left - point.X).Squared();
			}
			return point.DistanceSquaredTo(BottomLeftCorner);
		}
		if (point.X < Right)
		{
			if (point.Y < Top)
			{
				return (Top - point.Y).Squared();
			}
			if (point.Y < Bottom)
			{
				return 0f;
			}
			return (point.Y - Bottom) * (point.Y - Bottom);
		}
		if (point.Y < Top)
		{
			return point.DistanceSquaredTo(TopRightCorner);
		}
		if (point.Y < Bottom)
		{
			return (point.X - Right).Squared();
		}
		return point.DistanceSquaredTo(BottomRightCorner);
	}

	/// <summary>
	/// Returns the distance from this Rect to the specified Segment.
	/// </summary>
	public readonly float DistanceTo(in Segment segment)
	{
		Outcode outcode1 = GetOutcode(segment.Point1);
		if (outcode1 == 0)
		{
			return 0f;
		}
		Outcode outcode2 = GetOutcode(segment.Point2);
		if (outcode2 == 0)
		{
			return 0f;
		}
		Outcode outcode3 = outcode1 | outcode2;
		if (outcode3 == (Outcode.Left | Outcode.Right) || outcode3 == (Outcode.Top | Outcode.Bottom))
		{
			return 0f;
		}
		if (outcode1 == outcode2)
		{
			switch (outcode1)
			{
			case Outcode.Left | Outcode.Top:
				return segment.DistanceTo(TopLeftCorner);
			case Outcode.Right | Outcode.Top:
				return segment.DistanceTo(TopRightCorner);
			case Outcode.Left | Outcode.Bottom:
				return segment.DistanceTo(BottomLeftCorner);
			case Outcode.Right | Outcode.Bottom:
				return segment.DistanceTo(BottomRightCorner);
			}
		}
		switch (outcode1 & outcode2)
		{
		case Outcode.Left:
			return segment.DistanceTo(LeftEdge);
		case Outcode.Top:
			return segment.DistanceTo(TopEdge);
		case Outcode.Right:
			return segment.DistanceTo(RightEdge);
		case Outcode.Bottom:
			return segment.DistanceTo(BottomEdge);
		default:
		{
			Vector2 rightPoint;
			Vector2 leftPoint;
			if (!(segment.Point1.X < segment.Point2.X))
			{
				Vector2 point = segment.Point2;
				Vector2 point2 = segment.Point1;
				rightPoint = point2;
				leftPoint = point;
			}
			else
			{
				Vector2 point3 = segment.Point1;
				Vector2 point2 = segment.Point2;
				rightPoint = point2;
				leftPoint = point3;
			}
			if (rightPoint.Y < leftPoint.Y)
			{
				Vector2 axis = (segment.Point2 - segment.Point1).Perp();
				float topLeft = (TopLeftCorner - segment.Point1).Dot(in axis);
				float botRight = (BottomRightCorner - segment.Point1).Dot(in axis);
				if (Mathx.Sign(topLeft) == Mathx.Sign(botRight))
				{
					return Mathx.Min(Mathx.Abs(topLeft), Mathx.Abs(botRight)) / axis.Length;
				}
				return 0f;
			}
			Vector2 axis2 = (segment.Point2 - segment.Point1).Perp();
			float topRight = (TopRightCorner - segment.Point1).Dot(in axis2);
			float botLeft = (BottomLeftCorner - segment.Point1).Dot(in axis2);
			if (Mathx.Sign(topRight) == Mathx.Sign(botLeft))
			{
				return Mathx.Min(Mathx.Abs(topRight), Mathx.Abs(botLeft)) / axis2.Length;
			}
			return 0f;
		}
		}
	}

	/// <summary>
	/// Returns the distance squared from this Rect to the specified Segment.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Segment segment)
	{
		Outcode outcode1 = GetOutcode(segment.Point1);
		if (outcode1 == 0)
		{
			return 0f;
		}
		Outcode outcode2 = GetOutcode(segment.Point2);
		if (outcode2 == 0)
		{
			return 0f;
		}
		Outcode outcode3 = outcode1 | outcode2;
		if (outcode3 == (Outcode.Left | Outcode.Right) || outcode3 == (Outcode.Top | Outcode.Bottom))
		{
			return 0f;
		}
		if (outcode1 == outcode2)
		{
			switch (outcode1)
			{
			case Outcode.Left | Outcode.Top:
				return segment.DistanceSquaredTo(TopLeftCorner);
			case Outcode.Right | Outcode.Top:
				return segment.DistanceSquaredTo(TopRightCorner);
			case Outcode.Left | Outcode.Bottom:
				return segment.DistanceSquaredTo(BottomLeftCorner);
			case Outcode.Right | Outcode.Bottom:
				return segment.DistanceSquaredTo(BottomRightCorner);
			}
		}
		switch (outcode1 & outcode2)
		{
		case Outcode.Left:
			return segment.DistanceSquaredTo(LeftEdge);
		case Outcode.Top:
			return segment.DistanceSquaredTo(TopEdge);
		case Outcode.Right:
			return segment.DistanceSquaredTo(RightEdge);
		case Outcode.Bottom:
			return segment.DistanceSquaredTo(BottomEdge);
		default:
		{
			Vector2 rightPoint;
			Vector2 leftPoint;
			if (!(segment.Point1.X < segment.Point2.X))
			{
				Vector2 point = segment.Point2;
				Vector2 point2 = segment.Point1;
				rightPoint = point2;
				leftPoint = point;
			}
			else
			{
				Vector2 point3 = segment.Point1;
				Vector2 point2 = segment.Point2;
				rightPoint = point2;
				leftPoint = point3;
			}
			if (rightPoint.Y < leftPoint.Y)
			{
				Vector2 axis = (segment.Point2 - segment.Point1).Perp();
				float topLeft = (TopLeftCorner - segment.Point1).Dot(in axis);
				float botRight = (BottomRightCorner - segment.Point1).Dot(in axis);
				if (Mathx.Sign(topLeft) == Mathx.Sign(botRight))
				{
					return Mathx.Min(Mathx.Abs(topLeft), Mathx.Abs(botRight)).Squared() / axis.LengthSquared;
				}
				return 0f;
			}
			Vector2 axis2 = (segment.Point2 - segment.Point1).Perp().Normalize();
			float topRight = (TopRightCorner - segment.Point1).Dot(in axis2);
			float botLeft = (BottomLeftCorner - segment.Point1).Dot(in axis2);
			if (Mathx.Sign(topRight) == Mathx.Sign(botLeft))
			{
				return Mathx.Min(Mathx.Abs(topRight), Mathx.Abs(botLeft)).Squared() / axis2.LengthSquared;
			}
			return 0f;
		}
		}
	}

	/// <summary>
	/// Returns the distance from this Rect to the specified Ray.
	/// </summary>
	public readonly float DistanceTo(in Ray ray)
	{
		Outcode outcode1 = GetOutcode(ray.Point1);
		if (outcode1 == 0)
		{
			return 0f;
		}
		Outcode outcode2 = GetOutcode(ray.Point2, ray.Point1);
		if (outcode2 == 0)
		{
			return 0f;
		}
		Outcode outcode3 = outcode1 | outcode2;
		if (outcode3 == (Outcode.Left | Outcode.Right) || outcode3 == (Outcode.Top | Outcode.Bottom))
		{
			return 0f;
		}
		if (outcode1 == outcode2)
		{
			switch (outcode1)
			{
			case Outcode.Left | Outcode.Top:
				return ray.Point1.DistanceTo(TopLeftCorner);
			case Outcode.Right | Outcode.Top:
				return ray.Point1.DistanceTo(TopRightCorner);
			case Outcode.Left | Outcode.Bottom:
				return ray.Point1.DistanceTo(BottomLeftCorner);
			case Outcode.Right | Outcode.Bottom:
				return ray.Point1.DistanceTo(BottomRightCorner);
			}
		}
		switch (outcode1 & outcode2)
		{
		case Outcode.Left:
			return ray.DistanceTo(LeftEdge);
		case Outcode.Top:
			return ray.DistanceTo(TopEdge);
		case Outcode.Right:
			return ray.DistanceTo(RightEdge);
		case Outcode.Bottom:
			return ray.DistanceTo(BottomEdge);
		default:
		{
			Vector2 rightPoint;
			Vector2 leftPoint;
			if (!(ray.Point1.X < ray.Point2.X))
			{
				Vector2 point = ray.Point2;
				Vector2 point2 = ray.Point1;
				rightPoint = point2;
				leftPoint = point;
			}
			else
			{
				Vector2 point3 = ray.Point1;
				Vector2 point2 = ray.Point2;
				rightPoint = point2;
				leftPoint = point3;
			}
			if (rightPoint.Y < leftPoint.Y)
			{
				Vector2 axis = (ray.Point2 - ray.Point1).Perp();
				float topLeft = (TopLeftCorner - ray.Point1).Dot(in axis);
				float botRight = (BottomRightCorner - ray.Point1).Dot(in axis);
				if (Mathx.Sign(topLeft) == Mathx.Sign(botRight))
				{
					return Mathx.Min(Mathx.Abs(topLeft), Mathx.Abs(botRight)) / axis.Length;
				}
				return 0f;
			}
			Vector2 axis2 = (ray.Point2 - ray.Point1).Perp();
			float topRight = (TopRightCorner - ray.Point1).Dot(in axis2);
			float botLeft = (BottomLeftCorner - ray.Point1).Dot(in axis2);
			if (Mathx.Sign(topRight) == Mathx.Sign(botLeft))
			{
				return Mathx.Min(Mathx.Abs(topRight), Mathx.Abs(botLeft)) / axis2.Length;
			}
			return 0f;
		}
		}
	}

	/// <summary>
	/// Returns the distance squared from this Rect to the specified Ray.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Ray ray)
	{
		Outcode outcode1 = GetOutcode(ray.Point1);
		if (outcode1 == 0)
		{
			return 0f;
		}
		Outcode outcode2 = GetOutcode(ray.Point2, ray.Point1);
		if (outcode2 == 0)
		{
			return 0f;
		}
		Outcode outcode3 = outcode1 | outcode2;
		if (outcode3 == (Outcode.Left | Outcode.Right) || outcode3 == (Outcode.Top | Outcode.Bottom))
		{
			return 0f;
		}
		if (outcode1 == outcode2)
		{
			switch (outcode1)
			{
			case Outcode.Left | Outcode.Top:
				return ray.Point1.DistanceSquaredTo(TopLeftCorner);
			case Outcode.Right | Outcode.Top:
				return ray.Point1.DistanceSquaredTo(TopRightCorner);
			case Outcode.Left | Outcode.Bottom:
				return ray.Point1.DistanceSquaredTo(BottomLeftCorner);
			case Outcode.Right | Outcode.Bottom:
				return ray.Point1.DistanceSquaredTo(BottomRightCorner);
			}
		}
		switch (outcode1 & outcode2)
		{
		case Outcode.Left:
			return ray.DistanceSquaredTo(LeftEdge);
		case Outcode.Top:
			return ray.DistanceSquaredTo(TopEdge);
		case Outcode.Right:
			return ray.DistanceSquaredTo(RightEdge);
		case Outcode.Bottom:
			return ray.DistanceSquaredTo(BottomEdge);
		default:
		{
			Vector2 rightPoint;
			Vector2 leftPoint;
			if (!(ray.Point1.X < ray.Point2.X))
			{
				Vector2 point = ray.Point2;
				Vector2 point2 = ray.Point1;
				rightPoint = point2;
				leftPoint = point;
			}
			else
			{
				Vector2 point3 = ray.Point1;
				Vector2 point2 = ray.Point2;
				rightPoint = point2;
				leftPoint = point3;
			}
			if (rightPoint.Y < leftPoint.Y)
			{
				Vector2 axis = (ray.Point2 - ray.Point1).Perp();
				float topLeft = (TopLeftCorner - ray.Point1).Dot(in axis);
				float botRight = (BottomRightCorner - ray.Point1).Dot(in axis);
				if (Mathx.Sign(topLeft) == Mathx.Sign(botRight))
				{
					return Mathx.Min(Mathx.Abs(topLeft), Mathx.Abs(botRight)).Squared() / axis.LengthSquared;
				}
				return 0f;
			}
			Vector2 axis2 = (ray.Point2 - ray.Point1).Perp().Normalize();
			float topRight = (TopRightCorner - ray.Point1).Dot(in axis2);
			float botLeft = (BottomLeftCorner - ray.Point1).Dot(in axis2);
			if (Mathx.Sign(topRight) == Mathx.Sign(botLeft))
			{
				return Mathx.Min(Mathx.Abs(topRight), Mathx.Abs(botLeft)).Squared() / axis2.LengthSquared;
			}
			return 0f;
		}
		}
	}

	/// <summary>
	/// Returns the distance from this Rect to the specified Line.
	/// </summary>
	public readonly float DistanceTo(in Line line)
	{
		Outcode outcode1 = GetOutcode(line.Point1, line.Point2);
		if (outcode1 == 0)
		{
			return 0f;
		}
		Outcode outcode2 = GetOutcode(line.Point2, line.Point1);
		if (outcode2 == 0)
		{
			return 0f;
		}
		Outcode outcode3 = outcode1 | outcode2;
		if (outcode3 == (Outcode.Left | Outcode.Right) || outcode3 == (Outcode.Top | Outcode.Bottom))
		{
			return 0f;
		}
		switch (outcode1 & outcode2)
		{
		case Outcode.Left:
			return Left - line.Point1.X;
		case Outcode.Top:
			return Top - line.Point1.Y;
		case Outcode.Right:
			return line.Point1.X - Right;
		case Outcode.Bottom:
			return line.Point1.Y - Bottom;
		default:
		{
			Vector2 rightPoint;
			Vector2 leftPoint;
			if (!(line.Point1.X < line.Point2.X))
			{
				Vector2 point = line.Point2;
				Vector2 point2 = line.Point1;
				rightPoint = point2;
				leftPoint = point;
			}
			else
			{
				Vector2 point3 = line.Point1;
				Vector2 point2 = line.Point2;
				rightPoint = point2;
				leftPoint = point3;
			}
			if (rightPoint.Y < leftPoint.Y)
			{
				Vector2 axis = (line.Point2 - line.Point1).Perp();
				float topLeft = (TopLeftCorner - line.Point1).Dot(in axis);
				float botRight = (BottomRightCorner - line.Point1).Dot(in axis);
				if (Mathx.Sign(topLeft) == Mathx.Sign(botRight))
				{
					return Mathx.Min(Mathx.Abs(topLeft), Mathx.Abs(botRight)) / axis.Length;
				}
				return 0f;
			}
			Vector2 axis2 = (line.Point2 - line.Point1).Perp();
			float topRight = (TopRightCorner - line.Point1).Dot(in axis2);
			float botLeft = (BottomLeftCorner - line.Point1).Dot(in axis2);
			if (Mathx.Sign(topRight) == Mathx.Sign(botLeft))
			{
				return Mathx.Min(Mathx.Abs(topRight), Mathx.Abs(botLeft)) / axis2.Length;
			}
			return 0f;
		}
		}
	}

	/// <summary>
	/// Returns the distance squared from this Rect to the specified Line.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Line line)
	{
		Outcode outcode1 = GetOutcode(line.Point1, line.Point2);
		if (outcode1 == 0)
		{
			return 0f;
		}
		Outcode outcode2 = GetOutcode(line.Point2, line.Point1);
		if (outcode2 == 0)
		{
			return 0f;
		}
		Outcode outcode3 = outcode1 | outcode2;
		if (outcode3 == (Outcode.Left | Outcode.Right) || outcode3 == (Outcode.Top | Outcode.Bottom))
		{
			return 0f;
		}
		switch (outcode1 & outcode2)
		{
		case Outcode.Left:
			return (Left - line.Point1.X).Squared();
		case Outcode.Top:
			return (Top - line.Point1.Y).Squared();
		case Outcode.Right:
			return (line.Point1.X - Right).Squared();
		case Outcode.Bottom:
			return (line.Point1.Y - Bottom).Squared();
		default:
		{
			Vector2 rightPoint;
			Vector2 leftPoint;
			if (!(line.Point1.X < line.Point2.X))
			{
				Vector2 point = line.Point2;
				Vector2 point2 = line.Point1;
				rightPoint = point2;
				leftPoint = point;
			}
			else
			{
				Vector2 point3 = line.Point1;
				Vector2 point2 = line.Point2;
				rightPoint = point2;
				leftPoint = point3;
			}
			if (rightPoint.Y < leftPoint.Y)
			{
				Vector2 axis = (line.Point2 - line.Point1).Perp();
				float topLeft = (TopLeftCorner - line.Point1).Dot(in axis);
				float botRight = (BottomRightCorner - line.Point1).Dot(in axis);
				if (Mathx.Sign(topLeft) == Mathx.Sign(botRight))
				{
					return Mathx.Min(Mathx.Abs(topLeft), Mathx.Abs(botRight)).Squared() / axis.LengthSquared;
				}
				return 0f;
			}
			Vector2 axis2 = (line.Point2 - line.Point1).Perp().Normalize();
			float topRight = (TopRightCorner - line.Point1).Dot(in axis2);
			float botLeft = (BottomLeftCorner - line.Point1).Dot(in axis2);
			if (Mathx.Sign(topRight) == Mathx.Sign(botLeft))
			{
				return Mathx.Min(Mathx.Abs(topRight), Mathx.Abs(botLeft)).Squared() / axis2.LengthSquared;
			}
			return 0f;
		}
		}
	}

	/// <summary>
	/// Returns the distance from this Rect to the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Circle circle)
	{
		return Mathx.Max(DistanceTo(in circle.Center) - circle.Radius, 0f);
	}

	/// <summary>
	/// Returns the distance squared from this Rect to the specified Circle.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Circle circle)
	{
		return DistanceTo(in circle).Squared();
	}

	/// <summary>
	/// Returns the distance from this Rect to the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Sector sector)
	{
		return sector.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this Rect to the specified Sector.
	/// This may be either faster or slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Sector sector)
	{
		return sector.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this Rect to the specified Rect.
	/// </summary>
	public readonly float DistanceTo(in Rect rect)
	{
		if (rect.Right < Left)
		{
			if (rect.Bottom < Top)
			{
				return rect.BottomRightCorner.DistanceTo(TopLeftCorner);
			}
			if (rect.Top < Bottom || rect.Bottom < Bottom)
			{
				return Left - rect.Right;
			}
			return rect.TopRightCorner.DistanceTo(BottomLeftCorner);
		}
		if (rect.Left < Right || rect.Right < Right)
		{
			if (rect.Bottom < Top)
			{
				return Top - rect.Bottom;
			}
			if (rect.Top < Bottom || rect.Bottom < Bottom)
			{
				return 0f;
			}
			return rect.Top - Bottom;
		}
		if (rect.Bottom < Top)
		{
			return rect.BottomLeftCorner.DistanceTo(TopRightCorner);
		}
		if (rect.Top < Bottom || rect.Bottom < Bottom)
		{
			return rect.Left - Right;
		}
		return rect.TopLeftCorner.DistanceTo(BottomRightCorner);
	}

	/// <summary>
	/// Returns the distance squared from this Rect to the specified Rect.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Rect rect)
	{
		if (rect.Right < Left)
		{
			if (rect.Bottom < Top)
			{
				return rect.BottomRightCorner.DistanceSquaredTo(TopLeftCorner);
			}
			if (rect.Top < Bottom || rect.Bottom < Bottom)
			{
				return (Left - rect.Right).Squared();
			}
			return rect.TopRightCorner.DistanceSquaredTo(BottomLeftCorner);
		}
		if (rect.Left < Right || rect.Right < Right)
		{
			if (rect.Bottom < Top)
			{
				return (Top - rect.Bottom) * (Top - rect.Bottom);
			}
			if (rect.Top < Bottom || rect.Bottom < Bottom)
			{
				return 0f;
			}
			return (rect.Top - Bottom).Squared();
		}
		if (rect.Bottom < Top)
		{
			return rect.BottomLeftCorner.DistanceSquaredTo(TopRightCorner);
		}
		if (rect.Top < Bottom || rect.Bottom < Bottom)
		{
			return (rect.Left - Right).Squared();
		}
		return rect.TopLeftCorner.DistanceSquaredTo(BottomRightCorner);
	}

	/// <summary>
	/// Returns the distance from this RotRect to the specified RotRect.
	/// </summary>
	public readonly float DistanceTo(in RotRect rr)
	{
		if (rr.Rotation == Direction.Zero)
		{
			return DistanceTo(in rr.Rect);
		}
		Mathx.SinCos(rr.Rotation, out var theirSinRot, out var theirCosRot);
		Vector2 theirLoc = rr.Location;
		Vector2 theirCenter = rr.Rect.Center.RotateAround(in theirLoc, theirCosRot, theirSinRot);
		Outcode theirOutcode = GetOutcode(theirCenter);
		if (theirOutcode == 0)
		{
			return 0f;
		}
		float dist = float.PositiveInfinity;
		if ((theirOutcode & Outcode.Left) != 0)
		{
			dist = Mathx.Min(dist, rr.Rect.DistanceTo(LeftEdge.RotateAround(in theirLoc, theirCosRot, 0f - theirSinRot)));
		}
		else if ((theirOutcode & Outcode.Right) != 0)
		{
			dist = Mathx.Min(dist, rr.Rect.DistanceTo(RightEdge.RotateAround(in theirLoc, theirCosRot, 0f - theirSinRot)));
		}
		if ((theirOutcode & Outcode.Top) != 0)
		{
			dist = Mathx.Min(dist, rr.Rect.DistanceTo(TopEdge.RotateAround(in theirLoc, theirCosRot, 0f - theirSinRot)));
		}
		else if ((theirOutcode & Outcode.Bottom) != 0)
		{
			dist = Mathx.Min(dist, rr.Rect.DistanceTo(BottomEdge.RotateAround(in theirLoc, theirCosRot, 0f - theirSinRot)));
		}
		return dist;
	}

	/// <summary>
	/// Returns the distance squared from this RotRect to the specified RotRect.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in RotRect rr)
	{
		if (rr.Rotation == Direction.Zero)
		{
			return DistanceSquaredTo(in rr.Rect);
		}
		Mathx.SinCos(rr.Rotation, out var theirSinRot, out var theirCosRot);
		Vector2 theirLoc = rr.Location;
		Vector2 theirCenter = rr.Rect.Center.RotateAround(in theirLoc, theirCosRot, theirSinRot);
		Outcode theirOutcode = GetOutcode(theirCenter);
		if (theirOutcode == 0)
		{
			return 0f;
		}
		float dist = float.PositiveInfinity;
		if ((theirOutcode & Outcode.Left) != 0)
		{
			dist = Mathx.Min(dist, rr.Rect.DistanceSquaredTo(LeftEdge.RotateAround(in theirLoc, theirCosRot, 0f - theirSinRot)));
		}
		else if ((theirOutcode & Outcode.Right) != 0)
		{
			dist = Mathx.Min(dist, rr.Rect.DistanceSquaredTo(RightEdge.RotateAround(in theirLoc, theirCosRot, 0f - theirSinRot)));
		}
		if ((theirOutcode & Outcode.Top) != 0)
		{
			dist = Mathx.Min(dist, rr.Rect.DistanceSquaredTo(TopEdge.RotateAround(in theirLoc, theirCosRot, 0f - theirSinRot)));
		}
		else if ((theirOutcode & Outcode.Bottom) != 0)
		{
			dist = Mathx.Min(dist, rr.Rect.DistanceSquaredTo(BottomEdge.RotateAround(in theirLoc, theirCosRot, 0f - theirSinRot)));
		}
		return dist;
	}

	/// <summary>
	/// Returns whether this Rect is entirely to the left of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsLeftOf(float x)
	{
		return Right < x;
	}

	/// <summary>
	/// Returns whether this Rect is entirely to the right of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsRightOf(float x)
	{
		return Left > x;
	}

	/// <summary>
	/// Returns whether this Rect is entirely above the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsAbove(float y)
	{
		return Bottom < y;
	}

	/// <summary>
	/// Returns whether this Rect is entirely below the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsBelow(float y)
	{
		return Top > y;
	}

	/// <summary>
	/// Returns this Rect inflated by the specified amounts in each cardinal direction.
	/// The size increase in each dimension will actually be twice the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Rect Inflate(float x, float y)
	{
		return new Rect(X - x, Y - y, Width + x * 2f, Height + y * 2f);
	}

	/// <summary>
	/// Returns this Rect inflated by the specified amounts in each cardinal direction.
	/// The size increase in each dimension will actually be twice the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Rect Inflate(in Vector2 s)
	{
		return Inflate(s.X, s.Y);
	}

	/// <summary>
	/// Returns this Rect inflated by the specified amount in each cardinal direction.
	/// The size increase in each dimension will actually be twice the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Rect Inflate(float amount)
	{
		return Inflate(amount, amount);
	}

	/// <summary>
	/// Returns a version of this Rect whose width and height are both positive.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Rect Regularize()
	{
		Rect ret = this;
		if (ret.Width < 0f)
		{
			ret.X = ret.Right;
			ret.Width = 0f - ret.Width;
		}
		if (ret.Height < 0f)
		{
			ret.Y = ret.Bottom;
			ret.Height = 0f - ret.Height;
		}
		return ret;
	}

	/// <summary>
	/// Clamps the specified point Vector2 so that it is inside this Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 ClampPoint(Vector2 point)
	{
		if (point.X < Left)
		{
			point.X = Left;
		}
		else if (point.X > Right)
		{
			point.X = Right;
		}
		if (point.Y < Top)
		{
			point.Y = Top;
		}
		else if (point.Y > Bottom)
		{
			point.Y = Bottom;
		}
		return point;
	}

	/// <summary>
	/// Returns the string representation of this Rect.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{X={X}, Y={Y}, Width={Width}, Height={Height}}}";
	}

	/// <summary>
	/// Returns the string representation of this Rect using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{X={X.ToString(format)}, Y={Y.ToString(format)}, Width={Width.ToString(format)}, Height={Height.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Rect.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{X={X.ToString(provider)}, Y={Y.ToString(provider)}, Width={Width.ToString(provider)}, Height={Height.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Rect using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{X={X.ToString(format, provider)}, Y={Y.ToString(format, provider)}, Width={Width.ToString(format, provider)}, Height={Height.ToString(format, provider)}}}";
	}

	/// <summary>
	/// Writes this object to the specified ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTListNode)
		{
			s.WriteToPath(node, "0", X, WriteFlags.None, null, member);
			s.WriteToPath(node, "1", Y, WriteFlags.None, null, member);
			s.WriteToPath(node, "2", Width, WriteFlags.None, null, member);
			s.WriteToPath(node, "3", Height, WriteFlags.None, null, member);
		}
		else if (node is OTGroupNode g)
		{
			if (s.HasPath(g, "X") && s.HasPath(g, "Y") && s.HasPath(g, "Width") && s.HasPath(g, "Height"))
			{
				s.WriteToPath(g, "X", X, WriteFlags.None, null, member);
				s.WriteToPath(g, "Y", Y, WriteFlags.None, null, member);
				s.WriteToPath(g, "Width", Width, WriteFlags.None, null, member);
				s.WriteToPath(g, "Height", Height, WriteFlags.None, null, member);
			}
			else if (s.HasPath(g, "Left") && s.HasPath(g, "Right") && s.HasPath(g, "Top") && s.HasPath(g, "Bottom"))
			{
				s.WriteToPath(g, "Left", Left, WriteFlags.None, null, member);
				s.WriteToPath(g, "Right", Right, WriteFlags.None, null, member);
				s.WriteToPath(g, "Top", Top, WriteFlags.None, null, member);
				s.WriteToPath(g, "Bottom", Bottom, WriteFlags.None, null, member);
			}
			else if (s.HasPath(g, "Location") && s.HasPath(g, "Size"))
			{
				s.WriteToPath(g, "Location", Location, WriteFlags.None, null, member);
				s.WriteToPath(g, "Size", Size, WriteFlags.None, null, member);
			}
			else
			{
				s.ReflectiveWrite(g, this, null, member);
			}
		}
		else
		{
			s.ReflectiveWrite(node, this, null, member);
		}
	}

	/// <summary>
	/// Writes this object to the specified BinaryWriter.
	/// </summary>
	readonly void IBaseSerializable<BinarySerializer, BinaryWriter>.WriteTo(BinarySerializer s, BinaryWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(X);
		writer.Write(Y);
		writer.Write(Width);
		writer.Write(Height);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	readonly void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write(X);
		writer.Write(Y);
		writer.Write(Width);
		writer.Write(Height);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTGroupNode g)
		{
			if (s.TryReadFromPath<float>(g, "X", out X, ReadFlags.None, null, member) && s.TryReadFromPath<float>(g, "Y", out Y, ReadFlags.None, null, member) && s.TryReadFromPath<float>(g, "Width", out Width, ReadFlags.None, null, member) && s.TryReadFromPath<float>(g, "Height", out Height, ReadFlags.None, null, member))
			{
				return;
			}
			if (s.TryReadFromPath<float>(g, "Left", out var left, ReadFlags.None, null, member) && s.TryReadFromPath<float>(g, "Right", out var right, ReadFlags.None, null, member) && s.TryReadFromPath<float>(g, "Top", out var top, ReadFlags.None, null, member) && s.TryReadFromPath<float>(g, "Bottom", out var bottom, ReadFlags.None, null, member))
			{
				X = (Y = (Width = (Height = 0f)));
				Left = left;
				Right = right;
				Top = top;
				Bottom = bottom;
				return;
			}
			if (!s.TryReadFromPath<Vector2>(g, "Location", out var loc, ReadFlags.None, null, member) || !s.TryReadFromPath<Vector2>(g, "Size", out var size, ReadFlags.None, null, member))
			{
				throw new DeserializeException("Unable to deserialize Rect from node at path " + source.PathAndPosWithFile + ".");
			}
			X = (Y = (Width = (Height = 0f)));
			Location = loc;
			Size = size;
		}
		else
		{
			if (!(source is OTListNode l))
			{
				throw new DeserializeException("Unable to read a Rect from node at path " + source.PathAndPosWithFile + ".");
			}
			X = s.ReadFromPath<float>(l, "0", ReadFlags.None, null, member);
			Y = s.ReadFromPath<float>(l, "1", ReadFlags.None, null, member);
			Width = s.ReadFromPath<float>(l, "2", ReadFlags.None, null, member);
			Height = s.ReadFromPath<float>(l, "3", ReadFlags.None, null, member);
		}
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		X = source.ReadSingle();
		Y = source.ReadSingle();
		Width = source.ReadSingle();
		Height = source.ReadSingle();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		X = reader.ReadSingle();
		Y = reader.ReadSingle();
		Width = reader.ReadSingle();
		Height = reader.ReadSingle();
	}

	readonly IShape IShapeMethods<Circle>.FindIntersection(in Circle s)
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
	/// Creates a new Rect of the specified size centered on the specified point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Rect CenteredOn(in Vector2 point, in Vector2 size)
	{
		return new Rect(point.X - size.X / 2f, point.Y - size.Y / 2f, size.X, size.Y);
	}

	/// <summary>
	/// Creates a new Rect from the specified left, top, right, and bottom edges.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Rect FromEdges(float left, float top, float right, float bottom)
	{
		return new Rect(left, top, right - left, bottom - top);
	}

	/// <summary>
	/// Creates the smallest possible Rect that bounds the specified points.
	/// </summary>
	public static Rect BoundPoints(in Vector2 p1, in Vector2 p2)
	{
		float left = Mathx.Min(p1.X, p2.X);
		float right = Mathx.Max(p1.X, p2.X);
		float top = Mathx.Min(p1.Y, p2.Y);
		float bottom = Mathx.Max(p1.Y, p2.Y);
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Creates the smallest possible Rect that bounds the specified points.
	/// </summary>
	public static Rect BoundPoints(in Vector2 p1, in Vector2 p2, in Vector2 p3)
	{
		float left = Mathx.Min(Mathx.Min(p1.X, p2.X), p3.X);
		float right = Mathx.Max(Mathx.Max(p1.X, p2.X), p3.X);
		float top = Mathx.Min(Mathx.Min(p1.Y, p2.Y), p3.Y);
		float bottom = Mathx.Max(Mathx.Max(p1.Y, p2.Y), p3.Y);
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Creates the smallest possible Rect that bounds the specified points.
	/// </summary>
	public static Rect BoundPoints(in Vector2 p1, in Vector2 p2, in Vector2 p3, in Vector2 p4)
	{
		float left = Mathx.Min(Mathx.Min(p1.X, p2.X), Mathx.Min(p3.X, p4.X));
		float right = Mathx.Max(Mathx.Max(p1.X, p2.X), Mathx.Max(p3.X, p4.X));
		float top = Mathx.Min(Mathx.Min(p1.Y, p2.Y), Mathx.Min(p3.Y, p4.Y));
		float bottom = Mathx.Max(Mathx.Max(p1.Y, p2.Y), Mathx.Max(p3.Y, p4.Y));
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Creates the smallest possible Rect that bounds the specified points.
	/// </summary>
	/// <returns>Null if no points were passed.</returns>
	public static Rect BoundPoints(in Vector2 p1, in Vector2 p2, in Vector2 p3, in Vector2 p4, params IEnumerable<Vector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		return BoundRects(BoundPoints(in p1, in p2, in p3, in p4), BoundPoints(points));
	}

	/// <summary>
	/// Creates the smallest possible Rect that bounds the specified point Vectors.
	/// </summary>
	/// <returns>Null if no points were passed.</returns>
	public static Rect BoundPoints(IEnumerable<Vector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		float left = float.MaxValue;
		float right = float.MinValue;
		float top = float.MaxValue;
		float bottom = float.MinValue;
		foreach (Vector2 p in points)
		{
			left = Mathx.Min(p.X, left);
			right = Mathx.Max(p.X, right);
			top = Mathx.Min(p.Y, top);
			bottom = Mathx.Max(p.Y, bottom);
		}
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Returns the smallest possible Rect that bounds the specified Rects.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Rect BoundRects(in Rect r1, in Rect r2)
	{
		return FromEdges(Mathx.Min(r1.Left, r2.Left), Mathx.Min(r1.Top, r2.Top), Mathx.Max(r1.Right, r2.Right), Mathx.Max(r1.Bottom, r2.Bottom));
	}

	/// <summary>
	/// Returns the smallest possible Rect that bounds the specified Rects.
	/// </summary>
	/// <returns>Null if no Rects were specified.</returns>
	public static Rect BoundRects(in Rect r1, in Rect r2, params IEnumerable<Rect> rects)
	{
		return BoundRects(BoundRects(in r1, in r2), BoundRects(rects));
	}

	/// <summary>
	/// Returns the smallest possible Rect that bounds the specified Rects.
	/// </summary>
	/// <returns>Null if no Rects were specified.</returns>
	public static Rect BoundRects(IEnumerable<Rect> rects)
	{
		if (rects == null)
		{
			throw new ArgumentNullException("rects");
		}
		float left = float.MaxValue;
		float right = float.MinValue;
		float top = float.MaxValue;
		float bottom = float.MinValue;
		foreach (Rect r in rects)
		{
			left = Mathx.Min(r.Left, left);
			right = Mathx.Max(r.Right, right);
			top = Mathx.Min(r.Top, top);
			bottom = Mathx.Max(r.Bottom, bottom);
		}
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Returns the smallest possible Rect that bounds the specified RotRects.
	/// </summary>
	public static Rect BoundRotRects(in RotRect r1, in RotRect r2)
	{
		r1.GetCorners(out var c1a, out var c1b, out var c1c, out var c1d);
		r2.GetCorners(out var c2a, out var c2b, out var c2c, out var c2d);
		return FromEdges(Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(c1a.X, c1b.X), Mathx.Min(c1c.X, c1d.X)), Mathx.Min(c2a.X, c2b.X)), Mathx.Min(c2c.X, c2d.X)), Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(c1a.Y, c1b.Y), Mathx.Min(c1c.Y, c1d.Y)), Mathx.Min(c2a.Y, c2b.Y)), Mathx.Min(c2c.Y, c2d.Y)), Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(c1a.X, c1b.X), Mathx.Max(c1c.X, c1d.X)), Mathx.Max(c2a.X, c2b.X)), Mathx.Max(c2c.X, c2d.X)), Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(c1a.Y, c1b.Y), Mathx.Max(c1c.Y, c1d.Y)), Mathx.Max(c2a.Y, c2b.Y)), Mathx.Max(c2c.Y, c2d.Y)));
	}

	/// <summary>
	/// Returns the smallest possible Rect that bounds the specified RotRects.
	/// </summary>
	public static Rect BoundRotRects(in RotRect r1, in RotRect r2, params IEnumerable<RotRect> rects)
	{
		return BoundRects(BoundRotRects(in r1, in r2), BoundRotRects(rects));
	}

	/// <summary>
	/// Returns the smallest possible Rect that bounds the specified RotRects.
	/// </summary>
	/// <returns>Null if no RotRects were specified.</returns>
	public static Rect BoundRotRects(IEnumerable<RotRect> rects)
	{
		if (rects == null)
		{
			throw new ArgumentNullException("rects");
		}
		float left = float.MaxValue;
		float right = float.MinValue;
		float top = float.MaxValue;
		float bottom = float.MinValue;
		foreach (RotRect rect in rects)
		{
			rect.GetCorners(out var ca, out var cb, out var cc, out var cd);
			left = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(ca.X, cb.X), cc.X), cd.X), left);
			right = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(ca.X, cb.X), cc.X), cd.X), right);
			top = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(ca.Y, cb.Y), cc.Y), cd.Y), top);
			bottom = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(ca.Y, cb.Y), cc.Y), cd.Y), bottom);
		}
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Returns the smallest possible Rect that bounds the specified Circles.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Rect BoundCircles(in Circle c1, in Circle c2)
	{
		return FromEdges(Mathx.Min(c1.Center.X - c1.Radius, c2.Center.X - c2.Radius), Mathx.Min(c1.Center.Y - c1.Radius, c2.Center.Y - c2.Radius), Mathx.Max(c1.Center.X + c1.Radius, c2.Center.X + c2.Radius), Mathx.Max(c1.Center.Y + c1.Radius, c2.Center.Y + c2.Radius));
	}

	/// <summary>
	/// Returns the smallest possible Rect that bounds the specified Circles.
	/// </summary>
	public static Rect BoundCircles(in Circle c1, in Circle c2, params IEnumerable<Circle> circles)
	{
		return BoundRects(BoundCircles(in c1, in c2), BoundCircles(circles));
	}

	/// <summary>
	/// Returns the smallest possible Rect that bounds the specified Circles.
	/// </summary>
	/// <returns>Null if no Circles were specified.</returns>
	public static Rect BoundCircles(IEnumerable<Circle> circles)
	{
		if (circles == null)
		{
			throw new ArgumentNullException("circles");
		}
		float left = float.MaxValue;
		float right = float.MinValue;
		float top = float.MaxValue;
		float bottom = float.MinValue;
		foreach (Circle c in circles)
		{
			left = Mathx.Min(c.Center.X - c.Radius, left);
			right = Mathx.Max(c.Center.X + c.Radius, right);
			top = Mathx.Min(c.Center.Y - c.Radius, top);
			bottom = Mathx.Max(c.Center.Y + c.Radius, bottom);
		}
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Rect Lerp(in Rect from, in Rect to, float t)
	{
		t = Mathx.Min(Mathx.Max(t, 0f), 1f);
		return new Rect(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t, from.Width + (to.Width - from.Width) * t, from.Height + (to.Height - from.Height) * t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Rect EaseIn(in Rect from, in Rect to, float t)
	{
		return new Rect(Mathx.EaseIn(from.X, to.X, t), Mathx.EaseIn(from.Y, to.Y, t), Mathx.EaseIn(from.Width, to.Width, t), Mathx.EaseIn(from.Height, to.Height, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Rect EaseOut(in Rect from, in Rect to, float t)
	{
		return new Rect(Mathx.EaseOut(from.X, to.X, t), Mathx.EaseOut(from.Y, to.Y, t), Mathx.EaseOut(from.Width, to.Width, t), Mathx.EaseOut(from.Height, to.Height, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Rect EaseInOut(in Rect from, in Rect to, float t)
	{
		return new Rect(Mathx.EaseInOut(from.X, to.X, t), Mathx.EaseInOut(from.Y, to.Y, t), Mathx.EaseInOut(from.Width, to.Width, t), Mathx.EaseInOut(from.Height, to.Height, t));
	}

	/// <summary>
	/// Returns whether the specified Rects are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Rect a, in Rect b)
	{
		if (a.X == b.X && a.Y == b.Y && a.Width == b.Width)
		{
			return a.Height == b.Height;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Rects are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Rect a, in Rect b)
	{
		if (a.X == b.X && a.Y == b.Y && a.Width == b.Width)
		{
			return a.Height != b.Height;
		}
		return true;
	}

	/// <summary>
	/// Explicitly converts a Rect to a System.Drawing.Rectangle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Rectangle(in Rect r)
	{
		return new Rectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height);
	}

	/// <summary>
	/// Implicitly converts a Rect to a System.Drawing.RectangleF.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator RectangleF(in Rect r)
	{
		return new RectangleF(r.X, r.Y, r.Width, r.Height);
	}

	/// <summary>
	/// Implicitly converts a System.Drawing.Rectangle to a Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Rect(in Rectangle r)
	{
		return new Rect(r.X, r.Y, r.Width, r.Height);
	}

	/// <summary>
	/// Implicitly converts a System.Drawing.RectangleF to a Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Rect(in RectangleF r)
	{
		return new Rect(r.X, r.Y, r.Width, r.Height);
	}

	/// <summary>
	/// Implicitly converts a Rect to an IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Rect(in IntRect r)
	{
		return new Rect(r.X, r.Y, r.Width, r.Height);
	}

	/// <summary>
	/// Explicitly converts an IntRect to a Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntRect(in Rect r)
	{
		return new IntRect((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height);
	}

	/// <summary>
	/// Implicitly converts a Rect to a FarseerPhysics.Collision.AABB.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator AABB(in Rect r)
	{
		return new AABB(r.Center, r.Width, r.Height);
	}

	/// <summary>
	/// Implicitly converts a FarseerPhysics.Collision.AABB to a Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Rect(in AABB aabb)
	{
		return new Rect((Vector2)aabb.LowerBound, (Vector2)(aabb.UpperBound - aabb.LowerBound));
	}

	/// <summary>
	/// Computes the "outcode" of the specified point for use in the Cohen-Sutherland algorithm.
	/// https://en.wikipedia.org/wiki/Cohen%E2%80%93Sutherland_algorithm
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private readonly Outcode GetOutcode(Vector2 point)
	{
		Outcode ret = (Outcode)0;
		if (point.X < Left)
		{
			ret |= Outcode.Left;
		}
		else if (point.X > Right)
		{
			ret |= Outcode.Right;
		}
		if (point.Y < Top)
		{
			ret |= Outcode.Top;
		}
		else if (point.Y > Bottom)
		{
			ret |= Outcode.Bottom;
		}
		return ret;
	}

	/// <summary>
	/// Computes the "outcode" of the specified point for use in the Cohen-Sutherland algorithm.
	/// https://en.wikipedia.org/wiki/Cohen%E2%80%93Sutherland_algorithm
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private readonly Outcode GetOutcode(Vector2 point, Vector2 from)
	{
		Outcode ret = GetOutcode(from);
		if (point.X < from.X)
		{
			ret |= Outcode.Left;
			ret &= ~Outcode.Right;
		}
		else if (point.X > from.X)
		{
			ret |= Outcode.Right;
			ret &= ~Outcode.Left;
		}
		if (point.Y < from.Y)
		{
			ret |= Outcode.Top;
			ret &= ~Outcode.Bottom;
		}
		else if (point.Y > from.Y)
		{
			ret |= Outcode.Bottom;
			ret &= ~Outcode.Top;
		}
		return ret;
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	readonly EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.Inline;
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for this object.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new object value as edited by the user.</returns>
	object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		QuickVar<bool> useLtrb = gui.GetVariable<bool>(curPath + ".useLtrb");
		ContextMenuRef contextMenu;
		bool open;
		using (gui.ContextMenu(out contextMenu, out open))
		{
			if (open)
			{
				bool wasUseLtrb = useLtrb;
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "XYWH", !wasUseLtrb) & wasUseLtrb)
				{
					useLtrb.Value = false;
				}
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "LTRB", wasUseLtrb) && !wasUseLtrb)
				{
					useLtrb.Value = true;
				}
			}
		}
		using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, EditorHelpers.ReadOnly(flags), contextMenu, EditorHelpers.ContextMenuTooltip))
		{
			if ((bool)useLtrb)
			{
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("L:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						Left = gui.SingleEditField(Left);
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("T:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						Top = gui.SingleEditField(Top);
					}
				}
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("R:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						Right = gui.SingleEditField(Right);
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("B:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						Bottom = gui.SingleEditField(Bottom);
					}
				}
			}
			else
			{
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("X:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.SingleEditField(ref X);
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("Y:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.SingleEditField(ref Y);
					}
				}
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("W:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.SingleEditField(ref Width);
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("H:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.SingleEditField(ref Height);
					}
				}
			}
		}
		return this;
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
