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
/// Stores a 4-dimensional point or displacement in space.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[GenerateSwizzles(new string[] { "X", "Y", "Z", "W" }, "Vector2", new string[] { "X", "Y" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z", "W" }, "Vector3", new string[] { "X", "Y", "Z" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z", "W" }, "Vector4", new string[] { "X", "Y", "Z", "W" })]
public struct Vector4 : IShape, IShapeMethods<IShape>, IEquatable<Vector4>, IComparable, IComparable<Vector4>, IEditable, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>, IEqualityOperators<Vector4, Vector4, bool>, IAdditionOperators<Vector4, Vector4, Vector4>, ISubtractionOperators<Vector4, Vector4, Vector4>, IUnaryNegationOperators<Vector4, Vector4>, IMultiplyOperators<Vector4, Vector4, Vector4>, IDivisionOperators<Vector4, Vector4, Vector4>, IModulusOperators<Vector4, Vector4, Vector4>, IMultiplyOperators<Vector4, float, Vector4>, IDivisionOperators<Vector4, float, Vector4>, IModulusOperators<Vector4, float, Vector4>, IAdditiveIdentity<Vector4, Vector4>, IMultiplicativeIdentity<Vector4, Vector4>
{
	public static readonly Vector4 Zero = new Vector4(0f, 0f, 0f, 0f);

	public static readonly Vector4 Half = new Vector4(0.5f, 0.5f, 0.5f, 0.5f);

	public static readonly Vector4 One = new Vector4(1f, 1f, 1f, 1f);

	/// <summary>
	/// The System.Numerics.Vector4 that this Vector4 wraps.
	/// Generally, you should not need to access this directly.
	/// </summary>
	public System.Numerics.Vector4 InternalVector;

	static Vector4 IAdditiveIdentity<Vector4, Vector4>.AdditiveIdentity => Zero;

	static Vector4 IMultiplicativeIdentity<Vector4, Vector4>.MultiplicativeIdentity => One;

