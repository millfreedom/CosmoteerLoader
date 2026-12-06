using System;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.Graphics;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.Performance;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;

namespace Halfling.Geometry;

/// <summary>
/// Represents a 4x4, 3-dimensional transformation matrix.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct Matrix : IEquatable<Matrix>, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
	/// <summary>
	/// A Matrix containing all zero values.
	/// </summary>
	public static readonly Matrix Zero = default;

	/// <summary>
	/// A Matrix containing the identity values such that a vector or Matrix multiplied
	/// with the Identity Matrix will produce an unchanged vector or Matrix.
	/// </summary>
	public static readonly Matrix Identity = new Matrix(1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f);

	/// <summary>
	/// A matrix that flips the Y axis.
	/// </summary>
	public static readonly Matrix YFlip = Scaling(1f, -1f);

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float XX;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float XY;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float XZ;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float XW;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float YX;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float YY;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float YZ;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float YW;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float ZX;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float ZY;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float ZZ;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float ZW;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float WX;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float WY;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float WZ;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float WW;

	/// <summary>
	/// Gets the first row of this Matrix as a Vector4.
	/// </summary>
	public readonly Vector4 RowX => new Vector4(XX, XY, XZ, XW);

	/// <summary>
	/// Gets the second row of this Matrix as a Vector4.
	/// </summary>
	public readonly Vector4 RowY => new Vector4(YX, YY, YZ, YW);

	/// <summary>
	/// Gets the third row of this Matrix as a Vector4.
	/// </summary>
	public readonly Vector4 RowZ => new Vector4(ZX, ZY, ZZ, ZW);

	/// <summary>
	/// Gets the fourth row of this Matrix as a Vector4.
	/// </summary>
	public readonly Vector4 RowW => new Vector4(WX, WY, WZ, WW);

	/// <summary>
	/// Gets the first column of this Matrix as a Vector4.
	/// </summary>
	public readonly Vector4 ColumnX => new Vector4(XX, YX, ZX, WZ);

	/// <summary>
	/// Gets the second column of this Matrix as a Vector4.
	/// </summary>
	public readonly Vector4 ColumnY => new Vector4(XY, YY, ZY, WY);

	/// <summary>
	/// Gets the third column of this Matrix as a Vector4.
	/// </summary>
	public readonly Vector4 ColumnZ => new Vector4(XZ, YZ, ZZ, WZ);

	/// <summary>
	/// Gets the fourth column of this Matrix as a Vector4.
	/// </summary>
	public readonly Vector4 ColumnW => new Vector4(XW, YW, ZW, WW);

	/// <summary>
	/// Gets or sets the value of the component at the specified indices.
	/// </summary>
	public float this[int i, int j]
	{
		readonly get
		{
			return i switch
			{
				0 => j switch
				{
					0 => XX, 
					1 => XY, 
					2 => XZ, 
					3 => XW, 
					_ => throw new ArgumentOutOfRangeException("j"), 
				}, 
				1 => j switch
				{
					0 => YX, 
					1 => YY, 
					2 => YZ, 
					3 => YW, 
					_ => throw new ArgumentOutOfRangeException("j"), 
				}, 
				2 => j switch
				{
					0 => ZX, 
					1 => ZY, 
					2 => ZZ, 
					3 => ZW, 
					_ => throw new ArgumentOutOfRangeException("j"), 
				}, 
				3 => j switch
				{
					0 => WX, 
					1 => WY, 
					2 => WZ, 
					3 => WW, 
					_ => throw new ArgumentOutOfRangeException("j"), 
				}, 
				_ => throw new ArgumentOutOfRangeException("i"), 
			};
		}
		set
		{
			switch (i)
			{
			case 0:
				switch (j)
				{
				case 0:
					XX = value;
					break;
				case 1:
					XY = value;
					break;
				case 2:
					XZ = value;
					break;
				case 3:
					XW = value;
					break;
				default:
					throw new ArgumentOutOfRangeException("j");
				}
				break;
			case 1:
				switch (j)
				{
				case 0:
					YX = value;
					break;
				case 1:
					YY = value;
					break;
				case 2:
					YZ = value;
					break;
				case 3:
					YW = value;
					break;
				default:
					throw new ArgumentOutOfRangeException("j");
				}
				break;
			case 2:
				switch (j)
				{
				case 0:
					ZX = value;
					break;
				case 1:
					ZY = value;
					break;
				case 2:
					ZZ = value;
					break;
				case 3:
					ZW = value;
					break;
				default:
					throw new ArgumentOutOfRangeException("j");
				}
				break;
			case 3:
				switch (j)
				{
				case 0:
					WX = value;
					break;
				case 1:
					WY = value;
					break;
				case 2:
					WZ = value;
					break;
				case 3:
					WW = value;
					break;
				default:
					throw new ArgumentOutOfRangeException("j");
				}
				break;
			default:
				throw new ArgumentOutOfRangeException("i");
			}
		}
	}

	/// <summary>
	/// Creates a new Matrix with the specified initial values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Matrix(float xx, float xy, float xz, float xw, float yx, float yy, float yz, float yw, float zx, float zy, float zz, float zw, float wx, float wy, float wz, float ww)
	{
		XX = xx;
		XY = xy;
		XZ = xz;
		XW = xw;
		YX = yx;
		YY = yy;
		YZ = yz;
		YW = yw;
		ZX = zx;
		ZY = zy;
		ZZ = zz;
		ZW = zw;
		WX = wx;
		WY = wy;
		WZ = wz;
		WW = ww;
	}

	/// <summary>
	/// Creates a new Matrix with the specified rows.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Matrix(in Vector4 rowX, in Vector4 rowY, in Vector4 rowZ, in Vector4 rowW)
	{
		XX = rowX.X;
		XY = rowX.Y;
		XZ = rowX.Z;
		XW = rowX.W;
		YX = rowY.X;
		YY = rowY.Y;
		YZ = rowY.Z;
		YW = rowY.W;
		ZX = rowZ.X;
		ZY = rowZ.Y;
		ZZ = rowZ.Z;
		ZW = rowZ.W;
		WX = rowW.X;
		WY = rowW.Y;
		WZ = rowW.Z;
		WW = rowW.W;
	}

	/// <summary>
	/// Creates a new Matrix whose values are initialized to those in the specified array.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Matrix(float[,] array)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		if (array.GetLength(0) != 4 || array.GetLength(1) != 4)
		{
			throw new ArgumentException("Width and height of array must both be 4.", "array");
		}
		XX = array[0, 0];
		XY = array[0, 1];
		XZ = array[0, 2];
		XW = array[0, 3];
		YX = array[1, 0];
		YY = array[1, 1];
		YZ = array[1, 2];
		YW = array[1, 3];
		ZX = array[2, 0];
		ZY = array[2, 1];
		ZZ = array[2, 2];
		ZW = array[2, 3];
		WX = array[3, 0];
		WY = array[3, 1];
		WZ = array[3, 2];
		WW = array[3, 3];
	}

	/// <summary>
	/// Creates a new Matrix whose values are initialized to those in the specified array.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Matrix(Fast2DArray<float> array)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		if (array.Width != 4 || array.Height != 4)
		{
			throw new ArgumentException("Width and height of array must both be 4.", "array");
		}
		XX = array[0, 0];
		XY = array[0, 1];
		XZ = array[0, 2];
		XW = array[0, 3];
		YX = array[1, 0];
		YY = array[1, 1];
		YZ = array[1, 2];
		YW = array[1, 3];
		ZX = array[2, 0];
		ZY = array[2, 1];
		ZZ = array[2, 2];
		ZW = array[2, 3];
		WX = array[3, 0];
		WY = array[3, 1];
		WZ = array[3, 2];
		WW = array[3, 3];
	}

	/// <summary>
	/// Deconstructs this Matrix into its constituent values.
	/// </summary>
	public readonly void Deconstruct(out float xx, out float xy, out float xz, out float xw, out float yx, out float yy, out float yz, out float yw, out float zx, out float zy, out float zz, out float zw, out float wx, out float wy, out float wz, out float ww)
	{
		xx = XX;
		xy = XY;
		xz = XZ;
		xw = XW;
		yx = YX;
		yy = YY;
		yz = YZ;
		yw = YW;
		zx = ZX;
		zy = ZY;
		zz = ZZ;
		zw = ZW;
		wx = WX;
		wy = WY;
		wz = WZ;
		ww = WW;
	}

	/// <summary>
	/// Deconstructs this Matrix into its constituent rows.
	/// </summary>
	public readonly void Deconstruct(out Vector4 rowX, out Vector4 rowY, out Vector4 rowZ, out Vector4 rowW)
	{
		rowX = RowX;
		rowY = RowY;
		rowZ = RowZ;
		rowW = RowW;
	}

	/// <summary>
	/// Returns whether this Matrix is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Matrix m)
		{
			return Equals(in m);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Matrix is equal to the specified Matrix.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Matrix m)
	{
		if (XX.Equals(m.XX) && XY.Equals(m.XY) && XZ.Equals(m.XZ) && XW.Equals(m.XW) && YX.Equals(m.YX) && YY.Equals(m.YY) && YZ.Equals(m.YZ) && YW.Equals(m.YW) && ZX.Equals(m.ZX) && ZY.Equals(m.ZY) && ZZ.Equals(m.ZZ) && ZW.Equals(m.ZW) && WX.Equals(m.WX) && WY.Equals(m.WY) && WZ.Equals(m.WZ))
		{
			return WW.Equals(m.WW);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Matrix is equal to the specified Matrix.
	/// </summary>
	bool IEquatable<Matrix>.Equals(Matrix other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Gets the hash code for this Matrix.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + XX.GetHashCode();
		hash = hash * 23 + XY.GetHashCode();
		hash = hash * 23 + XZ.GetHashCode();
		hash = hash * 23 + XW.GetHashCode();
		hash = hash * 23 + YX.GetHashCode();
		hash = hash * 23 + YY.GetHashCode();
		hash = hash * 23 + YZ.GetHashCode();
		hash = hash * 23 + YW.GetHashCode();
		hash = hash * 23 + ZX.GetHashCode();
		hash = hash * 23 + ZY.GetHashCode();
		hash = hash * 23 + ZZ.GetHashCode();
		hash = hash * 23 + ZW.GetHashCode();
		hash = hash * 23 + WX.GetHashCode();
		hash = hash * 23 + WY.GetHashCode();
		hash = hash * 23 + WZ.GetHashCode();
		return hash * 23 + WW.GetHashCode();
	}

	/// <summary>
	/// Transforms the specified shape by this Matrix and returns the result.
	/// </summary>
	public readonly T TransformShape<T>(in T shape) where T : IShape
	{
		Type t = typeof(T);
		if (t == typeof(Vector2))
		{
			ref Vector2 point2d = ref Unsafe.As<T, Vector2>(ref Unsafe.AsRef(in shape));
			point2d = TransformPoint(in point2d);
		}
		else if (t == typeof(Vector3))
		{
			ref Vector3 point3d = ref Unsafe.As<T, Vector3>(ref Unsafe.AsRef(in shape));
			point3d = TransformPoint(in point3d);
		}
		else if (t == typeof(Vector4))
		{
			ref Vector4 point4d = ref Unsafe.As<T, Vector4>(ref Unsafe.AsRef(in shape));
			point4d = TransformPoint(in point4d);
		}
		else if (t == typeof(Segment))
		{
			ref Segment segment = ref Unsafe.As<T, Segment>(ref Unsafe.AsRef(in shape));
			segment = TransformSegment(in segment);
		}
		else if (t == typeof(Ray))
		{
			ref Ray ray = ref Unsafe.As<T, Ray>(ref Unsafe.AsRef(in shape));
			ray = TransformRay(in ray);
		}
		else if (t == typeof(Line))
		{
			ref Line line = ref Unsafe.As<T, Line>(ref Unsafe.AsRef(in shape));
			line = TransformLine(in line);
		}
		else if (t == typeof(Circle))
		{
			ref Circle circle = ref Unsafe.As<T, Circle>(ref Unsafe.AsRef(in shape));
			circle = TransformCircle(in circle);
		}
		else if (t == typeof(Sector))
		{
			ref Sector sector = ref Unsafe.As<T, Sector>(ref Unsafe.AsRef(in shape));
			sector = TransformSector(in sector);
		}
		else if (t == typeof(Rect))
		{
			ref Rect rect = ref Unsafe.As<T, Rect>(ref Unsafe.AsRef(in shape));
			rect = TransformRect(in rect);
		}
		else
		{
			if (!(t == typeof(RotRect)))
			{
				throw new NotSupportedException("Transform type not supported.");
			}
			ref RotRect rotRect = ref Unsafe.As<T, RotRect>(ref Unsafe.AsRef(in shape));
			rotRect = TransformRotRect(in rotRect);
		}
		return shape;
	}

	/// <summary>
	/// Transforms the specified point Vector4 by this Matrix without any perspective divide.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector4 TransformPoint(in Vector4 point)
	{
		return new Vector4(XX * point.X + XY * point.Y + XZ * point.Z + XW * point.W, YX * point.X + YY * point.Y + YZ * point.Z + YW * point.W, ZX * point.X + ZY * point.Y + ZZ * point.Z + ZW * point.W, WX * point.X + WY * point.Y + WZ * point.Z + WW * point.W);
	}

	/// <summary>
	/// Transforms the specified point Vector4 by this Matrix including a perspective divide after transformation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector4 TransformPointW(in Vector4 point)
	{
		Vector4 ret = new Vector4(XX * point.X + XY * point.Y + XZ * point.Z + XW * point.W, YX * point.X + YY * point.Y + YZ * point.Z + YW * point.W, ZX * point.X + ZY * point.Y + ZZ * point.Z + ZW * point.W, WX * point.X + WY * point.Y + WZ * point.Z + WW * point.W);
		ret /= ret.W;
		return ret;
	}

	/// <summary>
	/// Transforms the specified point Vector3 by this Matrix without any perspective divide.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector3 TransformPoint(in Vector3 point)
	{
		return new Vector3(XX * point.X + XY * point.Y + XZ * point.Z + XW, YX * point.X + YY * point.Y + YZ * point.Z + YW, ZX * point.X + ZY * point.Y + ZZ * point.Z + ZW);
	}

	/// <summary>
	/// Transforms the specified point Vector3 by this Matrix including a perspective divide after transformation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector3 TransformPointW(in Vector3 point)
	{
		Vector3 ret = new Vector3(XX * point.X + XY * point.Y + XZ * point.Z + XW, YX * point.X + YY * point.Y + YZ * point.Z + YW, ZX * point.X + ZY * point.Y + ZZ * point.Z + ZW);
		float w = WX * point.X + WY * point.Y + WZ * point.Z + WW;
		ret /= w;
		return ret;
	}

	/// <summary>
	/// Transforms the specified offset Vector3 by this Matrix.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector3 TransformOffset(in Vector3 offset)
	{
		return new Vector3(XX * offset.X + XY * offset.Y + XZ * offset.Z, YX * offset.X + YY * offset.Y + YZ * offset.Z, ZX * offset.X + ZY * offset.Y + ZZ * offset.Z);
	}

	/// <summary>
	/// Transforms the specified point Vector2 by this Matrix without any perspective divide.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 TransformPoint(in Vector2 point)
	{
		return new Vector2(XX * point.X + XY * point.Y + XW, YX * point.X + YY * point.Y + YW);
	}

	/// <summary>
	/// Transforms the specified point Vector2 by this Matrix including a perspective divide after transformation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 TransformPointW(in Vector2 point)
	{
		Vector2 ret = new Vector2(XX * point.X + XY * point.Y + XW, YX * point.X + YY * point.Y + YW);
		float w = WX * point.X + WY * point.Y + WW;
		ret /= w;
		return ret;
	}

	/// <summary>
	/// Transforms the specified offset Vector2 by this Matrix and returns the result.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 TransformOffset(in Vector2 offset)
	{
		return new Vector2(XX * offset.X + XY * offset.Y, YX * offset.X + YY * offset.Y);
	}

	/// <summary>
	/// Transforms the specified Segment by this Matrix and returns the result.
	/// </summary>
	public readonly Segment TransformSegment(in Segment seg)
	{
		return new Segment(TransformPoint(in seg.Point1), TransformPoint(in seg.Point2));
	}

	/// <summary>
	/// Transforms the specified Ray by this Matrix and returns the result.
	/// </summary>
	public readonly Ray TransformRay(in Ray ray)
	{
		return new Ray(TransformPoint(in ray.Point1), TransformPoint(in ray.Point2));
	}

	/// <summary>
	/// Transforms the specified Line by this Matrix and returns the result.
	/// </summary>
	public readonly Line TransformLine(in Line line)
	{
		return new Line(TransformPoint(in line.Point1), TransformPoint(in line.Point2));
	}

	/// <summary>
	/// Transforms the specified Circle by this Matrix and returns the result.
	/// If scaling by this Matrix is not uniform then the result is undefined.
	/// </summary>
	public readonly Circle TransformCircle(in Circle circle)
	{
		return new Circle(TransformPoint(in circle.Center), TransformOffset(new Vector2(circle.Radius, 0f)).Length);
	}

	/// <summary>
	/// Transforms the specified Sector by this Matrix and returns the result.
	/// If scaling by this Matrix is not uniform then the result is undefined.
	/// </summary>
	public readonly Sector TransformSector(in Sector sector)
	{
		return new Sector(TransformCircle(in sector.Circle), TransformArc(in sector.Arc));
	}

	/// <summary>
	/// Transforms the specified Rect by this Matrix and returns the result.
	/// If the transformation includes rotation then the result is undefined.
	/// </summary>
	public readonly Rect TransformRect(in Rect rect)
	{
		return Rect.BoundPoints(TransformPoint(rect.TopLeftCorner), TransformPoint(rect.TopRightCorner), TransformPoint(rect.BottomLeftCorner), TransformPoint(rect.BottomRightCorner));
	}

	/// <summary>
	/// Transforms the specified RotRect by this Matrix and returns the result.
	/// If the transformation includes non-uniform scaling then the result is undefined.
	/// </summary>
	public readonly RotRect TransformRotRect(in RotRect rr)
	{
		Vector2 p1 = TransformPoint(rr.Corner1);
		Vector2 p2 = TransformPoint(rr.Corner2);
		Vector2 p3 = TransformPoint(rr.Corner3);
		float width = p1.DistanceTo(in p2);
		float height = p1.DistanceTo(in p3);
		Direction rot = ((width >= height) ? p1.DirectionTo(in p2) : (p1.DirectionTo(in p3) - Angle.Ninety));
		return new RotRect(p1.X, p1.Y, width, height, rot);
	}

	/// <summary>
	/// Transforms the specified Direction by this Matrix and returns the result.
	/// Scaling and translation will have no effect.
	/// </summary>
	public readonly Direction TransformDirection(Direction dir)
	{
		return TransformOffset(Vector2.FromAngle(dir)).Direction;
	}

	/// <summary>
	/// Transforms the specified Arc by this Matrix and returns the result.
	/// Scaling and translation will have no effect.
	/// </summary>
	public readonly Arc TransformArc(in Arc arc)
	{
		return new Arc(TransformDirection(arc.NearEdge), arc.Width);
	}

	/// <summary>
	/// Converts this Matrix to a 4x4 array of floats.
	/// </summary>
	public readonly float[,] ToArray()
	{
		return new float[4, 4]
		{
			{ XX, XY, XZ, XW },
			{ YX, YY, YZ, YW },
			{ ZX, ZY, ZZ, ZW },
			{ WX, WY, WZ, WW }
		};
	}

	/// <summary>
	/// Converts this Matrix to a 4x4 Fast2DArray of floats.
	/// </summary>
	public readonly Fast2DArray<float> ToFast2DArray()
	{
		Fast2DArray<float> ret = new Fast2DArray<float>(4, 4);
		ret[0, 0] = XX;
		ret[0, 1] = XY;
		ret[0, 2] = XZ;
		ret[0, 3] = XW;
		ret[1, 0] = YX;
		ret[1, 1] = YY;
		ret[1, 2] = YZ;
		ret[1, 3] = YW;
		ret[2, 0] = ZX;
		ret[2, 1] = ZY;
		ret[2, 2] = ZZ;
		ret[2, 3] = ZW;
		ret[3, 0] = WX;
		ret[3, 1] = WY;
		ret[3, 2] = WZ;
		ret[3, 3] = WW;
		return ret;
	}

	/// <summary>
	/// Transposes this Matrix and returns the resulting Matrix.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Matrix Transpose()
	{
		return new Matrix(XX, YX, ZX, WX, XY, YY, ZY, WY, XZ, YZ, ZZ, WZ, XW, YW, ZW, WW);
	}

	/// <summary>
	/// Inverts this Matrix and returns the resulting Matrix.
	/// </summary>
	public readonly Matrix Invert()
	{
		float det1 = XX * YY - XY * YX;
		float det2 = XX * YZ - XZ * YX;
		float det3 = XX * YW - XW * YX;
		float det4 = XY * YZ - XZ * YY;
		float det5 = XY * YW - XW * YY;
		float det6 = XZ * YW - XW * YZ;
		float det7 = ZX * WY - ZY * WX;
		float det8 = ZX * WZ - ZZ * WX;
		float det9 = ZX * WW - ZW * WX;
		float det10 = ZY * WZ - ZZ * WY;
		float det11 = ZY * WW - ZW * WY;
		float det12 = ZZ * WW - ZW * WZ;
		float detMatrix = det1 * det12 - det2 * det11 + det3 * det10 + det4 * det9 - det5 * det8 + det6 * det7;
		float invDetMatrix = 1f / detMatrix;
		return new Matrix((YY * det12 - YZ * det11 + YW * det10) * invDetMatrix, ((0f - XY) * det12 + XZ * det11 - XW * det10) * invDetMatrix, (WY * det6 - WZ * det5 + WW * det4) * invDetMatrix, ((0f - ZY) * det6 + ZZ * det5 - ZW * det4) * invDetMatrix, ((0f - YX) * det12 + YZ * det9 - YW * det8) * invDetMatrix, (XX * det12 - XZ * det9 + XW * det8) * invDetMatrix, ((0f - WX) * det6 + WZ * det3 - WW * det2) * invDetMatrix, (ZX * det6 - ZZ * det3 + ZW * det2) * invDetMatrix, (YX * det11 - YY * det9 + YW * det7) * invDetMatrix, ((0f - XX) * det11 + XY * det9 - XW * det7) * invDetMatrix, (WX * det5 - WY * det3 + WW * det1) * invDetMatrix, ((0f - ZX) * det5 + ZY * det3 - ZW * det1) * invDetMatrix, ((0f - YX) * det10 + YY * det8 - YZ * det7) * invDetMatrix, (XX * det10 - XY * det8 + XZ * det7) * invDetMatrix, ((0f - WX) * det4 + WY * det2 - WZ * det1) * invDetMatrix, (ZX * det4 - ZY * det2 + ZZ * det1) * invDetMatrix);
	}

	/// <summary>
	/// Returns the determinant of this Matrix.
	/// </summary>
	public readonly float GetDeterminant()
	{
		float minor1 = ZX * WY - ZY * WX;
		float minor2 = ZX * WZ - ZZ * WX;
		float minor3 = ZX * WW - ZW * WX;
		float minor4 = ZY * WZ - ZZ * WY;
		float minor5 = ZY * WW - ZW * WY;
		float minor6 = ZZ * WW - ZW * WZ;
		return XX * (YY * minor6 - YZ * minor5 + YW * minor4) - XY * (YX * minor6 - YZ * minor3 + YW * minor2) + XZ * (YX * minor5 - YY * minor3 + YW * minor1) - XW * (YX * minor4 - YY * minor2 + YZ * minor1);
	}

	/// <summary>
	/// Returns the string representation of this Matrix.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{XX}, {XY}, {XZ}, {XW},\n{YX}, {YY}, {YZ}, {YW},\n{ZX}, {ZY}, {ZZ}, {ZW},\n{WX}, {WY}, {WZ}, {WW}";
	}

	/// <summary>
	/// Returns the string representation of this Matrix using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{XX.ToString(format)}, {XY.ToString(format)}, {XZ.ToString(format)}, {XW.ToString(format)},\n{YX.ToString(format)}, {YY.ToString(format)}, {YZ.ToString(format)}, {YW.ToString(format)},\n{ZX.ToString(format)}, {ZY.ToString(format)}, {ZZ.ToString(format)}, {ZW.ToString(format)},\n{WX.ToString(format)}, {WY.ToString(format)}, {WZ.ToString(format)}, {WW.ToString(format)}";
	}

	/// <summary>
	/// Returns the string representation of this Matrix.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{XX.ToString(provider)}, {XY.ToString(provider)}, {XZ.ToString(provider)}, {XW.ToString(provider)},\n{YX.ToString(provider)}, {YY.ToString(provider)}, {YZ.ToString(provider)}, {YW.ToString(provider)},\n{ZX.ToString(provider)}, {ZY.ToString(provider)}, {ZZ.ToString(provider)}, {ZW.ToString(provider)},\n{WX.ToString(provider)}, {WY.ToString(provider)}, {WZ.ToString(provider)}, {WW.ToString(provider)}";
	}

	/// <summary>
	/// Returns the string representation of this Matrix using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{XX.ToString(format, provider)}, {XY.ToString(format, provider)}, {XZ.ToString(format, provider)}, {XW.ToString(format, provider)},\n{YX.ToString(format, provider)}, {YY.ToString(format, provider)}, {YZ.ToString(format, provider)}, {YW.ToString(format, provider)},\n{ZX.ToString(format, provider)}, {ZY.ToString(format, provider)}, {ZZ.ToString(format, provider)}, {ZW.ToString(format, provider)},\n{WX.ToString(format, provider)}, {WY.ToString(format, provider)}, {WZ.ToString(format, provider)}, {WW.ToString(format, provider)}";
	}

	/// <summary>
	/// Writes this object to the specified ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTListNode)
		{
			s.Write(node, ToArray(), WriteFlags.None, null, member);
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
		writer.Write(XX);
		writer.Write(XY);
		writer.Write(XZ);
		writer.Write(XW);
		writer.Write(YX);
		writer.Write(YY);
		writer.Write(YZ);
		writer.Write(YW);
		writer.Write(ZX);
		writer.Write(ZY);
		writer.Write(ZZ);
		writer.Write(ZW);
		writer.Write(WX);
		writer.Write(WY);
		writer.Write(WZ);
		writer.Write(WW);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	readonly void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write(XX);
		writer.Write(XY);
		writer.Write(XZ);
		writer.Write(XW);
		writer.Write(YX);
		writer.Write(YY);
		writer.Write(YZ);
		writer.Write(YW);
		writer.Write(ZX);
		writer.Write(ZY);
		writer.Write(ZZ);
		writer.Write(ZW);
		writer.Write(WX);
		writer.Write(WY);
		writer.Write(WZ);
		writer.Write(WW);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTListNode)
		{
			float[,] array = s.Read<float[,]>(source, ReadFlags.None, null, member);
			if (array.GetLength(0) != 4 || array.GetLength(1) != 4)
			{
				throw new DeserializeException("Cannot deserialize a Matrix from node at path " + source.PathAndPosWithFile + " because its width or height is not length 4.");
			}
			XX = array[0, 0];
			XY = array[0, 1];
			XZ = array[0, 2];
			XW = array[0, 3];
			YX = array[1, 0];
			YY = array[1, 1];
			YZ = array[1, 2];
			YW = array[1, 3];
			ZX = array[2, 0];
			ZY = array[2, 1];
			ZZ = array[2, 2];
			ZW = array[2, 3];
			WX = array[3, 0];
			WY = array[3, 1];
			WZ = array[3, 2];
			WW = array[3, 3];
		}
		else
		{
			s.ReflectiveRead(source, this, forceNoOption: false, null, member);
		}
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		XX = source.ReadSingle();
		XY = source.ReadSingle();
		XZ = source.ReadSingle();
		XW = source.ReadSingle();
		YX = source.ReadSingle();
		YY = source.ReadSingle();
		YZ = source.ReadSingle();
		YW = source.ReadSingle();
		ZX = source.ReadSingle();
		ZY = source.ReadSingle();
		ZZ = source.ReadSingle();
		ZW = source.ReadSingle();
		WX = source.ReadSingle();
		WY = source.ReadSingle();
		WZ = source.ReadSingle();
		WW = source.ReadSingle();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		XX = reader.ReadSingle();
		XY = reader.ReadSingle();
		XZ = reader.ReadSingle();
		XW = reader.ReadSingle();
		YX = reader.ReadSingle();
		YY = reader.ReadSingle();
		YZ = reader.ReadSingle();
		YW = reader.ReadSingle();
		ZX = reader.ReadSingle();
		ZY = reader.ReadSingle();
		ZZ = reader.ReadSingle();
		ZW = reader.ReadSingle();
		WX = reader.ReadSingle();
		WY = reader.ReadSingle();
		WZ = reader.ReadSingle();
		WW = reader.ReadSingle();
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	public static Matrix Lerp(in Matrix from, in Matrix to, float t)
	{
		float t2 = t;
		t2 = Mathx.Min(Mathx.Max(t2, 0f), 1f);
		return new Matrix(from.XX + (to.XX - from.XX) * t2, from.XY + (to.XY - from.XY) * t2, from.XZ + (to.XZ - from.XZ) * t2, from.XW + (to.XW - from.XW) * t2, from.YX + (to.YX - from.YX) * t2, from.YY + (to.YY - from.YY) * t2, from.YZ + (to.YZ - from.YZ) * t2, from.YW + (to.YW - from.YW) * t2, from.ZX + (to.ZX - from.ZX) * t2, from.ZY + (to.ZY - from.ZY) * t2, from.ZZ + (to.ZZ - from.ZZ) * t2, from.ZW + (to.ZW - from.ZW) * t2, from.WX + (to.WX - from.WX) * t2, from.WY + (to.WY - from.WY) * t2, from.WZ + (to.WZ - from.WZ) * t2, from.WW + (to.WW - from.WW) * t2);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Matrix EaseIn(in Matrix from, in Matrix to, float t)
	{
		return new Matrix(Mathx.EaseIn(from.XX, to.XX, t), Mathx.EaseIn(from.XY, to.XY, t), Mathx.EaseIn(from.XZ, to.XZ, t), Mathx.EaseIn(from.XW, to.XW, t), Mathx.EaseIn(from.YX, to.YX, t), Mathx.EaseIn(from.YY, to.YY, t), Mathx.EaseIn(from.YZ, to.YZ, t), Mathx.EaseIn(from.YW, to.YW, t), Mathx.EaseIn(from.ZX, to.ZX, t), Mathx.EaseIn(from.ZY, to.ZY, t), Mathx.EaseIn(from.ZZ, to.ZZ, t), Mathx.EaseIn(from.ZW, to.ZW, t), Mathx.EaseIn(from.WX, to.WX, t), Mathx.EaseIn(from.WY, to.WY, t), Mathx.EaseIn(from.WZ, to.WZ, t), Mathx.EaseIn(from.WW, to.WW, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Matrix EaseOut(in Matrix from, in Matrix to, float t)
	{
		return new Matrix(Mathx.EaseOut(from.XX, to.XX, t), Mathx.EaseOut(from.XY, to.XY, t), Mathx.EaseOut(from.XZ, to.XZ, t), Mathx.EaseOut(from.XW, to.XW, t), Mathx.EaseOut(from.YX, to.YX, t), Mathx.EaseOut(from.YY, to.YY, t), Mathx.EaseOut(from.YZ, to.YZ, t), Mathx.EaseOut(from.YW, to.YW, t), Mathx.EaseOut(from.ZX, to.ZX, t), Mathx.EaseOut(from.ZY, to.ZY, t), Mathx.EaseOut(from.ZZ, to.ZZ, t), Mathx.EaseOut(from.ZW, to.ZW, t), Mathx.EaseOut(from.WX, to.WX, t), Mathx.EaseOut(from.WY, to.WY, t), Mathx.EaseOut(from.WZ, to.WZ, t), Mathx.EaseOut(from.WW, to.WW, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Matrix EaseInOut(in Matrix from, in Matrix to, float t)
	{
		return new Matrix(Mathx.EaseInOut(from.XX, to.XX, t), Mathx.EaseInOut(from.XY, to.XY, t), Mathx.EaseInOut(from.XZ, to.XZ, t), Mathx.EaseInOut(from.XW, to.XW, t), Mathx.EaseInOut(from.YX, to.YX, t), Mathx.EaseInOut(from.YY, to.YY, t), Mathx.EaseInOut(from.YZ, to.YZ, t), Mathx.EaseInOut(from.YW, to.YW, t), Mathx.EaseInOut(from.ZX, to.ZX, t), Mathx.EaseInOut(from.ZY, to.ZY, t), Mathx.EaseInOut(from.ZZ, to.ZZ, t), Mathx.EaseInOut(from.ZW, to.ZW, t), Mathx.EaseInOut(from.WX, to.WX, t), Mathx.EaseInOut(from.WY, to.WY, t), Mathx.EaseInOut(from.WZ, to.WZ, t), Mathx.EaseInOut(from.WW, to.WW, t));
	}

	/// <summary>
	/// Creates a translation Matrix using the specified offsets.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Translation(float x, float y, float z = 0f)
	{
		return new Matrix(1f, 0f, 0f, x, 0f, 1f, 0f, y, 0f, 0f, 1f, z, 0f, 0f, 0f, 1f);
	}

	/// <summary>
	/// Creates a translation Matrix using the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Translation(in Vector3 v)
	{
		return Translation(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Creates a translation Matrix using the specified Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Translation(in Vector2 v)
	{
		return Translation(v.X, v.Y);
	}

	/// <summary>
	/// Creates a scaling Matrix using the specified scales.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Scaling(float x, float y, float z = 1f)
	{
		return new Matrix(x, 0f, 0f, 0f, 0f, y, 0f, 0f, 0f, 0f, z, 0f, 0f, 0f, 0f, 1f);
	}

	/// <summary>
	/// Creates a scaling Matrix using the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Scaling(in Vector3 v)
	{
		return Scaling(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Creates a scaling Matrix using the specified Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Scaling(in Vector2 v)
	{
		return Scaling(v.X, v.Y);
	}

	/// <summary>
	/// Creates a Matrix that rotates around the Z axis.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix RotationZ(float radians)
	{
		Mathx.SinCos(radians, out var s, out var c);
		return new Matrix(c, 0f - s, 0f, 0f, s, c, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f);
	}

	/// <summary>
	/// Creates a Matrix that rotates around the Y axis.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix RotationY(float radians)
	{
		Mathx.SinCos(radians, out var s, out var c);
		return new Matrix(c, 0f, s, 0f, 0f, 1f, 0f, 0f, 0f - s, 0f, c, 0f, 0f, 0f, 0f, 1f);
	}

	/// <summary>
	/// Creates a Matrix that rotates around the X axis.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix RotationX(float radians)
	{
		Mathx.SinCos(radians, out var s, out var c);
		return new Matrix(1f, 0f, 0f, 0f, 0f, c, 0f - s, 0f, 0f, s, c, 0f, 0f, 0f, 0f, 1f);
	}

	/// <summary>
	/// Creates a rotation Matrix using the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Rotation(float x, float y, float z)
	{
		return RotationZ(z) * RotationY(y) * RotationX(x);
	}

	/// <summary>
	/// Creates a rotation Matrix using the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Rotation(in Vector3 v)
	{
		return Rotation(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Creates a perspective Matrix using the specified distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Perspective(float d)
	{
		float wz = (float.IsInfinity(d) ? 0f : (1f / d));
		return new Matrix(1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, wz, 0f);
	}

	/// <summary>
	/// Creates a transformation Matrix using the specified transforms.
	/// </summary>
	/// <param name="scaling">Factor by which coordinates will be scaled.</param>
	/// <param name="rotationCenter">Center around which coordinates will be rotated.</param>
	/// <param name="rotation">Angles by which coordinates will be rotated.</param>
	/// <param name="translation">Distances by which coordinates will be translated.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Transformation3D(in Vector3 scaling, in Vector3 rotationCenter, in Vector3 rotation, in Vector3 translation)
	{
		return Translation(rotationCenter + translation) * Rotation(in rotation) * Translation(-rotationCenter) * Scaling(in scaling);
	}

	/// <summary>
	/// Creates a transformation Matrix using the specified transforms.
	/// </summary>
	/// <param name="scaling">Factor by which coordinates will be scaled.</param>
	/// <param name="rotation">Angles by which coordinates will be rotated.</param>
	/// <param name="translation">Distances by which coordinates will be translated.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Transformation3D(in Vector3 scaling, in Vector3 rotation, in Vector3 translation)
	{
		return Translation(in translation) * Rotation(in rotation) * Scaling(in scaling);
	}

	/// <summary>
	/// Creates an inverse transformation Matrix using the specified transforms.
	/// </summary>
	/// <param name="scaling">Inverse of the factor by which coordinates will be scaled.</param>
	/// <param name="rotationCenter">Center around which coordinates will be rotated.</param>
	/// <param name="rotation">Inverse of the angles by which coordinates will be rotated.</param>
	/// <param name="translation">Inverse of the distances by which coordinates will be translated.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix InverseTransformation3D(in Vector3 scaling, in Vector3 rotationCenter, in Vector3 rotation, in Vector3 translation)
	{
		return Scaling(1f / scaling) * Translation(in rotationCenter) * Rotation(-rotation) * Translation(-rotationCenter - translation);
	}

	/// <summary>
	/// Creates an inverse transformation Matrix using the specified transforms.
	/// </summary>
	/// <param name="scaling">Inverse of the factor by which coordinates will be scaled.</param>
	/// <param name="rotation">Inverse of the angles by which coordinates will be rotated.</param>
	/// <param name="translation">Inverse of the distances by which coordinates will be translated.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix InverseTransformation3D(in Vector3 scaling, in Vector3 rotation, in Vector3 translation)
	{
		return Scaling(1f / scaling) * Rotation(-rotation) * Translation(-translation);
	}

	/// <summary>
	/// Creates a transformation Matrix using the specified transforms.
	/// </summary>
	/// <param name="scaling">Factor by which coordinates will be scaled.</param>
	/// <param name="rotationCenter">Center around which coordinates will be rotated.</param>
	/// <param name="rotation">Angle by which coordinates will be rotated.</param>
	/// <param name="translation">Distances by which coordinates will be translated.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Transformation2D(in Vector2 scaling, in Vector2 rotationCenter, float rotation, in Vector2 translation)
	{
		return Translation(rotationCenter + translation) * RotationZ(rotation) * Translation(-rotationCenter) * Scaling(in scaling);
	}

	/// <summary>
	/// Creates a transformation Matrix using the specified transforms.
	/// </summary>
	/// <param name="scaling">Factor by which coordinates will be scaled.</param>
	/// <param name="rotation">Angle by which coordinates will be rotated.</param>
	/// <param name="translation">Distances by which coordinates will be translated.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix Transformation2D(in Vector2 scaling, float rotation, in Vector2 translation)
	{
		return Translation(in translation) * RotationZ(rotation) * Scaling(in scaling);
	}

	/// <summary>
	/// Creates an inverse transformation Matrix using the specified transforms.
	/// </summary>
	/// <param name="scaling">Inverse of the factor by which coordinates will be scaled.</param>
	/// <param name="rotationCenter">Center around which coordinates will be rotated.</param>
	/// <param name="rotation">Inverse of the angle by which coordinates will be rotated.</param>
	/// <param name="translation">Inverse of the distances by which coordinates will be translated.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix InverseTransformation2D(in Vector2 scaling, in Vector2 rotationCenter, float rotation, in Vector2 translation)
	{
		return Scaling(1f / scaling) * Translation(in rotationCenter) * RotationZ(0f - rotation) * Translation(-rotationCenter - translation);
	}

	/// <summary>
	/// Creates an inverse transformation Matrix using the specified transforms.
	/// </summary>
	/// <param name="scaling">Inverse of the factor by which coordinates will be scaled.</param>
	/// <param name="rotation">Inverse of the angle by which coordinates will be rotated.</param>
	/// <param name="translation">Inverse of the distances by which coordinates will be translated.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix InverseTransformation2D(in Vector2 scaling, float rotation, in Vector2 translation)
	{
		return Scaling(1f / scaling) * RotationZ(0f - rotation) * Translation(-translation);
	}

	/// <summary>
	/// Creates a view Matrix using the specified transforms.
	/// </summary>
	/// <param name="rotation">Angles by which coordinates will be rotated in the opposite directions.</param>
	/// <param name="translation">Distances by which coordinates will be translated in the opposite directions.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix View3D(in Vector3 rotation, in Vector3 translation)
	{
		return Rotation(-rotation) * Translation(-translation);
	}

	/// <summary>
	/// Creates a view Matrix using the specified transforms.
	/// </summary>
	/// <param name="rotation">Angle by which coordinates will be rotated in the opposite direction.</param>
	/// <param name="translation">Distances by which coordinates will be translated in the opposite directions.</param>
	public static Matrix View2D(float rotation, in Vector2 translation)
	{
		return RotationZ(0f - rotation) * Translation(-translation);
	}

	/// <summary>
	/// Creates a perspective projection Matrix.
	/// </summary>
	/// <param name="viewWidth">Width of the viewing area.</param>
	/// <param name="viewHeight">Height of the viewing area.</param>
	/// <param name="near">Distance of the near plane.</param>
	/// <param name="far">Distance of the far plane.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix ProjectionPerspective(float viewWidth, float viewHeight, float near, float far)
	{
		float w = 2f * near / viewWidth;
		float h = 2f * near / viewHeight;
		float q = far / (far - near);
		return new Matrix(w, 0f, 0f, 0f, 0f, h, 0f, 0f, 0f, 0f, q, (0f - q) * near, 0f, 0f, 1f, 0f);
	}

	/// <summary>
	/// Creates an orthographic projection Matrix.
	/// </summary>
	/// <param name="width">Width of the viewing area.</param>
	/// <param name="height">Height of the viewing area.</param>
	/// <param name="depth">Depth of the viewing area.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix ProjectionOrthographic(float width, float height, float depth = 1f)
	{
		return Translation(-1f, 1f) * Scaling(2f / width, -2f / height, 1f / depth);
	}

	/// <summary>
	/// Creates an orthographic projection matrix whose width and height matches the
	/// width and height of the current Viewport of the specified GraphicsManager.
	/// </summary>
	/// <param name="depth">Depth of the viewing area.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix ProjectionOrthographic(GraphicsManager gfx, float depth = 1f)
	{
		IntVector2 curViewportSize = gfx.CurrentViewportSize;
		return ProjectionOrthographic(curViewportSize.X, curViewportSize.Y, depth);
	}

	/// <summary>
	/// Creates an orthographic projection matrix.
	/// </summary>
	/// <param name="screenWidth">The width of the screen in pixels.</param>
	/// <param name="screenHeight">The height of the screen in pixels.</param>
	/// <param name="scale">World-space scale of the larger of the width and height dimensions.</param>
	/// <param name="depth">Depth of the viewing area.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix ProjectionScaledOrthographic(int screenWidth, int screenHeight, float scale, float depth = 1f)
	{
		float width = screenWidth;
		float height = screenHeight;
		if (width > height)
		{
			return ProjectionOrthographic(scale, height / width * scale, depth);
		}
		return ProjectionOrthographic(width / height * scale, scale, depth);
	}

	/// <summary>
	/// Creates an orthographic projection matrix whose width and height matches the
	/// width and height of the current Viewport of the specified GraphicsManager.
	/// </summary>
	/// <param name="scale">World-space scale of the larger of the width and height dimensions.</param>
	/// <param name="depth">Depth of the viewing area.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix ProjectionScaledOrthographic(GraphicsManager gfx, float scale, float depth = 1f)
	{
		IntVector2 curViewportSize = gfx.CurrentViewportSize;
		return ProjectionScaledOrthographic(curViewportSize.X, curViewportSize.Y, scale, depth);
	}

	/// <summary>
	/// Sums the specified Matrices and returns the result.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix operator +(in Matrix m1, in Matrix m2)
	{
		return new Matrix(m1.XX + m2.XX, m1.XY + m2.XY, m1.XZ + m2.XZ, m1.XW + m2.XW, m1.YX + m2.YX, m1.YY + m2.YY, m1.YZ + m2.YZ, m1.YW + m2.YW, m1.ZX + m2.ZX, m1.ZY + m2.ZY, m1.ZZ + m2.ZZ, m1.ZW + m2.ZW, m1.WX + m2.WX, m1.WY + m2.WY, m1.WZ + m2.WZ, m1.WW + m2.WW);
	}

	/// <summary>
	/// Subtracts m2 from m1 and returns the result.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix operator -(in Matrix m1, in Matrix m2)
	{
		return new Matrix(m1.XX - m2.XX, m1.XY - m2.XY, m1.XZ - m2.XZ, m1.XW - m2.XW, m1.YX - m2.YX, m1.YY - m2.YY, m1.YZ - m2.YZ, m1.YW - m2.YW, m1.ZX - m2.ZX, m1.ZY - m2.ZY, m1.ZZ - m2.ZZ, m1.ZW - m2.ZW, m1.WX - m2.WX, m1.WY - m2.WY, m1.WZ - m2.WZ, m1.WW - m2.WW);
	}

	/// <summary>
	/// Returns the negation of the specified matrix.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix operator -(in Matrix m)
	{
		return new Matrix(0f - m.XX, 0f - m.XY, 0f - m.XZ, 0f - m.XW, 0f - m.YX, 0f - m.YY, 0f - m.YZ, 0f - m.YW, 0f - m.ZX, 0f - m.ZY, 0f - m.ZZ, 0f - m.ZW, 0f - m.WX, 0f - m.WY, 0f - m.WZ, 0f - m.WW);
	}

	/// <summary>
	/// Multiplies the specified Matrices and returns the result.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix operator *(in Matrix m1, in Matrix m2)
	{
		return new Matrix(m1.XX * m2.XX + m1.XY * m2.YX + m1.XZ * m2.ZX + m1.XW * m2.WX, m1.XX * m2.XY + m1.XY * m2.YY + m1.XZ * m2.ZY + m1.XW * m2.WY, m1.XX * m2.XZ + m1.XY * m2.YZ + m1.XZ * m2.ZZ + m1.XW * m2.WZ, m1.XX * m2.XW + m1.XY * m2.YW + m1.XZ * m2.ZW + m1.XW * m2.WW, m1.YX * m2.XX + m1.YY * m2.YX + m1.YZ * m2.ZX + m1.YW * m2.WX, m1.YX * m2.XY + m1.YY * m2.YY + m1.YZ * m2.ZY + m1.YW * m2.WY, m1.YX * m2.XZ + m1.YY * m2.YZ + m1.YZ * m2.ZZ + m1.YW * m2.WZ, m1.YX * m2.XW + m1.YY * m2.YW + m1.YZ * m2.ZW + m1.YW * m2.WW, m1.ZX * m2.XX + m1.ZY * m2.YX + m1.ZZ * m2.ZX + m1.ZW * m2.WX, m1.ZX * m2.XY + m1.ZY * m2.YY + m1.ZZ * m2.ZY + m1.ZW * m2.WY, m1.ZX * m2.XZ + m1.ZY * m2.YZ + m1.ZZ * m2.ZZ + m1.ZW * m2.WZ, m1.ZX * m2.XW + m1.ZY * m2.YW + m1.ZZ * m2.ZW + m1.ZW * m2.WW, m1.WX * m2.XX + m1.WY * m2.YX + m1.WZ * m2.ZX + m1.WW * m2.WX, m1.WX * m2.XY + m1.WY * m2.YY + m1.WZ * m2.ZY + m1.WW * m2.WY, m1.WX * m2.XZ + m1.WY * m2.YZ + m1.WZ * m2.ZZ + m1.WW * m2.WZ, m1.WX * m2.XW + m1.WY * m2.YW + m1.WZ * m2.ZW + m1.WW * m2.WW);
	}

	/// <summary>
	/// Multiplies a Matrix by a scalar value and returns the result.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix operator *(in Matrix m1, float scalar)
	{
		return new Matrix(m1.XX * scalar, m1.XY * scalar, m1.XZ * scalar, m1.XW * scalar, m1.YX * scalar, m1.YY * scalar, m1.YZ * scalar, m1.YW * scalar, m1.ZX * scalar, m1.ZY * scalar, m1.ZZ * scalar, m1.ZW * scalar, m1.WX * scalar, m1.WY * scalar, m1.WZ * scalar, m1.WW * scalar);
	}

	/// <summary>
	/// Multiplies a Matrix by a scalar value and returns the result.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix operator *(float scalar, in Matrix m1)
	{
		return new Matrix(m1.XX * scalar, m1.XY * scalar, m1.XZ * scalar, m1.XW * scalar, m1.YX * scalar, m1.YY * scalar, m1.YZ * scalar, m1.YW * scalar, m1.ZX * scalar, m1.ZY * scalar, m1.ZZ * scalar, m1.ZW * scalar, m1.WX * scalar, m1.WY * scalar, m1.WZ * scalar, m1.WW * scalar);
	}

	/// <summary>
	/// Multiplies a Matrix by 1/divisor and returns the result.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Matrix operator /(in Matrix m1, float divisor)
	{
		float scalar = 1f / divisor;
		return new Matrix(m1.XX * scalar, m1.XY * scalar, m1.XZ * scalar, m1.XW * scalar, m1.YX * scalar, m1.YY * scalar, m1.YZ * scalar, m1.YW * scalar, m1.ZX * scalar, m1.ZY * scalar, m1.ZZ * scalar, m1.ZW * scalar, m1.WX * scalar, m1.WY * scalar, m1.WZ * scalar, m1.WW * scalar);
	}

	/// <summary>
	/// Returns whether the specified Matrices are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Matrix m1, in Matrix m2)
	{
		if (m1.XX == m2.XX && m1.XY == m2.XY && m1.XZ == m2.XZ && m1.XW == m2.XW && m1.YX == m2.YX && m1.YY == m2.YY && m1.YZ == m2.YZ && m1.YW == m2.YW && m1.ZX == m2.ZX && m1.ZY == m2.ZY && m1.ZZ == m2.ZZ && m1.ZW == m2.ZW && m1.WX == m2.WX && m1.WY == m2.WY && m1.WZ == m2.WZ)
		{
			return m1.WW == m2.WW;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Matrices are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Matrix m1, in Matrix m2)
	{
		if (m1.XX == m2.XX && m1.XY == m2.XY && m1.XZ == m2.XZ && m1.XW == m2.XW && m1.YX == m2.YX && m1.YY == m2.YY && m1.YZ == m2.YZ && m1.YW == m2.YW && m1.ZX == m2.ZX && m1.ZY == m2.ZY && m1.ZZ == m2.ZZ && m1.ZW == m2.ZW && m1.WX == m2.WX && m1.WY == m2.WY && m1.WZ == m2.WZ)
		{
			return m1.WW != m2.WW;
		}
		return true;
	}

	/// <summary>
	/// Implicitly converts the specified Matrix to a System.Numerics.Matrix4x4.
	/// </summary>
	/// <param name="m"></param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Matrix4x4(in Matrix m)
	{
		return Unsafe.As<Matrix, Matrix4x4>(ref Unsafe.AsRef(in m));
	}

	/// <summary>
	/// Implicitly converts the specified System.Numerics.Matrix4x4 to a Matrix.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Matrix(in Matrix4x4 m)
	{
		return Unsafe.As<Matrix4x4, Matrix>(ref Unsafe.AsRef(in m));
	}
}
