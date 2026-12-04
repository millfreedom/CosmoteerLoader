using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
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
using Halfling.SourceGenerators;

namespace Halfling.Geometry;

/// <summary>
/// Stores a 2-dimensional point or displacement in space.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[GenerateSwizzles(new string[] { "X", "Y" }, "Vector2", new string[] { "X", "Y" })]
[GenerateSwizzles(new string[] { "X", "Y" }, "Vector3", new string[] { "X", "Y", "Z" })]
[GenerateSwizzles(new string[] { "X", "Y" }, "Vector4", new string[] { "X", "Y", "Z", "W" })]
public struct Vector2 : IBounded2DShape, I2DShape, IShape, IShapeMethods<IShape>, IShapeMethods<I2DShape>, IShapeMethods<Circle>, IShapeMethods<Line>, IShapeMethods<Ray>, IShapeMethods<Rect>, IShapeMethods<RotRect>, IShapeMethods<Sector>, IShapeMethods<Segment>, IShapeMethods<Vector2>, IShapeCardinalMethods, IBounded2D, IShapeMethods<IBounded2DShape>, IEquatable<Vector2>, IComparable, IComparable<Vector2>, IEditable, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>, IEqualityOperators<Vector2, Vector2, bool>, IAdditionOperators<Vector2, Vector2, Vector2>, ISubtractionOperators<Vector2, Vector2, Vector2>, IUnaryNegationOperators<Vector2, Vector2>, IMultiplyOperators<Vector2, Vector2, Vector2>, IDivisionOperators<Vector2, Vector2, Vector2>, IModulusOperators<Vector2, Vector2, Vector2>, IMultiplyOperators<Vector2, float, Vector2>, IDivisionOperators<Vector2, float, Vector2>, IModulusOperators<Vector2, float, Vector2>, IAdditiveIdentity<Vector2, Vector2>, IMultiplicativeIdentity<Vector2, Vector2>
{
	public static readonly Vector2 Zero = new Vector2(0f, 0f);

	public static readonly Vector2 Half = new Vector2(0.5f, 0.5f);

	public static readonly Vector2 One = new Vector2(1f, 1f);

	/// <summary>
	/// The System.Numerics.Vector2 that this Vector2 wraps.
	/// Generally, you should not need to access this directly.
	/// </summary>
	public System.Numerics.Vector2 InternalVector;

	static Vector2 IAdditiveIdentity<Vector2, Vector2>.AdditiveIdentity => Zero;

	static Vector2 IMultiplicativeIdentity<Vector2, Vector2>.MultiplicativeIdentity => One;

