using System;
using System.Collections.Generic;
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
/// Stores a 3-dimensional point or displacement in space.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[GenerateSwizzles(new string[] { "X", "Y", "Z" }, "Vector2", new string[] { "X", "Y" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z" }, "Vector3", new string[] { "X", "Y", "Z" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z" }, "Vector4", new string[] { "X", "Y", "Z", "W" })]
public struct Vector3 : IShape, IShapeMethods<IShape>, IEquatable<Vector3>, IComparable, IComparable<Vector3>, IEditable, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>, IEqualityOperators<Vector3, Vector3, bool>, IAdditionOperators<Vector3, Vector3, Vector3>, ISubtractionOperators<Vector3, Vector3, Vector3>, IUnaryNegationOperators<Vector3, Vector3>, IMultiplyOperators<Vector3, Vector3, Vector3>, IDivisionOperators<Vector3, Vector3, Vector3>, IModulusOperators<Vector3, Vector3, Vector3>, IMultiplyOperators<Vector3, float, Vector3>, IDivisionOperators<Vector3, float, Vector3>, IModulusOperators<Vector3, float, Vector3>, IAdditiveIdentity<Vector3, Vector3>, IMultiplicativeIdentity<Vector3, Vector3>
{
	public static readonly Vector3 Zero = new Vector3(0f, 0f, 0f);

	public static readonly Vector3 Half = new Vector3(0.5f, 0.5f, 0.5f);

	public static readonly Vector3 One = new Vector3(1f, 1f, 1f);

	/// <summary>
	/// The System.Numerics.Vector3 that this Vector3 wraps.
	/// Generally, you should not need to access this directly.
	/// </summary>
	public System.Numerics.Vector3 InternalVector;

	static Vector3 IAdditiveIdentity<Vector3, Vector3>.AdditiveIdentity => Zero;

	static Vector3 IMultiplicativeIdentity<Vector3, Vector3>.MultiplicativeIdentity => One;