	/// <summary>
	/// Gets or sets the X (1st) component of this Vector4.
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
	/// Gets or sets the Y (2nd) component of this Vector4.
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
	/// Gets or sets the Z (3rd) component of this Vector4.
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
	/// Gets or sets the W (4th) component of this Vector4.
	/// </summary>
	[Serialize(InheritMember = true)]
	[PortableHash]
	public float W
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return InternalVector.W;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			InternalVector.W = value;
		}
	}

	/// <summary>
	/// Gets the magnitude length of this Vector4.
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
	/// Gets the square of the magnitude length of this Vector4.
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
	/// Gets a Vector2 corresponding to the (X, X) components of this Vector4.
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
	/// Gets or sets a Vector2 corresponding to the (X, Y) components of this Vector4.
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
	/// Gets or sets a Vector2 corresponding to the (X, Z) components of this Vector4.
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
	/// Gets or sets a Vector2 corresponding to the (X, W) components of this Vector4.
	/// </summary>
	public Vector2 XW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(X, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			W = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Vector2 corresponding to the (Y, X) components of this Vector4.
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
	/// Gets a Vector2 corresponding to the (Y, Y) components of this Vector4.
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
	/// Gets or sets a Vector2 corresponding to the (Y, Z) components of this Vector4.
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
	/// Gets or sets a Vector2 corresponding to the (Y, W) components of this Vector4.
	/// </summary>
	public Vector2 YW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(Y, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			W = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Vector2 corresponding to the (Z, X) components of this Vector4.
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
	/// Gets or sets a Vector2 corresponding to the (Z, Y) components of this Vector4.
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
	/// Gets a Vector2 corresponding to the (Z, Z) components of this Vector4.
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
	/// Gets or sets a Vector2 corresponding to the (Z, W) components of this Vector4.
	/// </summary>
	public Vector2 ZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(Z, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			W = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Vector2 corresponding to the (W, X) components of this Vector4.
	/// </summary>
	public Vector2 WX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(W, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			X = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Vector2 corresponding to the (W, Y) components of this Vector4.
	/// </summary>
	public Vector2 WY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(W, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Y = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Vector2 corresponding to the (W, Z) components of this Vector4.
	/// </summary>
	public Vector2 WZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector2(W, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Z = value.Y;
		}
	}

	/// <summary>
	/// Gets a Vector2 corresponding to the (W, W) components of this Vector4.
	/// </summary>
	public readonly Vector2 WW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector2(W, W);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, X, X) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (X, X, Y) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (X, X, Z) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (X, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector3 XXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(X, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, Y, X) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (X, Y, Y) components of this Vector4.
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
	/// Gets or sets a Vector3 corresponding to the (X, Y, Z) components of this Vector4.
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
	/// Gets or sets a Vector3 corresponding to the (X, Y, W) components of this Vector4.
	/// </summary>
	public Vector3 XYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(X, Y, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Y = value.Y;
			W = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, Z, X) components of this Vector4.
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
	/// Gets or sets a Vector3 corresponding to the (X, Z, Y) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (X, Z, Z) components of this Vector4.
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
	/// Gets or sets a Vector3 corresponding to the (X, Z, W) components of this Vector4.
	/// </summary>
	public Vector3 XZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(X, Z, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Z = value.Y;
			W = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector3 XWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(X, W, X);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (X, W, Y) components of this Vector4.
	/// </summary>
	public Vector3 XWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(X, W, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			W = value.Y;
			Y = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (X, W, Z) components of this Vector4.
	/// </summary>
	public Vector3 XWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(X, W, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			W = value.Y;
			Z = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (X, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector3 XWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(X, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, X, X) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Y, X, Y) components of this Vector4.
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
	/// Gets or sets a Vector3 corresponding to the (Y, X, Z) components of this Vector4.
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
	/// Gets or sets a Vector3 corresponding to the (Y, X, W) components of this Vector4.
	/// </summary>
	public Vector3 YXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Y, X, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			X = value.Y;
			W = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, Y, X) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Y, Y, Y) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Y, Y, Z) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Y, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector3 YYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Y, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (Y, Z, X) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Y, Z, Y) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Y, Z, Z) components of this Vector4.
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
	/// Gets or sets a Vector3 corresponding to the (Y, Z, W) components of this Vector4.
	/// </summary>
	public Vector3 YZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Y, Z, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			Z = value.Y;
			W = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (Y, W, X) components of this Vector4.
	/// </summary>
	public Vector3 YWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Y, W, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			W = value.Y;
			X = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector3 YWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Y, W, Y);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (Y, W, Z) components of this Vector4.
	/// </summary>
	public Vector3 YWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Y, W, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			W = value.Y;
			Z = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Y, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector3 YWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Y, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Z, X, X) components of this Vector4.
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
	/// Gets or sets a Vector3 corresponding to the (Z, X, Y) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Z, X, Z) components of this Vector4.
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
	/// Gets or sets a Vector3 corresponding to the (Z, X, W) components of this Vector4.
	/// </summary>
	public Vector3 ZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Z, X, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			X = value.Y;
			W = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (Z, Y, X) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Z, Y, Y) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Z, Y, Z) components of this Vector4.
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
	/// Gets or sets a Vector3 corresponding to the (Z, Y, W) components of this Vector4.
	/// </summary>
	public Vector3 ZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Z, Y, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			Y = value.Y;
			W = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Z, Z, X) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Z, Z, Y) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Z, Z, Z) components of this Vector4.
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
	/// Gets a Vector3 corresponding to the (Z, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector3 ZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Z, Z, W);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (Z, W, X) components of this Vector4.
	/// </summary>
	public Vector3 ZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Z, W, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			W = value.Y;
			X = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (Z, W, Y) components of this Vector4.
	/// </summary>
	public Vector3 ZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(Z, W, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			W = value.Y;
			Y = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Z, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector3 ZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (Z, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector3 ZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(Z, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (W, X, X) components of this Vector4.
	/// </summary>
	public readonly Vector3 WXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(W, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (W, X, Y) components of this Vector4.
	/// </summary>
	public Vector3 WXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(W, X, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			X = value.Y;
			Y = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (W, X, Z) components of this Vector4.
	/// </summary>
	public Vector3 WXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(W, X, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			X = value.Y;
			Z = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (W, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector3 WXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(W, X, W);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (W, Y, X) components of this Vector4.
	/// </summary>
	public Vector3 WYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(W, Y, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Y = value.Y;
			X = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (W, Y, Y) components of this Vector4.
	/// </summary>
	public readonly Vector3 WYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(W, Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (W, Y, Z) components of this Vector4.
	/// </summary>
	public Vector3 WYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(W, Y, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Y = value.Y;
			Z = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (W, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector3 WYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(W, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (W, Z, X) components of this Vector4.
	/// </summary>
	public Vector3 WZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(W, Z, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Z = value.Y;
			X = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Vector3 corresponding to the (W, Z, Y) components of this Vector4.
	/// </summary>
	public Vector3 WZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector3(W, Z, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Z = value.Y;
			Y = value.Z;
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (W, Z, Z) components of this Vector4.
	/// </summary>
	public readonly Vector3 WZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (W, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector3 WZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(W, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (W, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector3 WWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(W, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (W, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector3 WWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(W, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (W, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector3 WWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(W, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector3 corresponding to the (W, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector3 WWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector3(W, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, X, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, X, X, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, X, X, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, X, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, Y, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, X, Y, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, X, Y, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, X, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, Z, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, X, Z, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, X, Z, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, X, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 XXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 XXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 XXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, X, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, X, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, X, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Y, X, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Y, X, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Y, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, Y, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Y, Y, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Y, Y, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Y, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, Z, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Y, Z, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Y, Z, Z) components of this Vector4.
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
	/// Gets or sets a Vector4 corresponding to the (X, Y, Z, W) components of this Vector4.
	/// </summary>
	public Vector4 XYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(X, Y, Z, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Y = value.Y;
			Z = value.Z;
			W = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 XYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 XYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (X, Y, W, Z) components of this Vector4.
	/// </summary>
	public Vector4 XYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(X, Y, W, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Y = value.Y;
			W = value.Z;
			Z = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Y, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, X, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Z, X, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Z, X, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Z, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, Y, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Z, Y, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Z, Y, Z) components of this Vector4.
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
	/// Gets or sets a Vector4 corresponding to the (X, Z, Y, W) components of this Vector4.
	/// </summary>
	public Vector4 XZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(X, Z, Y, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Z = value.Y;
			Y = value.Z;
			W = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, Z, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Z, Z, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Z, Z, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (X, Z, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 XZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, W, X);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (X, Z, W, Y) components of this Vector4.
	/// </summary>
	public Vector4 XZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(X, Z, W, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Z = value.Y;
			W = value.Z;
			Y = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 XZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, Z, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, X, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, X, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, X, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, Y, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, Y, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (X, W, Y, Z) components of this Vector4.
	/// </summary>
	public Vector4 XWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(X, W, Y, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			W = value.Y;
			Y = value.Z;
			Z = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, Z, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, Z, X);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (X, W, Z, Y) components of this Vector4.
	/// </summary>
	public Vector4 XWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(X, W, Z, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			W = value.Y;
			Z = value.Z;
			Y = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, Z, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (X, W, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 XWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(X, W, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, X, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, X, X, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, X, X, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, X, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, Y, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, X, Y, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, X, Y, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, X, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, Z, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, X, Z, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, X, Z, Z) components of this Vector4.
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
	/// Gets or sets a Vector4 corresponding to the (Y, X, Z, W) components of this Vector4.
	/// </summary>
	public Vector4 YXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Y, X, Z, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			X = value.Y;
			Z = value.Z;
			W = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 YXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 YXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, W, Y);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (Y, X, W, Z) components of this Vector4.
	/// </summary>
	public Vector4 YXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Y, X, W, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			X = value.Y;
			W = value.Z;
			Z = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, X, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, X, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, X, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Y, X, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Y, X, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Y, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, Y, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Y, Y, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Y, Y, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Y, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, Z, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Y, Z, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Y, Z, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Y, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 YYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 YYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 YYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Y, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, X, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Z, X, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Z, X, Z) components of this Vector4.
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
	/// Gets or sets a Vector4 corresponding to the (Y, Z, X, W) components of this Vector4.
	/// </summary>
	public Vector4 YZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Y, Z, X, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			Z = value.Y;
			X = value.Z;
			W = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, Y, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Z, Y, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Z, Y, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Z, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, Z, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Z, Z, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Z, Z, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Y, Z, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (Y, Z, W, X) components of this Vector4.
	/// </summary>
	public Vector4 YZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Y, Z, W, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			Z = value.Y;
			W = value.Z;
			X = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 YZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 YZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, Z, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, X, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, X, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, X, Y);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (Y, W, X, Z) components of this Vector4.
	/// </summary>
	public Vector4 YWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Y, W, X, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			W = value.Y;
			X = value.Z;
			Z = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, Y, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, Y, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, Y, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (Y, W, Z, X) components of this Vector4.
	/// </summary>
	public Vector4 YWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Y, W, Z, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			W = value.Y;
			Z = value.Z;
			X = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, Z, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, Z, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Y, W, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 YWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Y, W, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, X, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, X, X, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, X, X, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, X, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, Y, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, X, Y, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, X, Y, Z) components of this Vector4.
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
	/// Gets or sets a Vector4 corresponding to the (Z, X, Y, W) components of this Vector4.
	/// </summary>
	public Vector4 ZXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Z, X, Y, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			X = value.Y;
			Y = value.Z;
			W = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, Z, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, X, Z, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, X, Z, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, X, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, W, X);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (Z, X, W, Y) components of this Vector4.
	/// </summary>
	public Vector4 ZXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Z, X, W, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			X = value.Y;
			W = value.Z;
			Y = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, X, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, X, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, X, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Y, X, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Y, X, Z) components of this Vector4.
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
	/// Gets or sets a Vector4 corresponding to the (Z, Y, X, W) components of this Vector4.
	/// </summary>
	public Vector4 ZYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Z, Y, X, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			Y = value.Y;
			X = value.Z;
			W = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, Y, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Y, Y, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Y, Y, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Y, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, Z, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Y, Z, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Y, Z, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Y, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, Z, W);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (Z, Y, W, X) components of this Vector4.
	/// </summary>
	public Vector4 ZYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Z, Y, W, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			Y = value.Y;
			W = value.Z;
			X = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Y, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, X, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Z, X, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Z, X, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Z, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, Y, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Z, Y, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Z, Y, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Z, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, Z, X) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Z, Z, Y) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Z, Z, Z) components of this Vector4.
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
	/// Gets a Vector4 corresponding to the (Z, Z, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, Z, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, X, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (Z, W, X, Y) components of this Vector4.
	/// </summary>
	public Vector4 ZWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Z, W, X, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			W = value.Y;
			X = value.Z;
			Y = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, X, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, X, W);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (Z, W, Y, X) components of this Vector4.
	/// </summary>
	public Vector4 ZWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(Z, W, Y, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			W = value.Y;
			Y = value.Z;
			X = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, Y, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, Y, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, Z, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, Z, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, Z, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (Z, W, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 ZWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(Z, W, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, X, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, X, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, X, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, Y, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, Y, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (W, X, Y, Z) components of this Vector4.
	/// </summary>
	public Vector4 WXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(W, X, Y, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			X = value.Y;
			Y = value.Z;
			Z = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, Z, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, Z, X);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (W, X, Z, Y) components of this Vector4.
	/// </summary>
	public Vector4 WXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(W, X, Z, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			X = value.Y;
			Z = value.Z;
			Y = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, Z, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, X, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, X, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, X, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, X, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (W, Y, X, Z) components of this Vector4.
	/// </summary>
	public Vector4 WYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(W, Y, X, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Y = value.Y;
			X = value.Z;
			Z = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, Y, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, Y, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, Y, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (W, Y, Z, X) components of this Vector4.
	/// </summary>
	public Vector4 WYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(W, Y, Z, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Y = value.Y;
			Z = value.Z;
			X = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, Z, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, Z, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Y, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, X, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (W, Z, X, Y) components of this Vector4.
	/// </summary>
	public Vector4 WZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(W, Z, X, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Z = value.Y;
			X = value.Z;
			Y = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, X, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, X, W);
		}
	}

	/// <summary>
	/// Gets or sets a Vector4 corresponding to the (W, Z, Y, X) components of this Vector4.
	/// </summary>
	public Vector4 WZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Vector4(W, Z, Y, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Z = value.Y;
			Y = value.Z;
			X = value.W;
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, Y, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, Y, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, Z, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, Z, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, Z, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, Z, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, X, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, X, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, X, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, X, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, X, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, X, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, X, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, X, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, Y, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, Y, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, Y, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, Y, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, Y, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, Y, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, Y, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, Z, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, Z, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, Z, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, Z, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, Z, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, Z, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, W, X) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, W, X);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, W, Y) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, W, Z) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a Vector4 corresponding to the (W, W, W, W) components of this Vector4.
	/// </summary>
	public readonly Vector4 WWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Vector4(W, W, W, W);
		}
	}

	/// <summary>
	/// Creates a new Vector4 from the specified x, y, z, and w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector4(float x, float y, float z, float w)
	{
		InternalVector = new System.Numerics.Vector4(x, y, z, w);
	}

	/// <summary>
	/// Creates a new Vector4 with all X, Y, Z, and W components initialized to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector4(float xyzw)
	{
		InternalVector = new System.Numerics.Vector4(xyzw);
	}

	/// <summary>
	/// Creates a new Vector4 from the specified Vector2, z, and w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector4(in Vector2 xy, float z, float w)
	{
		InternalVector = new System.Numerics.Vector4(xy, z, w);
	}

	/// <summary>
	/// Creates a new Vector4 from the specified x, Vector2, w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector4(float x, in Vector2 yz, float w)
	{
		InternalVector = new System.Numerics.Vector4(x, yz.X, yz.Y, w);
	}

	/// <summary>
	/// Creates a new Vector4 from the specified x, y, and Vector2 values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector4(float x, float y, in Vector2 zw)
	{
		InternalVector = new System.Numerics.Vector4(x, y, zw.X, zw.Y);
	}

	/// <summary>
	/// Creates a new Vector4 from the specified Vector3 and w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector4(in Vector3 xyz, float w)
	{
		InternalVector = new System.Numerics.Vector4(xyz, w);
	}

	/// <summary>
	/// Creates a new Vector4 from the specified Vector3 and w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector4(float x, in Vector3 yzw)
	{
		InternalVector = new System.Numerics.Vector4(x, yzw.X, yzw.Y, yzw.Z);
	}

	/// <summary>
	/// Creates a new Vector4 from the specified Vector2 values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector4(in Vector2 xy, in Vector2 zw)
	{
		InternalVector = new System.Numerics.Vector4(xy.X, xy.Y, zw.X, zw.Y);
	}

	/// <summary>
	/// Createsd a new Vector4 from the specified ReadOnlySpawn of four float values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector4(in ReadOnlySpan<float> span)
	{
		InternalVector = new System.Numerics.Vector4(span);
	}

	/// <summary>
	/// Deconstructs this Vector3 into its component values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out float x, out float y, out float z, out float w)
	{
		x = X;
		y = Y;
		z = Z;
		w = W;
	}

	/// <summary>
	/// Returns whether this Vector4 is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Vector4 v)
		{
			return Equals(in v);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Vector4 is equal to the specified Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Vector4 v)
	{
		return InternalVector.Equals(v.InternalVector);
	}

	/// <summary>
	/// Returns whether this Vector4 is equal to the specified Vector4.
	/// </summary>
	bool IEquatable<Vector4>.Equals(Vector4 v)
	{
		return Equals(in v);
	}

	/// <summary>
	/// Compares this Vector4 to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Vector4)obj);
	}

	/// <summary>
	/// Compares this Vector4 to the specified Vector4.
	/// </summary>
	public readonly int CompareTo(in Vector4 v)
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
		result = Z.CompareTo(v.Z);
		if (result != 0)
		{
			return result;
		}
		return W.CompareTo(v.W);
	}

	/// <summary>
	/// Compares this Vector4 to the specified Vector4.
	/// </summary>
	int IComparable<Vector4>.CompareTo(Vector4 v)
	{
		return CompareTo(in v);
	}

	/// <summary>
	/// Returns the hash code for this Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		return InternalVector.GetHashCode();
	}

	/// <summary>
	/// Returns whether this point Vector4 contains the specified shape.
	/// </summary>
	readonly bool IShapeMethods<IShape>.Contains(in IShape s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (s is Vector4 v)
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
		if (s is Vector4 v)
		{
			return Equals(in v);
		}
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns whether this point Vector4 intersects with the specified shape.
	/// </summary>
	readonly bool IShapeMethods<IShape>.IntersectsWith(in IShape s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (s is Vector4 v)
		{
			return Equals(in v);
		}
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the shape resulting from the intersection between this point Vector4 and the specified shape,
	/// or null if none was found.
	/// </summary>
	readonly IShape? IShapeMethods<IShape>.FindIntersection(in IShape s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (s is Vector4 v)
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
	/// Returns the result of normalizing this Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector4 Normalize()
	{
		if (this != Zero)
		{
			return System.Numerics.Vector4.Normalize(InternalVector);
		}
		return this;
	}

	/// <summary>
	/// Returns the distance from this point Vector4 to the specified shape.
	/// </summary>
	public readonly float DistanceTo(in IShape s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (s is Vector4 v)
		{
			return DistanceTo(in v);
		}
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the distance squared from this point Vector4 to the specified shape.
	/// This can sometimes be faster than finding the regular distance to a shape.
	/// </summary>
	public readonly float DistanceSquaredTo(in IShape s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (s is Vector4 v)
		{
			return DistanceSquaredTo(in v);
		}
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the distance from this point Vector4 to the specified point Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceTo(in Vector4 point)
	{
		return (this - point).Length;
	}

	/// <summary>
	/// Returns the distance squared from this point Vector4 to the specified point Vector4.
	/// This is faster than finding the regular distance.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float DistanceSquaredTo(in Vector4 point)
	{
		return (this - point).LengthSquared;
	}

	/// <summary>
	/// Returns the "manhattan" distance from this point Vector4 to the specified point Vector4,
	/// which is the distance travelled if you could only move along the axes and not diagonally.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float ManhattanDistanceTo(in Vector4 v)
	{
		System.Numerics.Vector4 abs = System.Numerics.Vector4.Abs(InternalVector - v.InternalVector);
		return abs.X + abs.Y + abs.Z + abs.W;
	}

	/// <summary>
	/// Finds which of the specified Vector4s is closest to this Vector4.
	/// </summary>
	public readonly Vector4 FindClosest(in Vector4 a, in Vector4 b)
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
	/// Finds which of the specified Vector4s is closest to this Vector4.
	/// </summary>
	public readonly Vector4 FindClosest(in Vector4 a, in Vector4 b, params IEnumerable<Vector4> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		return FindClosest(FindClosest(in a, in b), FindClosest(points));
	}

	/// <summary>
	/// Finds which of the specified Vector4s is closest to this Vector4.
	/// </summary>
	public readonly Vector4 FindClosest(IEnumerable<Vector4> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		float curDistance = float.MaxValue;
		Vector4 curPoint = Zero;
		foreach (Vector4 point in points)
		{
			Vector4 p = point;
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
	/// Finds which of the specified Vector4s is farthest from this Vector4.
	/// </summary>
	public readonly Vector4 FindFarthest(in Vector4 a, in Vector4 b)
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
	/// Finds which of the specified Vector4s is farthest from this Vector4.
	/// </summary>
	public readonly Vector4 FindFarthest(params IEnumerable<Vector4> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		float curDistance = float.MinValue;
		Vector4 curPoint = Zero;
		foreach (Vector4 point in points)
		{
			Vector4 p = point;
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
	/// Returns the result of translating this Vector4 towards the specified vector by the specified distance.
	/// </summary>
	public readonly Vector4 TranslateToward(in Vector4 v, float distance)
	{
		Vector4 diff = v - this;
		if (distance >= 0f && diff.LengthSquared <= distance * distance)
		{
			return v;
		}
		return this + diff.Normalize() * distance;
	}

	/// <summary>
	/// Returns the vector projection of this Vector4 onto the specified Vector4.
	/// </summary>
	public readonly Vector4 VectorProjectOnto(in Vector4 v)
	{
		float numer = Dot(in v);
		float denom = v.LengthSquared;
		return numer / denom * v;
	}

	/// <summary>
	/// Returns the scalar projection of this Vector4 onto the specified Vector4.
	/// </summary>
	public readonly float ScalarProjectOnto(in Vector4 v)
	{
		float numer = Dot(in v);
		float denom = v.Length;
		return numer / denom;
	}

	/// <summary>
	/// Returns the result of this Vector4 reflected about the specified normal.
	/// </summary>
	public readonly Vector4 Reflect(in Vector4 normal)
	{
		float dot = Dot(in normal);
		return InternalVector - (System.Numerics.Vector4)(2f * dot * normal);
	}

	/// <summary>
	/// Returns the dot product of this Vector4 and the specified Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly float Dot(in Vector4 v)
	{
		return System.Numerics.Vector4.Dot(InternalVector, v.InternalVector);
	}

	/// <summary>
	/// Returns the string representation of this Vector4.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{X={X}, Y={Y}, Z={Z}, W={W}}}";
	}

	/// <summary>
	/// Returns the string representation of this Vector4 using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{X={X.ToString(format)}, Y={Y.ToString(format)}, Z={Z.ToString(format)}, W={W.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Vector4.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{X={X.ToString(provider)}, Y={Y.ToString(provider)}, Z={Z.ToString(provider)}, W={W.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Vector4 using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{X={X.ToString(format, provider)}, Y={Y.ToString(format, provider)}, Z={Z.ToString(format, provider)}, W={W.ToString(format, provider)}}}";
	}

	/// <summary>
	/// Writes this Vector4 to the specified ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTListNode)
		{
			s.WriteToPath(node, "0", X, WriteFlags.None, null, member);
			s.WriteToPath(node, "1", Y, WriteFlags.None, null, member);
			s.WriteToPath(node, "2", Z, WriteFlags.None, null, member);
			s.WriteToPath(node, "3", W, WriteFlags.None, null, member);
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
		writer.Write(W);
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
		writer.Write(W);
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
			W = s.ReadFromPath<float>(g, "W", ReadFlags.None, null, member);
			return;
		}
		if (source is OTListNode l)
		{
			X = s.ReadFromPath<float>(l, "0", ReadFlags.None, null, member);
			Y = s.ReadFromPath<float>(l, "1", ReadFlags.None, null, member);
			Z = s.ReadFromPath<float>(l, "2", ReadFlags.None, null, member);
			W = s.ReadFromPath<float>(l, "3", ReadFlags.None, null, member);
			return;
		}
		throw new DeserializeException("Cannot deserialize a Vector4 from the node at path " + source.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		X = source.ReadSingle();
		Y = source.ReadSingle();
		Z = source.ReadSingle();
		W = source.ReadSingle();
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
		W = reader.ReadSingle();
	}

	/// <summary>
	/// Returns a Vector4 where each component is the absolute value of each component in the specified Vector4.
	/// </summary>
	public static Vector4 Abs(in Vector4 v)
	{
		return System.Numerics.Vector4.Abs(v);
	}

	/// <summary>
	/// Returns a Vector4 where each component is the minimum of the corresponding components in the specified Vector4s.
	/// </summary>
	public static Vector4 Min(in Vector4 a, in Vector4 b)
	{
		return System.Numerics.Vector4.Min(a, b);
	}

	/// <summary>
	/// Returns a Vector4 where each component is the maximum of the corresponding components in the specified Vector4s.
	/// </summary>
	public static Vector4 Max(in Vector4 a, in Vector4 b)
	{
		return System.Numerics.Vector4.Max(a, b);
	}

	/// <summary>
	/// Returns the mean average of the specified Vector4s.
	/// </summary>
	public static Vector4 AverageOf(params IEnumerable<Vector4> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		Vector4 total = default;
		int count = 0;
		foreach (Vector4 point in points)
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
	public static Vector4 Lerp(in Vector4 from, in Vector4 to, float t)
	{
		t = Mathx.Min(Mathx.Max(t, 0f), 1f);
		return System.Numerics.Vector4.Lerp(Unsafe.BitCast<Vector4, System.Numerics.Vector4>(from), Unsafe.BitCast<Vector4, System.Numerics.Vector4>(to), t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 UnclampedLerp(in Vector4 from, in Vector4 to, float t)
	{
		return System.Numerics.Vector4.Lerp(Unsafe.BitCast<Vector4, System.Numerics.Vector4>(from), Unsafe.BitCast<Vector4, System.Numerics.Vector4>(to), t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Vector4 EaseIn(in Vector4 from, in Vector4 to, float t)
	{
		return new Vector4(Mathx.EaseIn(from.X, to.X, t), Mathx.EaseIn(from.Y, to.Y, t), Mathx.EaseIn(from.Z, to.Z, t), Mathx.EaseIn(from.W, to.W, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Vector4 EaseOut(in Vector4 from, in Vector4 to, float t)
	{
		return new Vector4(Mathx.EaseOut(from.X, to.X, t), Mathx.EaseOut(from.Y, to.Y, t), Mathx.EaseOut(from.Z, to.Z, t), Mathx.EaseOut(from.W, to.W, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Vector4 EaseInOut(in Vector4 from, in Vector4 to, float t)
	{
		return new Vector4(Mathx.EaseInOut(from.X, to.X, t), Mathx.EaseInOut(from.Y, to.Y, t), Mathx.EaseInOut(from.Z, to.Z, t), Mathx.EaseInOut(from.W, to.W, t));
	}

	/// <summary>
	/// Returns whether the specified Vector4s are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Vector4 v1, in Vector4 v2)
	{
		return v1.InternalVector == v2.InternalVector;
	}

	static bool IEqualityOperators<Vector4, Vector4, bool>.operator ==(Vector4 left, Vector4 right)
	{
		return left == right;
	}

	/// <summary>
	/// Returns whether the specified Vector4s are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Vector4 v1, in Vector4 v2)
	{
		return v1.InternalVector != v2.InternalVector;
	}

	static bool IEqualityOperators<Vector4, Vector4, bool>.operator !=(Vector4 left, Vector4 right)
	{
		return left != right;
	}

	/// <summary>
	/// Returns the summation of the specified Vector4s.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator +(in Vector4 v1, in Vector4 v2)
	{
		return v1.InternalVector + v2.InternalVector;
	}

	static Vector4 IAdditionOperators<Vector4, Vector4, Vector4>.operator +(Vector4 left, Vector4 right)
	{
		return left + right;
	}

	/// <summary>
	/// Adds the specified Vector4 to this Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator +=(in Vector4 v)
	{
		InternalVector += v.InternalVector;
	}

	/// <summary>
	/// Returns the subtraction of v2 from v1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator -(in Vector4 v1, in Vector4 v2)
	{
		return v1.InternalVector - v2.InternalVector;
	}

	static Vector4 ISubtractionOperators<Vector4, Vector4, Vector4>.operator -(Vector4 left, Vector4 right)
	{
		return left - right;
	}

	/// <summary>
	/// Subtracts the specified Vector4 from this Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator -=(in Vector4 v)
	{
		InternalVector -= v.InternalVector;
	}

	/// <summary>
	/// Returns the negation of the specified Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator -(in Vector4 v)
	{
		return -v.InternalVector;
	}

	static Vector4 IUnaryNegationOperators<Vector4, Vector4>.operator -(Vector4 value)
	{
		return -value;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified Vector4s.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator *(in Vector4 v1, in Vector4 v2)
	{
		return v1.InternalVector * v2.InternalVector;
	}

	static Vector4 IMultiplyOperators<Vector4, Vector4, Vector4>.operator *(Vector4 left, Vector4 right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this Vector4 by the specified Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(in Vector4 v)
	{
		InternalVector *= v.InternalVector;
	}

	/// <summary>
	/// Returns the component-wise division of the numerator Vector4 by the denominator Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator /(in Vector4 numerator, in Vector4 denominator)
	{
		return numerator.InternalVector / denominator.InternalVector;
	}

	static Vector4 IDivisionOperators<Vector4, Vector4, Vector4>.operator /(Vector4 left, Vector4 right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this Vector4 by the specified Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(in Vector4 v)
	{
		InternalVector /= v.InternalVector;
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator Vector4 by the denominator Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator %(in Vector4 numerator, in Vector4 denominator)
	{
		return new Vector4(numerator.X % denominator.X, numerator.Y % denominator.Y, numerator.Z % denominator.Z, numerator.W % denominator.W);
	}

	static Vector4 IModulusOperators<Vector4, Vector4, Vector4>.operator %(Vector4 left, Vector4 right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this Vector4 by the specified Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(in Vector4 v)
	{
		X %= v.X;
		Y %= v.Y;
		Z %= v.Z;
		W %= v.W;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified Vector4 and factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator *(in Vector4 v, float factor)
	{
		return v.InternalVector * factor;
	}

	static Vector4 IMultiplyOperators<Vector4, float, Vector4>.operator *(Vector4 left, float right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this Vector4 by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(float f)
	{
		InternalVector *= f;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified factor and Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator *(float factor, in Vector4 v)
	{
		return factor * v.InternalVector;
	}

	/// <summary>
	/// Returns the component-wise division of the specified Vector4 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator /(in Vector4 numerator, float denominator)
	{
		return numerator.InternalVector / denominator;
	}

	static Vector4 IDivisionOperators<Vector4, float, Vector4>.operator /(Vector4 left, float right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this Vector4 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(float f)
	{
		InternalVector /= f;
	}

	/// <summary>
	/// Returns the component-wise division of the specified numerator by the specified Vector4 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator /(float numerator, in Vector4 denominator)
	{
		return new Vector4(numerator / denominator.X, numerator / denominator.Y, numerator / denominator.Z, numerator / denominator.W);
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified Vector4 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator %(in Vector4 numerator, float denominator)
	{
		return new Vector4(numerator.X % denominator, numerator.Y % denominator, numerator.Z % denominator, numerator.W % denominator);
	}

	static Vector4 IModulusOperators<Vector4, float, Vector4>.operator %(Vector4 left, float right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this Vector4 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(float f)
	{
		X %= f;
		Y %= f;
		Z %= f;
		W %= f;
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified numerator by the specified Vector4 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector4 operator %(float numerator, in Vector4 denominator)
	{
		return new Vector4(numerator % denominator.X, numerator % denominator.Y, numerator % denominator.Z, numerator % denominator.W);
	}

	/// <summary>
	/// Explicitly converts a Vector4 to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Vector2(in Vector4 v)
	{
		return new Vector2(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts a Vector2 to a Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector4(in Vector2 v)
	{
		return new Vector4(v.X, v.Y, 0f, 0f);
	}

	/// <summary>
	/// Explicitly converts a Vector4 to a Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Vector3(in Vector4 v)
	{
		return new Vector3(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Implicitly converts a Vector3 to a Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector4(in Vector3 v)
	{
		return new Vector4(v.X, v.Y, v.Z, 0f);
	}

	/// <summary>
	/// Implicitly converts a Vector4 to a System.Numerics.Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator System.Numerics.Vector4(in Vector4 v)
	{
		return Unsafe.BitCast<Vector4, System.Numerics.Vector4>(v);
	}

	/// <summary>
	/// Implicitly converts a System.Numerics.Vector4 to a Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector4(in System.Numerics.Vector4 v)
	{
		return Unsafe.BitCast<System.Numerics.Vector4, Vector4>(v);
	}

	/// <summary>
	/// Explicitly converts a Vector4 to a System.Numerics.Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator System.Numerics.Vector3(in Vector4 v)
	{
		return new System.Numerics.Vector3(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Implicitly converts a System.Numerics.Vector3 to a Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector4(in System.Numerics.Vector3 v)
	{
		return new Vector4(v.X, v.Y, v.Z, 0f);
	}

	/// <summary>
	/// Explicitly converts a Vector4 to a System.Numerics.Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator System.Numerics.Vector2(in Vector4 v)
	{
		return new System.Numerics.Vector2(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts a System.Numerics.Vector2 to a Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector4(in System.Numerics.Vector2 v)
	{
		return new Vector4(v.X, v.Y, 0f, 0f);
	}

	/// <summary>
	/// Implicitly converts a Vector4 to a tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (float X, float Y, float Z, float W)(in Vector4 v)
	{
		return (X: v.X, Y: v.Y, Z: v.Z, W: v.W);
	}

	/// <summary>
	/// Implicitly converts a tuple to a Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector4(in (float X, float Y, float Z, float W) tuple)
	{
		return new Vector4(tuple.X, tuple.Y, tuple.Z, tuple.W);
	}

	/// <summary>
	/// Implicitly converts a Vector4 to a TVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator TVector4<float>(in Vector4 v)
	{
		return Unsafe.BitCast<Vector4, TVector4<float>>(v);
	}

	/// <summary>
	/// Implicitly converts a TVector4 to a Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector4(in TVector4<float> v)
	{
		return Unsafe.BitCast<TVector4<float>, Vector4>(v);
	}

	/// <summary>
	/// Explicitly converts a Vector4 to a half-precision TVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator TVector4<Half>(in Vector4 v)
	{
		return new TVector4<Half>((Half)v.X, (Half)v.Y, (Half)v.Z, (Half)v.W);
	}

	/// <summary>
	/// Explicitly converts a half-precision TVector4 to a Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Vector4(in TVector4<Half> v)
	{
		return new Vector4((float)v.X, (float)v.Y, (float)v.Z, (float)v.W);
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
		using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f), EditorHelpers.ReadOnly(flags)))
		{
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("Z:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.SingleEditField(ref InternalVector.Z);
			}
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("W:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.SingleEditField(ref InternalVector.W);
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
