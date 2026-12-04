using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Developer.Editing;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;

namespace Halfling.Geometry;

/// <summary>
/// Stores the x, y, width, height, and rotation floating-point values of a rectangle in 2-dimensional space.
/// The rectangle is rotated about its (x,y) top-left point.
/// </summary>
[StructLayout(LayoutKind.Explicit)]
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct RotRect : IBounded2DShape, I2DShape, IShape, IShapeMethods<IShape>, IShapeMethods<I2DShape>, IShapeMethods<Circle>, IShapeMethods<Line>, IShapeMethods<Ray>, IShapeMethods<Rect>, IShapeMethods<RotRect>, IShapeMethods<Sector>, IShapeMethods<Segment>, IShapeMethods<Vector2>, IShapeCardinalMethods, IBounded2D, IShapeMethods<IBounded2DShape>, IEquatable<RotRect>, IEquatable<Rect>, IComparable, IComparable<RotRect>, IEditable, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
	public static readonly RotRect Zero;

	[FieldOffset(0)]
	[Serialize(InheritMember = true)]
	[PortableHash]
	public float X;

	[FieldOffset(4)]
	[Serialize(InheritMember = true)]
	[PortableHash]
	public float Y;

	[FieldOffset(8)]
	[Serialize(InheritMember = true)]
	[PortableHash]
	public float Width;

	[FieldOffset(12)]
	[Serialize(InheritMember = true)]
	[PortableHash]
	public float Height;

	/// <summary>
	/// The rectangle before rotation is applied around its top-left point.
	/// </summary>
	[FieldOffset(0)]
	public Rect Rect;

	/// <summary>
	/// The rotation of the rectangle around its top-left point.
	/// </summary>
	[FieldOffset(16)]
	[Serialize(InheritMember = true)]
	[PortableHash]
	public Direction Rotation;

	/// <summary>
	/// Gets or sets the position of the left edge before rotation is applied.
	/// The position of the other edges post-rotation will remain unaffected.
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
			if (!value.Equals(X))
			{
				Width = Right - value;
				if (Rotation == Direction.Zero)
				{
					X = value;
				}
				else
				{
					Location += new Vector2(value - X, 0f).RotateAroundOrigin(Rotation);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the position of the right edge before rotation is applied.
	/// The position of the other edges post-rotation will remain unaffected.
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
	/// Gets or sets the position of the top edge before rotation is applied.
	/// The position of the other edges post-rotation will remain unaffected.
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
			if (!value.Equals(Y))
			{
				Height = Bottom - value;
				if (Rotation == Direction.Zero)
				{
					Y = value;
				}
				else
				{
					Location += new Vector2(0f, value - Y).RotateAroundOrigin(Rotation);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the position of the bottom edge before rotation is applied.
	/// The position of the other edges post-rotation will remain unaffected.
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
	/// Gets or sets the upper-left location of this RotRect before rotation is applied.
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
	/// Gets or sets the size of this RotRect before rotation is applied.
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
	/// Gets or sets the center of this RotRect after rotation is applied.
	/// The Width and Height will remain unaffected.
	/// </summary>
	public Vector2 Center
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return Rect.Center.RotateAround(Location, Rotation);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Location = value - (Size / 2f).RotateAroundOrigin(Rotation);
		}
	}

	/// <summary>
	/// Gets the area covered by this RotRect.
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
	/// Gets the length of the perimeter of this RotRect.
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
	/// Gets whether the width and height of this RotRect are both zero or positive.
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
	/// Gets whether this RotRect has any rotation. If false, then it may be cast to
	/// a Rect without changing the represented shape.
	/// </summary>
	public readonly bool IsRotated
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (float)Rotation != 0f;
		}
	}

	/// <summary>
	/// Gets or sets the Vector2 that represents the first corner of this RotRect.
	/// (The top-left corner when Rotation is 0.)
	/// </summary>
	public readonly Vector2 Corner1
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Location;
		}
	}

	/// <summary>
	/// Gets or sets the Vector2 that represents the second corner of this RotRect.
	/// (The top-right corner when Rotation is 0.)
	/// </summary>
	public readonly Vector2 Corner2
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector2(Right, Top).RotateAround(Location, Rotation);
		}
	}

	/// <summary>
	/// Gets or sets the Vector2 that represents the third corner of this RotRect.
	/// (The bottom-left corner when Rotation is 0.)
	/// </summary>
	public readonly Vector2 Corner3
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector2(Left, Bottom).RotateAround(Location, Rotation);
		}
	}

	/// <summary>
	/// Gets or sets the Vector2 that represents the fourth corner of this RotRect.
	/// (The bottom-right corner when Rotation is 0.)
	/// </summary>
	public readonly Vector2 Corner4
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector2(Right, Bottom).RotateAround(Location, Rotation);
		}
	}

	/// <summary>
	/// Gets or sets the Segment that represents the first edge of this RotRect.
	/// (The top edge when Rotation is 0.)
	/// </summary>
	public readonly Segment Edge1
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Segment(Corner1, Corner2);
		}
	}

	/// <summary>
	/// Gets or sets the Segment that represents the second edge of this RotRect.
	/// (The left edge when Rotation is 0.)
	/// </summary>
	public readonly Segment Edge2
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Segment(Corner3, Corner1);
		}
	}

	/// <summary>
	/// Gets or sets the Segment that represents the third edge of this RotRect.
	/// (The right edge when Rotation is 0.)
	/// </summary>
	public readonly Segment Edge3
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			GetCorners(out var _, out var corner2, out var _, out var corner4);
			return new Segment(in corner2, in corner4);
		}
	}

	/// <summary>
	/// Gets or sets the Segment that represents the fourth edge of this RotRect.
	/// (The bottom edge when Rotation is 0.)
	/// </summary>
	public readonly Segment Edge4
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			GetCorners(out var _, out var _, out var corner3, out var corner4);
			return new Segment(in corner3, in corner4);
		}
	}

	/// <summary>
	/// Gets the smallest possible Circle that contains this RotRect.
	/// </summary>
	public readonly Circle BoundingCircle
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Circle(Center, Center.DistanceTo(Location));
		}
	}

	/// <summary>
	/// Gets the smallest possible rectangle that contains this RotRect.
	/// </summary>
	public readonly Rect BoundingRect
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			GetCorners(out var corner1, out var corner2, out var corner3, out var corner4);
			return Rect.BoundPoints(in corner1, in corner2, in corner3, in corner4);
		}
	}

	/// <summary>
	/// Creates a new RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public RotRect(float x, float y, float width, float height, Direction rot)
	{
		X = x;
		Y = y;
		Width = width;
		Height = height;
		Rotation = rot;
		Unsafe.SkipInit<Rect>(out Rect);
	}

	/// <summary>
	/// Creates a new RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public RotRect(in Vector2 loc, in Vector2 size, Direction rot)
	{
		X = loc.X;
		Y = loc.Y;
		Width = size.X;
		Height = size.Y;
		Rotation = rot;
		Unsafe.SkipInit<Rect>(out Rect);
	}

	/// <summary>
	/// Creates a new RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public RotRect(in Rect rect, Direction rot)
	{
		X = rect.X;
		Y = rect.Y;
		Width = rect.Width;
		Height = rect.Height;
		Rotation = rot;
		Unsafe.SkipInit<Rect>(out Rect);
	}

	/// <summary>
	/// Returns whether this RotRect is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (!(obj is RotRect rr))
		{
			if (obj is Rect r)
			{
				return Equals(in r);
			}
			return false;
		}
		return Equals(in rr);
	}

	/// <summary>
	/// Returns whether this RotRect is equal to the specified RotRect.
	/// </summary>
	public readonly bool Equals(in RotRect rr)
	{
		if (X.Equals(rr.X) && Y.Equals(rr.Y) && Width.Equals(rr.Width) && Height.Equals(rr.Height))
		{
			return Rotation.Equals(rr.Rotation);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this RotRect is equal to the specified RotRect.
	/// </summary>
	bool IEquatable<RotRect>.Equals(RotRect other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Returns whether this RotRect is equal to the specified Rect.
	/// </summary>
	public readonly bool Equals(in Rect r)
	{
		if (Rotation.Equals(Direction.Zero) && X.Equals(r.X) && Y.Equals(r.Y) && Width.Equals(r.Width))
		{
			return Height.Equals(r.Height);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this RotRect is equal to the specified Rect.
	/// </summary>
	bool IEquatable<Rect>.Equals(Rect other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this RotRect to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((RotRect)obj);
	}

	/// <summary>
	/// Compares this RotRect to the specified RotRect.
	/// </summary>
	public readonly int CompareTo(in RotRect r)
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
		result = Height.CompareTo(r.Height);
		if (result != 0)
		{
			return result;
		}
		return Rotation.CompareTo(r.Rotation);
	}

	/// <summary>
	/// Compares this RotRect to the specified RotRect.
	/// </summary>
	int IComparable<RotRect>.CompareTo(RotRect other)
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
		hash = hash * 23 + Height.GetHashCode();
		if (Rotation != Direction.Zero)
		{
			hash = hash * 23 + Rotation.GetHashCode();
		}
		return hash;
	}

	/// <summary>
	/// Returns the result of rotating this RotRect around the specified point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly RotRect RotateAround(in Vector2 point, float radians)
	{
		return new RotRect(Location.RotateAround(in point, radians), Size, Rotation + radians);
	}

	/// <summary>
	/// Returns the result of rotating this RotRect around the (0,0) origin point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly RotRect RotateAroundOrigin(float radians)
	{
		return new RotRect(Location.RotateAroundOrigin(radians), Size, Rotation + radians);
	}

	/// <summary>
	/// Returns the result of rotating this RotRect around its center by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly RotRect RotateAroundCenter(float radians)
	{
		return RotateAround(Center, radians);
	}

	/// <summary>
	/// Returns whether this RotRect contains the specified shape.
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
	/// Returns whether the specified point Vector2 is contained within this RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Vector2 p)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.Contains(in p);
		}
		return Rect.Contains(p.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns whether the specified Rect is contained within this RotRect.
	/// </summary>
	public readonly bool Contains(in Rect r)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.Contains(in r);
		}
		Mathx.SinCos(0f - (float)Rotation, out var ourSinRot, out var ourCosRot);
		Vector2 ourLoc = Location;
		if (Rect.Contains(r.TopLeftCorner.RotateAround(in ourLoc, ourCosRot, ourSinRot)) && Rect.Contains(r.TopRightCorner.RotateAround(in ourLoc, ourCosRot, ourSinRot)) && Rect.Contains(r.BottomLeftCorner.RotateAround(in ourLoc, ourCosRot, ourSinRot)))
		{
			return Rect.Contains(r.BottomRightCorner.RotateAround(in ourLoc, ourCosRot, ourSinRot));
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified RotRect is contained within this RotRect.
	/// </summary>
	public readonly bool Contains(in RotRect rr)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.Contains(in rr);
		}
		if (rr.Rotation == Direction.Zero)
		{
			return Contains(in rr.Rect);
		}
		Mathx.SinCos(0f - (float)Rotation, out var ourSinRot, out var ourCosRot);
		Vector2 ourLoc = Location;
		Vector2 theirLoc = rr.Location;
		if (!Rect.Contains(theirLoc.RotateAround(in ourLoc, ourCosRot, ourSinRot)))
		{
			return false;
		}
		Mathx.SinCos(rr.Rotation, out var theirSinRot, out var theirCosRot);
		if (Rect.Contains(rr.Rect.TopRightCorner.RotateAround(in theirLoc, theirCosRot, theirSinRot).RotateAround(in ourLoc, ourCosRot, ourSinRot)) && Rect.Contains(rr.Rect.BottomLeftCorner.RotateAround(in theirLoc, theirCosRot, theirSinRot).RotateAround(in ourLoc, ourCosRot, ourSinRot)))
		{
			return Rect.Contains(rr.Rect.BottomRightCorner.RotateAround(in theirLoc, theirCosRot, theirSinRot).RotateAround(in ourLoc, ourCosRot, ourSinRot));
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Segment is contained within this RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Segment segment)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.Contains(in segment);
		}
		Mathx.SinCos(0f - (float)Rotation, out var ourSinRot, out var ourCosRot);
		Vector2 ourLoc = Location;
		if (Rect.Contains(segment.Point1.RotateAround(in ourLoc, ourCosRot, ourSinRot)))
		{
			return Rect.Contains(segment.Point2.RotateAround(in ourLoc, ourCosRot, ourSinRot));
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Circle is contained within this RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Circle circle)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.Contains(in circle);
		}
		return Rect.Contains(circle.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns whether the specified Sector is contained within this RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Sector sector)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.Contains(in sector);
		}
		return Rect.Contains(sector.RotateAround(Location, 0f - (float)Rotation));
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
	public readonly bool ContainedBy(in RotRect rr)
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
	/// Returns whether this RotRect intersects with the specified shape.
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
	/// Returns whether this RotRect intersects with the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Rect rect)
	{
		return rect.IntersectsWith(this);
	}

	/// <summary>
	/// Returns whether this RotRect intersects with the specified RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in RotRect rr)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.IntersectsWith(in rr);
		}
		return Rect.IntersectsWith(rr.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns whether this RotRect intersects with the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Segment segment)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.IntersectsWith(in segment);
		}
		return Rect.IntersectsWith(segment.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns whether this RotRect intersects with the specified Ray.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Ray ray)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.IntersectsWith(in ray);
		}
		return Rect.IntersectsWith(ray.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns whether this RotRect intersects with the specified Line.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Line line)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.IntersectsWith(in line);
		}
		return Rect.IntersectsWith(line.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns whether this RotRect intersects with the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Circle circle)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.IntersectsWith(in circle);
		}
		return Rect.IntersectsWith(circle.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns whether this RotRect intersects with the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in Sector sector)
	{
		if (Rotation == Direction.Zero)
		{
			return sector.IntersectsWith(in Rect);
		}
		return sector.RotateAround(Location, 0f - (float)Rotation).IntersectsWith(in Rect);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Vector2>.IntersectsWith(in Vector2 point)
	{
		return Contains(in point);
	}

	/// <summary>
	/// Returns the intersection between this RotRect and the specified shape, or null if none was found.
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
	/// Returns the intersecting Segment between this RotRect and the specified Segment, or null if none was found.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment? FindIntersection(in Segment segment)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.FindIntersection(in segment);
		}
		Mathx.SinCos(Rotation, out var sinRot, out var cosRot);
		return Rect.FindIntersection(segment.RotateAround(Location, cosRot, 0f - sinRot))?.RotateAround(Location, cosRot, sinRot);
	}

	/// <summary>
	/// Returns the intersecting Segment between this RotRect and the specified Segment, or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<Segment>.FindIntersection(in Segment s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting Segment between this RotRect and the specified Ray, or null if none was found.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment? FindIntersection(in Ray ray)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.FindIntersection(in ray);
		}
		Mathx.SinCos(Rotation, out var sinRot, out var cosRot);
		return Rect.FindIntersection(ray.RotateAround(Location, cosRot, 0f - sinRot))?.RotateAround(Location, cosRot, sinRot);
	}

	/// <summary>
	/// Returns the intersecting Segment between this RotRect and the specified Ray, or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<Ray>.FindIntersection(in Ray s)
	{
		return FindIntersection(in s);
	}

	/// <summary>
	/// Returns the intersecting Segment between this RotRect and the specified Line, or null if none was found.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Segment? FindIntersection(in Line line)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.FindIntersection(in line);
		}
		Mathx.SinCos(Rotation, out var sinRot, out var cosRot);
		return Rect.FindIntersection(line.RotateAround(Location, cosRot, 0f - sinRot))?.RotateAround(Location, cosRot, sinRot);
	}

	/// <summary>
	/// Returns the intersecting segment between this RotRect and the specified Line, or null if none was found.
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
	/// Returns the distance from this RotRect to the specified shape.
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
	/// Returns the distance squared from this RotRect to the specified shape.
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
	/// Returns the distance from this RotRect to the specified point Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Vector2 point)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceTo(in point);
		}
		return Rect.DistanceTo(point.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance squared from this RotRect to the specified point Vector2.
	/// This is faster than finding the normal distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Vector2 point)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceSquaredTo(in point);
		}
		return Rect.DistanceSquaredTo(point.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance from this RotRect to the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Segment seg)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceTo(in seg);
		}
		return Rect.DistanceTo(seg.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance squared from this RotRect to the specified Segment.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Segment seg)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceSquaredTo(in seg);
		}
		return Rect.DistanceSquaredTo(seg.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance from this RotRect to the specified Ray.
	/// </summary>
	public readonly float DistanceTo(in Ray ray)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceTo(in ray);
		}
		return Rect.DistanceTo(ray.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance squared from this RotRect to the specified Ray.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Ray ray)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceSquaredTo(in ray);
		}
		return Rect.DistanceSquaredTo(ray.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance from this RotRect to the specified Line.
	/// </summary>
	public readonly float DistanceTo(in Line line)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceTo(in line);
		}
		return Rect.DistanceTo(line.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance squared from this RotRect to the specified Line.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Line line)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceSquaredTo(in line);
		}
		return Rect.DistanceSquaredTo(line.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance from this RotRect to the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Circle circle)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceTo(in circle);
		}
		return Rect.DistanceTo(circle.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance squared from this RotRect to the specified Circle.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Circle circle)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceSquaredTo(in circle);
		}
		return Rect.DistanceSquaredTo(circle.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance from this RotRect to the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Sector sector)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceTo(in sector);
		}
		return Rect.DistanceTo(sector.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance squared from this RotRect to the specified Sector.
	/// This may be either faster or slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Sector sector)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceSquaredTo(in sector);
		}
		return Rect.DistanceSquaredTo(sector.RotateAround(Location, 0f - (float)Rotation));
	}

	/// <summary>
	/// Returns the distance from this RotRect to the specified Rect.
	/// </summary>
	public readonly float DistanceTo(in Rect rect)
	{
		return rect.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this RotRect to the specified Rect.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in Rect rect)
	{
		return rect.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this RotRect to the specified RotRect.
	/// </summary>
	public readonly float DistanceTo(in RotRect rr)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceTo(in rr);
		}
		if (CompareTo(in rr) <= 0)
		{
			return Rect.DistanceTo(rr.RotateAround(Location, 0f - (float)Rotation));
		}
		return rr.Rect.DistanceTo(RotateAround(rr.Location, 0f - (float)rr.Rotation));
	}

	/// <summary>
	/// Returns the distance squared from this RotRect to the specified RotRect.
	/// This is faster than finding the regular distance.
	/// </summary>
	public readonly float DistanceSquaredTo(in RotRect rr)
	{
		if (Rotation == Direction.Zero)
		{
			return Rect.DistanceSquaredTo(in rr);
		}
		if (CompareTo(in rr) <= 0)
		{
			return Rect.DistanceSquaredTo(rr.RotateAround(Location, 0f - (float)Rotation));
		}
		return rr.Rect.DistanceSquaredTo(RotateAround(rr.Location, 0f - (float)rr.Rotation));
	}

	/// <summary>
	/// Returns whether this RotRect is entirely to the left of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsLeftOf(float x)
	{
		GetCorners(out var corner1, out var corner2, out var corner3, out var corner4);
		if (corner1.IsLeftOf(x) && corner2.IsLeftOf(x) && corner3.IsLeftOf(x))
		{
			return corner4.IsLeftOf(x);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this RotRect is entirely to the right of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsRightOf(float x)
	{
		GetCorners(out var corner1, out var corner2, out var corner3, out var corner4);
		if (corner1.IsRightOf(x) && corner2.IsRightOf(x) && corner3.IsRightOf(x))
		{
			return corner4.IsRightOf(x);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this RotRect is entirely above the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsAbove(float y)
	{
		GetCorners(out var corner1, out var corner2, out var corner3, out var corner4);
		if (corner1.IsAbove(y) && corner2.IsAbove(y) && corner3.IsAbove(y))
		{
			return corner4.IsAbove(y);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this RotRect is entirely below the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsBelow(float y)
	{
		GetCorners(out var corner1, out var corner2, out var corner3, out var corner4);
		if (corner1.IsBelow(y) && corner2.IsBelow(y) && corner3.IsBelow(y))
		{
			return corner4.IsBelow(y);
		}
		return false;
	}

	/// <summary>
	/// Returns this RotRect inflated by the specified amounts in each cardinal direction before rotation is applied.
	/// The size increase in each dimension will actually be twice the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly RotRect Inflate(float x, float y)
	{
		RotRect ret = this;
		ret.Left -= x;
		ret.Right += x;
		ret.Top -= y;
		ret.Bottom += y;
		return ret;
	}

	/// <summary>
	/// Returns this Rect inflated by the specified amounts in each cardinal direction before rotation is applied.
	/// The size increase in each dimension will actually be twice the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly RotRect Inflate(in Vector2 s)
	{
		return Inflate(s.X, s.Y);
	}

	/// <summary>
	/// Returns this Rect inflated by the specified amount in each cardinal direction before rotation is applied.
	/// The size increase in each dimension will actually be twice the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly RotRect Inflate(float amount)
	{
		return Inflate(amount, amount);
	}

	/// <summary>
	/// Returns a version of this RotRect whose width and height are both positive.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly RotRect Regularize()
	{
		RotRect ret = this;
		if (ret.Width < 0f)
		{
			float newWidth = 0f - ret.Width;
			ret.Left = ret.Right;
			ret.Width = newWidth;
		}
		if (ret.Height < 0f)
		{
			float newHeight = 0f - ret.Height;
			ret.Top = ret.Bottom;
			ret.Height = newHeight;
		}
		return ret;
	}

	/// <summary>
	/// Clamps the specified point Vector2 so that it is inside this RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 ClampPoint(Vector2 point)
	{
		point = point.RotateAround(Location, 0f - (float)Rotation);
		point = Rect.ClampPoint(point);
		point = point.RotateAround(Location, Rotation);
		return point;
	}

	/// <summary>
	/// Gets four points representing the four corners of this RotRect.
	/// When more than one corner is needed, calling this method is faster
	/// than calling Corner1, Corner2, Corner3, and Corner4 individually.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void GetCorners(out Vector2 corner1, out Vector2 corner2, out Vector2 corner3, out Vector2 corner4)
	{
		Mathx.SinCos(Rotation, out var sinRot, out var cosRot);
		GetCorners(cosRot, sinRot, out corner1, out corner2, out corner3, out corner4);
	}

	/// <summary>
	/// Gets four points representing the four corners of this RotRect.
	/// When more than one corner is needed, calling this method is faster
	/// than calling Corner1, Corner2, Corner3, and Corner4 individually.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void GetCorners(float cosRot, float sinRot, out Vector2 corner1, out Vector2 corner2, out Vector2 corner3, out Vector2 corner4)
	{
		corner1 = Location;
		Vector2 offset = new Vector2(Right, Top) - corner1;
		corner2 = new Vector2(offset.X * cosRot - offset.Y * sinRot, offset.X * sinRot + offset.Y * cosRot) + corner1;
		Vector2 offset2 = new Vector2(Left, Bottom) - corner1;
		corner3 = new Vector2(offset2.X * cosRot - offset2.Y * sinRot, offset2.X * sinRot + offset2.Y * cosRot) + corner1;
		Vector2 offset3 = new Vector2(Right, Bottom) - corner1;
		corner4 = new Vector2(offset3.X * cosRot - offset3.Y * sinRot, offset3.X * sinRot + offset3.Y * cosRot) + corner1;
	}

	/// <summary>
	/// Gets four Segments representing the four edges of this RotRect.
	/// When more than one edge is needed, calling this method is faster
	/// than calling Edge1, Edge2, Edge3, and Edge4 individually.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void GetEdges(out Segment edge1, out Segment edge2, out Segment edge3, out Segment edge4)
	{
		GetCorners(out var corner1, out var corner2, out var corner3, out var corner4);
		edge1 = new Segment(in corner1, in corner2);
		edge2 = new Segment(in corner1, in corner3);
		edge3 = new Segment(in corner2, in corner4);
		edge4 = new Segment(in corner3, in corner4);
	}

	/// <summary>
	/// Returns the string representation of this RotRect.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{X={X}, Y={Y}, Width={Width}, Height={Height}, Rotation={Rotation}}}";
	}

	/// <summary>
	/// Returns the string representation of this RotRect using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{X={X.ToString(format)}, Y={Y.ToString(format)}, Width={Width.ToString(format)}, Height={Height.ToString(format)}, Rotation={Rotation.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this RotRect.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{X={X.ToString(provider)}, Y={Y.ToString(provider)}, Width={Width.ToString(provider)}, Height={Height.ToString(provider)}, Rotation={Rotation.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this RotRect using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{X={X.ToString(format, provider)}, Y={Y.ToString(format, provider)}, Width={Width.ToString(format, provider)}, Height={Height.ToString(format, provider)}, Rotation={Rotation.ToString(format, provider)}}}";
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
			s.WriteToPath(node, "4", Rotation, WriteFlags.None, null, member);
		}
		else
		{
			s.Write(node, Rect, WriteFlags.None, null, member);
			if (!Rotation.Equals(Direction.Zero) || s.HasPath(node, "Rotation"))
			{
				s.WriteToPath(node, "Rotation", Rotation, WriteFlags.None, null, member);
			}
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
		writer.Write(Rotation);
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
		writer.Write(Rotation);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Rect unrotedRect = s.Read<Rect>(source, ReadFlags.None, null, member);
		X = unrotedRect.X;
		Y = unrotedRect.Y;
		Width = unrotedRect.Width;
		Height = unrotedRect.Height;
		if (source is OTGroupNode && s.TryReadFromPath<Direction>(source, "Rotation", out var rot, ReadFlags.None, null, member))
		{
			Rotation = rot;
		}
		else if (source is OTListNode && s.TryReadFromPath<Direction>(source, "4", out rot, ReadFlags.None, null, member))
		{
			Rotation = rot;
		}
		else
		{
			Rotation = Direction.Zero;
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
		Rotation = new Direction(source.ReadSingle());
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
		Rotation = new Direction(reader.ReadSingle());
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
	/// Creates a new RotRect of the specified size and rotation centered on the specified point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static RotRect CenteredOn(in Vector2 point, in Vector2 size, Direction rot)
	{
		return new RotRect(point - (size / 2f).RotateAroundOrigin(rot), in size, rot);
	}

	/// <summary>
	/// Creates a new RotRect from the specified left, top, right, and bottom edges as well as a rotation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static RotRect FromEdges(float left, float top, float right, float bottom, Direction rot)
	{
		return new RotRect(left, top, right - left, bottom - top, rot);
	}

	/// <summary>
	/// Creates a new RotRect from the specified left, top, right, and bottom edges as well as a rotation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static RotRect FromEdgesAroundCenter(float left, float top, float right, float bottom, Direction rot)
	{
		Vector2 size = new Vector2(right - left, bottom - top);
		return CenteredOn(new Vector2(left, top) + size / 2f, in size, rot);
	}

	/// <summary>
	/// Creates a RotRect inflated the specified line Segment.
	/// </summary>
	/// <param name="segment">The line Segment to inflate.</param>
	/// <param name="inflateTips">The amount by which to extend from the segment's tips. The pre-rotation width of this RotRect will be equal to the length of the Segment plus twice this value.</param>
	/// <param name="inflateSides">The amount by which to extend from the Segment's sides. The pre-rotation Height of this RotRect will be equal to twice this value.</param>
	public static RotRect FromSegment(in Segment segment, float inflateTips, float inflateSides)
	{
		return new Rect(in segment.Point1, new Vector2(segment.Length, 0f)).Inflate(inflateTips, inflateSides).RotateAround(in segment.Point1, segment.Point1.DirectionTo(in segment.Point2));
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified points.
	/// </summary>
	public static RotRect BoundPoints(Direction rot, in Vector2 p1, in Vector2 p2)
	{
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		Vector2 r1 = p1.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 r2 = p2.RotateAroundOrigin(cosRot, 0f - sinRot);
		float left = Mathx.Min(r1.X, r2.X);
		float top = Mathx.Min(r1.Y, r2.Y);
		float right = Mathx.Max(r1.X, r2.X);
		float bottom = Mathx.Max(r1.Y, r2.Y);
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified points.
	/// </summary>
	public static RotRect BoundPoints(Direction rot, in Vector2 p1, in Vector2 p2, in Vector2 p3)
	{
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		Vector2 r1 = p1.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 r2 = p2.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 r3 = p3.RotateAroundOrigin(cosRot, 0f - sinRot);
		float left = Mathx.Min(Mathx.Min(r1.X, r2.X), r3.X);
		float top = Mathx.Min(Mathx.Min(r1.Y, r2.Y), r3.Y);
		float right = Mathx.Max(Mathx.Max(r1.X, r2.X), r3.X);
		float bottom = Mathx.Max(Mathx.Max(r1.Y, r2.Y), r3.Y);
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified points.
	/// </summary>
	public static RotRect BoundPoints(Direction rot, in Vector2 p1, in Vector2 p2, in Vector2 p3, in Vector2 p4)
	{
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		Vector2 r1 = p1.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 r2 = p2.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 r3 = p3.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 r4 = p4.RotateAroundOrigin(cosRot, 0f - sinRot);
		float left = Mathx.Min(Mathx.Min(r1.X, r2.X), Mathx.Min(r3.X, r4.X));
		float top = Mathx.Min(Mathx.Min(r1.Y, r2.Y), Mathx.Min(r3.Y, r4.Y));
		float right = Mathx.Max(Mathx.Max(r1.X, r2.X), Mathx.Max(r3.X, r4.X));
		float bottom = Mathx.Max(Mathx.Max(r1.Y, r2.Y), Mathx.Max(r3.Y, r4.Y));
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified points.
	/// </summary>
	public static RotRect BoundPoints(Direction rot, in Vector2 p1, in Vector2 p2, in Vector2 p3, in Vector2 p4, params IEnumerable<Vector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		Vector2 r1 = p1.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 r2 = p2.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 r3 = p3.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 r4 = p4.RotateAroundOrigin(cosRot, 0f - sinRot);
		float left = Mathx.Min(Mathx.Min(r1.X, r2.X), Mathx.Min(r3.X, r4.X));
		float top = Mathx.Min(Mathx.Min(r1.Y, r2.Y), Mathx.Min(r3.Y, r4.Y));
		float right = Mathx.Max(Mathx.Max(r1.X, r2.X), Mathx.Max(r3.X, r4.X));
		float bottom = Mathx.Max(Mathx.Max(r1.Y, r2.Y), Mathx.Max(r3.Y, r4.Y));
		foreach (Vector2 point in points)
		{
			Vector2 r5 = point.RotateAroundOrigin(cosRot, 0f - sinRot);
			left = Mathx.Min(r5.X, left);
			right = Mathx.Max(r5.X, right);
			top = Mathx.Min(r5.Y, top);
			bottom = Mathx.Max(r5.Y, bottom);
		}
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified points.
	/// </summary>
	/// <returns>Null if no points were specified.</returns>
	public static RotRect BoundPoints(Direction rot, IEnumerable<Vector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		float left = float.MaxValue;
		float right = float.MinValue;
		float top = float.MaxValue;
		float bottom = float.MinValue;
		foreach (Vector2 point in points)
		{
			Vector2 r = point.RotateAroundOrigin(cosRot, 0f - sinRot);
			left = Mathx.Min(r.X, left);
			right = Mathx.Max(r.X, right);
			top = Mathx.Min(r.Y, top);
			bottom = Mathx.Max(r.Y, bottom);
		}
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified Rects.
	/// </summary>
	public static RotRect BoundRects(Direction rot, in Rect r1, in Rect r2)
	{
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		Vector2 c1 = r1.TopLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c2 = r1.TopRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c3 = r1.BottomLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c4 = r1.BottomRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c5 = r2.TopLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c6 = r2.TopRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c7 = r2.BottomLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c8 = r2.BottomRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		float left = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(c1.X, c2.X), Mathx.Min(c3.X, c4.X)), Mathx.Min(c5.X, c6.X)), Mathx.Min(c7.X, c8.X));
		float top = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(c1.Y, c2.Y), Mathx.Min(c3.Y, c4.Y)), Mathx.Min(c5.Y, c6.Y)), Mathx.Min(c7.Y, c8.Y));
		float right = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(c1.X, c2.X), Mathx.Max(c3.X, c4.X)), Mathx.Max(c5.X, c6.X)), Mathx.Max(c7.X, c8.X));
		float bottom = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(c1.Y, c2.Y), Mathx.Max(c3.Y, c4.Y)), Mathx.Max(c5.Y, c6.Y)), Mathx.Max(c7.Y, c8.Y));
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified Rects.
	/// </summary>
	public static RotRect BoundRects(Direction rot, in Rect r1, in Rect r2, params IEnumerable<Rect> rects)
	{
		if (rects == null)
		{
			throw new ArgumentNullException("rects");
		}
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		Vector2 c1 = r1.TopLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c2 = r1.TopRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c3 = r1.BottomLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c4 = r1.BottomRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c5 = r2.TopLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c6 = r2.TopRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c7 = r2.BottomLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 c8 = r2.BottomRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
		float left = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(c1.X, c2.X), Mathx.Min(c3.X, c4.X)), Mathx.Min(c5.X, c6.X)), Mathx.Min(c7.X, c8.X));
		float top = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(c1.Y, c2.Y), Mathx.Min(c3.Y, c4.Y)), Mathx.Min(c5.Y, c6.Y)), Mathx.Min(c7.Y, c8.Y));
		float right = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(c1.X, c2.X), Mathx.Max(c3.X, c4.X)), Mathx.Max(c5.X, c6.X)), Mathx.Max(c7.X, c8.X));
		float bottom = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(c1.Y, c2.Y), Mathx.Max(c3.Y, c4.Y)), Mathx.Max(c5.Y, c6.Y)), Mathx.Max(c7.Y, c8.Y));
		foreach (Rect r3 in rects)
		{
			Vector2 ca = r3.TopLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
			Vector2 cb = r3.TopRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
			Vector2 cc = r3.BottomLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
			Vector2 cd = r3.BottomRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
			left = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(ca.X, cb.X), cc.X), cd.X), left);
			right = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(ca.X, cb.X), cc.X), cd.X), right);
			top = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(ca.Y, cb.Y), cc.Y), cd.Y), top);
			bottom = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(ca.Y, cb.Y), cc.Y), cd.Y), bottom);
		}
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified Rects.
	/// </summary>
	/// <returns>Null if no Rects were specified.</returns>
	public static RotRect BoundRects(Direction rot, IEnumerable<Rect> rects)
	{
		if (rects == null)
		{
			throw new ArgumentNullException("rects");
		}
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		float left = float.MaxValue;
		float right = float.MinValue;
		float top = float.MaxValue;
		float bottom = float.MinValue;
		foreach (Rect r in rects)
		{
			Vector2 ca = r.TopLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
			Vector2 cb = r.TopRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
			Vector2 cc = r.BottomLeftCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
			Vector2 cd = r.BottomRightCorner.RotateAroundOrigin(cosRot, 0f - sinRot);
			left = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(ca.X, cb.X), cc.X), cd.X), left);
			right = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(ca.X, cb.X), cc.X), cd.X), right);
			top = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(ca.Y, cb.Y), cc.Y), cd.Y), top);
			bottom = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(ca.Y, cb.Y), cc.Y), cd.Y), bottom);
		}
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified RotRects.
	/// </summary>
	public static RotRect BoundRotRects(Direction rot, in RotRect r1, in RotRect r2)
	{
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		r1.GetCorners(out var c1, out var c2, out var c3, out var c4);
		r2.GetCorners(out var c5, out var c6, out var c7, out var c8);
		c1 = c1.RotateAroundOrigin(cosRot, 0f - sinRot);
		c2 = c2.RotateAroundOrigin(cosRot, 0f - sinRot);
		c3 = c3.RotateAroundOrigin(cosRot, 0f - sinRot);
		c4 = c4.RotateAroundOrigin(cosRot, 0f - sinRot);
		c5 = c5.RotateAroundOrigin(cosRot, 0f - sinRot);
		c6 = c6.RotateAroundOrigin(cosRot, 0f - sinRot);
		c7 = c7.RotateAroundOrigin(cosRot, 0f - sinRot);
		c8 = c8.RotateAroundOrigin(cosRot, 0f - sinRot);
		float left = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(c1.X, c2.X), Mathx.Min(c3.X, c4.X)), Mathx.Min(c5.X, c6.X)), Mathx.Min(c7.X, c8.X));
		float top = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(c1.Y, c2.Y), Mathx.Min(c3.Y, c4.Y)), Mathx.Min(c5.Y, c6.Y)), Mathx.Min(c7.Y, c8.Y));
		float right = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(c1.X, c2.X), Mathx.Max(c3.X, c4.X)), Mathx.Max(c5.X, c6.X)), Mathx.Max(c7.X, c8.X));
		float bottom = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(c1.Y, c2.Y), Mathx.Max(c3.Y, c4.Y)), Mathx.Max(c5.Y, c6.Y)), Mathx.Max(c7.Y, c8.Y));
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified RotRects.
	/// </summary>
	public static RotRect BoundRotRects(Direction rot, in RotRect r1, in RotRect r2, params IEnumerable<RotRect> rects)
	{
		if (rects == null)
		{
			throw new ArgumentNullException("rects");
		}
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		r1.GetCorners(out var c1, out var c2, out var c3, out var c4);
		r2.GetCorners(out var c5, out var c6, out var c7, out var c8);
		c1 = c1.RotateAroundOrigin(cosRot, 0f - sinRot);
		c2 = c2.RotateAroundOrigin(cosRot, 0f - sinRot);
		c3 = c3.RotateAroundOrigin(cosRot, 0f - sinRot);
		c4 = c4.RotateAroundOrigin(cosRot, 0f - sinRot);
		c5 = c5.RotateAroundOrigin(cosRot, 0f - sinRot);
		c6 = c6.RotateAroundOrigin(cosRot, 0f - sinRot);
		c7 = c7.RotateAroundOrigin(cosRot, 0f - sinRot);
		c8 = c8.RotateAroundOrigin(cosRot, 0f - sinRot);
		float left = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(c1.X, c2.X), Mathx.Min(c3.X, c4.X)), Mathx.Min(c5.X, c6.X)), Mathx.Min(c7.X, c8.X));
		float top = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(c1.Y, c2.Y), Mathx.Min(c3.Y, c4.Y)), Mathx.Min(c5.Y, c6.Y)), Mathx.Min(c7.Y, c8.Y));
		float right = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(c1.X, c2.X), Mathx.Max(c3.X, c4.X)), Mathx.Max(c5.X, c6.X)), Mathx.Max(c7.X, c8.X));
		float bottom = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(c1.Y, c2.Y), Mathx.Max(c3.Y, c4.Y)), Mathx.Max(c5.Y, c6.Y)), Mathx.Max(c7.Y, c8.Y));
		foreach (RotRect rect in rects)
		{
			rect.GetCorners(out var ca, out var cb, out var cc, out var cd);
			ca = ca.RotateAroundOrigin(cosRot, 0f - sinRot);
			cb = cb.RotateAroundOrigin(cosRot, 0f - sinRot);
			cc = cc.RotateAroundOrigin(cosRot, 0f - sinRot);
			cd = cd.RotateAroundOrigin(cosRot, 0f - sinRot);
			left = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(ca.X, cb.X), cc.X), cd.X), left);
			right = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(ca.X, cb.X), cc.X), cd.X), right);
			top = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(ca.Y, cb.Y), cc.Y), cd.Y), top);
			bottom = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(ca.Y, cb.Y), cc.Y), cd.Y), bottom);
		}
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified RotRects.
	/// </summary>
	/// <returns>Null if no RotRects were specified.</returns>
	public static RotRect BoundRotRects(Direction rot, IEnumerable<RotRect> rects)
	{
		if (rects == null)
		{
			throw new ArgumentNullException("rects");
		}
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		float left = float.MaxValue;
		float right = float.MinValue;
		float top = float.MaxValue;
		float bottom = float.MinValue;
		foreach (RotRect rect in rects)
		{
			rect.GetCorners(out var ca, out var cb, out var cc, out var cd);
			ca = ca.RotateAroundOrigin(cosRot, 0f - sinRot);
			cb = cb.RotateAroundOrigin(cosRot, 0f - sinRot);
			cc = cc.RotateAroundOrigin(cosRot, 0f - sinRot);
			cd = cd.RotateAroundOrigin(cosRot, 0f - sinRot);
			left = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(ca.X, cb.X), cc.X), cd.X), left);
			right = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(ca.X, cb.X), cc.X), cd.X), right);
			top = Mathx.Min(Mathx.Min(Mathx.Min(Mathx.Min(ca.Y, cb.Y), cc.Y), cd.Y), top);
			bottom = Mathx.Max(Mathx.Max(Mathx.Max(Mathx.Max(ca.Y, cb.Y), cc.Y), cd.Y), bottom);
		}
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified Circles.
	/// </summary>
	public static RotRect BoundCircles(Direction rot, in Circle c1, in Circle c2)
	{
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		Vector2 rc1 = c1.Center.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 rc2 = c2.Center.RotateAroundOrigin(cosRot, 0f - sinRot);
		float left = Mathx.Min(rc1.X - c1.Radius, rc2.X - c2.Radius);
		float top = Mathx.Min(rc1.Y - c1.Radius, rc2.Y - c2.Radius);
		float right = Mathx.Max(rc1.X + c1.Radius, rc2.X + c2.Radius);
		float bottom = Mathx.Max(rc1.Y + c1.Radius, rc2.Y + c2.Radius);
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified Circles.
	/// </summary>
	public static RotRect BoundCircles(Direction rot, in Circle c1, in Circle c2, params IEnumerable<Circle> circles)
	{
		if (circles == null)
		{
			throw new ArgumentNullException("circles");
		}
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		Vector2 rc1 = c1.Center.RotateAroundOrigin(cosRot, 0f - sinRot);
		Vector2 rc2 = c2.Center.RotateAroundOrigin(cosRot, 0f - sinRot);
		float left = Mathx.Min(rc1.X - c1.Radius, rc2.X - c2.Radius);
		float top = Mathx.Min(rc1.Y - c1.Radius, rc2.Y - c2.Radius);
		float right = Mathx.Max(rc1.X + c1.Radius, rc2.X + c2.Radius);
		float bottom = Mathx.Max(rc1.Y + c1.Radius, rc2.Y + c2.Radius);
		foreach (Circle c3 in circles)
		{
			Vector2 rc3 = c3.Center.RotateAroundOrigin(cosRot, 0f - sinRot);
			left = Mathx.Min(rc3.X - c3.Radius, left);
			right = Mathx.Max(rc3.X + c3.Radius, right);
			top = Mathx.Min(rc3.Y - c3.Radius, top);
			bottom = Mathx.Max(rc3.Y + c3.Radius, bottom);
		}
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns the minimum RotRect at the specified rotation that bounds the specified Circles.
	/// </summary>
	/// <returns>Null if no Circles were specified.</returns>
	public static RotRect BoundCircles(Direction rot, IEnumerable<Circle> circles)
	{
		if (circles == null)
		{
			throw new ArgumentNullException("circles");
		}
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		float left = float.MaxValue;
		float right = float.MinValue;
		float top = float.MaxValue;
		float bottom = float.MinValue;
		foreach (Circle c in circles)
		{
			Vector2 rc = c.Center.RotateAroundOrigin(cosRot, 0f - sinRot);
			left = Mathx.Min(rc.X - c.Radius, left);
			right = Mathx.Max(rc.X + c.Radius, right);
			top = Mathx.Min(rc.Y - c.Radius, top);
			bottom = Mathx.Max(rc.Y + c.Radius, bottom);
		}
		return new RotRect(new Vector2(left, top).RotateAroundOrigin(cosRot, sinRot), new Vector2(right - left, bottom - top), rot);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static RotRect Lerp(in RotRect from, in RotRect to, float t)
	{
		t = Mathx.Min(Mathx.Max(t, 0f), 1f);
		return new RotRect(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t, from.Width + (to.Width - from.Width) * t, from.Height + (to.Height - from.Height) * t, Direction.Lerp(from.Rotation, to.Rotation, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static RotRect EaseIn(in RotRect from, in RotRect to, float t)
	{
		return new RotRect(Mathx.EaseIn(from.X, to.X, t), Mathx.EaseIn(from.Y, to.Y, t), Mathx.EaseIn(from.Width, to.Width, t), Mathx.EaseIn(from.Height, to.Height, t), Direction.EaseIn(from.Rotation, to.Rotation, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static RotRect EaseOut(in RotRect from, in RotRect to, float t)
	{
		return new RotRect(Mathx.EaseOut(from.X, to.X, t), Mathx.EaseOut(from.Y, to.Y, t), Mathx.EaseOut(from.Width, to.Width, t), Mathx.EaseOut(from.Height, to.Height, t), Direction.EaseOut(from.Rotation, to.Rotation, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static RotRect EaseInOut(in RotRect from, in RotRect to, float t)
	{
		return new RotRect(Mathx.EaseInOut(from.X, to.X, t), Mathx.EaseInOut(from.Y, to.Y, t), Mathx.EaseInOut(from.Width, to.Width, t), Mathx.EaseInOut(from.Height, to.Height, t), Direction.EaseInOut(from.Rotation, to.Rotation, t));
	}

	/// <summary>
	/// Returns whether the specified RotRects are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in RotRect a, in RotRect b)
	{
		if (a.X == b.X && a.Y == b.Y && a.Width == b.Width && a.Height == b.Height)
		{
			return a.Rotation == b.Rotation;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified RotRects are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in RotRect a, in RotRect b)
	{
		if (a.X == b.X && a.Y == b.Y && a.Width == b.Width && a.Height == b.Height)
		{
			return a.Rotation != b.Rotation;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified RotRect and Rect are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in RotRect a, in Rect b)
	{
		if (a.Rotation == Direction.Zero && a.X == b.X && a.Y == b.Y && a.Width == b.Width)
		{
			return a.Height == b.Height;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified RotRect and Rect are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in RotRect a, in Rect b)
	{
		if (!(a.Rotation != Direction.Zero) && a.X == b.X && a.Y == b.Y && a.Width == b.Width)
		{
			return a.Height != b.Height;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified Rect and RotRect are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Rect a, in RotRect b)
	{
		return a.Equals(in b);
	}

	/// <summary>
	/// Returns whether the specified Rect and RotRect are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Rect a, in RotRect b)
	{
		return !a.Equals(in b);
	}

	/// <summary>
	/// Implicitly converts a Rect to a RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator RotRect(in Rect rect)
	{
		return new RotRect(in rect, Direction.Zero);
	}

	/// <summary>
	/// Implicitly converts an IntRect to a RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator RotRect(in IntRect rect)
	{
		return new RotRect((Rect)rect, Direction.Zero);
	}

	/// <summary>
	/// Explicitly converts a RotRect to a Rect, disregarding the Rotation value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Rect(in RotRect rr)
	{
		return rr.Rect;
	}

	/// <summary>
	/// Explicitly converts a RotRect to an IntRect, disregarding the Rotation value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntRect(in RotRect rr)
	{
		return (IntRect)rr.Rect;
	}

	/// <summary>
	/// Explicitly converts a RotRect to a System.Drawing.Rectangle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Rectangle(in RotRect r)
	{
		return new Rectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height);
	}

	/// <summary>
	/// Explicitly converts a RotRect to a System.Drawing.RectangleF.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator RectangleF(in RotRect r)
	{
		return new RectangleF(r.X, r.Y, r.Width, r.Height);
	}

	/// <summary>
	/// Implicitly converts a System.Drawing.Rectangle to a RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator RotRect(in Rectangle r)
	{
		return new RotRect(r.X, r.Y, r.Width, r.Height, Direction.Zero);
	}

	/// <summary>
	/// Implicitly converts a System.Drawing.RectangleF to a RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator RotRect(in RectangleF r)
	{
		return new RotRect(r.X, r.Y, r.Width, r.Height, Direction.Zero);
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
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "XYWHR", !wasUseLtrb) & wasUseLtrb)
				{
					useLtrb.Value = false;
				}
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "LTRBR", wasUseLtrb) && !wasUseLtrb)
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
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("R:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				Rotation = (Direction)ef.OnEditorGui(gui, typeof(Direction), null, Rotation, curPath);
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

	bool IShapeMethods<RotRect>.ContainedBy(in RotRect s)
	{
		return ContainedBy(in s);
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