	/// <summary>
	/// Gets or sets the X (1st) component of this Vector2.
	/// </summary>
	[Serialize(InheritMember = true)]
	[PortableHash]
	public float X
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return InternalVector.X;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			InternalVector.X = value;
		}
	}

	/// <summary>
	/// Gets or sets the Y (2nd) component of this Vector2.
	/// </summary>
	[Serialize(InheritMember = true)]
	[PortableHash]
	public float Y
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return InternalVector.Y;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			InternalVector.Y = value;
		}
	}

	/// <summary>
	/// Gets the magnitude length of this Vector2.
	/// </summary>
	public readonly float Length
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return InternalVector.Length();
		}
	}

	/// <summary>
	/// Gets the square of the magnitude length of this Vector2.
	/// This is faster than getting the regular length.
	/// </summary>
	public readonly float LengthSquared
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return InternalVector.LengthSquared();
		}
	}

	/// <summary>
	/// Gets the smallest possible rectangle that contains this point Vector2.
	/// </summary>
	readonly Rect IBounded2D.BoundingRect
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Rect(X, Y, 0f, 0f);
		}
	}

	/// <summary>
	/// Gets the Direction of displacement of this Vector2 from the origin.
	/// </summary>
	public readonly Direction Direction
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (Direction)Mathx.Atan2(Y, X);
		}
	}

	/// <summary>
	/// Gets the origin-relative quadrant in which this Vector2 exists.
	/// </summary>
	public readonly Quadrant Quadrant
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if (X < 0f)
			{
				if (Y < 0f)
				{
					return Quadrant.TopLeft;
				}
				return Quadrant.BottomLeft;
			}
			if (Y < 0f)
			{
				return Quadrant.TopRight;
			}
			return Quadrant.BottomRight;
		}
	}

	/// <summary>
	/// Gets a Vector2 corresponding to the (X, X) components of this Vector2.
	/// </summary>
	public readonly Vector2 XX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector2(X, X);
		}
	}

	/// <summary>
	/// Gets or sets a Vector2 corresponding to the (X, Y) components of this Vector2.
	/// </summary>
	public Vector2 XY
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
	/// Gets or sets a Vector2 corresponding to the (Y, X) components of this Vector2.
	/// </summary>
	public Vector2 YX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(Y, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			X = value.Y;
		}
	}

	/// <summary>
	/// Gets a Vector2 corresponding to the (Y, Y) components of this Vector2.
	/// </summary>
	public readonly Vector2 YY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector2(Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, X, X) components of this Vector2.
	/// </summary>
	public readonly Vector3 XXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(X, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, X, Y) components of this Vector2.
	/// </summary>
	public readonly Vector3 XXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(X, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, Y, X) components of this Vector2.
	/// </summary>
	public readonly Vector3 XYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(X, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, Y, Y) components of this Vector2.
	/// </summary>
	public readonly Vector3 XYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(X, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, X, X) components of this Vector2.
	/// </summary>
	public readonly Vector3 YXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Y, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, X, Y) components of this Vector2.
	/// </summary>
	public readonly Vector3 YXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Y, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, Y, X) components of this Vector2.
	/// </summary>
	public readonly Vector3 YYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, Y, Y) components of this Vector2.
	/// </summary>
	public readonly Vector3 YYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, X, X) components of this Vector2.
	/// </summary>
	public readonly Vector4 XXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, X, Y) components of this Vector2.
	/// </summary>
	public readonly Vector4 XXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, Y, X) components of this Vector2.
	/// </summary>
	public readonly Vector4 XXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, Y, Y) components of this Vector2.
	/// </summary>
	public readonly Vector4 XXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, X, X) components of this Vector2.
	/// </summary>
	public readonly Vector4 XYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, X, Y) components of this Vector2.
	/// </summary>
	public readonly Vector4 XYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, Y, X) components of this Vector2.
	/// </summary>
	public readonly Vector4 XYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, Y, Y) components of this Vector2.
	/// </summary>
	public readonly Vector4 XYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, X, X) components of this Vector2.
	/// </summary>
	public readonly Vector4 YXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, X, Y) components of this Vector2.
	/// </summary>
	public readonly Vector4 YXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, Y, X) components of this Vector2.
	/// </summary>
	public readonly Vector4 YXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, Y, Y) components of this Vector2.
	/// </summary>
	public readonly Vector4 YXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, X, X) components of this Vector2.
	/// </summary>
	public readonly Vector4 YYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, X, Y) components of this Vector2.
	/// </summary>
	public readonly Vector4 YYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, Y, X) components of this Vector2.
	/// </summary>
	public readonly Vector4 YYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, Y, Y) components of this Vector2.
	/// </summary>
	public readonly Vector4 YYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, Y, Y);
		}
	}

	/// <summary>
	/// Creates a new Vector2 from the specified x and y values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector2(float x, float y)
	{
		InternalVector = new System.Numerics.Vector2(x, y);
	}

	/// <summary>
	/// Creates a new Vector2 with both X and Y components initialized to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector2(float xy)
	{
		InternalVector = new System.Numerics.Vector2(xy);
	}

	/// <summary>
	/// Creates a new Vector2 from the specified ReadOnlySpan of two float values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector2(in ReadOnlySpan<float> span)
	{
		InternalVector = new System.Numerics.Vector2(span);
	}

	/// <summary>
	/// Deconstructs this Vector2 into its component values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out float x, out float y)
	{
		x = X;
		y = Y;
	}

	/// <summary>
	/// Returns whether this Vector2 is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Vector2 v)
		{
			return Equals(in v);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Vector2 is equal to the specified Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Vector2 v)
	{
		return InternalVector.Equals(v.InternalVector);
	}

	/// <summary>
	/// Returns whether this Vector2 is equal to the specified Vector2.
	/// </summary>
	bool IEquatable<Vector2>.Equals(Vector2 v)
	{
		return Equals(in v);
	}

	/// <summary>
	/// Compares this Vector2 to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Vector2)obj);
	}

	/// <summary>
	/// Compares this vector to the specified Vector2.
	/// </summary>
	public readonly int CompareTo(in Vector2 v)
	{
		int result = X.CompareTo(v.X);
		if (result == 0)
		{
			return Y.CompareTo(v.Y);
		}
		return result;
	}

	/// <summary>
	/// Compares this vector to the specified Vector2.
	/// </summary>
	int IComparable<Vector2>.CompareTo(Vector2 v)
	{
		return CompareTo(in v);
	}

	/// <summary>
	/// Returns the hash code for this Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		return InternalVector.GetHashCode();
	}

	/// <summary>
	/// Returns whether this point Vector2 contains the specified shape.
	/// </summary>
	readonly bool IShapeMethods<IShape>.Contains(in IShape s)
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
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Circle>.Contains(in Circle circle)
	{
		if (circle.Radius == 0f)
		{
			return circle.Center == this;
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
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Rect>.Contains(in Rect rect)
	{
		if (rect.Width == 0f && rect.Height == 0f)
		{
			return rect.Location == this;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	readonly bool IShapeMethods<RotRect>.Contains(in RotRect rr)
	{
		if (rr.Width == 0f && rr.Height == 0f)
		{
			return rr.Location == this;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Sector>.Contains(in Sector sector)
	{
		if (sector.Circle.Radius == 0f)
		{
			return sector.Circle.Center == this;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Segment>.Contains(in Segment segment)
	{
		if (segment.Point1 == this)
		{
			return segment.Point2 == this;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Vector2>.Contains(in Vector2 point)
	{
		return point == this;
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
		return point == this;
	}

	/// <summary>
	/// Returns whether this point Vector2 intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<IShape>.IntersectsWith(in IShape s)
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
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Circle>.IntersectsWith(in Circle circle)
	{
		return circle.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Line>.IntersectsWith(in Line line)
	{
		return line.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Ray>.IntersectsWith(in Ray ray)
	{
		return ray.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Rect>.IntersectsWith(in Rect rect)
	{
		return rect.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<RotRect>.IntersectsWith(in RotRect rr)
	{
		return rr.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Sector>.IntersectsWith(in Sector sector)
	{
		return sector.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Segment>.IntersectsWith(in Segment segment)
	{
		return segment.Contains(this);
	}

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<Vector2>.IntersectsWith(in Vector2 point)
	{
		return point == this;
	}

	/// <summary>
	/// Returns the shape resulting from the intersection between this point Vector2 and the specified shape,
	/// or null if none was found.
	/// </summary>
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
	readonly IShape? IShapeMethods<Circle>.FindIntersection(in Circle circle)
	{
		if (!circle.Contains(this))
		{
			return null;
		}
		return this;
	}

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	readonly IShape? IShapeMethods<Line>.FindIntersection(in Line line)
	{
		if (!line.Contains(this))
		{
			return null;
		}
		return this;
	}

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	readonly IShape? IShapeMethods<Ray>.FindIntersection(in Ray ray)
	{
		if (!ray.Contains(this))
		{
			return null;
		}
		return this;
	}

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	readonly IShape? IShapeMethods<Rect>.FindIntersection(in Rect rect)
	{
		if (!rect.Contains(this))
		{
			return null;
		}
		return this;
	}

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	readonly IShape? IShapeMethods<RotRect>.FindIntersection(in RotRect rr)
	{
		if (!rr.Contains(this))
		{
			return null;
		}
		return this;
	}

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	readonly IShape? IShapeMethods<Sector>.FindIntersection(in Sector sector)
	{
		if (!sector.Contains(this))
		{
			return null;
		}
		return this;
	}

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	readonly IShape? IShapeMethods<Segment>.FindIntersection(in Segment segment)
	{
		if (!segment.Contains(this))
		{
			return null;
		}
		return this;
	}

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	readonly IShape? IShapeMethods<Vector2>.FindIntersection(in Vector2 point)
	{
		if (!(point == this))
		{
			return null;
		}
		return this;
	}

	/// <summary>
	/// Returns the result of normalizing this Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 Normalize()
	{
		if (this != Zero)
		{
			return System.Numerics.Vector2.Normalize(InternalVector);
		}
		return this;
	}

	/// <summary>
	/// Returns a Vector2 rotated 90-degrees perpendicular to this Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 Perp()
	{
		return new Vector2(0f - Y, X);
	}

	/// <summary>
	/// Returns the result of rotating this point Vector2 around the specified point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 RotateAround(in Vector2 point, float radians)
	{
		return (this - point).RotateAroundOrigin(radians) + point;
	}

	/// <summary>
	/// Returns the result of rotating this point Vector2 around the specified point using the specified precalculated cosine and sine values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 RotateAround(in Vector2 point, float cosRot, float sinRot)
	{
		return (this - point).RotateAroundOrigin(cosRot, sinRot) + point;
	}

	/// <summary>
	/// Returns the result of rotating this point Vector2 around the (0,0) origin point by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 RotateAroundOrigin(float radians)
	{
		Mathx.SinCos(radians, out var sinRot, out var cosRot);
		return new Vector2(X * cosRot - Y * sinRot, X * sinRot + Y * cosRot);
	}

	/// <summary>
	/// Returns the result of rotating this point Vector2 around the origin using the specified precalculated cosine and sine values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 RotateAroundOrigin(float cosRot, float sinRot)
	{
		return new Vector2(X * cosRot - Y * sinRot, X * sinRot + Y * cosRot);
	}

	/// <summary>
	/// Returns the result of rotating this Vector2 an integer number of 90-degree rotations.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 Rotate90(int rotations)
	{
		rotations = Mathx.Wrap(rotations, 0, 3);
		return rotations switch
		{
			1 => new Vector2(0f - Y, X), 
			2 => new Vector2(0f - X, 0f - Y), 
			3 => new Vector2(Y, 0f - X), 
			_ => this, 
		};
	}

	/// <summary>
	/// Returns the result of rotating this Vector2 an integer number of 90-degree rotations around the specified point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 Rotate90Around(in Vector2 point, int rotations)
	{
		return (this - point).Rotate90(rotations) + point;
	}

	/// <summary>
	/// Returns the distance from this point Vector2 to the specified shape.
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
	/// Returns the distance squared from this point Vector2 to the specified shape.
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
	/// Returns the distance from this point Vector2 to the specified point Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Vector2 point)
	{
		return (this - point).Length;
	}

	/// <summary>
	/// Returns the distance squared from this point Vector2 to the specified point Vector2.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Vector2 point)
	{
		return (this - point).LengthSquared;
	}

	/// <summary>
	/// Returns the distance from this point Vector2 to the specified Segment.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Segment seg)
	{
		return seg.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this point Vector2 to the specified Segment.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Segment seg)
	{
		return seg.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this point Vector2 to the specified Ray.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Ray ray)
	{
		return ray.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this point Vector2 to the specified Ray.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Ray ray)
	{
		return ray.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this point Vector2 to the specified Line.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Line line)
	{
		return line.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this point Vector2 to the specified Line.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Line line)
	{
		return line.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this point Vector2 to the specified Circle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Circle circle)
	{
		return circle.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this point Vector2 to the specified Circle.
	/// This is slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Circle circle)
	{
		return circle.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this point Vector2 to the specified Sector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Sector sector)
	{
		return sector.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this point Vector2 to the specified Sector.
	/// This may be either faster or slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Sector sector)
	{
		return sector.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this point Vector2 to the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Rect rect)
	{
		return rect.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this point Vector2 to the specified Rect.
	/// This is sometimes faster and sometimes slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Rect rect)
	{
		return rect.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the distance from this point Vector2 to the specified RotRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in RotRect rr)
	{
		return rr.DistanceTo(this);
	}

	/// <summary>
	/// Returns the distance squared from this point Vector2 to the specified RotRect.
	/// This is sometimes faster and sometimes slightly slower than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in RotRect rr)
	{
		return rr.DistanceSquaredTo(this);
	}

	/// <summary>
	/// Returns the "manhattan" distance from this point Vector2 to the specified point Vector2,
	/// which is the distance travelled if you could only move along the axes and not diagonally.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float ManhattanDistanceTo(in Vector2 v)
	{
		System.Numerics.Vector2 abs = System.Numerics.Vector2.Abs(InternalVector - v.InternalVector);
		return abs.X + abs.Y;
	}

	/// <summary>
	/// Returns the direction from this point Vector2 to the specified Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Direction DirectionTo(in Vector2 point)
	{
		return (Direction)Mathx.Atan2(point.Y - Y, point.X - X);
	}

	/// <summary>
	/// Returns the direction from this point Vector2 to the closest point on the specified Line.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Direction DirectionTo(in Line line)
	{
		Vector2 perp = (line.Point2 - line.Point1).Perp();
		if ((this - line.Point1).Dot(in perp) >= 0f)
		{
			return (-perp).Direction;
		}
		return perp.Direction;
	}

	/// <summary>
	/// Returns whether this Vector2 is to the left of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsLeftOf(float x)
	{
		return X < x;
	}

	/// <summary>
	/// Returns whether this Vector2 is to the right of the specified x coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsRightOf(float x)
	{
		return X > x;
	}

	/// <summary>
	/// Returns whether this Vector2 is above the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsAbove(float y)
	{
		return Y < y;
	}

	/// <summary>
	/// Returns whether this Vector2 is below the specified y coordinate.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsBelow(float y)
	{
		return Y > y;
	}

	/// <summary>
	/// Finds which of the specified Vector2s is closest to this Vector2.
	/// </summary>
	public readonly Vector2 FindClosest(in Vector2 a, in Vector2 b)
	{
		float sqrDistA = DistanceSquaredTo(in a);
		float sqrDistB = DistanceSquaredTo(in b);
		if (!(sqrDistA < sqrDistB))
		{
			return b;
		}
		return a;
	}

	/// <summary>
	/// Finds which of the specified Vector2s is closest to this Vector2.
	/// </summary>
	public readonly Vector2 FindClosest(in Vector2 a, in Vector2 b, params IEnumerable<Vector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		return FindClosest(FindClosest(in a, in b), FindClosest(points));
	}

	/// <summary>
	/// Finds which of the specified Vector2s is closest to this Vector2.
	/// </summary>
	public readonly Vector2 FindClosest(IEnumerable<Vector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		float curDistance = float.MaxValue;
		Vector2 curPoint = Zero;
		foreach (Vector2 point in points)
		{
			Vector2 p = point;
			float d = DistanceSquaredTo(in p);
			if (d < curDistance)
			{
				curDistance = d;
				curPoint = p;
			}
		}
		return curPoint;
	}

	/// <summary>
	/// Finds which of the specified Vector2s is farthest from this Vector2.
	/// </summary>
	public readonly Vector2 FindFarthest(in Vector2 a, in Vector2 b)
	{
		float sqrDistA = DistanceSquaredTo(in a);
		float sqrDistB = DistanceSquaredTo(in b);
		if (!(sqrDistA > sqrDistB))
		{
			return b;
		}
		return a;
	}

	/// <summary>
	/// Finds the specified Vector2 that is farthest from this Vector2.
	/// </summary>
	public readonly Vector2 FindFarthest(params IEnumerable<Vector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		float curDistance = float.MinValue;
		Vector2 curPoint = Zero;
		foreach (Vector2 point in points)
		{
			Vector2 p = point;
			float d = DistanceSquaredTo(in p);
			if (d > curDistance)
			{
				curDistance = d;
				curPoint = p;
			}
		}
		return curPoint;
	}

	/// <summary>
	/// Returns the result of translating this Vector2 towards the specified vector by the specified distance.
	/// </summary>
	public readonly Vector2 TranslateToward(in Vector2 v, float distance)
	{
		Vector2 diff = v - this;
		if (distance >= 0f && diff.LengthSquared <= distance * distance)
		{
			return v;
		}
		return this + diff.Normalize() * distance;
	}

	/// <summary>
	/// Returns the vector projection of this Vector2 onto the specified Vector2.
	/// </summary>
	public readonly Vector2 VectorProjectOnto(in Vector2 v)
	{
		float numer = Dot(in v);
		float denom = v.LengthSquared;
		return numer / denom * v;
	}

	/// <summary>
	/// Returns the scalar projection of this Vector2 onto the specified Vector2.
	/// </summary>
	public readonly float ScalarProjectOnto(in Vector2 v)
	{
		float numer = Dot(in v);
		float denom = v.Length;
		return numer / denom;
	}

	/// <summary>
	/// Returns the square of the scalar projection of this Vector2 onto the specified Vector2.
	/// This is faster than computing the non-squared scalar projection.
	/// </summary>
	public readonly float ScalarProjectOntoSquared(in Vector2 v)
	{
		float numer = Dot(in v).Squared();
		float denom = v.LengthSquared;
		return numer / denom;
	}

	/// <summary>
	/// Returns the square of the scalar projection of this Vector2 onto the specified Vector2.
	/// This is faster than computing the non-squared scalar projection.
	/// </summary>
	public readonly float SignedScalarProjectOntoSquared(in Vector2 v)
	{
		float dot = Dot(in v);
		float numer = dot.Squared() * (float)Mathx.Sign(dot);
		float denom = v.LengthSquared;
		return numer / denom;
	}

	/// <summary>
	/// Returns the result of this Vector2 reflected about the specified normal.
	/// </summary>
	public readonly Vector2 Reflect(in Vector2 normal)
	{
		return System.Numerics.Vector2.Reflect(InternalVector, normal);
	}

	/// <summary>
	/// Returns the dot product of this Vector2 and the specified Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float Dot(in Vector2 v)
	{
		return System.Numerics.Vector2.Dot(InternalVector, v.InternalVector);
	}

	/// <summary>
	/// Returns the cross product of this Vector2 and and the specified Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float Cross(in Vector2 v)
	{
		return X * v.Y - v.X * Y;
	}

	/// <summary>
	/// Returns the string representation of this Vector2.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{X={X}, Y={Y}}}";
	}

	/// <summary>
	/// Returns the string representation of this Vector2 using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{X={X.ToString(format)}, Y={Y.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Vector2.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{X={X.ToString(provider)}, Y={Y.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Vector2 using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{X={X.ToString(format, provider)}, Y={Y.ToString(format, provider)}}}";
	}

	/// <summary>
	/// Writes this Vector2 to the specified ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTListNode)
		{
			s.WriteToPath(node, "0", X, WriteFlags.None, null, member);
			s.WriteToPath(node, "1", Y, WriteFlags.None, null, member);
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
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	readonly void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write(X);
		writer.Write(Y);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTGroupNode g)
		{
			X = s.ReadFromPath<float>(g, "X", ReadFlags.None, null, member);
			Y = s.ReadFromPath<float>(g, "Y", ReadFlags.None, null, member);
			return;
		}
		if (source is OTListNode l)
		{
			X = s.ReadFromPath<float>(l, "0", ReadFlags.None, null, member);
			Y = s.ReadFromPath<float>(l, "1", ReadFlags.None, null, member);
			return;
		}
		throw new DeserializeException("Unable to deserialize a Vector2 from ObjectText node at path " + source.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		X = source.ReadSingle();
		Y = source.ReadSingle();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		X = reader.ReadSingle();
		Y = reader.ReadSingle();
	}

	/// <summary>
	/// Returns a Vector2 where each component is the absolute value of each component in the specified Vector2.
	/// </summary>
	public static Vector2 Abs(in Vector2 v)
	{
		return System.Numerics.Vector2.Abs(v);
	}

	/// <summary>
	/// Returns a Vector2 where each component is the minimum of the corresponding components in the specified Vector2s.
	/// </summary>
	public static Vector2 Min(in Vector2 a, in Vector2 b)
	{
		return System.Numerics.Vector2.Min(a, b);
	}

	/// <summary>
	/// Returns a Vector2 where each component is the maximum of the corresponding components in the specified Vector2s.
	/// </summary>
	public static Vector2 Max(in Vector2 a, in Vector2 b)
	{
		return System.Numerics.Vector2.Max(a, b);
	}

	/// <summary>
	/// Creates a normalized Vector2 whose direction is equal to the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 FromAngle(float radians)
	{
		Mathx.SinCos(radians, out var s, out var c);
		return new Vector2(c, s);
	}

	/// <summary>
	/// Returns the mean average of the specified Vectors.
	/// </summary>
	public static Vector2 AverageOf(params IEnumerable<Vector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		Vector2 total = default;
		int count = 0;
		foreach (Vector2 point in points)
		{
			total += point;
			count++;
		}
		return total / (float)count;
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 Lerp(in Vector2 from, in Vector2 to, float t)
	{
		t = Mathx.Min(Mathx.Max(t, 0f), 1f);
		return from + (to - from) * t;
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 UnclampedLerp(in Vector2 from, in Vector2 to, float t)
	{
		return from + (to - from) * t;
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't', following the specified clockwise arc.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the middle point of the arc between 'from' and 'to'.
	/// </summary>
	/// <param name="maxRadiusDistanceRatio">The maximum ratio of arc circle radius to linear distance before falling back to straight linear interpolation.</param>
	public static Vector2 ArcLerp(in Vector2 from, in Vector2 to, Angle arc, float t, float maxRadiusDistanceRatio = 100f)
	{
		float sqrt = Mathx.Sqrt(2f - 2f * Mathx.Cos(arc));
		if (sqrt <= 0f)
		{
			return Lerp(in from, in to, t);
		}
		float d = from.DistanceTo(in to);
		float r = d / sqrt;
		if (r >= d * maxRadiusDistanceRatio)
		{
			return Lerp(in from, in to, t);
		}
		Vector2 middle = (to + from) / 2f;
		Vector2 middleDelta = middle - from;
		float a = d / 2f;
		float b = Mathx.Sqrt(r * r - a * a);
		return from.RotateAround(((float)arc > 0f) ? new Vector2(middle.X - b * middleDelta.Y / a, middle.Y + b * middleDelta.X / a) : new Vector2(middle.X + b * middleDelta.Y / a, middle.Y - b * middleDelta.X / a), (float)arc * t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Vector2 EaseIn(in Vector2 from, in Vector2 to, float t)
	{
		return new Vector2(Mathx.EaseIn(from.X, to.X, t), Mathx.EaseIn(from.Y, to.Y, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Vector2 EaseOut(in Vector2 from, in Vector2 to, float t)
	{
		return new Vector2(Mathx.EaseOut(from.X, to.X, t), Mathx.EaseOut(from.Y, to.Y, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Vector2 EaseInOut(in Vector2 from, in Vector2 to, float t)
	{
		return new Vector2(Mathx.EaseInOut(from.X, to.X, t), Mathx.EaseInOut(from.Y, to.Y, t));
	}

	/// <summary>
	/// Returns whether the specified Vectors are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Vector2 v1, in Vector2 v2)
	{
		return v1.InternalVector == v2.InternalVector;
	}

	static bool IEqualityOperators<Vector2, Vector2, bool>.operator ==(Vector2 left, Vector2 right)
	{
		return left == right;
	}

	/// <summary>
	/// Returns whether the specified Vectors are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Vector2 v1, in Vector2 v2)
	{
		return v1.InternalVector != v2.InternalVector;
	}

	static bool IEqualityOperators<Vector2, Vector2, bool>.operator !=(Vector2 left, Vector2 right)
	{
		return left != right;
	}

	/// <summary>
	/// Returns the summation of the specified vectors.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator +(in Vector2 v1, in Vector2 v2)
	{
		return v1.InternalVector + v2.InternalVector;
	}

	static Vector2 IAdditionOperators<Vector2, Vector2, Vector2>.operator +(Vector2 left, Vector2 right)
	{
		return left + right;
	}

	/// <summary>
	/// Adds the specified Vector2 to this Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator +=(in Vector2 v)
	{
		InternalVector += v.InternalVector;
	}

	/// <summary>
	/// Returns the subtraction of v2 from v1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator -(in Vector2 v1, in Vector2 v2)
	{
		return v1.InternalVector - v2.InternalVector;
	}

	static Vector2 ISubtractionOperators<Vector2, Vector2, Vector2>.operator -(Vector2 left, Vector2 right)
	{
		return left - right;
	}

	/// <summary>
	/// Subtracts the specified Vector2 from this Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator -=(in Vector2 v)
	{
		InternalVector -= v.InternalVector;
	}

	/// <summary>
	/// Returns the negation of the specified Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator -(in Vector2 v)
	{
		return -v.InternalVector;
	}

	static Vector2 IUnaryNegationOperators<Vector2, Vector2>.operator -(Vector2 value)
	{
		return -value;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified Vector2s.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator *(in Vector2 v1, in Vector2 v2)
	{
		return v1.InternalVector * v2.InternalVector;
	}

	static Vector2 IMultiplyOperators<Vector2, Vector2, Vector2>.operator *(Vector2 left, Vector2 right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this Vector2 by the specified Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(in Vector2 v)
	{
		InternalVector *= v.InternalVector;
	}

	/// <summary>
	/// Returns the component-wise division of the numerator Vector2 by the denominator Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator /(in Vector2 numerator, in Vector2 denominator)
	{
		return numerator.InternalVector / denominator.InternalVector;
	}

	static Vector2 IDivisionOperators<Vector2, Vector2, Vector2>.operator /(Vector2 left, Vector2 right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this Vector2 by the specified Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(in Vector2 v)
	{
		InternalVector /= v.InternalVector;
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator Vector2 by the denominator Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator %(in Vector2 numerator, in Vector2 denominator)
	{
		return new Vector2(numerator.X % denominator.X, numerator.Y % denominator.Y);
	}

	static Vector2 IModulusOperators<Vector2, Vector2, Vector2>.operator %(Vector2 left, Vector2 right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this Vector2 by the specified Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(in Vector2 v)
	{
		X %= v.X;
		Y %= v.Y;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified Vector2 and factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator *(in Vector2 v, float factor)
	{
		return v.InternalVector * factor;
	}

	static Vector2 IMultiplyOperators<Vector2, float, Vector2>.operator *(Vector2 left, float right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this Vector2 by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(float f)
	{
		InternalVector *= f;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified factor and Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator *(float factor, in Vector2 v)
	{
		return factor * v.InternalVector;
	}

	/// <summary>
	/// Returns the component-wise division of the specified Vector2 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator /(in Vector2 numerator, float denominator)
	{
		return numerator.InternalVector / denominator;
	}

	static Vector2 IDivisionOperators<Vector2, float, Vector2>.operator /(Vector2 left, float right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this Vector2 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(float f)
	{
		InternalVector /= f;
	}

	/// <summary>
	/// Returns the component-wise division of the specified numerator by the specified Vector2 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator /(float numerator, in Vector2 denominator)
	{
		return new Vector2(numerator / denominator.X, numerator / denominator.Y);
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified Vector2 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator %(in Vector2 numerator, float denominator)
	{
		return new Vector2(numerator.X % denominator, numerator.Y % denominator);
	}

	static Vector2 IModulusOperators<Vector2, float, Vector2>.operator %(Vector2 left, float right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this Vector2 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(float f)
	{
		X %= f;
		Y %= f;
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified numerator by the specified Vector2 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2 operator %(float numerator, in Vector2 denominator)
	{
		return new Vector2(numerator % denominator.X, numerator % denominator.Y);
	}

	/// <summary>
	/// Implicitly converts a PointF to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector2(in PointF p)
	{
		return new Vector2(p.X, p.Y);
	}

	/// <summary>
	/// Implicitly converts a Point to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector2(in Point p)
	{
		return new Vector2(p.X, p.Y);
	}

	/// <summary>
	/// Implicitly converts a SizeF to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector2(in SizeF s)
	{
		return new Vector2(s.Width, s.Height);
	}

	/// <summary>
	/// Implicitly converts a Size to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector2(in Size s)
	{
		return new Vector2(s.Width, s.Height);
	}

	/// <summary>
	/// Implicitly converts a Vector2 to a PointF.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator PointF(in Vector2 v)
	{
		return new PointF(v.X, v.Y);
	}

	/// <summary>
	/// Explicitly converts a Vector2 to a Point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Point(in Vector2 v)
	{
		return new Point((int)v.X, (int)v.Y);
	}

	/// <summary>
	/// Implicitly converts a Vector2 to a SizeF.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator SizeF(in Vector2 v)
	{
		return new SizeF(v.X, v.Y);
	}

	/// <summary>
	/// Explicitly converts a Vector2 to a Size.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Size(in Vector2 v)
	{
		return new Size((int)v.X, (int)v.Y);
	}

	/// <summary>
	/// Implicitly converts a Vector2 to a System.Numerics.Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator System.Numerics.Vector4(in Vector2 v)
	{
		return new System.Numerics.Vector4(v.X, v.Y, 0f, 0f);
	}

	/// <summary>
	/// Explicitly converts a System.Numerics.Vector4 to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Vector2(in System.Numerics.Vector4 v)
	{
		return new Vector2(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts a Vector2 to a System.Numerics.Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator System.Numerics.Vector3(in Vector2 v)
	{
		return new System.Numerics.Vector3(v.X, v.Y, 0f);
	}

	/// <summary>
	/// Explicitly converts a System.Numerics.Vector3 to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Vector2(in System.Numerics.Vector3 v)
	{
		return new Vector2(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts a Vector2 to a System.Numerics.Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator System.Numerics.Vector2(in Vector2 v)
	{
		return Unsafe.BitCast<Vector2, System.Numerics.Vector2>(v);
	}

	/// <summary>
	/// Implicitly converts a System.Numerics.Vector2 to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector2(in System.Numerics.Vector2 v)
	{
		return Unsafe.BitCast<System.Numerics.Vector2, Vector2>(v);
	}

	/// <summary>
	/// Implicitly converts a Vector2 to a tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (float X, float Y)(in Vector2 v)
	{
		return (X: v.X, Y: v.Y);
	}

	/// <summary>
	/// Implicitly converts a tuple to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector2(in (float X, float Y) tuple)
	{
		return new Vector2(tuple.X, tuple.Y);
	}

	/// <summary>
	/// Implicitly converts a Vector2 to a TVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator TVector2<float>(in Vector2 v)
	{
		return Unsafe.BitCast<Vector2, TVector2<float>>(v);
	}

	/// <summary>
	/// Implicitly converts a TVector2 to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector2(in TVector2<float> v)
	{
		return Unsafe.BitCast<TVector2<float>, Vector2>(v);
	}

	/// <summary>
	/// Explicitly converts a Vector2 to a half-precision TVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator TVector2<Half>(in Vector2 v)
	{
		return new TVector2<Half>((Half)v.X, (Half)v.Y);
	}

	/// <summary>
	/// Explicitly converts a half-precision TVector2 to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Vector2(in TVector2<Half> v)
	{
		return new Vector2((float)v.X, (float)v.Y);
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
		using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f), EditorHelpers.ReadOnly(flags)))
		{
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("X:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.SingleEditField(ref InternalVector.X);
			}
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("Y:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.SingleEditField(ref InternalVector.Y);
			}
		}
		return this;
	}

	float IShapeMethods<IShape>.DistanceTo(in IShape s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<IShape>.DistanceSquaredTo(in IShape s)
	{
		return DistanceSquaredTo(in s);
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

	float IShapeMethods<Rect>.DistanceTo(in Rect s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<Rect>.DistanceSquaredTo(in Rect s)
	{
		return DistanceSquaredTo(in s);
	}

	float IShapeMethods<RotRect>.DistanceTo(in RotRect s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<RotRect>.DistanceSquaredTo(in RotRect s)
	{
		return DistanceSquaredTo(in s);
	}

	float IShapeMethods<Sector>.DistanceTo(in Sector s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<Sector>.DistanceSquaredTo(in Sector s)
	{
		return DistanceSquaredTo(in s);
	}

	float IShapeMethods<Segment>.DistanceTo(in Segment s)
	{
		return DistanceTo(in s);
	}

	float IShapeMethods<Segment>.DistanceSquaredTo(in Segment s)
	{
		return DistanceSquaredTo(in s);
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