	/// <summary>
	/// Gets or sets the X (1st) component of this Vector3.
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
	/// Gets or sets the Y (2nd) component of this Vector3.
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
	/// Gets or sets the Z (3rd) component of this Vector3.
	/// </summary>
	[Serialize(InheritMember = true)]
	[PortableHash]
	public float Z
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return InternalVector.Z;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			InternalVector.Z = value;
		}
	}

	/// <summary>
	/// Gets the magnitude length of this Vector3.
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
	/// Gets the square of the magnitude length of this Vector3.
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
	/// Gets a Vector2 corresponding to the (X, X) components of this Vector3.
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
	/// Gets or sets a Vector2 corresponding to the (X, Y) components of this Vector3.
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
	/// Gets or sets a Vector2 corresponding to the (X, Z) components of this Vector3.
	/// </summary>
	public Vector2 XZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(X, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Z = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Vector2 corresponding to the (Y, X) components of this Vector3.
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
	/// Gets a Vector2 corresponding to the (Y, Y) components of this Vector3.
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
	/// Gets or sets a Vector2 corresponding to the (Y, Z) components of this Vector3.
	/// </summary>
	public Vector2 YZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(Y, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			Z = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Vector2 corresponding to the (Z, X) components of this Vector3.
	/// </summary>
	public Vector2 ZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(Z, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			X = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Vector2 corresponding to the (Z, Y) components of this Vector3.
	/// </summary>
	public Vector2 ZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(Z, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			Y = value.Y;
		}
	}

	/// <summary>
	/// Gets a Vector2 corresponding to the (Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector2 ZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector2(Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, X, X) components of this Vector3.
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
	/// Gets a Vector3 corresponding to the (X, X, Y) components of this Vector3.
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
	/// Gets a Vector3 corresponding to the (X, X, Z) components of this Vector3.
	/// </summary>
	public readonly Vector3 XXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(X, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, Y, X) components of this Vector3.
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
	/// Gets a Vector3 corresponding to the (X, Y, Y) components of this Vector3.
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
	/// Gets or sets a Vector3 corresponding to the (X, Y, Z) components of this Vector3.
	/// </summary>
	public Vector3 XYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(X, Y, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Y = value.Y;
			Z = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, Z, X) components of this Vector3.
	/// </summary>
	public readonly Vector3 XZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(X, Z, X);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (X, Z, Y) components of this Vector3.
	/// </summary>
	public Vector3 XZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(X, Z, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Z = value.Y;
			Y = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector3 XZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, X, X) components of this Vector3.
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
	/// Gets a Vector3 corresponding to the (Y, X, Y) components of this Vector3.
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
	/// Gets or sets a Vector3 corresponding to the (Y, X, Z) components of this Vector3.
	/// </summary>
	public Vector3 YXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Y, X, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			X = value.Y;
			Z = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, Y, X) components of this Vector3.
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
	/// Gets a Vector3 corresponding to the (Y, Y, Y) components of this Vector3.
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
	/// Gets a Vector3 corresponding to the (Y, Y, Z) components of this Vector3.
	/// </summary>
	public readonly Vector3 YYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (Y, Z, X) components of this Vector3.
	/// </summary>
	public Vector3 YZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Y, Z, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			Z = value.Y;
			X = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, Z, Y) components of this Vector3.
	/// </summary>
	public readonly Vector3 YZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector3 YZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Z, X, X) components of this Vector3.
	/// </summary>
	public readonly Vector3 ZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Z, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (Z, X, Y) components of this Vector3.
	/// </summary>
	public Vector3 ZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Z, X, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			X = value.Y;
			Y = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Z, X, Z) components of this Vector3.
	/// </summary>
	public readonly Vector3 ZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Z, X, Z);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (Z, Y, X) components of this Vector3.
	/// </summary>
	public Vector3 ZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Z, Y, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			Y = value.Y;
			X = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Z, Y, Y) components of this Vector3.
	/// </summary>
	public readonly Vector3 ZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Z, Y, Z) components of this Vector3.
	/// </summary>
	public readonly Vector3 ZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Z, Z, X) components of this Vector3.
	/// </summary>
	public readonly Vector3 ZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Z, Z, Y) components of this Vector3.
	/// </summary>
	public readonly Vector3 ZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Z, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector3 ZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, X, X) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (X, X, X, Y) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (X, X, X, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 XXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, Y, X) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (X, X, Y, Y) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (X, X, Y, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 XXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, Z, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 XXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, Z, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 XXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 XXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, X, X) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (X, Y, X, Y) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (X, Y, X, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 XYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, Y, X) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (X, Y, Y, Y) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (X, Y, Y, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 XYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, Z, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 XYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, Z, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 XYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 XYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, X, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 XZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, X, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 XZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, X, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 XZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, Y, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 XZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, Y, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 XZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, Y, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 XZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, Z, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 XZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, Z, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 XZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 XZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, X, X) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (Y, X, X, Y) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (Y, X, X, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 YXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, Y, X) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (Y, X, Y, Y) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (Y, X, Y, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 YXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, Z, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 YXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, Z, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 YXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 YXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, X, X) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (Y, Y, X, Y) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (Y, Y, X, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 YYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, Y, X) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (Y, Y, Y, Y) components of this Vector3.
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
	/// Gets a Vector4 corresponding to the (Y, Y, Y, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 YYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, Z, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 YYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, Z, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 YYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 YYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, X, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 YZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, X, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 YZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, X, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 YZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, Y, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 YZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, Y, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 YZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, Y, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 YZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, Z, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 YZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, Z, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 YZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 YZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, X, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, X, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, X, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, Y, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, Y, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, Y, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, Z, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, Z, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, X, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, X, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, X, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, Y, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, Y, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, Y, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, Z, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, Z, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, X, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, X, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, X, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, Y, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, Y, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, Y, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, Z, X) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, Z, Y) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, Z, Z) components of this Vector3.
	/// </summary>
	public readonly Vector4 ZZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, Z, Z);
		}
	}

	/// <summary>
	/// Creates a new Vector3 from the specified x, y, and z values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector3(float x, float y, float z)
	{
		InternalVector = new System.Numerics.Vector3(x, y, z);
	}

	/// <summary>
	/// Creates a new Vector3 with all X, Y, and Z components initialized to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector3(float xyz)
	{
		InternalVector = new System.Numerics.Vector3(xyz);
	}

	/// <summary>
	/// Creates a new Vector3 from the specified Vector2 and z values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector3(in Vector2 xy, float z)
	{
		InternalVector = new System.Numerics.Vector3(xy, z);
	}

	/// <summary>
	/// Creates a new Vector3 from the specified x and Vector2 values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector3(float x, in Vector2 yz)
	{
		InternalVector = new System.Numerics.Vector3(x, yz.X, yz.Y);
	}

	/// <summary>
	/// Creates a new Vector3 from the specified ReadOnlySpan of three float values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector3(in ReadOnlySpan<float> span)
	{
		InternalVector = new System.Numerics.Vector3(span);
	}

	/// <summary>
	/// Deconstructs this Vector3 into its component values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out float x, out float y, out float z)
	{
		x = X;
		y = Y;
		z = Z;
	}

	/// <summary>
	/// Returns whether this Vector3 is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Vector3 v)
		{
			return Equals(in v);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Vector3 is equal to the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Vector3 v)
	{
		return InternalVector.Equals(v.InternalVector);
	}

	/// <summary>
	/// Returns whether this Vector3 is equal to the specified Vector3.
	/// </summary>
	bool IEquatable<Vector3>.Equals(Vector3 v)
	{
		return Equals(in v);
	}

	/// <summary>
	/// Compares this Vector3 to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Vector3)obj);
	}

	/// <summary>
	/// Compares this Vector3 to the specified Vector3.
	/// </summary>
	public readonly int CompareTo(in Vector3 v)
	{
		int result = X.CompareTo(v.X);
		if (result != 0)
		{
			return result;
		}
		result = Y.CompareTo(v.Y);
		if (result != 0)
		{
			return result;
		}
		return Z.CompareTo(v.Z);
	}

	/// <summary>
	/// Compares this Vector3 to the specified Vector3.
	/// </summary>
	int IComparable<Vector3>.CompareTo(Vector3 v)
	{
		return CompareTo(in v);
	}

	/// <summary>
	/// Returns the hash code for this Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		return InternalVector.GetHashCode();
	}

	/// <summary>
	/// Returns whether this point Vector3 contains the specified shape.
	/// </summary>
	readonly bool IShapeMethods<IShape>.Contains(in IShape s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (s is Vector3 v)
		{
			return Equals(in v);
		}
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	readonly bool IShapeMethods<IShape>.ContainedBy(in IShape s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (s is Vector3 v)
		{
			return Equals(in v);
		}
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns whether this point Vector3 intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<IShape>.IntersectsWith(in IShape s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (s is Vector3 v)
		{
			return Equals(in v);
		}
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the shape resulting from the intersection between this point Vector3 and the specified shape,
	/// or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<IShape>.FindIntersection(in IShape s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (s is Vector3 v)
		{
			if (!Equals(in v))
			{
				return null;
			}
			return this;
		}
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the result of normalizing this Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector3 Normalize()
	{
		if (this != Zero)
		{
			return System.Numerics.Vector3.Normalize(InternalVector);
		}
		return this;
	}

	/// <summary>
	/// Returns the distance from this point Vector3 to the specified shape.
	/// </summary>
	public readonly float DistanceTo(in IShape s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (s is Vector3 v)
		{
			return DistanceTo(in v);
		}
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the distance squared from this point Vector3 to the specified shape.
	/// This can sometimes be faster than finding the regular distance to a shape.
	/// </summary>
	public readonly float DistanceSquaredTo(in IShape s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (s is Vector3 v)
		{
			return DistanceSquaredTo(in v);
		}
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the distance from this point Vector3 to the specified point Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Vector3 point)
	{
		return (this - point).Length;
	}

	/// <summary>
	/// Returns the distance squared from this point Vector3 to the specified point Vector3.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Vector3 point)
	{
		return (this - point).LengthSquared;
	}

	/// <summary>
	/// Returns the "manhattan" distance from this point Vector3 to the specified point Vector3,
	/// which is the distance travelled if you could only move along the axes and not diagonally.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float ManhattanDistanceTo(in Vector3 v)
	{
		System.Numerics.Vector3 abs = System.Numerics.Vector3.Abs(InternalVector - v.InternalVector);
		return abs.X + abs.Y + abs.Z;
	}

	/// <summary>
	/// Finds which of the specified Vector3s is closest to this Vector3.
	/// </summary>
	public readonly Vector3 FindClosest(in Vector3 a, in Vector3 b)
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
	/// Finds which of the specified Vector3s is closest to this Vector3.
	/// </summary>
	public readonly Vector3 FindClosest(in Vector3 a, in Vector3 b, params IEnumerable<Vector3> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		return FindClosest(FindClosest(in a, in b), FindClosest(points));
	}

	/// <summary>
	/// Finds which of the specified Vector3s is closest to this Vector3.
	/// </summary>
	public readonly Vector3 FindClosest(IEnumerable<Vector3> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		float curDistance = float.MaxValue;
		Vector3 curPoint = Zero;
		foreach (Vector3 point in points)
		{
			Vector3 p = point;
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
	/// Finds which of the specified Vector3s is farthest from this Vector3.
	/// </summary>
	public readonly Vector3 FindFarthest(in Vector3 a, in Vector3 b)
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
	/// Finds which of the specified Vector3s is farthest from this Vector3.
	/// </summary>
	public readonly Vector3 FindFarthest(params IEnumerable<Vector3> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		float curDistance = float.MinValue;
		Vector3 curPoint = Zero;
		foreach (Vector3 point in points)
		{
			Vector3 p = point;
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
	/// Returns the result of translating this Vector3 towards the specified vector by the specified distance.
	/// </summary>
	public readonly Vector3 TranslateToward(in Vector3 v, float distance)
	{
		Vector3 diff = v - this;
		if (distance >= 0f && diff.LengthSquared <= distance * distance)
		{
			return v;
		}
		return this + diff.Normalize() * distance;
	}

	/// <summary>
	/// Returns the vector projection of this Vector3 onto the specified Vector3.
	/// </summary>
	public readonly Vector3 VectorProjectOnto(in Vector3 v)
	{
		float numer = Dot(in v);
		float denom = v.LengthSquared;
		return numer / denom * v;
	}

	/// <summary>
	/// Returns the scalar projection of this Vector3 onto the specified Vector3.
	/// </summary>
	public readonly float ScalarProjectOnto(in Vector3 v)
	{
		float numer = Dot(in v);
		float denom = v.Length;
		return numer / denom;
	}

	/// <summary>
	/// Returns the result of this Vector3 reflected about the specified normal.
	/// </summary>
	public readonly Vector3 Reflect(in Vector3 normal)
	{
		return System.Numerics.Vector3.Reflect(InternalVector, normal);
	}

	/// <summary>
	/// Returns the dot product of this Vector3 and the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float Dot(in Vector3 v)
	{
		return System.Numerics.Vector3.Dot(InternalVector, v.InternalVector);
	}

	/// <summary>
	/// Returns the cross product of this Vector3 and the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector3 Cross(in Vector3 v)
	{
		return System.Numerics.Vector3.Cross(InternalVector, v.InternalVector);
	}

	/// <summary>
	/// Returns the string representation of this Vector3.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{X={X}, Y={Y}, Z={Z}}}";
	}

	/// <summary>
	/// Returns the string representation of this Vector3 using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{X={X.ToString(format)}, Y={Y.ToString(format)}, Z={Z.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Vector3.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{X={X.ToString(provider)}, Y={Y.ToString(provider)}, Z={Z.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Vector3 using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{X={X.ToString(format, provider)}, Y={Y.ToString(format, provider)}, Z={Z.ToString(format, provider)}}}";
	}

	/// <summary>
	/// Writes this Vector3 to the specified ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTListNode)
		{
			s.WriteToPath(node, "0", X, WriteFlags.None, null, member);
			s.WriteToPath(node, "1", Y, WriteFlags.None, null, member);
			s.WriteToPath(node, "2", Z, WriteFlags.None, null, member);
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
		writer.Write(Z);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	readonly void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write(X);
		writer.Write(Y);
		writer.Write(Z);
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
			Z = s.ReadFromPath<float>(g, "Z", ReadFlags.None, null, member);
			return;
		}
		if (source is OTListNode l)
		{
			X = s.ReadFromPath<float>(l, "0", ReadFlags.None, null, member);
			Y = s.ReadFromPath<float>(l, "1", ReadFlags.None, null, member);
			Z = s.ReadFromPath<float>(l, "2", ReadFlags.None, null, member);
			return;
		}
		throw new DeserializeException("Cannot deserialize a Vector3 from the node at path " + source.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		X = source.ReadSingle();
		Y = source.ReadSingle();
		Z = source.ReadSingle();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		X = reader.ReadSingle();
		Y = reader.ReadSingle();
		Z = reader.ReadSingle();
	}

	/// <summary>
	/// Returns a Vector3 where each component is the absolute value of each component in the specified Vector3.
	/// </summary>
	public static Vector3 Abs(in Vector3 v)
	{
		return System.Numerics.Vector3.Abs(v);
	}

	/// <summary>
	/// Returns a Vector3 where each component is the minimum of the corresponding components in the specified Vector3s.
	/// </summary>
	public static Vector3 Min(in Vector3 a, in Vector3 b)
	{
		return System.Numerics.Vector3.Min(a, b);
	}

	/// <summary>
	/// Returns a Vector3 where each component is the maximum of the corresponding components in the specified Vector3s.
	/// </summary>
	public static Vector3 Max(in Vector3 a, in Vector3 b)
	{
		return System.Numerics.Vector3.Max(a, b);
	}

	/// <summary>
	/// Returns the mean average of the specified Vector3s.
	/// </summary>
	public static Vector3 AverageOf(params IEnumerable<Vector3> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		Vector3 total = default;
		int count = 0;
		foreach (Vector3 point in points)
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
	public static Vector3 Lerp(in Vector3 from, in Vector3 to, float t)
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
	public static Vector3 UnclampedLerp(in Vector3 from, in Vector3 to, float t)
	{
		return from + (to - from) * t;
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Vector3 EaseIn(in Vector3 from, in Vector3 to, float t)
	{
		return new Vector3(Mathx.EaseIn(from.X, to.X, t), Mathx.EaseIn(from.Y, to.Y, t), Mathx.EaseIn(from.Z, to.Z, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Vector3 EaseOut(in Vector3 from, in Vector3 to, float t)
	{
		return new Vector3(Mathx.EaseOut(from.X, to.X, t), Mathx.EaseOut(from.Y, to.Y, t), Mathx.EaseOut(from.Z, to.Z, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Vector3 EaseInOut(in Vector3 from, in Vector3 to, float t)
	{
		return new Vector3(Mathx.EaseInOut(from.X, to.X, t), Mathx.EaseInOut(from.Y, to.Y, t), Mathx.EaseInOut(from.Z, to.Z, t));
	}

	/// <summary>
	/// Returns whether the specified Vector3s are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Vector3 v1, in Vector3 v2)
	{
		return v1.InternalVector == v2.InternalVector;
	}

	static bool IEqualityOperators<Vector3, Vector3, bool>.operator ==(Vector3 left, Vector3 right)
	{
		return left == right;
	}

	/// <summary>
	/// Returns whether the specified Vector3s are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Vector3 v1, in Vector3 v2)
	{
		return v1.InternalVector != v2.InternalVector;
	}

	static bool IEqualityOperators<Vector3, Vector3, bool>.operator !=(Vector3 left, Vector3 right)
	{
		return left != right;
	}

	/// <summary>
	/// Returns the summation of the specified Vector3s.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator +(in Vector3 v1, in Vector3 v2)
	{
		return v1.InternalVector + v2.InternalVector;
	}

	static Vector3 IAdditionOperators<Vector3, Vector3, Vector3>.operator +(Vector3 left, Vector3 right)
	{
		return left + right;
	}

	/// <summary>
	/// Adds the specified Vector3 to this Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator +=(in Vector3 v)
	{
		InternalVector += v.InternalVector;
	}

	/// <summary>
	/// Returns the subtraction of v2 from v1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator -(in Vector3 v1, in Vector3 v2)
	{
		return v1.InternalVector - v2.InternalVector;
	}

	static Vector3 ISubtractionOperators<Vector3, Vector3, Vector3>.operator -(Vector3 left, Vector3 right)
	{
		return left - right;
	}

	/// <summary>
	/// Subtracts the specified Vector3 from this Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator -=(in Vector3 v)
	{
		InternalVector -= v.InternalVector;
	}

	/// <summary>
	/// Returns the negation of the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator -(in Vector3 v)
	{
		return -v.InternalVector;
	}

	static Vector3 IUnaryNegationOperators<Vector3, Vector3>.operator -(Vector3 value)
	{
		return -value;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified Vector3s.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator *(in Vector3 v1, in Vector3 v2)
	{
		return v1.InternalVector * v2.InternalVector;
	}

	static Vector3 IMultiplyOperators<Vector3, Vector3, Vector3>.operator *(Vector3 left, Vector3 right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this Vector3 by the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(in Vector3 v)
	{
		InternalVector *= v.InternalVector;
	}

	/// <summary>
	/// Returns the component-wise division of the numerator Vector3 by the denominator Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator /(in Vector3 numerator, in Vector3 denominator)
	{
		return numerator.InternalVector / denominator.InternalVector;
	}

	static Vector3 IDivisionOperators<Vector3, Vector3, Vector3>.operator /(Vector3 left, Vector3 right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this Vector3 by the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(in Vector3 v)
	{
		InternalVector /= v.InternalVector;
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator Vector3 by the denominator Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator %(in Vector3 numerator, in Vector3 denominator)
	{
		return new Vector3(numerator.X % denominator.X, numerator.Y % denominator.Y, numerator.Z % denominator.Z);
	}

	static Vector3 IModulusOperators<Vector3, Vector3, Vector3>.operator %(Vector3 left, Vector3 right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this Vector3 by the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(in Vector3 v)
	{
		X %= v.X;
		Y %= v.Y;
		Z %= v.Z;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified Vector3 and factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator *(in Vector3 v, float factor)
	{
		return v.InternalVector * factor;
	}

	static Vector3 IMultiplyOperators<Vector3, float, Vector3>.operator *(Vector3 left, float right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this Vector3 by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(float f)
	{
		InternalVector *= f;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified factor and Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator *(float factor, in Vector3 v)
	{
		return factor * v.InternalVector;
	}

	/// <summary>
	/// Returns the component-wise division of the specified Vector3 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator /(in Vector3 numerator, float denominator)
	{
		return numerator.InternalVector / denominator;
	}

	static Vector3 IDivisionOperators<Vector3, float, Vector3>.operator /(Vector3 left, float right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this Vector3 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(float f)
	{
		InternalVector /= f;
	}

	/// <summary>
	/// Returns the component-wise division of the specified numerator by the specified Vector3 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator /(float numerator, in Vector3 denominator)
	{
		return new Vector3(numerator / denominator.X, numerator / denominator.Y, numerator / denominator.Z);
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified Vector3 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator %(in Vector3 numerator, float denominator)
	{
		return new Vector3(numerator.X % denominator, numerator.Y % denominator, numerator.Z % denominator);
	}

	static Vector3 IModulusOperators<Vector3, float, Vector3>.operator %(Vector3 left, float right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this Vector3 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(float f)
	{
		X %= f;
		Y %= f;
		Z %= f;
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified numerator by the specified Vector3 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector3 operator %(float numerator, in Vector3 denominator)
	{
		return new Vector3(numerator % denominator.X, numerator % denominator.Y, numerator % denominator.Z);
	}

	/// <summary>
	/// Explicitly converts a Vector3 to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Vector2(in Vector3 v)
	{
		return new Vector2(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts a Vector2 to a Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector3(in Vector2 v)
	{
		return new Vector3(v.X, v.Y, 0f);
	}

	/// <summary>
	/// Implicitly converts a Vector3 to a System.Numerics.Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator System.Numerics.Vector4(in Vector3 v)
	{
		return new System.Numerics.Vector4(v.X, v.Y, v.Z, 0f);
	}

	/// <summary>
	/// Explicitly converts a System.Numerics.Vector4 to a Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Vector3(in System.Numerics.Vector4 v)
	{
		return new Vector3(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Implicitly converts a Vector3 to a System.Numerics.Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator System.Numerics.Vector3(in Vector3 v)
	{
		return Unsafe.BitCast<Vector3, System.Numerics.Vector3>(v);
	}

	/// <summary>
	/// Implicitly converts a System.Numerics.Vector3 to a Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector3(in System.Numerics.Vector3 v)
	{
		return Unsafe.BitCast<System.Numerics.Vector3, Vector3>(v);
	}

	/// <summary>
	/// Explicitly converts a Vector3 to a System.Numerics.Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator System.Numerics.Vector2(in Vector3 v)
	{
		return new System.Numerics.Vector2(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts a System.Numerics.Vector2 to a Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector3(in System.Numerics.Vector2 v)
	{
		return new Vector3(v.X, v.Y, 0f);
	}

	/// <summary>
	/// Implicitly converts a Vector3 to a tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (float X, float Y, float Z)(in Vector3 v)
	{
		return (X: v.X, Y: v.Y, Z: v.Z);
	}

	/// <summary>
	/// Implicitly converts a tuple to a Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector3(in (float X, float Y, float Z) tuple)
	{
		return new Vector3(tuple.X, tuple.Y, tuple.Z);
	}

	/// <summary>
	/// Implicitly converts a Vector3 to a TVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator TVector3<float>(in Vector3 v)
	{
		return Unsafe.BitCast<Vector3, TVector3<float>>(v);
	}

	/// <summary>
	/// Implicitly converts a TVector3 to a Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector3(in TVector3<float> v)
	{
		return Unsafe.BitCast<TVector3<float>, Vector3>(v);
	}

	/// <summary>
	/// Explicitly converts a Vector3 to a half-precision TVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator TVector3<Half>(in Vector3 v)
	{
		return new TVector3<Half>((Half)v.X, (Half)v.Y, (Half)v.Z);
	}

	/// <summary>
	/// Explicitly converts a half-precision TVector3 to a Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Vector3(in TVector3<Half> v)
	{
		return new Vector3((float)v.X, (float)v.Y, (float)v.Z);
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
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(33.3f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("X:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.SingleEditField(ref InternalVector.X);
			}
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(33.3f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("Y:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.SingleEditField(ref InternalVector.Y);
			}
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(33.3f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("Z:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.SingleEditField(ref InternalVector.Z);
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
}
